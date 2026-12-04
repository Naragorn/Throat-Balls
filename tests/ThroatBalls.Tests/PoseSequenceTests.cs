using System;
using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// The body frame by frame at headset pace (90 fps), through every change the mod makes: start, the other spot,
    /// the same spot again, hit again, mod turned off, the fall, getting up, and other writers of the same animator
    /// values (the knock-out's own reset, the Achilles crawl, a grab, the ragdoll). Each test records the value the
    /// animator shows at the end of every frame and fails on a jump (flicker scan 2026-11-30).
    /// </summary>
    public class PoseSequenceTests
    {
        // Steepest default curve: the bend and the reflex let-go, 0.4 in 0.3 s = 0.015 per frame at 90 fps.
        private const float MaxStep = 0.02f;

        private static PoseSettings Settings(FallStyle style = FallStyle.CurlUp)
        {
            return new PoseSettings { GroinCrouchHeight = 0.6f, LyingHeight = 0.2f, FallTime = 1f, GetUpTime = 1.5f, FallStyle = style };
        }

        [Fact]
        public void Groin_alone_bends_holds_and_straightens_up_without_a_jump()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(1f);
            Assert.Equal(0.6f, sim.Height, 3);

            sim.Run(3.5f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
        }

        [Fact]
        public void Groin_then_throat_comes_up_over_the_bend_time()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(1f);

            sim.Begin(ReactionKind.Throat, 3f);
            sim.Run(0.1f);
            Assert.True(sim.Height < 0.8f);
            sim.Run(4f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
        }

        [Fact]
        public void Throat_then_groin_goes_down_curled_up_and_gets_up_without_a_jump()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Throat, 3f);
            sim.Run(1f);

            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(3f);
            Assert.Equal(0.2f, sim.Height, 3);
            Assert.Equal(1f, sim.Injured, 3);
            sim.Run(6f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.InRange(sim.MaxInjuredStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.Equal(0f, sim.Injured, 3);
            Assert.True(sim.Settled);
        }

        [Fact]
        public void The_same_spot_again_while_he_straightens_up_bends_him_again_smoothly()
        {
            // v0.7.1: the longer reaction put the get-up curve back to the crouch in one frame (0.87 -> 0.6).
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(3.2f);
            Assert.True(sim.Height > 0.7f);

            sim.Again(4f);
            sim.Run(1f);
            Assert.Equal(0.6f, sim.Height, 3);
            sim.Run(4f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
        }

        [Fact]
        public void Hit_again_he_straightens_up_in_a_reflex_not_in_one_frame()
        {
            // v0.7.1: End wrote the rest height at once, 0.6 -> 1 in one frame.
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(1f);

            sim.LetGo();
            sim.Run(PoseRules.BendTime / 2f);
            Assert.InRange(sim.Height, 0.7f, 0.9f);
            sim.Run(1f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
        }

        [Fact]
        public void Mod_turned_off_while_he_lies_he_gets_up_over_the_get_up_time()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(3f);

            sim.LetGo();
            sim.Run(0.75f);
            Assert.InRange(sim.Height, 0.5f, 0.7f);
            Assert.InRange(sim.Injured, 0.4f, 0.6f);
            sim.Run(1f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.InRange(sim.MaxInjuredStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.Equal(0f, sim.Injured, 3);
            Assert.True(sim.Settled);
        }

        [Fact]
        public void Hit_again_on_the_ground_he_gets_up_from_where_he_is()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(0.8f);

            sim.EndsIn(1.5f);
            sim.Run(2f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.InRange(sim.MaxInjuredStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.Equal(0f, sim.Injured, 3);
        }

        [Fact]
        public void A_new_hit_while_he_lets_go_starts_from_where_he_is()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(1f);
            sim.LetGo();
            sim.Run(0.1f);

            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(5f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
        }

        [Fact]
        public void A_ducking_man_bends_from_the_duck_and_the_knock_out_reset_never_shows()
        {
            // v0.7.1 read the height after the knock-out: the game's own StopDefense had set it to 1, so he stood up
            // from the duck in one frame and then bent down.
            var sim = new PoseSim(Settings()) { Height = 0.7f };

            sim.Begin(ReactionKind.Groin, 4f, knockOutHeight: 1f);
            Assert.Equal(0.7f, sim.Height, 3);
            sim.Run(5f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
        }

        [Fact]
        public void A_ducking_man_hit_in_the_throat_comes_up_from_the_duck()
        {
            var sim = new PoseSim(Settings()) { Height = 0.7f };

            sim.Begin(ReactionKind.Throat, 3f, knockOutHeight: 1f);
            Assert.Equal(0.7f, sim.Height, 3);
            sim.Run(4f);

            Assert.InRange(sim.MaxHeightStep, 0f, MaxStep);
            Assert.Equal(1f, sim.Height, 3);
            Assert.True(sim.Settled);
        }

        [Fact]
        public void A_crawler_the_achilles_mod_holds_is_never_written()
        {
            // The Achilles mod writes Height 0.2 and Injured 1 every frame for a crawler.
            var sim = new PoseSim(Settings()) { Height = 0.2f, Injured = 1f, OtherHeight = 0.2f, OtherInjured = 1f };

            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(9f);

            Assert.Equal(0, sim.HeightWrites);
            Assert.Equal(0, sim.InjuredWrites);
            Assert.Equal(0f, sim.MaxHeightStep);
            Assert.Equal(0f, sim.MaxInjuredStep);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_crawler_the_knock_out_stood_up_stays_down(bool achillesWritesFirst)
        {
            // A crawler that was defending: the knock-out's StopDefense writes 1 over the crawl's 0.2.
            var sim = new PoseSim(Settings()) { Height = 0.2f };
            if (achillesWritesFirst)
            {
                sim.OtherHeight = 0.2f;
            }
            else
            {
                sim.OtherHeightAfter = 0.2f;
            }

            sim.Begin(ReactionKind.Groin, 4f, knockOutHeight: 1f);
            Assert.Equal(0.2f, sim.Height, 3);
            sim.Run(5f);

            Assert.InRange(sim.MaxHeightStep, 0f, 0.02f);
            Assert.Equal(0.2f, sim.Height, 3);
        }

        [Fact]
        public void The_ragdoll_takes_the_height_at_the_fall_and_the_mod_never_writes_it_again()
        {
            var sim = new PoseSim(Settings(FallStyle.Ragdoll));
            sim.Begin(ReactionKind.Down, 8f);
            sim.Run(PoseRules.BendTime + 1f + 0.1f);
            Assert.True(sim.KnockedDown);
            var writes = sim.HeightWrites;

            sim.Run(8f);

            Assert.Equal(writes, sim.HeightWrites);
            Assert.Equal(0f, sim.Height);
        }

        [Fact]
        public void A_grab_takes_the_height_and_the_mod_leaves_it_to_the_end()
        {
            var sim = new PoseSim(Settings());
            sim.Begin(ReactionKind.Groin, 4f);
            sim.Run(1f);

            sim.OtherHeight = 0.9f;
            sim.Run(1f);
            var writes = sim.HeightWrites;
            sim.OtherHeight = null;
            sim.Height = 1f;
            sim.Run(3f);

            Assert.Equal(writes, sim.HeightWrites);
            Assert.Equal(1f, sim.Height);
        }
    }

    /// <summary>
    /// Runs <see cref="BodyPose"/> the way ReactionController does, one frame at a time, against a stand-in for the
    /// animator's Height and Injured, and records the largest change between two shown frames.
    /// </summary>
    internal sealed class PoseSim
    {
        public const float Frame = 1f / 90f;

        private readonly BodyPose pose = new BodyPose();
        private readonly PoseSettings settings;
        private ReactionKind kind = ReactionKind.None;
        private float startedAt;
        private float until;
        private bool recorded;
        private float shownHeight;
        private float shownInjured;

        public PoseSim(PoseSettings settings)
        {
            this.settings = settings;
        }

        public float Now { get; private set; } = 10f;

        /// <summary>The animator's Height; set before <see cref="Begin"/> for where he is.</summary>
        public float Height { get; set; } = 1f;

        public float Injured { get; set; }

        /// <summary>Another writer that sets the Height every frame before the mod (the game, a mod earlier in the list).</summary>
        public float? OtherHeight { get; set; }

        /// <summary>Another writer that sets the Height every frame after the mod (a later mod, a coroutine).</summary>
        public float? OtherHeightAfter { get; set; }

        public float? OtherInjured { get; set; }

        public float MaxHeightStep { get; private set; }

        public float MaxInjuredStep { get; private set; }

        public int HeightWrites { get; private set; }

        public int InjuredWrites { get; private set; }

        public bool KnockedDown { get; private set; }

        public bool Settled => pose.Settled;

        /// <summary>Every call and the frame of the largest Height step, for a failure's message.</summary>
        public System.Text.StringBuilder Log { get; } = new System.Text.StringBuilder();

        public string WorstHeightFrame { get; private set; } = string.Empty;

        public string WorstInjuredFrame { get; private set; } = string.Empty;

        /// <summary>A reaction starts (or replaces the one running); the knock-out may write the Height in between.</summary>
        public void Begin(ReactionKind next, float duration, float knockOutHeight = float.NaN)
        {
            Log.Append($"{Now:0.000} Begin {next} {duration:0.00}s knockout {knockOutHeight} at h {Height:0.000}\n");
            Record();
            var heightBefore = Height;
            if (!float.IsNaN(knockOutHeight))
            {
                Height = knockOutHeight;
            }
            pose.Begin(next, Now, heightBefore, Height, Injured, Injured);
            kind = next;
            startedAt = Now;
            KnockedDown = false;
            until = Now + duration;
            Apply(until - Now);
            if (OtherHeightAfter.HasValue)
            {
                Height = OtherHeightAfter.Value;
            }
            Record();
        }

        /// <summary>The same spot again: it lasts longer.</summary>
        public void Again(float duration)
        {
            Log.Append($"{Now:0.000} Again {duration:0.00}s at h {Height:0.000}\n");
            until = Math.Max(until, Now + duration);
            pose.Again(Now, Height, Injured);
        }

        /// <summary>Hit again while he is down (Hits While Down): he stays down at least <paramref name="duration"/> from now.</summary>
        public void StayDown(float duration)
        {
            Log.Append($"{Now:0.000} StayDown {duration:0.00}s at h {Height:0.000} inj {Injured:0.000}\n");
            until = Math.Max(until, Now + duration);
            pose.StayDown(Now, Height, Injured, settings);
        }

        /// <summary>Ended before its time (hit again, the mod turned off).</summary>
        public void LetGo()
        {
            Log.Append($"{Now:0.000} LetGo ({kind}) at h {Height:0.000}\n");
            var ended = kind;
            kind = ReactionKind.None;
            pose.LetGo(Now, PoseRules.LetGoTime(ended, settings));
        }

        /// <summary>Hit again on the ground: the end moves closer, never further (ReactionRules.OnOtherHit).</summary>
        public void EndsIn(float seconds)
        {
            if (Now + seconds >= until)
            {
                return;
            }
            Log.Append($"{Now:0.000} EndsIn {seconds:0.00}s at h {Height:0.000}\n");
            until = Now + seconds;
        }

        public void Run(float seconds)
        {
            var end = Now + seconds;
            while (Now < end - 1e-4f)
            {
                Now += Frame;
                if (OtherHeight.HasValue)
                {
                    Height = OtherHeight.Value;
                }
                if (OtherInjured.HasValue)
                {
                    Injured = OtherInjured.Value;
                }
                if (kind != ReactionKind.None && Now >= until)
                {
                    LetGo();
                }
                if (kind == ReactionKind.Down && settings.FallStyle == FallStyle.Ragdoll && !KnockedDown
                    && PoseRules.IsDown(kind, Now - startedAt, settings))
                {
                    // The glue knocks him down before the pose step; Ragdoll.SetState(Destabilized) writes Height 0.
                    KnockedDown = true;
                    Log.Append($"{Now:0.000} knocked down at h {Height:0.000}\n");
                    pose.KnockedDown();
                    Height = 0f;
                }
                Apply(kind != ReactionKind.None ? until - Now : 0f);
                if (OtherHeightAfter.HasValue)
                {
                    Height = OtherHeightAfter.Value;
                }
                Record();
            }
        }

        private void Apply(float remaining)
        {
            var frame = pose.Step(Now, remaining, Height, Injured, settings);
            if (frame.HeightAction == ShareAction.Write)
            {
                Height = frame.Height;
                HeightWrites++;
            }
            if (frame.InjuredAction == ShareAction.Write)
            {
                Injured = frame.Injured;
                InjuredWrites++;
            }
        }

        private void Record()
        {
            if (recorded && !KnockedDownThisFrame())
            {
                if (Math.Abs(Height - shownHeight) > MaxHeightStep)
                {
                    WorstHeightFrame = $"{Now:0.000}: {shownHeight:0.000} -> {Height:0.000} (pose {pose.Kind}, start {pose.StartHeight:0.000}, rest {pose.Height.Rest:0.000}, owned {pose.Height.Owned}, lost {pose.Height.Lost})";
                }
                MaxHeightStep = Math.Max(MaxHeightStep, Math.Abs(Height - shownHeight));
                if (Math.Abs(Injured - shownInjured) > MaxInjuredStep)
                {
                    WorstInjuredFrame = $"{Now:0.000}: {shownInjured:0.0000} -> {Injured:0.0000} (pose {pose.Kind}, start {pose.StartInjured:0.000}, rest {pose.Injured.Rest:0.000}, since {Now - pose.StartedAt:0.000} s)";
                }
                MaxInjuredStep = Math.Max(MaxInjuredStep, Math.Abs(Injured - shownInjured));
            }
            recorded = true;
            shownHeight = Height;
            shownInjured = Injured;
        }

        // The ragdoll's own write at the fall is the game's state change, not a pose curve.
        private bool KnockedDownThisFrame() => KnockedDown && shownHeight != 0f && Height == 0f;
    }
}
