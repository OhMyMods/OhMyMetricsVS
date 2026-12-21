using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Metrics;

public abstract class MetricBase(string meterName, string name, string unit, string description)
{
    public string MeterName { get; } = meterName;
    public string Name { get; } = name;
    public string Unit { get; } = unit;
    public string Description { get; } = description;
    public IReadOnlyList<string> Attributes { get; init; } = [];
    public string? DetailAttribute { get; init; }
    public Func<DetailedMonitoringSettings, bool>? Detailed { get; init; }

    public virtual IReadOnlyList<string>? ExportedAttributes(DetailedMonitoringSettings detailed) =>
        DetailAttribute is { } detail && Detailed?.Invoke(detailed) == true
            ? [.. Attributes, detail]
            : Attributes;
}
