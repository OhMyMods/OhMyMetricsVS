using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Metrics;

internal sealed class ExternalMetric(Instrument instrument)
    : MetricBase(
        instrument.Meter.Name,
        instrument.Name,
        instrument.Unit ?? "",
        instrument.Description ?? ""
    )
{
    public override IReadOnlyList<string>? ExportedAttributes(
        DetailedMonitoringSettings detailed
    ) => null;
}
