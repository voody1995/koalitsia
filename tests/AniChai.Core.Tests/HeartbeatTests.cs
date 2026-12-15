using AniChai.Core;
using Xunit;

public class HeartbeatTests
{
    const double C = Heartbeat.CycleSeconds;

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.37)]
    [InlineData(-0.4)]
    public void Pulse_is_periodic(double t) =>
        Assert.Equal(Heartbeat.Pulse(t), Heartbeat.Pulse(t + C), 9);

    [Fact] public void Pulse_stays_within_0_and_1()
    {
        for (double t = -5; t <= 5; t += 0.01)
        {
            double p = Heartbeat.Pulse(t);
            Assert.InRange(p, 0.0, 1.0);
        }
    }

    [Fact] public void Pulse_peaks_at_known_phases()
    {
        Assert.Equal(1.0, Heartbeat.Pulse(0.09 * C), 9);   // first, strong beat
        Assert.Equal(0.7, Heartbeat.Pulse(0.31 * C), 9);   // second, softer beat
    }

    [Theory]
    [InlineData(0.45)]
    [InlineData(0.7)]
    [InlineData(0.99)]
    public void Pulse_rests_late_in_cycle(double phase) =>
        Assert.Equal(0.0, Heartbeat.Pulse(phase * C));
}
