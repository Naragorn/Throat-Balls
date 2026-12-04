using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// His own Down made longer by a hit while he lies (Hits While Down), frame by frame at 90 fps: lying, he stays
    /// lying; already getting up, he sinks back over the fall time from where he is, never in one frame, and the curl
    /// comes back the same way.
    /// </summary>
    public class StayDownPoseTests
    {
        // The steepest curves the default options allow: the bend and the reflex let-go, 0.015 per frame.
        private const float MaxStep = 0.02f;

        private static PoseSettings Settings(FallStyle style = FallStyle.CurlUp)
        {
            return new PoseSettings { GroinCrouchHeight = 0.6f, LyingHeight = 0.2f, FallTime = 1f, GetUpTime = 1.5f, FallStyle = style };
        }

        [Fact]
        public void Hit_while_he_lies_keeps_him_lying_without_a_change()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(4f);
            Assert.Equal(0.2f, sim.Height, 3);
            Assert.Equal(1f, sim.Injured, 3);

            sim.StayDown(5f);
            sim.Run(3.4f);

            // 7.4 s after the start of an 8 s Down (when it would be getting up): still lying, until 4 + 5 = 9 s.
            Assert.Equal(0.2f, sim.Height, 3);
            Assert.Equal(1f, sim.Injured, 3);
            sim.Run(2f);
            Assert.Equal(1f, sim.Height, 3);
            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.InRange(sim.MaxInjuredStep, 0f, MaxStep);
        }

        [Fact]
        public void Hit_while_he_gets_up_sinks_him_back_from_where_he_is()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(7.4f);
            // Getting up: 0.9 s of the 1.5 s rise done.
            Assert.InRange(sim.Height, 0.5f, 0.8f);
            Assert.InRange(sim.Injured, 0.2f, 0.6f);

            sim.StayDown(5f);
            sim.Run(1.2f);

            Assert.Equal(0.2f, sim.Height, 3);
            Assert.Equal(1f, sim.Injured, 3);
            Assert.True(sim.MaxHeightStep <= MaxStep, sim.WorstHeightFrame + "\n" + sim.Log);
            Assert.True(sim.MaxInjuredStep <= MaxStep, sim.WorstInjuredFrame + "\n" + sim.Log);

            sim.Run(5f);
            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.InRange(sim.MaxInjuredStep, 0f, MaxStep);
        }

        [Fact]
        public void Hit_while_he_still_falls_lets_the_fall_go_on()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(0.6f);

            sim.StayDown(5f);
            sim.Run(2f);

            Assert.Equal(0.2f, sim.Height, 3);
            Assert.True(sim.MaxHeightStep <= MaxStep, sim.WorstHeightFrame + "\n" + sim.Log);
            Assert.True(sim.MaxInjuredStep <= MaxStep, sim.WorstInjuredFrame + "\n" + sim.Log);
        }

        [Fact]
        public void Stay_down_shorter_than_get_up_time_rises_from_where_he_is()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(7.5f);

            sim.StayDown(1f);
            sim.Run(3f);

            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
            Assert.True(sim.MaxHeightStep <= MaxStep, sim.WorstHeightFrame + "\n" + sim.Log);
            Assert.True(sim.MaxInjuredStep <= MaxStep, sim.WorstInjuredFrame + "\n" + sim.Log);
        }

        [Fact]
        public void Ragdoll_down_made_longer_writes_no_height()
        {
            var sim = new PoseSim(Settings(FallStyle.Ragdoll));
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(3f);
            Assert.True(sim.KnockedDown);
            var writes = sim.HeightWrites;

            sim.StayDown(5f);
            sim.Run(3f);

            Assert.Equal(writes, sim.HeightWrites);
            Assert.Equal(0f, sim.Height, 3);
        }

        [Fact]
        public void An_achilles_crawler_in_his_down_is_left_to_the_crawl()
        {
            // The crawl writes Height 0.2 and Injured 1 every frame; the mod's Down holds the same and never stands him up.
            var sim = new PoseSim(Settings()) { Height = 0.2f, Injured = 1f, OtherHeight = 0.2f, OtherInjured = 1f };
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(7.4f);

            sim.StayDown(5f);
            sim.Run(8f);

            Assert.Equal(0.2f, sim.Height, 3);
            Assert.Equal(1f, sim.Injured, 3);
            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.InRange(sim.MaxInjuredStep, 0f, MaxStep);
        }

        [Fact]
        public void A_new_reaction_after_stay_down_starts_without_the_old_blend()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(7.4f);
            sim.StayDown(2f);
            sim.Run(0.2f);

            sim.LetGo();
            sim.Run(3f);

            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
            Assert.True(sim.MaxHeightStep <= MaxStep, sim.WorstHeightFrame + "\n" + sim.Log);
        }
    }
}
