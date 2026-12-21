using System.Diagnostics.Metrics;
using System.Numerics;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class UpDownCounterMetricTest
{
    private readonly record struct Stock(long Apples = 0, long Pears = 0)
        : IMeasurementGroup<long>,
            ISubtractionOperators<Stock, Stock, Stock>
    {
        public static Stock operator -(Stock left, Stock right) =>
            new(left.Apples - right.Apples, left.Pears - right.Pears);

        public Measurement<long>[] ToMeasurements() =>
            [
                new(Apples, new KeyValuePair<string, object?>("fruit", "apple")),
                new(Pears, new KeyValuePair<string, object?>("fruit", "pear")),
            ];
    }

    private static readonly UpDownCounterMetric Level = new(
        "OhMyMetrics.Test",
        "level",
        "{thing}",
        "A level"
    );

    private static readonly UpDownCounterMetric<Stock> Stocked = new(
        "OhMyMetrics.Test",
        "stocked",
        "{fruit}",
        "Fruit in stock"
    );

    [Fact]
    public void Up_down_counter_is_created_with_the_given_name_unit_and_description()
    {
        using var meter = new RecordingMeter();

        Level.CreateStateWriter(meter.Meter);

        var counter = Assert.IsType<UpDownCounter<long>>(Assert.Single(meter.Published));
        Assert.Equal("level", counter.Name);
        Assert.Equal("{thing}", counter.Unit);
        Assert.Equal("A level", counter.Description);
    }

    [Fact]
    public void Nothing_is_recorded_until_a_value_is_written()
    {
        using var meter = new RecordingMeter();

        Level.CreateStateWriter(meter.Meter);
        Stocked.CreateStateWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void A_polled_value_adds_the_difference_to_what_was_reported()
    {
        using var meter = new RecordingMeter();
        var write = Level.CreateStateWriter(meter.Meter);

        write(5);
        write(8);
        write(8);
        write(6);

        Assert.Equal([5, 3, 0, -2], meter.Values);
    }

    [Fact]
    public void A_first_value_of_zero_is_written()
    {
        using var meter = new RecordingMeter();
        var write = Level.CreateStateWriter(meter.Meter);

        write(0);

        Assert.Equal([0], meter.Values);
    }

    [Fact]
    public void A_value_beyond_the_range_of_an_int_adds_its_difference()
    {
        using var meter = new RecordingMeter();
        var write = Level.CreateStateWriter(meter.Meter);

        write(5_000_000_000);
        write(5_000_000_500);

        Assert.Equal([5_000_000_000, 500], meter.Values);
    }

    [Fact]
    public void A_writer_for_another_meter_starts_from_zero_again()
    {
        using var first = new RecordingMeter();
        using var second = new RecordingMeter();
        Level.CreateStateWriter(first.Meter)(5);

        Level.CreateStateWriter(second.Meter)(5);

        Assert.Equal([5], first.Values);
        Assert.Equal([5], second.Values);
    }

    [Fact]
    public void Up_down_counter_of_a_group_is_created_with_the_given_name_unit_and_description()
    {
        using var meter = new RecordingMeter();

        Stocked.CreateStateWriter(meter.Meter);

        var counter = Assert.IsType<UpDownCounter<long>>(Assert.Single(meter.Published));
        Assert.Equal("stocked", counter.Name);
        Assert.Equal("{fruit}", counter.Unit);
        Assert.Equal("Fruit in stock", counter.Description);
    }

    [Fact]
    public void A_first_polled_group_adds_each_of_its_measurements()
    {
        using var meter = new RecordingMeter();
        var write = Stocked.CreateStateWriter(meter.Meter);

        write(new Stock(Apples: 5, Pears: 2));

        Assert.Equal([(5, "fruit=apple"), (2, "fruit=pear")], meter.Recorded);
    }

    [Fact]
    public void A_polled_group_adds_its_difference_to_the_group_that_was_reported()
    {
        using var meter = new RecordingMeter();
        var write = Stocked.CreateStateWriter(meter.Meter);

        write(new Stock(Apples: 5, Pears: 2));
        write(new Stock(Apples: 3, Pears: 6));

        Assert.Equal(
            [(5, "fruit=apple"), (2, "fruit=pear"), (-2, "fruit=apple"), (4, "fruit=pear")],
            meter.Recorded
        );
    }

    [Fact]
    public void A_group_writer_for_another_meter_starts_from_nothing_again()
    {
        using var first = new RecordingMeter();
        using var second = new RecordingMeter();
        Stocked.CreateStateWriter(first.Meter)(new Stock(Apples: 5, Pears: 2));

        Stocked.CreateStateWriter(second.Meter)(new Stock(Apples: 5, Pears: 2));

        Assert.Equal([(5, "fruit=apple"), (2, "fruit=pear")], second.Recorded);
    }
}
