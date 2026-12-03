using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Stopping the throat's stun clip (v0.8.4). In game 1.4.0 Creature.StopAnimation acts only while
    /// isPlayingDynamicAnimation is set, and UpdateDynamicAnimation clears that flag whenever IsBusy is false, so the
    /// stun loop could play on under the Down, or after the throat ended (seen by Heel of Achilles on #-409936,
    /// 2026-12-03 20:30:50: StunLoop with the flag down for 15 s after "Throat end (hit again)").
    /// </summary>
    public class StunClipRulesTests
    {
        [Fact]
        public void No_clip_played_stops_nothing()
        {
            Assert.Equal(ClipStop.None, StunClipRules.Stop(played: false, flagUp: true, stunOnLayer: true));
            Assert.Equal(ClipStop.None, StunClipRules.Stop(played: false, flagUp: false, stunOnLayer: true));
            Assert.Equal(ClipStop.None, StunClipRules.Stop(played: false, flagUp: false, stunOnLayer: false));
        }

        [Fact]
        public void The_flag_up_on_the_stun_uses_the_game_stop()
        {
            Assert.Equal(ClipStop.Game, StunClipRules.Stop(played: true, flagUp: true, stunOnLayer: true));
        }

        [Fact]
        public void The_flag_down_with_the_stun_still_set_is_cut_on_the_animator()
        {
            // The bug: StopAnimation would do nothing and the loop would run on under the fall.
            Assert.Equal(ClipStop.Animator, StunClipRules.Stop(played: true, flagUp: false, stunOnLayer: true));
        }

        [Fact]
        public void Another_clip_set_since_is_left_alone()
        {
            // Someone else played a clip after the stun (the flag is theirs then): not the mod's to stop.
            Assert.Equal(ClipStop.None, StunClipRules.Stop(played: true, flagUp: true, stunOnLayer: false));
        }

        [Fact]
        public void Flag_down_and_no_stun_set_has_nothing_to_stop()
        {
            // The game ended the stun itself (its end clip ran, the loop override replaced): nothing left playing.
            Assert.Equal(ClipStop.None, StunClipRules.Stop(played: true, flagUp: false, stunOnLayer: false));
        }
    }
}
