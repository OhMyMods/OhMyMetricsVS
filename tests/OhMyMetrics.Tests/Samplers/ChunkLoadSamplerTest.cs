using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ChunkLoadSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<long> _recorded = [];
    private ChunkColumnLoadedDelegate? _loaded;

    public ChunkLoadSamplerTest()
    {
        _events
            .When(events => events.ChunkColumnLoaded += Arg.Any<ChunkColumnLoadedDelegate>())
            .Do(call => _loaded += call.Arg<ChunkColumnLoadedDelegate>());
        _events
            .When(events => events.ChunkColumnLoaded -= Arg.Any<ChunkColumnLoadedDelegate>())
            .Do(call => _loaded -= call.Arg<ChunkColumnLoadedDelegate>());
    }

    private ChunkLoadSampler CreateSampler()
    {
        var sampler = new ChunkLoadSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private void LoadColumn(int chunks = 8) => _loaded!(new Vec2i(10, 20), new IWorldChunk[chunks]);

    [Fact]
    public void Feeds_the_chunk_loaded_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.ChunkLoaded, sampler.Metric);
    }

    [Fact]
    public void A_loaded_chunk_column_counts_as_its_chunks()
    {
        using var sampler = CreateSampler();

        LoadColumn(chunks: 8);

        Assert.Equal([8L], _recorded);
    }

    [Fact]
    public void Records_every_chunk_column_when_it_is_loaded()
    {
        using var sampler = CreateSampler();

        LoadColumn(chunks: 8);
        LoadColumn(chunks: 8);
        LoadColumn(chunks: 7);

        Assert.Equal([8L, 8L, 7L], _recorded);
    }

    [Fact]
    public void Records_nothing_until_a_chunk_column_is_loaded()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_loaded);
    }
}
