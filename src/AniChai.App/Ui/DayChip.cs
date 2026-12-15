using System.Drawing.Drawing2D;

namespace AniChai.App.Ui;

/// <summary>A round toggle showing one letter, used for the days of the week.</summary>
class DayChip : Control
{
    bool _checked, _hot;

    public event EventHandler? CheckedChanged;

    public DayChip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(34, 34);
        Font = Theme.Body;
        AccessibleRole = AccessibleRole.CheckButton;
    }

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Enabled) Checked = !Checked;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space && Enabled) { Checked = !Checked; e.Handled = true; }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var r = new Rectangle(1, 1, Width - 3, Height - 3);
        Color fill = Checked ? (_hot ? Theme.AccentHover : Theme.Accent) : (_hot ? Theme.Border : Theme.ChipOff);
        Color text = Checked ? Color.White : Theme.Muted;
        if (!Enabled)
        {
            fill = Theme.Blend(fill, Color.White, 0.6f);
            text = Theme.Blend(text, Color.White, 0.5f);
        }

        using (var b = new SolidBrush(fill)) g.FillEllipse(b, r);
        if (Focused && ShowFocusCues)
        {
            using var ring = new Pen(Color.FromArgb(140, Theme.Accent), 2f);
            g.DrawEllipse(ring, r);
        }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }
}
