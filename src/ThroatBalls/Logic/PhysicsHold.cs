namespace ThroatBalls.Logic
{
    /// <summary>What the mod does with its hold on the NPC's physics this frame.</summary>
    public enum HoldStep
    {
        None,
        Take,
        Release,
    }

    /// <summary>
    /// The mod keeps the NPC's ragdoll physics on (Ragdoll.forcePhysic) while it holds or eases his body (v0.8.4).
    ///
    /// Read in the decompiled ThunderRoad.dll 1.4.0: PhysicsToggleManager.UpdatePhysicToggle switches an NPC between
    /// Ragdoll.State.Standing and NoPhysic every frame it decides to (no player or moving item close, Standing for more
    /// than Ragdoll.physicEnabledDuration = 2 s, animator not busy), and Ragdoll.SetState writes Height 1 on both
    /// states. A man lying in Curl Up (no busy clip) stood up for a frame and the mod, seeing a value it did not
    /// write, left the height to "something else" for the rest of the reaction (headset 2026-12-03, HumanMale
    /// #-409936: Down at 20:36:26.793, "height set by something else (1.00), left alone" at 20:36:29.027, no POSE
    /// JUMP because that check skipped frames that are not Standing). The toggle skips a creature whose forcePhysic is
    /// set; the game's own burning drop (Burning, Height 0.2 and Injured 1, the same two values) and Heel of Achilles'
    /// crawl hold it for the same reason.
    /// </summary>
    public static class PhysicsHold
    {
        /// <summary>
        /// Held while he reacts (from its first frame, before the pose writes) and while the body eases back after it;
        /// given back once nothing of the body is the mod's.
        /// </summary>
        public static bool Wanted(bool reacting, bool bodySettled) => reacting || !bodySettled;

        public static HoldStep Step(bool holding, bool wanted)
        {
            if (wanted == holding)
            {
                return HoldStep.None;
            }
            return wanted ? HoldStep.Take : HoldStep.Release;
        }
    }
}
