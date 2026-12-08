using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace LivingWild.Core
{
    /// <summary>One animal. Lives on in the record whether or not it has a body in the world.</summary>
    public class Member
    {
        public int Id;
        public bool Male;
        /// <summary>Game day of birth.</summary>
        public double Born;
        /// <summary>Body condition 0..1 (fat and strength). Falls in hunger and cold, rises when fed.</summary>
        public double Cond = 0.7;
        public double DueDay = -1;
        public int LitterDue;
        public double LastBirth = -1e9;
        /// <summary>Conceptions in BirthYear (the calendar year); LittersPerYear limits it.</summary>
        public int BirthsThisYear;
        public int BirthYear = -1;
        public int Mother;
        /// <summary>Pack breeder (the alpha pair) or harem holder.</summary>
        public bool Breeder;
        /// <summary>The body in the world, 0 = none. Its chunk may be unloaded (then it is stored with the chunk).</summary>
        public long EntityId;
        /// <summary>Bumped every time a new body is made, so a stale stored body can be recognised when its chunk loads.</summary>
        public int Serial;
        /// <summary>Where the body was last seen.</summary>
        public double BX, BY, BZ;
        /// <summary>The Murmur blight in this animal, 0..1 (mirrors the body's murmur:infection while it has one).</summary>
        public double Blight;
        /// <summary>Fully taken by the blight on paper: it rises as an infested version of itself as soon as it gets a body.</summary>
        public bool Taken;
        /// <summary>Set by the mod each tick: the body is loaded and being simulated by the game (a player or a keeper is near).</summary>
        [JsonIgnore] public bool Active;
        [JsonIgnore] public bool Loaded;

        public double AgeDays(double today) => today - Born;
    }

    /// <summary>A group that lives together: a pack, a herd, a sow and her litter, a lone bear.</summary>
    public class Herd
    {
        public long Id;
        public string Sp;
        public string Type;
        public string Name;
        public double X, Y, Z;
        public double HomeX, HomeZ;
        public double TX, TZ;
        public bool HasTarget;
        public bool HasDen, DenPlaced;
        public double DX, DY, DZ;
        public string DenNote;
        /// <summary>roam, den, hibernate, migrate.</summary>
        public string Mode = "roam";
        public string MigSeason;
        public double Larder;
        public double LastKill;
        public double LastDay;
        public double Founded;
        public double NextNomad;
        /// <summary>Fish on a spawning run: where they came from, to go back after.</summary>
        public double BaseX, BaseZ;
        public int NextId = 1;
        public List<Member> M = new();
        public List<string> Log = new();
        public int Kills, Born, Lost, TakenByBlight;
        /// <summary>Nest block placed for this season's eggs (birds), 0 = none.</summary>
        public int NX, NY, NZ;
        public bool NestPlaced;

        public Member Add(bool male, double born, double cond)
        {
            var m = new Member { Id = NextId++, Male = male, Born = born, Cond = cond };
            M.Add(m);
            return m;
        }

        public void Note(double day, string what)
        {
            Log.Add($"day {day:0}: {what}");
            if (Log.Count > 16) Log.RemoveAt(0);
        }

        [JsonIgnore] public bool AnyActive { get { foreach (var m in M) if (m.Active) return true; return false; } }
        [JsonIgnore] public bool AnyLoaded { get { foreach (var m in M) if (m.Loaded) return true; return false; } }
    }

    /// <summary>A 256x256 patch of land as the animals know it: its climate, height and cover, averaged from loaded columns.</summary>
    /// <summary>A sampled open-water column: where fish can be.</summary>
    public class WaterSpot
    {
        public double X, Z;
        /// <summary>"fresh", "salt" or "reef" (salt water over coral).</summary>
        public string Kind;
        public double TopY, BottomY, TopRel, BottomRel;
        public bool Is(string kind) => Kind == kind || kind == "salt" && Kind == "reef";
    }

    public class Region
    {
        public int RX, RZ;
        public double Temp, Rain, Forest, Shrub, YRel = 1.1, Water;
        /// <summary>Share of samples that were fresh water, sea, and sea over coral.</summary>
        public double Fresh, Salt, Reef;
        public List<WaterSpot> Spots = new();
        public const int MaxSpots = 32;

        /// <summary>Records what kind of water a sample column held (call with null for dry land), after AddSample.</summary>
        public void AddWater(string kind, double x, double z, double topY, double bottomY, double topRel, double bottomRel)
        {
            double w = Samples <= 1 ? 1 : 1.0 / Samples;
            Fresh += ((kind == "fresh" ? 1 : 0) - Fresh) * w;
            Salt += ((kind is "salt" or "reef" ? 1 : 0) - Salt) * w;
            Reef += ((kind == "reef" ? 1 : 0) - Reef) * w;
            if (kind == null || topY - bottomY < 1) return;
            var s = new WaterSpot { X = x, Z = z, Kind = kind, TopY = topY, BottomY = bottomY, TopRel = topRel, BottomRel = bottomRel };
            if (Spots.Count < MaxSpots) Spots.Add(s); else Spots[(int)(Math.Abs(x * 31 + z) % MaxSpots)] = s;
        }

        public double WaterShare(string kind) => kind == "fresh" ? Fresh : kind == "reef" ? Reef : kind == "salt" ? Salt : 0;
        public int Samples;
        public bool Seeded;

        public void AddSample(double temp, double rain, double forest, double shrub, double yRel, bool water)
        {
            int n = Samples;
            double w = 1.0 / (n + 1);
            Temp += (temp - Temp) * (n == 0 ? 1 : w);
            Rain += (rain - Rain) * (n == 0 ? 1 : w);
            Forest += (forest - Forest) * (n == 0 ? 1 : w);
            Shrub += (shrub - Shrub) * (n == 0 ? 1 : w);
            YRel += (yRel - YRel) * (n == 0 ? 1 : w);
            Water += ((water ? 1 : 0) - Water) * (n == 0 ? 1 : w);
            Samples = Math.Min(n + 1, 1000);
        }
    }

    /// <summary>The climate a type of animal lives in (from the game's own spawn conditions).</summary>
    public class Habitat
    {
        public double MinTemp = -50, MaxTemp = 50, MinRain = 0, MaxRain = 1, MinForest = 0, MaxForest = 1, MinShrubs = 0, MaxShrubs = 1, MinForestOrShrubs = 0, MinY = 0, MaxY = 2;
        /// <summary>Adults per chunk the game's worldgen puts down (TriesPerChunk x group size), if known.</summary>
        public double WorldgenPerChunk = -1;
        public bool Aquatic => Water != null;
        /// <summary>Fish: which water ("fresh", "salt", "reef").</summary>
        public string Water;
        /// <summary>Waterbirds: "fresh", "salt" or "any" water must be in the region.</summary>
        public string NearWater;
        /// <summary>Non-zero: the game spreads this type in patches (randomMapCodePool); same seed, same patches.</summary>
        public int PatchSeed;

        static double Fuzzy(double v, double lo, double hi, double margin)
        {
            if (v >= lo && v <= hi) return 1;
            double d = v < lo ? lo - v : v - hi;
            return Math.Max(0, 1 - d / margin);
        }

        /// <summary>0..1, how well the region suits this animal. Soft edges so populations thin out instead of stopping dead.</summary>
        public double Suit(Region r)
        {
            if (r == null || r.Samples == 0) return 0;
            if (Aquatic) return SuitWater(r);
            double s = Fuzzy(r.Temp, MinTemp, MaxTemp, 6)
                * Fuzzy(r.Rain, MinRain, MaxRain, 0.15)
                * Fuzzy(r.Forest, MinForest, MaxForest, 0.2)
                * Fuzzy(r.Shrub, MinShrubs, MaxShrubs, 0.2)
                * Fuzzy(Math.Max(r.Forest, r.Shrub), MinForestOrShrubs, 2, 0.2)
                * Fuzzy(r.YRel, MinY, MaxY, 0.12);
            if (NearWater != null)
            {
                // Ducks, geese, herons and seabirds want water in the land: a little is enough, more is better.
                double w = NearWater == "fresh" ? r.Fresh : NearWater == "salt" ? r.Salt : Math.Max(r.Water, r.Fresh + r.Salt);
                return s * Math.Clamp(w * 5, 0, 1);
            }
            return s * (1 - 0.95 * Math.Clamp((r.Water - 0.3) / 0.6, 0, 1));
        }
    

        /// <summary>
        /// Fish: the water temperature range, the share of the region that is the right water (so K scales with water area), a
        /// spot deep or shallow enough for the type, and the game's patchy distribution of types.
        /// </summary>
        double SuitWater(Region r)
        {
            double share = r.WaterShare(Water);
            if (share <= 0 || !r.Spots.Exists(s => s.Is(Water) && s.BottomRel <= MaxY + 0.03 && s.TopRel >= MinY - 0.05)) return 0;
            return Fuzzy(r.Temp, MinTemp, MaxTemp, 4) * share * Patch(r.RX, r.RZ);
        }

        /// <summary>0.15..1 smooth noise over ~4x4 regions: where this type is common and where it is scarce.</summary>
        public double Patch(int rx, int rz)
        {
            if (PatchSeed == 0) return 1;
            double fx = rx / 4.0, fz = rz / 4.0;
            int x0 = (int)Math.Floor(fx), z0 = (int)Math.Floor(fz);
            double tx = fx - x0, tz = fz - z0;
            tx = tx * tx * (3 - 2 * tx); tz = tz * tz * (3 - 2 * tz);
            double a = Hash(x0, z0), b = Hash(x0 + 1, z0), c = Hash(x0, z0 + 1), d = Hash(x0 + 1, z0 + 1);
            double v = (a * (1 - tx) + b * tx) * (1 - tz) + (c * (1 - tx) + d * tx) * tz;
            return 0.15 + 0.85 * Math.Clamp((v - 0.3) / 0.4, 0, 1);
        }

        double Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + PatchSeed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (double)0xFFFFFF;
            }
        }
    }
}
