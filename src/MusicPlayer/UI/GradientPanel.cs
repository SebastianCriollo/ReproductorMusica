using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

public sealed class GradientPanel : Panel
{
    public GradientPanel() { DoubleBuffered = true; ResizeRedraw = true; }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Width == 0 || Height == 0) return;
        using var b = new LinearGradientBrush(ClientRectangle, Theme.GradTop, Theme.GradBottom, 90f);
        e.Graphics.FillRectangle(b, ClientRectangle);
    }
}
