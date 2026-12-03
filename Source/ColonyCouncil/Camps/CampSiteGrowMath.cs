using System;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// What a camp has to build with (CampKindDef.means): poor folk put up tents or bedrolls and a fire and add little; an
    /// ordinary camp huts, racks and a pen; a well-off one proper huts with doors, a table, lights, a storehouse and its
    /// trade's workshop. Ordinary is first, so a camp that says nothing builds as camps always did.
    /// </summary>
    public enum CampMeans
    {
        Ordinary,
        Poor,
        WellOff
    }

    /// <summary>
    /// Old camps' sites that a later camp moves into, and that grow as camps come back to them (the player's request, 3
    /// December 2026: "a camp builds up on what is already there"; and "camps shouldn't necessarily be forced to reuse an old
    /// camp, but it should be used when it makes sense, and only a rarity"). Which camps may move in at all, which sites fit
    /// them, the modest chance they do, how far a site has grown (its stage: a fire with tents, huts, a settled camp, a small
    /// hamlet), what a camp of its means and trade adds there, and what stays at the site when they go. Pure (no game
    /// types), so Tools/Tests checks it.
    /// </summary>
    public static class CampSiteGrowMath
    {
        // ---------------- Who may move in ----------------

        /// <summary>A kind that pitches by what it came for goes there, never to an old site: the water, the ice, the ruins, the monolith, the edge, the woods, the rock, a wild herd.</summary>
        public static readonly string[] PlaceNeeds = { "fish", "ice", "ruins", "monolith", "edge", "woods", "stone", "wildHerd" };

        /// <summary>
        /// A kind may take an old site: it leaves its constructions standing, comes in peace, and pitches anywhere (no place it
        /// needs, no work at a crashed hull, no place of its own ways, no ruins or ore it seeks). Kinds that come for a
        /// condition (a harvest behind, a flock to shear, children to teach) may.
        /// </summary>
        public static bool MayMoveIn(string needs, string work, bool ownPlace, bool leavesStanding, bool fights, bool seeksPlace)
        {
            if (!leavesStanding || fights || ownPlace || seeksPlace) return false;
            if (work == "hull") return false;
            return string.IsNullOrEmpty(needs) || !PlaceNeeds.Contains(needs);
        }

        // ---------------- Means and trade ----------------

        /// <summary>
        /// A kind's means: what its def says (poor, ordinary, wellOff), else by what it is: a trader or a kind with a stall is
        /// well-off; one that sleeps round the fire, or a lone soul, is poor; the rest are ordinary.
        /// </summary>
        public static CampMeans MeansFor(bool trader, bool stall, CampSleepForm sleep, int mostPeople, string given)
        {
            if (TryMeans(given, out var m)) return m;
            if (trader || stall) return CampMeans.WellOff;
            if (sleep == CampSleepForm.Ring || mostPeople <= 1) return CampMeans.Poor;
            return CampMeans.Ordinary;
        }

        /// <summary>A def's word for its means; false for none or a word it doesn't know.</summary>
        public static bool TryMeans(string given, out CampMeans means)
        {
            means = CampMeans.Ordinary;
            switch ((given ?? "").Trim().ToLowerInvariant())
            {
                case "poor": means = CampMeans.Poor; return true;
                case "ordinary": means = CampMeans.Ordinary; return true;
                case "welloff": means = CampMeans.WellOff; return true;
                default: return false;
            }
        }

        /// <summary>Every trade a camp can have, besides none: what it works at and what its workshop is.</summary>
        public static readonly string[] Trades = { "smith", "brewer", "tailor", "hunter", "fisher", "healer", "cook", "crafter", "miner", "woodcutter", "herder", "trader", "faith" };

        /// <summary>
        /// A kind's trade: what its def says, else by its task at the camp (the smith's forge, the healer's tending, the
        /// herder's herd, the trader's stall, prayer or a vigil, prospecting or dressing stone, splitting logs, stretching
        /// pelts, mending lines), else its first calling (hunting, fishing, mining), else a trader; none otherwise.
        /// </summary>
        public static string TradeFor(string task, string firstWork, bool trader, string given)
        {
            if (!string.IsNullOrEmpty(given)) return given == "none" ? null : given;
            switch (task)
            {
                case "Council_CampSmith": return "smith";
                case "Council_CampHeal":
                case "Council_CampTend":
                case "Rimfolk_CampSortHerbs": return "healer";
                case "Council_CampHerd": return "herder";
                case "Council_CampKeepStall": return "trader";
                case "Council_CampPray":
                case "Council_CampVigil": return "faith";
                case "Council_CampProspect":
                case "Rimfolk_CampDressStone": return "miner";
                case "Rimfolk_CampSplitLogs": return "woodcutter";
                case "Rimfolk_CampStretchPelts": return "hunter";
                case "Rimfolk_CampMendLines": return "fisher";
            }
            switch (firstWork)
            {
                case "Hunt": return "hunter";
                case "Fish": return "fisher";
                case "Mine": return "miner";
            }
            return trader ? "trader" : null;
        }

        /// <summary>
        /// The workshops of a trade, in order (Rimfolk_CampKits.xml grows): the smith's forge, the brewer's brewery, the
        /// tailor's bench, the hunter's and fisher's drying rack and butcher's table, the healer's shelf of remedies, the cook's
        /// hearth, the crafter's bench, the miner's stonecutter's table, the woodcutter's firewood rack, the trader's
        /// storehouse, the faithful's altar. A herder's pen comes with their beasts.
        /// </summary>
        public static List<string> Workshops(string trade)
        {
            switch (trade)
            {
                case "smith": return new List<string> { "forge" };
                case "brewer": return new List<string> { "brewery" };
                case "tailor": return new List<string> { "tailoring" };
                case "hunter":
                case "fisher": return new List<string> { "drying", "butchery" };
                case "healer": return new List<string> { "ailments" };
                case "cook": return new List<string> { "hearth" };
                case "crafter": return new List<string> { "crafting" };
                case "miner": return new List<string> { "stonework" };
                case "woodcutter": return new List<string> { "woodpile" };
                case "trader": return new List<string> { "store" };
                case "faith": return new List<string> { "shrine" };
                default: return new List<string>();
            }
        }

        /// <summary>The additions only a site that grows has (on top of CampBuildMath.GrowRoles): the workshops, a windbreak, a palisade.</summary>
        public static readonly string[] SiteRoles = { "forge", "brewery", "butchery", "ailments", "hearth", "crafting", "windbreak", "palisade" };

        /// <summary>A workshop: where a trade is worked (and what a site is known for).</summary>
        public static readonly string[] WorkshopRoles = { "forge", "brewery", "tailoring", "drying", "butchery", "ailments", "hearth", "crafting", "stonework", "woodpile" };

        /// <summary>
        /// What stays at the site when a camp that leaves its constructions standing goes, even what could be carried: what
        /// camps add to a site (a lean-to's posts, a pen, racks and benches, the workshops, a latrine, a banner, an altar, the
        /// stores, a windbreak, a palisade, the seats round the fire). Beds, tables and their seats, the stall, the lights and
        /// a store tent go with them as before.
        /// </summary>
        public static bool SiteKeeps(string role)
        {
            switch (role)
            {
                case "post":
                case "fence":
                case "fireseat":
                case "drying":
                case "stonework":
                case "tailoring":
                case "woodpile":
                case "shrine":
                case "banner":
                case "latrine":
                case "basket":
                case "store":
                case "stash":
                    return true;
                default:
                    return SiteRoles.Contains(role);
            }
        }

        // ---------------- Which sites fit ----------------

        /// <summary>How the land lies round a site, from what is within reach of its fire (half the cells counted): water, rock, trees or open ground.</summary>
        public static string Lies(int water, int rock, int trees) => water >= 6 ? "water" : rock >= 8 ? "rock" : trees >= 10 ? "trees" : "open";

        /// <summary>A trade that works the land goes where the land has it: fishers by water, miners by rock, woodcutters among trees.</summary>
        public static bool SuitsTrade(string trade, string lies)
        {
            switch (trade)
            {
                case "fisher": return lies == "water";
                case "miner": return lies == "rock";
                case "woodcutter": return lies == "trees";
                default: return true;
            }
        }

        /// <summary>
        /// A site suits a camp's means: poor folk take a plain one (a fire, huts at most), not a settled camp; well-off folk
        /// want shelter standing; ordinary folk take any.
        /// </summary>
        public static bool SuitsMeans(CampMeans means, int stage, bool shelterStands)
        {
            switch (means)
            {
                case CampMeans.Poor: return stage <= 1;
                case CampMeans.WellOff: return shelterStands || stage >= 1;
                default: return true;
            }
        }

        /// <summary>
        /// A site fits them: none of it the colony's, nothing of the colony's built near it (its home area alone is no bar),
        /// no other camp near, no enemy of theirs holding it; its fire pit or some shelter standing; beds' places for at least
        /// their fewest; it suits their means and their trade.
        /// </summary>
        public static bool Fits(GroundFacts g, int fewest, CampMeans means, int stage, string trade, string lies, bool enemyHolds)
        {
            if (g.claimed || g.colonyNear || g.campNear || enemyHolds || g.standing <= 0) return false;
            if (!g.fireStands && !g.shelterStands) return false;
            if (g.beds < Math.Max(1, fewest)) return false;
            return SuitsMeans(means, stage, g.shelterStands) && SuitsTrade(trade, lies);
        }

        // ---------------- How often ----------------

        /// <summary>The chance at a site held once, a little more for each stay it has seen since, and the most at a well-known site.</summary>
        public const float FirstChance = 0.35f, PerHold = 0.075f, MostChance = 0.5f;
        /// <summary>A site left this many days ago is as fresh as ever; then the chance fades over <see cref="FadeDays"/> to <see cref="FadeFloor"/> of itself.</summary>
        public const float FreshDays = 15f, FadeDays = 90f, FadeFloor = 0.35f;

        /// <summary>
        /// The chance a camp that has a fitting site moves into it rather than pitching fresh: modest (about one in three at a site
        /// held once), a little more for each stay it has seen (up to one in two at a well-known site), more for their own
        /// people's old site and for one with their trade's workshop; less the longer it has stood empty. Not by how many
        /// camps the land takes: the more camps come, the more often it happens by itself.
        /// </summary>
        public static float TakeChance(int holds, float daysEmpty, bool theirs, bool workshop)
        {
            float p = Math.Min(MostChance, FirstChance + PerHold * Math.Max(0, holds - 1));
            if (theirs) p *= 1.3f;
            if (workshop) p *= 1.2f;
            p = Math.Min(MostChance, p);
            return p * Fade(daysEmpty);
        }

        /// <summary>How fresh a site left this many days ago still is (1 fresh, down to <see cref="FadeFloor"/>).</summary>
        public static float Fade(float daysEmpty)
        {
            if (daysEmpty <= FreshDays) return 1f;
            float t = Math.Min(1f, (daysEmpty - FreshDays) / FadeDays);
            return 1f - t * (1f - FadeFloor);
        }

        /// <summary>Which fitting site they make for: their own people's old site likeliest, then one with their trade's workshop, then a well-known one.</summary>
        public static float SiteWeight(bool theirs, bool workshop, int holds) => (theirs ? 3f : 1f) * (workshop ? 2f : 1f) * (1f + 0.25f * Math.Min(4, Math.Max(0, holds)));

        // ---------------- How far a site has grown ----------------

        /// <summary>The stages a site grows through: a fire with tents or bedrolls, huts, a settled camp, a small hamlet.</summary>
        public const int Hamlet = 3;

        /// <summary>
        /// How far what stands at a site has grown: (1) huts with walls and a door, or a windbreak; (2) that and two of a
        /// fence or palisade, a store, a workshop; (3) that and two of a meeting place (seats round the fire or a hearth), an
        /// altar or a banner, a pen; else (0) a fire with tents or bedrolls.
        /// </summary>
        public static int StageOf(ICollection<string> standing)
        {
            if (standing == null) return 0;
            bool Has(params string[] roles) => roles.Any(standing.Contains);
            if (!Has("hut", "door", "windbreak", "wall")) return 0;
            int settled = (Has("palisade", "fence") ? 1 : 0) + (Has("store", "basket", "stash", "storewall", "woodpile") ? 1 : 0) + (WorkshopRoles.Any(standing.Contains) ? 1 : 0);
            if (settled < 2) return 1;
            int hamlet = (Has("fireseat", "hearth") ? 1 : 0) + (Has("shrine", "banner") ? 1 : 0) + (Has("fence") ? 1 : 0);
            return hamlet >= 2 ? Hamlet : 2;
        }

        /// <summary>The furthest a camp of these means raises a site: poor folk add nothing to it, ordinary folk up to a settled camp, well-off folk up to a hamlet.</summary>
        public static int MaxStage(CampMeans means) => means == CampMeans.Poor ? 0 : means == CampMeans.WellOff ? Hamlet : 2;

        /// <summary>
        /// A site's stage once a camp leaves it: a new site is at most huts; a stay that built on an old one raises it a step
        /// (never past what now stands, nor past what the camp's means reach, unless it was there already); a stay that added
        /// nothing keeps it where it was, or lower when what made it is gone.
        /// </summary>
        public static int StageAfter(int before, int now, bool built, CampMeans means)
        {
            if (before < 0) return Math.Min(1, now);
            if (!built) return Math.Min(before, now);
            return Math.Min(Math.Min(before + 1, now), Math.Max(before, MaxStage(means)));
        }

        // ---------------- What a camp adds ----------------

        /// <summary>
        /// How many times a camp adds to itself, by its means (<paramref name="usual"/>: CampBuildMath.GrowCeiling): poor
        /// folk once at most; ordinary folk as usual, once more at an old site they build on; well-off folk once more, and
        /// once more again at an old site; never past CampBuildMath.GrowMost.
        /// </summary>
        public static int Ceiling(CampMeans means, int usual, bool atSite)
        {
            if (usual <= 0) return 0;
            switch (means)
            {
                case CampMeans.Poor: return Math.Min(usual, 1);
                case CampMeans.WellOff: return Math.Min(CampBuildMath.GrowMost, usual + 1 + (atSite ? 1 : 0));
                default: return Math.Min(CampBuildMath.GrowMost, usual + (atSite ? 1 : 0));
            }
        }

        /// <summary>
        /// The next step of the old site they moved into, first of what they add, when their means reach it: a windbreak where
        /// no hut or windbreak stands (to huts); a palisade and their workshop, or a store (to a settled camp); a meeting place
        /// by the fire (a hearth for cooks, else seats), an altar for a people of a faith or else a banner, a pen for their
        /// beasts (to a small hamlet). None at a fresh site.
        /// </summary>
        public static List<string> StageWants(GrowFacts f)
        {
            var list = new List<string>();
            if (!f.atSite) return list;
            int next = f.stage + 1;
            if (next > MaxStage(f.means)) return list;
            switch (next)
            {
                case 1:
                    if (!f.sheltered) list.Add("windbreak");
                    break;
                case 2:
                    list.Add("palisade");
                    var shop = Workshops(f.trade).FirstOrDefault(r => WorkshopRoles.Contains(r));
                    list.Add(shop ?? "store");
                    break;
                default:
                    list.Add(f.trade == "cook" ? "hearth" : "fireseat");
                    list.Add(f.faith ? "shrine" : "banner");
                    if (f.beasts) list.Add("fence");
                    break;
            }
            return list;
        }

        /// <summary>A well-off camp's table and lights (CampBuildMath.TablesFor, LightsFor): poor folk eat round the fire with one torch at most; well-off folk have a table even for a short stay and one light more.</summary>
        public static int Tables(CampMeans means, int usual, bool dines) => means == CampMeans.Poor ? 0 : means == CampMeans.WellOff && dines ? Math.Max(1, usual) : usual;

        public static int Lights(CampMeans means, int usual) => usual <= 0 ? 0 : means == CampMeans.Poor ? 1 : means == CampMeans.WellOff ? Math.Min(3, usual + 1) : usual;
    }
}
