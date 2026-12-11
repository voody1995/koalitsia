namespace AniChai.Core;

public record Settings(
    bool Enabled, int IntervalMinutes, bool UseWorkingHours,
    TimeOnly WorkStart, TimeOnly WorkEnd, DayOfWeek[] Days,
    int? TimerMinutes, int HeartX, int HeartY)
{
    public static Settings Defaults { get; } = new(
        Enabled: true, IntervalMinutes: 10, UseWorkingHours: false,
        WorkStart: new TimeOnly(8, 0), WorkEnd: new TimeOnly(17, 0),
        Days: Enum.GetValues<DayOfWeek>(), TimerMinutes: null, HeartX: -1, HeartY: -1);

    public virtual bool Equals(Settings? o) => o is not null && Enabled == o.Enabled &&
        IntervalMinutes == o.IntervalMinutes && UseWorkingHours == o.UseWorkingHours &&
        WorkStart == o.WorkStart && WorkEnd == o.WorkEnd && Days.SequenceEqual(o.Days) &&
        TimerMinutes == o.TimerMinutes && HeartX == o.HeartX && HeartY == o.HeartY;
    public override int GetHashCode() => HashCode.Combine(Enabled, IntervalMinutes, WorkStart, WorkEnd, TimerMinutes);
}
