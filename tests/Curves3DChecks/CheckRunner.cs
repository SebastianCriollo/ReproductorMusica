using System.Numerics;

namespace Curves3DChecks;

/// <summary>Ejecuta cada comprobación, informa su resultado y cuenta los fallos.</summary>
public sealed class CheckRunner
{
    private int _passed, _failed;

    public void Section(string name) => Console.WriteLine($"\n== {name}");

    public void Run(string name, Action check)
    {
        try
        {
            check();
            _passed++;
            Console.WriteLine($"  OK     {name}");
        }
        catch (Exception e)
        {
            _failed++;
            Console.WriteLine($"  FALLO  {name}: {e.GetType().Name}: {e.Message}");
        }
    }

    /// <summary>Muestra el total y devuelve el código de salida (0 = todo correcto).</summary>
    public int Finish()
    {
        Console.WriteLine($"\nComprobaciones correctas: {_passed}. Fallos: {_failed}.");
        return _failed == 0 ? 0 : 1;
    }

    public static void True(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Near(float expected, float actual, float tolerance = 1e-4f) =>
        True(MathF.Abs(expected - actual) <= tolerance, $"se esperaba {expected} y se obtuvo {actual}");

    // Vector2.Distance con NaN da NaN y la comparación falla, así que también detecta valores no finitos.
    public static void Near(Vector2 expected, Vector2 actual, float tolerance = 1e-4f) =>
        True(Vector2.Distance(expected, actual) <= tolerance, $"se esperaba {expected} y se obtuvo {actual}");

    public static void Near(Vector3 expected, Vector3 actual, float tolerance = 1e-4f) =>
        True(Vector3.Distance(expected, actual) <= tolerance, $"se esperaba {expected} y se obtuvo {actual}");
}
