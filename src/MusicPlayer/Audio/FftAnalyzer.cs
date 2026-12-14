using NAudio.Dsp;

namespace MusicPlayer.Audio;

/// <summary>
/// Analisis de frecuencias con FFT (NAudio.Dsp, permitido por el enunciado).
/// Pasos: ventana de Hann -> FFT -> magnitud en dB -> agrupacion en bandas logaritmicas -> suavizado temporal.
/// </summary>
public sealed class FftAnalyzer
{
    public const int FftSize = 2048;              // 2^11 muestras (~46 ms a 44.1 kHz)
    private const int M = 11;
    private const float MinFreq = 20f, MaxFreq = 16000f;
    private const float MinDb = -70f, MaxDb = 0f;
    /// <summary>Cuanto conserva cada banda del frame anterior al bajar (caida suave, 0..1).</summary>
    public float Decay { get; set; } = 0.85f;

    private readonly Complex[] _buffer = new Complex[FftSize];
    private float[] _bands = Array.Empty<float>();

    public sealed record Result(float[] Bands, float Bass, float Mid, float Treble);

    /// <param name="samples">Al menos FftSize muestras mono (se usan las ultimas FftSize).</param>
    public Result Analyze(float[] samples, int sampleRate, int bandCount)
    {
        if (_bands.Length != bandCount) _bands = new float[bandCount];
        int start = Math.Max(0, samples.Length - FftSize);

        // 1) Ventana de Hann para reducir la fuga espectral
        for (int i = 0; i < FftSize; i++)
        {
            float s = start + i < samples.Length ? samples[start + i] : 0f;
            _buffer[i].X = s * (float)FastFourierTransform.HannWindow(i, FftSize);
            _buffer[i].Y = 0;
        }

        // 2) FFT (NAudio escala el resultado por 1/N en la transformada directa)
        FastFourierTransform.FFT(true, M, _buffer);

        // 3) Magnitud normalizada 0..1 por bin (solo la mitad util: 0..N/2)
        int half = FftSize / 2;
        var level = new float[half];
        for (int k = 1; k < half; k++)
        {
            // *4: compensa el 1/2 del espectro de un solo lado y la ganancia 0.5 de Hann
            float mag = MathF.Sqrt(_buffer[k].X * _buffer[k].X + _buffer[k].Y * _buffer[k].Y) * 4f;
            float db = 20f * MathF.Log10(mag + 1e-9f);
            level[k] = Math.Clamp((db - MinDb) / (MaxDb - MinDb), 0f, 1f);
        }

        float binHz = sampleRate / (float)FftSize;
        int Bin(float hz) => Math.Clamp((int)(hz / binHz), 1, half - 1);

        // 4) Bandas logaritmicas (el oido percibe la frecuencia de forma logaritmica)
        for (int b = 0; b < bandCount; b++)
        {
            float f0 = MinFreq * MathF.Pow(MaxFreq / MinFreq, b / (float)bandCount);
            float f1 = MinFreq * MathF.Pow(MaxFreq / MinFreq, (b + 1) / (float)bandCount);
            int k0 = Bin(f0), k1 = Math.Max(k0, Bin(f1));
            float peak = 0;
            for (int k = k0; k <= k1; k++) peak = Math.Max(peak, level[k]);

            // 5) Suavizado: sube de inmediato, baja lentamente
            _bands[b] = Math.Max(peak, _bands[b] * Decay);
        }

        // Graves / medios / agudos: promedio de las bandas cuya frecuencia central cae en el rango
        float Avg(float lo, float hi)
        {
            float sum = 0; int n = 0;
            for (int b = 0; b < bandCount; b++)
            {
                float center = MinFreq * MathF.Pow(MaxFreq / MinFreq, (b + 0.5f) / bandCount);
                if (center >= lo && center < hi) { sum += _bands[b]; n++; }
            }
            return n == 0 ? 0 : sum / n;
        }

        return new Result((float[])_bands.Clone(), Avg(20, 250), Avg(250, 4000), Avg(4000, MaxFreq));
    }
}
