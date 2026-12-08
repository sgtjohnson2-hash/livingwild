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
        public int NextId = 1;
        public List<Member> M = new();
        public List<string> Log = new();
        public int Kills, Born, Lost;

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
    public class Region
    {
        public int RX, RZ;
        public double Temp, Rain, Forest, Shrub, YRel = 1.1, Water;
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
        public bool Aquatic;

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
            double s = Fuzzy(r.Temp, MinTemp, MaxTemp, 6)
                * Fuzzy(r.Rain, MinRain, MaxRain, 0.15)
                * Fuzzy(r.Forest, MinForest, MaxForest, 0.2)
                * Fuzzy(r.Shrub, MinShrubs, MaxShrubs, 0.2)
                * Fuzzy(Math.Max(r.Forest, r.Shrub), MinForestOrShrubs, 2, 0.2)
                * Fuzzy(r.YRel, MinY, MaxY, 0.12);
            return s * (1 - 0.95 * Math.Clamp((r.Water - 0.3) / 0.6, 0, 1));
        }
    }
}
