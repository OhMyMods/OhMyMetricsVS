using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace OhMyMetrics.Samplers;

internal static class EntityKinds
{
    public static string Of(Entity entity) =>
        entity switch
        {
            EntityItem => "item",
            EntityAgent => "creature",
            IProjectile => "projectile",
            EntityBlockFalling => "falling_block",
            _ => "other",
        };
}
