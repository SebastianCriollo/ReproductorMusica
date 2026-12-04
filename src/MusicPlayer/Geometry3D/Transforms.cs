using System.Numerics;

namespace MusicPlayer.Geometry3D;

/// <summary>
/// PERSONA C. Matrices 3x3 homogeneas (2D) y 4x4 (3D) PROPIAS: traslacion, escala, rotacion, + proyeccion en perspectiva.
/// No usar System.Numerics.Matrix4x4 (implementar la multiplicacion a mano).
/// </summary>
public static class Transforms
{
    public static Vector2 Project(Vector3 p, float distance) => throw new NotImplementedException();
}

public sealed class WireframeModel
{
    public Vector3[] Vertices { get; init; } = Array.Empty<Vector3>();
    public (int A, int B)[] Edges { get; init; } = Array.Empty<(int, int)>();
}
