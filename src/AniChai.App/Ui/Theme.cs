using System.Drawing.Drawing2D;

namespace AniChai.App.Ui;

/// <summary>Colors, fonts and small drawing helpers shared by the settings window controls.</summary>
static class Theme
{
    public static readonly Color Bg = Color.FromArgb(0xF7, 0xF8, 0xFA);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(0xE5, 0xE7, 0xEB);
    public static readonly Color Text = Color.FromArgb(0x1F, 0x29, 0x37);
    public static readonly Color Muted = Color.FromArgb(0x6B, 0x72, 0x80);
    public static readonly Color Accent = Color.FromArgb(0xE0, 0x1E, 0x4F);
    public static readonly Color AccentHover = Color.FromArgb(0xC8, 0x17, 0x44);
    public static readonly Color AccentPressed = Color.FromArgb(0xA8, 0x10, 0x39);
    public static readonly Color TrackOff = Color.FromArgb(0xD1, 0xD5, 0xDB);
    public static readonly Color ChipOff = Color.FromArgb(0xEE, 0xF0, 0xF3);
    public static readonly Color Danger = Color.FromArgb(0xD9, 0x2D, 0x20);

    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font Title = new("Segoe UI Semibold", 15f);
    public static readonly Font Small = new("Segoe UI", 9f);

    public static GraphicsPath Rounded(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Mixes <paramref name="a"/> toward <paramref name="b"/> by <paramref name="t"/> (0..1).</summary>
    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
}
