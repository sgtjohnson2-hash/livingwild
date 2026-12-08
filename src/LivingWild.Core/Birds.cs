using System;
using System.Collections.Generic;

namespace LivingWild.Core
{
    /// <summary>
    /// Living Wild's own birds and bats (vanilla 1.22.7 has only the chicken). Each body plan is one species key with its kinds
    /// as types, so a hawk's prey list can name "songbird" for all of them or "songbird-sparrow" for one. Entity codes are
    /// livingwild:{plan}-{type}-adult-{sex} and livingwild:{plan}-{type}-chick-{sex} (bats: -pup-). Timings are real natural
    /// history for a temperate northern bird of the kind (laying + incubation as GestationDays, fledging and the weeks the
    /// parents still feed them as WeaningDays), scaled onto the game calendar like everything else. Climate is in each
    /// entity's spawnconditions; densities are game-scaled (a real hedgerow holds far more sparrows than the server
    /// would want bodies for). See docs/ecology.md.
    /// </summary>
    public static class Birds
    {
        static double M(double month) => (month - 1) / 12.0;

        static SpeciesProfile Plan(string key, string name, Action<SpeciesProfile> set)
        {
            var p = new SpeciesProfile
            {
                Key = key, Name = name,
                AdultCode = "livingwild:" + key + "-{type}-adult-{sex}",
                BabyCode = "livingwild:" + key + "-{type}-" + (key == "bat" ? "pup" : "chick") + "-{sex}",
                Flies = true, LaysEggs = key != "bat",
                Social = Social.Flock, Disperses = "both", DispersalDays = 120, Activity = Activity.Diurnal,
                Den = DenKind.TreeNest, WaitsForYoung = false,
            };
            set(p);
            p.DispersalRange = Math.Max(p.DispersalRange, p.HomeRange * 3);
            // The nest is kept from the first egg until the young have left it.
            if (p.Den != DenKind.Roost && p.DenFrom == p.DenTo) { p.DenFrom = p.BreedFrom; p.DenTo = Math.Min(0.99, p.BreedTo + 0.1); }
            return p;
        }

        static TypeOverride T(Action<TypeOverride> set) { var t = new TypeOverride(); set(t); return t; }

        public static List<SpeciesProfile> Defaults()
        {
            var list = new List<SpeciesProfile>();

            // ---------- Songbirds ----------
            // Small passerines: 3-6 eggs, ~2 weeks incubation, ~2 weeks in the nest, fed ~2 more; 2 broods; breed in their
            // first spring; most live 2-3 years (adult survival ~50%, first year ~25%). Flock outside the breeding season.
            list.Add(Plan("songbird", "Songbird", p =>
            {
                p.Diet = "granivore"; p.BodyKg = 0.03; p.GroupMin = 3; p.GroupMax = 12; p.DensityPerChunk = 0.12; p.HomeRange = 96;
                p.BreedFrom = M(4); p.BreedTo = M(7.5); p.GestationDays = 18; p.LitterMin = 3; p.LitterMax = 6; p.LittersPerYear = 2;
                p.WeaningDays = 28; p.MaturityDays = 300; p.LifespanYears = 4; p.AdultSurvival = 0.5; p.JuvenileSurvival = 0.25;
                p.WinterAggregates = true;
                p.ByType = new()
                {
                    ["sparrow"] = T(t => { t.GroupMax = 16; t.LittersPerYear = 3; }),
                    ["finch"] = T(t => { }),
                    ["robin"] = T(t => { t.Diet = "omnivore"; t.LittersPerYear = 3; t.AdultSurvival = 0.6; t.Social = Social.Pair; t.GroupMin = 2; t.GroupMax = 2; t.DensityPerChunk = 0.08; }),
                    ["blackbird"] = T(t => { t.Diet = "omnivore"; t.Social = Social.Pair; t.GroupMin = 2; t.GroupMax = 2; t.BodyKg = 0.1; t.LifespanYears = 5; t.AdultSurvival = 0.62; t.LittersPerYear = 3; }),
                    ["thrush"] = T(t => { t.Diet = "omnivore"; t.BodyKg = 0.08; }),
                    ["lark"] = T(t => { t.Den = DenKind.Nest; t.Diet = "omnivore"; }),
                    // Swallows and warblers winter in Africa: April to September only.
                    ["swallow"] = T(t => { t.Diet = "insectivore"; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(9.5); t.AwayTo = M(4); t.Den = DenKind.Ledge; t.BreedFrom = M(5); t.BreedTo = M(8); }),
                    ["warbler"] = T(t => { t.Diet = "insectivore"; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(9); t.AwayTo = M(4.2); t.BreedFrom = M(5); t.BreedTo = M(7.5); }),
                    ["starling"] = T(t => { t.Diet = "omnivore"; t.GroupMax = 20; t.BodyKg = 0.08; t.Den = DenKind.TreeHollow; t.AdultSurvival = 0.6; }),
                    ["bunting"] = T(t => { t.Den = DenKind.Nest; t.BreedFrom = M(5.5); t.BreedTo = M(7.5); t.AdultSurvival = 0.55; }),
                    ["tit"] = T(t => { t.Diet = "omnivore"; t.Den = DenKind.TreeHollow; t.LitterMin = 6; t.LitterMax = 10; t.LittersPerYear = 1; t.BodyKg = 0.02; }),
                };
            }));

            // ---------- Crows and their kin ----------
            // Clever, long-lived omnivores that rob nests. Crows 4-5 eggs, 18 days, 30-35 in the nest; breed at 2+. Ravens pair
            // for life on a big territory. Rooks nest in noisy colonies. Magpies and jays stay paired on territory.
            list.Add(Plan("corvid", "Crow", p =>
            {
                p.Diet = "omnivore"; p.Predator = true; p.DailyMeatKg = 0.01; p.MaxKillsPerDay = 0.15; p.BodyKg = 0.5;
                p.GroupMin = 2; p.GroupMax = 8; p.DensityPerChunk = 0.04; p.HomeRange = 200;
                p.BreedFrom = M(3); p.BreedTo = M(5.5); p.GestationDays = 22; p.LitterMin = 3; p.LitterMax = 6; p.WeaningDays = 60;
                p.MaturityDays = 730; p.LifespanYears = 9; p.AdultSurvival = 0.75; p.JuvenileSurvival = 0.4; p.WinterAggregates = true;
                p.Prey = new() { new("songbird", 1, true), new("gamebird", 1, true), new("duck", 0.6, true), new("dove", 0.6, true), new("seabird", 0.4, true) };
                p.ByType = new()
                {
                    ["crow"] = T(t => { }),
                    ["raven"] = T(t => { t.Social = Social.Pair; t.GroupMin = 2; t.GroupMax = 2; t.BodyKg = 1.2; t.HomeRange = 600; t.DensityPerChunk = 0.008; t.MaturityDays = 1100; t.LifespanYears = 15; t.AdultSurvival = 0.85; t.Den = DenKind.Ledge; t.Diet = "scavenger"; }),
                    ["magpie"] = T(t => { t.Social = Social.Pair; t.GroupMin = 2; t.GroupMax = 2; t.BodyKg = 0.2; t.DensityPerChunk = 0.03; }),
                    ["jay"] = T(t => { t.Social = Social.Pair; t.GroupMin = 2; t.GroupMax = 2; t.DensityPerChunk = 0.03; t.BodyKg = 0.17; t.Diet = "granivore"; }),
                    ["rook"] = T(t => { t.GroupMax = 20; t.AdultSurvival = 0.8; t.JuvenileSurvival = 0.45; t.LifespanYears = 12; t.Den = DenKind.Colony; t.Prey = new() { new("songbird", 0.3, true) }; }),
                };
            }));

            // ---------- Doves and pigeons ----------
            // Two eggs, 14-18 days, squabs fed crop milk ~4 weeks; several broods a year (rock doves breed nearly all year).
            list.Add(Plan("dove", "Dove", p =>
            {
                p.Diet = "granivore"; p.BodyKg = 0.3; p.GroupMin = 2; p.GroupMax = 14; p.DensityPerChunk = 0.08; p.HomeRange = 160;
                p.BreedFrom = M(3.5); p.BreedTo = M(9); p.GestationDays = 17; p.LitterMin = 2; p.LitterMax = 2; p.LittersPerYear = 3;
                p.WeaningDays = 30; p.MaturityDays = 180; p.LifespanYears = 5; p.AdultSurvival = 0.6; p.JuvenileSurvival = 0.35; p.WinterAggregates = true;
                p.ByType = new()
                {
                    ["rockdove"] = T(t => { t.Den = DenKind.Ledge; t.BreedFrom = 0; t.BreedTo = 0; t.LittersPerYear = 4; }),
                    ["woodpigeon"] = T(t => { t.BodyKg = 0.5; t.GroupMax = 20; }),
                    ["turtledove"] = T(t => { t.BodyKg = 0.15; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(9); t.AwayTo = M(4.5); t.BreedFrom = M(5); t.BreedTo = M(8); t.LittersPerYear = 2; }),
                };
            }));

            // ---------- Game birds ----------
            // Ground nesters with big clutches (6-12), ~24 days incubation, chicks that run within hours and follow the hen for
            // ~2 months. Short lives: most die in the first year, to foxes, hawks and cold.
            list.Add(Plan("gamebird", "Game bird", p =>
            {
                p.Diet = "omnivore"; p.BodyKg = 1.0; p.GroupMin = 3; p.GroupMax = 12; p.DensityPerChunk = 0.08; p.HomeRange = 128;
                p.BreedFrom = M(4); p.BreedTo = M(6); p.GestationDays = 32; p.LitterMin = 6; p.LitterMax = 12; p.WeaningDays = 60;
                p.MaturityDays = 300; p.LifespanYears = 4; p.AdultSurvival = 0.45; p.JuvenileSurvival = 0.25; p.Den = DenKind.Nest; p.WinterAggregates = true;
                p.ByType = new()
                {
                    ["grouse"] = T(t => { t.BodyKg = 1.2; }),
                    ["ptarmigan"] = T(t => { t.BodyKg = 0.5; t.BreedFrom = M(5); t.BreedTo = M(7); t.Diet = "browser"; }),
                    ["pheasant"] = T(t => { t.Social = Social.Harem; t.GroupMax = 6; t.BodyKg = 1.2; }),
                    ["partridge"] = T(t => { t.BodyKg = 0.4; t.LitterMin = 10; t.LitterMax = 18; t.Diet = "granivore"; }),
                    ["quail"] = T(t => { t.BodyKg = 0.1; t.Diet = "granivore"; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(9.5); t.AwayTo = M(4.5); t.LittersPerYear = 2; }),
                    ["turkey"] = T(t => { t.Social = Social.Harem; t.BodyKg = 7; t.GroupMax = 14; t.LitterMin = 8; t.LitterMax = 14; t.LifespanYears = 4; t.DensityPerChunk = 0.04; }),
                    ["capercaillie"] = T(t => { t.Social = Social.Harem; t.BodyKg = 3.5; t.Diet = "browser"; t.DensityPerChunk = 0.03; t.LitterMin = 6; t.LitterMax = 9; }),
                };
            }));

            // ---------- Ducks ----------
            // Hen alone builds a down-lined ground nest near water: 8-12 eggs, ~28 days; ducklings follow her ~8 weeks. Northern
            // ducks leave frozen water for the winter.
            list.Add(Plan("duck", "Duck", p =>
            {
                p.Diet = "omnivore"; p.BodyKg = 1.1; p.GroupMin = 2; p.GroupMax = 14; p.DensityPerChunk = 0.1; p.HomeRange = 160; p.NearWater = "fresh";
                p.BreedFrom = M(3.5); p.BreedTo = M(6.5); p.GestationDays = 38; p.LitterMin = 7; p.LitterMax = 12; p.WeaningDays = 55;
                p.MaturityDays = 300; p.LifespanYears = 6; p.AdultSurvival = 0.6; p.JuvenileSurvival = 0.3; p.Den = DenKind.Nest; p.WinterAggregates = true;
                p.ByType = new()
                {
                    ["mallard"] = T(t => { }),
                    ["teal"] = T(t => { t.BodyKg = 0.35; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(10.5); t.AwayTo = M(3.5); }),
                    ["eider"] = T(t => { t.NearWater = "salt"; t.BodyKg = 2.2; t.LitterMin = 3; t.LitterMax = 6; t.MaturityDays = 730; t.LifespanYears = 15; t.AdultSurvival = 0.85; t.Den = DenKind.Colony; t.Diet = "fisher"; t.Predator = true; t.DailyMeatKg = 0.02; t.Prey = new() { new("fish-saltwater-*", 0.3) }; }),
                    ["merganser"] = T(t => { t.BodyKg = 1.3; t.Den = DenKind.TreeHollow; t.Diet = "fisher"; t.Predator = true; t.DailyMeatKg = 0.03; t.MaxKillsPerDay = 0.3; t.Prey = new() { new("fish-freshwater-*", 1) }; }),
                    ["woodduck"] = T(t => { t.BodyKg = 0.65; t.Den = DenKind.TreeHollow; }),
                };
            }));

            // ---------- Geese and swans ----------
            // Pairs for life; 4-7 eggs, ~28 days; families stay together through the first winter. Graze like little sheep.
            list.Add(Plan("goose", "Goose", p =>
            {
                p.Diet = "grazer"; p.BodyKg = 3.3; p.GroupMin = 2; p.GroupMax = 16; p.DensityPerChunk = 0.06; p.HomeRange = 300; p.NearWater = "any";
                p.BreedFrom = M(3.5); p.BreedTo = M(6); p.GestationDays = 35; p.LitterMin = 4; p.LitterMax = 7; p.WeaningDays = 110;
                p.MaturityDays = 730; p.LifespanYears = 15; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.5; p.Den = DenKind.Nest; p.WinterAggregates = true;
                p.ByType = new()
                {
                    ["greylag"] = T(t => { }),
                    ["canada"] = T(t => { t.BodyKg = 4; }),
                    ["snowgoose"] = T(t => { t.BodyKg = 2.5; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(9); t.AwayTo = M(5); t.BreedFrom = M(5.5); t.BreedTo = M(7); t.Den = DenKind.Colony; }),
                    ["swan"] = T(t => { t.BodyKg = 10; t.Social = Social.Pair; t.GroupMin = 2; t.GroupMax = 2; t.DensityPerChunk = 0.012; t.NearWater = "fresh"; t.LifespanYears = 20; t.AdultSurvival = 0.85; t.MaturityDays = 1100; t.WinterAggregates = true; }),
                };
            }));

            // ---------- Herons, storks and cranes ----------
            // Long-legged waders. Grey herons nest in tree colonies from February: 3-5 eggs, 25 days, ~50 days to fly. Storks
            // and cranes winter in Africa.
            list.Add(Plan("wader", "Heron", p =>
            {
                p.Diet = "fisher"; p.Predator = true; p.DailyMeatKg = 0.05; p.MaxKillsPerDay = 0.2; p.BodyKg = 1.5; p.NearWater = "any";
                p.GroupMin = 2; p.GroupMax = 10; p.DensityPerChunk = 0.02; p.HomeRange = 300;
                p.BreedFrom = M(2.5); p.BreedTo = M(5.5); p.GestationDays = 30; p.LitterMin = 3; p.LitterMax = 5; p.WeaningDays = 60;
                p.MaturityDays = 730; p.LifespanYears = 12; p.AdultSurvival = 0.8; p.JuvenileSurvival = 0.45; p.Den = DenKind.Colony;
                p.Prey = new() { new("fish-freshwater-*", 2), new("fish-saltwater-*", 0.5), new("duck", 0.2, true) };
                p.ByType = new()
                {
                    ["heron"] = T(t => { }),
                    ["egret"] = T(t => { t.BodyKg = 0.9; }),
                    ["stork"] = T(t => { t.BodyKg = 3.5; t.Den = DenKind.TreeNest; t.Diet = "fisher"; t.AdultSurvival = 0.85; t.LifespanYears = 20; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(8.5); t.AwayTo = M(3.5); t.Prey = new() { new("fish-freshwater-*", 1), new("songbird", 0.3, true), new("hare", 0.3, true) }; }),
                    ["crane"] = T(t => { t.BodyKg = 5; t.Diet = "omnivore"; t.Predator = false; t.Den = DenKind.Nest; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(10); t.AwayTo = M(3.5); t.LitterMin = 2; t.LitterMax = 2; t.LifespanYears = 20; t.AdultSurvival = 0.9; t.JuvenileSurvival = 0.6; t.MaturityDays = 1100; }),
                    ["flamingo"] = T(t => { t.Diet = "omnivore"; t.Predator = false; t.NearWater = "salt"; t.GroupMax = 24; t.LitterMin = 1; t.LitterMax = 1; t.BreedFrom = M(4); t.BreedTo = M(7); t.LifespanYears = 25; t.AdultSurvival = 0.9; t.MaturityDays = 1400; t.BodyKg = 3; }),
                };
            }));

            // ---------- Hawks, eagles and falcons ----------
            // Pairs on large territories, one brood: 1-4 eggs, 35-45 days, 6-11 weeks to fly, fed for weeks after. Breed at
            // 2-5 years; adults live long (85-90% a year). Real raptors also eat voles and mice the game doesn't have: that comes
            // in as background food (Diet "raptor"), game animals as kills.
            list.Add(Plan("raptor", "Hawk", p =>
            {
                p.Diet = "raptor"; p.Predator = true; p.Social = Social.Pair; p.GroupMin = 2; p.GroupMax = 2; p.Disperses = "both";
                p.DispersalDays = 200; p.DispersalRange = 1200; p.BodyKg = 1.1; p.DailyMeatKg = 0.05; p.MaxKillsPerDay = 0.3;
                p.DensityPerChunk = 0.006; p.HomeRange = 600; p.BreedFrom = M(3); p.BreedTo = M(5); p.GestationDays = 40; p.LitterMin = 2;
                p.LitterMax = 4; p.WeaningDays = 80; p.MaturityDays = 730; p.LifespanYears = 15; p.AdultSurvival = 0.85; p.JuvenileSurvival = 0.45;
                p.Prey = new() { new("songbird", 2), new("dove", 3), new("gamebird", 2), new("hare", 1), new("corvid", 0.5), new("duck", 0.6), new("bat", 0.1) };
                p.ByType = new()
                {
                    ["goshawk"] = T(t => { }),
                    ["buzzard"] = T(t => { t.BodyKg = 0.9; t.DensityPerChunk = 0.01; t.Prey = new() { new("hare", 1, true), new("gamebird", 1, true), new("songbird", 0.5) }; }),
                    ["eagle"] = T(t => { t.BodyKg = 4.5; t.DailyMeatKg = 0.12; t.HomeRange = 1500; t.DensityPerChunk = 0.0015; t.Den = DenKind.Ledge; t.LitterMin = 1; t.LitterMax = 2; t.MaturityDays = 1500; t.LifespanYears = 25; t.AdultSurvival = 0.92;
                        t.Prey = new() { new("hare", 3), new("gamebird", 2), new("goose", 0.6), new("duck", 1), new("fox", 0.4, true), new("goat", 0.3, true), new("sheep", 0.2, true), new("deer", 0.15, true) }; }),
                    ["seaeagle"] = T(t => { t.BodyKg = 5; t.DailyMeatKg = 0.12; t.HomeRange = 1500; t.DensityPerChunk = 0.0015; t.NearWater = "any"; t.Diet = "fisher"; t.LitterMin = 1; t.LitterMax = 2; t.MaturityDays = 1500; t.LifespanYears = 25; t.AdultSurvival = 0.93;
                        t.Prey = new() { new("fish-saltwater-*", 2), new("fish-freshwater-*", 2), new("duck", 1), new("seabird", 1), new("goose", 0.3) }; }),
                    ["falcon"] = T(t => { t.BodyKg = 0.8; t.Den = DenKind.Ledge; t.Prey = new() { new("dove", 4), new("songbird", 1), new("duck", 1), new("seabird", 0.6), new("bat", 0.3) }; }),
                    ["kite"] = T(t => { t.BodyKg = 1.1; t.Diet = "scavenger"; t.DensityPerChunk = 0.006; t.Prey = new() { new("songbird", 0.5, true), new("hare", 0.3, true) }; }),
                    ["vulture"] = T(t => { t.BodyKg = 8; t.Diet = "scavenger"; t.Predator = false; t.Social = Social.Flock; t.GroupMin = 3; t.GroupMax = 14; t.DensityPerChunk = 0.02; t.Den = DenKind.Colony; t.LitterMin = 1; t.LitterMax = 1; t.MaturityDays = 1500; t.LifespanYears = 30; t.AdultSurvival = 0.93; }),
                    ["osprey"] = T(t => { t.BodyKg = 1.6; t.Diet = "fisher"; t.NearWater = "any"; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(9); t.AwayTo = M(4); t.Prey = new() { new("fish-freshwater-*", 3), new("fish-saltwater-*", 2) }; }),
                };
            }));

            // ---------- Owls ----------
            // Nocturnal hunters of voles and mice (background food) and roosting birds and bats. Barn owls 4-7 eggs, 30 days, out
            // at 8-9 weeks; most owls breed at one year. Tawny owls hold one territory for life.
            list.Add(Plan("owl", "Owl", p =>
            {
                p.Diet = "raptor"; p.Predator = true; p.Social = Social.Pair; p.GroupMin = 2; p.GroupMax = 2; p.Disperses = "both"; p.Activity = Activity.Nocturnal;
                p.DispersalDays = 120; p.DispersalRange = 800; p.BodyKg = 0.5; p.DailyMeatKg = 0.02; p.MaxKillsPerDay = 0.25;
                p.DensityPerChunk = 0.008; p.HomeRange = 400; p.BreedFrom = M(3); p.BreedTo = M(6); p.GestationDays = 36; p.LitterMin = 2;
                p.LitterMax = 5; p.WeaningDays = 80; p.MaturityDays = 300; p.LifespanYears = 8; p.AdultSurvival = 0.7; p.JuvenileSurvival = 0.3;
                p.Den = DenKind.TreeHollow; p.Prey = new() { new("songbird", 2), new("bat", 0.5), new("hare", 0.5, true), new("gamebird", 0.5, true) };
                p.ByType = new()
                {
                    ["barnowl"] = T(t => { t.BodyKg = 0.3; t.LitterMin = 4; t.LitterMax = 7; t.Den = DenKind.Roost; }),
                    ["tawny"] = T(t => { }),
                    ["longeared"] = T(t => { t.BodyKg = 0.3; t.Den = DenKind.TreeNest; t.WinterAggregates = true; t.GroupMax = 2; }),
                    ["snowy"] = T(t => { t.BodyKg = 2; t.Activity = Core.Activity.Cathemeral; t.Den = DenKind.Nest; t.BreedFrom = M(5); t.BreedTo = M(7); t.LitterMin = 3; t.LitterMax = 9; t.Prey = new() { new("hare", 3), new("gamebird-ptarmigan", 3), new("duck", 0.5) }; t.DailyMeatKg = 0.06; }),
                    ["eagleowl"] = T(t => { t.BodyKg = 2.8; t.Den = DenKind.Ledge; t.DailyMeatKg = 0.08; t.HomeRange = 900; t.DensityPerChunk = 0.002; t.LifespanYears = 20; t.AdultSurvival = 0.85; t.MaturityDays = 730;
                        t.Prey = new() { new("hare", 3), new("corvid", 1), new("duck", 1), new("gamebird", 1), new("fox", 0.3, true), new("owl", 0.2) }; }),
                };
            }));

            // ---------- Seabirds ----------
            // Long-lived colony nesters on cliffs and shores, slow to breed: gulls 2-3 eggs, puffins and gannets one, first
            // breeding at 3-5 years, adults ~90% a year. Terns fly pole to pole.
            list.Add(Plan("seabird", "Seabird", p =>
            {
                p.Diet = "fisher"; p.Predator = true; p.DailyMeatKg = 0.04; p.MaxKillsPerDay = 0.2; p.NearWater = "salt";
                p.BodyKg = 1.0; p.GroupMin = 4; p.GroupMax = 20; p.DensityPerChunk = 0.15; p.HomeRange = 500; p.Den = DenKind.Colony;
                p.BreedFrom = M(4.5); p.BreedTo = M(7); p.GestationDays = 32; p.LitterMin = 2; p.LitterMax = 3; p.WeaningDays = 50;
                p.MaturityDays = 1400; p.LifespanYears = 20; p.AdultSurvival = 0.88; p.JuvenileSurvival = 0.55;
                p.Prey = new() { new("fish-saltwater-*", 2), new("fish-reef-*", 1) };
                p.ByType = new()
                {
                    ["gull"] = T(t => { t.Diet = "omnivore"; t.NearWater = "any"; t.Prey = new() { new("fish-saltwater-*", 1), new("fish-freshwater-*", 0.5), new("seabird", 0.4, true), new("duck", 0.3, true) }; }),
                    ["tern"] = T(t => { t.BodyKg = 0.11; t.Migration = Core.Migration.Away; t.MigrationRange = 1; t.AwayFrom = M(8.5); t.AwayTo = M(5); t.GestationDays = 24; t.WeaningDays = 30; t.DailyMeatKg = 0.01; }),
                    ["puffin"] = T(t => { t.BodyKg = 0.45; t.LitterMin = 1; t.LitterMax = 1; t.GestationDays = 42; t.WeaningDays = 42; t.Den = DenKind.Burrow; t.MaturityDays = 1800; t.LifespanYears = 25; t.AdultSurvival = 0.9; }),
                    ["gannet"] = T(t => { t.BodyKg = 3; t.LitterMin = 1; t.LitterMax = 1; t.GestationDays = 46; t.WeaningDays = 90; t.DailyMeatKg = 0.08; t.MaturityDays = 1800; t.LifespanYears = 25; t.AdultSurvival = 0.92; }),
                    ["cormorant"] = T(t => { t.BodyKg = 2.5; t.NearWater = "any"; t.LitterMin = 3; t.LitterMax = 4; t.GestationDays = 33; t.MaturityDays = 1100; t.LifespanYears = 15; t.Prey = new() { new("fish-saltwater-*", 2), new("fish-freshwater-*", 2) }; t.DailyMeatKg = 0.08; }),
                };
            }));

            // ---------- Bats ----------
            // Insect-eaters that roost by day in caves (or hollow trees) and hibernate through the cold. Mating in autumn, the
            // females store the sperm and conceive in spring; one pup (pipistrelles sometimes two) in June, flying at a month.
            // Remarkably long-lived for their size. Fruit bats of the tropics don't hibernate.
            list.Add(Plan("bat", "Bat", p =>
            {
                p.Diet = "insectivore"; p.Activity = Activity.Nocturnal; p.BodyKg = 0.02; p.GroupMin = 4; p.GroupMax = 20;
                p.DensityPerChunk = 0.12; p.HomeRange = 200; p.Den = DenKind.Roost; p.DenFrom = 0; p.DenTo = 0;
                p.Hibernates = true; p.HibernateBelowC = 4; p.BreedFrom = M(4); p.BreedTo = M(6); p.GestationDays = 50;
                p.LitterMin = 1; p.LitterMax = 1; p.WeaningDays = 35; p.MaturityDays = 365; p.LifespanYears = 10; p.AdultSurvival = 0.84; p.JuvenileSurvival = 0.55;
                p.ByType = new()
                {
                    ["pipistrelle"] = T(t => { t.LitterMax = 2; t.BodyKg = 0.006; }),
                    ["noctule"] = T(t => { t.BodyKg = 0.03; t.Migration = Core.Migration.None; }),
                    ["horseshoe"] = T(t => { t.BodyKg = 0.02; t.LifespanYears = 12; t.AdultSurvival = 0.82; }),
                    ["longeared"] = T(t => { t.BodyKg = 0.009; t.GroupMax = 12; }),
                    ["fruitbat"] = T(t => { t.Diet = "omnivore"; t.Hibernates = false; t.BodyKg = 0.5; t.GroupMax = 24; t.BreedFrom = 0; t.BreedTo = 0; t.GestationDays = 120; t.WeaningDays = 90; t.LifespanYears = 15; t.AdultSurvival = 0.85; }),
                };
            }));

            foreach (var p in list) p.Types = new List<string>(p.ByType.Keys);
            return list;
        }
    }
}
