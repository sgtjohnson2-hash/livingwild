using System;
using System.Collections.Generic;
using System.Linq;
using LivingWild.Core;
using Xunit;

namespace LivingWild.Tests
{
    public class FishTests
    {
        class Log : ISimEvents
        {
            public List<(string sp, double day, int n)> Births = new();
            public Dictionary<string, int> Deaths = new();
            public void Born(Herd h, Member mother, List<Member> young) => Births.Add((h.Sp, h.LastDay, young.Count));
            public void Died(Herd h, Member m, string cause, Herd killer) { string k = h.Sp + " " + (killer != null ? "killed by " + killer.Sp : cause); Deaths[k] = (Deaths.TryGetValue(k, out var v) ? v : 0) + 1; }
        }

        static Ecosystem Eco(int seed)
        {
            var eco = new Ecosystem { Rng = new Random(seed) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            return eco;
        }

        /// <summary>A region with n sampled columns of the given water (null = dry land).</summary>
        static Region Water(Ecosystem eco, int rx, int rz, string kind, double temp, double topRel = 0.98, int n = 8, double depth = 6)
        {
            var r = eco.GetOrAddRegion(rx, rz);
            var rng = new Random(rx * 100 + rz);
            for (int i = 0; i < n; i++)
            {
                double x = (rx + rng.NextDouble()) * 256, z = (rz + rng.NextDouble()) * 256;
                r.AddSample(temp, 0.5, 0.3, 0.3, topRel, kind != null);
                double top = topRel * 110;
                r.AddWater(kind, x, z, top, top - depth, topRel, (top - depth) / 110);
            }
            return r;
        }

        static void Run(Ecosystem eco, double from, double days)
        {
            for (double d = from + 1; d <= from + days; d++)
                foreach (var h in eco.Herds.Values.ToList()) eco.Advance(h, d);
        }

        static int Count(Ecosystem eco, string sp) => eco.Herds.Values.Where(h => h.Sp == sp).Sum(h => h.M.Count);

        [Fact]
        public void Every_vanilla_fish_has_a_profile()
        {
            var keys = Ecology.Defaults().Select(p => p.Key).ToHashSet();
            foreach (var g in new[] { "alewife", "chub", "crappie", "perch", "piranha", "trout", "bass", "carp", "catfish", "pickerel", "salmon", "tilapia", "walleye", "pike", "arapaima", "sheatfish" })
                Assert.Contains("fish-freshwater-" + g, keys);
            foreach (var g in new[] { "bream", "gurnard", "haddock", "hake", "herring", "mackerel", "pollock", "perch", "barracuda", "grouper", "salmon", "snapper", "tuna", "wolf", "amberjack", "mahi-mahi", "wreckfish", "coelacanth", "sturgeon" })
                Assert.Contains("fish-saltwater-" + g, keys);
            foreach (var g in new[] { "angel", "butterfly", "clown", "puffer", "tang", "trigger", "wrasse" })
                Assert.Contains("fish-reef-" + g, keys);
        }

        [Fact]
        public void A_lake_keeps_its_perch_and_pike_for_fifteen_years()
        {
            var eco = Eco(11);
            var log = new Log(); eco.Events = log;
            eco.Habitats["fish-freshwater-perch/european"] = new Habitat { Water = "fresh", MinTemp = -13, MaxTemp = 17, MinY = 0.9, MaxY = 1.0 };
            eco.Habitats["fish-freshwater-pike/northern"] = new Habitat { Water = "fresh", MinTemp = -15, MaxTemp = 25, MinY = 0.8, MaxY = 1.0 };
            eco.Habitats["fish-freshwater-carp/common"] = new Habitat { Water = "fresh", MinTemp = -5, MaxTemp = 12, MinY = 0.8, MaxY = 1.0 };
            for (int x = 0; x < 4; x++) for (int z = 0; z < 4; z++) eco.Seed(Water(eco, x, z, "fresh", 6), 0);
            int perch0 = Count(eco, "fish-freshwater-perch");
            Assert.True(perch0 > 0 && Count(eco, "fish-freshwater-pike") > 0);
            Run(eco, 0, 15 * eco.S.DaysPerYear);
            int perch = Count(eco, "fish-freshwater-perch"), pike = Count(eco, "fish-freshwater-pike"), carp = Count(eco, "fish-freshwater-carp");
            Assert.True(perch > perch0 * 0.3, $"perch {perch0} -> {perch}");
            Assert.True(pike > 0, "pike died out");
            Assert.True(carp > 0, "carp died out");
            Assert.True(log.Deaths.GetValueOrDefault("fish-freshwater-perch killed by fish-freshwater-pike") > 0, "pike never ate a perch");
            Assert.True(perch < 0.3 * 64 * 16 * 4, $"perch {perch} ran away");
        }

        [Fact]
        public void Perch_spawn_in_spring()
        {
            var eco = Eco(12);
            var log = new Log(); eco.Events = log;
            eco.Habitats["fish-freshwater-perch/european"] = new Habitat { Water = "fresh", MinTemp = -13, MaxTemp = 17, MinY = 0.9, MaxY = 1.0 };
            for (int x = 0; x < 3; x++) eco.Seed(Water(eco, x, 0, "fresh", 6), 0);
            Run(eco, 0, 3 * eco.S.DaysPerYear);
            var b = log.Births.Where(x => x.sp == "fish-freshwater-perch").ToList();
            Assert.NotEmpty(b);
            int spring = b.Count(x => { double yf = x.day / eco.S.DaysPerYear % 1; return yf > 0.15 && yf < 0.55; });
            Assert.True(spring >= b.Count * 0.9, $"{spring} of {b.Count} hatches in March-June");
        }

        [Fact]
        public void Pink_salmon_run_up_from_the_sea_spawn_and_die_and_the_run_comes_back()
        {
            var eco = Eco(13);
            var log = new Log(); eco.Events = log;
            eco.Habitats["fish-saltwater-salmon/pink"] = new Habitat { Water = "salt", MinTemp = -11, MaxTemp = 5, MinY = 0.8, MaxY = 1.0 };
            for (int x = 0; x < 3; x++) for (int z = 0; z < 2; z++) eco.Seed(Water(eco, x, z, "salt", 0), 0);
            for (int z = 0; z < 2; z++) { Water(eco, 3, z, "fresh", 0, 1.02, 6, 2); Water(eco, 4, z, "fresh", 0, 1.06, 6, 2); }
            Assert.True(Count(eco, "fish-saltwater-salmon") > 0);
            Run(eco, 0, eco.S.DaysPerYear * 0.85); // to early November
            Assert.Contains(eco.Herds.Values, h => h.Log.Any(l => l.Contains("ran up from the sea")));
            Assert.True(log.Deaths.GetValueOrDefault("fish-saltwater-salmon died after spawning") > 0, "no salmon died after spawning");
            Assert.Contains(log.Births, x => x.sp == "fish-saltwater-salmon");
            Run(eco, eco.S.DaysPerYear * 0.85, eco.S.DaysPerYear * 5);
            Assert.True(Count(eco, "fish-saltwater-salmon") > 0, "the salmon run died out");
            // Back at sea out of season.
            var mid = eco.Herds.Values.Where(h => h.Sp == "fish-saltwater-salmon" && h.MigSeason == "home" && !h.HasTarget).ToList();
            Assert.NotEmpty(mid);
        }

        [Fact]
        public void Fish_live_only_in_their_water_and_never_on_land()
        {
            var eco = Eco(14);
            eco.Habitats["fish-freshwater-perch/european"] = new Habitat { Water = "fresh", MinTemp = -13, MaxTemp = 17, MinY = 0.9, MaxY = 1.0 };
            eco.Habitats["fish-saltwater-herring/atlantic"] = new Habitat { Water = "salt", MinTemp = -19, MaxTemp = 14, MinY = 0.8, MaxY = 1.0 };
            eco.Seed(Water(eco, 0, 0, null, 6, 1.1), 0);
            Assert.Empty(eco.Herds);
            var lake = Water(eco, 1, 0, "fresh", 6);
            eco.Seed(lake, 0);
            Assert.All(eco.Herds.Values, h => Assert.Equal("fish-freshwater-perch", h.Sp));
            Assert.All(eco.Herds.Values, h => Assert.Contains(lake.Spots, s => s.X == h.X && s.Z == h.Z));
            Run(eco, 0, eco.S.DaysPerYear);
            foreach (var h in eco.Herds.Values)
                Assert.Contains(lake.Spots, s => Math.Abs(s.X - h.X) < 8 && Math.Abs(s.Z - h.Z) < 8);
        }

        [Fact]
        public void Bears_fish_the_salmon_run_but_not_the_open_sea()
        {
            var eco = Eco(15);
            var log = new Log(); eco.Events = log;
            eco.Habitats["fish-saltwater-salmon/pink"] = new Habitat { Water = "salt", MinTemp = -11, MaxTemp = 5, MinY = 0.8, MaxY = 1.0 };
            eco.Seed(Water(eco, 0, 0, "salt", 0), 0);
            Water(eco, 1, 0, "fresh", 0, 1.03, 6, 2);
            Run(eco, 0, eco.S.DaysPerYear * 0.4); // spring and early summer: salmon at sea
            for (int i = 0; i < 4; i++) eco.AddHerd("bear", "brown", 300 + i * 30, 128, eco.S.DaysPerYear * 0.4).Add(true, -900, 0.4);
            eco.Habitats["bear/brown"] = new Habitat { MinTemp = -15, MaxTemp = 10 };
            Run(eco, eco.S.DaysPerYear * 0.4, eco.S.DaysPerYear * 0.1);
            int before = log.Deaths.GetValueOrDefault("fish-saltwater-salmon killed by bear");
            Run(eco, eco.S.DaysPerYear * 0.5, eco.S.DaysPerYear * 0.35);
            Assert.Equal(0, before);
            Assert.True(log.Deaths.GetValueOrDefault("fish-saltwater-salmon killed by bear") > 0, "bears never caught a salmon on the run");
        }
    }
}
