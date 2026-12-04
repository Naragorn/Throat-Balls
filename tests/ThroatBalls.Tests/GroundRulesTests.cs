using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Whether a man counts as down when he is hit (<see cref="GroundRules"/>), and where his throat and groin are on a
    /// body that lies, sits or stands (<see cref="GroundZones"/>).
    /// </summary>
    public class GroundRulesTests
    {
        [Fact]
        public void A_knocked_over_ragdoll_is_down_wherever_his_hips_are()
        {
            Assert.Equal(Ground.Ragdoll, GroundRules.Judge(RagdollPose.Destabilized, false, false, 0.15f));
            Assert.Equal(Ground.Ragdoll, GroundRules.Judge(RagdollPose.Destabilized, false, false, 1.0f));
            Assert.Equal(Ground.Ragdoll, GroundRules.Judge(RagdollPose.Destabilized, false, false, float.NaN));
        }

        [Fact]
        public void A_limp_unconscious_ragdoll_is_down()
        {
            Assert.Equal(Ground.Ragdoll, GroundRules.Judge(RagdollPose.Inert, false, false, 0.2f));
        }

        [Theory]
        [InlineData(0.13f)] // this mod's Curl Up Down, the Achilles crawl lying
        [InlineData(0.30f)] // sitting
        [InlineData(0.50f)] // the highest crawl the play logs show at 95 %
        public void An_animated_body_with_low_hips_is_down(float hips)
        {
            Assert.Equal(Ground.Low, GroundRules.Judge(RagdollPose.Animated, false, false, hips));
            Assert.True(GroundRules.IsDown(Ground.Low));
        }

        [Theory]
        [InlineData(0.51f)]
        [InlineData(0.72f)] // bent over from a groin hit
        [InlineData(1.06f)] // standing
        public void An_animated_body_with_higher_hips_is_up(float hips)
        {
            Assert.Equal(Ground.Up, GroundRules.Judge(RagdollPose.Animated, false, false, hips));
            Assert.False(GroundRules.IsDown(Ground.Up));
        }

        [Fact]
        public void Unknown_hips_count_as_up()
        {
            Assert.Equal(Ground.Up, GroundRules.Judge(RagdollPose.Animated, false, false, float.NaN));
        }

        [Fact]
        public void A_man_getting_up_is_no_longer_down()
        {
            Assert.Equal(Ground.GettingUp, GroundRules.Judge(RagdollPose.Animated, standingUp: true, ownGetUp: false, 0.2f));
            Assert.Equal(Ground.GettingUp, GroundRules.Judge(RagdollPose.Destabilized, standingUp: true, ownGetUp: false, 0.2f));
            Assert.Equal(Ground.GettingUp, GroundRules.Judge(RagdollPose.Animated, standingUp: false, ownGetUp: true, 0.2f));
            Assert.False(GroundRules.IsDown(Ground.GettingUp));
            Assert.True(GroundRules.IsDown(Ground.Ragdoll));
        }

        // ---- Zones on the body's own frame --------------------------------------------------------------

        private static LowBlowSettings Zones() => LowBlowClassifierTests.Settings();

        // The pelvis tips 14.5 degrees: the hips bone's forward is his front tipped down, its right is down tipped back.
        private static readonly float C = (float)System.Math.Cos(GroundZones.PelvisTilt * System.Math.PI / 180.0);
        private static readonly float S = (float)System.Math.Sin(GroundZones.PelvisTilt * System.Math.PI / 180.0);

        /// <summary>A body whose front, up and right are given: the hips bone's axes as the game's rig has them.</summary>
        internal static BodyPoints Body(Vec3 neck, Vec3 hips, Vec3 front, Vec3 up, Vec3 right)
        {
            return new BodyPoints(neck, hips, (front * C) - (up * S), (front * -S) - (up * C), right);
        }

        /// <summary>A man standing at the origin facing +Z: neck 1.5 m, hips 1.0 m.</summary>
        internal static BodyPoints Standing() => Body(new Vec3(0f, 1.5f, 0f), new Vec3(0f, 1.0f, 0f), new Vec3(0f, 0f, 1f), Vec3.Up, new Vec3(1f, 0f, 0f));

        /// <summary>A man on his back along +Z (head at +Z), face up, hips 0.15 m above the floor; his right side is -X.</summary>
        internal static BodyPoints OnHisBack() => Body(new Vec3(0f, 0.15f, 0.5f), new Vec3(0f, 0.15f, 0f), Vec3.Up, new Vec3(0f, 0f, 1f), new Vec3(-1f, 0f, 0f));

        /// <summary>A man sitting on the floor facing +Z, leaning back 30 degrees (spine and pelvis together).</summary>
        internal static BodyPoints Sitting()
        {
            var up = new Vec3(0f, 0.866f, -0.5f);
            var front = new Vec3(0f, 0.5f, 0.866f);
            return Body(new Vec3(0f, 0.15f, 0f) + (up * 0.5f), new Vec3(0f, 0.15f, 0f), front, up, new Vec3(1f, 0f, 0f));
        }

        private static void Near(Vec3 expected, Vec3 actual, float within = 0.001f)
        {
            Assert.True(Vec3.Distance(expected, actual) < within, "expected " + expected + ", got " + actual);
        }

        [Fact]
        public void Standing_the_body_frame_puts_the_zones_where_the_upright_zones_are()
        {
            var body = Standing();
            Assert.True(GroundZones.TryFrame(body, out var frame));

            Near(LowBlowZones.ThroatCenter(body.Neck, new Vec3(0f, 0f, 1f), Zones()), GroundZones.ThroatCenter(body.Neck, frame, Zones()));
            Near(LowBlowZones.GroinCenter(body.Hips, new Vec3(0f, 0f, 1f), Zones()), GroundZones.GroinCenter(body.Hips, frame, Zones()));
        }

        [Fact]
        public void The_hips_bone_axes_measured_standing_give_the_upright_frame_within_a_centimetre()
        {
            // Harness 2026-12-04, a standing HumanMale facing +X: forward (0.97, -0.25, -0.05), right (-0.25, -0.97, 0.00),
            // up (-0.05, 0.01, -1.00); neck 0.5 m above the hips.
            var body = new BodyPoints(new Vec3(0f, 1.5f, 0f), new Vec3(0f, 1f, 0f), new Vec3(0.97f, -0.25f, -0.05f), new Vec3(-0.25f, -0.97f, 0f), new Vec3(-0.05f, 0.01f, -1f));
            Assert.True(GroundZones.TryFrame(body, out var frame));

            var facing = new Vec3(1f, 0f, -0.05f);
            Near(LowBlowZones.GroinCenter(body.Hips, facing, Zones()), GroundZones.GroinCenter(body.Hips, frame, Zones()), 0.01f);
            Near(LowBlowZones.ThroatCenter(body.Neck, facing, Zones()), GroundZones.ThroatCenter(body.Neck, frame, Zones()), 0.01f);
        }

        [Fact]
        public void On_his_back_the_throat_is_above_the_neck_and_the_groin_above_and_toward_the_feet()
        {
            var body = OnHisBack();
            Assert.True(GroundZones.TryFrame(body, out var frame));

            Near(new Vec3(0f, 1f, 0f), frame.PelvisFront);
            Near(new Vec3(0f, 0f, -1f), frame.PelvisDown);
            Near(new Vec3(0f, 1f, 0f), frame.NeckFront);
            Near(new Vec3(0f, 0f, 1f), frame.SpineUp);
            // Throat: 5 cm toward the sky (forward offset), 5 cm toward the head (height offset).
            Near(new Vec3(0f, 0.20f, 0.55f), GroundZones.ThroatCenter(body.Neck, frame, Zones()));
            // Groin: 8 cm toward the sky, 8 cm toward the feet (height offset -8 cm = down his pelvis).
            Near(new Vec3(0f, 0.23f, -0.08f), GroundZones.GroinCenter(body.Hips, frame, Zones()));
        }

        [Fact]
        public void Sitting_leaning_back_the_groin_lies_forward_and_above_the_floor()
        {
            var body = Sitting();
            Assert.True(GroundZones.TryFrame(body, out var frame));

            var groin = GroundZones.GroinCenter(body.Hips, frame, Zones());

            // Upright the zone would sit 8 cm straight below the hips, 7 cm above the floor; the tipped pelvis moves it
            // forward (front 8 cm, down-forward 8 cm) and keeps it higher.
            Assert.InRange(groin.Y, 0.10f, 0.16f);
            Assert.InRange(groin.Z, 0.10f, 0.12f);
        }

        [Fact]
        public void Without_a_spine_there_is_no_frame()
        {
            var body = Standing();
            var flat = new BodyPoints(body.Hips, body.Hips, body.PelvisForward, body.PelvisRight, body.PelvisUp);

            Assert.False(GroundZones.TryFrame(flat, out _));
        }

        [Fact]
        public void Without_pelvis_axes_there_is_no_frame()
        {
            var body = Standing();

            Assert.False(GroundZones.TryFrame(new BodyPoints(body.Neck, body.Hips, Vec3.Zero, body.PelvisRight, body.PelvisUp), out _));
            Assert.False(GroundZones.TryFrame(new BodyPoints(body.Neck, body.Hips, body.PelvisForward, Vec3.Zero, body.PelvisUp), out _));
            // His side along his spine gives no front for the neck.
            Assert.False(GroundZones.TryFrame(new BodyPoints(body.Neck, body.Hips, body.PelvisForward, body.PelvisRight, Vec3.Up), out _));
        }

        [Fact]
        public void Cross_follows_unity_right_up_forward()
        {
            Near(new Vec3(0f, 0f, 1f), Vec3.Cross(new Vec3(1f, 0f, 0f), Vec3.Up));
        }
    }
}
