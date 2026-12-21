using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;

namespace OhMyMetrics.Tests.Samplers;

public sealed class MemoryLimitSamplerTest
{
    [Fact]
    public void Feeds_the_memory_limit_metric()
    {
        Assert.Same(ServerMetrics.MemoryLimit, new MemoryLimitSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_fifteen_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(15), new MemoryLimitSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_configured_mebibytes_in_bytes()
    {
        var server = TestServer.Create();
        server.Config.DieAboveMemoryUsageMb = 2;
        var sampler = new MemoryLimitSampler(server);

        Assert.Equal(2_097_152, sampler.Read());
    }

    [Fact]
    public void Reports_limits_beyond_the_range_of_an_int()
    {
        var server = TestServer.Create();
        server.Config.DieAboveMemoryUsageMb = 50_000;
        var sampler = new MemoryLimitSampler(server);

        Assert.Equal(52_428_800_000, sampler.Read());
    }
}
