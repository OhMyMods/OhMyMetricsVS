using Vintagestory.API.Config;

namespace OhMyMetrics.IntegrationTests;

public sealed class ServerMetricsTest(GameServer server) : IClassFixture<GameServer>
{
    private const string Uptime = "vintagestory_server_uptime_seconds";

    private static readonly string[] StartupMetrics =
    [
        "target_info",
        "vintagestory_network_io_bytes_total",
        "vintagestory_player_count",
        "vintagestory_player_joined_total",
        "vintagestory_player_limit",
        "vintagestory_server_error_limit",
        "vintagestory_server_log_entries_total",
        "vintagestory_server_memory_limit_bytes",
        "vintagestory_server_tick_budget_seconds",
        "vintagestory_server_tick_duration_seconds_count",
        Uptime,
        "vintagestory_world_block_changes_total",
        "vintagestory_world_chunk_count",
        "vintagestory_world_chunk_generated_total",
        "vintagestory_world_chunk_generation_passes_total",
        "vintagestory_world_chunk_loaded_total",
        "vintagestory_world_chunk_queue_length",
        "vintagestory_world_chunk_unloaded_total",
        "vintagestory_world_save_size_bytes",
        "vintagestory_world_saves_total",
    ];

    [Fact]
    public async Task Server_and_world_metrics_are_exported()
    {
        var scrape = await server.ReadMetricsUntil(scrape => !Missing(scrape).Any());

        Assert.Empty(Missing(scrape));
    }

    [Fact]
    public async Task Mod_and_game_versions_are_reported()
    {
        var info = (await server.ReadMetrics()).Get("target_info");

        Assert.Equal(TestEnvironment.BundleVersion, info.Labels["service_version"]);
        Assert.Equal(GameVersion.OverallVersion, info.Labels["vintagestory_version"]);
    }

    [Fact]
    public async Task Uptime_keeps_advancing()
    {
        var first = (await server.ReadMetrics()).Get(Uptime).Value;

        var later = await server.ReadMetricsUntil(scrape => scrape.Get(Uptime).Value > first);

        Assert.True(later.Get(Uptime).Value > first);
    }

    private static IEnumerable<string> Missing(Scrape scrape) =>
        StartupMetrics.Where(name => !scrape.Names.Contains(name));
}
