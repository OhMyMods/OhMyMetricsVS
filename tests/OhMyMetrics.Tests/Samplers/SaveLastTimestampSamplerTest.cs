using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class SaveLastTimestampSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly ManualClock _clock = new();
    private Action? _saved;

    public SaveLastTimestampSamplerTest()
    {
        _events
            .When(events => events.GameWorldSave += Arg.Any<Action>())
            .Do(call => _saved += call.Arg<Action>());
        _events
            .When(events => events.GameWorldSave -= Arg.Any<Action>())
            .Do(call => _saved -= call.Arg<Action>());
    }

    private SaveLastTimestampSampler CreateSampler() => new(_events, _clock);

    [Fact]
    public void Feeds_the_save_last_timestamp_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.SaveLastTimestamp, sampler.Metric);
    }

    [Fact]
    public void Samples_every_five_seconds()
    {
        using var sampler = CreateSampler();

        Assert.Equal(TimeSpan.FromSeconds(5), sampler.Interval);
    }

    [Fact]
    public void Reports_nothing_until_the_world_is_saved()
    {
        using var sampler = CreateSampler();

        Assert.Null(sampler.Read());
    }

    [Fact]
    public void Reports_the_time_of_the_save()
    {
        using var sampler = CreateSampler();
        var savedAt = _clock.GetUtcNow();

        _saved!();

        Assert.Equal(savedAt, sampler.Read());
    }

    [Fact]
    public void Keeps_reporting_the_time_of_the_save_while_time_passes()
    {
        using var sampler = CreateSampler();
        var savedAt = _clock.GetUtcNow();
        _saved!();

        _clock.Advance(TimeSpan.FromMinutes(10));

        Assert.Equal(savedAt, sampler.Read());
        Assert.Equal(savedAt, sampler.Read());
    }

    [Fact]
    public void Reports_the_time_of_the_latest_save()
    {
        using var sampler = CreateSampler();
        var firstSavedAt = _clock.GetUtcNow();
        _saved!();
        _clock.Advance(TimeSpan.FromMinutes(5));

        _saved!();

        Assert.Equal(firstSavedAt + TimeSpan.FromMinutes(5), sampler.Read());
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_saved);
    }
}
