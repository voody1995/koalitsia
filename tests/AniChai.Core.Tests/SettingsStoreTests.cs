using AniChai.Core;
using Xunit;

public class SettingsStoreTests
{
    static string Tmp() => Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");

    [Fact] public void Missing_file_returns_defaults() => Assert.Equal(Settings.Defaults, new SettingsStore(Tmp()).Load());

    [Fact] public void Corrupt_json_returns_defaults()
    {
        var p = Tmp(); Directory.CreateDirectory(Path.GetDirectoryName(p)!); File.WriteAllText(p, "{not json");
        Assert.Equal(Settings.Defaults, new SettingsStore(p).Load());
    }

    [Fact] public void Roundtrip_preserves_values()
    {
        var p = Tmp(); var store = new SettingsStore(p);
        var s = Settings.Defaults with { IntervalMinutes = 7, UseWorkingHours = true, WorkStart = new TimeOnly(9, 30), Days = new[] { DayOfWeek.Sunday, DayOfWeek.Monday }, TimerMinutes = 90, HeartX = 12, HeartY = 34 };
        store.Save(s);
        var r = store.Load();
        Assert.Equal(s.IntervalMinutes, r.IntervalMinutes); Assert.Equal(s.WorkStart, r.WorkStart);
        Assert.Equal(s.Days, r.Days); Assert.Equal(90, r.TimerMinutes); Assert.Equal(12, r.HeartX);
    }
}
