using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Tests;

public sealed class MetricsLoggerTest
{
    private const string Message = "Something happened";

    private readonly List<(LogLevel Level, string Message)> _written = [];

    private void Write(LogLevel level, string message)
    {
        lock (_written)
            _written.Add((level, message));
    }

    private (LogLevel Level, string Message)[] Written
    {
        get
        {
            lock (_written)
                return [.. _written.Where(entry => entry.Message == Message)];
        }
    }

    [Theory]
    [InlineData(LogLevel.Info, LogLevel.Info)]
    [InlineData(LogLevel.Info, LogLevel.Warning)]
    [InlineData(LogLevel.Info, LogLevel.Error)]
    [InlineData(LogLevel.Warning, LogLevel.Warning)]
    [InlineData(LogLevel.Warning, LogLevel.Error)]
    [InlineData(LogLevel.Error, LogLevel.Error)]
    public void A_message_at_or_above_the_threshold_is_written(LogLevel threshold, LogLevel level)
    {
        using var log = new MetricsLogger(threshold, Write);

        log.Write(level, Message);

        Assert.Equal([(level, Message)], Written);
    }

    [Theory]
    [InlineData(LogLevel.Warning, LogLevel.Info)]
    [InlineData(LogLevel.Error, LogLevel.Info)]
    [InlineData(LogLevel.Error, LogLevel.Warning)]
    public void A_message_below_the_threshold_is_dropped(LogLevel threshold, LogLevel level)
    {
        using var log = new MetricsLogger(threshold, Write);

        log.Write(level, Message);

        Assert.Empty(Written);
    }
}
