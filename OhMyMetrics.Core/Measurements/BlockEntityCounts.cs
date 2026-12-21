using System.Diagnostics.Metrics;
using System.Numerics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct BlockEntityCountKey(string Domain, string Code);

public readonly struct BlockEntityCounts(IReadOnlyDictionary<BlockEntityCountKey, long> counts)
    : IMeasurementGroup<long>,
        ISubtractionOperators<BlockEntityCounts, BlockEntityCounts, BlockEntityCounts>
{
    private static readonly IReadOnlyDictionary<BlockEntityCountKey, long> None =
        new Dictionary<BlockEntityCountKey, long>();

    private readonly IReadOnlyDictionary<BlockEntityCountKey, long>? _counts = counts;

    public IReadOnlyDictionary<BlockEntityCountKey, long> Counts => _counts ?? None;

    public static BlockEntityCounts operator -(BlockEntityCounts left, BlockEntityCounts right)
    {
        var difference = new Dictionary<BlockEntityCountKey, long>(left.Counts);
        foreach (var (key, count) in right.Counts)
            difference[key] = difference.GetValueOrDefault(key) - count;

        return new BlockEntityCounts(difference);
    }

    public Measurement<long>[] ToMeasurements() =>
        [
            .. Counts.Select(count => new Measurement<long>(
                count.Value,
                new(AttributeKeys.Domain, count.Key.Domain),
                new(AttributeKeys.BlockCode, count.Key.Code)
            )),
        ];
}
