using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

/// <summary>Una cancion de la cola: indice en la biblioteca, textos y miniatura.</summary>
public sealed record QueueEntry(int Index, string Title, string Artist, string Time, Image Cover);

/// <summary>
/// Cola "A continuacion" del panel derecho (ocupa el lugar de "Recent Playlists" del Figma):
/// muestra las siguientes canciones que caben en el espacio disponible; clic = reproducirla.
/// </summary>
public sealed class UpNextList : Control
{
    private const int Row = 46, Thumb = 36;
    private static readonly Color HoverBack = Color.FromArgb(40, 40, 40);
    private readonly List<QueueEntry> _items = new();
    private readonly Font _title = Theme.F(9, FontStyle.Bold), _sub = Theme.F(8);
    private int _hover = -1;

    public event Action<int>? EntryClicked;

    public UpNextList()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Side;
    }

    public void SetItems(IEnumerable<QueueEntry> items)
    {
        _items.Clear();
        _items.AddRange(items);
        _hover = -1;
        Invalidate();
    }

    private int VisibleCount => Math.Min(_items.Count, Height / Row);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        if (_items.Count == 0)
        {
            TextRenderer.DrawText(g, "Agrega canciones para ver lo que sigue.", _sub, new Rectangle(0, 4, Width, Row), Theme.TextDim, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return;
        }

        const TextFormatFlags flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        for (int i = 0; i < VisibleCount; i++)
        {
            var it = _items[i];
            int y = i * Row;
            if (i == _hover)
                using (var path = Theme.Rounded(new Rectangle(0, y, Width - 1, Row - 4), 8))
                using (var b = new SolidBrush(HoverBack)) g.FillPath(b, path);

            var img = new Rectangle(6, y + (Row - 4 - Thumb) / 2, Thumb, Thumb);
            using (var clip = Theme.Rounded(img, 6))
            {
                g.SetClip(clip);
                g.DrawImage(it.Cover, img);
                g.ResetClip();
            }

            int x = img.Right + 10, w = Math.Max(0, Width - x - 46);
            TextRenderer.DrawText(g, it.Title, _title, new Rectangle(x, y + 5, w, 20), Color.White, flags);
            TextRenderer.DrawText(g, it.Artist, _sub, new Rectangle(x, y + 24, w, 18), Theme.TextDim, flags);
            TextRenderer.DrawText(g, it.Time, _sub, new Rectangle(Width - 46, y, 40, Row - 4), Theme.TextDim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    private int RowAt(int y) { int i = y / Row; return y >= 0 && i < VisibleCount ? i : -1; }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = RowAt(e.Y);
        Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
        if (h != _hover) { _hover = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover != -1) { _hover = -1; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int i = RowAt(e.Y);
        if (i >= 0) EntryClicked?.Invoke(_items[i].Index);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _title.Dispose(); _sub.Dispose(); }
        base.Dispose(disposing);
    }
}
