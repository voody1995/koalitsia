using AniChai.Core;
using Xunit;

public class ControllerTests
{
    class Fake : IMouseNudger { public int Count; public void Nudge() => Count++; }
    static readonly DateTime T0 = new(2026, 12, 14, 10, 0, 0);

    static (Controller c, Fake f, Func<DateTime> clock, Action<TimeSpan> adv) Make(Settings s)
    {
        var now = T0; var f = new Fake();
        var c = new Controller(s, f, () => now);
        return (c, f, () => now, d => { now += d; });
    }

    [Fact] public void Nudges_after_interval_not_before()
    {
        var (c, f, _, adv) = Make(Settings.Defaults with { IntervalMinutes = 10 });
        adv(TimeSpan.FromMinutes(9)); c.Tick(); Assert.Equal(0, f.Count);
        adv(TimeSpan.FromMinutes(1)); c.Tick(); Assert.Equal(1, f.Count);
        adv(TimeSpan.FromMinutes(5)); c.Tick(); Assert.Equal(1, f.Count);
    }

    [Fact] public void Does_not_nudge_when_disabled()
    {
        var (c, f, _, adv) = Make(Settings.Defaults with { Enabled = false });
        adv(TimeSpan.FromHours(1)); c.Tick(); Assert.Equal(0, f.Count); Assert.False(c.IsActive);
    }

    [Fact] public void Does_not_nudge_outside_hours()
    {
        var (c, f, _, adv) = Make(Settings.Defaults with { UseWorkingHours = true, WorkStart = new TimeOnly(1, 0), WorkEnd = new TimeOnly(2, 0) });
        adv(TimeSpan.FromHours(1)); c.Tick(); Assert.Equal(0, f.Count);
    }

    [Fact] public void Timer_expiry_disables_and_raises_StateChanged()
    {
        var (c, f, _, adv) = Make(Settings.Defaults with { TimerMinutes = 30 });
        int raised = 0; c.StateChanged += () => raised++;
        adv(TimeSpan.FromMinutes(31)); c.Tick();
        Assert.False(c.IsActive); Assert.False(c.Current.Enabled); Assert.Equal(1, raised);
    }

    [Fact] public void Apply_with_new_interval_takes_effect()
    {
        var (c, f, _, adv) = Make(Settings.Defaults);
        c.Apply(Settings.Defaults with { IntervalMinutes = 2 });
        adv(TimeSpan.FromMinutes(2)); c.Tick(); Assert.Equal(1, f.Count);
    }

    [Fact] public void Apply_does_not_enable_when_Enabled_false()
    {
        var (c, f, _, adv) = Make(Settings.Defaults);
        c.Apply(Settings.Defaults with { Enabled = false });
        adv(TimeSpan.FromHours(1)); c.Tick(); Assert.Equal(0, f.Count); Assert.False(c.IsActive);
    }
}

public class ControllerNudgeNowTests
{
    class Fake : IMouseNudger { public int Count; public void Nudge() => Count++; }

    [Fact] public void NudgeNow_nudges_immediately_even_when_disabled()
    {
        var f = new Fake();
        var c = new Controller(Settings.Defaults with { Enabled = false }, f, () => DateTime.Now);
        c.NudgeNow();
        Assert.Equal(1, f.Count);
    }
}

public class WorkdaySimulationTests
{
    class Fake : IMouseNudger { public List<DateTime> At = new(); public Func<DateTime> Clock = null!; public void Nudge() => At.Add(Clock()); }

    [Fact] public void Full_workday_nudges_only_inside_hours_and_stops_at_timer()
    {
        // Monday 07:00 start; hours 08:00-12:00; every 10 min; timer 5h from enable (ends 12:00 anyway, tested separately below)
        var now = new DateTime(2026, 12, 14, 7, 0, 0);
        var f = new Fake { Clock = () => now };
        var s = Settings.Defaults with { UseWorkingHours = true, WorkStart = new TimeOnly(8, 0), WorkEnd = new TimeOnly(12, 0), IntervalMinutes = 10 };
        var c = new Controller(s, f, () => now);
        for (int sec = 0; sec < 6 * 3600; sec++) { c.Tick(); now = now.AddSeconds(1); }
        Assert.NotEmpty(f.At);
        Assert.All(f.At, t => Assert.InRange(t.Hour, 8, 11));
        Assert.Equal(24, f.At.Count);                 // 08:00..11:50 every 10 min
        Assert.True(c.Current.Enabled);               // no timer set, still enabled
    }

    [Fact] public void Timer_of_one_hour_stops_after_six_nudges_and_stays_off()
    {
        var now = new DateTime(2026, 12, 14, 9, 0, 0);
        var f = new Fake { Clock = () => now };
        var c = new Controller(Settings.Defaults with { IntervalMinutes = 10, TimerMinutes = 60 }, f, () => now);
        for (int sec = 0; sec < 3 * 3600; sec++) { c.Tick(); now = now.AddSeconds(1); }
        Assert.Equal(5, f.At.Count);                  // 09:10..09:50; at 10:00 timer expires first
        Assert.False(c.Current.Enabled); Assert.False(c.IsActive);
    }
}
