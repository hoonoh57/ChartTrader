' ═══════════════════════════════════════════════════════════════
' TestForm.vb — Step 1 테스트: 서버 연결 + 데이터 로드 확인
' 이걸 먼저 실행해서 데이터가 오는지 눈으로 확인
' ═══════════════════════════════════════════════════════════════

Public Class TestForm
    Inherits Form

    Private WithEvents btnLoad As New Button()
    Private WithEvents btnRealtime As New Button()
    Private txtLog As New TextBox()
    Private _rtClient As RealtimeClient

    Public Sub New()
        Text = "ChartTrader - Step 1 Test"
        Size = New Size(800, 600)

        btnLoad.Text = "삼성전자 분봉 로드"
        btnLoad.Location = New Point(10, 10)
        btnLoad.Size = New Size(150, 30)
        Controls.Add(btnLoad)

        btnRealtime.Text = "실시간 연결"
        btnRealtime.Location = New Point(170, 10)
        btnRealtime.Size = New Size(150, 30)
        Controls.Add(btnRealtime)

        txtLog.Multiline = True
        txtLog.ScrollBars = ScrollBars.Vertical
        txtLog.Location = New Point(10, 50)
        txtLog.Size = New Size(760, 500)
        txtLog.Font = New Font("Consolas", 10)
        txtLog.BackColor = Color.Black
        txtLog.ForeColor = Color.Lime
        Controls.Add(txtLog)
    End Sub

    Private Async Sub btnLoad_Click(sender As Object, e As EventArgs) Handles btnLoad.Click
        Log("서버 상태 확인 중...")
        Dim ok = Await ApiClient.CheckStatus()
        Log($"서버 상태: {If(ok, "OK", "FAIL")}")
        If Not ok Then Return

        Log("삼성전자 종목 정보 조회...")
        Dim info = Await ApiClient.GetSymbol("005930")
        Log($"종목: {info.Name}, 가격: {info.Price:N0}")

        Log("삼성전자 분봉 로드 중...")
        Dim candles = Await ApiClient.GetMinuteCandles("005930", 1)
        Log($"분봉 {candles.Count}개 로드 완료")

        If candles.Count > 0 Then
            Log($"첫봉: {candles(0).Dt:yyyy-MM-dd HH:mm} O={candles(0).Open:N0} H={candles(0).High:N0} L={candles(0).Low:N0} C={candles(0).Close:N0} V={candles(0).Volume:N0}")
            Dim last = candles(candles.Count - 1)
            Log($"끝봉: {last.Dt:yyyy-MM-dd HH:mm} O={last.Open:N0} H={last.High:N0} L={last.Low:N0} C={last.Close:N0} V={last.Volume:N0}")
        End If

        Log("")
        Log("일봉 로드 중...")
        Dim daily = Await ApiClient.GetDailyCandles("005930")
        Log($"일봉 {daily.Count}개 로드 완료")
        If daily.Count > 0 Then
            Dim last = daily(daily.Count - 1)
            Log($"최근 일봉: {last.Dt:yyyy-MM-dd} O={last.Open:N0} C={last.Close:N0} V={last.Volume:N0}")
        End If

        Dim f As New TestChartForm
        f.Show()

    End Sub

    Private Async Sub btnRealtime_Click(sender As Object, e As EventArgs) Handles btnRealtime.Click
        Log("WebSocket 연결 중...")
        _rtClient = New RealtimeClient()
        AddHandler _rtClient.TickReceived, AddressOf OnTick
        Dim ok = Await _rtClient.ConnectAsync()
        Log($"WebSocket: {If(ok, "연결됨", "실패")}")
        If Not ok Then Return

        Log("삼성전자 실시간 구독...")
        Dim subOk = Await ApiClient.SubscribeRealtime("005930")
        Log($"구독: {If(subOk, "OK", "FAIL")}")
    End Sub

    Private Sub OnTick(code As String, price As Single, volume As Long, dt As DateTime)
        If InvokeRequired Then
            BeginInvoke(Sub() OnTick(code, price, volume, dt))
            Return
        End If
        Log($"TICK {code} {dt:HH:mm:ss} 가격={price:N0} 거래량={volume:N0}")
    End Sub

    Private Sub Log(msg As String)
        txtLog.AppendText(msg & vbCrLf)
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        _rtClient?.Dispose()
        MyBase.OnFormClosing(e)
    End Sub
End Class
