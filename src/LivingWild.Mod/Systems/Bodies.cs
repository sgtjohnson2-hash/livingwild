using System;
using System.Collections.Generic;
using System.Linq;
using LivingWild.Core;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace LivingWild.Mod.Systems
{
    /// <summary>
    /// Keeps the records and the world's real animals in step:
    /// - herd members get bodies when their land is loaded, and lose them into the record when it isn't;
    /// - the game's own wild animals (worldgen, near-player spawns, vanilla births, babies growing up) join the herds;
    /// - a body that dies in the world dies in the record (and feeds the herd that killed it);
    /// - bodies the game isn't simulating (nobody near) are moved along with their herd's life on paper.
    /// Bodies are ordinary vanilla entities with their own AI; this only decides when and where they exist.
    /// </summary>
    public class Bodies
    {
        public const string AttrHerd = "livingwildHerd", AttrMember = "livingwildMember", AttrSerial = "livingwildSerial";
        readonly ICoreServerAPI sapi;
        readonly LivingWildSystem mod;
        Ecosystem Eco => mod.Eco;
        Catalog Cat => mod.Catalog;
        LivingWildConfig Cfg => mod.Config;
        bool spawning;
        /// <summary>Babies the grow behaviour just replaced: the adult body that appears next to them takes their place.</summary>
        readonly List<(long herd, int member, Vec3d at, double time)> growing = new();
        readonly Queue<long> removeQueue = new();
        readonly Random rng = new();
        int cursor;
        List<long> order = new();
        public int Spawned, Adopted, Removed, Moved, DiedInWorld;

        public Bodies(ICoreServerAPI api, LivingWildSystem mod)
        {
            sapi = api;
            this.mod = mod;
            api.Event.OnEntitySpawn += e => OnAppear(e, false);
            api.Event.OnEntityLoaded += e => OnAppear(e, true);
            api.Event.OnEntityDespawn += OnDespawn;
        }

        double Today => sapi.World.Calendar.TotalDays;
        double Now => sapi.World.ElapsedMilliseconds / 1000.0;

        // ---------------- the game's entities appearing ----------------
        void OnAppear(Entity e, bool fromDisk)
        {
            if (e is not EntityAgent agent || e is EntityPlayer || Cfg == null || !Cfg.Enabled || e.Api?.Side != EnumAppSide.Server) return;
            string code = e.Code?.ToString();
            if (code == null || !Cat.ByCode.TryGetValue(code, out var info)) return;
            if (Cfg.Disabled.Contains(info.Sp)) return;
            long herdId = e.Attributes.GetLong(AttrHerd, 0);
            if (herdId != 0)
            {
                // One of ours, spawned by us or loaded back with its chunk. Stale copies (the herd moved on, the animal died
                // on paper, a newer body was made) are taken away; the record is the truth.
                int mid = e.Attributes.GetInt(AttrMember), serial = e.Attributes.GetInt(AttrSerial);
                var m = Eco.Herds.TryGetValue(herdId, out var h) ? h.M.Find(x => x.Id == mid) : null;
                if (m == null || m.Serial != serial || (m.EntityId != 0 && m.EntityId != e.EntityId && !spawning && sapi.World.GetEntityById(m.EntityId) is { Alive: true }))
                {
                    if (spawning) return;
                    // It may have changed groups while stored (left home, joined a winter herd): find it by its body.
                    foreach (var oh in Eco.HerdsNear(e.Pos.X, e.Pos.Z, 400))
                    {
                        var om = oh.M.Find(x => x.EntityId == e.EntityId);
                        if (om == null) continue;
                        Label(e, oh, om);
                        om.Loaded = true;
                        Keep(e, oh);
                        return;
                    }
                    removeQueue.Enqueue(e.EntityId);
                    return;
                }
                m.EntityId = e.EntityId;
                m.Loaded = true;
                Keep(e, h);
                return;
            }
            if (fromDisk && !Cfg.AdoptGameSpawns) return;
            if (!Wild(e)) return;
            sapi.Event.EnqueueMainThreadTask(() => Adopt(e, info), "livingwild-adopt");
        }

        /// <summary>Not a pet, not bred by a player, not released from a trap, not tied, not in someone's land claim.</summary>
        bool Wild(Entity e)
        {
            if (e.WatchedAttributes.GetInt("generation", 0) > 0) return false;
            if (e.WatchedAttributes.HasAttribute("ownedby") || e.Attributes.HasAttribute("totalDaysReleased")) return false;
            if (e.WatchedAttributes.HasAttribute("wyrmbondTamed") || e.WatchedAttributes.HasAttribute("wyrmbondCaptiveOf")) return false;
            if (Blight.IsTurned(e)) return false;
            string code = e.Code?.Path ?? "";
            if (code.Contains("tamed")) return false;
            if (InClaim(e.Pos.AsBlockPos)) return false;
            return true;
        }

        public bool InClaim(BlockPos pos)
        {
            var claims = sapi.WorldManager.LandClaims;
            if (claims == null) return false;
            foreach (var c in claims) if (c.PositionInside(pos)) return true;
            return false;
        }

        void Adopt(Entity e, CodeInfo info)
        {
            if (!e.Alive || e.Attributes.GetLong(AttrHerd, 0) != 0) return;
            double today = Today;
            // A baby that just grew up: the new adult takes its place in the record.
            for (int i = growing.Count - 1; i >= 0; i--)
            {
                var g = growing[i];
                if (Now - g.time > 30) { growing.RemoveAt(i); continue; }
                if (g.at.SquareDistanceTo(e.Pos.XYZ) > 9 || !Eco.Herds.TryGetValue(g.herd, out var gh) || gh.Sp != info.Sp) continue;
                var gm = gh.M.Find(x => x.Id == g.member);
                growing.RemoveAt(i);
                if (gm == null) break;
                if (info.Male != null) gm.Male = info.Male.Value;
                Attach(e, gh, gm);
                return;
            }
            var p = Eco.Profiles[info.Sp].For(info.Type);
            var h = Eco.HerdsNear(e.Pos.X, e.Pos.Z, Math.Min(96, p.HomeRange * 0.6))
                .Where(x => x.Sp == info.Sp && x.Type == info.Type && x.M.Count < Math.Max(2, p.GroupMax) && x.Mode != "hibernate")
                .OrderBy(x => (x.X - e.Pos.X) * (x.X - e.Pos.X) + (x.Z - e.Pos.Z) * (x.Z - e.Pos.Z)).FirstOrDefault();
            if (h == null)
            {
                h = Eco.AddHerd(info.Sp, info.Type, e.Pos.X, e.Pos.Z, today);
                h.Y = e.Pos.Y;
                h.Note(today, "first seen here");
            }
            double born = info.Young
                ? today - rng.NextDouble() * Cat.BabyDays(info.Sp, info.Type) * 0.8
                : today - (Eco.Days(p.MaturityDays) + rng.NextDouble() * p.LifespanYears * Eco.S.DaysPerYear * 0.4);
            var m = h.Add(info.Male ?? rng.NextDouble() < 0.5, born, 0.65);
            if (info.Young) m.Mother = h.M.Where(x => !x.Male && x != m && x.AgeDays(today) > Eco.Days(p.MaturityDays)).Select(x => x.Id).FirstOrDefault();
            if (p.Social is Social.Pack or Social.Pair or Social.Harem && !info.Young && !h.M.Any(x => x.Breeder && x.Male == m.Male)) m.Breeder = true;
            Attach(e, h, m);
            Adopted++;
        }

        void Attach(Entity e, Herd h, Member m)
        {
            m.Serial++;
            m.EntityId = e.EntityId;
            m.Loaded = true;
            m.BX = e.Pos.X; m.BY = e.Pos.Y; m.BZ = e.Pos.Z;
            e.Attributes.SetLong(AttrHerd, h.Id);
            e.Attributes.SetInt(AttrMember, m.Id);
            e.Attributes.SetInt(AttrSerial, m.Serial);
            Keep(e, h);
        }

        static void Label(Entity e, Herd h, Member m)
        {
            e.Attributes.SetLong(AttrHerd, h.Id);
            e.Attributes.SetInt(AttrMember, m.Id);
            e.Attributes.SetInt(AttrSerial, m.Serial);
        }

        void Keep(Entity e, Herd h)
        {
            Persist.Strip(e);
            if (e is EntityAgent a) a.HerdId = h.Id;
            e.WatchedAttributes.SetString("livingwildGroup", h.Name ?? "");
        }

        // ---------------- the game's entities leaving ----------------
        void OnDespawn(Entity e, EntityDespawnData data)
        {
            if (e?.Api?.Side != EnumAppSide.Server) return;
            long herdId = e.Attributes?.GetLong(AttrHerd, 0) ?? 0;
            if (herdId == 0 || !Eco.Herds.TryGetValue(herdId, out var h)) return;
            int mid = e.Attributes.GetInt(AttrMember);
            var m = h.M.Find(x => x.Id == mid);
            if (m == null || m.EntityId != e.EntityId) return;
            var reason = data?.Reason ?? EnumDespawnReason.Removed;
            switch (reason)
            {
                case EnumDespawnReason.Death:
                {
                    var src = data.DamageSourceForDeath;
                    var killer = src?.GetCauseEntity() ?? src?.SourceEntity;
                    Herd killerHerd = null;
                    string cause = "died";
                    if (killer != null)
                    {
                        long kh = killer.Attributes?.GetLong(AttrHerd, 0) ?? 0;
                        if (kh != 0) Eco.Herds.TryGetValue(kh, out killerHerd);
                        cause = killer is EntityPlayer ep ? "killed by " + (ep.Player?.PlayerName ?? "a player") : "killed by " + (killer.Code?.Path ?? "something");
                    }
                    else if (src != null) cause = "died (" + src.Type.ToString().ToLowerInvariant() + ")";
                    m.EntityId = 0;
                    if (killerHerd != null && killerHerd != h)
                    {
                        var p = Eco.Profiles[h.Sp].For(h.Type);
                        killerHerd.Larder += p.BodyKg * 0.6 * (m.AgeDays(Today) < Eco.Days(p.MaturityDays) * 0.5 ? 0.25 : 1);
                        killerHerd.Kills++;
                        killerHerd.LastKill = Today;
                    }
                    Eco.Kill(h, m, cause, killerHerd, Today);
                    if (killerHerd == null) h.Note(Today, (m.Male ? "a male " : "a female ") + cause);
                    if (h.M.Count == 0) Eco.RemoveHerd(h);
                    DiedInWorld++;
                    break;
                }
                case EnumDespawnReason.Expire:
                    // The grow behaviour swaps a baby for an adult: the adult appears right after at the same spot.
                    growing.Add((h.Id, m.Id, e.Pos.XYZ, Now));
                    m.EntityId = 0; m.Loaded = m.Active = false;
                    break;
                case EnumDespawnReason.Unload:
                    // Saved with its chunk; it comes back when the chunk loads (and is checked against the record then).
                    m.Loaded = m.Active = false;
                    m.Blight = Math.Max(m.Blight, Blight.BodyInfection(e));
                    m.BX = e.Pos.X; m.BY = e.Pos.Y; m.BZ = e.Pos.Z;
                    break;
                default:
                    if (!ourRemoval) { m.EntityId = 0; m.Loaded = m.Active = false; }
                    break;
            }
        }

        bool ourRemoval;

        void Remove(Entity e)
        {
            ourRemoval = true;
            try { sapi.World.DespawnEntity(e, new EntityDespawnData { Reason = EnumDespawnReason.Removed }); }
            finally { ourRemoval = false; }
            Removed++;
        }

        // ---------------- every second ----------------
        /// <summary>Refreshes what each body is doing, then makes and moves bodies within the per-second allowance.</summary>
        public void Tick(double factor, int bodiesAllowed)
        {
            while (removeQueue.Count > 0)
            {
                var e = sapi.World.GetEntityById(removeQueue.Dequeue());
                if (e != null && e.Alive) Remove(e);
            }
            var players = sapi.World.AllOnlinePlayers.Where(p => p.Entity != null).Select(p => p.Entity.Pos.XYZ).ToList();
            double today = Today;
            if (cursor >= order.Count) { order = Eco.Herds.Keys.ToList(); cursor = 0; }
            int budgetHerds = (int)Math.Max(50, 600 * factor);
            int made = 0;
            for (int n = 0; n < budgetHerds && cursor < order.Count; n++)
            {
                if (!Eco.Herds.TryGetValue(order[cursor++], out var h)) continue;
                Sync(h, players, today, ref made, bodiesAllowed);
            }
        }

        bool ColumnLoaded(double x, double z) => sapi.WorldManager.GetMapChunk((int)Math.Floor(x / 32), (int)Math.Floor(z / 32)) != null;

        bool NearPlayer(List<Vec3d> players, double x, double z, double r)
        {
            foreach (var p in players) if ((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < r * r) return true;
            return false;
        }

        void Sync(Herd h, List<Vec3d> players, double today, ref int made, int allowed)
        {
            var p = Eco.Profile(h);
            if (p == null || Cfg.Disabled.Contains(h.Sp) || !Cat.Has(h.Sp, h.Type)) return;
            // 1. Where are the bodies, and is the game simulating them?
            double sx = 0, sy = 0, sz = 0; int active = 0;
            foreach (var m in h.M.ToList())
            {
                m.Loaded = m.Active = false;
                if (m.EntityId == 0) continue;
                var e = sapi.World.GetEntityById(m.EntityId);
                if (e == null || !e.Alive)
                {
                    // Not loaded: either stored with an unloaded chunk, or gone. If its chunk is loaded it's gone.
                    if (e == null && ColumnLoaded(m.BX, m.BZ) && !ColumnLoadedRecently(m.BX, m.BZ)) m.EntityId = 0;
                    continue;
                }
                m.Loaded = true;
                m.Active = e.State == EnumEntityState.Active;
                // Members change groups and numbers on paper (leaving home, merging, splitting): keep the body's label true.
                if (e.Attributes.GetLong(AttrHerd, 0) != h.Id || e.Attributes.GetInt(AttrMember) != m.Id) { Label(e, h, m); if (e is EntityAgent ag) ag.HerdId = h.Id; }
                m.BX = e.Pos.X; m.BY = e.Pos.Y; m.BZ = e.Pos.Z;
                if (mod.Blight != null && mod.Blight.Sync(e, h, m)) continue;
                if (m.Active) { sx += m.BX; sy += m.BY; sz += m.BZ; active++; }
            }
            if (!Eco.Herds.ContainsKey(h.Id) || h.M.Count == 0) { if (h.M.Count == 0) Eco.RemoveHerd(h); return; }
            if (active > 0)
            {
                // The game is living this herd's life right now: the record follows the bodies.
                Eco.MoveHerd(h, sx / active, sz / active);
                h.Y = sy / active;
            }
            if (p.LaysEggs) mod.Dens.Nest(h, p);
            if (!ColumnLoaded(h.X, h.Z)) return;
            bool denTime = h.Mode is "den" or "hibernate" || Resting(p, sapi.World.Calendar.HourOfDay);
            double cx = h.HasDen && h.DenPlaced && denTime ? h.DX : h.X, cz = h.HasDen && h.DenPlaced && denTime ? h.DZ : h.Z;
            double spread = h.HasDen && h.DenPlaced && denTime ? 3 : Math.Min(24, 4 + h.M.Count * 1.5);

            foreach (var m in h.M)
            {
                // 2. Hibernating in its den, or away for the winter: take its body away where nobody sees.
                if (h.Mode is "hibernate" or "away")
                {
                    if (m.Loaded && !m.Active && !NearPlayer(players, m.BX, m.BZ, Cfg.NoPopRadius)) { var e = sapi.World.GetEntityById(m.EntityId); if (e != null) Remove(e); m.EntityId = 0; m.Loaded = false; }
                    continue;
                }
                // 3. A body the game isn't simulating, far from where its herd now is on paper: bring it along.
                if (m.Loaded && !m.Active)
                {
                    double d2 = (m.BX - cx) * (m.BX - cx) + (m.BZ - cz) * (m.BZ - cz);
                    if (d2 > Math.Pow(spread + 24, 2) && !NearPlayer(players, m.BX, m.BZ, Cfg.NoPopRadius) && !NearPlayer(players, cx, cz, Cfg.NoPopRadius))
                    {
                        var e = sapi.World.GetEntityById(m.EntityId);
                        if (e != null && !InClaim(e.Pos.AsBlockPos))
                        {
                            var spot = Spot(cx, cz, spread, p, players);
                            if (spot != null) { e.TeleportToDouble(spot.X, spot.Y, spot.Z); m.BX = spot.X; m.BY = spot.Y; m.BZ = spot.Z; Moved++; }
                            else { Remove(e); m.EntityId = 0; m.Loaded = false; }
                        }
                    }
                    continue;
                }
                if (m.Loaded || made >= allowed) continue;
                if (p.Flies && h.M.IndexOf(m) >= Math.Ceiling(h.M.Count * Cfg.FlyerBodyShare)) continue;
                // 4. A member with no body here: make one (if its stored body is far away, that copy is retired when it loads).
                if (m.EntityId != 0 && !ColumnLoaded(m.BX, m.BZ) && (m.BX - h.X) * (m.BX - h.X) + (m.BZ - h.Z) * (m.BZ - h.Z) < 64 * 64) continue;
                string code = Cat.CodeFor(Eco, h, m, today);
                if (code == null) continue;
                var at = Spot(cx, cz, spread, p, players);
                if (at == null) continue;
                if (Spawn(h, m, code, at, today)) made++;
            }
        }

        readonly Dictionary<long, double> columnLoadedAt = new();
        public void ColumnLoadedNow(int cx, int cz) => columnLoadedAt[((long)cx << 32) | (uint)cz] = Now;
        bool ColumnLoadedRecently(double x, double z)
        {
            long k = ((long)(int)Math.Floor(x / 32) << 32) | (uint)(int)Math.Floor(z / 32);
            return columnLoadedAt.TryGetValue(k, out var t) && Now - t < 20;
        }

        static bool Resting(SpeciesProfile p, double hour) => p.Activity switch
        {
            Activity.Nocturnal => hour >= 7 && hour < 18,
            Activity.Diurnal => hour >= 20 || hour < 5,
            Activity.Crepuscular => hour >= 10 && hour < 16 || hour >= 0 && hour < 3,
            _ => false,
        };

        bool Spawn(Herd h, Member m, string code, Vec3d at, double today)
        {
            var type = sapi.World.GetEntityType(new AssetLocation(code));
            if (type == null) return false;
            var e = sapi.World.ClassRegistry.CreateEntity(type);
            if (e == null) return false;
            e.Pos.SetPos(at.X, at.Y, at.Z);
            e.Pos.Yaw = (float)(rng.NextDouble() * GameMath.TWOPI);
            m.Serial++;
            e.Attributes.SetLong(AttrHerd, h.Id);
            e.Attributes.SetInt(AttrMember, m.Id);
            e.Attributes.SetInt(AttrSerial, m.Serial);
            // A baby body carries on growing from its real age.
            var grow = new TreeAttribute();
            grow.SetDouble("timeSpawned", m.Born * sapi.World.Calendar.HoursPerDay);
            e.WatchedAttributes.SetAttribute("grow", grow);
            e.WatchedAttributes.SetDouble("birthTotalDays", m.Born);
            spawning = true;
            try { sapi.World.SpawnEntity(e); }
            finally { spawning = false; }
            m.EntityId = e.EntityId;
            m.Loaded = true;
            m.BX = at.X; m.BY = at.Y; m.BZ = at.Z;
            Keep(e, h);
            Spawned++;
            return true;
        }

        /// <summary>A free, dry, loaded spot on the ground near (x,z), away from players and land claims.</summary>
        public Vec3d Spot(double x, double z, double spread, SpeciesProfile p, List<Vec3d> players)
        {
            if (p.Aquatic) return WaterSpot(x, z, Math.Max(spread, 12), p, players);
            var ba = sapi.World.BlockAccessor;
            for (int i = 0; i < 10; i++)
            {
                double ang = rng.NextDouble() * Math.PI * 2, d = spread * Math.Sqrt(rng.NextDouble());
                int bx = (int)Math.Floor(x + Math.Cos(ang) * d), bz = (int)Math.Floor(z + Math.Sin(ang) * d);
                if (!ColumnLoaded(bx, bz)) continue;
                if (players != null && NearPlayer(players, bx, bz, Cfg.NoPopRadius)) continue;
                int y = Ground(bx, bz);
                if (y <= 0) continue;
                var pos = new BlockPos(bx, y + 1, bz);
                if (InClaim(pos)) continue;
                return new Vec3d(bx + 0.5, y + 1, bz + 0.5);
            }
            return null;
        }

        /// <summary>Somewhere under water of the fish's kind (fresh / salt; reef fish keep near the bed) near (x,z), or null.</summary>
        Vec3d WaterSpot(double x, double z, double spread, SpeciesProfile p, List<Vec3d> players)
        {
            var ba = sapi.World.BlockAccessor;
            var pos = new BlockPos(0, 0, 0);
            bool salt = p.Water is "salt" or "reef";
            for (int i = 0; i < 14; i++)
            {
                double ang = rng.NextDouble() * Math.PI * 2, d = (i < 10 ? spread : spread * 2) * Math.Sqrt(rng.NextDouble());
                int bx = (int)Math.Floor(x + Math.Cos(ang) * d), bz = (int)Math.Floor(z + Math.Sin(ang) * d);
                if (!ColumnLoaded(bx, bz)) continue;
                if (players != null && NearPlayer(players, bx, bz, Math.Min(16, Cfg.NoPopRadius))) continue;
                int top = ba.GetRainMapHeightAt(bx, bz);
                pos.Set(bx, top, bz);
                bool Wet(int y) { pos.Y = y; var f = ba.GetBlock(pos, BlockLayersAccess.Fluid); if (f == null || !f.IsLiquid()) return false; string path = f.Code?.Path ?? ""; return salt ? path.StartsWith("saltwater") : path.StartsWith("water"); }
                int y0 = top;
                if (!Wet(y0)) { y0 = top - 1; if (!Wet(y0)) continue; }
                int y1 = y0;
                while (y1 > 1 && y0 - y1 < 40 && Wet(y1 - 1)) y1--;
                if (y0 - y1 < 1) continue;
                pos.Set(bx, y0, bz);
                if (InClaim(pos)) continue;
                // Bottom fish and reef fish near the bed, the rest anywhere in the column below the surface.
                int y = p.Water == "reef" || p.Activity == Activity.Nocturnal ? y1 + rng.Next(0, Math.Max(1, Math.Min(3, y0 - y1))) : y1 + rng.Next(0, Math.Max(1, y0 - y1));
                return new Vec3d(bx + 0.5, y + 0.2, bz + 0.5);
            }
            return null;
        }

        /// <summary>Top solid, non-leaf, non-liquid block with two free blocks above, or -1.</summary>
        public int Ground(int x, int z)
        {
            var ba = sapi.World.BlockAccessor;
            int top = ba.GetRainMapHeightAt(x, z);
            var pos = new BlockPos(x, top, z);
            for (int y = top; y > Math.Max(1, top - 24); y--)
            {
                pos.Y = y;
                var b = ba.GetBlock(pos);
                if (b == null || b.Id == 0) continue;
                if (b.IsLiquid() || ba.GetBlock(pos, BlockLayersAccess.Fluid)?.IsLiquid() == true) return -1;
                string path = b.Code?.Path ?? "";
                if (path.StartsWith("leaves") || path.StartsWith("log") || path.StartsWith("tallgrass") || path.StartsWith("flower") || path.StartsWith("snowlayer") || b.CollisionBoxes == null || b.CollisionBoxes.Length == 0) continue;
                if (Free(ba, x, y + 1, z) && Free(ba, x, y + 2, z)) return y;
                return -1;
            }
            return -1;
        }

        static bool Free(IBlockAccessor ba, int x, int y, int z)
        {
            var pos = new BlockPos(x, y, z);
            var b = ba.GetBlock(pos);
            if (b == null) return false;
            if (b.IsLiquid() || ba.GetBlock(pos, BlockLayersAccess.Fluid)?.IsLiquid() == true) return false;
            return b.Id == 0 || b.CollisionBoxes == null || b.CollisionBoxes.Length == 0;
        }

        /// <summary>The ecology killed or removed a member on paper: its body goes too, unless someone is watching.</summary>
        public void OnRecordDeath(Herd h, Member m, string cause)
        {
            if (m.EntityId == 0) return;
            var e = sapi.World.GetEntityById(m.EntityId);
            m.EntityId = 0;
            if (e == null || !e.Alive) return;
            if (cause.StartsWith("rose as")) return; // the blight's now: Blight.Sync already let it go
            if (cause.StartsWith("killed"))
            {
                // A kill leaves a carcass for scavengers and knights to butcher.
                e.Die(EnumDespawnReason.Death, new DamageSource { Source = EnumDamageSource.Entity, Type = EnumDamageType.SlashingAttack });
                return;
            }
            Remove(e);
        }
    }
}
