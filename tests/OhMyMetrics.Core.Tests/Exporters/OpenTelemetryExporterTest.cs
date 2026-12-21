using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Exporters;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;

namespace OhMyMetrics.Core.Tests.Exporters;

public sealed class OpenTelemetryExporterTest : IDisposable
{
    private const string MeterName = "OhMyMetrics.OpenTelemetryTest";

    private readonly Meter _meter = new(MeterName);
    private readonly OtlpListener _listener = new();

    private static readonly string[] ResourceValues =
    [
        "vintagestory",
        "survival-1",
        "0.1.0",
        "1.22.0",
        ".NET",
        "10.0.0",
        "linux",
        "Test OS 1.0",
        "production",
        "app.kubernetes.io/name",
        "opentelemetry",
    ];

    private static OpenTelemetryExporter CreateExporter(
        OpenTelemetrySettings openTelemetry,
        string[]? exclude = null
    )
    {
        var settings = new Settings
        {
            ServerInfo = new()
            {
                Service = "vintagestory",
                Name = "survival-1",
                Labels = { ["environment"] = "production", ["app.kubernetes.io/name"] = "vs" },
            },
            OpenTelemetry = openTelemetry with { Enabled = true },
            Metrics = [new NamespaceSettings { Namespace = MeterName, Exclude = exclude ?? [] }],
        };

        return new OpenTelemetryExporter(
            settings,
            TestPlatform.Info,
            new MetricCatalog(settings, [])
        );
    }

    private OpenTelemetrySettings PushingToListener(string path = "/v1/metrics") =>
        new()
        {
            Protocol = OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
            Endpoint = _listener.Url + path,
            ExportInterval = 1,
        };

    [Fact]
    public async Task Pushed_metrics_describe_the_server()
    {
        using var exporter = CreateExporter(PushingToListener());
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var request = await _listener.FirstRequest();

        Assert.Equal("/v1/metrics", request.Path);
        Assert.True(request.BodyContains("players.joined"));
        Assert.All(ResourceValues, value =>
            Assert.True(request.BodyContains(value), $"'{value}' missing from the pushed body")
        );
    }

    [Fact]
    public async Task Configured_path_is_used_as_is()
    {
        using var exporter = CreateExporter(PushingToListener("/custom/path"));
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        Assert.Equal("/custom/path", (await _listener.FirstRequest()).Path);
    }

    [Fact]
    public async Task Metrics_path_is_appended_to_an_endpoint_without_path()
    {
        using var exporter = CreateExporter(PushingToListener(""));
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        Assert.Equal("/v1/metrics", (await _listener.FirstRequest()).Path);
    }

    [Theory]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
        "http://collector:4318",
        "http://collector:4318/v1/metrics"
    )]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
        "http://collector:4318/",
        "http://collector:4318/v1/metrics"
    )]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
        "http://collector:4318?tenant=a",
        "http://collector:4318/v1/metrics?tenant=a"
    )]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
        "http://collector:4318/otlp",
        "http://collector:4318/otlp"
    )]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
        "http://collector:4318/v1/metrics",
        "http://collector:4318/v1/metrics"
    )]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.Grpc,
        "http://collector:4317",
        "http://collector:4317/"
    )]
    public void Metrics_path_is_appended_only_for_http_without_path(
        OpenTelemetrySettings.ExportProtocol protocol,
        string endpoint,
        string expected
    )
    {
        using var exporter = CreateExporter(new() { Protocol = protocol, Endpoint = endpoint });
        exporter.Start();

        Assert.Equal(expected, exporter.ExporterOptions!.Endpoint.ToString());
    }

    [Fact]
    public async Task Configured_headers_are_sent()
    {
        using var exporter = CreateExporter(
            PushingToListener() with
            {
                Headers = new() { ["Authorization"] = "Bearer token", ["x-api-key"] = "key" },
            }
        );
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var request = await _listener.FirstRequest();

        Assert.Equal("Bearer token", request.Headers["Authorization"]);
        Assert.Equal("key", request.Headers["x-api-key"]);
    }

    [Fact]
    public async Task Gzip_compression_is_applied()
    {
        using var exporter = CreateExporter(
            PushingToListener() with
            {
                Compression = OpenTelemetrySettings.CompressionMethod.Gzip,
            }
        );
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);

        var request = await _listener.FirstRequest();

        Assert.Equal("gzip", request.Headers["Content-Encoding"]);
        Assert.True(request.BodyContains("survival-1"));
    }

    [Fact]
    public async Task Excluded_metrics_are_not_pushed()
    {
        using var exporter = CreateExporter(PushingToListener(), exclude: ["players.*"]);
        exporter.Start();
        _meter.CreateCounter<int>("players.joined").Add(3);
        _meter.CreateCounter<int>("server.restarts").Add(1);

        var request = await _listener.FirstRequest();

        Assert.False(request.BodyContains("players.joined"));
        Assert.True(request.BodyContains("server.restarts"));
    }

    [Theory]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.Grpc,
        OtlpExportProtocol.Grpc,
        "http://localhost:4317/"
    )]
    [InlineData(
        OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
        OtlpExportProtocol.HttpProtobuf,
        "http://localhost:4318/"
    )]
    public void Sdk_default_endpoint_is_used_when_none_is_configured(
        OpenTelemetrySettings.ExportProtocol protocol,
        OtlpExportProtocol expectedProtocol,
        string expectedEndpoint
    )
    {
        using var exporter = CreateExporter(new() { Protocol = protocol });
        exporter.Start();

        Assert.Equal(expectedProtocol, exporter.ExporterOptions!.Protocol);
        Assert.Equal(expectedEndpoint, exporter.ExporterOptions.Endpoint.ToString());
        Assert.Equal($"OpenTelemetry[{expectedProtocol} {expectedEndpoint}]", exporter.Name);
    }

    [Fact]
    public void Name_before_start_shows_the_protocol()
    {
        using var exporter = CreateExporter(
            new() { Protocol = OpenTelemetrySettings.ExportProtocol.HttpProtobuf }
        );

        Assert.Equal("OpenTelemetry[HttpProtobuf]", exporter.Name);
    }

    [Fact]
    public void Settings_are_passed_to_the_sdk()
    {
        using var exporter = CreateExporter(
            new()
            {
                Endpoint = "https://otel.example.com:4317",
                Headers = { ["Authorization"] = "Bearer token", ["x-api-key"] = "key" },
                Timeout = 30,
                Compression = OpenTelemetrySettings.CompressionMethod.Gzip,
                Temporality = OpenTelemetrySettings.TemporalityPreference.Delta,
                ExportInterval = 60,
            }
        );
        exporter.Start();

        var options = exporter.ExporterOptions!;
        Assert.Equal("https://otel.example.com:4317/", options.Endpoint.ToString());
        Assert.Equal("Authorization=Bearer token,x-api-key=key", options.Headers);
        Assert.Equal(30_000, options.TimeoutMilliseconds);
        Assert.Equal(OtlpExportCompression.GZip, options.Compression);
        Assert.Equal(
            MetricReaderTemporalityPreference.Delta,
            exporter.ReaderOptions!.TemporalityPreference
        );
        Assert.Equal(
            60_000,
            exporter.ReaderOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds
        );
    }

    [Fact]
    public void Defaults_are_passed_to_the_sdk()
    {
        using var exporter = CreateExporter(new());
        exporter.Start();

        var options = exporter.ExporterOptions!;
        Assert.Equal(OtlpExportProtocol.Grpc, options.Protocol);
        Assert.Null(options.Headers);
        Assert.Equal(10_000, options.TimeoutMilliseconds);
        Assert.Equal(OtlpExportCompression.None, options.Compression);
        Assert.Equal(
            MetricReaderTemporalityPreference.Cumulative,
            exporter.ReaderOptions!.TemporalityPreference
        );
        Assert.Equal(
            60_000,
            exporter.ReaderOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds
        );
    }

    public void Dispose()
    {
        _meter.Dispose();
        _listener.Dispose();
    }
}
