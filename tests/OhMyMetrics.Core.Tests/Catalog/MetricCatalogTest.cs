using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Catalog;

public sealed class MetricCatalogTest : IDisposable
{
    private static readonly UpDownCounterMetric Joined = new(
        "CatalogTest",
        "players.joined",
        "{player}",
        "Players joined"
    )
    {
        Attributes = ["player.kind"],
    };

    private readonly List<Meter> _meters = [];

    public void Dispose()
    {
        foreach (var meter in _meters)
            meter.Dispose();
    }

    private static Settings SettingsWith(NamespaceSettings[] metrics) =>
        new()
        {
            ServerInfo = new() { Name = "survival-1" },
            Metrics = metrics,
        };

    private static MetricCatalog CatalogWith(
        NamespaceSettings[] namespaces,
        params MetricBase[] metrics
    ) => new(SettingsWith(namespaces), metrics);

    private static bool IsExported(NamespaceSettings[] metrics, string meter, string instrument) =>
        CatalogWith(metrics).IsExported(meter, instrument);

    private Counter<long> InstrumentOf(string meterName, string name)
    {
        var meter = new Meter(meterName);
        _meters.Add(meter);
        return meter.CreateCounter<long>(name);
    }

    [Theory]
    [InlineData("server.tick.duration")]
    [InlineData("players.online")]
    public void Listed_namespace_exports_everything_by_default(string instrument) =>
        Assert.True(IsExported([new() { Namespace = "CatalogTest" }], "CatalogTest", instrument));

    [Theory]
    [InlineData("SomeMod")]
    [InlineData("CatalogTest.Server")]
    [InlineData("catalogtest")]
    public void Meters_outside_the_listed_namespaces_are_not_exported(string meter) =>
        Assert.False(IsExported([new() { Namespace = "CatalogTest" }], meter, "players.online"));

    [Theory]
    [InlineData("CatalogTest")]
    [InlineData("CatalogTest.Server")]
    [InlineData("CatalogTest.Players")]
    public void Namespace_globs_match_meters(string meter) =>
        Assert.True(IsExported([new() { Namespace = "CatalogTest*" }], meter, "players.online"));

    [Theory]
    [InlineData("players.online", true)]
    [InlineData("players.ping", true)]
    [InlineData("server.tick.duration", false)]
    [InlineData("players", false)]
    public void Only_included_instruments_are_exported(string instrument, bool exported) =>
        Assert.Equal(
            exported,
            IsExported(
                [new() { Namespace = "CatalogTest", Include = ["players.*"] }],
                "CatalogTest",
                instrument
            )
        );

    [Theory]
    [InlineData("server.entities.loaded", false)]
    [InlineData("players.ping", false)]
    [InlineData("players.online", false)]
    [InlineData("server.entities.loadedchunks", true)]
    [InlineData("server.tick.duration", true)]
    public void Exclude_takes_precedence_over_include(string instrument, bool exported) =>
        Assert.Equal(
            exported,
            IsExported(
                [
                    new()
                    {
                        Namespace = "CatalogTest",
                        Include = ["*"],
                        Exclude = ["server.entities.loaded", "players.*"],
                    },
                ],
                "CatalogTest",
                instrument
            )
        );

    [Theory]
    [InlineData("OhMyMetrics.CatalogTest", "vintagestory.server.tick.duration", true)]
    [InlineData("System.Runtime", "dotnet.gc.collections", true)]
    [InlineData("System.Net.Http", "http.client.active_requests", false)]
    [InlineData("System.Net.NameResolution", "dns.lookup.duration", false)]
    [InlineData("SomeMod", "players.joined", false)]
    public void Default_settings_export_our_metrics_and_the_runtime_but_mute_the_network_namespaces(
        string meter,
        string instrument,
        bool exported
    ) => Assert.Equal(exported, IsExported(new Settings().Metrics, meter, instrument));

    [Fact]
    public void Exclude_wins_over_an_exact_include() =>
        Assert.False(
            IsExported(
                [
                    new()
                    {
                        Namespace = "CatalogTest",
                        Include = ["players.ping"],
                        Exclude = ["players.*"],
                    },
                ],
                "CatalogTest",
                "players.ping"
            )
        );

    [Theory]
    [InlineData("Players.*", true)]
    [InlineData("players.*", false)]
    public void Instrument_matching_is_case_sensitive(string exclude, bool exported) =>
        Assert.Equal(
            exported,
            IsExported(
                [new() { Namespace = "CatalogTest", Exclude = [exclude] }],
                "CatalogTest",
                "players.ping"
            )
        );

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Most_specific_namespace_applies(bool specificFirst)
    {
        NamespaceSettings broad = new() { Namespace = "CatalogTest*", Exclude = ["players.*"] };
        NamespaceSettings specific = new()
        {
            Namespace = "CatalogTest.Players",
            Include = ["players.ping"],
        };
        NamespaceSettings[] metrics = specificFirst ? [specific, broad] : [broad, specific];

        Assert.True(IsExported(metrics, "CatalogTest.Players", "players.ping"));
        Assert.False(IsExported(metrics, "CatalogTest.Players", "players.online"));
        Assert.False(IsExported(metrics, "CatalogTest.Server", "players.ping"));
        Assert.True(IsExported(metrics, "CatalogTest.Server", "server.tick.duration"));
    }

    [Fact]
    public void Broader_namespace_excludes_are_not_merged_into_more_specific_ones() =>
        Assert.True(
            IsExported(
                [
                    new() { Namespace = "CatalogTest*", Exclude = ["players.*"] },
                    new() { Namespace = "CatalogTest.Players" },
                ],
                "CatalogTest.Players",
                "players.ping"
            )
        );

    [Fact]
    public void The_namespaces_to_listen_to_are_the_configured_ones()
    {
        var catalog = CatalogWith([
            new() { Namespace = "CatalogTest*" },
            new() { Namespace = "System.Runtime" },
        ]);

        Assert.Equal(["CatalogTest*", "System.Runtime"], catalog.Namespaces);
    }

    [Fact]
    public void A_meter_that_matches_no_namespace_is_not_listed()
    {
        var catalog = CatalogWith([new() { Namespace = "CatalogTest" }]);

        Assert.False(catalog.IsNamespaceListed("SomeMod"));
        Assert.False(catalog.IsExported("SomeMod", "players.joined"));
    }

    [Theory]
    [InlineData("server.tick.duration")]
    [InlineData("players.ping")]
    public void A_metric_the_patterns_leave_out_is_listed_but_not_exported(string instrument)
    {
        var catalog = CatalogWith([
            new()
            {
                Namespace = "CatalogTest",
                Include = ["players.*"],
                Exclude = ["players.ping"],
            },
        ]);

        Assert.True(catalog.IsNamespaceListed("CatalogTest"));
        Assert.False(catalog.IsExported("CatalogTest", instrument));
    }

    [Fact]
    public void A_muted_namespace_is_listed_but_its_metrics_are_not_exported()
    {
        var catalog = new MetricCatalog(new Settings(), []);

        Assert.True(catalog.IsNamespaceListed("System.Net.Http"));
        Assert.False(catalog.IsExported("System.Net.Http", "http.client.active_requests"));
    }

    [Fact]
    public void Our_exported_metric_is_found_as_declared()
    {
        var catalog = CatalogWith([new() { Namespace = "CatalogTest" }], Joined);

        Assert.Same(Joined, catalog.Find(InstrumentOf("CatalogTest", "players.joined")));
    }

    [Fact]
    public void An_exported_metric_that_is_not_ours_is_found_as_an_external_metric()
    {
        var catalog = CatalogWith([new() { Namespace = "SomeMod" }], Joined);

        var metric = Assert.IsType<ExternalMetric>(
            catalog.Find(InstrumentOf("SomeMod", "quests.done"))
        );

        Assert.Equal("SomeMod", metric.MeterName);
        Assert.Equal("quests.done", metric.Name);
    }

    [Fact]
    public void A_metric_that_is_not_exported_is_not_found()
    {
        var catalog = CatalogWith(
            [new() { Namespace = "CatalogTest", Exclude = ["players.*"] }],
            Joined
        );

        Assert.Null(catalog.Find(InstrumentOf("CatalogTest", "players.joined")));
        Assert.Null(catalog.Find(InstrumentOf("SomeMod", "quests.done")));
    }

    [Fact]
    public void A_metric_is_only_found_under_its_own_meter()
    {
        var catalog = CatalogWith([new() { Namespace = "*" }], Joined);

        Assert.IsType<ExternalMetric>(catalog.Find(InstrumentOf("SomeMod", "players.joined")));
    }

    [Fact]
    public void A_metric_named_twice_is_accepted()
    {
        var catalog = CatalogWith([new() { Namespace = "CatalogTest" }], Joined, Joined);

        Assert.Same(Joined, catalog.Find(InstrumentOf("CatalogTest", "players.joined")));
    }
}
