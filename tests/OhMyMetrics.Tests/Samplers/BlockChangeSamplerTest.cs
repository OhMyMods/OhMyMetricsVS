using NSubstitute;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class BlockChangeSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<BlockChanges> _recorded = [];
    private BlockPlacedDelegate? _placed;
    private BlockBrokenDelegate? _broken;

    public BlockChangeSamplerTest()
    {
        _events
            .When(events => events.DidPlaceBlock += Arg.Any<BlockPlacedDelegate>())
            .Do(call => _placed += call.Arg<BlockPlacedDelegate>());
        _events
            .When(events => events.DidPlaceBlock -= Arg.Any<BlockPlacedDelegate>())
            .Do(call => _placed -= call.Arg<BlockPlacedDelegate>());
        _events
            .When(events => events.DidBreakBlock += Arg.Any<BlockBrokenDelegate>())
            .Do(call => _broken += call.Arg<BlockBrokenDelegate>());
        _events
            .When(events => events.DidBreakBlock -= Arg.Any<BlockBrokenDelegate>())
            .Do(call => _broken -= call.Arg<BlockBrokenDelegate>());
    }

    private BlockChangeSampler CreateSampler()
    {
        var sampler = new BlockChangeSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private void Place() => _placed!(null!, 0, new BlockSelection(), null!);

    private void Break() => _broken!(null!, 0, new BlockSelection());

    [Fact]
    public void Feeds_the_block_changes_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.BlockChanges, sampler.Metric);
    }

    [Fact]
    public void A_placed_block_counts_as_one_place()
    {
        using var sampler = CreateSampler();

        Place();

        Assert.Equal([new BlockChanges(Placed: 1)], _recorded);
    }

    [Fact]
    public void A_broken_block_counts_as_one_break()
    {
        using var sampler = CreateSampler();

        Break();

        Assert.Equal([new BlockChanges(Broken: 1)], _recorded);
    }

    [Fact]
    public void Records_every_change_when_it_happens()
    {
        using var sampler = CreateSampler();

        Place();
        Break();
        Place();

        Assert.Equal(
            [new BlockChanges(Placed: 1), new BlockChanges(Broken: 1), new BlockChanges(Placed: 1)],
            _recorded
        );
    }

    [Fact]
    public void Records_nothing_until_a_block_is_changed()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_placed);
        Assert.Null(_broken);
    }
}
