using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Samplers;

public delegate IDisposable GameScheduler(
    TimeSpan interval,
    Action action,
    TimeSpan delay = default
);

public abstract class SamplerBase : IDisposable
{
    private protected SamplerBase(MetricBase metric) => Metric = metric;

    public MetricBase Metric { get; }

    internal abstract IDisposable Attach(Meter meter, GameScheduler scheduler);

    public virtual void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
