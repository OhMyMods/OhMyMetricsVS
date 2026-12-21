using System.Runtime.CompilerServices;
using NSubstitute;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace OhMyMetrics.Tests.Samplers;

public sealed class BlockEntityCountSamplerTest
{
    private sealed class TestBlockEntity : BlockEntity;

    private readonly IWorldAccessor _world = Substitute.For<IWorldAccessor>();
    private readonly List<long> _loadedChunks = [];
    private int _placed;

    public BlockEntityCountSamplerTest() =>
        _world.LoadedChunkIndices.Returns(_ => _loadedChunks.ToArray());

    private Dictionary<BlockPos, BlockEntity> LoadChunk(long chunkIndex)
    {
        var chunk = Substitute.For<IWorldChunk>();
        var blockEntities = new Dictionary<BlockPos, BlockEntity>();
        chunk.BlockEntities.Returns(blockEntities);
        _world.BlockAccessor.GetChunk(chunkIndex).Returns(chunk);
        _loadedChunks.Add(chunkIndex);
        return blockEntities;
    }

    private void Place(Dictionary<BlockPos, BlockEntity> chunk, string? blockCode)
    {
        var blockEntity = (BlockEntity)
            RuntimeHelpers.GetUninitializedObject(typeof(TestBlockEntity));
        if (blockCode is not null)
        {
            var block = (Block)RuntimeHelpers.GetUninitializedObject(typeof(Block));
            block.Code = new AssetLocation(blockCode);
            blockEntity.Block = block;
        }

        chunk[new BlockPos(_placed++, 0, 0, 0)] = blockEntity;
    }

    [Fact]
    public void Feeds_the_block_entity_count_metric()
    {
        Assert.Same(WorldMetrics.BlockEntityCount, new BlockEntityCountSampler(_world).Metric);
    }

    [Fact]
    public void Samples_every_thirty_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(30), new BlockEntityCountSampler(_world).Interval);
    }

    [Fact]
    public void Samples_ten_seconds_after_the_entity_count()
    {
        Assert.Equal(TimeSpan.FromSeconds(10), new BlockEntityCountSampler(_world).Delay);
    }

    [Fact]
    public void Counts_nothing_when_no_chunk_is_loaded()
    {
        var sampler = new BlockEntityCountSampler(_world);

        Assert.Empty(sampler.Read().Counts);
    }

    [Fact]
    public void Counts_the_block_entities_of_every_loaded_chunk_by_domain_and_block_code()
    {
        var first = LoadChunk(1);
        Place(first, "game:chest-east");
        Place(first, "game:farmland-dry-medium");
        Place(first, "game:farmland-dry-medium");
        var second = LoadChunk(2);
        Place(second, "game:chest-east");
        Place(second, "coolmod:machine");
        LoadChunk(3);
        var sampler = new BlockEntityCountSampler(_world);

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long>
            {
                [new("game", "game:chest-east")] = 2,
                [new("game", "game:farmland-dry-medium")] = 2,
                [new("coolmod", "coolmod:machine")] = 1,
            },
            sampler.Read().Counts
        );
    }

    [Fact]
    public void A_chunk_that_is_no_longer_loaded_is_skipped()
    {
        Place(LoadChunk(1), "game:chest-east");
        _loadedChunks.Add(2);
        _world.BlockAccessor.GetChunk(2).Returns((IWorldChunk?)null);
        var sampler = new BlockEntityCountSampler(_world);

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long> { [new("game", "game:chest-east")] = 1 },
            sampler.Read().Counts
        );
    }

    [Fact]
    public void A_block_entity_without_a_block_is_not_counted()
    {
        var chunk = LoadChunk(1);
        Place(chunk, blockCode: null);
        Place(chunk, "game:chest-east");
        var sampler = new BlockEntityCountSampler(_world);

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long> { [new("game", "game:chest-east")] = 1 },
            sampler.Read().Counts
        );
    }

    [Fact]
    public void Counts_what_is_loaded_at_the_time_of_each_reading()
    {
        var chunk = LoadChunk(1);
        Place(chunk, "game:chest-east");
        var sampler = new BlockEntityCountSampler(_world);
        sampler.Read();

        chunk.Clear();

        Assert.Empty(sampler.Read().Counts);
    }
}
