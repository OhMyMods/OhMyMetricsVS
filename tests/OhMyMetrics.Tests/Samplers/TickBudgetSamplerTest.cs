using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class TickBudgetSamplerTest
{
    [Fact]
    public void Feeds_the_tick_budget_metric()
    {
        Assert.Same(ServerMetrics.TickBudget, new TickBudgetSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_five_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), new TickBudgetSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_configured_tick_time_in_milliseconds_as_a_time_span()
    {
        var server = Substitute.For<IServerAPI>();
        server.Config.TickTime.Returns(33.5f);
        var sampler = new TickBudgetSampler(server);

        Assert.Equal(TimeSpan.FromMilliseconds(33.5), sampler.Read());
    }
}
