using NSubstitute;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests;

public sealed class TickSchedulerTest
{
    private readonly IEventAPI _events = Substitute.For<IEventAPI>();
    private readonly Queue<Action> _mainThreadTasks = new();
    private readonly List<string> _taskCodes = [];
    private Action<float>? _tickListener;
    private int _runs;

    public TickSchedulerTest()
    {
        _events.EnqueueMainThreadTask(
            Arg.Do<Action>(_mainThreadTasks.Enqueue),
            Arg.Do<string>(_taskCodes.Add)
        );
        _events
            .RegisterGameTickListener(
                Arg.Do<Action<float>>(listener => _tickListener = listener),
                Arg.Any<int>(),
                Arg.Any<int>()
            )
            .Returns(42);
    }

    private IDisposable Schedule(TimeSpan interval, TimeSpan delay = default) =>
        new TickScheduler(_events, "ohmymetrics").Schedule(interval, () => _runs++, delay);

    private void RunMainThreadTasks()
    {
        while (_mainThreadTasks.TryDequeue(out var task))
            task();
    }

    [Fact]
    public void Scheduling_touches_nothing_but_the_main_thread_queue()
    {
        Schedule(TimeSpan.FromSeconds(5));

        Assert.Single(_mainThreadTasks);
        Assert.Equal(["ohmymetrics-sampling"], _taskCodes);
        Assert.Equal(0, _runs);
        _events.DidNotReceiveWithAnyArgs().RegisterGameTickListener(default!, default, default);
    }

    [Fact]
    public void The_action_runs_once_right_away_on_the_main_thread()
    {
        Schedule(TimeSpan.FromSeconds(5));

        RunMainThreadTasks();

        Assert.Equal(1, _runs);
    }

    [Fact]
    public void The_tick_listener_is_registered_on_the_main_thread_at_the_interval()
    {
        Schedule(TimeSpan.FromSeconds(5));

        RunMainThreadTasks();

        _events
            .Received(1)
            .RegisterGameTickListener(Arg.Any<Action<float>>(), 5000, Arg.Any<int>());
    }

    [Fact]
    public void The_tick_listener_is_registered_without_an_offset_by_default()
    {
        Schedule(TimeSpan.FromSeconds(5));

        RunMainThreadTasks();

        _events.Received(1).RegisterGameTickListener(Arg.Any<Action<float>>(), 5000, 0);
    }

    [Fact]
    public void A_delay_becomes_the_initial_offset_of_the_tick_listener()
    {
        Schedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(10));

        RunMainThreadTasks();

        _events.Received(1).RegisterGameTickListener(Arg.Any<Action<float>>(), 30_000, 10_000);
    }

    [Fact]
    public void A_delayed_action_still_runs_once_right_away()
    {
        Schedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(10));

        RunMainThreadTasks();

        Assert.Equal(1, _runs);
    }

    [Fact]
    public void Every_tick_of_the_listener_runs_the_action()
    {
        Schedule(TimeSpan.FromSeconds(5));
        RunMainThreadTasks();

        _tickListener!(0.05f);
        _tickListener!(0.05f);

        Assert.Equal(3, _runs);
    }

    [Fact]
    public void Disposing_touches_nothing_but_the_main_thread_queue()
    {
        var registration = Schedule(TimeSpan.FromSeconds(5));
        RunMainThreadTasks();

        registration.Dispose();

        Assert.Single(_mainThreadTasks);
        _events.DidNotReceiveWithAnyArgs().UnregisterGameTickListener(default);
    }

    [Fact]
    public void Disposing_unregisters_the_tick_listener_on_the_main_thread()
    {
        var registration = Schedule(TimeSpan.FromSeconds(5));
        RunMainThreadTasks();
        registration.Dispose();

        RunMainThreadTasks();

        _events.Received(1).UnregisterGameTickListener(42);
    }

    [Fact]
    public void Disposing_twice_unregisters_once()
    {
        var registration = Schedule(TimeSpan.FromSeconds(5));
        RunMainThreadTasks();

        registration.Dispose();
        registration.Dispose();
        RunMainThreadTasks();

        _events.Received(1).UnregisterGameTickListener(42);
    }

    [Fact]
    public void A_registration_disposed_before_the_main_thread_got_to_it_ends_up_unregistered()
    {
        var registration = Schedule(TimeSpan.FromSeconds(5));
        registration.Dispose();

        RunMainThreadTasks();

        _events
            .Received(1)
            .RegisterGameTickListener(Arg.Any<Action<float>>(), 5000, Arg.Any<int>());
        _events.Received(1).UnregisterGameTickListener(42);
    }

    [Fact]
    public void A_registration_whose_disposal_runs_first_is_never_registered()
    {
        var registration = Schedule(TimeSpan.FromSeconds(5));
        registration.Dispose();
        var register = _mainThreadTasks.Dequeue();
        var dispose = _mainThreadTasks.Dequeue();

        dispose();
        register();

        Assert.Equal(0, _runs);
        _events.DidNotReceiveWithAnyArgs().RegisterGameTickListener(default!, default, default);
    }
}
