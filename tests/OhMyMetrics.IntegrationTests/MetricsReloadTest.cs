namespace OhMyMetrics.IntegrationTests;

public sealed class MetricsReloadTest(GameServer server) : IClassFixture<GameServer>
{
    private const string TargetInfo = "target_info";
    private const string Uptime = "vintagestory_server_uptime_seconds";
    private const string TickBudget = "vintagestory_server_tick_budget_seconds";
    private const string ChunkCount = "vintagestory_world_chunk_count";
    private const string EntityCount = "vintagestory_world_entity_count";
    private const string EntitySpawned = "vintagestory_world_entity_spawned_total";
    private const string EntityDespawned = "vintagestory_world_entity_despawned_total";
    private const string BlockEntityCount = "vintagestory_world_block_entity_count";
    private const string EntityCode = "vintagestory_entity_code";
    private const string BlockCode = "vintagestory_block_code";

    private const string SpawnRooster = "/entity spawnat chicken-rooster 1 0 120 0 0";
    private const string RemoveRoosters = "/entity remove e[type=chicken-rooster]";
    private const string SpawnHen = "/entity spawnat chicken-hen 1 0 120 0 0";
    private const string RemoveHens = "/entity remove e[type=chicken-hen]";
    private const string PlaceChest = "/setblock chest-east 2 120 2";
    private const string RemoveChest = "/setblock air 2 120 2";

    private static readonly object[] OnlyServerNamespace =
    [
        new { Namespace = "OhMyMetrics.Server" },
    ];

    private static readonly object[] OnlyChunkMetrics =
    [
        new { Namespace = "OhMyMetrics*", Include = new[] { "vintagestory.world.chunk.*" } },
    ];

    private static readonly object[] AllButUptime =
    [
        new { Namespace = "OhMyMetrics*", Exclude = new[] { "vintagestory.server.uptime" } },
    ];

    private static readonly object[] WithHttpClientMetrics =
    [
        new { Namespace = "OhMyMetrics*" },
        new { Namespace = "System.Net.Http" },
    ];

    [Fact]
    public async Task Namespace_is_applied_on_reload()
    {
        var lines = await server.ReloadLines(("Metrics", OnlyServerNamespace));
        var changed = await ReadMetricsWith(Uptime);
        await server.Reload();
        var restored = await server.ReadMetricsUntil(scrape =>
            scrape.Names.Contains(ChunkCount) && scrape.Names.Any(IsRuntimeMetric)
        );

        AssertOnlyHints(lines);
        Assert.Contains(Uptime, changed.Names);
        Assert.All(MetricNames(changed), name => Assert.StartsWith("vintagestory_server_", name));
        Assert.Contains(ChunkCount, restored.Names);
        Assert.Contains(restored.Names, IsRuntimeMetric);
    }

    [Fact]
    public async Task Include_is_applied_on_reload()
    {
        var lines = await server.ReloadLines(("Metrics", OnlyChunkMetrics));
        var changed = await ReadMetricsWith(ChunkCount);
        await server.Reload();
        var restored = await ReadMetricsWith(Uptime);

        AssertOnlyHints(lines);
        Assert.Contains(ChunkCount, changed.Names);
        Assert.All(MetricNames(changed), name =>
            Assert.StartsWith("vintagestory_world_chunk_", name)
        );
        Assert.Contains(Uptime, restored.Names);
    }

    [Fact]
    public async Task Exclude_is_applied_on_reload()
    {
        var lines = await server.ReloadLines(("Metrics", AllButUptime));
        var changed = await server.ReadMetricsUntil(scrape =>
            scrape.Names.Contains(TickBudget) && scrape.Names.Contains(ChunkCount)
        );
        await server.Reload();
        var restored = await ReadMetricsWith(Uptime);

        AssertOnlyHints(lines);
        Assert.Contains(TickBudget, changed.Names);
        Assert.Contains(ChunkCount, changed.Names);
        Assert.DoesNotContain(Uptime, changed.Names);
        Assert.Contains(Uptime, restored.Names);
    }

    [Fact]
    public async Task Metrics_of_another_library_are_exported()
    {
        await using var receiver = new OtlpReceiver();
        await receiver.Start();

        var lines = await server.ReloadLines(
            ("Metrics", WithHttpClientMetrics),
            ("OpenTelemetry.Enabled", true),
            ("OpenTelemetry.Protocol", OtlpReceiver.Http),
            ("OpenTelemetry.Endpoint", receiver.Url(OtlpReceiver.Http)),
            ("OpenTelemetry.ExportInterval", 1)
        );
        var scrape = await server.ReadMetricsUntil(scrape => scrape.Names.Any(IsHttpClientMetric));
        await server.Reload();

        AssertOnlyHints(lines);
        Assert.Contains(scrape.Names, IsHttpClientMetric);
    }

    [Fact]
    public async Task EntityCount_detail_is_applied_on_reload()
    {
        await server.Run(SpawnRooster);
        await server.Reload(("DetailedMonitoring.EntityCount", true));
        var changed = await ReadMetricsWith(EntityCount);
        await server.Reload();
        var restored = await ReadMetricsWith(EntityCount);
        await server.Run(RemoveRoosters);

        Assert.Contains("game:chicken-rooster", Codes(changed, EntityCount, EntityCode));
        Assert.Contains(EntityCount, restored.Names);
        Assert.Empty(Codes(restored, EntityCount, EntityCode));
    }

    [Fact]
    public async Task EntitySpawned_detail_is_applied_on_reload()
    {
        await server.Reload(("DetailedMonitoring.EntitySpawned", true));
        await server.Run(SpawnHen);
        var changed = await ReadMetricsWith(EntitySpawned);
        await server.Reload();
        await server.Run(SpawnHen);
        var restored = await ReadMetricsWith(EntitySpawned);
        await server.Run(RemoveHens);

        Assert.Contains("game:chicken-hen", Codes(changed, EntitySpawned, EntityCode));
        Assert.Contains(EntitySpawned, restored.Names);
        Assert.Empty(Codes(restored, EntitySpawned, EntityCode));
    }

    [Fact]
    public async Task EntityDespawned_detail_is_applied_on_reload()
    {
        await server.Run(SpawnHen);
        await server.Reload(("DetailedMonitoring.EntityDespawned", true));
        await server.Run(RemoveHens);
        var changed = await ReadMetricsWith(EntityDespawned);
        await server.Run(SpawnHen);
        await server.Reload();
        await server.Run(RemoveHens);
        var restored = await ReadMetricsWith(EntityDespawned);

        Assert.Contains("game:chicken-hen", Codes(changed, EntityDespawned, EntityCode));
        Assert.Contains(EntityDespawned, restored.Names);
        Assert.Empty(Codes(restored, EntityDespawned, EntityCode));
    }

    [Fact]
    public async Task BlockEntityCount_detail_is_applied_on_reload()
    {
        await server.Run(PlaceChest);
        await server.Reload(("DetailedMonitoring.BlockEntityCount", true));
        var changed = await ReadMetricsWith(BlockEntityCount);
        await server.Reload();
        var restored = await ReadMetricsWith(BlockEntityCount);
        await server.Run(RemoveChest);

        Assert.Contains("game:chest-east", Codes(changed, BlockEntityCount, BlockCode));
        Assert.Contains(BlockEntityCount, restored.Names);
        Assert.Empty(Codes(restored, BlockEntityCount, BlockCode));
    }

    private Task<Scrape> ReadMetricsWith(string metric) =>
        server.ReadMetricsUntil(scrape => scrape.Names.Contains(metric));

    private static void AssertOnlyHints(IReadOnlyList<string> lines)
    {
        Assert.Contains("Settings reloaded", lines[^1], StringComparison.Ordinal);
        Assert.All(lines.Where(GameServer.IsModWarning), line =>
            Assert.Contains("is not exported", line, StringComparison.Ordinal)
        );
    }

    private static IEnumerable<string> MetricNames(Scrape scrape) =>
        scrape.Names.Where(name => name != TargetInfo);

    private static bool IsRuntimeMetric(string name) =>
        name.StartsWith("dotnet_", StringComparison.Ordinal);

    private static bool IsHttpClientMetric(string name) =>
        name.StartsWith("http_client_", StringComparison.Ordinal);

    private static IEnumerable<string> Codes(Scrape scrape, string metric, string label) =>
        scrape
            .Samples.Where(sample => sample.Name == metric && sample.Labels.ContainsKey(label))
            .Select(sample => sample.Labels[label]);
}
