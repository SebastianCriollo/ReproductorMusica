using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Curves;
using static Curves3DChecks.CheckRunner;

namespace Curves3DChecks;

/// <summary>Evaluación y dibujo de las curvas de Bézier y B-Spline.</summary>
public static class CurveChecks
{
    public static void Run(CheckRunner runner)
    {
        RunBezier(runner);
        RunBSpline(runner);
    }

    private static void RunBezier(CheckRunner runner)
    {
        runner.Section("BezierCurve (De Casteljau)");
        // Con 5 muestras los parámetros son exactamente t = 0, 0.25, 0.5, 0.75 y 1.
        runner.Run("Curva lineal", () => Points(Bezier(5, new(0, 0), new(8, 4)),
            new(0, 0), new(2, 1), new(4, 2), new(6, 3), new(8, 4)));
        runner.Run("Curva cuadrática calculada a mano", () => Points(Bezier(5, new(0, 0), new(4, 8), new(8, 0)),
            new(0, 0), new(2, 3), new(4, 4), new(6, 3), new(8, 0)));
        runner.Run("Curva cúbica calculada a mano", () => Points(Bezier(5, new(0, 0), new(0, 8), new(8, 8), new(8, 0)),
            new(0, 0), new(1.25f, 4.5f), new(4, 6), new(6.75f, 4.5f), new(8, 0)));
        runner.Run("Grado 6 coincide con los polinomios de Bernstein", () =>
        {
            Vector2[] control = { new(0, 0), new(3, 9), new(5, -4), new(8, 7), new(11, 2), new(13, -6), new(16, 5) };
            List<Vector2> actual = Bezier(21, control).Evaluate();
            for (int s = 0; s <= 20; s++) Near(Bernstein(control, s / 20f), actual[s], 1e-3f);
        });
        runner.Run("Devuelve tantos puntos como Samples", () =>
            True(Bezier(37, new(0, 0), new(1, 1)).Evaluate().Count == 37, "cantidad de puntos"));
        runner.Run("Puntos repetidos producen un único lugar", () =>
        {
            foreach (Vector2 p in Bezier(9, new(5, 5), new(5, 5), new(5, 5)).Evaluate()) Near(new Vector2(5, 5), p);
        });
        runner.Run("Evaluar no modifica los puntos de control", () =>
        {
            Vector2[] control = { new(0, 0), new(4, 8), new(8, 0) };
            BezierCurve curve = Bezier(50, control);
            curve.Evaluate();
            True(curve.ControlPoints.SequenceEqual(control), "los puntos de control cambiaron");
        });
        runner.Run("Sin puntos de control no hay curva", () => True(Bezier(10).Evaluate().Count == 0, "debe ser vacía"));
        runner.Run("Draw pinta los extremos y un trazo continuo", () =>
        {
            var canvas = new PixelCanvas(40, 40);
            canvas.Clear(Color.Black);
            BezierCurve curve = Bezier(60, new(2, 30), new(20, 0), new(37, 30));
            curve.Color = Color.White;
            curve.Draw(canvas);
            True(Lit(canvas, 2, 30) && Lit(canvas, 37, 30), "faltan los extremos");
            for (int x = 2; x <= 37; x++)
                True(Enumerable.Range(0, 40).Any(y => Lit(canvas, x, y)), $"hueco en la columna {x}");
        });
    }

    private static void RunBSpline(CheckRunner runner)
    {
        Vector2[] six = { new(0, 0), new(10, 30), new(20, -10), new(30, 25), new(40, 5), new(50, 20) };
        runner.Section("BSplineCurve (Cox-de Boor uniforme no anclada)");
        runner.Run("Extremos cúbicos: (P0 + 4 P1 + P2) / 6", () =>
        {
            List<Vector2> p = BSpline(3, 25, six).Evaluate();
            Near((six[0] + 4 * six[1] + six[2]) / 6, p[0]);
            Near((six[3] + 4 * six[4] + six[5]) / 6, p[^1]);
        });
        runner.Run("Mitad de un tramo cúbico: pesos 1, 23, 23 y 1 sobre 48", () =>
        {
            List<Vector2> p = BSpline(3, 3, six[..4]).Evaluate();
            Near((six[0] + 23 * six[1] + 23 * six[2] + six[3]) / 48, p[1]);
        });
        runner.Run("Grado 1 reproduce la poligonal", () =>
            Points(BSpline(1, 5, new(0, 0), new(4, 4), new(8, 0)), new(0, 0), new(2, 2), new(4, 4), new(6, 2), new(8, 0)));
        runner.Run("Grado 2 une puntos medios", () =>
        {
            List<Vector2> p = BSpline(2, 9, six).Evaluate();
            Near((six[0] + six[1]) / 2, p[0]);
            Near((six[4] + six[5]) / 2, p[^1]);
        });
        runner.Run("Los pesos suman 1 en los grados 1 a 5", () =>
        {
            for (int degree = 1; degree <= 5; degree++)
                foreach (Vector2 p in BSpline(degree, 41, Enumerable.Repeat(new Vector2(7, 3), 9).ToArray()).Evaluate())
                    Near(new Vector2(7, 3), p);
        });
        runner.Run("Control local: mover el último punto solo cambia el último tramo", () =>
        {
            Vector2[] moved = (Vector2[])six.Clone();
            moved[5] += new Vector2(0, 100);
            // Seis puntos cúbicos forman 3 tramos: con 31 muestras, las 0..20 pertenecen a los dos primeros.
            List<Vector2> a = BSpline(3, 31, six).Evaluate(), b = BSpline(3, 31, moved).Evaluate();
            for (int i = 0; i <= 20; i++) Near(a[i], b[i]);
            True(Vector2.Distance(a[30], b[30]) > 10, "el último tramo debía cambiar");
        });
        runner.Run("Continuidad de posición y de tangente entre tramos", () =>
        {
            List<Vector2> p = BSpline(3, 3001, six).Evaluate();
            for (int i = 2; i < p.Count; i++)
            {
                True(Vector2.Distance(p[i], p[i - 1]) < 0.05f, "salto de posición");
                True(Vector2.Distance(p[i] - p[i - 1], p[i - 1] - p[i - 2]) < 0.001f, "quiebre de tangente");
            }
        });
        runner.Run("Repetir los primeros puntos cierra la curva", () =>
        {
            Vector2[] ring = { new(0, 0), new(10, 0), new(10, 10), new(0, 10), new(0, 0), new(10, 0), new(10, 10) };
            List<Vector2> p = BSpline(3, 50, ring).Evaluate();
            Near(p[0], p[^1]);
        });
        runner.Run("Con menos de grado + 1 puntos no hay curva", () =>
        {
            True(BSpline(3, 10, six[..3]).Evaluate().Count == 0, "tres puntos no definen una cúbica");
            True(BSpline(3, 10).Evaluate().Count == 0, "lista vacía");
            True(BSpline(0, 10, six).Evaluate().Count == 0, "grado no válido");
        });
    }

    private static BezierCurve Bezier(int samples, params Vector2[] control)
    {
        var curve = new BezierCurve { Samples = samples };
        curve.ControlPoints.AddRange(control);
        return curve;
    }

    private static BSplineCurve BSpline(int degree, int samples, params Vector2[] control)
    {
        var curve = new BSplineCurve { Degree = degree, Samples = samples };
        curve.ControlPoints.AddRange(control);
        return curve;
    }

    private static void Points(Curve curve, params Vector2[] expected)
    {
        List<Vector2> actual = curve.Evaluate();
        True(actual.Count == expected.Length, $"se esperaban {expected.Length} puntos y hay {actual.Count}");
        for (int i = 0; i < expected.Length; i++) Near(expected[i], actual[i]);
    }

    /// <summary>Formulación independiente de De Casteljau: suma de C(n,i) (1-t)^(n-i) t^i P_i.</summary>
    private static Vector2 Bernstein(Vector2[] control, float t)
    {
        int n = control.Length - 1;
        double x = 0, y = 0, binomial = 1;
        for (int i = 0; i <= n; i++)
        {
            double weight = binomial * Math.Pow(1 - t, n - i) * Math.Pow(t, i);
            x += weight * control[i].X;
            y += weight * control[i].Y;
            binomial = binomial * (n - i) / (i + 1);
        }
        return new Vector2((float)x, (float)y);
    }

    private static bool Lit(PixelCanvas canvas, int x, int y) => canvas.GetPixel(x, y).ToArgb() == Color.White.ToArgb();
}
