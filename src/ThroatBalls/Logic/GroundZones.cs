using System;

namespace ThroatBalls.Logic
{
    /// <summary>Where his neck and hips are, and the hips bone's own axes (the pelvis turns with them).</summary>
    public readonly struct BodyPoints
    {
        public BodyPoints(Vec3 neck, Vec3 hips, Vec3 pelvisForward, Vec3 pelvisRight, Vec3 pelvisUp)
        {
            Neck = neck;
            Hips = hips;
            PelvisForward = pelvisForward;
            PelvisRight = pelvisRight;
            PelvisUp = pelvisUp;
        }

        public Vec3 Neck { get; }

        public Vec3 Hips { get; }

        /// <summary>The hips bone's forward axis: his front, tipped down by <see cref="GroundZones.PelvisTilt"/> standing.</summary>
        public Vec3 PelvisForward { get; }

        /// <summary>The hips bone's right axis: down toward his feet, tipped back by <see cref="GroundZones.PelvisTilt"/> standing.</summary>
        public Vec3 PelvisRight { get; }

        /// <summary>The hips bone's up axis: his own right side.</summary>
        public Vec3 PelvisUp { get; }
    }

    /// <summary>The body's own directions: the pelvis's front and down (groin), and the front and up of his neck (throat).</summary>
    public readonly struct BodyFrame
    {
        public BodyFrame(Vec3 pelvisFront, Vec3 pelvisDown, Vec3 neckFront, Vec3 spineUp)
        {
            PelvisFront = pelvisFront;
            PelvisDown = pelvisDown;
            NeckFront = neckFront;
            SpineUp = spineUp;
        }

        public Vec3 PelvisFront { get; }

        public Vec3 PelvisDown { get; }

        public Vec3 NeckFront { get; }

        public Vec3 SpineUp { get; }
    }

    /// <summary>
    /// The throat and groin zones on a man who lies, sits or crawls. The upright zones (<see cref="LowBlowZones"/>) go
    /// along his root's horizontal facing and straight up; a ragdoll leaves its root behind, and on a man on his back that
    /// put the groin into the floor and the throat beside his neck (play log 2026-12-04: every blunt hit on a downed man
    /// refused as OutsideZones). Here the same offsets go along his own body: the groin's along his pelvis (the hips
    /// bone's axes: it holds the groin however the legs lie, knees up included), the throat's along his spine (hips to
    /// neck) and toward his front. On a man standing straight both give the upright zones.
    /// </summary>
    public static class GroundZones
    {
        /// <summary>
        /// How far the hips bone's forward axis tips down from his front while he stands (degrees). Measured in the harness
        /// 2026-12-04 on two standing HumanMale: forward (0.97, -0.25, -0.05), right (-0.25, -0.97, 0.00) with his front
        /// along +X: asin(0.25) = 14.5. Untipped by this, the pelvis frame is the upright frame on a man standing straight.
        /// </summary>
        public const float PelvisTilt = 14.5f;

        private static readonly float TiltCos = (float)Math.Cos(PelvisTilt * Math.PI / 180.0);
        private static readonly float TiltSin = (float)Math.Sin(PelvisTilt * Math.PI / 180.0);

        /// <summary>The frame of his body; false when the points give none (neck on the hips, no pelvis axes).</summary>
        public static bool TryFrame(BodyPoints body, out BodyFrame frame)
        {
            frame = default;
            var forward = body.PelvisForward.Normalized;
            var right = body.PelvisRight.Normalized;
            var up = (body.Neck - body.Hips).Normalized;
            var side = body.PelvisUp;
            var neckRight = (side - (up * Vec3.Dot(side, up))).Normalized;
            if (forward.Equals(Vec3.Zero) || right.Equals(Vec3.Zero) || up.Equals(Vec3.Zero) || neckRight.Equals(Vec3.Zero))
            {
                return false;
            }
            var pelvisFront = ((forward * TiltCos) - (right * TiltSin)).Normalized;
            var pelvisDown = ((forward * TiltSin) + (right * TiltCos)).Normalized;
            // Unity's own frame: Cross(right, up) = forward.
            var neckFront = Vec3.Cross(neckRight, up);
            frame = new BodyFrame(pelvisFront, pelvisDown, neckFront, up);
            return true;
        }

        public static Vec3 ThroatCenter(Vec3 neck, BodyFrame frame, LowBlowSettings settings)
        {
            return neck + (frame.NeckFront * settings.ThroatForwardOffset) + (frame.SpineUp * settings.ThroatHeightOffset);
        }

        /// <summary>The groin's height offset (negative = lower) goes down his pelvis: -8 cm = 8 cm toward his feet.</summary>
        public static Vec3 GroinCenter(Vec3 hips, BodyFrame frame, LowBlowSettings settings)
        {
            return hips + (frame.PelvisFront * settings.GroinForwardOffset) - (frame.PelvisDown * settings.GroinHeightOffset);
        }
    }
}
