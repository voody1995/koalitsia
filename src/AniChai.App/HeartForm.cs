using System.Drawing.Imaging;
using AniChai.Core;

namespace AniChai.App;

public class HeartForm : Form
{
    const int LogicalSize = 64;
    const int ExNoActivate = 0x08000000; // clicking the heart must not steal focus from the window being worked in

    readonly Controller _c;
    readonly SettingsStore _store;
    readonly NotifyIcon _tray;
    readonly ToolTip _tip = new() { ShowAlways = true, InitialDelay = 300 };
    readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };
    readonly System.Windows.Forms.Timer _anim = new() { Interval = 40 };
    SettingsForm? _settings;
    Point _downScreen, _downForm;
    bool _dragging, _hover;
    float _hoverAmt;   // 0..1, eased: hover grows the heart a little
    float _blend;      // 0 = "off" look, 1 = "active" look, eased: soft change between the two
    int _lastFrameKey;

    public HeartForm(Controller c, SettingsStore store)
    {
        _c = c; _store = store;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        FixSize();
        Text = "אני חי!";
        Location = StartLocation(c.Current, PixelSize);
        _blend = TargetBlend;

        _tray = new NotifyIcon { Icon = HeartArt.TrayIcon(), Text = "אני חי!", Visible = true, ContextMenuStrip = new ContextMenuStrip() };
        _tray.ContextMenuStrip.Items.Add("פתח הגדרות", null, (_, _) => OpenSettings());
        _tray.ContextMenuStrip.Items.Add("יציאה", null, (_, _) => { _tray.Visible = false; Application.Exit(); });
        _tray.DoubleClick += (_, _) => OpenSettings();

        // The heart is only redrawn while something changes: the heartbeat, hovering, or a state change.
        _tick.Tick += (_, _) => { _c.Tick(); RefreshTip(); EnsureAnimating(); };
        _anim.Tick += (_, _) => OnAnimTick();
        _c.StateChanged += () => { Persist(); RefreshTip(); EnsureAnimating(); };
        _tick.Start();
        RefreshTip();
        EnsureAnimating();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= LayeredWindow.ExLayered | LayeredWindow.ExToolWindow | ExNoActivate;
            return cp;
        }
    }

    // The window is exactly as big as the frame we present, so the frame size comes from the DPI,
    // not from the form's own size (WinForms may adjust that while the handle is created).
    int PixelSize => LogicalToDeviceUnits(LogicalSize);

    // Pin the size: without min/max the OS applies its default minimum window size and moving the window could resize it.
    void FixSize()
    {
        var s = new Size(PixelSize, PixelSize);
        MinimumSize = MaximumSize = s;
        ClientSize = s;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        FixSize();
        RenderFrame(force: true);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        FixSize();
        RenderFrame(force: true);
    }

    static Point StartLocation(Settings s, int px)
    {
        var area = Screen.PrimaryScreen!.WorkingArea;
        var def = new Point(area.Right - px - 4, area.Top + (area.Height - px) / 2);
        if (s.HeartX < 0 || s.HeartY < 0) return def;
        var r = new Rectangle(s.HeartX, s.HeartY, px, px);
        return Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(r)) ? r.Location : def; // monitor removed -> back on screen
    }

    void Persist()
    {
        // Keep the controller's copy in sync (position), then write to disk.
        _store.Save(_c.Current with { HeartX = Left, HeartY = Top });
    }

    void OpenSettings()
    {
        if (_settings is { IsDisposed: false }) { _settings.Activate(); return; }
        _settings = new SettingsForm(_c.Current, _c.NudgeNow, () => StatusFormatter.Describe(_c.State, _c.NextNudgeIn));
        _settings.Saved += s => _c.Apply(s with { HeartX = Left, HeartY = Top });
        _settings.Show();
    }

    // ---- hover, click, drag -------------------------------------------------

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true; RefreshTip(); EnsureAnimating();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false; EnsureAnimating();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _downScreen = Cursor.Position; _downForm = Location; _dragging = false;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var d = new Point(Cursor.Position.X - _downScreen.X, Cursor.Position.Y - _downScreen.Y);
        if (!_dragging && Math.Abs(d.X) + Math.Abs(d.Y) > 4) _dragging = true;
        if (_dragging) Location = new Point(_downForm.X + d.X, _downForm.Y + d.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        if (_dragging) { _c.Apply(_c.Current with { HeartX = Left, HeartY = Top }); }
        else OpenSettings();
        _dragging = false;
    }

    // ---- drawing --------------------------------------------------------------

    float TargetBlend => _c.State == HeartState.Active ? 1f : 0f;

    bool NeedsAnimation => _c.State == HeartState.Active || _hoverAmt != (_hover ? 1f : 0f) || _blend != TargetBlend;

    void RefreshTip() => _tip.SetToolTip(this, StatusFormatter.Describe(_c.State, _c.NextNudgeIn));

    void EnsureAnimating()
    {
        if (NeedsAnimation && !_anim.Enabled) _anim.Start();
        if (!NeedsAnimation) RenderFrame(); // e.g. the state just flipped to a still look
    }

    void OnAnimTick()
    {
        _hoverAmt = Approach(_hoverAmt, _hover ? 1f : 0f, 0.2f);
        _blend = Approach(_blend, TargetBlend, 0.12f);
        RenderFrame();
        if (!NeedsAnimation) _anim.Stop();
    }

    static float Approach(float v, float target, float step) =>
        v < target ? Math.Min(v + step, target) : Math.Max(v - step, target);

    void RenderFrame(bool force = false)
    {
        if (!IsHandleCreated) return;
        int px = PixelSize;
        float grow = 1f + 0.08f * _hoverAmt;
        float pulse = (float)Heartbeat.Pulse(Environment.TickCount64 / 1000.0);
        float activeScale = (0.86f + 0.12f * pulse) * grow;
        float offScale = 0.84f * grow;

        // Skip frames that would look identical (e.g. during the rest between heartbeats).
        int key = HashCode.Combine((int)(activeScale * 400), (int)(offScale * 400), (int)(_blend * 100), px);
        if (!force && key == _lastFrameKey) return;
        _lastFrameKey = key;

        if (_blend >= 0.999f) { LayeredWindow.Present(this, Frame(px, activeScale, true)); return; }
        if (_blend <= 0.001f) { LayeredWindow.Present(this, Frame(px, offScale, false)); return; }

        // Mid-transition: fade the active heart in over the off heart.
        using var mix = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(mix))
        {
            g.DrawImage(Frame(px, offScale, false), 0, 0);
            using var ia = new ImageAttributes();
            ia.SetColorMatrix(new ColorMatrix { Matrix33 = _blend });
            g.DrawImage(Frame(px, activeScale, true), new Rectangle(0, 0, px, px), 0, 0, px, px, GraphicsUnit.Pixel, ia);
        }
        LayeredWindow.Present(this, mix);
    }

    // The heartbeat sweeps through the same few dozen sizes every cycle, so frames are drawn once and reused.
    readonly Dictionary<(int px, int q, bool active), Bitmap> _frames = new();

    Bitmap Frame(int px, float scale, bool active)
    {
        int q = (int)Math.Round(scale * 400);
        if (!_frames.TryGetValue((px, q, active), out var bmp))
        {
            if (_frames.Count > 300) ClearFrames();
            bmp = HeartArt.Render(px, q / 400f, active);
            _frames[(px, q, active)] = bmp;
        }
        return bmp;
    }

    void ClearFrames()
    {
        foreach (var b in _frames.Values) b.Dispose();
        _frames.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tick.Dispose(); _anim.Dispose(); _tip.Dispose();
            _tray.Icon?.Dispose(); _tray.Dispose();
            ClearFrames();
        }
        base.Dispose(disposing);
    }
}
