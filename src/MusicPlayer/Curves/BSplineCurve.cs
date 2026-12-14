using System.Numerics;

namespace MusicPlayer.Curves;

/// <summary>PERSONA 3. B-Spline uniforme: cada tramo depende solo de (Degree + 1) puntos de control.</summary>
public sealed class BSplineCurve : Curve
{
    public int Degree { get; set; } = 3;

    public override List<Vector2> Evaluate()
    {
        // TODO Persona 3: vector de nodos uniforme y funciones base con la recursion de Cox-de Boor.
        throw new NotImplementedException();
    }
}
