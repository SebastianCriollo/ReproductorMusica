using System.Numerics;
using System.Text;
using MusicPlayer.Clipping;
using MusicPlayer.Core;
using MusicPlayer.Curves;
using MusicPlayer.Geometry3D;
using MusicPlayer.Raster;

namespace Curves3DChecks;

/// <summary>
/// Escenas de prueba para el informe (--images) y señal de audio propia (--wav).
/// Son pruebas matemáticas, no capturas del reproductor. Todo se dibuja con los algoritmos del proyecto.
/// </summary>
public static class Evidence
{
    private static readonly Color Back = Color.FromArgb(18, 18, 18), Dim = Color.FromArgb(85, 85, 95),
        Green = Color.FromArgb(29, 185, 84), Violet = Color.FromArgb(150, 115, 255), Amber = Color.FromArgb(255, 183, 54);

    public static void SaveImages(string folder)
    {
        Directory.CreateDirectory(folder);
        Save(BezierScene(), folder, "prueba-bezier.png");
        Save(BSplineScene(), folder, "prueba-bspline.png");
        Save(LineScene(), folder, "prueba-recorte-lineas.png");
        Save(PolygonScene(), folder, "prueba-recorte-poligonos.png");
        Save(CubeScene(), folder, "prueba-cubo-ejes.png");
        Console.WriteLine($"Imágenes de prueba guardadas en {folder}");
    }

    /// <summary>Cúbica con los niveles de De Casteljau para t = 0.5.</summary>
    private static PixelCanvas BezierScene()
    {
        PixelCanvas canvas = NewCanvas();
        Vector2[] level = { new(60, 300), new(160, 50), new(450, 40), new(580, 300) };
        Draw(canvas, new BezierCurve { Color = Green }, level);
        Color[] tints = { Dim, Violet, Amber };
        for (int k = 0; level.Length > 1; k++)
        {
            for (int i = 1; i < level.Length; i++) Segment(canvas, level[i - 1], level[i], tints[k]);
            foreach (Vector2 p in level) Dot(canvas, p, 5, tints[k]);
            level = level.Skip(1).Select((p, i) => (level[i] + p) / 2).ToArray();
        }
        Dot(canvas, level[0], 7, Color.White);
        return canvas;
    }

    /// <summary>Los mismos puntos de control: Bézier en verde y B-Spline cúbica en violeta.</summary>
    private static PixelCanvas BSplineScene()
    {
        PixelCanvas canvas = NewCanvas();
        Vector2[] control = { new(40, 280), new(130, 60), new(240, 300), new(350, 60), new(460, 300), new(600, 90) };
        for (int i = 1; i < control.Length; i++) Segment(canvas, control[i - 1], control[i], Dim);
        foreach (Vector2 p in control) Dot(canvas, p, 5, Dim);
        Draw(canvas, new BezierCurve { Color = Green }, control);
        Draw(canvas, new BSplineCurve { Color = Violet }, control);
        return canvas;
    }

    private static PixelCanvas LineScene()
    {
        PixelCanvas canvas = NewCanvas();
        var window = new ClipWindow(new RectangleF(170, 90, 300, 180));
        Frame(canvas, window.Bounds);
        var lines = new (Vector2 A, Vector2 B)[]
        {
            (new(200, 120), new(330, 160)),   // interior
            (new(40, 40), new(150, 320)),     // exterior
            (new(60, 130), new(600, 250)),    // atraviesa dos bordes
            (new(400, 30), new(400, 330)),    // vertical
            (new(300, 230), new(560, 340)),   // un extremo dentro
            (new(100, 180), new(240, 40)),    // regiones distintas
        };
        foreach (var (p, q) in lines)
        {
            Vector2 a = p, b = q;
            Segment(canvas, a, b, Dim);
            if (!window.ClipLine(ref a, ref b)) continue;
            for (int d = -1; d <= 1; d++) Segment(canvas, a + new Vector2(0, d), b + new Vector2(0, d), Green);
            Dot(canvas, a, 4, Amber);
            Dot(canvas, b, 4, Amber);
        }
        return canvas;
    }

    private static PixelCanvas PolygonScene()
    {
        PixelCanvas canvas = NewCanvas();
        var window = new ClipWindow(new RectangleF(170, 90, 300, 180));
        Frame(canvas, window.Bounds);
        var star = new List<Vector2>();   // polígono cóncavo
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathF.PI / 5 - MathF.PI / 2, r = i % 2 == 0 ? 130 : 60;
            star.Add(new Vector2(430 + r * MathF.Cos(a), 180 + r * MathF.Sin(a)));
        }
        var triangle = new List<Vector2> { new(210, 30), new(310, 250), new(90, 240) };
        foreach (var (source, tint) in new[] { (star, Violet), (triangle, Green) })
        {
            new Polygon(source, Dim).Draw(canvas);
            List<Vector2> clipped = window.ClipPolygon(source);
            for (int d = 0; d < 3; d++) new Polygon(clipped.Select(p => p + new Vector2(d - 1, d - 1)), tint).Draw(canvas);
            foreach (Vector2 p in clipped) Dot(canvas, p, 4, Amber);
        }
        return canvas;
    }

    /// <summary>Cubo sin girar y girado 35 grados en X, Y y Z, de izquierda a derecha.</summary>
    private static PixelCanvas CubeScene()
    {
        PixelCanvas canvas = NewCanvas();
        var camera = new Camera { Distance = 5, Zoom = 42 };
        const float angle = 35 * MathF.PI / 180;
        Matrix4[] turns = { Matrix4.Identity(), Matrix4.RotationX(angle), Matrix4.RotationY(angle), Matrix4.RotationZ(angle) };
        for (int i = 0; i < 4; i++)
        {
            // Cada cubo se proyecta en su propio lienzo para que los cuatro tengan el mismo centro de perspectiva.
            var tile = new PixelCanvas(160, 360);
            tile.Clear(Back);
            WireframeModel.Cube().Draw(tile, turns[i], camera, z => z < -0.5f ? Green : z > 0.5f ? Violet : Amber);
            for (int y = 0; y < tile.Height; y++)
                for (int x = 0; x < tile.Width; x++) canvas.SetPixel(i * 160 + x, y, tile.GetPixel(x, y));
        }
        return canvas;
    }

    /// <summary>
    /// Señal de 24 s: 0-6 s golpes graves, 6-10 s medios, 10-14 s agudos, 14-16 s silencio, 16-24 s todo junto.
    /// </summary>
    public static void SaveWav(string path)
    {
        const int rate = 44100, seconds = 24;
        using var writer = new BinaryWriter(File.Create(path), Encoding.ASCII);
        int bytes = rate * seconds * 2;
        writer.Write("RIFF"u8); writer.Write(36 + bytes); writer.Write("WAVEfmt "u8);
        writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate);
        writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
        writer.Write("data"u8); writer.Write(bytes);
        var noise = new Random(7);
        for (int i = 0; i < rate * seconds; i++)
        {
            double t = i / (double)rate, beat = t % 0.5, hat = t % 0.25;
            bool all = t >= 16;
            double v = 0;
            if (t < 6 || all) v += 0.6 * Math.Exp(-beat * 9) * Math.Sin(Math.Tau * 60 * beat);
            if (t is >= 6 and < 10 || all)
                foreach (double hz in new[] { 440, 554.4, 659.3 }) v += 0.09 * Math.Sin(Math.Tau * hz * t) * (0.6 + 0.4 * Math.Sin(t * 4));
            if (t is >= 10 and < 14 || all) v += 0.15 * Math.Exp(-hat * 30) * (noise.NextDouble() * 2 - 1);
            writer.Write((short)(Math.Clamp(v, -1, 1) * 32000));
        }
        Console.WriteLine($"Señal sintética guardada en {path}");
    }

    private static PixelCanvas NewCanvas()
    {
        var canvas = new PixelCanvas(640, 360);
        canvas.Clear(Back);
        return canvas;
    }

    private static void Draw(PixelCanvas canvas, Curve curve, Vector2[] control)
    {
        for (int d = -1; d <= 1; d++)
        {
            curve.ControlPoints.Clear();
            curve.ControlPoints.AddRange(control.Select(p => p + new Vector2(0, d)));
            curve.Draw(canvas);
        }
    }

    private static void Segment(PixelCanvas canvas, Vector2 a, Vector2 b, Color color) =>
        new Line(new Point((int)a.X, (int)a.Y), new Point((int)b.X, (int)b.Y), color).Draw(canvas);

    private static void Dot(PixelCanvas canvas, Vector2 p, int radius, Color color)
    {
        for (int r = radius; r > radius - 2; r--) new Circle(new Point((int)p.X, (int)p.Y), r, color).Draw(canvas);
    }

    private static void Frame(PixelCanvas canvas, RectangleF r) => new Polygon(new Vector2[]
        { new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom), new(r.Left, r.Bottom) }, Color.White).Draw(canvas);

    private static void Save(PixelCanvas canvas, string folder, string name)
    {
        using Bitmap bitmap = canvas.ToBitmap();
        bitmap.Save(Path.Combine(folder, name));
    }
}
