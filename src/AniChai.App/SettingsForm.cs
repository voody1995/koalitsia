using AniChai.App.Ui;
using AniChai.Core;

namespace AniChai.App;

public class SettingsForm : Form
{
    static readonly string[] DayLetters = { "א", "ב", "ג", "ד", "ה", "ו", "ש" }; // DayOfWeek 0 = Sunday

    public event Action<Settings>? Saved;

    readonly ToggleSwitch _enabled = new();
    readonly NumericUpDown _interval = new() { Minimum = 1, Maximum = 1440, Width = 70 };
    readonly ToggleSwitch _useHours = new();
    readonly DateTimePicker _start = Picker(), _end = Picker();
    readonly DayChip[] _days = new DayChip[7];
    readonly ToggleSwitch _useTimer = new();
    readonly NumericUpDown _timer = new() { Minimum = 1, Maximum = 1440, Width = 70 };
    readonly Label _status = new() { AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Body, Margin = new Padding(0) };
    readonly Label _dayHint = new() { Text = "בחר לפחות יום אחד", AutoSize = true, ForeColor = Theme.Danger, Font = Theme.Small, Visible = false, Margin = new Padding(3, 6, 3, 0) };
    readonly PictureBox _heart = new() { Size = new Size(40, 40), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 12, 0) };
    readonly FlatButton _save = new() { Text = "שמור", Primary = true };
    readonly System.Windows.Forms.Timer _statusTimer = new() { Interval = 1000 };
    readonly Func<string> _getStatus;
    readonly Settings _orig;

    static DateTimePicker Picker() => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Width = 70, RightToLeft = RightToLeft.No };

    public SettingsForm(Settings s, Action onTest, Func<string> getStatus)
    {
        _orig = s; _getStatus = getStatus;
        Text = "אני חי! – הגדרות";
        Font = Theme.Body; BackColor = Theme.Bg; ForeColor = Theme.Text;
        RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; TopMost = true;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96f, 96f);
        AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Padding = new Padding(20);
        Icon = HeartArt.TrayIcon();

        // Header: heart, title + live status, and the big on/off switch at the far end.
        var title = new Label { Text = "אני חי!", AutoSize = true, Font = Theme.Title, Margin = new Padding(0) };
        var titles = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        titles.Controls.Add(title);
        titles.Controls.Add(_status);
        var header = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 16) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _enabled.Anchor = AnchorStyles.None;
        header.Controls.Add(_heart, 0, 0);
        header.Controls.Add(titles, 1, 0);
        header.Controls.Add(_enabled, 2, 0);

        // Cards.
        var every = new Card { Title = "תדירות" };
        every.Body.Controls.Add(Row(L("הזז עכבר כל"), _interval, L("דקות")));

        var hours = new Card { Title = "שעות וימים" };
        hours.Body.Controls.Add(Row(_useHours, ToggleLabel("רק בשעות עבודה", _useHours)));
        hours.Body.Controls.Add(Row(L("משעה"), _start, L("עד"), _end));
        var dayRow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        for (int i = 0; i < 7; i++)
        {
            _days[i] = new DayChip { Text = DayLetters[i], Margin = new Padding(3, 0, 3, 0) };
            dayRow.Controls.Add(_days[i]); // Sunday first = rightmost in the RTL layout
        }
        hours.Body.Controls.Add(dayRow);
        hours.Body.Controls.Add(_dayHint);

        var timer = new Card { Title = "טיימר" };
        timer.Body.Controls.Add(Row(_useTimer, ToggleLabel("כבה אוטומטית", _useTimer)));
        timer.Body.Controls.Add(Row(L("בעוד"), _timer, L("דקות")));

        // Footer.
        var cancel = new FlatButton { Text = "בטל" };
        var test = new FlatButton { Text = "בדוק עכשיו" };
        _save.Click += (_, _) => { Saved?.Invoke(Collect()); Close(); };
        cancel.Click += (_, _) => Close();
        test.Click += (_, _) => onTest();
        var footer = Row(_save, cancel, test);
        footer.Margin = new Padding(0, 4, 0, 0);

        var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill, MinimumSize = new Size(360, 0) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (Control c in new Control[] { header, every, hours, timer, footer })
        {
            if (c is Card) c.Dock = DockStyle.Fill;
            root.Controls.Add(c);
        }
        Controls.Add(root);
        AcceptButton = _save; CancelButton = cancel;

        // Initial values, then wire changes.
        _enabled.Checked = s.Enabled;
        _interval.Value = Math.Clamp(s.IntervalMinutes, 1, 1440);
        _useHours.Checked = s.UseWorkingHours;
        _start.Value = DateTime.Today.Add(s.WorkStart.ToTimeSpan());
        _end.Value = DateTime.Today.Add(s.WorkEnd.ToTimeSpan());
        for (int i = 0; i < 7; i++) _days[i].Checked = s.Days.Contains((DayOfWeek)i);
        _useTimer.Checked = s.TimerMinutes is not null;
        _timer.Value = Math.Clamp(s.TimerMinutes ?? 180, 1, 1440);

        _enabled.CheckedChanged += (_, _) => UpdateHeart();
        _useHours.CheckedChanged += (_, _) => SyncControls();
        _useTimer.CheckedChanged += (_, _) => SyncControls();
        foreach (var d in _days) d.CheckedChanged += (_, _) => SyncControls();

        _statusTimer.Tick += (_, _) => _status.Text = _getStatus();
        _statusTimer.Start();
        _status.Text = _getStatus();
        UpdateHeart();
        SyncControls();
    }

    // Greys out what has no effect right now, and blocks saving working hours with no day selected.
    void SyncControls()
    {
        bool hoursOn = _useHours.Checked;
        _start.Enabled = _end.Enabled = hoursOn;
        foreach (var d in _days) d.Enabled = hoursOn;
        _timer.Enabled = _useTimer.Checked;
        bool ok = SettingsRules.IsSavable(Collect());
        _save.Enabled = ok;
        _dayHint.Visible = !ok;
    }

    void UpdateHeart()
    {
        var old = _heart.Image;
        _heart.Image = HeartArt.Render(80, 1.15f, _enabled.Checked);
        old?.Dispose();
    }

    static Label L(string text, int top = 4) =>
        new() { Text = text, AutoSize = true, Margin = new Padding(6, top, 6, 0) };

    static Label ToggleLabel(string text, ToggleSwitch toggle)
    {
        var l = L(text, 2);
        l.Cursor = Cursors.Hand;
        l.Click += (_, _) => { if (toggle.Enabled) toggle.Checked = !toggle.Checked; };
        return l;
    }

    static FlowLayoutPanel Row(params Control[] cs)
    {
        var p = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        p.Controls.AddRange(cs);
        return p;
    }

    Settings Collect() => _orig with
    {
        Enabled = _enabled.Checked,
        IntervalMinutes = Schedule.ClampInterval((int)_interval.Value),
        UseWorkingHours = _useHours.Checked,
        WorkStart = TimeOnly.FromDateTime(_start.Value),
        WorkEnd = TimeOnly.FromDateTime(_end.Value),
        Days = Enumerable.Range(0, 7).Where(i => _days[i].Checked).Select(i => (DayOfWeek)i).ToArray(),
        TimerMinutes = _useTimer.Checked ? (int)_timer.Value : null,
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _statusTimer.Dispose(); _heart.Image?.Dispose(); Icon?.Dispose(); }
        base.Dispose(disposing);
    }
}
