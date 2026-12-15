using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

/// <summary>
/// Divisor horizontal que se arrastra con el mouse para repartir el alto entre el visualizador
/// y la biblioteca. Avisa la posicion del mouse en coordenadas del contenedor (Dragged);
/// doble clic vuelve al reparto inicial (Reset).
/// </summary>
public sealed class SplitGrip : Control
{
    private bool _drag, _hover;

    public event Action<int>? Dragged;
    public event EventHandler? Reset;

    public SplitGrip()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.HSplit;
        Height = 12;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var handle = new Rectangle(Width / 2 - 24, Height / 2 - 2, 48, 4);
        using var path = Theme.Rounded(handle, 2);
        using var b = new SolidBrush(_drag || _hover ? Theme.Accent : Color.FromArgb(110, 255, 255, 255));
        g.FillPath(b, path);
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _drag = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _drag = false; Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnDoubleClick(EventArgs e) { base.OnDoubleClick(e); Reset?.Invoke(this, EventArgs.Empty); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag && Parent != null) Dragged?.Invoke(Parent.PointToClient(PointToScreen(e.Location)).Y);
    }
}
