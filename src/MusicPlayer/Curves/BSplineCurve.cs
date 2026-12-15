using System.Numerics;

namespace MusicPlayer.Curves;

/// <summary>
/// PERSONA 3. B-Spline uniforme: cada tramo depende solo de (Degree + 1) puntos de control.
/// Es no anclada (nodos 0, 1, 2, ...): no pasa por el primer ni el ultimo punto de control.
/// Para cerrarla basta repetir al final los primeros Degree puntos.
/// </summary>
public sealed class BSplineCurve : Curve
{
    public int Degree { get; set; } = 3;

    /// <summary>Calcula Samples puntos de la curva. Con menos de Degree + 1 puntos de control no hay curva.</summary>
    public override List<Vector2> Evaluate()
    {
        var points = new List<Vector2>();
        int n = ControlPoints.Count;
        if (Degree < 1 || n < Degree + 1) return points;

        float[] knots = UniformKnots(n + Degree + 1);
        var basis = new float[knots.Length - 1];
        // La curva solo esta definida donde actuan Degree + 1 funciones base: [u_grado, u_n]
        float first = knots[Degree], last = knots[n];
        int count = Math.Max(2, Samples);
        for (int s = 0; s < count; s++)
        {
            float u = first + (last - first) * s / (count - 1);
            ComputeBasis(u, knots, basis);
            Vector2 p = Vector2.Zero;
            for (int i = 0; i < n; i++) p += basis[i] * ControlPoints[i];
            points.Add(p);
        }
        return points;
    }

    private static float[] UniformKnots(int count)
    {
        var knots = new float[count];
        for (int i = 0; i < count; i++) knots[i] = i;
        return knots;
    }

    /// <summary>
    /// Cox-de Boor resuelto por niveles: basis[i] pasa de N(i,0) a N(i,1) ... N(i,Degree).
    /// Es la misma formula recursiva, pero sin recalcular las funciones que se comparten.
    /// </summary>
    private void ComputeBasis(float u, float[] knots, float[] basis)
    {
        // Grado 0: vale 1 solo en el tramo que contiene a u. El final del dominio
        // se asigna al ultimo tramo valido porque los intervalos son semiabiertos.
        int lastSpan = ControlPoints.Count - 1;
        for (int i = 0; i < basis.Length; i++)
        {
            bool inside = u >= knots[i] && u < knots[i + 1];
            if (u >= knots[lastSpan + 1]) inside = i == lastSpan;
            basis[i] = inside ? 1 : 0;
        }

        for (int k = 1; k <= Degree; k++)
            for (int i = 0; i + k < basis.Length; i++)
                basis[i] = Ratio(u - knots[i], knots[i + k] - knots[i]) * basis[i]
                    + Ratio(knots[i + k + 1] - u, knots[i + k + 1] - knots[i + 1]) * basis[i + 1];
    }

    /// <summary>Convencion de Cox-de Boor: 0/0 = 0 (ocurre si hay nodos repetidos).</summary>
    private static float Ratio(float numerator, float denominator) =>
        denominator == 0 ? 0 : numerator / denominator;
}
