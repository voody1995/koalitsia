namespace AniChai.Core;

public static class SettingsRules
{
    /// <summary>Working hours with no day selected would never nudge, so it can't be saved.</summary>
    public static bool IsSavable(Settings s) => !(s.UseWorkingHours && s.Days.Length == 0);
}
