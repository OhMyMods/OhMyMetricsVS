using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ChunkGenerationSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly IWorldManagerAPI _worldManager = Substitute.For<IWorldManagerAPI>();
    private readonly List<long> _recorded = [];
    private Action? _worldReady;
    private ChunkColumnGenerationDelegate? _lastPass;

    public ChunkGenerationSamplerTest()
    {
        _events
            .When(events => events.ServerRunPhase(EnumServerRunPhase.WorldReady, Arg.Any<Action>()))
            .Do(call => _worldReady += call.Arg<Action>());
        _events
            .When(events =>
                events.ChunkColumnGeneration(
                    Arg.Any<ChunkColumnGenerationDelegate>(),
                    EnumWorldGenPass.PreDone,
                    "standard"
                )
            )
            .Do(call => _lastPass += call.Arg<ChunkColumnGenerationDelegate>());
        _worldManager.SaveGame.WorldType.Returns("standard");
    }

    private ChunkGenerationSampler CreateSampler()
    {
        var sampler = new ChunkGenerationSampler(_events, _worldManager);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private void GenerateColumn(int chunks = 8)
    {
        var request = Substitute.For<IChunkColumnGenerateRequest>();
        request.Chunks.Returns(new IServerChunk[chunks]);
        _lastPass!(request);
    }

    [Fact]
    public void Feeds_the_chunk_generated_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.ChunkGenerated, sampler.Metric);
    }

    [Fact]
    public void Does_not_listen_to_the_world_generator_before_the_world_is_ready()
    {
        using var sampler = CreateSampler();

        _events.DidNotReceiveWithAnyArgs().ChunkColumnGeneration(default!, default, default!);
    }

    [Fact]
    public void Listens_to_the_last_generation_pass_of_the_savegames_world_generator()
    {
        _worldManager.SaveGame.WorldType.Returns("superflat");
        using var sampler = CreateSampler();

        _worldReady!();

        _events
            .Received(1)
            .ChunkColumnGeneration(
                Arg.Any<ChunkColumnGenerationDelegate>(),
                EnumWorldGenPass.PreDone,
                "superflat"
            );
    }

    [Fact]
    public void Does_not_listen_when_the_savegame_has_no_world_generator()
    {
        _events.GetRegisteredWorldGenHandlers("standard").Returns((IWorldGenHandler?)null);
        using var sampler = CreateSampler();

        _worldReady!();

        _events.DidNotReceiveWithAnyArgs().ChunkColumnGeneration(default!, default, default!);
    }

    [Fact]
    public void A_generated_chunk_column_counts_as_its_chunks()
    {
        using var sampler = CreateSampler();
        _worldReady!();

        GenerateColumn(chunks: 8);

        Assert.Equal([8L], _recorded);
    }

    [Fact]
    public void Records_every_chunk_column_when_it_is_generated()
    {
        using var sampler = CreateSampler();
        _worldReady!();

        GenerateColumn(chunks: 8);
        GenerateColumn(chunks: 8);
        GenerateColumn(chunks: 7);

        Assert.Equal([8L, 8L, 7L], _recorded);
    }

    [Fact]
    public void Records_nothing_until_a_chunk_column_is_generated()
    {
        using var sampler = CreateSampler();

        _worldReady!();

        Assert.Empty(_recorded);
    }
}
