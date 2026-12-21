using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class SaveSampler : EventSampler<long>
{
    private readonly IServerEventAPI _events;

    public SaveSampler(IServerEventAPI events)
        : base(WorldMetrics.Saves)
    {
        _events = events;
        _events.GameWorldSave += OnSave;
    }

    public override void Dispose()
    {
        _events.GameWorldSave -= OnSave;
        base.Dispose();
    }

    private void OnSave() => Record(1);
}
