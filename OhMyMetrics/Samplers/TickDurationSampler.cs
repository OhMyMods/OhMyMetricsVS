using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.Server;

namespace OhMyMetrics.Samplers;

internal sealed class TickDurationSampler(IWorldAccessor world)
    : StateSampler<IReadOnlyList<TimeSpan>>(ServerMetrics.TickDuration)
{
    private readonly ServerMain _server = (ServerMain)world;

    public override TimeSpan Interval => TimeSpan.Zero;

    public override IReadOnlyList<TimeSpan> Read()
    {
        var stats = _server.StatsCollector[_server.StatsCollectorIndex];
        if (stats.ticksTotal == 0)
            return [];

        var lastWritten =
            (stats.tickTimeIndex + stats.tickTimes.Length - 1) % stats.tickTimes.Length;
        return [TimeSpan.FromMilliseconds(stats.tickTimes[lastWritten])];
    }
}
