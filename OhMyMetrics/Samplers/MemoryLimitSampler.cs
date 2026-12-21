using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.Server;

namespace OhMyMetrics.Samplers;

internal sealed class MemoryLimitSampler(IWorldAccessor world)
    : StateSampler<long>(ServerMetrics.MemoryLimit)
{
    private readonly ServerMain _server = (ServerMain)world;

    public override TimeSpan Interval => TimeSpan.FromSeconds(15);

    public override long Read() => _server.Config.DieAboveMemoryUsageMb * 1024L * 1024L;
}
