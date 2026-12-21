using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct PlayerDeath(string Source) : IMeasurementGroup<long>
{
    public Measurement<long>[] ToMeasurements() =>
        [new(1, new KeyValuePair<string, object?>(AttributeKeys.DamageSource, Source))];
}
