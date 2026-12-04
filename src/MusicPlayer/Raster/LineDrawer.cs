using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>PERSONA B. DDA y Bresenham.</summary>
public static class LineDrawer
{
    public static void Dda(PixelCanvas c, int x0, int y0, int x1, int y1, Color color)
    {
        int dx = x1 - x0, dy = y1 - y0;
        int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (steps == 0) { c.SetPixel(x0, y0, color); return; }
        float xi = dx / (float)steps, yi = dy / (float)steps, x = x0, y = y0;
        for (int i = 0; i <= steps; i++) { c.SetPixel((int)MathF.Round(x), (int)MathF.Round(y), color); x += xi; y += yi; }
    }

    public static void Bresenham(PixelCanvas c, int x0, int y0, int x1, int y1, Color color)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            c.SetPixel(x0, y0, color);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
}
