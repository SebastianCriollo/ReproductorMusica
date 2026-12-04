using MusicPlayer.Core;

namespace MusicPlayer.Audio;

/// <summary>
/// PERSONA A. Reproductor con NAudio (AudioFileReader + WaveOutEvent).
/// TODO: Load(path), Play, Pause, Stop, Volume, posicion/duracion, y exponer
/// GetFeatures() usando una ISampleProvider que intercepte las muestras y las pase a FftAnalyzer.
/// </summary>
public sealed class AudioPlayer : IDisposable
{
    public void Load(string path) => throw new NotImplementedException();
    public void Play() => throw new NotImplementedException();
    public void Pause() => throw new NotImplementedException();
    public void Stop() => throw new NotImplementedException();
    public float Volume { get; set; } = 0.8f;
    public TimeSpan Position => TimeSpan.Zero;
    public TimeSpan Duration => TimeSpan.Zero;
    public AudioFeatures GetFeatures() => new();
    public void Dispose() { }
}
