using System;

namespace ThroatBalls.Logic
{
    /// <summary>What happens to one hand this frame.</summary>
    public enum HandStep
    {
        None,

        /// <summary>A free hand gets an anchor on the hurt spot, at weight 0.</summary>
        Place,

        /// <summary>The hand stays on its anchor; the weight moves, the anchor may travel to the other spot.</summary>
        Hold,

        /// <summary>Back at weight 0 and no longer wanted: the IK target is cleared.</summary>
        Clear,

        /// <summary>Someone else set this hand's IK target (a grab of the wrist): the mod drops its anchor and leaves the IK alone.</summary>
        Yield,
    }

    /// <summary>
    /// The hands on the hurt spot through the NPC's IK hand targets. The game's IK controller applies a weight at once
    /// (IKControllerFIK.SetHandAnchor sets 1, a null anchor 0), so v0.7.1 moved both hands 20-50 cm to the throat or
    /// groin in one frame and back in one frame at the end; throat then groin jumped from one spot to the other. Now the
    /// weight moves over <see cref="ReachTime"/>, it is back at 0 when the reaction ends, an anchor travels from one spot
    /// to the other, and a hand someone else took is left to them.
    /// </summary>
    public static class HandRules
    {
        /// <summary>Seconds a hand takes to reach the spot, to move to the other spot, or to let go (a reflex, as the bend).</summary>
        public const float ReachTime = 0.3f;

        /// <summary>The hands are on the spot while he reacts, until the reach time before the end: at the end they are off.</summary>
        public static bool Wanted(ReactionKind kind, float remaining)
        {
            return PoseRules.HandsTo(kind) != BodyTarget.None && remaining > ReachTime;
        }

        /// <summary>The weight one frame on: towards 1 while wanted, towards 0 otherwise, at most a full reach per <see cref="ReachTime"/>.</summary>
        public static float NextWeight(float weight, bool wanted, float dt)
        {
            var target = wanted ? 1f : 0f;
            var step = dt > 0f ? dt / ReachTime : 0f;
            return weight < target ? Math.Min(target, weight + step) : Math.Max(target, weight - step);
        }

        /// <summary>How far an anchor has travelled from one spot to the other, 0 to 1.</summary>
        public static float Travel(float sinceMoved)
        {
            var t = sinceMoved / ReachTime;
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }

        /// <summary>
        /// One hand, one frame. <paramref name="anchorIsTarget"/>: the hand's IK target is still the mod's anchor.
        /// <paramref name="weight"/> is the weight after this frame's step. <paramref name="canPlace"/>: the hand holds
        /// nothing, the player does not hold that arm, and nobody else uses the hand's IK.
        /// </summary>
        public static HandStep Decide(bool hasAnchor, bool anchorIsTarget, bool wanted, float weight, bool canPlace)
        {
            if (hasAnchor)
            {
                if (!anchorIsTarget)
                {
                    return HandStep.Yield;
                }
                return !wanted && weight <= 0f ? HandStep.Clear : HandStep.Hold;
            }
            return wanted && canPlace ? HandStep.Place : HandStep.None;
        }
    }
}
