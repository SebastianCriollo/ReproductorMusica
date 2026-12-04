using MusicPlayer.Core;

namespace MusicPlayer.Raster;

/// <summary>PERSONA B. Punto medio para circulo y elipse + Flood Fill.</summary>
public static class ShapeDrawer
{
    public static void MidpointCircle(PixelCanvas c, int cx, int cy, int r, Color color) => throw new NotImplementedException();
    public static void MidpointEllipse(PixelCanvas c, int cx, int cy, int rx, int ry, Color color) => throw new NotImplementedException();
    /// <summary>Version iterativa con pila/cola (NO recursiva: se desborda la pila).</summary>
    public static void FloodFill(PixelCanvas c, int x, int y, Color fill) => throw new NotImplementedException();
}
