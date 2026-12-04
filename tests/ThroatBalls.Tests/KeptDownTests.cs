using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Hits While Down (Nadi, 2026-12-04: "am boden liegende (egal ob durch throat balls oder sonst) können nun auch erneut
    /// in die eier oder throat gehauen werden ... dann bleiben sie erneut eine dauer liegen"): a counted hit on a man on
    /// the ground keeps him down for Stay Down Time; his own Down lasts longer; a man down from something else is held
    /// down (<see cref="ReactionKind.KeptDown"/>); again extends; off: as before.
    /// </summary>
    public class KeptDownTests
    {
        private const float StayDown = 5f;

        private static ReactionSettings Settings(bool on = true, float throatChance = 1f, float groinChance = 1f)
        {
            var s = ReactionRulesTests.Settings();
            s.HitsWhileDown = on;
            s.StayDownDuration = StayDown;
            s.ThroatReactionChance = throatChance;
            s.GroinReactionChance = groinChance;
            return s;
        }

        private static ReactionStep Hit(ReactionState state, HitZone zone, float now, ReactionSettings settings, bool onGround, float reactionRoll = 0f)
        {
            return ReactionRules.OnHit(state, zone, now, settings, new ReactionRolls(0f, reactionRoll, 0f), onGround);
        }

        /// <summary>This mod's own Down from throat then groin, started at 11 s, until 19 s.</summary>
        private static ReactionState OwnDown(ReactionSettings settings)
        {
            var throat = Hit(ReactionState.Idle, HitZone.Throat, 10f, settings, onGround: false).Next;
            return Hit(throat, HitZone.Groin, 11f, settings, onGround: false).Next;
        }

        // ---- Down from something else -------------------------------------------------------------------

        [Theory]
        [InlineData(HitZone.Throat)]
        [InlineData(HitZone.Groin)]
        public void A_hit_on_a_man_down_from_something_else_keeps_him_down(HitZone zone)
        {
            var step = Hit(ReactionState.Idle, zone, 10f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.StartKeptDown, step.Action);
            Assert.Equal(ReactionKind.KeptDown, step.Next.Kind);
            Assert.Equal(10f, step.Next.StartedAt);
            Assert.Equal(10f + StayDown, step.Next.Until);
            Assert.Equal(zone, step.Next.LastZone);
            Assert.Equal(10f, step.Next.LastZoneAt);
        }

        [Fact]
        public void A_groin_hit_on_the_ground_never_rolls_the_knockdown()
        {
            var settings = Settings();
            settings.GroinKnockdownChance = 1f;

            Assert.Equal(ReactionAction.StartKeptDown, Hit(ReactionState.Idle, HitZone.Groin, 10f, settings, onGround: true).Action);
        }

        [Fact]
        public void Hitting_him_again_on_the_ground_makes_it_last_longer()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            var step = Hit(kept, HitZone.Groin, 13f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.KeptDown, step.Action);
            Assert.Equal(ReactionKind.KeptDown, step.Next.Kind);
            Assert.Equal(10f, step.Next.StartedAt);
            Assert.Equal(13f + StayDown, step.Next.Until);
            Assert.Equal(HitZone.Groin, step.Next.LastZone);
        }

        [Fact]
        public void The_same_spot_again_later_also_makes_it_last_longer()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Groin, 10f, Settings(), onGround: true).Next;

            var step = Hit(kept, HitZone.Groin, 12f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.KeptDown, step.Action);
            Assert.Equal(12f + StayDown, step.Next.Until);
        }

        [Fact]
        public void Kept_down_longer_never_shortens_it()
        {
            var settings = Settings();
            var kept = Hit(ReactionState.Idle, HitZone.Groin, 10f, settings, onGround: true).Next;
            settings.StayDownDuration = 1f;

            var step = Hit(kept, HitZone.Throat, 11f, settings, onGround: true);

            Assert.Equal(10f + StayDown, step.Next.Until);
        }

        [Fact]
        public void Another_contact_of_the_same_blow_does_not_count_again()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Groin, 10f, Settings(), onGround: true).Next;

            var step = Hit(kept, HitZone.Groin, 10.1f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.SameBlow, step.Action);
            Assert.Equal(kept, step.Next);
        }

        [Fact]
        public void A_missed_reaction_roll_on_the_ground_is_shrugged_off()
        {
            var step = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(throatChance: 0.5f), onGround: true, reactionRoll: 0.7f);

            Assert.Equal(ReactionAction.Shrugged, step.Action);
            Assert.False(step.Next.IsActive);
        }

        [Fact]
        public void A_missed_roll_while_kept_down_changes_nothing_but_the_last_spot()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            var step = Hit(kept, HitZone.Groin, 12f, Settings(groinChance: 0f), onGround: true);

            Assert.Equal(ReactionAction.Shrugged, step.Action);
            Assert.Equal(kept.Until, step.Next.Until);
            Assert.Equal(ReactionKind.KeptDown, step.Next.Kind);
        }

        [Fact]
        public void Off_a_hit_on_the_ground_starts_the_upright_reaction_as_before()
        {
            var step = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(on: false), onGround: true);

            Assert.Equal(ReactionAction.Start, step.Action);
            Assert.Equal(ReactionKind.Throat, step.Next.Kind);
        }

        [Fact]
        public void On_his_feet_nothing_changes()
        {
            var step = Hit(ReactionState.Idle, HitZone.Groin, 10f, Settings(), onGround: false);

            Assert.Equal(ReactionAction.Start, step.Action);
            Assert.Equal(ReactionKind.Groin, step.Next.Kind);
        }

        [Theory]
        [InlineData(HitZone.Throat)]
        [InlineData(HitZone.Groin)]
        public void A_man_who_went_down_during_a_throat_or_groin_reaction_follows_the_usual_rules(HitZone first)
        {
            // Shoved over while he reacts (v0.8.5): his throat or groin reaction runs on; the other spot still takes him down.
            var reacting = Hit(ReactionState.Idle, first, 10f, Settings(), onGround: false).Next;
            var other = first == HitZone.Throat ? HitZone.Groin : HitZone.Throat;

            Assert.Equal(ReactionAction.Extend, Hit(reacting, first, 11f, Settings(), onGround: true).Action);
            Assert.Equal(ReactionAction.StartCombo, Hit(reacting, other, 11f, Settings(), onGround: true).Action);
        }

        [Fact]
        public void After_his_throat_reaction_ended_a_hit_on_the_ground_keeps_him_down()
        {
            var throat = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: false).Next;
            var ended = ReactionRules.OnTick(throat, 13f, true).Next;

            var step = Hit(ended, HitZone.Groin, 13.5f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.StartKeptDown, step.Action);
        }

        [Fact]
        public void The_end_forgets_the_spots_so_no_combo_follows_when_he_is_up()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            var step = ReactionRules.OnTick(kept, 15f, true, hitsWhileDown: true);

            Assert.Equal(ReactionAction.End, step.Action);
            Assert.Equal(ReactionState.Idle, step.Next);
        }

        [Fact]
        public void Kept_down_lasts_until_its_time()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            Assert.Equal(ReactionAction.None, ReactionRules.OnTick(kept, 14.9f, true, hitsWhileDown: true).Action);
        }

        [Fact]
        public void Turning_hits_while_down_off_lets_a_kept_down_man_go_at_once()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            var step = ReactionRules.OnTick(kept, 11f, true, hitsWhileDown: false);

            Assert.Equal(ReactionAction.End, step.Action);
            Assert.False(step.Next.IsActive);
        }

        [Fact]
        public void Turning_hits_while_down_off_leaves_his_own_down_alone()
        {
            var down = OwnDown(Settings());

            Assert.Equal(ReactionAction.None, ReactionRules.OnTick(down, 12f, true, hitsWhileDown: false).Action);
        }

        [Fact]
        public void The_mod_turned_off_ends_kept_down()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            Assert.Equal(ReactionAction.End, ReactionRules.OnTick(kept, 11f, false).Action);
        }

        [Fact]
        public void A_kept_down_man_is_not_forgotten_while_held()
        {
            var kept = Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

            Assert.False(ReactionRules.Forgettable(kept, 20f, Settings()));
        }

        // ---- His own Down --------------------------------------------------------------------------------

        [Theory]
        [InlineData(HitZone.Throat)]
        [InlineData(HitZone.Groin)]
        public void A_hit_during_his_own_down_keeps_him_down_longer(HitZone zone)
        {
            var down = OwnDown(Settings());
            Assert.Equal(ReactionKind.Down, down.Kind);
            Assert.Equal(19f, down.Until);

            var step = Hit(down, zone, 16f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.KeptDown, step.Action);
            Assert.Equal(ReactionKind.Down, step.Next.Kind);
            Assert.Equal(11f, step.Next.StartedAt);
            Assert.Equal(16f + StayDown, step.Next.Until);
        }

        [Fact]
        public void An_early_hit_in_his_own_down_never_shortens_it()
        {
            var down = OwnDown(Settings());

            var step = Hit(down, HitZone.Throat, 12f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.KeptDown, step.Action);
            Assert.Equal(19f, step.Next.Until);
        }

        [Fact]
        public void The_blow_that_took_him_down_does_not_count_again()
        {
            // Play log 2026-12-04 13:01:50: the groin blow that started the Down reached the groin again 90 ms later.
            var down = OwnDown(Settings());

            var step = Hit(down, HitZone.Groin, 11.09f, Settings(), onGround: true);

            Assert.Equal(ReactionAction.SameBlow, step.Action);
            Assert.Equal(down, step.Next);
        }

        [Fact]
        public void Groin_alone_down_then_a_contact_of_the_same_blow_does_not_count_again()
        {
            var settings = Settings();
            settings.GroinKnockdownChance = 1f;
            var down = Hit(ReactionState.Idle, HitZone.Groin, 10f, settings, onGround: false).Next;
            Assert.Equal(ReactionKind.Down, down.Kind);

            Assert.Equal(ReactionAction.SameBlow, Hit(down, HitZone.Groin, 10.2f, settings, onGround: true).Action);
            Assert.Equal(ReactionAction.KeptDown, Hit(down, HitZone.Groin, 10.3f, settings, onGround: true).Action);
        }

        [Fact]
        public void Off_hits_during_his_own_down_are_ignored_as_before()
        {
            var down = OwnDown(Settings(on: false));

            var step = Hit(down, HitZone.Throat, 16f, Settings(on: false), onGround: true);

            Assert.Equal(ReactionAction.IgnoredWhileDown, step.Action);
            Assert.Equal(down, step.Next);
        }

        [Fact]
        public void A_missed_roll_in_his_own_down_does_not_extend_it()
        {
            var down = OwnDown(Settings());

            var step = Hit(down, HitZone.Throat, 16f, Settings(throatChance: 0f), onGround: true);

            Assert.Equal(ReactionAction.Shrugged, step.Action);
            Assert.Equal(19f, step.Next.Until);
        }

        // ---- Other hits on a kept-down man (Next Hit Ends Reaction) --------------------------------------

        private static ReactionState Kept() => Hit(ReactionState.Idle, HitZone.Throat, 10f, Settings(), onGround: true).Next;

        [Fact]
        public void Always_another_hit_lets_him_up_now()
        {
            var step = ReactionRules.OnOtherHit(Kept(), 12f, NextHitEnds.Always, 1.5f, grace: 1f);

            Assert.Equal(ReactionAction.Interrupted, step.Action);
            Assert.False(step.Next.IsActive);
        }

        [Fact]
        public void Not_on_the_ground_another_hit_keeps_him_down()
        {
            Assert.Equal(ReactionAction.None, ReactionRules.OnOtherHit(Kept(), 12f, NextHitEnds.NotOnTheGround, 1.5f, grace: 1f).Action);
        }

        [Fact]
        public void Never_another_hit_keeps_him_down()
        {
            Assert.Equal(ReactionAction.None, ReactionRules.OnOtherHit(Kept(), 12f, NextHitEnds.Never, 1.5f, grace: 1f).Action);
        }

        [Fact]
        public void Inside_the_grace_period_another_hit_keeps_him_down()
        {
            Assert.Equal(ReactionAction.Grace, ReactionRules.OnOtherHit(Kept(), 10.5f, NextHitEnds.Always, 1.5f, grace: 1f).Action);
        }

        [Fact]
        public void Another_contact_of_the_same_blow_is_no_other_hit()
        {
            Assert.Equal(ReactionAction.SameBlow, ReactionRules.OnOtherHit(Kept(), 10.1f, NextHitEnds.Always, 1.5f, grace: 0f).Action);
        }
    }
}
