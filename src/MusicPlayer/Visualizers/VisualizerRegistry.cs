using MusicPlayer.Core;

namespace MusicPlayer.Visualizers;

/// <summary>Para agregar un efecto nuevo: crear la clase IVisualizer y agregar UNA linea aqui.</summary>
public static class VisualizerRegistry
{
    public static List<IVisualizer> CreateAll() => new()
    {
        new WaveformVisualizer(),
        // new SpectrumBarsVisualizer(),   // Persona B
        // new BezierVisualizer(),         // Persona C
        // new WireframeVisualizer(),      // Persona C
    };
}
