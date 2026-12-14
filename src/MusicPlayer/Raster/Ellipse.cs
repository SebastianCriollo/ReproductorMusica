using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>PERSONA 2. Elipse con el algoritmo del punto medio (dos regiones, simetria de 4 cuadrantes).</summary>
public sealed class Ellipse : Shape
{
    public Point Center { get; set; }
    public int RadiusX { get; set; }
    public int RadiusY { get; set; }

    public Ellipse() { }

    public Ellipse(Point center, int radiusX, int radiusY, Color color)
    {
        Center = center;
        RadiusX = radiusX;
        RadiusY = radiusY;
        Color = color;
    }

    public override void Draw(PixelCanvas canvas)
    {
        // TODO Persona 2: punto medio. Region 1 (pendiente > -1) y region 2, reflejando en 4 cuadrantes.
        throw new NotImplementedException();
    }
}
