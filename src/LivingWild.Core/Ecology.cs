using System.Collections.Generic;

namespace LivingWild.Core
{
    /// <summary>
    /// The default way of life of every wild animal in vanilla Vintage Story 1.22.7, plus warbeasts' wild wargs and boars and
    /// Feverstone's wild horses (used only when those mods are installed). Real natural history, scaled onto the game: see
    /// docs/ecology.md for the numbers and why. The mod's config can override any field per species or per type.
    /// </summary>
    public static class Ecology
    {
        /// <summary>Start of a month as a year fraction (1 = January).</summary>
        static double M(double month) => (month - 1) / 12.0;

        /// <summary>
        /// Meat figures (DailyMeatKg) are what a predator takes from game animals per game day. Real wolves eat ~3.5 kg a day
        /// but much of it is beaver, rodents and carrion the game doesn't have, and a game year is only ~108 days, so the
        /// game-animal share is set lower; with real figures the predators ate every deer within two years in the offline
        /// runs (tools/SimRun).
        /// </summary>
        public static List<SpeciesProfile> Defaults()
        {
            var list = new List<SpeciesProfile>();

            // ---------- Grey wolf ----------
            // Packs are a breeding pair and 1-3 years of their young (4-8). Mating Jan-Mar, 63-day gestation, 4-6 pups in
            // April-May in a dug den near water, used ~8 weeks. Young disperse at 1-3 years. Wild lifespan 6-8. ~3-5 kg meat a day.
            list.Add(new SpeciesProfile
            {
                Key = "wolf", Name = "Grey wolf", AdultCode = "wolf-{type}-adult-{sex}", BabyCode = "wolf-{type}-baby-{sex}",
                Social = Social.Pack, GroupMin = 2, GroupMax = 8, Diet = "carnivore", Predator = true, BodyKg = 40,
                DensityPerChunk = 0.004, HomeRange = 700, BreedFrom = M(1.5), BreedTo = M(3.5), GestationDays = 63,
                LitterMin = 3, LitterMax = 7, WeaningDays = 60, MaturityDays = 660, LifespanYears = 10, AdultSurvival = 0.86, JuvenileSurvival = 0.65,
                Den = DenKind.Den, DenFrom = M(4), DenTo = M(7), Activity = Activity.Crepuscular, Migration = Migration.FollowPrey, MigrationRange = 900,
                DailyMeatKg = 1.2, MaxKillsPerDay = 0.35, Disperses = "both", DispersalDays = 400, DispersalRange = 700,
                Prey = new() { new("deer", 3), new("deer-moose", 0.6), new("sheep", 2), new("goat", 2), new("gazelle", 1.5), new("pig", 0.8, true), new("hare", 1), new("raccoon", 0.6), new("chicken", 0.4), new("fox", 0.15), new("horse", 0.8) },
            });

            // ---------- Foxes ----------
            // Red fox: monogamous pair on a territory; mating Jan-Feb, 52 days, 4-6 kits in March-April in an earth dug in a
            // bank; kits disperse in autumn (males farther). Wild lifespan 3-4. Hunts hares, birds, eggs, eats fruit.
            // Arctic fox: tundra, mating March-April, big litters (5-10), dens in mounds used for generations, wanders in winter.
            list.Add(new SpeciesProfile
            {
                Key = "fox", Name = "Fox", AdultCode = "fox-{type}-adult-{sex}", BabyCode = "fox-{type}-baby-{sex}",
                Social = Social.Pair, GroupMin = 2, GroupMax = 2, Diet = "omnivore", Predator = true, BodyKg = 6,
                DensityPerChunk = 0.02, HomeRange = 250, BreedFrom = M(1), BreedTo = M(2.5), GestationDays = 52,
                LitterMin = 3, LitterMax = 7, WeaningDays = 60, MaturityDays = 300, LifespanYears = 6, AdultSurvival = 0.72, JuvenileSurvival = 0.5,
                Den = DenKind.Burrow, DenFrom = M(3), DenTo = M(7), Activity = Activity.Nocturnal,
                DailyMeatKg = 0.15, MaxKillsPerDay = 0.3, Disperses = "both", DispersalDays = 180, DispersalRange = 450,
                Prey = new() { new("hare", 3), new("chicken", 2), new("raccoon", 0.2, true), new("sheep", 0.1, true), new("goat", 0.1, true), new("gamebird", 2), new("duck", 1), new("goose", 0.4, true), new("songbird", 0.3, true), new("seabird", 0.3, true) },
                ByType = new()
                {
                    ["arctic"] = new TypeOverride { BreedFrom = M(3), BreedTo = M(4.5), LitterMin = 4, LitterMax = 10, DenFrom = M(5), DenTo = M(8.5), Migration = Migration.Nomadic, MigrationRange = 600, Activity = Core.Activity.Cathemeral },
                },
            });

            // ---------- Hares ----------
            // Solitary, no burrow (a form in long grass); leverets born furred and open-eyed. European hare breeds Feb-Sept, 42-day
            // gestation, 3-4 litters of 2-4 a year. Arctic hare: one litter of 2-8 in June, gathers in groups in winter. Most die
            // in their first year.
            list.Add(new SpeciesProfile
            {
                Key = "hare", Name = "Hare", AdultCode = "hare-{type}-adult-{sex}", BabyCode = "hare-{type}-baby-{sex}",
                Social = Social.Solitary, GroupMin = 1, GroupMax = 3, Diet = "grazer", BodyKg = 4,
                DensityPerChunk = 0.22, HomeRange = 80, BreedFrom = M(2), BreedTo = M(9), GestationDays = 42,
                LitterMin = 1, LitterMax = 4, LittersPerYear = 4, WeaningDays = 28, MaturityDays = 240, LifespanYears = 5, AdultSurvival = 0.65, JuvenileSurvival = 0.4,
                Den = DenKind.Form, Activity = Activity.Crepuscular, Disperses = "both", DispersalDays = 90, DispersalRange = 250,
                ByType = new()
                {
                    ["arctic"] = new TypeOverride { BreedFrom = M(4), BreedTo = M(5.5), LitterMin = 2, LitterMax = 8, LittersPerYear = 1, WinterAggregates = true, GroupMax = 10 },
                    ["indian"] = new TypeOverride { BreedFrom = 0, BreedTo = 0, LittersPerYear = 3 },
                    ["cape"] = new TypeOverride { BreedFrom = 0, BreedTo = 0, LittersPerYear = 3 },
                    ["scrub"] = new TypeOverride { BreedFrom = 0, BreedTo = 0, LittersPerYear = 3 },
                },
            });

            // ---------- Raccoon ----------
            // Solitary; mothers den with kits in hollow trees. Mating Jan-Mar, 63-65 days, 2-5 kits April-May; kits leave in
            // autumn or the next spring. Torpid in dens through hard cold (not true hibernation). Wild lifespan 2-3. Omnivore.
            list.Add(new SpeciesProfile
            {
                Key = "raccoon", Name = "Raccoon", AdultCode = "raccoon-{type}-adult-{sex}", BabyCode = "raccoon-{type}-baby-{sex}",
                Social = Social.Solitary, GroupMin = 1, GroupMax = 5, Diet = "omnivore", BodyKg = 7,
                DensityPerChunk = 0.05, HomeRange = 110, BreedFrom = M(1.5), BreedTo = M(3.5), GestationDays = 64,
                LitterMin = 2, LitterMax = 5, WeaningDays = 110, MaturityDays = 330, LifespanYears = 5, AdultSurvival = 0.6, JuvenileSurvival = 0.45,
                Den = DenKind.TreeHollow, DenFrom = M(4), DenTo = M(7), Hibernates = true, HibernateBelowC = -6, Activity = Activity.Nocturnal,
                Disperses = "m", DispersalDays = 300, DispersalRange = 350,
                Prey = new() { new("chicken", 1, true) }, DailyMeatKg = 0.1, MaxKillsPerDay = 0.1,
            });

            // ---------- Bears ----------
            // Solitary. Brown/black: mate May-July, delayed implantation, 1-3 cubs born Jan-Feb in the winter den; cubs stay
            // 1.5-2.5 years so a sow breeds every 2-3 years; first litter at 4-6. Hibernate Nov-April in caves, dug hillside dens
            // or under roots. Lifespan 20-25. Take fawns and calves in spring, carrion, salmon, plants; game bears eat meat.
            // Polar: only pregnant sows den; others roam the ice all winter. Panda: no hibernation, bamboo, cubs Aug-Sept.
            // Sun bear: tropical, no season, no hibernation.
            list.Add(new SpeciesProfile
            {
                Key = "bear", Name = "Bear", AdultCode = "bear-{type}-adult-{sex}", BabyCode = "livingwild:bear-{type}-cub-{sex}",
                Social = Social.Solitary, GroupMin = 1, GroupMax = 4, Diet = "omnivore", Predator = true, BodyKg = 200,
                DensityPerChunk = 0.004, HomeRange = 420, BreedFrom = M(5), BreedTo = M(7.5), GestationDays = 220,
                LitterMin = 1, LitterMax = 3, WeaningDays = 540, WaitsForYoung = true, MaturityDays = 1600, LifespanYears = 22, AdultSurvival = 0.92, JuvenileSurvival = 0.6,
                Den = DenKind.Cave, DenFrom = M(11), DenTo = M(4.3), Hibernates = true, HibernateBelowC = 0, Activity = Activity.Cathemeral,
                DailyMeatKg = 1.5, MaxKillsPerDay = 0.15, Disperses = "m", DispersalDays = 700, DispersalRange = 900,
                Prey = new() { new("deer", 2, true), new("deer-moose", 1, true), new("pig", 1), new("sheep", 0.6), new("goat", 0.6), new("hare", 0.4), new("raccoon", 0.3), new("chicken", 0.2), new("fish-freshwater-salmon", 4), new("fish-saltwater-salmon", 4), new("fish-saltwater-sturgeon", 0.3), new("fish-freshwater-trout", 0.5) },
                ByType = new()
                {
                    ["polar"] = new TypeOverride { BreedFrom = M(4), BreedTo = M(5.5), GestationDays = 240, Hibernates = false, DenFrom = M(11), DenTo = M(3.5), HomeRange = 900, Migration = Core.Migration.Nomadic, MigrationRange = 1500, DailyMeatKg = 6, Prey = new() { new("goat-muskox", 1), new("deer-caribou", 1), new("hare", 0.5), new("fox", 0.2) } },
                    ["panda"] = new TypeOverride { Diet = "browser", BreedFrom = M(3), BreedTo = M(5.5), GestationDays = 135, LitterMax = 2, Hibernates = false, Den = DenKind.TreeHollow, DenFrom = M(8), DenTo = M(11), DailyMeatKg = 0, Prey = new() },
                    ["sun"] = new TypeOverride { Diet = "omnivore", BreedFrom = 0, BreedTo = 0, GestationDays = 100, LitterMax = 2, Hibernates = false, DenFrom = 0, DenTo = 0, Den = DenKind.TreeHollow, DailyMeatKg = 0.4, Prey = new() { new("chicken", 1), new("hare", 0.5) } },
                    ["black"] = new TypeOverride { DailyMeatKg = 1.2 },
                },
            });

            // ---------- Spotted hyena ----------
            // Matriarchal clans (10-30, up to 80) around a communal den; breed all year, 110 days, 1-2 cubs, nursed 12-18
            // months; females first breed at ~3, males leave at ~2.5. Hunt most of what they eat (gazelles, warthogs...).
            list.Add(new SpeciesProfile
            {
                Key = "hyena", Name = "Spotted hyena", AdultCode = "hyena-{type}-adult-{sex}", BabyCode = "hyena-{type}-baby-{sex}",
                Social = Social.Clan, GroupMin = 3, GroupMax = 14, Diet = "carnivore", Predator = true, BodyKg = 60,
                DensityPerChunk = 0.008, HomeRange = 630, BreedFrom = 0, BreedTo = 0, GestationDays = 110,
                LitterMin = 1, LitterMax = 2, WeaningDays = 420, WaitsForYoung = true, MaturityDays = 1000, LifespanYears = 14, AdultSurvival = 0.85, JuvenileSurvival = 0.55,
                Den = DenKind.Communal, Activity = Activity.Nocturnal, DailyMeatKg = 1.2, MaxKillsPerDay = 0.3, Disperses = "m", DispersalDays = 900, DispersalRange = 700,
                Prey = new() { new("gazelle", 3), new("pig-warthog", 1.5), new("goat", 1), new("deer", 0.8), new("sheep", 0.6), new("hare", 0.5) },
            });

            // ---------- Deer (and moose) ----------
            // Does and fawns in matrilineal groups, bucks alone or in bachelor groups, mixing in the autumn rut. Whitetail:
            // rut Oct-Dec, 200 days, 1-2 fawns May-June. Bedding sites under cover; "yards" in deep winter. Lifespan ~10.
            var deer = new SpeciesProfile
            {
                Key = "deer", Name = "Deer", AdultCode = "deer-{type}-adult-{sex}", BabyCode = "deer-{type}-baby-{sex}",
                Social = Social.Herd, GroupMin = 2, GroupMax = 10, Diet = "browser", BodyKg = 70,
                DensityPerChunk = 0.12, HomeRange = 170, BreedFrom = M(10), BreedTo = M(12), GestationDays = 200,
                LitterMin = 1, LitterMax = 2, WeaningDays = 120, MaturityDays = 500, LifespanYears = 12, AdultSurvival = 0.85, JuvenileSurvival = 0.6,
                Den = DenKind.Bed, WinterAggregates = true, Activity = Activity.Crepuscular, Disperses = "m", DispersalDays = 400, DispersalRange = 500,
                ByType = new()
                {
                    ["caribou"] = new TypeOverride { GroupMin = 6, GroupMax = 40, Diet = "grazer", BodyKg = 110, BreedFrom = M(9.5), BreedTo = M(11), GestationDays = 228, LitterMax = 1, Migration = Core.Migration.Seasonal, MigrationRange = 1600, Den = DenKind.None, HomeRange = 260, DensityPerChunk = 0.14 },
                    ["elk"] = new TypeOverride { GroupMin = 4, GroupMax = 24, Diet = "grazer", BodyKg = 250, BreedFrom = M(9), BreedTo = M(10.5), GestationDays = 250, LitterMax = 1, Migration = Core.Migration.Altitudinal, MigrationRange = 700, LifespanYears = 15, HomeRange = 240, DensityPerChunk = 0.07 },
                    ["moose"] = new TypeOverride { Social = Core.Social.Solitary, GroupMin = 1, GroupMax = 3, BodyKg = 450, BreedFrom = M(9), BreedTo = M(10.5), GestationDays = 230, LitterMax = 2, WeaningDays = 330, WaitsForYoung = true, LifespanYears = 18, AdultSurvival = 0.92, WinterAggregates = false, HomeRange = 260, DensityPerChunk = 0.03 },
                    ["fallow"] = new TypeOverride { GroupMin = 3, GroupMax = 20, Diet = "grazer", BodyKg = 60, BreedFrom = M(10), BreedTo = M(11.5), GestationDays = 230, LitterMax = 1 },
                    ["redbrocket"] = new TypeOverride { Social = Core.Social.Solitary, GroupMax = 2, BodyKg = 30, BreedFrom = 0, BreedTo = 0, GestationDays = 225, LitterMax = 1, WinterAggregates = false },
                    ["marsh"] = new TypeOverride { Social = Core.Social.Solitary, GroupMax = 3, BodyKg = 110, BreedFrom = 0, BreedTo = 0, GestationDays = 271, LitterMax = 1, WinterAggregates = false },
                    ["water"] = new TypeOverride { Social = Core.Social.Solitary, GroupMax = 3, BodyKg = 13, BreedFrom = M(12), BreedTo = M(1.5), GestationDays = 190, LitterMin = 1, LitterMax = 4, WinterAggregates = false, DensityPerChunk = 0.1 },
                    ["pudu"] = new TypeOverride { Social = Core.Social.Solitary, GroupMax = 2, BodyKg = 10, BreedFrom = M(10), BreedTo = M(11.5), GestationDays = 210, LitterMax = 1, WinterAggregates = false, HomeRange = 90 },
                    ["taruca"] = new TypeOverride { GroupMin = 2, GroupMax = 8, BodyKg = 60, BreedFrom = M(12), BreedTo = M(2), GestationDays = 240, LitterMax = 1, Migration = Core.Migration.Altitudinal, MigrationRange = 500 },
                    ["chital"] = new TypeOverride { GroupMin = 5, GroupMax = 30, Diet = "grazer", BodyKg = 60, BreedFrom = 0, BreedTo = 0, GestationDays = 225, LitterMax = 2, WinterAggregates = false },
                    ["guemal"] = new TypeOverride { GroupMin = 1, GroupMax = 5, BodyKg = 70, BreedFrom = M(8), BreedTo = M(10), GestationDays = 210, LitterMax = 1, Migration = Core.Migration.Altitudinal, MigrationRange = 500 },
                    ["pampas"] = new TypeOverride { GroupMin = 2, GroupMax = 6, Diet = "grazer", BodyKg = 35, BreedFrom = 0, BreedTo = 0, GestationDays = 210, LitterMax = 1, WinterAggregates = false },
                    ["whitetail"] = new TypeOverride { LitterMax = 2 },
                },
            };
            list.Add(deer);

            // ---------- Thomson's gazelle ----------
            // Herds of 5-60, huge aggregations on migration after the rains; two birthing peaks a year; 5.5-6 months gestation,
            // one fawn hidden in grass; females breed at ~1 year. Prey of hyenas (and everything else on the plain).
            list.Add(new SpeciesProfile
            {
                Key = "gazelle", Name = "Gazelle", AdultCode = "gazelle-{type}-adult-{sex}", BabyCode = "gazelle-{type}-baby-{sex}",
                Social = Social.Herd, GroupMin = 5, GroupMax = 40, Diet = "grazer", BodyKg = 22,
                DensityPerChunk = 0.2, HomeRange = 220, BreedFrom = 0, BreedTo = 0, GestationDays = 170,
                LitterMax = 1, LittersPerYear = 2, WeaningDays = 120, MaturityDays = 330, LifespanYears = 12, AdultSurvival = 0.8, JuvenileSurvival = 0.5,
                Migration = Migration.Nomadic, MigrationRange = 900, Den = DenKind.None, Activity = Activity.Diurnal, Disperses = "m", DispersalDays = 300,
            });

            // ---------- Wild goats, ibex, tur, takin, muskox ----------
            // Nannies and kids in herds, billies in bachelor groups that join for the winter rut (Nov-Jan); 150-180 days; usually
            // one kid in May-June. Summer on high pasture, winter lower on south slopes; cliffs and ledges are their refuge.
            list.Add(new SpeciesProfile
            {
                Key = "goat", Name = "Wild goat", AdultCode = "goat-{type}-adult-{sex}", BabyCode = "goat-{type}-baby-{sex}",
                Social = Social.Herd, GroupMin = 3, GroupMax = 15, Diet = "browser", BodyKg = 60,
                DensityPerChunk = 0.1, HomeRange = 180, BreedFrom = M(11), BreedTo = M(1.2), GestationDays = 165,
                LitterMin = 1, LitterMax = 2, WeaningDays = 150, MaturityDays = 550, LifespanYears = 14, AdultSurvival = 0.88, JuvenileSurvival = 0.55,
                Migration = Migration.Altitudinal, MigrationRange = 400, Den = DenKind.Ledge, Activity = Activity.Diurnal, Disperses = "m", DispersalDays = 600,
                ByType = new()
                {
                    ["muskox"] = new TypeOverride { GroupMin = 6, GroupMax = 20, Diet = "grazer", BodyKg = 300, BreedFrom = M(8), BreedTo = M(9.5), GestationDays = 245, LitterMax = 1, WaitsForYoung = true, WeaningDays = 330, Migration = Core.Migration.None, Den = DenKind.None, LifespanYears = 20, WinterAggregates = true },
                    ["takingold"] = new TypeOverride { GroupMin = 6, GroupMax = 30, BodyKg = 300, BreedFrom = M(7), BreedTo = M(8.5), GestationDays = 210, LitterMax = 1, Migration = Core.Migration.Altitudinal, MigrationRange = 700 },
                    ["nubian"] = new TypeOverride { BreedFrom = 0, BreedTo = 0, LitterMax = 3, Migration = Core.Migration.None },
                    ["sirohi"] = new TypeOverride { BreedFrom = 0, BreedTo = 0, LitterMax = 2, Migration = Core.Migration.None },
                    ["ibexnub"] = new TypeOverride { BreedFrom = M(10), BreedTo = M(12), Migration = Core.Migration.None },
                    ["angora"] = new TypeOverride { BreedFrom = M(9), BreedTo = M(12) },
                    ["valais"] = new TypeOverride { BreedFrom = M(9), BreedTo = M(12) },
                    ["markhor"] = new TypeOverride { GestationDays = 155, LitterMax = 2 },
                },
            });

            // ---------- Wild sheep ----------
            // Bighorn: ewe bands with lambs, rams apart; rut Nov-Dec, 175 days, one lamb May-June; seasonal moves up and down the
            // mountain. Mouflon: rut Oct-Nov, 150-160 days, 1-2 lambs in spring, hills and open woods.
            list.Add(new SpeciesProfile
            {
                Key = "sheep", Name = "Wild sheep", AdultCode = "sheep-{type}-adult-{sex}", BabyCode = "sheep-{type}-baby-{sex}",
                Social = Social.Herd, GroupMin = 3, GroupMax = 14, Diet = "grazer", BodyKg = 70,
                DensityPerChunk = 0.1, HomeRange = 200, BreedFrom = M(11), BreedTo = M(12.5), GestationDays = 175,
                LitterMin = 1, LitterMax = 1, WeaningDays = 150, MaturityDays = 550, LifespanYears = 12, AdultSurvival = 0.88, JuvenileSurvival = 0.55,
                Migration = Migration.Altitudinal, MigrationRange = 450, Den = DenKind.Ledge, Activity = Activity.Diurnal, Disperses = "m", DispersalDays = 600,
                ByType = new()
                {
                    ["mouflon"] = new TypeOverride { BreedFrom = M(10), BreedTo = M(11.5), GestationDays = 155, LitterMax = 2, Migration = Core.Migration.None, Den = DenKind.Bed, BodyKg = 40 },
                },
            });

            // ---------- Wild pigs ----------
            // Wild boar: sounders of sows and young (6-20), boars alone; rut Nov-Jan, 115 days, 4-6 piglets (up to 12) in March-May
            // in a nest of grass; a second litter in a good year; sows breed at 8-10 months; wallow in mud. Red river hog: groups
            // led by a boar, tropical forest, litters in the rains. Warthog: sleeps in burrows, 170 days, 2-4 piglets.
            list.Add(new SpeciesProfile
            {
                Key = "pig", Name = "Wild pig", AdultCode = "pig-{type}-adult-{sex}", BabyCode = "pig-{type}-baby-{sex}", ElderCode = "pig-{type}-elder-{sex}", ElderYears = 6,
                Social = Social.Herd, GroupMin = 3, GroupMax = 16, Diet = "omnivore", BodyKg = 80,
                DensityPerChunk = 0.08, HomeRange = 180, BreedFrom = M(11), BreedTo = M(1.5), GestationDays = 115,
                LitterMin = 3, LitterMax = 8, LittersPerYear = 2, WeaningDays = 90, MaturityDays = 280, LifespanYears = 10, AdultSurvival = 0.7, JuvenileSurvival = 0.4,
                Den = DenKind.Nest, DenFrom = M(3), DenTo = M(6), Activity = Activity.Crepuscular, Disperses = "m", DispersalDays = 330, DispersalRange = 450,
                ByType = new()
                {
                    ["redriver"] = new TypeOverride { Social = Core.Social.Harem, BreedFrom = 0, BreedTo = 0, LitterMin = 3, LitterMax = 6, LittersPerYear = 1, BodyKg = 70, DenFrom = 0, DenTo = 0 },
                    ["warthog"] = new TypeOverride { GestationDays = 172, LitterMin = 2, LitterMax = 4, LittersPerYear = 1, BreedFrom = M(4), BreedTo = M(6.5), Den = DenKind.Communal, DenFrom = 0, DenTo = 0, Activity = Core.Activity.Diurnal, BodyKg = 75 },
                },
            });

            // ---------- Red junglefowl (the game's wild chicken) ----------
            // A cock with 2-5 hens; hens nest on the ground in thick cover, 4-6 eggs, ~20 days to hatch, several clutches in the
            // dry season to early rains; chicks with the hen ~2 months; mature at 5 months; roost in trees.
            list.Add(new SpeciesProfile
            {
                Key = "chicken", Name = "Junglefowl", AdultCode = "chicken-{sex}", BabyCode = "chicken-baby", BabyHasSex = false,
                JuvenileCode = "chicken-{sex}poult", JuvenileBodyDays = 5.3, FemaleWord = "hen", MaleWord = "rooster",
                Social = Social.Harem, GroupMin = 3, GroupMax = 10, Diet = "granivore", BodyKg = 1,
                DensityPerChunk = 0.12, HomeRange = 90, BreedFrom = M(2), BreedTo = M(6.5), GestationDays = 30,
                LitterMin = 3, LitterMax = 6, LittersPerYear = 3, WeaningDays = 60, MaturityDays = 150, LifespanYears = 5, AdultSurvival = 0.55, JuvenileSurvival = 0.3,
                Den = DenKind.Nest, DenFrom = M(2), DenTo = M(8), Activity = Activity.Diurnal, Disperses = "m", DispersalDays = 150, DispersalRange = 200,
            });

            // ---------- Warbeasts (our mod), wild only ----------
            list.Add(new SpeciesProfile
            {
                Key = "warg", Name = "Warg", AdultCode = "warbeasts:warg-wild-{sex}", BabyCode = "warbeasts:wargpup-wild-{sex}",
                Social = Social.Pack, GroupMin = 3, GroupMax = 10, Diet = "carnivore", Predator = true, BodyKg = 120,
                DensityPerChunk = 0.003, HomeRange = 800, BreedFrom = M(1.5), BreedTo = M(3.5), GestationDays = 70,
                LitterMin = 2, LitterMax = 5, WeaningDays = 70, MaturityDays = 700, LifespanYears = 12, AdultSurvival = 0.82, JuvenileSurvival = 0.6,
                Den = DenKind.Den, DenFrom = M(4), DenTo = M(7), Activity = Activity.Nocturnal, Migration = Migration.FollowPrey, MigrationRange = 1000,
                DailyMeatKg = 3, MaxKillsPerDay = 0.35, Disperses = "both", DispersalDays = 450, DispersalRange = 800,
                Prey = new() { new("deer", 3), new("deer-moose", 1.2), new("pig", 2), new("sheep", 2), new("goat", 2), new("gazelle", 1.5), new("horse", 1.5), new("bear", 0.1, true), new("hare", 0.5) },
            });
            list.Add(new SpeciesProfile
            {
                Key = "warboar", Name = "War boar (wild)", AdultCode = "warbeasts:warboar-wild-{sex}", BabyCode = "warbeasts:warboarpiglet-wild-{sex}",
                Social = Social.Herd, GroupMin = 3, GroupMax = 12, Diet = "omnivore", BodyKg = 250,
                DensityPerChunk = 0.03, HomeRange = 260, BreedFrom = M(11), BreedTo = M(1.5), GestationDays = 120,
                LitterMin = 2, LitterMax = 6, WeaningDays = 100, MaturityDays = 400, LifespanYears = 12, AdultSurvival = 0.8, JuvenileSurvival = 0.5,
                Den = DenKind.Nest, DenFrom = M(3), DenTo = M(6), Activity = Activity.Crepuscular, Disperses = "m", DispersalDays = 380,
            });

            // ---------- Feverstone's Horses, wild only ----------
            // Harem bands (a stallion, several mares, foals); bachelor stallions roam. Breed in spring-summer, 340 days, one foal
            // in spring; fillies and colts leave at 2-3. Grazers of open plains.
            list.Add(new SpeciesProfile
            {
                Key = "horse", Name = "Wild horse", AdultCode = "feverstonehorses:horse-wild-{sex}-{type}", BabyCode = "feverstonehorses:foal-wild-{type}", BabyHasSex = false,
                Social = Social.Harem, GroupMin = 3, GroupMax = 12, Diet = "grazer", BodyKg = 400,
                DensityPerChunk = 0.04, HomeRange = 380, BreedFrom = M(4), BreedTo = M(8), GestationDays = 340,
                LitterMax = 1, WeaningDays = 240, MaturityDays = 900, LifespanYears = 20, AdultSurvival = 0.9, JuvenileSurvival = 0.7,
                Migration = Migration.Nomadic, MigrationRange = 600, Den = DenKind.None, Activity = Activity.Diurnal, Disperses = "both", DispersalDays = 800, DispersalRange = 700,
            });

            list.AddRange(Fish.Defaults());
            list.AddRange(Birds.Defaults());
            return list;
        }
    }
}
