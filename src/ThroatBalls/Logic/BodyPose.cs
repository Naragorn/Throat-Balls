namespace ThroatBalls.Logic
{
    /// <summary>What the body pose writes this frame (<see cref="BodyPose.Step"/>).</summary>
    public struct PoseFrame
    {
        public ShareAction HeightAction;
        public float Height;
        public ShareAction InjuredAction;
        public float Injured;
    }

    /// <summary>
    /// One NPC's body over his reactions, frame by frame: the animator's Height (bent over, down, up again) and Injured
    /// (the curled-up lying pose), both shared with the game and other mods (<see cref="SharedFloat"/>).
    ///
    /// Every curve starts where the body is and moves over time, so no change shows in one frame (flicker scan
    /// 2026-11-30): a reaction starts from what was shown before the knock-out (the defense's duck), the same spot again
    /// bends from where he is, the other spot takes over from where he is, and a reaction that ends before its curve is
    /// back (hit again, the mod turned off) lets go over <see cref="PoseRules.LetGoTime"/> instead of at once.
    /// </summary>
    public sealed class BodyPose
    {
        public BodyPose()
        {
            Height = new SharedFloat(1f);
            Injured = new SharedFloat(0f);
        }

        public SharedFloat Height { get; }

        public SharedFloat Injured { get; }

        /// <summary>The pose shown: Throat, Groin or Down while he reacts; None while he lets go after it.</summary>
        public ReactionKind Kind { get; private set; }

        /// <summary>When the current curve started (a reaction, the same spot again, letting go).</summary>
        public float StartedAt { get; private set; }

        public float StartHeight { get; private set; } = 1f;

        public float StartInjured { get; private set; }

        public float LetGoTime { get; private set; }

        /// <summary>Nothing held: Height and Injured are back at rest or someone else's.</summary>
        public bool Settled => !Height.Owned && !Injured.Owned;

        /// <summary>
        /// A reaction starts, or replaces the one running. The values before the knock-out are what was shown, after it
        /// where he rests (<see cref="SharedFloat.Begin"/>).
        /// </summary>
        public void Begin(ReactionKind kind, float now, float heightBefore, float heightAfter, float injuredBefore, float injuredAfter)
        {
            Kind = kind;
            StartedAt = now;
            StartHeight = Height.Begin(heightBefore, heightAfter);
            StartInjured = Injured.Begin(injuredBefore, injuredAfter);
        }

        /// <summary>The same spot again: the curve starts over from where he is (v0.7.1 put the get-up back to the bend in one frame).</summary>
        public void Again(float now, float readHeight, float readInjured)
        {
            StartedAt = now;
            StartHeight = Height.Owned ? Height.Last : readHeight;
            StartInjured = Injured.Owned ? Injured.Last : readInjured;
        }

        /// <summary>The reaction is over: whatever is still held goes back to rest over <paramref name="duration"/> seconds.</summary>
        public void LetGo(float now, float duration)
        {
            Kind = ReactionKind.None;
            StartedAt = now;
            StartHeight = Height.Holding;
            StartInjured = Injured.Holding;
            LetGoTime = duration;
        }

        /// <summary>The ragdoll fall: the ragdoll takes the height (Ragdoll.SetState writes it), the mod never writes it again in this reaction.</summary>
        public void KnockedDown()
        {
            Height.HandOver();
        }

        /// <summary>One frame: <paramref name="remaining"/> is the reaction's time left (0 while letting go).</summary>
        public PoseFrame Step(float now, float remaining, float readHeight, float readInjured, PoseSettings settings)
        {
            var elapsed = now - StartedAt;
            float height;
            float injured;
            if (Kind == ReactionKind.None)
            {
                height = PoseRules.Ease(StartHeight, Height.Rest, elapsed, LetGoTime);
                injured = PoseRules.Ease(StartInjured, Injured.Rest, elapsed, LetGoTime);
            }
            else
            {
                height = PoseRules.BodyHeight(Kind, elapsed, remaining, settings, StartHeight, Height.Rest);
                var curled = Injured.Rest + ((1f - Injured.Rest) * PoseRules.Curl(Kind, elapsed, remaining, settings));
                // From where it was at the start to the curve, over the bend (the curve itself starts at rest).
                injured = PoseRules.Ease(StartInjured, curled, elapsed, PoseRules.BendTime);
            }
            var frame = new PoseFrame();
            frame.HeightAction = Height.Step(readHeight, height, out frame.Height);
            frame.InjuredAction = Injured.Step(readInjured, injured, out frame.Injured);
            return frame;
        }

        /// <summary>At once back to rest (death, despawn, the mod unloaded): what to write, if the mod still holds it.</summary>
        public PoseFrame Restore(float readHeight, float readInjured)
        {
            var frame = new PoseFrame();
            frame.HeightAction = Height.Restore(readHeight, out frame.Height) ? ShareAction.Write : ShareAction.None;
            frame.InjuredAction = Injured.Restore(readInjured, out frame.Injured) ? ShareAction.Write : ShareAction.None;
            Kind = ReactionKind.None;
            return frame;
        }
    }
}
