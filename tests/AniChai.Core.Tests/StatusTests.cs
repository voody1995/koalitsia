using AniChai.Core;
using Xunit;

public class StatusTests
{
    class Fake : IMouseNudger { public int Count; public void Nudge() => Count++; }
    static readonly DateTime T0 = new(2026, 12, 14, 10, 0, 0); // a Monday, 10:00

    static (Controller c, Action<TimeSpan> adv) Make(Settings s)
    {
        var now = T0;
        var c = new Controller(s, new Fake(), () => now);
        return (c, d => { now += d; });
    }

    [Fact] public void State_off_when_disabled()
    {
        var (c, _) = Make(Settings.Defaults with { Enabled = false });
        Assert.Equal(HeartState.Off, c.State);
    }

    [Fact] public void State_waiting_when_enabled_outside_hours()
    {
        var (c, _) = Make(Settings.Defaults with { UseWorkingHours = true, WorkStart = new TimeOnly(1, 0), WorkEnd = new TimeOnly(2, 0) });
        Assert.Equal(HeartState.WaitingForHours, c.State);
    }

    [Fact] public void State_active_when_enabled_in_hours()
    {
        var (c, _) = Make(Settings.Defaults with { UseWorkingHours = true, WorkStart = new TimeOnly(8, 0), WorkEnd = new TimeOnly(17, 0) });
        Assert.Equal(HeartState.Active, c.State);
    }

    [Fact] public void State_off_after_timer_expiry()
    {
        var (c, adv) = Make(Settings.Defaults with { TimerMinutes = 30 });
        adv(TimeSpan.FromMinutes(31)); c.Tick();
        Assert.Equal(HeartState.Off, c.State);
    }

    [Fact] public void NextNudgeIn_counts_down()
    {
        var (c, adv) = Make(Settings.Defaults with { IntervalMinutes = 10 });
        adv(TimeSpan.FromMinutes(3));
        Assert.Equal(TimeSpan.FromMinutes(7), c.NextNudgeIn);
        adv(TimeSpan.FromMinutes(7)); c.Tick();           // the nudge fires and the countdown restarts
        Assert.Equal(TimeSpan.FromMinutes(10), c.NextNudgeIn);
    }

    [Fact] public void NextNudgeIn_null_when_not_active()
    {
        var (off, _) = Make(Settings.Defaults with { Enabled = false });
        var (waiting, _) = Make(Settings.Defaults with { UseWorkingHours = true, WorkStart = new TimeOnly(1, 0), WorkEnd = new TimeOnly(2, 0) });
        Assert.Null(off.NextNudgeIn);
        Assert.Null(waiting.NextNudgeIn);
    }

    [Fact] public void Describe_formats_all_states()
    {
        Assert.Equal("פעיל · הזזה הבאה בעוד 7 דק'", StatusFormatter.Describe(HeartState.Active, TimeSpan.FromSeconds(390)));
        Assert.Equal("פעיל · הזזה הבאה בעוד פחות מדקה", StatusFormatter.Describe(HeartState.Active, TimeSpan.FromSeconds(20)));
        Assert.Equal("פעיל", StatusFormatter.Describe(HeartState.Active, null));
        Assert.Equal("כבוי", StatusFormatter.Describe(HeartState.Off, null));
        Assert.Equal("ממתין לשעות העבודה", StatusFormatter.Describe(HeartState.WaitingForHours, null));
    }

    [Fact] public void IsSavable_false_only_when_hours_on_and_no_days()
    {
        var s = Settings.Defaults;
        Assert.True(SettingsRules.IsSavable(s));
        Assert.True(SettingsRules.IsSavable(s with { Days = Array.Empty<DayOfWeek>() }));
        Assert.False(SettingsRules.IsSavable(s with { UseWorkingHours = true, Days = Array.Empty<DayOfWeek>() }));
        Assert.True(SettingsRules.IsSavable(s with { UseWorkingHours = true, Days = new[] { DayOfWeek.Monday } }));
    }
}
