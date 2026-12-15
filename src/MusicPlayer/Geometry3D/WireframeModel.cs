using System.Numerics;
using MusicPlayer.Clipping;
using MusicPlayer.Core;
using MusicPlayer.Raster;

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
            (0, 1), (1, 2), (2, 3), (3, 0),   // cara cercana (z = -1, del lado de la camara)
            (4, 5), (5, 6), (6, 7), (7, 4),   // cara lejana (z = 1)
            (0, 4), (1, 5), (2, 6), (3, 7),   // aristas que las unen
        },
    };

    /// <summary>Dibuja el modelo con un solo color.</summary>
    public void Draw(PixelCanvas canvas, Matrix4 transform, Camera camera, Color color) =>
        Draw(canvas, transform, camera, _ => color);

    /// <summary>
    /// Transforma los vertices, corta cada arista con el plano cercano, la proyecta, la recorta
    /// al area visible y la dibuja con Bresenham. El color depende de la Z media de la arista.
    /// </summary>
    public void Draw(PixelCanvas canvas, Matrix4 transform, Camera camera, Func<float, Color> colorAtDepth)
    {
        // Copia transformada: los vertices originales no cambian y el error no se acumula entre frames
        Vector3[] world = Array.ConvertAll(Vertices, transform.Transform);

        // El ultimo pixel visible es Right - 1 / Bottom - 1
        Rectangle area = Rectangle.Intersect(canvas.Viewport, new Rectangle(0, 0, canvas.Width, canvas.Height));
        if (area.Width <= 0 || area.Height <= 0) return;
        var window = new ClipWindow(new RectangleF(area.X, area.Y, area.Width - 1, area.Height - 1));

        var segment = new Line();
        foreach (var (i, j) in Edges)
        {
            Vector3 a = world[i], b = world[j];
            if (!camera.ClipNear(ref a, ref b)) continue;

            Vector2 start = camera.Project(a, canvas.Width, canvas.Height);
            Vector2 end = camera.Project(b, canvas.Width, canvas.Height);
            if (!window.ClipLine(ref start, ref end)) continue;

            segment.Start = new Point((int)MathF.Round(start.X), (int)MathF.Round(start.Y));
            segment.End = new Point((int)MathF.Round(end.X), (int)MathF.Round(end.Y));
            segment.Color = colorAtDepth((a.Z + b.Z) / 2);
            segment.Draw(canvas);
        }
    }
}
