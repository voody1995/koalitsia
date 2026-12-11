using AniChai.Core;
using Xunit;

public class ScheduleTests
{
    static readonly DayOfWeek[] All = Enum.GetValues<DayOfWeek>();
    static Settings S(bool hours = true, string start = "08:00", string end = "17:00", DayOfWeek[]? days = null, bool enabled = true) =>
        Settings.Defaults with { Enabled = enabled, UseWorkingHours = hours, WorkStart = TimeOnly.Parse(start), WorkEnd = TimeOnly.Parse(end), Days = days ?? All };
    // 2026-12-14 is a Monday
    static DateTime At(string t, int day = 14) => DateTime.Parse($"2026-12-{day} {t}");

    [Fact] public void Inside_hours_same_day_true() => Assert.True(Schedule.IsWithinWorkingHours(S(), At("10:00")));
    [Fact] public void Outside_hours_false() => Assert.False(Schedule.IsWithinWorkingHours(S(), At("18:00")));
    [Fact] public void Hours_crossing_midnight_22_to_06_true_at_23_and_03_false_at_12()
    {
        var s = S(start: "22:00", end: "06:00");
        Assert.True(Schedule.IsWithinWorkingHours(s, At("23:00")));
        Assert.True(Schedule.IsWithinWorkingHours(s, At("03:00")));
        Assert.False(Schedule.IsWithinWorkingHours(s, At("12:00")));
    }
    [Fact] public void Disabled_day_false() =>
        Assert.False(Schedule.IsWithinWorkingHours(S(days: new[] { DayOfWeek.Tuesday }), At("10:00")));
    [Fact] public void Hours_off_means_always_true() =>
        Assert.True(Schedule.IsWithinWorkingHours(S(hours: false, days: new[] { DayOfWeek.Tuesday }), At("03:00")));
    [Fact] public void Disabled_setting_never_nudges() =>
        Assert.False(Schedule.ShouldNudge(S(hours: false, enabled: false), At("10:00"), null));
    [Fact] public void Expired_timer_never_nudges() =>
        Assert.False(Schedule.ShouldNudge(S(hours: false), At("10:00"), At("10:00")));
    [Fact] public void Active_and_in_hours_nudges() =>
        Assert.True(Schedule.ShouldNudge(S(), At("10:00"), At("12:00")));
    [Theory][InlineData(0, 1)][InlineData(-5, 1)][InlineData(10, 10)]
    public void ClampInterval(int input, int expected) => Assert.Equal(expected, Schedule.ClampInterval(input));
}
