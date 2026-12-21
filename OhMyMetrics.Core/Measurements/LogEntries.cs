using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct LogEntries(long Warnings = 0, long Errors = 0, long Fatals = 0)
    : IMeasurementGroup<long>
{
    private static readonly KeyValuePair<string, object?> Warning = new(
        AttributeKeys.LogLevel,
        "warning"
    );
    private static readonly KeyValuePair<string, object?> Error = new(
        AttributeKeys.LogLevel,
        "error"
    );
    private static readonly KeyValuePair<string, object?> Fatal = new(
        AttributeKeys.LogLevel,
        "fatal"
    );

    public Measurement<long>[] ToMeasurements() =>
        [new(Warnings, Warning), new(Errors, Error), new(Fatals, Fatal)];
}
