using MusicPlayer.Core;

namespace MusicPlayer.Visualizers;

/// <summary>Para agregar un efecto nuevo: crear la clase IVisualizer y agregar UNA linea aqui.</summary>
public static class VisualizerRegistry
{
    public static List<IVisualizer> CreateAll() => new()
    {
        new WaveformVisualizer(),
        // new SpectrumBarsVisualizer(),   // Persona 2
        // new BezierVisualizer(),         // Persona 3
        // new WireframeVisualizer(),      // Persona 3
    };
}
