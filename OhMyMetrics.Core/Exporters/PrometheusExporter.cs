using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;

namespace OhMyMetrics.Core.Exporters;

internal sealed class PrometheusExporter(
    Settings settings,
    PlatformInfo platform,
    MetricCatalog catalog
) : Exporter(settings, platform, catalog)
{
    private readonly PrometheusSettings _prometheus = settings.Prometheus;

    internal PrometheusHttpListenerOptions? Options { get; private set; }

    public override string Name =>
        Options is null
            ? $"Prometheus[{_prometheus.Host}:{_prometheus.Port}]"
            : $"Prometheus[{Options.Host}:{Options.Port}]";

    protected override void Initialize(MeterProviderBuilder builder) =>
        builder.AddPrometheusHttpListener(options =>
        {
            if (!IsEnvironmentVariableSet("OTEL_EXPORTER_PROMETHEUS_HOST"))
                options.Host = _prometheus.Host;
            if (!IsEnvironmentVariableSet("OTEL_EXPORTER_PROMETHEUS_PORT"))
                options.Port = _prometheus.Port;
            options.ScrapeEndpointPath = _prometheus.Path;
            options.TranslationStrategy = MapTranslationStrategy(
                _prometheus.Utf8Names,
                _prometheus.UnitSuffixes
            );
            options.ResourceConstantLabels = _prometheus.ResourceLabels ? _ => true : null;
            options.ConfigureHttpListener = (_, listener) =>
            {
                listener.Prefixes.Clear();
                listener.Prefixes.Add(
                    $"http://{ListenerHost(options.Host)}:{options.Port}{_prometheus.Path}/"
                );
            };

            Options = options;
        });

    private static string ListenerHost(string host) => host == "0.0.0.0" ? "*" : host;

    private static PrometheusHttpListenerTranslationStrategy MapTranslationStrategy(
        bool utf8Names,
        bool unitSuffixes
    ) =>
        (utf8Names, unitSuffixes) switch
        {
            (false, true) =>
                PrometheusHttpListenerTranslationStrategy.UnderscoreEscapingWithSuffixes,
            (false, false) =>
                PrometheusHttpListenerTranslationStrategy.UnderscoreEscapingWithoutSuffixes,
            (true, true) => PrometheusHttpListenerTranslationStrategy.NoUTF8EscapingWithSuffixes,
            (true, false) => PrometheusHttpListenerTranslationStrategy.NoTranslation,
        };
}
