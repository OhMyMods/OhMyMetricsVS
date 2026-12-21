using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class SuspendDurationSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly ManualClock _clock = new();
    private readonly List<TimeSpan> _recorded = [];
    private SuspendServerDelegate? _suspend;
    private ResumeServerDelegate? _resume;

    public SuspendDurationSamplerTest()
    {
        _events
            .When(events => events.ServerSuspend += Arg.Any<SuspendServerDelegate>())
            .Do(call => _suspend += call.Arg<SuspendServerDelegate>());
        _events
            .When(events => events.ServerSuspend -= Arg.Any<SuspendServerDelegate>())
            .Do(call => _suspend -= call.Arg<SuspendServerDelegate>());
        _events
            .When(events => events.ServerResume += Arg.Any<ResumeServerDelegate>())
            .Do(call => _resume += call.Arg<ResumeServerDelegate>());
        _events
            .When(events => events.ServerResume -= Arg.Any<ResumeServerDelegate>())
            .Do(call => _resume -= call.Arg<ResumeServerDelegate>());
    }

    private SuspendDurationSampler CreateSampler()
    {
        var sampler = new SuspendDurationSampler(_events, _clock);
        sampler.Recorded += _recorded.AddRange;
        return sampler;
    }

    [Fact]
    public void Feeds_the_suspend_duration_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(ServerMetrics.SuspendDuration, sampler.Metric);
    }

    [Fact]
    public void Records_the_time_between_suspend_and_resume()
    {
        using var sampler = CreateSampler();

        _suspend!();
        _clock.Advance(TimeSpan.FromMilliseconds(120));
        _resume!();

        Assert.Equal([TimeSpan.FromMilliseconds(120)], _recorded);
    }

    [Fact]
    public void Measures_from_the_first_time_the_server_asks_to_suspend()
    {
        using var sampler = CreateSampler();

        _suspend!();
        _clock.Advance(TimeSpan.FromMilliseconds(10));
        _suspend!();
        _clock.Advance(TimeSpan.FromMilliseconds(10));
        _suspend!();
        _clock.Advance(TimeSpan.FromMilliseconds(100));
        _resume!();

        Assert.Equal([TimeSpan.FromMilliseconds(120)], _recorded);
    }

    [Fact]
    public void Records_every_suspend_when_the_server_resumes()
    {
        using var sampler = CreateSampler();

        _suspend!();
        _clock.Advance(TimeSpan.FromMilliseconds(120));
        _resume!();
        _clock.Advance(TimeSpan.FromSeconds(1));
        _suspend!();
        _clock.Advance(TimeSpan.FromSeconds(3));
        _resume!();

        Assert.Equal([TimeSpan.FromMilliseconds(120), TimeSpan.FromSeconds(3)], _recorded);
    }

    [Fact]
    public void Records_nothing_while_the_server_is_still_suspended()
    {
        using var sampler = CreateSampler();

        _suspend!();
        _clock.Advance(TimeSpan.FromSeconds(3));

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Ignores_a_resume_that_no_suspend_preceded()
    {
        using var sampler = CreateSampler();

        _suspend!();
        _clock.Advance(TimeSpan.FromMilliseconds(120));
        _resume!();
        _clock.Advance(TimeSpan.FromSeconds(3));
        _resume!();

        Assert.Equal([TimeSpan.FromMilliseconds(120)], _recorded);
    }

    [Fact]
    public void Never_makes_the_server_wait_to_suspend()
    {
        using var sampler = CreateSampler();

        Assert.Equal(EnumSuspendState.Ready, _suspend!());
        Assert.Equal(EnumSuspendState.Ready, _suspend!());
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_suspend);
        Assert.Null(_resume);
    }
}
