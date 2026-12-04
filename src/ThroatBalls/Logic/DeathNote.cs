using System.Globalization;

namespace ThroatBalls.Logic
{
    /// <summary>Where the hit that killed him came from, as far as the game's collision says.</summary>
    public enum KillSource
    {
        /// <summary>No collision: Creature.Kill() without a hit (a script, a console command).</summary>
        NoHit,

        /// <summary>The player's body, hand or held item.</summary>
        Player,

        /// <summary>An NPC's body or held item.</summary>
        OtherCreature,

        /// <summary>A hit with no creature behind it: a loose item, the world.</summary>
        Nothing,
    }

    /// <summary>
    /// The log line (Debug Logging) of a man who dies while the mod holds him. The killing hit never reaches the mod's
    /// hit check (Creature.Damage raises a hit's OnEnd only when it does not kill), so the kill event names it here.
    /// The damage is the hit's own, before the creature's damage multipliers.
    /// </summary>
    public static class DeathNote
    {
        public static string Describe(ReactionKind during, KillSource source, string damageType, float damage, float health, float speed)
        {
            var when = during == ReactionKind.None ? "after his reaction" : "while " + during;
            if (source == KillSource.NoHit)
            {
                return when + " | killed without a hit (a direct kill)";
            }
            return when + " | a hit from " + From(source) + ": " + damageType + " " + F(damage) + " damage on " + F(health) + " health at " + F(speed) + " m/s";
        }

        private static string From(KillSource source)
        {
            switch (source)
            {
                case KillSource.Player:
                    return "the player";
                case KillSource.OtherCreature:
                    return "another creature";
                default:
                    return "no creature (an item or the world)";
            }
        }

        private static string F(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
