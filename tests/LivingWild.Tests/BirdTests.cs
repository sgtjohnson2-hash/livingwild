using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LivingWild.Core;
using Newtonsoft.Json.Linq;
using Xunit;

namespace LivingWild.Tests
{
    public class BirdTests
    {
        class Log : ISimEvents
        {
            public Dictionary<string, int> Deaths = new();
            public void Died(Herd h, Member m, string cause, Herd killer) { string k = h.Sp + "-" + h.Type + " " + (killer != null ? "killed by " + killer.Sp : cause); Deaths[k] = (Deaths.TryGetValue(k, out var v) ? v : 0) + 1; }
        }

        static Ecosystem World(int seed, int size, params string[] kinds)
        {
            var eco = new Ecosystem { Rng = new Random(seed) };
            foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
            foreach (var k in kinds)
            {
                int i = k.IndexOf('-');
                var p = eco.Profiles[k.Substring(0, i)].For(k.Substring(i + 1));
                eco.Habitats[k.Substring(0, i) + "/" + k.Substring(i + 1)] = new Habitat { MinTemp = -6, MaxTemp = 22, NearWater = p.NearWater };
            }
            for (int x = 0; x < size; x++)
                for (int z = 0; z < size; z++)
                {
                    var r = eco.GetOrAddRegion(x, z);
                    for (int s = 0; s < 10; s++)
                    {
                        r.AddSample(8, 0.5, 0.5, 0.4, 1.1, false);
                        bool wet = s < 3;
                        r.AddWater(wet ? "fresh" : null, x * 256 + s * 20 + 5, z * 256 + s * 20 + 5, 110, wet ? 104 : 110, 1.0, 0.95);
                    }
                }
            foreach (var r in eco.Regions.Values) eco.Seed(r, 0);
            return eco;
        }

        static void Run(Ecosystem eco, double from, double days)
        {
            for (double d = from + 1; d <= from + days; d++)
                foreach (var h in eco.Herds.Values.ToList()) eco.Advance(h, d);
        }

        static int Count(Ecosystem eco, string sp, string type) => eco.Herds.Values.Where(h => h.Sp == sp && h.Type == type).Sum(h => h.M.Count);

        static string Assets()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "src", "LivingWild.Mod"))) d = d.Parent;
            return Path.Combine(d!.FullName, "src", "LivingWild.Mod", "assets", "livingwild");
        }

                static void Names(JToken els, HashSet<string> into)
        {
            if (els == null) return;
            foreach (var e in els) { into.Add((string)e["name"]); Names(e["children"], into); }
        }

        [Fact]
        public void Every_animation_keyframe_names_an_element_of_its_shape()
        {
            // VS 1.22.7 throws in Shape.FreeRAMServer when a keyframe names a missing element, and the server dies at load.
            int files = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Assets(), "shapes"), "*.json", SearchOption.AllDirectories))
            {
                var j = JObject.Parse(File.ReadAllText(f));
                var names = new HashSet<string>();
                Names(j["elements"], names);
                foreach (var a in j["animations"] ?? new JArray())
                    foreach (var kf in a["keyframes"] ?? new JArray())
                        foreach (var p in ((JObject)kf["elements"] ?? new JObject()).Properties())
                            Assert.True(names.Contains(p.Name), $"{Path.GetFileName(f)} {(string)a["code"]} frame {(int)kf["frame"]}: {p.Name}");
                files++;
            }
            Assert.True(files >= 11);
        }

        [Fact]
        public void Bird_ByType_keys_use_the_entity_age_states()
        {
            foreach (var f in Directory.GetFiles(Path.Combine(Assets(), "entities", "bird"), "*.json"))
            {
                var j = JObject.Parse(File.ReadAllText(f));
                var ages = j["variantgroups"][1]["states"].Select(t => (string)t).ToHashSet();
                foreach (var key in j.DescendantsAndSelf().OfType<JProperty>().Where(p => p.Name.EndsWith("ByType")).SelectMany(p => ((JObject)p.Value).Properties()).Select(p => p.Name))
                {
                    var parts = key.Split('-');
                    if (parts.Length >= 4 && parts[0] == "*" && parts[parts.Length - 1] == "*")
                        Assert.True(ages.Contains(parts[2]), Path.GetFileName(f) + " " + key);
                }
            }
        }

        [Fact]
        public void Every_bird_entity_kind_has_a_profile_and_every_profile_kind_an_entity()
        {
            var profiles = Birds.Defaults().ToDictionary(p => p.Key);
            int kinds = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(Assets(), "entities", "bird"), "*.json"))
            {
                var j = JObject.Parse(File.ReadAllText(f));
                string plan = (string)j["code"];
                Assert.True(profiles.ContainsKey(plan), plan);
                var types = j["variantgroups"][0]["states"].Select(t => (string)t).ToList();
                Assert.Equal(profiles[plan].Types.OrderBy(x => x), types.OrderBy(x => x));
                kinds += types.Count;
                Assert.True(File.Exists(Path.Combine(Assets(), "shapes", "entity", "bird", plan + ".json")));
                foreach (var t in types) Assert.True(File.Exists(Path.Combine(Assets(), "textures", "entity", "bird", plan, t + ".png")), plan + " " + t);
            }
            Assert.Equal(profiles.Values.Sum(p => p.Types.Count), kinds);
            Assert.True(kinds >= 60);
        }

        [Fact]
        public void Resident_birds_raptors_and_bats_persist_for_ten_years()
        {
            var kinds = new[] { "songbird-sparrow", "songbird-robin", "corvid-magpie", "raptor-goshawk", "owl-tawny", "duck-mallard", "bat-pipistrelle", "gamebird-pheasant" };
            var eco = World(3, 5, kinds);
            var start = kinds.ToDictionary(k => k, k => Count(eco, k.Split('-')[0], k.Split('-')[1]));
            Run(eco, 0, 10 * eco.S.DaysPerYear);
            foreach (var k in kinds)
            {
                int n = Count(eco, k.Split('-')[0], k.Split('-')[1]);
                Assert.True(n > 0, $"{k} died out (started {start[k]})");
                Assert.True(n < start[k] * 6 + 20, $"{k} ran away: {n} from {start[k]}");
            }
        }

        [Fact]
        public void Swallows_leave_in_autumn_and_come_back_in_spring()
        {
            var eco = World(5, 3, "songbird-swallow");
            double y = eco.S.DaysPerYear;
            Run(eco, 0, y * 0.6); // into July: here, breeding
            var swallows = eco.Herds.Values.Where(h => h.Sp == "songbird").ToList();
            Assert.All(swallows, h => Assert.NotEqual("away", h.Mode));
            Run(eco, y * 0.6, y * 0.35); // into December
            Assert.All(eco.Herds.Values.Where(h => h.Sp == "songbird"), h => Assert.Equal("away", h.Mode));
            Run(eco, y * 0.95, y * 0.45); // the next May
            var back = eco.Herds.Values.Where(h => h.Sp == "songbird").ToList();
            Assert.NotEmpty(back);
            Assert.All(back, h => Assert.NotEqual("away", h.Mode));
        }

        [Fact]
        public void Bats_hibernate_through_the_cold()
        {
            var eco = World(6, 3, "bat-noctule");
            double y = eco.S.DaysPerYear;
            Run(eco, 0, y * 0.05); // mid January
            Assert.Contains(eco.Herds.Values, h => h.Sp == "bat" && h.Mode == "hibernate");
            Run(eco, y * 0.05, y * 0.5); // July
            Assert.DoesNotContain(eco.Herds.Values, h => h.Sp == "bat" && h.Mode == "hibernate");
        }

        [Fact]
        public void Birds_lay_eggs_in_spring_and_chicks_hatch()
        {
            var eco = World(7, 3, "duck-mallard");
            double y = eco.S.DaysPerYear;
            Run(eco, 0, y * 0.3);
            Assert.Contains(eco.Herds.Values.SelectMany(h => h.M), m => !m.Male && m.DueDay > 0 && m.LitterDue >= 5);
            Assert.Contains(eco.Herds.Values, h => h.Mode == "den" && h.HasDen);
            Run(eco, y * 0.3, y * 0.2);
            Assert.True(eco.Herds.Values.Sum(h => h.Born) > 0);
        }

        [Fact]
        public void The_blight_takes_animals_in_its_reach_and_risen_ones_leave_their_group()
        {
            var eco = World(9, 6, "songbird-sparrow", "raptor-goshawk");
            var log = new Log(); eco.Events = log;
            eco.BlightAt = (x, z) => x < 768 ? 1 : 0;
            Run(eco, 0, eco.S.DaysPerYear * 0.5);
            var all = eco.Herds.Values.SelectMany(h => h.M).ToList();
            var far = eco.Herds.Values.Where(h => h.HomeX > 1100 && h.X > 1100).SelectMany(h => h.M).ToList();
            Assert.Contains(all, m => m.Taken);
            Assert.DoesNotContain(far, m => m.Taken);
            // Taken animals don't breed or die on paper: they wait to rise.
            var h0 = eco.Herds.Values.First(h => h.M.Any(m => m.Taken));
            var t = h0.M.First(m => m.Taken);
            eco.TakeByBlight(h0, t, eco.S.DaysPerYear * 0.5);
            Assert.DoesNotContain(t, h0.M);
            Assert.Equal(1, h0.TakenByBlight);
        }
    }
}
