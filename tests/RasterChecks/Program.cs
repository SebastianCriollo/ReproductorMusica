using MusicPlayer.Core;
using MusicPlayer.Raster;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

var canvas = new PixelCanvas(81, 81);
bool White(int x, int y) => canvas.GetPixel(x, y).ToArgb() == Color.White.ToArgb();
foreach (int radius in new[] { 0, 1, 2, 8, 20 })
{
    canvas.Clear(Color.Black);
    new Circle(new Point(40, 40), radius, Color.White).Draw(canvas);
    Check(White(40 + radius, 40) && White(40, 40 - radius), "Extremos del circulo");
    for (int y = 0; y < 81; y++)
        for (int x = 0; x < 81; x++)
            if (White(x, y))
            {
                Check(White(80 - x, y) && White(y, x), "Simetria de ocho octantes");
                Check(Math.Abs(Math.Sqrt((x - 40) * (x - 40) + (y - 40) * (y - 40)) - radius) <= 0.75,
                    "Error radial menor a un pixel");
            }
}
foreach (var (rx, ry) in new[] { (0, 0), (0, 8), (9, 0), (1, 20), (20, 1), (8, 15), (15, 8) })
{
    canvas.Clear(Color.Black);
    new Ellipse(new Point(40, 40), rx, ry, Color.White).Draw(canvas);
    Check(White(40 + rx, 40) && White(40, 40 + ry), "Extremos de la elipse");
    for (int y = 0; y < 81; y++)
        for (int x = 0; x < 81; x++)
            if (White(x, y)) Check(White(80 - x, y) && White(x, 80 - y), "Simetria de la elipse");
}
Console.WriteLine("OK: punto medio, extremos, radios degenerados y simetrias.");

// Poligono cerrado: el relleno no debe escapar al exterior.
canvas.Clear(Color.Black);
new Polygon(new[] { new System.Numerics.Vector2(10, 10), new(70, 10), new(70, 70), new(10, 70) }, Color.White).Draw(canvas);
new FloodFill(Color.Red).Fill(canvas, 40, 40);
Check(canvas.GetPixel(11, 11).ToArgb() == Color.Red.ToArgb(), "Interior relleno");
Check(canvas.GetPixel(9, 40).ToArgb() == Color.Black.ToArgb() && White(10, 40), "Contorno cerrado");
new FloodFill(Color.Red).Fill(canvas, 40, 40);
new FloodFill(Color.Red).Fill(canvas, -1, 40);
canvas.Clear(Color.Black);
canvas.Viewport = new Rectangle(10, 10, 20, 20);
new FloodFill(Color.Blue).Fill(canvas, 15, 15);
Check(canvas.Pixels.Count(p => p == Color.Blue.ToArgb()) == 400, "Relleno limitado al viewport");
canvas.Viewport = new Rectangle(0, 0, 81, 81);
var large = new PixelCanvas(800, 600);
large.Clear(Color.Black);
new FloodFill(Color.Red).Fill(large, 0, 0);
Check(large.Pixels.All(p => p == Color.Red.ToArgb()), "Relleno grande sin recursion");
Console.WriteLine("OK: poligonos, region cerrada, viewport y relleno de 480000 pixeles.");

var settings = new VisualSettings { Primary = Color.Lime, Secondary = Color.Magenta, Background = Color.Black };
var spectrum = new MusicPlayer.Visualizers.SpectrumBarsVisualizer();
spectrum.Render(canvas, new AudioFeatures { Bands = new[] { 0f, 0.5f, 1f } }, settings, 0);
Check(canvas.GetPixel(0, 80).ToArgb() == Color.Black.ToArgb(), "Banda silenciosa");
Check(canvas.GetPixel(54, 8).ToArgb() == Color.Magenta.ToArgb(), "Banda maxima y paleta secundaria");
spectrum.Render(canvas, new AudioFeatures { Bands = Array.Empty<float>() }, settings, 0);
Check(canvas.Pixels.All(p => p == Color.Black.ToArgb()), "Espectro vacio limpia el frame");
spectrum.Render(new PixelCanvas(1, 1), new AudioFeatures { Bands = new[] { float.NaN, 2f, -1f } }, settings, 0);
Console.WriteLine("OK: espectro, silencio, bandas variables, colores y canvas pequeno.");

var shapes = new MusicPlayer.Visualizers.AudioShapesVisualizer();
shapes.Render(canvas, new AudioFeatures(), settings, 0);
int[] silent = (int[])canvas.Pixels.Clone();
shapes.Render(canvas, new AudioFeatures { Bass = 1, Mid = 1, Treble = 1 }, settings, 0.1);
Check(!silent.SequenceEqual(canvas.Pixels), "Figuras reaccionan al audio");
Check(canvas.GetPixel(0, 0).ToArgb() == Color.Black.ToArgb(), "Relleno no escapa del circulo");
foreach (int side in new[] { 1, 4, 16, 81 })
    shapes.Render(new PixelCanvas(side, side), new AudioFeatures { Bass = 1, Mid = 1, Treble = 1 }, settings, 0.016);
Console.WriteLine("OK: figuras reactivas, relleno y cambios de tamano.");

var transform = new PolygonTransform();
var source = new Polygon(new[] { new System.Numerics.Vector2(1, 0) }, Color.White);
var transformed = transform.Apply(source, new(10, 20), new(2, 3), MathF.PI / 2);
Check(System.Numerics.Vector2.Distance(transformed.Vertices[0], new(10, 22)) < 0.0001f, "Orden escala-rotacion-traslacion");
Check(source.Vertices[0] == new System.Numerics.Vector2(1, 0), "Vertices originales inmutados");
Console.WriteLine($"OK: transformaciones. Matrix3 disponible: {PolygonTransform.Matrix3Available}");
// Un grave sostenido con medios a cero debe seguir produciendo movimiento visible.
var orbital = new MusicPlayer.Visualizers.AudioShapesVisualizer();
var scene = new PixelCanvas(640, 360);
var sustained = new AudioFeatures { Bass = 0.35f, Mid = 0, Treble = 0.15f, Rms = 0.12f };
for (int i = 0; i < 90; i++) orbital.Render(scene, sustained, settings, 1.0 / 60);
int[] beforeMotion = (int[])scene.Pixels.Clone();
for (int i = 0; i < 20; i++) orbital.Render(scene, sustained, settings, 1.0 / 60);
Check(beforeMotion.Where((pixel, i) => pixel != scene.Pixels[i]).Count() > 1500,
    "Movimiento visible con medios a cero");
orbital.Render(scene, sustained, settings, 0);
int[] frozen = (int[])scene.Pixels.Clone();
orbital.Render(scene, sustained, settings, 0);
Check(frozen.SequenceEqual(scene.Pixels), "dt cero no avanza la animacion");
for (int i = 0; i < 300; i++) orbital.Render(scene, new AudioFeatures(), settings, 1.0 / 60);
int[] resting = (int[])scene.Pixels.Clone();
for (int i = 0; i < 30; i++) orbital.Render(scene, new AudioFeatures(), settings, 1.0 / 60);
Check(resting.Where((pixel, i) => pixel != scene.Pixels[i]).Count() < 100, "Reposo despues del silencio");
orbital.Render(scene, new AudioFeatures { Bass = float.NaN, Mid = float.PositiveInfinity }, settings, double.NaN);
Console.WriteLine("OK: movimiento con medios bajos, dt cero, silencio y valores no finitos.");

foreach (int fps in new[] { 30, 60, 120 })
{
    var tracker = new MusicPlayer.Visualizers.AudioPulseTracker();
    int beats = 0;
    float minimum = 1, maximum = 0;
    for (int frame = 0; frame < fps * 6; frame++)
    {
        float phase = frame / (float)fps % 0.5f;
        // Variacion pequena sobre un nivel alto en dB, como en musica comprimida.
        float bassLevel = 0.72f + 0.04f * MathF.Exp(-phase * 25);
        float[] bands = fps == 30 ? Array.Empty<float>() : new float[32];
        for (int i = 0; i < bands.Length; i++)
        {
            float hz = 20 * MathF.Pow(800, (i + 0.5f) / bands.Length);
            bands[i] = hz >= 40 && hz < 250 ? bassLevel : 0.25f;
        }
        var audio = new AudioFeatures { Bands = bands, Bass = bassLevel };
        tracker.Update(audio, 1f / fps);
        if (tracker.IsBeat) beats++;
        if (frame > fps)
        {
            minimum = Math.Min(minimum, tracker.Drive);
            maximum = Math.Max(maximum, tracker.Drive);
        }
    }
    Check(beats >= 10 && beats <= 13, $"Detectar golpes comprimidos a {fps} fps: {beats}");
    Check(maximum - minimum > 0.25f, "Contraste visible de expansion entre golpes");
}
var steadyTracker = new MusicPlayer.Visualizers.AudioPulseTracker();
int steadyBeats = 0;
for (int i = 0; i < 360; i++)
{
    steadyTracker.Update(new AudioFeatures { Bands = Array.Empty<float>(), Bass = 0.8f }, 1f / 60);
    if (steadyTracker.IsBeat) steadyBeats++;
}
Check(steadyBeats == 1, "Un nivel constante solo tiene un ataque inicial");
for (int i = 0; i < 300; i++) steadyTracker.Update(new AudioFeatures(), 1f / 60);
Check(steadyTracker.Drive < 0.0001f && steadyTracker.Impact < 0.0001f && !steadyTracker.IsBeat,
    "Silencio sin golpes artificiales");
Console.WriteLine("OK: graves comprimidos a 30/60/120 fps, expansion, nivel sostenido y silencio.");
var trebleTracker = new MusicPlayer.Visualizers.AudioPulseTracker();
var trebleOnly = new float[32];
for (int i = 20; i < trebleOnly.Length; i++) trebleOnly[i] = 0.9f;
trebleTracker.Update(new AudioFeatures { Bands = trebleOnly, Treble = 0.9f, Rms = 0.2f }, 1f / 60);
Check(!trebleTracker.IsBeat && trebleTracker.Drive == 0, "Los agudos solos no disparan impactos de graves");

if (args.Contains("--animation"))
{
    string frames = Path.Combine(AppContext.BaseDirectory, "preview-frames");
    Directory.CreateDirectory(frames);
    var animated = new MusicPlayer.Visualizers.AudioShapesVisualizer();
    var preview = new PixelCanvas(800, 440);
    var palette = new VisualSettings { Primary = Color.FromArgb(255, 76, 48), Secondary = Color.FromArgb(255, 183, 54), Background = Color.FromArgb(14, 6, 8) };
    var watch = System.Diagnostics.Stopwatch.StartNew();
    double renderMs = 0;
    for (int frame = 0; frame < 90; frame++)
    {
        float t = frame / 30f;
        float kick = MathF.Exp(-(t % 0.5f) * 13);
        var audio = new AudioFeatures { Bass = 0.12f + 0.75f * kick, Mid = 0.3f + 0.15f * MathF.Sin(t * 4), Treble = 0.2f + 0.3f * MathF.Abs(MathF.Sin(t * 9)), Rms = 0.2f };
        double start = watch.Elapsed.TotalMilliseconds;
        animated.Render(preview, audio, palette, 1.0 / 30);
        renderMs += watch.Elapsed.TotalMilliseconds - start;
        using var bitmap = preview.ToBitmap();
        bitmap.Save(Path.Combine(frames, $"frame-{frame:D3}.png"));
    }
    Console.WriteLine($"Preview: {renderMs / 90:F2} ms/frame de render a 800x440; {frames}");
}
if (args.Contains("--images"))
{
    var preview = new PixelCanvas(640, 360);
    spectrum.Render(preview, new AudioFeatures { Bands = Enumerable.Range(0, 32).Select(i => 0.1f + 0.85f * MathF.Abs(MathF.Sin(i * 0.32f))).ToArray() }, settings, 0);
    using (var bitmap = preview.ToBitmap()) bitmap.Save("docs/img/raster-espectro.png");
    shapes.Render(preview, new AudioFeatures { Bass = 0.8f, Mid = 0.7f, Treble = 0.6f }, settings, 0.05);
    using (var bitmap = preview.ToBitmap()) bitmap.Save("docs/img/raster-figuras.png");
}
