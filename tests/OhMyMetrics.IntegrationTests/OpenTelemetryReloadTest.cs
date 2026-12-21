namespace OhMyMetrics.IntegrationTests;

public sealed class OpenTelemetryReloadTest(GameServer server) : IClassFixture<GameServer>
{
    private const string Http = OtlpReceiver.Http;
    private const string Grpc = OtlpReceiver.Grpc;
    private const string Uptime = "vintagestory.server.uptime";
    private const string TickDuration = "vintagestory.server.tick.duration";
    private const string TestHeader = "x-integration-test";

    private static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SlowReply = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task Enabled_is_applied_on_reload()
    {
        await using var receiver = await StartReceiver();

        var enabled = await server.Reload(Exporting(receiver, Http));
        var export = await receiver.Receive(Http);
        var restored = await server.Reload();
        receiver.Clear();
        await Task.Delay(QuietPeriod);

        Assert.Contains("OpenTelemetry[HttpProtobuf", enabled, StringComparison.Ordinal);
        Assert.True(export.Contains(Uptime));
        Assert.DoesNotContain("OpenTelemetry[", restored, StringComparison.Ordinal);
        Assert.Empty(receiver.Requests(Http));
    }

    [Fact]
    public async Task Protocol_is_applied_on_reload()
    {
        await using var receiver = await StartReceiver();

        await server.Reload(Exporting(receiver, Http));
        var overHttp = await receiver.Receive(Http);
        await server.Reload(
            ("OpenTelemetry.Enabled", true),
            ("OpenTelemetry.Endpoint", receiver.Url(Grpc)),
            ("OpenTelemetry.ExportInterval", 1)
        );
        receiver.Clear();
        var overGrpc = await receiver.Receive(Grpc);
        var overHttpAfterwards = receiver.Requests(Http);
        await server.Reload();

        Assert.Equal("application/x-protobuf", overHttp.ContentType);
        Assert.Equal("application/grpc", overGrpc.ContentType);
        Assert.Empty(overHttpAfterwards);
    }

    [Fact]
    public async Task Endpoint_is_applied_on_reload()
    {
        await using var first = await StartReceiver();
        await using var second = await StartReceiver();

        await server.Reload(Exporting(first, Http));
        await first.Receive(Http);
        await server.Reload(Exporting(second, Http));
        first.Clear();
        var atSecond = await second.ReceiveUntil(Http, exports => exports.Count >= 2);
        var atFirstMeanwhile = first.Requests(Http);
        await server.Reload(Exporting(first, Http));
        second.Clear();
        var atFirst = await first.ReceiveUntil(Http, exports => exports.Count >= 2);
        var atSecondMeanwhile = second.Requests(Http);
        await server.Reload();

        Assert.True(atSecond.Count >= 2);
        Assert.Empty(atFirstMeanwhile);
        Assert.True(atFirst.Count >= 2);
        Assert.Empty(atSecondMeanwhile);
    }

    [Fact]
    public async Task Headers_is_applied_on_reload()
    {
        await using var receiver = await StartReceiver();
        var headers = new Dictionary<string, string> { [TestHeader] = "test-value" };

        await server.Reload(Exporting(receiver, Http, ("OpenTelemetry.Headers", headers)));
        var changed = await receiver.Receive(Http);
        await server.Reload(Exporting(receiver, Http));
        receiver.Clear();
        var restored = await receiver.Receive(Http);
        await server.Reload();

        Assert.Equal("test-value", changed.Headers[TestHeader]);
        Assert.DoesNotContain(TestHeader, restored.Headers.Keys);
    }

    [Fact]
    public async Task Timeout_is_applied_on_reload()
    {
        await using var receiver = await StartReceiver();
        receiver.ReplyDelay = SlowReply;

        var knownBefore = server.ModWarnings.Count();
        await server.Reload(Exporting(receiver, Http, ("OpenTelemetry.Timeout", 1)));
        var timedOut = await server.ModWarningsAfter(knownBefore);
        await server.ReloadLines(Exporting(receiver, Http));
        receiver.Clear();
        var knownAfter = server.ModWarnings.Count();
        var patient = await receiver.ReceiveUntil(Http, exports => exports.Count >= 2);
        var warningsWhenPatient = server.ModWarnings.Skip(knownAfter).ToList();
        receiver.ReplyDelay = TimeSpan.Zero;
        await server.ReloadLines();

        Assert.Contains(timedOut, line =>
            line.Contains("Exporter-OpenTelemetryProtocol", StringComparison.Ordinal)
        );
        Assert.True(patient.Count >= 2);
        Assert.Empty(warningsWhenPatient);
    }

    [Theory]
    [InlineData(Http)]
    [InlineData(Grpc)]
    public async Task Compression_is_applied_on_reload(string protocol)
    {
        await using var receiver = await StartReceiver();

        await server.Reload(Exporting(receiver, protocol, ("OpenTelemetry.Compression", "Gzip")));
        var changed = await receiver.Receive(protocol);
        await server.Reload(Exporting(receiver, protocol));
        receiver.Clear();
        var restored = await receiver.Receive(protocol);
        await server.Reload();

        Assert.True(changed.Compressed);
        Assert.True(changed.Contains(Uptime));
        Assert.False(restored.Compressed);
        Assert.True(restored.Contains(Uptime));
    }

    [Fact]
    public async Task Temporality_is_applied_on_reload()
    {
        await using var receiver = await StartReceiver();

        await server.Reload(Exporting(receiver, Http, ("OpenTelemetry.Temporality", "Delta")));
        var changed = await TickDurationTemporality(receiver);
        await server.Reload(Exporting(receiver, Http));
        receiver.Clear();
        var restored = await TickDurationTemporality(receiver);
        await server.Reload();

        Assert.Equal(OtlpRequest.Delta, changed);
        Assert.Equal(OtlpRequest.Cumulative, restored);
    }

    [Fact]
    public async Task ExportInterval_is_applied_on_reload()
    {
        await using var receiver = await StartReceiver();

        await server.Reload(Exporting(receiver, Http));
        var everySecond = await receiver.ReceiveUntil(Http, exports => exports.Count >= 3);
        await server.Reload(
            ("OpenTelemetry.Enabled", true),
            ("OpenTelemetry.Protocol", Http),
            ("OpenTelemetry.Endpoint", receiver.Url(Http))
        );
        receiver.Clear();
        await Task.Delay(QuietPeriod);
        var everyMinute = receiver.Requests(Http);
        await server.Reload();

        Assert.True(everySecond.Count >= 3);
        Assert.Empty(everyMinute);
    }

    private static async Task<OtlpReceiver> StartReceiver()
    {
        var receiver = new OtlpReceiver();
        await receiver.Start();
        return receiver;
    }

    private static (string Path, object Value)[] Exporting(
        OtlpReceiver receiver,
        string protocol,
        params (string Path, object Value)[] more
    ) =>
        [
            ("OpenTelemetry.Enabled", true),
            ("OpenTelemetry.Protocol", protocol),
            ("OpenTelemetry.Endpoint", receiver.Url(protocol)),
            ("OpenTelemetry.ExportInterval", 1),
            .. more,
        ];

    private static async Task<int?> TickDurationTemporality(OtlpReceiver receiver)
    {
        var exports = await receiver.ReceiveUntil(Http, exports => exports.Any(HasTickDuration));
        return exports.FirstOrDefault(HasTickDuration)?.Temporality(TickDuration);
    }

    private static bool HasTickDuration(OtlpRequest export) =>
        export.Temporality(TickDuration) is not null;
}
