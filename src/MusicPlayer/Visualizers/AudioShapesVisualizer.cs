using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>Graves: escala; medios: giro; agudos: desplazamiento y color.</summary>
public sealed class AudioShapesVisualizer : IVisualizer
{
    public string Name => "Figuras sincronizadas";
    private float _angle;
    private readonly Circle _circle = new();
    private readonly Ellipse _ellipse = new();
    private readonly PolygonTransform _transform = new();
    private readonly Polygon _hexagon = Polygon.Regular(Vector2.Zero, 1, 6, 0, Color.White);

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings settings, double dt)
    {
        canvas.Clear(settings.Background);
        if (canvas.Width < 4 || canvas.Height < 4) return;
        float bass = Level(audio.Bass), mid = Level(audio.Mid), treble = Level(audio.Treble);
        float seconds = double.IsFinite(dt) ? (float)Math.Clamp(dt, 0, 0.1) : 0;
        _angle = (_angle + seconds * mid * 2) % (2 * MathF.PI);
        float size = Math.Min(canvas.Width, canvas.Height) * 0.16f;
        var center = new Vector2(canvas.Width * 0.5f + MathF.Sin(_angle) * size * treble,
            canvas.Height * 0.5f + MathF.Cos(_angle) * size * treble * 0.5f);
        Color color = Color.FromArgb(
            (int)(settings.Primary.R * (1 - treble) + settings.Secondary.R * treble),
            (int)(settings.Primary.G * (1 - treble) + settings.Secondary.G * treble),
            (int)(settings.Primary.B * (1 - treble) + settings.Secondary.B * treble));

        _circle.Center = Point.Round(new PointF(center.X, center.Y));
        _circle.Radius = Math.Max(1, (int)(size * (0.5f + bass * 0.5f)));
        _circle.Color = color;
        _ellipse.Center = _circle.Center;
        _ellipse.RadiusX = Math.Max(1, (int)(size * (1.2f + mid * 0.4f)));
        _ellipse.RadiusY = Math.Max(1, (int)(size * (0.6f + treble * 0.4f)));
        _ellipse.Color = settings.Secondary;
        _hexagon.Color = color;
        Polygon polygon = _transform.Apply(_hexagon, center,
            new Vector2(size * (1.4f + bass * 0.5f), size * (1.4f + bass * 0.5f)), _angle);

        // Polimorfismo: todas las figuras comparten el contrato Shape.Draw.
        Shape[] shapes = { polygon, _ellipse, _circle };
        foreach (Shape shape in shapes) shape.Draw(canvas);
        new FloodFill(color).Fill(canvas, _circle.Center.X, _circle.Center.Y);
    }

    private static float Level(float value) => float.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
}
