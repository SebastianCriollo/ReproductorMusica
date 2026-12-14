using MusicPlayer.Core;

namespace MusicPlayer.Raster;

public enum LineAlgorithm { Dda, Bresenham }

/// <summary>PERSONA 2. Segmento de recta dibujado con DDA o Bresenham (ya implementados).</summary>
public sealed class Line : Shape
{
    public Point Start { get; set; }
    public Point End { get; set; }
    public LineAlgorithm Algorithm { get; set; } = LineAlgorithm.Bresenham;

    public Line() { }

    public Line(Point start, Point end, Color color)
    {
        Start = start;
        End = end;
        Color = color;
    }

    public override void Draw(PixelCanvas canvas)
    {
        if (Algorithm == LineAlgorithm.Dda)
            DrawDda(canvas);
        else
            DrawBresenham(canvas);
    }

    /// <summary>DDA: avanza en el eje mas largo de a 1 pixel y en el otro de a una fraccion (pendiente).</summary>
    private void DrawDda(PixelCanvas canvas)
    {
        int dx = End.X - Start.X;
        int dy = End.Y - Start.Y;
        int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (steps == 0)
        {
            canvas.SetPixel(Start.X, Start.Y, Color);
            return;
        }

        float xInc = dx / (float)steps;
        float yInc = dy / (float)steps;
        float x = Start.X;
        float y = Start.Y;
        for (int i = 0; i <= steps; i++)
        {
            canvas.SetPixel((int)MathF.Round(x), (int)MathF.Round(y), Color);
            x += xInc;
            y += yInc;
        }
    }

    /// <summary>Bresenham: solo enteros; el error acumulado decide cuando moverse en el otro eje.</summary>
    private void DrawBresenham(PixelCanvas canvas)
    {
        int x0 = Start.X, y0 = Start.Y, x1 = End.X, y1 = End.Y;
        int dx = Math.Abs(x1 - x0);
        int dy = -Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            canvas.SetPixel(x0, y0, Color);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
}
