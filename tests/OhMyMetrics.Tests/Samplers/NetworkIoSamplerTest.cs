using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;

namespace OhMyMetrics.Tests.Samplers;

public sealed class NetworkIoSamplerTest
{
    [Fact]
    public void Feeds_the_network_io_metric()
    {
        Assert.Same(NetworkMetrics.Io, new NetworkIoSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_second()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), new NetworkIoSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_servers_byte_totals_by_transport_and_direction()
    {
        var server = TestServer.Create();
        server.TotalSentBytes = 1000;
        server.TotalReceivedBytes = 200;
        server.TotalSentBytesUdp = 30;
        server.TotalReceivedBytesUdp = 4;
        var sampler = new NetworkIoSampler(server);

        Assert.Equal(
            new NetworkTraffic(TcpSent: 1000, TcpReceived: 200, UdpSent: 30, UdpReceived: 4),
            sampler.Read()
        );
    }
}
