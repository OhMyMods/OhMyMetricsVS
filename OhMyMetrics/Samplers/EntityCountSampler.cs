using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class EntityCountSampler(IServerWorldAccessor world)
    : StateSampler<EntityCounts>(WorldMetrics.EntityCount)
{
    public override TimeSpan Interval => TimeSpan.FromSeconds(30);

    public override EntityCounts Read()
    {
        var counts = new Dictionary<EntityCountKey, long>();
        foreach (var entity in world.LoadedEntities.Values)
        {
            if (entity is EntityPlayer)
                continue;

            var key = new EntityCountKey(
                entity.Code.Domain,
                EntityKinds.Of(entity),
                entity.Code.ToString()
            );
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }

        return new EntityCounts(counts);
    }
}
