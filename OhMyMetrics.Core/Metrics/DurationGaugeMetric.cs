using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Metrics;

public sealed class DurationGaugeMetric(string meterName, string name, string description)
    : MetricBase(meterName, name, "s", description),
        IStateMetric<TimeSpan>
{
    public Action<TimeSpan> CreateStateWriter(Meter meter)
    {
        var gauge = meter.CreateGauge<double>(Name, Unit, Description);
        return value => gauge.Record(value.TotalSeconds);
    }
}
