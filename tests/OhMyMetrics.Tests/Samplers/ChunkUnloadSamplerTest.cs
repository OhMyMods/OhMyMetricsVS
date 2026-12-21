using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ChunkUnloadSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly IWorldManagerAPI _worldManager = Substitute.For<IWorldManagerAPI>();
    private readonly List<long> _recorded = [];
    private ChunkColumnUnloadDelegate? _unloaded;

    public ChunkUnloadSamplerTest()
    {
        _events
            .When(events => events.ChunkColumnUnloaded += Arg.Any<ChunkColumnUnloadDelegate>())
            .Do(call => _unloaded += call.Arg<ChunkColumnUnloadDelegate>());
        _events
            .When(events => events.ChunkColumnUnloaded -= Arg.Any<ChunkColumnUnloadDelegate>())
            .Do(call => _unloaded -= call.Arg<ChunkColumnUnloadDelegate>());
        _worldManager.MapSizeY.Returns(256);
        _worldManager.ChunkSize.Returns(32);
    }

    private ChunkUnloadSampler CreateSampler()
    {
        var sampler = new ChunkUnloadSampler(_events, _worldManager);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    [Fact]
    public void Feeds_the_chunk_unloaded_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.ChunkUnloaded, sampler.Metric);
    }

    [Fact]
    public void An_unloaded_chunk_column_counts_as_its_chunks()
    {
        using var sampler = CreateSampler();

        _unloaded!(new Vec3i(10, 0, 20));

        Assert.Equal([8L], _recorded);
    }

    [Fact]
    public void Counts_only_the_whole_chunks_of_a_column()
    {
        _worldManager.MapSizeY.Returns(250);
        using var sampler = CreateSampler();

        _unloaded!(new Vec3i(10, 0, 20));

        Assert.Equal([7L], _recorded);
    }

    [Fact]
    public void Counts_a_column_once_when_the_server_reports_each_of_its_chunks()
    {
        using var sampler = CreateSampler();

        for (var y = 0; y < 8; y++)
            _unloaded!(new Vec3i(10, y, 20));

        Assert.Equal([8L], _recorded);
    }

    [Fact]
    public void Ignores_chunks_of_other_dimensions()
    {
        using var sampler = CreateSampler();

        _unloaded!(new Vec3i(10, 1024, 20));

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Records_every_chunk_column_when_it_is_unloaded()
    {
        using var sampler = CreateSampler();

        _unloaded!(new Vec3i(10, 0, 20));
        _unloaded!(new Vec3i(11, 0, 20));
        _unloaded!(new Vec3i(10, 0, 21));

        Assert.Equal([8L, 8L, 8L], _recorded);
    }

    [Fact]
    public void Records_nothing_until_a_chunk_column_is_unloaded()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_unloaded);
    }
}
