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

        /// <summary>Where a known face died, noted as they die: not known (the hooks off, or an older save), at the colony (its home, or a map with its people on it), away.</summary>
        public const int DiedUnknown = 0, DiedAtColony = 1, DiedAway = 2;

        /// <summary>
        /// Their people tell the colony of the death only when it happened away from it; at the colony it saw for itself. Where
        /// the death was not noted, the corpse at one of its homes stands in (as before).
        /// </summary>
        public static bool DeathToTell(int diedWhere, bool corpseAtHome) => diedWhere == DiedAway || diedWhere == DiedUnknown && !corpseAtHome;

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

        // ================= Proposal 13: their gifts carried through life =================

        /// <summary>
        /// What a people's gift is, as carried: a part of the body (the order's limb, the enclave's and the vault's surgery,
        /// the Lattice's mechlink and link), a beast (the herders'), a tree or a healroot patch (the Mossborn's seed), a gene
        /// taken out or a kind's genes written in (the Helix Works).
        /// </summary>
        public const string Body = "body", Beast = "beast", Tree = "tree", GeneOut = "geneOut", Xeno = "xeno";

        public static readonly string[] Groups = { Body, Beast, Tree, GeneOut, Xeno };

        /// <summary>How a gift stands: carried; lost, not yet told to its people; lost, and their people said so.</summary>
        public const int Carried = 0, LostUntold = 1, LostTold = 2;

        /// <summary>
        /// How a beast was lost: it died; it was sold (to a trader or a town); it was let go (released or gone wild, given to
        /// another people, left behind, or gone from the world). Anything else lost is simply lost.
        /// </summary>
        public const string LostDied = "died", LostSold = "sold", LostLetGo = "letGo";

        /// <summary>
        /// A beast's loss as the game has it now, or null while it is still the colony's: found dead, or no longer the colony's
        /// or no longer with it (on one of its maps, in a caravan or a transporter, lent out); not found at all, let go.
        /// </summary>
        public static string BeastLoss(bool found, bool dead, bool ours, bool withColony) =>
            !found ? LostLetGo : dead ? LostDied : ours && withColony ? null : LostLetGo;

        /// <summary>How a lost gift was lost: a beast's as noted (one noted before the how was kept had died), else null.</summary>
        public static string HowLost(GiftCarried g) =>
            g == null || g.group != Beast ? null : g.lost == LostSold || g.lost == LostLetGo ? g.lost : LostDied;

        /// <summary>
        /// A people's gift a colonist carries, as kept: the event's gift kind, the group, the colonist, the people (load id),
        /// its name (<see cref="label"/>, for the Story tab's tag), as said aloud (<see cref="said"/>, "the peg leg") and as
        /// written (<see cref="story"/>, "a peg leg"), the beast or tree it is (thing id, or -1), the hediff it is (def
        /// name, or null), when it was given, when their people last asked after it, and how it stands.
        /// </summary>
        public sealed class GiftCarried
        {
            public string kind, group, label, said, story, def;
            /// <summary>How a beast was lost (<see cref="LostDied"/>, <see cref="LostSold"/>, <see cref="LostLetGo"/>), or null.</summary>
            public string lost;
            public int colonist = -1, faction = -1, thing = -1, since, asked = -1, state;

            public string Key => kind + ":" + colonist;
        }

        public static string GiftEntry(GiftCarried g) => string.Join("|", new[]
        {
            Clean(g.kind), Clean(g.group), g.colonist.ToString(), g.faction.ToString(), Clean(g.label), Clean(g.said), Clean(g.story),
            g.thing.ToString(), Clean(g.def ?? ""), g.since.ToString(), g.asked.ToString(), g.state.ToString(), Clean(g.lost ?? "")
        });

        /// <summary>The gift an entry keeps, or null for one that can't be read (an entry of 0.452.0 has no how-lost: 12 parts).</summary>
        public static GiftCarried ParseGift(string entry)
        {
            var p = (entry ?? "").Split('|');
            if (p.Length != 12 && p.Length != 13) return null;
            var g = new GiftCarried { kind = p[0], group = p[1], label = p[4], said = p[5], story = p[6], def = p[8].Length == 0 ? null : p[8] };
            if (p.Length == 13 && p[12].Length > 0) g.lost = p[12];
            if (!int.TryParse(p[2], out g.colonist) || !int.TryParse(p[3], out g.faction) || !int.TryParse(p[7], out g.thing)
                || !int.TryParse(p[9], out g.since) || !int.TryParse(p[10], out g.asked) || !int.TryParse(p[11], out g.state)) return null;
            return g.colonist >= 0 && Array.IndexOf(Groups, g.group) >= 0 ? g : null;
        }

        /// <summary>The gifts carried kept, the newest this many (a colonist's gift of each kind once).</summary>
        public const int MaxCarried = 24;

        /// <summary>Adds a gift carried (the same kind for the same colonist again replaces it), the oldest let go past the cap.</summary>
        public static void KeepGift(List<string> gifts, GiftCarried g)
        {
            if (gifts == null || g == null || g.colonist < 0) return;
            string key = g.Key;
            gifts.RemoveAll(e => ParseGift(e)?.Key == key);
            gifts.Add(GiftEntry(g));
            while (gifts.Count > MaxCarried) gifts.RemoveAt(0);
        }

        /// <summary>Writes a gift back in its place (by its kind and colonist); false when it is no longer kept.</summary>
        public static bool PutGift(List<string> gifts, GiftCarried g)
        {
            if (gifts == null || g == null) return false;
            for (int i = 0; i < gifts.Count; i++)
                if (ParseGift(gifts[i])?.Key == g.Key)
                {
                    gifts[i] = GiftEntry(g);
                    return true;
                }
            return false;
        }

        /// <summary>Their people ask after it no sooner than this many days after it was given (not on the visit that gave it).</summary>
        public const float AskAfterDays = 2f;

        /// <summary>And again at most once in this many days (a year), whoever of theirs comes.</summary>
        public const float AskAgainDays = 60f;

        public static bool MayAsk(int now, int since, int asked) =>
            now - since >= AskAfterDays * DayTicks && (asked < 0 || now - asked >= AskAgainDays * DayTicks);

        /// <summary>The colonist walks over to them if no moment comes by itself within this many hours; dropped after a day.</summary>
        public const float AskSeekHours = 3f, AskHours = 24f;

        /// <summary>The colonist's answer by their mood: good from this mood up, poor under the other.</summary>
        public const float GoodMood = 0.65f, PoorMood = 0.35f;

        /// <summary>The visitor's question about the gift (Rimfolk_Pool_GiftCarried): [askBody], [askBeast], [askTree], [askGeneOut], [askXeno].</summary>
        public static string AskTag(string group) => "ask" + char.ToUpperInvariant(group[0]) + group.Substring(1);

        /// <summary>The colonist's answer, by their mood: of a beast [beastGood] [beastFair] [beastPoor], of anything else [giftGood] [giftFair] [giftPoor].</summary>
        public static string AnswerTag(string group, float mood) =>
            (group == Beast ? "beast" : "gift") + (mood >= GoodMood ? "Good" : mood < PoorMood ? "Poor" : "Fair");

        /// <summary>
        /// Their people's line when they hear it is lost: to the colonist ([lostBeast], [lost]), or, with the colonist away, to
        /// whoever of the colony is beside them ([lostOfBeast], [lostOf]); a beast sold or let go has its own
        /// ([lostBeastSold], [lostBeastLetGo], [lostOfBeastSold], [lostOfBeastLetGo]).
        /// </summary>
        public static string LostTag(string group, bool toThem, string how = null) =>
            (toThem ? "lost" : "lostOf") + (group == Beast ? "Beast" + HowSuffix(how) : "");

        private static string HowSuffix(string how) => how == LostSold ? "Sold" : how == LostLetGo ? "LetGo" : "";

        /// <summary>The message when their people hear of it, by how it was lost.</summary>
        public static string LostToldKey(string group, string how) => group == Beast ? "CC_Carried_LostToldBeast" + HowSuffix(how) : "CC_Carried_LostTold";

        /// <summary>The Story tab's words after a lost gift, by how it was lost.</summary>
        public static string StoryLostKey(string group, string how) =>
            group != Beast ? "CC_Carried_StoryLost" : how == LostSold ? "CC_Carried_StorySold" : how == LostLetGo ? "CC_Carried_StoryLetGo" : "CC_Carried_StoryDied";

        /// <summary>A gift that can be lost: a part of the body (gone from them), a beast (dead), a tree (cut down or burned); not genes or a healroot patch.</summary>
        public static bool Losable(string group, int thing, string def) =>
            group == Body ? def != null : (group == Beast || group == Tree) && thing >= 0;
    }
}
