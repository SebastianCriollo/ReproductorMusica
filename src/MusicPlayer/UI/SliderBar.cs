namespace MusicPlayer.UI;

/// <summary>Barra de progreso/volumen estilo Figma. Value va de 0 a 1.</summary>
public sealed class SliderBar : Control
{
    private double _value;
    private bool _drag;
    public event EventHandler? UserChanged;
    public bool Dragging => _drag;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public double Value
    {
        get => _value;
        set { _value = Math.Clamp(value, 0, 1); Invalidate(); }
    }

    public SliderBar()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Height = 18; Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int cy = Height / 2, x = (int)(_value * (Width - 10)) + 5;
        using (var p = new Pen(Color.FromArgb(150, 60, 60), 3)) g.DrawLine(p, 5, cy, Width - 5, cy);
        using (var p = new Pen(Color.White, 3)) g.DrawLine(p, 5, cy, x, cy);
        g.FillEllipse(Brushes.White, x - 5, cy - 5, 10, 10);
    }

    private void Set(int x)
    {
        _value = Math.Clamp((x - 5) / (double)Math.Max(1, Width - 10), 0, 1);
        Invalidate(); UserChanged?.Invoke(this, EventArgs.Empty);
    }
    protected override void OnMouseDown(MouseEventArgs e) { _drag = true; Set(e.X); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (_drag) Set(e.X); base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _drag = false; base.OnMouseUp(e); }
}
