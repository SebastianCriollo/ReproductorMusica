namespace MusicPlayer.UI;

/// <summary>Paletas predefinidas para la personalizacion de colores.</summary>
public sealed record Palette(string Name, Color Primary, Color Secondary, Color Background)
{
    public static readonly Palette[] All =
    {
        new("Dream",   Color.FromArgb(240, 64, 64),  Color.FromArgb(255, 170, 60),  Color.FromArgb(14, 6, 6)),
        new("Neon",    Color.FromArgb(29, 185, 84),  Color.FromArgb(120, 80, 255),  Color.FromArgb(10, 10, 16)),
        new("Oceano",  Color.FromArgb(70, 160, 255), Color.FromArgb(0, 230, 200),   Color.FromArgb(4, 12, 24)),
        new("Synth",   Color.FromArgb(255, 80, 200), Color.FromArgb(80, 220, 255),  Color.FromArgb(18, 6, 28)),
        new("Fuego",   Color.FromArgb(255, 200, 40), Color.FromArgb(255, 60, 20),   Color.FromArgb(20, 8, 0)),
        new("Mono",    Color.White,                  Color.FromArgb(140, 140, 140), Color.Black),
    };
}
