using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class CounterMetricTest
{
    private readonly record struct Transfer(long Sent = 0, long Received = 0)
        : IMeasurementGroup<long>
    {
        public Measurement<long>[] ToMeasurements() =>
            [
                new(Sent, new KeyValuePair<string, object?>("direction", "sent")),
                new(Received, new KeyValuePair<string, object?>("direction", "received")),
            ];
    }

    private static readonly CounterMetric<Transfer> Transferred = new(
        "OhMyMetrics.Test",
        "transferred",
        "{thing}",
        "Things transferred"
    );

    private static readonly CounterMetric Produced = new(
        "OhMyMetrics.Test",
        "produced",
        "{thing}",
        "Things produced"
    );

    [Fact]
    public void Counter_of_plain_values_is_created_with_the_given_name_unit_and_description()
    {
        using var meter = new RecordingMeter();

        Produced.CreateEventWriter(meter.Meter);

        var counter = Assert.IsType<Counter<long>>(Assert.Single(meter.Published));
        Assert.Equal("produced", counter.Name);
        Assert.Equal("{thing}", counter.Unit);
        Assert.Equal("Things produced", counter.Description);
    }

    [Fact]
    public void A_counter_of_plain_values_records_nothing_until_a_value_is_written()
    {
        using var meter = new RecordingMeter();

        Produced.CreateEventWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void A_plain_value_is_added_without_attributes()
    {
        using var meter = new RecordingMeter();
        var write = Produced.CreateEventWriter(meter.Meter);

        write(8);
        write(3);

        Assert.Equal([(8, ""), (3, "")], meter.Recorded);
    }

    [Fact]
    public void A_counter_of_plain_values_writes_its_initial_value_when_it_is_created()
    {
        using var meter = new RecordingMeter();
        var declared = new CounterMetric(
            "OhMyMetrics.Test",
            "produced",
            "{thing}",
            "Things produced"
        )
        {
            Initial = 0,
        };

        declared.CreateEventWriter(meter.Meter);

        Assert.Equal([(0, "")], meter.Recorded);
    }

    [Fact]
    public void A_counter_of_plain_values_has_no_initial_value_unless_declared()
    {
        var declared = new CounterMetric(
            "OhMyMetrics.Test",
            "produced",
            "{thing}",
            "Things produced"
        )
        {
            Initial = 0,
        };

        Assert.Null(Produced.Initial);
        Assert.Equal(0L, declared.Initial);
    }

    [Fact]
    public void Counter_fed_by_a_polled_sampler_is_created_with_the_given_name_unit_and_description()
    {
        using var meter = new RecordingMeter();

        Transferred.CreateStateWriter(meter.Meter);

        var counter = Assert.IsType<Counter<long>>(Assert.Single(meter.Published));
        Assert.Equal("transferred", counter.Name);
        Assert.Equal("{thing}", counter.Unit);
        Assert.Equal("Things transferred", counter.Description);
    }

    [Fact]
    public void Counter_fed_by_an_event_sampler_is_created_with_the_given_name_unit_and_description()
    {
        using var meter = new RecordingMeter();

        Transferred.CreateEventWriter(meter.Meter);

        var counter = Assert.IsType<Counter<long>>(Assert.Single(meter.Published));
        Assert.Equal("transferred", counter.Name);
        Assert.Equal("{thing}", counter.Unit);
        Assert.Equal("Things transferred", counter.Description);
    }

    [Fact]
    public void Nothing_is_recorded_until_a_sample_is_written()
    {
        using var meter = new RecordingMeter();

        Transferred.CreateStateWriter(meter.Meter);
        Transferred.CreateEventWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void A_polled_sample_adds_the_difference_of_each_measurement_to_what_was_reported()
    {
        using var meter = new RecordingMeter();
        var write = Transferred.CreateStateWriter(meter.Meter);

        write(new Transfer(Sent: 3, Received: 10));
        write(new Transfer(Sent: 5, Received: 10));

        Assert.Equal(
            [
                (3, "direction=sent"),
                (10, "direction=received"),
                (2, "direction=sent"),
                (0, "direction=received"),
            ],
            meter.Recorded
        );
    }

    [Fact]
    public void A_first_polled_sample_of_zero_is_written()
    {
        using var meter = new RecordingMeter();
        var write = Transferred.CreateStateWriter(meter.Meter);

        write(new Transfer());

        Assert.Equal([(0, "direction=sent"), (0, "direction=received")], meter.Recorded);
    }

    [Fact]
    public void A_polled_writer_for_another_meter_starts_from_zero_again()
    {
        using var first = new RecordingMeter();
        using var second = new RecordingMeter();
        Transferred.CreateStateWriter(first.Meter)(new Transfer(Sent: 7, Received: 2));

        Transferred.CreateStateWriter(second.Meter)(new Transfer(Sent: 7, Received: 2));

        Assert.Equal([(7, "direction=sent"), (2, "direction=received")], second.Recorded);
    }

    [Fact]
    public void An_event_sample_adds_each_of_its_measurements()
    {
        using var meter = new RecordingMeter();
        var write = Transferred.CreateEventWriter(meter.Meter);

        write(new Transfer(Sent: 1));
        write(new Transfer(Sent: 1, Received: 2));

        Assert.Equal(
            [
                (1, "direction=sent"),
                (0, "direction=received"),
                (1, "direction=sent"),
                (2, "direction=received"),
            ],
            meter.Recorded
        );
    }

    [Fact]
    public void A_counter_fed_by_an_event_sampler_writes_its_initial_sample_when_it_is_created()
    {
        using var meter = new RecordingMeter();
        var declared = new CounterMetric<Transfer>(
            "OhMyMetrics.Test",
            "transferred",
            "{thing}",
            "Things transferred"
        )
        {
            Initial = new Transfer(),
        };

        declared.CreateEventWriter(meter.Meter);

        Assert.Equal([(0, "direction=sent"), (0, "direction=received")], meter.Recorded);
    }

    [Fact]
    public void A_counter_fed_by_a_polled_sampler_does_not_write_its_initial_sample()
    {
        using var meter = new RecordingMeter();
        var declared = new CounterMetric<Transfer>(
            "OhMyMetrics.Test",
            "transferred",
            "{thing}",
            "Things transferred"
        )
        {
            Initial = new Transfer(),
        };

        declared.CreateStateWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void A_counter_has_no_initial_sample_unless_declared()
    {
        var declared = new CounterMetric<Transfer>(
            "OhMyMetrics.Test",
            "transferred",
            "{thing}",
            "Things transferred"
        )
        {
            Initial = new Transfer(),
        };

        Assert.Null(Transferred.Initial);
        Assert.Equal(new Transfer(), declared.Initial);
    }
}
