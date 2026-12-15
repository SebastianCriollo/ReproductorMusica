using System.Numerics;
using MusicPlayer.Geometry3D;
using MusicPlayer.Raster;
using static Curves3DChecks.CheckRunner;

namespace Curves3DChecks;

/// <summary>Transformaciones 2D homogéneas (Matrix3) y su uso desde PolygonTransform.</summary>
public static class Matrix3Checks
{
    public static void Run(CheckRunner runner)
    {
        var p = new Vector2(3, 4);
        runner.Section("Matrix3");
        runner.Run("La identidad no cambia el punto", () => Near(p, Matrix3.Identity().Transform(p)));
        runner.Run("Traslación positiva", () => Near(new Vector2(13, 24), Matrix3.Translation(10, 20).Transform(p)));
        runner.Run("Traslación negativa", () => Near(new Vector2(-7, -16), Matrix3.Translation(-10, -20).Transform(p)));
        runner.Run("Escala uniforme", () => Near(new Vector2(6, 8), Matrix3.Scale(2, 2).Transform(p)));
        runner.Run("Escala no uniforme", () => Near(new Vector2(6, 2), Matrix3.Scale(2, 0.5f).Transform(p)));
        runner.Run("Rotación de 0 grados", () => Near(p, Matrix3.Rotation(0).Transform(p)));
        runner.Run("Rotación de 90 grados", () => Near(new Vector2(-4, 3), Matrix3.Rotation(MathF.PI / 2).Transform(p)));
        runner.Run("Rotación de 180 grados", () => Near(new Vector2(-3, -4), Matrix3.Rotation(MathF.PI).Transform(p)));
        runner.Run("Multiplicación calculada a mano", () =>
        {
            Matrix3 a = Fill(1, 2, 3, 4, 5, 6, 7, 8, 9), b = Fill(9, 8, 7, 6, 5, 4, 3, 2, 1);
            Same(Fill(30, 24, 18, 84, 69, 54, 138, 114, 90), a * b);
        });
        runner.Run("Multiplicar por la identidad conserva la matriz", () =>
        {
            Matrix3 a = Fill(1, 2, 3, 4, 5, 6, 7, 8, 9);
            Same(a, a * Matrix3.Identity());
            Same(a, Matrix3.Identity() * a);
        });
        runner.Run("(a * b) aplica primero b y luego a", () =>
        {
            Matrix3 t = Matrix3.Translation(10, 0), s = Matrix3.Scale(2, 2);
            Near(new Vector2(16, 8), (t * s).Transform(p));
            Near(new Vector2(26, 8), (s * t).Transform(p));
        });
        runner.Run("Giro alrededor de un centro distinto del origen", () =>
        {
            Matrix3 m = Matrix3.Translation(5, 5) * Matrix3.Rotation(MathF.PI / 2) * Matrix3.Translation(-5, -5);
            Near(new Vector2(5, 5), m.Transform(new Vector2(5, 5)));
            Near(new Vector2(5, 6), m.Transform(new Vector2(6, 5)));
        });
        runner.Run("PolygonTransform detecta y usa Matrix3", () =>
        {
            True(PolygonTransform.Matrix3Available, "PolygonTransform sigue usando la fórmula temporal");
            var source = new Polygon(new[] { new Vector2(1, 0), new Vector2(0, 1) }, Color.White);
            Polygon result = new PolygonTransform().Apply(source, new(10, 20), new(2, 3), MathF.PI / 2);
            Near(new Vector2(10, 22), result.Vertices[0]);
            Near(new Vector2(7, 20), result.Vertices[1]);
        });
    }

    private static Matrix3 Fill(params float[] values)
    {
        var m = new Matrix3();
        for (int i = 0; i < 9; i++) m[i / 3, i % 3] = values[i];
        return m;
    }

    private static void Same(Matrix3 expected, Matrix3 actual)
    {
        for (int i = 0; i < 9; i++) Near(expected[i / 3, i % 3], actual[i / 3, i % 3]);
    }
}
