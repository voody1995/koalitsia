using System.Drawing.Drawing2D;

namespace AniChai.App.Ui;

/// <summary>A flat rounded button: accent-filled when <see cref="Primary"/>, white with a border otherwise.</summary>
class FlatButton : Button
{
    bool _hot, _down;

    public bool Primary { get; set; }

    public FlatButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        Font = Theme.Body;
        Cursor = Cursors.Hand;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = new Padding(4, 0, 4, 0);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        return new Size(text.Width + LogicalToDeviceUnits(32), Math.Max(text.Height + LogicalToDeviceUnits(14), LogicalToDeviceUnits(36)));
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; _down = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs mevent) { base.OnMouseDown(mevent); _down = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); _down = false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color fill, text, border;
        if (Primary)
        {
            fill = _down ? Theme.AccentPressed : _hot ? Theme.AccentHover : Theme.Accent;
            text = Color.White; border = fill;
        }
        else
        {
            fill = _down ? Theme.Border : _hot ? Theme.ChipOff : Color.White;
            text = Theme.Text; border = Theme.Border;
        }
        if (!Enabled)
        {
            fill = Theme.Blend(fill, Color.White, 0.55f);
            text = Theme.Blend(text, Color.White, 0.5f);
            border = Theme.Blend(border, Color.White, 0.55f);
        }

        using (var path = Theme.Rounded(r, LogicalToDeviceUnits(8)))
        {
            using var b = new SolidBrush(fill);
            g.FillPath(b, path);
            using var pen = new Pen(border, 1f);
            g.DrawPath(pen, path);
            if (Focused && ShowFocusCues)
            {
                using var ring = new Pen(Color.FromArgb(140, Theme.Accent), 2f);
                g.DrawPath(ring, path);
            }
        }

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                    TextFormatFlags.SingleLine | (RightToLeft == RightToLeft.Yes ? TextFormatFlags.RightToLeft : 0);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), text, flags);
    }
}
