using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;

namespace OhMyMetrics.Core.Exporters;

internal sealed class OpenTelemetryExporter(
    Settings settings,
    PlatformInfo platform,
    MetricCatalog catalog
) : Exporter(settings, platform, catalog)
{
    private const string DefaultMetricsPath = "/v1/metrics";

    private readonly OpenTelemetrySettings _openTelemetry = settings.OpenTelemetry;

    internal OtlpExporterOptions? ExporterOptions { get; private set; }
    internal MetricReaderOptions? ReaderOptions { get; private set; }

    public override string Name =>
        ExporterOptions is null
            ? $"OpenTelemetry[{_openTelemetry.Protocol}]"
            : $"OpenTelemetry[{ExporterOptions.Protocol} {ExporterOptions.Endpoint}]";

    protected override void Initialize(MeterProviderBuilder builder) =>
        builder.AddOtlpExporter(
            (exporter, reader) =>
            {
                if (!IsEnvironmentVariableSet("OTEL_EXPORTER_OTLP_PROTOCOL"))
                    exporter.Protocol = MapProtocol(_openTelemetry.Protocol);
                if (
                    _openTelemetry.Endpoint is not null
                    && !IsEnvironmentVariableSet("OTEL_EXPORTER_OTLP_ENDPOINT")
                )
                    exporter.Endpoint = WithDefaultMetricsPath(
                        new Uri(_openTelemetry.Endpoint),
                        exporter.Protocol
                    );
                if (
                    _openTelemetry.Headers.Count > 0
                    && !IsEnvironmentVariableSet("OTEL_EXPORTER_OTLP_HEADERS")
                )
                    exporter.Headers = string.Join(
                        ",",
                        _openTelemetry.Headers.Select(header => $"{header.Key}={header.Value}")
                    );
                if (!IsEnvironmentVariableSet("OTEL_EXPORTER_OTLP_TIMEOUT"))
                    exporter.TimeoutMilliseconds = _openTelemetry.Timeout * 1000;
                if (!IsEnvironmentVariableSet("OTEL_EXPORTER_OTLP_COMPRESSION"))
                    exporter.Compression = MapCompression(_openTelemetry.Compression);
                if (!IsEnvironmentVariableSet("OTEL_EXPORTER_OTLP_METRICS_TEMPORALITY_PREFERENCE"))
                    reader.TemporalityPreference = MapTemporality(_openTelemetry.Temporality);
                if (!IsEnvironmentVariableSet("OTEL_METRIC_EXPORT_INTERVAL"))
                    reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds =
                        _openTelemetry.ExportInterval * 1000;

                ExporterOptions = exporter;
                ReaderOptions = reader;
            }
        );

    private static Uri WithDefaultMetricsPath(Uri endpoint, OtlpExportProtocol protocol) =>
        protocol == OtlpExportProtocol.HttpProtobuf && endpoint.AbsolutePath == "/"
            ? new UriBuilder(endpoint) { Path = DefaultMetricsPath }.Uri
            : endpoint;

    private static OtlpExportProtocol MapProtocol(OpenTelemetrySettings.ExportProtocol protocol) =>
        protocol switch
        {
            OpenTelemetrySettings.ExportProtocol.Grpc => OtlpExportProtocol.Grpc,
            OpenTelemetrySettings.ExportProtocol.HttpProtobuf => OtlpExportProtocol.HttpProtobuf,
            _ => throw new ArgumentOutOfRangeException(
                nameof(protocol),
                protocol,
                "Unknown protocol"
            ),
        };

    private static OtlpExportCompression MapCompression(
        OpenTelemetrySettings.CompressionMethod compression
    ) =>
        compression switch
        {
            OpenTelemetrySettings.CompressionMethod.None => OtlpExportCompression.None,
            OpenTelemetrySettings.CompressionMethod.Gzip => OtlpExportCompression.GZip,
            _ => throw new ArgumentOutOfRangeException(
                nameof(compression),
                compression,
                "Unknown compression method"
            ),
        };

    private static MetricReaderTemporalityPreference MapTemporality(
        OpenTelemetrySettings.TemporalityPreference temporality
    ) =>
        temporality switch
        {
            OpenTelemetrySettings.TemporalityPreference.Cumulative =>
                MetricReaderTemporalityPreference.Cumulative,
            OpenTelemetrySettings.TemporalityPreference.Delta =>
                MetricReaderTemporalityPreference.Delta,
            _ => throw new ArgumentOutOfRangeException(
                nameof(temporality),
                temporality,
                "Unknown temporality preference"
            ),
        };
}
