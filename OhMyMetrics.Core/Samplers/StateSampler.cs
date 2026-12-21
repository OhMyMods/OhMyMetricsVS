using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Samplers;

public abstract class StateSampler<T> : SamplerBase
{
    private readonly IStateMetric<T> _metric;

    protected StateSampler(IStateMetric<T> metric)
        : base((MetricBase)metric) => _metric = metric;

    public abstract TimeSpan Interval { get; }

    public virtual TimeSpan Delay => TimeSpan.Zero;

    public abstract T Read();

    internal override IDisposable Attach(Meter meter, GameScheduler scheduler)
    {
        var write = _metric.CreateStateWriter(meter);
        return scheduler(Interval, () => write(Read()), Delay);
    }
}
