using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class SaveLastTimestampSampler : StateSampler<DateTimeOffset?>
{
    private readonly IServerEventAPI _events;
    private readonly TimeProvider _clock;
    private DateTimeOffset? _savedAt;

    public SaveLastTimestampSampler(IServerEventAPI events, TimeProvider clock)
        : base(WorldMetrics.SaveLastTimestamp)
    {
        _events = events;
        _clock = clock;
        _events.GameWorldSave += OnSave;
    }

    public override TimeSpan Interval => TimeSpan.FromSeconds(5);

    public override DateTimeOffset? Read() => _savedAt;

    public override void Dispose()
    {
        _events.GameWorldSave -= OnSave;
        base.Dispose();
    }

    private void OnSave() => _savedAt = _clock.GetUtcNow();
}
