using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Curves;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>
/// PERSONA 3. Dos cintas de curvas de Bezier cuyos puntos de control oscilan con la musica
/// y un anillo central B-Spline cerrado.
/// Bass = amplitud, Mid = velocidad y forma, Treble = detalles, Rms = intensidad.
/// </summary>
public sealed class BezierVisualizer : IVisualizer
{
    private const int Ribbons = 2, Strands = 9, RibbonPoints = 6;
    private const int RingPoints = 15, RingEchoes = 4, Beads = 5;

    public string Name => "Curvas animadas";

    private readonly SmoothedAudio _audio = new();
    private readonly AudioPulseTracker _pulse = new();
    private readonly BezierCurve _strand = new() { Samples = 140 };
    private readonly BSplineCurve _ring = new() { Degree = 3, Samples = 180 };
    private readonly Line _line = new();
    private readonly Circle _dot = new();
    private double _phase;   // avanza con el tiempo y la musica; double para no perder precision

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings settings, double dt)
    {
        canvas.Clear(settings.Background);
        if (canvas.Width < 4 || canvas.Height < 4) return;

        float seconds = SmoothedAudio.SafeSeconds(dt);
        _audio.Update(audio, seconds);
        _pulse.Update(audio, seconds);
        _phase += seconds * _audio.Motion * (0.5 + 1.1 * _audio.Mid);

        for (int ribbon = 0; ribbon < Ribbons; ribbon++) DrawRibbon(canvas, settings, ribbon);
        DrawRing(canvas, settings);
    }

    /// <summary>Una cinta: varias curvas de Bezier de grado 5 ligeramente desfasadas entre si.</summary>
    private void DrawRibbon(PixelCanvas canvas, VisualSettings s, int ribbon)
    {
        const int middle = Strands / 2;
        for (int strand = 0; strand < Strands; strand++)
        {
            SetRibbonPoints(canvas, ribbon, strand - middle);
            // Cada cinta recorre la paleta en sentido contrario; las orillas se atenuan.
            float along = strand / (float)(Strands - 1);
            Color tint = ColorMix.Blend(s.Primary, s.Secondary, ribbon == 0 ? along : 1 - along);
            float edge = 1 - MathF.Abs(strand - middle) / (middle + 1f);
            _strand.Color = ColorMix.Blend(s.Background, tint, _audio.Glow * (0.35f + 0.65f * edge));
            _strand.Draw(canvas);
        }

        SetRibbonPoints(canvas, ribbon, 0);
        Color main = ribbon == 0 ? s.Primary : s.Secondary;
        DrawControlPolygon(canvas, ColorMix.Blend(s.Background, main, 0.14f + 0.3f * _audio.Treble));
        DrawMainStrand(canvas, ColorMix.Blend(s.Background, main, _audio.Glow), ribbon);
    }

    private void SetRibbonPoints(PixelCanvas canvas, int ribbon, int offset)
    {
        // Bass abre la onda; Mid separa las hebras y torsiona la cinta.
        float amplitude = canvas.Height * (0.28f + 0.16f * _audio.Bass + 0.22f * _pulse.Drive);
        float twist = offset * (0.07f + 0.09f * _audio.Mid);
        float separation = offset * canvas.Height * 0.008f;

        _strand.ControlPoints.Clear();
        for (int i = 0; i < RibbonPoints; i++)
        {
            float x = (canvas.Width - 1) * i / (RibbonPoints - 1f);
            double angle = _phase * (1 + 0.08 * i) + i * 1.2 + ribbon * Math.PI + twist * (i + 1);
            float y = canvas.Height / 2f + separation + amplitude * (float)Math.Sin(angle);
            _strand.ControlPoints.Add(new Vector2(x, y));
        }
    }

    /// <summary>Poligono de control tenue: permite ver que puntos definen la curva.</summary>
    private void DrawControlPolygon(PixelCanvas canvas, Color color)
    {
        _line.Color = color;
        _dot.Color = color;
        _dot.Radius = 2 + (int)(3 * _audio.Treble);
        for (int i = 0; i < RibbonPoints; i++)
        {
            _dot.Center = ToPoint(_strand.ControlPoints[i]);
            _dot.Draw(canvas);
            if (i == 0) continue;
            _line.Start = ToPoint(_strand.ControlPoints[i - 1]);
            _line.End = _dot.Center;
            _line.Draw(canvas);
        }
    }

    /// <summary>Hebra central mas gruesa, con cuentas que la recorren al avanzar el parametro t.</summary>
    private void DrawMainStrand(PixelCanvas canvas, Color color, int ribbon)
    {
        List<Vector2> points = _strand.Evaluate();
        _line.Color = color;
        for (int dy = -1; dy <= 1; dy++)
            for (int i = 1; i < points.Count; i++)
            {
                _line.Start = ToPoint(points[i - 1] + new Vector2(0, dy));
                _line.End = ToPoint(points[i] + new Vector2(0, dy));
                _line.Draw(canvas);
            }

        _dot.Color = color;
        for (int bead = 0; bead < Beads; bead++)
        {
            double t = (_phase * 0.09 + bead / (double)Beads) % 1;
            if (ribbon == 1) t = 1 - t;
            _dot.Center = ToPoint(points[(int)(t * (points.Count - 1))]);
            for (_dot.Radius = 2 + (int)(4 * _audio.Treble); _dot.Radius > 0; _dot.Radius--) _dot.Draw(canvas);
        }
    }

    /// <summary>Anillo B-Spline cerrado (repite sus primeros puntos) con ecos hacia afuera.</summary>
    private void DrawRing(PixelCanvas canvas, VisualSettings s)
    {
        float unit = Math.Min(canvas.Width, canvas.Height);
        var center = new Vector2(canvas.Width / 2f, canvas.Height / 2f);
        for (int echo = RingEchoes - 1; echo >= 0; echo--)
        {
            float spread = 1 + echo * (0.07f + 0.16f * _pulse.Drive);
            _ring.ControlPoints.Clear();
            for (int i = 0; i < RingPoints + _ring.Degree; i++)
            {
                float a = (i % RingPoints) * MathF.Tau / RingPoints;
                float radius = 0.15f + 0.05f * _audio.Bass + 0.07f * _pulse.Drive
                    + (0.015f + 0.05f * _audio.Mid) * (float)Math.Sin(3 * a + _phase * 1.4 - echo * 0.25)
                    + 0.05f * _audio.Treble * (float)Math.Sin(5 * a - _phase * 2.2);
                float turn = a + (float)(_phase * 0.25 % Math.Tau);
                _ring.ControlPoints.Add(center + unit * spread * radius * new Vector2(MathF.Cos(turn), MathF.Sin(turn)));
            }
            Color tint = ColorMix.Blend(s.Secondary, s.Primary, echo / (float)RingEchoes);
            _ring.Color = ColorMix.Blend(s.Background, tint, _audio.Glow / (1 + echo * 0.9f));
            _ring.Draw(canvas);
        }
    }

    private static Point ToPoint(Vector2 p) => new((int)MathF.Round(p.X), (int)MathF.Round(p.Y));
}
