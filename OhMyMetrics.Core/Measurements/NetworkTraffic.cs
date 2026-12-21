using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct NetworkTraffic(
    long TcpSent,
    long TcpReceived,
    long UdpSent,
    long UdpReceived
) : IMeasurementGroup<long>
{
    private static readonly KeyValuePair<string, object?> Transmit = new(
        AttributeKeys.NetworkIoDirection,
        "transmit"
    );
    private static readonly KeyValuePair<string, object?> Receive = new(
        AttributeKeys.NetworkIoDirection,
        "receive"
    );
    private static readonly KeyValuePair<string, object?> Tcp = new(
        AttributeKeys.NetworkTransport,
        "tcp"
    );
    private static readonly KeyValuePair<string, object?> Udp = new(
        AttributeKeys.NetworkTransport,
        "udp"
    );

    public Measurement<long>[] ToMeasurements() =>
        [
            new(TcpSent, Transmit, Tcp),
            new(TcpReceived, Receive, Tcp),
            new(UdpSent, Transmit, Udp),
            new(UdpReceived, Receive, Udp),
        ];
}
