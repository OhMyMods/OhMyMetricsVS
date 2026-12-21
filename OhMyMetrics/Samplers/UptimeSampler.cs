using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class UptimeSampler(IServerAPI server)
    : StateSampler<TimeSpan>(ServerMetrics.Uptime)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(5);

    public override TimeSpan Read() => TimeSpan.FromSeconds(server.ServerUptimeSeconds);
}
