namespace OhMyMetrics.IntegrationTests;

public sealed class ReloadTest(GameServer server) : IClassFixture<GameServer>
{
    private const string TargetInfo = "target_info";
    private const string Uptime = "vintagestory_server_uptime_seconds";
    private const string Started = "Started Prometheus[";

    [Fact]
    public async Task Service_is_applied_on_reload()
    {
        await server.Reload(("ServerInfo.Service", "integration-test"));
        var changed = await ReadTargetInfo();
        await server.Reload();
        var restored = await ReadTargetInfo();

        Assert.Equal("integration-test", changed.Labels["service_name"]);
        Assert.Equal("vintagestory", restored.Labels["service_name"]);
    }

    [Fact]
    public async Task Name_is_applied_on_reload()
    {
        await server.Reload(("ServerInfo.Name", "test-server"));
        var changed = await ReadTargetInfo();
        await server.Reload();
        var restored = await ReadTargetInfo();

        Assert.Equal("test-server", changed.Labels["service_instance_id"]);
        Assert.True(Guid.TryParse(restored.Labels["service_instance_id"], out _));
    }

    [Fact]
    public async Task Labels_is_applied_on_reload()
    {
        var labels = new Dictionary<string, string> { ["region"] = "test" };

        await server.Reload(("ServerInfo.Labels", labels));
        var changed = await ReadTargetInfo();
        await server.Reload();
        var restored = await ReadTargetInfo();

        Assert.Equal("test", changed.Labels["region"]);
        Assert.DoesNotContain("region", restored.Labels.Keys);
    }

    [Fact]
    public async Task LogLevel_is_applied_on_reload()
    {
        var changed = await server.ReloadLines(("LogLevel", "Info"));
        var restored = await server.ReloadLines();

        Assert.Contains(changed, line => line.Contains(Started, StringComparison.Ordinal));
        Assert.DoesNotContain(restored, line => line.Contains(Started, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Broken_settings_keep_the_running_exporter()
    {
        var broken = await server.ReloadLines(("LogLevel", "Nonsense"));
        var scrape = await server.ReadMetricsUntil(scrape => scrape.Names.Contains(Uptime));
        await server.Reload();

        Assert.Contains(broken, line =>
            GameServer.IsModWarning(line)
            && line.Contains("Could not load mod settings", StringComparison.Ordinal)
        );
        Assert.Contains("The settings could not be loaded", broken[^1], StringComparison.Ordinal);
        Assert.Contains(Uptime, scrape.Names);
    }

    private async Task<Sample> ReadTargetInfo() =>
        (await server.ReadMetricsUntil(scrape => scrape.Names.Contains(TargetInfo))).Get(
            TargetInfo
        );
}
