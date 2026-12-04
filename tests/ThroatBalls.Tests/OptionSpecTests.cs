using System.Collections.Generic;
using System.Linq;
using ThroatBalls.Logic;
using Xunit;

namespace ThroatBalls.Tests
{
    public class OptionSpecTests
    {
        public static IEnumerable<object[]> AllSpecs()
        {
            return OptionSpecs.All.Select(spec => new object[] { spec.Name, spec });
        }

        [Theory]
        [MemberData(nameof(AllSpecs))]
        public void Default_is_one_of_the_values_exactly(string name, FloatOptionSpec spec)
        {
            // The game's mod menu finds the default with object.Equals on the
            // boxed float, so the default must be bit-identical to one entry.
            Assert.Contains(spec.Values(), v => v.Equals(spec.Default));
            Assert.False(string.IsNullOrEmpty(name));
        }

        [Theory]
        [MemberData(nameof(AllSpecs))]
        public void Values_run_from_min_to_max_in_steps(string name, FloatOptionSpec spec)
        {
            var values = spec.Values();

            Assert.Equal(spec.Min, values.First());
            Assert.Equal(spec.Max, values.Last(), 4);
            for (var i = 1; i < values.Length; i++)
            {
                Assert.Equal(spec.Step, values[i] - values[i - 1], 4);
            }
            Assert.False(string.IsNullOrEmpty(name));
        }

        [Fact]
        public void Option_names_are_unique()
        {
            // The game saves options by name per mod.
            var names = OptionSpecs.All.Select(s => s.Name).ToList();
            Assert.Equal(names.Count, names.Distinct().Count());
        }

        [Fact]
        public void Enum_defaults_are_the_first_entries()
        {
            // The mod menu cannot match an enum default and falls back to the first entry.
            Assert.Equal(0, (int)AllowedHits.BluntOnly);
            Assert.Equal(0, (int)ComboOrder.EitherOrder);
            Assert.Equal(0, (int)FallStyle.CurlUp);
            Assert.Equal(0, (int)DropWeapons.WhenTheyGoDown);
        }

        [Fact]
        public void Labels_show_units()
        {
            Assert.Equal("7 cm", OptionSpecs.ThroatZoneSize.Label(0.07f));
            Assert.Equal("1.5 m/s", OptionSpecs.MinHitSpeed.Label(1.5f));
            Assert.Equal("4 s", OptionSpecs.ComboWindow.Label(4f));
            Assert.Equal("-8 cm", OptionSpecs.GroinHeightOffset.Label(-0.08f));
            Assert.Equal("x0.6", OptionSpecs.GroinCrouchHeight.Label(0.6f));
            Assert.Equal("50 %", OptionSpecs.GroinKnockdownChance.Label(0.5f));
        }

        [Fact]
        public void Throat_zone_defaults_to_9_cm()
        {
            // Headset 2026-11-23: two fist hits missed the 7 cm throat zone by 2 and 7 mm (7.2 and 7.7 cm away);
            // Nadi 2026-11-24: "go für 9cm".
            Assert.Equal(0.09f, OptionSpecs.ThroatZoneSize.Default);
            Assert.Equal("9 cm", OptionSpecs.ThroatZoneSize.Label(OptionSpecs.ThroatZoneSize.Default));
        }

        [Fact]
        public void There_is_no_heavy_punch_speed_any_more()
        {
            // One punch clip since 2026-12-01 (Punch1 of PunchStrong): nothing left to pick light or heavy.
            Assert.DoesNotContain(OptionSpecs.All, o => o.Name == "Heavy Punch Speed");
        }

        [Fact]
        public void Stay_down_time_defaults_to_5_s_from_1_to_30_s()
        {
            // Hits While Down (Nadi, 2026-12-04): a hit on a man on the ground keeps him there this long.
            Assert.Equal(5f, OptionSpecs.StayDownDuration.Default);
            Assert.Equal(1f, OptionSpecs.StayDownDuration.Min);
            Assert.Equal(30f, OptionSpecs.StayDownDuration.Max);
            Assert.Equal("5 s", OptionSpecs.StayDownDuration.Label(5f));
            Assert.Equal("Stay Down Time", OptionSpecs.StayDownDuration.Name);
            Assert.Contains(OptionSpecs.StayDownDuration, OptionSpecs.All);
        }

        [Fact]
        public void Chances_default_as_asked()
        {
            // Nadi 2026-11-22: groin alone 50 %, both hits 100 %, every chance adjustable.
            Assert.Equal(0.5f, OptionSpecs.GroinKnockdownChance.Default);
            Assert.Equal(1f, OptionSpecs.ComboKnockdownChance.Default);
            Assert.Equal(1f, OptionSpecs.ThroatReactionChance.Default);
            Assert.Equal(1f, OptionSpecs.GroinReactionChance.Default);
            foreach (var spec in new[] { OptionSpecs.GroinKnockdownChance, OptionSpecs.ComboKnockdownChance, OptionSpecs.ThroatReactionChance, OptionSpecs.GroinReactionChance })
            {
                Assert.Equal(0f, spec.Min);
                Assert.Equal(1f, spec.Max);
                Assert.Contains(spec, OptionSpecs.All);
            }
        }
    }
}
