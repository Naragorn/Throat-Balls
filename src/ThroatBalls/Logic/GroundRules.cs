namespace ThroatBalls.Logic
{
    /// <summary>The ragdoll state of the game, reduced to what the ground check needs.</summary>
    public enum RagdollPose
    {
        /// <summary>Standing, NoPhysic, Kinematic, Frozen, Disabled: the animation holds the body.</summary>
        Animated,

        /// <summary>Destabilized: knocked over, a limp ragdoll.</summary>
        Destabilized,

        /// <summary>Inert: limp without muscles (unconscious).</summary>
        Inert,
    }

    /// <summary>Where a man is when he is hit: on his feet, on the ground, or getting up.</summary>
    public enum Ground
    {
        /// <summary>On his feet (or bent over, ducking, kneeling up).</summary>
        Up,

        /// <summary>Knocked over: a ragdoll on the ground (the game's knock-down, a fall, a shove, another mod).</summary>
        Ragdoll,

        /// <summary>Animated but low: lying, sitting or crawling (the Achilles crawl, the burning drop, this mod's own Down).</summary>
        Low,

        /// <summary>Getting up right now (the game's stand-up, or this mod's get-up after its Down): no longer down.</summary>
        GettingUp,
    }

    /// <summary>
    /// Decides whether a man counts as down when he is hit (Nadi, 2026-12-04: "am boden liegende (egal ob durch throat
    /// balls oder sonst)"). Pure, unit-tested; the game side only reads the values.
    /// </summary>
    public static class GroundRules
    {
        /// <summary>
        /// Hips at most this high above his feet's ground (m) count as lying, sitting or crawling. Measured: the Achilles
        /// crawl and sit 0.10-0.50 m (95 % of 11,096 frames of the play logs 2026-12-03/04 at or below 0.50), this mod's
        /// Curl Up Down 0.13 m; his groin bend (Groin Crouch Height 0.6) 0.68-0.72 m, standing 1.06 m (harness Pose
        /// Trace 2026-12-04).
        /// </summary>
        public const float LowHips = 0.5f;

        /// <summary>
        /// <paramref name="hipsHeight"/>: his hips above his root (the animated root stands on the ground), NaN when
        /// unknown. <paramref name="standingUp"/>: the game's stand-up runs. <paramref name="ownGetUp"/>: this mod lets
        /// go after its Down (the get-up curve runs).
        /// </summary>
        public static Ground Judge(RagdollPose pose, bool standingUp, bool ownGetUp, float hipsHeight)
        {
            if (standingUp || ownGetUp)
            {
                return Ground.GettingUp;
            }
            if (pose != RagdollPose.Animated)
            {
                return Ground.Ragdoll;
            }
            return hipsHeight <= LowHips ? Ground.Low : Ground.Up;
        }

        public static bool IsDown(Ground ground) => ground == Ground.Ragdoll || ground == Ground.Low;
    }
}
