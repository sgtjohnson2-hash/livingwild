using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace LivingWild.Mod.Behaviors
{
    /// <summary>
    /// Wings for Living Wild's birds and bats (server side). On the ground the normal AI tasks run (walk, peck, sleep, flee);
    /// this takes over when the bird takes off: startled by a player or a predator, called back to its flock's home or roost,
    /// or simply moving on. In the air it steers with the game's own flying controls (Controls.IsFlying + FlyVector, the same
    /// physics the player's fly mode uses), climbs over what it bumps into, soars and circles if it is a hawk or a gull, and
    /// comes down on open ground, a tree top, or water for ducks. Settings come from the entity's "livingwildFlight" attributes.
    /// A body taken by the Murmur blight is grounded: the blight drives it on foot.
    /// </summary>
    public class EntityBehaviorWildFlight : EntityBehavior
    {
        double speed = 0.025, cruise = 8, fleeRange = 9, flightChancePerMin = 0.5;
        bool soars, landsOnWater, nocturnal;
        string glideAnim = "glide";

        bool flying;
        Vec3d target;
        double flyStarted, nextThink, flyUntil;
        bool circling;
        double circleAng;
        string playing;
        EntityBehaviorTaskAI taskAi;
        readonly Random rng = new();

        public EntityBehaviorWildFlight(Entity entity) : base(entity) { }
        public override string PropertyName() => "livingwild.flight";

        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            base.Initialize(properties, attributes);
            var f = properties.Attributes?["livingwildFlight"];
            if (f != null && f.Exists)
            {
                speed = f["speed"].AsDouble(speed);
                cruise = f["cruise"].AsDouble(cruise);
                fleeRange = f["fleeRange"].AsDouble(fleeRange);
                flightChancePerMin = f["flightChance"].AsDouble(flightChancePerMin);
                soars = f["soars"].AsBool(false);
                landsOnWater = f["landsOnWater"].AsBool(false);
                nocturnal = f["nocturnal"].AsBool(false);
                glideAnim = f["glideAnim"].AsString("glide");
            }
        }

        public override void AfterInitialized(bool onFirstSpawn)
        {
            base.AfterInitialized(onFirstSpawn);
            if (entity.Api.Side != EnumAppSide.Server) return;
            taskAi = entity.GetBehavior<EntityBehaviorTaskAI>();
            if (taskAi != null) taskAi.TaskManager.OnShouldExecuteTask += AllowTask;
        }

        /// <summary>No walking tasks while airborne; the blight's own tasks always run.</summary>
        bool AllowTask(IAiTask task) => !flying || (task?.GetType().FullName ?? "").IndexOf("urmur", StringComparison.Ordinal) >= 0;

        double Now => entity.World.ElapsedMilliseconds / 1000.0;
        EntityControls Ctl => ((EntityAgent)entity).Controls;

        bool Blighted => entity.WatchedAttributes.GetBool("murmur:blighted") || entity.WatchedAttributes.GetBool("murmur:turned");

        public override void OnGameTick(float dt)
        {
            if (entity.Api.Side != EnumAppSide.Server || entity is not EntityAgent) return;
            if (!entity.Alive || Blighted) { if (flying) Land(); return; }
            if (entity.State != EnumEntityState.Active) return;
            if (flying) { Fly(dt); return; }
            if (Now < nextThink) return;
            nextThink = Now + 0.8 + rng.NextDouble() * 0.6;
            Think();
        }

        // ---------------- on the ground ----------------
        void Think()
        {
            var pos = entity.Pos.XYZ;
            // 1. Startled.
            var threat = entity.World.GetNearestEntity(pos, (float)fleeRange, 6, e => e != entity && e.Alive && Threat(e));
            if (threat != null)
            {
                double dx = pos.X - threat.Pos.X, dz = pos.Z - threat.Pos.Z, d = Math.Max(0.5, Math.Sqrt(dx * dx + dz * dz));
                double far = 24 + rng.NextDouble() * 24;
                TakeOff(new Vec3d(pos.X + dx / d * far + (rng.NextDouble() - 0.5) * 10, 0, pos.Z + dz / d * far + (rng.NextDouble() - 0.5) * 10), false);
                return;
            }
            bool resting = Resting();
            // 2. Called home: the flock's place on the record (its roost or nest when resting, else where the flock feeds).
            var anchor = LivingWildSystem.Instance?.AnchorOf(entity, resting);
            if (anchor != null)
            {
                double dx = anchor.X - pos.X, dz = anchor.Z - pos.Z;
                if (dx * dx + dz * dz > (resting ? 6 * 6 : 36 * 36))
                {
                    TakeOff(new Vec3d(anchor.X + (rng.NextDouble() - 0.5) * (resting ? 3 : 16), 0, anchor.Z + (rng.NextDouble() - 0.5) * (resting ? 3 : 16)), false);
                    return;
                }
            }
            if (resting) return;
            // 3. Moving on, or a hawk going up to hunt on the wind.
            if (rng.NextDouble() < flightChancePerMin / 60.0 * 1.1)
            {
                var c = anchor ?? pos;
                double ang = rng.NextDouble() * GameMath.TWOPI, r = 12 + rng.NextDouble() * 30;
                TakeOff(new Vec3d(c.X + Math.Cos(ang) * r, 0, c.Z + Math.Sin(ang) * r), soars && rng.NextDouble() < 0.6);
            }
        }

        bool Threat(Entity e)
        {
            if (e is EntityPlayer ep) return ep.Player?.WorldData?.CurrentGameMode is not (EnumGameMode.Creative or EnumGameMode.Spectator) && !ep.Controls.Sneak;
            string path = e.Code?.Path ?? "";
            if (e.Code?.Domain == "livingwild")
            {
                // Small birds scatter from hawks and owls; hawks fear nothing that flies.
                string me = entity.Code?.Path ?? "";
                bool iAmHunter = me.StartsWith("raptor") || me.StartsWith("owl");
                return !iAmHunter && (path.StartsWith("raptor") || path.StartsWith("owl")) && !path.Contains("vulture");
            }
            return path.StartsWith("wolf") || path.StartsWith("fox") || path.StartsWith("hyena") || path.StartsWith("bear") || path.StartsWith("warg") || path.StartsWith("raccoon");
        }

        bool Resting()
        {
            double h = entity.World.Calendar.HourOfDay;
            return nocturnal ? h >= 7 && h < 18.5 : h >= 20.5 || h < 5;
        }

        // ---------------- in the air ----------------
        void TakeOff(Vec3d to, bool circle)
        {
            flying = true;
            circling = circle;
            circleAng = rng.NextDouble() * GameMath.TWOPI;
            target = to;
            flyStarted = Now;
            flyUntil = Now + (circle ? 30 + rng.NextDouble() * 60 : 45);
            taskAi?.TaskManager.StopTasks();
            Ctl.WalkVector.Set(0, 0, 0);
            Ctl.IsFlying = true;
            Ctl.Gliding = false;
            entity.Pos.Motion.Y = Math.Max(entity.Pos.Motion.Y, 0.12);
            Play("fly");
        }

        void Land()
        {
            flying = false;
            circling = false;
            Ctl.IsFlying = false;
            Ctl.Gliding = false;
            Ctl.FlyVector.Set(0, 0, 0);
            Play(null);
            nextThink = Now + 4 + rng.NextDouble() * 6;
        }

        int GroundY(double x, double z)
        {
            var ba = entity.World.BlockAccessor;
            int y = ba.GetRainMapHeightAt((int)x, (int)z);
            return y <= 0 ? (int)entity.Pos.Y : y;
        }

        bool WaterAt(double x, double y, double z)
        {
            var b = entity.World.BlockAccessor.GetBlock(new BlockPos((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z)), BlockLayersAccess.Fluid);
            return b != null && b.IsLiquid();
        }

        void Fly(float dt)
        {
            var pos = entity.Pos;
            if (circling)
            {
                // Soar in wide rings over the home ground, then come down somewhere in it.
                var c = LivingWildSystem.Instance?.AnchorOf(entity, false) ?? target;
                circleAng += dt * 0.25;
                double r = 14;
                target = new Vec3d(c.X + Math.Cos(circleAng) * r, 0, c.Z + Math.Sin(circleAng) * r);
                if (Now > flyUntil)
                {
                    circling = false;
                    double ang = rng.NextDouble() * GameMath.TWOPI;
                    target = new Vec3d(c.X + Math.Cos(ang) * 10, 0, c.Z + Math.Sin(ang) * 10);
                    flyUntil = Now + 40;
                }
            }
            double dx = target.X - pos.X, dz = target.Z - pos.Z, dist = Math.Sqrt(dx * dx + dz * dz);
            int groundHere = GroundY(pos.X, pos.Z);
            int groundThere = GroundY(target.X, target.Z);
            double wantY;
            bool final = !circling && dist < 10;
            if (final) wantY = groundThere + 0.1;
            else wantY = Math.Max(groundHere, groundThere) + cruise * (circling ? 1.6 : 1);

            double hs = final ? speed * Math.Clamp(dist / 10, 0.35, 1) : speed;
            double vx = dist > 0.01 ? dx / dist * hs : 0, vz = dist > 0.01 ? dz / dist * hs : 0;
            double vy = Math.Clamp((wantY - pos.Y) * 0.012, -speed * 0.9, speed * 0.9);
            if (entity.CollidedHorizontally) vy = speed;
            Ctl.IsFlying = true;
            Ctl.FlyVector.Set(vx, vy, vz);
            if (dist > 0.3) pos.Yaw = (float)Math.Atan2(dx, dz);
            Play(soars && !final && Math.Abs(vy) < speed * 0.3 ? glideAnim : "fly");

            bool arrived = final && dist < 1.5 && pos.Y - groundThere < 1.3;
            bool timeUp = Now > flyUntil && !circling;
            if (arrived || (timeUp && entity.OnGround))
            {
                if (!landsOnWater && WaterAt(pos.X, groundThere, pos.Z))
                {
                    // Nowhere dry to stand: look a little further on.
                    double ang = rng.NextDouble() * GameMath.TWOPI;
                    target = new Vec3d(pos.X + Math.Cos(ang) * 16, 0, pos.Z + Math.Sin(ang) * 16);
                    if (Now - flyStarted > 120) Land();
                    return;
                }
                Land();
                return;
            }
            if (timeUp) target = new Vec3d(pos.X, 0, pos.Z); // come down where we are
        }

        void Play(string code)
        {
            if (playing == code) return;
            if (playing != null) entity.AnimManager?.StopAnimation(playing);
            playing = code;
            if (code == null) return;
            entity.AnimManager?.StartAnimation(new AnimationMetaData { Code = code, Animation = code, Weight = 10, BlendMode = EnumAnimationBlendMode.Average, SupressDefaultAnimation = true }.Init());
        }

        public override void OnEntityReceiveDamage(DamageSource damageSource, ref float damage)
        {
            base.OnEntityReceiveDamage(damageSource, ref damage);
            if (entity.Api.Side != EnumAppSide.Server || flying || !entity.Alive || Blighted) return;
            var src = damageSource?.GetCauseEntity() ?? damageSource?.SourceEntity;
            var p = entity.Pos.XYZ;
            double ang = src != null ? Math.Atan2(p.Z - src.Pos.Z, p.X - src.Pos.X) : rng.NextDouble() * GameMath.TWOPI;
            TakeOff(new Vec3d(p.X + Math.Cos(ang) * 30, 0, p.Z + Math.Sin(ang) * 30), false);
        }

        public override void OnEntityDespawn(EntityDespawnData despawn)
        {
            if (taskAi != null) taskAi.TaskManager.OnShouldExecuteTask -= AllowTask;
            base.OnEntityDespawn(despawn);
        }
    }
}
