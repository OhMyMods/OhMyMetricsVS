namespace OhMyMetrics.IntegrationTests;

public sealed class ExportingServers : IAsyncLifetime
{
    private readonly Dictionary<string, GameServer> _servers = new()
    {
        [OtlpReceiver.Http] = new(),
        [OtlpReceiver.Grpc] = new(),
    };

    public OtlpReceiver Receiver { get; } = new();

    public GameServer Server(string protocol) => _servers[protocol];

    public async Task InitializeAsync()
    {
        await Receiver.Start();
        foreach (var (protocol, server) in _servers)
        {
            server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_ENABLED"] = "true";
            server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_PROTOCOL"] = protocol;
            server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_ENDPOINT"] = Receiver.Url(
                protocol
            );
            server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_EXPORTINTERVAL"] = "1";
        }

        await Task.WhenAll(_servers.Values.Select(server => server.InitializeAsync()));
    }

    public async Task DisposeAsync()
    {
        await Task.WhenAll(_servers.Values.Select(server => server.DisposeAsync()));
        await Receiver.DisposeAsync();
    }
}

public sealed class OpenTelemetryTest(ExportingServers fixture) : IClassFixture<ExportingServers>
{
    private static readonly string[] StartupMetrics =
    [
        "vintagestory.network.io",
        "vintagestory.player.count",
        "vintagestory.player.joined",
        "vintagestory.player.limit",
        "vintagestory.server.error.limit",
        "vintagestory.server.log.entries",
        "vintagestory.server.memory.limit",
        "vintagestory.server.tick.budget",
        "vintagestory.server.tick.duration",
        "vintagestory.server.uptime",
        "vintagestory.world.block.changes",
        "vintagestory.world.chunk.count",
        "vintagestory.world.chunk.generated",
        "vintagestory.world.chunk.generation.passes",
        "vintagestory.world.chunk.loaded",
        "vintagestory.world.chunk.queue.length",
        "vintagestory.world.chunk.unloaded",
        "vintagestory.world.save.size",
        "vintagestory.world.saves",
    ];

    [Theory]
    [InlineData(OtlpReceiver.Http, "/v1/metrics", "application/x-protobuf")]
    [InlineData(
        OtlpReceiver.Grpc,
        "/opentelemetry.proto.collector.metrics.v1.MetricsService/Export",
        "application/grpc"
    )]
    public async Task Export_arrives(string protocol, string path, string contentType)
    {
        var exports = await fixture.Receiver.ReceiveUntil(protocol, exports => exports.Count > 0);

        Assert.NotEmpty(exports);
        Assert.Equal(path, exports[0].Path);
        Assert.Equal(contentType, exports[0].ContentType);
    }

    [Theory]
    [InlineData(OtlpReceiver.Http)]
    [InlineData(OtlpReceiver.Grpc)]
    public async Task Server_and_world_metrics_are_exported(string protocol)
    {
        var exports = await fixture.Receiver.ReceiveUntil(protocol, exports =>
            exports.Count > 0 && !Missing(exports[^1]).Any()
        );

        Assert.NotEmpty(exports);
        Assert.Empty(Missing(exports[^1]));
    }

    [Theory]
    [InlineData(OtlpReceiver.Http)]
    [InlineData(OtlpReceiver.Grpc)]
    public async Task Exports_repeat_without_warnings(string protocol)
    {
        var exports = await fixture.Receiver.ReceiveUntil(protocol, exports => exports.Count >= 3);

        Assert.True(exports.Count >= 3);
        Assert.Empty(fixture.Server(protocol).ModWarnings);
    }

    private static IEnumerable<string> Missing(OtlpRequest export) =>
        StartupMetrics.Where(name => !export.Contains(name));
}
