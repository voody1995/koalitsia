namespace AniChai.Core;

public static class StatusFormatter
{
    public static string Describe(HeartState state, TimeSpan? nextIn) => state switch
    {
        HeartState.Off => "כבוי",
        HeartState.WaitingForHours => "ממתין לשעות העבודה",
        _ when nextIn is null => "פעיל",
        _ when nextIn.Value < TimeSpan.FromMinutes(1) => "פעיל · הזזה הבאה בעוד פחות מדקה",
        _ => $"פעיל · הזזה הבאה בעוד {(int)Math.Ceiling(nextIn.Value.TotalMinutes)} דק'",
    };
}
