namespace OhMyMetrics.Tests;

internal sealed class ManualClock : TimeProvider
{
    private long _timestamp = 1_000_000;
    private DateTimeOffset _utcNow = DateTimeOffset.UnixEpoch.AddSeconds(1_800_000_000);

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _timestamp;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan time)
    {
        _timestamp += time.Ticks;
        _utcNow += time;
    }
}
