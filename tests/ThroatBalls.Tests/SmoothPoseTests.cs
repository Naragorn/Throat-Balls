using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Flicker scan 2026-11-30 (Nadi: "scan den code und schau ob noch wo flackern auftreten könnte und fix das").
    /// Every curve of the pose starts where the body is and moves there over time; nothing switches in one frame.
    /// </summary>
    public class SmoothPoseTests
    {
        private static PoseSettings Settings(FallStyle style = FallStyle.CurlUp)
        {
            return new PoseSettings { GroinCrouchHeight = 0.6f, LyingHeight = 0.2f, FallTime = 1f, GetUpTime = 1.5f, FallStyle = style };
        }

        [Fact]
        public void The_throat_brings_a_bent_man_up_over_the_bend_time_not_in_one_frame()
        {
            // v0.7.1: groin (bent at 0.6), then a throat hit: height 1 in the next frame.
            var s = Settings();

            Assert.Equal(0.6f, PoseRules.BodyHeight(ReactionKind.Throat, 0f, 3f, s, startHeight: 0.6f, restHeight: 1f), 4);
            Assert.Equal(0.8f, PoseRules.BodyHeight(ReactionKind.Throat, PoseRules.BendTime / 2f, 3f, s, 0.6f, 1f), 4);
            Assert.Equal(1f, PoseRules.BodyHeight(ReactionKind.Throat, PoseRules.BendTime, 3f, s, 0.6f, 1f), 4);
            Assert.Equal(1f, PoseRules.BodyHeight(ReactionKind.Throat, 2f, 1f, s, 0.6f, 1f), 4);
        }

        [Fact]
        public void A_ducking_man_hit_in_the_throat_comes_up_from_the_duck()
        {
            Assert.Equal(0.7f, PoseRules.BodyHeight(ReactionKind.Throat, 0f, 3f, Settings(), 0.7f, 1f), 4);
        }

        [Fact]
        public void A_man_lower_than_the_bend_stays_down_there_and_never_rises_into_the_bend()
        {
            // v0.7.1: start 0.2 with rest 1 (a crawler the knock-out stood up, or a deep duck) jumped to the crouch, 0.6.
            var s = Settings();

            Assert.Equal(0.2f, PoseRules.BodyHeight(ReactionKind.Groin, 0f, 4f, s, 0.2f, 1f), 4);
            Assert.Equal(0.2f, PoseRules.BodyHeight(ReactionKind.Groin, 1f, 3f, s, 0.2f, 1f), 4);
            Assert.Equal(0.6f, PoseRules.BodyHeight(ReactionKind.Groin, 3.25f, 0.75f, s, 0.2f, 1f), 4);
            Assert.Equal(1f, PoseRules.BodyHeight(ReactionKind.Groin, 4f, 0f, s, 0.2f, 1f), 4);
        }

        [Fact]
        public void A_man_lower_than_the_lying_height_stays_there_on_the_way_down()
        {
            var s = Settings();

            Assert.Equal(0.1f, PoseRules.BodyHeight(ReactionKind.Down, 0f, 8f, s, 0.1f, 1f), 4);
            Assert.Equal(0.1f, PoseRules.BodyHeight(ReactionKind.Down, 2f, 6f, s, 0.1f, 1f), 4);
            Assert.Equal(1f, PoseRules.BodyHeight(ReactionKind.Down, 8f, 0f, s, 0.1f, 1f), 4);
        }

        [Fact]
        public void A_reaction_shorter_than_the_get_up_time_never_starts_above_him()
        {
            // Found by PoseFuzzTests: a 1 s groin reaction (Groin Duration's minimum) from a duck at 0.5, Get Up Time
            // 1.5 s: the rise was already at 0.67 in the first frame, so he jumped up from the duck.
            var s = Settings();

            Assert.Equal(0.5f, PoseRules.BodyHeight(ReactionKind.Groin, 0f, 1f, s, 0.5f, 1f), 4);
            Assert.Equal(0.75f, PoseRules.BodyHeight(ReactionKind.Groin, 0.5f, 0.5f, s, 0.5f, 1f), 4);
            Assert.Equal(1f, PoseRules.BodyHeight(ReactionKind.Groin, 1f, 0f, s, 0.5f, 1f), 4);
        }

        [Fact]
        public void A_short_down_curls_up_and_gets_up_within_its_time()
        {
            var s = Settings();
            s.GetUpTime = 4f;

            Assert.Equal(0f, PoseRules.Curl(ReactionKind.Down, 0f, 2f, s), 4);
            Assert.Equal(0f, PoseRules.Curl(ReactionKind.Down, 2f, 0f, s), 4);
            Assert.True(PoseRules.Curl(ReactionKind.Down, 1f, 1f, s) > 0f);
        }

        [Fact]
        public void Letting_go_eases_back_to_rest_over_its_time()
        {
            Assert.Equal(0.6f, PoseRules.Ease(0.6f, 1f, 0f, 0.3f), 4);
            Assert.Equal(0.8f, PoseRules.Ease(0.6f, 1f, 0.15f, 0.3f), 4);
            Assert.Equal(1f, PoseRules.Ease(0.6f, 1f, 0.3f, 0.3f), 4);
            Assert.Equal(1f, PoseRules.Ease(0.6f, 1f, 5f, 0.3f), 4);
            Assert.Equal(1f, PoseRules.Ease(0.6f, 1f, 0f, 0f), 4);
        }

        [Fact]
        public void A_man_on_the_ground_lets_go_over_the_get_up_time_the_others_in_a_reflex()
        {
            var s = Settings();

            Assert.Equal(1.5f, PoseRules.LetGoTime(ReactionKind.Down, s), 4);
            Assert.Equal(PoseRules.BendTime, PoseRules.LetGoTime(ReactionKind.Groin, s), 4);
            Assert.Equal(PoseRules.BendTime, PoseRules.LetGoTime(ReactionKind.Throat, s), 4);
        }

        [Fact]
        public void Curl_up_comes_in_over_the_fall_and_goes_over_the_get_up()
        {
            // v0.7.1 switched Injured from 0 to 1 at the end of the bend and back to 0 at the end: two one-frame pose changes.
            var s = Settings();

            Assert.Equal(0f, PoseRules.Curl(ReactionKind.Down, 0f, 8f, s), 4);
            Assert.Equal(0f, PoseRules.Curl(ReactionKind.Down, PoseRules.BendTime, 8f, s), 4);
            Assert.Equal(0.5f, PoseRules.Curl(ReactionKind.Down, PoseRules.BendTime + 0.5f, 7f, s), 4);
            Assert.Equal(1f, PoseRules.Curl(ReactionKind.Down, PoseRules.BendTime + 1f, 6f, s), 4);
            Assert.Equal(1f, PoseRules.Curl(ReactionKind.Down, 5f, 1.5f, s), 4);
            Assert.Equal(0.5f, PoseRules.Curl(ReactionKind.Down, 7.25f, 0.75f, s), 4);
            Assert.Equal(0f, PoseRules.Curl(ReactionKind.Down, 8f, 0f, s), 4);
        }

        [Theory]
        [InlineData(ReactionKind.Groin)]
        [InlineData(ReactionKind.Throat)]
        [InlineData(ReactionKind.None)]
        public void Only_the_curl_up_fall_curls_up(ReactionKind kind)
        {
            Assert.Equal(0f, PoseRules.Curl(kind, 3f, 3f, Settings()));
        }

        [Fact]
        public void The_ragdoll_fall_does_not_curl_up()
        {
            Assert.Equal(0f, PoseRules.Curl(ReactionKind.Down, 3f, 5f, Settings(FallStyle.Ragdoll)));
        }

        [Fact]
        public void A_short_down_gets_up_before_it_is_fully_curled()
        {
            // Hit again on the ground: 1.5 s left while still falling.
            var curl = PoseRules.Curl(ReactionKind.Down, PoseRules.BendTime + 0.5f, 0.75f, Settings());

            Assert.Equal(0.5f, curl, 4);
        }
    }
}
