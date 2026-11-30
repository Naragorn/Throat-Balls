using System;
using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Random reactions, hits and ends at random moments, with random settings from the option ranges: whatever the
    /// order, the shown Height and Injured never move faster than the steepest curve the options allow (a 0.2 s fall
    /// from 1 to 0, 5 per second), so no change shows in one frame. Fixed seeds: a failure repeats.
    /// </summary>
    public class PoseFuzzTests
    {
        // 5 per second at 90 fps, plus 1 % for the float clock (a 0.2 s fall from 1 to 0 is exactly this steep).
        private const float MaxStep = 5f * PoseSim.Frame * 1.01f;

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void No_sequence_of_hits_and_ends_makes_the_body_jump(int seed)
        {
            var random = new Random(seed);
            for (var run = 0; run < 40; run++)
            {
                var settings = RandomSettings(random);
                var sim = new PoseSim(settings) { Height = Pick(random, 1f, 1f, 0.7f, 0.2f) };
                var kinds = new[] { ReactionKind.Throat, ReactionKind.Groin, ReactionKind.Down };
                var reacting = false;
                for (var step = 0; step < 12; step++)
                {
                    switch (random.Next(5))
                    {
                        case 0:
                        case 1:
                            var duck = random.Next(4) == 0 ? 1f : float.NaN;
                            sim.Begin(kinds[random.Next(kinds.Length)], 1f + (float)random.NextDouble() * 8f, duck);
                            reacting = true;
                            break;
                        case 2:
                            if (reacting)
                            {
                                sim.Again(1f + (float)random.NextDouble() * 4f);
                            }
                            break;
                        case 3:
                            if (reacting)
                            {
                                sim.LetGo();
                                reacting = false;
                            }
                            break;
                        default:
                            if (reacting)
                            {
                                sim.EndsIn(settings.GetUpTime);
                            }
                            break;
                    }
                    sim.Run((float)random.NextDouble() * 3f);
                }
                sim.Run(10f);

                Assert.True(sim.MaxHeightStep <= MaxStep, "seed " + seed + " run " + run + ": height step " + sim.MaxHeightStep
                    + " at " + sim.WorstHeightFrame + " | " + Describe(settings) + "\n" + sim.Log);
                Assert.True(sim.MaxInjuredStep <= MaxStep, "seed " + seed + " run " + run + ": injured step " + sim.MaxInjuredStep
                    + " at " + sim.WorstInjuredFrame + " | " + Describe(settings) + "\n" + sim.Log);
                Assert.True(sim.Settled, "seed " + seed + " run " + run + ": still holds the body 10 s after the last change");
            }
        }

        private static string Describe(PoseSettings s) => $"crouch {s.GroinCrouchHeight} lying {s.LyingHeight} fall {s.FallTime} getup {s.GetUpTime} {s.FallStyle}";

        private static PoseSettings RandomSettings(Random random)
        {
            return new PoseSettings
            {
                GroinCrouchHeight = Range(random, OptionSpecs.GroinCrouchHeight),
                LyingHeight = Range(random, OptionSpecs.LyingHeight),
                FallTime = Range(random, OptionSpecs.FallTime),
                GetUpTime = Range(random, OptionSpecs.GetUpTime),
                FallStyle = random.Next(2) == 0 ? FallStyle.CurlUp : FallStyle.Ragdoll,
            };
        }

        private static float Range(Random random, FloatOptionSpec spec)
        {
            var values = spec.Values();
            return values[random.Next(values.Length)];
        }

        private static float Pick(Random random, params float[] values) => values[random.Next(values.Length)];
    }
}
