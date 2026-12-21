using OhMyMetrics.Core.Config;
using Vintagestory.API.Common;

namespace OhMyMetrics;

internal sealed class GameLogger(ILogger logger)
{
    public void Write(LogLevel level, string message) =>
        logger.Log(ToLogType(level), "{0}", message);

    public void Info(string message) => Write(LogLevel.Info, message);

    public void Warning(string message) => Write(LogLevel.Warning, message);

    public void Error(string message) => Write(LogLevel.Error, message);

    private static EnumLogType ToLogType(LogLevel level) =>
        level switch
        {
            LogLevel.Info => EnumLogType.Notification,
            LogLevel.Warning => EnumLogType.Warning,
            LogLevel.Error => EnumLogType.Error,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown log level"),
        };
}
