using System.Numerics;

namespace MusicPlayer.Curves;

/// <summary>PERSONA 3. Curva de Bezier de grado n = (puntos de control - 1).</summary>
public sealed class BezierCurve : Curve
{
    public override List<Vector2> Evaluate()
    {
        // TODO Persona 3: para cada t en [0, 1] (Samples pasos) calcular el punto con
        // De Casteljau (interpolaciones lineales repetidas) o con los polinomios de Bernstein.
        throw new NotImplementedException();
    }
}
