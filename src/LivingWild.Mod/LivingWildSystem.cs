using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using LivingWild.Core;
using LivingWild.Mod.Systems;
using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;


namespace LivingWild.Mod
{
    /// <summary>
    /// Living Wild: every wild herd, pack and den in the world lives on as a record (Core.Ecosystem) whether or not anyone
    /// is near; the records become real animals when their land is loaded. See README.md.
    /// </summary>
    public class LivingWildSystem : ModSystem, ISimEvents
    {
        public const string ConfigFile = "livingwild.json";
        const string SaveKey = "livingwild-eco";
        public static LivingWildSystem Instance;
        ICoreServerAPI sapi;
        public LivingWildConfig Config;
        public Ecosystem Eco;
        public Catalog Catalog;
        public Bodies Bodies;
        public Dens Dens;
        public LoadGovernor Governor;
        public Blight Blight;
        readonly Queue<(int cx, int cz)> sampleQueue = new();
        readonly Dictionary<long, int> regionSampled = new();
        int simCursor;
        List<long> simOrder = new();
        double lastMs, msLastSecond;
        long ticks;

        public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

        public override void StartServerSide(ICoreServerAPI api)
        {
            sapi = api;
            Instance = this;
            LoadConfig();
            Governor = new LoadGovernor(api);
            Catalog = new Catalog(api);
            api.Event.SaveGameLoaded += Load;
            api.Event.GameWorldSave += Save;
            api.Event.ChunkColumnLoaded += (coord, chunks) => { sampleQueue.Enqueue((coord.X, coord.Y)); Bodies?.ColumnLoadedNow(coord.X, coord.Y); };
            api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, Start);
            RegisterCommands();
        }

        public override void Dispose()
        {
            if (sapi != null) Publish(false);
            Instance = null;
            base.Dispose();
        }

        static readonly JsonSerializerSettings ConfigJson = new() { ObjectCreationHandling = ObjectCreationHandling.Replace };

        void LoadConfig()
        {
            string path = System.IO.Path.Combine(GamePaths.ModConfig, ConfigFile);
            try { Config = System.IO.File.Exists(path) ? JsonConvert.DeserializeObject<LivingWildConfig>(System.IO.File.ReadAllText(path), ConfigJson) : null; }
            catch (Exception e)
            {
                sapi.Logger.Error("[livingwild] {0} is broken ({1}); using defaults and not overwriting it.", ConfigFile, e.Message);
                Config = new LivingWildConfig();
                return;
            }
            Config ??= new LivingWildConfig();
            sapi.StoreModConfig(Config, ConfigFile);
        }

        // ---------------- save and load ----------------
        void Load()
        {
            var data = sapi.WorldManager.SaveGame.GetData(SaveKey);
            try { Eco = data == null ? null : JsonConvert.DeserializeObject<Ecosystem>(Encoding.UTF8.GetString(data), new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace }); }
            catch (Exception e) { sapi.Logger.Error("[livingwild] Saved herds could not be read ({0}); starting a fresh ecosystem.", e.Message); Eco = null; }
            Eco ??= new Ecosystem();
            ApplySettings();
            Eco.Profiles = new();
            foreach (var p in Ecology.Defaults())
            {
                if (Config.Overrides.TryGetValue(p.Key, out var o)) o.Apply(p);
                foreach (var (k, ov) in Config.Overrides) if (k.StartsWith(p.Key + "-")) p.UserByType[k.Substring(p.Key.Length + 1)] = ov;
                Eco.Profiles[p.Key] = p;
            }
            Eco.Events = this;
            Eco.YearFrac = YearFrac;
            Eco.RebuildIndex();
        }

        void ApplySettings()
        {
            Eco.S.Abundance = Config.Abundance;
            Eco.S.SeedFill = Config.SeedFill;
            Eco.S.Predation = Config.Predation;
            Eco.S.DaysPerYear = sapi.World.Calendar.DaysPerYear;
        }

        void Save()
        {
            if (Eco == null) return;
            sapi.WorldManager.SaveGame.StoreData(SaveKey, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(Eco)));
        }

        void Start()
        {
            if (Eco == null) Load();
            Catalog.Build(Eco);
            Bodies = new Bodies(sapi, this);
            Dens = new Dens(sapi, this);
            Blight = new Blight(sapi, this);
            sapi.Logger.Notification("[livingwild] {0} herds on record; tracking {1} animal types: {2}", Eco.Herds.Count, Eco.Habitats.Count, string.Join(", ", Catalog.Report.Take(80)));
            Publish(true);
            sapi.Event.RegisterGameTickListener(Tick, 1000, 1500);
        }

        double YearFrac(double x, double z, double day)
        {
            double yf = day / Eco.S.DaysPerYear;
            yf -= Math.Floor(yf);
            try
            {
                if (sapi.World.Calendar.GetHemisphere(new BlockPos((int)x, sapi.World.SeaLevel, (int)z)) == EnumHemisphere.South) yf = (yf + 0.5) % 1;
            }
            catch { }
            return yf;
        }

        // ---------------- the second-by-second loop ----------------
        void Tick(float dt)
        {
            if (!Config.Enabled || Eco == null) return;
            var sw = Stopwatch.StartNew();
            double factor = Governor.Factor;
            double budget = Math.Max(1, Config.BudgetMsPerSecond * factor);
            Eco.S.DaysPerYear = sapi.World.Calendar.DaysPerYear;
            double today = sapi.World.Calendar.TotalDays;

            // 1. Learn the land that loaded: climate, height, water, per region.
            while (sampleQueue.Count > 0 && sw.Elapsed.TotalMilliseconds < budget * 0.25) Sample(sampleQueue.Dequeue(), today);

            Blight.Tick();
            // 2. Bodies: follow them, make them, move them.
            Bodies.Tick(factor, (int)Math.Max(1, Config.BodiesPerSecond * factor));

            // 3. The record: each herd lives its days, a slice per second.
            if (simCursor >= simOrder.Count) { simOrder = Eco.Herds.Keys.ToList(); simCursor = 0; }
            while (simCursor < simOrder.Count && sw.Elapsed.TotalMilliseconds < budget)
            {
                if (!Eco.Herds.TryGetValue(simOrder[simCursor++], out var h)) continue;
                Eco.Advance(h, today);
                if (Eco.Herds.ContainsKey(h.Id) && h.HasDen && !h.DenPlaced) { var p = Eco.Profile(h); if (p != null) Dens.Place(h, p); }
            }
            lastMs = sw.Elapsed.TotalMilliseconds;
            msLastSecond = lastMs;
            Governor.Spent(lastMs);
            ticks++;
        }

        void Sample((int cx, int cz) c, double today)
        {
            int rs = Eco.S.RegionSize;
            int rx = (int)Math.Floor(c.cx * 32.0 / rs), rz = (int)Math.Floor(c.cz * 32.0 / rs);
            long key = Ecosystem.RegionKey(rx, rz);
            regionSampled.TryGetValue(key, out int n);
            var r = Eco.GetOrAddRegion(rx, rz);
            if (n >= 24 && r.Seeded) return;
            var mc = sapi.WorldManager.GetMapChunk(c.cx, c.cz);
            if (mc?.RainHeightMap == null) return;
            int lx = 8 + (n * 7) % 16, lz = 8 + (n * 11) % 16;
            int x = c.cx * 32 + lx, z = c.cz * 32 + lz;
            int y = mc.WorldGenTerrainHeightMap?[lz * 32 + lx] ?? mc.RainHeightMap[lz * 32 + lx];
            var ba = sapi.World.BlockAccessor;
            int sea = sapi.World.SeaLevel, mapY = sapi.WorldManager.MapSizeY;
            var pos = new BlockPos(x, y, z);
            var surface = ba.GetClimateAt(pos, EnumGetClimateMode.WorldGenValues, today);
            var tr = ba.GetClimateAt(new BlockPos(x, (int)(sea * 1.09), z), EnumGetClimateMode.WorldGenValues, today);
            if (surface == null || tr == null) return;
            int top = mc.RainHeightMap[lz * 32 + lx];
            bool water = ba.GetBlock(new BlockPos(x, top, z), BlockLayersAccess.Fluid)?.IsLiquid() == true || ba.GetBlock(new BlockPos(x, top, z))?.IsLiquid() == true;
            double yRel = y > sea ? 1 + (y - sea) / (double)(mapY - sea) : y / (double)sea;
            r.AddSample(tr.WorldGenTemperature, tr.Rainfall, surface.ForestDensity, surface.ShrubDensity, yRel, water);
            var (kind, wTop, wBottom) = WaterColumn(x, top, z);
            double Rel(int yy) => yy > sea ? 1 + (yy - sea) / (double)(mapY - sea) : yy / (double)sea;
            r.AddWater(kind, x + 0.5, z + 0.5, wTop, wBottom, Rel(wTop), Rel(wBottom));
            regionSampled[key] = n + 1;
            if (!r.Seeded && r.Samples >= 4)
            {
                int made = Eco.Seed(r, today, (sx, sz) => sapi.WorldManager.GetMapChunk((int)Math.Floor(sx / 32), (int)Math.Floor(sz / 32)) is not { } m2 || !IsWater(m2, (int)sx, (int)sz));
                if (Config.Debug && made > 0) sapi.Logger.Notification("[livingwild] region {0},{1} stocked with {2} herds", rx, rz, made);
            }
        }

        /// <summary>What water (if any) is at the top of a column: "fresh", "salt", or "reef" (sea over coral), its surface and bed.</summary>
        (string kind, int top, int bottom) WaterColumn(int x, int top, int z)
        {
            var ba = sapi.World.BlockAccessor;
            var pos = new BlockPos(x, top, z);
            Block Fluid(int y) { pos.Y = y; var f = ba.GetBlock(pos, BlockLayersAccess.Fluid); if (f?.IsLiquid() == true) return f; var b = ba.GetBlock(pos); return b?.IsLiquid() == true ? b : null; }
            int y0 = top;
            var fl = Fluid(y0);
            if (fl == null) { pos.Y = top; string tp = ba.GetBlock(pos)?.Code?.Path ?? ""; if (tp.Contains("ice")) { y0 = top - 1; fl = Fluid(y0); } }
            if (fl == null) return (null, 0, 0);
            string path = fl.Code?.Path ?? "";
            if (path.StartsWith("lava")) return (null, 0, 0);
            string kind = path.StartsWith("saltwater") ? "salt" : "fresh";
            int y = y0;
            while (y > 1 && y0 - y < 120 && Fluid(y - 1) != null) y--;
            pos.Y = y - 1;
            string bed = ba.GetBlock(pos)?.Code?.Path ?? "";
            if (kind == "salt" && bed.StartsWith("coral")) kind = "reef";
            else if (kind == "salt") { pos.Y = y; if ((ba.GetBlock(pos)?.Code?.Path ?? "").StartsWith("coral")) kind = "reef"; }
            return (kind, y0, y);
        }

        bool IsWater(IMapChunk mc, int x, int z)
        {
            int lx = ((x % 32) + 32) % 32, lz = ((z % 32) + 32) % 32;
            int top = mc.RainHeightMap[lz * 32 + lx];
            var ba = sapi.World.BlockAccessor;
            return ba.GetBlock(new BlockPos(x, top, z), BlockLayersAccess.Fluid)?.IsLiquid() == true;
        }

        // ---------------- events from the ecology ----------------
        public void Born(Herd h, Member mother, List<Member> young)
        {
            if (Config.Debug) sapi.Logger.Notification("[livingwild] {0} {1}: {2} born", h.Sp, h.Type, young.Count);
        }

        public void Died(Herd h, Member m, string cause, Herd killer) => Bodies?.OnRecordDeath(h, m, cause);
        public void Founded(Herd h, Herd from) { }
        public void Removed(Herd h) { }

        // ---------------- birds ----------------
        /// <summary>Where a bird's flock wants it: its nest or roost when resting or nesting, else where the flock is on record.</summary>
        public Vintagestory.API.MathTools.Vec3d AnchorOf(Entity e, bool resting)
        {
            long id = e.Attributes.GetLong(Bodies.AttrHerd, 0);
            if (id == 0 || Eco == null || !Eco.Herds.TryGetValue(id, out var h)) return null;
            if (h.HasDen && h.DenPlaced && (resting || h.Mode is "den" or "hibernate")) return new Vintagestory.API.MathTools.Vec3d(h.DX, h.DY, h.DZ);
            return new Vintagestory.API.MathTools.Vec3d(h.X, h.Y, h.Z);
        }

        /// <summary>Someone took eggs from a wild nest (or broke it): the bird that laid them loses them on the record.</summary>
        public void EggTaken(BlockPos pos, int eggs)
        {
            if (Eco == null) return;
            double today = sapi.World.Calendar.TotalDays;
            foreach (var h in Eco.HerdsNear(pos.X, pos.Z, 64))
            {
                if (!h.NestPlaced || h.NX != pos.X || h.NY != pos.Y || h.NZ != pos.Z) continue;
                for (int i = 0; i < eggs; i++)
                {
                    var f = h.M.FirstOrDefault(m => !m.Male && m.DueDay > 0 && m.LitterDue > 0);
                    if (f == null) break;
                    f.LitterDue--;
                    if (f.LitterDue <= 0) { f.DueDay = -1; h.Note(today, "lost its whole clutch"); }
                }
                h.Note(today, eggs == 1 ? "an egg was taken from the nest" : $"{eggs} eggs were taken from the nest");
                if (eggs > 1) h.NestPlaced = false;
                return;
            }
        }

        // ---------------- for other mods ----------------
        /// <summary>
        /// sapi.ObjectCache entries (plain delegates, so no reference to this mod is needed):
        /// "livingwild.find"  Func&lt;double x, double z, double radius, string glob, double[]&gt; nearest awake herd whose "species-type"
        ///                    matches glob ("deer-*", "*-moose", "*"): {x, y, z, animals, herdId, denX, denY, denZ (NaN if none)} or null.
        /// "livingwild.near"  Func&lt;double x, double z, double radius, List&lt;object[]&gt;&gt; every herd in range:
        ///                    {string "species-type", double x, double y, double z, int animals, long herdId, string name or null}.
        /// "livingwild.dens"  Func&lt;double x, double z, double radius, List&lt;double[]&gt;&gt; {x, y, z, herdId} of placed dens.
        /// "livingwild.describe" Func&lt;long herdId, string&gt; a short life story of a herd.
        /// </summary>
        void Publish(bool on)
        {
            var oc = sapi.ObjectCache;
            if (!on) { oc.Remove("livingwild.find"); oc.Remove("livingwild.near"); oc.Remove("livingwild.dens"); oc.Remove("livingwild.describe"); oc.Remove("livingwild.fish"); return; }
            oc["livingwild.find"] = (System.Func<double, double, double, string, double[]>)Find;
            oc["livingwild.near"] = (System.Func<double, double, double, List<object[]>>)((x, z, r) =>
                Eco.HerdsNear(x, z, r).Select(h => new object[] { h.Sp + "-" + h.Type, h.X, h.Y, h.Z, h.M.Count, h.Id, h.Name }).ToList());
            oc["livingwild.dens"] = (System.Func<double, double, double, List<double[]>>)((x, z, r) =>
                Eco.HerdsNear(x, z, r).Where(h => h.HasDen && h.DenPlaced).Select(h => new[] { h.DX, h.DY, h.DZ, h.Id }).ToList());
            oc["livingwild.describe"] = (System.Func<long, string>)(id => Eco.Herds.TryGetValue(id, out var h) ? Describe(h) : null);
            oc["livingwild.fish"] = (System.Func<double, double, double, List<object[]>>)Fishing;
        }

        /// <summary>
        /// For fishermen: every shoal within radius, nearest first: {string "fish-{water}-{genus}-{species}", double x, double y,
        /// double z, int adults, long herdId, string water ("fresh"/"salt"/"reef"), bool spawningRun, double bodyKg}.
        /// Fry too small to catch are left out of the count. A shoal on its spawning run is the time and place to fish.
        /// </summary>
        List<object[]> Fishing(double x, double z, double radius)
        {
            double today = sapi.World.Calendar.TotalDays;
            var list = new List<(double d, object[] row)>();
            foreach (var h in Eco.HerdsNear(x, z, radius))
            {
                var p = Eco.Profile(h);
                if (p == null || !p.Aquatic) continue;
                double grown = Eco.Days(p.MaturityDays) * 0.4;
                int adults = h.M.Count(m => m.AgeDays(today) >= grown);
                if (adults == 0) continue;
                double d = (h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z);
                list.Add((d, new object[] { h.Sp + "-" + h.Type, h.X, h.Y, h.Z, adults, h.Id, p.Water, h.MigSeason == "spawn", p.BodyKg }));
            }
            return list.OrderBy(t => t.d).Select(t => t.row).ToList();
        }

        double[] Find(double x, double z, double radius, string glob)
        {
            Herd best = null; double bd = double.MaxValue;
            foreach (var h in Eco.HerdsNear(x, z, radius))
            {
                if (h.Mode == "hibernate" || !Glob(glob, h.Sp + "-" + h.Type)) continue;
                double d = (h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z);
                if (d < bd) { bd = d; best = h; }
            }
            if (best == null) return null;
            return new[] { best.X, best.Y, best.Z, best.M.Count, best.Id, best.DenPlaced ? best.DX : double.NaN, best.DenPlaced ? best.DY : double.NaN, best.DenPlaced ? best.DZ : double.NaN };
        }

        static bool Glob(string glob, string s)
        {
            if (string.IsNullOrEmpty(glob) || glob == "*") return true;
            var re = "^" + System.Text.RegularExpressions.Regex.Escape(glob).Replace("\\*", ".*") + "$";
            return System.Text.RegularExpressions.Regex.IsMatch(s, re);
        }

        // ---------------- commands ----------------
        void RegisterCommands()
        {
            var parsers = sapi.ChatCommands.Parsers;
            sapi.ChatCommands.Create("livingwild")
                .WithDescription("Living Wild: the world's herds, packs and dens")
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(_ => TextCommandResult.Success(Status()))
                .BeginSubCommand("census")
                    .WithDescription("How many of each animal live on record")
                    .HandleWith(_ => TextCommandResult.Success(Census()))
                .EndSubCommand()
                .BeginSubCommand("near")
                    .WithDescription("Herds near you (or near x z from the console)")
                    .WithArgs(parsers.OptionalInt("radius", 256))
                    .HandleWith(a => Near(a))
                .EndSubCommand()
                .BeginSubCommand("herd")
                    .WithDescription("Life story of one herd")
                    .WithArgs(parsers.Long("id"))
                    .HandleWith(a => Eco.Herds.TryGetValue((long)a[0], out var h) ? TextCommandResult.Success(Describe(h)) : TextCommandResult.Error("No such herd."))
                .EndSubCommand()
                .BeginSubCommand("types")
                    .WithDescription("Animal types found in the game and their climate")
                    .RequiresPrivilege(Privilege.controlserver)
                    .HandleWith(_ => TextCommandResult.Success(string.Join("\n", Catalog.Report)))
                .EndSubCommand();
        }

        string Status()
        {
            if (Eco == null) return "Living Wild is starting.";
            int animals = Eco.Herds.Values.Sum(h => h.M.Count);
            int bodies = Eco.Herds.Values.Sum(h => h.M.Count(m => m.Loaded));
            int active = Eco.Herds.Values.Sum(h => h.M.Count(m => m.Active));
            return $"{Eco.Herds.Count} herds, {animals} animals on record in {Eco.Regions.Count(r => r.Value.Seeded)} known regions; {bodies} have bodies loaded, {active} being simulated by the game.\n" +
                   $"Bodies made {Bodies?.Spawned}, game animals adopted {Bodies?.Adopted}, moved with their herd {Bodies?.Moved}, retired {Bodies?.Removed}, died in the world {Bodies?.DiedInWorld}. Dens found {Dens?.Placed} (dug {Dens?.Dug}).\n" +
                   $"Birds: {Eco.Herds.Values.Count(h => h.NestPlaced)} nests with eggs in the world, {Eco.Herds.Values.Count(h => h.Mode == "away")} flocks away for the winter. " +
                   $"Blight: {(Blight?.Present == true ? "Murmur present" : "no Murmur")}, {Eco.Herds.Values.Sum(h => h.M.Count(m => m.Blight > 0.05))} animals infected on record, {Eco.Herds.Values.Sum(h => h.M.Count(m => m.Taken))} taken (waiting to rise), {Eco.Herds.Values.Sum(h => h.TakenByBlight)} risen.\n" +
                   $"Load: {msLastSecond:0.0} ms last second, headroom {Governor.Factor:0.00} ({(Governor.Shared ? "shared holyorder governor" : "own measurement")}).";
        }

        string Census()
        {
            var c = Eco.Census(sapi.World.Calendar.TotalDays);
            if (c.Count == 0) return "No herds on record yet.";
            return string.Join("\n", c.OrderBy(k => k.Key).Select(k => $"{k.Key}: {k.Value.animals} in {k.Value.herds} groups ({k.Value.young} young)"));
        }

        TextCommandResult Near(TextCommandCallingArgs a)
        {
            var pos = a.Caller.Entity?.Pos?.XYZ ?? a.Caller.Pos;
            if (pos == null) return TextCommandResult.Error("Use in game.");
            int r = (int)a[0];
            var list = Eco.HerdsNear(pos.X, pos.Z, r).OrderBy(h => (h.X - pos.X) * (h.X - pos.X) + (h.Z - pos.Z) * (h.Z - pos.Z)).Take(25).ToList();
            if (list.Count == 0) return TextCommandResult.Success($"No herds within {r} blocks.");
            var sb = new StringBuilder();
            foreach (var h in list)
            {
                double d = Math.Sqrt((h.X - pos.X) * (h.X - pos.X) + (h.Z - pos.Z) * (h.Z - pos.Z));
                string dir = Dir(h.X - pos.X, h.Z - pos.Z);
                sb.AppendLine($"#{h.Id} {(h.Name != null ? h.Name + ", " : "")}{h.M.Count} {Eco.Label(h)}, {d:0} blocks {dir}, {h.Mode}{(h.DenPlaced ? ", den: " + h.DenNote : "")}");
            }
            return TextCommandResult.Success(sb.ToString().TrimEnd());
        }

        static string Dir(double dx, double dz)
        {
            double ang = Math.Atan2(dx, -dz) * 180 / Math.PI;
            string[] n = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            return n[(int)Math.Round(((ang % 360) + 360) % 360 / 45) % 8];
        }

        public string Describe(Herd h)
        {
            var p = Eco.Profile(h);
            double today = sapi.World.Calendar.TotalDays;
            var sb = new StringBuilder();
            sb.AppendLine($"#{h.Id} {h.Name ?? Eco.Label(h)}: {h.M.Count} animals, {h.Mode}, at {h.X:0}, {h.Z:0}" + (h.DenPlaced ? $"; home: {h.DenNote} at {h.DX:0}, {h.DY:0}, {h.DZ:0}" : ""));
            sb.AppendLine($"Founded day {h.Founded:0}. Born {h.Born}, lost {h.Lost}, kills {h.Kills}.");
            foreach (var m in h.M.OrderBy(x => x.Born))
            {
                double age = m.AgeDays(today) / Eco.S.DaysPerYear;
                sb.AppendLine($"  {(m.Male ? "male" : "female")}, {age:0.0} y, condition {m.Cond:0.00}{(m.Breeder ? ", breeder" : "")}{(m.DueDay > 0 ? (p?.LaysEggs == true ? $", sitting on {m.LitterDue} eggs" : ", expecting") : "")}{(m.Taken ? ", taken by the blight" : m.Blight > 0.05 ? $", blight {m.Blight:0.00}" : "")}{(m.Loaded ? m.Active ? ", here" : ", body asleep" : "")}");
            }
            foreach (var l in h.Log) sb.AppendLine("  " + l);
            return sb.ToString().TrimEnd();
        }
    }
}
