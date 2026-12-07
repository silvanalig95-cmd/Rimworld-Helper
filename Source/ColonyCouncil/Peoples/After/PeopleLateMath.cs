using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of what follows the peoples' visits, later (docs/content-B1-proposals.md, proposals 11 to 13): one of
    /// the colony's own dead mourned with a people (who was closest, the second people who knows the first came, the tree
    /// the Mossborn planted at the grave); the same face coming back (who becomes a people's known face, which events cast
    /// them and how often, what they say). Shared with the tests (Tools/Tests/PeopleLateTests.cs); nothing here knows the game.
    /// </summary>
    public static class PeopleLateMath
    {
        public const int HourTicks = 2500, DayTicks = 60000;

        // ================= Proposal 11: when one of ours dies =================

        /// <summary>A colonist this well disposed to the dead (or kin, or their partner) was close to them.</summary>
        public const int FriendOpinion = 20;

        /// <summary>How close a colonist was to the dead: 3 their partner, 2 their kin, 1 a friend, 0 not close.</summary>
        public static int Closeness(bool partner, bool kin, int opinion) => partner ? 3 : kin ? 2 : opinion >= FriendOpinion ? 1 : 0;

        /// <summary>The tag of the closest one's line at the grave (Rimfolk_Pool_MournClosest), by how close they were.</summary>
        public static string ClosestTag(int closeness) => closeness >= 3 ? "partner" : closeness == 2 ? "kin" : closeness == 1 ? "friend" : null;

        /// <summary>A grave mourned at is shown once in this many hours (the vigil and the bell's moment are the same funeral).</summary>
        public const int MournedAgainHours = 12;

        /// <summary>The candle at the grave burns from dusk through the night after the funeral (it only shows after dark).</summary>
        public const int CandleHours = 18;

        /// <summary>A second people mourning the same dead knows the first came when that was within this many days.</summary>
        public const int SecondWithinDays = 60;

        /// <summary>Their visitor says so this long after the answer (once at the gate, before the walk to the grave).</summary>
        public const int SecondAfterTicks = HourTicks / 2;

        /// <summary>The second people's line is let go of when it can't be said within this many hours.</summary>
        public const int SecondDropHours = 6;

        /// <summary>The trees the Mossborn planted at the colony's graves kept, the newest this many.</summary>
        public const int MaxDeadTrees = 12;

        /// <summary>A tree for the dead, as kept: the tree's id, the dead's id and name, the people who planted it.</summary>
        public static string TreeEntry(int treeId, int deadId, string deadName, int factionId) =>
            treeId + "|" + deadId + "|" + Clean(deadName) + "|" + factionId;

        public static bool ParseTree(string entry, out int treeId, out int deadId, out string deadName, out int factionId)
        {
            treeId = deadId = factionId = -1;
            deadName = null;
            var parts = (entry ?? "").Split('|');
            if (parts.Length != 4 || !int.TryParse(parts[0], out treeId) || !int.TryParse(parts[1], out deadId) || !int.TryParse(parts[3], out factionId)) return false;
            deadName = parts[2];
            return treeId >= 0;
        }

        private static string Clean(string s) => (s ?? "?").Replace("|", "/");

        /// <summary>Adds a tree for the dead (the same tree again replaces its entry), the oldest let go past the cap.</summary>
        public static void KeepTree(List<string> trees, string entry)
        {
            if (trees == null || !ParseTree(entry, out int id, out _, out _, out _)) return;
            trees.RemoveAll(t => ParseTree(t, out int other, out _, out _, out _) && other == id);
            trees.Add(entry);
            while (trees.Count > MaxDeadTrees) trees.RemoveAt(0);
        }

        /// <summary>The entry of this tree, or null.</summary>
        public static string TreeOf(List<string> trees, int treeId)
        {
            if (trees == null) return null;
            foreach (var t in trees)
                if (ParseTree(t, out int id, out _, out _, out _) && id == treeId) return t;
            return null;
        }

        /// <summary>The Mossborn's note when the colony cuts down the tree they planted at a grave: a small wrong, under a debt's size.</summary>
        public const int FelledWeight = 4;

        // ================= Proposal 12: the same face comes back =================

        /// <summary>
        /// The peoples' events that may cast a known face as their visitor: the touchpoints at the gate and the callers
        /// (<see cref="PeopleAfterMath.Answers"/>), but those whose visitor is not someone come to visit (a deserter on the
        /// run, a sleeper in a casket, a lost mech, the sick in a batch, a child, walkers passing by).
        /// </summary>
        public static readonly HashSet<string> NoFace = new HashSet<string> { "BannerDeserter", "FleetSleeper", "LatticeLostMech", "HelixBatch", "VaultChild", "LongWalk" };

        public static bool CastsFace(string defName)
        {
            if (defName == null || !defName.StartsWith(PeopleAfterMath.Prefix)) return false;
            string key = defName.Substring(PeopleAfterMath.Prefix.Length);
            return PeopleAfterMath.Answers.ContainsKey(key) && !NoFace.Contains(key);
        }

        /// <summary>When such an event of their people comes and their known face fits, it is them this share of the time (else a new face, as ever).</summary>
        public const float FaceChance = 0.5f;

        /// <summary>Not cast again sooner than this many days after they were last at the colony.</summary>
        public const float FaceGapDays = 10f;

        /// <summary>
        /// The known face fits the person the event makes: of the kind it asks for (or it asks for anyone of their people),
        /// grown, of no family the event sets, of the sex and age it asks for.
        /// </summary>
        public static bool FaceFits(bool kindFits, bool child, bool lastName, bool kin, bool genderOk, bool ageOk) =>
            kindFits && !child && !lastName && !kin && genderOk && ageOk;

        /// <summary>What the known face says on arriving, by the colonist they knew: here, away from the map, dead, or none named.</summary>
        public static string ArriveTag(bool friendNamed, bool friendAlive, bool friendHere) =>
            !friendNamed ? "back" : !friendAlive ? "askDead" : friendHere ? "ask" : "askAway";

        /// <summary>The friend who sees them again walks over to greet them if no moment comes by itself within this many hours; dropped after a day.</summary>
        public const float GreetSeekHours = 2f, GreetHours = 24f;

        /// <summary>A face that died out in the world: their people say so at their next visit, within this many days, the newest few kept.</summary>
        public const int DeathToldDays = 60, MaxFaceDeaths = 6;

        public static string DeathEntry(int factionId, string name, string friend, int tick) => factionId + "|" + Clean(name) + "|" + Clean(friend ?? "") + "|" + tick;

        public static bool ParseDeath(string entry, out int factionId, out string name, out string friend, out int tick)
        {
            factionId = tick = -1;
            name = friend = null;
            var parts = (entry ?? "").Split('|');
            if (parts.Length != 4 || !int.TryParse(parts[0], out factionId) || !int.TryParse(parts[3], out tick)) return false;
            name = parts[1];
            friend = parts[2];
            return true;
        }

        /// <summary>A face's death noted once (by people and name), the oldest let go past the cap.</summary>
        public static void KeepDeath(List<string> deaths, string entry)
        {
            if (deaths == null || !ParseDeath(entry, out int f, out string n, out _, out _)) return;
            foreach (var d in deaths)
                if (ParseDeath(d, out int f2, out string n2, out _, out _) && f2 == f && n2 == n) return;
            deaths.Add(entry);
            while (deaths.Count > MaxFaceDeaths) deaths.RemoveAt(0);
        }
    }
}
