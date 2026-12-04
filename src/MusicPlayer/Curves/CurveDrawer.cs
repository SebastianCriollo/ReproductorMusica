using System.Numerics;

namespace MusicPlayer.Curves;

/// <summary>PERSONA C. Bezier (De Casteljau o Bernstein) y B-Spline (Cox-de Boor). Devuelven puntos; se dibujan uniendo con Bresenham.</summary>
public static class CurveDrawer
{
    public static List<Vector2> Bezier(IReadOnlyList<Vector2> control, int samples) => throw new NotImplementedException();
    public static List<Vector2> BSpline(IReadOnlyList<Vector2> control, int degree, int samples) => throw new NotImplementedException();
}
