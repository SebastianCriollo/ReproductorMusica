using MusicPlayer.Core;

namespace MusicPlayer.Visualizers;

/// <summary>
/// PERSONA 3. Niveles de audio suavizados para que las figuras no salten entre frames.
/// Suben rapido y bajan despacio. El resultado depende del tiempo, no de los fotogramas por segundo.
/// </summary>
public sealed class SmoothedAudio
{
    private const float AttackRate = 18f, ReleaseRate = 5f;   // por segundo

    public float Bass { get; private set; }
    public float Mid { get; private set; }
    public float Treble { get; private set; }
    public float Rms { get; private set; }

    /// <summary>Cuanto deben moverse las figuras: 0 en silencio o pausa, 1 con musica.</summary>
    public float Motion => Math.Clamp(4 * Math.Max(Math.Max(Bass, Mid), Math.Max(Treble, Rms)), 0, 1);

    /// <summary>Intensidad del color: base visible en silencio y brillo completo con volumen alto.</summary>
    public float Glow => 0.5f + 0.5f * Math.Clamp(Rms * 3.5f, 0, 1);

    public void Update(AudioFeatures audio, float seconds)
    {
        Bass = Approach(Bass, audio.Bass, seconds);
        Mid = Approach(Mid, audio.Mid, seconds);
        Treble = Approach(Treble, audio.Treble, seconds);
        Rms = Approach(Rms, audio.Rms, seconds);
    }

    private static float Approach(float current, float input, float seconds)
    {
        float target = float.IsFinite(input) ? Math.Clamp(input, 0, 1) : 0;
        float rate = target > current ? AttackRate : ReleaseRate;
        float next = current + (target - current) * (1 - MathF.Exp(-seconds * rate));
        return next < 0.0005f ? 0 : next;   // el silencio llega a cero exacto y la figura se detiene
    }

    /// <summary>Segundos validos para animar: descarta NaN y limita las pausas largas a 0.1 s.</summary>
    public static float SafeSeconds(double dt) => double.IsFinite(dt) ? (float)Math.Clamp(dt, 0, 0.1) : 0;
}
