using System;
using System.Collections.Generic;

namespace LivingWild.Core
{
    /// <summary>
    /// Every fish in vanilla Vintage Story 1.22.7 (entities/animal/fish: freshwater, saltwater, reef). The game has one adult
    /// body per fish and no fry, no breeding and no movement beyond wandering; here each genus gets its real life history:
    /// spawning season, egg-to-fry time, how many fry survive their first weeks, age at first spawning, lifespan, shoaling,
    /// who eats whom, and spawning runs (salmon, sturgeon, walleye, grass carp) or seasonal sea migrations (herring, mackerel,
    /// tuna, mahi-mahi). Species key = "fish-{water}-{genus}", type = the game's species word (pike "northern").
    ///
    /// Fecundity: real fish lay thousands of eggs and nearly all die as eggs or larvae. LitterMin/Max here are fry that
    /// survive to a few weeks old (when the record starts tracking them), and JuvenileSurvival covers the rest of the first
    /// year. Densities are adults per chunk of the right water at Abundance 1.
    /// </summary>
    public static class Fish
    {
        static double M(double month) => (month - 1) / 12.0;

        static SpeciesProfile F(string water, string genus, string name, Action<SpeciesProfile> set)
        {
            var p = new SpeciesProfile
            {
                Key = $"fish-{water}-{genus}", Name = name, AdultCode = $"fish-{water}-{genus}-{{type}}-adult", BabyCode = null,
                Water = water == "freshwater" ? "fresh" : water == "saltwater" ? "salt" : "reef",
                Social = Social.Shoal, GroupMin = 3, GroupMax = 10, Diet = "aquatic", BodyKg = 1, DensityPerChunk = 0.2, HomeRange = 120,
                GestationDays = 14, LitterMin = 6, LitterMax = 16, WeaningDays = 0, MaturityDays = 730, LifespanYears = 10,
                AdultSurvival = 0.7, JuvenileSurvival = 0.2, Den = DenKind.None, Activity = Activity.Cathemeral, Disperses = "none",
            };
            set(p);
            // Game waters hold far fewer fish than real ones, so the fish-eaters' take from them is scaled down like the
            // wolves' (they make up the rest on insects, crayfish and frogs the game doesn't have).
            p.DailyMeatKg *= 0.3;
            return p;
        }

        static readonly List<PreyPref> SmallFresh = new()
        {
            new("fish-freshwater-alewife", 2), new("fish-freshwater-chub", 1.5), new("fish-freshwater-perch", 2), new("fish-freshwater-crappie", 1.2),
            new("fish-freshwater-tilapia", 1.2), new("fish-freshwater-trout", 0.8, true), new("fish-freshwater-carp", 0.6, true), new("fish-freshwater-bass", 0.5, true),
            new("fish-freshwater-walleye", 0.5, true), new("fish-freshwater-salmon", 0.8, true),
        };
        static readonly List<PreyPref> SmallSalt = new()
        {
            new("fish-saltwater-herring", 2), new("fish-saltwater-mackerel", 1.5), new("fish-saltwater-bream", 1), new("fish-saltwater-gurnard", 0.8),
            new("fish-saltwater-hake", 0.8), new("fish-saltwater-pollock", 1), new("fish-saltwater-haddock", 0.6), new("fish-saltwater-perch", 0.6),
            new("fish-saltwater-salmon", 0.6), new("fish-saltwater-tuna", 0.4, true),
        };

        public static List<SpeciesProfile> Defaults()
        {
            var l = new List<SpeciesProfile>();

            // ================= fresh water =================
            // Alewife (river herring): big schools; run upstream from April to June to spawn over gravel and sand; eggs hatch in
            // 3-6 days; mature at 3-4; live ~8. Food for every predator in the river.
            l.Add(F("freshwater", "alewife", "Alewife", p => { p.BodyKg = 0.2; p.GroupMin = 8; p.GroupMax = 24; p.DensityPerChunk = 0.35; p.HomeRange = 160; p.BreedFrom = M(4); p.BreedTo = M(6.5); p.GestationDays = 5; p.LitterMin = 8; p.LitterMax = 20; p.MaturityDays = 1100; p.LifespanYears = 8; p.AdultSurvival = 0.6; p.JuvenileSurvival = 0.15; p.Migration = Migration.Spawning; p.MigrationRange = 600; }));
            // Chub: river shoals; spawn May-July on gravel, eggs hatch in ~8 days; mature at 3-4; live 10+. Omnivores.
            l.Add(F("freshwater", "chub", "Chub", p => { p.BodyKg = 0.6; p.GroupMin = 4; p.GroupMax = 14; p.DensityPerChunk = 0.25; p.BreedFrom = M(5); p.BreedTo = M(7.5); p.GestationDays = 8; p.MaturityDays = 1100; p.LifespanYears = 12; p.AdultSurvival = 0.72; }));
            // Crappie: loose schools around cover; males guard nests April-June; hatch in 2-4 days; mature at 2-3; live ~8.
            l.Add(F("freshwater", "crappie", "Crappie", p => { p.BodyKg = 0.5; p.GroupMin = 4; p.GroupMax = 14; p.DensityPerChunk = 0.25; p.BreedFrom = M(4); p.BreedTo = M(6.5); p.GestationDays = 4; p.MaturityDays = 800; p.LifespanYears = 8; p.AdultSurvival = 0.6; p.JuvenileSurvival = 0.25; }));
            // Perch: schools; spawn March-May, ribbons of eggs on weed, hatch in 2-3 weeks; mature at 2-3; live ~10. Pike's staple.
            l.Add(F("freshwater", "perch", "Perch", p => { p.BodyKg = 0.3; p.GroupMin = 5; p.GroupMax = 18; p.DensityPerChunk = 0.3; p.BreedFrom = M(3); p.BreedTo = M(5.5); p.GestationDays = 14; p.LitterMin = 8; p.LitterMax = 18; p.MaturityDays = 800; p.LifespanYears = 10; p.AdultSurvival = 0.65; p.JuvenileSurvival = 0.2; }));
            // Piranha: shoals in warm rivers; spawn in the rainy season, both parents guard; hatch in 2-3 days; mature at ~1.5; live ~10.
            // Mostly scavengers and fin-nippers rather than the film monsters.
            l.Add(F("freshwater", "piranha", "Piranha", p => { p.BodyKg = 1; p.GroupMin = 6; p.GroupMax = 20; p.DensityPerChunk = 0.3; p.BreedFrom = M(12); p.BreedTo = M(4.5); p.GestationDays = 3; p.MaturityDays = 550; p.LifespanYears = 10; p.AdultSurvival = 0.72; p.JuvenileSurvival = 0.25; }));
            // Trout: territorial, alone or few; brown trout dig redds in cold gravel Oct-Dec and eggs incubate all winter (~100 days);
            // rainbows spawn Feb-May. Run upstream to spawn. Mature at 3; live ~10. Eat insects and small fish.
            l.Add(F("freshwater", "trout", "Trout", p =>
            {
                p.BodyKg = 2; p.GroupMin = 1; p.GroupMax = 4; p.DensityPerChunk = 0.12; p.HomeRange = 100; p.BreedFrom = M(10); p.BreedTo = M(12.5); p.GestationDays = 100; p.LitterMin = 6; p.LitterMax = 14;
                p.MaturityDays = 1100; p.LifespanYears = 10; p.AdultSurvival = 0.7; p.JuvenileSurvival = 0.25; p.Migration = Migration.Spawning; p.MigrationRange = 500;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.02; p.MaxKillsPerDay = 0.1; p.Prey = new() { new("fish-freshwater-alewife", 1, true), new("fish-freshwater-chub", 1, true), new("fish-freshwater-perch", 1, true) };
                p.ByType = new() { ["rainbow"] = new TypeOverride { BreedFrom = M(2), BreedTo = M(5.5), GestationDays = 30 } };
            }));
            // Bass: largemouth/smallmouth; males fan nests and guard fry April-June; hatch in 2-5 days; mature at 3-4; live ~12-15.
            // Ambush predators of small fish.
            l.Add(F("freshwater", "bass", "Bass", p =>
            {
                p.BodyKg = 2; p.GroupMin = 1; p.GroupMax = 5; p.DensityPerChunk = 0.1; p.HomeRange = 110; p.BreedFrom = M(4); p.BreedTo = M(6.5); p.GestationDays = 4; p.LitterMin = 6; p.LitterMax = 14;
                p.MaturityDays = 1200; p.LifespanYears = 13; p.AdultSurvival = 0.72; p.JuvenileSurvival = 0.25;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.04; p.MaxKillsPerDay = 0.12; p.Prey = SmallFresh;
            }));
            // Carp: common carp in warm, weedy water, spawning May-July in flooded shallows (hatch 3-6 days), mature at 3-4, live 20+.
            // Grass carp need long flowing rivers to spawn (April-June) and make a run for it.
            l.Add(F("freshwater", "carp", "Carp", p =>
            {
                p.BodyKg = 5; p.GroupMin = 3; p.GroupMax = 12; p.DensityPerChunk = 0.15; p.HomeRange = 150; p.BreedFrom = M(5); p.BreedTo = M(7.5); p.GestationDays = 5; p.LitterMin = 8; p.LitterMax = 20;
                p.MaturityDays = 1200; p.LifespanYears = 20; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.15; p.WinterAggregates = true;
                p.ByType = new() { ["grass"] = new TypeOverride { BreedFrom = M(4), BreedTo = M(6.5), Migration = Migration.Spawning, MigrationRange = 900 } };
            }));
            // Catfish: channel (4 kg) and blue (20+ kg); bottom-dwellers of deep pools; males guard cavity nests May-July (hatch ~7
            // days); mature at 4-6; live 20+. Scavenge and take fish.
            l.Add(F("freshwater", "catfish", "Catfish", p =>
            {
                p.BodyKg = 4; p.GroupMin = 1; p.GroupMax = 6; p.DensityPerChunk = 0.1; p.HomeRange = 160; p.BreedFrom = M(5); p.BreedTo = M(7.5); p.GestationDays = 7; p.LitterMin = 6; p.LitterMax = 14;
                p.MaturityDays = 1500; p.LifespanYears = 20; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.25; p.Activity = Activity.Nocturnal; p.WinterAggregates = true;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.03; p.MaxKillsPerDay = 0.1; p.Prey = SmallFresh;
                p.ByType = new() { ["blue"] = new TypeOverride { BodyKg = 20, BreedFrom = M(4), BreedTo = M(6.5), DensityPerChunk = 0.04, DailyMeatKg = 0.12, LifespanYears = 25 } };
            }));
            // Chain pickerel: small pike; lone ambusher in weedy water; spawns March-April; hatch ~10 days; mature at 2; live ~8.
            l.Add(F("freshwater", "pickerel", "Pickerel", p =>
            {
                p.BodyKg = 1; p.GroupMin = 1; p.GroupMax = 2; p.Social = Social.Solitary; p.DensityPerChunk = 0.08; p.HomeRange = 90; p.BreedFrom = M(3); p.BreedTo = M(4.5); p.GestationDays = 10;
                p.MaturityDays = 730; p.LifespanYears = 8; p.AdultSurvival = 0.62;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.03; p.MaxKillsPerDay = 0.12; p.Prey = SmallFresh;
            }));
            // Coho salmon: grow in big cold lakes and lower rivers, run upstream Oct-Dec, spawn once and die. Mature at 3.
            l.Add(F("freshwater", "salmon", "Salmon", p =>
            {
                p.BodyKg = 4; p.GroupMin = 4; p.GroupMax = 16; p.DensityPerChunk = 0.15; p.HomeRange = 200; p.BreedFrom = M(10); p.BreedTo = M(12.5); p.GestationDays = 7; p.LitterMin = 10; p.LitterMax = 24;
                p.MaturityDays = 1100; p.LifespanYears = 3.5; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.12; p.Semelparous = true; p.Migration = Migration.Spawning; p.MigrationRange = 900;
            }));
            // Tilapia: warm water; mouthbrooders that spawn all year every few weeks; mature in ~6 months; live ~9. Grazers of algae.
            l.Add(F("freshwater", "tilapia", "Tilapia", p => { p.BodyKg = 2; p.GroupMin = 4; p.GroupMax = 16; p.DensityPerChunk = 0.3; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 12; p.LitterMin = 4; p.LitterMax = 10; p.LittersPerYear = 4; p.MaturityDays = 200; p.LifespanYears = 9; p.AdultSurvival = 0.62; p.JuvenileSurvival = 0.3; }));
            // Walleye: schools in deep, dim water; run up tributaries to spawn on rocky shoals March-May (hatch ~2 weeks);
            // mature at 3-4; live 15+. Night-feeding fish-eaters.
            l.Add(F("freshwater", "walleye", "Walleye", p =>
            {
                p.BodyKg = 3; p.GroupMin = 3; p.GroupMax = 10; p.DensityPerChunk = 0.1; p.HomeRange = 180; p.BreedFrom = M(3); p.BreedTo = M(5.5); p.GestationDays = 14; p.LitterMin = 8; p.LitterMax = 18;
                p.MaturityDays = 1200; p.LifespanYears = 15; p.AdultSurvival = 0.72; p.JuvenileSurvival = 0.15; p.Migration = Migration.Spawning; p.MigrationRange = 400; p.Activity = Activity.Nocturnal;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.04; p.MaxKillsPerDay = 0.12; p.Prey = SmallFresh;
            }));
            // Northern pike: solitary ambusher in weedy bays; spawns in flooded shallows March-April just after the ice goes
            // (hatch ~12 days); mature at 2-3; live 20+. Eats fish a third of its length, ducklings and frogs; young pike eat each other.
            l.Add(F("freshwater", "pike", "Pike", p =>
            {
                p.BodyKg = 8; p.Social = Social.Solitary; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.015; p.HomeRange = 150; p.BreedFrom = M(3); p.BreedTo = M(4.5); p.GestationDays = 12; p.LitterMin = 6; p.LitterMax = 16; p.Migration = Migration.Spawning; p.MigrationRange = 350;
                p.MaturityDays = 900; p.LifespanYears = 20; p.AdultSurvival = 0.78; p.JuvenileSurvival = 0.18;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.08; p.MaxKillsPerDay = 0.35;
                p.Prey = new List<PreyPref>(SmallFresh) { new("fish-freshwater-pike", 0.3, true), new("fish-freshwater-pickerel", 0.5) };
            }));
            // Arapaima: giant air-breathers of flooded Amazon forest; pairs nest in the low-water season (Dec-Mar), the male guards
            // the fry in his mouth/head; mature at ~5; live 20. Eat fish.
            l.Add(F("freshwater", "arapaima", "Arapaima", p =>
            {
                p.BodyKg = 100; p.Social = Social.Pair; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.008; p.HomeRange = 300; p.BreedFrom = M(12); p.BreedTo = M(3.5); p.GestationDays = 5; p.LitterMin = 4; p.LitterMax = 10;
                p.MaturityDays = 1800; p.LifespanYears = 20; p.AdultSurvival = 0.88; p.JuvenileSurvival = 0.3; p.Disperses = "both"; p.DispersalDays = 1500; p.DispersalRange = 400;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.5; p.MaxKillsPerDay = 0.2;
                p.Prey = new() { new("fish-freshwater-piranha", 1.5), new("fish-freshwater-tilapia", 2), new("fish-freshwater-catfish", 1, true) };
            }));
            // Wels catfish (sheatfish): Europe's giant; deep slow rivers and lakes; males guard a nest May-July (hatch 2-3 days);
            // mature at 3-4; live 30+. Take fish, frogs, even ducks.
            l.Add(F("freshwater", "sheatfish", "Wels catfish", p =>
            {
                p.BodyKg = 50; p.Social = Social.Solitary; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.012; p.HomeRange = 300; p.BreedFrom = M(5); p.BreedTo = M(7.5); p.GestationDays = 3; p.LitterMin = 6; p.LitterMax = 14;
                p.MaturityDays = 1300; p.LifespanYears = 30; p.AdultSurvival = 0.88; p.JuvenileSurvival = 0.15; p.Activity = Activity.Nocturnal;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.3; p.MaxKillsPerDay = 0.15;
                p.Prey = new List<PreyPref>(SmallFresh) { new("fish-freshwater-carp", 1.5), new("fish-freshwater-pike", 0.3, true) };
            }));

            // ================= the sea =================
            l.Add(F("saltwater", "bream", "Sea bream", p => { p.BodyKg = 1; p.GroupMin = 6; p.GroupMax = 20; p.DensityPerChunk = 0.25; p.BreedFrom = M(3); p.BreedTo = M(6.5); p.GestationDays = 3; p.LitterMin = 8; p.LitterMax = 20; p.MaturityDays = 730; p.LifespanYears = 15; p.AdultSurvival = 0.72; p.JuvenileSurvival = 0.15; }));
            l.Add(F("saltwater", "gurnard", "Gurnard", p => { p.BodyKg = 0.6; p.GroupMin = 3; p.GroupMax = 10; p.DensityPerChunk = 0.2; p.BreedFrom = M(6); p.BreedTo = M(9.5); p.GestationDays = 5; p.MaturityDays = 730; p.LifespanYears = 10; }));
            // Haddock: cod family; shoals on the shelf; spawn Feb-June, hatch ~2 weeks; mature at 2-4; live ~20.
            l.Add(F("saltwater", "haddock", "Haddock", p => { p.BodyKg = 2; p.GroupMin = 6; p.GroupMax = 20; p.DensityPerChunk = 0.25; p.BreedFrom = M(2); p.BreedTo = M(6.5); p.GestationDays = 15; p.LitterMin = 8; p.LitterMax = 18; p.MaturityDays = 1100; p.LifespanYears = 20; p.AdultSurvival = 0.72; p.JuvenileSurvival = 0.12; }));
            // Silver hake: inshore in summer to spawn (June-Oct), offshore in winter; eats small fish including its own kind.
            l.Add(F("saltwater", "hake", "Hake", p =>
            {
                p.BodyKg = 1; p.GroupMin = 6; p.GroupMax = 20; p.DensityPerChunk = 0.2; p.BreedFrom = M(6); p.BreedTo = M(10.5); p.GestationDays = 3; p.LitterMin = 8; p.LitterMax = 18; p.MaturityDays = 730; p.LifespanYears = 12;
                p.Migration = Migration.Seasonal; p.MigrationRange = 1200; // eats krill, shrimp and fry; the fry stage isn't tracked
            }));
            // Atlantic herring: huge schools; spawn eggs on the seabed (spring stocks Mar-Apr), hatch ~2 weeks; mature at 3; live 15+.
            l.Add(F("saltwater", "herring", "Herring", p => { p.BodyKg = 0.3; p.GroupMin = 10; p.GroupMax = 30; p.DensityPerChunk = 0.45; p.HomeRange = 200; p.BreedFrom = M(3); p.BreedTo = M(5); p.GestationDays = 14; p.LitterMin = 10; p.LitterMax = 24; p.MaturityDays = 1100; p.LifespanYears = 15; p.AdultSurvival = 0.65; p.JuvenileSurvival = 0.12; p.Migration = Migration.Seasonal; p.MigrationRange = 1500; }));
            // Atlantic mackerel: fast schooling hunters of small fish; spawn May-July, hatch ~5 days; mature at 2; live 15+; summer north.
            l.Add(F("saltwater", "mackerel", "Mackerel", p =>
            {
                p.BodyKg = 0.5; p.GroupMin = 10; p.GroupMax = 30; p.DensityPerChunk = 0.35; p.HomeRange = 200; p.BreedFrom = M(5); p.BreedTo = M(7.5); p.GestationDays = 5; p.LitterMin = 10; p.LitterMax = 24; p.MaturityDays = 730; p.LifespanYears = 15; p.AdultSurvival = 0.7; p.JuvenileSurvival = 0.12;
                p.Migration = Migration.Seasonal; p.MigrationRange = 1500; // mostly zooplankton and fry
            }));
            // Alaska pollock: vast shoals of the cold north; spawn Feb-April in aggregations; mature at 3-4; live 15.
            l.Add(F("saltwater", "pollock", "Pollock", p => { p.BodyKg = 1; p.GroupMin = 8; p.GroupMax = 24; p.DensityPerChunk = 0.3; p.HomeRange = 200; p.BreedFrom = M(2); p.BreedTo = M(4.5); p.GestationDays = 14; p.LitterMin = 8; p.LitterMax = 20; p.MaturityDays = 1300; p.LifespanYears = 15; p.AdultSurvival = 0.7; p.JuvenileSurvival = 0.12; }));
            // Pacific ocean perch: live-bearing rockfish; mate in autumn, release larvae in spring; slow-growing, mature at 7-10, live
            // to 100 (game: much shortened).
            l.Add(F("saltwater", "perch", "Ocean perch", p => { p.BodyKg = 0.8; p.GroupMin = 4; p.GroupMax = 16; p.DensityPerChunk = 0.2; p.BreedFrom = M(10); p.BreedTo = M(12.5); p.GestationDays = 120; p.LitterMin = 4; p.LitterMax = 10; p.MaturityDays = 1800; p.LifespanYears = 40; p.AdultSurvival = 0.9; p.JuvenileSurvival = 0.15; }));
            // Great barracuda: adults mostly alone, young in schools; spawn in spring-summer; mature at 2-4; live 14. Fast ambushers.
            l.Add(F("saltwater", "barracuda", "Barracuda", p =>
            {
                p.BodyKg = 10; p.GroupMin = 1; p.GroupMax = 4; p.DensityPerChunk = 0.03; p.HomeRange = 300; p.BreedFrom = M(4); p.BreedTo = M(9.5); p.GestationDays = 3; p.MaturityDays = 1000; p.LifespanYears = 14; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.15;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.15; p.MaxKillsPerDay = 0.2; p.Prey = new List<PreyPref>(SmallSalt) { new("fish-reef-*", 1.5), new("fish-saltwater-snapper", 0.5, true) };
            }));
            // Black grouper: lone reef ambusher; gathers at spawning aggregations Jan-March; starts female, turns male later; mature
            // at ~5; live 30+.
            l.Add(F("saltwater", "grouper", "Grouper", p =>
            {
                p.BodyKg = 20; p.Social = Social.Solitary; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.02; p.HomeRange = 200; p.BreedFrom = M(1); p.BreedTo = M(3.5); p.GestationDays = 2; p.MaturityDays = 1800; p.LifespanYears = 30; p.AdultSurvival = 0.88; p.JuvenileSurvival = 0.12;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.15; p.MaxKillsPerDay = 0.15; p.Prey = new() { new("fish-reef-*", 2), new("fish-saltwater-snapper", 0.6, true), new("fish-saltwater-bream", 1) };
            }));
            // Pink salmon: two-year life; grow at sea, run up rivers Aug-Oct, spawn once and die; fry go straight out to sea.
            l.Add(F("saltwater", "salmon", "Pink salmon", p =>
            {
                p.BodyKg = 2; p.GroupMin = 8; p.GroupMax = 24; p.DensityPerChunk = 0.2; p.HomeRange = 250; p.BreedFrom = M(8); p.BreedTo = M(10.5); p.GestationDays = 7; p.LitterMin = 10; p.LitterMax = 24;
                p.MaturityDays = 680; p.LifespanYears = 2.2; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.12; p.Semelparous = true; p.Anadromous = true; p.Migration = Migration.Spawning; p.MigrationRange = 1500;
            }));
            // Red snapper: deep reefs and wrecks; spawn May-Sept many times; mature at 2-4; live 50+.
            l.Add(F("saltwater", "snapper", "Red snapper", p =>
            {
                p.BodyKg = 4; p.GroupMin = 3; p.GroupMax = 12; p.DensityPerChunk = 0.1; p.BreedFrom = M(5); p.BreedTo = M(9.5); p.GestationDays = 1; p.LittersPerYear = 2; p.MaturityDays = 1100; p.LifespanYears = 35; p.AdultSurvival = 0.85; p.JuvenileSurvival = 0.1;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.03; p.MaxKillsPerDay = 0.1; p.Prey = new() { new("fish-reef-*", 1), new("fish-saltwater-herring", 0.5) };
            }));
            // Skipjack tuna: ocean wanderers in huge schools; spawn year-round in warm water; mature at ~1; live ~8. Follow the warmth.
            l.Add(F("saltwater", "tuna", "Skipjack tuna", p =>
            {
                p.BodyKg = 3; p.GroupMin = 10; p.GroupMax = 30; p.DensityPerChunk = 0.15; p.HomeRange = 300; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 1; p.LitterMin = 10; p.LitterMax = 24; p.MaturityDays = 365; p.LifespanYears = 8; p.AdultSurvival = 0.6; p.JuvenileSurvival = 0.1;
                p.Migration = Migration.Seasonal; p.MigrationRange = 2000; p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.06; p.MaxKillsPerDay = 0.2; p.Prey = SmallSalt;
            }));
            // Bering wolffish: lone bottom fish with crushing teeth for crabs and urchins; internal fertilisation in autumn, the male
            // guards the egg mass for months; mature at ~6; live 20.
            l.Add(F("saltwater", "wolf", "Wolffish", p => { p.BodyKg = 5; p.Social = Social.Pair; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.04; p.HomeRange = 80; p.BreedFrom = M(9); p.BreedTo = M(11.5); p.GestationDays = 90; p.LitterMin = 4; p.LitterMax = 10; p.MaturityDays = 2000; p.LifespanYears = 20; p.AdultSurvival = 0.88; p.JuvenileSurvival = 0.3; p.Disperses = "both"; p.DispersalDays = 1500; p.DispersalRange = 300; }));
            // Yellowtail amberjack: schooling hunters; spawn Mar-June; mature at 2; live 15; follow warm water.
            l.Add(F("saltwater", "amberjack", "Amberjack", p =>
            {
                p.BodyKg = 20; p.GroupMin = 3; p.GroupMax = 12; p.DensityPerChunk = 0.03; p.HomeRange = 350; p.BreedFrom = M(3); p.BreedTo = M(6.5); p.GestationDays = 2; p.MaturityDays = 730; p.LifespanYears = 15; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.1;
                p.Migration = Migration.Seasonal; p.MigrationRange = 1500; p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.2; p.MaxKillsPerDay = 0.2; p.Prey = SmallSalt;
            }));
            // Mahi-mahi: fastest-growing fish there is; spawn all year in warm water, mature at 4-5 months, rarely live past 4.
            l.Add(F("saltwater", "mahi-mahi", "Mahi-mahi", p =>
            {
                p.BodyKg = 15; p.GroupMin = 3; p.GroupMax = 10; p.DensityPerChunk = 0.03; p.HomeRange = 400; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 2; p.LittersPerYear = 3; p.MaturityDays = 150; p.LifespanYears = 4; p.AdultSurvival = 0.5; p.JuvenileSurvival = 0.15;
                p.Migration = Migration.Seasonal; p.MigrationRange = 2000; p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.2; p.MaxKillsPerDay = 0.25; p.Prey = SmallSalt;
            }));
            // Atlantic wreckfish: deep rocky slopes and wrecks; spawn Jan-March; mature at ~5; live 40+.
            l.Add(F("saltwater", "wreckfish", "Wreckfish", p =>
            {
                p.BodyKg = 25; p.GroupMin = 1; p.GroupMax = 4; p.DensityPerChunk = 0.015; p.HomeRange = 250; p.BreedFrom = M(1); p.BreedTo = M(3.5); p.GestationDays = 3; p.MaturityDays = 1800; p.LifespanYears = 40; p.AdultSurvival = 0.9; p.JuvenileSurvival = 0.12;
                p.Predator = true; p.Diet = "piscivore"; p.DailyMeatKg = 0.15; p.MaxKillsPerDay = 0.15; p.Prey = SmallSalt;
            }));
            // Coelacanth: living fossil of deep volcanic caves; gives birth to live young after a ~5-year pregnancy; mature at ~55;
            // live ~100 (game: shortened, still the slowest life in the sea).
            l.Add(F("saltwater", "coelacanth", "Coelacanth", p => { p.BodyKg = 80; p.GroupMin = 1; p.GroupMax = 3; p.DensityPerChunk = 0.005; p.HomeRange = 150; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 1000; p.LitterMin = 4; p.LitterMax = 10; p.MaturityDays = 7300; p.LifespanYears = 60; p.AdultSurvival = 0.97; p.JuvenileSurvival = 0.6; p.Activity = Activity.Nocturnal; }));
            // Atlantic sturgeon: lives at sea, runs up big rivers to spawn Apr-June every few years; mature at 10-20; live 60.
            l.Add(F("saltwater", "sturgeon", "Sturgeon", p => { p.BodyKg = 100; p.GroupMin = 1; p.GroupMax = 6; p.DensityPerChunk = 0.01; p.HomeRange = 400; p.BreedFrom = M(4); p.BreedTo = M(6.5); p.GestationDays = 7; p.LitterMin = 10; p.LitterMax = 30; p.MaturityDays = 4400; p.LifespanYears = 60; p.AdultSurvival = 0.93; p.JuvenileSurvival = 0.1; p.Anadromous = true; p.Migration = Migration.Spawning; p.MigrationRange = 2000; }));

            // ================= coral reef =================
            // Reef fish keep to one small patch of reef for life; most spawn all year round (often on the lunar cycle), with eggs
            // and larvae drifting in the plankton for weeks before settling back on a reef.
            l.Add(F("reef", "angel", "Angelfish", p => { p.BodyKg = 0.1; p.Social = Social.Harem; p.GroupMin = 2; p.GroupMax = 5; p.DensityPerChunk = 0.5; p.HomeRange = 40; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 30; p.LittersPerYear = 4; p.LitterMin = 2; p.LitterMax = 6; p.MaturityDays = 365; p.LifespanYears = 10; p.AdultSurvival = 0.75; p.JuvenileSurvival = 0.25; p.Disperses = "m"; p.DispersalDays = 400; p.DispersalRange = 120; }));
            l.Add(F("reef", "butterfly", "Butterflyfish", p => { p.BodyKg = 0.1; p.Social = Social.Pair; p.GroupMin = 2; p.GroupMax = 2; p.DensityPerChunk = 0.5; p.HomeRange = 40; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 30; p.LittersPerYear = 4; p.LitterMin = 2; p.LitterMax = 6; p.MaturityDays = 365; p.LifespanYears = 7; p.AdultSurvival = 0.75; p.JuvenileSurvival = 0.25; p.Disperses = "both"; p.DispersalDays = 400; p.DispersalRange = 120; }));
            // Clownfish: a family in one anemone, the largest a female, one breeding male; when she dies he turns female. Spawn
            // every few weeks all year; the male guards the eggs ~8 days.
            l.Add(F("reef", "clown", "Clownfish", p => { p.BodyKg = 0.05; p.Social = Social.Pair; p.GroupMin = 2; p.GroupMax = 6; p.DensityPerChunk = 0.4; p.HomeRange = 16; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 8; p.LittersPerYear = 6; p.LitterMin = 2; p.LitterMax = 6; p.MaturityDays = 500; p.LifespanYears = 10; p.AdultSurvival = 0.85; p.JuvenileSurvival = 0.2; p.Disperses = "both"; p.DispersalDays = 300; p.DispersalRange = 120; }));
            l.Add(F("reef", "puffer", "Pufferfish", p => { p.BodyKg = 0.4; p.Social = Social.Solitary; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.25; p.HomeRange = 60; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 5; p.LittersPerYear = 2; p.LitterMin = 3; p.LitterMax = 8; p.MaturityDays = 400; p.LifespanYears = 10; p.AdultSurvival = 0.85; p.JuvenileSurvival = 0.25; }));
            l.Add(F("reef", "tang", "Tang", p => { p.BodyKg = 0.3; p.GroupMin = 4; p.GroupMax = 14; p.DensityPerChunk = 0.5; p.HomeRange = 60; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 30; p.LittersPerYear = 3; p.LitterMin = 3; p.LitterMax = 8; p.MaturityDays = 550; p.LifespanYears = 20; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.2; }));
            l.Add(F("reef", "trigger", "Triggerfish", p => { p.BodyKg = 5; p.Social = Social.Solitary; p.GroupMin = 1; p.GroupMax = 2; p.DensityPerChunk = 0.1; p.HomeRange = 60; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 5; p.LittersPerYear = 2; p.LitterMin = 3; p.LitterMax = 8; p.MaturityDays = 730; p.LifespanYears = 15; p.AdultSurvival = 0.85; p.JuvenileSurvival = 0.2; }));
            l.Add(F("reef", "wrasse", "Wrasse", p => { p.BodyKg = 0.1; p.GroupMin = 6; p.GroupMax = 20; p.DensityPerChunk = 0.6; p.HomeRange = 60; p.BreedFrom = 0; p.BreedTo = 0; p.GestationDays = 25; p.LittersPerYear = 4; p.LitterMin = 3; p.LitterMax = 8; p.MaturityDays = 365; p.LifespanYears = 8; p.AdultSurvival = 0.7; p.JuvenileSurvival = 0.2; }));
            return l;
        }
    }
}
