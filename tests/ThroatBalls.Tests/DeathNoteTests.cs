using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// What killed a man the mod holds, for the log (Debug Logging). The killing hit never reaches the mod's hit check:
    /// Creature.Damage raises the hit's OnEnd only for hits that do not kill. In the Windows run 20261204-090241 an NPC
    /// died inside 9-physics' grab step with health 48.2 and the log could not say from what.
    /// </summary>
    public class DeathNoteTests
    {
        [Fact]
        public void A_hit_from_the_player_names_damage_health_and_speed()
        {
            Assert.Equal("while Groin | a hit from the player: Blunt 52.3 damage on 48.2 health at 20.4 m/s",
                DeathNote.Describe(ReactionKind.Groin, KillSource.Player, "Blunt", 52.25f, 48.2f, 20.4f));
        }

        [Fact]
        public void A_hit_from_another_creature_says_so()
        {
            Assert.Equal("while Throat | a hit from another creature: Pierce 60.0 damage on 10.0 health at 3.0 m/s",
                DeathNote.Describe(ReactionKind.Throat, KillSource.OtherCreature, "Pierce", 60f, 10f, 3f));
        }

        [Fact]
        public void A_hit_from_no_creature_says_item_or_world()
        {
            Assert.Equal("while Down | a hit from no creature (an item or the world): Blunt 49.0 damage on 48.0 health at 7.5 m/s",
                DeathNote.Describe(ReactionKind.Down, KillSource.Nothing, "Blunt", 49f, 48f, 7.5f));
        }

        [Fact]
        public void A_kill_without_a_hit_names_no_numbers()
        {
            Assert.Equal("while Throat | killed without a hit (a direct kill)",
                DeathNote.Describe(ReactionKind.Throat, KillSource.NoHit, "Energy", 0f, 48f, 0f));
        }

        [Fact]
        public void After_the_reaction_says_so()
        {
            Assert.StartsWith("after his reaction | ", DeathNote.Describe(ReactionKind.None, KillSource.Player, "Blunt", 60f, 50f, 5f));
        }

        [Fact]
        public void Numbers_use_a_dot_in_every_culture()
        {
            var before = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Assert.Contains("52.3 damage", DeathNote.Describe(ReactionKind.Groin, KillSource.Player, "Blunt", 52.25f, 48.2f, 20.4f));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = before;
            }
        }
    }
}
