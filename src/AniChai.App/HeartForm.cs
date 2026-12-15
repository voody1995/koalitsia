using System.Drawing.Drawing2D;
using AniChai.Core;

namespace AniChai.App;

public class HeartForm : Form
{
    const int Size = 56;
    static readonly Color Key = Color.FromArgb(1, 1, 1);

    readonly Controller _c;
    readonly SettingsStore _store;
    readonly NotifyIcon _tray;
    readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };
    readonly System.Windows.Forms.Timer _anim = new() { Interval = 40 };
    SettingsForm? _settings;
    Point _downScreen, _downForm;
    bool _dragging;

    public HeartForm(Controller c, SettingsStore store)
    {
        _c = c; _store = store;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new System.Drawing.Size(Size, Size);
        BackColor = Key; TransparencyKey = Key;
        DoubleBuffered = true;
        Text = "אני חי!";
        Location = StartLocation(c.Current);

        _tray = new NotifyIcon { Icon = MakeIcon(), Text = "אני חי!", Visible = true, ContextMenuStrip = new ContextMenuStrip() };
        _tray.ContextMenuStrip.Items.Add("פתח הגדרות", null, (_, _) => OpenSettings());
        _tray.ContextMenuStrip.Items.Add("יציאה", null, (_, _) => { _tray.Visible = false; Application.Exit(); });
        _tray.DoubleClick += (_, _) => OpenSettings();

        _tick.Tick += (_, _) => _c.Tick();
        _anim.Tick += (_, _) => Invalidate();
        _c.StateChanged += () => { Persist(); Invalidate(); };
        _tick.Start(); _anim.Start();
        TopMost = true;
    }

    protected override bool ShowWithoutActivation => true;

    static Point StartLocation(Settings s)
    {
        var area = Screen.PrimaryScreen!.WorkingArea;
        var def = new Point(area.Right - Size - 4, area.Top + (area.Height - Size) / 2);
        if (s.HeartX < 0 || s.HeartY < 0) return def;
        var r = new Rectangle(s.HeartX, s.HeartY, Size, Size);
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
        _settings = new SettingsForm(_c.Current, _c.NudgeNow);
        _settings.Saved += s => _c.Apply(s with { HeartX = Left, HeartY = Top });
        _settings.Show();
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

    protected override void OnPaint(PaintEventArgs e)
    {
        bool on = _c.IsActive;
        // Gentle pulse about once a second while active; static and grey when off.
        float scale = on ? 0.82f + 0.12f * (float)Math.Sin(Environment.TickCount64 / 1000.0 * 2 * Math.PI) : 0.8f;
        DrawHeart(e.Graphics, Size, scale, on ? Color.FromArgb(220, 30, 60) : Color.FromArgb(150, 150, 150));
    }

    static void DrawHeart(Graphics g, int size, float scale, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float w = size * scale, x = (size - w) / 2, y = (size - w) / 2 + w * 0.05f;
        using var p = new GraphicsPath();
        // Two arcs for the lobes plus a V for the bottom.
        p.AddArc(x, y, w / 2, w / 2, 180, 180);
        p.AddArc(x + w / 2, y, w / 2, w / 2, 180, 180);
        p.AddLine(x + w, y + w / 4, x + w / 2, y + w * 0.95f);
        p.AddLine(x + w / 2, y + w * 0.95f, x, y + w / 4);
        p.CloseFigure();
        using var b = new SolidBrush(color);
        g.FillPath(b, p);
    }

    static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp)) DrawHeart(g, 32, 0.95f, Color.FromArgb(220, 30, 60));
        return Icon.FromHandle(bmp.GetHicon());
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _tick.Dispose(); _anim.Dispose(); _tray.Dispose(); }
        base.Dispose(disposing);
    }
}
