using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace LivingWild.Mod.Blocks
{
    /// <summary>
    /// A wild bird's nest with this season's eggs (livingwild:wildnest-{0..4}). Taking an egg (right click) costs the bird
    /// that egg on the record; breaking the nest costs the clutch. The eggs are the game's own eggs. Living Wild places and
    /// clears these nests as birds lay and their chicks hatch.
    /// </summary>
    public class BlockWildNest : Block
    {
        public int Eggs => int.TryParse(Variant["eggs"], out var n) ? n : 0;

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (Eggs <= 0) return base.OnBlockInteractStart(world, byPlayer, blockSel);
            if (world.Side == EnumAppSide.Server)
            {
                var egg = world.GetItem(new AssetLocation("game:egg-chicken-raw"));
                if (egg != null)
                {
                    var stack = new ItemStack(egg);
                    if (!byPlayer.InventoryManager.TryGiveItemstack(stack, true))
                        world.SpawnItemEntity(stack, blockSel.Position.ToVec3d().Add(0.5, 0.3, 0.5));
                }
                var less = world.GetBlock(CodeWithVariant("eggs", (Eggs - 1).ToString()));
                if (less != null) world.BlockAccessor.ExchangeBlock(less.Id, blockSel.Position);
                LivingWildSystem.Instance?.EggTaken(blockSel.Position, 1);
            }
            return true;
        }

        public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
        {
            int eggs = Eggs;
            base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);
            if (world.Side == EnumAppSide.Server && eggs > 0) LivingWildSystem.Instance?.EggTaken(pos, eggs);
        }
    }
}
