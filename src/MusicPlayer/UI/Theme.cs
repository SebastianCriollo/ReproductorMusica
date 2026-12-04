using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

/// <summary>Colores y fuentes tomados del diseno de Figma (DreamMusic).</summary>
public static class Theme
{
    public static readonly Color Side = Color.FromArgb(18, 18, 18);
    public static readonly Color Card = Color.FromArgb(112, 0, 0);
    public static readonly Color Accent = Color.FromArgb(240, 64, 64);
    public static readonly Color Selected = Color.FromArgb(100, 0, 0);
    public static readonly Color TextDim = Color.FromArgb(170, 170, 170);
    public static readonly Color GradTop = Color.FromArgb(92, 0, 0);
    public static readonly Color GradBottom = Color.FromArgb(20, 8, 8);
    public static Font F(float size, FontStyle s = FontStyle.Regular) => new("Segoe UI", size, s);

    /// <summary>Duracion como m:ss.</summary>
    public static string Time(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    /// <summary>Rectangulo con esquinas redondeadas de radio 'rad'.</summary>
    public static GraphicsPath Rounded(Rectangle r, int rad)
    {
        rad = Math.Max(1, Math.Min(rad, Math.Min(r.Width, r.Height) / 2));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
        p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
        p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
        p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
        p.CloseFigure();
        return p;
    }
}
