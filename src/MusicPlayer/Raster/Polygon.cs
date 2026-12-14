using System.Numerics;
using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>
/// PERSONA 2. Poligono cerrado: une cada vertice con el siguiente usando Line (composicion).
/// Los vertices son Vector2 para poder transformarlos (Matrix3) y recortarlos (ClipWindow).
/// </summary>
public sealed class Polygon : Shape
{
    public List<Vector2> Vertices { get; } = new();

    public Polygon() { }

    public Polygon(IEnumerable<Vector2> vertices, Color color)
    {
        Vertices.AddRange(vertices);
        Color = color;
    }

    /// <summary>Poligono regular de n lados (util para efectos que giran o pulsan con el audio).</summary>
    public static Polygon Regular(Vector2 center, float radius, int sides, float rotation, Color color)
    {
        var p = new Polygon { Color = color };
        for (int i = 0; i < sides; i++)
        {
            float a = rotation + i * 2 * MathF.PI / sides;
            p.Vertices.Add(new Vector2(center.X + radius * MathF.Cos(a), center.Y + radius * MathF.Sin(a)));
        }
        return p;
    }

    public override void Draw(PixelCanvas canvas)
    {
        var edge = new Line { Color = Color };
        for (int i = 0; i < Vertices.Count; i++)
        {
            Vector2 a = Vertices[i], b = Vertices[(i + 1) % Vertices.Count];
            edge.Start = new Point((int)MathF.Round(a.X), (int)MathF.Round(a.Y));
            edge.End = new Point((int)MathF.Round(b.X), (int)MathF.Round(b.Y));
            edge.Draw(canvas);
        }
    }
}
