using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Tests.Namespaces;

public sealed class NetworkMetricsTest
{
    [Fact]
    public void Io_belongs_to_the_network_meter_and_is_described()
    {
        Assert.Equal("OhMyMetrics.Network", NetworkMetrics.Io.MeterName);
        Assert.False(string.IsNullOrWhiteSpace(NetworkMetrics.Io.Description));
    }

    [Fact]
    public void Io_is_a_counter_in_bytes()
    {
        CounterMetric<NetworkTraffic> metric = NetworkMetrics.Io;

        Assert.Equal("vintagestory.network.io", metric.Name);
        Assert.Equal("By", metric.Unit);
        Assert.Null(metric.Initial);
    }

    [Fact]
    public void Io_exports_direction_and_transport_and_has_no_detail()
    {
        Assert.Equal(["network.io.direction", "network.transport"], NetworkMetrics.Io.Attributes);
        Assert.Null(NetworkMetrics.Io.DetailAttribute);
        Assert.Null(NetworkMetrics.Io.Detailed);
    }

    [Fact]
    public void A_network_traffic_sample_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            NetworkMetrics.Io,
            new NetworkTraffic(TcpSent: 1, TcpReceived: 2, UdpSent: 3, UdpReceived: 4)
        );
}
