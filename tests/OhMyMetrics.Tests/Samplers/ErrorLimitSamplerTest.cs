using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ErrorLimitSamplerTest
{
    [Fact]
    public void Feeds_the_error_limit_metric()
    {
        Assert.Same(ServerMetrics.ErrorLimit, new ErrorLimitSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_fifteen_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(15), new ErrorLimitSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_configured_error_count()
    {
        var server = TestServer.Create();
        server.Config.DieAboveErrorCount = 100_000;
        var sampler = new ErrorLimitSampler(server);

        Assert.Equal(100_000, sampler.Read());
    }
}
