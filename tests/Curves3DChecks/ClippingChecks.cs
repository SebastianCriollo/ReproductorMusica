using System.Numerics;
using MusicPlayer.Clipping;
using static Curves3DChecks.CheckRunner;

namespace Curves3DChecks;

/// <summary>Recorte de líneas (Cohen-Sutherland) y de polígonos (Sutherland-Hodgman) en la ventana [0,10] x [0,10].</summary>
public static class ClippingChecks
{
    private static readonly ClipWindow Window = new(new RectangleF(0, 0, 10, 10));

    public static void Run(CheckRunner runner)
    {
        RunLines(runner);
        RunPolygons(runner);
    }

    private static void RunLines(CheckRunner runner)
    {
        runner.Section("ClipLine (Cohen-Sutherland)");
        runner.Run("Interior: aceptación trivial", () => Visible(new(2, 3), new(8, 7), new(2, 3), new(8, 7)));
        runner.Run("Exterior al mismo lado: rechazo trivial", () =>
        {
            Hidden(new(-5, 1), new(-1, 9));
            Hidden(new(11, 1), new(15, 9));
            Hidden(new(1, -5), new(9, -1));
            Hidden(new(1, 11), new(9, 15));
        });
        runner.Run("Exterior entre regiones distintas: se rechaza tras intersecar", () => Hidden(new(-4, 3), new(3, -4)));
        runner.Run("Parcialmente visible", () => Visible(new(5, 5), new(15, 5), new(5, 5), new(10, 5)));
        runner.Run("Horizontal que atraviesa", () => Visible(new(-5, 4), new(20, 4), new(0, 4), new(10, 4)));
        runner.Run("Vertical que atraviesa", () => Visible(new(4, 20), new(4, -5), new(4, 10), new(4, 0)));
        runner.Run("Diagonal por las esquinas", () => Visible(new(-5, -5), new(15, 15), new(0, 0), new(10, 10)));
        runner.Run("Diagonal contra dos bordes", () => Visible(new(-2, 4), new(8, 14), new(0, 6), new(4, 10)));
        runner.Run("Sobre un límite", () => Visible(new(-3, 0), new(6, 0), new(0, 0), new(6, 0)));
        runner.Run("Toca solo una esquina", () => Visible(new(-5, 5), new(5, -5), new(0, 0), new(0, 0)));
        runner.Run("Degenerada dentro y fuera", () =>
        {
            Visible(new(5, 5), new(5, 5), new(5, 5), new(5, 5));
            Hidden(new(12, 5), new(12, 5));
        });
        runner.Run("Rechazar no altera los extremos", () =>
        {
            Vector2 a = new(-4, 3), b = new(3, -4);
            Window.ClipLine(ref a, ref b);
            True(a == new Vector2(-4, 3) && b == new Vector2(3, -4), "los extremos cambiaron");
        });
        runner.Run("Ventana desplazada", () =>
        {
            Vector2 a = new(-100, 25), b = new(100, 25);
            True(new ClipWindow(new RectangleF(-20, 20, 50, 10)).ClipLine(ref a, ref b), "debía ser visible");
            Near(new Vector2(-20, 25), a);
            Near(new Vector2(30, 25), b);
        });
        runner.Run("Extremos enormes: termina y queda dentro", () =>
        {
            Vector2 a = new(-3e38f, -3e38f), b = new(3e38f, 3e38f);
            True(Window.ClipLine(ref a, ref b), "debía ser visible");
            True(Inside(a) && Inside(b), $"fuera de la ventana: {a} {b}");
        });
        runner.Run("NaN e infinitos se descartan", () =>
        {
            Hidden(new(float.NaN, 5), new(5, 5));
            Hidden(new(5, 5), new(5, float.PositiveInfinity));
        });
        runner.Run("20000 segmentos al azar coinciden con un muestreo denso", () =>
        {
            var random = new Random(3);
            for (int n = 0; n < 20000; n++)
            {
                Vector2 p = new(random.Next(-15, 26), random.Next(-15, 26)), q = new(random.Next(-15, 26), random.Next(-15, 26));
                Vector2 a = p, b = q;
                bool visible = Window.ClipLine(ref a, ref b);
                if (visible) True(Inside(a) && Inside(b), $"extremo fuera al recortar {p} {q}");
                for (int i = 0; i <= 40; i++)
                {
                    Vector2 s = p + (q - p) * (i / 40f);
                    if (s.X < 0.01f || s.X > 9.99f || s.Y < 0.01f || s.Y > 9.99f) continue;
                    True(visible, $"se perdió un tramo visible de {p} {q}");
                    float detour = Vector2.Distance(a, s) + Vector2.Distance(s, b) - Vector2.Distance(a, b);
                    True(detour < 0.01f, $"el recorte de {p} {q} no contiene {s}");
                }
            }
        });
    }

    private static void RunPolygons(CheckRunner runner)
    {
        runner.Section("ClipPolygon (Sutherland-Hodgman)");
        runner.Run("Visible: se conserva igual", () => Polygon(new Vector2[] { new(2, 2), new(8, 2), new(5, 8) },
            new(2, 2), new(8, 2), new(5, 8)));
        runner.Run("Completamente exterior", () => Polygon(new Vector2[] { new(12, 2), new(18, 2), new(15, 8) }));
        runner.Run("Lista vacía", () => Polygon(Array.Empty<Vector2>()));
        runner.Run("Cuadrado contra una esquina", () => Polygon(new Vector2[] { new(5, 5), new(15, 5), new(15, 15), new(5, 15) },
            new(5, 10), new(5, 5), new(10, 5), new(10, 10)));
        runner.Run("Cuadrado que contiene la ventana", () =>
        {
            List<Vector2> r = Window.ClipPolygon(new Vector2[] { new(-5, -5), new(15, -5), new(15, 15), new(-5, 15) });
            True(r.Count == 4, $"se esperaban 4 vértices y hay {r.Count}");
            Near(100, Area(r), 0.001f);
        });
        runner.Run("Triángulo que cruza varios límites", () =>
        {
            // Vértices (5,-5), (15,15) y (-5,15). Área dentro de la ventana calculada a mano:
            // ancho y + 5 entre y = 0 y 5 (37.5) más ancho completo entre 5 y 10 (50).
            List<Vector2> r = Window.ClipPolygon(new Vector2[] { new(5, -5), new(15, 15), new(-5, 15) });
            Near(87.5f, Area(r), 0.001f);
            True(r.All(Inside), "hay vértices fuera");
        });
        runner.Run("Cóncavo parcialmente recortado", () =>
        {
            // Flecha con entrante en (6, 5): la mitad izquierda se recorta.
            List<Vector2> r = Window.ClipPolygon(new Vector2[] { new(-4, 0), new(8, 0), new(6, 5), new(8, 10), new(-4, 10) });
            Near(70, Area(r), 0.001f);
            True(r.Contains(new Vector2(6, 5)), "se perdió el vértice entrante");
        });
        runner.Run("Conserva el sentido de giro", () =>
        {
            Vector2[] ccw = { new(5, 5), new(15, 5), new(15, 15), new(5, 15) };
            True(SignedArea(Window.ClipPolygon(ccw)) > 0, "cambió el sentido");
            True(SignedArea(Window.ClipPolygon(ccw.Reverse().ToArray())) < 0, "cambió el sentido inverso");
        });
        runner.Run("Vértices sobre los bordes sin duplicados", () =>
        {
            List<Vector2> r = Window.ClipPolygon(new Vector2[] { new(0, 5), new(5, 0), new(10, 5), new(5, 10) });
            True(r.Count == 4, $"hay {r.Count} vértices");
            r = Window.ClipPolygon(new Vector2[] { new(0, 0), new(10, 0), new(15, 5), new(10, 10), new(0, 10) });
            True(r.Count == r.Distinct().Count(), "hay vértices repetidos");
            Near(100, Area(r), 0.001f);
        });
        runner.Run("Tocar la ventana sin área dentro no produce polígono", () =>
        {
            Polygon(new Vector2[] { new(10, 2), new(15, 2), new(15, 8), new(10, 8) });
            Polygon(new Vector2[] { new(10, 5), new(15, 2), new(15, 8) });
        });
        runner.Run("No modifica el polígono recibido", () =>
        {
            var source = new List<Vector2> { new(5, 5), new(15, 5), new(5, 15) };
            Window.ClipPolygon(source);
            True(source.SequenceEqual(new Vector2[] { new(5, 5), new(15, 5), new(5, 15) }), "cambió la entrada");
        });
        runner.Run("Un vértice no finito invalida el polígono", () =>
            Polygon(new Vector2[] { new(1, 1), new(float.NaN, 5), new(5, 8) }));
    }

    private static void Visible(Vector2 a, Vector2 b, Vector2 expectedA, Vector2 expectedB)
    {
        True(Window.ClipLine(ref a, ref b), "debía ser visible");
        Near(expectedA, a);
        Near(expectedB, b);
    }

    private static void Hidden(Vector2 a, Vector2 b) => True(!Window.ClipLine(ref a, ref b), $"debía rechazarse {a} {b}");

    private static void Polygon(Vector2[] source, params Vector2[] expected)
    {
        List<Vector2> r = Window.ClipPolygon(source);
        True(r.Count == expected.Length, $"se esperaban {expected.Length} vértices y hay {r.Count}: {string.Join(" ", r)}");
        // El orden cíclico se conserva, pero el primer vértice puede ser otro.
        int shift = expected.Length == 0 ? 0 : r.FindIndex(p => Vector2.Distance(p, expected[0]) < 1e-4f);
        True(shift >= 0, "falta el primer vértice esperado");
        for (int i = 0; i < expected.Length; i++) Near(expected[i], r[(shift + i) % r.Count]);
    }

    private static bool Inside(Vector2 p) => p.X >= 0 && p.X <= 10 && p.Y >= 0 && p.Y <= 10;
    private static float Area(List<Vector2> p) => MathF.Abs(SignedArea(p));

    private static float SignedArea(List<Vector2> p)
    {
        float sum = 0;
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % p.Count];
            sum += a.X * b.Y - b.X * a.Y;
        }
        return sum / 2;
    }
}
