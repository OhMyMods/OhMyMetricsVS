using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class NetworkTrafficTest
{
    [Fact]
    public void Each_total_is_measured_with_its_direction_and_transport()
    {
        var traffic = new NetworkTraffic(
            TcpSent: 1000,
            TcpReceived: 200,
            UdpSent: 30,
            UdpReceived: 4
        );

        var measurements = traffic
            .ToMeasurements()
            .Select(measurement =>
                (
                    measurement.Value,
                    Direction: Tag(measurement.Tags, "network.io.direction"),
                    Transport: Tag(measurement.Tags, "network.transport")
                )
            );

        Assert.Equal(
            [
                (1000, "transmit", "tcp"),
                (200, "receive", "tcp"),
                (30, "transmit", "udp"),
                (4, "receive", "udp"),
            ],
            measurements
        );
    }

    [Fact]
    public void Each_measurement_carries_only_direction_and_transport()
    {
        var traffic = new NetworkTraffic(
            TcpSent: 1000,
            TcpReceived: 200,
            UdpSent: 30,
            UdpReceived: 4
        );

        Assert.All(traffic.ToMeasurements(), measurement =>
            Assert.Equal(2, measurement.Tags.Length)
        );
    }

    private static string? Tag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string key)
    {
        foreach (var tag in tags)
        {
            if (tag.Key == key)
                return (string?)tag.Value;
        }

        return null;
    }
}
