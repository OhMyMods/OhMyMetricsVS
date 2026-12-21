using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Metrics;

public sealed class DurationHistogramMetric(string meterName, string name, string description)
    : MetricBase(meterName, name, "s", description),
        IStateMetric<IReadOnlyList<TimeSpan>>,
        IEventMetric<IReadOnlyList<TimeSpan>>
{
    public required IReadOnlyList<double> Buckets { get; init; }

    public Action<IReadOnlyList<TimeSpan>> CreateStateWriter(Meter meter) => CreateWriter(meter);

    public Action<IReadOnlyList<TimeSpan>> CreateEventWriter(Meter meter) => CreateWriter(meter);

    private Action<IReadOnlyList<TimeSpan>> CreateWriter(Meter meter)
    {
        var histogram = meter.CreateHistogram(
            Name,
            Unit,
            Description,
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = Buckets }
        );
        return durations =>
        {
            foreach (var duration in durations)
                histogram.Record(duration.TotalSeconds);
        };
    }
}
