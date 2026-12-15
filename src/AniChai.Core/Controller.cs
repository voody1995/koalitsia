namespace AniChai.Core;

public class Controller
{
    readonly IMouseNudger _nudger;
    readonly Func<DateTime> _clock;
    DateTime _lastNudge;
    DateTime? _timerEndsAt;

    public Settings Current { get; private set; }
    public bool IsActive => Schedule.ShouldNudge(Current, _clock(), _timerEndsAt);
    public event Action? StateChanged;

    public HeartState State =>
        !Current.Enabled ? HeartState.Off :
        IsActive ? HeartState.Active : HeartState.WaitingForHours;

    /// <summary>Time until the next automatic nudge; null unless the heart is Active.</summary>
    public TimeSpan? NextNudgeIn
    {
        get
        {
            if (State != HeartState.Active) return null;
            var left = TimeSpan.FromMinutes(Schedule.ClampInterval(Current.IntervalMinutes)) - (_clock() - _lastNudge);
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }
    }

    public Controller(Settings s, IMouseNudger nudger, Func<DateTime> clock)
    {
        Current = s; _nudger = nudger; _clock = clock;
        Arm();
    }

    void Arm()
    {
        _lastNudge = _clock();
        _timerEndsAt = Current.Enabled && Current.TimerMinutes is int m ? _clock().AddMinutes(m) : null;
    }

    public void Apply(Settings s)
    {
        bool rearm = !Current.Enabled && s.Enabled || Current.TimerMinutes != s.TimerMinutes;
        Current = s;
        if (rearm) Arm();
        StateChanged?.Invoke();
    }

    /// <summary>Manual test: nudge right now, regardless of schedule.</summary>
    public void NudgeNow() => _nudger.Nudge();

    public void Tick()
    {
        var now = _clock();
        if (Current.Enabled && _timerEndsAt is DateTime end && now >= end)
        {
            Current = Current with { Enabled = false };
            _timerEndsAt = null;
            StateChanged?.Invoke();
            return;
        }
        if (!IsActive) return;
        if (now - _lastNudge >= TimeSpan.FromMinutes(Schedule.ClampInterval(Current.IntervalMinutes)))
        {
            _nudger.Nudge();
            _lastNudge = now;
        }
    }
}
