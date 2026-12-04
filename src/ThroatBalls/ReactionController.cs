using System.Collections.Generic;
using ThroatBalls.Logic;
using ThunderRoad;

namespace ThroatBalls
{
    /// <summary>
    /// Runs every NPC's reaction: a counted hit goes through <see cref="ReactionRules"/>, every frame the body follows
    /// <see cref="BodyPose"/> and <see cref="HandRules"/>, and the end lets go of exactly what was changed
    /// (<see cref="ReactionBody"/>). Nothing switches in one frame: the pose starts where the body is, and after the end
    /// the body eases back before the NPC is forgotten (flicker scan 2026-11-30).
    /// Per frame it only touches NPCs that react, let go, or wait for a second hit; nothing is allocated.
    /// </summary>
    internal sealed class ReactionController
    {
        private readonly Dictionary<int, Reaction> reactions = new Dictionary<int, Reaction>();
        private readonly List<int> done = new List<int>();
        private readonly ReactionSettings reactionSettings = new ReactionSettings();
        private readonly PoseSettings poseSettings = new PoseSettings();
        private readonly LowBlowSettings zoneSettings = new LowBlowSettings();

        // [0, 1), so a 100 % chance always hits (UnityEngine.Random.value can return 1).
        private readonly System.Random dice = new System.Random();

        /// <summary>The player's own sound files and the game clips; null: the voice's own lines only.</summary>
        public SoundBank Sounds { get; set; }

        public int Count => reactions.Count;

        public bool IsReacting(Creature creature)
        {
            return creature != null && reactions.TryGetValue(creature.GetInstanceID(), out var r) && r.State.IsActive;
        }

        /// <summary>This mod's get-up after its own Down runs on him: he is getting up, not down (<see cref="GroundRules"/>).</summary>
        public bool GettingUpFromOwnDown(Creature creature)
        {
            return creature != null && reactions.TryGetValue(creature.GetInstanceID(), out var r)
                && !r.State.IsActive && !r.BodySettled && r.EndedKind == ReactionKind.Down;
        }

        /// <param name="onGround">Judged on the ground with Hits While Down (<see cref="LowBlowResult.OnGround"/>).</param>
        public void OnLowBlow(Creature creature, HitZone zone, float impactSpeed, float now, bool onGround = false)
        {
            var id = creature.GetInstanceID();
            if (!reactions.TryGetValue(id, out var r))
            {
                r = new Reaction(creature);
                reactions[id] = r;
            }
            var before = r.State.Kind;
            var rolls = new ReactionRolls((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble());
            var step = ReactionRules.OnHit(r.State, zone, now, ModOptions.Fill(reactionSettings), rolls, onGround);
            r.State = step.Next;
            r.HitSpeed = impactSpeed;
            switch (step.Action)
            {
                case ReactionAction.Start:
                    Begin(r, now, before, string.Empty);
                    break;
                case ReactionAction.StartCombo:
                    Begin(r, now, before, " (both hits, roll " + F2(rolls.Combo) + " < " + Percent(reactionSettings.ComboKnockdownChance) + ")");
                    break;
                case ReactionAction.StartGroinDown:
                    Begin(r, now, before, " (groin, roll " + F2(rolls.Knockdown) + " < " + Percent(reactionSettings.GroinKnockdownChance) + ")");
                    break;
                case ReactionAction.Extend:
                    // The same spot again: the bend starts over from where he is (he may be straightening up already).
                    r.Pose.Again(now, creature.GetAnimatorHeightRatio(), ReactionBody.ReadInjured(creature));
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + r.State.Kind + " longer, until +" + F(r.State.Until - now) + " s");
                    break;
                case ReactionAction.Shrugged:
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + zone + " hit shrugged off (roll " + F2(rolls.Reaction) + ", chance "
                        + Percent(zone == HitZone.Throat ? reactionSettings.ThroatReactionChance : reactionSettings.GroinReactionChance) + ")");
                    break;
                case ReactionAction.SameBlow:
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + zone + " contact of the same blow, not counted again");
                    break;
                case ReactionAction.IgnoredWhileDown:
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + zone + " hit ignored, he is down");
                    break;
                case ReactionAction.StartKeptDown:
                    BeginKeptDown(r, zone, now);
                    break;
                case ReactionAction.KeptDown:
                    StayDown(r, zone, now);
                    break;
            }
        }

        /// <summary>
        /// A man down from something else, hit on the throat or groin (Hits While Down): the zone's first sound, and the
        /// game's stand-up held off for Stay Down Time. His brain, pose, hands and weapons stay as they are, so a ragdoll
        /// lies as the game lets it and a crawler (Heel of Achilles) crawls on; nothing of his body changes in a frame.
        /// </summary>
        private void BeginKeptDown(Reaction r, HitZone zone, float now)
        {
            var creature = r.Creature;
            r.Generation++;
            r.EndedKind = ReactionKind.None;
            r.LastSoundLength = PoseRules.UnknownChokeLength;
            r.VoiceAt = -1f;
            r.Chokes = 1;
            r.LastGroanAt = now;
            // The game's physics toggle must not switch a man lying in his animation to NoPhysic (which stands him up).
            ReactionBody.HoldPhysics(r, wanted: true);
            ReactionBody.KeepDown(r, this);
            if (ModOptions.Sounds)
            {
                Voice(r, KindOf(zone), repeat: false, now);
            }
            var ragdoll = creature.ragdoll;
            ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | KeptDown start (" + zone.ToString().ToLowerInvariant() + " hit on the ground, ragdoll "
                + (ragdoll != null ? ragdoll.state.ToString() : "none") + ", height " + F2(creature.GetAnimatorHeightRatio()) + ") | " + F(r.State.Until - now) + " s");
        }

        /// <summary>
        /// A hit while he is down already (his own Down, or kept down): he stays down at least Stay Down Time from now and
        /// the zone's first sound plays. His own Down eases back to lying from where he is if he was getting up already.
        /// </summary>
        private void StayDown(Reaction r, HitZone zone, float now)
        {
            var creature = r.Creature;
            if (r.State.Kind == ReactionKind.Down)
            {
                r.Pose.StayDown(now, creature.GetAnimatorHeightRatio(), ReactionBody.ReadInjured(creature), ModOptions.Fill(poseSettings));
            }
            r.LastGroanAt = now;
            if (ModOptions.Sounds)
            {
                Voice(r, KindOf(zone), repeat: false, now);
            }
            ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + r.State.Kind + " longer (" + zone.ToString().ToLowerInvariant()
                + " hit while down), until +" + F(r.State.Until - now) + " s");
        }

        private static ReactionKind KindOf(HitZone zone) => zone == HitZone.Throat ? ReactionKind.Throat : ReactionKind.Groin;

        /// <summary>Another hit of the player on him, not a counted low blow: ends the reaction or gets him up (Next Hit Ends Reaction).</summary>
        public void OnOtherHit(Creature creature, float now)
        {
            if (!reactions.TryGetValue(creature.GetInstanceID(), out var r) || !r.State.IsActive)
            {
                return;
            }
            var kind = r.State.Kind;
            var step = ReactionRules.OnOtherHit(r.State, now, ModOptions.NextHitEnds, ModOptions.GetUpTime, ModOptions.GracePeriod);
            r.State = step.Next;
            if (step.Action == ReactionAction.Grace)
            {
                ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + kind + ": hit again " + F(now - r.State.StartedAt) + " s after the start, inside the Grace Period, stays stunned");
            }
            else if (step.Action == ReactionAction.Interrupted)
            {
                End(r, kind, "hit again", now, interrupted: true);
            }
            else if (step.Action == ReactionAction.GettingUp)
            {
                ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | Down: hit again, he gets up, +" + F(r.State.Until - now) + " s");
            }
        }

        /// <summary>
        /// He is being killed (EventManager.onCreatureKill OnStart, before the creature's own kill event): the brain no
        /// longer counts as unconscious, so the game's voice module plays its death voice (it refuses while unconscious).
        /// The log names the killing hit, which the hit check never sees (<see cref="DeathNote"/>).
        /// </summary>
        public void OnDying(Creature creature, CollisionInstance hit)
        {
            if (creature == null || !reactions.TryGetValue(creature.GetInstanceID(), out var r))
            {
                return;
            }
            if (ModOptions.DebugLogging)
            {
                ModLog.Info("DIED | " + GameAdapters.Label(creature) + " | " + DescribeDeath(creature, r.State.IsActive ? r.State.Kind : ReactionKind.None, hit));
            }
            if (creature.brain != null && r.BrainOff && creature.brain.isUnconscious)
            {
                creature.brain.isUnconscious = false;
                ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | dying while he reacts: voice freed for the death sound");
            }
        }

        private static string DescribeDeath(Creature creature, ReactionKind during, CollisionInstance hit)
        {
            if (hit == null)
            {
                return DeathNote.Describe(during, KillSource.NoHit, string.Empty, 0f, creature.currentHealth, 0f);
            }
            var attacker = GameAdapters.Attacker(hit);
            var source = attacker == null ? KillSource.Nothing : attacker.isPlayer ? KillSource.Player : KillSource.OtherCreature;
            return DeathNote.Describe(during, source, hit.damageStruct.damageType.ToString(), hit.damageStruct.damage, creature.currentHealth, hit.impactVelocity.magnitude);
        }

        public void Update(float now, float dt)
        {
            if (reactions.Count == 0)
            {
                return;
            }
            var enabled = ModOptions.ModEnabled;
            ModOptions.Fill(reactionSettings);
            ModOptions.Fill(poseSettings);
            ModOptions.Fill(zoneSettings);
            done.Clear();
            foreach (var pair in reactions)
            {
                bool keep;
                try
                {
                    keep = Tick(pair.Value, now, dt, enabled);
                }
                catch (System.Exception ex)
                {
                    // One NPC failing must not stop the others from ending (state-change audit 2026-11-28, finding 1).
                    ModLog.Error("Reaction #" + pair.Key + " failed and is undone: " + ex);
                    try
                    {
                        Undo(pair.Value, "error", wake: true);
                    }
                    catch (System.Exception undoFailed)
                    {
                        ModLog.Error("Reaction #" + pair.Key + " could not be undone: " + undoFailed);
                    }
                    keep = false;
                }
                if (!keep)
                {
                    done.Add(pair.Key);
                }
            }
            foreach (var id in done)
            {
                SoundBank.Release(reactions[id]);
                reactions.Remove(id);
            }
        }

        /// <summary>One NPC, one frame. False when there is nothing left to keep.</summary>
        private bool Tick(Reaction r, float now, float dt, bool enabled)
        {
            var creature = r.Creature;
            if (creature == null || creature.isKilled)
            {
                Undo(r, creature != null ? "died" : "gone", wake: false);
                return false;
            }
            var step = ReactionRules.OnTick(r.State, now, enabled, ModOptions.HitsWhileDown);
            if (step.Action == ReactionAction.End)
            {
                var kind = r.State.Kind;
                r.State = step.Next;
                End(r, kind, enabled ? "time up" : "mod turned off", now, interrupted: false);
            }
            if (r.State.IsActive)
            {
                Hold(r, now, dt);
            }
            else if (!r.BodySettled)
            {
                // After the end: what the curve had not brought back yet eases back (hit again, mod turned off).
                ReactionBody.ApplyPose(r, r.Pose.Step(now, 0f, creature.GetAnimatorHeightRatio(), ReactionBody.ReadInjured(creature), poseSettings));
                ReactionBody.StepHands(r, BodyTarget.None, wanted: false, now, dt, zoneSettings, atStart: false);
            }
            ReactionBody.HoldPhysics(r, PhysicsHold.Wanted(r.State.IsActive, r.BodySettled));
            PoseTracer.Frame(r, now, dt);
            return r.State.IsActive || !r.BodySettled || !ReactionRules.Forgettable(r.State, now, reactionSettings);
        }

        /// <summary>The body each frame while it reacts.</summary>
        private void Hold(Reaction r, float now, float dt)
        {
            var kind = r.State.Kind;
            var remaining = r.State.Until - now;
            var creature = r.Creature;
            if (kind == ReactionKind.KeptDown)
            {
                HoldKeptDown(r, now);
                return;
            }
            if (kind == ReactionKind.Down && poseSettings.FallStyle == FallStyle.Ragdoll && PoseRules.IsDown(kind, now - r.State.StartedAt, poseSettings))
            {
                if (!r.KnockedDown)
                {
                    // Before the pose: from this frame on the ragdoll has the height (SetState writes it), the mod no more.
                    ReactionBody.KnockDown(r, this);
                    r.Pose.KnockedDown();
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | down (ragdoll)");
                }
                creature.brain.AddNoStandUpModifier(this);
            }
            ReactionBody.ApplyPose(r, r.Pose.Step(now, remaining, creature.GetAnimatorHeightRatio(), ReactionBody.ReadInjured(creature), poseSettings));
            ReactionBody.StepHands(r, PoseRules.HandsTo(kind), HandRules.Wanted(kind, remaining), now, dt, zoneSettings, atStart: false);
            // As the game's own stun does every frame: no walking on while out of it; a grab steps him (PhysicsYield).
            ReactionBody.HoldStill(r);
            if (!ModOptions.Sounds)
            {
                return;
            }
            if (r.VoiceAt >= 0f)
            {
                // The groin's first sound waits after the hit; the groans start from it.
                if (GroinSoundRules.Due(r.VoiceAt, now))
                {
                    r.VoiceAt = -1f;
                    r.LastGroanAt = now;
                    Say(r, r.VoiceKind, repeat: false);
                }
                return;
            }
            if (kind == ReactionKind.Throat)
            {
                // The throat sound again Choke Repeats times, each after the last one and a pause; he holds his throat until the last ends.
                var repeats = (int)ModOptions.ChokeRepeats;
                if (PoseRules.ChokeDue(r.Chokes, repeats, now - r.LastGroanAt, r.LastSoundLength))
                {
                    r.LastGroanAt = now;
                    r.Chokes++;
                    Voice(r, kind, repeat: true, now);
                }
                r.State.Until = System.Math.Max(r.State.Until, PoseRules.ChokesEnd(r.LastGroanAt, r.Chokes, repeats, r.LastSoundLength));
            }
            else if (PoseRules.GroanDue(r.LastGroanAt, now, ModOptions.GroanInterval))
            {
                r.LastGroanAt = now;
                Voice(r, kind, repeat: true, now);
            }
        }

        /// <summary>Kept down, each frame: the no-stand-up hold, and the groin's sound when its delay is up. Nothing else.</summary>
        private void HoldKeptDown(Reaction r, float now)
        {
            ReactionBody.KeepDown(r, this);
            if (r.VoiceAt >= 0f && GroinSoundRules.Due(r.VoiceAt, now))
            {
                r.VoiceAt = -1f;
                r.LastGroanAt = now;
                if (ModOptions.Sounds)
                {
                    Say(r, r.VoiceKind, repeat: false);
                }
            }
        }

        private void Begin(Reaction r, float now, ReactionKind before, string cause)
        {
            var kind = r.State.Kind;
            var creature = r.Creature;
            PoseTracer.Before(r);
            r.Generation++;
            r.EndedKind = ReactionKind.None;
            r.HandsMissingLogged = false;
            r.LastSoundLength = PoseRules.UnknownChokeLength;
            r.VoiceAt = -1f;
            if (ModOptions.Sounds)
            {
                Voice(r, kind, repeat: false, now);
            }
            r.Chokes = 1;
            r.LastGroanAt = now;
            var drops = PoseRules.DropsWeapons(kind, ModOptions.DropWeapons);
            if (drops)
            {
                ReactionBody.DropWeapons(r);
            }
            // What is shown before the knock-out is where the pose starts; where the knock-out leaves him is where he
            // rests (the brain's own duck, BrainModuleDefense.StopDefense, stands him up at 1 in the same call).
            var heightBefore = creature.GetAnimatorHeightRatio();
            var injuredBefore = ReactionBody.ReadInjured(creature);
            // Before the knock-out: the game's physics toggle must not stand him up while the mod holds his body; a man
            // in NoPhysic switches to Standing here (Height 1), which counts as the knock-out's reset.
            ReactionBody.HoldPhysics(r, wanted: true);
            ReactionBody.KnockOut(r);
            r.Pose.Begin(kind, now, heightBefore, creature.GetAnimatorHeightRatio(), injuredBefore, ReactionBody.ReadInjured(creature));
            ReactionBody.SetStunClip(r, kind == ReactionKind.Throat);
            // The first frame of the new pose at once, so the knock-out's reset never reaches a frame.
            ModOptions.Fill(poseSettings);
            ReactionBody.ApplyPose(r, r.Pose.Step(now, r.State.Until - now, creature.GetAnimatorHeightRatio(), ReactionBody.ReadInjured(creature), poseSettings));
            ReactionBody.StepHands(r, PoseRules.HandsTo(kind), wanted: true, now, 0f, ModOptions.Fill(zoneSettings), atStart: true);
            ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + kind + " start" + cause
                + (before != ReactionKind.None ? " (was " + before + ")" : string.Empty)
                + " | " + F(r.State.Until - now) + " s | weapons " + (drops ? "dropped" : "kept")
                + (kind == ReactionKind.Down ? " | fall " + ModOptions.FallStyle : string.Empty)
                + (r.Pose.StartHeight < 0.99f ? " | from height " + F2(r.Pose.StartHeight) : string.Empty)
                + (r.Pose.Height.Rest < 0.99f ? " | he was at height " + F2(r.Pose.Height.Rest) + " and returns there" : string.Empty));
        }

        /// <summary>
        /// A reaction's sound. The first choke lands with the strong punch (<see cref="GameSounds.PunchDue"/>). The groin's
        /// first sound waits Groin Sound Delay after the hit, whose own sound the game plays (Nadi, 2026-12-01: "nach 1s
        /// dieser sound wie im slap stick TV", "heavy und soft je nach stärke"), and is played from <see cref="Hold"/>.
        /// </summary>
        private void Voice(Reaction r, ReactionKind kind, bool repeat, float now)
        {
            if (Sounds != null && GameSounds.PunchDue(kind, repeat, ModOptions.PunchSound))
            {
                Sounds.PlayPunch(r);
            }
            if (GroinSoundRules.Waits(kind, repeat) && ModOptions.GroinSoundDelay > 0f)
            {
                r.VoiceAt = now + ModOptions.GroinSoundDelay;
                r.VoiceKind = kind;
                return;
            }
            Say(r, kind, repeat);
        }

        /// <summary>One sound: an own file or a game clip (<see cref="SoundBank"/>), else the voice's own line.</summary>
        private void Say(Reaction r, ReactionKind kind, bool repeat)
        {
            var slot = OwnSounds.SlotFor(kind, repeat);
            var source = Sounds != null ? Sounds.Play(r, slot, ModOptions.PlayOwnSounds, ModOptions.ThroatSound, ModOptions.GroinSound) : SoundSource.Dialog;
            if (source == SoundSource.Dialog)
            {
                ReactionBody.Speak(r, repeat ? PoseRules.RepeatSound(kind) : PoseRules.StartSound(kind));
            }
        }

        /// <summary>
        /// The reaction is over: the brain comes back (after the stun clip's end for the throat, as the game's stun ends;
        /// at once when hit again), and the body lets go from the next frame on (<see cref="BodyPose.LetGo"/>, the hands
        /// move off): at a normal end the curves are back already, an early end eases back instead of jumping.
        /// </summary>
        private void End(Reaction r, ReactionKind kind, string why, float now, bool interrupted)
        {
            var creature = r.Creature;
            r.VoiceAt = -1f;
            r.EndedKind = kind;
            r.Pose.LetGo(now, PoseRules.LetGoTime(kind, poseSettings));
            ReactionBody.ReleaseHold(r, this);
            if (interrupted)
            {
                // The choke stops with the reaction; at a normal end the last sound rings out.
                SoundBank.Release(r);
            }
            if (r.PlayedClip && interrupted)
            {
                // Hit again: no stun end clip, he is back in the fight now.
                ReactionBody.StopStunClip(r, interrupt: true, why);
                r.Generation++;
                ReactionBody.WakeNow(r);
            }
            else if (r.PlayedClip)
            {
                ReactionBody.StopStunClip(r, interrupt: false, why);
                var generation = r.Generation;
                var endClip = creature.GetOverrideClip(Creature.clipIndex.dynamicEndClip);
                var delay = endClip != null ? endClip.length * 0.75f : 0f;
                creature.DelayedAction(delay, () =>
                {
                    if (r.Generation == generation && !r.State.IsActive && !creature.isKilled)
                    {
                        ReactionBody.WakeNow(r);
                    }
                });
            }
            else
            {
                ReactionBody.WakeNow(r);
            }
            ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + kind + " end (" + why + ")");
        }

        /// <summary>
        /// Death, despawn or unload: undo at once, no clip end, no easing (the body is gone, dead, or the mod's code stops
        /// running). The brain is only woken for a living NPC (unload): on death and despawn the game's Brain.Stop already
        /// clears the unconscious flag and stops the brain, and waking it would start the modules of a dead body again
        /// (a pooled NPC gets a fresh brain on reuse).
        /// </summary>
        private void Undo(Reaction r, string why, bool wake)
        {
            var creature = r.Creature;
            if (creature != null)
            {
                ReactionBody.ClearHandsAtOnce(r);
                ReactionBody.ApplyPose(r, r.Pose.Restore(creature.GetAnimatorHeightRatio(), ReactionBody.ReadInjured(creature)));
                ReactionBody.ReleaseHold(r, this);
                if (wake && !creature.isKilled)
                {
                    ReactionBody.WakeNow(r);
                }
                ReactionBody.LeaveOff(r);
                if (r.State.IsActive)
                {
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | " + r.State.Kind + " stopped (" + why + ")");
                }
            }
            ReactionBody.HoldPhysics(r, wanted: false);
            SoundBank.Release(r);
            r.PlayedClip = false;
            r.Generation++;
            r.State = ReactionState.Idle;
        }

        public void OnKilled(Creature creature)
        {
            Forget(creature, "died");
        }

        public void OnDespawn(Creature creature)
        {
            // Pooled NPCs come back as new spawns: nothing of a reaction may stay on them.
            Forget(creature, "despawned");
        }

        private void Forget(Creature creature, string why)
        {
            if (creature != null && reactions.TryGetValue(creature.GetInstanceID(), out var r))
            {
                Undo(r, why, wake: false);
                reactions.Remove(creature.GetInstanceID());
            }
        }

        public void ReleaseAll()
        {
            foreach (var r in reactions.Values)
            {
                Undo(r, "mod unloaded", wake: true);
            }
            reactions.Clear();
        }

        private static string F(float value) => value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        private static string F2(float value) => value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        private static string Percent(float chance) => (chance * 100f).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " %";
    }
}
