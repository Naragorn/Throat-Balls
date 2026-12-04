namespace ThroatBalls.Logic
{
    /// <summary>What the mod does this frame with the game's brain modules it keeps listening while he reacts.</summary>
    public enum ModuleStep
    {
        None,

        /// <summary>The knock-out stopped them: put the grab module back on; the hit reaction was never taken off.</summary>
        Hook,

        /// <summary>The brain wakes or is gone: take them off, before the wake subscribes them again.</summary>
        Unhook,
    }

    /// <summary>
    /// A stunned man reacts to physics like any NPC (v0.8.5). Headset 2026-12-04: "When an enemy is stunned by throat or
    /// groin, I can no longer throw / grab / physically push him. He stands there like a stone, and even when I ram him
    /// away, the upper body collides and turns away correctly, only to warp back to its position within a second."
    ///
    /// Read in the decompiled ThunderRoad.dll 1.4.0: the knock-out (SkillDiscombobulate.BrainToggle, conscious false)
    /// calls OnBrainStop on every brain module, and BrainData.Update skips all modules while the brain is off.
    /// - The push of a hit or a shove is BrainModuleHitReaction.OnDamage -> TryPush -> SetStagger: a stagger, or at
    ///   recoil 2 Ragdoll.SetState(Destabilized). v0.8.4 took it off with the brain (KnockOutRules.ToggleHitReaction
    ///   true), so no hit staggered or knocked him over and the Standing ragdoll's springs pulled the shoved body back to
    ///   the animated pose.
    /// - The throw is BrainModuleGrabbed.OnUngrab: the last hand lets go while the held part moves faster than
    ///   grabThrowMinVelocity (2 m/s) -> Destabilized; its Refresh carries a man held with both hands (Destabilized)
    ///   and plays the choke. Off with the brain.
    /// - A grab of the neck, torso, head or shoulder steps him after the hand (HandleRagdoll.ManagedUpdate, moveStep:
    ///   Creature.UpdateStep writes locomotion.moveDirection). UpdateManager runs every ManagedUpdate before the
    ///   ThunderScripts, so the mod's own stand-still (moveDirection zero, as the game's stun) wrote over it each frame.
    /// The grab's own destabilize (HandleRagdoll: lifted by the neck or legs, the head below the hips, the force-lift
    /// conditions) needs no brain and stays the game's.
    ///
    /// Once he is down, the body is the ragdoll's: Ragdoll.SetState(Destabilized) writes Height 0, which the mod reads as
    /// taken (<see cref="SharedFloat"/>) and leaves. With the brain off nothing stands him up (BrainModuleHitReaction.
    /// OnCycle is a module cycle); he lies until the reaction ends and the woken brain gets him up the game's way.
    /// </summary>
    public static class PhysicsYield
    {
        /// <summary>The mod keeps his walking still this frame: not while the player holds him, whose grab steps him.</summary>
        public static bool HoldStill(bool grabbed, bool tkGrabbed) => !grabbed && !tkGrabbed;

        /// <summary>The modules listen exactly while the mod has his brain off; given back before the wake, or at death.</summary>
        public static ModuleStep Modules(bool hooked, bool brainOffByMod)
        {
            if (hooked == brainOffByMod)
            {
                return ModuleStep.None;
            }
            return brainOffByMod ? ModuleStep.Hook : ModuleStep.Unhook;
        }

        /// <summary>
        /// After the wake, the grab module (fresh from OnBrainStart, its StopGrab run by the unhook) sets up the grab
        /// again while the player still holds him; a man nobody holds needs none (Refresh would run StopGrab).
        /// </summary>
        public static bool RefreshGrab(bool grabbed, bool tkGrabbed) => grabbed || tkGrabbed;
    }
}
