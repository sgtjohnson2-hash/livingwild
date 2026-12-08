using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LivingWild.Core;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace LivingWild.Mod.Systems
{
    /// <summary>What a game entity code means to us: which species and type, which sex, and whether it is a young body.</summary>
    public class CodeInfo
    {
        public string Sp, Type;
        /// <summary>null = the code has no sex (chicken-baby, foals).</summary>
        public bool? Male;
        public bool Young;
    }

    /// <summary>
    /// Ties the ecology to the game's real entity types: which types exist (so modded species only count when installed),
    /// the climate each spawns in (read from the type's own spawn conditions), the vanilla grow time of babies, and the code
    /// a member's body should have at its age.
    /// </summary>
    public class Catalog
    {
        readonly ICoreServerAPI sapi;
        public readonly Dictionary<string, CodeInfo> ByCode = new();
        /// <summary>"sp/type" -> days a baby body takes to grow (vanilla grow behaviour).</summary>
        readonly Dictionary<string, double> babyDays = new();
        readonly HashSet<string> known = new();
        public readonly List<string> Report = new();

        public Catalog(ICoreServerAPI api) { sapi = api; }

        static string Domain(string code) => code.Contains(':') ? code : "game:" + code;

        static Regex Pattern(string template, SpeciesProfile p)
        {
            string t = Regex.Escape(Domain(template)).Replace("\\{type}", "(?<type>[a-z0-9]+)").Replace("\\{sex}", $"(?<sex>{Regex.Escape(p.FemaleWord)}|{Regex.Escape(p.MaleWord)})");
            return new Regex("^" + t + "$");
        }

        public void Build(Ecosystem eco)
        {
            ByCode.Clear(); babyDays.Clear(); known.Clear(); Report.Clear();
            var all = sapi.World.EntityTypes.Where(t => t?.Code != null).ToDictionary(t => t.Code.ToString(), t => t);
            foreach (var p in eco.Profiles.Values)
            {
                var adult = Pattern(p.AdultCode, p);
                var types = new HashSet<string>();
                foreach (var (code, et) in all)
                {
                    var m = adult.Match(code);
                    if (!m.Success) continue;
                    string type = m.Groups["type"].Success ? m.Groups["type"].Value : "";
                    if (p.Types.Count > 0 && !p.Types.Contains(type)) continue;
                    types.Add(type);
                    ByCode[code] = new CodeInfo { Sp = p.Key, Type = type, Male = m.Groups["sex"].Success ? m.Groups["sex"].Value == p.MaleWord : null };
                }
                foreach (var type in types)
                {
                    var tp = p.For(type);
                    void Young(string template, bool hasSex)
                    {
                        if (template == null) return;
                        foreach (var sex in hasSex ? new[] { true, false } : new[] { false })
                        {
                            string c = Fill(template, type, hasSex ? sex : null, tp);
                            if (all.ContainsKey(c)) ByCode[c] = new CodeInfo { Sp = p.Key, Type = type, Male = hasSex ? sex : null, Young = true };
                        }
                    }
                    Young(p.BabyCode, p.BabyHasSex);
                    Young(p.JuvenileCode, true);
                    if (p.ElderCode != null)
                        foreach (var sex in new[] { true, false })
                        {
                            string c = Fill(p.ElderCode, type, sex, tp);
                            if (all.ContainsKey(c)) ByCode[c] = new CodeInfo { Sp = p.Key, Type = type, Male = sex };
                        }

                    // Habitat from the game's own spawn conditions (adult male first, then any adult of the type).
                    var hab = new Habitat { Water = p.Water, NearWater = tp.NearWater };
                    var et = new[] { Fill(p.AdultCode, type, true, tp), Fill(p.AdultCode, type, false, tp) }.Select(c => all.TryGetValue(c, out var e) ? e : null).FirstOrDefault(e => e?.Server?.SpawnConditions != null);
                    var sc = et?.Server?.SpawnConditions;
                    ClimateSpawnCondition cc = (ClimateSpawnCondition)sc?.Runtime ?? (ClimateSpawnCondition)sc?.Worldgen ?? sc?.Climate;
                    if (cc != null)
                    {
                        hab.MinTemp = cc.MinTemp; hab.MaxTemp = cc.MaxTemp; hab.MinRain = cc.MinRain; hab.MaxRain = cc.MaxRain;
                        hab.MinForest = cc.MinForest; hab.MaxForest = cc.MaxForest; hab.MinShrubs = cc.MinShrubs; hab.MaxShrubs = cc.MaxShrubs;
                        hab.MinForestOrShrubs = cc.MinForestOrShrubs; hab.MinY = cc.MinY; hab.MaxY = cc.MaxY;
                        // The game spreads fish types in patches (randomMapCodePool); a stable seed per type gives the same.
                        if (cc.RandomMapCodePool != null && cc.RandomMapCodePool.Length > 0) hab.PatchSeed = StableHash(p.Key + "-" + type) | 1;
                    }
                    // A type the game never spawns in the wild (no spawn conditions) isn't stocked anywhere; its animals are
                    // still adopted if something else puts them in the world.
                    if (cc == null) hab.MinTemp = hab.MaxTemp = 999;
                    var wg = sc?.Worldgen;
                    if (wg?.TriesPerChunk != null) hab.WorldgenPerChunk = wg.TriesPerChunk.avg * Math.Max(1, wg.GroupSize?.avg ?? 1);
                    eco.Habitats[p.Key + "/" + type] = hab;
                    known.Add(p.Key + "/" + type);

                    // Vanilla grow time of the baby body.
                    double days = 14;
                    string baby = p.BabyCode == null ? null : Fill(p.BabyCode, type, p.BabyHasSex ? false : null, tp);
                    if (baby != null && all.TryGetValue(baby, out var bt))
                    {
                        var grow = bt.Server?.BehaviorsAsJsonObj?.FirstOrDefault(j => j["code"].AsString() == "grow");
                        if (grow != null) days = grow["hoursToGrow"].AsFloat(336) / Math.Max(1, sapi.World.Calendar.HoursPerDay);
                    }
                    babyDays[p.Key + "/" + type] = days;
                    Report.Add($"{p.Key}-{type} ({(cc == null ? "no wild spawn: not stocked, only adopted" : $"{cc.MinTemp:0}..{cc.MaxTemp:0}C")}, baby body {days:0.#} d)");
                }
            }
            // Habitats of species no longer installed are dropped so nothing seeds them.
            foreach (var k in eco.Habitats.Keys.ToList()) if (!known.Contains(k)) eco.Habitats.Remove(k);
        }

        static int StableHash(string s) { unchecked { int h = 23; foreach (char c in s) h = h * 31 + c; return h; } }

        public bool Has(string sp, string type) => known.Contains(sp + "/" + type);

        static string Fill(string template, string type, bool? male, SpeciesProfile p) =>
            Domain(template.Replace("{type}", type ?? "").Replace("{sex}", male == null ? "" : male.Value ? p.MaleWord : p.FemaleWord));

        /// <summary>The body a member should have at its age, or null when there is none (bear cubs: the game has no cub).</summary>
        public string CodeFor(Ecosystem eco, Herd h, Member m, double today)
        {
            if (!eco.Profiles.TryGetValue(h.Sp, out var bp)) return null;
            var p = bp.For(h.Type);
            double age = m.AgeDays(today);
            double baby = babyDays.TryGetValue(h.Sp + "/" + h.Type, out var bd) ? bd : 14;
            string code;
            if (age < baby)
            {
                if (p.BabyCode == null) return null;
                code = Fill(p.BabyCode, h.Type, p.BabyHasSex ? m.Male : null, p);
            }
            else if (p.JuvenileCode != null && age < baby + p.JuvenileBodyDays) code = Fill(p.JuvenileCode, h.Type, m.Male, p);
            else if (p.BabyCode == null && age < eco.Days(p.MaturityDays) * 0.4) return null;
            else if (p.ElderCode != null && age > p.ElderYears * eco.S.DaysPerYear && ByCode.ContainsKey(Fill(p.ElderCode, h.Type, m.Male, p))) code = Fill(p.ElderCode, h.Type, m.Male, p);
            else code = Fill(p.AdultCode, h.Type, m.Male, p);
            return ByCode.ContainsKey(code) ? code : null;
        }

        public double BabyDays(string sp, string type) => babyDays.TryGetValue(sp + "/" + type, out var d) ? d : 14;
    }
}
