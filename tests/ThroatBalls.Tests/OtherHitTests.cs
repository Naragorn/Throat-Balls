using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Nadi, 2026-11-28: "mich nervt dass die npcs nach dem throat oder balls incapacitated sind. Der nächste hit oder
    /// sonst was setzt sie wieder zurück." Any other hit of the player on him ends the reaction.
    /// </summary>
    public class OtherHitTests
    {
        private const float GetUp = 1.5f;

        private static ReactionState Started(HitZone zone, float at)
        {
            return ReactionRules.OnHit(ReactionState.Idle, zone, at, ReactionRulesTests.Settings(), ReactionRolls.Lowest).Next;
        }

        private static ReactionState Down(float at)
        {
            var settings = ReactionRulesTests.Settings();
            var first = ReactionRules.OnHit(ReactionState.Idle, HitZone.Throat, at - 1f, settings, ReactionRolls.Lowest).Next;
            var step = ReactionRules.OnHit(first, HitZone.Groin, at, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.StartCombo, step.Action);
            return step.Next;
        }

        [Fact]
        public void Nothing_happens_without_a_reaction()
        {
            var step = ReactionRules.OnOtherHit(ReactionState.Idle, 10f, NextHitEnds.Always, GetUp);
            Assert.Equal(ReactionAction.None, step.Action);
            Assert.Equal(ReactionState.Idle, step.Next);
        }

        [Theory]
        [InlineData(HitZone.Throat)]
        [InlineData(HitZone.Groin)]
        public void The_next_hit_ends_a_throat_or_groin_reaction(HitZone zone)
        {
            var state = Started(zone, 10f);
            var step = ReactionRules.OnOtherHit(state, 11f, NextHitEnds.Always, GetUp);
            Assert.Equal(ReactionAction.Interrupted, step.Action);
            Assert.False(step.Next.IsActive);
        }

        [Fact]
        public void The_ended_reaction_still_counts_as_the_first_of_both_hits()
        {
            var settings = ReactionRulesTests.Settings();
            var ended = ReactionRules.OnOtherHit(Started(HitZone.Throat, 10f), 11f, NextHitEnds.Always, GetUp).Next;
            var groin = ReactionRules.OnHit(ended, HitZone.Groin, 12f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.StartCombo, groin.Action);
        }

        [Fact]
        public void Other_contacts_of_the_blow_that_started_it_do_not_end_it()
        {
            // The punch that hit the throat also touched the head 59 ms later (run 2026-11-28).
            var state = Started(HitZone.Throat, 10f);
            var step = ReactionRules.OnOtherHit(state, 10.06f, NextHitEnds.Always, GetUp);
            Assert.Equal(ReactionAction.SameBlow, step.Action);
            Assert.Equal(state, step.Next);
        }

        [Fact]
        public void Other_contacts_of_a_blow_that_made_it_longer_do_not_end_it()
        {
            var settings = ReactionRulesTests.Settings();
            var longer = ReactionRules.OnHit(Started(HitZone.Throat, 10f), HitZone.Throat, 11f, settings, ReactionRolls.Lowest);
            Assert.Equal(ReactionAction.Extend, longer.Action);
            Assert.Equal(ReactionAction.SameBlow, ReactionRules.OnOtherHit(longer.Next, 11.1f, NextHitEnds.Always, GetUp).Action);
            Assert.Equal(ReactionAction.Interrupted, ReactionRules.OnOtherHit(longer.Next, 11.3f, NextHitEnds.Always, GetUp).Action);
        }

        [Fact]
        public void A_hit_on_a_man_on_the_ground_makes_him_get_up_now()
        {
            var down = Down(10f);
            var step = ReactionRules.OnOtherHit(down, 12f, NextHitEnds.Always, GetUp);
            Assert.Equal(ReactionAction.GettingUp, step.Action);
            Assert.Equal(ReactionKind.Down, step.Next.Kind);
            Assert.Equal(12f + GetUp, step.Next.Until, 4);
        }

        [Fact]
        public void A_man_already_getting_up_is_not_slowed_down()
        {
            var down = Down(10f);
            var first = ReactionRules.OnOtherHit(down, 12f, NextHitEnds.Always, GetUp).Next;
            var second = ReactionRules.OnOtherHit(first, 13f, NextHitEnds.Always, GetUp);
            Assert.Equal(ReactionAction.None, second.Action);
            Assert.Equal(first, second.Next);
        }

        [Fact]
        public void Not_On_The_Ground_leaves_a_downed_man_down_but_ends_the_others()
        {
            Assert.Equal(ReactionAction.None, ReactionRules.OnOtherHit(Down(10f), 12f, NextHitEnds.NotOnTheGround, GetUp).Action);
            Assert.Equal(ReactionAction.Interrupted, ReactionRules.OnOtherHit(Started(HitZone.Groin, 10f), 12f, NextHitEnds.NotOnTheGround, GetUp).Action);
        }

        [Fact]
        public void Never_changes_nothing()
        {
            Assert.Equal(ReactionAction.None, ReactionRules.OnOtherHit(Started(HitZone.Throat, 10f), 12f, NextHitEnds.Never, GetUp).Action);
            Assert.Equal(ReactionAction.None, ReactionRules.OnOtherHit(Down(10f), 12f, NextHitEnds.Never, GetUp).Action);
        }

        [Fact]
        public void A_reaction_whose_time_is_up_is_left_to_the_tick()
        {
            var state = Started(HitZone.Throat, 10f);
            Assert.Equal(ReactionAction.None, ReactionRules.OnOtherHit(state, state.Until + 0.1f, NextHitEnds.Always, GetUp).Action);
        }

        [Fact]
        public void Always_is_the_default_and_the_titles_read_well()
        {
            Assert.Equal(0, (int)NextHitEnds.Always);
            Assert.Equal("Always", OptionTitles.Of(NextHitEnds.Always));
            Assert.Equal("Not On The Ground", OptionTitles.Of(NextHitEnds.NotOnTheGround));
            Assert.Equal("Never", OptionTitles.Of(NextHitEnds.Never));
        }
    }

    /// <summary>The body does not jump when one reaction follows another (run 2026-11-28, 19:56:34: bent over, up, down again).</summary>
    public class PoseContinuityTests
    {
        private static PoseSettings Settings()
        {
            return new PoseSettings { GroinCrouchHeight = 0.6f, LyingHeight = 0.2f, FallTime = 1f, GetUpTime = 1.5f, FallStyle = FallStyle.CurlUp };
        }

        [Fact]
        public void Going_down_from_bent_over_starts_bent_over()
        {
            var s = Settings();
            Assert.Equal(0.6f, PoseRules.BodyHeight(ReactionKind.Down, 0f, 8f, s, 0.6f), 4);
            Assert.Equal(0.6f, PoseRules.BodyHeight(ReactionKind.Down, 0.15f, 7.85f, s, 0.6f), 4);
            Assert.Equal(0.4f, PoseRules.BodyHeight(ReactionKind.Down, PoseRules.BendTime + 0.5f, 7.2f, s, 0.6f), 4);
        }

        [Fact]
        public void Going_down_from_standing_is_as_before()
        {
            var s = Settings();
            Assert.Equal(1f, PoseRules.BodyHeight(ReactionKind.Down, 0f, 8f, s, 1f), 4);
            Assert.Equal(0.8f, PoseRules.BodyHeight(ReactionKind.Down, 0.15f, 7.85f, s, 1f), 4);
            Assert.Equal(PoseRules.BodyHeight(ReactionKind.Down, 0.15f, 7.85f, s), PoseRules.BodyHeight(ReactionKind.Down, 0.15f, 7.85f, s, 1f), 4);
        }

        [Fact]
        public void A_start_below_the_bend_never_rises_first()
        {
            var s = Settings();
            Assert.Equal(0.4f, PoseRules.BodyHeight(ReactionKind.Down, 0f, 8f, s, 0.4f), 4);
            Assert.Equal(0.4f, PoseRules.BodyHeight(ReactionKind.Down, PoseRules.BendTime, 7.7f, s, 0.4f), 4);
            Assert.Equal(0.3f, PoseRules.BodyHeight(ReactionKind.Down, PoseRules.BendTime + 0.5f, 7.2f, s, 0.4f), 4);
        }

        [Fact]
        public void A_groin_reaction_starts_where_he_is()
        {
            var s = Settings();
            Assert.Equal(0.8f, PoseRules.BodyHeight(ReactionKind.Groin, 0f, 4f, s, 0.8f), 4);
            Assert.Equal(0.6f, PoseRules.BodyHeight(ReactionKind.Groin, PoseRules.BendTime, 3.7f, s, 0.8f), 4);
        }
    }
}
