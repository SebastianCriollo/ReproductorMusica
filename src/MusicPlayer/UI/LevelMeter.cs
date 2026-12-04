using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

/// <summary>
/// Fila de medidor con el estilo de "Notifications" del Figma:
/// icono en un cuadro rojo redondeado + nombre + barra de nivel en vivo.
/// </summary>
public sealed class LevelMeter : Control
{
    private float _shown;
    private readonly string _glyph;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BarColor { get; set; } = Theme.Accent;

    public LevelMeter(string title, string glyph)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Text = title; _glyph = glyph; Height = 34; BackColor = Theme.Side;
    }

    /// <summary>Nivel 0..1. Sube de inmediato y baja suave para que no parpadee.</summary>
    public void SetLevel(float v)
    {
        v = Math.Clamp(v, 0f, 1f);
        _shown = Math.Max(v, _shown * 0.9f);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // icono
        var box = new Rectangle(0, 3, 28, 28);
        using (var path = Rounded(box, 6)) using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
        using (var f = new Font("Segoe UI Symbol", 10)) TextRenderer.DrawText(g, _glyph, f, box, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // nombre y porcentaje
        using (var f = Theme.F(8.5f, FontStyle.Bold)) TextRenderer.DrawText(g, Text, f, new Point(38, 2), Color.White);
        using (var f = Theme.F(7.5f)) TextRenderer.DrawText(g, $"{_shown * 100:0}%", f, new Rectangle(Width - 40, 2, 40, 14), Theme.TextDim, TextFormatFlags.Right);

        // barra
        int x0 = 38, w = Width - x0 - 2, y = 22;
        using (var b = new SolidBrush(Color.FromArgb(60, 30, 30))) g.FillRectangle(b, x0, y, w, 5);
        using (var b = new SolidBrush(BarColor)) g.FillRectangle(b, x0, y, (int)(w * _shown), 5);
    }

    private static GraphicsPath Rounded(Rectangle r, int rad)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
        p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
        p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
        p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
        p.CloseFigure();
        return p;
    }
}
