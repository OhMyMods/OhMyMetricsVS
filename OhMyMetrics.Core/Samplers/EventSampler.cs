using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Samplers;

public abstract class EventSampler<T> : SamplerBase
{
    private sealed class Attachment(Action detach) : IDisposable
    {
        public void Dispose() => detach();
    }

    private readonly IEventMetric<T> _metric;

    protected EventSampler(IEventMetric<T> metric)
        : base((MetricBase)metric) => _metric = metric;

    public event Action<T>? Recorded;

    protected void Record(T sample) => Recorded?.Invoke(sample);

    internal override IDisposable Attach(Meter meter, GameScheduler scheduler)
    {
        var write = _metric.CreateEventWriter(meter);
        Recorded += write;
        return new Attachment(() => Recorded -= write);
    }
}
