using System.Diagnostics;
using MusicPlayer.Core;
using MusicPlayer.Visualizers;
using static Curves3DChecks.CheckRunner;

namespace Curves3DChecks;

/// <summary>Efectos musicales con AudioFeatures sintéticos y deterministas (no es audio real).</summary>
public static class VisualizerChecks
{
    private const double Frame = 1.0 / 60;
    private static readonly AudioFeatures Silence = new();
    private static readonly AudioFeatures Music = new() { Bass = 0.6f, Mid = 0.5f, Treble = 0.3f, Rms = 0.2f };
    private static readonly AudioFeatures Maximum = new()
    {
        Bass = 1, Mid = 1, Treble = 1, Rms = 1, Bands = Enumerable.Repeat(1f, 32).ToArray(),
    };
    // Sin verde en la paleta: cualquier píxel con verde delata un color fijo.
    private static readonly VisualSettings Palette = new()
    {
        Primary = Color.FromArgb(255, 0, 0), Secondary = Color.FromArgb(0, 0, 255), Background = Color.Black,
    };

    public static void Run(CheckRunner runner)
    {
        RunSmoothing(runner);
        RunCommon(runner, "BezierVisualizer", () => new BezierVisualizer());
        RunCommon(runner, "WireframeVisualizer", () => new WireframeVisualizer());

        runner.Section("VisualizerRegistry");
        runner.Run("Registra los dos efectos y conserva los anteriores", () =>
        {
            List<IVisualizer> all = VisualizerRegistry.CreateAll();
            foreach (Type type in new[] { typeof(WaveformVisualizer), typeof(SpectrumBarsVisualizer), typeof(AudioShapesVisualizer),
                typeof(BezierVisualizer), typeof(WireframeVisualizer) })
                True(all.Count(v => v.GetType() == type) == 1, $"{type.Name} debe aparecer una vez");
            True(all.Select(v => v.Name).Distinct().Count() == all.Count, "hay nombres repetidos");
        });
    }

    private static void RunSmoothing(CheckRunner runner)
    {
        runner.Section("SmoothedAudio");
        runner.Run("El resultado no depende de los fotogramas por segundo", () =>
        {
            float[] levels = new[] { 30, 60, 120 }.Select(fps =>
            {
                var audio = new SmoothedAudio();
                for (int i = 0; i < fps / 10; i++) audio.Update(Music, 1f / fps);
                return audio.Bass;
            }).ToArray();
            True(levels[0] > 0.1f && levels[0] < 0.6f, $"debía estar subiendo: {levels[0]}");
            Near(levels[0], levels[1]);
            Near(levels[0], levels[2]);
        });
        runner.Run("Sube más rápido de lo que baja", () =>
        {
            var audio = new SmoothedAudio();
            audio.Update(Maximum, 0.05f);
            float rise = audio.Bass;
            for (int i = 0; i < 100; i++) audio.Update(Maximum, 0.05f);
            audio.Update(Silence, 0.05f);
            True(rise > 1 - audio.Bass, $"subida {rise}, bajada {1 - audio.Bass}");
        });
        runner.Run("Valores no finitos o fuera de rango quedan en 0..1", () =>
        {
            var audio = new SmoothedAudio();
            for (int i = 0; i < 100; i++)
                audio.Update(new AudioFeatures { Bass = float.NaN, Mid = 9, Treble = -3, Rms = float.PositiveInfinity }, 0.05f);
            Near(0, audio.Bass);
            Near(1, audio.Mid, 0.001f);
            Near(0, audio.Treble);
            Near(0, audio.Rms);
        });
    }

    private static void RunCommon(CheckRunner runner, string section, Func<IVisualizer> create)
    {
        runner.Section(section);
        runner.Run("En silencio muestra una figura en reposo", () =>
        {
            IVisualizer v = create();
            PixelCanvas canvas = Play(v, Silence, 60);
            int[] before = (int[])canvas.Pixels.Clone();
            True(Drawn(canvas) > 300, "la pantalla quedó vacía");
            v.Render(canvas, Silence, Palette, Frame);
            True(before.SequenceEqual(canvas.Pixels), "se mueve sin audio");
        });
        runner.Run("Con música se mueve", () =>
        {
            IVisualizer v = create();
            PixelCanvas canvas = Play(v, Music, 60);
            int[] before = (int[])canvas.Pixels.Clone();
            for (int i = 0; i < 15; i++) v.Render(canvas, Music, Palette, Frame);
            True(Different(before, canvas.Pixels) > 1000, "casi no hay movimiento");
        });
        runner.Run("Tras la pausa vuelve al reposo", () =>
        {
            IVisualizer v = create();
            PixelCanvas canvas = Play(v, Music, 60);
            for (int i = 0; i < 600; i++) v.Render(canvas, Silence, Palette, Frame);
            int[] before = (int[])canvas.Pixels.Clone();
            for (int i = 0; i < 30; i++) v.Render(canvas, Silence, Palette, Frame);
            True(Different(before, canvas.Pixels) < 100, "sigue moviéndose");
        });
        runner.Run("dt = 0 no avanza la animación", () =>
        {
            IVisualizer v = create();
            PixelCanvas canvas = Play(v, Music, 30);
            int[] before = (int[])canvas.Pixels.Clone();
            v.Render(canvas, Music, Palette, 0);
            True(before.SequenceEqual(canvas.Pixels), "la imagen cambió");
        });
        runner.Run("Los graves expanden la figura principal", () =>
        {
            // Un solo fotograma largo: casi la misma fase, distinta energía.
            double quiet = Spread(Play(create(), new AudioFeatures { Mid = 0.3f }, 20));
            double loud = Spread(Play(create(), new AudioFeatures { Mid = 0.3f, Bass = 1 }, 20));
            True(loud > quiet * 1.08, $"dispersión sin graves {quiet:F1}, con graves {loud:F1}");
        });
        runner.Run("El RMS aumenta la intensidad del color", () =>
        {
            double low = Brightness(Play(create(), new AudioFeatures { Mid = 0.3f }, 60));
            double high = Brightness(Play(create(), new AudioFeatures { Mid = 0.3f, Rms = 0.35f }, 60));
            True(high > low * 1.1, $"brillo {low:F1} frente a {high:F1}");
        });
        runner.Run("Solo usa los colores elegidos", () =>
        {
            foreach (int pixel in Play(create(), Maximum, 40).Pixels)
                True(((pixel >> 8) & 255) == 0, $"color ajeno a la paleta: {pixel:X8}");
            var light = new VisualSettings { Primary = Color.Navy, Secondary = Color.Maroon, Background = Color.White };
            var canvas = new PixelCanvas(320, 180);
            create().Render(canvas, Music, light, Frame);
            True(canvas.Pixels.Count(p => p == Color.White.ToArgb()) > canvas.Pixels.Length / 2, "no respeta el fondo");
        });
        runner.Run("Admite tamaños mínimos, alargados y cambios de tamaño", () =>
        {
            IVisualizer v = create();
            foreach (var (w, h) in new[] { (1, 1), (2, 2), (3, 7), (5, 5), (1, 300), (300, 1), (640, 360), (40, 400), (1920, 1080) })
            {
                var canvas = new PixelCanvas(w, h);
                for (int i = 0; i < 3; i++) v.Render(canvas, Maximum, Palette, Frame);
            }
        });
        runner.Run("Audio y dt no finitos no detienen el efecto", () =>
        {
            IVisualizer v = create();
            var canvas = new PixelCanvas(320, 180);
            var broken = new AudioFeatures { Bass = float.NaN, Mid = float.PositiveInfinity, Treble = -5, Rms = float.NaN, Bands = new[] { float.NaN } };
            foreach (double dt in new[] { double.NaN, double.PositiveInfinity, -1, 1e9, Frame }) v.Render(canvas, broken, Palette, dt);
            for (int i = 0; i < 30; i++) v.Render(canvas, Music, Palette, Frame);
            True(Drawn(canvas) > 200, "el efecto no se recuperó");
        });
        runner.Run("Cabe en un fotograma de 16 ms a 1920 x 1080", () =>
        {
            IVisualizer v = create();
            var canvas = new PixelCanvas(1920, 1080);
            for (int i = 0; i < 30; i++) v.Render(canvas, Maximum, Palette, Frame);
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 60; i++) v.Render(canvas, Maximum, Palette, Frame);
            double ms = watch.Elapsed.TotalMilliseconds / 60;
            Console.WriteLine($"         {ms:F2} ms por fotograma");
            True(ms < 16, $"tarda {ms:F2} ms");
        });
    }

    private static PixelCanvas Play(IVisualizer v, AudioFeatures audio, int frames)
    {
        var canvas = new PixelCanvas(640, 360);
        for (int i = 0; i < frames; i++) v.Render(canvas, audio, Palette, Frame);
        return canvas;
    }

    private static int Drawn(PixelCanvas c) => c.Pixels.Count(p => p != Color.Black.ToArgb());
    private static int Different(int[] a, int[] b) => a.Where((p, i) => p != b[i]).Count();
    private static int Light(int pixel) => Math.Max((pixel >> 16) & 255, pixel & 255);
    private static double Brightness(PixelCanvas c) => c.Pixels.Average(p => (double)Light(p));

    /// <summary>Distancia vertical media al centro, ponderada por el brillo.</summary>
    private static double Spread(PixelCanvas c)
    {
        double sum = 0, weight = 0;
        for (int i = 0; i < c.Pixels.Length; i++)
        {
            double w = Light(c.Pixels[i]);
            if (w < 90) continue;   // solo la figura principal, no los ecos tenues
            sum += w * Math.Abs(i / c.Width - c.Height / 2);
            weight += w;
        }
        return weight == 0 ? 0 : sum / weight;
    }
}
