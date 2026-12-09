using System;
using System.Collections.Generic;
using LivingWild.Core;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace LivingWild.Mod.Systems
{
    /// <summary>
    /// Finds (and, for diggers, digs) a herd's home in the real terrain once its land is loaded:
    /// bears take a cave or deep overhang, else dig into a hillside; wolves and wargs dig a den into a bank; foxes an earth;
    /// hyenas and warthogs a den with two mouths; raccoons and pandas the foot of a big tree; deer a bed under trees; goats and
    /// wild sheep the highest steep ground; hares a form in long grass; junglefowl and sows a nest under cover.
    /// Digging only takes soil, clay, peat and forest floor (never sand or gravel, which would fall), never in a land claim,
    /// and never under nothing (a solid roof must stay).
    /// </summary>
    public class Dens
    {
        readonly ICoreServerAPI sapi;
        readonly LivingWildSystem mod;
        readonly Random rng = new();
        public int Placed, Dug;

        public Dens(ICoreServerAPI api, LivingWildSystem mod) { sapi = api; this.mod = mod; }

        IBlockAccessor Ba => sapi.World.BlockAccessor;

        public void Place(Herd h, SpeciesProfile p)
        {
            if (!h.HasDen || h.DenPlaced) return;
            var bodies = mod.Bodies;
            double x0 = h.DX, z0 = h.DZ;
            if (sapi.WorldManager.GetMapChunk((int)Math.Floor(x0 / 32), (int)Math.Floor(z0 / 32)) == null) return;
            BlockPos found = null; string note = null;
            switch (p.Den)
            {
                case DenKind.Cave:
                    found = Shelter(x0, z0, 48);
                    if (found != null) note = "a cave";
                    else if (mod.Config.DigDens) { found = Dig(x0, z0, 40, 2, 2, 3); if (found != null) note = "a den dug into the hillside"; }
                    break;
                case DenKind.Den:
                    found = mod.Config.DigDens ? Dig(x0, z0, 40, 1, 2, 3) : null;
                    note = "a den dug into a bank";
                    break;
                case DenKind.Burrow:
                    found = mod.Config.DigDens ? Dig(x0, z0, 32, 1, 1, 3) : null;
                    note = "an earth dug into a bank";
                    break;
                case DenKind.Communal:
                    found = mod.Config.DigDens ? Dig(x0, z0, 40, 1, 2, 3) : null;
                    if (found != null && mod.Config.DigDens) Dig(found.X + 0.5, found.Z + 0.5, 8, 1, 2, 2);
                    note = "a den with two mouths";
                    break;
                case DenKind.TreeHollow:
                    found = Tree(x0, z0, 32);
                    note = "the foot of a big tree";
                    break;
                case DenKind.Ledge:
                    found = High(x0, z0, 64);
                    note = "a high ledge";
                    break;
                case DenKind.Bed:
                case DenKind.Nest:
                    found = Cover(x0, z0, 32);
                    note = p.Den == DenKind.Bed ? "a bed under the trees" : "a nest under thick cover";
                    break;
                case DenKind.TreeNest:
                    found = Crown(x0, z0, 40);
                    note = "a nest high in a tree";
                    if (found == null) { found = Cover(x0, z0, 32); note = "a nest in thick cover"; }
                    break;
                case DenKind.Colony:
                    found = High(x0, z0, 64);
                    note = "a nesting colony on the heights";
                    break;
                case DenKind.Roost:
                    found = Shelter(x0, z0, 64);
                    note = "a roost in a cave";
                    if (found == null) { found = Tree(x0, z0, 32); note = "a roost in a hollow tree"; }
                    break;
                case DenKind.Form:
                    found = Grass(x0, z0, 24);
                    note = "a form in long grass";
                    break;
            }
            if (found == null)
            {
                // Nothing fit: the herd beds down where it is, on open ground.
                int y = bodies.Ground((int)x0, (int)z0);
                if (y <= 0) return;
                found = new BlockPos((int)x0, y + 1, (int)z0);
                note = "open ground";
            }
            h.DX = found.X + 0.5; h.DY = found.Y; h.DZ = found.Z + 0.5;
            h.DenPlaced = true;
            h.DenNote = note;
            h.Note(sapi.World.Calendar.TotalDays, $"made its home in {note} at {found.X}, {found.Y}, {found.Z}");
            Placed++;
        }

        int Surface(int x, int z) => mod.Bodies.Ground(x, z);

        bool Solid(BlockPos pos)
        {
            var b = Ba.GetBlock(pos);
            return b != null && b.Id != 0 && b.SideSolid[BlockFacing.UP.Index] && !b.IsLiquid();
        }

        bool Air(BlockPos pos)
        {
            var b = Ba.GetBlock(pos);
            return b != null && (b.Id == 0 || b.CollisionBoxes == null || b.CollisionBoxes.Length == 0) && !b.IsLiquid() && Ba.GetBlock(pos, BlockLayersAccess.Fluid)?.IsLiquid() != true;
        }

        /// <summary>A walk-in cave or overhang: two free blocks with ground below and rock or soil close overhead, walled on 2+ sides.</summary>
        BlockPos Shelter(double x0, double z0, int r)
        {
            BlockPos best = null; int bestScore = 0;
            var pos = new BlockPos(0, 0, 0);
            for (int i = 0; i < 60; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int top = Ba.GetRainMapHeightAt(x, z);
                for (int y = top - 1; y > top - 14 && y > 2; y--)
                {
                    pos.Set(x, y, z);
                    if (!Air(pos) || !Air(pos.UpCopy()) || !Solid(pos.DownCopy())) continue;
                    bool roof = false;
                    for (int k = 2; k <= 4 && !roof; k++) roof = Solid(new BlockPos(x, y + k, z));
                    if (!roof) continue;
                    int walls = 0;
                    foreach (var f in BlockFacing.HORIZONTALS) if (Solid(pos.AddCopy(f))) walls++;
                    // The mouth must open to the outside: at least one side free.
                    if (walls < 2 || walls > 3) continue;
                    if (mod.Bodies.InClaim(pos)) continue;
                    int score = walls * 2 + (top - y);
                    if (score > bestScore) { bestScore = score; best = pos.Copy(); }
                }
            }
            return best;
        }

        static bool Diggable(Block b)
        {
            string path = b?.Code?.Path ?? "";
            return path.StartsWith("soil-") || path.StartsWith("clay-") || path.StartsWith("peat-") || path.StartsWith("forestfloor") || path.StartsWith("rawclay");
        }

        /// <summary>
        /// Finds a bank (ground rising 2+ blocks next to lower ground) and tunnels into it: width x height x depth.
        /// Returns the den's floor at its back, or null.
        /// </summary>
        BlockPos Dig(double x0, double z0, int r, int width, int height, int depth)
        {
            for (int i = 0; i < 40; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int low = Surface(x, z);
                if (low <= 0) continue;
                foreach (var f in BlockFacing.HORIZONTALS)
                {
                    int hx = x + f.Normali.X, hz = z + f.Normali.Z;
                    int high = Surface(hx, hz);
                    if (high - low < height + 1) continue;
                    // Every block to remove must be diggable, with solid roof above the tunnel, and not claimed.
                    var cells = new List<BlockPos>();
                    bool ok = true;
                    for (int d = 1; d <= depth && ok; d++)
                        for (int w = 0; w < width && ok; w++)
                            for (int yy = 1; yy <= height && ok; yy++)
                            {
                                var side = f.Index % 2 == 0 ? BlockFacing.EAST : BlockFacing.NORTH;
                                var c = new BlockPos(x + f.Normali.X * d + side.Normali.X * w, low + yy, z + f.Normali.Z * d + side.Normali.Z * w);
                                var b = Ba.GetBlock(c);
                                if (b.Id == 0) continue;
                                if (!Diggable(b) || mod.Bodies.InClaim(c)) ok = false;
                                else cells.Add(c);
                            }
                    if (!ok || cells.Count == 0) continue;
                    var back = new BlockPos(x + f.Normali.X * depth, low + 1, z + f.Normali.Z * depth);
                    if (!Solid(back.AddCopy(0, height, 0))) continue;
                    foreach (var c in cells) { Ba.SetBlock(0, c); Ba.TriggerNeighbourBlockUpdate(c); }
                    Dug++;
                    return back;
                }
            }
            return null;
        }

        BlockPos Tree(double x0, double z0, int r)
        {
            var pos = new BlockPos(0, 0, 0);
            for (int i = 0; i < 60; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int y = Surface(x, z);
                if (y <= 0) continue;
                // A trunk standing next to this ground.
                foreach (var f in BlockFacing.HORIZONTALS)
                {
                    pos.Set(x + f.Normali.X, y + 1, z + f.Normali.Z);
                    string path = Ba.GetBlock(pos)?.Code?.Path ?? "";
                    if (path.StartsWith("log-grown") || path.StartsWith("log-") && path.EndsWith("-ud")) return new BlockPos(x, y + 1, z);
                }
            }
            return null;
        }

        /// <summary>The top of a tree's crown: a leaf block with open air above it.</summary>
        BlockPos Crown(double x0, double z0, int r)
        {
            var pos = new BlockPos(0, 0, 0);
            for (int i = 0; i < 50; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int top = Ba.GetRainMapHeightAt(x, z);
                pos.Set(x, top, z);
                string path = Ba.GetBlock(pos)?.Code?.Path ?? "";
                if (!path.StartsWith("leaves")) continue;
                if (mod.Bodies.InClaim(pos)) continue;
                if (!Air(pos.UpCopy())) continue;
                return pos.UpCopy();
            }
            return null;
        }

        // ---------------- nests with eggs ----------------
        /// <summary>
        /// Puts this season's eggs in the world: a wild nest block at the nest site showing the eggs being sat on (up to 4),
        /// kept in step with the record, and cleared when the season is over. Never in a land claim, never over anything solid.
        /// </summary>
        public void Nest(Herd h, SpeciesProfile p)
        {
            int eggs = 0;
            foreach (var m in h.M) if (!m.Male && m.DueDay > 0 && !m.Taken) eggs += Math.Max(0, m.LitterDue);
            if (h.NestPlaced)
            {
                var at = new BlockPos(h.NX, h.NY, h.NZ);
                if (sapi.WorldManager.GetMapChunk(h.NX / 32, h.NZ / 32) == null) return;
                var b = Ba.GetBlock(at);
                if (b?.Code?.Domain != "livingwild" || !(b.Code.Path.StartsWith("wildnest"))) { h.NestPlaced = false; return; }
                if (!h.HasDen || eggs == 0 && h.Mode != "den")
                {
                    Ba.SetBlock(0, at);
                    h.NestPlaced = false;
                    return;
                }
                string want = Math.Min(4, eggs).ToString();
                if (b.Variant["eggs"] != want)
                {
                    var nb = sapi.World.GetBlock(new AssetLocation("livingwild:wildnest-" + want));
                    if (nb != null) Ba.ExchangeBlock(nb.Id, at);
                }
                return;
            }
            if (eggs == 0 || !h.HasDen || !h.DenPlaced) return;
            if (sapi.WorldManager.GetMapChunk((int)Math.Floor(h.DX / 32), (int)Math.Floor(h.DZ / 32)) == null) return;
            var block = sapi.World.GetBlock(new AssetLocation("livingwild:wildnest-" + Math.Min(4, eggs)));
            if (block == null) return;
            var pos = new BlockPos((int)Math.Floor(h.DX), (int)Math.Round(h.DY), (int)Math.Floor(h.DZ));
            for (int k = 0; k < 6; k++)
            {
                var below = pos.DownCopy();
                var under = Ba.GetBlock(below);
                bool standable = under != null && under.Id != 0 && !under.IsLiquid() && (under.SideSolid[BlockFacing.UP.Index] || (under.Code?.Path ?? "").StartsWith("leaves"));
                if (Air(pos) && standable && !mod.Bodies.InClaim(pos))
                {
                    Ba.SetBlock(block.Id, pos);
                    h.NX = pos.X; h.NY = pos.Y; h.NZ = pos.Z; h.NestPlaced = true;
                    return;
                }
                if (!standable) pos.Y--; else pos.Y++;
            }
        }

        BlockPos High(double x0, double z0, int r)
        {
            BlockPos best = null; int bestY = int.MinValue;
            for (int i = 0; i < 40; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int y = Surface(x, z);
                if (y <= 0) continue;
                int drop = 0;
                foreach (var f in BlockFacing.HORIZONTALS) drop = Math.Max(drop, y - Surface(x + f.Normali.X * 2, z + f.Normali.Z * 2));
                int score = y + drop * 3;
                if (score > bestY) { bestY = score; best = new BlockPos(x, y + 1, z); }
            }
            return best;
        }

        BlockPos Cover(double x0, double z0, int r)
        {
            for (int i = 0; i < 40; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int y = Surface(x, z);
                if (y <= 0) continue;
                for (int k = 2; k <= 8; k++)
                {
                    string path = Ba.GetBlock(new BlockPos(x, y + k, z))?.Code?.Path ?? "";
                    if (path.StartsWith("leaves") || path.StartsWith("leavesbranchy")) return new BlockPos(x, y + 1, z);
                }
            }
            return null;
        }

        BlockPos Grass(double x0, double z0, int r)
        {
            for (int i = 0; i < 40; i++)
            {
                int x = (int)(x0 + (rng.NextDouble() * 2 - 1) * r), z = (int)(z0 + (rng.NextDouble() * 2 - 1) * r);
                int y = Surface(x, z);
                if (y <= 0) continue;
                string path = Ba.GetBlock(new BlockPos(x, y + 1, z))?.Code?.Path ?? "";
                if (path.StartsWith("tallgrass")) return new BlockPos(x, y + 1, z);
            }
            return null;
        }
    }
}
