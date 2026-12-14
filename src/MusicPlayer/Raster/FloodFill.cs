using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>
/// PERSONA 2. Relleno por inundacion: pinta la region conectada (4 vecinos) que tiene el
/// mismo color que el pixel semilla.
/// </summary>
public sealed class FloodFill
{
    public Color FillColor { get; set; }

    public FloodFill(Color fillColor) => FillColor = fillColor;

    /// <summary>Version ITERATIVA con Stack o Queue: la recursiva desborda la pila en regiones grandes.</summary>
    public void Fill(PixelCanvas canvas, int x, int y)
    {
        // TODO Persona 2: guardar el color objetivo, apilar (x, y) y mientras la pila no este vacia
        // sacar un punto, pintarlo si tiene el color objetivo y apilar sus 4 vecinos.
        throw new NotImplementedException();
    }
}
