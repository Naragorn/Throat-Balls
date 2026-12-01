using System;
using System.Collections.Generic;

namespace ThroatBalls.Logic
{
    /// <summary>Groin Sound option. Keep <see cref="Ooh"/> first: the game's mod menu falls back to the first entry.</summary>
    public enum GroinSound
    {
        /// <summary>"Damage Hurt ooh!" by gunpowderstudios (Freesound 863709, CC0): Nadi's pick, 2026-12-01.</summary>
        Ooh = 0,

        /// <summary>"Hit, OWWWWWWWW!" by xtrgamr (Freesound 261855, CC BY 4.0): the second choice.</summary>
        Owww = 1,
    }

    /// <summary>
    /// The groin's "ow" (Nadi, 2026-12-01): the game's own hit sound at the hit (light or heavy, as the game picks it), the
    /// "ooh" a second later, "wie im slap stick TV". Both
    /// files ship in the mod's Sounds folder (groin-ooh.wav, groin-owww.wav, the slam at the start of the OWWW cut off);
    /// the player's own groin*.wav files play when the chosen one is missing.
    /// </summary>
    public static class GroinSoundRules
    {
        public const string OohFile = "groin-ooh.wav";
        public const string OwwwFile = "groin-owww.wav";

        public static string FileFor(GroinSound choice) => choice == GroinSound.Owww ? OwwwFile : OohFile;

        /// <summary>
        /// Index of the groin file to play: the chosen one when it is there, else any of them (never the one played
        /// last, <see cref="OwnSounds.Pick"/>). -1 without files.
        /// </summary>
        public static int Pick(IReadOnlyList<string> names, GroinSound choice, int last, double roll)
        {
            if (names == null || names.Count == 0)
            {
                return -1;
            }
            var wanted = FileFor(choice);
            for (var i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return OwnSounds.Pick(names.Count, last, roll);
        }

        /// <summary>The first sound of a groin hit (and of the fall it can lead to) waits Groin Sound Delay after the hit.</summary>
        public static bool Waits(ReactionKind kind, bool repeat) => !repeat && (kind == ReactionKind.Groin || kind == ReactionKind.Down);

        /// <summary>A waiting sound (<paramref name="at"/> &gt;= 0) plays from its time on.</summary>
        public static bool Due(float at, float now) => at >= 0f && now >= at;
    }
}
