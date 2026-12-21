using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Samplers;

namespace OhMyMetrics.Core.Tests.Samplers;

internal sealed class TestEventSampler<T>(IEventMetric<T> metric) : EventSampler<T>(metric)
{
    public void Raise(T sample) => Record(sample);
}
