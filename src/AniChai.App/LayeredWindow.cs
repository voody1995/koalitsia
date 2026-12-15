using System.Runtime.InteropServices;

namespace AniChai.App;

/// <summary>Shows a form as a per-pixel-alpha window: smooth edges, and fully transparent pixels let clicks through.</summary>
static class LayeredWindow
{
    public const int ExLayered = 0x80000, ExToolWindow = 0x80;

    const int UlwAlpha = 2;
    const byte AcSrcOver = 0, AcSrcAlpha = 1;

    [StructLayout(LayoutKind.Sequential)] struct Point32 { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Size32 { public int CX, CY; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BlendFunction { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point32 pptDst, ref Size32 psize,
        IntPtr hdcSrc, ref Point32 pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);

    /// <summary>Paints <paramref name="frame"/> as the window's content, at the form's current position, resizing it to the bitmap.</summary>
    public static void Present(Form form, Bitmap frame)
    {
        if (!form.IsHandleCreated) return;
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = frame.GetHbitmap(Color.FromArgb(0));
        IntPtr old = SelectObject(memDc, hBitmap);
        try
        {
            var dst = new Point32 { X = form.Left, Y = form.Top };
            var size = new Size32 { CX = frame.Width, CY = frame.Height };
            var src = new Point32();
            var blend = new BlendFunction { BlendOp = AcSrcOver, SourceConstantAlpha = 255, AlphaFormat = AcSrcAlpha };
            UpdateLayeredWindow(form.Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, UlwAlpha);
        }
        finally
        {
            SelectObject(memDc, old);
            DeleteObject(hBitmap);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}
