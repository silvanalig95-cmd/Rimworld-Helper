using System;

namespace ColonyCouncil
{
    /// <summary>
    /// Armed guests stand when raiders come (content round B1, proposal 4): the rules behind it, with no game types so the
    /// tests can run them. Whether a group stands is the camps' own rule (NpcGiveTakeMath.BraveChance), with who counts as
    /// brave widened to the peoples who live by fighting and to a caravan's guards (the player's answer of 6 December 2026).
    /// </summary>
    public static class GuestStandMath
    {
        /// <summary>The callings that live by fighting or keep arms as a matter of course: the Ashen Banner, the Lantern Wardens, the Hollow Fleet's crew, the Sunken Vault's folk.</summary>
        public static readonly string[] FightingCallings = { "mercenaries", "hunters", "crew", "vaultfolk" };

        public static bool FightingCalling(string calling) => calling != null && Array.IndexOf(FightingCallings, calling) >= 0;

        /// <summary>One who counts as brave for the stand: of a brave nature, of a people who live by fighting, or a caravan's guard.</summary>
        public static bool Brave(bool braveNature, bool fightingCalling, bool guard) => braveNature || fightingCalling || guard;

        /// <summary>
        /// One who stands when the group does: grown, armed and able to fight, not of a cowardly nature; in a caravan only its
        /// guards (the trader, the carriers and those for sale keep out of it).
        /// </summary>
        public static bool Stands(bool grown, bool armed, bool coward, bool caravan, bool guard) => grown && armed && !coward && (!caravan || guard);

        /// <summary>
        /// One who stood is still followed: downed (the game takes the downed out of their group, so they may die of it apart
        /// from it), or up, on the map and in their group.
        /// </summary>
        public static bool KeptStanding(bool downed, bool onTheMap, bool inGroup) => downed || onTheMap && inGroup;

        /// <summary>One who stood counts as fallen when it is over: dead, or downed (buried by the colony later, they are mourned).</summary>
        public static bool Fallen(bool dead, bool downed) => dead || downed;

        /// <summary>A colonist this near a guest who stands, and fighting too, fought beside them (cells).</summary>
        public const float FoughtBesideRange = 10f;

        /// <summary>How far a guest who doesn't stand looks for a roof and walls to take cover under (cells), and how long they stay there at most (hours).</summary>
        public const float CoverRange = 30f;
        public const int CoverHours = 6;

        /// <summary>The colony owes their people for the stand (FactionMemory "aid").</summary>
        public const int AidWeight = 10;

        /// <summary>A guest who fell in the stand, waiting to be buried by the colony: this many at most, for this many days.</summary>
        public const int MaxFallen = 6, FallenDays = 30;

        /// <summary>Still waiting to be buried (time turned back counts as still waiting).</summary>
        public static bool StillWaiting(int tick, int now, int ticksPerDay) => tick >= 0 && (now < tick || now - tick <= FallenDays * ticksPerDay);

        /// <summary>What their people think of a colonist who fought beside one of theirs (the outsiders' book: regard, warmth).</summary>
        public const float FoughtRegard = 6f, FoughtWarmth = 8f;
    }
}
