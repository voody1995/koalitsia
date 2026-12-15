using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace AniChai.App;

/// <summary>Draws the heart: one smooth bezier outline shared by the floating heart, the tray icon and the settings header.</summary>
static class HeartArt
{
    static readonly Color Top = Color.FromArgb(0xFF, 0x4D, 0x6D);
    static readonly Color Bottom = Color.FromArgb(0xE0, 0x1E, 0x4F);
    static readonly Color Off = Color.FromArgb(0x9A, 0xA3, 0xAF);

    // The outline in a 100x100 box: 6 cubic segments, start point + 3 points each.
    static readonly PointF[] Outline =
    {
        new(50, 92),
        new(20, 70), new(4, 52), new(4, 32),
        new(4, 16), new(16, 6), new(30, 6),
        new(40, 6), new(47, 12), new(50, 20),
        new(53, 12), new(60, 6), new(70, 6),
        new(84, 6), new(96, 16), new(96, 32),
        new(96, 52), new(80, 70), new(50, 92),
    };

    /// <summary>The heart scaled to fit <paramref name="box"/> (aspect preserved, centered). Caller disposes.</summary>
    public static GraphicsPath HeartPath(RectangleF box)
    {
        var path = new GraphicsPath();
        path.AddBeziers(Outline);
        path.CloseFigure();
        float s = Math.Min(box.Width, box.Height) / 100f;
        using var m = new Matrix();
        m.Translate(box.X + (box.Width - 100 * s) / 2, box.Y + (box.Height - 100 * s) / 2);
        m.Scale(s, s);
        path.Transform(m);
        return path;
    }

    /// <summary>A square, transparent-background frame of the heart. <paramref name="scale"/> 1 = 80% of the frame.</summary>
    public static Bitmap Render(int pixelSize, float scale, bool active)
    {
        var bmp = new Bitmap(pixelSize, pixelSize, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        float side = pixelSize * 0.8f * scale;
        var box = new RectangleF((pixelSize - side) / 2, (pixelSize - side) / 2 - pixelSize * 0.02f, side, side);

        DrawShadow(g, box, pixelSize, active);

        using var path = HeartPath(box);
        if (active)
        {
            using var brush = new LinearGradientBrush(path.GetBounds(), Top, Bottom, 55f);
            g.FillPath(brush, path);
        }
        else
        {
            using var brush = new SolidBrush(Off);
            g.FillPath(brush, path);
        }
        DrawHighlight(g, box, active);
        return bmp;
    }

    // Soft shadow: fill a copy at quarter resolution, then upscale smoothly so the edge blurs.
    static void DrawShadow(Graphics g, RectangleF box, int pixelSize, bool active)
    {
        int small = Math.Max(8, pixelSize / 4);
        float k = small / (float)pixelSize;
        using var sm = new Bitmap(small, small, PixelFormat.Format32bppPArgb);
        using (var sg = Graphics.FromImage(sm))
        {
            sg.SmoothingMode = SmoothingMode.AntiAlias;
            using var p = HeartPath(new RectangleF(box.X * k, (box.Y + pixelSize * 0.04f) * k, box.Width * k, box.Height * k));
            using var b = new SolidBrush(active ? Color.FromArgb(110, 0xE0, 0x1E, 0x4F) : Color.FromArgb(60, 0x6B, 0x72, 0x80));
            sg.FillPath(b, p);
        }
        var old = g.InterpolationMode;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(sm, new Rectangle(0, 0, pixelSize, pixelSize));
        g.InterpolationMode = old;
    }

    // A small white glint on the upper-left lobe (center 27,22 in the 100-box, tilted).
    static void DrawHighlight(Graphics g, RectangleF box, bool active)
    {
        float s = Math.Min(box.Width, box.Height) / 100f;
        using var glint = new GraphicsPath();
        glint.AddEllipse(-10f, -5.5f, 20f, 11f);
        using var m = new Matrix();
        m.Translate(box.X + box.Width / 2 - 50 * s + 27 * s, box.Y + box.Height / 2 - 50 * s + 22 * s);
        m.Rotate(-35);
        m.Scale(s, s);
        glint.Transform(m);
        using var b = new SolidBrush(Color.FromArgb(active ? 107 : 77, Color.White));
        g.FillPath(b, glint);
    }

    /// <summary>32 px active heart for the system tray, with its native handle released.</summary>
    public static Icon TrayIcon()
    {
        using var bmp = Render(32, 1.15f, true);
        IntPtr h = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(h);
            return (Icon)tmp.Clone(); // Clone copies the icon, so the original handle can be destroyed
        }
        finally { DestroyIcon(h); }
    }

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr hIcon);
}
