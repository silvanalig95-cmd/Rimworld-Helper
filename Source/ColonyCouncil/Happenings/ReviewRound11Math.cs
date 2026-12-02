using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The review of content round 11's world and council parts (docs/review-round-11.md): the rules its fixes keep, without
    /// game types, so the tests can hold them (Tools/Tests/ReviewRound11Tests.cs).
    /// </summary>
    public static class RR11Math
    {
        // ---------------- The clear-out (R11C-E7) ----------------

        /// <summary>
        /// A piece of clothing worn out by the clear-out's rule: under <paramref name="belowPercent"/> of its strength, read as
        /// the game reads a bill's hit points (the share rounded to a hundredth), so what is counted is what the bill takes.
        /// </summary>
        public static bool Tattered(int hp, int maxHp, int belowPercent) =>
            maxHp > 0 && hp >= 0 && Math.Round(hp * 100.0 / maxHp, MidpointRounding.ToEven) < belowPercent;

        /// <summary>
        /// The top of the clear-out bill's own hit points (its ingredient filter, as a share), so it burns only what
        /// <see cref="Tattered"/> counts: under half, never a piece at half or better. The bill's other range (hpRange) only
        /// counts what is made for "do until"; it never kept anything off the fire.
        /// </summary>
        public static float BurnTop(int belowPercent) => Math.Max(0, belowPercent - 1) / 100f;

        // ---------------- The new store (R11C-E7) ----------------

        /// <summary>
        /// A room a new store may be marked in, by its role: a storeroom (a cooled one too), a workshop or factory, or a room
        /// with no other use. Never where people sleep, eat, heal, pray, learn or play, nor a cell, a barn or a containment
        /// room, where haulers would carry the colony's goods among prisoners, beasts or what is held there.
        /// </summary>
        public static bool StoreRoom(string role)
        {
            if (string.IsNullOrEmpty(role) || role == "None" || role == "Room") return true;
            return role.IndexOf("Storeroom", StringComparison.OrdinalIgnoreCase) >= 0 || role == "Workshop" || role.IndexOf("Factory", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ---------------- The charcoal-burners' logs (R11W-K5) ----------------

        /// <summary>Days the charcoal-burners fell none of the land's trees once the colony has carried them sixty logs: about two trees' worth.</summary>
        public const int LogsSpareDays = 2;

        /// <summary>The latest day an ask of a camp was given, read from the camp's marks ("logs@123"); -1 when never.</summary>
        public static int LastAsked(IEnumerable<string> marks, string key)
        {
            int last = -1;
            if (marks == null || string.IsNullOrEmpty(key)) return last;
            string head = key + "@";
            foreach (var m in marks)
                if (m != null && m.StartsWith(head, StringComparison.Ordinal) && int.TryParse(m.Substring(head.Length), out int d) && d > last)
                    last = d;
            return last;
        }

        /// <summary>The burners leave the land's trees today: logs were carried to them today or in the day before.</summary>
        public static bool FellingSpared(int soldDay, int today) => soldDay >= 0 && today >= soldDay && today - soldDay < LogsSpareDays;

        // ---------------- The planting's words (OnMapTimed, R11C-E3) ----------------

        /// <summary>The planting's message: "saplings" for trees, the plant's own name for a bed of herbs or a patch of crops.</summary>
        public static string PlantedKey(bool tree, int done) => tree ? (done == 1 ? "CC_Saplings_One" : "CC_Saplings_Many") : (done == 1 ? "CC_RR11_Planted_One" : "CC_RR11_Planted_Many");
    }
}
