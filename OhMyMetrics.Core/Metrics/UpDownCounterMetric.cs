using System.Diagnostics.Metrics;
using System.Numerics;
using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Metrics;

public sealed class UpDownCounterMetric(
    string meterName,
    string name,
    string unit,
    string description
) : MetricBase(meterName, name, unit, description), IStateMetric<long>
{
    public Action<long> CreateStateWriter(Meter meter)
    {
        var counter = meter.CreateUpDownCounter<long>(Name, Unit, Description);
        long reported = 0;
        return value =>
        {
            counter.Add(value - reported);
            reported = value;
        };
    }
}

public sealed class UpDownCounterMetric<TSample>(
    string meterName,
    string name,
    string unit,
    string description
) : MetricBase(meterName, name, unit, description), IStateMetric<TSample>
    where TSample : struct,
        IMeasurementGroup<long>,
        ISubtractionOperators<TSample, TSample, TSample>
{
    public Action<TSample> CreateStateWriter(Meter meter)
    {
        var counter = meter.CreateUpDownCounter<long>(Name, Unit, Description);
        TSample reported = default;
        return sample =>
        {
            foreach (var measurement in (sample - reported).ToMeasurements())
                counter.Add(measurement.Value, measurement.Tags);

            reported = sample;
        };
    }
}
