namespace AniChai.Core;

public static class Schedule
{
    public static int ClampInterval(int minutes) => Math.Max(1, minutes);

    public static bool IsWithinWorkingHours(Settings s, DateTime now)
    {
        if (!s.UseWorkingHours) return true;
        var t = TimeOnly.FromDateTime(now);
        if (s.WorkStart <= s.WorkEnd)
            return s.Days.Contains(now.DayOfWeek) && t >= s.WorkStart && t < s.WorkEnd;
        // Crossing midnight: the after-midnight part belongs to the previous day's shift.
        if (t >= s.WorkStart) return s.Days.Contains(now.DayOfWeek);
        return t < s.WorkEnd && s.Days.Contains(now.AddDays(-1).DayOfWeek);
    }

    public static bool ShouldNudge(Settings s, DateTime now, DateTime? timerEndsAt) =>
        s.Enabled && (timerEndsAt is null || now < timerEndsAt) && IsWithinWorkingHours(s, now);
}
