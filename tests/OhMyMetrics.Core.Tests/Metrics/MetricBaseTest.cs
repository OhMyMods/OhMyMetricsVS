using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class MetricBaseTest
{
    [Fact]
    public void A_metric_describes_itself()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.count",
            "{thing}",
            "Things that exist"
        );

        Assert.Equal("OhMyMetrics.Test", metric.MeterName);
        Assert.Equal("things.count", metric.Name);
        Assert.Equal("{thing}", metric.Unit);
        Assert.Equal("Things that exist", metric.Description);
    }

    [Fact]
    public void A_metric_has_no_attributes_and_no_detail_unless_declared()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.count",
            "{thing}",
            "Things that exist"
        );

        Assert.Empty(metric.Attributes);
        Assert.Null(metric.DetailAttribute);
        Assert.Null(metric.Detailed);
    }

    [Fact]
    public void A_metric_declares_its_attributes_and_the_setting_that_switches_its_detail()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.count",
            "{thing}",
            "Things that exist"
        )
        {
            Attributes = ["thing.kind"],
            DetailAttribute = "thing.code",
            Detailed = detailed => detailed.EntitySpawned,
        };

        Assert.Equal(["thing.kind"], metric.Attributes);
        Assert.Equal("thing.code", metric.DetailAttribute);
        Assert.True(metric.Detailed!(new DetailedMonitoringSettings { EntitySpawned = true }));
        Assert.False(metric.Detailed!(new DetailedMonitoringSettings()));
    }

    [Fact]
    public void A_metric_without_attributes_is_exported_with_an_empty_list()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.count",
            "{thing}",
            "Things that exist"
        );

        Assert.Empty(
            Assert.IsAssignableFrom<IReadOnlyList<string>>(
                metric.ExportedAttributes(new DetailedMonitoringSettings())
            )
        );
    }

    [Fact]
    public void A_metric_without_detail_is_exported_with_its_declared_attributes()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.count",
            "{thing}",
            "Things that exist"
        )
        {
            Attributes = ["thing.kind"],
        };

        Assert.Equal(
            ["thing.kind"],
            metric.ExportedAttributes(
                new DetailedMonitoringSettings { EntitySpawned = true, EntityDespawned = true }
            )
        );
    }

    [Fact]
    public void The_detail_attribute_is_left_out_while_its_setting_is_off()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.spawned",
            "{thing}",
            "Things spawned"
        )
        {
            Attributes = ["thing.kind", "thing.reason"],
            DetailAttribute = "thing.code",
            Detailed = detailed => detailed.EntitySpawned,
        };

        Assert.Equal(
            ["thing.kind", "thing.reason"],
            metric.ExportedAttributes(new DetailedMonitoringSettings { EntityDespawned = true })
        );
    }

    [Fact]
    public void The_detail_attribute_is_exported_while_its_setting_is_on()
    {
        MetricBase metric = new UpDownCounterMetric(
            "OhMyMetrics.Test",
            "things.spawned",
            "{thing}",
            "Things spawned"
        )
        {
            Attributes = ["thing.kind", "thing.reason"],
            DetailAttribute = "thing.code",
            Detailed = detailed => detailed.EntitySpawned,
        };

        Assert.Equal(
            ["thing.kind", "thing.reason", "thing.code"],
            metric.ExportedAttributes(new DetailedMonitoringSettings { EntitySpawned = true })
        );
    }
}
