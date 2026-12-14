using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>PERSONA 2. Circulo con el algoritmo del punto medio (simetria de 8 octantes).</summary>
public sealed class Circle : Shape
{
    public Point Center { get; set; }
    public int Radius { get; set; }

    public Circle() { }

    public Circle(Point center, int radius, Color color)
    {
        Center = center;
        Radius = radius;
        Color = color;
    }

    public override void Draw(PixelCanvas canvas)
    {
        // TODO Persona 2: punto medio. Calcular un octante y reflejar los 8 puntos simetricos.
        throw new NotImplementedException();
    }
}
