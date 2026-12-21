using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class EntityDespawnSampler : EventSampler<EntityDespawn>
{
    private readonly IServerEventAPI _events;

    public EntityDespawnSampler(IServerEventAPI events)
        : base(WorldMetrics.EntityDespawned)
    {
        _events = events;
        _events.OnEntityDespawn += OnDespawned;
    }

    public override void Dispose()
    {
        _events.OnEntityDespawn -= OnDespawned;
        base.Dispose();
    }

    private void OnDespawned(Entity entity, EntityDespawnData? despawn)
    {
        if (entity is EntityPlayer)
            return;

        Record(
            new EntityDespawn(
                entity.Code.Domain,
                EntityKinds.Of(entity),
                ReasonOf(despawn),
                entity.Code.ToString()
            )
        );
    }

    private static string ReasonOf(EntityDespawnData? despawn) =>
        despawn?.Reason switch
        {
            EnumDespawnReason.Death => "death",
            EnumDespawnReason.Combusted => "combusted",
            EnumDespawnReason.OutOfRange => "out_of_range",
            EnumDespawnReason.PickedUp => "picked_up",
            EnumDespawnReason.Unload => "unload",
            EnumDespawnReason.Disconnect => "disconnect",
            EnumDespawnReason.Expire => "expire",
            EnumDespawnReason.Removed => "removed",
            _ => "unknown",
        };
}
