using System.Globalization;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests;

internal sealed class RecordingLogger : LoggerBase
{
    public List<(EnumLogType Type, string Message)> Entries { get; } = [];

    protected override void LogImpl(EnumLogType logType, string format, params object[] args) =>
        Entries.Add((logType, string.Format(CultureInfo.InvariantCulture, format, args)));
}
