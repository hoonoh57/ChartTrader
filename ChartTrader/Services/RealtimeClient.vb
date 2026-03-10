' ═══════════════════════════════════════════════════════════════
' Services/RealtimeClient.vb — WebSocket 실시간 틱 수신
' ═══════════════════════════════════════════════════════════════

Imports System.Net.WebSockets
Imports System.Text
Imports System.Threading
Imports Newtonsoft.Json.Linq

Public Class RealtimeClient
    Implements IDisposable

    Private _ws As ClientWebSocket
    Private _cts As CancellationTokenSource
    Private _running As Boolean = False

    ''' <summary>
    ''' 틱 수신 시 발생. UI 스레드 아님에 주의.
    ''' </summary>
    Public Event TickReceived(code As String, price As Single, volume As Long, dt As DateTime)

    Public Async Function ConnectAsync() As Task(Of Boolean)
        Try
            _ws = New ClientWebSocket()
            _cts = New CancellationTokenSource()
            Await _ws.ConnectAsync(New Uri("ws://localhost:8082/ws/realtime"), _cts.Token)
            _running = True
            Task.Run(Function() ReceiveLoop())
            Return True
        Catch
            Return False
        End Try
    End Function

    Private Async Function ReceiveLoop() As Task
        Dim buffer(4095) As Byte
        Try
            While _running AndAlso _ws.State = WebSocketState.Open
                Dim result = Await _ws.ReceiveAsync(New ArraySegment(Of Byte)(buffer),
                                                      _cts.Token)
                If result.MessageType = WebSocketMessageType.Close Then Exit While
                Dim msg = Encoding.UTF8.GetString(buffer, 0, result.Count)
                ParseMessage(msg)
            End While
        Catch ex As OperationCanceledException
            ' 정상 종료
        Catch
            ' 연결 끊김 — 재연결 로직 필요 시 여기
        End Try
    End Function

    Private Sub ParseMessage(raw As String)
        Try
            Dim json = JObject.Parse(raw)
            Dim msgType = json("type")?.ToString()
            If msgType <> "tick" Then Return

            Dim code = json("code")?.ToString()
            If String.IsNullOrEmpty(code) Then Return

            Dim data = json("data")
            If data Is Nothing Then Return

            Dim price As Single = 0
            Dim vol As Long = 0
            Dim dt As DateTime = DateTime.Now

            Dim priceRaw = data("current_price")?.ToString()
            If Not String.IsNullOrEmpty(priceRaw) Then
                Single.TryParse(priceRaw.Replace(",", ""), price)
                price = Math.Abs(price)
            End If

            Dim volRaw = data("volume")?.ToString()
            If Not String.IsNullOrEmpty(volRaw) Then
                Long.TryParse(volRaw.Replace(",", ""), vol)
                vol = Math.Abs(vol)
            End If

            Dim timeRaw = json("timestamp")?.ToString()
            If Not String.IsNullOrEmpty(timeRaw) Then
                Dim digits = New String(timeRaw.Where(Function(ch) Char.IsDigit(ch)).ToArray())
                If digits.Length >= 14 Then
                    DateTime.TryParseExact(digits.Substring(0, 14), "yyyyMMddHHmmss",
                                           Nothing, Globalization.DateTimeStyles.None, dt)
                End If
            End If

            If price > 0 Then
                RaiseEvent TickReceived(code, price, vol, dt)
            End If
        Catch
        End Try
    End Sub

    Public Sub [Stop]()
        _running = False
        _cts?.Cancel()
        Try
            _ws?.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(2000)
        Catch
        End Try
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        [Stop]()
        _ws?.Dispose()
        _cts?.Dispose()
    End Sub
End Class
