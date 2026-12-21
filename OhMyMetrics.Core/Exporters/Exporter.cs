using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace OhMyMetrics.Core.Exporters;

internal sealed class ExporterStartException(string message, Exception cause)
    : Exception(message, cause);

internal abstract class Exporter : IDisposable
{
    private readonly MetricCatalog _catalog;
    private readonly DetailedMonitoringSettings _detailed;
    private readonly ResourceBuilder _resource;
    private MeterProvider? _provider;

    protected Exporter(Settings settings, PlatformInfo platform, MetricCatalog catalog)
    {
        _catalog = catalog;
        _detailed = settings.DetailedMonitoring;
        _resource = ResourceBuilder
            .CreateEmpty()
            .AddTelemetrySdk()
            .AddAttributes(ResourceAttributes(settings.ServerInfo, platform))
            .AddEnvironmentVariableDetector();
    }

    public abstract string Name { get; }

    protected abstract void Initialize(MeterProviderBuilder builder);

    public void Start()
    {
        try
        {
            if (_provider is null)
            {
                var builder = Sdk.CreateMeterProviderBuilder()
                    .SetResourceBuilder(_resource)
                    .AddMeter([.. _catalog.Namespaces])
                    .AddView(View);
                Initialize(builder);
                _provider = builder.Build();
            }
        }
        catch (Exception e)
        {
            throw new ExporterStartException($"Could not start {Name} exporter: {e.Message}", e);
        }
    }

    public void Dispose()
    {
        _provider?.Dispose();
        _provider = null;
    }

    protected static bool IsEnvironmentVariableSet(string variable) =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(variable));

    private MetricStreamConfiguration? View(Instrument instrument)
    {
        var metric = _catalog.Find(instrument);
        if (metric is null)
            return MetricStreamConfiguration.Drop;

        return metric.ExportedAttributes(_detailed) is { } attributes
            ? new MetricStreamConfiguration { TagKeys = [.. attributes] }
            : null;
    }

    private static IEnumerable<KeyValuePair<string, object>> ResourceAttributes(
        ServerInfoSettings serverInfo,
        PlatformInfo platform
    )
    {
        yield return new("service.name", serverInfo.Service);
        yield return new(
            "service.instance.id",
            serverInfo.Name.Length == 0 ? platform.ServerId : serverInfo.Name
        );
        yield return new("service.version", platform.ModVersion);
        yield return new("vintagestory.version", platform.GameVersion);
        yield return new("process.runtime.name", platform.RuntimeName);
        yield return new("process.runtime.version", platform.RuntimeVersion);
        yield return new("os.type", platform.OsType);
        yield return new("os.description", platform.OsDescription);

        foreach (var label in serverInfo.Labels)
            yield return new(label.Key, label.Value);
    }
}
