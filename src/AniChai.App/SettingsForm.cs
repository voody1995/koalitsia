using AniChai.Core;

namespace AniChai.App;

public class SettingsForm : Form
{
    static readonly string[] DayNames = { "ראשון", "שני", "שלישי", "רביעי", "חמישי", "שישי", "שבת" }; // DayOfWeek 0=Sunday

    public event Action<Settings>? Saved;

    readonly CheckBox _enabled = new() { Text = "פעיל (הלב פועם)", AutoSize = true };
    readonly NumericUpDown _interval = new() { Minimum = 1, Maximum = 1440, Width = 70 };
    readonly CheckBox _useHours = new() { Text = "שעות עבודה:", AutoSize = true };
    readonly DateTimePicker _start = Picker(), _end = Picker();
    readonly CheckBox[] _days = new CheckBox[7];
    readonly CheckBox _useTimer = new() { Text = "כבה אוטומטית בעוד:", AutoSize = true };
    readonly NumericUpDown _timer = new() { Minimum = 1, Maximum = 1440, Width = 70 };
    readonly Settings _orig;

    static DateTimePicker Picker() => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Width = 70, RightToLeft = RightToLeft.No };

    public SettingsForm(Settings s, Action onTest)
    {
        _orig = s;
        Text = "אני חי! – הגדרות";
        RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; TopMost = true;
        AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Padding = new Padding(12);

        var root = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        root.Controls.Add(_enabled);
        root.Controls.Add(Row(new Label { Text = "הזז עכבר כל", AutoSize = true, Margin = new Padding(3, 6, 3, 0) }, _interval, new Label { Text = "דקות", AutoSize = true, Margin = new Padding(3, 6, 3, 0) }));
        root.Controls.Add(Row(_useHours, _start, new Label { Text = "עד", AutoSize = true, Margin = new Padding(3, 6, 3, 0) }, _end));
        var days = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        for (int i = 0; i < 7; i++) { _days[i] = new CheckBox { Text = DayNames[i], AutoSize = true }; days.Controls.Add(_days[i]); }
        root.Controls.Add(days);
        root.Controls.Add(Row(_useTimer, _timer, new Label { Text = "דקות", AutoSize = true, Margin = new Padding(3, 6, 3, 0) }));
        var ok = new Button { Text = "שמור", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "בטל", DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += (_, _) => { Saved?.Invoke(Collect()); Close(); };
        cancel.Click += (_, _) => Close();
        var test = new Button { Text = "בדוק עכשיו", AutoSize = true };
        test.Click += (_, _) => onTest();
        root.Controls.Add(Row(ok, cancel, test));
        Controls.Add(root);
        AcceptButton = ok; CancelButton = cancel;

        _enabled.Checked = s.Enabled;
        _interval.Value = Math.Clamp(s.IntervalMinutes, 1, 1440);
        _useHours.Checked = s.UseWorkingHours;
        _start.Value = DateTime.Today.Add(s.WorkStart.ToTimeSpan());
        _end.Value = DateTime.Today.Add(s.WorkEnd.ToTimeSpan());
        for (int i = 0; i < 7; i++) _days[i].Checked = s.Days.Contains((DayOfWeek)i);
        _useTimer.Checked = s.TimerMinutes is not null;
        _timer.Value = Math.Clamp(s.TimerMinutes ?? 180, 1, 1440);
    }

    static FlowLayoutPanel Row(params Control[] cs)
    {
        var p = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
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
}
