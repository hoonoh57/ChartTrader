' ═══════════════════════════════════════════════════════════════
' Services/ApiClient.vb — 서버 REST 호출
' localhost:8082 명세 기반. 이것만 씀.
' ═══════════════════════════════════════════════════════════════

Imports System.Net.Http
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports Newtonsoft.Json.Linq

Public Class ApiClient

    Private Shared ReadOnly _http As New HttpClient()
    Private Const BASE As String = "http://localhost:8082"

    ''' <summary>
    ''' 서버 상태 확인
    ''' </summary>
    Public Shared Async Function CheckStatus() As Task(Of Boolean)
        Try
            Dim json = Await GetJson($"{BASE}/api/status")
            Return json("Success").Value(Of Boolean)()
        Catch
            Return False
        End Try
    End Function

    ''' <summary>
    ''' 종목 정보 조회
    ''' </summary>
    Public Shared Async Function GetSymbol(code As String) As Task(Of (Name As String, Price As Integer))
        Try
            Dim json = Await GetJson($"{BASE}/api/market/symbol?code={code}")
            If Not json("Success").Value(Of Boolean)() Then Return ("", 0)
            Dim d = json("Data")
            Return (d("name").Value(Of String)(), d("last_price").Value(Of Integer)())
        Catch
            Return ("", 0)
        End Try
    End Function

    ''' <summary>
    ''' 분봉 조회
    ''' </summary>
    Public Shared Async Function GetMinuteCandles(code As String,
                                                   Optional tick As Integer = 1,
                                                   Optional stopTime As String = "") As Task(Of List(Of CandleItem))
        If stopTime = "" Then stopTime = DateTime.Now.AddDays(-1).ToString("yyyyMMddHHmmss")
        Dim url = $"{BASE}/api/market/candles/minute?code={code}&tick={tick}&stopTime={stopTime}"
        Return Await ParseCandles(url, "체결시간")
    End Function

    ''' <summary>
    ''' 일봉 조회
    ''' </summary>
    Public Shared Async Function GetDailyCandles(code As String,
                                                  Optional fromDate As String = "",
                                                  Optional toDate As String = "") As Task(Of List(Of CandleItem))
        If toDate = "" Then toDate = DateTime.Now.ToString("yyyyMMdd")
        If fromDate = "" Then fromDate = DateTime.Now.AddYears(-1).ToString("yyyyMMdd")
        Dim url = $"{BASE}/api/market/candles/daily?code={code}&date={toDate}&stopDate={fromDate}"
        Return Await ParseCandles(url, "일자")
    End Function

    ''' <summary>
    ''' 실시간 구독 요청
    ''' </summary>
    Public Shared Async Function SubscribeRealtime(codes As String,
                                                    Optional screen As String = "1000") As Task(Of Boolean)
        Try
            Dim json = Await GetJson($"{BASE}/api/realtime/subscribe?codes={codes}&screen={screen}")
            Return json("Success").Value(Of Boolean)()
        Catch
            Return False
        End Try
    End Function

    ''' <summary>
    ''' 실시간 구독 해제
    ''' </summary>
    Public Shared Async Function UnsubscribeRealtime(Optional screen As String = "ALL",
                                                      Optional code As String = "ALL") As Task(Of Boolean)
        Try
            Dim json = Await GetJson($"{BASE}/api/realtime/unsubscribe?screen={screen}&code={code}")
            Return json("Success").Value(Of Boolean)()
        Catch
            Return False
        End Try
    End Function

    ' ──────────────────── 내부 ────────────────────

    Private Shared Async Function GetJson(url As String) As Task(Of JObject)
        Dim resp = Await _http.GetStringAsync(url)
        Return JObject.Parse(resp)
    End Function

    Private Shared Async Function ParseCandles(url As String, timeKey As String) As Task(Of List(Of CandleItem))
        Dim result As New List(Of CandleItem)
        Try
            Dim json = Await GetJson(url)
            If Not json("Success").Value(Of Boolean)() Then Return result
            Dim arr = CType(json("Data"), JArray)
            If arr Is Nothing Then Return result

            For Each row In arr
                Dim c As New CandleItem()
                c.Dt = ParseDate(row, timeKey)
                If c.Dt = DateTime.MinValue Then Continue For
                c.Open = SafeSingle(row, "시가")
                c.High = SafeSingle(row, "고가")
                c.Low = SafeSingle(row, "저가")
                c.Close = SafeSingle(row, "현재가")
                c.Volume = SafeLong(row, "거래량")
                result.Add(c)
            Next

            ' 서버가 최신순 반환 시 역순 정렬
            If result.Count >= 2 AndAlso result(0).Dt > result(1).Dt Then
                result.Reverse()
            End If
        Catch
        End Try
        Return result
    End Function

    Private Shared Function ParseDate(row As JToken, key As String) As DateTime
        Dim raw = row(key)?.ToString()
        If String.IsNullOrEmpty(raw) Then Return DateTime.MinValue
        Dim digits = New String(raw.Where(Function(ch) Char.IsDigit(ch)).ToArray())
        Select Case digits.Length
            Case 8  ' yyyyMMdd
                DateTime.TryParseExact(digits, "yyyyMMdd", Nothing, Globalization.DateTimeStyles.None, Nothing)
                Dim dt As DateTime
                DateTime.TryParseExact(digits, "yyyyMMdd", Nothing, Globalization.DateTimeStyles.None, dt)
                Return dt
            Case 14 ' yyyyMMddHHmmss
                Dim dt As DateTime
                DateTime.TryParseExact(digits, "yyyyMMddHHmmss", Nothing, Globalization.DateTimeStyles.None, dt)
                Return dt
            Case Else
                Dim dt As DateTime
                If DateTime.TryParse(raw, dt) Then Return dt
                Return DateTime.MinValue
        End Select
    End Function

    Private Shared Function SafeSingle(row As JToken, key As String) As Single
        Dim raw = row(key)?.ToString()
        If String.IsNullOrEmpty(raw) Then Return 0
        Dim v As Single
        Single.TryParse(raw.Replace(",", "").Trim(), v)
        Return Math.Abs(v) ' 키움 API는 음수로 내려올 수 있음
    End Function

    Private Shared Function SafeLong(row As JToken, key As String) As Long
        Dim raw = row(key)?.ToString()
        If String.IsNullOrEmpty(raw) Then Return 0
        Dim v As Long
        Long.TryParse(raw.Replace(",", "").Trim(), v)
        Return Math.Abs(v)
    End Function
End Class
