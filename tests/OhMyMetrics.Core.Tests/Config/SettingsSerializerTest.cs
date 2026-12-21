using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Tests.Config;

public class SettingsSerializerTest
{
    private static readonly Settings Defaults = new();

    // --- Helpers ---

    private static SettingsSerializer Serializer(params (string Name, string Value)[] variables) =>
        new(name =>
            variables
                .Where(variable => variable.Name == name)
                .Select(variable => variable.Value)
                .FirstOrDefault()
        );

    private static Settings AssertLoads(string? json, SettingsSerializer? serializer = null)
    {
        var loaded = (serializer ?? Serializer()).TryLoad(json, out var settings, out var errors);

        Assert.True(loaded, string.Join("\n", errors));
        return settings!;
    }

    private static IReadOnlyList<string> AssertLoadFails(
        string? json,
        SettingsSerializer? serializer = null
    )
    {
        var loaded = (serializer ?? Serializer()).TryLoad(json, out _, out var errors);

        Assert.False(loaded);
        return errors;
    }

    private static void AssertSingleError(IReadOnlyList<string> errors, string expectedStart) =>
        Assert.StartsWith(expectedStart, Assert.Single(errors));

    private static void AssertDefaultOpenTelemetry(OpenTelemetrySettings openTelemetry)
    {
        Assert.Empty(openTelemetry.Headers);
        Assert.Equal(
            Defaults.OpenTelemetry,
            openTelemetry with
            {
                Headers = Defaults.OpenTelemetry.Headers,
            }
        );
    }

    // --- Loading from JSON ---

    [Theory]
    [InlineData("""{ "Prometheus": null }""", "Prometheus")]
    [InlineData("""{ "OpenTelemetry": null }""", "OpenTelemetry")]
    [InlineData("""{ "Prometheus": { "Host": null } }""", "Prometheus.Host")]
    [InlineData("""{ "Prometheus": { "Path": null } }""", "Prometheus.Path")]
    [InlineData("""{ "Metrics": null }""", "Metrics")]
    [InlineData("""{ "Metrics": [null] }""", "Metrics[0]")]
    [InlineData("""{ "Metrics": [{ "Namespace": null }] }""", "Metrics[0].Namespace")]
    [InlineData(
        """{ "Metrics": [{ "Namespace": "CoolMod", "Include": null }] }""",
        "Metrics[0].Include"
    )]
    [InlineData(
        """{ "Metrics": [{ "Namespace": "CoolMod", "Exclude": null }] }""",
        "Metrics[0].Exclude"
    )]
    [InlineData(
        """{ "Metrics": [{ "Namespace": "CoolMod", "Include": ["players.*", null] }] }""",
        "Metrics[0].Include[1]"
    )]
    [InlineData(
        """{ "Metrics": [{ "Namespace": "CoolMod", "Exclude": ["players.*", null] }] }""",
        "Metrics[0].Exclude[1]"
    )]
    [InlineData(
        """{ "OpenTelemetry": { "Enabled": true, "Headers": null } }""",
        "OpenTelemetry.Headers"
    )]
    [InlineData(
        """{ "OpenTelemetry": { "Enabled": true, "Headers": { "Authorization": null } } }""",
        "OpenTelemetry.Headers['Authorization'].Value"
    )]
    [InlineData("""{ "ServerInfo": null }""", "ServerInfo")]
    [InlineData("""{ "ServerInfo": { "Service": null } }""", "ServerInfo.Service")]
    [InlineData("""{ "ServerInfo": { "Name": null } }""", "ServerInfo.Name")]
    [InlineData("""{ "ServerInfo": { "Labels": null } }""", "ServerInfo.Labels")]
    [InlineData(
        """{ "ServerInfo": { "Labels": { "region": null } } }""",
        "ServerInfo.Labels['region'].Value"
    )]
    [InlineData("""{ "DetailedMonitoring": null }""", "DetailedMonitoring")]
    public void Null_in_json_is_reported_not_thrown(string json, string path) =>
        AssertSingleError(AssertLoadFails(json), $"[{path}]:");

    [Fact]
    public void Empty_json_gives_the_defaults()
    {
        var settings = AssertLoads("{}");

        Assert.Equal(Defaults.Prometheus, settings.Prometheus);
        AssertDefaultOpenTelemetry(settings.OpenTelemetry);
        Assert.Equal(ServerInfoSettings.DefaultService, settings.ServerInfo.Service);
        Assert.Empty(settings.ServerInfo.Labels);
        Assert.Equal(
            [
                Settings.DefaultNamespace,
                Settings.RuntimeNamespace,
                .. Settings.DefaultMutedNamespaces,
            ],
            settings.Metrics.Select(ns => ns.Namespace)
        );
        Assert.All(settings.Metrics.Take(2), ns =>
        {
            Assert.Equal(["*"], ns.Include);
            Assert.Empty(ns.Exclude);
        });
        Assert.All(settings.Metrics.Skip(2), ns =>
        {
            Assert.Empty(ns.Include);
            Assert.Equal(["*"], ns.Exclude);
        });
        Assert.Equal(LogLevel.Warning, settings.LogLevel);
    }

    [Fact]
    public void Missing_file_gives_the_defaults() =>
        Assert.Equal(Defaults.Prometheus, AssertLoads(null).Prometheus);

    [Fact]
    public void Partial_json_keeps_the_other_defaults()
    {
        var settings = AssertLoads("""{ "Prometheus": { "Port": 9000 } }""");

        Assert.Equal(9000, settings.Prometheus.Port);
        Assert.True(settings.Prometheus.Enabled);
        AssertDefaultOpenTelemetry(settings.OpenTelemetry);
    }

    [Fact]
    public void Metrics_from_json_replace_the_default()
    {
        var metrics = AssertLoads(
            """
            { "Metrics": [{ "Namespace": "OhMyMetrics", "Include": ["*"], "Exclude": ["server.entities.loaded", "players.*"] }] }
            """
        ).Metrics;

        var ns = Assert.Single(metrics);
        Assert.Equal("OhMyMetrics", ns.Namespace);
        Assert.Equal(["*"], ns.Include);
        Assert.Equal(["server.entities.loaded", "players.*"], ns.Exclude);
    }

    [Fact]
    public void Partial_namespace_json_keeps_the_other_defaults()
    {
        var ns = Assert.Single(
            AssertLoads("""{ "Metrics": [{ "Namespace": "CoolMod" }] }""").Metrics
        );

        Assert.Equal(["*"], ns.Include);
        Assert.Empty(ns.Exclude);
    }

    [Fact]
    public void Missing_namespace_in_json_is_reported() =>
        AssertSingleError(
            AssertLoadFails("""{ "Metrics": [{ "Include": ["*"] }] }"""),
            "[Metrics[0].Namespace]:"
        );

    [Fact]
    public void Labels_are_loaded()
    {
        var labels = AssertLoads(
            """{ "ServerInfo": { "Labels": { "environment": "production", "app.kubernetes.io/name": "vs" } } }"""
        ).ServerInfo.Labels;

        Assert.Equal(
            new Dictionary<string, string>
            {
                ["environment"] = "production",
                ["app.kubernetes.io/name"] = "vs",
            },
            labels
        );
    }

    [Fact]
    public void Non_string_label_values_are_converted_to_strings()
    {
        var labels = AssertLoads(
            """{ "ServerInfo": { "Labels": { "shard": 5, "beta": true } } }"""
        ).ServerInfo.Labels;

        Assert.Equal("5", labels["shard"]);
        Assert.Equal("True", labels["beta"]);
    }

    [Fact]
    public void Invalid_label_key_in_json_is_reported() =>
        AssertSingleError(
            AssertLoadFails("""{ "ServerInfo": { "Labels": { "job": "x" } } }"""),
            "[ServerInfo.Labels['job'].Key]:"
        );

    [Fact]
    public void Resource_labels_are_loaded() =>
        Assert.True(
            AssertLoads(
                """{ "Prometheus": { "ResourceLabels": true } }"""
            ).Prometheus.ResourceLabels
        );

    [Fact]
    public void Open_telemetry_settings_are_loaded()
    {
        var openTelemetry = AssertLoads(
            """
            {
              "OpenTelemetry": {
                "Enabled": true,
                "Protocol": "HttpProtobuf",
                "Endpoint": "https://otel.example.com/v1/metrics",
                "Headers": { "Authorization": "Bearer token", "x-api-key": "key" },
                "Timeout": 30,
                "Compression": "Gzip",
                "Temporality": "Delta",
                "ExportInterval": 60
              }
            }
            """
        ).OpenTelemetry;

        Assert.True(openTelemetry.Enabled);
        Assert.Equal(OpenTelemetrySettings.ExportProtocol.HttpProtobuf, openTelemetry.Protocol);
        Assert.Equal("https://otel.example.com/v1/metrics", openTelemetry.Endpoint);
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer token",
                ["x-api-key"] = "key",
            },
            openTelemetry.Headers
        );
        Assert.Equal(30, openTelemetry.Timeout);
        Assert.Equal(OpenTelemetrySettings.CompressionMethod.Gzip, openTelemetry.Compression);
        Assert.Equal(OpenTelemetrySettings.TemporalityPreference.Delta, openTelemetry.Temporality);
        Assert.Equal(60, openTelemetry.ExportInterval);
    }

    [Theory]
    [InlineData("""{ "OpenTelemetry": { "Enabled": true } }""")]
    [InlineData("""{ "OpenTelemetry": { "Enabled": true, "Endpoint": null } }""")]
    public void Missing_or_null_endpoint_is_not_configured(string json) =>
        Assert.Null(AssertLoads(json).OpenTelemetry.Endpoint);

    [Fact]
    public void Empty_endpoint_in_json_is_reported() =>
        AssertSingleError(
            AssertLoadFails("""{ "OpenTelemetry": { "Enabled": true, "Endpoint": "" } }"""),
            "[OpenTelemetry.Endpoint]:"
        );

    [Theory]
    [InlineData("""{ "OpenTelemetry": { "Enabled": true, "Protocol": "Bonkers" } }""")]
    [InlineData("""{ "OpenTelemetry": { "Enabled": true, "Compression": "Bonkers" } }""")]
    [InlineData("""{ "OpenTelemetry": { "Enabled": true, "Temporality": "LowMemory" } }""")]
    public void Unknown_open_telemetry_enum_names_are_reported(string json) =>
        AssertSingleError(AssertLoadFails(json), "Could not load mod settings:");

    [Fact]
    public void Header_values_are_expanded_but_names_are_not()
    {
        var headers = AssertLoads(
            """{ "OpenTelemetry": { "Enabled": true, "Headers": { "${NAME}": "Bearer ${TOKEN}" } } }""",
            Serializer(("NAME", "Authorization"), ("TOKEN", "secret"))
        ).OpenTelemetry.Headers;

        Assert.Equal(new Dictionary<string, string> { ["${NAME}"] = "Bearer secret" }, headers);
    }

    [Fact]
    public void Prometheus_path_is_loaded() =>
        Assert.Equal(
            "/vintagestory/metrics",
            AssertLoads("""{ "Prometheus": { "Path": "/vintagestory/metrics" } }""").Prometheus.Path
        );

    [Fact]
    public void Prometheus_name_settings_are_loaded()
    {
        var prometheus = AssertLoads(
            """{ "Prometheus": { "Utf8Names": true, "UnitSuffixes": false } }"""
        ).Prometheus;

        Assert.True(prometheus.Utf8Names);
        Assert.False(prometheus.UnitSuffixes);
    }

    [Theory]
    [InlineData("Error", LogLevel.Error)]
    [InlineData("Warning", LogLevel.Warning)]
    [InlineData("Info", LogLevel.Info)]
    public void Log_level_is_loaded_by_name(string name, LogLevel expected) =>
        Assert.Equal(expected, AssertLoads($$"""{ "LogLevel": "{{name}}" }""").LogLevel);

    [Fact]
    public void Unknown_log_level_name_is_reported() =>
        AssertSingleError(
            AssertLoadFails("""{ "LogLevel": "Bonkers" }"""),
            "Could not load mod settings:"
        );

    [Fact]
    public void Undefined_log_level_in_json_is_reported() =>
        AssertSingleError(AssertLoadFails("""{ "LogLevel": 42 }"""), "[LogLevel]:");

    [Fact]
    public void Detailed_monitoring_is_loaded_per_metric()
    {
        var detailed = AssertLoads(
            """{ "DetailedMonitoring": { "EntityDespawned": true } }"""
        ).DetailedMonitoring;

        Assert.True(detailed.EntityDespawned);
        Assert.False(detailed.EntitySpawned);
        Assert.False(detailed.EntityCount);
    }

    [Fact]
    public void Detailed_monitoring_of_the_entity_count_is_loaded()
    {
        var detailed = AssertLoads(
            """{ "DetailedMonitoring": { "EntityCount": true } }"""
        ).DetailedMonitoring;

        Assert.True(detailed.EntityCount);
        Assert.False(detailed.EntitySpawned);
        Assert.False(detailed.EntityDespawned);
        Assert.False(detailed.BlockEntityCount);
    }

    [Fact]
    public void Detailed_monitoring_of_the_block_entity_count_is_loaded()
    {
        var detailed = AssertLoads(
            """{ "DetailedMonitoring": { "BlockEntityCount": true } }"""
        ).DetailedMonitoring;

        Assert.True(detailed.BlockEntityCount);
        Assert.False(detailed.EntityCount);
        Assert.False(detailed.EntitySpawned);
        Assert.False(detailed.EntityDespawned);
    }

    [Fact]
    public void Detailed_monitoring_of_an_unknown_metric_is_reported() =>
        Assert.Contains(
            "'DetailedMonitoring.Unknown'",
            Assert.Single(AssertLoadFails("""{ "DetailedMonitoring": { "Unknown": true } }"""))
        );

    [Theory]
    [InlineData(
        """{ "Prometheus": {"Enabled": false, "Host": "not a host", "Port": -1, "Path": "no slash"} }"""
    )]
    [InlineData(
        """{ "OpenTelemetry": {"Enabled": false, "ExportInterval": -1, "Endpoint": "nonsense", "Headers": null, "Timeout": 0} }"""
    )]
    public void Sections_are_only_checked_when_enabled(string json) => AssertLoads(json);

    [Theory]
    [InlineData(
        """{ "OpenTelemetry": {"Enabled": true, "ExportInterval": 0, "Endpoint": "bonkers" } }""",
        2
    )]
    [InlineData(
        """{ "OpenTelemetry": {"Enabled": true, "Timeout": 0, "Headers": { "Authorization": null } } }""",
        2
    )]
    public void All_errors_within_a_section_are_reported(string json, int errorCount)
    {
        var errors = AssertLoadFails(json);

        Assert.Equal(errorCount, errors.Count);
    }

    [Theory]
    [InlineData("""{ "Prometheus": { "Port": "abc" } }""")]
    [InlineData("""{ "Prometheus": """)]
    [InlineData("""{ "Metrics": [{ "Namespace": "CoolMod", "Unknown": true }] }""")]
    [InlineData("""{ "Metrics": { "Include": ["*"] } }""")]
    [InlineData("""{ "SampleInterval": 5 }""")]
    public void Unreadable_json_is_reported_not_thrown(string json) =>
        AssertSingleError(AssertLoadFails(json), "Could not load mod settings:");

    [Theory]
    [InlineData("""{ "Prometheus": { "Port": "abc" } }""", "Prometheus.Port")]
    [InlineData(
        """{ "Metrics": [{ "Namespace": "CoolMod", "Unknown": true }] }""",
        "Metrics[0].Unknown"
    )]
    [InlineData("""{ "SampleInterval": 5 }""", "SampleInterval")]
    public void Unreadable_settings_are_reported_with_their_path(string json, string path) =>
        Assert.Contains($"'{path}'", Assert.Single(AssertLoadFails(json)));

    // --- Environment variable references in the file ---

    [Fact]
    public void References_are_expanded_in_nested_values()
    {
        var settings = AssertLoads(
            """{ "Prometheus": { "Host": "${HOST}" }, "Metrics": [{ "Namespace": "${MOD}", "Include": ["${MOD}.*"] }] }""",
            Serializer(("HOST", "metrics.example.com"), ("MOD", "CoolMod"))
        );

        Assert.Equal("metrics.example.com", settings.Prometheus.Host);
        var ns = Assert.Single(settings.Metrics);
        Assert.Equal("CoolMod", ns.Namespace);
        Assert.Equal(["CoolMod.*"], ns.Include);
    }

    [Fact]
    public void Expanded_values_are_converted_to_the_setting_type()
    {
        var settings = AssertLoads(
            """{ "Prometheus": { "Port": "${PORT}", "Enabled": "${ENABLED:-false}" }, "LogLevel": "${LEVEL:-Info}" }""",
            Serializer(("PORT", "9100"))
        );

        Assert.Equal(9100, settings.Prometheus.Port);
        Assert.False(settings.Prometheus.Enabled);
        Assert.Equal(LogLevel.Info, settings.LogLevel);
    }

    [Fact]
    public void Label_values_are_expanded_but_keys_are_not()
    {
        var errors = AssertLoadFails(
            """{ "ServerInfo": { "Labels": { "${KEY}": "${VALUE}" } } }""",
            Serializer(("KEY", "region"), ("VALUE", "eu"))
        );

        AssertSingleError(errors, "[ServerInfo.Labels['${KEY}'].Key]:");
    }

    [Fact]
    public void Label_values_are_expanded()
    {
        var labels = AssertLoads(
            """{ "ServerInfo": { "Labels": { "region": "${REGION}" } } }""",
            Serializer(("REGION", "eu"))
        ).ServerInfo.Labels;

        Assert.Equal("eu", labels["region"]);
    }

    [Fact]
    public void Unset_variable_without_default_is_reported() =>
        AssertSingleError(
            AssertLoadFails("""{ "Prometheus": { "Host": "${HOST}" } }"""),
            "Could not load mod settings: Environment variable 'HOST' is not set"
        );

    // --- Environment variable overrides ---

    [Fact]
    public void Override_wins_over_the_file()
    {
        var settings = AssertLoads(
            """{ "Prometheus": { "Port": 9000 } }""",
            Serializer(("OHMYMETRICS_PROMETHEUS_PORT", "9100"))
        );

        Assert.Equal(9100, settings.Prometheus.Port);
    }

    [Fact]
    public void Override_wins_over_a_reference_in_the_file()
    {
        var settings = AssertLoads(
            """{ "Prometheus": { "Host": "${HOST}" } }""",
            Serializer(("HOST", "from-reference"), ("OHMYMETRICS_PROMETHEUS_HOST", "from-override"))
        );

        Assert.Equal("from-override", settings.Prometheus.Host);
    }

    [Fact]
    public void Override_applies_to_settings_missing_from_the_file()
    {
        var settings = AssertLoads(
            "{}",
            Serializer(("OHMYMETRICS_OPENTELEMETRY_ENDPOINT", "http://collector:4317"))
        );

        Assert.Equal("http://collector:4317", settings.OpenTelemetry.Endpoint);
    }

    [Fact]
    public void Override_values_are_converted_to_the_setting_type()
    {
        var settings = AssertLoads(
            null,
            Serializer(
                ("OHMYMETRICS_PROMETHEUS_PORT", "9100"),
                ("OHMYMETRICS_PROMETHEUS_ENABLED", "false"),
                ("OHMYMETRICS_PROMETHEUS_UTF8NAMES", "true"),
                ("OHMYMETRICS_PROMETHEUS_UNITSUFFIXES", "false"),
                ("OHMYMETRICS_LOGLEVEL", "Info")
            )
        );

        Assert.Equal(LogLevel.Info, settings.LogLevel);
        Assert.Equal(9100, settings.Prometheus.Port);
        Assert.False(settings.Prometheus.Enabled);
        Assert.True(settings.Prometheus.Utf8Names);
        Assert.False(settings.Prometheus.UnitSuffixes);
    }

    [Fact]
    public void Metrics_are_not_overridable()
    {
        var settings = AssertLoads(
            "{}",
            Serializer(
                ("OHMYMETRICS_METRICS", "[]"),
                ("OHMYMETRICS_METRICS_0_NAMESPACE", "CoolMod")
            )
        );

        Assert.Equal(
            [
                Settings.DefaultNamespace,
                Settings.RuntimeNamespace,
                .. Settings.DefaultMutedNamespaces,
            ],
            settings.Metrics.Select(ns => ns.Namespace)
        );
    }

    [Fact]
    public void Server_info_is_overridable()
    {
        var settings = AssertLoads(
            """{ "ServerInfo": { "Name": "from-file" } }""",
            Serializer(
                ("OHMYMETRICS_SERVERINFO_SERVICE", "minecraft"),
                ("OHMYMETRICS_SERVERINFO_NAME", "from-override"),
                ("OHMYMETRICS_PROMETHEUS_RESOURCELABELS", "true")
            )
        );

        Assert.Equal("minecraft", settings.ServerInfo.Service);
        Assert.Equal("from-override", settings.ServerInfo.Name);
        Assert.True(settings.Prometheus.ResourceLabels);
    }

    [Fact]
    public void Missing_file_takes_the_server_name_from_the_override() =>
        Assert.Equal(
            "survival-1",
            AssertLoads(
                null,
                Serializer(("OHMYMETRICS_SERVERINFO_NAME", "survival-1"))
            ).ServerInfo.Name
        );

    [Fact]
    public void Missing_file_without_override_gives_an_empty_name() =>
        Assert.Equal("", AssertLoads(null).ServerInfo.Name);

    [Fact]
    public void Labels_are_not_overridable()
    {
        var settings = AssertLoads(
            "{}",
            Serializer(
                ("OHMYMETRICS_SERVERINFO_LABELS", """{ "region": "eu" }"""),
                ("OHMYMETRICS_SERVERINFO_LABELS_REGION", "eu")
            )
        );

        Assert.Empty(settings.ServerInfo.Labels);
    }

    [Fact]
    public void Open_telemetry_settings_are_overridable()
    {
        var openTelemetry = AssertLoads(
            """{ "OpenTelemetry": { "Endpoint": "http://from-file:4317" } }""",
            Serializer(
                ("OHMYMETRICS_OPENTELEMETRY_ENABLED", "true"),
                ("OHMYMETRICS_OPENTELEMETRY_PROTOCOL", "HttpProtobuf"),
                ("OHMYMETRICS_OPENTELEMETRY_ENDPOINT", "http://from-override:4318/v1/metrics"),
                ("OHMYMETRICS_OPENTELEMETRY_TIMEOUT", "30"),
                ("OHMYMETRICS_OPENTELEMETRY_COMPRESSION", "Gzip"),
                ("OHMYMETRICS_OPENTELEMETRY_TEMPORALITY", "Delta"),
                ("OHMYMETRICS_OPENTELEMETRY_EXPORTINTERVAL", "60")
            )
        ).OpenTelemetry;

        Assert.True(openTelemetry.Enabled);
        Assert.Equal(OpenTelemetrySettings.ExportProtocol.HttpProtobuf, openTelemetry.Protocol);
        Assert.Equal("http://from-override:4318/v1/metrics", openTelemetry.Endpoint);
        Assert.Equal(30, openTelemetry.Timeout);
        Assert.Equal(OpenTelemetrySettings.CompressionMethod.Gzip, openTelemetry.Compression);
        Assert.Equal(OpenTelemetrySettings.TemporalityPreference.Delta, openTelemetry.Temporality);
        Assert.Equal(60, openTelemetry.ExportInterval);
    }

    [Fact]
    public void Headers_are_not_overridable()
    {
        var settings = AssertLoads(
            "{}",
            Serializer(
                ("OHMYMETRICS_OPENTELEMETRY_HEADERS", """{ "Authorization": "token" }"""),
                ("OHMYMETRICS_OPENTELEMETRY_HEADERS_AUTHORIZATION", "token")
            )
        );

        Assert.Empty(settings.OpenTelemetry.Headers);
    }

    [Fact]
    public void Unconvertible_override_is_reported() =>
        AssertSingleError(
            AssertLoadFails("{}", Serializer(("OHMYMETRICS_PROMETHEUS_PORT", "abc"))),
            "Could not load mod settings:"
        );

    [Fact]
    public void Invalid_override_is_reported() =>
        AssertSingleError(
            AssertLoadFails("{}", Serializer(("OHMYMETRICS_PROMETHEUS_HOST", "not a host"))),
            "[Prometheus.Host]:"
        );

    [Fact]
    public void Process_environment_is_used_by_default() =>
        Assert.True(new SettingsSerializer().TryLoad("{}", out _, out _));

    // --- Writing ---

    [Fact]
    public void Defaults_round_trip()
    {
        var json = SettingsSerializer.Serialize(Defaults);
        var settings = AssertLoads(json);

        Assert.Equal(Defaults.Prometheus, settings.Prometheus);
        Assert.Equal(json, SettingsSerializer.Serialize(settings));
    }

    [Fact]
    public void Default_name_is_written_empty() =>
        Assert.Contains("\"Name\": \"\"", SettingsSerializer.Serialize(Defaults));

    [Fact]
    public void Missing_endpoint_is_left_out_of_the_file()
    {
        var json = SettingsSerializer.Serialize(Defaults);

        Assert.DoesNotContain("Endpoint", json);
        Assert.Contains("\"Protocol\": \"Grpc\"", json);
        Assert.Contains("\"Headers\": {}", json);
    }

    [Fact]
    public void Configured_endpoint_is_written() =>
        Assert.Contains(
            "\"Endpoint\": \"http://collector:4317\"",
            SettingsSerializer.Serialize(
                new Settings { OpenTelemetry = new() { Endpoint = "http://collector:4317" } }
            )
        );

    [Fact]
    public void Enums_are_written_by_name() =>
        Assert.Contains("\"LogLevel\": \"Warning\"", SettingsSerializer.Serialize(Defaults));

    [Fact]
    public void Output_is_indented() =>
        Assert.Contains(
            $"{Environment.NewLine}  \"Prometheus\": {{",
            SettingsSerializer.Serialize(Defaults)
        );
}
