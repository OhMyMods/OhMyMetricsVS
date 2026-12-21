using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Metrics;

public interface IEventMetric<T>
{
    Action<T> CreateEventWriter(Meter meter);
}
