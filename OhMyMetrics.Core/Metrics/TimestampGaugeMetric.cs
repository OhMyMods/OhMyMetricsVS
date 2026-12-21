using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Metrics;

public sealed class TimestampGaugeMetric(string meterName, string name, string description)
    : MetricBase(meterName, name, "s", description),
        IStateMetric<DateTimeOffset?>
{
    public Action<DateTimeOffset?> CreateStateWriter(Meter meter)
    {
        var gauge = meter.CreateGauge<double>(Name, Unit, Description);
        return value =>
        {
            if (value is { } timestamp)
                gauge.Record((timestamp - DateTimeOffset.UnixEpoch).TotalSeconds);
        };
    }
}
