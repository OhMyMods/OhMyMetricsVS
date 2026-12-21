using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class PlayerLimitSampler(IServerAPI server)
    : StateSampler<long>(PlayerMetrics.PlayerLimit)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(15);

    public override long Read() => server.Config.MaxClients;
}
