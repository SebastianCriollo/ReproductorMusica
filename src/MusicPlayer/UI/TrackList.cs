using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using MusicPlayer.Audio;

namespace MusicPlayer.UI;

/// <summary>Fila de la biblioteca: indice de la cancion en la lista completa, sus datos y su miniatura.</summary>
public sealed record TrackRow(int Index, TrackInfo Track, Image Cover);

/// <summary>
/// Biblioteca dibujada a mano (OwnerDraw) con el estilo del Figma: encabezado oscuro en mayusculas,
/// filas a todo el ancho, resaltado al pasar el mouse y la cancion en reproduccion marcada
/// con fondo rojo, barra de acento y ♫ en lugar del numero.
/// </summary>
public sealed class TrackList : ListView
{
    private const int RowHeight = 40, ThumbSize = 30, NumWidth = 52, TimeWidth = 76, HeaderGuess = 30;
    private static readonly Color RowText = Color.FromArgb(215, 215, 215);
    private const TextFormatFlags CellFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    private readonly Font _font = Theme.F(9.5f), _bold = Theme.F(9.5f, FontStyle.Bold), _head = Theme.F(7.5f, FontStyle.Bold);
    private readonly Font _glyph = new("Segoe UI Symbol", 11);
    private int _hover = -1, _playing = -1;
    private string _emptyText = "";

    /// <summary>Doble clic sobre una fila: entrega el indice de la cancion en la biblioteca.</summary>
    public event Action<int>? TrackActivated;

    public TrackList()
    {
        View = View.Details; FullRowSelect = true; MultiSelect = false; OwnerDraw = true; DoubleBuffered = true;
        HeaderStyle = ColumnHeaderStyle.Nonclickable; BorderStyle = BorderStyle.None; Cursor = Cursors.Hand;
        BackColor = Theme.ListBack; ForeColor = Color.White; Font = _font;
        SmallImageList = new ImageList { ImageSize = new Size(1, RowHeight) };   // solo fija la altura de las filas
        foreach (var h in new[] { "#", "TITULO", "ARTISTA", "ALBUM", "TIEMPO" }) Columns.Add(h);
    }

    /// <summary>Indice (en la biblioteca) de la cancion que suena; -1 si ninguna.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int PlayingTrack { get => _playing; set { _playing = value; Invalidate(); } }

    /// <summary>Texto que se muestra cuando la lista esta vacia.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string EmptyText { get => _emptyText; set { _emptyText = value; Invalidate(); } }

    /// <summary>Toma los colores de la paleta actual (ver Theme.Apply).</summary>
    public void ApplyTheme() { BackColor = Theme.ListBack; Invalidate(); }

    public void SetRows(IEnumerable<TrackRow> rows)
    {
        BeginUpdate();
        Items.Clear();
        foreach (var r in rows)
        {
            var it = new ListViewItem((r.Index + 1).ToString()) { Tag = r };
            it.SubItems.Add(r.Track.Title); it.SubItems.Add(r.Track.Artist); it.SubItems.Add(r.Track.Album); it.SubItems.Add(Theme.Time(r.Track.Duration));
            Items.Add(it);
        }
        _hover = -1;
        EndUpdate();
        LayoutColumns();
        // la barra de desplazamiento puede aparecer despues de agregar filas: reajustar cuando ya este
        if (IsHandleCreated) BeginInvoke(LayoutColumns);
    }

    public void ScrollToTrack(int index)
    {
        foreach (ListViewItem it in Items)
            if (it.Tag is TrackRow r && r.Index == index) { it.EnsureVisible(); return; }
    }

    /// <summary>Las columnas llenan exactamente el ancho visible: sin hueco a la derecha ni scroll horizontal.</summary>
    private void LayoutColumns()
    {
        if (Columns.Count < 5) return;
        // Se calcula de antemano si hara falta la barra vertical: Windows la agrega despues
        // y ClientSize no se actualiza, lo que dejaba columnas demasiado anchas (y barra horizontal).
        int width = Width;   // BorderStyle.None: ancho total = area cliente + barra vertical si existe
        if (NeedsVerticalScroll()) width -= SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi);
        int rest = Math.Max(180, width - NumWidth - TimeWidth);
        int title = rest * 46 / 100, artist = rest * 27 / 100;
        Columns[0].Width = NumWidth;
        Columns[1].Width = title;
        Columns[2].Width = artist;
        Columns[3].Width = rest - title - artist;
        Columns[4].Width = TimeWidth;
    }

    private bool NeedsVerticalScroll()
    {
        if (Items.Count == 0) return false;
        var first = Items[0].Bounds;
        int header = TopItem == Items[0] ? first.Top : HeaderGuess;   // alto real del encabezado si se ve la primera fila
        return header + Items.Count * first.Height > Height;
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutColumns(); }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? appName, string? idList);

    /// <summary>Barras de desplazamiento oscuras (tema "DarkMode_Explorer" de Windows 10/11) en vez de blancas.</summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SetWindowTheme(Handle, "DarkMode_Explorer", null);
    }

    // =============== Dibujo ===============
    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
    {
        var g = e.Graphics; var b = e.Bounds;
        using (var br = new SolidBrush(BackColor)) g.FillRectangle(br, b);
        using (var p = new Pen(Theme.ListLine)) g.DrawLine(p, b.Left, b.Bottom - 1, b.Right, b.Bottom - 1);
        var flags = CellFlags | (e.ColumnIndex == 0 ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left);
        TextRenderer.DrawText(g, e.Header?.Text, _head, TextArea(e.ColumnIndex, b), Theme.TextDim, flags);
    }

    protected override void OnDrawItem(DrawListViewItemEventArgs e) { }   // se dibuja celda por celda

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
        if (e.Item?.Tag is not TrackRow row || e.SubItem == null) return;
        var g = e.Graphics;
        var b = e.Bounds;
        if (e.ColumnIndex == 0) b.Width = Columns[0].Width;   // en la columna 0 Bounds abarca toda la fila

        bool playing = row.Index == _playing;
        Color back = playing ? Theme.Selected : e.Item.Selected ? Theme.ListSelected : e.ItemIndex == _hover ? Theme.ListHover : BackColor;
        using (var br = new SolidBrush(back)) g.FillRectangle(br, b);

        var font = playing ? _bold : _font;
        switch (e.ColumnIndex)
        {
            case 0:
                if (playing)
                {
                    using (var a = new SolidBrush(Theme.Accent)) g.FillRectangle(a, b.X, b.Y, 4, b.Height);
                    TextRenderer.DrawText(g, "♫", _glyph, b, Color.White, CellFlags | TextFormatFlags.HorizontalCenter);
                }
                else TextRenderer.DrawText(g, e.SubItem.Text, _font, b, Theme.TextDim, CellFlags | TextFormatFlags.HorizontalCenter);
                break;
            case 1:
                var img = new Rectangle(b.X + 4, b.Y + (b.Height - ThumbSize) / 2, ThumbSize, ThumbSize);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(row.Cover, img);
                TextRenderer.DrawText(g, e.SubItem.Text, font, TextArea(1, b), Color.White, CellFlags);
                break;
            default:
                TextRenderer.DrawText(g, e.SubItem.Text, font, TextArea(e.ColumnIndex, b), playing ? Color.White : RowText, CellFlags);
                break;
        }
    }

    /// <summary>Zona de texto de una celda; en "Titulo" deja espacio para la miniatura.</summary>
    private static Rectangle TextArea(int column, Rectangle b) => column switch
    {
        0 => b,
        1 => new Rectangle(b.X + ThumbSize + 14, b.Y, Math.Max(0, b.Width - ThumbSize - 18), b.Height),
        _ => new Rectangle(b.X + 8, b.Y, Math.Max(0, b.Width - 12), b.Height),
    };

    /// <summary>
    /// Despues de que ListView se pinta: limpia la zona bajo la ultima fila (el tema oscuro de Windows
    /// dibuja ahi separadores de columna sueltos) y, si no hay filas, muestra un mensaje centrado.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        const int WM_PAINT = 0x000F, WM_NCCALCSIZE = 0x0083, GWL_STYLE = -16, WS_HSCROLL = 0x00100000;
        if (m.Msg == WM_NCCALCSIZE)
        {
            // las columnas siempre llenan el ancho visible: la barra horizontal nunca hace falta,
            // pero ListView a veces la deja puesta; se le quita el estilo antes de que reserve su espacio
            int style = GetWindowLong(Handle, GWL_STYLE);
            if ((style & WS_HSCROLL) != 0) SetWindowLong(Handle, GWL_STYLE, style & ~WS_HSCROLL);
        }
        base.WndProc(ref m);
        if (m.Msg != WM_PAINT || !IsHandleCreated) return;

        int top = HeaderGuess;
        if (Items.Count > 0)
        {
            var last = Items[^1].Bounds;
            if (last.Bottom >= ClientSize.Height) return;   // la lista llena todo el alto
            top = Math.Max(top, last.Bottom);
        }
        var r = new Rectangle(0, top, ClientSize.Width, ClientSize.Height - top);
        if (r.Height <= 0) return;
        using var g = CreateGraphics();
        using (var br = new SolidBrush(BackColor)) g.FillRectangle(br, r);
        if (Items.Count == 0 && _emptyText.Length > 0)
            TextRenderer.DrawText(g, _emptyText, _font, r, Theme.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }

    // =============== Mouse ===============
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = GetItemAt(e.X, e.Y)?.Index ?? -1;
        if (h == _hover) return;
        InvalidateRow(_hover); _hover = h; InvalidateRow(_hover);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        InvalidateRow(_hover); _hover = -1;
    }

    private void InvalidateRow(int i)
    {
        if (i >= 0 && i < Items.Count) Invalidate(Items[i].GetBounds(ItemBoundsPortion.Entire));
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        if (SelectedItems.Count > 0 && SelectedItems[0].Tag is TrackRow r) TrackActivated?.Invoke(r.Index);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _font.Dispose(); _bold.Dispose(); _head.Dispose(); _glyph.Dispose(); SmallImageList?.Dispose(); }
        base.Dispose(disposing);
    }
}
