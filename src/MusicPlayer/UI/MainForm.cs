using MusicPlayer.Audio;
using MusicPlayer.Core;
using MusicPlayer.Visualizers;

namespace MusicPlayer.UI;

/// <summary>
/// PERSONA D. Interfaz basada en el diseno DreamMusic (docs/figma/diseno-referencia.png):
/// izquierda = menu y efectos, centro = visualizador + biblioteca, derecha = colores y "Now Playing".
/// </summary>
public sealed class MainForm : Form
{
    private readonly AudioPlayer _player = new();
    private readonly List<IVisualizer> _visualizers = VisualizerRegistry.CreateAll();
    private readonly VisualSettings _settings = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private PixelCanvas _canvas = new(640, 300);
    private IVisualizer _current;

    private readonly PictureBox _view = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage, BackColor = Color.Black };
    private readonly ListView _list = new();
    private readonly Label _title = new(), _subtitle = new(), _timeLeft = new(), _timeRight = new(), _heroTitle = new();
    private readonly SliderBar _seek = new(), _volume = new();
    private Button _play = null!;
    private readonly List<Label> _effectItems = new();
    private int _index = -1;

    public MainForm()
    {
        _current = _visualizers[0];
        Text = "DreamMusic - Computacion Grafica";
        ClientSize = new Size(1200, 720);
        MinimumSize = new Size(1000, 640);
        BackColor = Theme.Side;
        Font = Theme.F(9);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(BuildCenter(), 1, 0);
        root.Controls.Add(BuildRight(), 2, 0);
        Controls.Add(root);

        _player.PlaybackEnded += () => BeginInvoke(Next);
        _timer.Tick += (_, _) => Frame();
        _timer.Start();
        SelectEffect(0);
    }

    // ---------------- Izquierda ----------------
    private Control BuildSidebar()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Side, Padding = new Padding(22, 20, 10, 10) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Side };
        flow.Controls.Add(new Label { Text = "♫ DreamMusic", ForeColor = Theme.Accent, Font = Theme.F(15, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 24) });

        flow.Controls.Add(Header("BIBLIOTECA"));
        flow.Controls.Add(NavItem("＋  Abrir archivos...", OpenFiles));
        flow.Controls.Add(NavItem("■  Detener", () => { _player.Stop(); UpdatePlayIcon(); }));

        flow.Controls.Add(Header("EFECTOS VISUALES"));
        for (int i = 0; i < _visualizers.Count; i++)
        {
            int idx = i;
            var l = NavItem("◉  " + _visualizers[i].Name, () => SelectEffect(idx));
            _effectItems.Add(l); flow.Controls.Add(l);
        }
        p.Controls.Add(flow);
        return p;
    }

    private static Label Header(string t) => new() { Text = t, ForeColor = Theme.TextDim, Font = Theme.F(7.5f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 22, 0, 8) };

    private static Label NavItem(string text, Action click)
    {
        var l = new Label { Text = text, ForeColor = Color.White, Font = Theme.F(9.5f), AutoSize = true, Cursor = Cursors.Hand, Margin = new Padding(0, 6, 0, 6) };
        l.Click += (_, _) => click();
        l.MouseEnter += (_, _) => { if (l.Tag as string != "sel") l.ForeColor = Theme.Accent; };
        l.MouseLeave += (_, _) => { if (l.Tag as string != "sel") l.ForeColor = Color.White; };
        return l;
    }

    // ---------------- Centro ----------------
    private Control BuildCenter()
    {
        var bg = new GradientPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 12, 24, 12) };
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 200));

        var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        foreach (var s in new[] { "Music", "Podcast", "Live", "Radio" })
            tabs.Controls.Add(new Label { Text = s, ForeColor = Color.White, Font = Theme.F(9, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 12, 26, 0) });
        t.Controls.Add(tabs, 0, 0);

        var hero = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
        _heroTitle.Text = "Abre un archivo para empezar";
        _heroTitle.ForeColor = Color.White; _heroTitle.BackColor = Color.Transparent;
        _heroTitle.Font = Theme.F(18, FontStyle.Bold); _heroTitle.AutoSize = true; _heroTitle.Location = new Point(24, 18);
        hero.Controls.Add(_heroTitle); hero.Controls.Add(_view);
        _heroTitle.BringToFront();
        _view.Controls.Add(_heroTitle);
        t.Controls.Add(hero, 0, 1);

        t.Controls.Add(new Label { Text = "Biblioteca", ForeColor = Color.White, Font = Theme.F(12, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, BackColor = Color.Transparent }, 0, 2);

        _list.Dock = DockStyle.Fill; _list.View = View.Details; _list.FullRowSelect = true; _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _list.BackColor = Color.FromArgb(28, 8, 8); _list.ForeColor = Color.White; _list.BorderStyle = BorderStyle.None; _list.Font = Theme.F(9.5f);
        _list.Columns.Add("#", 40); _list.Columns.Add("Titulo", 360); _list.Columns.Add("Duracion", 90); _list.Columns.Add("Ruta", 400);
        _list.DoubleClick += (_, _) => { if (_list.SelectedIndices.Count > 0) PlayIndex(_list.SelectedIndices[0]); };
        t.Controls.Add(_list, 0, 3);

        bg.Controls.Add(t);
        return bg;
    }

    // ---------------- Derecha ----------------
    private Control BuildRight()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Side, Padding = new Padding(16) };

        var colors = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, BackColor = Theme.Side };
        colors.Controls.Add(new Label { Text = "Colores", ForeColor = Color.White, Font = Theme.F(11, FontStyle.Bold), Width = 250, Height = 28 });
        foreach (var (a, b) in new[] { (Color.FromArgb(240, 64, 64), Color.FromArgb(255, 160, 60)), (Color.FromArgb(29, 185, 84), Color.FromArgb(120, 80, 255)), (Color.FromArgb(70, 160, 255), Color.FromArgb(255, 80, 200)), (Color.White, Color.FromArgb(150, 150, 150)) })
        {
            var sw = new Button { Width = 34, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = a, Cursor = Cursors.Hand, Margin = new Padding(2, 4, 8, 4) };
            sw.FlatAppearance.BorderSize = 0;
            sw.Click += (_, _) => { _settings.Primary = a; _settings.Secondary = b; };
            colors.Controls.Add(sw);
        }

        var card = new Panel { Dock = DockStyle.Bottom, Height = 330, BackColor = Theme.Card, Padding = new Padding(16) };
        var lbl = new Label { Text = "Now Playing", ForeColor = Color.White, Font = Theme.F(8, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 24 };
        _title.Text = "Sin cancion"; _title.ForeColor = Color.White; _title.Font = Theme.F(12, FontStyle.Bold); _title.AutoEllipsis = true;
        _title.TextAlign = ContentAlignment.MiddleCenter; _title.Dock = DockStyle.Top; _title.Height = 30;
        _subtitle.Text = "Archivo local"; _subtitle.ForeColor = Theme.TextDim; _subtitle.Font = Theme.F(8); _subtitle.TextAlign = ContentAlignment.MiddleCenter; _subtitle.Dock = DockStyle.Top; _subtitle.Height = 20;

        _seek.Dock = DockStyle.Top; _seek.BackColor = Theme.Card; _seek.Margin = new Padding(0, 12, 0, 0);
        _seek.UserChanged += (_, _) => { if (_player.IsLoaded) _player.Position = TimeSpan.FromSeconds(_player.Duration.TotalSeconds * _seek.Value); };
        var times = new Panel { Dock = DockStyle.Top, Height = 20, BackColor = Theme.Card };
        _timeLeft.Text = "0:00"; _timeRight.Text = "0:00";
        foreach (var l in new[] { _timeLeft, _timeRight }) { l.ForeColor = Color.White; l.Font = Theme.F(8); l.AutoSize = true; times.Controls.Add(l); }
        _timeLeft.Dock = DockStyle.Left; _timeRight.Dock = DockStyle.Right;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Card, Padding = new Padding(40, 8, 0, 0) };
        buttons.Controls.Add(IconButton("⏮", 34, Prev));
        var play = IconButton("▶", 44, TogglePlay); play.BackColor = Color.White; play.ForeColor = Theme.Card;
        buttons.Controls.Add(play); _play = play;
        buttons.Controls.Add(IconButton("⏭", 34, Next));

        var vlabel = new Label { Text = "Volumen", ForeColor = Theme.TextDim, Font = Theme.F(8), Dock = DockStyle.Top, Height = 20 };
        _volume.Dock = DockStyle.Top; _volume.BackColor = Theme.Card; _volume.Value = _player.Volume;
        _volume.UserChanged += (_, _) => _player.Volume = (float)_volume.Value;

        // el orden de Add es inverso al visual en Dock.Top
        card.Controls.Add(_volume); card.Controls.Add(vlabel); card.Controls.Add(buttons);
        card.Controls.Add(times); card.Controls.Add(_seek); card.Controls.Add(_subtitle); card.Controls.Add(_title); card.Controls.Add(lbl);

        p.Controls.Add(card); p.Controls.Add(colors);
        return p;
    }

    private static Button IconButton(string glyph, int size, Action click)
    {
        var b = new Button { Text = glyph, Width = size, Height = size, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Theme.Card, Font = new Font("Segoe UI Symbol", size > 40 ? 14 : 12), Cursor = Cursors.Hand, Margin = new Padding(8, 0, 8, 0) };
        b.FlatAppearance.BorderSize = 0;
        b.Click += (_, _) => click();
        b.SizeChanged += (_, _) => { var gp = new System.Drawing.Drawing2D.GraphicsPath(); gp.AddEllipse(0, 0, b.Width, b.Height); b.Region = new Region(gp); };
        return b;
    }

    // ---------------- Logica ----------------
    private void SelectEffect(int i)
    {
        _current = _visualizers[i];
        for (int k = 0; k < _effectItems.Count; k++)
        {
            _effectItems[k].Tag = k == i ? "sel" : null;
            _effectItems[k].ForeColor = k == i ? Theme.Accent : Color.White;
        }
    }

    private void OpenFiles()
    {
        using var dlg = new OpenFileDialog { Filter = "Audio (*.mp3;*.wav)|*.mp3;*.wav", Multiselect = true };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        bool first = _list.Items.Count == 0;
        foreach (var f in dlg.FileNames)
        {
            string dur = "-";
            try { using var r = new NAudio.Wave.AudioFileReader(f); dur = $"{(int)r.TotalTime.TotalMinutes}:{r.TotalTime.Seconds:00}"; } catch { continue; }
            var it = new ListViewItem((_list.Items.Count + 1).ToString());
            it.SubItems.Add(Path.GetFileNameWithoutExtension(f)); it.SubItems.Add(dur); it.SubItems.Add(f);
            _list.Items.Add(it);
        }
        if (first && _list.Items.Count > 0) PlayIndex(0);
    }

    private void PlayIndex(int i)
    {
        if (i < 0 || i >= _list.Items.Count) return;
        _index = i;
        for (int k = 0; k < _list.Items.Count; k++) { _list.Items[k].BackColor = k == i ? Theme.Selected : _list.BackColor; _list.Items[k].Font = new Font(_list.Font, k == i ? FontStyle.Bold : FontStyle.Regular); }
        try
        {
            _player.Load(_list.Items[i].SubItems[3].Text);
            _player.Play();
        }
        catch (Exception ex) { MessageBox.Show("No se pudo reproducir: " + ex.Message); return; }
        _title.Text = _heroTitle.Text = _list.Items[i].SubItems[1].Text;
        _timeRight.Text = Fmt(_player.Duration);
        UpdatePlayIcon();
    }

    private void TogglePlay()
    {
        if (!_player.IsLoaded) { if (_list.Items.Count > 0) PlayIndex(Math.Max(_index, 0)); else OpenFiles(); return; }
        if (_player.IsPlaying) _player.Pause(); else _player.Play();
        UpdatePlayIcon();
    }
    private void Next() { if (_list.Items.Count > 0) PlayIndex((_index + 1) % _list.Items.Count); }
    private void Prev() { if (_list.Items.Count > 0) PlayIndex((_index - 1 + _list.Items.Count) % _list.Items.Count); }
    private void UpdatePlayIcon() => _play.Text = _player.IsPlaying ? "⏸" : "▶";
    private static string Fmt(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    private void Frame()
    {
        if (_view.Width > 10 && _view.Height > 10 && (_canvas.Width != _view.Width || _canvas.Height != _view.Height))
            _canvas = new PixelCanvas(_view.Width, _view.Height);
        _current.Render(_canvas, _player.GetFeatures(), _settings, _timer.Interval / 1000.0);
        var old = _view.Image; _view.Image = _canvas.ToBitmap(); old?.Dispose();

        if (_player.IsLoaded && !_seek.Dragging && _player.Duration.TotalSeconds > 0)
        {
            _seek.Value = _player.Position.TotalSeconds / _player.Duration.TotalSeconds;
            _timeLeft.Text = Fmt(_player.Position);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e) { _timer.Stop(); _player.Dispose(); base.OnFormClosed(e); }
}
