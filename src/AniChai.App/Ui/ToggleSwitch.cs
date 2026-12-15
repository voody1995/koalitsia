using System.Drawing.Drawing2D;

namespace AniChai.App.Ui;

/// <summary>An on/off pill switch. In right-to-left layouts the knob slides the mirrored way.</summary>
class ToggleSwitch : Control
{
    bool _checked;

    public event EventHandler? CheckedChanged;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(44, 24);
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

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnRightToLeftChanged(EventArgs e) { base.OnRightToLeftChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        var track = Checked ? Theme.Accent : Theme.TrackOff;
        if (!Enabled) track = Theme.Blend(track, Color.White, 0.6f);

        using (var path = Theme.Rounded(r, r.Height / 2))
        {
            using var fill = new SolidBrush(track);
            g.FillPath(fill, path);
            if (Focused && ShowFocusCues)
            {
                using var ring = new Pen(Color.FromArgb(140, Theme.Accent), 2f);
                g.DrawPath(ring, path);
            }
        }

        int pad = Math.Max(2, r.Height / 8), d = r.Height - 2 * pad;
        bool atRight = Checked ^ (RightToLeft == RightToLeft.Yes);
        int x = atRight ? r.Right - pad - d : r.X + pad;
        using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(shadow, x, r.Y + pad + 1, d, d);
        using (var knob = new SolidBrush(Color.White)) g.FillEllipse(knob, x, r.Y + pad, d, d);
    }
}
