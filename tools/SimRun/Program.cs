using System;
using System.Linq;
using LivingWild.Core;

// Usage: SimRun [years] [predators 0/1] [seed]
int years = args.Length > 0 ? int.Parse(args[0]) : 10;
bool predators = args.Length <= 1 || args[1] != "0";
int seed = args.Length > 2 ? int.Parse(args[2]) : 1;
int size = args.Length > 3 ? int.Parse(args[3]) : 8;
var eco = World.Temperate(size, predators, seed);
var ev = new Tally(); eco.Events = ev;
double day = 0;
for (int y = 0; y <= years; y++)
{
    var c = eco.Census(day);
    Console.WriteLine($"year {y,2} herds {eco.Herds.Count,4}: " + string.Join("  ", c.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value.animals}({k.Value.young})")));
    Console.WriteLine("   " + string.Join(", ", ev.Causes.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value))); ev.Causes.Clear();
    for (int d = 0; d < eco.S.DaysPerYear; d++) { day++; foreach (var h in eco.Herds.Values.ToList()) eco.Advance(h, day); }
}

public static class World
{
    public static Ecosystem Temperate(int size, bool predators, int seed)
    {
        var eco = new Ecosystem { Rng = new Random(seed) };
        foreach (var p in Ecology.Defaults()) eco.Profiles[p.Key] = p;
        var temperate = new Habitat { MinTemp = -5, MaxTemp = 15, MinRain = 0.25, MinForestOrShrubs = 0.25, MaxForest = 0.75, MaxShrubs = 0.75 };
        eco.Habitats["deer/whitetail"] = temperate;
        eco.Habitats["hare/european"] = new Habitat { MinTemp = -5, MaxTemp = 25, MinRain = 0.3, MaxRain = 0.9 };
        eco.Habitats["pig/eurasian"] = new Habitat { MinTemp = 0, MaxTemp = 20, MinRain = 0.4, MinForestOrShrubs = 0.4 };
        if (predators)
        {
            eco.Habitats["wolf/eurasian"] = new Habitat { MinTemp = -15, MaxTemp = 15, MinRain = 0.25, MinForest = 0.5 };
            eco.Habitats["fox/red"] = new Habitat { MinTemp = -15, MaxTemp = 15, MinRain = 0.25, MinForestOrShrubs = 0.25, MaxForest = 0.75, MaxShrubs = 0.75 };
        }
        for (int x = 0; x < size; x++)
            for (int z = 0; z < size; z++)
            {
                var r = eco.GetOrAddRegion(x, z);
                r.AddSample(8, 0.5, 0.55, 0.4, 1.1, false);
                eco.Seed(r, 0);
            }
        return eco;
    }
}

public class Tally : ISimEvents
{
    public System.Collections.Generic.Dictionary<string, int> Causes = new();
    public void Born(Herd h, Member mother, System.Collections.Generic.List<Member> young) { Add(h.Sp + " born", young.Count); }
    public void Died(Herd h, Member m, string cause, Herd killer) { Add(h.Sp + " " + cause, 1); }
    void Add(string k, int n) => Causes[k] = (Causes.TryGetValue(k, out var v) ? v : 0) + n;
}
