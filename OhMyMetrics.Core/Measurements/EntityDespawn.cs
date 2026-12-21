using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct EntityDespawn(string Domain, string Kind, string Reason, string Code)
    : IMeasurementGroup<long>
{
    public Measurement<long>[] ToMeasurements() =>
        [
            new(
                1,
                new(AttributeKeys.Domain, Domain),
                new(AttributeKeys.EntityKind, Kind),
                new(AttributeKeys.DespawnReason, Reason),
                new(AttributeKeys.EntityCode, Code)
            ),
        ];
}
