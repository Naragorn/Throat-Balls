using System;

namespace ThroatBalls.Logic
{
    /// <summary>How the combo brings the NPC down. Keep <see cref="CurlUp"/> first (enum default).</summary>
    public enum FallStyle
    {
        /// <summary>Animated: it sinks to the ground in the game's injured lying pose, hands kept at the groin.</summary>
        CurlUp = 0,

        /// <summary>Physics: it drops as a ragdoll (the game's own knock-down) and gets up by itself after the time.</summary>
        Ragdoll = 1,
    }

    /// <summary>When the NPC lets its weapons fall. Keep <see cref="WhenTheyGoDown"/> first (enum default).</summary>
    public enum DropWeapons
    {
        WhenTheyGoDown = 0,
        Always = 1,
        Never = 2,
    }

    /// <summary>Where the hands go.</summary>
    public enum BodyTarget
    {
        None,
        Throat,
        Groin,
    }

    /// <summary>Tuning values, all of them Mod Menu settings. Heights are the game's animator height (1 = standing).</summary>
    public sealed class PoseSettings
    {
        public float GroinCrouchHeight;
        public float LyingHeight;
        public float FallTime;
        public float GetUpTime;
        public FallStyle FallStyle;
        public DropWeapons DropWeapons;
    }

    /// <summary>The body over the course of a reaction: height, the moment of the fall, hands, weapons, voice.</summary>
    public static class PoseRules
    {
        /// <summary>Seconds to bend over after the hit (a reflex, not a setting).</summary>
        public const float BendTime = 0.3f;

        /// <summary>
        /// The animator height at <paramref name="elapsed"/> seconds into a reaction with
        /// <paramref name="remaining"/> seconds left: down by the bend and the fall, up over the get-up time at the end.
        /// <paramref name="startHeight"/> is the height he had when this reaction started.
        /// <paramref name="restHeight"/> is the height he had before the mod touched it: 1 standing, lower when
        /// something else holds him down (a crippled man crawling, a duck). He returns there and never rises above it.
        /// </summary>
        public static float BodyHeight(ReactionKind kind, float elapsed, float remaining, PoseSettings settings, float startHeight = 1f, float restHeight = 1f)
        {
            if (kind != ReactionKind.Groin && kind != ReactionKind.Down)
            {
                // The throat stands: from where he is (bent over from the groin, a duck) back up in a reflex, never in
                // one frame (v0.7.1 jumped from the bend to standing in the next frame).
                return Lerp(startHeight, restHeight, elapsed / BendTime);
            }
            var crouch = Math.Min(settings.GroinCrouchHeight, restHeight);
            // From where he is: a man already lower than the bend (bent over, ducking, crawling) never rises into it.
            var bend = Math.Min(startHeight, crouch);
            var down = Lerp(startHeight, bend, elapsed / BendTime);
            var low = bend;
            if (kind == ReactionKind.Down)
            {
                if (settings.FallStyle == FallStyle.Ragdoll)
                {
                    // The ragdoll takes over at the end of the fall; the game stands it up at normal height.
                    return IsDown(kind, elapsed, settings) ? restHeight : down;
                }
                low = Math.Min(settings.LyingHeight, bend);
                if (elapsed > BendTime)
                {
                    down = Lerp(bend, low, settings.FallTime > 0f ? (elapsed - BendTime) / settings.FallTime : 1f);
                }
            }
            // A reaction shorter than Get Up Time gets up over the time it has: the rise never starts above him.
            var getUp = GetUpWithin(elapsed, remaining, settings);
            var up = getUp > 0f ? Lerp(restHeight, low, remaining / getUp) : (remaining > 0f ? low : restHeight);
            return Math.Min(restHeight, Math.Max(down, up));
        }

        /// <summary>Get Up Time, or the whole reaction (<paramref name="elapsed"/> + <paramref name="remaining"/>) when that is shorter.</summary>
        private static float GetUpWithin(float elapsed, float remaining, PoseSettings settings)
        {
            return Math.Min(settings.GetUpTime, Math.Max(0f, elapsed) + Math.Max(0f, remaining));
        }

        /// <summary>
        /// How far he is curled up (0 to 1) in the Curl Up fall: the game's injured lying pose (the animator's Injured)
        /// comes in over the fall, after the bend, and goes over the get-up time at the end, in step with the height.
        /// v0.7.1 switched it on at the end of the bend and off at the end, each in one frame. Ragdoll and the other
        /// reactions: 0.
        /// </summary>
        public static float Curl(ReactionKind kind, float elapsed, float remaining, PoseSettings settings)
        {
            if (kind != ReactionKind.Down || settings.FallStyle != FallStyle.CurlUp)
            {
                return 0f;
            }
            var falling = settings.FallTime > 0f ? Clamp01((elapsed - BendTime) / settings.FallTime) : (elapsed > BendTime ? 1f : 0f);
            var getUp = GetUpWithin(elapsed, remaining, settings);
            var rising = getUp > 0f ? Clamp01(remaining / getUp) : (remaining > 0f ? 1f : 0f);
            return Math.Min(falling, rising);
        }

        /// <summary>
        /// How long letting go takes after a reaction ended before its curve was back (hit again, the mod turned off): a
        /// man on the ground gets up over Get Up Time, otherwise he straightens up in a reflex.
        /// </summary>
        public static float LetGoTime(ReactionKind kind, PoseSettings settings) => kind == ReactionKind.Down ? settings.GetUpTime : BendTime;

        /// <summary>From <paramref name="from"/> to <paramref name="to"/> over <paramref name="duration"/> seconds; at once when it has none.</summary>
        public static float Ease(float from, float to, float elapsed, float duration) => duration > 0f ? Lerp(from, to, elapsed / duration) : to;

        /// <summary>The combo's NPC is on the ground from the end of the bend and the fall.</summary>
        public static bool IsDown(ReactionKind kind, float elapsed, PoseSettings settings)
        {
            return kind == ReactionKind.Down && elapsed >= BendTime + settings.FallTime - 1e-4f;
        }

        public static bool DropsWeapons(ReactionKind kind, DropWeapons drop)
        {
            if (kind == ReactionKind.None)
            {
                return false;
            }
            switch (drop)
            {
                case DropWeapons.Always:
                    return true;
                case DropWeapons.Never:
                    return false;
                default:
                    return kind == ReactionKind.Down;
            }
        }

        public static BodyTarget HandsTo(ReactionKind kind)
        {
            switch (kind)
            {
                case ReactionKind.Throat:
                    return BodyTarget.Throat;
                case ReactionKind.Groin:
                case ReactionKind.Down:
                    return BodyTarget.Groin;
                default:
                    return BodyTarget.None;
            }
        }

        /// <summary>
        /// Where a hand rests, from the hurt spot's center, in the NPC's own directions: X to its right, Y up,
        /// Z forward. Both hands side by side, just in front of the spot so they lie on it rather than in it.
        /// </summary>
        public static Vec3 HandOffset(BodyTarget target, bool leftHand)
        {
            var side = leftHand ? -1f : 1f;
            switch (target)
            {
                case BodyTarget.Throat:
                    return new Vec3(side * 0.03f, 0f, 0.04f);
                case BodyTarget.Groin:
                    return new Vec3(side * 0.05f, 0f, 0.05f);
                default:
                    return Vec3.Zero;
            }
        }

        /// <summary>
        /// The voice line at the start (the game's dialog ids, present in every human male voice). The throat and the
        /// groin start play the game clips of <see cref="GameSounds"/> instead; these lines are what is left when those
        /// did not load. breathlessdeath is the same group as the throat clips, so the throat still chokes.
        /// </summary>
        public static string StartSound(ReactionKind kind)
        {
            switch (kind)
            {
                case ReactionKind.Throat:
                    return "breathlessdeath";
                case ReactionKind.Groin:
                case ReactionKind.Down:
                    return "hit";
                default:
                    return null;
            }
        }

        /// <summary>The voice line repeated while it lasts (the groin's heavy breathing is always this line).</summary>
        public static string RepeatSound(ReactionKind kind)
        {
            switch (kind)
            {
                case ReactionKind.Throat:
                    return "breathlessdeath";
                case ReactionKind.Groin:
                case ReactionKind.Down:
                    return "heavybreath";
                default:
                    return null;
            }
        }

        /// <summary>Quiet between the end of one choke and the next (Nadi 2026-11-26: "mit entsprechenden abständen").</summary>
        public const float ChokePause = 0.6f;

        /// <summary>How long a choke counts when its length is unknown (the voice's own line): about the shipped file's.</summary>
        public const float UnknownChokeLength = 1.5f;

        /// <summary>
        /// Another throat sound is due: <paramref name="played"/> so far (the first at the hit) is at most
        /// <paramref name="repeats"/>, and the last one (<paramref name="lastLength"/> s) plus <see cref="ChokePause"/> is over.
        /// </summary>
        public static bool ChokeDue(int played, int repeats, float sinceLast, float lastLength)
        {
            return played >= 1 && played <= repeats && sinceLast >= lastLength + ChokePause;
        }

        /// <summary>When the last of the throat sounds ends, the last one having started at <paramref name="lastAt"/>: the throat reaction lasts at least that long.</summary>
        public static float ChokesEnd(float lastAt, int played, int repeats, float lastLength)
        {
            var left = System.Math.Max(0, repeats + 1 - played);
            return lastAt + lastLength + (left * (ChokePause + lastLength));
        }

        public static bool GroanDue(float lastGroanAt, float now, float interval)
        {
            return interval > 0f && now - lastGroanAt >= interval;
        }

        private static float Lerp(float from, float to, float t)
        {
            return from + (to - from) * Clamp01(t);
        }

        private static float Clamp01(float t) => t < 0f ? 0f : (t > 1f ? 1f : t);
    }
}
