using System.Diagnostics.Metrics;

namespace OhMyMetrics.Core.Tests;

internal sealed class RecordingMeter : IDisposable
{
    private readonly MeterListener _listener = new();

    public RecordingMeter()
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (!ReferenceEquals(instrument.Meter, Meter))
                return;
            Published.Add(instrument);
            listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<int>(
            (_, value, tags, _) => Recorded.Add((value, Describe(tags)))
        );
        _listener.SetMeasurementEventCallback<long>(
            (_, value, tags, _) => Recorded.Add((value, Describe(tags)))
        );
        _listener.SetMeasurementEventCallback<double>(
            (_, value, tags, _) => Recorded.Add((value, Describe(tags)))
        );
        _listener.Start();
    }

    public Meter Meter { get; } = new("OhMyMetrics.RecordingMeter");

    public List<Instrument> Published { get; } = [];

    public List<(double Value, string Tags)> Recorded { get; } = [];

    public IEnumerable<double> Values => Recorded.Select(recording => recording.Value);

    public void Dispose()
    {
        _listener.Dispose();
        Meter.Dispose();
    }

    private static string Describe(ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var described = new List<string>();
        foreach (var tag in tags)
            described.Add($"{tag.Key}={tag.Value}");

        return string.Join(",", described);
    }
}
