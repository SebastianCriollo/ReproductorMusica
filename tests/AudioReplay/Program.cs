using MusicPlayer.Audio;
using MusicPlayer.Core;
using MusicPlayer.Visualizers;
using NAudio.Wave;

if (args.Length == 0) throw new ArgumentException("AudioReplay ARCHIVO_AUDIO_O_VIDEO [carpeta_frames] [inicio_segundos]");
using var reader = new AudioFileReader(args[0]);
int channels = reader.WaveFormat.Channels, sampleRate = reader.WaveFormat.SampleRate;
var mono = new List<float>();
var block = new float[4096 * channels];
int read;
while ((read = reader.Read(block.AsSpan())) > 0)
    for (int i = 0; i + channels <= read; i += channels)
    {
        float sum = 0;
        for (int ch = 0; ch < channels; ch++) sum += block[i + ch];
        mono.Add(sum / channels);
    }
Console.WriteLine($"Audio decodificado: {sampleRate} Hz, {channels} canales, {mono.Count / (double)sampleRate:F2} s");
var analyzer = new FftAnalyzer();
var visualizer = new AudioShapesVisualizer();
var canvas = new PixelCanvas(800, 440);
var settings = new VisualSettings { Primary = Color.FromArgb(255, 76, 48), Secondary = Color.FromArgb(255, 183, 54), Background = Color.FromArgb(14, 6, 8) };
var levels = new List<AudioFeatures>();
float oldAverage = 0, cooldown = 0;
int oldBeats = 0;
int newBeats = 0, oldWindowBeats = 0, newWindowBeats = 0;
float minDrive = 1, maxDrive = 0;
var pulse = new AudioPulseTracker();
double previewStart = args.Length > 2 ? double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
string output = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "replay");
Directory.CreateDirectory(output);
using var csv = new StreamWriter(Path.Combine(output, "features.csv"));
csv.WriteLine("seconds,rms,bass,mid,treble,old_onset,new_onset,drive,impact");
for (int frame = 0; frame * (double)sampleRate / 60 < mono.Count; frame++)
{
    int end = (int)(frame * (double)sampleRate / 60);
    var wave = new float[FftAnalyzer.FftSize];
    double sum = 0;
    for (int i = 0; i < wave.Length; i++)
    {
        int index = end - wave.Length + i;
        wave[i] = index >= 0 && index < mono.Count ? mono[index] : 0;
        sum += wave[i] * wave[i];
    }
    var fft = analyzer.Analyze(wave, sampleRate, 32);
    var audio = new AudioFeatures { Waveform = wave, Bands = fft.Bands, Bass = fft.Bass, Mid = fft.Mid, Treble = fft.Treble, Rms = (float)Math.Sqrt(sum / wave.Length) };
    levels.Add(audio);
    const float dt = 1f / 60;
    cooldown = Math.Max(0, cooldown - dt);
    bool onset = audio.Bass > 0.09f && audio.Bass > oldAverage * 1.18f + 0.035f && cooldown == 0;
    if (onset) { oldBeats++; cooldown = 0.22f; }
    oldAverage += (audio.Bass - oldAverage) * (1 - MathF.Exp(-dt * 3));
    pulse.Update(audio, dt);
    if (pulse.IsBeat) newBeats++;
    if (frame / 60.0 >= 5.5 && frame / 60.0 < 10)
    {
        if (onset) oldWindowBeats++;
        if (pulse.IsBeat) newWindowBeats++;
        minDrive = Math.Min(minDrive, pulse.Drive);
        maxDrive = Math.Max(maxDrive, pulse.Drive);
    }
    csv.WriteLine(FormattableString.Invariant($"{frame / 60.0:F4},{audio.Rms:F5},{audio.Bass:F5},{audio.Mid:F5},{audio.Treble:F5},{(onset ? 1 : 0)},{(pulse.IsBeat ? 1 : 0)},{pulse.Drive:F5},{pulse.Impact:F5}"));
    if (args.Length > 1)
    {
        visualizer.Render(canvas, audio, settings, dt);
        // Seis segundos seleccionados, 30 fps; caracteristicas y render a 60 fps.
        int localFrame = frame - (int)(previewStart * 60);
        if (localFrame >= 0 && localFrame % 2 == 0 && localFrame < 360)
        {
            using var bitmap = canvas.ToBitmap();
            bitmap.Save(Path.Combine(output, $"frame-{localFrame / 2:D3}.png"));
        }
    }
}
Console.WriteLine($"Bass: {levels.Min(a => a.Bass):F3}..{levels.Max(a => a.Bass):F3}; RMS: {levels.Min(a => a.Rms):F3}..{levels.Max(a => a.Rms):F3}; disparos detector anterior: {oldBeats}");
Console.WriteLine($"Detector nuevo: {newBeats} ataques. Ventana 5.5..10 s: anterior={oldWindowBeats}, nuevo={newWindowBeats}, expansion={minDrive:F3}..{maxDrive:F3}");
Console.WriteLine($"CSV local: {Path.Combine(output, "features.csv")}");
