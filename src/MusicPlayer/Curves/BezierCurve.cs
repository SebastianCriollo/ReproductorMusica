using System.Numerics;

namespace MusicPlayer.Curves;

/// <summary>PERSONA 3. Curva de Bezier de grado n = (puntos de control - 1).</summary>
public sealed class BezierCurve : Curve
{
    /// <summary>Calcula Samples puntos repartidos de t = 0 a t = 1 (minimo 2: los extremos).</summary>
    public override List<Vector2> Evaluate()
    {
        var points = new List<Vector2>();
        if (ControlPoints.Count == 0) return points;

        int count = Math.Max(2, Samples);
        var work = new Vector2[ControlPoints.Count];   // copia de trabajo, se reutiliza en cada t
        for (int i = 0; i < count; i++)
            points.Add(DeCasteljau(i / (float)(count - 1), work));
        return points;
    }

    /// <summary>
    /// De Casteljau: en cada nivel se interpola entre puntos vecinos y queda uno menos.
    /// Cuando solo queda un punto, ese es el punto de la curva para el parametro t.
    /// </summary>
    private Vector2 DeCasteljau(float t, Vector2[] work)
    {
        ControlPoints.CopyTo(work);   // los puntos de control originales no se tocan
        for (int last = work.Length - 1; last > 0; last--)
            for (int i = 0; i < last; i++)
                work[i] = (1 - t) * work[i] + t * work[i + 1];
        return work[0];
    }
}
