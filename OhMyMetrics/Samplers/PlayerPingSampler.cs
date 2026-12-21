using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class PlayerPingSampler(IWorldAccessor world)
    : StateSampler<IReadOnlyList<TimeSpan>>(PlayerMetrics.PlayerPing)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(5);

    public override IReadOnlyList<TimeSpan> Read() =>
        [
            .. world
                .AllOnlinePlayers.OfType<IServerPlayer>()
                .Select(player => player.Ping)
                .Where(ping => ping > 0)
                .Select(ping => TimeSpan.FromSeconds(ping)),
        ];
}
