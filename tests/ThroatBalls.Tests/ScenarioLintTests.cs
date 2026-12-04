using System.IO;
using System.Linq;
using Xunit;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// The two traps of the Windows harness run 20261204-090241 (v0.8.5), checked on the scenario text before a run:
    /// - 8-down-far step 38 "expect-no-log POSE JUMP" failed on the harness's own line of step 33 ("STEP 33/40 PASS line 47:
    ///   expect-no-log POSE JUMP"): BasHarness searches the whole log since the mark (LogCursor.ContainsSinceMark), its own
    ///   STEP lines included. No POSE JUMP of the mod was in the log.
    /// - 1-throat and 2-groin found no SOUND line: 9-physics ran before them in the same run and set Sounds off; options are
    ///   saved (Options.opt) and the runner's --fresh-prefix clears the profile once per run, not per scenario.
    /// </summary>
    public class ScenarioLintTests
    {
        [Fact]
        public void The_same_no_log_check_twice_after_one_mark_finds_the_first_checks_own_line()
        {
            var findings = ScenarioLint.SelfMatches(new[] { "mark", "expect-no-log POSE JUMP", "wait 2", "expect-no-log POSE JUMP" });
            Assert.Single(findings);
            Assert.Contains("line 4", findings[0]);
        }

        [Fact]
        public void A_mark_between_the_two_checks_clears_it()
        {
            Assert.Empty(ScenarioLint.SelfMatches(new[] { "mark", "expect-no-log POSE JUMP", "mark", "expect-no-log POSE JUMP" }));
        }

        [Fact]
        public void An_expect_log_found_in_an_earlier_step_passes_on_that_step_and_is_named()
        {
            var findings = ScenarioLint.SelfMatches(new[] { "mark", "await-log 6 | Down end (time up)", "expect-log | Down end" });
            Assert.Single(findings);
            Assert.Contains("line 3", findings[0]);
        }

        [Fact]
        public void The_await_seconds_are_not_part_of_the_text()
        {
            // "2 | own" is not in "expect-log | own Groin": only the text after the seconds is searched.
            Assert.Empty(ScenarioLint.SelfMatches(new[] { "mark", "expect-log | own Groin", "await-log 2 | own Throat" }));
            Assert.Equal("| own Throat", ScenarioLint.SearchText("await-log 2 | own Throat"));
        }

        [Fact]
        public void A_needle_in_any_earlier_step_counts_not_only_in_log_checks()
        {
            var findings = ScenarioLint.SelfMatches(new[] { "mark", "set-option ThroatBalls \"Pose Trace\" true", "expect-no-log Pose Trace" });
            Assert.Single(findings);
        }

        [Fact]
        public void Steps_before_the_first_mark_count_from_the_start()
        {
            Assert.Single(ScenarioLint.SelfMatches(new[] { "expect-no-log Exception", "expect-no-log Exception" }));
        }

        [Fact]
        public void Comments_and_blank_lines_are_no_steps()
        {
            Assert.Empty(ScenarioLint.SelfMatches(new[] { "mark", "# expect-no-log POSE JUMP", "", "expect-no-log POSE JUMP" }));
        }

        [Fact]
        public void Different_texts_do_not_clash()
        {
            Assert.Empty(ScenarioLint.SelfMatches(new[] { "mark", "expect-no-log POSE STATE", "expect-no-log POSE JUMP" }));
        }

        [Fact]
        public void Outer_quotes_are_stripped_as_the_harness_does()
        {
            Assert.Equal("[ThroatBalls] LOW BLOW", ScenarioLint.SearchText("expect-log \"[ThroatBalls] LOW BLOW\""));
        }

        [Fact]
        public void Other_verbs_have_no_search_text()
        {
            Assert.Null(ScenarioLint.SearchText("wait 2"));
            Assert.Null(ScenarioLint.SearchText("mark"));
            Assert.Null(ScenarioLint.SearchText("await-log | no seconds"));
        }

        [Fact]
        public void A_sound_expected_without_Sounds_set_is_named()
        {
            var findings = ScenarioLint.SoundsNotSet(new[] { "wait-level", "mark", "expect-log | own Throat 'throat-" });
            Assert.Single(findings);
            Assert.Contains("line 3", findings[0]);
        }

        [Fact]
        public void A_sound_expected_after_Sounds_true_is_fine()
        {
            Assert.Empty(ScenarioLint.SoundsNotSet(new[] { "set-option ThroatBalls \"Sounds\" true", "await-log 2 | own Groin 'groin-ooh.wav'" }));
        }

        [Fact]
        public void A_sound_expected_after_Sounds_false_is_named()
        {
            Assert.Single(ScenarioLint.SoundsNotSet(new[] { "set-option ThroatBalls \"Sounds\" false", "expect-log | game punch 'Punch1'" }));
        }

        [Fact]
        public void Sounds_on_again_after_off_is_fine()
        {
            Assert.Empty(ScenarioLint.SoundsNotSet(new[]
            {
                "set-option ThroatBalls \"Sounds\" false", "set-option ThroatBalls \"Sounds\" true", "expect-log | heavybreath",
            }));
        }

        [Fact]
        public void A_sound_that_must_not_come_needs_no_setting()
        {
            // expect-no-log of a sound passes with Sounds off too; only a sound that must come depends on the option.
            Assert.Empty(ScenarioLint.SoundsNotSet(new[] { "expect-no-log | game punch", "expect-log | Throat start" }));
        }

        [Fact]
        public void Own_Sounds_is_not_the_Sounds_option()
        {
            Assert.Single(ScenarioLint.SoundsNotSet(new[] { "set-option ThroatBalls \"Own Sounds\" true", "expect-log | own Throat" }));
        }

        [Fact]
        public void Every_scenario_in_the_repo_passes_both_checks()
        {
            var problems = Directory.GetFiles(RepoDirectory("harness"), "*.txt", SearchOption.AllDirectories)
                .SelectMany(path =>
                {
                    var lines = File.ReadAllLines(path);
                    var name = Path.GetFileName(path);
                    return ScenarioLint.SelfMatches(lines).Concat(ScenarioLint.SoundsNotSet(lines)).Select(p => name + ": " + p);
                })
                .ToList();
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }

        private static string RepoDirectory(string relative)
        {
            for (var dir = new DirectoryInfo(System.AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, relative);
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(dir.FullName, "ThroatBalls.sln")))
                {
                    return candidate;
                }
            }
            throw new DirectoryNotFoundException(relative + " not found above the test folder");
        }
    }
}
