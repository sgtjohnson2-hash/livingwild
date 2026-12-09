using LivingWild.Mod.Behaviors;
using LivingWild.Mod.Blocks;
using Vintagestory.API.Common;

namespace LivingWild.Mod
{
    /// <summary>Registers the classes both sides need: the birds' flight behaviour and the wild nest block.</summary>
    public class LivingWildRegistry : ModSystem
    {
        public override double ExecuteOrder() => 0.05;

        public override void Start(ICoreAPI api)
        {
            api.RegisterEntityBehaviorClass("livingwild.flight", typeof(EntityBehaviorWildFlight));
            api.RegisterBlockClass("LivingWildNest", typeof(BlockWildNest));
        }
    }
}
