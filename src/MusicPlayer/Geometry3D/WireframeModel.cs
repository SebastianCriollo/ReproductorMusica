using System.Numerics;
using MusicPlayer.Core;

namespace MusicPlayer.Geometry3D;

/// <summary>PERSONA 3. Modelo de alambre: vertices 3D y aristas que los unen.</summary>
public sealed class WireframeModel
{
    public Vector3[] Vertices { get; init; } = Array.Empty<Vector3>();
    public (int A, int B)[] Edges { get; init; } = Array.Empty<(int, int)>();

    /// <summary>Cubo de lado 2 centrado en el origen.</summary>
    public static WireframeModel Cube() => new()
    {
        Vertices = new Vector3[]
        {
            new(-1, -1, -1), new(1, -1, -1), new(1, 1, -1), new(-1, 1, -1),
            new(-1, -1,  1), new(1, -1,  1), new(1, 1,  1), new(-1, 1,  1),
        },
        Edges = new (int, int)[]
        {
            (0, 1), (1, 2), (2, 3), (3, 0),   // cara de atras
            (4, 5), (5, 6), (6, 7), (7, 4),   // cara de adelante
            (0, 4), (1, 5), (2, 6), (3, 7),   // aristas que las unen
        },
    };

    public void Draw(PixelCanvas canvas, Matrix4 transform, Camera camera, Color color)
    {
        // TODO Persona 3: transformar cada vertice con 'transform', proyectarlo con 'camera'
        // y dibujar cada arista con una Line (Bresenham).
        throw new NotImplementedException();
    }
}
