using MusicPlayer.Core;
using MusicPlayer.Raster;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

var canvas = new PixelCanvas(81, 81);
bool White(int x, int y) => canvas.GetPixel(x, y).ToArgb() == Color.White.ToArgb();
foreach (int radius in new[] { 0, 1, 2, 8, 20 })
{
    canvas.Clear(Color.Black);
    new Circle(new Point(40, 40), radius, Color.White).Draw(canvas);
    Check(White(40 + radius, 40) && White(40, 40 - radius), "Extremos del circulo");
    for (int y = 0; y < 81; y++)
        for (int x = 0; x < 81; x++)
            if (White(x, y))
            {
                Check(White(80 - x, y) && White(y, x), "Simetria de ocho octantes");
                Check(Math.Abs(Math.Sqrt((x - 40) * (x - 40) + (y - 40) * (y - 40)) - radius) <= 0.75,
                    "Error radial menor a un pixel");
            }
}
foreach (var (rx, ry) in new[] { (0, 0), (0, 8), (9, 0), (1, 20), (20, 1), (8, 15), (15, 8) })
{
    canvas.Clear(Color.Black);
    new Ellipse(new Point(40, 40), rx, ry, Color.White).Draw(canvas);
    Check(White(40 + rx, 40) && White(40, 40 + ry), "Extremos de la elipse");
    for (int y = 0; y < 81; y++)
        for (int x = 0; x < 81; x++)
            if (White(x, y)) Check(White(80 - x, y) && White(x, 80 - y), "Simetria de la elipse");
}
Console.WriteLine("OK: punto medio, extremos, radios degenerados y simetrias.");
