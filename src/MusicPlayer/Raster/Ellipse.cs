using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>PERSONA 2. Elipse con el algoritmo del punto medio (dos regiones, simetria de 4 cuadrantes).</summary>
public sealed class Ellipse : Shape
{
    public Point Center { get; set; }
    public int RadiusX { get; set; }
    public int RadiusY { get; set; }

    public Ellipse() { }

    public Ellipse(Point center, int radiusX, int radiusY, Color color)
    {
        Center = center;
        RadiusX = radiusX;
        RadiusY = radiusY;
        Color = color;
    }

    public override void Draw(PixelCanvas canvas)
    {
        if (RadiusX < 0 || RadiusY < 0) return;
        if (RadiusX == 0 || RadiusY == 0)
        {
            new Line(new Point(Center.X - RadiusX, Center.Y - RadiusY),
                new Point(Center.X + RadiusX, Center.Y + RadiusY), Color).Draw(canvas);
            return;
        }

        double rx2 = (double)RadiusX * RadiusX, ry2 = (double)RadiusY * RadiusY;
        int x = 0, y = RadiusY;
        double dx = 0, dy = 2 * rx2 * y;
        double decision = ry2 - rx2 * y + 0.25 * rx2;
        // Region 1: avance principal en X hasta que la pendiente alcanza -1.
        while (dx < dy)
        {
            Plot();
            x++; dx += 2 * ry2;
            if (decision < 0) decision += dx + ry2;
            else { y--; dy -= 2 * rx2; decision += dx - dy + ry2; }
        }
        decision = ry2 * (x + 0.5) * (x + 0.5) + rx2 * (y - 1.0) * (y - 1.0) - rx2 * ry2;
        // Region 2: avance principal en Y hasta el eje horizontal.
        while (y >= 0)
        {
            Plot();
            y--; dy -= 2 * rx2;
            if (decision > 0) decision += rx2 - dy;
            else { x++; dx += 2 * ry2; decision += dx - dy + rx2; }
        }

        // En elipses muy planas, completar las puntas que el avance en Y salta.
        y = 0;
        for (; x <= RadiusX; x++) Plot();

        void Plot()
        {
            canvas.SetPixel(Center.X + x, Center.Y + y, Color);
            canvas.SetPixel(Center.X - x, Center.Y + y, Color);
            canvas.SetPixel(Center.X + x, Center.Y - y, Color);
            canvas.SetPixel(Center.X - x, Center.Y - y, Color);
        }
    }
}
