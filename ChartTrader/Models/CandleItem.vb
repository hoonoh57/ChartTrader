' ═══════════════════════════════════════════════════════════════
' Models/CandleItem.vb
' ═══════════════════════════════════════════════════════════════

Public Class CandleItem
    Public Property Dt As DateTime
    Public Property Open As Single
    Public Property High As Single
    Public Property Low As Single
    Public Property Close As Single
    Public Property Volume As Long

    Public Sub UpdateFromTick(price As Single, vol As Long)
        Close = price
        If price > High Then High = price
        If price < Low OrElse Low = 0 Then Low = price
        Volume += vol
    End Sub
End Class
