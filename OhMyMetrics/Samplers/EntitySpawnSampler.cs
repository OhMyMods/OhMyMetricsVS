using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class EntitySpawnSampler : EventSampler<EntitySpawn>
{
    private readonly IServerEventAPI _events;

    public EntitySpawnSampler(IServerEventAPI events)
        : base(WorldMetrics.EntitySpawned)
    {
        _events = events;
        _events.OnEntitySpawn += OnCreated;
        _events.OnEntityLoaded += OnLoaded;
    }

    public override void Dispose()
    {
        _events.OnEntitySpawn -= OnCreated;
        _events.OnEntityLoaded -= OnLoaded;
        base.Dispose();
    }

    private void OnCreated(Entity entity) => Count(entity, "created");

    private void OnLoaded(Entity entity) => Count(entity, "loaded");

    private void Count(Entity entity, string reason)
    {
        if (entity is EntityPlayer)
            return;

        Record(
            new EntitySpawn(
                entity.Code.Domain,
                EntityKinds.Of(entity),
                reason,
                entity.Code.ToString()
            )
        );
    }
}
