using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Namespaces;

public static class PlayerMetrics
{
    public const string MeterName = "OhMyMetrics.Players";

    public static readonly UpDownCounterMetric PlayerCount = new(
        MeterName,
        "vintagestory.player.count",
        "{player}",
        "Players connected to the server"
    );

    public static readonly UpDownCounterMetric PlayerLimit = new(
        MeterName,
        "vintagestory.player.limit",
        "{player}",
        "Players the server is configured to allow at the same time"
    );

    public static readonly CounterMetric PlayerJoined = new(
        MeterName,
        "vintagestory.player.joined",
        "{player}",
        "Players that have joined the server and finished loading"
    )
    {
        Initial = 0,
    };

    public static readonly CounterMetric<PlayerDeath> PlayerDeaths = new(
        MeterName,
        "vintagestory.player.deaths",
        "{death}",
        "Times players have died, by the source of the damage that killed them"
    )
    {
        Attributes = [AttributeKeys.DamageSource],
    };

    public static readonly DurationHistogramMetric PlayerPing = new(
        MeterName,
        "vintagestory.player.ping",
        "Round-trip time of the server's last answered ping to each connected player"
    )
    {
        Buckets = [0.02, 0.04, 0.06, 0.08, 0.1, 0.15, 0.2, 0.3, 0.5, 0.75, 1, 2],
    };
}
