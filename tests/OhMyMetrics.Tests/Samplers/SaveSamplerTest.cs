using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class SaveSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<long> _recorded = [];
    private Action? _saved;

    public SaveSamplerTest()
    {
        _events
            .When(events => events.GameWorldSave += Arg.Any<Action>())
            .Do(call => _saved += call.Arg<Action>());
        _events
            .When(events => events.GameWorldSave -= Arg.Any<Action>())
            .Do(call => _saved -= call.Arg<Action>());
    }

    private SaveSampler CreateSampler()
    {
        var sampler = new SaveSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    [Fact]
    public void Feeds_the_saves_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.Saves, sampler.Metric);
    }

    [Fact]
    public void A_save_counts_as_one()
    {
        using var sampler = CreateSampler();

        _saved!();

        Assert.Equal([1L], _recorded);
    }

    [Fact]
    public void Records_every_save_when_it_happens()
    {
        using var sampler = CreateSampler();

        _saved!();
        _saved!();
        _saved!();

        Assert.Equal([1L, 1L, 1L], _recorded);
    }

    [Fact]
    public void Records_nothing_until_the_world_is_saved()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_saved);
    }
}
