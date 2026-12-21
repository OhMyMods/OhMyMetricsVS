using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class ExternalMetricTest : IDisposable
{
    private readonly Meter _meter = new("ExternalMetricTest");

    public void Dispose() => _meter.Dispose();

    [Fact]
    public void An_external_metric_describes_its_instrument()
    {
        var metric = new ExternalMetric(
            _meter.CreateCounter<long>("quests.done", "{quest}", "Quests the players finished")
        );

        Assert.Equal("ExternalMetricTest", metric.MeterName);
        Assert.Equal("quests.done", metric.Name);
        Assert.Equal("{quest}", metric.Unit);
        Assert.Equal("Quests the players finished", metric.Description);
    }

    [Fact]
    public void An_instrument_without_unit_and_description_is_described_with_empty_ones()
    {
        var metric = new ExternalMetric(_meter.CreateCounter<long>("quests.done"));

        Assert.Equal("", metric.Unit);
        Assert.Equal("", metric.Description);
    }

    [Fact]
    public void An_external_metric_is_exported_with_all_its_attributes()
    {
        var metric = new ExternalMetric(_meter.CreateCounter<long>("quests.done"));

        Assert.Empty(metric.Attributes);
        Assert.Null(
            metric.ExportedAttributes(
                new DetailedMonitoringSettings { EntitySpawned = true, EntityDespawned = true }
            )
        );
    }
}
