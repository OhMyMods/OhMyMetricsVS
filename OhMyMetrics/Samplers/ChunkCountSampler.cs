using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Samplers;

internal sealed class ChunkCountSampler(IWorldAccessor world)
    : StateSampler<long>(WorldMetrics.ChunkCount)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(15);

    public override long Read() => world.LoadedChunkIndices.Length;
}
