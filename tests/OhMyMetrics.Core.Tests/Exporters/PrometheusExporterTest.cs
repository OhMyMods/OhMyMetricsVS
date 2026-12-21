using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Sockets;
using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Exporters;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Exporters;

public sealed class PrometheusExporterTest : IDisposable
{
    private const string MeterName = "OhMyMetrics.PrometheusTest";

    private readonly int _port = FreePort();
    private readonly Meter _meter = new(MeterName);
    private readonly HttpClient _http = new();

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static readonly UpDownCounterMetric<EntityCounts> EntityCount = new(
        MeterName,
        "vintagestory.world.entity.count",
        "{entity}",
        "Entities loaded"
    )
    {
        Attributes = ["vintagestory.domain", "vintagestory.entity.kind"],
        DetailAttribute = "vintagestory.entity.code",
        Detailed = detailed => detailed.EntityCount,
    };

    private static readonly MetricBase[] Metrics =
    [
        EntityCount,
        new CounterMetric<EntitySpawn>(
            MeterName,
            "vintagestory.world.entity.spawned",
            "{entity}",
            "Entities spawned"
        )
        {
            Attributes =
            [
                "vintagestory.domain",
                "vintagestory.entity.kind",
                "vintagestory.spawn.reason",
            ],
            DetailAttribute = "vintagestory.entity.code",
            Detailed = detailed => detailed.EntitySpawned,
        },
        new CounterMetric<EntityDespawn>(
            MeterName,
            "vintagestory.world.entity.despawned",
            "{entity}",
            "Entities despawned"
        )
        {
            Attributes =
            [
                "vintagestory.domain",
                "vintagestory.entity.kind",
                "vintagestory.despawn.reason",
            ],
            DetailAttribute = "vintagestory.entity.code",
            Detailed = detailed => detailed.EntityDespawned,
        },
    ];

    private PrometheusExporter CreateExporter(
        string[]? include = null,
        string[]? exclude = null,
        string host = PrometheusSettings.DefaultHost,
        string path = PrometheusSettings.DefaultPath,
        bool utf8Names = false,
        bool unitSuffixes = true,
        bool resourceLabels = false,
        string name = "survival-1",
        bool detailedEntityCount = false,
        bool detailedEntitySpawned = false,
        bool detailedEntityDespawned = false
    )
    {
        var settings = new Settings
        {
            ServerInfo = new()
            {
                Service = "vintagestory",
                Name = name,
                Labels = { ["environment"] = "production", ["app.kubernetes.io/name"] = "vs" },
            },
            Prometheus = new()
            {
                Host = host,
                Port = _port,
                Path = path,
                Utf8Names = utf8Names,
                UnitSuffixes = unitSuffixes,
                ResourceLabels = resourceLabels,
            },
            Metrics =
            [
                new NamespaceSettings
                {
                    Namespace = MeterName,
                    Include = include ?? ["*"],
                    Exclude = exclude ?? [],
                },
            ],
            DetailedMonitoring = new()
            {
                EntityCount = detailedEntityCount,
                EntitySpawned = detailedEntitySpawned,
                EntityDespawned = detailedEntityDespawned,
            },
        };

        return new PrometheusExporter(
            settings,
            TestPlatform.Info,
            new MetricCatalog(settings, Metrics)
        );
    }

    private static readonly string[] ResourceLabels =
    [
        "service_name=\"vintagestory\"",
        "service_instance_id=\"survival-1\"",
        "service_version=\"0.1.0\"",
        "vintagestory_version=\"1.22.0\"",
        "process_runtime_name=\".NET\"",
        "process_runtime_version=\"10.0.0\"",
        "os_type=\"linux\"",
        "os_description=\"Test OS 1.0\"",
        "environment=\"production\"",
        "app_kubernetes_io_name=\"vs\"",
        "telemetry_sdk_name=\"opentelemetry\"",
    ];

    private static string SampleLine(string body, string sampleStart) =>
        Assert.Single(body.Split('\n'), line =>
            line.StartsWith(sampleStart, StringComparison.Ordinal)
        );

    private Task<string> Scrape() => _http.GetStringAsync($"http://localhost:{_port}/metrics");

    private async Task<string> ScrapeAllowingUtf8()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"http://localhost:{_port}/metrics"
        );
        request.Headers.TryAddWithoutValidation(
            "Accept",
            "text/plain;version=1.0.0;escaping=allow-utf-8"
        );
        using var response = await _http.SendAsync(request);
        return await response.Content.ReadAsStringAsync();
    }

    private static void AssertHasSample(string body, string sampleStart) =>
        Assert.Contains(body.Split('\n'), line =>
            line.StartsWith(sampleStart, StringComparison.Ordinal)
        );

    [Theory]
    [InlineData(false, true, "players_joined_total{")]
    [InlineData(false, false, "players_joined{")]
    [InlineData(true, true, "{\"players.joined_total\",")]
    [InlineData(true, false, "{\"players.joined\",")]
    public async Task Name_settings_control_metric_names(
        bool utf8Names,
        bool unitSuffixes,
        string sampleStart
    )
    {
        using var exporter = CreateExporter(utf8Names: utf8Names, unitSuffixes: unitSuffixes);
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var body = await ScrapeAllowingUtf8();

        AssertHasSample(body, sampleStart);
    }

    [Theory]
    [InlineData(true, "players_joined_total{")]
    [InlineData(false, "players_joined{")]
    public async Task Utf8_names_are_escaped_for_scrapers_without_utf8_support(
        bool unitSuffixes,
        string sampleStart
    )
    {
        using var exporter = CreateExporter(utf8Names: true, unitSuffixes: unitSuffixes);
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var body = await Scrape();

        AssertHasSample(body, sampleStart);
    }

    [Fact]
    public async Task Target_info_describes_the_server()
    {
        using var exporter = CreateExporter();
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var targetInfo = SampleLine(await Scrape(), "target_info{");

        Assert.All(ResourceLabels, label => Assert.Contains(label, targetInfo));
    }

    [Fact]
    public async Task Server_without_a_name_is_identified_by_its_server_id()
    {
        using var exporter = CreateExporter(name: "");
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var targetInfo = SampleLine(await Scrape(), "target_info{");

        Assert.Contains("service_instance_id=\"generated-server-id\"", targetInfo);
    }

    [Fact]
    public async Task Series_carry_no_resource_labels_by_default()
    {
        using var exporter = CreateExporter();
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var sample = SampleLine(await Scrape(), "players_joined_total{");

        Assert.All(ResourceLabels, label => Assert.DoesNotContain(label, sample));
    }

    [Fact]
    public async Task Resource_labels_put_every_resource_attribute_on_each_series()
    {
        using var exporter = CreateExporter(resourceLabels: true);
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);
        _meter.CreateCounter<int>("server.restarts").Add(1);

        var body = await Scrape();

        Assert.All(ResourceLabels, label =>
            Assert.Contains(label, SampleLine(body, "players_joined_total{"))
        );
        Assert.All(ResourceLabels, label =>
            Assert.Contains(label, SampleLine(body, "server_restarts_total{"))
        );
    }

    private void SpawnEntities()
    {
        var spawned = _meter.CreateCounter<long>("vintagestory.world.entity.spawned");
        spawned.Add(
            2,
            new("vintagestory.domain", "game"),
            new("vintagestory.entity.kind", "creature"),
            new("vintagestory.spawn.reason", "created"),
            new("vintagestory.entity.code", "game:wolf-male")
        );
        spawned.Add(
            3,
            new("vintagestory.domain", "game"),
            new("vintagestory.entity.kind", "creature"),
            new("vintagestory.spawn.reason", "created"),
            new("vintagestory.entity.code", "game:hare-female")
        );
        spawned.Add(
            4,
            new("vintagestory.domain", "game"),
            new("vintagestory.entity.kind", "creature"),
            new("vintagestory.spawn.reason", "loaded"),
            new("vintagestory.entity.code", "game:wolf-male")
        );
    }

    private static string[] SpawnedSamples(string body) =>
        [
            .. body.Split('\n')
                .Where(line =>
                    line.StartsWith(
                        "vintagestory_world_entity_spawned_total{",
                        StringComparison.Ordinal
                    )
                )
                .Order(),
        ];

    [Fact]
    public async Task Spawned_entities_are_summed_over_their_codes_by_default()
    {
        using var exporter = CreateExporter();
        exporter.Start();
        SpawnEntities();

        var samples = SpawnedSamples(await Scrape());

        Assert.Equal(2, samples.Length);
        Assert.Contains("vintagestory_spawn_reason=\"created\"", samples[0]);
        Assert.Matches(@"\} 5(\s|$)", samples[0]);
        Assert.Contains("vintagestory_spawn_reason=\"loaded\"", samples[1]);
        Assert.Matches(@"\} 4(\s|$)", samples[1]);
        Assert.All(samples, sample =>
        {
            Assert.Contains("vintagestory_domain=\"game\"", sample);
            Assert.Contains("vintagestory_entity_kind=\"creature\"", sample);
            Assert.DoesNotContain("vintagestory_entity_code", sample);
        });
    }

    [Fact]
    public async Task Detailed_monitoring_exports_spawned_entities_by_code()
    {
        using var exporter = CreateExporter(detailedEntitySpawned: true);
        exporter.Start();
        SpawnEntities();

        var samples = SpawnedSamples(await Scrape());

        Assert.Equal(3, samples.Length);
        Assert.Single(samples, sample =>
            sample.Contains("vintagestory_entity_code=\"game:hare-female\"")
            && sample.Contains("vintagestory_spawn_reason=\"created\"")
        );
        Assert.Single(samples, sample =>
            sample.Contains("vintagestory_entity_code=\"game:wolf-male\"")
            && sample.Contains("vintagestory_spawn_reason=\"created\"")
        );
        Assert.Single(samples, sample =>
            sample.Contains("vintagestory_entity_code=\"game:wolf-male\"")
            && sample.Contains("vintagestory_spawn_reason=\"loaded\"")
        );
    }

    private void DespawnEntities()
    {
        var despawned = _meter.CreateCounter<long>("vintagestory.world.entity.despawned");
        despawned.Add(
            2,
            new("vintagestory.domain", "game"),
            new("vintagestory.entity.kind", "creature"),
            new("vintagestory.despawn.reason", "death"),
            new("vintagestory.entity.code", "game:wolf-male")
        );
        despawned.Add(
            3,
            new("vintagestory.domain", "game"),
            new("vintagestory.entity.kind", "creature"),
            new("vintagestory.despawn.reason", "death"),
            new("vintagestory.entity.code", "game:hare-female")
        );
        despawned.Add(
            4,
            new("vintagestory.domain", "game"),
            new("vintagestory.entity.kind", "creature"),
            new("vintagestory.despawn.reason", "unload"),
            new("vintagestory.entity.code", "game:wolf-male")
        );
    }

    private static string[] DespawnedSamples(string body) =>
        [
            .. body.Split('\n')
                .Where(line =>
                    line.StartsWith(
                        "vintagestory_world_entity_despawned_total{",
                        StringComparison.Ordinal
                    )
                )
                .Order(),
        ];

    [Fact]
    public async Task Despawned_entities_are_summed_over_their_codes_by_default()
    {
        using var exporter = CreateExporter(detailedEntitySpawned: true);
        exporter.Start();
        DespawnEntities();

        var samples = DespawnedSamples(await Scrape());

        Assert.Equal(2, samples.Length);
        Assert.Contains("vintagestory_despawn_reason=\"death\"", samples[0]);
        Assert.Matches(@"\} 5(\s|$)", samples[0]);
        Assert.Contains("vintagestory_despawn_reason=\"unload\"", samples[1]);
        Assert.Matches(@"\} 4(\s|$)", samples[1]);
        Assert.All(samples, sample =>
        {
            Assert.Contains("vintagestory_domain=\"game\"", sample);
            Assert.Contains("vintagestory_entity_kind=\"creature\"", sample);
            Assert.DoesNotContain("vintagestory_entity_code", sample);
        });
    }

    [Fact]
    public async Task Detailed_monitoring_exports_despawned_entities_by_code()
    {
        using var exporter = CreateExporter(detailedEntityDespawned: true);
        exporter.Start();
        DespawnEntities();

        var samples = DespawnedSamples(await Scrape());

        Assert.Equal(3, samples.Length);
        Assert.Single(samples, sample =>
            sample.Contains("vintagestory_entity_code=\"game:hare-female\"")
            && sample.Contains("vintagestory_despawn_reason=\"death\"")
        );
        Assert.Single(samples, sample =>
            sample.Contains("vintagestory_entity_code=\"game:wolf-male\"")
            && sample.Contains("vintagestory_despawn_reason=\"death\"")
        );
        Assert.Single(samples, sample =>
            sample.Contains("vintagestory_entity_code=\"game:wolf-male\"")
            && sample.Contains("vintagestory_despawn_reason=\"unload\"")
        );
    }

    private void CountEntities()
    {
        var wolf = new EntityCountKey("game", "creature", "game:wolf-male");
        var hare = new EntityCountKey("game", "creature", "game:hare-female");
        var stone = new EntityCountKey("game", "item", "game:stone-granite");
        var write = EntityCount.CreateStateWriter(_meter);
        write(
            new EntityCounts(
                new Dictionary<EntityCountKey, long>
                {
                    [wolf] = 3,
                    [hare] = 2,
                    [stone] = 4,
                }
            )
        );
        write(new EntityCounts(new Dictionary<EntityCountKey, long> { [wolf] = 2, [stone] = 5 }));
    }

    private static string[] CountedSamples(string body) =>
        [
            .. body.Split('\n')
                .Where(line =>
                    line.StartsWith("vintagestory_world_entity_count{", StringComparison.Ordinal)
                )
                .Order(),
        ];

    [Fact]
    public async Task Counted_entities_are_summed_over_their_codes_by_default()
    {
        using var exporter = CreateExporter();
        exporter.Start();
        CountEntities();

        var samples = CountedSamples(await Scrape());

        Assert.Equal(2, samples.Length);
        Assert.Contains("vintagestory_entity_kind=\"creature\"", samples[0]);
        Assert.Matches(@"\} 2(\s|$)", samples[0]);
        Assert.Contains("vintagestory_entity_kind=\"item\"", samples[1]);
        Assert.Matches(@"\} 5(\s|$)", samples[1]);
        Assert.All(samples, sample =>
        {
            Assert.Contains("vintagestory_domain=\"game\"", sample);
            Assert.DoesNotContain("vintagestory_entity_code", sample);
        });
    }

    [Fact]
    public async Task Detailed_monitoring_exports_counted_entities_by_code()
    {
        using var exporter = CreateExporter(detailedEntityCount: true);
        exporter.Start();
        CountEntities();

        var samples = CountedSamples(await Scrape());

        Assert.Equal(3, samples.Length);
        Assert.Matches(
            @"\} 0(\s|$)",
            Assert.Single(samples, sample =>
                sample.Contains("vintagestory_entity_code=\"game:hare-female\"")
            )
        );
        Assert.Matches(
            @"\} 2(\s|$)",
            Assert.Single(samples, sample =>
                sample.Contains("vintagestory_entity_code=\"game:wolf-male\"")
            )
        );
        Assert.Matches(
            @"\} 5(\s|$)",
            Assert.Single(samples, sample =>
                sample.Contains("vintagestory_entity_code=\"game:stone-granite\"")
            )
        );
    }

    [Fact]
    public async Task Included_metrics_are_scraped()
    {
        using var exporter = CreateExporter();
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var body = await Scrape();

        Assert.Contains("players_joined_total", body);
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("127.0.0.1")]
    public async Task Configured_host_is_listened_on(string host)
    {
        using var exporter = CreateExporter(host: host);
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var body = await _http.GetStringAsync($"http://127.0.0.1:{_port}/metrics");

        Assert.Contains("players_joined_total", body);
    }

    [Fact]
    public async Task Configured_path_is_served()
    {
        using var exporter = CreateExporter(path: "/vintagestory/metrics");
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var body = await _http.GetStringAsync($"http://localhost:{_port}/vintagestory/metrics");

        Assert.Contains("players_joined_total", body);
    }

    [Fact]
    public async Task Default_path_is_not_served_when_another_is_configured()
    {
        using var exporter = CreateExporter(path: "/vintagestory/metrics");
        exporter.Start();

        using var response = await _http.GetAsync($"http://localhost:{_port}/metrics");

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Excluded_metrics_are_not_scraped()
    {
        using var exporter = CreateExporter(exclude: ["players.*"]);
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);
        _meter.CreateCounter<int>("server.restarts").Add(1);

        var body = await Scrape();

        Assert.DoesNotContain("players_joined", body);
        Assert.Contains("server_restarts_total", body);
    }

    [Fact]
    public async Task Meters_that_are_not_included_are_not_scraped()
    {
        using var other = new Meter("SomeMod");
        using var exporter = CreateExporter();
        exporter.Start();
        other.CreateCounter<int>("somemod.events").Add(1);

        var body = await Scrape();

        Assert.DoesNotContain("somemod_events", body);
    }

    [Fact]
    public async Task Port_is_released_after_dispose()
    {
        var exporter = CreateExporter();
        exporter.Start();
        exporter.Dispose();

        await Assert.ThrowsAnyAsync<HttpRequestException>(Scrape);

        using var again = CreateExporter();
        again.Start();
        await Scrape();
    }

    [Fact]
    public void Port_in_use_is_reported()
    {
        using var first = CreateExporter();
        first.Start();
        using var second = CreateExporter();

        var error = Assert.Throws<ExporterStartException>(second.Start);

        Assert.StartsWith(
            $"Could not start Prometheus[{PrometheusSettings.DefaultHost}:{_port}] exporter:",
            error.Message
        );
    }

    [Fact]
    public async Task Starting_twice_keeps_the_running_exporter()
    {
        using var exporter = CreateExporter();
        exporter.Start();
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var body = await Scrape();

        Assert.Contains("players_joined_total", body);
    }

    [Fact]
    public void Dispose_is_safe_before_start_and_twice()
    {
        var exporter = CreateExporter();
        exporter.Dispose();
        exporter.Start();
        exporter.Dispose();
        exporter.Dispose();
    }

    public void Dispose()
    {
        _http.Dispose();
        _meter.Dispose();
    }
}
