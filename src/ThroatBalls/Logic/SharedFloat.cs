using System;

namespace ThroatBalls.Logic
{
    /// <summary>What the mod does with a shared animator value this frame.</summary>
    public enum ShareAction
    {
        None,

        /// <summary>Write the value.</summary>
        Write,

        /// <summary>It no longer reads what the mod left there: something else set it. The mod lets go of it.</summary>
        TakenOver,
    }

    /// <summary>
    /// An animator value the mod shares with the game and other mods: Height (the Achilles crawl, the defense's duck, a
    /// grab, the ragdoll) and Injured (the Achilles crawl, burning). The mod writes it only while it wants another value
    /// than where he rests, writes the rest value once on the way back, then lets go. Before each write it checks that
    /// the value still reads what it left there (its last write, or the rest value before its first): if not, something
    /// else set it, and the mod leaves it to them for the rest of the reaction and gives nothing back.
    /// v0.7.1 only looked while it held him below his rest height, so wherever its curve sat on the rest value (the
    /// ragdoll fall, a man already lower than the bend) it wrote every frame without looking.
    /// </summary>
    public sealed class SharedFloat
    {
        /// <summary>A read this far from what the mod left there: someone else wrote it.</summary>
        public const float Tolerance = 0.01f;

        /// <summary>This close to the rest value counts as back at rest.</summary>
        public const float RestTolerance = 0.005f;

        public SharedFloat(float rest)
        {
            Rest = rest;
            Last = rest;
        }

        /// <summary>Where he is without the mod; he returns there.</summary>
        public float Rest { get; private set; }

        /// <summary>What the mod wrote last.</summary>
        public float Last { get; private set; }

        /// <summary>The mod holds it: its last write is what should read back.</summary>
        public bool Owned { get; private set; }

        /// <summary>Something else took it in this reaction: no more writes until the next one.</summary>
        public bool Lost { get; private set; }

        /// <summary>What it holds now: its last write, or the rest value.</summary>
        public float Holding => Owned ? Last : Rest;

        /// <summary>
        /// A reaction starts. <paramref name="readBefore"/> is the value before the knock-out (what was shown),
        /// <paramref name="readAfter"/> after it (the game's own reset: the defense lets go of its duck). A hold the mod
        /// still has keeps its rest value; otherwise he rests where the knock-out left him. Returns where the new curve
        /// starts: what was shown, so the knock-out's reset never reaches a frame.
        /// </summary>
        public float Begin(float readBefore, float readAfter)
        {
            if (Owned && !Reads(readBefore, Last))
            {
                Owned = false;
            }
            var start = Owned ? Last : readBefore;
            if (!Owned)
            {
                Rest = readAfter;
            }
            // The knock-out's own reset is not someone taking it: the first step writes the start over it.
            Last = readAfter;
            Lost = false;
            return start;
        }

        /// <summary>One frame: <paramref name="read"/> is the value now, <paramref name="desired"/> what the pose wants.</summary>
        public ShareAction Step(float read, float desired, out float value)
        {
            value = Last;
            if (Lost)
            {
                return ShareAction.None;
            }
            if (!Reads(read, Owned ? Last : Rest))
            {
                Owned = false;
                Lost = true;
                return ShareAction.TakenOver;
            }
            if (Math.Abs(desired - Rest) > RestTolerance)
            {
                Owned = true;
                Last = desired;
                value = desired;
                return ShareAction.Write;
            }
            if (Owned)
            {
                // Back at rest: the rest value exactly, once, then it is free for others.
                Owned = false;
                Last = Rest;
                value = Rest;
                return ShareAction.Write;
            }
            return ShareAction.None;
        }

        /// <summary>Handed to someone on purpose (the ragdoll takes the height at the fall): no more writes, nothing given back.</summary>
        public void HandOver()
        {
            Owned = false;
            Lost = true;
        }

        /// <summary>At once back to rest (death, despawn, the mod unloaded): true when it still holds it and must write <paramref name="value"/>.</summary>
        public bool Restore(float read, out float value)
        {
            value = Rest;
            var write = Owned && Reads(read, Last);
            Owned = false;
            Last = Rest;
            return write;
        }

        private static bool Reads(float read, float expected) => Math.Abs(read - expected) < Tolerance;
    }
}
