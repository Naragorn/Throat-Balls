using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Hits on a man who lies on the ground (Hits While Down): the zones follow his body, the front check is left out,
    /// every other rule stays. Off, or a man on his feet: the upright zones, as before.
    /// Play log 2026-12-04, the "before": every blunt hit on a downed man was refused as OutsideZones (groin zone 0.14 to
    /// 0.21 m from a sitting crawler's hit, throat zone 0.15 to 0.32 m from a ragdoll's).
    /// </summary>
    public class GroundHitTests
    {
        private static LowBlowSettings Settings(bool hitsWhileDown = true)
        {
            var s = LowBlowClassifierTests.Settings();
            s.HitsWhileDown = hitsWhileDown;
            return s;
        }

        private static LowBlowInput Lying(Vec3 contact, BodyPoints body)
        {
            var input = LowBlowClassifierTests.Punch(contact);
            input.IsDown = true;
            input.Neck = body.Neck;
            input.Hips = body.Hips;
            input.HasPelvis = true;
            input.PelvisForward = body.PelvisForward;
            input.PelvisRight = body.PelvisRight;
            input.PelvisUp = body.PelvisUp;
            // The creature's root still faces where he stood; the player stands at his feet, behind that facing.
            input.TargetForward = new Vec3(0f, 0f, 1f);
            input.AttackerPosition = new Vec3(0f, 0f, -1.2f);
            return input;
        }

        private static Vec3 GroinOnTheGround(BodyPoints body)
        {
            GroundZones.TryFrame(body, out var frame);
            return GroundZones.GroinCenter(body.Hips, frame, Settings());
        }

        private static Vec3 ThroatOnTheGround(BodyPoints body)
        {
            GroundZones.TryFrame(body, out var frame);
            return GroundZones.ThroatCenter(body.Neck, frame, Settings());
        }

        [Fact]
        public void Groin_hit_on_a_man_on_his_back_counts_from_any_side()
        {
            var body = GroundRulesTests.OnHisBack();

            var result = LowBlowClassifier.Classify(Lying(GroinOnTheGround(body), body), Settings());

            Assert.True(result.IsHit);
            Assert.Equal(HitZone.Groin, result.HitZone);
            Assert.True(result.OnGround);
            Assert.True(float.IsNaN(result.AngleFromFront));
        }

        [Fact]
        public void Throat_hit_on_a_man_on_his_back_counts()
        {
            var body = GroundRulesTests.OnHisBack();

            var result = LowBlowClassifier.Classify(Lying(ThroatOnTheGround(body), body), Settings());

            Assert.Equal(HitZone.Throat, result.HitZone);
            Assert.True(result.OnGround);
        }

        [Fact]
        public void Off_the_same_hit_is_judged_with_the_upright_zones_and_misses_as_before()
        {
            var body = GroundRulesTests.OnHisBack();

            var result = LowBlowClassifier.Classify(Lying(GroinOnTheGround(body), body), Settings(hitsWhileDown: false));

            Assert.False(result.IsHit);
            Assert.Equal(LowBlowRejection.OutsideZones, result.Rejection);
            Assert.False(result.OnGround);
        }

        [Fact]
        public void A_man_on_his_feet_keeps_the_upright_zones_and_the_front_check()
        {
            var input = LowBlowClassifierTests.Punch(LowBlowZones.GroinCenter(new Vec3(0f, 1f, 0f), new Vec3(0f, 0f, 1f), Settings()));
            input.AttackerPosition = new Vec3(0f, 0f, -1f);

            var result = LowBlowClassifier.Classify(input, Settings());

            Assert.Equal(LowBlowRejection.NotFromTheFront, result.Rejection);
            Assert.False(result.OnGround);
        }

        [Fact]
        public void Down_without_pelvis_axes_falls_back_to_the_upright_zones()
        {
            var body = GroundRulesTests.OnHisBack();
            var input = Lying(GroinOnTheGround(body), body);
            input.HasPelvis = false;

            var result = LowBlowClassifier.Classify(input, Settings());

            Assert.Equal(LowBlowRejection.OutsideZones, result.Rejection);
        }

        [Fact]
        public void A_miss_beside_the_groin_on_the_ground_is_outside_the_zones()
        {
            var body = GroundRulesTests.OnHisBack();
            var beside = GroinOnTheGround(body) + new Vec3(0.2f, 0f, 0f);

            var result = LowBlowClassifier.Classify(Lying(beside, body), Settings());

            Assert.Equal(LowBlowRejection.OutsideZones, result.Rejection);
            Assert.Equal(HitZone.Groin, result.NearestZone);
        }

        [Fact]
        public void Metal_on_the_groin_still_protects_on_the_ground()
        {
            var body = GroundRulesTests.OnHisBack();
            var input = Lying(GroinOnTheGround(body), body);
            input.GroinHasMetal = true;

            Assert.Equal(LowBlowRejection.MetalArmor, LowBlowClassifier.Classify(input, Settings()).Rejection);
        }

        [Fact]
        public void A_woman_on_the_ground_is_refused_with_men_only()
        {
            var body = GroundRulesTests.OnHisBack();
            var input = Lying(GroinOnTheGround(body), body);
            input.TargetIsMale = false;

            Assert.Equal(LowBlowRejection.NotMale, LowBlowClassifier.Classify(input, Settings()).Rejection);
        }

        [Fact]
        public void A_dead_man_on_the_ground_is_refused()
        {
            var body = GroundRulesTests.OnHisBack();
            var input = Lying(GroinOnTheGround(body), body);
            input.TargetIsKilled = true;

            Assert.Equal(LowBlowRejection.TargetDead, LowBlowClassifier.Classify(input, Settings()).Rejection);
        }

        [Fact]
        public void A_slash_on_the_ground_is_still_not_allowed()
        {
            var body = GroundRulesTests.OnHisBack();
            var input = Lying(GroinOnTheGround(body), body);
            input.DamageType = HitDamageType.Slash;

            Assert.Equal(LowBlowRejection.HitNotAllowed, LowBlowClassifier.Classify(input, Settings()).Rejection);
        }

        [Fact]
        public void Groin_hits_off_still_refuse_the_groin_on_the_ground()
        {
            var body = GroundRulesTests.OnHisBack();
            var settings = Settings();
            settings.GroinEnabled = false;

            Assert.Equal(LowBlowRejection.ZoneTurnedOff, LowBlowClassifier.Classify(Lying(GroinOnTheGround(body), body), settings).Rejection);
        }

        [Fact]
        public void Sitting_crawler_groin_hit_counts_where_his_pelvis_holds_it()
        {
            var body = GroundRulesTests.Sitting();

            var result = LowBlowClassifier.Classify(Lying(GroinOnTheGround(body), body), Settings());

            Assert.Equal(HitZone.Groin, result.HitZone);
        }
    }
}
