using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.Server;

namespace OhMyMetrics.Samplers;

internal sealed class NetworkIoSampler(IWorldAccessor world)
    : StateSampler<NetworkTraffic>(NetworkMetrics.Io)
{
    private readonly ServerMain _server = (ServerMain)world;

    public override TimeSpan Interval => TimeSpan.FromSeconds(1);

    public override NetworkTraffic Read() =>
        new(
            TcpSent: _server.TotalSentBytes,
            TcpReceived: _server.TotalReceivedBytes,
            UdpSent: _server.TotalSentBytesUdp,
            UdpReceived: _server.TotalReceivedBytesUdp
        );
}
