using System;
using System.Collections.Generic;
using LivingWild.Core;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace LivingWild.Mod.Systems
{
    /// <summary>
    /// The bridge to The Murmur (soft dependency: nothing happens without it). Reads the hearts' reach from ObjectCache
    /// "murmur.territories" (Func returning a List of double[] {x, y, z, radius, dim}) once a minute so animals on paper take
    /// in the blight there; hands the record's infection to bodies with "murmur.addInfection" (Action of Entity, float) and
    /// reads it back from the body's watched "murmur:infection". A body Murmur has turned (murmur:blighted or murmur:turned)
    /// leaves its herd: it is an infested version of itself now, Murmur's creature, and the record lets it go.
    /// </summary>
    public class Blight
    {
        readonly ICoreServerAPI sapi;
        readonly LivingWildSystem mod;
        List<double[]> hearts = new();
        double nextRead;
        public int Pushed, Turned;
        public bool Present { get; private set; }

        public Blight(ICoreServerAPI api, LivingWildSystem mod) { sapi = api; this.mod = mod; }

        double Now => sapi.World.ElapsedMilliseconds / 1000.0;

        public void Tick()
        {
            if (Now < nextRead) return;
            nextRead = Now + 60;
            hearts = new();
            Present = false;
            if (!sapi.ObjectCache.TryGetValue("murmur.territories", out var o) || o is not Delegate d) { mod.Eco.BlightAt = null; return; }
            try
            {
                if (d.DynamicInvoke() is System.Collections.IEnumerable list)
                    foreach (var item in list) if (item is double[] a && a.Length >= 4 && (a.Length < 5 || a[4] == 0)) hearts.Add(a);
                Present = true;
            }
            catch (Exception e) { sapi.Logger.Warning("[livingwild] murmur.territories failed: {0}", e.Message); }
            mod.Eco.BlightAt = hearts.Count == 0 ? null : At;
        }

        /// <summary>1 inside a heart's reach, fading to 0 at half as far again beyond it.</summary>
        public double At(double x, double z)
        {
            double best = 0;
            foreach (var h in hearts)
            {
                double r = Math.Max(8, h[3]), d = Math.Sqrt((h[0] - x) * (h[0] - x) + (h[2] - z) * (h[2] - z));
                double v = d <= r ? 1 : d < r * 1.5 ? (r * 1.5 - d) / (r * 0.5) : 0;
                if (v > best) best = v;
            }
            return best;
        }

        public static double BodyInfection(Entity e)
        {
            var a = e.WatchedAttributes?["murmur:infection"];
            if (a == null) return 0;
            try { return Convert.ToDouble(a.GetValue()); } catch { return 0; }
        }

        public static bool IsTurned(Entity e) => e.WatchedAttributes.GetBool("murmur:blighted") || e.WatchedAttributes.GetBool("murmur:turned");

        /// <summary>Keeps a loaded body and its record in step. Returns true when the body has risen and left the herd.</summary>
        public bool Sync(Entity e, Herd h, Member m)
        {
            if (IsTurned(e))
            {
                Turned++;
                e.Attributes.RemoveAttribute(Bodies.AttrHerd);
                e.Attributes.RemoveAttribute(Bodies.AttrMember);
                if (e is EntityAgent ag) ag.HerdId = 0;
                m.EntityId = 0;
                mod.Eco.TakeByBlight(h, m, sapi.World.Calendar.TotalDays);
                return true;
            }
            double b = BodyInfection(e);
            double want = m.Taken ? 1 : m.Blight;
            if (want > b + 0.05)
            {
                double pushed = e.Attributes.GetDouble("livingwildBlightPushed", 0);
                if (pushed > 0 && Now - pushed < 60) return false;
                // Pushed before and the body still shows nothing: Murmur's immunity list said no.
                if (pushed > 0 && b <= 0.01) { m.Taken = false; m.Blight = 0; return false; }
                if (Push(e, (float)(want - b))) e.Attributes.SetDouble("livingwildBlightPushed", Now);
                return false;
            }
            m.Blight = b;
            return false;
        }

        bool Push(Entity e, float amount)
        {
            if (!sapi.ObjectCache.TryGetValue("murmur.addInfection", out var o)) return false;
            try
            {
                if (o is Action<Entity, float> act) act(e, amount);
                else if (o is Delegate d) d.DynamicInvoke(e, amount);
                else return false;
                Pushed++;
                return true;
            }
            catch (Exception ex) { sapi.Logger.Warning("[livingwild] murmur.addInfection failed: {0}", ex.Message); return false; }
        }
    }
}
