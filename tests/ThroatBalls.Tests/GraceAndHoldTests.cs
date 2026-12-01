using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Nadi 2026-12-01: "bei throat hit lass ein eine grace period in der der gegener betäubt ist nicht dass man ihn aus
    /// versehen noch woanders hittet und die Betäubung aufhört" and "lass throat hit nicht triggern wenn man ihn nur an der
    /// kehle hält und würgt".
    /// </summary>
    public class GraceAndHoldTests
    {
        private static ReactionState Started(HitZone zone, float at) =>
            ReactionRules.OnHit(ReactionState.Idle, zone, at, ReactionRulesTests.Settings(), ReactionRolls.Lowest).Next;

        [Theory]
        [InlineData(10.3f, ReactionAction.Grace)] // past the same blow, inside the grace period
        [InlineData(10.99f, ReactionAction.Grace)]
        [InlineData(11.01f, ReactionAction.Interrupted)] // after it: the next hit ends the reaction as before
        public void Another_hit_in_the_grace_period_does_not_wake_him(float at, ReactionAction expected)
        {
            var step = ReactionRules.OnOtherHit(Started(HitZone.Throat, 10f), at, NextHitEnds.Always, 1.5f, grace: 1f);
            Assert.Equal(expected, step.Action);
        }

        [Fact]
        public void The_grace_period_keeps_the_reaction_as_it_is()
        {
            var state = Started(HitZone.Groin, 10f);
            Assert.Equal(state, ReactionRules.OnOtherHit(state, 10.5f, NextHitEnds.Always, 1.5f, grace: 1f).Next);
        }

        [Fact]
        public void No_grace_period_without_one()
        {
            Assert.Equal(ReactionAction.Interrupted, ReactionRules.OnOtherHit(Started(HitZone.Throat, 10f), 10.3f, NextHitEnds.Always, 1.5f, grace: 0f).Action);
        }

        [Fact]
        public void The_grace_period_is_one_second_by_default_in_the_menu()
        {
            Assert.Equal(1f, OptionSpecs.GracePeriod.Default);
            Assert.Equal(0f, OptionSpecs.GracePeriod.Min);
            Assert.Equal(3f, OptionSpecs.GracePeriod.Max);
            Assert.Contains(OptionSpecs.GracePeriod, OptionSpecs.All);
        }

        [Fact]
        public void The_hand_that_holds_him_never_counts_as_a_hit()
        {
            var input = LowBlowClassifierTests.Punch(LowBlowZones.ThroatCenter(new Vec3(0f, 1.5f, 0f), new Vec3(0f, 0f, 1f), LowBlowClassifierTests.Settings()));
            Assert.True(LowBlowClassifier.Classify(input, LowBlowClassifierTests.Settings()).IsHit);
            input.AttackerHoldsTarget = true;
            Assert.Equal(LowBlowRejection.HeldByAttacker, LowBlowClassifier.Classify(input, LowBlowClassifierTests.Settings()).Rejection);
        }

        [Theory]
        [InlineData(LowBlowRejection.HeldByAttacker, false)] // holding and choking him does not wake him either
        [InlineData(LowBlowRejection.TargetDead, false)]
        [InlineData(LowBlowRejection.OutsideZones, true)]
        [InlineData(LowBlowRejection.TooSlow, true)]
        public void Which_refused_hits_count_as_his_next_hit(LowBlowRejection rejection, bool counts)
        {
            Assert.Equal(counts, LowBlowClassifier.CountsAsOtherHit(rejection));
        }
    }
}
