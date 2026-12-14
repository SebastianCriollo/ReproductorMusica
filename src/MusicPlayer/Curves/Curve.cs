using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Raster;

namespace MusicPlayer.Curves;

/// <summary>
/// Curva definida por puntos de control. Hereda de Shape, asi que tambien se dibuja con Draw().
/// Cada curva concreta solo implementa Evaluate() (la matematica); el dibujo es comun a todas.
/// </summary>
public abstract class Curve : Shape
{
    public List<Vector2> ControlPoints { get; } = new();
    /// <summary>Cuantos puntos se calculan sobre la curva (mas = mas suave).</summary>
    public int Samples { get; set; } = 100;

    /// <summary>Devuelve los puntos de la curva, de t = 0 a t = 1.</summary>
    public abstract List<Vector2> Evaluate();

    /// <summary>Une los puntos calculados con segmentos de Bresenham.</summary>
    public override void Draw(PixelCanvas canvas)
    {
        var points = Evaluate();
        var segment = new Line { Color = Color };
        for (int i = 1; i < points.Count; i++)
        {
            segment.Start = new Point((int)points[i - 1].X, (int)points[i - 1].Y);
            segment.End = new Point((int)points[i].X, (int)points[i].Y);
            segment.Draw(canvas);
        }
    }
}
