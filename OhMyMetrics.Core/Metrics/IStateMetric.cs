using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Metrics;

public interface IStateMetric<T>
{
    Action<T> CreateStateWriter(Meter meter);
}
