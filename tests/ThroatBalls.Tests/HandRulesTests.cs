using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// The hands on the hurt spot (the NPC's IK hand targets). v0.7.1 set the IK weight to 1 at the start and cleared it
    /// at the end in one frame (the game's IK controller applies a weight at once), so both hands jumped 20-50 cm to the
    /// throat or groin and back; throat then groin jumped from one spot to the other. Now the weight moves over the reach
    /// time, an anchor travels between the spots, and a hand someone else took (a grab) is left to them.
    /// </summary>
    public class HandRulesTests
    {
        private const float Frame = 1f / 90f;

        [Theory]
        [InlineData(ReactionKind.Throat, 3f, true)]
        [InlineData(ReactionKind.Groin, 0.31f, true)]
        [InlineData(ReactionKind.Down, 0.3f, false)]
        [InlineData(ReactionKind.Groin, 0f, false)]
        [InlineData(ReactionKind.None, 5f, false)]
        public void The_hands_are_wanted_while_it_reacts_until_the_reach_time_before_the_end(ReactionKind kind, float remaining, bool wanted)
        {
            Assert.Equal(wanted, HandRules.Wanted(kind, remaining));
        }

        [Fact]
        public void The_weight_rises_over_the_reach_time_and_stays()
        {
            var weight = 0f;
            var frames = 0;
            while (weight < 1f && frames < 1000)
            {
                var next = HandRules.NextWeight(weight, wanted: true, Frame);
                Assert.True(next - weight <= Frame / HandRules.ReachTime + 1e-6f);
                weight = next;
                frames++;
            }

            Assert.Equal(1f, weight);
            Assert.InRange(frames * Frame, HandRules.ReachTime - Frame, HandRules.ReachTime + Frame);
            Assert.Equal(1f, HandRules.NextWeight(weight, wanted: true, Frame));
        }

        [Fact]
        public void The_weight_falls_to_zero_by_the_end_when_it_starts_falling_at_the_reach_time()
        {
            var weight = 1f;
            for (var remaining = HandRules.ReachTime; remaining > 0f; remaining -= Frame)
            {
                weight = HandRules.NextWeight(weight, HandRules.Wanted(ReactionKind.Groin, remaining), Frame);
            }

            Assert.InRange(weight, 0f, Frame / HandRules.ReachTime + 1e-4f);
        }

        [Fact]
        public void A_frame_of_no_time_does_not_move_the_weight()
        {
            Assert.Equal(0.4f, HandRules.NextWeight(0.4f, wanted: true, 0f));
            Assert.Equal(0.4f, HandRules.NextWeight(0.4f, wanted: false, 0f));
        }

        [Fact]
        public void A_longer_reaction_turns_a_falling_weight_back_up_without_a_jump()
        {
            var down = HandRules.NextWeight(0.5f, wanted: false, Frame);
            var up = HandRules.NextWeight(down, wanted: true, Frame);

            Assert.True(down < 0.5f);
            Assert.True(up > down);
            Assert.True(up - down <= Frame / HandRules.ReachTime + 1e-6f);
        }

        [Fact]
        public void An_anchor_travels_from_one_spot_to_the_other_over_the_reach_time()
        {
            Assert.Equal(0f, HandRules.Travel(0f));
            Assert.Equal(0.5f, HandRules.Travel(HandRules.ReachTime / 2f), 4);
            Assert.Equal(1f, HandRules.Travel(HandRules.ReachTime));
            Assert.Equal(1f, HandRules.Travel(10f));
            Assert.Equal(0f, HandRules.Travel(-1f));
        }

        [Fact]
        public void A_free_hand_is_placed_when_wanted()
        {
            Assert.Equal(HandStep.Place, HandRules.Decide(hasAnchor: false, anchorIsTarget: false, wanted: true, weight: 0f, canPlace: true));
        }

        [Fact]
        public void A_hand_that_cannot_be_placed_is_left_alone()
        {
            // Holds a weapon, the player holds the arm, or the IK hand belongs to someone else.
            Assert.Equal(HandStep.None, HandRules.Decide(false, false, wanted: true, weight: 0f, canPlace: false));
        }

        [Fact]
        public void No_hand_is_placed_when_not_wanted()
        {
            Assert.Equal(HandStep.None, HandRules.Decide(false, false, wanted: false, weight: 0f, canPlace: true));
        }

        [Theory]
        [InlineData(true, 0.5f)]
        [InlineData(false, 0.5f)]
        [InlineData(true, 0f)]
        public void A_hand_on_its_anchor_is_held_while_wanted_or_still_moving_off(bool wanted, float weight)
        {
            Assert.Equal(HandStep.Hold, HandRules.Decide(hasAnchor: true, anchorIsTarget: true, wanted, weight, canPlace: true));
        }

        [Fact]
        public void A_hand_back_at_weight_zero_and_not_wanted_is_cleared()
        {
            Assert.Equal(HandStep.Clear, HandRules.Decide(hasAnchor: true, anchorIsTarget: true, wanted: false, weight: 0f, canPlace: true));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_hand_whose_IK_target_someone_else_set_is_left_to_them(bool wanted)
        {
            // A grab of the NPC's wrist sets the hand's IK target to the player's grip (HandleRagdoll.OnGrab).
            Assert.Equal(HandStep.Yield, HandRules.Decide(hasAnchor: true, anchorIsTarget: false, wanted, weight: 1f, canPlace: false));
        }
    }
}
