using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace LivingWild.Mod.Client
{
    /// <summary>
    /// Client side, optional: gives the bear cubs cub proportions. The cub entity reuses the game's own bear model (nothing
    /// of the game's is copied into this mod); here, on a private copy of that model, the head is made bigger, the snout
    /// shorter and the ears rounder and larger. Without this mod on the client the cubs are still there, as small bears.
    /// </summary>
    public class BearCubLook : ModSystem
    {
        public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

        public override void StartClientSide(ICoreClientAPI capi)
        {
            capi.Event.LevelFinalize += () =>
            {
                int done = 0;
                foreach (var et in capi.World.EntityTypes)
                {
                    if (et?.Code?.Domain != "livingwild" || et.Attributes?["livingwildCub"].AsBool() != true || et.Client == null) continue;
                    try
                    {
                        if (et.Client.LoadedShape != null) { et.Client.LoadedShape = Cubify(et.Client.LoadedShape); done++; }
                        if (et.Client.LoadedAlternateShapes != null)
                            for (int i = 0; i < et.Client.LoadedAlternateShapes.Length; i++)
                                if (et.Client.LoadedAlternateShapes[i] != null) et.Client.LoadedAlternateShapes[i] = Cubify(et.Client.LoadedAlternateShapes[i]);
                    }
                    catch (Exception e) { capi.Logger.Warning("[livingwild] couldn't reshape {0}: {1}", et.Code, e.Message); }
                }
                if (done > 0) capi.Logger.Notification("[livingwild] bear cub look applied to {0} types", done);
            };
        }

        static Shape Cubify(Shape original)
        {
            var s = original.Clone(); // never touch the adult bear's model
            Walk(s.Elements, el =>
            {
                string n = el.Name ?? "";
                if (n == "head") Scale(el, 1.35);
                else if (n == "mouth") { el.ScaleZ *= 0.75; el.ScaleY *= 0.9; }
                else if (n == "neck") Scale(el, 1.05);
                else if (n.EndsWith(" ear") || n.EndsWith("ear") && n.Length <= 5) Scale(el, 1.3);
                else if (n.Contains("claw") || n.StartsWith("Fang") || n.Contains("Teeth")) Scale(el, 0.6);
            });
            return s;
        }

        static void Walk(ShapeElement[] els, Action<ShapeElement> f)
        {
            if (els == null) return;
            foreach (var e in els) { f(e); Walk(e.Children, f); }
        }

        static void Scale(ShapeElement el, double f) { el.ScaleX *= f; el.ScaleY *= f; el.ScaleZ *= f; }
    }
}
