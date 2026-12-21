using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Catalog;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Exporters;
using OhMyMetrics.Core.Samplers;

namespace OhMyMetrics.Core;

public sealed class MetricPipeline : IDisposable
{
    private readonly MetricCatalog _catalog;
    private readonly MetricsLogger _log;
    private readonly MeterListener _hints = new();
    private readonly List<Exporter> _exporters = [];
    private readonly Dictionary<string, Meter> _meters = new();
    private readonly List<IDisposable> _attachments = [];

    public MetricPipeline(
        Settings settings,
        PlatformInfo platform,
        IReadOnlyList<SamplerBase> samplers,
        GameScheduler scheduler,
        Action<LogLevel, string> log
    )
    {
        _catalog = new MetricCatalog(settings, samplers.Select(sampler => sampler.Metric));
        _log = new MetricsLogger(settings.LogLevel, log);

        try
        {
            if (settings.Prometheus.Enabled || settings.OpenTelemetry.Enabled)
                StartHints(samplers);

            StartExporters(settings, platform);
            ActiveExporters = [.. _exporters.Select(exporter => exporter.Name)];

            if (_exporters.Count > 0)
                AttachSamplers(samplers, scheduler);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public IReadOnlyList<string> ActiveExporters { get; }

    public void Dispose()
    {
        foreach (var attachment in _attachments)
            attachment.Dispose();
        _attachments.Clear();

        foreach (var meter in _meters.Values)
            meter.Dispose();
        _meters.Clear();

        foreach (var exporter in _exporters)
            exporter.Dispose();
        _exporters.Clear();

        _hints.Dispose();
        _log.Dispose();
    }

    private void StartHints(IReadOnlyList<SamplerBase> samplers)
    {
        foreach (
            var metric in samplers
                .Select(sampler => sampler.Metric)
                .DistinctBy(metric => (metric.MeterName, metric.Name))
        )
            Hint(metric.MeterName, metric.Name, metric.Description);

        _hints.InstrumentPublished = (instrument, _) =>
            Hint(instrument.Meter.Name, instrument.Name, instrument.Description);
        _hints.Start();
    }

    private void Hint(string meterName, string name, string? description)
    {
        if (_catalog.IsNamespaceListed(meterName))
            return;

        var described = string.IsNullOrWhiteSpace(description)
            ? ""
            : $" ({description.TrimEnd('.')})";
        _log.Write(
            LogLevel.Warning,
            $"Metric '{name}' in namespace '{meterName}' is not exported{described}. Add the namespace to the Metrics setting to export it."
        );
    }

    private void StartExporters(Settings settings, PlatformInfo platform)
    {
        if (settings.Prometheus.Enabled)
            _exporters.Add(new PrometheusExporter(settings, platform, _catalog));
        if (settings.OpenTelemetry.Enabled)
            _exporters.Add(new OpenTelemetryExporter(settings, platform, _catalog));

        if (_exporters.Count == 0)
            _log.Write(LogLevel.Warning, "No exporter is enabled, metrics are not exported");

        foreach (var exporter in _exporters.ToArray())
        {
            try
            {
                exporter.Start();
                _log.Write(LogLevel.Info, $"Started {exporter.Name}");
            }
            catch (ExporterStartException e)
            {
                _log.Write(LogLevel.Error, e.Message);
                exporter.Dispose();
                _exporters.Remove(exporter);
            }
        }
    }

    private void AttachSamplers(IReadOnlyList<SamplerBase> samplers, GameScheduler scheduler)
    {
        var attached = new Dictionary<(string MeterName, string Name), SamplerBase>();
        foreach (var sampler in samplers)
        {
            var metric = sampler.Metric;
            if (!_catalog.IsExported(metric.MeterName, metric.Name))
                continue;

            if (attached.TryGetValue((metric.MeterName, metric.Name), out var first))
            {
                _log.Write(
                    LogLevel.Error,
                    $"Metric '{metric.Name}' in namespace '{metric.MeterName}' is already sampled by {first.GetType().Name}, {sampler.GetType().Name} is ignored"
                );
                continue;
            }

            attached.Add((metric.MeterName, metric.Name), sampler);
            _attachments.Add(sampler.Attach(MeterFor(metric.MeterName), scheduler));
        }
    }

    private Meter MeterFor(string meterName)
    {
        if (!_meters.TryGetValue(meterName, out var meter))
        {
            meter = new Meter(meterName);
            _meters.Add(meterName, meter);
        }

        return meter;
    }
}
