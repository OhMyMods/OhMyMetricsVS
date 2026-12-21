using System.Runtime.CompilerServices;
using Vintagestory.Server;

namespace OhMyMetrics.Tests.Samplers;

internal static class TestServer
{
    public static ServerMain Create()
    {
        var server = (ServerMain)RuntimeHelpers.GetUninitializedObject(typeof(ServerMain));
        server.Config = (ServerConfig)RuntimeHelpers.GetUninitializedObject(typeof(ServerConfig));
        server.StatsCollector =
        [
            new StatsCollection(),
            new StatsCollection(),
            new StatsCollection(),
            new StatsCollection(),
        ];
        return server;
    }
}
