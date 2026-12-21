using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class ChunkGenerationSampler : EventSampler<long>
{
    private readonly IServerEventAPI _events;
    private readonly IWorldManagerAPI _worldManager;

    public ChunkGenerationSampler(IServerEventAPI events, IWorldManagerAPI worldManager)
        : base(WorldMetrics.ChunkGenerated)
    {
        _events = events;
        _worldManager = worldManager;
        _events.ServerRunPhase(EnumServerRunPhase.WorldReady, OnWorldReady);
    }

    private void OnWorldReady()
    {
        var worldType = _worldManager.SaveGame.WorldType;
        if (_events.GetRegisteredWorldGenHandlers(worldType) is not null)
            _events.ChunkColumnGeneration(OnLastPass, EnumWorldGenPass.PreDone, worldType);
    }

    private void OnLastPass(IChunkColumnGenerateRequest request) => Record(request.Chunks.Length);
}
