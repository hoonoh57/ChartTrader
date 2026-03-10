' ═══════════════════════════════════════════════════════════════
' Chart/ChartControl.vb — SkiaSharp 캔들 차트
' 서버 REST/WebSocket만 사용. 외부 의존 없음.
' ═══════════════════════════════════════════════════════════════

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports SkiaSharp
Imports SkiaSharp.Views.Desktop

Public Class ChartControl
    Inherits UserControl

    ' ──────────────────── 상수 ────────────────────
    Private Const MARGIN_LEFT As Single = 10
    Private Const MARGIN_RIGHT As Single = 80
    Private Const MARGIN_TOP As Single = 30
    Private Const MARGIN_BOTTOM As Single = 24
    Private Const VOLUME_RATIO As Single = 0.15F

    ' ──────────────────── 색상 ────────────────────
    Private Shared ReadOnly ColBg As New SKColor(24, 26, 32)
    Private Shared ReadOnly ColGrid As New SKColor(40, 44, 52)
    Private Shared ReadOnly ColText As New SKColor(140, 148, 160)
    Private Shared ReadOnly ColCross As New SKColor(100, 110, 130, 180)
    Private Shared ReadOnly ColCrossLabel As New SKColor(55, 60, 72)
    Private Shared ReadOnly ColCrossText As New SKColor(220, 225, 235)
    Private Shared ReadOnly ColBull As New SKColor(234, 57, 67)
    Private Shared ReadOnly ColBear As New SKColor(46, 134, 222)
    Private Shared ReadOnly ColBullVol As New SKColor(234, 57, 67, 90)
    Private Shared ReadOnly ColBearVol As New SKColor(46, 134, 222, 90)
    Private Shared ReadOnly ColMA5 As New SKColor(255, 193, 7)
    Private Shared ReadOnly ColMA10 As New SKColor(0, 188, 212)
    Private Shared ReadOnly ColMA20 As New SKColor(233, 30, 99)
    Private Shared ReadOnly ColMA60 As New SKColor(76, 175, 80)

    ' ──────────────────── 재사용 Paint ────────────────────
    Private ReadOnly _pBullBody As New SKPaint With {.Style = SKPaintStyle.Fill, .Color = ColBull, .IsAntialias = False}
    Private ReadOnly _pBearBody As New SKPaint With {.Style = SKPaintStyle.Fill, .Color = ColBear, .IsAntialias = False}
    Private ReadOnly _pBullWick As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColBull, .StrokeWidth = 1, .IsAntialias = False}
    Private ReadOnly _pBearWick As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColBear, .StrokeWidth = 1, .IsAntialias = False}
    Private ReadOnly _pGrid As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColGrid, .StrokeWidth = 1, .IsAntialias = False}
    Private ReadOnly _pText As New SKPaint With {.Color = ColText, .TextSize = 11, .IsAntialias = True, .Typeface = SKTypeface.FromFamilyName("Consolas")}
    Private ReadOnly _pCross As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColCross, .StrokeWidth = 1, .IsAntialias = False, .PathEffect = SKPathEffect.CreateDash({4, 3}, 0)}
    Private ReadOnly _pCrossLabel As New SKPaint With {.Style = SKPaintStyle.Fill, .Color = ColCrossLabel, .IsAntialias = False}
    Private ReadOnly _pCrossText As New SKPaint With {.Color = ColCrossText, .TextSize = 11, .IsAntialias = True, .Typeface = SKTypeface.FromFamilyName("Consolas")}
    Private ReadOnly _pVolBull As New SKPaint With {.Style = SKPaintStyle.Fill, .Color = ColBullVol, .IsAntialias = False}
    Private ReadOnly _pVolBear As New SKPaint With {.Style = SKPaintStyle.Fill, .Color = ColBearVol, .IsAntialias = False}
    Private ReadOnly _pMA5 As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColMA5, .StrokeWidth = 1.2F, .IsAntialias = True}
    Private ReadOnly _pMA10 As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColMA10, .StrokeWidth = 1.2F, .IsAntialias = True}
    Private ReadOnly _pMA20 As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColMA20, .StrokeWidth = 1.2F, .IsAntialias = True}
    Private ReadOnly _pMA60 As New SKPaint With {.Style = SKPaintStyle.Stroke, .Color = ColMA60, .StrokeWidth = 1.2F, .IsAntialias = True}
    Private ReadOnly _pTitle As New SKPaint With {.Color = SKColors.White, .TextSize = 13, .IsAntialias = True, .FakeBoldText = True, .Typeface = SKTypeface.FromFamilyName("맑은 고딕")}
    Private ReadOnly _path As New SKPath()

    ' ──────────────────── 데이터 ────────────────────
    Private _candles As New List(Of CandleItem)
    Private _stockCode As String = ""
    Private _stockName As String = ""

    ' ──────────────────── 뷰 상태 ────────────────────
    Private _startIndex As Integer = 0
    Private _visibleCount As Integer = 60 '120
    Private _candleW As Single = 8
    Private _gap As Single = 2

    ' ──────────────────── 레이아웃 ────────────────────
    Private _mainRect As SKRect
    Private _volRect As SKRect
    Private _w As Single
    Private _h As Single

    ' ──────────────────── 가격 범위 ────────────────────
    Private _priceHi As Single
    Private _priceLo As Single
    Private _volMax As Long

    ' ──────────────────── 마우스 ────────────────────
    Private _mouseIn As Boolean = False
    Private _mouseX As Single = 0
    Private _mouseY As Single = 0
    Private _dragging As Boolean = False
    Private _dragStartX As Integer
    Private _dragStartIdx As Integer

    ' ──────────────────── 프레임 제어 ────────────────────
    Private _dirty As Boolean = True
    Private WithEvents _frameTimer As New Timer() With {.Interval = 16, .Enabled = True}

    ' ──────────────────── SK 컨트롤 ────────────────────
    Private WithEvents _sk As SKControl

    ' ──────────────────── 이동평균 캐시 ────────────────────
    Private _ma5() As Single
    Private _ma10() As Single
    Private _ma20() As Single
    Private _ma60() As Single

    Public Sub New()
        SetStyle(ControlStyles.Selectable, True)
        DoubleBuffered = True

        _sk = New SKControl()
        _sk.Dock = DockStyle.Fill
        Controls.Add(_sk)

        AddHandler _sk.MouseMove, AddressOf OnMouse
        AddHandler _sk.MouseDown, AddressOf OnMouseDn
        AddHandler _sk.MouseUp, AddressOf OnMouseUp
        AddHandler _sk.MouseWheel, AddressOf OnWheel
        AddHandler _sk.MouseEnter, Sub()
                                       _mouseIn = True
                                       _dirty = True
                                   End Sub

        AddHandler _sk.MouseLeave, Sub()
                                       _mouseIn = False
                                       _dragging = False
                                       _dirty = True
                                   End Sub
    End Sub

    ' ═══════════════════════════════════════
    '  Public API
    ' ═══════════════════════════════════════
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property StockCode As String
        Get
            Return _stockCode
        End Get
        Set(value As String)
            _stockCode = value
        End Set
    End Property

    Public Sub LoadCandles(candles As List(Of CandleItem), stockCode As String, stockName As String)
        _candles = If(candles, New List(Of CandleItem))
        _stockCode = stockCode
        _stockName = stockName
        CalcMA()
        ScrollToEnd()
        _dirty = True
    End Sub

    Public Sub UpdateTick(price As Single, volume As Long)
        If _candles.Count = 0 Then Return
        _candles(_candles.Count - 1).UpdateFromTick(price, volume)

        ' 마지막 봉 MA만 갱신
        Dim idx = _candles.Count - 1
        If _ma5 IsNot Nothing AndAlso idx < _ma5.Length Then _ma5(idx) = CalcSMA(idx, 5)
        If _ma10 IsNot Nothing AndAlso idx < _ma10.Length Then _ma10(idx) = CalcSMA(idx, 10)
        If _ma20 IsNot Nothing AndAlso idx < _ma20.Length Then _ma20(idx) = CalcSMA(idx, 20)
        If _ma60 IsNot Nothing AndAlso idx < _ma60.Length Then _ma60(idx) = CalcSMA(idx, 60)

        _dirty = True
    End Sub

    Public Sub ScrollToEnd()
        _startIndex = Math.Max(0, _candles.Count - _visibleCount)
    End Sub

    ' ═══════════════════════════════════════
    '  이동평균 계산
    ' ═══════════════════════════════════════

    Private Sub CalcMA()
        Dim n = _candles.Count
        _ma5 = New Single(n - 1) {}
        _ma10 = New Single(n - 1) {}
        _ma20 = New Single(n - 1) {}
        _ma60 = New Single(n - 1) {}
        For i = 0 To n - 1
            _ma5(i) = CalcSMA(i, 5)
            _ma10(i) = CalcSMA(i, 10)
            _ma20(i) = CalcSMA(i, 20)
            _ma60(i) = CalcSMA(i, 60)
        Next
    End Sub

    Private Function CalcSMA(idx As Integer, period As Integer) As Single
        If idx < period - 1 Then Return Single.NaN
        Dim sum As Single = 0
        For i = idx - period + 1 To idx
            sum += _candles(i).Close
        Next
        Return sum / period
    End Function

    ' ═══════════════════════════════════════
    '  좌표 변환
    ' ═══════════════════════════════════════

    Private ReadOnly Property EndIndex As Integer
        Get
            Return Math.Min(_candles.Count - 1, _startIndex + _visibleCount - 1)
        End Get
    End Property

    Private Function Idx2X(i As Integer) As Single
        Return _mainRect.Left + (i - _startIndex) * (_candleW + _gap) + _candleW / 2
    End Function

    Private Function X2Idx(x As Single) As Integer
        Return _startIndex + CInt(Math.Floor((x - _mainRect.Left) / (_candleW + _gap)))
    End Function

    Private Function P2Y(price As Single) As Single
        If _priceHi = _priceLo Then Return _mainRect.MidY
        Return _mainRect.Top + (_priceHi - price) / (_priceHi - _priceLo) * _mainRect.Height
    End Function

    Private Function Y2P(y As Single) As Single
        If _mainRect.Height = 0 Then Return 0
        Return _priceHi - (y - _mainRect.Top) / _mainRect.Height * (_priceHi - _priceLo)
    End Function

    Private Function V2Y(vol As Long) As Single
        If _volMax = 0 Then Return _volRect.Bottom
        Return _volRect.Bottom - CSng(vol) / _volMax * _volRect.Height
    End Function

    ' ═══════════════════════════════════════
    '  레이아웃 / 범위 계산
    ' ═══════════════════════════════════════

    Private Sub CalcLayout()
        _w = _sk.Width
        _h = _sk.Height
        If _w < 1 OrElse _h < 1 Then Return
        Dim cL = MARGIN_LEFT, cR = _w - MARGIN_RIGHT
        Dim cT = MARGIN_TOP, cB = _h - MARGIN_BOTTOM
        Dim mainH = (cB - cT) * (1 - VOLUME_RATIO)
        _mainRect = New SKRect(cL, cT, cR, cT + mainH)
        _volRect = New SKRect(cL, _mainRect.Bottom, cR, cB)
    End Sub

    Private Sub CalcRange()
        _priceHi = Single.MinValue
        _priceLo = Single.MaxValue
        _volMax = 0
        Dim s = Math.Max(0, _startIndex)
        Dim en = EndIndex
        If s > en Then : _priceHi = 100 : _priceLo = 0 : Return : End If

        For i = s To en
            Dim c = _candles(i)
            If c.High > _priceHi Then _priceHi = c.High
            If c.Low < _priceLo Then _priceLo = c.Low
            If c.Volume > _volMax Then _volMax = c.Volume

            ' MA도 범위에 포함
            If _ma5 IsNot Nothing AndAlso i < _ma5.Length AndAlso Not Single.IsNaN(_ma5(i)) Then
                If _ma5(i) > _priceHi Then _priceHi = _ma5(i)
                If _ma5(i) < _priceLo Then _priceLo = _ma5(i)
            End If
        Next

        If _priceHi = Single.MinValue Then _priceHi = 100
        If _priceLo = Single.MaxValue Then _priceLo = 0
        Dim mg = (_priceHi - _priceLo) * 0.05F
        If mg < 1 Then mg = 1
        _priceHi += mg : _priceLo -= mg
        If _volMax = 0 Then _volMax = 1
    End Sub

    ' ═══════════════════════════════════════
    '  프레임 타이머
    ' ═══════════════════════════════════════

    Private Sub OnFrame(sender As Object, e As EventArgs) Handles _frameTimer.Tick
        If Not _dirty Then Return
        _dirty = False
        _sk.Invalidate()
    End Sub

    ' ═══════════════════════════════════════
    '  메인 렌더링
    ' ═══════════════════════════════════════

    Private Sub OnPaint(sender As Object, e As SKPaintSurfaceEventArgs) Handles _sk.PaintSurface
        Dim cv = e.Surface.Canvas
        cv.Clear(ColBg)
        If _candles.Count = 0 Then
            _pText.TextAlign = SKTextAlign.Center
            cv.DrawText(If(_stockCode = "", "종목을 선택하세요", $"{_stockCode} 로딩 중..."),
                        _sk.Width / 2.0F, _sk.Height / 2.0F, _pText)
            _pText.TextAlign = SKTextAlign.Left
            Return
        End If

        CalcLayout()
        CalcRange()
        DrawGrid(cv)
        DrawVolume(cv)
        DrawCandles(cv)
        DrawMA(cv, _ma5, _pMA5)
        DrawMA(cv, _ma10, _pMA10)
        DrawMA(cv, _ma20, _pMA20)
        DrawMA(cv, _ma60, _pMA60)
        DrawAxisY(cv)
        DrawAxisX(cv)
        DrawTitle(cv)
        If _mouseIn Then DrawCrosshair(cv)
    End Sub

    ' ═══════════════════════════════════════
    '  그리기 함수들
    ' ═══════════════════════════════════════

    Private Sub DrawGrid(cv As SKCanvas)
        Dim step1 = NiceStep(_priceHi - _priceLo, 7)
        Dim p = CSng(Math.Ceiling(_priceLo / step1) * step1)
        While p < _priceHi
            Dim y = P2Y(p)
            If y >= _mainRect.Top AndAlso y <= _mainRect.Bottom Then
                cv.DrawLine(_mainRect.Left, y, _mainRect.Right, y, _pGrid)
            End If
            p += CSng(step1)
        End While
    End Sub

    Private Sub DrawCandles(cv As SKCanvas)
        Dim s = Math.Max(0, _startIndex), en = EndIndex
        For i = s To en
            Dim c = _candles(i)
            Dim x = Idx2X(i), hw = _candleW / 2 - 0.5F
            Dim bull = (c.Close >= c.Open)
            Dim bTop = P2Y(If(bull, c.Close, c.Open))
            Dim bBot = P2Y(If(bull, c.Open, c.Close))
            If bBot - bTop < 1 Then bBot = bTop + 1
            cv.DrawLine(x, P2Y(c.High), x, P2Y(c.Low), If(bull, _pBullWick, _pBearWick))
            If _candleW >= 3 Then
                cv.DrawRect(x - hw, bTop, _candleW - 1, bBot - bTop, If(bull, _pBullBody, _pBearBody))
            Else
                cv.DrawLine(x, bTop, x, bBot, If(bull, _pBullWick, _pBearWick))
            End If
        Next
    End Sub

    Private Sub DrawVolume(cv As SKCanvas)
        Dim s = Math.Max(0, _startIndex), en = EndIndex
        For i = s To en
            Dim c = _candles(i)
            Dim x = Idx2X(i), hw = _candleW / 2 - 0.5F
            Dim yTop = V2Y(c.Volume)
            cv.DrawRect(x - hw, yTop, _candleW - 1, _volRect.Bottom - yTop,
                        If(c.Close >= c.Open, _pVolBull, _pVolBear))
        Next
    End Sub

    Private Sub DrawMA(cv As SKCanvas, ma() As Single, paint As SKPaint)
        If ma Is Nothing Then Return
        _path.Reset()
        Dim started = False
        Dim s = Math.Max(0, _startIndex), en = EndIndex
        For i = s To Math.Min(en, ma.Length - 1)
            If Single.IsNaN(ma(i)) Then : started = False : Continue For : End If
            Dim x = Idx2X(i), y = P2Y(ma(i))
            If Not started Then : _path.MoveTo(x, y) : started = True : Else : _path.LineTo(x, y) : End If
        Next
        If started Then cv.DrawPath(_path, paint)
    End Sub

    Private Sub DrawAxisY(cv As SKCanvas)
        Dim step1 = CSng(NiceStep(_priceHi - _priceLo, 7))
        _pText.TextAlign = SKTextAlign.Left
        Dim x = _mainRect.Right + 6
        Dim p = CSng(Math.Ceiling(_priceLo / step1) * step1)
        While p < _priceHi
            Dim y = P2Y(p)
            If y >= _mainRect.Top + 10 AndAlso y <= _mainRect.Bottom - 5 Then
                cv.DrawText(FmtPrice(p), x, y + 4, _pText)
            End If
            p += step1
        End While
    End Sub

    Private Sub DrawAxisX(cv As SKCanvas)
        _pText.TextAlign = SKTextAlign.Center
        Dim y = _h - MARGIN_BOTTOM + 14
        Dim s = Math.Max(0, _startIndex), en = EndIndex
        Dim step1 = Math.Max(1, (en - s + 1) \ 8)
        Dim lastX As Single = Single.MinValue
        For i = s To en Step step1
            If i >= _candles.Count Then Exit For
            Dim x = Idx2X(i)
            If lastX <> Single.MinValue AndAlso (x - lastX) < 56 Then Continue For
            Dim dt = _candles(i).Dt
            Dim label = If(dt.TimeOfDay.TotalSeconds = 0, dt.ToString("MM/dd"), dt.ToString("HH:mm"))
            cv.DrawText(label, x, y, _pText)
            lastX = x
        Next
        _pText.TextAlign = SKTextAlign.Left
    End Sub

    Private Sub DrawTitle(cv As SKCanvas)
        If _candles.Count = 0 Then Return
        Dim last = _candles(_candles.Count - 1)
        Dim txt = $"{_stockCode}  {_stockName}   {last.Close:N0}"
        cv.DrawText(txt, _mainRect.Left + 8, _mainRect.Top - 8, _pTitle)
    End Sub

    Private Sub DrawCrosshair(cv As SKCanvas)
        If _mouseX < _mainRect.Left OrElse _mouseX > _mainRect.Right Then Return
        If _mouseY < _mainRect.Top OrElse _mouseY > _h - MARGIN_BOTTOM Then Return

        cv.DrawLine(_mouseX, _mainRect.Top, _mouseX, _h - MARGIN_BOTTOM, _pCross)

        If _mouseY <= _mainRect.Bottom Then
            cv.DrawLine(_mainRect.Left, _mouseY, _mainRect.Right, _mouseY, _pCross)
            ' Y축 가격 라벨
            Dim pTxt = FmtPrice(Y2P(_mouseY))
            Dim tw = _pCrossText.MeasureText(pTxt)
            cv.DrawRect(_mainRect.Right, _mouseY - 9, tw + 10, 18, _pCrossLabel)
            cv.DrawText(pTxt, _mainRect.Right + 5, _mouseY + 4, _pCrossText)
        End If

        ' X축 시간 라벨
        Dim idx = X2Idx(_mouseX)
        If idx >= 0 AndAlso idx < _candles.Count Then
            Dim c = _candles(idx)
            Dim timeTxt = c.Dt.ToString("MM/dd HH:mm")
            Dim ttw = _pCrossText.MeasureText(timeTxt)
            Dim tly = _h - MARGIN_BOTTOM
            cv.DrawRect(_mouseX - ttw / 2 - 5, tly, ttw + 10, 18, _pCrossLabel)
            cv.DrawText(timeTxt, _mouseX - ttw / 2, tly + 14, _pCrossText)

            ' OHLCV 정보
            Dim info = $"O {c.Open:N0}  H {c.High:N0}  L {c.Low:N0}  C {c.Close:N0}  V {c.Volume:N0}"
            Using bgP As New SKPaint With {.Style = SKPaintStyle.Fill, .Color = New SKColor(24, 26, 32, 200)}
                Dim iw = _pCrossText.MeasureText(info)
                cv.DrawRect(_mainRect.Left + 4, _mainRect.Top + 2, iw + 8, 16, bgP)
            End Using
            Using tp As New SKPaint With {
                .Color = If(c.Close >= c.Open, ColBull, ColBear),
                .TextSize = 11, .IsAntialias = True,
                .Typeface = SKTypeface.FromFamilyName("Consolas")}
                cv.DrawText(info, _mainRect.Left + 8, _mainRect.Top + 14, tp)
            End Using
        End If
    End Sub

    ' ═══════════════════════════════════════
    '  마우스
    ' ═══════════════════════════════════════

    Private Sub OnMouse(sender As Object, e As MouseEventArgs)
        _mouseX = e.X : _mouseY = e.Y
        If _dragging Then
            Dim dx = e.X - _dragStartX
            Dim shift = CInt(dx / (_candleW + _gap))
            _startIndex = Math.Max(0, Math.Min(_dragStartIdx - shift, _candles.Count - _visibleCount))
        End If
        _dirty = True
    End Sub

    Private Sub OnMouseDn(sender As Object, e As MouseEventArgs)
        _sk.Focus()
        If e.Button = MouseButtons.Left Then
            _dragging = True
            _dragStartX = e.X
            _dragStartIdx = _startIndex
        End If
    End Sub

    Private Sub OnMouseUp(sender As Object, e As MouseEventArgs)
        _dragging = False
    End Sub

    Private Sub OnWheel(sender As Object, e As MouseEventArgs)
        Dim zoom = If(e.Delta > 0, 1.2F, 0.8F)
        _candleW *= zoom
        _candleW = Math.Max(1, Math.Min(50, _candleW))
        If _mainRect.Width <= 0 Then Return

        Dim mouseIdx = X2Idx(e.X)
        Dim ratio = Math.Max(0, Math.Min(1, (e.X - _mainRect.Left) / _mainRect.Width))
        Dim denom = _candleW + _gap
        If denom <= 0 Then denom = 1
        _visibleCount = Math.Max(10, CInt(_mainRect.Width / denom))

        Dim leftCount = CInt(_visibleCount * ratio)
        _startIndex = Math.Max(0, Math.Min(mouseIdx - leftCount, _candles.Count - _visibleCount))
        _dirty = True
    End Sub

    ' ═══════════════════════════════════════
    '  유틸
    ' ═══════════════════════════════════════

    Private Shared Function NiceStep(range As Single, lines As Integer) As Double
        If range <= 0 OrElse lines <= 0 Then Return 1
        Dim raw = range / lines
        Dim mag = Math.Pow(10, Math.Floor(Math.Log10(raw)))
        Dim norm = raw / mag
        Dim nice = If(norm <= 1, 1, If(norm <= 2, 2, If(norm <= 5, 5, 10)))
        Return nice * mag
    End Function

    Private Shared Function FmtPrice(p As Single) As String
        If p >= 1000 Then Return p.ToString("N0")
        If p >= 100 Then Return p.ToString("N1")
        Return p.ToString("N2")
    End Function

    ' ═══════════════════════════════════════
    '  정리
    ' ═══════════════════════════════════════

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _frameTimer?.Stop() : _frameTimer?.Dispose()
            _pBullBody.Dispose() : _pBearBody.Dispose()
            _pBullWick.Dispose() : _pBearWick.Dispose()
            _pGrid.Dispose() : _pText.Dispose()
            _pCross.Dispose() : _pCrossLabel.Dispose() : _pCrossText.Dispose()
            _pVolBull.Dispose() : _pVolBear.Dispose()
            _pMA5.Dispose() : _pMA10.Dispose() : _pMA20.Dispose() : _pMA60.Dispose()
            _pTitle.Dispose() : _path.Dispose()
            _sk?.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
