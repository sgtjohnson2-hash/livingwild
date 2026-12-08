using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace LivingWild.Mod.Systems
{
    /// <summary>
    /// Takes the despawn timer off a herd member's body: the record decides when an animal leaves the world, not the
    /// vanilla "nobody near for 5 minutes" timer. The behaviour is registered as "despawn" but calls itself "timeddespawn",
    /// so it is matched by type as well (the same fix wyrmbond needed in 0.5.4). Behaviours are rebuilt when an entity loads
    /// from disk, so this runs on every load.
    /// </summary>
    public static class Persist
    {
        public static void Strip(Entity entity)
        {
            var list = entity?.SidedProperties?.Behaviors;
            if (list == null) return;
            int n = list.RemoveAll(b => b is EntityBehaviorDespawn || b is ITimedDespawn || b.PropertyName() is "despawn" or "timeddespawn");
            entity.Attributes.RemoveAttribute("deathTime");
            if (n > 0 && entity.Api?.Side == EnumAppSide.Server) entity.CacheServerBehaviors();
        }
    }
}
