using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// The animator height is shared: the Achilles mod holds a crippled man at 0.2, the game's defense ducks, a grab moves
    /// it. Headset run 2026-11-28 21:37:11: a groin hit on a crawling man started the bend at 1.0 (he stood up), held 0.6
    /// against Achilles' 0.2 (flicker every 0.5 s) and ended at 1.0 (he stood up again, then lay down).
    /// The body returns to where it was, never rises above that, and lets go when something else sets the height.
    /// </summary>
    public class SharedHeightTests
    {
        private static PoseSettings Settings()
        {
            return new PoseSettings { GroinCrouchHeight = 0.6f, LyingHeight = 0.2f, FallTime = 1f, GetUpTime = 1.5f, FallStyle = FallStyle.CurlUp };
        }

        [Theory]
        [InlineData(ReactionKind.Groin, 0f, 4f)]
        [InlineData(ReactionKind.Groin, 1f, 3f)]
        [InlineData(ReactionKind.Groin, 4f, 0f)]
        [InlineData(ReactionKind.Down, 0f, 8f)]
        [InlineData(ReactionKind.Down, 2f, 6f)]
        [InlineData(ReactionKind.Down, 8f, 0f)]
        [InlineData(ReactionKind.Throat, 1f, 1f)]
        public void A_man_held_at_crawl_height_never_rises(ReactionKind kind, float elapsed, float remaining)
        {
            Assert.Equal(0.2f, PoseRules.BodyHeight(kind, elapsed, remaining, Settings(), startHeight: 0.2f, restHeight: 0.2f), 4);
        }

        [Fact]
        public void A_ducking_man_bends_from_there_and_returns_there()
        {
            var s = Settings();
            Assert.Equal(0.8f, PoseRules.BodyHeight(ReactionKind.Groin, 0f, 4f, s, 0.8f, 0.8f), 4);
            Assert.Equal(0.6f, PoseRules.BodyHeight(ReactionKind.Groin, 1f, 3f, s, 0.8f, 0.8f), 4);
            Assert.Equal(0.7f, PoseRules.BodyHeight(ReactionKind.Groin, 3.25f, 0.75f, s, 0.8f, 0.8f), 4);
            Assert.Equal(0.8f, PoseRules.BodyHeight(ReactionKind.Groin, 4f, 0f, s, 0.8f, 0.8f), 4);
        }

        [Fact]
        public void A_man_lower_than_the_bend_goes_down_from_there_and_returns_there()
        {
            var s = Settings();
            Assert.Equal(0.5f, PoseRules.BodyHeight(ReactionKind.Down, 0.2f, 7.8f, s, 0.5f, 0.5f), 4);
            Assert.Equal(0.2f, PoseRules.BodyHeight(ReactionKind.Down, 3f, 5f, s, 0.5f, 0.5f), 4);
            Assert.Equal(0.5f, PoseRules.BodyHeight(ReactionKind.Down, 8f, 0f, s, 0.5f, 0.5f), 4);
        }

        [Fact]
        public void Standing_is_as_before()
        {
            var s = Settings();
            foreach (var kind in new[] { ReactionKind.Groin, ReactionKind.Down, ReactionKind.Throat })
            {
                foreach (var t in new[] { 0f, 0.15f, 0.8f, 2f, 3.5f })
                {
                    Assert.Equal(PoseRules.BodyHeight(kind, t, 4f - t, s), PoseRules.BodyHeight(kind, t, 4f - t, s, 1f, 1f), 5);
                }
            }
        }

        [Fact]
        public void A_throat_reaction_keeps_the_height_he_had()
        {
            Assert.Equal(0.8f, PoseRules.BodyHeight(ReactionKind.Throat, 1f, 1f, Settings(), 0.8f, 0.8f), 4);
        }

        [Theory]
        [InlineData(0.6f, 0.6f, true)]
        [InlineData(0.6f, 0.605f, true)]
        [InlineData(0.6f, 0.2f, false)]
        [InlineData(0.6f, 1f, false)]
        public void The_height_is_ours_while_it_still_reads_what_we_wrote(float written, float read, bool ours)
        {
            Assert.Equal(ours, PoseRules.HeightIsOurs(written, read));
        }

        [Theory]
        [InlineData(0.6f, 1f, true)]
        [InlineData(1f, 1f, false)]
        [InlineData(0.2f, 0.2f, false)]
        [InlineData(0.199f, 0.2f, false)]
        [InlineData(0.1f, 0.2f, true)]
        public void We_hold_the_height_only_below_where_he_was(float height, float rest, bool held)
        {
            Assert.Equal(held, PoseRules.HoldsHeight(height, rest));
        }
    }
}
