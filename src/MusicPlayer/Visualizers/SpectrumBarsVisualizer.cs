using MusicPlayer.Core;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>Una barra por banda FFT; relleno propio mediante segmentos verticales.</summary>
public sealed class SpectrumBarsVisualizer : IVisualizer
{
    public string Name => "Barras de espectro";
    private readonly Line _column = new();

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings settings, double dt)
    {
        canvas.Clear(settings.Background);
        int count = audio.Bands.Length;
        if (count == 0 || canvas.Width <= 0 || canvas.Height <= 0) return;
        int baseline = canvas.Height - 1;
        for (int i = 0; i < count; i++)
        {
            float value = audio.Bands[i];
            value = float.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
            int height = (int)MathF.Round(value * canvas.Height * 0.9f);
            if (height == 0) continue;
            int left = (int)((long)i * canvas.Width / count);
            int right = (int)((long)(i + 1) * canvas.Width / count);
            if (right - left > 2) right--; // Separacion sin perder barras de un pixel.
            float t = count == 1 ? 0 : i / (float)(count - 1);
            _column.Color = Color.FromArgb(
                (int)(settings.Primary.R * (1 - t) + settings.Secondary.R * t),
                (int)(settings.Primary.G * (1 - t) + settings.Secondary.G * t),
                (int)(settings.Primary.B * (1 - t) + settings.Secondary.B * t));
            for (int x = left; x < right; x++)
            {
                _column.Start = new Point(x, baseline);
                _column.End = new Point(x, baseline - height + 1);
                _column.Draw(canvas);
            }
        }
    }
}
