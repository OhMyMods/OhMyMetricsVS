using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests.Samplers;

public sealed class ChunkCountSamplerTest
{
    [Fact]
    public void Feeds_the_chunk_count_metric()
    {
        Assert.Same(WorldMetrics.ChunkCount, new ChunkCountSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_fifteen_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(15), new ChunkCountSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_number_of_loaded_chunks()
    {
        var world = Substitute.For<IWorldAccessor>();
        world.LoadedChunkIndices.Returns(new long[4]);
        var sampler = new ChunkCountSampler(world);

        Assert.Equal(4, sampler.Read());
    }
}
