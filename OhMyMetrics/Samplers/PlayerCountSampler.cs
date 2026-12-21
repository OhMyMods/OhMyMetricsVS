using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Samplers;

internal sealed class PlayerCountSampler(IWorldAccessor world)
    : StateSampler<long>(PlayerMetrics.PlayerCount)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(5);

    public override long Read() => world.AllOnlinePlayers.Length;
}
