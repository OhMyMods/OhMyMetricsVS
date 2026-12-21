using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class ChunkLoadSampler : EventSampler<long>
{
    private readonly IServerEventAPI _events;

    public ChunkLoadSampler(IServerEventAPI events)
        : base(WorldMetrics.ChunkLoaded)
    {
        _events = events;
        _events.ChunkColumnLoaded += OnColumnLoaded;
    }

    public override void Dispose()
    {
        _events.ChunkColumnLoaded -= OnColumnLoaded;
        base.Dispose();
    }

    private void OnColumnLoaded(Vec2i chunkCoord, IWorldChunk[] chunks) => Record(chunks.Length);
}
