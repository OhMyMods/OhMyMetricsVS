using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class ChunkUnloadSampler : EventSampler<long>
{
    private readonly IServerEventAPI _events;
    private readonly IWorldManagerAPI _worldManager;

    public ChunkUnloadSampler(IServerEventAPI events, IWorldManagerAPI worldManager)
        : base(WorldMetrics.ChunkUnloaded)
    {
        _events = events;
        _worldManager = worldManager;
        _events.ChunkColumnUnloaded += OnColumnUnloaded;
    }

    public override void Dispose()
    {
        _events.ChunkColumnUnloaded -= OnColumnUnloaded;
        base.Dispose();
    }

    private void OnColumnUnloaded(Vec3i chunkCoord)
    {
        if (chunkCoord.Y == 0)
            Record(_worldManager.MapSizeY / _worldManager.ChunkSize);
    }
}
