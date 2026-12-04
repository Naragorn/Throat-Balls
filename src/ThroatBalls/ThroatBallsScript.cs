using System;
using System.Globalization;
using ThroatBalls.Logic;
using ThunderRoad;
using UnityEngine;

namespace ThroatBalls
{
    /// <summary>
    /// Entry point. The game's ModManager creates one instance of every ThunderScript subclass in a mod DLL,
    /// calls ScriptLoaded, then Enable; ScriptUpdate runs every frame (after the creatures' own updates).
    ///
    /// A player's hit on an NPC is judged by <see cref="LowBlowClassifier"/>; a throat or groin hit starts or
    /// extends a reaction, the second spot in time makes the combo (<see cref="ReactionController"/>).
    /// </summary>
    public sealed class ThroatBallsScript : ThunderScript
    {
        private readonly ReactionController reactions = new ReactionController();
        private readonly ZoneMarkers markers = new ZoneMarkers();
        private readonly LowBlowSettings hitSettings = new LowBlowSettings();
        private bool hooked;

        public override void ScriptLoaded(ModManager.ModData modData)
        {
            base.ScriptLoaded(modData);
            ModLog.Info("Loaded " + modData.Name + " " + modData.ModVersion + " (folder " + modData.folderName + ")");
            var sounds = new SoundBank();
            reactions.Sounds = sounds;
            try
            {
                sounds.Load(modData.fullPath);
            }
            catch (Exception ex)
            {
                ModLog.Error("Own sounds failed to load: " + ex);
            }
            try
            {
                // ScriptLoaded runs after the game's and the mods' addressable assets are loaded and before the catalog
                // refresh (ModManager.LoadCoroutine), so the audio groups can be loaded by address here.
                sounds.LoadGameClips();
            }
            catch (Exception ex)
            {
                ModLog.Error("Game sounds failed to load, the voice's own lines play: " + ex);
            }
        }

        public override void ScriptEnable()
        {
            Hook(true);
            ModLog.Info("Enabled, listening to EventManager.onCreatureHit");
        }

        public override void ScriptDisable()
        {
            Hook(false);
            reactions.ReleaseAll();
            markers.Clear();
            ModLog.Info("Disabled");
        }

        public override void ScriptUnload()
        {
            Hook(false);
            reactions.ReleaseAll();
            markers.Clear();
        }

        public override void ScriptUpdate()
        {
            try
            {
                reactions.Update(Time.time, Time.deltaTime);
            }
            catch (Exception ex)
            {
                ModLog.Error("Reaction update failed: " + ex);
            }
            try
            {
                markers.Update();
            }
            catch (Exception ex)
            {
                ModLog.Error("Zone markers failed: " + ex);
                markers.Clear();
            }
        }

        private void Hook(bool on)
        {
            if (on == hooked)
            {
                return;
            }
            if (on)
            {
                EventManager.onCreatureHit += OnCreatureHit;
                EventManager.onCreatureKill += OnCreatureKill;
                EventManager.onCreatureDespawn += OnCreatureDespawn;
            }
            else
            {
                EventManager.onCreatureHit -= OnCreatureHit;
                EventManager.onCreatureKill -= OnCreatureKill;
                EventManager.onCreatureDespawn -= OnCreatureDespawn;
            }
            hooked = on;
        }

        // OnEnd: Creature.Damage raises it only for hits that did not kill, after the damage is applied.
        private void OnCreatureHit(Creature creature, CollisionInstance hit, EventTime eventTime)
        {
            if (eventTime != EventTime.OnEnd || !ModOptions.ModEnabled || creature == null || hit == null)
            {
                return;
            }
            try
            {
                Judge(creature, hit);
            }
            catch (Exception ex)
            {
                ModLog.Error("Hit check failed: " + ex);
            }
        }

        private void Judge(Creature creature, CollisionInstance hit)
        {
            var attacker = GameAdapters.Attacker(hit);
            var input = GameAdapters.BuildInput(creature, hit, attacker);
            var ground = GameAdapters.GroundOf(creature, reactions.GettingUpFromOwnDown(creature));
            input.IsDown = GroundRules.IsDown(ground);
            var result = LowBlowClassifier.Classify(input, ModOptions.Fill(hitSettings));
            if (result.Rejection == LowBlowRejection.SelfHit)
            {
                return;
            }
            if (result.Rejection == LowBlowRejection.NotPlayerVsNpc)
            {
                ModLog.Verbose("SKIP | " + GameAdapters.Label(creature) + " | NotPlayerVsNpc");
                return;
            }
            markers.AddHitMarker(hit.contactPoint, result.IsHit);
            if (!result.IsHit)
            {
                ModLog.Verbose("SKIP | " + GameAdapters.Label(creature) + " | " + result.Rejection + Details(input, result) + GroundNote(ground, result) + BodyNote(creature, input, result) + Armor(creature, result));
                if (LowBlowClassifier.CountsAsOtherHit(result.Rejection) && hit.damageStruct.damage > 0f)
                {
                    reactions.OnOtherHit(creature, Time.time);
                }
                return;
            }
            ModLog.Verbose("LOW BLOW | " + GameAdapters.Label(creature) + " | " + result.HitZone + Details(input, result) + GroundNote(ground, result) + BodyNote(creature, input, result) + Armor(creature, result));
            reactions.OnLowBlow(creature, result.HitZone, input.ImpactSpeed, Time.time, result.OnGround);
        }

        /// <summary>Where he was when hit, when not on his feet; "zones on his body" when Hits While Down judged him on the ground.</summary>
        private static string GroundNote(Ground ground, LowBlowResult result)
        {
            if (ground == Ground.Up)
            {
                return string.Empty;
            }
            return " | ground " + ground + (result.OnGround ? ", zones on his body" : string.Empty);
        }

        private static string Details(LowBlowInput input, LowBlowResult result)
        {
            var c = CultureInfo.InvariantCulture;
            return " | " + input.DamageType + (input.IsUnarmed ? " fist/foot" : string.Empty)
                + " | speed " + input.ImpactSpeed.ToString("0.0", c) + " m/s"
                + (float.IsNaN(result.ZoneDistance) ? string.Empty : " | nearest " + result.NearestZone + " " + result.ZoneDistance.ToString("0.000", c) + " m")
                + (float.IsNaN(result.AngleFromFront) ? string.Empty : " | angle " + result.AngleFromFront.ToString("0", c) + " deg")
                + (input.TargetIsMale ? " | male" : " | not male");
        }

        /// <summary>
        /// On the ground, for checking the zones on a lying body (Debug Logging): his body's frame (<see cref="GroundZones"/>)
        /// and the hips bone's own axes it comes from, in the world.
        /// </summary>
        private static string BodyNote(Creature creature, LowBlowInput input, LowBlowResult result)
        {
            if (!ModOptions.DebugLogging || !result.OnGround || !input.HasPelvis)
            {
                return string.Empty;
            }
            var hips = GameAdapters.HipsOf(creature);
            var bone = hips != null ? " | hips bone fwd " + V(hips.transform.forward) + " right " + V(hips.transform.right) + " up " + V(hips.transform.up) : string.Empty;
            if (!GroundZones.TryFrame(new BodyPoints(input.Neck, input.Hips, input.PelvisForward, input.PelvisRight, input.PelvisUp), out var frame))
            {
                return " | no body frame" + bone;
            }
            return " | pelvis front " + V(frame.PelvisFront) + " down " + V(frame.PelvisDown) + " | neck front " + V(frame.NeckFront) + " spine " + V(frame.SpineUp) + bone;
        }

        private static string V(Vector3 v) => V(GameAdapters.ToVec3(v));

        private static string V(Vec3 v)
        {
            var c = CultureInfo.InvariantCulture;
            return v.X.ToString("0.00", c) + "," + v.Y.ToString("0.00", c) + "," + v.Z.ToString("0.00", c);
        }

        /// <summary>What is worn where, once a hit reached the zones (for checking the armor rule in the game).</summary>
        private static string Armor(Creature creature, LowBlowResult result)
        {
            if (!ModOptions.DebugLogging || result.NearestZone == HitZone.None)
            {
                return string.Empty;
            }
            return result.NearestZone == HitZone.Throat
                ? " | neck: " + GameAdapters.DescribeArmor(creature, GameAdapters.NeckOf(creature))
                : " | thigh: " + GameAdapters.DescribeArmor(creature, GameAdapters.ThighOf(creature.ragdoll, RagdollPart.Type.LeftLeg))
                    + " | hips: " + GameAdapters.DescribeArmor(creature, GameAdapters.HipsOf(creature));
        }

        private void OnCreatureKill(Creature creature, Player player, CollisionInstance hit, EventTime eventTime)
        {
            // OnStart comes before the creature's own kill event, where the game's voice module plays the death voice.
            if (eventTime == EventTime.OnStart)
            {
                reactions.OnDying(creature, hit);
            }
            else
            {
                reactions.OnKilled(creature);
            }
        }

        private void OnCreatureDespawn(Creature creature, EventTime eventTime)
        {
            if (eventTime == EventTime.OnStart)
            {
                reactions.OnDespawn(creature);
            }
        }
    }
}
