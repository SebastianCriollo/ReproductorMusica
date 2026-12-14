using MusicPlayer.Core;

namespace MusicPlayer.Visualizers;

/// <summary>Recupera contraste de bandas en dB y detecta ataques sin alterar el audio compartido.</summary>
public sealed class AudioPulseTracker
{
    private float[] _previousBands = Array.Empty<float>();
    private float _previousEnergy, _averageEnergy, _averageFlux, _cooldown;
    public float Drive { get; private set; }
    public float Impact { get; private set; }
    public bool IsBeat { get; private set; }

    public void Update(AudioFeatures audio, float seconds)
    {
        IsBeat = false;
        if (!float.IsFinite(seconds) || seconds <= 0) return;
        seconds = Math.Min(seconds, 0.1f);
        _cooldown = Math.Max(0, _cooldown - seconds);
        Impact *= MathF.Exp(-seconds * 9);
        if (_previousBands.Length != audio.Bands.Length)
            _previousBands = new float[audio.Bands.Length];

        float energy = 0, positiveFlux = 0;
        int count = 0;
        for (int i = 0; i < audio.Bands.Length; i++)
        {
            float hz = 20 * MathF.Pow(800, (i + 0.5f) / audio.Bands.Length);
            if (hz < 40 || hz >= 250) continue;
            float amplitude = Linear(audio.Bands[i]);
            energy += amplitude;
            positiveFlux += Math.Max(0, amplitude - _previousBands[i]);
            _previousBands[i] = amplitude;
            count++;
        }
        if (count > 0) { energy /= count; positiveFlux /= count; }
        // Permite usar el efecto con proveedores que solo entregan Bass, sin bandas.
        if (energy == 0)
        {
            energy = Linear(audio.Bass);
            positiveFlux = Math.Max(0, energy - _previousEnergy);
        }
        _previousEnergy = energy;

        float flux = positiveFlux / Math.Max(0.002f, energy);
        bool audible = energy > 0.0015f;
        float threshold = Math.Max(0.045f, _averageFlux * 1.45f);
        if (audible && flux > threshold && _cooldown == 0)
        {
            IsBeat = true;
            Impact = Math.Clamp(0.55f + flux * 1.8f, 0, 1);
            _cooldown = 0.18f;
        }
        _averageFlux += (flux - _averageFlux) * (1 - MathF.Exp(-seconds * 2));
        float contrast = Math.Clamp((energy - _averageEnergy * 0.8f)
            / Math.Max(0.003f, _averageEnergy * 0.65f), 0, 1);
        _averageEnergy += (energy - _averageEnergy) * (1 - MathF.Exp(-seconds * 2));
        float target = audible ? Math.Clamp(contrast * 0.6f + Impact * 0.7f, 0, 1) : 0;
        // Ataque rapido y retorno corto: que el golpe se lea como expansion/contraccion.
        Drive += (target - Drive) * (1 - MathF.Exp(-seconds * (target > Drive ? 40 : 14)));
    }

    // FftAnalyzer normaliza -70..0 dB a 0..1. Invertir esa escala evita que los
    // promedios comprimidos en dB oculten los cambios de amplitud entre golpes.
    private static float Linear(float level) => !float.IsFinite(level) || level <= 0 ? 0
        : MathF.Pow(10, (Math.Clamp(level, 0, 1) - 1) * 3.5f);
}
