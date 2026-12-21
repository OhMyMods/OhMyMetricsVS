using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Samplers;

internal sealed class BlockEntityCountSampler(IWorldAccessor world)
    : StateSampler<BlockEntityCounts>(WorldMetrics.BlockEntityCount)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(30);

    public override TimeSpan Delay => TimeSpan.FromSeconds(10);

    public override BlockEntityCounts Read()
    {
        var counts = new Dictionary<BlockEntityCountKey, long>();
        foreach (var chunkIndex in world.LoadedChunkIndices)
        {
            if (world.BlockAccessor.GetChunk(chunkIndex) is not { } chunk)
                continue;

            foreach (var blockEntity in chunk.BlockEntities.Values)
            {
                if (blockEntity.Block?.Code is not { } code)
                    continue;

                var key = new BlockEntityCountKey(code.Domain, code.ToString());
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }
        }

        return new BlockEntityCounts(counts);
    }
}
