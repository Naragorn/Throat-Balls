namespace ThroatBalls.Logic
{
    /// <summary>
    /// What the Mod Menu shows for enum values. The game shows an enum's raw names ("BluntOnly"); a value list with
    /// titles reads better. The menu saves the index, so renaming a title keeps the player's choice.
    /// </summary>
    public static class OptionTitles
    {
        /// <summary>Blunt includes fists and kicks: the game deals them as Blunt damage (Nadi asked, 2026-11-24).</summary>
        public static string Of(AllowedHits value)
        {
            switch (value)
            {
                case AllowedHits.FistsAndKicksOnly:
                    return "Fists And Kicks Only";
                case AllowedHits.AnyHit:
                    return "Any Hit, Blades Too";
                default:
                    return "Fists, Kicks, Blunt Weapons";
            }
        }

        public static string Of(NextHitEnds value)
        {
            switch (value)
            {
                case NextHitEnds.NotOnTheGround:
                    return "Not On The Ground";
                case NextHitEnds.Never:
                    return "Never";
                default:
                    return "Always";
            }
        }

        public static string Of(GroinSound value) => value == GroinSound.Owww ? "Owww" : "Ooh";

        /// <summary>The clips numbered as Nadi picked them (their places in the game's group, by name).</summary>
        public static string Of(ThroatSound value)
        {
            return value == ThroatSound.Random
                ? "Random"
                : "Sound " + (GameSounds.FixedIndex(value) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
