using System.Drawing.Drawing2D;

namespace AniChai.App.Ui;

/// <summary>A white rounded panel with a small heading; put its content rows in <see cref="Body"/>.</summary>
class Card : Panel
{
    string _title = "";

    public FlowLayoutPanel Body { get; } = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
    };

    public Card()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16, 36, 16, 16); // top space holds the heading
        Margin = new Padding(0, 0, 0, 12);
        Controls.Add(Body);
    }

    public string Title
    {
        get => _title;
        set { _title = value; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.Rounded(r, LogicalToDeviceUnits(10)))
        {
            using var fill = new SolidBrush(Theme.Card);
            g.FillPath(fill, path);
            using var pen = new Pen(Theme.Border, 1f);
            g.DrawPath(pen, path);
        }

        bool rtl = RightToLeft == RightToLeft.Yes;
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                    (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left);
        var area = new Rectangle(Padding.Left, LogicalToDeviceUnits(10), Math.Max(0, Width - Padding.Horizontal), Theme.Small.Height + 4);
        TextRenderer.DrawText(g, _title, Theme.Small, area, Theme.Muted, flags);
    }
}
