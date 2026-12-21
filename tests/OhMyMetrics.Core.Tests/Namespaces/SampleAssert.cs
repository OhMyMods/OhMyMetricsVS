using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Namespaces;

internal static class SampleAssert
{
    public static void SendsExactlyTheDeclaredKeys<TSample>(MetricBase metric, TSample sample)
        where TSample : IMeasurementGroup<long>
    {
        var declared = metric.Attributes.ToList();
        if (metric.DetailAttribute is { } detail)
            declared.Add(detail);

        var measurements = sample.ToMeasurements();

        Assert.NotEmpty(measurements);
        Assert.All(measurements, measurement =>
            Assert.Equal(declared.Order(), Keys(measurement).Order())
        );
    }

    private static List<string> Keys(Measurement<long> measurement)
    {
        var keys = new List<string>();
        foreach (var tag in measurement.Tags)
            keys.Add(tag.Key);

        return keys;
    }
}
