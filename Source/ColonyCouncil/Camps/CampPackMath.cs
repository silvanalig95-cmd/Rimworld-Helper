using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>What a kind of camp does with its constructions when it goes (CampKindDef.leaves).</summary>
    public enum CampLeaves
    {
        /// <summary>Left standing, nobody's, for the colony to use, claim or take down: what most people do with walls and a fire pit.</summary>
        Standing,
        /// <summary>Taken down so nothing tells they were there: a people whose ways leave no trace, or who don't want to be followed.</summary>
        NoTrace,
        /// <summary>Handed to the colony: a camp hired by contract, whose post is its employer's.</summary>
        Employer
    }

    /// <summary>How a camp goes: in its own time, in haste (an hour to pack), or in flight (no time; what is at hand is snatched up).</summary>
    public enum CampHaste : byte
    {
        Orderly,
        Haste,
        Flight
    }

    /// <summary>What becomes of one building of theirs as they go.</summary>
    public enum PackFate
    {
        /// <summary>Uninstalled and carried off: bedrolls, tents, stools, tables, their other furniture.</summary>
        Pack,
        /// <summary>Left standing, nobody's.</summary>
        Leave,
        /// <summary>Taken down, its materials carried off.</summary>
        TakeDown,
        /// <summary>Left standing and the colony's.</summary>
        Hand
    }

    /// <summary>Something a camp leaves behind, from what happened in its stay (CampLeftovers.cs).</summary>
    public enum Leftover
    {
        /// <summary>Logs they cut and couldn't carry, stacked by the old fire.</summary>
        Woodpile,
        /// <summary>Hides of their own kills, cured at the camp, left at the colony's edge.</summary>
        Hides,
        /// <summary>Stone they cut and couldn't carry, stacked as a cairn by the old fire.</summary>
        Cairn,
        /// <summary>A gift at the colony's gate, of their people's own goods, when the stay was warm.</summary>
        Gift,
        /// <summary>Refuse and filth round the old fire: a long, crowded or sour stay.</summary>
        Refuse,
        /// <summary>Offal and bones of their butchering, left: it draws a predator in (the game's own beast).</summary>
        Offal,
        /// <summary>A fire not quite out in hot, dry weather: the grass catches (the game's own fire).</summary>
        Embers,
        /// <summary>A beast of theirs too lame for the road, left behind.</summary>
        LameBeast
    }

    /// <summary>What there is to know about a stay as it ends, for what it leaves behind.</summary>
    public struct StayFacts
    {
        /// <summary>They went in their own time (not driven off, fled or fighting).</summary>
        public bool orderly;
        public float days;
        public int people;
        /// <summary>The camp's unease at the end (0 to 100).</summary>
        public float tension;
        /// <summary>How warm the colony was to them: trades, helps, gifts, evenings at their fire.</summary>
        public int warmth;
        /// <summary>What their work brought in: beasts killed and dressed, trees felled, rock cut.</summary>
        public int butchered, felled, mined;
        /// <summary>Logs, hides and stone of theirs left at the stash once the porters have taken what they can.</summary>
        public int woodLeft, hidesLeft, stoneLeft;
        /// <summary>The stay's weather: hot and dry for days (for embers).</summary>
        public bool hotDry;
        /// <summary>They had beasts with them, and one is lame or old.</summary>
        public bool lameBeast;
        /// <summary>A careless kind (CampKindDef.tidy): they clean little and leave their mess when they go in a hurry.</summary>
        public bool careless;
        /// <summary>The kind's calling allows it: hunters, herders, stonecutters... (each leftover's kinds, CampKindDef.leftovers).</summary>
        public Func<Leftover, bool> calling;
    }

    /// <summary>
    /// Packing up and what stays (Camps/CampPack.cs, CampLeftovers.cs): the portable things they own go with them,
    /// uninstalled on the map in the last hours of the stay; constructions stay standing, nobody's, unless the kind has a
    /// reason of its own; what they leave behind, good or bad, comes from what they did on the map. Pure (no game types),
    /// so Tools/Tests can check it.
    /// </summary>
    public static class CampPackMath
    {
        /// <summary>
        /// They leave in their own time: the end of their stay, asked to go, moved on, the colony's terms declined, hunger,
        /// crowding, a contract unpaid, a quarrel of their own, the weather, neighbours gone in grief, settlers off with the
        /// colony's caravan to their hamlet, a tree of their planting felled, the colony's stone that never came, a raised rent
        /// they won't pay. Driven off, fleeing a raid or a hurt, a fallout, a fight, lost: they go in haste or in flight
        /// (<see cref="HasteOf"/>).
        /// </summary>
        public static bool Orderly(string ending)
        {
            switch (ending)
            {
                case "time":
                case "asked":
                case "moved":
                case "declined":
                case "hunger":
                case "crowded":
                case "unpaid":
                case "brawlTheirs":
                case "weather":
                case "grief":
                case "hamlet":
                // A people's own reasons (Peoples/Events6/AfterFire.cs, Events7/WorkThatStays.cs, Events2/EnclavePad.cs).
                case "felled":
                case "nostone":
                case "rent":
                // Warned of a band coming against their camp (CampRaid.cs): they pack what they can in an hour and go.
                case "warned":
                // Backed down from a standoff with a people at war with theirs (NpcMeetWar.cs): the same hour's packing.
                case "backedDown":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// How long packing takes before they set off: a few hours at the end of a stay, one in bad weather or hunger, none in
        /// flight, and none for settlers the colony's caravan takes along at once (they pack as they go).
        /// </summary>
        public static int PackHours(string ending) =>
            !Orderly(ending) || ending == "hamlet" ? 0 : ending == "weather" || ending == "hunger" || ending == "warned" || ending == "backedDown" ? 1 : 3;

        /// <summary>At night they sleep on and pack in the morning, unless a band is coming (warned) or they backed down from a standoff.</summary>
        public static bool WaitsForMorning(string ending) => ending != "warned" && ending != "backedDown";

        /// <summary>
        /// Raiders this near their fire as they go (cells): no time to pack (the player, 5 December 2026: "even if they flee and
        /// see enemies, I mean, most of the time they have probably some time to just take their things").
        /// </summary>
        public const float FlightRadius = 30f;

        /// <summary>Those of them this near their fire as they run snatch up the camp's goods; those further off can't get to them.</summary>
        public const float SnatchRadius = 16f;

        /// <summary>
        /// How they go (the player, 5 December 2026: camps that fled "just leave all their stuff behind ... I can just loot
        /// everything"): in their own time (<see cref="Orderly"/>, packing for hours); in haste, with nobody on them yet (driven
        /// off, a fallout, a brawl with the colony, raiders on the map but not near), packing for an hour and taking their goods;
        /// in flight (raiders near, a band on their camp, the colony turning on them, an arrest, lost), not packing, those at
        /// their fire snatching up what they can carry. What nobody carries stays where it lies, anyone's.
        /// </summary>
        public static CampHaste HasteOf(string ending, bool fast, bool enemyNear)
        {
            if (!fast && Orderly(ending)) return CampHaste.Orderly;
            switch (ending)
            {
                case "forced":
                case "fallout":
                case "brawl":
                // Beaten in a clash with a people at war with theirs (NpcMeetWar.cs): the winners let them pack for an hour.
                case "clashLost":
                    return CampHaste.Haste;
                case "raid":
                    return enemyNear ? CampHaste.Flight : CampHaste.Haste;
                default:
                    return Orderly(ending) ? CampHaste.Haste : CampHaste.Flight;
            }
        }

        /// <summary>How long they pack before they set off, by how they go: their own time's hours, an hour in haste, none in flight.</summary>
        public static int PackHours(string ending, CampHaste haste) => haste == CampHaste.Orderly ? PackHours(ending) : haste == CampHaste.Haste ? 1 : 0;

        /// <summary>At night they wait for the morning only when they go in their own time.</summary>
        public static bool WaitsForMorning(string ending, CampHaste haste) => haste == CampHaste.Orderly && WaitsForMorning(ending);

        /// <summary>One of them snatches up the camp's goods as they run: up, near their fire and able to get to it.</summary>
        public static bool Snatches(bool up, float cellsFromFire, bool canReach) => up && canReach && cellsFromFire <= SnatchRadius;

        /// <summary>
        /// What becomes of a building of theirs: <paramref name="portable"/> (furniture that can be uninstalled) goes with
        /// them when they leave in their own time and have hands to carry it, else it's left; a construction (a wall, a door,
        /// a fire pit, a spot) stands, nobody's, unless the kind takes its own down or hands it to its employer (only when the
        /// contract was <paramref name="kept"/>: a squad the colony didn't pay leaves its post to nobody). What a camp adds to
        /// its site (<paramref name="siteKeeps"/>, CampSiteGrowMath.SiteKeeps: racks, benches, workshops, a store, a pen) stays
        /// standing for the camps that come after, even what could be carried, unless the kind leaves no trace.
        /// </summary>
        public static PackFate Fate(CampLeaves leaves, bool portable, bool orderly, bool hands, bool kept = true, bool store = false, bool siteKeeps = false)
        {
            // Their store tent is theirs to take home whatever the kind does with the rest (21 November 2026): uninstalled where
            // it can be, else taken down and its materials carried; left only when they go in a hurry or have no hands for it.
            if (store) return orderly && hands ? portable ? PackFate.Pack : PackFate.TakeDown : PackFate.Leave;
            // The site keeps what camps add to it (3 December 2026): a site that grows as camps come back to it.
            if (siteKeeps && leaves == CampLeaves.Standing) return PackFate.Leave;
            if (portable) return orderly && hands ? PackFate.Pack : PackFate.Leave;
            if (!orderly) return PackFate.Leave;
            switch (leaves)
            {
                case CampLeaves.NoTrace: return hands ? PackFate.TakeDown : PackFate.Leave;
                case CampLeaves.Employer: return kept ? PackFate.Hand : PackFate.Leave;
                default: return PackFate.Leave;
            }
        }

        // ---------------- What they leave behind ----------------

        /// <summary>Logs left at the stash worth a woodpile (fewer go in their packs).</summary>
        public const int WoodpileFrom = 25;
        public const int HidesFrom = 10;
        public const int CairnFrom = 4;

        /// <summary>
        /// What a stay leaves behind, from what happened on the map (each only where the kind's calling has it): good things
        /// when they leave in their own time from a stay that went well (a woodpile of what they cut, hides of what they
        /// hunted, a cairn of the stone they cut, a gift when the colony was warm to them), and bad ones from a stay that
        /// went sour or ended in a hurry (refuse; offal of what they butchered; embers in hot dry weather; a lame beast
        /// left). Refuse only after a stay gone sour, or from a careless kind going in a hurry: camps clean their ground as
        /// they stay (CampDayMath.Cleans), so a long, crowded stay no longer leaves it (15 November 2026, the player's
        /// default). <paramref name="roll"/> gives a 0..1 number for each leftover.
        /// </summary>
        public static List<Leftover> Leaves(StayFacts f, Func<Leftover, double> roll)
        {
            var list = new List<Leftover>();
            bool Can(Leftover l) => f.calling == null || f.calling(l);
            void Maybe(Leftover l, double chance)
            {
                if (Can(l) && chance > 0 && roll(l) < chance) list.Add(l);
            }
            bool sour = f.tension >= 50f;
            bool warm = f.tension < 35f && f.warmth >= 3;
            if (f.orderly && !sour)
            {
                if (f.woodLeft >= WoodpileFrom) Maybe(Leftover.Woodpile, 0.8);
                if (f.hidesLeft >= HidesFrom && f.butchered > 0) Maybe(Leftover.Hides, warm ? 0.8 : 0.4);
                if (f.stoneLeft >= CairnFrom && f.mined > 0) Maybe(Leftover.Cairn, 0.6);
                if (warm) Maybe(Leftover.Gift, Math.Min(0.6, 0.25 + 0.05 * f.warmth));
            }
            // Refuse: a stay gone sour, as a sign of it, or a careless kind going in a hurry.
            if (sour) Maybe(Leftover.Refuse, 0.6);
            else if (f.careless && !f.orderly) Maybe(Leftover.Refuse, 0.5);
            // Offal of their butchering, left by people in a hurry or who didn't care.
            if (f.butchered >= 2 && (!f.orderly || sour)) Maybe(Leftover.Offal, 0.5);
            // A fire not quite out: hot, dry weather and a hurried or careless going.
            if (f.hotDry && (!f.orderly || sour)) Maybe(Leftover.Embers, 0.25);
            if (f.lameBeast && f.orderly) Maybe(Leftover.LameBeast, 0.35);
            return list;
        }

        /// <summary>Offal left: the chance (through the shared budget) that it draws a predator of the land in.</summary>
        public const float OffalDrawChance = 0.5f;
        /// <summary>Embers left in hot, dry weather: the chance (through the shared budget) that the grass by the fire catches.</summary>
        public const float EmbersCatchChance = 0.5f;

        /// <summary>Whether a leftover can hurt anyone (it goes through the shared harm budget: Harm/HarmBudgetMath.cs, campLeft).</summary>
        public static bool CanHurt(Leftover l) => l == Leftover.Offal || l == Leftover.Embers;

        /// <summary>The leftovers' word for the camp's leaving message ("CC_CampLeft_" + this).</summary>
        public static string Key(Leftover l) => l.ToString();
    }
}
