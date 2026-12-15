using System.Globalization;
using MusicPlayer.Audio;
using MusicPlayer.Core;
using MusicPlayer.Visualizers;

namespace MusicPlayer.UI;

/// <summary>
/// PERSONA 1. Interfaz basada en el diseno DreamMusic (docs/figma/diseno-referencia.png):
/// izquierda = biblioteca, efectos y ajustes; centro = buscador + visualizador + lista (con un divisor arrastrable);
/// derecha = analisis de audio, colores y cola "A continuacion"; abajo, de lado a lado = barra de reproduccion.
/// Los colores de toda la interfaz salen de la paleta elegida (Theme.Apply).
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

    private readonly TrackList _list = new();
    private readonly SearchBox _search = new();
    private readonly UpNextList _upNext = new();
    private readonly Label _title = new(), _subtitle = new(), _timeLeft = new(), _timeRight = new(), _heroTitle = new(), _heroArtist = new(), _libraryCount = new();
    private readonly List<TrackInfo> _tracks = new();
    private readonly List<Image?> _thumbs = new();   // miniatura de cada cancion (null = sin caratula), mismo indice que _tracks
    private readonly Image _defaultThumb = TrackInfo.DefaultCover(40);
    private readonly PictureBox _cover = new(), _heroCover = new();
    private readonly Image _defaultCover = TrackInfo.DefaultCover(240);
    private Image? _currentCover;   // caratula de la cancion actual (se libera al cambiar)
    private readonly SliderBar _seek = new(), _volume = new(), _sensitivity = new(), _smoothing = new();
    private Button _play = null!;
    private readonly List<Label> _effectItems = new();
    private readonly List<Button> _swatches = new();
    private readonly Button[] _customColor = new Button[3];
    private readonly LevelMeter _bass = new("Graves", "♫"), _mid = new("Medios", "♪"), _treble = new("Agudos", "♬"), _rms = new("Volumen (RMS)", "◉");
    private int _index = -1, _effect;
    private TableLayoutPanel _center = null!;
    private Control _bar = null!;
    private readonly ToolTip _tips = new();
    private readonly Label _logo = new();
    private static readonly Font NavFont = Theme.F(9.5f), NavBold = Theme.F(9.5f, FontStyle.Bold);

    // filas fijas del panel central; el resto del alto se reparte entre visualizador y biblioteca
    private const int SearchRow = 48, GripRow = 12, HeaderRow = 40, MinPane = 110;
    private const float DefaultViewShare = 0.55f;

    public MainForm(string[]? files = null)
    {
        _current = _visualizers[0];
        _target = _view;
        Text = "DreamMusic - Computacion Grafica";
        ClientSize = new Size(1240, 760);
        MinimumSize = new Size(1080, 700);
        WindowState = FormWindowState.Maximized;   // asi el panel derecho tiene espacio para la cola "A continuacion"
        BackColor = Theme.Side;
        Font = Theme.F(9);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 244));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(BuildCenter(), 1, 0);
        root.Controls.Add(BuildRight(), 2, 0);
        _bar = BuildPlayerBar();
        root.Controls.Add(_bar, 0, 1);
        root.SetColumnSpan(_bar, 3);
        Controls.Add(root);

        EnableDrop(this); EnableDrop(_list); EnableDrop(_view);

        _player.PlaybackEnded += () => BeginInvoke(Next);
        _timer.Tick += (_, _) => Frame();
        _timer.Start();
        SelectEffect(0);
        ApplyPalette(0);
        RebuildList();
        RefreshUpNext();
        if (files is { Length: > 0 }) Shown += (_, _) => AddFiles(files);
    }

    // =============== Izquierda ===============
    private Control BuildSidebar()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Side, Padding = new Padding(22, 20, 6, 10) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Theme.Side };
        _logo.Text = "♫ DreamMusic"; _logo.ForeColor = Theme.Accent; _logo.Font = Theme.F(15, FontStyle.Bold);
        _logo.AutoSize = true; _logo.Margin = new Padding(0, 0, 0, 16);
        flow.Controls.Add(_logo);

        flow.Controls.Add(Header("BIBLIOTECA"));
        flow.Controls.Add(NavItem("＋  Abrir archivos...", OpenFiles));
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
        var l = new Label { Text = text, ForeColor = Color.White, Font = NavFont, AutoSize = true, Cursor = Cursors.Hand, Margin = new Padding(0, 5, 0, 5) };
        l.Click += (_, _) => click();
        l.MouseEnter += (_, _) => { if (l.Tag as string != "sel") l.ForeColor = Theme.Accent; };
        l.MouseLeave += (_, _) => { if (l.Tag as string != "sel") l.ForeColor = Color.White; };
        return l;
    }

    // =============== Centro ===============
    private Control BuildCenter()
    {
        var bg = new GradientPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 12, 24, 12) };
        // filas: buscador | visualizador | divisor | titulo "Biblioteca" | lista.
        // Visualizador y lista se reparten el alto en porcentaje; el divisor cambia ese reparto.
        var t = _center = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.Transparent };
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, SearchRow));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, DefaultViewShare * 100));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, GripRow));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, HeaderRow));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, (1 - DefaultViewShare) * 100));

        _search.Anchor = AnchorStyles.Left; _search.Margin = new Padding(0);
        _search.QueryChanged += (_, _) => RebuildList();
        _search.Submitted += (_, _) => { if (_list.Items.Count > 0 && _list.Items[0].Tag is TrackRow r) PlayIndex(r.Index); };
        t.Controls.Add(_search, 0, 0);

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

        var grip = new SplitGrip { Dock = DockStyle.Fill, Margin = new Padding(0) };
        grip.Dragged += DragSplit;
        grip.Reset += (_, _) => SetViewShare(DefaultViewShare);
        _tips.SetToolTip(grip, "Arrastra para cambiar el tamano (doble clic: restablecer)");
        t.Controls.Add(grip, 0, 2);

        var libHeader = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, WrapContents = false };
        libHeader.Controls.Add(new Label { Text = "Biblioteca", ForeColor = Color.White, Font = Theme.F(12, FontStyle.Bold), AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 10, 10, 0) });
        _libraryCount.ForeColor = Theme.TextDim; _libraryCount.Font = Theme.F(9); _libraryCount.AutoSize = true;
        _libraryCount.BackColor = Color.Transparent; _libraryCount.Margin = new Padding(0, 16, 0, 0);
        libHeader.Controls.Add(_libraryCount);
        t.Controls.Add(libHeader, 0, 3);

        _list.Dock = DockStyle.Fill;
        _list.TrackActivated += PlayIndex;
        t.Controls.Add(_list, 0, 4);

        bg.Controls.Add(t);
        return bg;
    }

    /// <summary>Mueve el divisor: 'y' es la posicion del mouse dentro del panel central.</summary>
    private void DragSplit(int y)
    {
        int avail = _center.ClientSize.Height - SearchRow - GripRow - HeaderRow;
        if (avail <= 2 * MinPane) return;
        int view = Math.Clamp(y - SearchRow - GripRow / 2, MinPane, avail - MinPane);
        SetViewShare(view / (float)avail);
    }

    private void SetViewShare(float share)
    {
        _center.RowStyles[1].Height = share * 100;
        _center.RowStyles[4].Height = (1 - share) * 100;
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
        var colors = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 108, BackColor = Theme.Side };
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
            // los 3 botones reparten el ancho del panel (3 x 78 + margenes = 246 px). El texto se dibuja a mano:
            // el relleno interno del Button de Windows cortaba "Secundario" con la pantalla escalada al 125 %
            var name = names[i];
            var b = new Button { AccessibleName = name, Width = 78, Height = 26, FlatStyle = FlatStyle.Flat, Font = Theme.F(7.5f, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 8, 4, 0) };
            b.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            b.Paint += (_, e) => TextRenderer.DrawText(e.Graphics, name, b.Font, b.ClientRectangle, b.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            b.Click += (_, _) => PickCustomColor(idx);
            _customColor[i] = b; colors.Controls.Add(b);
        }

        // --- Cola "A continuacion": ocupa todo el alto que queda debajo de "Colores" ---
        var queue = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Side, Padding = new Padding(0, 4, 0, 12) };
        _upNext.Dock = DockStyle.Fill;
        _upNext.EntryClicked += PlayIndex;
        queue.Controls.Add(_upNext);
        queue.Controls.Add(new Label { Text = "A continuacion", ForeColor = Color.White, Font = Theme.F(11, FontStyle.Bold), Dock = DockStyle.Top, Height = 30 });

        // el que se agrega primero se acomoda al final: la cola (Fill) toma lo que sobra
        p.Controls.Add(queue); p.Controls.Add(colors); p.Controls.Add(analysis);
        return p;
    }

    // =============== Barra de reproduccion (abajo, de lado a lado) ===============
    private Control BuildPlayerBar()
    {
        var bar = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(12, 10, 16, 10), BackColor = Theme.Bar };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        bar.Paint += (_, e) => { using var pen = new Pen(Theme.ListLine); e.Graphics.DrawLine(pen, 0, 0, bar.Width, 0); };

        // --- izquierda: cancion actual ---
        var now = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
        _cover.SetBounds(0, 4, 64, 64);
        _cover.SizeMode = PictureBoxSizeMode.Zoom; _cover.BackColor = Color.Transparent; _cover.Image = _defaultCover;
        _title.Text = "Sin cancion"; _title.ForeColor = Color.White; _title.Font = Theme.F(10.5f, FontStyle.Bold);
        _subtitle.Text = "Archivo local"; _subtitle.ForeColor = Theme.TextDim; _subtitle.Font = Theme.F(9);
        _title.SetBounds(76, 12, 210, 26); _subtitle.SetBounds(76, 38, 210, 22);
        foreach (var l in new[] { _title, _subtitle })
        {
            l.AutoEllipsis = true; l.BackColor = Color.Transparent; l.UseMnemonic = false;
            l.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        }
        now.Controls.Add(_cover); now.Controls.Add(_title); now.Controls.Add(_subtitle);
        bar.Controls.Add(now, 0, 0);

        // --- centro: botones y progreso (el progreso no pasa de 720 px aunque la ventana sea ancha) ---
        var mid = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
        mid.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        mid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Anchor = AnchorStyles.Top, Margin = new Padding(0), BackColor = Color.Transparent };
        buttons.Controls.Add(IconButton("■", 30, () => { _player.Stop(); UpdatePlayIcon(); }, "Detener"));
        buttons.Controls.Add(IconButton("⏮", 34, Prev, "Anterior (P)"));
        _play = IconButton("▶", 40, TogglePlay, "Reproducir / pausa (Espacio)");
        _play.BackColor = Color.White; _play.ForeColor = Theme.Side;
        _play.FlatAppearance.MouseOverBackColor = Color.FromArgb(225, 225, 225);
        _play.FlatAppearance.MouseDownBackColor = Color.FromArgb(200, 200, 200);
        buttons.Controls.Add(_play);
        buttons.Controls.Add(IconButton("⏭", 34, Next, "Siguiente (N)"));
        buttons.Controls.Add(IconButton("⛶", 30, ToggleFullscreen, "Pantalla completa (F11)"));
        mid.Controls.Add(buttons, 0, 0);

        var progress = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
        progress.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
        progress.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        progress.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
        _timeLeft.Text = "0:00"; _timeRight.Text = "0:00";
        foreach (var l in new[] { _timeLeft, _timeRight }) { l.ForeColor = Theme.TextDim; l.Font = Theme.F(8.5f); l.Dock = DockStyle.Fill; l.BackColor = Color.Transparent; }
        _timeLeft.TextAlign = ContentAlignment.MiddleRight; _timeRight.TextAlign = ContentAlignment.MiddleLeft;
        _seek.Anchor = AnchorStyles.Left | AnchorStyles.Right; _seek.BackColor = Theme.Bar;
        _seek.UserChanged += (_, _) => { if (_player.IsLoaded) _player.Position = TimeSpan.FromSeconds(_player.Duration.TotalSeconds * _seek.Value); };
        progress.Controls.Add(_timeLeft, 0, 0); progress.Controls.Add(_seek, 1, 0); progress.Controls.Add(_timeRight, 2, 0);
        mid.Controls.Add(progress, 0, 1);
        mid.Resize += (_, _) => { int side = Math.Max(0, (mid.Width - 720) / 2); progress.Margin = new Padding(side, 0, side, 0); };
        bar.Controls.Add(mid, 1, 0);

        // --- derecha: volumen (RightToLeft: el primero agregado queda a la derecha) ---
        var right = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = new Padding(0), Padding = new Padding(0, 24, 0, 0), BackColor = Color.Transparent };
        _volume.Width = 130; _volume.BackColor = Theme.Bar; _volume.Margin = new Padding(0, 2, 0, 0); _volume.Value = _player.Volume;
        _volume.UserChanged += (_, _) => _player.Volume = (float)_volume.Value;
        var speaker = new Label { Text = "🔊", ForeColor = Theme.TextDim, Font = new Font("Segoe UI Symbol", 11), AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 0, 6, 0) };
        _tips.SetToolTip(_volume, "Volumen (flechas arriba / abajo)");
        right.Controls.Add(_volume); right.Controls.Add(speaker);
        bar.Controls.Add(right, 2, 0);
        return bar;
    }

    /// <summary>Boton redondo con un simbolo; sin fondo (toma el de la barra) y con el acento al pasar el mouse.</summary>
    private Button IconButton(string glyph, int size, Action click, string tip)
    {
        var b = new Button
        {
            Text = glyph, Width = size, Height = size, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent,
            Font = new Font("Segoe UI Symbol", size >= 40 ? 13 : size >= 34 ? 12 : 10), Cursor = Cursors.Hand, TabStop = false,
            Margin = new Padding(8, (40 - size) / 2, 8, 0), UseMnemonic = false,
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.Transparent; b.FlatAppearance.MouseDownBackColor = Color.Transparent;
        b.MouseEnter += (_, _) => { if (b != _play) b.ForeColor = Theme.Accent; };
        b.MouseLeave += (_, _) => { if (b != _play) b.ForeColor = Color.White; };
        b.Click += (_, _) => click();
        _tips.SetToolTip(b, tip);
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
        ApplyTheme();
    }

    /// <summary>Recolorea toda la interfaz con el color principal actual (paleta o color elegido a mano).</summary>
    private void ApplyTheme()
    {
        Theme.Apply(_settings.Primary);
        _bar.BackColor = _seek.BackColor = _volume.BackColor = Theme.Bar;
        _logo.ForeColor = Theme.Accent;
        _list.ApplyTheme();
        _search.ApplyTheme();
        SelectEffect(_effect);   // el efecto marcado usa el nuevo acento
        Invalidate(true);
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
        if (which == 0) ApplyTheme();   // la interfaz sigue al color principal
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
        _effect = i;
        for (int k = 0; k < _effectItems.Count; k++)
        {
            _effectItems[k].Tag = k == i ? "sel" : null;
            _effectItems[k].ForeColor = k == i ? Theme.Accent : Color.White;
            _effectItems[k].Font = k == i ? NavBold : NavFont;   // en negrita: se distingue aunque el acento sea blanco (paleta Mono)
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
        bool first = _tracks.Count == 0;
        foreach (var f in files)
        {
            var ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext != ".mp3" && ext != ".wav") continue;
            TrackInfo t;
            try { t = TrackInfo.Load(f); }
            catch { continue; }   // archivo corrupto o formato no soportado: se ignora

            _tracks.Add(t);
            _thumbs.Add(t.LoadCover(40));
        }
        RebuildList();
        RefreshUpNext();
        if (first && _tracks.Count > 0) PlayIndex(0);
    }

    /// <summary>Vuelve a llenar la lista aplicando el texto del buscador (sin distinguir mayusculas ni tildes).</summary>
    private void RebuildList()
    {
        string q = _search.Query;
        var cmp = CultureInfo.CurrentCulture.CompareInfo;
        bool Match(string s) => cmp.IndexOf(s, q, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        var rows = new List<TrackRow>();
        for (int i = 0; i < _tracks.Count; i++)
        {
            var t = _tracks[i];
            if (q.Length == 0 || Match(t.Title) || Match(t.Artist) || Match(t.Album))
                rows.Add(new TrackRow(i, t, _thumbs[i] ?? _defaultThumb));
        }
        _list.SetRows(rows);
        _list.EmptyText = _tracks.Count == 0 ? "Abre archivos o arrastralos aqui (MP3 / WAV)" : $"Sin resultados para \"{q}\"";
        _libraryCount.Text = _tracks.Count == 0 ? "" : q.Length == 0 ? Songs(_tracks.Count) : $"{rows.Count} de {Songs(_tracks.Count)}";
    }

    private static string Songs(int n) => n == 1 ? "1 cancion" : $"{n} canciones";

    /// <summary>Cola "A continuacion": las canciones que vienen despues de la actual (en orden circular, como Next).</summary>
    private void RefreshUpNext()
    {
        var items = new List<QueueEntry>();
        int n = _tracks.Count;
        int start = _index < 0 ? 0 : _index + 1, count = _index < 0 ? n : n - 1;
        for (int k = 0; k < Math.Min(count, 20); k++)
        {
            int i = (start + k) % n;
            var t = _tracks[i];
            items.Add(new QueueEntry(i, t.Title, t.Artist, Fmt(t.Duration), _thumbs[i] ?? _defaultThumb));
        }
        _upNext.SetItems(items);
    }

    private void ClearList()
    {
        _player.Stop();
        _tracks.Clear();
        _index = -1;
        _list.PlayingTrack = -1;
        RebuildList();      // primero se vacian la lista y la cola, despues se liberan las miniaturas
        RefreshUpNext();
        foreach (var im in _thumbs) im?.Dispose();
        _thumbs.Clear();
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
        if (i < 0 || i >= _tracks.Count) return;
        try
        {
            _player.Load(_tracks[i].Path);
            _player.Play();
        }
        catch (Exception ex) { MessageBox.Show(this, "No se pudo reproducir: " + ex.Message, "DreamMusic"); return; }
        _index = i;
        _list.PlayingTrack = i;
        _list.ScrollToTrack(i);
        RefreshUpNext();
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
        if (!_player.IsLoaded) { if (_tracks.Count > 0) PlayIndex(Math.Max(_index, 0)); else OpenFiles(); return; }
        if (_player.IsPlaying) _player.Pause(); else _player.Play();
        UpdatePlayIcon();
    }
    private void Next() { if (_tracks.Count > 0) PlayIndex((_index + 1) % _tracks.Count); }
    private void Prev()
    {
        if (_tracks.Count == 0) return;
        if (_player.Position.TotalSeconds > 3) { _player.Position = TimeSpan.Zero; return; }   // como Spotify
        PlayIndex((_index - 1 + _tracks.Count) % _tracks.Count);
    }
    private void Seek(double seconds)
    {
        if (!_player.IsLoaded) return;
        var t = _player.Position.TotalSeconds + seconds;
        _player.Position = TimeSpan.FromSeconds(Math.Clamp(t, 0, _player.Duration.TotalSeconds - 0.5));
    }
    private void ChangeVolume(float delta) { _player.Volume += delta; _volume.Value = _player.Volume; }
    private void UpdatePlayIcon() => _play.Text = _player.IsPlaying ? "⏸" : "▶";
    private static string Fmt(TimeSpan t) => Theme.Time(t);

    // =============== Teclado y pantalla completa ===============
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // mientras se escribe en el buscador las teclas son texto, no atajos (salvo F11)
        if (_search.ContainsFocus && keyData != Keys.F11) return base.ProcessCmdKey(ref msg, keyData);
        return HandleKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
    }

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
        foreach (var im in _thumbs) im?.Dispose();
        base.OnFormClosed(e);
    }
}
