using NSubstitute;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ChunkGenerationPassSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly IWorldManagerAPI _worldManager = Substitute.For<IWorldManagerAPI>();
    private readonly List<ChunkGenerationPasses> _recorded = [];
    private readonly Dictionary<EnumWorldGenPass, ChunkColumnGenerationDelegate> _passes = new();
    private readonly List<string> _worldTypes = [];
    private Action? _worldReady;

    public ChunkGenerationPassSamplerTest()
    {
        _events
            .When(events => events.ServerRunPhase(EnumServerRunPhase.WorldReady, Arg.Any<Action>()))
            .Do(call => _worldReady += call.Arg<Action>());
        _events
            .When(events =>
                events.ChunkColumnGeneration(
                    Arg.Any<ChunkColumnGenerationDelegate>(),
                    Arg.Any<EnumWorldGenPass>(),
                    Arg.Any<string>()
                )
            )
            .Do(call =>
            {
                _passes.Add(
                    call.Arg<EnumWorldGenPass>(),
                    call.Arg<ChunkColumnGenerationDelegate>()
                );
                _worldTypes.Add(call.Arg<string>());
            });
        _worldManager.SaveGame.WorldType.Returns("standard");
    }

    private ChunkGenerationPassSampler CreateSampler()
    {
        var sampler = new ChunkGenerationPassSampler(_events, _worldManager);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private void Complete(EnumWorldGenPass pass, int chunks = 8)
    {
        var request = Substitute.For<IChunkColumnGenerateRequest>();
        request.Chunks.Returns(new IServerChunk[chunks]);
        _passes[pass](request);
    }

    [Fact]
    public void Feeds_the_chunk_generation_passes_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.ChunkGenerationPasses, sampler.Metric);
    }

    [Fact]
    public void Does_not_listen_to_the_world_generator_before_the_world_is_ready()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_passes);
    }

    [Fact]
    public void Listens_to_every_generation_pass_of_the_savegames_world_generator()
    {
        _worldManager.SaveGame.WorldType.Returns("superflat");
        using var sampler = CreateSampler();

        _worldReady!();

        Assert.Equal(
            [
                EnumWorldGenPass.Terrain,
                EnumWorldGenPass.TerrainFeatures,
                EnumWorldGenPass.Vegetation,
                EnumWorldGenPass.NeighbourSunLightFlood,
                EnumWorldGenPass.PreDone,
            ],
            _passes.Keys.Order()
        );
        Assert.All(_worldTypes, worldType => Assert.Equal("superflat", worldType));
    }

    [Fact]
    public void Does_not_listen_when_the_savegame_has_no_world_generator()
    {
        _events.GetRegisteredWorldGenHandlers("standard").Returns((IWorldGenHandler?)null);
        using var sampler = CreateSampler();

        _worldReady!();

        Assert.Empty(_passes);
    }

    [Fact]
    public void A_completed_pass_counts_the_chunks_of_the_column_for_that_pass()
    {
        using var sampler = CreateSampler();
        _worldReady!();

        Complete(EnumWorldGenPass.Terrain);
        Complete(EnumWorldGenPass.TerrainFeatures);
        Complete(EnumWorldGenPass.Vegetation);
        Complete(EnumWorldGenPass.NeighbourSunLightFlood);
        Complete(EnumWorldGenPass.PreDone);

        Assert.Equal(
            [
                new ChunkGenerationPasses(Terrain: 8),
                new ChunkGenerationPasses(TerrainFeatures: 8),
                new ChunkGenerationPasses(Vegetation: 8),
                new ChunkGenerationPasses(NeighbourSunLightFlood: 8),
                new ChunkGenerationPasses(PreDone: 8),
            ],
            _recorded
        );
    }

    [Fact]
    public void Records_every_pass_when_it_completes()
    {
        using var sampler = CreateSampler();
        _worldReady!();

        Complete(EnumWorldGenPass.Terrain, chunks: 8);
        Complete(EnumWorldGenPass.Terrain, chunks: 8);
        Complete(EnumWorldGenPass.TerrainFeatures, chunks: 7);

        Assert.Equal(
            [
                new ChunkGenerationPasses(Terrain: 8),
                new ChunkGenerationPasses(Terrain: 8),
                new ChunkGenerationPasses(TerrainFeatures: 7),
            ],
            _recorded
        );
    }

    [Fact]
    public void Records_nothing_until_a_pass_completes()
    {
        using var sampler = CreateSampler();

        _worldReady!();

        Assert.Empty(_recorded);
    }
}
