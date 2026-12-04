using System;
using System.Collections.Generic;
using System.Globalization;

namespace ThroatBalls.Tests
{
    /// <summary>
    /// Checks on a BasHarness scenario's text (harness/*.txt) for traps a run only shows as a wrong FAIL or PASS.
    /// Test-side only: nothing of it ships in the mod.
    /// </summary>
    internal static class ScenarioLint
    {
        private static readonly string[] SoundTexts = { "SOUND |", "| own ", "| game Throat", "| game Groin", "| game punch", "heavybreath" };

        /// <summary>
        /// Log checks whose text is in an earlier step's own text since the last mark. BasHarness logs every step as
        /// "[BasHarness] STEP n/N PASS line L: &lt;step&gt; -- &lt;detail&gt;" into the log it searches, and searches from the mark
        /// with an ordinal IndexOf (LogCursor.ContainsSinceMark): such an expect-no-log always fails, an expect-log or
        /// await-log always passes. (A step's detail can match too; it is not in the scenario text and not checked here.)
        /// </summary>
        public static IReadOnlyList<string> SelfMatches(IEnumerable<string> lines)
        {
            var findings = new List<string>();
            var sinceMark = new List<string>();
            var number = 0;
            foreach (var raw in lines)
            {
                number++;
                var line = raw.Trim();
                if (IsNoStep(line))
                {
                    continue;
                }
                if (line == "mark")
                {
                    sinceMark.Clear();
                    continue;
                }
                var text = SearchText(line);
                if (text != null)
                {
                    var earlier = sinceMark.Find(step => step.IndexOf(text, StringComparison.Ordinal) >= 0);
                    if (earlier != null)
                    {
                        findings.Add("line " + number.ToString(CultureInfo.InvariantCulture) + " '" + line + "' matches the harness's own line of '" + earlier + "' since the mark");
                    }
                }
                sinceMark.Add(line);
            }
            return findings;
        }

        /// <summary>
        /// Checks that need one of the mod's sounds while the scenario has not set Sounds on itself. Options are saved and
        /// carried into the next scenario of the same run (the runner clears the profile once per run), so a scenario
        /// cannot rely on the default.
        /// </summary>
        public static IReadOnlyList<string> SoundsNotSet(IEnumerable<string> lines)
        {
            var findings = new List<string>();
            var soundsOn = false;
            var number = 0;
            foreach (var raw in lines)
            {
                number++;
                var line = raw.Trim();
                if (IsNoStep(line))
                {
                    continue;
                }
                if (line.StartsWith("set-option ThroatBalls \"Sounds\" ", StringComparison.Ordinal))
                {
                    soundsOn = line.EndsWith(" true", StringComparison.Ordinal);
                    continue;
                }
                var text = line.StartsWith("expect-no-log", StringComparison.Ordinal) ? null : SearchText(line);
                if (text != null && !soundsOn && IsSound(text))
                {
                    findings.Add("line " + number.ToString(CultureInfo.InvariantCulture) + " '" + line + "' needs a sound, but the scenario has not set \"Sounds\" true");
                }
            }
            return findings;
        }

        /// <summary>The text an expect-log, await-log or expect-no-log searches for, as BasHarness parses it; null for other steps.</summary>
        public static string SearchText(string line)
        {
            var space = line.IndexOf(' ');
            if (space < 0)
            {
                return null;
            }
            var verb = line.Substring(0, space);
            var rest = StripOuterQuotes(line.Substring(space + 1).Trim());
            switch (verb)
            {
                case "expect-log":
                case "expect-no-log":
                    return rest.Length > 0 ? rest : null;
                case "await-log":
                    var gap = rest.IndexOf(' ');
                    if (gap <= 0 || !double.TryParse(rest.Substring(0, gap), NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    {
                        return null;
                    }
                    var text = rest.Substring(gap + 1).Trim();
                    return text.Length > 0 ? text : null;
                default:
                    return null;
            }
        }

        private static bool IsNoStep(string line) => line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal);

        private static bool IsSound(string text)
        {
            foreach (var sound in SoundTexts)
            {
                if (text.IndexOf(sound, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static string StripOuterQuotes(string text)
        {
            return text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"' ? text.Substring(1, text.Length - 2) : text;
        }
    }
}
