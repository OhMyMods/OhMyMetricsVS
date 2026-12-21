namespace OhMyMetrics.IntegrationTests;

public sealed class StoppedServer : IAsyncLifetime, IAsyncDisposable
{
    private const string PlayerCount = "vintagestory_player_count";

    private readonly GameServer _server = new();
    private readonly OtlpReceiver _receiver = new();

    public int ExitCode { get; private set; }

    public IReadOnlyList<string> Logs { get; private set; } = [];

    public IReadOnlyList<OtlpRequest> ExportsAtShutdown { get; private set; } = [];

    public async Task InitializeAsync()
    {
        await _receiver.Start();
        _server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_ENABLED"] = "true";
        _server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_PROTOCOL"] = OtlpReceiver.Http;
        _server.EnvironmentVariables["OHMYMETRICS_OPENTELEMETRY_ENDPOINT"] = _receiver.Url(
            OtlpReceiver.Http
        );
        await _server.InitializeAsync();

        await _server.Reload();
        await using (await TestClient.Join(_server.GamePort, "ShortVisitor"))
            await ReadPlayerCount(1);
        await ReadPlayerCount(0);

        _receiver.Clear();
        ExitCode = await _server.Stop();
        Logs = _server.ReadLogs();
        ExportsAtShutdown = _receiver.Requests(OtlpReceiver.Http);
    }

    public async Task DisposeAsync()
    {
        await _server.DisposeAsync();
        await _receiver.DisposeAsync();
    }

    ValueTask IAsyncDisposable.DisposeAsync() => new(DisposeAsync());

    private async Task ReadPlayerCount(long expected)
    {
        var scrape = await _server.ReadMetricsUntil(scrape =>
            scrape.Get(PlayerCount).Count == expected
        );
        if (scrape.Get(PlayerCount).Count != expected)
            throw new TimeoutException($"The player count did not reach {expected}");
    }
}

public sealed class ShutdownTest(StoppedServer session) : IClassFixture<StoppedServer>
{
    private static readonly string[] ProblemLevels = ["[Warning]", "[Error]", "[Fatal]"];
    private static readonly string[] ModStackFrames = ["at OhMyMetrics.", "at OpenTelemetry."];

    [Fact]
    public void Server_exits_cleanly() => Assert.Equal(0, session.ExitCode);

    [Fact]
    public void Mod_logs_no_warning_or_error()
    {
        var modLines = session.Logs.Where(line =>
            line.Contains("[ohmymetrics]", StringComparison.Ordinal)
        );

        Assert.Contains(modLines, line =>
            line.Contains("Settings reloaded", StringComparison.Ordinal)
        );
        Assert.DoesNotContain(modLines, line =>
            ProblemLevels.Any(level => line.Contains(level, StringComparison.Ordinal))
        );
    }

    [Fact]
    public void Logs_hold_no_exception_from_the_mod() =>
        Assert.DoesNotContain(session.Logs, line =>
            ModStackFrames.Any(frame => line.Contains(frame, StringComparison.Ordinal))
        );

    [Fact]
    public void Metrics_are_exported_once_more_at_shutdown() =>
        Assert.Contains(session.ExportsAtShutdown, export =>
            export.Contains("vintagestory.player.joined")
        );
}
