namespace MusicPlayer.Audio;

/// <summary>PERSONA A. FFT (puede usar NAudio.Dsp.FastFourierTransform), ventana Hann, agrupar en bandas.</summary>
public sealed class FftAnalyzer
{
    public float[] ComputeBands(float[] samples, int bandCount) => new float[bandCount];
}
