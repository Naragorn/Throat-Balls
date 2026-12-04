using ThroatBalls.Logic;
using ThunderRoad;
using ThunderRoad.Skill;
using UnityEngine;

namespace ThroatBalls
{
    /// <summary>
    /// What a reaction does to the NPC's body, each step through the game's own calls (ThunderRoad 1.3.2):
    /// - out of the fight: SkillDiscombobulate.BrainToggle, the game's stun (brain modules stop, AI tree stops), with the
    ///   hit reaction and the grab module kept listening, so pushes, throws and grabs work as on any NPC (v0.8.5);
    /// - throat: the game's stun clip "HumanStun" (start, loop, end), as the stun skill plays it;
    /// - hands to the spot: the NPC's IK hand targets (IkController.SetHandAnchor), as the game's bow and defense AI place hands;
    /// - bent over and down: the animator's Height and Injured floats, as the game's burning NPC drops;
    /// - ragdoll fall: Ragdoll.SetState(Destabilized) plus the brain's no-stand-up hold;
    /// - voice: BrainModuleSpeak.Play with the voice's own dialog ids.
    /// </summary>
    internal static class ReactionBody
    {
        public const string StunAnimationId = "HumanStun";

        public static void KnockOut(Reaction r)
        {
            var brain = r.Creature.brain;
            if (r.BrainOff || brain == null || brain.instance == null || !brain.instance.isActive)
            {
                return;
            }
            r.TreeWasRunning = brain.instance.updateTree;
            SkillDiscombobulate.BrainToggle(r.Creature, conscious: false, toggleHitReaction: KnockOutRules.ToggleHitReaction);
            // BrainToggle stopped the stagger the hit had started and put currentStagger back; nothing would clear it.
            brain.currentStagger = Brain.Stagger.None;
            ResyncBusy(r.Creature);
            KeepVoice(brain);
            r.BrainOff = true;
            SyncModules(r);
        }

        /// <summary>
        /// The game's own physics responses while he reacts (<see cref="PhysicsYield"/>): the hit reaction (pushes,
        /// staggers, knocked over) keeps its damage events through the knock-out, the grab module (throw, carry, choke)
        /// is started again after it. Both are taken off before the wake (whose OnBrainStart subscribes them again) and
        /// at death or despawn (the game's Brain.Stop leaves a stopped brain's modules alone).
        /// </summary>
        private static void SyncModules(Reaction r)
        {
            var step = PhysicsYield.Modules(r.ModulesHooked, r.BrainOff);
            if (step == ModuleStep.None)
            {
                return;
            }
            r.ModulesHooked = step == ModuleStep.Hook;
            var creature = r.Creature;
            var brain = creature != null && creature.brain != null ? creature.brain.instance : null;
            if (brain == null)
            {
                return;
            }
            var hits = brain.GetModule<BrainModuleHitReaction>(autoAddModuleIfMissing: false);
            var grab = brain.GetModule<BrainModuleGrabbed>(autoAddModuleIfMissing: false);
            if (step == ModuleStep.Hook)
            {
                if (grab != null)
                {
                    grab.OnBrainStart();
                    RefreshGrab(creature, grab);
                }
                ModLog.Verbose("PHYSICS | " + GameAdapters.Label(creature) + " | pushes" + (hits != null ? string.Empty : " (no hit reaction)")
                    + " and grabs" + (grab != null ? string.Empty : " (no grab module)") + " work while he reacts");
                return;
            }
            if (hits != null)
            {
                creature.OnDamageEvent -= hits.OnDamage;
                creature.OnKillEvent -= hits.OnKilled;
            }
            if (grab != null)
            {
                grab.OnBrainStop();
            }
        }

        private static void RefreshGrab(Creature creature, BrainModuleGrabbed grab)
        {
            var ragdoll = creature.ragdoll;
            if (ragdoll != null && PhysicsYield.RefreshGrab(ragdoll.isGrabbed, ragdoll.isTkGrabbed))
            {
                grab.Refresh();
            }
        }

        /// <summary>No walking on while he reacts (as the game's stun), unless the player holds him: the grab steps him.</summary>
        public static void HoldStill(Reaction r)
        {
            var creature = r.Creature;
            var ragdoll = creature.ragdoll;
            var grabbed = ragdoll != null && ragdoll.isGrabbed;
            var tk = ragdoll != null && ragdoll.isTkGrabbed;
            var held = grabbed || tk;
            if (held != r.Held)
            {
                r.Held = held;
                ModLog.Verbose("HELD | " + GameAdapters.Label(creature) + " | " + (held ? (tk && !grabbed ? "held by telekinesis" : "grabbed") : "let go")
                    + " (ragdoll " + (ragdoll != null ? ragdoll.state.ToString() : "none") + ")");
            }
            if (PhysicsYield.HoldStill(grabbed, tk))
            {
                creature.locomotion.moveDirection = Vector3.zero;
            }
        }

        /// <summary>
        /// BrainToggle stops the voice module with the brain (BrainModuleSpeak.OnBrainStop: no kill and damage events), so a
        /// man killed while he reacts died without a sound. It listens again here; the game's own guard keeps it from
        /// subscribing twice when the brain wakes. It stays mute while the brain counts as unconscious, which
        /// <see cref="ReactionController.OnDying"/> lifts for the death voice.
        /// </summary>
        private static void KeepVoice(Brain brain)
        {
            var speak = brain.instance.GetModule<BrainModuleSpeak>(autoAddModuleIfMissing: false);
            if (speak != null)
            {
                speak.ManageEventHandlers(active: true);
            }
        }

        /// <summary>The cut stagger set IsBusy by hand for a hit animation that never runs: back to the game's own count (<see cref="KnockOutRules"/>).</summary>
        private static void ResyncBusy(Creature creature)
        {
            var animator = creature.animator;
            if (animator == null)
            {
                return;
            }
            var hasCount = ThunderRoad.Utilities.BusyState.animatorBusyStates.TryGetValue(animator, out var count);
            var busy = KnockOutRules.BusyAfterKnockOut(hasCount, count);
            var was = creature.IsAnimatorBusy();
            if (was != busy)
            {
                creature.SetAnimatorBusy(busy);
                ModLog.Verbose("BRAIN | " + GameAdapters.Label(creature) + " | busy flag " + was + " -> " + busy + " (busy states " + count + ")");
            }
        }

        /// <summary>Brain back on now (despawn, death: the game's stun wakes a stunned NPC that died, too), with its tree as it was.</summary>
        public static void WakeNow(Reaction r)
        {
            if (!r.BrainOff)
            {
                return;
            }
            r.BrainOff = false;
            // Before the toggle, whose OnBrainStart subscribes the modules again.
            SyncModules(r);
            if (r.Creature != null && r.Creature.brain != null && r.Creature.brain.instance != null)
            {
                SkillDiscombobulate.BrainToggle(r.Creature, conscious: true);
                // BrainToggle sets updateTree = true; give back what the brain had (HumanDummy runs no tree).
                r.Creature.brain.instance.updateTree = r.TreeWasRunning;
                var grab = r.Creature.brain.instance.GetModule<BrainModuleGrabbed>(autoAddModuleIfMissing: false);
                if (grab != null)
                {
                    RefreshGrab(r.Creature, grab);
                }
            }
        }

        /// <summary>The brain stays off for good (death, despawn): the modules the mod kept listening come off.</summary>
        public static void LeaveOff(Reaction r)
        {
            r.BrainOff = false;
            SyncModules(r);
        }

        /// <summary>
        /// The throat's stun clip on or off. Played after the brain toggle, which stops any running clip.
        /// Groin and combo need the clip off: a full-body clip hides the animator's Height and Injured.
        /// </summary>
        public static void SetStunClip(Reaction r, bool on)
        {
            if (on && !r.PlayedClip)
            {
                r.Creature.PlayAnimation(StunAnimationId);
                r.PlayedClip = true;
            }
            else if (!on && r.PlayedClip)
            {
                StopStunClip(r, interrupt: true, "the Down starts");
            }
        }

        /// <summary>
        /// Stops the stun clip the mod played (<see cref="StunClipRules"/>): through the game's StopAnimation while its
        /// dynamic clip flag is up, otherwise with what StopAnimation does on the animator, so the loop never runs on with
        /// the flag down. <paramref name="interrupt"/>: no end clip (hit again, the Down); false lets the stun's end clip play.
        /// </summary>
        public static void StopStunClip(Reaction r, bool interrupt, string why)
        {
            var creature = r.Creature;
            var animator = creature.animator;
            var flagUp = creature.isPlayingDynamicAnimation;
            var stunOnLayer = animator != null && animator.GetBool(Creature.hashDynamicLoop3)
                && IsStunClip(creature.GetOverrideClip(Creature.clipIndex.dynamicLoopClip));
            r.PlayedClip = false;
            switch (StunClipRules.Stop(played: true, flagUp, stunOnLayer))
            {
                case ClipStop.Game:
                    creature.StopAnimation(interrupt);
                    break;
                case ClipStop.Animator:
                    if (interrupt)
                    {
                        animator.SetTrigger(Creature.hashDynamicInterrupt);
                    }
                    animator.SetBool(Creature.hashDynamicLoop, false);
                    animator.SetBool(Creature.hashDynamicLoop3, false);
                    animator.SetFloat(Creature.hashDynamicSpeedMultiplier, 1f);
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | stun clip stopped on the animator (" + why
                        + "): the game's clip flag was already down");
                    break;
                default:
                    ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | stun clip no longer playing (" + why + "), left alone");
                    break;
            }
        }

        private static bool IsStunClip(AnimationClip clip)
        {
            if (clip == null || !Catalog.TryGetData<AnimationData>(StunAnimationId, out var data) || data.animationClips == null)
            {
                return false;
            }
            foreach (var c in data.animationClips)
            {
                if (c != null && c.animationClip == clip)
                {
                    return true;
                }
            }
            return false;
        }

        public static void DropWeapons(Reaction r)
        {
            Drop(r.Creature.handLeft);
            Drop(r.Creature.handRight);
        }

        private static void Drop(RagdollHand hand)
        {
            if (hand != null && hand.grabbedHandle != null)
            {
                hand.TryRelease();
            }
        }

        /// <summary>
        /// Both hands, one frame (<see cref="HandRules"/>): a free hand gets an anchor on the spot and moves onto it over
        /// the reach time, an anchor travels to the other spot, at the end the hand moves off and then the anchor goes.
        /// A hand whose IK target someone else set since (the player holds the wrist) is left to them; it comes back
        /// when its IK is free again and he still reacts. <paramref name="atStart"/>: the reaction starts now, when a
        /// free hand may take over what the stopped brain left on its IK (the defense's weapon anchor).
        /// </summary>
        public static void StepHands(Reaction r, BodyTarget target, bool wanted, float now, float dt, LowBlowSettings zones, bool atStart)
        {
            var ik = r.Creature.ragdoll != null ? r.Creature.ragdoll.ik : null;
            StepHand(r, r.Left, ik, target, wanted, now, dt, zones, atStart);
            StepHand(r, r.Right, ik, target, wanted, now, dt, zones, atStart);
        }

        private static void StepHand(Reaction r, HandSlot slot, IkController ik, BodyTarget target, bool wanted, float now, float dt, LowBlowSettings zones, bool atStart)
        {
            var creature = r.Creature;
            var current = ik != null ? TargetOf(ik, slot.Side) : null;
            var hasAnchor = slot.Anchor != null;
            var anchorIsTarget = hasAnchor && current == slot.Anchor.transform;
            // A hand that holds something, or that the player holds, moves off the spot (its IK still the mod's).
            var free = ik != null && HandIsFree(creature, slot.Side);
            wanted = wanted && free;
            var weight = HandRules.NextWeight(slot.Weight, wanted, dt);
            var canPlace = free && target != BodyTarget.None && (current == null || (atStart && !creature.ragdoll.isTkGrabbed));
            switch (HandRules.Decide(hasAnchor, anchorIsTarget, wanted, weight, canPlace))
            {
                case HandStep.Place:
                    Place(r, slot, ik, target, now, zones);
                    break;
                case HandStep.Hold:
                    if (wanted && target != BodyTarget.None && target != slot.At)
                    {
                        MoveTo(r, slot, target, now, zones);
                    }
                    slot.Anchor.transform.localPosition = Vector3.Lerp(slot.From, slot.To, HandRules.Travel(now - slot.MovedAt));
                    slot.Weight = weight;
                    ik.SetHandWeight(slot.Side, weight, 0f);
                    break;
                case HandStep.Clear:
                    ik.SetHandAnchor(slot.Side, null);
                    DestroyAnchor(slot);
                    break;
                case HandStep.Yield:
                    ModLog.Verbose("HANDS | " + GameAdapters.Label(creature) + " | " + SideName(slot.Side) + " hand taken by something else ("
                        + (current != null ? current.name : "none") + "), left to it");
                    DestroyAnchor(slot);
                    break;
            }
        }

        private static void Place(Reaction r, HandSlot slot, IkController ik, BodyTarget target, float now, LowBlowSettings zones)
        {
            var creature = r.Creature;
            var part = PartFor(creature, target);
            if (part == null)
            {
                if (!r.HandsMissingLogged)
                {
                    r.HandsMissingLogged = true;
                    ModLog.Verbose("HANDS | " + GameAdapters.Label(creature) + " | no body part for the " + Name(target) + ", hands stay");
                }
                return;
            }
            var anchor = new GameObject("ThroatBalls.Hand." + slot.Side);
            anchor.transform.SetPositionAndRotation(SpotFor(creature, part, target, slot.Side, zones), creature.transform.rotation);
            anchor.transform.SetParent(part.transform, worldPositionStays: true);
            ik.SetHandAnchor(slot.Side, anchor.transform);
            // Position only (the arm solver turns the wrist itself), and from 0: SetHandAnchor applies weight 1 at once,
            // this frame's IK has not run yet, so the hand moves onto the spot over the reach time instead of jumping.
            ik.SetHandWeight(slot.Side, 0f, 0f);
            slot.Anchor = anchor;
            slot.Weight = 0f;
            slot.At = target;
            slot.From = anchor.transform.localPosition;
            slot.To = slot.From;
            slot.MovedAt = now;
            ModLog.Verbose("HANDS | " + GameAdapters.Label(creature) + " | " + SideName(slot.Side) + " hand to the " + Name(target));
        }

        /// <summary>The other spot: the anchor moves there over the reach time, from where the hand is now.</summary>
        private static void MoveTo(Reaction r, HandSlot slot, BodyTarget target, float now, LowBlowSettings zones)
        {
            var creature = r.Creature;
            var part = PartFor(creature, target);
            if (part == null)
            {
                return;
            }
            var anchor = slot.Anchor.transform;
            anchor.SetParent(part.transform, worldPositionStays: true);
            slot.From = anchor.localPosition;
            slot.To = part.transform.InverseTransformPoint(SpotFor(creature, part, target, slot.Side, zones));
            slot.MovedAt = now;
            ModLog.Verbose("HANDS | " + GameAdapters.Label(creature) + " | " + SideName(slot.Side) + " hand from the " + Name(slot.At) + " to the " + Name(target));
            slot.At = target;
        }

        /// <summary>At once (death, despawn, the mod unloaded): the anchors go, an IK target only while it is still the mod's.</summary>
        public static void ClearHandsAtOnce(Reaction r)
        {
            var ik = r.Creature != null && r.Creature.ragdoll != null ? r.Creature.ragdoll.ik : null;
            ClearAtOnce(ik, r.Left);
            ClearAtOnce(ik, r.Right);
        }

        private static void ClearAtOnce(IkController ik, HandSlot slot)
        {
            if (slot.Anchor == null)
            {
                slot.Reset();
                return;
            }
            if (ik != null && TargetOf(ik, slot.Side) == slot.Anchor.transform)
            {
                ik.SetHandAnchor(slot.Side, null);
            }
            DestroyAnchor(slot);
        }

        private static void DestroyAnchor(HandSlot slot)
        {
            if (slot.Anchor != null)
            {
                Object.Destroy(slot.Anchor);
            }
            slot.Reset();
        }

        private static Transform TargetOf(IkController ik, Side side) => side == Side.Left ? ik.handLeftTarget : ik.handRightTarget;

        /// <summary>The hand holds nothing and the player does not hold that hand or arm.</summary>
        private static bool HandIsFree(Creature creature, Side side)
        {
            var hand = creature.GetHand(side);
            if (hand == null || hand.grabbedHandle != null)
            {
                return false;
            }
            var parts = creature.ragdoll.parts;
            var arm = side == Side.Left ? RagdollPart.Type.LeftArm | RagdollPart.Type.LeftHand : RagdollPart.Type.RightArm | RagdollPart.Type.RightHand;
            for (var i = 0; i < parts.Count; i++)
            {
                if (parts[i] != null && parts[i].isGrabbed && (parts[i].type & arm) != 0)
                {
                    return false;
                }
            }
            return true;
        }

        private static RagdollPart PartFor(Creature creature, BodyTarget target)
        {
            switch (target)
            {
                case BodyTarget.Throat:
                    return GameAdapters.NeckOf(creature);
                case BodyTarget.Groin:
                    return GameAdapters.HipsOf(creature);
                default:
                    return null;
            }
        }

        /// <summary>Where a hand rests: the zone's center plus the hand's offset (<see cref="PoseRules.HandOffset"/>) in his own directions.</summary>
        private static Vector3 SpotFor(Creature creature, RagdollPart part, BodyTarget target, Side side, LowBlowSettings zones)
        {
            var forward = GameAdapters.ToVec3(creature.transform.forward);
            var center = target == BodyTarget.Throat
                ? LowBlowZones.ThroatCenter(GameAdapters.ToVec3(part.transform.position), forward, zones)
                : LowBlowZones.GroinCenter(GameAdapters.ToVec3(part.transform.position), forward, zones);
            var offset = PoseRules.HandOffset(target, side == Side.Left);
            var body = creature.transform;
            return GameAdapters.ToVector3(center) + body.right * offset.X + body.up * offset.Y + body.forward * offset.Z;
        }

        private static string SideName(Side side) => side == Side.Left ? "left" : "right";

        private static string Name(BodyTarget target) => target.ToString().ToLowerInvariant();

        /// <summary>The animator's Injured float (the curled-up lying pose).</summary>
        public static float ReadInjured(Creature creature)
        {
            return creature.animator != null ? creature.animator.GetFloat(Brain.hashInjured) : 0f;
        }

        /// <summary>Writes what the pose wants this frame (<see cref="BodyPose"/>); a value something else took is named in the log once.</summary>
        public static void ApplyPose(Reaction r, PoseFrame frame)
        {
            var creature = r.Creature;
            if (frame.HeightAction == ShareAction.Write)
            {
                creature.SetAnimatorHeightRatio(frame.Height);
            }
            else if (frame.HeightAction == ShareAction.TakenOver)
            {
                // The Achilles mod's crawl, a grab, the ragdoll: the height is theirs now.
                ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | height set by something else ("
                    + creature.GetAnimatorHeightRatio().ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "), left alone");
            }
            if (frame.InjuredAction == ShareAction.Write && creature.animator != null)
            {
                creature.animator.SetFloat(Brain.hashInjured, frame.Injured);
            }
            else if (frame.InjuredAction == ShareAction.TakenOver)
            {
                ModLog.Verbose("REACTION | " + GameAdapters.Label(creature) + " | Injured set by something else ("
                    + ReadInjured(creature).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "), left alone");
            }
        }

        /// <summary>
        /// Keeps his ragdoll's physics on while the mod holds his body (<see cref="PhysicsHold"/>), so the game's physics
        /// toggle (PhysicsToggleManager: Standing to NoPhysic and back, each writing Height 1) leaves him alone. Taking it
        /// on a man in NoPhysic switches him to Standing at once (Ragdoll.OnForcePhysicChange), which also writes Height
        /// 1: <see cref="ReactionController"/> takes it before the knock-out, whose reset the first pose frame writes over.
        /// </summary>
        public static void HoldPhysics(Reaction r, bool wanted)
        {
            var step = PhysicsHold.Step(r.HoldsPhysics, wanted);
            if (step == HoldStep.None)
            {
                return;
            }
            var creature = r.Creature;
            var force = creature != null && creature.ragdoll != null ? creature.ragdoll.forcePhysic : null;
            if (step == HoldStep.Take)
            {
                if (force == null)
                {
                    return;
                }
                force.Add(r);
                r.HoldsPhysics = true;
                ModLog.Verbose("PHYSICS | " + GameAdapters.Label(creature) + " | kept on while he reacts (ragdoll " + creature.ragdoll.state + ")");
                return;
            }
            // Released even when the creature is gone: the flag must not outlive the reaction.
            r.HoldsPhysics = false;
            if (force != null)
            {
                force.Remove(r);
                ModLog.Verbose("PHYSICS | " + GameAdapters.Label(creature) + " | given back");
            }
        }

        public static void KnockDown(Reaction r, object holder)
        {
            var creature = r.Creature;
            creature.ragdoll.SetState(Ragdoll.State.Destabilized);
            creature.brain.AddNoStandUpModifier(holder);
            r.KnockedDown = true;
        }

        public static void ReleaseHold(Reaction r, object holder)
        {
            if ((r.KnockedDown || r.KeepsDown) && r.Creature != null && r.Creature.brain != null)
            {
                r.Creature.brain.RemoveNoStandUpModifier(holder);
            }
            r.KnockedDown = false;
            r.KeepsDown = false;
        }

        /// <summary>
        /// Kept down (Hits While Down): the game's stand-up waits while any no-stand-up hold is on the brain
        /// (BrainModuleHitReaction.OnCycle: Ragdoll.StandUp only with none), as the game's burning, electrocution and
        /// grab hold it. Added every frame, as the Ragdoll fall does; the list has no duplicates. Nothing else of his body is touched.
        /// </summary>
        public static void KeepDown(Reaction r, object holder)
        {
            var brain = r.Creature.brain;
            if (brain != null)
            {
                brain.AddNoStandUpModifier(holder);
                r.KeepsDown = true;
            }
        }

        /// <summary>
        /// Plays one of the voice's dialogs. BrainModuleSpeak.Play refuses while the brain counts as unconscious,
        /// which the stun sets; it reads that flag once at its start, so it is lifted around the call when this mod set it.
        /// </summary>
        public static void Speak(Reaction r, string dialogId)
        {
            var brain = r.Creature.brain;
            var speak = dialogId != null && brain != null && brain.instance != null
                ? brain.instance.GetModule<BrainModuleSpeak>(autoAddModuleIfMissing: false)
                : null;
            if (speak == null)
            {
                return;
            }
            var wasUnconscious = brain.isUnconscious;
            if (wasUnconscious && r.BrainOff)
            {
                brain.isUnconscious = false;
            }
            try
            {
                speak.Play(dialogId, true);
            }
            finally
            {
                brain.isUnconscious = wasUnconscious;
            }
            ModLog.Verbose("SOUND | " + GameAdapters.Label(r.Creature) + " | " + dialogId);
        }
    }
}
