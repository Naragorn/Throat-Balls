using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// An animator float the mod shares with the game and other mods (Height: the Achilles crawl, the defense's duck, a
    /// grab, the ragdoll; Injured: the Achilles crawl). Flicker scan 2026-11-30: v0.7.1 only checked whether something
    /// else had taken the height while it held him below his rest height, so wherever its value was the rest value (the
    /// ragdoll fall, a man already lower than the bend) it wrote every frame without looking and fought the other writer.
    /// </summary>
    public class SharedFloatTests
    {
        [Fact]
        public void A_new_reaction_rests_where_the_knock_out_left_him_and_starts_where_he_was_seen()
        {
            var height = new SharedFloat(1f);

            // Ducking at 0.7; the knock-out stops the defense, which puts the height back to 1.
            var start = height.Begin(readBefore: 0.7f, readAfter: 1f);

            Assert.Equal(0.7f, start);
            Assert.Equal(1f, height.Rest);
            Assert.False(height.Owned);
        }

        [Fact]
        public void A_reaction_that_follows_one_the_mod_still_holds_keeps_the_rest_and_starts_from_the_hold()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);

            var start = height.Begin(readBefore: 0.6f, readAfter: 0.6f);

            Assert.Equal(0.6f, start);
            Assert.Equal(1f, height.Rest);
            Assert.True(height.Owned);
        }

        [Fact]
        public void A_hold_something_else_took_before_the_new_reaction_is_not_kept()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);

            // A grab moved the height to 0.9 before the next hit.
            var start = height.Begin(readBefore: 0.9f, readAfter: 0.9f);

            Assert.Equal(0.9f, start);
            Assert.Equal(0.9f, height.Rest);
            Assert.False(height.Owned);
        }

        [Fact]
        public void It_writes_while_it_wants_another_value_than_the_rest()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);

            var action = height.Step(read: 1f, desired: 0.8f, out var value);

            Assert.Equal(ShareAction.Write, action);
            Assert.Equal(0.8f, value);
            Assert.True(height.Owned);
            Assert.Equal(0.8f, height.Last);
        }

        [Fact]
        public void Back_at_rest_it_writes_the_rest_value_once_and_then_lets_go()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.9f, out _);

            var landing = height.Step(read: 0.9f, desired: 0.998f, out var value);
            var after = height.Step(read: 1f, desired: 1f, out _);

            Assert.Equal(ShareAction.Write, landing);
            Assert.Equal(1f, value);
            Assert.False(height.Owned);
            Assert.Equal(ShareAction.None, after);
        }

        [Fact]
        public void At_rest_and_not_held_it_writes_nothing()
        {
            var height = new SharedFloat(1f);
            height.Begin(0.2f, 0.2f);

            Assert.Equal(ShareAction.None, height.Step(read: 0.2f, desired: 0.2f, out _));
            Assert.False(height.Owned);
        }

        [Fact]
        public void When_it_no_longer_reads_what_it_wrote_something_else_took_it()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);

            var action = height.Step(read: 0.2f, desired: 0.6f, out _);

            Assert.Equal(ShareAction.TakenOver, action);
            Assert.True(height.Lost);
            Assert.False(height.Owned);
        }

        [Fact]
        public void When_it_is_not_held_and_no_longer_reads_the_rest_value_something_else_has_it()
        {
            // v0.7.1 wrote here without looking: the rest value counted as "not held", so the check was skipped.
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);

            var action = height.Step(read: 0.85f, desired: 0.9f, out _);

            Assert.Equal(ShareAction.TakenOver, action);
            Assert.True(height.Lost);
        }

        [Fact]
        public void Once_taken_it_writes_nothing_for_the_rest_of_the_reaction()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);
            height.Step(0.2f, 0.6f, out _);

            Assert.Equal(ShareAction.None, height.Step(read: 0.6f, desired: 0.5f, out _));
            Assert.Equal(ShareAction.None, height.Step(read: 1f, desired: 1f, out _));
        }

        [Fact]
        public void A_new_reaction_may_write_again_after_a_lost_one()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);
            height.Step(0.2f, 0.6f, out _);

            height.Begin(readBefore: 0.2f, readAfter: 0.2f);

            Assert.False(height.Lost);
            Assert.Equal(0.2f, height.Rest);
        }

        [Fact]
        public void A_value_within_the_tolerance_is_still_its_own()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);

            Assert.Equal(ShareAction.Write, height.Step(read: 0.605f, desired: 0.59f, out _));
        }

        [Fact]
        public void Handed_over_on_purpose_it_neither_writes_nor_gives_back()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);

            height.HandOver();

            Assert.Equal(ShareAction.None, height.Step(read: 0f, desired: 1f, out _));
            Assert.False(height.Restore(read: 0f, out _));
        }

        [Fact]
        public void At_once_back_to_rest_when_it_still_holds_it()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            height.Step(1f, 0.6f, out _);

            Assert.True(height.Restore(read: 0.6f, out var value));
            Assert.Equal(1f, value);
            Assert.False(height.Owned);
        }

        [Fact]
        public void At_once_nothing_given_back_when_something_else_holds_it_or_it_was_never_held()
        {
            var taken = new SharedFloat(1f);
            taken.Begin(1f, 1f);
            taken.Step(1f, 0.6f, out _);
            var never = new SharedFloat(1f);
            never.Begin(1f, 1f);

            Assert.False(taken.Restore(read: 0.3f, out _));
            Assert.False(never.Restore(read: 1f, out _));
        }

        [Fact]
        public void What_it_holds_is_the_last_write_or_the_rest_value()
        {
            var height = new SharedFloat(1f);
            height.Begin(1f, 1f);
            Assert.Equal(1f, height.Holding);

            height.Step(1f, 0.6f, out _);
            Assert.Equal(0.6f, height.Holding);
        }
    }
}
