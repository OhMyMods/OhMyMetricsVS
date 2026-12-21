using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Namespaces;

public static class NetworkMetrics
{
    public const string MeterName = "OhMyMetrics.Network";

    public static readonly CounterMetric<NetworkTraffic> Io = new(
        MeterName,
        "vintagestory.network.io",
        "By",
        "Bytes the server has sent to and received from clients"
    )
    {
        Attributes = [AttributeKeys.NetworkIoDirection, AttributeKeys.NetworkTransport],
    };
}
