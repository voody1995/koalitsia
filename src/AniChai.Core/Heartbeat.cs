namespace AniChai.Core;

/// <summary>Two-beat heartbeat curve (strong, softer, then rest) as intensity 0..1.</summary>
public static class Heartbeat
{
    public const double CycleSeconds = 1.1;

    public static double Pulse(double seconds)
    {
        double phase = seconds / CycleSeconds;
        phase -= Math.Floor(phase); // wrap into [0,1), also for negative times
        if (phase < 0.18) return Bump(phase / 0.18, 1.0);
        if (phase >= 0.22 && phase < 0.40) return Bump((phase - 0.22) / 0.18, 0.7);
        return 0;
    }

    static double Bump(double x, double amplitude)
    {
        double s = Math.Sin(Math.PI * x);
        return amplitude * s * s;
    }
}
