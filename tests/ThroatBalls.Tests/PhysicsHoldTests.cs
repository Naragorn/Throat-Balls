using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// The physics hold (v0.8.4, headset 2026-12-03: "he goes to the ground, and then for one frame he jumps to
    /// standing, then partly back on the ground"). The game's PhysicsToggleManager switches an NPC's ragdoll between
    /// Standing and NoPhysic when the player is not close, and Ragdoll.SetState writes Height 1 on that switch. The mod
    /// keeps the ragdoll's forcePhysic while it holds or eases his body, as the game's own burning drop does.
    /// </summary>
    public class PhysicsHoldTests
    {
        [Fact]
        public void A_reaction_wants_the_hold()
        {
            Assert.True(PhysicsHold.Wanted(reacting: true, bodySettled: false));
        }

        [Fact]
        public void A_reaction_wants_it_even_when_nothing_is_held_yet()
        {
            // The first frame of a reaction: the pose has not written anything yet, the hold comes before it.
            Assert.True(PhysicsHold.Wanted(reacting: true, bodySettled: true));
        }

        [Fact]
        public void Letting_go_keeps_the_hold_until_the_body_is_back()
        {
            // Hit again or the mod turned off: the body eases back over the let-go time; a toggle then would still jump.
            Assert.True(PhysicsHold.Wanted(reacting: false, bodySettled: false));
        }

        [Fact]
        public void Nothing_left_gives_it_back()
        {
            Assert.False(PhysicsHold.Wanted(reacting: false, bodySettled: true));
        }

        [Fact]
        public void Wanted_and_not_held_takes_it()
        {
            Assert.Equal(HoldStep.Take, PhysicsHold.Step(holding: false, wanted: true));
        }

        [Fact]
        public void Wanted_and_held_does_nothing()
        {
            // Every frame of a reaction: no second Add, no change event.
            Assert.Equal(HoldStep.None, PhysicsHold.Step(holding: true, wanted: true));
        }

        [Fact]
        public void Held_and_no_longer_wanted_releases_it()
        {
            Assert.Equal(HoldStep.Release, PhysicsHold.Step(holding: true, wanted: false));
        }

        [Fact]
        public void Not_held_and_not_wanted_does_nothing()
        {
            // An NPC only waiting for a second hit, or an undo with nothing held: nothing to give back.
            Assert.Equal(HoldStep.None, PhysicsHold.Step(holding: false, wanted: false));
        }

        [Fact]
        public void A_whole_reaction_takes_once_and_releases_once()
        {
            // Begin, the frames of the reaction, the let-go frames, the settled frame, then the frames after it.
            var frames = new[]
            {
                (reacting: true, settled: true),
                (reacting: true, settled: false),
                (reacting: true, settled: false),
                (reacting: false, settled: false),
                (reacting: false, settled: true),
                (reacting: false, settled: true),
            };
            var holding = false;
            var takes = 0;
            var releases = 0;
            foreach (var f in frames)
            {
                var step = PhysicsHold.Step(holding, PhysicsHold.Wanted(f.reacting, f.settled));
                if (step == HoldStep.Take)
                {
                    takes++;
                    holding = true;
                }
                else if (step == HoldStep.Release)
                {
                    releases++;
                    holding = false;
                }
            }
            Assert.Equal(1, takes);
            Assert.Equal(1, releases);
            Assert.False(holding);
        }

        [Theory]
        [InlineData(true, true, false)]
        [InlineData(false, false, false)]
        [InlineData(true, false, true)]  // the bug's frame: Standing -> NoPhysic, which wrote Height 1
        [InlineData(false, true, true)]  // NoPhysic -> Standing, the same write
        public void The_trace_names_a_change_of_the_ragdoll_state(bool standingBefore, bool standingNow, bool logged)
        {
            // POSE JUMP compares Height only while he stands in both frames, so the jump of the bug was never logged.
            Assert.Equal(logged, PoseTrace.StandingChanged(standingBefore, standingNow));
        }
    }
}
