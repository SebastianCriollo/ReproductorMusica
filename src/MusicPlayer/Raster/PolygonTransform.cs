using System.Numerics;
using MusicPlayer.Geometry3D;

namespace MusicPlayer.Raster;

/// <summary>Aplica escala, rotacion y traslacion, en ese orden, a vertices locales con Matrix3.</summary>
public sealed class PolygonTransform
{
    public Polygon Apply(Polygon source, Vector2 position, Vector2 scale, float radians)
    {
        var result = new Polygon { Color = source.Color };
        // Se lee de derecha a izquierda: primero escala, despues rota y por ultimo traslada.
        Matrix3 matrix = Matrix3.Translation(position.X, position.Y)
            * Matrix3.Rotation(radians) * Matrix3.Scale(scale.X, scale.Y);
        foreach (Vector2 point in source.Vertices) result.Vertices.Add(matrix.Transform(point));
        return result;
    }
}
