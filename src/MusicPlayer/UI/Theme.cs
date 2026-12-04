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
}
