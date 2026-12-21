using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Catalog;

internal sealed class MetricCatalog
{
    private sealed record NamespaceFilter(Glob Namespace, Glob[] Include, Glob[] Exclude);

    private readonly NamespaceFilter[] _filters;
    private readonly Dictionary<(string MeterName, string Name), MetricBase> _metrics = new();

    public MetricCatalog(Settings settings, IEnumerable<MetricBase> metrics)
    {
        _filters =
        [
            .. settings.Metrics.Select(ns => new NamespaceFilter(
                new Glob(ns.Namespace),
                [.. ns.Include.Select(pattern => new Glob(pattern))],
                [.. ns.Exclude.Select(pattern => new Glob(pattern))]
            )),
        ];
        Namespaces = [.. _filters.Select(filter => filter.Namespace.Pattern)];

        foreach (var metric in metrics)
            _metrics.TryAdd((metric.MeterName, metric.Name), metric);
    }

    public IReadOnlyList<string> Namespaces { get; }

    public bool IsNamespaceListed(string meterName) => FilterFor(meterName) is not null;

    public bool IsExported(string meterName, string instrumentName) =>
        FilterFor(meterName) is { } filter
        && filter.Include.Any(glob => glob.IsMatch(instrumentName))
        && !filter.Exclude.Any(glob => glob.IsMatch(instrumentName));

    public MetricBase? Find(Instrument instrument)
    {
        if (!IsExported(instrument.Meter.Name, instrument.Name))
            return null;

        return _metrics.GetValueOrDefault((instrument.Meter.Name, instrument.Name))
            ?? new ExternalMetric(instrument);
    }

    private NamespaceFilter? FilterFor(string meterName) =>
        Glob.FindHighestPriority(_filters, meterName, filter => filter.Namespace);
}
