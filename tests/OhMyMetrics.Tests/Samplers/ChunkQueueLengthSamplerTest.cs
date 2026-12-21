using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ChunkQueueLengthSamplerTest
{
    [Fact]
    public void Feeds_the_chunk_queue_length_metric()
    {
        Assert.Same(WorldMetrics.ChunkQueueLength, new ChunkQueueLengthSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_five_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), new ChunkQueueLengthSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_queued_chunk_columns_as_chunks()
    {
        var sampler = new ChunkQueueLengthSampler(WorldManager(queuedColumns: 3, mapSizeY: 256));

        Assert.Equal(24, sampler.Read());
    }

    [Fact]
    public void Counts_only_the_whole_chunks_of_a_column()
    {
        var sampler = new ChunkQueueLengthSampler(WorldManager(queuedColumns: 3, mapSizeY: 250));

        Assert.Equal(21, sampler.Read());
    }

    [Fact]
    public void Reports_zero_when_the_queue_has_emptied()
    {
        var worldManager = WorldManager(queuedColumns: 3, mapSizeY: 256);
        var sampler = new ChunkQueueLengthSampler(worldManager);
        sampler.Read();
        worldManager.CurrentGeneratingChunkCount.Returns(0);

        Assert.Equal(0, sampler.Read());
    }

    private static IWorldManagerAPI WorldManager(int queuedColumns, int mapSizeY)
    {
        var worldManager = Substitute.For<IWorldManagerAPI>();
        worldManager.CurrentGeneratingChunkCount.Returns(queuedColumns);
        worldManager.MapSizeY.Returns(mapSizeY);
        worldManager.ChunkSize.Returns(32);
        return worldManager;
    }
}
