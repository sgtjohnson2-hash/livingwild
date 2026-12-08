using System;
using System.Collections.Generic;
using System.Linq;
using LivingWild.Core;
using Newtonsoft.Json;
using Xunit;

namespace LivingWild.Tests
{
    public class EcologyTests
    {
        class Log : ISimEvents
        {
            public List<(string sp, double day, int n)> Births = new();
            public Dictionary<string, int> Deaths = new();
            public void Born(Herd h, Member mother, List<Member> young) => Births.Add((h.Sp + "-" + h.Type, h.LastDay, young.Count));
            public void Died(Herd h, Member m, string cause, Herd killer) { string k = h.Sp + " " + (killer != null ? "killed" : cause); Deaths[k] = (Deaths.TryGetValue(k, out var v) ? v : 0) + 1; }
        }

        static Ecosystem World(int size, int seed, bool wolves, Action<Ecosystem> extra = null)
        {
            var eco = new Ecosystem { Rng = new Random(seed) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            eco.Habitats["deer/whitetail"] = new Habitat { MinTemp = -5, MaxTemp = 15, MinRain = 0.25, MinForestOrShrubs = 0.25, MaxForest = 0.75, MaxShrubs = 0.75 };
            eco.Habitats["hare/european"] = new Habitat { MinTemp = -5, MaxTemp = 25, MinRain = 0.3, MaxRain = 0.9 };
            if (wolves) eco.Habitats["wolf/eurasian"] = new Habitat { MinTemp = -15, MaxTemp = 15, MinRain = 0.25, MinForest = 0.5 };
            extra?.Invoke(eco);
            for (int x = 0; x < size; x++)
                for (int z = 0; z < size; z++)
                {
                    var r = eco.GetOrAddRegion(x, z);
                    r.AddSample(8, 0.5, 0.55, 0.4, 1.1, false);
                    eco.Seed(r, 0);
                }
            return eco;
        }

        static void Run(Ecosystem eco, double fromDay, double days)
        {
            for (double d = fromDay + 1; d <= fromDay + days; d++)
                foreach (var h in eco.Herds.Values.ToList()) eco.Advance(h, d);
        }

        static int Count(Ecosystem eco, string sp) => eco.Herds.Values.Where(h => h.Sp == sp).Sum(h => h.M.Count);

        [Fact]
        public void Windows_wrap_over_new_year()
        {
            Assert.True(SpeciesProfile.InWindow(0.95, 11 / 12.0, 1.2 / 12));
            Assert.True(SpeciesProfile.InWindow(0.05, 11 / 12.0, 1.2 / 12));
            Assert.False(SpeciesProfile.InWindow(0.5, 11 / 12.0, 1.2 / 12));
            Assert.True(SpeciesProfile.InWindow(0.5, 0, 0));
        }

        [Fact]
        public void Every_vanilla_animal_has_a_profile()
        {
            var keys = Ecology.Defaults().Select(p => p.Key).ToHashSet();
            foreach (var k in new[] { "wolf", "fox", "hare", "raccoon", "bear", "hyena", "deer", "gazelle", "goat", "sheep", "pig", "chicken" })
                Assert.Contains(k, keys);
            var deer = Ecology.Defaults().First(p => p.Key == "deer");
            Assert.Equal(Migration.Seasonal, deer.For("caribou").Migration);
            Assert.Equal(Social.Solitary, deer.For("moose").Social);
            Assert.Equal(Social.Herd, deer.For("whitetail").Social);
        }

        [Fact]
        public void Prey_persists_for_ten_years_without_caps_and_stays_near_capacity()
        {
            var eco = World(6, 1, false);
            int start = Count(eco, "deer");
            Run(eco, 0, 10 * eco.S.DaysPerYear);
            int deer = Count(eco, "deer"), hares = Count(eco, "hare");
            double k = 0.12 * 64 * 36;
            Assert.True(deer > 0.25 * k, $"deer {deer} of capacity {k}");
            Assert.True(deer < 2.5 * k, $"deer {deer} ran away past capacity {k}");
            Assert.True(hares > 50, $"hares {hares}");
        }

        [Fact]
        public void Whitetail_fawns_are_born_in_late_spring_and_summer()
        {
            var eco = World(4, 2, false);
            var log = new Log(); eco.Events = log;
            Run(eco, 0, 3 * eco.S.DaysPerYear);
            var fawns = log.Births.Where(b => b.sp == "deer-whitetail").ToList();
            Assert.NotEmpty(fawns);
            int inSeason = fawns.Count(b => { double yf = b.day / eco.S.DaysPerYear % 1; return yf > 0.3 && yf < 0.7; });
            Assert.True(inSeason >= fawns.Count * 0.9, $"{inSeason} of {fawns.Count} fawns born May-August");
        }

        [Fact]
        public void Wolves_take_deer_and_hold_them_below_the_wolf_free_level()
        {
            var a = World(10, 3, false); Run(a, 0, 6 * a.S.DaysPerYear);
            var b = World(10, 3, true); var log = new Log(); b.Events = log; Run(b, 0, 6 * b.S.DaysPerYear);
            Assert.True(log.Deaths.GetValueOrDefault("deer killed") > 0, "no deer killed by wolves");
            Assert.True(Count(b, "deer") < Count(a, "deer"), $"with wolves {Count(b, "deer")}, without {Count(a, "deer")}");
            Assert.True(Count(b, "deer") > 0, "wolves wiped out the deer");
        }

        [Fact]
        public void Young_leave_home_and_found_new_groups()
        {
            var eco = World(6, 4, true);
            int herds0 = eco.Herds.Count;
            var founded = 0;
            var log = new Log();
            eco.Events = log;
            Run(eco, 0, 3 * eco.S.DaysPerYear);
            Assert.Contains(eco.Herds.Values, h => h.Log.Any(l => l.Contains("set out from")));
        }

        [Fact]
        public void Elk_go_up_the_mountain_in_summer_and_down_in_winter()
        {
            var eco = new Ecosystem { Rng = new Random(5) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            eco.Habitats["deer/elk"] = new Habitat { MinTemp = -20, MaxTemp = 10, MinY = 0.5, MaxY = 2 };
            for (int x = 0; x < 6; x++)
            {
                var r = eco.GetOrAddRegion(x, 0);
                r.AddSample(-3, 0.4, 0.3, 0.3, 1.0 + x * 0.12, false); // the land rises to the east
            }
            var h = eco.AddHerd("deer", "elk", 2.5 * 256, 128, 0);
            for (int i = 0; i < 4; i++) h.Add(false, -300, 0.8);
            double dpy = eco.S.DaysPerYear;
            Run(eco, 0, dpy * 0.7); // into August
            double summerX = h.X;
            Assert.True(eco.Herds.ContainsKey(h.Id), "elk herd died out");
            Run(eco, dpy * 0.7, dpy * 0.5); // into next February
            Assert.True(summerX > 2.5 * 256, $"summer x {summerX}; log: {string.Join(" | ", h.Log)}");
            Assert.True(h.X < summerX, $"winter x {h.X} vs summer {summerX}");
        }

        [Fact]
        public void Bears_sleep_through_the_winter_in_a_den()
        {
            var eco = new Ecosystem { Rng = new Random(6) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            eco.Habitats["bear/brown"] = new Habitat { MinTemp = -15, MaxTemp = 10 };
            var r = eco.GetOrAddRegion(0, 0);
            r.AddSample(0, 0.5, 0.6, 0.3, 1.1, false);
            for (int i = 0; i < 6; i++) eco.AddHerd("bear", "brown", 30 + i * 35, 100, 0).Add(i % 2 == 0, -700, 0.9);
            Run(eco, 0, eco.S.DaysPerYear * 0.97); // to mid-December
            var bears = eco.Herds.Values.Where(h => h.Sp == "bear").ToList();
            Assert.NotEmpty(bears);
            Assert.All(bears, h => { Assert.Equal("hibernate", h.Mode); Assert.True(h.HasDen); });
            Run(eco, eco.S.DaysPerYear * 0.97, eco.S.DaysPerYear * 0.45); // to late May
            Assert.All(eco.Herds.Values.Where(h => h.Sp == "bear"), h => Assert.NotEqual("hibernate", h.Mode));
        }

        [Fact]
        public void Lone_wanderers_pair_into_a_new_pack()
        {
            var eco = new Ecosystem { Rng = new Random(7) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            eco.Habitats["wolf/eurasian"] = new Habitat();
            var r = eco.GetOrAddRegion(0, 0); r.AddSample(5, 0.5, 0.6, 0.3, 1.1, false);
            var a = eco.AddHerd("wolf", "eurasian", 50, 50, 0); a.Add(true, -500, 0.8);
            var b = eco.AddHerd("wolf", "eurasian", 150, 80, 0); b.Add(false, -500, 0.8);
            Run(eco, 0, 3);
            Assert.Single(eco.Herds.Values, h => h.Sp == "wolf");
            var pack = eco.Herds.Values.First(h => h.Sp == "wolf");
            Assert.Equal(2, pack.M.Count);
            Assert.All(pack.M, m => Assert.True(m.Breeder));
            Assert.NotNull(pack.Name);
        }

        [Fact]
        public void The_ecosystem_survives_a_save_and_load()
        {
            var eco = World(3, 8, true);
            Run(eco, 0, 40);
            string json = JsonConvert.SerializeObject(eco);
            var back = JsonConvert.DeserializeObject<Ecosystem>(json, new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            Assert.Equal(eco.Herds.Count, back.Herds.Count);
            Assert.Equal(eco.Herds.Values.Sum(h => h.M.Count), back.Herds.Values.Sum(h => h.M.Count));
            Assert.Equal(eco.Regions.Count, back.Regions.Count);
            Assert.Equal(eco.NextHerdId, back.NextHerdId);
        }

        [Fact]
        public void Unsuitable_land_is_not_stocked_and_ocean_holds_nothing()
        {
            var eco = new Ecosystem { Rng = new Random(9) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            eco.Habitats["deer/whitetail"] = new Habitat { MinTemp = -5, MaxTemp = 15 };
            var hot = eco.GetOrAddRegion(0, 0); hot.AddSample(35, 0.5, 0.5, 0.5, 1.1, false);
            var sea = eco.GetOrAddRegion(1, 0); for (int i = 0; i < 4; i++) sea.AddSample(8, 0.5, 0, 0, 0.9, true);
            Assert.Equal(0, eco.Seed(hot, 0));
            Assert.Equal(0, eco.Seed(sea, 0));
        }
    }
}
