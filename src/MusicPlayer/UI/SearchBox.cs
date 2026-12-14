using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

/// <summary>
/// Buscador en forma de pildora (como en el Figma). Filtra la biblioteca por titulo, artista o album.
/// Enter = reproducir el primer resultado, Esc = borrar y salir del buscador. La X de la derecha borra.
/// </summary>
public sealed class SearchBox : Control
{
    private readonly TextBox _box = new()
    {
        BorderStyle = BorderStyle.None, BackColor = Theme.SearchFill, ForeColor = Color.White,
        Font = Theme.F(10), PlaceholderText = "Buscar titulo, artista o album",
    };

    public event EventHandler? QueryChanged;
    public event EventHandler? Submitted;

    public string Query => _box.Text.Trim();

    public SearchBox()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Size = new Size(400, 36);
        Cursor = Cursors.IBeam;
        Controls.Add(_box);

        _box.TextChanged += (_, _) => { Invalidate(); QueryChanged?.Invoke(this, EventArgs.Empty); };
        _box.GotFocus += (_, _) => Invalidate();
        _box.LostFocus += (_, _) => Invalidate();
        _box.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                _box.Clear();
                if (FindForm() is Form f) f.ActiveControl = null;   // devuelve el teclado a los atajos
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Submitted?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    /// <summary>Toma los colores de la paleta actual (ver Theme.Apply).</summary>
    public void ApplyTheme() { _box.BackColor = Theme.SearchFill; Invalidate(); }

    private Rectangle IconRect => new(Width - Height, 0, Height, Height);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int h = _box.PreferredHeight, left = Height / 2 + 4;
        _box.SetBounds(left, (Height - h) / 2, Math.Max(10, Width - left - Height), h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Theme.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
        {
            using (var b = new SolidBrush(Theme.SearchFill)) g.FillPath(b, path);
            using (var p = new Pen(_box.Focused ? Theme.Accent : Theme.SearchBorder)) g.DrawPath(p, path);
        }

        var ic = IconRect;
        int cx = ic.X + ic.Width / 2 - 2, cy = ic.Height / 2;
        using var pen = new Pen(Color.White, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        if (_box.TextLength > 0)
        {   // X para borrar la busqueda
            g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
            g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
        }
        else
        {   // lupa
            g.DrawEllipse(pen, cx - 7, cy - 7, 11, 11);
            g.DrawLine(pen, cx + 3, cy + 3, cx + 7, cy + 7);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = IconRect.Contains(e.Location) && _box.TextLength > 0 ? Cursors.Hand : Cursors.IBeam;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (IconRect.Contains(e.Location) && _box.TextLength > 0) _box.Clear();
        _box.Focus();
    }
}
