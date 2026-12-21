using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Tests.Config;

public class SettingsTest
{
    private static readonly Settings Defaults = new();

    // --- Helpers ---

    private static void AssertValid(Settings settings) => Assert.Empty(settings.Validate());

    private static void AssertSingleError(IReadOnlyList<string> errors, string expectedStart) =>
        Assert.StartsWith(expectedStart, Assert.Single(errors));

    private static Settings ServerInfoWith(string setting, string? value) =>
        new()
        {
            ServerInfo = setting switch
            {
                "Service" => new() { Service = value! },
                "Name" => new() { Name = value! },
                "Labels['env'].Value" => new() { Labels = { ["env"] = value! } },
                _ => throw new ArgumentOutOfRangeException(nameof(setting)),
            },
        };

    private static Settings WithLabels(params string[] keys) =>
        new() { ServerInfo = new() { Labels = keys.ToDictionary(key => key, _ => "value") } };

    // --- Defaults ---

    [Fact]
    public void Defaults_are_valid() => AssertValid(Defaults);

    // --- Log level ---

    [Fact]
    public void Undefined_log_level_is_reported() =>
        AssertSingleError(new Settings { LogLevel = (LogLevel)42 }.Validate(), "[LogLevel]:");

    // --- ServerInfo ---

    [Fact]
    public void Default_server_info_is_vintagestory_without_a_name()
    {
        Assert.Equal("vintagestory", Defaults.ServerInfo.Service);
        Assert.Equal("", Defaults.ServerInfo.Name);
        Assert.Empty(Defaults.ServerInfo.Labels);
    }

    [Fact]
    public void Null_server_info_is_reported() =>
        AssertSingleError(new Settings { ServerInfo = null! }.Validate(), "[ServerInfo]:");

    [Fact]
    public void Null_labels_are_reported() =>
        AssertSingleError(
            new Settings { ServerInfo = new() { Labels = null! } }.Validate(),
            "[ServerInfo.Labels]:"
        );

    [Theory]
    [InlineData("Service")]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Null_values_are_reported(string setting) =>
        AssertSingleError(
            ServerInfoWith(setting, null).Validate(),
            $"[ServerInfo.{setting}]: Must not be null"
        );

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public void Empty_or_whitespace_service_is_reported(string service) =>
        AssertSingleError(
            ServerInfoWith("Service", service).Validate(),
            "[ServerInfo.Service]: Must not be empty"
        );

    [Theory]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Empty_or_whitespace_values_are_accepted(string setting)
    {
        AssertValid(ServerInfoWith(setting, ""));
        AssertValid(ServerInfoWith(setting, " "));
        AssertValid(ServerInfoWith(setting, "\t\n"));
    }

    [Theory]
    [InlineData("Service")]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Unusual_values_are_accepted(string setting)
    {
        foreach (
            var value in new[]
            {
                " a ",
                "\t\u0001\u007fb",
                "Über 🎮 服务器",
                "quote \" backslash \\ newline \n",
                "${literal}",
                "�",
            }
        )
            AssertValid(ServerInfoWith(setting, value));
    }

    [Theory]
    [InlineData("Service")]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Values_of_128_characters_are_accepted(string setting) =>
        AssertValid(ServerInfoWith(setting, new string('a', 128)));

    [Theory]
    [InlineData("Service")]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Values_of_129_characters_are_reported(string setting) =>
        AssertSingleError(
            ServerInfoWith(setting, new string('a', 129)).Validate(),
            $"[ServerInfo.{setting}]: Must be at most 128"
        );

    [Theory]
    [InlineData("Service")]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Invalid_utf8_is_reported(string setting)
    {
        foreach (var value in new[] { "\ud83c", "a\ud83cb", "\udfae", "\udfae\ud83c" })
            AssertSingleError(
                ServerInfoWith(setting, value).Validate(),
                $"[ServerInfo.{setting}]: Not a valid UTF-8 string"
            );
    }

    [Theory]
    [InlineData("Service")]
    [InlineData("Name")]
    [InlineData("Labels['env'].Value")]
    public void Value_errors_do_not_echo_the_value(string setting)
    {
        var value = "secret-" + new string('x', 128);

        Assert.DoesNotContain("secret", Assert.Single(ServerInfoWith(setting, value).Validate()));
    }

    [Theory]
    [InlineData("environment")]
    [InlineData("deployment.environment.name")]
    [InlineData("app.kubernetes.io/name")]
    [InlineData("team-name")]
    [InlineData("_private")]
    [InlineData("Region")]
    [InlineData("a1")]
    [InlineData("service-name")]
    [InlineData("Service_Name")]
    [InlineData("instances")]
    public void Valid_label_keys_are_accepted(string key) => AssertValid(WithLabels(key));

    [Theory]
    [InlineData("")]
    [InlineData("1abc")]
    [InlineData(".leading")]
    [InlineData("-leading")]
    [InlineData("key:value")]
    [InlineData("key with space")]
    [InlineData("key=value")]
    [InlineData("${VAR}")]
    [InlineData("ünïcode")]
    public void Invalid_label_keys_are_reported(string key) =>
        AssertSingleError(
            WithLabels(key).Validate(),
            $"[ServerInfo.Labels['{key}'].Key]: Must start with"
        );

    [Fact]
    public void Label_key_of_128_characters_is_accepted() =>
        AssertValid(WithLabels(new string('k', 128)));

    [Fact]
    public void Label_key_of_129_characters_is_reported() =>
        AssertSingleError(
            WithLabels(new string('k', 129)).Validate(),
            $"[ServerInfo.Labels['{new string('k', 129)}'].Key]: Must be at most 128"
        );

    [Theory]
    [InlineData("instance")]
    [InlineData("job")]
    [InlineData("le")]
    [InlineData("quantile")]
    [InlineData("service.name")]
    [InlineData("service_name")]
    [InlineData("service.instance.id")]
    [InlineData("service_instance_id")]
    [InlineData("service.version")]
    [InlineData("service_version")]
    [InlineData("vintagestory.version")]
    [InlineData("vintagestory_version")]
    [InlineData("process.runtime.name")]
    [InlineData("process_runtime_name")]
    [InlineData("process.runtime.version")]
    [InlineData("process_runtime_version")]
    [InlineData("os.type")]
    [InlineData("os_type")]
    [InlineData("os.description")]
    [InlineData("os_description")]
    [InlineData("otel.scope.name")]
    [InlineData("otel_scope_name")]
    [InlineData("telemetry.sdk.language")]
    [InlineData("telemetry_sdk_language")]
    [InlineData("__name__")]
    public void Reserved_label_keys_are_reported(string key) =>
        AssertSingleError(
            WithLabels(key).Validate(),
            $"[ServerInfo.Labels['{key}'].Key]: Reserved"
        );

    [Fact]
    public void Label_keys_differing_only_in_case_are_distinct() =>
        AssertValid(WithLabels("Region", "region", "REGION"));

    [Fact]
    public void Each_invalid_label_is_reported()
    {
        var errors = WithLabels("ok", "job", "bad key", "fine").Validate();

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, error =>
            error.StartsWith("[ServerInfo.Labels['job'].Key]:", StringComparison.Ordinal)
        );
        Assert.Contains(errors, error =>
            error.StartsWith("[ServerInfo.Labels['bad key'].Key]:", StringComparison.Ordinal)
        );
    }

    // --- Prometheus ---

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    public void Port_out_of_range_is_reported(int port) =>
        AssertSingleError(
            new Settings { Prometheus = new() { Port = port } }.Validate(),
            "[Prometheus.Port]:"
        );

    [Theory]
    [InlineData("localhost")]
    [InlineData("0.0.0.0")]
    [InlineData("127.0.0.1")]
    [InlineData("192.168.1.10")]
    [InlineData("metrics.example.com")]
    public void Valid_hosts_are_accepted(string host) =>
        AssertValid(new Settings { Prometheus = new() { Host = host } });

    [Theory]
    [InlineData("")]
    [InlineData("not a host")]
    [InlineData("http://localhost")]
    [InlineData("localhost:10300")]
    [InlineData("*")]
    [InlineData("+")]
    [InlineData("::1")]
    public void Invalid_hosts_are_reported(string host) =>
        AssertSingleError(
            new Settings { Prometheus = new() { Host = host } }.Validate(),
            "[Prometheus.Host]:"
        );

    [Fact]
    public void Default_path_is_metrics() => Assert.Equal("/metrics", Defaults.Prometheus.Path);

    [Theory]
    [InlineData("/metrics")]
    [InlineData("/vintagestory/metrics")]
    [InlineData("/survival-1/metrics_v1.0")]
    public void Valid_paths_are_accepted(string path) =>
        AssertValid(new Settings { Prometheus = new() { Path = path } });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("metrics")]
    [InlineData("/metrics/")]
    [InlineData("//metrics")]
    [InlineData("/my metrics")]
    [InlineData("/metrics?format=text")]
    [InlineData("/../metrics")]
    [InlineData("http://localhost/metrics")]
    public void Invalid_paths_are_reported(string? path) =>
        AssertSingleError(
            new Settings { Prometheus = new() { Path = path! } }.Validate(),
            "[Prometheus.Path]:"
        );

    [Fact]
    public void Default_names_are_escaped_and_have_unit_suffixes()
    {
        Assert.False(Defaults.Prometheus.Utf8Names);
        Assert.True(Defaults.Prometheus.UnitSuffixes);
    }

    // --- OpenTelemetry ---

    private static Settings OpenTelemetryWith(OpenTelemetrySettings openTelemetry) =>
        new() { OpenTelemetry = openTelemetry with { Enabled = true } };

    private static Settings WithHeaders(params (string Name, string Value)[] headers) =>
        OpenTelemetryWith(
            new() { Headers = headers.ToDictionary(header => header.Name, header => header.Value) }
        );

    [Fact]
    public void Default_open_telemetry_is_disabled_grpc_without_endpoint_or_headers()
    {
        var openTelemetry = Defaults.OpenTelemetry;

        Assert.False(openTelemetry.Enabled);
        Assert.Equal(OpenTelemetrySettings.ExportProtocol.Grpc, openTelemetry.Protocol);
        Assert.Null(openTelemetry.Endpoint);
        Assert.Empty(openTelemetry.Headers);
        Assert.Equal(10, openTelemetry.Timeout);
        Assert.Equal(OpenTelemetrySettings.CompressionMethod.None, openTelemetry.Compression);
        Assert.Equal(
            OpenTelemetrySettings.TemporalityPreference.Cumulative,
            openTelemetry.Temporality
        );
        Assert.Equal(60, openTelemetry.ExportInterval);
    }

    [Fact]
    public void Undefined_protocol_is_reported() =>
        AssertSingleError(
            OpenTelemetryWith(new() { Protocol = (OpenTelemetrySettings.ExportProtocol)42 })
                .Validate(),
            "[OpenTelemetry.Protocol]:"
        );

    [Theory]
    [InlineData(null)]
    [InlineData("http://localhost:4317")]
    [InlineData("https://otel.example.com:4318/v1/metrics")]
    public void Valid_endpoints_are_accepted(string? endpoint) =>
        AssertValid(OpenTelemetryWith(new() { Endpoint = endpoint }));

    [Theory]
    [InlineData("")]
    [InlineData("nonsense")]
    [InlineData("localhost:4317")]
    [InlineData("/tmp/collector")]
    [InlineData("ftp://example.com")]
    public void Invalid_endpoints_are_reported(string endpoint) =>
        AssertSingleError(
            OpenTelemetryWith(new() { Endpoint = endpoint }).Validate(),
            "[OpenTelemetry.Endpoint]:"
        );

    [Fact]
    public void Null_headers_are_reported() =>
        AssertSingleError(
            OpenTelemetryWith(new() { Headers = null! }).Validate(),
            "[OpenTelemetry.Headers]:"
        );

    [Fact]
    public void Headers_are_accepted_as_they_are() =>
        AssertValid(
            WithHeaders(
                ("Authorization", "Bearer token"),
                ("x-api-key", ""),
                ("Odd Name", "Über 🎮\n")
            )
        );

    [Fact]
    public void Null_header_value_is_reported() =>
        AssertSingleError(
            WithHeaders(("Authorization", null!)).Validate(),
            "[OpenTelemetry.Headers['Authorization'].Value]: Must not be null"
        );

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3601)]
    public void Timeout_out_of_range_is_reported(int timeout) =>
        AssertSingleError(
            OpenTelemetryWith(new() { Timeout = timeout }).Validate(),
            "[OpenTelemetry.Timeout]:"
        );

    [Fact]
    public void Undefined_compression_is_reported() =>
        AssertSingleError(
            OpenTelemetryWith(new() { Compression = (OpenTelemetrySettings.CompressionMethod)42 })
                .Validate(),
            "[OpenTelemetry.Compression]:"
        );

    [Fact]
    public void Undefined_temporality_is_reported() =>
        AssertSingleError(
            OpenTelemetryWith(
                    new() { Temporality = (OpenTelemetrySettings.TemporalityPreference)42 }
                )
                .Validate(),
            "[OpenTelemetry.Temporality]:"
        );

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3601)]
    public void Export_interval_out_of_range_is_reported(int interval) =>
        AssertSingleError(
            OpenTelemetryWith(new() { ExportInterval = interval }).Validate(),
            "[OpenTelemetry.ExportInterval]:"
        );

    [Fact]
    public void Disabled_open_telemetry_is_not_validated() =>
        AssertValid(
            new Settings
            {
                OpenTelemetry = new()
                {
                    Endpoint = "",
                    Headers = null!,
                    Timeout = 0,
                    ExportInterval = 0,
                },
            }
        );

    // --- Metrics ---

    [Fact]
    public void Default_metrics_export_everything_from_OhMyMetrics_and_the_runtime_and_mute_the_network_namespaces()
    {
        Assert.Equal(
            [
                Settings.DefaultNamespace,
                Settings.RuntimeNamespace,
                "System.Net.Http",
                "System.Net.NameResolution",
            ],
            Defaults.Metrics.Select(ns => ns.Namespace)
        );
        Assert.All(Defaults.Metrics.Take(2), ns =>
        {
            Assert.Equal(["*"], ns.Include);
            Assert.Empty(ns.Exclude);
        });
        Assert.All(Defaults.Metrics.Skip(2), ns =>
        {
            Assert.Empty(ns.Include);
            Assert.Equal(["*"], ns.Exclude);
        });
    }

    [Theory]
    [InlineData("OhMyMetrics.*")]
    [InlineData("dashes-valid.metric")]
    [InlineData("underscores_valid.metric")]
    [InlineData("numbers1234.*")]
    [InlineData("*")]
    public void Valid_names_are_accepted(string name) =>
        AssertValid(
            new Settings
            {
                Metrics =
                [
                    new()
                    {
                        Namespace = name,
                        Include = [name],
                        Exclude = [name],
                    },
                ],
            }
        );

    [Theory]
    [InlineData("")]
    [InlineData("Oh My Metrics")]
    [InlineData("a/b")]
    public void Invalid_namespaces_are_reported(string name) =>
        AssertSingleError(
            new Settings { Metrics = [new() { Namespace = name }] }.Validate(),
            "[Metrics[0].Namespace]:"
        );

    [Theory]
    [InlineData("")]
    [InlineData("Oh My Metrics")]
    [InlineData("a/b")]
    public void Invalid_included_metrics_are_reported(string metric) =>
        AssertSingleError(
            new Settings
            {
                Metrics = [new() { Namespace = "OhMyMetrics", Include = [metric] }],
            }.Validate(),
            "[Metrics[0].Include[0]]:"
        );

    [Theory]
    [InlineData("")]
    [InlineData("Oh My Metrics")]
    [InlineData("a/b")]
    public void Invalid_excluded_metrics_are_reported(string metric) =>
        AssertSingleError(
            new Settings
            {
                Metrics = [new() { Namespace = "OhMyMetrics", Exclude = [metric] }],
            }.Validate(),
            "[Metrics[0].Exclude[0]]:"
        );

    [Fact]
    public void Empty_metrics_are_reported() =>
        AssertSingleError(new Settings { Metrics = [] }.Validate(), "[Metrics]:");

    [Fact]
    public void Empty_includes_are_accepted_and_mute_the_namespace() =>
        Assert.Empty(
            new Settings
            {
                Metrics = [new() { Namespace = "OhMyMetrics", Include = [] }],
            }.Validate()
        );

    [Fact]
    public void Empty_excludes_are_accepted() =>
        AssertValid(new Settings { Metrics = [new() { Namespace = "OhMyMetrics", Exclude = [] }] });

    [Fact]
    public void Duplicate_namespaces_are_reported()
    {
        var errors = new Settings
        {
            Metrics =
            [
                new() { Namespace = "OhMyMetrics" },
                new() { Namespace = "SomeMod" },
                new() { Namespace = "OhMyMetrics" },
            ],
        }.Validate();

        AssertSingleError(errors, "[Metrics]:");
        Assert.Contains("'OhMyMetrics'", errors[0]);
    }

    [Fact]
    public void Namespaces_differing_only_in_case_are_not_duplicates() =>
        AssertValid(
            new Settings
            {
                Metrics =
                [
                    new() { Namespace = "OhMyMetrics" },
                    new() { Namespace = "ohmymetrics" },
                ],
            }
        );

    [Fact]
    public void Each_invalid_metric_is_reported()
    {
        var errors = new Settings
        {
            Metrics =
            [
                new() { Namespace = "OhMyMetrics", Include = ["valid.*", "not valid"] },
                new() { Namespace = "SomeMod", Exclude = ["a/b"] },
            ],
        }.Validate();

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, error =>
            error.StartsWith("[Metrics[0].Include[1]]:", StringComparison.Ordinal)
            && error.Contains("'not valid'")
        );
        Assert.Contains(errors, error =>
            error.StartsWith("[Metrics[1].Exclude[0]]:", StringComparison.Ordinal)
            && error.Contains("'a/b'")
        );
    }

    // --- Detailed monitoring ---

    [Fact]
    public void Detailed_monitoring_is_off_by_default()
    {
        Assert.False(Defaults.DetailedMonitoring.EntityCount);
        Assert.False(Defaults.DetailedMonitoring.EntitySpawned);
        Assert.False(Defaults.DetailedMonitoring.EntityDespawned);
        Assert.False(Defaults.DetailedMonitoring.BlockEntityCount);
    }

    [Fact]
    public void Null_detailed_monitoring_is_reported() =>
        AssertSingleError(
            new Settings { DetailedMonitoring = null! }.Validate(),
            "[DetailedMonitoring]:"
        );

    // --- Whole object ---

    [Fact]
    public void Errors_from_all_sections_are_collected()
    {
        var settings = new Settings
        {
            Prometheus = new() { Port = 0 },
            OpenTelemetry = new() { Enabled = true, ExportInterval = 0 },
            Metrics = [new() { Namespace = "not valid" }],
            LogLevel = (LogLevel)42,
        };

        Assert.Equal(4, settings.Validate().Count);
    }
}
