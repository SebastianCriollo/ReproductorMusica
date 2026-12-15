namespace MusicPlayer.Visualizers;

/// <summary>PERSONA 3. Mezcla lineal de colores para degradados y atenuacion hacia el fondo.</summary>
internal static class ColorMix
{
    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
}
