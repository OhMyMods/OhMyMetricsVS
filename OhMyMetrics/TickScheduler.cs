using Vintagestory.API.Common;

namespace OhMyMetrics;

internal sealed class TickScheduler(IEventAPI events, string modId)
{
    private readonly string _taskCode = $"{modId}-sampling";

    public IDisposable Schedule(TimeSpan interval, Action action, TimeSpan delay = default) =>
        new Registration(events, _taskCode, interval, action, delay);

    private sealed class Registration : IDisposable
    {
        private readonly IEventAPI _events;
        private readonly string _taskCode;
        private long? _listenerId;
        private bool _disposed;

        public Registration(
            IEventAPI events,
            string taskCode,
            TimeSpan interval,
            Action action,
            TimeSpan delay
        )
        {
            _events = events;
            _taskCode = taskCode;
            _events.EnqueueMainThreadTask(
                () =>
                {
                    if (_disposed)
                        return;

                    action();
                    _listenerId = _events.RegisterGameTickListener(
                        _ => action(),
                        (int)interval.TotalMilliseconds,
                        (int)delay.TotalMilliseconds
                    );
                },
                _taskCode
            );
        }

        public void Dispose() =>
            _events.EnqueueMainThreadTask(
                () =>
                {
                    _disposed = true;
                    if (_listenerId is { } listenerId)
                        _events.UnregisterGameTickListener(listenerId);
                    _listenerId = null;
                },
                _taskCode
            );
    }
}
