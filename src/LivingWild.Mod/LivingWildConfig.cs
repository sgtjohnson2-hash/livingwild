using System.Collections.Generic;
using LivingWild.Core;

namespace LivingWild.Mod
{
    public class LivingWildConfig
    {
        public bool Enabled = true;
        /// <summary>Multiplies every species' natural density (carrying capacity). Not a cap: food, cold and predators still decide.</summary>
        public double Abundance = 1.0;
        /// <summary>How full a newly found region is stocked, as a share of what its land holds.</summary>
        public double SeedFill = 0.55;
        /// <summary>Predator hunting efficiency.</summary>
        public double Predation = 1.0;
        /// <summary>Animals made into bodies per second at full headroom (a rate, scaled down by the shared load governor).</summary>
        public double BodiesPerSecond = 12;
        /// <summary>Milliseconds of simulation per second at full headroom (scaled by the shared load governor).</summary>
        public double BudgetMsPerSecond = 10;
        /// <summary>Wild animals the game spawns itself (worldgen, near players, vanilla births, grown babies) join the herds and stop despawning.</summary>
        public bool AdoptGameSpawns = true;
        /// <summary>Dens are dug into soil banks (never sand or gravel, never in land claims). Off = dens are only marked.</summary>
        public bool DigDens = true;
        /// <summary>No body appears or vanishes within this many blocks of a player (so nothing pops in front of anyone).</summary>
        public int NoPopRadius = 40;
        /// <summary>Species keys to leave alone (e.g. "chicken").</summary>
        public List<string> Disabled = new();
        /// <summary>Per-species or per-type changes, key "deer" or "deer-moose". Any field of the species profile.</summary>
        public Dictionary<string, TypeOverride> Overrides = new();
        /// <summary>Birds and bats: share of a flock that has bodies in the world at once (the rest are "out of sight" in the
        /// record but live, breed and die the same). Lower it on a weak server; 1 = every bird.</summary>
        public double FlyerBodyShare = 0.6;
        public bool Debug = false;
    }
}
