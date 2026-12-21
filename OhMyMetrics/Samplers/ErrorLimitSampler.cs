using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.Server;

namespace OhMyMetrics.Samplers;

internal sealed class ErrorLimitSampler(IWorldAccessor world)
    : StateSampler<long>(ServerMetrics.ErrorLimit)
{
    private readonly ServerMain _server = (ServerMain)world;

    public override TimeSpan Interval => TimeSpan.FromSeconds(15);

    public override long Read() => _server.Config.DieAboveErrorCount;
}
