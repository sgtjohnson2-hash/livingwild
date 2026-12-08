using System;
using System.Collections.Generic;

namespace LivingWild.Core
{
    /// <summary>How a species lives together. Drives who breeds, who leaves home and how groups split.</summary>
    public enum Social
    {
        /// <summary>Lives alone; mothers keep their young until they are weaned (bears, moose, raccoons, hares).</summary>
        Solitary,
        /// <summary>A bonded pair holds a territory and raises one litter a year (foxes).</summary>
        Pair,
        /// <summary>A breeding pair and its grown offspring; only the pair breeds; young leave at 1-3 years (wolves, wargs).</summary>
        Pack,
        /// <summary>Females and young live in a group led by a matriarch; every female breeds; males leave (hyenas).</summary>
        Clan,
        /// <summary>Females with young in a band; adult males live apart and join only to mate (deer, sheep, goats, gazelles, pigs).</summary>
        Herd,
        /// <summary>One male keeps a group of females (junglefowl, wild horses).</summary>
        Harem,
        /// <summary>A shoal of fish: no lasting bonds, no parental care, fry left to fend for themselves.</summary>
        Shoal,
        /// <summary>Birds and bats: a flock that holds together most of the year; in the breeding season pairs nest (alone or in a
        /// colony) and the young join the flock when they fledge. Flocks split when they grow big; no one is driven out.</summary>
        Flock,
    }

    public enum Migration
    {
        None,
        /// <summary>Summer on the heights, winter down in the valleys (elk, ibex, bighorn, takin, huemul).</summary>
        Altitudinal,
        /// <summary>Long seasonal treks between a colder summer range and a warmer, more wooded winter range (caribou).</summary>
        Seasonal,
        /// <summary>Wanders after the rains, wherever the grass is greenest (gazelles).</summary>
        Nomadic,
        /// <summary>Predators that follow their main prey when it moves away (tundra wolves).</summary>
        FollowPrey,
        /// <summary>Fish that travel to spawning grounds in season: upstream in rivers, or from the sea into fresh water (salmon, sturgeon).</summary>
        Spawning,
        /// <summary>Long-distance migrants (swallows, warblers, storks, most ducks and geese of the north): they leave the land in
        /// autumn for wintering grounds beyond the known world and come back in spring. Away, they are only a record.</summary>
        Away,
    }

    public enum DenKind
    {
        None,
        /// <summary>A small earth dug into a bank (foxes).</summary>
        Burrow,
        /// <summary>A larger den dug into a slope, near water if possible (wolves, wargs).</summary>
        Den,
        /// <summary>A cave or deep overhang, or a den dug into a hillside if there is none (bears).</summary>
        Cave,
        /// <summary>The foot of a big tree (raccoons).</summary>
        TreeHollow,
        /// <summary>A ground nest under thick cover (junglefowl, a sow's farrowing nest).</summary>
        Nest,
        /// <summary>A sheltered bedding place under trees (deer).</summary>
        Bed,
        /// <summary>A high, steep ledge out of reach of wolves (goats, wild sheep).</summary>
        Ledge,
        /// <summary>A shallow scrape in long grass (hares).</summary>
        Form,
        /// <summary>A communal den with several entrances (hyenas, warthogs).</summary>
        Communal,
        /// <summary>A cup of twigs high in a tree crown (songbirds, crows, doves, hawks, eagles, herons).</summary>
        TreeNest,
        /// <summary>A crowded nesting colony on cliffs or open shore (gulls, terns, puffins, gannets, cormorants).</summary>
        Colony,
        /// <summary>A roost in a cave or deep overhang (bats; owls take a tree hollow if there is no cave). Used all year.</summary>
        Roost,
    }

    public enum Activity { Diurnal, Nocturnal, Crepuscular, Cathemeral }

    /// <summary>A prey preference: species key (or "key-type") and how much the predator likes it.</summary>
    public class PreyPref
    {
        public string Prey;
        public double Weight = 1;
        /// <summary>Only the young are taken (bears on fawns and calves, foxes on lambs).</summary>
        public bool YoungOnly;
        public PreyPref() { }
        public PreyPref(string prey, double weight, bool youngOnly = false) { Prey = prey; Weight = weight; YoungOnly = youngOnly; }
    }

    /// <summary>
    /// One species' way of life. Timings are in REAL days and fractions of the year (0 = 1 January, northern hemisphere;
    /// the mod shifts by half a year south of the equator) and are scaled onto the game calendar, so a whitetail doe in rut in
    /// November drops her fawn in June whatever the server's days-per-month. Sources: standard natural-history references
    /// (body mass, litter, gestation, season, group size, lifespan, diet) as summarised in docs/ecology.md.
    /// </summary>
    public class SpeciesProfile
    {
        public string Key;
        public string Name;
        /// <summary>Entity code templates. {type} {sex} are filled in. Domain "game" unless given.</summary>
        public string AdultCode;
        public string BabyCode;
        /// <summary>Optional half-grown stage (chicken poults). Used between BabyBodyDays and JuvenileBodyDays.</summary>
        public string JuvenileCode;
        public double JuvenileBodyDays;
        /// <summary>Optional old stage (old boars). Used after ElderYears.</summary>
        public string ElderCode;
        public double ElderYears;
        public string FemaleWord = "female";
        public string MaleWord = "male";
        /// <summary>False where the baby code has no sex (chicken-baby, feverstone foals): the mod picks the sex when it grows.</summary>
        public bool BabyHasSex = true;
        /// <summary>Types to use; empty = every type the game has for AdultCode.</summary>
        public List<string> Types = new();

        public Social Social;
        public int GroupMin = 1, GroupMax = 1;
        public string Diet = "grazer";
        public bool Predator;
        public double BodyKg = 50;
        /// <summary>Adults per 32x32 chunk in ideal habitat with Abundance 1 (game-scaled, ratios kept close to nature).</summary>
        public double DensityPerChunk = 0.05;
        /// <summary>Home range radius in blocks.</summary>
        public double HomeRange = 128;

        /// <summary>Mating window as year fractions (wraps over new year). Equal values = breeds all year.</summary>
        public double BreedFrom, BreedTo;
        public double GestationDays = 150;
        public int LitterMin = 1, LitterMax = 1;
        public int LittersPerYear = 1;
        /// <summary>Days the young depend on the mother (she won't conceive again while they do, for species that wait).</summary>
        public double WeaningDays = 120;
        public bool WaitsForYoung = false;
        public double MaturityDays = 365;
        public double LifespanYears = 10;
        /// <summary>Yearly survival of a healthy adult before predators, hunger and cold.</summary>
        public double AdultSurvival = 0.9;
        /// <summary>First-year survival before predators, hunger and cold.</summary>
        public double JuvenileSurvival = 0.7;

        public Migration Migration;
        public double MigrationRange = 0;
        public DenKind Den;
        /// <summary>Den is used only in these year fractions (pupping, hibernation). Equal = all year.</summary>
        public double DenFrom, DenTo;
        public bool Hibernates;
        public double HibernateBelowC = -2;
        public bool WinterAggregates;
        public Activity Activity = Activity.Crepuscular;

        public List<PreyPref> Prey = new();
        public double DailyMeatKg;
        /// <summary>Kills per day when prey is everywhere (caps the functional response).</summary>
        public double MaxKillsPerDay = 0.5;
        /// <summary>"m", "f" or "both": who leaves home on reaching DispersalDays.</summary>
        public string Disperses = "m";
        public double DispersalDays = 365;
        public double DispersalRange = 300;

        /// <summary>Fish: "fresh" (rivers and lakes), "salt" (sea) or "reef" (coral). Null for land animals.</summary>
        public string Water;
        /// <summary>Lives in the sea, spawns in fresh water (salmon, sturgeon).</summary>
        public bool Anadromous;
        /// <summary>Breeds once and dies (Pacific salmon).</summary>
        public bool Semelparous;
        public bool Aquatic => Water != null;

        /// <summary>Birds and bats: has wings, gets the flight behaviour, lays eggs (birds) in a nest.</summary>
        public bool Flies;
        /// <summary>Lays eggs: GestationDays is laying plus incubation, LitterMin/Max the clutch, WeaningDays the time to fledging.</summary>
        public bool LaysEggs;
        /// <summary>Migration.Away: year fractions when the flock leaves and when it is back.</summary>
        public double AwayFrom, AwayTo;
        /// <summary>Waterbirds: lives by "fresh" water, the "salt" sea, or "any" water. Land with none of it doesn't suit.</summary>
        public string NearWater;

        /// <summary>Per-type changes (moose is a deer type but solitary, caribou migrate...).</summary>
        public Dictionary<string, TypeOverride> ByType = new();

        /// <summary>Server owner's per-type changes, applied after ByType.</summary>
        public Dictionary<string, TypeOverride> UserByType = new();

        [Newtonsoft.Json.JsonIgnore] Dictionary<string, SpeciesProfile> forCache;

        public SpeciesProfile For(string type)
        {
            if (type == null) return this;
            forCache ??= new();
            if (forCache.TryGetValue(type, out var cached)) return cached;
            bool a = ByType != null && ByType.ContainsKey(type), b = UserByType != null && UserByType.ContainsKey(type);
            var p = this;
            if (a || b)
            {
                p = (SpeciesProfile)MemberwiseClone();
                p.forCache = null;
                if (a) ByType[type].Apply(p);
                if (b) UserByType[type].Apply(p);
            }
            forCache[type] = p;
            return p;
        }

        public bool InBreedingWindow(double yearFrac) => InWindow(yearFrac, BreedFrom, BreedTo);
        public bool InDenWindow(double yearFrac) => Den != DenKind.None && InWindow(yearFrac, DenFrom, DenTo);

        public static bool InWindow(double t, double from, double to)
        {
            if (Math.Abs(from - to) < 1e-9) return true;
            t -= Math.Floor(t);
            return from < to ? t >= from && t < to : t >= from || t < to;
        }

        public static double WindowLength(double from, double to)
        {
            if (Math.Abs(from - to) < 1e-9) return 1;
            return from < to ? to - from : 1 - from + to;
        }
    }

    /// <summary>Nullable fields copied over a profile for one type.</summary>
    public class TypeOverride
    {
        public Social? Social;
        public int? GroupMin, GroupMax;
        public string Diet;
        public double? AdultSurvival, JuvenileSurvival, BodyKg, DensityPerChunk, HomeRange, BreedFrom, BreedTo, GestationDays, WeaningDays, MaturityDays, LifespanYears;
        public int? LitterMin, LitterMax, LittersPerYear;
        public Migration? Migration;
        public double? MigrationRange;
        public DenKind? Den;
        public double? DenFrom, DenTo;
        public bool? Hibernates, WinterAggregates, WaitsForYoung, Anadromous, Semelparous, Predator;
        public string NearWater;
        public double? DailyMeatKg, MaxKillsPerDay, AwayFrom, AwayTo;
        public List<PreyPref> Prey;
        public Activity? Activity;

        public void Apply(SpeciesProfile p)
        {
            if (Social != null) p.Social = Social.Value;
            if (GroupMin != null) p.GroupMin = GroupMin.Value;
            if (GroupMax != null) p.GroupMax = GroupMax.Value;
            if (Diet != null) p.Diet = Diet;
            if (BodyKg != null) p.BodyKg = BodyKg.Value;
            if (AdultSurvival != null) p.AdultSurvival = AdultSurvival.Value;
            if (JuvenileSurvival != null) p.JuvenileSurvival = JuvenileSurvival.Value;
            if (DensityPerChunk != null) p.DensityPerChunk = DensityPerChunk.Value;
            if (HomeRange != null) p.HomeRange = HomeRange.Value;
            if (BreedFrom != null) p.BreedFrom = BreedFrom.Value;
            if (BreedTo != null) p.BreedTo = BreedTo.Value;
            if (GestationDays != null) p.GestationDays = GestationDays.Value;
            if (WeaningDays != null) p.WeaningDays = WeaningDays.Value;
            if (MaturityDays != null) p.MaturityDays = MaturityDays.Value;
            if (LifespanYears != null) p.LifespanYears = LifespanYears.Value;
            if (LitterMin != null) p.LitterMin = LitterMin.Value;
            if (LitterMax != null) p.LitterMax = LitterMax.Value;
            if (LittersPerYear != null) p.LittersPerYear = LittersPerYear.Value;
            if (Migration != null) p.Migration = Migration.Value;
            if (MigrationRange != null) p.MigrationRange = MigrationRange.Value;
            if (Den != null) p.Den = Den.Value;
            if (DenFrom != null) p.DenFrom = DenFrom.Value;
            if (DenTo != null) p.DenTo = DenTo.Value;
            if (Hibernates != null) p.Hibernates = Hibernates.Value;
            if (WinterAggregates != null) p.WinterAggregates = WinterAggregates.Value;
            if (WaitsForYoung != null) p.WaitsForYoung = WaitsForYoung.Value;
            if (Anadromous != null) p.Anadromous = Anadromous.Value;
            if (Semelparous != null) p.Semelparous = Semelparous.Value;
            if (DailyMeatKg != null) p.DailyMeatKg = DailyMeatKg.Value;
            if (MaxKillsPerDay != null) p.MaxKillsPerDay = MaxKillsPerDay.Value;
            if (Prey != null) p.Prey = Prey;
            if (Activity != null) p.Activity = Activity.Value;
            if (AwayFrom != null) p.AwayFrom = AwayFrom.Value;
            if (Predator != null) p.Predator = Predator.Value;
            if (NearWater != null) p.NearWater = NearWater;
            if (AwayTo != null) p.AwayTo = AwayTo.Value;
        }
    }
}
