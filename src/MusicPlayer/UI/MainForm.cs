using MusicPlayer.Audio;
using MusicPlayer.Core;
using MusicPlayer.Visualizers;

namespace MusicPlayer.UI;

/// <summary>
/// PERSONA 1. Interfaz basada en el diseno DreamMusic (docs/figma/diseno-referencia.png):
/// izquierda = biblioteca, efectos y ajustes; centro = visualizador + lista;
/// derecha = analisis de audio, colores y "Now Playing".
/// Atajos: Espacio play/pausa, flechas izq/der +-5 s, arriba/abajo volumen, N/P siguiente/anterior, F11 pantalla completa.
/// </summary>
public sealed class MainForm : Form
{
    private const string AudioFilter = "Audio (*.mp3;*.wav)|*.mp3;*.wav";

    private readonly AudioPlayer _player = new();
    private readonly List<IVisualizer> _visualizers = VisualizerRegistry.CreateAll();
    private readonly VisualSettings _settings = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private PixelCanvas _canvas = new(640, 300);
    private IVisualizer _current;

    private readonly PictureBox _view = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage, BackColor = Color.Black, Cursor = Cursors.Hand };
    private PictureBox _target;            // donde se dibuja: _view o la ventana de pantalla completa
    private Form? _fullscreen;

    private readonly ListView _list = new();
    private readonly Label _title = new(), _subtitle = new(), _timeLeft = new(), _timeRight = new(), _heroTitle = new(), _heroArtist = new();
    private readonly List<TrackInfo> _tracks = new();
    private readonly ImageList _thumbs = new() { ImageSize = new Size(32, 32), ColorDepth = ColorDepth.Depth32Bit };
    private readonly PictureBox _cover = new(), _heroCover = new();
    private readonly Image _defaultCover = TrackInfo.DefaultCover(240);
    private Image? _currentCover;   // caratula de la cancion actual (se libera al cambiar)
    private readonly SliderBar _seek = new(), _volume = new(), _sensitivity = new(), _smoothing = new();
    private Button _play = null!;
    private readonly List<Label> _effectItems = new();
    private readonly List<Button> _swatches = new();
    private readonly Button[] _customColor = new Button[3];
    private readonly LevelMeter _bass = new("Graves", "♫"), _mid = new("Medios", "♪"), _treble = new("Agudos", "♬"), _rms = new("Volumen (RMS)", "◉");
    private readonly Font _rowFont = Theme.F(9.5f), _rowFontBold = Theme.F(9.5f, FontStyle.Bold);
    private int _index = -1;

    public MainForm()
    {
        _current = _visualizers[0];
        _target = _view;
        Text = "DreamMusic - Computacion Grafica";
        ClientSize = new Size(1240, 760);
        MinimumSize = new Size(1080, 700);
        BackColor = Theme.Side;
        Font = Theme.F(9);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(BuildCenter(), 1, 0);
        root.Controls.Add(BuildRight(), 2, 0);
        Controls.Add(root);

        EnableDrop(this); EnableDrop(_list); EnableDrop(_view);

        _player.PlaybackEnded += () => BeginInvoke(Next);
        _timer.Tick += (_, _) => Frame();
        _timer.Start();
        SelectEffect(0);
        ApplyPalette(0);
    }

    // =============== Izquierda ===============
    private Control BuildSidebar()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Side, Padding = new Padding(22, 20, 10, 10) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Theme.Side };
        flow.Controls.Add(new Label { Text = "♫ DreamMusic", ForeColor = Theme.Accent, Font = Theme.F(15, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 16) });

        flow.Controls.Add(Header("BIBLIOTECA"));
        flow.Controls.Add(NavItem("＋  Abrir archivos...", OpenFiles));
        flow.Controls.Add(NavItem("■  Detener", () => { _player.Stop(); UpdatePlayIcon(); }));
        flow.Controls.Add(NavItem("✕  Limpiar lista", ClearList));

        flow.Controls.Add(Header("EFECTOS VISUALES"));
        for (int i = 0; i < _visualizers.Count; i++)
        {
            int idx = i;
            var l = NavItem("◉  " + _visualizers[i].Name, () => SelectEffect(idx));
            _effectItems.Add(l); flow.Controls.Add(l);
        }
        flow.Controls.Add(NavItem("⛶  Pantalla completa (F11)", ToggleFullscreen));

        flow.Controls.Add(Header("AJUSTES DE AUDIO"));
        flow.Controls.Add(SmallLabel("Sensibilidad"));
        _sensitivity.Width = 170; _sensitivity.BackColor = Theme.Side; _sensitivity.Value = 0.25;   // 1.0x
        _sensitivity.UserChanged += (_, _) => _player.Sensitivity = 0.5f + 2f * (float)_sensitivity.Value;
        flow.Controls.Add(_sensitivity);
        flow.Controls.Add(SmallLabel("Suavizado"));
        _smoothing.Width = 170; _smoothing.BackColor = Theme.Side; _smoothing.Value = (0.85 - 0.5) / 0.47;
        _smoothing.UserChanged += (_, _) => _player.Smoothing = 0.5f + 0.47f * (float)_smoothing.Value;
        flow.Controls.Add(_smoothing);

        p.Controls.Add(flow);
        return p;
    }

    private static Label Header(string t) => new() { Text = t, ForeColor = Theme.TextDim, Font = Theme.F(7.5f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 18, 0, 6) };
    private static Label SmallLabel(string t) => new() { Text = t, ForeColor = Color.White, Font = Theme.F(8.5f), AutoSize = true, Margin = new Padding(0, 6, 0, 0) };

    private static Label NavItem(string text, Action click)
    {
        var l = new Label { Text = text, ForeColor = Color.White, Font = Theme.F(9.5f), AutoSize = true, Cursor = Cursors.Hand, Margin = new Padding(0, 5, 0, 5) };
        l.Click += (_, _) => click();
        l.MouseEnter += (_, _) => { if (l.Tag as string != "sel") l.ForeColor = Theme.Accent; };
        l.MouseLeave += (_, _) => { if (l.Tag as string != "sel") l.ForeColor = Color.White; };
        return l;
    }

    // =============== Centro ===============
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

        _heroCover.Size = new Size(110, 110); _heroCover.Location = new Point(20, 20);
        _heroCover.SizeMode = PictureBoxSizeMode.Zoom; _heroCover.BackColor = Color.Transparent; _heroCover.Image = _defaultCover;
        _heroTitle.Text = "Abre o arrastra canciones aqui";
        _heroTitle.ForeColor = Color.White; _heroTitle.BackColor = Color.Transparent;
        _heroTitle.Font = Theme.F(18, FontStyle.Bold); _heroTitle.AutoSize = true; _heroTitle.Location = new Point(142, 42);
        _heroArtist.Text = "Biblioteca local"; _heroArtist.ForeColor = Theme.TextDim; _heroArtist.BackColor = Color.Transparent;
        _heroArtist.Font = Theme.F(10); _heroArtist.AutoSize = true; _heroArtist.Location = new Point(146, 80);
        _view.Controls.Add(_heroCover); _view.Controls.Add(_heroTitle); _view.Controls.Add(_heroArtist);
        _view.DoubleClick += (_, _) => ToggleFullscreen();
        t.Controls.Add(_view, 0, 1);

        t.Controls.Add(new Label { Text = "Biblioteca", ForeColor = Color.White, Font = Theme.F(12, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, BackColor = Color.Transparent }, 0, 2);

        _list.Dock = DockStyle.Fill; _list.View = View.Details; _list.FullRowSelect = true; _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _list.BackColor = Color.FromArgb(28, 8, 8); _list.ForeColor = Color.White; _list.BorderStyle = BorderStyle.None; _list.Font = _rowFont;
        _list.Columns.Add("#", 64); _list.Columns.Add("Titulo", 260); _list.Columns.Add("Artista", 170); _list.Columns.Add("Album", 170); _list.Columns.Add("Duracion", 70);
        _thumbs.Images.Add(TrackInfo.DefaultCover(32));   // indice 0 = sin caratula
        _list.SmallImageList = _thumbs;
        _list.DoubleClick += (_, _) => { if (_list.SelectedIndices.Count > 0) PlayIndex(_list.SelectedIndices[0]); };
        t.Controls.Add(_list, 0, 3);

        bg.Controls.Add(t);
        return bg;
    }

    // =============== Derecha ===============
    private Control BuildRight()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Side, Padding = new Padding(16, 16, 16, 16) };

        // --- Analisis de audio (estilo "Notifications") ---
        var analysis = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 186, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Side };
        analysis.Controls.Add(new Label { Text = "Analisis de audio", ForeColor = Color.White, Font = Theme.F(11, FontStyle.Bold), Width = 250, Height = 28 });
        foreach (var m in new[] { _bass, _mid, _treble, _rms }) { m.Width = 250; m.Margin = new Padding(0, 2, 0, 2); analysis.Controls.Add(m); }

        // --- Personalizacion de colores ---
        var colors = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 128, BackColor = Theme.Side };
        colors.Controls.Add(new Label { Text = "Colores", ForeColor = Color.White, Font = Theme.F(11, FontStyle.Bold), Width = 250, Height = 26 });
        for (int i = 0; i < Palette.All.Length; i++)
        {
            int idx = i;
            var pal = Palette.All[i];
            var sw = new Button { Width = 32, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = pal.Primary, Cursor = Cursors.Hand, Margin = new Padding(0, 2, 8, 2) };
            sw.FlatAppearance.BorderColor = Color.White;
            sw.Paint += (_, e) =>   // mitad inferior derecha con el color secundario
            {
                using var b = new SolidBrush(pal.Secondary);
                e.Graphics.FillPolygon(b, new[] { new Point(sw.Width, 0), new Point(sw.Width, sw.Height), new Point(0, sw.Height) });
            };
            sw.Click += (_, _) => ApplyPalette(idx);
            new ToolTip().SetToolTip(sw, pal.Name);
            _swatches.Add(sw); colors.Controls.Add(sw);
        }
        string[] names = { "Principal", "Secundario", "Fondo" };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var b = new Button { Text = names[i], Width = 76, Height = 26, FlatStyle = FlatStyle.Flat, Font = Theme.F(7.5f, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 8, 6, 0) };
            b.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            b.Click += (_, _) => PickCustomColor(idx);
            _customColor[i] = b; colors.Controls.Add(b);
        }

        // --- Now Playing ---
        var card = new Panel { Dock = DockStyle.Bottom, Height = 340, BackColor = Theme.Card, Padding = new Padding(16, 12, 16, 12) };
        var lbl = new Label { Text = "Now Playing", ForeColor = Color.White, Font = Theme.F(8, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 24 };
        _title.Text = "Sin cancion"; _title.ForeColor = Color.White; _title.Font = Theme.F(12, FontStyle.Bold); _title.AutoEllipsis = true;
        _title.TextAlign = ContentAlignment.MiddleCenter; _title.Dock = DockStyle.Top; _title.Height = 32;
        _cover.Dock = DockStyle.Top; _cover.Height = 96; _cover.SizeMode = PictureBoxSizeMode.Zoom; _cover.BackColor = Theme.Card; _cover.Image = _defaultCover;
        _subtitle.Text = "Archivo local"; _subtitle.ForeColor = Theme.TextDim; _subtitle.Font = Theme.F(8); _subtitle.TextAlign = ContentAlignment.MiddleCenter; _subtitle.Dock = DockStyle.Top; _subtitle.Height = 22;

        _seek.Dock = DockStyle.Top; _seek.BackColor = Theme.Card;
        _seek.UserChanged += (_, _) => { if (_player.IsLoaded) _player.Position = TimeSpan.FromSeconds(_player.Duration.TotalSeconds * _seek.Value); };
        var times = new Panel { Dock = DockStyle.Top, Height = 20, BackColor = Theme.Card };
        _timeLeft.Text = "0:00"; _timeRight.Text = "0:00";
        foreach (var l in new[] { _timeLeft, _timeRight }) { l.ForeColor = Color.White; l.Font = Theme.F(8); l.AutoSize = true; times.Controls.Add(l); }
        _timeLeft.Dock = DockStyle.Left; _timeRight.Dock = DockStyle.Right;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, BackColor = Theme.Card, Padding = new Padding(40, 8, 0, 0) };
        buttons.Controls.Add(IconButton("⏮", 34, Prev));
        _play = IconButton("▶", 44, TogglePlay); _play.BackColor = Color.White; _play.ForeColor = Theme.Card;
        buttons.Controls.Add(_play);
        buttons.Controls.Add(IconButton("⏭", 34, Next));

        var vlabel = new Label { Text = "Volumen", ForeColor = Theme.TextDim, Font = Theme.F(8), Dock = DockStyle.Top, Height = 20 };
        _volume.Dock = DockStyle.Top; _volume.BackColor = Theme.Card; _volume.Value = _player.Volume;
        _volume.UserChanged += (_, _) => _player.Volume = (float)_volume.Value;

        // con Dock.Top el ultimo agregado queda arriba
        card.Controls.Add(_volume); card.Controls.Add(vlabel); card.Controls.Add(buttons);
        card.Controls.Add(times); card.Controls.Add(_seek); card.Controls.Add(_subtitle); card.Controls.Add(_title); card.Controls.Add(_cover); card.Controls.Add(lbl);

        p.Controls.Add(card); p.Controls.Add(colors); p.Controls.Add(analysis);
        return p;
    }

    private static Button IconButton(string glyph, int size, Action click)
    {
        var b = new Button { Text = glyph, Width = size, Height = size, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Theme.Card, Font = new Font("Segoe UI Symbol", size > 40 ? 14 : 12), Cursor = Cursors.Hand, Margin = new Padding(8, 0, 8, 0), TabStop = false };
        b.FlatAppearance.BorderSize = 0;
        b.Click += (_, _) => click();
        var gp = new System.Drawing.Drawing2D.GraphicsPath(); gp.AddEllipse(0, 0, size, size); b.Region = new Region(gp);
        return b;
    }

    // =============== Personalizacion ===============
    private void ApplyPalette(int i)
    {
        var p = Palette.All[i];
        _settings.Primary = p.Primary; _settings.Secondary = p.Secondary; _settings.Background = p.Background;
        for (int k = 0; k < _swatches.Count; k++) _swatches[k].FlatAppearance.BorderSize = k == i ? 2 : 0;
        RefreshColorButtons();
    }

    private void PickCustomColor(int which)
    {
        Color cur = which switch { 0 => _settings.Primary, 1 => _settings.Secondary, _ => _settings.Background };
        using var dlg = new ColorDialog { Color = cur, FullOpen = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (which == 0) _settings.Primary = dlg.Color;
        else if (which == 1) _settings.Secondary = dlg.Color;
        else _settings.Background = dlg.Color;
        foreach (var s in _swatches) s.FlatAppearance.BorderSize = 0;   // ya no es una paleta predefinida
        RefreshColorButtons();
    }

    private void RefreshColorButtons()
    {
        Color[] c = { _settings.Primary, _settings.Secondary, _settings.Background };
        for (int i = 0; i < 3; i++)
        {
            if (_customColor[i] == null) continue;
            _customColor[i].BackColor = c[i];
            _customColor[i].ForeColor = c[i].GetBrightness() > 0.55f ? Color.Black : Color.White;
        }
        foreach (var m in new[] { _bass, _mid, _treble }) m.BarColor = _settings.Primary;
        _rms.BarColor = _settings.Secondary;
    }

    private void SelectEffect(int i)
    {
        _current = _visualizers[i];
        for (int k = 0; k < _effectItems.Count; k++)
        {
            _effectItems[k].Tag = k == i ? "sel" : null;
            _effectItems[k].ForeColor = k == i ? Theme.Accent : Color.White;
        }
    }

    // =============== Biblioteca ===============
    private void OpenFiles()
    {
        using var dlg = new OpenFileDialog { Filter = AudioFilter, Multiselect = true };
        if (dlg.ShowDialog(this) == DialogResult.OK) AddFiles(dlg.FileNames);
    }

    private void AddFiles(IEnumerable<string> files)
    {
        bool first = _list.Items.Count == 0;
        foreach (var f in files)
        {
            var ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext != ".mp3" && ext != ".wav") continue;
            TrackInfo t;
            try { t = TrackInfo.Load(f); }
            catch { continue; }   // archivo corrupto o formato no soportado: se ignora

            int img = 0;
            using (var thumb = t.LoadCover(32))
                if (thumb != null) { _thumbs.Images.Add(thumb); img = _thumbs.Images.Count - 1; }

            var it = new ListViewItem((_list.Items.Count + 1).ToString(), img);
            it.SubItems.Add(t.Title); it.SubItems.Add(t.Artist); it.SubItems.Add(t.Album); it.SubItems.Add(Fmt(t.Duration));
            _list.Items.Add(it);
            _tracks.Add(t);
        }
        if (first && _list.Items.Count > 0) PlayIndex(0);
    }

    private void ClearList()
    {
        _player.Stop();
        _list.Items.Clear();
        _tracks.Clear();
        while (_thumbs.Images.Count > 1) { var im = _thumbs.Images[1]; _thumbs.Images.RemoveAt(1); im.Dispose(); }
        _index = -1;
        _title.Text = "Sin cancion"; _heroTitle.Text = "Abre o arrastra canciones aqui";
        _subtitle.Text = "Archivo local"; _heroArtist.Text = "Biblioteca local";
        SetCover(null);
        _timeLeft.Text = _timeRight.Text = "0:00"; _seek.Value = 0;
        UpdatePlayIcon();
    }

    private void EnableDrop(Control c)
    {
        c.AllowDrop = true;
        c.DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        c.DragDrop += (_, e) => { if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) AddFiles(files); };
    }

    // =============== Reproduccion ===============
    private void PlayIndex(int i)
    {
        if (i < 0 || i >= _list.Items.Count) return;
        try
        {
            _player.Load(_tracks[i].Path);
            _player.Play();
        }
        catch (Exception ex) { MessageBox.Show(this, "No se pudo reproducir: " + ex.Message, "DreamMusic"); return; }
        _index = i;
        for (int k = 0; k < _list.Items.Count; k++)
        {
            _list.Items[k].BackColor = k == i ? Theme.Selected : _list.BackColor;
            _list.Items[k].Font = k == i ? _rowFontBold : _rowFont;
        }
        _list.Items[i].EnsureVisible();
        var t = _tracks[i];
        _title.Text = _heroTitle.Text = t.Title;
        _subtitle.Text = t.Artist;
        _heroArtist.Text = t.Album == "-" ? t.Artist : $"{t.Artist}  ·  {t.Album}";
        SetCover(t.LoadCover(240));
        _timeRight.Text = Fmt(_player.Duration);
        UpdatePlayIcon();
    }

    /// <summary>Muestra la caratula en el banner y en "Now Playing" (o la imagen por defecto).</summary>
    private void SetCover(Image? cover)
    {
        var shown = cover ?? _defaultCover;
        _cover.Image = shown; _heroCover.Image = shown;
        _currentCover?.Dispose();
        _currentCover = cover;
    }

    private void TogglePlay()
    {
        if (!_player.IsLoaded) { if (_list.Items.Count > 0) PlayIndex(Math.Max(_index, 0)); else OpenFiles(); return; }
        if (_player.IsPlaying) _player.Pause(); else _player.Play();
        UpdatePlayIcon();
    }
    private void Next() { if (_list.Items.Count > 0) PlayIndex((_index + 1) % _list.Items.Count); }
    private void Prev()
    {
        if (_list.Items.Count == 0) return;
        if (_player.Position.TotalSeconds > 3) { _player.Position = TimeSpan.Zero; return; }   // como Spotify
        PlayIndex((_index - 1 + _list.Items.Count) % _list.Items.Count);
    }
    private void Seek(double seconds)
    {
        if (!_player.IsLoaded) return;
        var t = _player.Position.TotalSeconds + seconds;
        _player.Position = TimeSpan.FromSeconds(Math.Clamp(t, 0, _player.Duration.TotalSeconds - 0.5));
    }
    private void ChangeVolume(float delta) { _player.Volume += delta; _volume.Value = _player.Volume; }
    private void UpdatePlayIcon() => _play.Text = _player.IsPlaying ? "⏸" : "▶";
    private static string Fmt(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    // =============== Teclado y pantalla completa ===============
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => HandleKey(keyData) || base.ProcessCmdKey(ref msg, keyData);

    private bool HandleKey(Keys k)
    {
        switch (k)
        {
            case Keys.Space: TogglePlay(); return true;
            case Keys.Right: Seek(5); return true;
            case Keys.Left: Seek(-5); return true;
            case Keys.Up: ChangeVolume(0.05f); return true;
            case Keys.Down: ChangeVolume(-0.05f); return true;
            case Keys.N: Next(); return true;
            case Keys.P: Prev(); return true;
            case Keys.F11: ToggleFullscreen(); return true;
            case Keys.Escape when _fullscreen != null: ToggleFullscreen(); return true;
            default: return false;
        }
    }

    private void ToggleFullscreen()
    {
        if (_fullscreen != null) { _fullscreen.Close(); return; }
        var pb = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage, BackColor = Color.Black };
        var f = new Form { FormBorderStyle = FormBorderStyle.None, WindowState = FormWindowState.Maximized, BackColor = Color.Black, KeyPreview = true, ShowInTaskbar = false, Text = "DreamMusic" };
        f.Controls.Add(pb);
        f.KeyDown += (_, e) => e.Handled = HandleKey(e.KeyCode);
        pb.DoubleClick += (_, _) => f.Close();
        f.FormClosed += (_, _) => { _target = _view; _fullscreen = null; var img = pb.Image; pb.Image = null; img?.Dispose(); };
        _fullscreen = f; _target = pb;
        f.Show(this);
    }

    // =============== Bucle de render (~60 fps) ===============
    private void Frame()
    {
        // en pantalla completa se renderiza a media resolucion para mantener la fluidez
        int scale = _target == _view ? 1 : 2;
        int w = Math.Max(10, _target.Width / scale), h = Math.Max(10, _target.Height / scale);
        if (_canvas.Width != w || _canvas.Height != h) _canvas = new PixelCanvas(w, h);

        var features = _player.GetFeatures();
        _current.Render(_canvas, features, _settings, _timer.Interval / 1000.0);
        var old = _target.Image; _target.Image = _canvas.ToBitmap(); old?.Dispose();

        _bass.SetLevel(features.Bass); _mid.SetLevel(features.Mid); _treble.SetLevel(features.Treble);
        _rms.SetLevel(features.Rms * 3f);   // el RMS de musica real ronda 0.1-0.3

        if (_player.IsLoaded && !_seek.Dragging && _player.Duration.TotalSeconds > 0)
        {
            _seek.Value = _player.Position.TotalSeconds / _player.Duration.TotalSeconds;
            _timeLeft.Text = Fmt(_player.Position);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _fullscreen?.Close();
        _player.Dispose();
        _currentCover?.Dispose();
        base.OnFormClosed(e);
    }
}
