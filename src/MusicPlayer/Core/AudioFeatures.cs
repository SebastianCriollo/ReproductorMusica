namespace MusicPlayer.Core;

/// <summary>Contrato entre el modulo de audio (Persona A) y los visualizadores (B, C).</summary>
public sealed class AudioFeatures
{
    /// <summary>Muestras recientes de la forma de onda, valores -1..1.</summary>
    public float[] Waveform { get; init; } = Array.Empty<float>();
    /// <summary>Magnitud por banda de frecuencia (resultado FFT agrupado), valores 0..1.</summary>
    public float[] Bands { get; init; } = new float[32];
    /// <summary>Amplitud RMS 0..1.</summary>
    public float Rms { get; init; }
    /// <summary>Energia en graves / medios / agudos, 0..1.</summary>
    public float Bass { get; init; }
    public float Mid { get; init; }
    public float Treble { get; init; }
}
