using System.Diagnostics.Metrics;
using System.Globalization;
using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Exporters;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;

namespace OhMyMetrics.Core.Tests.Exporters;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentCollection
{
    public const string Name = "Environment variables";
}

[Collection(EnvironmentCollection.Name)]
public sealed class EnvironmentPrecedenceTest : IDisposable
{
    private const string MeterName = "OhMyMetrics.EnvironmentTest";

    private readonly Meter _meter = new(MeterName);
    private readonly OtlpListener _listener = new();
    private readonly List<string> _variables = [];

    private void Set(string variable, string value)
    {
        _variables.Add(variable);
        Environment.SetEnvironmentVariable(variable, value);
    }

    private static Settings SettingsWith(
        OpenTelemetrySettings? openTelemetry = null,
        PrometheusSettings? prometheus = null
    ) =>
        new()
        {
            ServerInfo = new()
            {
                Service = "service-from-file",
                Name = "survival-1",
                Labels = { ["environment"] = "production" },
            },
            OpenTelemetry = (openTelemetry ?? new()) with { Enabled = true },
            Prometheus = prometheus ?? new() { Enabled = false },
            Metrics = [new NamespaceSettings { Namespace = MeterName }],
        };

    private static OpenTelemetryExporter StartedExporter(OpenTelemetrySettings openTelemetry)
    {
        var settings = SettingsWith(openTelemetry);
        var exporter = new OpenTelemetryExporter(
            settings,
            TestPlatform.Info,
            new MetricCatalog(settings, [])
        );
        exporter.Start();
        return exporter;
    }

    private OpenTelemetrySettings PushingToListener() =>
        new()
        {
            Protocol = OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
            Endpoint = _listener.Url + "/v1/metrics",
            ExportInterval = 1,
        };

    [Fact]
    public void Endpoint_variable_wins()
    {
        Set("OTEL_EXPORTER_OTLP_ENDPOINT", "http://from-env:4318");
        using var exporter = StartedExporter(new() { Endpoint = "http://from-file:4318" });

        Assert.Equal("http://from-env:4318/", exporter.ExporterOptions!.Endpoint.ToString());
    }

    [Fact]
    public void Protocol_variable_wins()
    {
        Set("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
        using var exporter = StartedExporter(
            new() { Protocol = OpenTelemetrySettings.ExportProtocol.Grpc }
        );

        Assert.Equal(OtlpExportProtocol.HttpProtobuf, exporter.ExporterOptions!.Protocol);
    }

    [Fact]
    public void Protocol_variable_decides_whether_the_metrics_path_is_appended()
    {
        Set("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
        using var exporter = StartedExporter(
            new()
            {
                Protocol = OpenTelemetrySettings.ExportProtocol.Grpc,
                Endpoint = "http://from-file:4318",
            }
        );

        Assert.Equal(
            "http://from-file:4318/v1/metrics",
            exporter.ExporterOptions!.Endpoint.ToString()
        );
    }

    [Fact]
    public void Headers_variable_replaces_the_whole_map()
    {
        Set("OTEL_EXPORTER_OTLP_HEADERS", "x-env=1");
        using var exporter = StartedExporter(new() { Headers = { ["x-file"] = "1" } });

        Assert.Equal("x-env=1", exporter.ExporterOptions!.Headers);
    }

    [Fact]
    public void Timeout_variable_wins()
    {
        Set("OTEL_EXPORTER_OTLP_TIMEOUT", "5000");
        using var exporter = StartedExporter(new() { Timeout = 30 });

        Assert.Equal(5000, exporter.ExporterOptions!.TimeoutMilliseconds);
    }

    [Fact]
    public void Compression_variable_wins()
    {
        Set("OTEL_EXPORTER_OTLP_COMPRESSION", "gzip");
        using var exporter = StartedExporter(
            new() { Compression = OpenTelemetrySettings.CompressionMethod.None }
        );

        Assert.Equal(OtlpExportCompression.GZip, exporter.ExporterOptions!.Compression);
    }

    [Theory]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_ENDPOINT", "http://from-env:4318")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_PROTOCOL", "http/protobuf")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_HEADERS", "x-env=1")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_TIMEOUT", "5000")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_COMPRESSION", "gzip")]
    public void Metrics_specific_variables_are_ignored_by_the_sdk_so_the_settings_apply(
        string variable,
        string value
    )
    {
        Set(variable, value);
        using var exporter = StartedExporter(
            new()
            {
                Endpoint = "http://from-file:4317",
                Headers = { ["x-file"] = "1" },
                Timeout = 30,
            }
        );

        var options = exporter.ExporterOptions!;
        Assert.Equal("http://from-file:4317/", options.Endpoint.ToString());
        Assert.Equal(OtlpExportProtocol.Grpc, options.Protocol);
        Assert.Equal("x-file=1", options.Headers);
        Assert.Equal(30_000, options.TimeoutMilliseconds);
        Assert.Equal(OtlpExportCompression.None, options.Compression);
    }

    [Fact]
    public void Temporality_variable_wins()
    {
        Set("OTEL_EXPORTER_OTLP_METRICS_TEMPORALITY_PREFERENCE", "delta");
        using var exporter = StartedExporter(
            new() { Temporality = OpenTelemetrySettings.TemporalityPreference.Cumulative }
        );

        Assert.Equal(
            MetricReaderTemporalityPreference.Delta,
            exporter.ReaderOptions!.TemporalityPreference
        );
    }

    [Fact]
    public void Export_interval_variable_wins()
    {
        Set("OTEL_METRIC_EXPORT_INTERVAL", "2000");
        using var exporter = StartedExporter(new() { ExportInterval = 60 });

        Assert.Equal(
            2000,
            exporter.ReaderOptions!.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds
        );
    }

    [Fact]
    public async Task Service_name_variable_wins()
    {
        Set("OTEL_SERVICE_NAME", "service-from-environment");
        using var exporter = StartedExporter(PushingToListener());
        _meter.CreateCounter<int>("players.joined").Add(3);

        var request = await _listener.FirstRequest();

        Assert.True(request.BodyContains("service-from-environment"));
        Assert.False(request.BodyContains("service-from-file"));
    }

    [Fact]
    public async Task Resource_attributes_variable_wins()
    {
        Set(
            "OTEL_RESOURCE_ATTRIBUTES",
            "service.instance.id=instance-from-environment,region=europe-west"
        );
        using var exporter = StartedExporter(PushingToListener());
        _meter.CreateCounter<int>("players.joined").Add(3);

        var request = await _listener.FirstRequest();

        Assert.True(request.BodyContains("instance-from-environment"));
        Assert.True(request.BodyContains("europe-west"));
        Assert.True(request.BodyContains("production"));
        Assert.False(request.BodyContains("survival-1"));
    }

    [Fact]
    public async Task Prometheus_host_and_port_variables_win()
    {
        var port = OtlpListener.FreePort();
        Set("OTEL_EXPORTER_PROMETHEUS_HOST", "127.0.0.1");
        Set("OTEL_EXPORTER_PROMETHEUS_PORT", port.ToString(CultureInfo.InvariantCulture));
        var settings = SettingsWith(
            prometheus: new() { Host = "localhost", Port = OtlpListener.FreePort() }
        );
        using var exporter = new PrometheusExporter(
            settings,
            TestPlatform.Info,
            new MetricCatalog(settings, [])
        );
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        using var http = new HttpClient();
        var body = await http.GetStringAsync($"http://127.0.0.1:{port}/metrics");

        Assert.Contains("players_joined_total", body);
        Assert.Equal($"Prometheus[127.0.0.1:{port}]", exporter.Name);
    }

    public void Dispose()
    {
        foreach (var variable in _variables)
            Environment.SetEnvironmentVariable(variable, null);
        _meter.Dispose();
        _listener.Dispose();
    }
}
