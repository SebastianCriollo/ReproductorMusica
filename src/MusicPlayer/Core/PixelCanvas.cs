using System.Drawing.Imaging;

namespace MusicPlayer.Core;

/// <summary>
/// Framebuffer propio. TODOS los algoritmos dibujan aqui pixel a pixel (SetPixel).
/// Prohibido usar Graphics.DrawLine / DrawEllipse etc. (restriccion del enunciado).
/// </summary>
public sealed class PixelCanvas
{
    public int Width { get; }
    public int Height { get; }
    public int[] Pixels { get; }
    /// <summary>Ventana de recorte activa (Cohen-Sutherland la usa para limitar el area).</summary>
    public Rectangle Viewport { get; set; }

    public PixelCanvas(int width, int height)
    {
        Width = width; Height = height;
        Pixels = new int[width * height];
        Viewport = new Rectangle(0, 0, width, height);
    }

    public void Clear(Color c) => Array.Fill(Pixels, c.ToArgb());

    public void SetPixel(int x, int y, Color c)
    {
        if (x < Viewport.Left || x >= Viewport.Right || y < Viewport.Top || y >= Viewport.Bottom) return;
        Pixels[y * Width + x] = c.ToArgb();
    }

    public Color GetPixel(int x, int y) => Color.FromArgb(Pixels[y * Width + x]);

    public Bitmap ToBitmap()
    {
        var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, bmp.PixelFormat);
        System.Runtime.InteropServices.Marshal.Copy(Pixels, 0, data.Scan0, Pixels.Length);
        bmp.UnlockBits(data);
        return bmp;
    }
}
