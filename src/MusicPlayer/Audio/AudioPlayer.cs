using MusicPlayer.Core;
using NAudio.Wave;

namespace MusicPlayer.Audio;

/// <summary>
/// Reproductor con NAudio: transporte (cargar, play, pausa, stop, volumen, posicion)
/// y extraccion de caracteristicas del audio (forma de onda, RMS, FFT por bandas).
/// </summary>
public sealed class AudioPlayer : IDisposable
{
    private AudioFileReader? _reader;
    private WaveOut? _out;
    private TapProvider? _tap;
    private float _volume = 0.8f;
    private readonly FftAnalyzer _fft = new();
    /// <summary>Numero de bandas de frecuencia que se entregan a los visualizadores.</summary>
    public int BandCount { get; set; } = 32;
    /// <summary>Ganancia aplicada a las caracteristicas (0.5 = poco reactivo, 2.5 = muy reactivo).</summary>
    public float Sensitivity { get; set; } = 1f;
    /// <summary>Suavizado temporal de las bandas (0.5 = nervioso, 0.97 = muy suave).</summary>
    public float Smoothing { get => _fft.Decay; set => _fft.Decay = Math.Clamp(value, 0f, 0.99f); }

    public event Action? PlaybackEnded;
    public bool IsPlaying => _out?.PlaybackState == PlaybackState.Playing;
    public bool IsLoaded => _reader != null;

    public void Load(string path)
    {
        Release();
        _reader = new AudioFileReader(path);
        _tap = new TapProvider(_reader);
        _out = new WaveOut();
        _out.Init(_tap);
        _out.Volume = _volume;
        _out.PlaybackStopped += (_, _) =>
        {
            if (_reader != null && _reader.Position >= _reader.Length) PlaybackEnded?.Invoke();
        };
    }

    public void Play() => _out?.Play();
    public void Pause() => _out?.Pause();
    public void Stop()
    {
        if (_out == null || _reader == null) return;
        _out.Stop();
        _reader.Position = 0;
    }

    public float Volume
    {
        get => _volume;
        set { _volume = Math.Clamp(value, 0f, 1f); if (_out != null) _out.Volume = _volume; }
    }

    public TimeSpan Position
    {
        get => _reader?.CurrentTime ?? TimeSpan.Zero;
        set { if (_reader != null) _reader.CurrentTime = value; }
    }

    public TimeSpan Duration => _reader?.TotalTime ?? TimeSpan.Zero;

    public AudioFeatures GetFeatures()
    {
        if (_tap == null) return new AudioFeatures { Bands = new float[BandCount] };
        var wave = _tap.Snapshot();
        bool playing = IsPlaying;
        if (!playing) Array.Clear(wave);   // en pausa la visualizacion se apaga

        double sum = 0;
        foreach (var s in wave) sum += s * s;
        var f = _fft.Analyze(wave, _tap.WaveFormat.SampleRate, BandCount);

        float k = Sensitivity;
        float G(float v) => Math.Clamp(v * k, 0f, 1f);
        var display = new float[wave.Length];
        for (int i = 0; i < wave.Length; i++) display[i] = Math.Clamp(wave[i] * k, -1f, 1f);

        return new AudioFeatures
        {
            Waveform = display,
            Rms = G((float)Math.Sqrt(sum / wave.Length)),
            Bands = Array.ConvertAll(f.Bands, G),
            Bass = G(f.Bass), Mid = G(f.Mid), Treble = G(f.Treble),
        };
    }

    private void Release()
    {
        _out?.Dispose(); _reader?.Dispose();
        _out = null; _reader = null; _tap = null;
    }

    public void Dispose() => Release();

    /// <summary>Pasa las muestras al reproductor y guarda las ultimas N (mezcla mono) para graficar.</summary>
    private sealed class TapProvider : ISampleProvider
    {
        private const int Size = FftAnalyzer.FftSize;
        private readonly ISampleProvider _src;
        private readonly float[] _ring = new float[Size];
        private int _pos;
        private readonly object _lock = new();
        public WaveFormat WaveFormat => _src.WaveFormat;
        public TapProvider(ISampleProvider src) => _src = src;

        public int Read(Span<float> buffer)
        {
            int n = _src.Read(buffer);
            int offset = 0;
            int ch = WaveFormat.Channels;
            lock (_lock)
                for (int i = 0; i + ch <= n; i += ch)
                {
                    float m = 0;
                    for (int c = 0; c < ch; c++) m += buffer[offset + i + c];
                    _ring[_pos] = m / ch;
                    _pos = (_pos + 1) % Size;
                }
            return n;
        }

        public float[] Snapshot()
        {
            var o = new float[Size];
            lock (_lock) for (int i = 0; i < Size; i++) o[i] = _ring[(_pos + i) % Size];
            return o;
        }
    }
}
