using System.Numerics;

namespace MusicPlayer.Clipping;

/// <summary>PERSONA C. Cohen-Sutherland (lineas) y Sutherland-Hodgman (poligonos).</summary>
public static class Clipper
{
    public static bool CohenSutherland(ref float x0, ref float y0, ref float x1, ref float y1, RectangleF window) => throw new NotImplementedException();
    public static List<Vector2> SutherlandHodgman(IReadOnlyList<Vector2> polygon, RectangleF window) => throw new NotImplementedException();
}
