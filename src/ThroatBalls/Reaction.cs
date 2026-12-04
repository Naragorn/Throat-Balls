using ThroatBalls.Logic;
using ThunderRoad;
using UnityEngine;

namespace ThroatBalls
{
    /// <summary>One NPC's reaction: the logic state plus what was changed on its body, so exactly that is undone.</summary>
    internal sealed class Reaction
    {
        public Reaction(Creature creature)
        {
            Creature = creature;
            Left = new HandSlot(Side.Left);
            Right = new HandSlot(Side.Right);
        }

        public Creature Creature { get; }

        public ReactionState State = ReactionState.Idle;

        /// <summary>The animator's Height and Injured over the reaction and while he lets go after it (pure, unit-tested).</summary>
        public readonly BodyPose Pose = new BodyPose();

        /// <summary>The hands on the hurt spot (IK anchors, weights).</summary>
        public readonly HandSlot Left;

        public readonly HandSlot Right;

        /// <summary>This mod turned the brain off (it was on), so this mod turns it back on.</summary>
        public bool BrainOff;

        /// <summary>
        /// The brain ran its behaviour tree when this mod turned it off. The game's BrainToggle turns the tree on with
        /// the brain, so a brain without a running tree (HumanDummy: BrainData updateTree false) would come back fighting.
        /// </summary>
        public bool TreeWasRunning;

        /// <summary>
        /// The game's hit reaction and grab module listen while the brain is off (<see cref="Logic.PhysicsYield"/>);
        /// taken off before the wake or when he dies.
        /// </summary>
        public bool ModulesHooked;

        /// <summary>The player held him (hand or telekinesis) last frame; a change is logged.</summary>
        public bool Held;

        /// <summary>The game's stun clip runs (throat).</summary>
        public bool PlayedClip;

        /// <summary>Ragdoll fall: knocked down and held there (no-stand-up hold).</summary>
        public bool KnockedDown;

        /// <summary>Kept down (Hits While Down): the brain's no-stand-up hold is the mod's.</summary>
        public bool KeepsDown;

        /// <summary>The kind of the reaction that ended last; Down while its get-up runs means he is getting up, not down.</summary>
        public ReactionKind EndedKind;

        /// <summary>The mod holds his ragdoll's forcePhysic (<see cref="Logic.PhysicsHold"/>), with this reaction object as its holder.</summary>
        public bool HoldsPhysics;

        public float LastGroanAt;

        /// <summary>When the groin's first sound plays, Groin Sound Delay after the punch (<see cref="GroinSoundRules"/>); -1: none waits.</summary>
        public float VoiceAt = -1f;

        /// <summary>The reaction the waiting sound belongs to (a groin hit or the fall it led to).</summary>
        public ReactionKind VoiceKind;

        /// <summary>Throat sounds played in this reaction (the first at the hit) and the last one's length (<see cref="PoseRules.ChokeDue"/>).</summary>
        public int Chokes;

        public float LastSoundLength = PoseRules.UnknownChokeLength;

        /// <summary>Plays the own files and the game clips from his head (<see cref="SoundBank"/>); made on the first one.</summary>
        public AudioSource Voice;

        /// <summary>Plays the punch with the first choke (<see cref="SoundBank.PlayPunch"/>) on the Effect mixer; made on the first one.</summary>
        public AudioSource Punch;

        /// <summary>Impact speed (m/s) of the hit that started the reaction (in the punch's log line).</summary>
        public float HitSpeed;

        /// <summary>Set when the reaction ended; the delayed wake-up only runs for this one.</summary>
        public int Generation;

        /// <summary>The body part the hands could not reach was already named in the log for this reaction.</summary>
        public bool HandsMissingLogged;

        /// <summary>Last frame's values for Pose Trace and the jump check (<see cref="PoseTracer"/>).</summary>
        public PoseSample LastSample;

        /// <summary>Nothing of the body is held any more: Height and Injured at rest or someone else's, no hand on an anchor.</summary>
        public bool BodySettled => Pose.Settled && Left.Anchor == null && Right.Anchor == null;
    }

    /// <summary>One hand of a reaction: its IK anchor on the hurt spot and how far the hand follows it.</summary>
    internal sealed class HandSlot
    {
        public HandSlot(Side side)
        {
            Side = side;
        }

        public Side Side { get; }

        /// <summary>The IK target the mod made; parented to the neck or the hips.</summary>
        public GameObject Anchor;

        /// <summary>IK position weight, 0 to 1 (<see cref="HandRules.NextWeight"/>).</summary>
        public float Weight;

        /// <summary>The spot the anchor goes to.</summary>
        public BodyTarget At;

        /// <summary>Travel between the spots, in the anchor's parent: from, to, and when it started.</summary>
        public Vector3 From;

        public Vector3 To;

        public float MovedAt;

        public void Reset()
        {
            Anchor = null;
            Weight = 0f;
            At = BodyTarget.None;
        }
    }

    /// <summary>What the trace saw last frame (no allocation per frame).</summary>
    internal struct PoseSample
    {
        public bool Valid;

        /// <summary>He reacted in that frame (the brain off): the body parts are checked from there.</summary>
        public bool Reacting;
        public float Height;
        public float Injured;
        public float LeftWeight;
        public float RightWeight;
        public bool Standing;

        /// <summary>The ragdoll's state, named when it changes (<see cref="Logic.PoseTrace.StandingChanged"/>).</summary>
        public Ragdoll.State State;
        public Vec3 Head;
        public Vec3 LeftHand;
        public Vec3 RightHand;
        public Vec3 Hips;
    }
}
