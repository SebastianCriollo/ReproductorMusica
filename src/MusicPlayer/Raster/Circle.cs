using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>PERSONA 2. Circulo con el algoritmo del punto medio (simetria de 8 octantes).</summary>
public sealed class Circle : Shape
{
    public Point Center { get; set; }
    public int Radius { get; set; }

    public Circle() { }

    public Circle(Point center, int radius, Color color)
    {
        Center = center;
        Radius = radius;
        Color = color;
    }

    public override void Draw(PixelCanvas canvas)
    {
        if (Radius < 0) return;
        int x = 0, y = Radius;
        long decision = 1L - Radius;
        while (x <= y)
        {
            Plot(x, y); Plot(y, x);
            Plot(-x, y); Plot(-y, x);
            Plot(x, -y); Plot(y, -x);
            Plot(-x, -y); Plot(-y, -x);
            x++;
            if (decision < 0) decision += 2L * x + 1;
            else { y--; decision += 2L * (x - y) + 1; }
        }

        void Plot(int dx, int dy) => canvas.SetPixel(Center.X + dx, Center.Y + dy, Color);
    }
}
