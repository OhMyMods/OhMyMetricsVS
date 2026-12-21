using OhMyMetrics.Core.Config;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests;

public sealed class GameLoggerTest
{
    private readonly RecordingLogger _logger = new();

    [Theory]
    [InlineData(LogLevel.Info, EnumLogType.Notification)]
    [InlineData(LogLevel.Warning, EnumLogType.Warning)]
    [InlineData(LogLevel.Error, EnumLogType.Error)]
    public void Levels_map_onto_the_game_log_types(LogLevel level, EnumLogType expected)
    {
        new GameLogger(_logger).Write(level, "message");

        Assert.Equal([(expected, "message")], _logger.Entries);
    }

    [Fact]
    public void Messages_with_braces_reach_the_log_unchanged()
    {
        new GameLogger(_logger).Error("""collector answered {"error": "bad request {0}"}""");

        Assert.Equal(
            [(EnumLogType.Error, """collector answered {"error": "bad request {0}"}""")],
            _logger.Entries
        );
    }

    [Fact]
    public void Level_shortcuts_use_their_level()
    {
        var log = new GameLogger(_logger);

        log.Info("started");
        log.Warning("careful");
        log.Error("broken");

        Assert.Equal(
            [
                (EnumLogType.Notification, "started"),
                (EnumLogType.Warning, "careful"),
                (EnumLogType.Error, "broken"),
            ],
            _logger.Entries
        );
    }
}
