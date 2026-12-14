using MusicPlayer.Core;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>Ejemplo funcional: forma de onda unida con segmentos de Bresenham. Copiar este patron para los demas efectos.</summary>
public sealed class WaveformVisualizer : IVisualizer
{
    public string Name => "Forma de onda";

    // Se reutiliza el mismo objeto Line en cada segmento para no crear miles de objetos por frame
    private readonly Line _segment = new();

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings s, double dt)
    {
        canvas.Clear(s.Background);
        var wave = audio.Waveform;
        if (wave.Length < 2) return;

        _segment.Color = s.Primary;
        int mid = canvas.Height / 2;
        var prev = new Point(0, mid);
        for (int x = 0; x < canvas.Width; x++)
        {
            float v = wave[x * wave.Length / canvas.Width];
            var current = new Point(x, mid - (int)(v * mid * 0.9f));
            if (x > 0)
            {
                _segment.Start = prev;
                _segment.End = current;
                _segment.Draw(canvas);
            }
            prev = current;
        }
    }
}
