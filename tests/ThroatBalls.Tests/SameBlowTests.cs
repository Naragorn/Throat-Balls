using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// One punch or kick touches the spot up to three times within 40 ms (Windows run 2026-11-28: groin 11:58:45.543,
    /// .564, .565; throat 12:00:14.177, .218). Only the first contact counts, so a chance is rolled once per blow.
    /// </summary>
    public class SameBlowTests
    {
        private static ReactionStep Hit(ReactionState state, HitZone zone, float now, ReactionSettings settings, ReactionRolls rolls)
        {
            return ReactionRules.OnHit(state, zone, now, settings, rolls);
        }

        [Fact]
        public void A_second_contact_of_the_same_blow_is_not_counted()
        {
            var settings = ReactionRulesTests.Settings();
            var first = Hit(ReactionState.Idle, HitZone.Throat, 10f, settings, ReactionRolls.Lowest);
            var second = Hit(first.Next, HitZone.Throat, 10.04f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.SameBlow, second.Action);
            Assert.Equal(first.Next, second.Next);
        }

        [Fact]
        public void The_same_blow_cannot_roll_the_groin_knockdown_twice()
        {
            var settings = ReactionRulesTests.Settings();
            settings.GroinKnockdownChance = 0.5f;
            var missed = new ReactionRolls(0f, 0f, 0.9f);
            var first = Hit(ReactionState.Idle, HitZone.Groin, 10f, settings, missed);
            Assert.Equal(ReactionAction.Start, first.Action);
            var second = Hit(first.Next, HitZone.Groin, 10.02f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.SameBlow, second.Action);
            Assert.Equal(ReactionKind.Groin, second.Next.Kind);
        }

        [Fact]
        public void A_shrugged_blow_is_not_rolled_again_by_its_second_contact()
        {
            var settings = ReactionRulesTests.Settings();
            settings.ThroatReactionChance = 0.5f;
            var first = Hit(ReactionState.Idle, HitZone.Throat, 10f, settings, new ReactionRolls(0f, 0.9f, 0f));
            Assert.Equal(ReactionAction.Shrugged, first.Action);
            var second = Hit(first.Next, HitZone.Throat, 10.03f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.SameBlow, second.Action);
        }

        [Fact]
        public void A_new_blow_after_the_window_counts()
        {
            var settings = ReactionRulesTests.Settings();
            var first = Hit(ReactionState.Idle, HitZone.Throat, 10f, settings, ReactionRolls.Lowest);
            var later = Hit(first.Next, HitZone.Throat, 10f + ReactionRules.SameBlowWindow + 0.01f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.Extend, later.Action);
        }

        [Fact]
        public void The_other_spot_right_after_still_counts_for_both_hits()
        {
            var settings = ReactionRulesTests.Settings();
            var first = Hit(ReactionState.Idle, HitZone.Throat, 10f, settings, ReactionRolls.Lowest);
            var second = Hit(first.Next, HitZone.Groin, 10.05f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.StartCombo, second.Action);
        }

        [Fact]
        public void The_window_is_a_quarter_second()
        {
            Assert.Equal(0.25f, ReactionRules.SameBlowWindow);
        }
    }
}
