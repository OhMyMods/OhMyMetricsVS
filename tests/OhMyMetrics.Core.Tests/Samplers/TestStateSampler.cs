using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Samplers;

namespace OhMyMetrics.Core.Tests.Samplers;

internal sealed class TestStateSampler<T>(
    IStateMetric<T> metric,
    TimeSpan interval,
    Func<T> read,
    TimeSpan? delay = null
) : StateSampler<T>(metric)
{
    public override TimeSpan Interval => interval;

    public override TimeSpan Delay => delay ?? base.Delay;

    public override T Read() => read();
}
