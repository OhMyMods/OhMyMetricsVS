using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests.Samplers;

public sealed class LogEntrySamplerTest
{
    private readonly RecordingLogger _logger = new();
    private readonly List<LogEntries> _recorded = [];

    private LogEntrySampler CreateSampler()
    {
        var sampler = new LogEntrySampler(_logger);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    [Fact]
    public void Feeds_the_log_entries_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(ServerMetrics.LogEntries, sampler.Metric);
    }

    [Fact]
    public void Records_warnings_errors_and_fatal_errors_by_level()
    {
        using var sampler = CreateSampler();

        _logger.Log(EnumLogType.Warning, "first warning");
        _logger.Log(EnumLogType.Warning, "second warning");
        _logger.Log(EnumLogType.Error, "an error");
        _logger.Log(EnumLogType.Fatal, "a fatal error");

        Assert.Equal(
            [
                new LogEntries(Warnings: 1),
                new LogEntries(Warnings: 1),
                new LogEntries(Errors: 1),
                new LogEntries(Fatals: 1),
            ],
            _recorded
        );
    }

    [Theory]
    [InlineData(EnumLogType.Chat)]
    [InlineData(EnumLogType.Event)]
    [InlineData(EnumLogType.StoryEvent)]
    [InlineData(EnumLogType.Build)]
    [InlineData(EnumLogType.VerboseDebug)]
    [InlineData(EnumLogType.Debug)]
    [InlineData(EnumLogType.Notification)]
    [InlineData(EnumLogType.Audit)]
    [InlineData(EnumLogType.Worldgen)]
    public void Ignores_entries_of_other_types(EnumLogType logType)
    {
        using var sampler = CreateSampler();

        _logger.Log(logType, "something else");

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Records_an_entry_at_the_moment_it_is_logged()
    {
        using var sampler = CreateSampler();

        _logger.Log(EnumLogType.Error, "an earlier error");
        Assert.Equal([new LogEntries(Errors: 1)], _recorded);
        _logger.Log(EnumLogType.Warning, "a later warning");

        Assert.Equal([new LogEntries(Errors: 1), new LogEntries(Warnings: 1)], _recorded);
    }

    [Fact]
    public void Records_entries_logged_through_the_level_methods()
    {
        using var sampler = CreateSampler();

        _logger.Warning("a warning");
        _logger.Error("an error");
        _logger.Fatal("a fatal error");

        Assert.Equal(
            [new LogEntries(Warnings: 1), new LogEntries(Errors: 1), new LogEntries(Fatals: 1)],
            _recorded
        );
    }

    [Fact]
    public void Stops_recording_once_disposed()
    {
        var sampler = CreateSampler();
        sampler.Dispose();

        _logger.Log(EnumLogType.Error, "an error after disposal");

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Never_logs_itself()
    {
        using var sampler = CreateSampler();

        _logger.Log(EnumLogType.Error, "the only entry");

        Assert.Single(_logger.Entries);
    }
}
