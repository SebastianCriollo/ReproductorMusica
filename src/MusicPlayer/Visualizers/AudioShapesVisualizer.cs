using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>Escena orbital con coronas en contrarrotacion y respuesta al audio.</summary>
public sealed class AudioShapesVisualizer : IVisualizer
{
    public string Name => "Figuras sincronizadas";
    private float _phase, _bass, _mid, _treble;
    private float _bassAverage, _beatCooldown, _burst;
    private readonly float[] _rings = Enumerable.Repeat(-1f, 5).ToArray();
    private int _nextRing;
    private int[] _glow = Array.Empty<int>();
    private readonly PolygonTransform _transform = new();
    private readonly Polygon _hexagon = Polygon.Regular(Vector2.Zero, 1, 6, 0, Color.White);
    private readonly Line _line = new();
    private readonly Circle _circle = new();
    private readonly Ellipse _ellipse = new();

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings settings, double dt)
    {
        canvas.Clear(settings.Background);
        if (canvas.Width < 4 || canvas.Height < 4) return;
        float seconds = double.IsFinite(dt) ? (float)Math.Clamp(dt, 0, 0.1) : 0;
        float attack = 1 - MathF.Exp(-seconds * 22);
        _bass += (Level(audio.Bass) - _bass) * attack;
        _mid += (Level(audio.Mid) - _mid) * attack;
        _treble += (Level(audio.Treble) - _treble) * attack;
        float energy = Math.Max(Level(audio.Rms) * 2, Math.Max(_bass, Math.Max(_mid, _treble)));
        float motion = Math.Clamp(energy * 6, 0, 1);
        _beatCooldown = Math.Max(0, _beatCooldown - seconds);
        _burst *= MathF.Exp(-seconds * 5);
        float rawBass = Level(audio.Bass);
        // Onsets relativos al nivel reciente: un grave sostenido no dispara cada frame.
        if (seconds > 0 && rawBass > 0.09f && rawBass > _bassAverage * 1.18f + 0.035f && _beatCooldown == 0)
        {
            _burst = Math.Clamp((rawBass - _bassAverage) * 3, 0.3f, 1);
            _rings[_nextRing] = 0;
            _nextRing = (_nextRing + 1) % _rings.Length;
            _beatCooldown = 0.22f;
        }
        _bassAverage += (rawBass - _bassAverage) * (1 - MathF.Exp(-seconds * 3));
        // Impulso base durante musica: el giro sigue visible con medios bajos.
        _phase = (_phase + seconds * motion * (0.45f + _mid * 1.8f)) % (MathF.PI * 20);
        float unit = Math.Min(canvas.Width, canvas.Height);
        var center = new Vector2(canvas.Width * 0.5f, canvas.Height * 0.5f);
        Color primary = settings.Primary, secondary = settings.Secondary;
        Color highlight = Mix(Mix(primary, secondary, 0.45f), Color.White, 0.65f);

        // Frentes expansivos y chispas radiales: nacen del golpe, no de un reloj fijo.
        for (int ring = 0; ring < _rings.Length; ring++)
        {
            if (_rings[ring] < 0) continue;
            _rings[ring] += seconds;
            float age = _rings[ring] / 1.2f;
            if (age >= 1) { _rings[ring] = -1; continue; }
            float radius = unit * (0.13f + age * 0.48f);
            Color tint = Mix(settings.Background, ring % 2 == 0 ? primary : secondary,
                (1 - age) * 0.65f);
            _ellipse.Center = new Point((int)center.X, (int)center.Y);
            _ellipse.RadiusX = Math.Max(1, (int)(radius * 1.35f));
            _ellipse.RadiusY = Math.Max(1, (int)(radius * 0.8f));
            _ellipse.Color = tint;
            _ellipse.Draw(canvas);
            for (int spark = 0; spark < 18; spark++)
            {
                float a = spark * MathF.Tau / 18 + ring * 0.37f;
                Vector2 direction = new(MathF.Cos(a) * 1.35f, MathF.Sin(a) * 0.8f);
                Vector2 tip = center + direction * radius;
                Segment(canvas, tip - direction * unit * (0.012f + age * 0.03f), tip, tint);
            }
        }

        // Constelacion tenue que ocupa el ancho sin dibujar otra onda o espectro.
        for (int i = 0; i < 58; i++)
        {
            float x = canvas.Width * (0.04f + 0.92f * Fraction(i * 0.618034f));
            float y = canvas.Height * (0.08f + 0.84f * Fraction(i * 0.414214f));
            float twinkle = 0.08f + 0.12f * (0.5f + 0.5f * MathF.Sin(_phase * 2 + i));
            canvas.SetPixel((int)x, (int)y, Mix(settings.Background, secondary, twinkle));
        }

        // Elipses rotadas discretizadas con nuestros segmentos Bresenham.
        for (int orbit = 0; orbit < 3; orbit++)
        {
            float tilt = (orbit - 1) * 0.48f + MathF.Sin(_phase * 0.4f) * 0.12f;
            float rx = Math.Min(canvas.Width * 0.42f, unit * 0.82f);
            float ry = unit * (0.13f + orbit * 0.025f + _bass * 0.045f);
            Color tint = Mix(primary, secondary, orbit / 2f);
            Vector2 previous = Orbit(0, rx, ry, tilt) + center;
            for (int step = 1; step <= 100; step++)
            {
                float a = step * MathF.Tau / 100;
                Vector2 point = Orbit(a, rx, ry, tilt) + center;
                float light = 0.16f + 0.32f * MathF.Pow(0.5f + 0.5f * MathF.Cos(a - _phase * (orbit + 1)), 3);
                Segment(canvas, previous, point, Mix(settings.Background, tint, light));
                previous = point;
            }
            for (int satellite = 0; satellite < 3; satellite++)
            {
                float a = _phase * (orbit % 2 == 0 ? 1 : -1) * (1 + orbit * 0.22f)
                    + satellite * MathF.Tau / 3 + orbit;
                Vector2 point = center + Orbit(a, rx, ry, tilt);
                float radius = Math.Max(1, unit * (0.006f + _treble * 0.009f));
                Polygon.Regular(point, radius, 4, a, highlight).Draw(canvas);
                Segment(canvas, point - new Vector2(radius * 2, 0), point + new Vector2(radius * 2, 0), tint);
            }
        }

        // Coronas en sentidos opuestos con ecos geometricos.
        for (int layer = 5; layer >= 0; layer--)
        {
            float radius = unit * (0.20f + layer * 0.018f + _bass * 0.065f + _burst * 0.028f);
            float direction = layer % 2 == 0 ? 1 : -1;
            _hexagon.Color = Mix(settings.Background, layer % 2 == 0 ? primary : secondary,
                layer < 2 ? 0.92f : 0.12f + (5 - layer) * 0.045f);
            Polygon polygon = _transform.Apply(_hexagon, center, new Vector2(radius), direction * _phase + layer * 0.11f);
            polygon.Draw(canvas);
            if (layer < 2)
                foreach (Vector2 vertex in polygon.Vertices)
                    Segment(canvas, center + (vertex - center) * 0.82f, vertex, highlight);
        }

        // Nucleo pequeno: Flood Fill y punto medio sin tapar la composicion.
        _circle.Center = new Point((int)center.X, (int)center.Y);
        _circle.Radius = Math.Max(1, (int)(unit * (0.032f + _bass * 0.025f)));
        _circle.Color = highlight;
        _circle.Draw(canvas);
        new FloodFill(Mix(settings.Background, primary, 0.6f)).Fill(canvas, _circle.Center.X, _circle.Center.Y);
        for (int ring = 0; ring < 3; ring++)
        {
            _circle.Radius = Math.Max(1, (int)(unit * (0.087f + ring * 0.014f + _bass * 0.035f)));
            _circle.Color = Mix(settings.Background, ring == 0 ? highlight : primary, 0.65f / (ring + 1));
            _circle.Draw(canvas);
        }
        _ellipse.Center = _circle.Center;
        _ellipse.RadiusX = Math.Max(1, (int)(unit * (0.14f + _mid * 0.04f)));
        _ellipse.RadiusY = Math.Max(1, (int)(unit * (0.06f + _treble * 0.025f)));
        _ellipse.Color = Mix(settings.Background, secondary, 0.7f);
        _ellipse.Draw(canvas);
        Bloom(canvas, settings.Background);
    }

    // Halo raster propio. Conserva el trazo nitido y no usa filtros ni motores graficos.
    private void Bloom(PixelCanvas canvas, Color background)
    {
        if (_glow.Length != canvas.Pixels.Length) _glow = new int[canvas.Pixels.Length];
        Array.Copy(canvas.Pixels, _glow, _glow.Length);
        Rectangle bounds = Rectangle.Intersect(canvas.Viewport, new Rectangle(0, 0, canvas.Width, canvas.Height));
        for (int y = bounds.Top; y < bounds.Bottom; y++)
            for (int x = bounds.Left; x < bounds.Right; x++)
            {
                int pixel = canvas.Pixels[y * canvas.Width + x];
                int r = (pixel >> 16) & 255, g = (pixel >> 8) & 255, b = pixel & 255;
                if (Math.Max(r - background.R, Math.Max(g - background.G, b - background.B)) < 90) continue;
                for (int offset = -2; offset <= 2; offset++)
                {
                    Spread(x + offset, y, Math.Abs(offset));
                    Spread(x, y + offset, Math.Abs(offset));
                }

                void Spread(int px, int py, int distance)
                {
                    if (distance == 0 || !bounds.Contains(px, py)) return;
                    float strength = distance == 1 ? 0.30f : 0.10f;
                    int index = py * canvas.Width + px, old = _glow[index];
                    int nr = Math.Max((old >> 16) & 255, (int)(background.R + (r - background.R) * strength));
                    int ng = Math.Max((old >> 8) & 255, (int)(background.G + (g - background.G) * strength));
                    int nb = Math.Max(old & 255, (int)(background.B + (b - background.B) * strength));
                    _glow[index] = unchecked((int)0xff000000) | (nr << 16) | (ng << 8) | nb;
                }
            }
        // Las escrituras finales siguen respetando SetPixel y el viewport del proyecto.
        for (int y = bounds.Top; y < bounds.Bottom; y++)
            for (int x = bounds.Left; x < bounds.Right; x++)
                if (_glow[y * canvas.Width + x] != canvas.Pixels[y * canvas.Width + x])
                    canvas.SetPixel(x, y, Color.FromArgb(_glow[y * canvas.Width + x]));
    }

    private void Segment(PixelCanvas canvas, Vector2 a, Vector2 b, Color color)
    {
        _line.Start = new Point((int)MathF.Round(a.X), (int)MathF.Round(a.Y));
        _line.End = new Point((int)MathF.Round(b.X), (int)MathF.Round(b.Y));
        _line.Color = color;
        _line.Draw(canvas);
    }

    private static Vector2 Orbit(float angle, float rx, float ry, float tilt)
    {
        float x = MathF.Cos(angle) * rx, y = MathF.Sin(angle) * ry;
        return new Vector2(x * MathF.Cos(tilt) - y * MathF.Sin(tilt), x * MathF.Sin(tilt) + y * MathF.Cos(tilt));
    }
    private static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    private static float Fraction(float value) => value - MathF.Floor(value);
    private static float Level(float value) => float.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
}
