namespace MusicPlayer.Core;

/// <summary>Cada efecto visual implementa esta interfaz. La UI los lista en un ComboBox.</summary>
public interface IVisualizer
{
    string Name { get; }
    /// <param name="dt">Segundos desde el ultimo frame.</param>
    void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings settings, double dt);
}

public sealed class VisualSettings
{
    public Color Primary { get; set; } = Color.FromArgb(29, 185, 84);
    public Color Secondary { get; set; } = Color.FromArgb(120, 80, 255);
    public Color Background { get; set; } = Color.FromArgb(18, 18, 18);
}
