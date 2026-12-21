using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class ChunkQueueLengthSampler(IWorldManagerAPI worldManager)
    : StateSampler<long>(WorldMetrics.ChunkQueueLength)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(5);

    public override long Read() =>
        worldManager.CurrentGeneratingChunkCount * (worldManager.MapSizeY / worldManager.ChunkSize);
}
