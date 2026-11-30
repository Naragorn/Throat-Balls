using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Pose Trace (Debug): what counts as a jump from one frame to the next. Every curve the options allow stays below
    /// it at any frame rate (the steepest: a 0.2 s fall from 1 to 0, 5 per second); a value set in one frame is above it.
    /// </summary>
    public class PoseTraceTests
    {
        private const float At90 = 1f / 90f;
        private const float At30 = 1f / 30f;

        [Theory]
        [InlineData(1f, 0.985f, At90, false)] // the bend, 0.4 in 0.3 s
        [InlineData(1f, 0.944f, At90, false)] // the steepest fall the options allow
        [InlineData(1f, 0.833f, At30, false)] // the same fall at 30 fps
        [InlineData(0.6f, 1f, At90, true)]    // v0.7.1: groin, then throat
        [InlineData(0f, 1f, At90, true)]      // v0.7.1: Injured on at the end of the bend
        [InlineData(0f, 0.06f, 1f, false)]    // a slow frame
        [InlineData(1f, 0.9f, 0f, true)]      // no time passed
        public void A_value_jumps_when_it_moves_far_and_fast_in_one_frame(float before, float after, float dt, bool jumped)
        {
            Assert.Equal(jumped, PoseTrace.ValueJumped(before, after, dt));
        }

        [Theory]
        [InlineData(0.02f, At90, false)] // a hand reaching the groin, 0.5 m in 0.3 s
        [InlineData(0.07f, At30, false)] // the same at 30 fps
        [InlineData(0.35f, At90, true)]  // v0.7.1: both hands to the groin in one frame
        [InlineData(0.09f, 0.1f, false)] // far, but over a long frame
        public void A_bone_jumps_when_it_moves_far_and_fast_in_one_frame(float distance, float dt, bool jumped)
        {
            Assert.Equal(jumped, PoseTrace.BoneJumped(new Vec3(0f, 1f, 0f), new Vec3(distance, 1f, 0f), dt));
        }
    }
}
