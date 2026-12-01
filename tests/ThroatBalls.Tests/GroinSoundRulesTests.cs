using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Nadi 2026-12-01: a groin hit gets "Damage Hurt ooh!" (gunpowderstudios, Freesound 863709, CC0), "zuerst der punch
    /// ... und dann nach 1s dieser sound wie im slap stick TV"; "Hit, OWWWWWWWW!" (xtrgamr, Freesound 261855, CC BY 4.0)
    /// as a second choice, not the default.
    /// </summary>
    public class GroinSoundRulesTests
    {
        [Fact]
        public void Ooh_is_the_default_and_owww_the_other_choice()
        {
            Assert.Equal(GroinSound.Ooh, default(GroinSound));
            Assert.Equal("groin-ooh.wav", GroinSoundRules.FileFor(GroinSound.Ooh));
            Assert.Equal("groin-owww.wav", GroinSoundRules.FileFor(GroinSound.Owww));
        }

        [Theory]
        [InlineData(GroinSound.Ooh, 0)]
        [InlineData(GroinSound.Owww, 1)]
        public void The_chosen_file_plays_when_it_is_there(GroinSound choice, int expected)
        {
            var names = new[] { "groin-ooh.wav", "groin-owww.wav", "groin-mine.wav" };
            Assert.Equal(expected, GroinSoundRules.Pick(names, choice, -1, 0.99));
        }

        [Fact]
        public void The_names_match_in_any_case()
        {
            Assert.Equal(0, GroinSoundRules.Pick(new[] { "GROIN-OWWW.WAV" }, GroinSound.Owww, -1, 0.5));
        }

        [Fact]
        public void Without_the_chosen_file_any_groin_file_plays()
        {
            var names = new[] { "groin-mine.wav", "groin-yours.wav" };
            Assert.Equal(0, GroinSoundRules.Pick(names, GroinSound.Ooh, -1, 0.1));
            Assert.Equal(1, GroinSoundRules.Pick(names, GroinSound.Ooh, 0, 0.1)); // never the same twice
            Assert.Equal(-1, GroinSoundRules.Pick(new string[0], GroinSound.Ooh, -1, 0.5));
            Assert.Equal(-1, GroinSoundRules.Pick(null, GroinSound.Ooh, -1, 0.5));
        }

        [Theory]
        [InlineData(ReactionKind.Groin, false, true)]
        [InlineData(ReactionKind.Down, false, true)]
        [InlineData(ReactionKind.Groin, true, false)] // the repeats: heavy breathing, at once
        [InlineData(ReactionKind.Throat, false, false)] // the choke comes with the punch
        [InlineData(ReactionKind.None, false, false)]
        public void Only_the_groins_first_sound_waits_after_the_punch(ReactionKind kind, bool repeat, bool waits)
        {
            Assert.Equal(waits, GroinSoundRules.Waits(kind, repeat));
        }

        [Theory]
        [InlineData(-1f, 5f, false)] // nothing waiting
        [InlineData(6f, 5.99f, false)]
        [InlineData(6f, 6f, true)]
        [InlineData(6f, 7f, true)]
        public void The_waiting_sound_is_due_at_its_time(float at, float now, bool due)
        {
            Assert.Equal(due, GroinSoundRules.Due(at, now));
        }

        [Fact]
        public void The_throat_lasts_two_seconds_by_default()
        {
            // Nadi 2026-12-01, after the headset run: 2 s (was 3 s).
            Assert.Equal(2f, OptionSpecs.ThroatDuration.Default);
        }

        [Fact]
        public void The_menu_names_them_as_they_sound()
        {
            Assert.Equal("Ooh", OptionTitles.Of(GroinSound.Ooh));
            Assert.Equal("Owww", OptionTitles.Of(GroinSound.Owww));
        }

        [Fact]
        public void The_delay_is_a_tenth_of_a_second_by_default_in_the_menu()
        {
            // Nadi 2026-12-01, after the headset run: 0.1 s (1 s at first).
            Assert.Equal(0.1f, OptionSpecs.GroinSoundDelay.Default, 3);
            Assert.Equal(0f, OptionSpecs.GroinSoundDelay.Min);
            Assert.Equal(2f, OptionSpecs.GroinSoundDelay.Max);
            Assert.Contains(OptionSpecs.GroinSoundDelay, OptionSpecs.All);
        }
    }
}
