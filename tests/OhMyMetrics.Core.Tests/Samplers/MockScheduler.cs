namespace OhMyMetrics.Core.Tests.Samplers;

internal sealed class MockScheduler
{
    public List<Registration> Registrations { get; } = [];

    public bool RunsRightAway { get; init; }

    public IDisposable Schedule(TimeSpan interval, Action action, TimeSpan delay = default)
    {
        var registration = new Registration(interval, action, delay);
        Registrations.Add(registration);
        if (RunsRightAway)
            action();

        return registration;
    }

    public sealed class Registration(TimeSpan interval, Action action, TimeSpan delay) : IDisposable
    {
        public TimeSpan Interval => interval;
        public TimeSpan Delay => delay;
        public Action Action => action;
        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }
}
