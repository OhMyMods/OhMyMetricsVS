using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Measurements;

public interface IMeasurementGroup<T>
    where T : struct
{
    Measurement<T>[] ToMeasurements();
}
