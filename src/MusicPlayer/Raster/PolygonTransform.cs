using System.Numerics;
using MusicPlayer.Geometry3D;

namespace MusicPlayer.Raster;

/// <summary>Aplica escala, rotacion y traslacion, en ese orden, a vertices locales.</summary>
public sealed class PolygonTransform
{
    public static bool Matrix3Available { get; } = ProbeMatrix3();

    public Polygon Apply(Polygon source, Vector2 position, Vector2 scale, float radians)
    {
        var result = new Polygon { Color = source.Color };
        if (Matrix3Available)
        {
            Matrix3 matrix = Matrix3.Translation(position.X, position.Y)
                * Matrix3.Rotation(radians) * Matrix3.Scale(scale.X, scale.Y);
            foreach (Vector2 point in source.Vertices) result.Vertices.Add(matrix.Transform(point));
        }
        else
        {
            // Alternativa temporal permitida por README mientras Persona 3 completa Matrix3.
            float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
            foreach (Vector2 point in source.Vertices)
            {
                float x = point.X * scale.X, y = point.Y * scale.Y;
                result.Vertices.Add(new Vector2(cos * x - sin * y, sin * x + cos * y) + position);
            }
        }
        return result;
    }

    private static bool ProbeMatrix3()
    {
        try
        {
            _ = (Matrix3.Translation(0, 0) * Matrix3.Rotation(0) * Matrix3.Scale(1, 1)).Transform(Vector2.Zero);
            return true;
        }
        catch (NotImplementedException) { return false; }
    }
}
