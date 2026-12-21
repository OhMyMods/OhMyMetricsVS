using System.Diagnostics.Metrics;
using System.Numerics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct EntityCountKey(string Domain, string Kind, string Code);

public readonly struct EntityCounts(IReadOnlyDictionary<EntityCountKey, long> counts)
    : IMeasurementGroup<long>,
        ISubtractionOperators<EntityCounts, EntityCounts, EntityCounts>
{
    private static readonly IReadOnlyDictionary<EntityCountKey, long> None =
        new Dictionary<EntityCountKey, long>();

    private readonly IReadOnlyDictionary<EntityCountKey, long>? _counts = counts;

    public IReadOnlyDictionary<EntityCountKey, long> Counts => _counts ?? None;

    public static EntityCounts operator -(EntityCounts left, EntityCounts right)
    {
        var difference = new Dictionary<EntityCountKey, long>(left.Counts);
        foreach (var (key, count) in right.Counts)
            difference[key] = difference.GetValueOrDefault(key) - count;

        return new EntityCounts(difference);
    }

    public Measurement<long>[] ToMeasurements() =>
        [
            .. Counts.Select(count => new Measurement<long>(
                count.Value,
                new(AttributeKeys.Domain, count.Key.Domain),
                new(AttributeKeys.EntityKind, count.Key.Kind),
                new(AttributeKeys.EntityCode, count.Key.Code)
            )),
        ];
}
