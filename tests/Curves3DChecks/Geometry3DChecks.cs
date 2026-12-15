using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Geometry3D;
using static Curves3DChecks.CheckRunner;

namespace Curves3DChecks;

/// <summary>Transformaciones 3D, proyección en perspectiva y modelo de alambre.</summary>
public static class Geometry3DChecks
{
    public static void Run(CheckRunner runner)
    {
        RunMatrix4(runner);
        RunCamera(runner);
        RunWireframe(runner);
    }

    private static void RunMatrix4(CheckRunner runner)
    {
        var p = new Vector3(1, 2, 3);
        const float quarter = MathF.PI / 2;
        runner.Section("Matrix4");
        runner.Run("Identidad", () => Near(p, Matrix4.Identity().Transform(p)));
        runner.Run("Traslación", () => Near(new Vector3(11, -3, 3.5f), Matrix4.Translation(10, -5, 0.5f).Transform(p)));
        runner.Run("Escala uniforme y no uniforme", () =>
        {
            Near(new Vector3(2, 4, 6), Matrix4.Scale(2, 2, 2).Transform(p));
            Near(new Vector3(2, 1, -3), Matrix4.Scale(2, 0.5f, -1).Transform(p));
        });
        runner.Run("Rotación X de 90 grados: Y va a Z", () => Near(new Vector3(1, -3, 2), Matrix4.RotationX(quarter).Transform(p)));
        runner.Run("Rotación Y de 90 grados: Z va a X", () => Near(new Vector3(3, 2, -1), Matrix4.RotationY(quarter).Transform(p)));
        runner.Run("Rotación Z de 90 grados: X va a Y", () => Near(new Vector3(-2, 1, 3), Matrix4.RotationZ(quarter).Transform(p)));
        runner.Run("Rotar conserva la longitud y se invierte con el ángulo opuesto", () =>
        {
            Matrix4 r = Matrix4.RotationX(0.7f) * Matrix4.RotationY(-1.9f) * Matrix4.RotationZ(2.4f);
            Matrix4 inverse = Matrix4.RotationZ(-2.4f) * Matrix4.RotationY(1.9f) * Matrix4.RotationX(-0.7f);
            Near(p.Length(), r.Transform(p).Length());
            Near(p, (inverse * r).Transform(p));
        });
        runner.Run("Multiplicación calculada a mano", () =>
        {
            Matrix4 a = Matrix4.Identity(), b = Matrix4.Identity();
            for (int i = 0; i < 16; i++) { a[i / 4, i % 4] = i + 1; b[i / 4, i % 4] = 16 - i; }
            float[] expected = { 80, 70, 60, 50, 240, 214, 188, 162, 400, 358, 316, 274, 560, 502, 444, 386 };
            Matrix4 product = a * b;
            for (int i = 0; i < 16; i++) Near(expected[i], product[i / 4, i % 4]);
        });
        runner.Run("(a * b) aplica primero b y luego a", () =>
        {
            Matrix4 t = Matrix4.Translation(10, 0, 0), s = Matrix4.Scale(2, 2, 2);
            Near(new Vector3(12, 4, 6), (t * s).Transform(p));
            Near(new Vector3(22, 4, 6), (s * t).Transform(p));
        });
    }

    private static void RunCamera(CheckRunner runner)
    {
        var camera = new Camera { Distance = 4, Zoom = 200 };
        runner.Section("Camera");
        runner.Run("El origen cae en el centro", () => Near(new Vector2(400, 300), camera.Project(Vector3.Zero, 800, 600)));
        runner.Run("En z = 0 una unidad mide Zoom y la Y crece hacia arriba", () =>
            Near(new Vector2(600, 100), camera.Project(new Vector3(1, 1, 0), 800, 600)));
        runner.Run("Al doble de distancia se ve la mitad", () =>
            Near(new Vector2(500, 200), camera.Project(new Vector3(1, 1, 4), 800, 600)));
        runner.Run("Lo cercano se ve más grande", () =>
            Near(new Vector2(800, -100), camera.Project(new Vector3(1, 1, -2), 800, 600)));
        runner.Run("Acercar el ojo exagera la perspectiva", () =>
        {
            var close = new Camera { Distance = 2, Zoom = 200 };
            Near(new Vector2(400 + 200 * 2f / 3, 300), close.Project(new Vector3(1, 0, 1), 800, 600));
        });
        runner.Run("En el ojo o detrás la proyección sigue siendo finita", () =>
        {
            foreach (float z in new[] { -4f, -4.0001f, -10f, -1e6f })
            {
                Vector2 q = camera.Project(new Vector3(1, 1, z), 800, 600);
                True(float.IsFinite(q.X) && float.IsFinite(q.Y), $"z = {z} produjo {q}");
                True(q.X > 400 && q.Y < 300, "un punto detrás no debe aparecer invertido");
            }
        });
        runner.Run("ClipNear conserva, corta o descarta", () =>
        {
            var c = new Camera { Distance = 4, NearPlane = 1 };   // el plano cercano queda en z = -3
            Vector3 a = new(0, 0, 0), b = new(2, 2, 5);
            True(c.ClipNear(ref a, ref b) && a == Vector3.Zero && b == new Vector3(2, 2, 5), "no debía cambiar");
            a = new(0, 0, -5); b = new(4, 8, -1);
            True(c.ClipNear(ref a, ref b), "cruza el plano");
            Near(new Vector3(2, 4, -3), a);
            Near(new Vector3(4, 8, -1), b);
            a = new(4, 8, -1); b = new(0, 0, -5);
            True(c.ClipNear(ref a, ref b), "cruza el plano en sentido contrario");
            Near(new Vector3(2, 4, -3), b);
            a = new(0, 0, -5); b = new(1, 1, -3.5f);
            True(!c.ClipNear(ref a, ref b), "está detrás");
        });
    }

    private static void RunWireframe(CheckRunner runner)
    {
        var camera = new Camera { Distance = 4, Zoom = 30 };
        runner.Section("WireframeModel");
        runner.Run("El cubo tiene 8 vértices y 12 aristas distintas de longitud 2", () =>
        {
            WireframeModel cube = WireframeModel.Cube();
            True(cube.Vertices.Distinct().Count() == 8, "vértices");
            True(cube.Edges.Select(e => (Math.Min(e.A, e.B), Math.Max(e.A, e.B))).Distinct().Count() == 12, "aristas");
            foreach (var (a, b) in cube.Edges) Near(2, Vector3.Distance(cube.Vertices[a], cube.Vertices[b]));
        });
        runner.Run("Dibuja las 12 aristas", () =>
        {
            Matrix4 m = Matrix4.RotationX(0.4f) * Matrix4.RotationY(0.6f);
            WireframeModel cube = WireframeModel.Cube();
            PixelCanvas canvas = Draw(cube, m, camera, 160, 120);
            foreach (var (a, b) in cube.Edges)
                for (int i = 0; i <= 10; i++)
                {
                    // Una recta 3D se proyecta como recta 2D: cada punto intermedio debe estar pintado.
                    Vector3 v = cube.Vertices[a] + (cube.Vertices[b] - cube.Vertices[a]) * (i / 10f);
                    Vector2 s = camera.Project(m.Transform(v), 160, 120);
                    True(LitNear(canvas, s), $"falta la arista {a}-{b} cerca de {s}");
                }
        });
        runner.Run("No modifica los vértices originales", () =>
        {
            WireframeModel cube = WireframeModel.Cube();
            Draw(cube, Matrix4.Scale(3, 3, 3) * Matrix4.RotationZ(1), camera, 100, 100);
            True(cube.Vertices.SequenceEqual(WireframeModel.Cube().Vertices), "los vértices cambiaron");
        });
        runner.Run("Rotar, escalar y trasladar cambian la imagen", () =>
        {
            int[] basis = Draw(WireframeModel.Cube(), Matrix4.Identity(), camera, 160, 120).Pixels;
            foreach (Matrix4 m in new[] { Matrix4.RotationX(0.5f), Matrix4.RotationY(0.5f), Matrix4.RotationZ(0.5f),
                Matrix4.Scale(0.5f, 0.5f, 0.5f), Matrix4.Translation(0.5f, 0, 0) })
                True(!basis.SequenceEqual(Draw(WireframeModel.Cube(), m, camera, 160, 120).Pixels), "la imagen no cambió");
        });
        runner.Run("Más lejos ocupa menos pantalla", () =>
        {
            int near = Width(Draw(WireframeModel.Cube(), Matrix4.Identity(), camera, 200, 200));
            int far = Width(Draw(WireframeModel.Cube(), Matrix4.Translation(0, 0, 6), camera, 200, 200));
            True(near > 2 * far && far > 0, $"cerca {near} px, lejos {far} px");
        });
        runner.Run("Detrás de la cámara no dibuja nada", () =>
            True(Count(Draw(WireframeModel.Cube(), Matrix4.Translation(0, 0, -10), camera, 100, 100)) == 0, "hay píxeles"));
        runner.Run("Una arista que atraviesa la cámara se corta en el plano cercano", () =>
        {
            // Recta x = 1 desde delante hasta detrás del ojo: solo puede verse a la derecha del centro.
            var model = new WireframeModel { Vertices = new Vector3[] { new(1, 0, 8), new(1, 0, -20) }, Edges = new[] { (0, 1) } };
            PixelCanvas canvas = Draw(model, Matrix4.Identity(), camera, 100, 100);
            True(Enumerable.Range(0, 50).All(x => Enumerable.Range(0, 100).All(y => !Lit(canvas, x, y))), "línea invertida");
            True(Lit(canvas, 99, 50), "debía llegar al borde derecho");
        });
        runner.Run("Respeta el Viewport", () =>
        {
            var canvas = new PixelCanvas(100, 100) { Viewport = new Rectangle(20, 20, 30, 30) };
            canvas.Clear(Color.Black);
            WireframeModel.Cube().Draw(canvas, Matrix4.Identity(), camera, Color.White);
            for (int y = 0; y < 100; y++)
                for (int x = 0; x < 100; x++)
                    True(!Lit(canvas, x, y) || canvas.Viewport.Contains(x, y), $"píxel fuera en {x},{y}");
            True(Count(canvas) > 0, "no se dibujó nada");
        });
        runner.Run("El color puede depender de la profundidad", () =>
        {
            var canvas = new PixelCanvas(160, 120);
            canvas.Clear(Color.Black);
            WireframeModel.Cube().Draw(canvas, Matrix4.Identity(), camera, z => z < 0 ? Color.Red : Color.Blue);
            True(canvas.Pixels.Contains(Color.Red.ToArgb()) && canvas.Pixels.Contains(Color.Blue.ToArgb()), "faltan colores");
        });
        runner.Run("Lienzos mínimos, escalas extremas y NaN terminan sin error", () =>
        {
            foreach (int side in new[] { 1, 2, 5 }) Draw(WireframeModel.Cube(), Matrix4.RotationY(1), camera, side, side);
            Draw(WireframeModel.Cube(), Matrix4.Scale(1e30f, 1e30f, 1e30f), camera, 50, 50);
            True(Count(Draw(WireframeModel.Cube(), Matrix4.RotationX(float.NaN), camera, 50, 50)) == 0, "NaN dibujó píxeles");
        });
    }

    private static PixelCanvas Draw(WireframeModel model, Matrix4 m, Camera camera, int width, int height)
    {
        var canvas = new PixelCanvas(width, height);
        canvas.Clear(Color.Black);
        model.Draw(canvas, m, camera, Color.White);
        return canvas;
    }

    private static bool Lit(PixelCanvas c, int x, int y) => c.GetPixel(x, y).ToArgb() == Color.White.ToArgb();
    private static int Count(PixelCanvas c) => c.Pixels.Count(p => p == Color.White.ToArgb());

    private static bool LitNear(PixelCanvas c, Vector2 s)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (Lit(c, (int)MathF.Round(s.X) + dx, (int)MathF.Round(s.Y) + dy)) return true;
        return false;
    }

    private static int Width(PixelCanvas c)
    {
        var columns = Enumerable.Range(0, c.Width).Where(x => Enumerable.Range(0, c.Height).Any(y => Lit(c, x, y))).ToList();
        return columns.Count == 0 ? 0 : columns[^1] - columns[0] + 1;
    }
}
