using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Metrics;

public sealed class CounterMetric(string meterName, string name, string unit, string description)
    : MetricBase(meterName, name, unit, description),
        IEventMetric<long>
{
    public long? Initial { get; init; }

    public Action<long> CreateEventWriter(Meter meter)
    {
        var counter = meter.CreateCounter<long>(Name, Unit, Description);
        if (Initial is { } initial)
            counter.Add(initial);

        return value => counter.Add(value);
    }
}

public sealed class CounterMetric<TSample>(
    string meterName,
    string name,
    string unit,
    string description
) : MetricBase(meterName, name, unit, description), IStateMetric<TSample>, IEventMetric<TSample>
    where TSample : struct, IMeasurementGroup<long>
{
    public TSample? Initial { get; init; }

    public Action<TSample> CreateStateWriter(Meter meter)
    {
        var counter = meter.CreateCounter<long>(Name, Unit, Description);
        long[] reported = [];
        return sample =>
        {
            var measurements = sample.ToMeasurements();
            Array.Resize(ref reported, measurements.Length);
            for (var i = 0; i < measurements.Length; i++)
            {
                counter.Add(measurements[i].Value - reported[i], measurements[i].Tags);
                reported[i] = measurements[i].Value;
            }
        };
    }

    public Action<TSample> CreateEventWriter(Meter meter)
    {
        var counter = meter.CreateCounter<long>(Name, Unit, Description);
        Action<TSample> write = sample =>
        {
            foreach (var measurement in sample.ToMeasurements())
                counter.Add(measurement.Value, measurement.Tags);
        };
        if (Initial is { } initial)
            write(initial);

        return write;
    }
}
