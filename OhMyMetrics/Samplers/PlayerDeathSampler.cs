using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class PlayerDeathSampler : EventSampler<PlayerDeath>
{
    private readonly IServerEventAPI _events;

    public PlayerDeathSampler(IServerEventAPI events)
        : base(PlayerMetrics.PlayerDeaths)
    {
        _events = events;
        _events.PlayerDeath += OnDeath;
    }

    public override void Dispose()
    {
        _events.PlayerDeath -= OnDeath;
        base.Dispose();
    }

    private void OnDeath(IServerPlayer player, DamageSource? damage) =>
        Record(new PlayerDeath(SourceOf(damage)));

    private static string SourceOf(DamageSource? damage) =>
        damage?.Source switch
        {
            EnumDamageSource.Block => "block",
            EnumDamageSource.Player => "player",
            EnumDamageSource.Fall => "fall",
            EnumDamageSource.Drown => "drown",
            EnumDamageSource.Revive => "revive",
            EnumDamageSource.Void => "void",
            EnumDamageSource.Suicide => "suicide",
            EnumDamageSource.Internal => "internal",
            EnumDamageSource.Entity => "entity",
            EnumDamageSource.Explosion => "explosion",
            EnumDamageSource.Machine => "machine",
            EnumDamageSource.Weather => "weather",
            EnumDamageSource.Bleed => "bleed",
            _ => "unknown",
        };
}
