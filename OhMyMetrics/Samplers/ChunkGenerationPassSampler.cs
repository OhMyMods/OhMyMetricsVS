using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class ChunkGenerationPassSampler : EventSampler<ChunkGenerationPasses>
{
    private readonly IServerEventAPI _events;
    private readonly IWorldManagerAPI _worldManager;

    public ChunkGenerationPassSampler(IServerEventAPI events, IWorldManagerAPI worldManager)
        : base(WorldMetrics.ChunkGenerationPasses)
    {
        _events = events;
        _worldManager = worldManager;
        _events.ServerRunPhase(EnumServerRunPhase.WorldReady, OnWorldReady);
    }

    private void OnWorldReady()
    {
        var worldType = _worldManager.SaveGame.WorldType;
        if (_events.GetRegisteredWorldGenHandlers(worldType) is null)
            return;

        _events.ChunkColumnGeneration(
            request => Record(new ChunkGenerationPasses(Terrain: request.Chunks.Length)),
            EnumWorldGenPass.Terrain,
            worldType
        );
        _events.ChunkColumnGeneration(
            request => Record(new ChunkGenerationPasses(TerrainFeatures: request.Chunks.Length)),
            EnumWorldGenPass.TerrainFeatures,
            worldType
        );
        _events.ChunkColumnGeneration(
            request => Record(new ChunkGenerationPasses(Vegetation: request.Chunks.Length)),
            EnumWorldGenPass.Vegetation,
            worldType
        );
        _events.ChunkColumnGeneration(
            request =>
                Record(new ChunkGenerationPasses(NeighbourSunLightFlood: request.Chunks.Length)),
            EnumWorldGenPass.NeighbourSunLightFlood,
            worldType
        );
        _events.ChunkColumnGeneration(
            request => Record(new ChunkGenerationPasses(PreDone: request.Chunks.Length)),
            EnumWorldGenPass.PreDone,
            worldType
        );
    }
}
