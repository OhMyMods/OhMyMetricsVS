using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Tests.Namespaces;

public sealed class PlayerMetricsTest
{
    public static TheoryData<MetricBase> All =>
        new()
        {
            PlayerMetrics.PlayerCount,
            PlayerMetrics.PlayerLimit,
            PlayerMetrics.PlayerJoined,
            PlayerMetrics.PlayerDeaths,
            PlayerMetrics.PlayerPing,
        };

    public static TheoryData<MetricBase> WithoutAttributes =>
        new()
        {
            PlayerMetrics.PlayerCount,
            PlayerMetrics.PlayerLimit,
            PlayerMetrics.PlayerJoined,
            PlayerMetrics.PlayerPing,
        };

    [Theory]
    [MemberData(nameof(All))]
    public void Every_metric_belongs_to_the_players_meter_and_is_described(MetricBase metric)
    {
        Assert.Equal("OhMyMetrics.Players", metric.MeterName);
        Assert.False(string.IsNullOrWhiteSpace(metric.Description));
    }

    [Theory]
    [MemberData(nameof(WithoutAttributes))]
    public void Metrics_without_attributes_declare_none(MetricBase metric)
    {
        Assert.Empty(metric.Attributes);
        Assert.Null(metric.DetailAttribute);
        Assert.Null(metric.Detailed);
    }

    [Fact]
    public void Player_count_is_an_up_down_counter_counted_in_players()
    {
        UpDownCounterMetric metric = PlayerMetrics.PlayerCount;

        Assert.Equal("vintagestory.player.count", metric.Name);
        Assert.Equal("{player}", metric.Unit);
    }

    [Fact]
    public void Player_limit_is_an_up_down_counter_counted_in_players()
    {
        UpDownCounterMetric metric = PlayerMetrics.PlayerLimit;

        Assert.Equal("vintagestory.player.limit", metric.Name);
        Assert.Equal("{player}", metric.Unit);
    }

    [Fact]
    public void Player_joined_is_a_counter_counted_in_players()
    {
        CounterMetric metric = PlayerMetrics.PlayerJoined;

        Assert.Equal("vintagestory.player.joined", metric.Name);
        Assert.Equal("{player}", metric.Unit);
    }

    [Fact]
    public void Player_joined_starts_at_zero()
    {
        Assert.Equal(0L, PlayerMetrics.PlayerJoined.Initial);
    }

    [Fact]
    public void Player_deaths_is_a_counter_counted_in_deaths()
    {
        CounterMetric<PlayerDeath> metric = PlayerMetrics.PlayerDeaths;

        Assert.Equal("vintagestory.player.deaths", metric.Name);
        Assert.Equal("{death}", metric.Unit);
        Assert.Null(metric.Initial);
    }

    [Fact]
    public void Player_deaths_export_the_damage_source_and_have_no_detail()
    {
        Assert.Equal(["vintagestory.damage.source"], PlayerMetrics.PlayerDeaths.Attributes);
        Assert.Null(PlayerMetrics.PlayerDeaths.DetailAttribute);
        Assert.Null(PlayerMetrics.PlayerDeaths.Detailed);
    }

    [Fact]
    public void A_player_death_sample_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            PlayerMetrics.PlayerDeaths,
            new PlayerDeath("fall")
        );

    [Fact]
    public void Player_ping_is_a_histogram_in_seconds_with_buckets_from_twenty_milliseconds_to_two_seconds()
    {
        DurationHistogramMetric metric = PlayerMetrics.PlayerPing;

        Assert.Equal("vintagestory.player.ping", metric.Name);
        Assert.Equal("s", metric.Unit);
        Assert.Equal(
            [0.02, 0.04, 0.06, 0.08, 0.1, 0.15, 0.2, 0.3, 0.5, 0.75, 1, 2],
            metric.Buckets
        );
    }
}
