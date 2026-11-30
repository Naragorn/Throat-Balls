using System;

namespace ThroatBalls.Logic
{
    /// <summary>
    /// Pose Trace (Debug): what counts as a jump from one frame to the next, logged as POSE JUMP. Every curve the options
    /// allow stays below it at any frame rate (the steepest: a 0.2 s fall from 1 to 0, 5 per second; a hand reaching its
    /// spot, about 2 m/s); a value set in one frame, or a body part moved in one frame, is above it.
    /// </summary>
    public static class PoseTrace
    {
        /// <summary>An animator value (Height, Injured) or an IK weight moved more than this in one frame...</summary>
        public const float ValueJumpStep = 0.05f;

        /// <summary>...and faster than this, per second.</summary>
        public const float ValueJumpSpeed = 7.5f;

        /// <summary>A body part (head, hands, hips, in the NPC's own space) moved more than this in one frame, in metres...</summary>
        public const float BoneJumpStep = 0.08f;

        /// <summary>...and faster than this, in metres per second.</summary>
        public const float BoneJumpSpeed = 6f;

        public static bool ValueJumped(float before, float after, float dt)
        {
            return Jumped(Math.Abs(after - before), dt, ValueJumpStep, ValueJumpSpeed);
        }

        public static bool BoneJumped(Vec3 before, Vec3 after, float dt)
        {
            return Jumped(Vec3.Distance(before, after), dt, BoneJumpStep, BoneJumpSpeed);
        }

        private static bool Jumped(float step, float dt, float minStep, float maxSpeed)
        {
            return step > minStep && (dt <= 0f || step / dt > maxSpeed);
        }
    }
}
