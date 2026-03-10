' ═══════════════════════════════════════════════════════════════
' TestChartForm.vb — Step 2 테스트: 차트 렌더링 확인
' ═══════════════════════════════════════════════════════════════

Public Class TestChartForm
    Inherits Form

    Private _chart As New ChartControl()
    Private _rtClient As RealtimeClient
    Private _stockCode As String = "005930"

    Public Sub New()
        Text = "ChartTrader - Step 2 Chart Test"
        Size = New Size(1200, 700)
        BackColor = Color.Black

        _chart.Dock = DockStyle.Fill
        Controls.Add(_chart)
    End Sub

    Protected Overrides Async Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)

        ' 1) 종목 정보
        Dim info = Await ApiClient.GetSymbol(_stockCode)

        ' 2) 분봉 로드
        Dim candles = Await ApiClient.GetMinuteCandles(_stockCode, 1)
        _chart.LoadCandles(candles, _stockCode, info.Name)

        ' 3) 실시간 연결
        _rtClient = New RealtimeClient()
        AddHandler _rtClient.TickReceived, AddressOf OnTick
        Await _rtClient.ConnectAsync()
        Await ApiClient.SubscribeRealtime(_stockCode)
    End Sub

    Private Sub OnTick(code As String, price As Single, volume As Long, dt As DateTime)
        If code <> _stockCode Then Return
        If InvokeRequired Then
            BeginInvoke(Sub() OnTick(code, price, volume, dt))
            Return
        End If
        _chart.UpdateTick(price, volume)
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        _rtClient?.Dispose()
        MyBase.OnFormClosing(e)
    End Sub
End Class
