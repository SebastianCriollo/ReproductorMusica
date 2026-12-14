using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>
/// Clase base de todas las figuras (POO: herencia + polimorfismo).
/// Cada figura sabe dibujarse a si misma pixel a pixel sobre el PixelCanvas.
/// Un visualizador puede guardar una List&lt;Shape&gt; y llamar Draw() sin saber que figura es.
/// </summary>
public abstract class Shape
{
    public Color Color { get; set; } = Color.White;

    public abstract void Draw(PixelCanvas canvas);
}
