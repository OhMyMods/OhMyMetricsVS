using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Samplers;

internal sealed class LogEntrySampler : EventSampler<LogEntries>
{
    private readonly ILogger _logger;

    public LogEntrySampler(ILogger logger)
        : base(ServerMetrics.LogEntries)
    {
        _logger = logger;
        _logger.EntryAdded += OnEntryAdded;
    }

    public override void Dispose()
    {
        _logger.EntryAdded -= OnEntryAdded;
        base.Dispose();
    }

    private void OnEntryAdded(EnumLogType logType, string message, object[] args)
    {
        switch (logType)
        {
            case EnumLogType.Warning:
                Record(new LogEntries(Warnings: 1));
                break;
            case EnumLogType.Error:
                Record(new LogEntries(Errors: 1));
                break;
            case EnumLogType.Fatal:
                Record(new LogEntries(Fatals: 1));
                break;
        }
    }
}
