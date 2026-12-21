using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class TickBudgetSampler(IServerAPI server)
    : StateSampler<TimeSpan>(ServerMetrics.TickBudget)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(5);

    public override TimeSpan Read() => TimeSpan.FromMilliseconds(server.Config.TickTime);
}
