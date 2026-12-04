using MusicPlayer.Core;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>Ejemplo funcional: forma de onda con Bresenham. Copiar este patron para los demas efectos.</summary>
public sealed class WaveformVisualizer : IVisualizer
{
    public string Name => "Forma de onda";

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings s, double dt)
    {
        canvas.Clear(s.Background);
        var w = audio.Waveform;
        if (w.Length < 2) return;
        int mid = canvas.Height / 2, prevX = 0, prevY = mid;
        for (int i = 0; i < canvas.Width; i++)
        {
            float v = w[i * w.Length / canvas.Width];
            int y = mid - (int)(v * mid * 0.9f);
            if (i > 0) LineDrawer.Bresenham(canvas, prevX, prevY, i, y, s.Primary);
            prevX = i; prevY = y;
        }
    }
}
