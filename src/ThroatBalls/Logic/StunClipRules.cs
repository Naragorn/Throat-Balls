namespace ThroatBalls.Logic
{
    /// <summary>How the throat's stun clip is stopped.</summary>
    public enum ClipStop
    {
        /// <summary>Nothing of the mod's plays: leave the animator alone.</summary>
        None,

        /// <summary>Creature.StopAnimation: the game's dynamic clip flag is still up.</summary>
        Game,

        /// <summary>The flag is down but the stun loop still runs: what StopAnimation does, written to the animator directly.</summary>
        Animator,
    }

    /// <summary>
    /// Stopping the throat's stun clip (HumanStun: start, loop, end), v0.8.4.
    ///
    /// Read in the decompiled ThunderRoad.dll 1.4.0: Creature.StopAnimation clears DynamicLoop/DynamicLoop3 (and sets
    /// the DynamicInterrupt trigger) only while isPlayingDynamicAnimation is set, and Creature.UpdateDynamicAnimation
    /// clears that flag whenever IsBusy is false, which BusyState writes on a busy state's exit even while a dynamic
    /// clip plays. So the mod's StopAnimation at the Down's start (throat, then groin) or at the throat's end could do
    /// nothing and leave the stun loop playing: a standing full-body clip over the lying pose. Seen in the headset log
    /// of 2026-12-03 by Heel of Achilles (#-409936, StunLoop with the flag down for 15 s after "Throat end (hit
    /// again)"); fixed there for crawlers in AchillesBAS v0.8.24, here at the stop itself.
    /// </summary>
    public static class StunClipRules
    {
        /// <param name="played">The mod played the stun in this reaction and has not stopped it.</param>
        /// <param name="flagUp">Creature.isPlayingDynamicAnimation.</param>
        /// <param name="stunOnLayer">The animator's loop override is one of the stun's clips and DynamicLoop3 is still set.</param>
        public static ClipStop Stop(bool played, bool flagUp, bool stunOnLayer)
        {
            if (!played || !stunOnLayer)
            {
                return ClipStop.None;
            }
            return flagUp ? ClipStop.Game : ClipStop.Animator;
        }
    }
}
