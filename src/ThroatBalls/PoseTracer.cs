using System.Globalization;
using System.Text;
using ThroatBalls.Logic;
using ThunderRoad;
using UnityEngine;

namespace ThroatBalls
{
    /// <summary>
    /// Pose Trace (Debug), the frame-wise check of the state-change rules (flicker scan 2026-11-30): every frame while he
    /// reacts or lets go, the body's values go to the log as a POSE line, and a jump from one frame to the next is logged
    /// as POSE JUMP (<see cref="PoseTrace"/>). The animator's Height and Injured and the IK hand weights are checked
    /// whenever Debug Logging or Pose Trace is on, as long as he stands (Ragdoll.SetState writes the height itself); the
    /// head, hands and hips only with Pose Trace, while he reacts and stands. A reaction's first frame is compared with
    /// what was shown just before the hit (<see cref="Before"/>).
    /// </summary>
    internal static class PoseTracer
    {
        private static readonly StringBuilder Text = new StringBuilder(256);

        private static bool On => ModOptions.PoseTrace || ModOptions.DebugLogging;

        /// <summary>A reaction starts: what is shown now, before the knock-out, is the frame its first frame follows.</summary>
        public static void Before(Reaction r)
        {
            if (On && !r.LastSample.Valid)
            {
                r.LastSample = Take(r.Creature, ModOptions.PoseTrace);
                r.LastSample.Reacting = true;
            }
        }

        /// <summary>After the body's step of this frame. The first frame with nothing left to watch is still checked: an end that gives everything back at once shows there.</summary>
        public static void Frame(Reaction r, float now, float dt)
        {
            var watching = r.State.IsActive || !r.BodySettled;
            if (!On || (!watching && !r.LastSample.Valid))
            {
                r.LastSample.Valid = false;
                return;
            }
            var trace = ModOptions.PoseTrace;
            var sample = Take(r.Creature, trace);
            var phase = r.State.IsActive ? r.State.Kind.ToString() : (watching ? "let go" : "done");
            if (r.LastSample.Valid)
            {
                Check(r, r.LastSample, sample, dt, phase, trace && r.LastSample.Reacting);
            }
            if (trace)
            {
                ModLog.Info(Line(r, sample, now, phase));
            }
            sample.Reacting = r.State.IsActive;
            sample.Valid = watching;
            r.LastSample = sample;
        }

        private static PoseSample Take(Creature creature, bool bones)
        {
            var sample = new PoseSample
            {
                Valid = true,
                Height = creature.GetAnimatorHeightRatio(),
                Injured = ReactionBody.ReadInjured(creature),
                Standing = creature.ragdoll != null && creature.ragdoll.state == Ragdoll.State.Standing,
                State = creature.ragdoll != null ? creature.ragdoll.state : Ragdoll.State.Disabled,
            };
            if (creature.ragdoll != null && creature.ragdoll.ik is IKControllerFIK ik)
            {
                sample.LeftWeight = ik.GetHandPositionWeight(Side.Left);
                sample.RightWeight = ik.GetHandPositionWeight(Side.Right);
            }
            if (bones && creature.ragdoll != null)
            {
                var root = creature.transform;
                sample.Head = Local(root, creature.ragdoll.headPart);
                sample.LeftHand = Local(root, creature.handLeft);
                sample.RightHand = Local(root, creature.handRight);
                sample.Hips = Local(root, GameAdapters.HipsOf(creature));
            }
            return sample;
        }

        private static Vec3 Local(Transform root, Component part)
        {
            return part != null ? GameAdapters.ToVec3(root.InverseTransformPoint(part.transform.position)) : Vec3.Zero;
        }

        private static void Check(Reaction r, PoseSample last, PoseSample now, float dt, string phase, bool bones)
        {
            var standing = last.Standing && now.Standing;
            if (PoseTrace.StandingChanged(last.Standing, now.Standing))
            {
                // Ragdoll.SetState writes the height itself: not a jump of the mod's curve, but shown, so it is named.
                ModLog.Info("POSE STATE | " + GameAdapters.Label(r.Creature) + " | " + phase + " | ragdoll " + last.State + " -> " + now.State
                    + " | height " + F3(last.Height) + " -> " + F3(now.Height) + " | injured " + F3(last.Injured) + " -> " + F3(now.Injured)
                    + (r.HoldsPhysics ? " | physics held" : string.Empty));
            }
            if (standing)
            {
                Value(r, phase, "height", last.Height, now.Height, dt, !r.Pose.Height.Lost);
                Value(r, phase, "injured", last.Injured, now.Injured, dt, !r.Pose.Injured.Lost);
            }
            Value(r, phase, "left hand weight", last.LeftWeight, now.LeftWeight, dt, r.Left.Anchor != null);
            Value(r, phase, "right hand weight", last.RightWeight, now.RightWeight, dt, r.Right.Anchor != null);
            if (bones && standing)
            {
                Bone(r, phase, "head", last.Head, now.Head, dt);
                Bone(r, phase, "left hand", last.LeftHand, now.LeftHand, dt);
                Bone(r, phase, "right hand", last.RightHand, now.RightHand, dt);
                Bone(r, phase, "hips", last.Hips, now.Hips, dt);
            }
        }

        /// <param name="mods">The mod still has this value; otherwise something else set it (a grab, the game), named in the line.</param>
        private static void Value(Reaction r, string phase, string what, float before, float after, float dt, bool mods)
        {
            if (PoseTrace.ValueJumped(before, after, dt))
            {
                ModLog.Info("POSE JUMP | " + GameAdapters.Label(r.Creature) + " | " + phase + " | " + what + " " + F3(before) + " -> " + F3(after)
                    + " in " + F3(dt) + " s" + (mods ? string.Empty : " (set by something else)"));
            }
        }

        private static void Bone(Reaction r, string phase, string what, Vec3 before, Vec3 after, float dt)
        {
            if (PoseTrace.BoneJumped(before, after, dt))
            {
                ModLog.Info("POSE JUMP | " + GameAdapters.Label(r.Creature) + " | " + phase + " | " + what + " moved "
                    + F3(Vec3.Distance(before, after)) + " m in " + F3(dt) + " s (" + V(before) + " -> " + V(after) + ")");
            }
        }

        private static string Line(Reaction r, PoseSample s, float now, string phase)
        {
            Text.Length = 0;
            Text.Append("POSE | ").Append(GameAdapters.Label(r.Creature)).Append(" | ").Append(phase)
                .Append(" | t ").Append(F3(now))
                .Append(" | h ").Append(F3(s.Height))
                .Append(" | inj ").Append(F3(s.Injured))
                .Append(" | wl ").Append(F3(s.LeftWeight))
                .Append(" | wr ").Append(F3(s.RightWeight))
                .Append(s.Standing ? " | standing" : " | ragdoll")
                .Append(" | head ").Append(V(s.Head))
                .Append(" | lh ").Append(V(s.LeftHand))
                .Append(" | rh ").Append(V(s.RightHand))
                .Append(" | hips ").Append(V(s.Hips));
            return Text.ToString();
        }

        private static string F3(float value) => value.ToString("0.000", CultureInfo.InvariantCulture);

        private static string V(Vec3 v) => F3(v.X) + "," + F3(v.Y) + "," + F3(v.Z);
    }
}
