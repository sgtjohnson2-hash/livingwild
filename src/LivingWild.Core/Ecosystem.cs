using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace LivingWild.Core
{
    /// <summary>What the game side wants to hear about. Every method has a no-op default.</summary>
    public interface ISimEvents
    {
        void Born(Herd h, Member mother, List<Member> young) { }
        void Died(Herd h, Member m, string cause, Herd killer) { }
        void Founded(Herd h, Herd from) { }
        void Removed(Herd h) { }
    }

    public class SimSettings
    {
        /// <summary>Multiplies every species' carrying capacity. 1 = game-scaled natural density.</summary>
        public double Abundance = 1.0;
        /// <summary>How full a newly found region is stocked, as a share of its carrying capacity.</summary>
        public double SeedFill = 0.55;
        public int RegionSize = 256;
        public int ChunkSize = 32;
        public double DaysPerYear = 108;
        /// <summary>Predator hunting efficiency multiplier.</summary>
        public double Predation = 1.0;
    }

    /// <summary>
    /// Every wild herd in the world and the rules of their lives. Pure logic, no game calls: the mod feeds it regions and
    /// bodies and acts on its events. No population caps anywhere: numbers settle where food, cold, predators and room
    /// (carrying capacity from the land itself) balance births.
    /// </summary>
    public class Ecosystem
    {
        public SimSettings S = new();
        [JsonIgnore] public Dictionary<string, SpeciesProfile> Profiles = new();
        /// <summary>"sp/type" -> climate the game spawns that type in.</summary>
        [JsonIgnore] public Dictionary<string, Habitat> Habitats = new();
        public Dictionary<long, Region> Regions = new();
        public Dictionary<long, Herd> Herds = new();
        public long NextHerdId = 1;
        [JsonIgnore] public ISimEvents Events = new NoEvents();
        [JsonIgnore] public Random Rng = new();
        /// <summary>Local year fraction (0 = 1 January in the north) at a spot on a day. The mod flips it in the south.</summary>
        [JsonIgnore] public Func<double, double, double, double> YearFrac;
        /// <summary>Temperature now in a region; the mod may answer from the game's real climate.</summary>
        [JsonIgnore] public Func<Region, double, double, double> TempNow;
        /// <summary>The Murmur blight's pull at a spot, 0..1 (1 inside a heart's reach). Null when Murmur isn't installed.</summary>
        [JsonIgnore] public Func<double, double, double> BlightAt;

        readonly Dictionary<long, HashSet<long>> index = new();
        Dictionary<(long, string), double> tally = new();
        double tallyDay = double.NaN;

        class NoEvents : ISimEvents { }

        public Ecosystem()
        {
            YearFrac = (x, z, day) => day / S.DaysPerYear;
            TempNow = DefaultTemp;
        }

        // ---------------- regions and index ----------------
        public long RegionKey(double x, double z) => RegionKey((int)Math.Floor(x / S.RegionSize), (int)Math.Floor(z / S.RegionSize));
        public static long RegionKey(int rx, int rz) => ((long)rx << 32) | (uint)rz;
        public Region RegionAt(double x, double z) => Regions.TryGetValue(RegionKey(x, z), out var r) ? r : null;

        public Region GetOrAddRegion(int rx, int rz)
        {
            long k = RegionKey(rx, rz);
            if (!Regions.TryGetValue(k, out var r)) Regions[k] = r = new Region { RX = rx, RZ = rz };
            return r;
        }

        public void RebuildIndex()
        {
            index.Clear();
            foreach (var h in Herds.Values) Index(h, true);
        }

        void Index(Herd h, bool add)
        {
            long k = RegionKey(h.X, h.Z);
            if (add) { if (!index.TryGetValue(k, out var set)) index[k] = set = new(); set.Add(h.Id); }
            else if (index.TryGetValue(k, out var set)) set.Remove(h.Id);
        }

        public void MoveHerd(Herd h, double x, double z)
        {
            long a = RegionKey(h.X, h.Z), b = RegionKey(x, z);
            if (a != b) Index(h, false);
            h.X = x; h.Z = z;
            if (a != b) Index(h, true);
        }

        public Herd AddHerd(string sp, string type, double x, double z, double today)
        {
            var h = new Herd { Id = NextHerdId++, Sp = sp, Type = type, X = x, Z = z, HomeX = x, HomeZ = z, LastDay = today, Founded = today };
            var p = Profile(h);
            if (p != null && (p.Predator || p.Social == Social.Pack || p.Social == Social.Clan)) h.Name = Names.For(p, Rng);
            Herds[h.Id] = h;
            Index(h, true);
            return h;
        }

        public void RemoveHerd(Herd h)
        {
            Index(h, false);
            Herds.Remove(h.Id);
            Events.Removed(h);
        }

        public IEnumerable<Herd> HerdsNear(double x, double z, double radius)
        {
            int rs = S.RegionSize;
            int r0x = (int)Math.Floor((x - radius) / rs), r1x = (int)Math.Floor((x + radius) / rs);
            int r0z = (int)Math.Floor((z - radius) / rs), r1z = (int)Math.Floor((z + radius) / rs);
            double r2 = radius * radius;
            for (int rx = r0x; rx <= r1x; rx++)
                for (int rz = r0z; rz <= r1z; rz++)
                    if (index.TryGetValue(RegionKey(rx, rz), out var set))
                        foreach (var id in set)
                            if (Herds.TryGetValue(id, out var h) && (h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z) <= r2) yield return h;
        }

        // ---------------- species helpers ----------------
        public SpeciesProfile Profile(Herd h) => Profiles.TryGetValue(h.Sp, out var p) ? p.For(h.Type) : null;
        public Habitat HabitatOf(string sp, string type) => Habitats.TryGetValue(sp + "/" + type, out var hb) ? hb : null;
        public double Days(double realDays) => realDays / 365.0 * S.DaysPerYear;
        double ChunksPerRegion => (double)S.RegionSize / S.ChunkSize * ((double)S.RegionSize / S.ChunkSize);

        public double Suit(string sp, string type, Region r) => HabitatOf(sp, type)?.Suit(r) ?? 0;

        /// <summary>Adults the region can feed for this type (the logistic K), from habitat and the species' natural density.</summary>
        public double Capacity(SpeciesProfile p, string type, Region r)
        {
            if (r == null) return 0;
            return p.DensityPerChunk * ChunksPerRegion * Suit(p.Key, type, r) * S.Abundance;
        }

        public bool Matches(string prey, Herd h) => prey == h.Sp || prey == h.Sp + "-" + h.Type
            || prey.EndsWith("*") && (h.Sp + "-" + h.Type).StartsWith(prey.Substring(0, prey.Length - 1), StringComparison.Ordinal);

        // ---------------- water ----------------
        /// <summary>Known open-water spots of a kind within range (sampled columns), nearest regions first.</summary>
        public IEnumerable<WaterSpot> SpotsWithin(double x, double z, double range, string kind)
        {
            foreach (var r in RegionsWithin(x, z, range))
                foreach (var sp in r.Spots)
                    if (sp.Is(kind) && (sp.X - x) * (sp.X - x) + (sp.Z - z) * (sp.Z - z) <= range * range) yield return sp;
        }

        /// <summary>A spot this fish type can live at (right water, depth range) near (x,z), or null.</summary>
        public WaterSpot PickSpot(Herd h, SpeciesProfile p, double x, double z, double range, string kind = null)
        {
            var hab = HabitatOf(h.Sp, h.Type);
            kind ??= p.Water;
            WaterSpot best = null; double bs = double.MinValue;
            foreach (var sp in SpotsWithin(x, z, range, kind))
            {
                if (hab != null && (sp.BottomRel > hab.MaxY + 0.03 || sp.TopRel < hab.MinY - 0.05)) continue;
                double s = Rng.NextDouble();
                if (s > bs) { bs = s; best = sp; }
            }
            return best;
        }

        double DefaultTemp(Region r, double yf, double day)
        {
            if (r == null) return 10;
            double amp = r.Temp > 22 ? 3 : r.Temp > 15 ? 7 : r.Temp < -10 ? 14 : 11;
            return r.Temp - amp * Math.Cos(2 * Math.PI * (yf - 0.04));
        }

        // ---------------- seeding ----------------
        /// <summary>Stocks a newly known region with the animals its land would hold (a share of capacity, natural groups).</summary>
        public int Seed(Region r, double today, Func<double, double, bool> onLand = null)
        {
            if (r.Seeded || r.Samples == 0) return 0;
            r.Seeded = true;
            int made = 0;
            foreach (var kv in Habitats)
            {
                int slash = kv.Key.IndexOf('/');
                string sp = kv.Key.Substring(0, slash), type = kv.Key.Substring(slash + 1);
                if (!Profiles.TryGetValue(sp, out var baseP)) continue;
                var p = baseP.For(type);
                double k = Capacity(p, type, r);
                if (k < 0.05) continue;
                double want = k * S.SeedFill * (0.6 + Rng.NextDouble() * 0.8);
                // Small expectations still sometimes place a group, so thin habitat isn't always empty.
                double group = Math.Max(1, (p.GroupMin + p.GroupMax) / 2.0);
                if (want < group) { if (Rng.NextDouble() > want / group) continue; want = group; }
                int guard = 0;
                var hab = HabitatOf(sp, type);
                var spots = p.Aquatic ? r.Spots.FindAll(w => w.Is(p.Water) && (hab == null || w.BottomRel <= hab.MaxY + 0.03 && w.TopRel >= hab.MinY - 0.05)) : null;
                if (p.Aquatic && spots.Count == 0) continue;
                while (want > 0.5 && guard++ < 200)
                {
                    double x = (r.RX + Rng.NextDouble()) * S.RegionSize, z = (r.RZ + Rng.NextDouble()) * S.RegionSize;
                    double wy = 0;
                    if (p.Aquatic) { var w = spots[Rng.Next(spots.Count)]; x = w.X; z = w.Z; wy = w.TopY; }
                    else if (onLand != null && !onLand(x, z)) continue;
                    var h = AddHerd(sp, type, x, z, today);
                    // Beds, ledges, forms and clan dens are kept all year: known from the start.
                    if (YearRoundDen(p)) { h.HasDen = true; h.DenPlaced = false; h.DX = x; h.DZ = z; }
                    if (p.Aquatic) { h.BaseX = x; h.BaseZ = z; h.Y = wy; }
                    Populate(h, p, today);
                    want -= h.M.Count;
                    made++;
                }
            }
            return made;
        }

        static bool YearRoundDen(SpeciesProfile p) => p.Den is DenKind.Communal or DenKind.Bed or DenKind.Ledge or DenKind.Form or DenKind.Roost;

        /// <summary>Fills a new herd with a natural group for its species. Returns how many adults it got.</summary>
        public int Populate(Herd h, SpeciesProfile p, double today)
        {
            double lifeD = p.LifespanYears * S.DaysPerYear, matD = Days(p.MaturityDays);
            // Grown animals of all ages, but never already past their span (short-lived fish mature close to the end).
            double adultAge() => matD + Rng.NextDouble() * Math.Min(lifeD * 0.45, Math.Max(0, lifeD * 0.85 - matD));
            double cond() => 0.55 + Rng.NextDouble() * 0.3;
            int adults = 0;
            switch (p.Social)
            {
                case Social.Pack:
                {
                    var a = h.Add(true, today - adultAge(), cond()); a.Breeder = true;
                    var b = h.Add(false, today - adultAge(), cond()); b.Breeder = true;
                    adults = 2;
                    int extra = Rng.Next(0, Math.Max(1, p.GroupMax - 2));
                    for (int i = 0; i < extra; i++) { h.Add(Rng.NextDouble() < 0.5, today - Days(200 + Rng.NextDouble() * 400), cond()); adults++; }
                    break;
                }
                case Social.Pair:
                    h.Add(true, today - adultAge(), cond()).Breeder = true;
                    h.Add(false, today - adultAge(), cond()).Breeder = true;
                    adults = 2;
                    break;
                case Social.Solitary:
                {
                    bool male = Rng.NextDouble() < 0.45;
                    var m = h.Add(male, today - adultAge(), cond());
                    adults = 1;
                    if (!male && p.WeaningDays > 30 && Rng.NextDouble() < 0.35)
                        for (int i = Rng.Next(1, Math.Max(2, p.LitterMax)); i > 0; i--) h.Add(Rng.NextDouble() < 0.5, today - Days(Rng.NextDouble() * p.WeaningDays * 0.8), 0.6).Mother = m.Id;
                    break;
                }
                case Social.Shoal:
                {
                    int n = Rng.Next(Math.Max(1, p.GroupMin), Math.Max(p.GroupMin + 1, (int)Math.Ceiling(p.GroupMax * 0.7)));
                    for (int i = 0; i < n; i++) h.Add(Rng.NextDouble() < 0.5, today - adultAge(), cond());
                    adults = n;
                    int young = Rng.Next(0, Math.Max(1, n / 2));
                    for (int i = 0; i < young; i++) h.Add(Rng.NextDouble() < 0.5, today - Days(Rng.NextDouble() * p.MaturityDays * 0.9), 0.6);
                    break;
                }
                case Social.Harem:
                {
                    h.Add(true, today - adultAge(), cond()).Breeder = true;
                    int n = Rng.Next(Math.Max(1, p.GroupMin - 1), Math.Max(2, p.GroupMax / 2 + 1));
                    for (int i = 0; i < n; i++) h.Add(false, today - adultAge(), cond());
                    adults = n + 1;
                    break;
                }
                default: // Herd, Clan
                {
                    bool bachelors = p.Social == Social.Herd && Rng.NextDouble() < 0.25;
                    int n = Rng.Next(Math.Max(1, p.GroupMin), Math.Max(p.GroupMin + 1, (int)Math.Ceiling(p.GroupMax * 0.7)));
                    for (int i = 0; i < n; i++)
                    {
                        bool male = bachelors || (p.Social == Social.Clan && Rng.NextDouble() < 0.35) || (p.Social == Social.Herd && i == 0 && Rng.NextDouble() < 0.3)
                            || (p.Social == Social.Flock && (i == 0 || Rng.NextDouble() < 0.5));
                        h.Add(male, today - adultAge(), cond());
                        adults++;
                    }
                    if (!bachelors)
                    {
                        int young = Rng.Next(0, Math.Max(1, n / 2));
                        var mothers = h.M.Where(m => !m.Male).ToList();
                        for (int i = 0; i < young && mothers.Count > 0; i++)
                            h.Add(Rng.NextDouble() < 0.5, today - Days(Rng.NextDouble() * 300), 0.6).Mother = mothers[Rng.Next(mothers.Count)].Id;
                    }
                    if (p.Social == Social.Clan) h.M.First(m => !m.Male || h.M.All(x => x.Male)).Breeder = true;
                    break;
                }
            }
            return adults;
        }

        // ---------------- the daily life ----------------
        /// <summary>Brings one herd up to today. Long gaps are stepped in coarser strides so catching up stays cheap.</summary>
        public void Advance(Herd h, double today)
        {
            if (!Herds.ContainsKey(h.Id)) return;
            double gap = today - h.LastDay;
            if (gap < 1) return;
            double stride = gap > 120 ? 6 : gap > 30 ? 3 : 1;
            while (today - h.LastDay >= 1 && Herds.ContainsKey(h.Id))
            {
                double dt = Math.Min(stride, Math.Floor(today - h.LastDay));
                h.LastDay += dt;
                Day(h, h.LastDay, dt);
            }
        }

        /// <summary>Who competes with whom: one count per species, except birds and bats, whose kinds live on different food in
        /// different places in the same land (a hedge holds sparrows, robins and tits side by side).</summary>
        static string TallyKey(Herd h, SpeciesProfile p) => p.Flies ? h.Sp + "/" + h.Type : h.Sp;

        void Tally(double day)
        {
            if (tallyDay == Math.Floor(day)) return;
            tallyDay = Math.Floor(day);
            var t = new Dictionary<(long, string), double>();
            foreach (var h in Herds.Values)
            {
                var p = Profile(h);
                if (p == null) continue;
                double adults = 0;
                // Young eat less; fish fry hardly anything next to an adult.
                double youngW = p.Aquatic ? 0.03 : 0.4;
                foreach (var m in h.M) if (!m.Taken) adults += m.AgeDays(day) >= Days(p.MaturityDays) * 0.5 ? 1 : youngW;
                var key = (RegionKey(h.X, h.Z), TallyKey(h, p));
                t[key] = (t.TryGetValue(key, out var v) ? v : 0) + adults;
            }
            tally = t;
        }

        double Crowd(Herd h, SpeciesProfile p, Region r, double day, bool regional = false)
        {
            if (!regional && !p.Aquatic && (p.Predator || p.Social is Social.Pack or Social.Pair or Social.Clan))
            {
                // Territorial: how many of its kind share its home range, against what that much land would hold.
                double share = 0;
                double grown = Days(p.MaturityDays) * 0.5;
                // A songbird pair defends the heart of its range, not all of it.
                double tr = p.Flies && p.Social == Social.Pair ? p.HomeRange * 0.6 : p.HomeRange;
                foreach (var o in HerdsNear(h.X, h.Z, tr))
                    // This year's chicks don't hold territories yet.
                    if (o.Sp == h.Sp && (!p.Flies || o.Type == h.Type)) foreach (var m in o.M) share += m.AgeDays(day) >= grown ? 1 : p.Flies ? 0 : 0.3;
                double chunks = Math.PI * tr * tr / (S.ChunkSize * (double)S.ChunkSize);
                double kr = Math.Max(Math.Max(1, p.GroupMin), p.DensityPerChunk * chunks * Math.Max(0.2, Suit(h.Sp, h.Type, r)) * S.Abundance);
                return share / kr;
            }
            Tally(day);
            if ((p.Aquatic && p.Predator || p.Flies && p.Social is Social.Flock or Social.Harem) && r != null)
            {
                // Fish-eaters are few and roam, and bird flocks feed over miles: count them over the surrounding 3x3 regions
                // so one spawning gathering or one big winter flock doesn't read as a crowd.
                double nn = 0, kk = 0;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (!Regions.TryGetValue(RegionKey(r.RX + dx, r.RZ + dz), out var rr) || rr.Samples == 0) continue;
                        nn += tally.TryGetValue((RegionKey(rr.RX, rr.RZ), TallyKey(h, p)), out var vv) ? vv : 0;
                        kk += Capacity(p, h.Type, rr);
                    }
                return Math.Max(nn, 1) / Math.Max(0.4, kk);
            }
            double n = tally.TryGetValue((RegionKey(h.X, h.Z), TallyKey(h, p)), out var v) ? v : h.M.Count;
            double k = Math.Max(0.4, Capacity(p, h.Type, r));
            return n / k;
        }

        /// <summary>Food the land gives a plant-eater today, 0..~1.1, from season, warmth and rain.</summary>
        public static double Forage(SpeciesProfile p, Region r, double tempNow, Habitat hab = null)
        {
            // Measured against the cold the animal is built for: a caribou finds lichen at -15 where a whitetail would starve.
            if (p.Aquatic)
            {
                // Water food (plankton, insects, small fry) follows the warmth of the season, against what the fish is built for.
                double lo = (hab?.MinTemp ?? 0) - 2, hi = (hab?.MaxTemp ?? 30) + 2;
                double g = Math.Clamp((tempNow - lo) / Math.Max(6, (hi - lo) * 0.5), 0, 1);
                return Math.Max(0.55, g) * 1.0;
            }
            double cold = Math.Min(0, (hab?.MinTemp ?? 0) + 5);
            double growth = Math.Clamp((tempNow - cold) / 12.0, 0, 1);
            double rain = Math.Clamp(0.35 + (r?.Rain ?? 0.5) * 1.1, 0.35, 1.1);
            if (p.Diet == "insectivore")
            {
                // Flying insects need warmth: plenty from about 12 C, next to nothing at freezing. This is what sends swallows
                // south and bats to sleep.
                double bugs = Math.Clamp((tempNow - 2) / 12.0, 0, 1);
                return Math.Max(0.12, bugs) * Math.Clamp(0.6 + (r?.Rain ?? 0.5) * 0.6, 0.6, 1.1);
            }
            // Owls and hawks live mostly on voles and mice, vultures on carrion, and herons, terns and puffins on sticklebacks, sand
            // eels, frogs and shrimp: food the game doesn't have as animals. Their kills of game animals come on top.
            double floor = p.Diet switch { "browser" => 0.42, "omnivore" => 0.5, "grazer" => 0.3, "granivore" => 0.3, "raptor" => 0.45, "scavenger" => 0.5, "fisher" => 0.5, _ => 0.35 };
            // Birds range over miles for winter seeds, berries and their own caches (jays bury thousands of acorns).
            if (p.Flies) floor += 0.12;
            return Math.Max(floor, growth) * rain;
        }

        void Day(Herd h, double day, double dt)
        {
            var p = Profile(h);
            if (p == null || h.M.Count == 0) { if (h.M.Count == 0) RemoveHerd(h); return; }
            var r = RegionAt(h.X, h.Z);
            double yf = YearFrac(h.X, h.Z, day);
            double temp = TempNow(r, yf, day);
            double dpy = S.DaysPerYear;
            bool active = h.AnyActive;

            // Long-distance migrants: gone from the land from autumn to spring. Away they only age and face the journey.
            if (p.Migration == Migration.Away && p.AwayFrom != p.AwayTo)
            {
                bool awaySeason = SpeciesProfile.InWindow(yf, p.AwayFrom, p.AwayTo);
                // Late broods hold the parents back a little; by a month into the season everyone goes.
                bool late = SpeciesProfile.InWindow(yf, p.AwayFrom + 0.08, p.AwayTo);
                bool chicks = h.M.Any(m => m.AgeDays(day) < Days(p.WeaningDays) || m.DueDay > 0);
                if (h.Mode != "away" && awaySeason && !active && (!chicks || late))
                {
                    h.Mode = "away"; h.HasTarget = false; h.HasDen = false;
                    foreach (var m in h.M) m.DueDay = -1;
                    h.Note(day, "flew off to its wintering grounds");
                }
                else if (h.Mode == "away" && !awaySeason)
                {
                    h.Mode = "roam"; h.MigSeason = null;
                    h.Note(day, "came back from its wintering grounds");
                }
                if (h.Mode == "away")
                {
                    var gone = new List<Member>();
                    double lifeA = p.LifespanYears * dpy;
                    foreach (var m in h.M)
                    {
                        double age = m.AgeDays(day);
                        double hz = -Math.Log(Math.Clamp(age < dpy ? p.JuvenileSurvival : p.AdultSurvival, 0.01, 0.999)) / dpy;
                        if (age > lifeA * 0.7) hz *= Math.Exp((age - lifeA * 0.7) / (lifeA * 0.1));
                        if (Rng.NextDouble() < 1 - Math.Exp(-hz * dt)) gone.Add(m);
                        m.Cond = Math.Clamp(m.Cond + (0.7 - m.Cond) * 0.05 * dt, 0, 1);
                    }
                    foreach (var m in gone) Kill(h, m, "never came back from the south", null, day);
                    if (h.M.Count == 0) RemoveHerd(h);
                    return;
                }
            }

            // The Murmur blight: animals in its reach take it in, and pass it to each other.
            double blight = BlightAt?.Invoke(h.X, h.Z) ?? 0;
            int sick = 0;
            foreach (var m in h.M) if (m.Blight > 0.3) sick++;
            if (blight > 0 || sick > 0 || h.M.Any(m => m.Blight > 0))
            {
                double spread = h.M.Count > 1 ? (double)sick / h.M.Count : 0;
                foreach (var m in h.M)
                {
                    if (m.Active || m.Taken) continue;
                    double gain = (0.15 * blight + 0.06 * spread) * dt;
                    m.Blight = gain > 0 ? Math.Min(1, m.Blight + gain) : Math.Max(0, m.Blight - 0.02 * dt);
                    if (m.Blight >= 0.99)
                    {
                        m.Taken = true; m.DueDay = -1; m.Breeder = false;
                        h.Note(day, (m.Male ? "a male" : "a female") + " was taken by the blight");
                    }
                }
            }

            // Hibernation and denning.
            bool inDenSeason = p.InDenWindow(yf);
            if (p.Hibernates)
            {
                if (h.Mode != "hibernate" && inDenSeason && temp < p.HibernateBelowC) { h.Mode = "hibernate"; h.Note(day, "went to its den for the winter"); }
                else if (h.Mode == "hibernate" && (!inDenSeason || temp > p.HibernateBelowC + 6)) { h.Mode = "roam"; h.Note(day, "came out of its winter den"); }
            }
            if (h.Mode != "hibernate")
            {
                bool youngInDen = h.M.Any(m => m.AgeDays(day) < Days(p.WeaningDays) * 0.6);
                bool pregnantDenner = h.M.Any(m => m.DueDay > 0 && m.DueDay - day < Days(30));
                h.Mode = p.Den != DenKind.None && inDenSeason && (youngInDen || pregnantDenner || p.Den is DenKind.Communal) ? "den" : h.MigSeason != null && h.HasTarget ? "migrate" : "roam";
            }
            // A nest is built fresh each season.
            if (p.LaysEggs && h.HasDen && h.Mode != "den" && !inDenSeason && !YearRoundDen(p)) h.HasDen = false;
            if (p.Den != DenKind.None && !h.HasDen && (h.Mode is "den" or "hibernate" || YearRoundDen(p)))
            {
                h.HasDen = true; h.DenPlaced = false; h.DX = h.X; h.DZ = h.Z; h.DY = h.Y;
            }
            bool hibernating = h.Mode == "hibernate";

            // Food.
            double crowd = Crowd(h, p, r, day);
            // Food per head falls as the region fills: about break-even over a year at capacity, plenty below it, hunger above it.
            double crowdFactor = Math.Min(1.1, 1.25 / (1 + 0.3 * crowd * crowd));
            double plant = p.Diet == "carnivore" ? 0 : Forage(p, r, temp, HabitatOf(h.Sp, h.Type)) * crowdFactor;
            // Fish-eaters get only a little from insects, frogs and crayfish; mostly they live on fish.
            double plantYoung = plant;
            if (p.Diet == "piscivore") plant *= 0.5;
            if (p.Predator && p.DailyMeatKg > 0 && !hibernating) Hunt(h, p, day, dt);
            double meatNeed = Math.Max(0.01, p.DailyMeatKg * Hunters(h, p, day).Count * dt);
            double eaten = Math.Min(h.Larder, meatNeed);
            // Meat spoils on land; a fish swallows its prey whole and simply digests it.
            h.Larder = Math.Max(0, h.Larder - eaten) * (p.Aquatic ? 1 : Math.Pow(0.75, dt));
            double fed = p.DailyMeatKg > 0 ? eaten / meatNeed : 0;
            double intake = p.Diet == "carnivore" ? fed * 1.1 : p.Predator && p.DailyMeatKg > 0 ? Math.Max(plant, 0.5 * plant + 0.6 * fed) : plant;
            if (hibernating) intake = 0;
            // Young fish-eaters live on insects and plankton until they are big enough to hunt.
            double youngIntake = p.Diet == "piscivore" ? Math.Max(intake, plantYoung) : intake;

            // Predatory fish hold their numbers down the same way: big pike eat small pike.
            bool territorial = p.Aquatic ? p.Diet == "piscivore" : p.Predator || p.Social is Social.Pack or Social.Pair or Social.Clan;
            var dead = new List<(Member, string)>();
            double weanD = Days(p.WeaningDays), matureD = Days(p.MaturityDays), lifeD = p.LifespanYears * dpy;
            foreach (var m in h.M)
            {
                double age = m.AgeDays(day);
                bool young = age < weanD;
                var mother = young && m.Mother != 0 ? h.M.Find(x => x.Id == m.Mother) : null;
                if (!m.Active)
                {
                    double need = hibernating ? 0.1 : age < matureD ? 0.47 : 0.55;
                    double comfort = (HabitatOf(h.Sp, h.Type)?.MinTemp ?? -10) - 4;
                    if (p.Aquatic) need *= 0.85; // cold-blooded: water under ice stays near 4 C and needs drop with it
                    else
                    {
                        if (!hibernating && temp < comfort) need += Math.Min(0.4, (comfort - temp) * 0.02);
                        // Wild animals slow their metabolism through the cold months (deer and elk burn ~30% less in winter).
                        if (!hibernating && temp < 0) need *= 0.8;
                    }
                    if (!m.Male && h.M.Any(x => x.Mother == m.Id && x.AgeDays(day) < weanD)) need += 0.15;
                    if (m.DueDay > 0) need += 0.08;
                    if (m.Blight > 0.3) need += 0.2 * m.Blight;
                    // Not everyone eats alike: prime adults push the yearlings aside, and some are simply better foragers.
                    double share = (age < matureD ? 0.88 : 1.0) * (0.92 + 0.16 * ((m.Id * 7919 + (int)(h.Id % 1000)) % 101) / 100.0);
                    double gain = young && mother != null ? (mother.Cond - 0.3) * 0.8 + 0.4 : (age < matureD ? youngIntake : intake) * share;
                    m.Cond = Math.Clamp(m.Cond + (gain - need) * dt * 6.0 / dpy, 0, 1);
                }

                // Death from age, hunger, cold, being orphaned. Bodies the game is simulating right now are left to the game.
                if (m.Active || m.Taken) continue;
                double surv = age < dpy ? p.JuvenileSurvival : p.AdultSurvival;
                double hz = -Math.Log(Math.Clamp(surv, 0.01, 0.999)) / dpy;
                // Senescence; salmon don't age out before their one spawning, they die of it.
                double oldFrom = p.Semelparous ? lifeD : lifeD * 0.7;
                if (age > oldFrom) hz *= Math.Exp((age - oldFrom) / (lifeD * 0.1));
                if (m.Cond < 0.15) hz += (0.15 - m.Cond) * 25 / dpy;
                if (young && mother == null && age < weanD * 0.7 && p.Social is not (Social.Pack or Social.Clan)) hz += 0.08;
                // Territorial animals packed past what the land holds fight over ground: wolves kill trespassing wolves.
                if (territorial && crowd > 1.3) hz += (crowd - 1.3) * 1.5 / dpy;
                if (Rng.NextDouble() < 1 - Math.Exp(-hz * dt))
                    dead.Add((m, m.Cond < 0.15 ? "starved" : age > lifeD * 0.7 ? "died of old age" : young && mother == null ? "died orphaned" : age < dpy ? "died young" : "died"));
            }
            foreach (var (m, why) in dead) Kill(h, m, why, null, day);
            if (h.M.Count == 0) { RemoveHerd(h); return; }

            if (!(territorial && crowd > 1.6)) Breed(h, p, day, dt, yf, matureD, weanD, hibernating);
            else Breed(h, p, day, dt, yf, matureD, weanD, hibernating, birthsOnly: true);
            Roles(h, p, day, matureD);
            if (!hibernating && !active) Disperse(h, p, day, dt, matureD);
            if (!Herds.ContainsKey(h.Id)) return;
            if (!hibernating) Gather(h, p, day, yf, temp);
            if (!Herds.ContainsKey(h.Id)) return;
            if (!active && !hibernating) Move(h, p, day, dt, yf);
            else if (active) { h.HasTarget = false; }
        }

        // ---------------- breeding ----------------
        void Breed(Herd h, SpeciesProfile p, double day, double dt, double yf, double matureD, double weanD, bool hibernating, bool birthsOnly = false)
        {
            int year = (int)Math.Floor(day / S.DaysPerYear);
            var born = new List<(Member mother, List<Member> young)>();
            var spent = new List<Member>();
            foreach (var f in h.M.ToList())
            {
                if (f.Male || f.Taken) continue;
                if (f.BirthYear != year) { f.BirthYear = year; f.BirthsThisYear = 0; }
                if (f.DueDay > 0 && day >= f.DueDay)
                {
                    var litter = new List<Member>();
                    int n = Math.Max(1, f.LitterDue);
                    for (int i = 0; i < n; i++) { var c = h.Add(Rng.NextDouble() < 0.5, f.DueDay, 0.55 + f.Cond * 0.2); c.Mother = p.Aquatic ? 0 : f.Id; litter.Add(c); }
                    f.DueDay = -1; f.LastBirth = day;
                    h.Born += n;
                    born.Add((f, litter));
                    if (p.Semelparous) spent.Add(f);
                    continue;
                }
                if (birthsOnly || f.DueDay > 0 || hibernating && !p.InBreedingWindow(yf)) continue;
                if (f.AgeDays(day) < matureD || f.Cond < 0.5) continue;
                if (f.BirthsThisYear >= p.LittersPerYear) continue;
                if (day - f.LastBirth < Days(p.WeaningDays) * (p.WaitsForYoung ? 1 : 0.5)) continue;
                if (p.WaitsForYoung && h.M.Any(x => x.Mother == f.Id && x.AgeDays(day) < weanD)) continue;
                if (!p.InBreedingWindow(yf)) continue;
                if (p.Social == Social.Pack && !f.Breeder) continue;
                if (!MaleAvailable(h, p, day, matureD)) continue;
                // Mating comes quickly once a fit female is in season and a male is about: expect it within about a month.
                double windowDays = Math.Clamp(SpeciesProfile.WindowLength(p.BreedFrom, p.BreedTo) * S.DaysPerYear, Days(10), Days(30));
                double season = Math.Clamp(0.25 + f.Cond, 0, 0.95);
                double q = 1 - Math.Pow(1 - season, dt / windowDays);
                if (Rng.NextDouble() >= q) continue;
                f.DueDay = day + Days(p.GestationDays);
                f.BirthsThisYear++; // counts conceptions in this calendar year (litters per year)
                double c01 = Math.Clamp((f.Cond - 0.4) / 0.5 + (Rng.NextDouble() - 0.5) * 0.6, 0, 1);
                f.LitterDue = (int)Math.Round(p.LitterMin + (p.LitterMax - p.LitterMin) * c01);
            }
            foreach (var (mother, young) in born)
            {
                string what = p.Aquatic ? young.Count + " fry hatched" : p.LaysEggs ? (young.Count == 1 ? "a chick hatched" : young.Count + " chicks hatched") : young.Count == 1 ? "a young one born" : young.Count + " young born";
                h.Note(day, what);
                Events.Born(h, mother, young);
            }
            // Pacific salmon spawn once and die, the males with them.
            foreach (var f in spent)
            {
                if (!h.M.Contains(f) || f.Active) continue;
                var male = h.M.FirstOrDefault(x => x.Male && !x.Active && x.AgeDays(day) >= matureD);
                Kill(h, f, "died after spawning", null, day);
                if (male != null) Kill(h, male, "died after spawning", null, day);
            }
        }

        bool MaleAvailable(Herd h, SpeciesProfile p, double day, double matureD)
        {
            if (h.M.Any(m => m.Male && !m.Taken && m.AgeDays(day) >= matureD && (p.Social != Social.Pack || m.Breeder))) return true;
            if (p.Social is Social.Pack or Social.Pair) return false;
            // Fish shoals and lone fish gather on spawning grounds from far around.
            double range = p.Aquatic ? Math.Max(700, p.HomeRange * 4) : Math.Max(400, p.HomeRange * 2.5);
            foreach (var o in HerdsNear(h.X, h.Z, range))
                if (o.Id != h.Id && o.Sp == h.Sp && o.Type == h.Type && o.M.Any(m => m.Male && m.AgeDays(day) >= matureD)) return true;
            return false;
        }

        void Roles(Herd h, SpeciesProfile p, double day, double matureD)
        {
            if (p.Social is not (Social.Pack or Social.Pair or Social.Harem or Social.Clan)) return;
            bool needF = p.Social != Social.Harem && !h.M.Any(m => !m.Male && m.Breeder);
            bool needM = p.Social is not Social.Clan && !h.M.Any(m => m.Male && m.Breeder);
            if (needF) { var f = h.M.Where(m => !m.Male && m.AgeDays(day) >= matureD).OrderBy(m => m.Born).FirstOrDefault(); if (f != null) { f.Breeder = true; h.Note(day, "a new breeding female leads"); } }
            if (needM) { var m = h.M.Where(x => x.Male && x.AgeDays(day) >= matureD).OrderBy(x => x.Born).FirstOrDefault(); if (m != null) { m.Breeder = true; h.Note(day, "a new breeding male leads"); } }
        }

        // ---------------- death ----------------
        public void Kill(Herd h, Member m, string cause, Herd killer, double day)
        {
            if (!h.M.Remove(m)) return;
            h.Lost++;
            if (h.M.Count <= 3 || m.Breeder || killer != null) h.Note(day, (m.Male ? "a male " : "a female ") + (killer != null ? "was killed by " + (killer.Name ?? Label(killer)) : cause));
            Events.Died(h, m, killer != null ? "killed by " + Label(killer) : cause, killer);
            foreach (var c in h.M) if (c.Mother == m.Id) c.Mother = 0;
        }

        /// <summary>A body the blight has risen in: it leaves its group (and the record) but its body stays in the world, infested.</summary>
        public void TakeByBlight(Herd h, Member m, double day)
        {
            if (!h.M.Remove(m)) return;
            h.TakenByBlight++;
            h.Note(day, (m.Male ? "a male" : "a female") + " rose as a blighted thing");
            Events.Died(h, m, "rose as a blighted thing", null);
            foreach (var c in h.M) if (c.Mother == m.Id) c.Mother = 0;
        }

        public string Label(Herd h) => (Profiles.TryGetValue(h.Sp, out var p) ? p.Name : h.Sp).ToLowerInvariant() + (string.IsNullOrEmpty(h.Type) ? "" : " (" + h.Type + ")");

        // ---------------- hunting ----------------
        List<Member> Hunters(Herd h, SpeciesProfile p, double day)
        {
            double matureD = Days(p.MaturityDays) * 0.6;
            return h.M.Where(m => m.AgeDays(day) >= matureD && !(m.DueDay > 0 && m.DueDay - day < Days(14))).ToList();
        }

        void Hunt(Herd h, SpeciesProfile p, double day, double dt)
        {
            var hunters = Hunters(h, p, day);
            if (hunters.Count == 0) return;
            double need = p.DailyMeatKg * hunters.Count;
            if (h.Larder >= need * 1.5) return;
            double range = p.HomeRange * 1.3;
            var targets = new List<(Herd herd, Member m, double w)>();
            double E = 0;
            foreach (var o in HerdsNear(h.X, h.Z, range))
            {
                if (o.Id == h.Id || o.Mode is "hibernate" or "away") continue;
                PreyPref pref = null;
                foreach (var pp in p.Prey) if (Matches(pp.Prey, o) && (pref == null || pp.Prey.Length > pref.Prey.Length)) pref = pp;
                if (pref == null) continue;
                var op = Profile(o);
                if (op == null) continue;
                // Bears fish the salmon runs; out in open water fish are beyond them.
                // Ospreys, herons, cormorants and the like fish for a living.
                if (op.Aquatic && !p.Aquatic && o.MigSeason != "spawn" && !(p.Flies && p.Diet is "piscivore" or "fisher")) continue;
                double dist = Math.Sqrt((o.X - h.X) * (o.X - h.X) + (o.Z - h.Z) * (o.Z - h.Z));
                double near = 1 - 0.6 * dist / range;
                // Big, healthy herds defend themselves (muskox rings, moose); stragglers, the young and old go first.
                double groupDefence = o.M.Count >= 6 ? 0.7 : 1;
                // Thin prey is hard to find: below what the land holds it hides in the best cover (a refuge).
                // Measured over the land, not the territory: a pair always fills its own territory however few pairs are left.
                double oc = Crowd(o, op, RegionAt(o.X, o.Z), day, regional: true);
                double thin = Math.Clamp(op.Aquatic ? Math.Pow(oc, 1.5) : oc, 0.05, 1.3);
                groupDefence *= thin;
                // A bird reaches only the shallows and the top of the water; most fish are out of its reach most of the time.
                if (op.Aquatic && !p.Aquatic && o.MigSeason != "spawn") groupDefence *= 0.3;
                foreach (var m in o.M)
                {
                    if (m.Active || m.Taken) continue;
                    double age = m.AgeDays(day);
                    bool young = age < Days(op.MaturityDays) * 0.5;
                    if (pref.YoungOnly && !young) continue;
                    // Fry are too small to be worth a pike's while (and the record doesn't track the plankton-sized ones).
                    if (op.Aquatic && age < Days(op.MaturityDays) * 0.2) continue;
                    double vul = young ? (op.Aquatic ? 1.2 : 2.5) : age > op.LifespanYears * S.DaysPerYear * 0.75 ? 1.6 : 1;
                    if (m.Cond < 0.3) vul *= 1.6;
                    double sizeRatio = op.BodyKg / Math.Max(1, p.BodyKg * hunters.Count);
                    if (!young && sizeRatio > 1.5) vul *= 1.5 / sizeRatio;
                    double w = pref.Weight * vul * near * groupDefence;
                    if (w <= 0) continue;
                    targets.Add((o, m, w));
                    E += w;
                }
            }
            if (E <= 0) return;
            // Search gets slow when prey is thin: half the top kill rate at roughly half the prey the range would hold.
            // Fish meet their prey far more often than a wolf meets a deer: they share one body of water and shoals are easy to find.
            double a = (p.Aquatic ? 0.15 : 0.012) * S.Predation * Math.Sqrt(hunters.Count);
            // Type III response: hunters switch to other food when a prey gets scarce, which leaves the last few a refuge.
            double aE2 = a * E * a * E;
            double expected = p.MaxKillsPerDay * dt * (aE2 / (1 + aE2));
            int kills = 0;
            while (expected > 0 && kills < 6)
            {
                if (Rng.NextDouble() >= Math.Min(1, expected)) break;
                expected -= 1;
                double pick = Rng.NextDouble() * E, acc = 0;
                foreach (var (herd, m, w) in targets)
                {
                    acc += w;
                    if (acc < pick) continue;
                    if (!herd.M.Contains(m)) break;
                    var op = Profile(herd);
                    double age = m.AgeDays(day);
                    double mass = op.BodyKg * (op.Aquatic ? Math.Clamp(age / Days(op.MaturityDays), 0.1, 1) : age < Days(op.MaturityDays) * 0.5 ? 0.25 : 1);
                    h.Larder += mass * 0.6;
                    h.Kills++;
                    h.LastKill = day;
                    kills++;
                    // Eating a blighted animal passes the blight on.
                    if (m.Blight > 0.2 && hunters.Count > 0) { var hm = hunters[Rng.Next(hunters.Count)]; hm.Blight = Math.Min(0.98, hm.Blight + 0.25 * m.Blight); }
                    Kill(herd, m, "killed", h, day);
                    if (herd.M.Count == 0) RemoveHerd(herd);
                    break;
                }
            }
            if (kills > 0) h.Note(day, kills == 1 ? "made a kill" : $"made {kills} kills");
        }

        // ---------------- leaving home ----------------
        void Disperse(Herd h, SpeciesProfile p, double day, double dt, double matureD)
        {
            double from = Days(p.DispersalDays);
            var leavers = new List<Member>();
            foreach (var m in h.M)
            {
                if (m.Breeder || m.Active) continue;
                double age = m.AgeDays(day);
                if (age < from) continue;
                bool sexLeaves = p.Disperses == "both" || (p.Disperses == "m") == m.Male;
                bool mustGo = p.Social switch
                {
                    Social.Pack => sexLeaves && h.M.Count > 2,
                    Social.Pair => sexLeaves,
                    Social.Clan => sexLeaves && m.Male,
                    Social.Harem => sexLeaves && m.Male && h.M.Count(x => x.Male) > 1,
                    Social.Herd => sexLeaves && m.Male && h.M.Any(x => !x.Male),
                    Social.Shoal or Social.Flock => false,
                    _ => m.Mother != 0 || h.M.Count > 1 && sexLeaves,
                };
                if (!mustGo) continue;
                double hurry = age > from + Days(365) ? 4 : 1;
                if (Rng.NextDouble() < 1 - Math.Exp(-dt * hurry / Math.Max(1, Days(90)))) leavers.Add(m);
            }
            foreach (var m in leavers)
            {
                var (x, z) = FindRoom(h, p, p.DispersalRange);
                var nh = AddHerd(h.Sp, h.Type, x, z, day);
                h.M.Remove(m);
                m.Mother = 0;
                nh.M.Add(m); nh.NextId = Math.Max(nh.NextId, m.Id + 1);
                nh.Y = h.Y;
                nh.Note(day, $"set out from {(h.Name ?? "its birth group")} to find a place of its own");
                Events.Founded(nh, h);
            }
        }

        /// <summary>Somewhere within range with land that suits the type and room left on it (known regions only).</summary>
        public (double x, double z) FindRoom(Herd h, SpeciesProfile p, double range)
        {
            if (p.Aquatic)
            {
                var w = PickSpot(h, p, h.X, h.Z, Math.Max(range, 64));
                return w != null ? (w.X, w.Z) : (h.X, h.Z);
            }
            double bestScore = double.MinValue, bx = h.X, bz = h.Z;
            for (int i = 0; i < 12; i++)
            {
                double ang = Rng.NextDouble() * Math.PI * 2, d = range * (0.4 + Rng.NextDouble() * 0.8);
                double x = h.X + Math.Cos(ang) * d, z = h.Z + Math.Sin(ang) * d;
                var r = RegionAt(x, z);
                if (r == null || r.Samples == 0) continue;
                double k = Capacity(p, h.Type, r);
                if (k <= 0.05) continue;
                Tally(h.LastDay);
                double n = tally.TryGetValue((RegionKey(x, z), TallyKey(h, p)), out var v) ? v : 0;
                double score = Suit(h.Sp, h.Type, r) * (1 - Math.Min(1, n / Math.Max(0.4, k))) + Rng.NextDouble() * 0.15;
                if (score > bestScore) { bestScore = score; bx = x; bz = z; }
            }
            if (bestScore == double.MinValue)
            {
                double ang = Rng.NextDouble() * Math.PI * 2;
                bx = h.X + Math.Cos(ang) * p.HomeRange; bz = h.Z + Math.Sin(ang) * p.HomeRange;
            }
            return (bx, bz);
        }

        // ---------------- joining and splitting ----------------
        void Gather(Herd h, SpeciesProfile p, double day, double yf, double temp)
        {
            // Lone wolves, foxes and wargs looking for a mate pair up into a new pack.
            if (p.Social is Social.Pack or Social.Pair && h.M.Count == 1)
            {
                var me = h.M[0];
                foreach (var o in HerdsNear(h.X, h.Z, Math.Max(p.HomeRange * 1.6, p.DispersalRange)))
                {
                    if (o.Id == h.Id || o.Sp != h.Sp || o.Type != h.Type || o.M.Count != 1 || o.M[0].Male == me.Male || o.AnyActive) continue;
                    var m = o.M[0];
                    o.M.Clear();
                    m.Id = h.NextId++; m.Mother = 0;
                    h.M.Add(m);
                    me.Breeder = m.Breeder = true;
                    h.Name ??= Names.For(p, Rng);
                    RemoveHerd(o);
                    h.Note(day, "two wanderers met and paired: a new " + (p.Social == Social.Pack ? "pack" : "pair") + " is founded");
                    return;
                }
            }
            // Bachelor males band together; deer, muskox and arctic hares gather in winter yards.
            bool winter = temp < 0 || SpeciesProfile.InWindow(yf, 11.5 / 12, 2.0 / 12);
            bool bachelor = p.Social == Social.Herd && h.M.All(m => m.Male);
            if ((p.WinterAggregates && winter) || bachelor)
            {
                int limit = (int)(p.GroupMax * (winter && p.WinterAggregates ? 2.5 : 1));
                foreach (var o in HerdsNear(h.X, h.Z, 64))
                {
                    if (o.Id == h.Id || o.Sp != h.Sp || o.Type != h.Type || o.AnyActive || h.AnyActive) continue;
                    if (bachelor && !o.M.All(m => m.Male)) continue;
                    if (o.M.Count + h.M.Count > limit) continue;
                    foreach (var m in o.M) { int old = m.Id; m.Id = h.NextId++; foreach (var c in o.M) if (c.Mother == old) c.Mother = -m.Id; }
                    foreach (var c in o.M) if (c.Mother < 0) c.Mother = -c.Mother;
                    h.M.AddRange(o.M);
                    o.M.Clear();
                    RemoveHerd(o);
                    h.Note(day, winter && p.WinterAggregates ? "joined another group for the winter" : "bachelors banded together");
                    return;
                }
            }
            // Groups that have grown too big split along family lines and the new group moves off.
            int cap = (int)(p.GroupMax * (p.WinterAggregates && winter ? 2.5 : 1.5));
            // Pairs never split: their young leave on their own when grown (Disperse); splitting took nestlings from their parents.
            if (h.M.Count > Math.Max(3, cap) && !h.AnyActive && p.Social is not (Social.Solitary or Social.Pair))
            {
                var split = new List<Member>();
                if (p.Social == Social.Shoal) split.AddRange(h.M.Where(m => !m.Active).OrderBy(_ => Rng.Next()).Take(h.M.Count / 2));
                else if (p.Social == Social.Flock)
                    foreach (var a in h.M.Where(m => !m.Active && m.Mother == 0).OrderBy(_ => Rng.Next()))
                    {
                        if (split.Count >= h.M.Count / 2) break;
                        split.Add(a);
                        split.AddRange(h.M.Where(c => c.Mother == a.Id && !c.Active));
                    }
                else foreach (var f in h.M.Where(m => !m.Male && !m.Breeder).OrderBy(_ => Rng.Next()))
                {
                    if (split.Count >= h.M.Count / 2) break;
                    split.Add(f);
                    split.AddRange(h.M.Where(c => c.Mother == f.Id));
                }
                if (split.Count == 0) return;
                var (x, z) = FindRoom(h, p, p.HomeRange * 1.5);
                var nh = AddHerd(h.Sp, h.Type, x, z, day);
                nh.Y = h.Y;
                foreach (var m in split) { h.M.Remove(m); }
                var map = new Dictionary<int, int>();
                foreach (var m in split) { map[m.Id] = nh.NextId; m.Id = nh.NextId++; }
                foreach (var m in split) m.Mother = map.TryGetValue(m.Mother, out var nm) ? nm : 0;
                nh.M.AddRange(split);
                if (p.Social is Social.Clan) nh.M[0].Breeder = true;
                nh.Note(day, $"split from {(h.Name ?? "a larger group")}");
                h.Note(day, $"grew too large; {split.Count} split off");
                Events.Founded(nh, h);
            }
        }

        // ---------------- moving ----------------
        void Move(Herd h, SpeciesProfile p, double day, double dt, double yf)
        {
            if (h.Mode == "den" && h.HasDen)
            {
                StepToward(h, h.DX, h.DZ, p.HomeRange * 0.5 * dt);
                return;
            }
            Migrate(h, p, day, yf);
            if (h.HasTarget)
            {
                double speed = Math.Max(p.HomeRange * 0.4, p.MigrationRange / 10.0) * dt;
                if (StepToward(h, h.TX, h.TZ, speed))
                {
                    h.HasTarget = false; h.HomeX = h.TX; h.HomeZ = h.TZ;
                    if (h.MigSeason != null) h.Note(day, h.MigSeason switch { "summer" => "reached its summer range", "winter" => "reached its winter range", "spawn" => "reached its spawning water", _ => "was back in its home water" });
                    if (p.Den != DenKind.None && p.Den is not DenKind.Communal) h.HasDen = false;
                }
                return;
            }
            if (p.Aquatic)
            {
                // Fish keep to known water: drift between spots near home, a little at a time.
                if (Rng.NextDouble() < 0.3 * dt)
                {
                    var w = PickSpot(h, p, h.HomeX, h.HomeZ, p.HomeRange);
                    if (w != null && StepToward(h, w.X + (Rng.NextDouble() - 0.5) * 6, w.Z + (Rng.NextDouble() - 0.5) * 6, p.HomeRange * 0.5 * dt)) h.Y = w.TopY;
                }
                return;
            }
            // Daily wandering within the home range, pulled back toward home.
            double ang = Rng.NextDouble() * Math.PI * 2, d = p.HomeRange * 0.6 * Math.Sqrt(Rng.NextDouble());
            double tx = h.HomeX + Math.Cos(ang) * d, tz = h.HomeZ + Math.Sin(ang) * d;
            StepToward(h, tx, tz, p.HomeRange * 0.35 * dt);
        }

        bool StepToward(Herd h, double tx, double tz, double maxStep)
        {
            double dx = tx - h.X, dz = tz - h.Z, d = Math.Sqrt(dx * dx + dz * dz);
            if (d <= maxStep) { MoveHerd(h, tx, tz); return true; }
            MoveHerd(h, h.X + dx / d * maxStep, h.Z + dz / d * maxStep);
            return false;
        }

        void Migrate(Herd h, SpeciesProfile p, double day, double yf)
        {
            if (p.Migration == Migration.None || p.MigrationRange <= 0) return;
            if (p.Aquatic) { MigrateFish(h, p, day, yf); return; }
            if (p.Migration is Migration.Altitudinal or Migration.Seasonal)
            {
                string season = SpeciesProfile.InWindow(yf, 4.5 / 12, 9.5 / 12) ? "summer" : "winter";
                if (h.MigSeason == season) return;
                h.MigSeason = season;
                Region best = null; double bestScore = double.MinValue;
                foreach (var r in RegionsWithin(h.X, h.Z, p.MigrationRange))
                {
                    double suit = Suit(h.Sp, h.Type, r);
                    if (suit < 0.15) continue;
                    double score = p.Migration == Migration.Altitudinal
                        ? (season == "summer" ? r.YRel : -r.YRel) * 3 + suit
                        : (season == "summer" ? -r.Temp * 0.15 - r.Forest : r.Temp * 0.15 + r.Forest) + suit;
                    score += Rng.NextDouble() * 0.2;
                    if (score > bestScore) { bestScore = score; best = r; }
                }
                if (best == null) return;
                SetTarget(h, (best.RX + 0.5) * S.RegionSize, (best.RZ + 0.5) * S.RegionSize);
                h.Note(day, season == "summer" ? "set off for its summer range" : "set off for its winter range");
                return;
            }
            if (p.Migration == Migration.Nomadic)
            {
                if (day < h.NextNomad) return;
                h.NextNomad = day + S.DaysPerYear / 10;
                Region best = null; double bestScore = double.MinValue;
                foreach (var r in RegionsWithin(h.X, h.Z, p.MigrationRange))
                {
                    double suit = Suit(h.Sp, h.Type, r);
                    if (suit < 0.15) continue;
                    double score = suit * Forage(p, r, TempNow(r, yf, day), HabitatOf(h.Sp, h.Type)) * (1 - Math.Min(0.8, Crowd(h, p, r, day) * 0.3)) + Rng.NextDouble() * 0.2;
                    if (score > bestScore) { bestScore = score; best = r; }
                }
                if (best != null && RegionKey(h.X, h.Z) != RegionKey(best.RX, best.RZ))
                {
                    SetTarget(h, (best.RX + Rng.NextDouble()) * S.RegionSize, (best.RZ + Rng.NextDouble()) * S.RegionSize);
                    h.Note(day, "moved on after better grazing");
                }
                return;
            }
            if (p.Migration == Migration.FollowPrey)
            {
                if (h.Mode == "den" || day - h.LastKill < S.DaysPerYear / 15 || day < h.NextNomad) return;
                h.NextNomad = day + S.DaysPerYear / 12;
                double bestPrey = 0; double bx = 0, bz = 0;
                foreach (var o in HerdsNear(h.X, h.Z, p.MigrationRange))
                {
                    double w = 0;
                    foreach (var pp in p.Prey) if (Matches(pp.Prey, o)) w = Math.Max(w, pp.Weight);
                    if (w <= 0) continue;
                    double v = w * o.M.Count;
                    if (v > bestPrey) { bestPrey = v; bx = o.X; bz = o.Z; }
                }
                if (bestPrey > 0 && (bx - h.X) * (bx - h.X) + (bz - h.Z) * (bz - h.Z) > p.HomeRange * p.HomeRange)
                {
                    SetTarget(h, bx, bz);
                    h.HasDen = false;
                    h.Note(day, "hunting was poor; followed the herds");
                }
            }
        }

        void SetTarget(Herd h, double x, double z) { h.TX = x; h.TZ = z; h.HasTarget = true; }

        /// <summary>
        /// Spawning runs: a little before the spawning season the shoal heads for its spawning water (upstream fresh water for
        /// river fish; from the sea into a river for salmon and sturgeon) and goes back once the season is over. Seasonal sea
        /// fish (tuna, mackerel, herring) follow the warm water: poleward in summer, back in winter.
        /// </summary>
        void MigrateFish(Herd h, SpeciesProfile p, double day, double yf)
        {
            if (p.Migration == Migration.Spawning)
            {
                bool run = SpeciesProfile.InWindow(yf, p.BreedFrom - 0.06, p.BreedTo);
                string season = run ? "spawn" : "home";
                if (h.MigSeason == season || h.MigSeason == null && !run) { h.MigSeason ??= "home"; return; }
                h.MigSeason = season;
                if (run)
                {
                    h.BaseX = h.HomeX; h.BaseZ = h.HomeZ;
                    WaterSpot best = null; double bs = double.MinValue;
                    foreach (var w in SpotsWithin(h.X, h.Z, p.MigrationRange, "fresh"))
                    {
                        double d = Math.Sqrt((w.X - h.X) * (w.X - h.X) + (w.Z - h.Z) * (w.Z - h.Z));
                        // Upstream (higher water) is better; the nearest river mouth is fine for sea fish.
                        double s = (p.Anadromous ? -d / Math.Max(1, p.MigrationRange) : w.TopRel * 20) + Rng.NextDouble() * 0.3;
                        if (s > bs) { bs = s; best = w; }
                    }
                    if (best == null || (best.X - h.X) * (best.X - h.X) + (best.Z - h.Z) * (best.Z - h.Z) < 32 * 32) return;
                    SetTarget(h, best.X, best.Z);
                    h.Note(day, p.Anadromous ? "ran up from the sea to spawn" : "ran upstream to spawn");
                }
                else if (h.BaseX != 0 || h.BaseZ != 0)
                {
                    SetTarget(h, h.BaseX, h.BaseZ);
                    h.Note(day, p.Anadromous ? "went back down to the sea" : "went back down to its home water");
                }
                return;
            }
            if (p.Migration == Migration.Seasonal)
            {
                string season = SpeciesProfile.InWindow(yf, 4.5 / 12, 9.5 / 12) ? "summer" : "winter";
                if (h.MigSeason == season) return;
                h.MigSeason = season;
                WaterSpot best = null; double bs = double.MinValue;
                var hab = HabitatOf(h.Sp, h.Type);
                foreach (var r in RegionsWithin(h.X, h.Z, p.MigrationRange))
                {
                    if (hab != null && hab.Suit(r) <= 0) continue;
                    var w = r.Spots.Find(x => x.Is(p.Water));
                    if (w == null) continue;
                    double s = (season == "summer" ? -r.Temp : r.Temp) * 0.2 + Rng.NextDouble() * 0.5;
                    if (s > bs) { bs = s; best = w; }
                }
                if (best == null) return;
                SetTarget(h, best.X, best.Z);
                h.Note(day, season == "summer" ? "followed the warming water toward the cold seas" : "followed the warm water south for the winter");
            }
        }

        IEnumerable<Region> RegionsWithin(double x, double z, double range)
        {
            int rs = S.RegionSize;
            int r0x = (int)Math.Floor((x - range) / rs), r1x = (int)Math.Floor((x + range) / rs);
            int r0z = (int)Math.Floor((z - range) / rs), r1z = (int)Math.Floor((z + range) / rs);
            for (int rx = r0x; rx <= r1x; rx++)
                for (int rz = r0z; rz <= r1z; rz++)
                    if (Regions.TryGetValue(RegionKey(rx, rz), out var r) && r.Samples > 0) yield return r;
        }

        // ---------------- census ----------------
        public Dictionary<string, (int herds, int animals, int young)> Census(double today)
        {
            var c = new Dictionary<string, (int, int, int)>();
            foreach (var h in Herds.Values)
            {
                var p = Profile(h);
                string k = h.Sp + "-" + h.Type;
                c.TryGetValue(k, out var v);
                int young = p == null ? 0 : h.M.Count(m => m.AgeDays(today) < Days(p.MaturityDays));
                c[k] = (v.Item1 + 1, v.Item2 + h.M.Count, v.Item3 + young);
            }
            return c;
        }
    }

    /// <summary>Names for packs and clans, so a player or a knight can tell "the Ashen Ridge pack" from the next one.</summary>
    public static class Names
    {
        static readonly string[] A = { "Ashen", "Grey", "Black", "Frost", "Iron", "Hollow", "Red", "Silent", "Moss", "Storm", "Pale", "Bitter", "Long", "Thorn", "Cinder", "Wind", "Dusk", "Bone", "Elder", "Stone" };
        static readonly string[] B = { "Ridge", "Fen", "Water", "Pine", "Hollow", "Crag", "Moor", "Brook", "Wood", "Vale", "Tor", "Marsh", "Scar", "Heath", "Glen", "Ford", "Barrow", "Mere", "Dale", "Cairn" };

        public static string For(SpeciesProfile p, Random rng)
        {
            string kind = p.Social switch { Social.Pack => "pack", Social.Clan => "clan", _ => null };
            string place = A[rng.Next(A.Length)] + " " + B[rng.Next(B.Length)];
            return kind == null ? "the " + place + " " + p.Name.ToLowerInvariant() : "the " + place + " " + kind;
        }
    }
}
