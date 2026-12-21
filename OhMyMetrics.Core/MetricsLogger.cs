using System.Diagnostics.Tracing;
using System.Globalization;
using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core;

internal sealed class MetricsLogger(LogLevel threshold, Action<LogLevel, string> write)
    : EventListener
{
    private const string SourcePrefix = "OpenTelemetry-";
    private const string SdkSource = "Sdk";
    private const string PrometheusSource = "Exporter-Prometheus";

    private readonly EventLevel _enabledLevel = ToEventLevel(threshold);
    private volatile bool _disposed;

    public void Write(LogLevel level, string message)
    {
        if (level >= threshold)
            write(level, message);
    }

    public override void Dispose()
    {
        _disposed = true;
        base.Dispose();
    }

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name.StartsWith(SourcePrefix, StringComparison.Ordinal))
            EnableEvents(source, _enabledLevel);
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (_disposed)
            return;

        var source = e.EventSource.Name[SourcePrefix.Length..];
        if (
            (source, e.EventName)
            is
                (SdkSource, "MetricInstrumentIgnored")
                or
                (PrometheusSource, "CanceledExport")
        )
            return;

        Write(ToLogLevel(e.Level), $"{source}: {Message(e)}");
    }

    private static EventLevel ToEventLevel(LogLevel level) =>
        level switch
        {
            LogLevel.Info => EventLevel.Informational,
            LogLevel.Warning => EventLevel.Warning,
            LogLevel.Error => EventLevel.Error,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown log level"),
        };

    private static LogLevel ToLogLevel(EventLevel level) =>
        level switch
        {
            EventLevel.Critical or EventLevel.Error => LogLevel.Error,
            EventLevel.Warning => LogLevel.Warning,
            _ => LogLevel.Info,
        };

    private static string Message(EventWrittenEventArgs e)
    {
        var payload = e.Payload?.Select(value => value ?? "").ToArray() ?? [];
        if (e.Message is null)
            return string.Join(", ", payload);

        try
        {
            return string.Format(CultureInfo.InvariantCulture, e.Message, payload);
        }
        catch (FormatException)
        {
            return $"{e.Message} [{string.Join(", ", payload)}]";
        }
    }
}
