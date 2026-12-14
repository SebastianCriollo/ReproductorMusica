using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>
/// PERSONA 2. Relleno por inundacion: pinta la region conectada (4 vecinos) que tiene el
/// mismo color que el pixel semilla.
/// </summary>
public sealed class FloodFill
{
    public Color FillColor { get; set; }

    public FloodFill(Color fillColor) => FillColor = fillColor;

    /// <summary>Version ITERATIVA con Stack o Queue: la recursiva desborda la pila en regiones grandes.</summary>
    public void Fill(PixelCanvas canvas, int x, int y)
    {
        Rectangle bounds = Rectangle.Intersect(canvas.Viewport,
            new Rectangle(0, 0, canvas.Width, canvas.Height));
        if (!bounds.Contains(x, y)) return;
        int target = canvas.GetPixel(x, y).ToArgb();
        if (target == FillColor.ToArgb()) return;
        var pending = new Stack<Point>();
        Enqueue(x, y);
        while (pending.Count > 0)
        {
            Point p = pending.Pop();
            Enqueue(p.X - 1, p.Y); Enqueue(p.X + 1, p.Y);
            Enqueue(p.X, p.Y - 1); Enqueue(p.X, p.Y + 1);
        }

        void Enqueue(int px, int py)
        {
            if (!bounds.Contains(px, py) || canvas.GetPixel(px, py).ToArgb() != target) return;
            // Marcar al apilar evita visitar varias veces el mismo pixel.
            canvas.SetPixel(px, py, FillColor);
            pending.Push(new Point(px, py));
        }
    }
}
