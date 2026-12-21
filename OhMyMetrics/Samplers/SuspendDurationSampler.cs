using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class SuspendDurationSampler : EventSampler<IReadOnlyList<TimeSpan>>
{
    private readonly IServerEventAPI _events;
    private readonly TimeProvider _clock;
    private long? _suspendedAt;

    public SuspendDurationSampler(IServerEventAPI events, TimeProvider clock)
        : base(ServerMetrics.SuspendDuration)
    {
        _events = events;
        _clock = clock;
        _events.ServerSuspend += OnSuspend;
        _events.ServerResume += OnResume;
    }

    public override void Dispose()
    {
        _events.ServerSuspend -= OnSuspend;
        _events.ServerResume -= OnResume;
        base.Dispose();
    }

    private EnumSuspendState OnSuspend()
    {
        _suspendedAt ??= _clock.GetTimestamp();
        return EnumSuspendState.Ready;
    }

    private void OnResume()
    {
        if (_suspendedAt is not { } suspendedAt)
            return;

        _suspendedAt = null;
        Record([_clock.GetElapsedTime(suspendedAt)]);
    }
}
