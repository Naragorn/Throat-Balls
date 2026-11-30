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
        }

        public Creature Creature { get; }

        public ReactionState State = ReactionState.Idle;

        /// <summary>This mod turned the brain off (it was on), so this mod turns it back on.</summary>
        public bool BrainOff;

        /// <summary>
        /// The brain ran its behaviour tree when this mod turned it off. The game's BrainToggle turns the tree on with
        /// the brain, so a brain without a running tree (HumanDummy: BrainData updateTree false) would come back fighting.
        /// </summary>
        public bool TreeWasRunning;

        /// <summary>The game's stun clip runs (throat).</summary>
        public bool PlayedClip;

        public bool HeightSet;

        /// <summary>The animator height last set (1 = standing), and the one this reaction started from (<see cref="PoseRules.BodyHeight"/>).</summary>
        public float Height = 1f;

        public float StartHeight = 1f;

        /// <summary>The height he had before the mod touched it; he returns there (1 standing, lower when something else holds him down).</summary>
        public float RestHeight = 1f;

        /// <summary>Something else set the height during this reaction: the mod no longer writes it.</summary>
        public bool HeightLost;
        public bool InjuredSet;

        /// <summary>Ragdoll fall: knocked down and held there (no-stand-up hold).</summary>
        public bool KnockedDown;

        public BodyTarget HandsAt;
        public GameObject LeftAnchor;
        public GameObject RightAnchor;
        public float LastGroanAt;

        /// <summary>Throat sounds played in this reaction (the first at the hit) and the last one's length (<see cref="PoseRules.ChokeDue"/>).</summary>
        public int Chokes;

        public float LastSoundLength = PoseRules.UnknownChokeLength;

        /// <summary>Plays the own files and the game clips from his head (<see cref="SoundBank"/>); made on the first one.</summary>
        public AudioSource Voice;

        /// <summary>Plays the punch with the first choke (<see cref="SoundBank.PlayPunch"/>) on the Effect mixer; made on the first one.</summary>
        public AudioSource Punch;

        /// <summary>Impact speed (m/s) of the hit that started the reaction: light or heavy punch (<see cref="GameSounds.HeavyPunch"/>).</summary>
        public float HitSpeed;

        /// <summary>Set when the reaction ended; the delayed wake-up only runs for this one.</summary>
        public int Generation;

        /// <summary>Last frame's values for Pose Trace and the jump check (<see cref="PoseTracer"/>).</summary>
        public PoseSample LastSample;

        /// <summary>Nothing of the body is held any more (the end gives everything back at once).</summary>
        public bool BodySettled => !HeightSet && !InjuredSet && LeftAnchor == null && RightAnchor == null;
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
        public Vec3 Head;
        public Vec3 LeftHand;
        public Vec3 RightHand;
        public Vec3 Hips;
    }
}
