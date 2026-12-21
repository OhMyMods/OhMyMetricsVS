using System.Net;

namespace OhMyMetrics.IntegrationTests;

public sealed class PrometheusReloadTest(GameServer server) : IClassFixture<GameServer>
{
    private const string Utf8Accept = "text/plain; version=1.0.0; escaping=allow-utf-8";
    private const string Uptime = "vintagestory_server_uptime_seconds";
    private const string UptimeWithoutUnit = "vintagestory_server_uptime";
    private const string UptimeInUtf8 = "vintagestory.server.uptime_seconds";
    private const string Saves = "vintagestory_world_saves_total";
    private const string SavesWithoutUnit = "vintagestory_world_saves";

    private static readonly HttpClient Http = new();

    [Fact]
    public async Task Enabled_is_applied_on_reload()
    {
        var disabled = await server.ReloadLines(("Prometheus.Enabled", false));
        var statusWhenDisabled = await Status(server.MetricsUrl);
        await server.Reload();

        Assert.Contains("no exporter is running", disabled[^1], StringComparison.Ordinal);
        Assert.Null(statusWhenDisabled);
        Assert.Equal(HttpStatusCode.OK, await Status(server.MetricsUrl));
    }

    [Fact]
    public async Task Host_is_applied_on_reload()
    {
        var ipUrl = $"http://127.0.0.1:{server.PrometheusPort}/metrics";

        var changed = await server.Reload(("Prometheus.Host", "127.0.0.1"));
        var ipStatus = await Status(ipUrl);
        var nameStatus = await Status(server.MetricsUrl);
        var restored = await server.Reload();

        Assert.Contains("Prometheus[127.0.0.1:", changed, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, ipStatus);
        Assert.Equal(HttpStatusCode.NotFound, nameStatus);
        Assert.Contains("Prometheus[localhost:", restored, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, await Status(server.MetricsUrl));
    }

    [Fact]
    public async Task Port_is_applied_on_reload()
    {
        var otherPort = TestEnvironment.FreePort();
        var otherUrl = $"http://localhost:{otherPort}/metrics";

        await server.Reload(("Prometheus.Port", otherPort));
        var otherStatus = await Status(otherUrl);
        var usualStatus = await Status(server.MetricsUrl);
        await server.Reload();

        Assert.Equal(HttpStatusCode.OK, otherStatus);
        Assert.Null(usualStatus);
        Assert.Equal(HttpStatusCode.OK, await Status(server.MetricsUrl));
        Assert.Null(await Status(otherUrl));
    }

    [Fact]
    public async Task Path_is_applied_on_reload()
    {
        var otherUrl = $"http://localhost:{server.PrometheusPort}/custom/path";

        await server.Reload(("Prometheus.Path", "/custom/path"));
        var otherStatus = await Status(otherUrl);
        var usualStatus = await Status(server.MetricsUrl);
        await server.Reload();

        Assert.Equal(HttpStatusCode.OK, otherStatus);
        Assert.Equal(HttpStatusCode.NotFound, usualStatus);
        Assert.Equal(HttpStatusCode.OK, await Status(server.MetricsUrl));
        Assert.Equal(HttpStatusCode.NotFound, await Status(otherUrl));
    }

    [Fact]
    public async Task Utf8Names_is_applied_on_reload()
    {
        await server.Reload(("Prometheus.Utf8Names", true));
        var changed = await server.ReadMetricsUntil(
            scrape => scrape.Names.Contains(UptimeInUtf8),
            Utf8Accept
        );
        await server.Reload();
        var restored = await server.ReadMetricsUntil(
            scrape => scrape.Names.Contains(Uptime),
            Utf8Accept
        );

        Assert.Contains(UptimeInUtf8, changed.Names);
        Assert.DoesNotContain(Uptime, changed.Names);
        Assert.Contains(Uptime, restored.Names);
        Assert.DoesNotContain(UptimeInUtf8, restored.Names);
    }

    [Fact]
    public async Task UnitSuffixes_is_applied_on_reload()
    {
        await server.Reload(("Prometheus.UnitSuffixes", false));
        var changed = await server.ReadMetricsUntil(scrape =>
            scrape.Names.Contains(UptimeWithoutUnit)
        );
        await server.Reload();
        var restored = await server.ReadMetricsUntil(scrape => scrape.Names.Contains(Uptime));

        Assert.Contains(UptimeWithoutUnit, changed.Names);
        Assert.Contains(SavesWithoutUnit, changed.Names);
        Assert.DoesNotContain(Uptime, changed.Names);
        Assert.DoesNotContain(Saves, changed.Names);
        Assert.Contains(Uptime, restored.Names);
        Assert.Contains(Saves, restored.Names);
        Assert.DoesNotContain(UptimeWithoutUnit, restored.Names);
        Assert.DoesNotContain(SavesWithoutUnit, restored.Names);
    }

    [Fact]
    public async Task ResourceLabels_is_applied_on_reload()
    {
        await server.Reload(("Prometheus.ResourceLabels", true));
        var changed = await server.ReadMetricsUntil(scrape => scrape.Names.Contains(Uptime));
        await server.Reload();
        var restored = await server.ReadMetricsUntil(scrape => scrape.Names.Contains(Uptime));

        Assert.Equal("vintagestory", changed.Get(Uptime).Labels["service_name"]);
        Assert.DoesNotContain("service_name", restored.Get(Uptime).Labels.Keys);
    }

    private static async Task<HttpStatusCode?> Status(string url)
    {
        try
        {
            using var response = await Http.GetAsync(url);
            return response.StatusCode;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }
}
