using MusicPlayer.Audio;
using MusicPlayer.Core;
using MusicPlayer.Visualizers;

namespace MusicPlayer.UI;

/// <summary>
/// PERSONA D. Interfaz segun el diseno de Figma. Esqueleto: lienzo + timer a 60 fps.
/// TODO: botones play/pause/stop, slider volumen y progreso, ComboBox de efectos y colores, tema oscuro.
/// </summary>
public sealed class MainForm : Form
{
    private readonly PictureBox _view = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private readonly AudioPlayer _player = new();
    private readonly List<IVisualizer> _visualizers = new() { new WaveformVisualizer() };
    private readonly VisualSettings _settings = new();
    private PixelCanvas _canvas = new(960, 540);

    public MainForm()
    {
        Text = "Reproductor de musica - Computacion Grafica";
        ClientSize = new Size(960, 540);
        BackColor = _settings.Background;
        Controls.Add(_view);
        _timer.Tick += (_, _) => Frame();
        _timer.Start();
    }

    private void Frame()
    {
        var features = _player.GetFeatures();
        _visualizers[0].Render(_canvas, features, _settings, _timer.Interval / 1000.0);
        var old = _view.Image;
        _view.Image = _canvas.ToBitmap();
        old?.Dispose();
    }

    protected override void OnFormClosed(FormClosedEventArgs e) { _player.Dispose(); base.OnFormClosed(e); }
}
