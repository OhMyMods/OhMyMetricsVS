using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class PlayerJoinSampler : EventSampler<long>
{
    private readonly IServerEventAPI _events;

    public PlayerJoinSampler(IServerEventAPI events)
        : base(PlayerMetrics.PlayerJoined)
    {
        _events = events;
        _events.PlayerNowPlaying += OnNowPlaying;
    }

    public override void Dispose()
    {
        _events.PlayerNowPlaying -= OnNowPlaying;
        base.Dispose();
    }

    private void OnNowPlaying(IServerPlayer player) => Record(1);
}
