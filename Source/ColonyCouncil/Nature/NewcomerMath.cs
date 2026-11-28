using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>Which way the land's climate turned, for the newcomers it brings: from warmer, colder, wetter or drier lands.</summary>
    public enum NewcomerDir
    {
        None,
        Warm,
        Cold,
        Wet,
        Dry
    }

    /// <summary>How a newcomer is doing: come, taken hold (a year on, enough of it still there), or gone again.</summary>
    public enum NewcomerState
    {
        Arrived,
        Settled,
        Gone
    }

    /// <summary>What the land's record keeps of its newcomers and its tree not of this land, a short line each (for the annals).</summary>
    public enum NewcomerNoteKind
    {
        Arrived,
        Settled,
        Gone,
        TreeRooted,
        TreeTended,
        TreeSeeded,
        TreeFelled,
        TreeLost
    }

    /// <summary>
    /// Newcomers due on a home map: after the climate drifted a step, after a year with its own extreme, or (now and then) after
    /// once in a lifetime. The kinds still to come, the day the next may come, and what set it going.
    /// </summary>
    public sealed class NewcomerWave
    {
        public NewcomerDir dir;
        /// <summary>What set it going: "drift", "Year:Drought", "Rare:Snow".</summary>
        public string cause = "drift";
        /// <summary>The land day it was set going, and the land day the next newcomer of it may come.</summary>
        public int day, next;
        /// <summary>Plant and animal kinds still to come.</summary>
        public int plants, animals;
        /// <summary>It has begun (the waves before it done and the gap since the last kept): newcomers of it may come.</summary>
        public bool started;
    }

    /// <summary>A plant or animal kind that came from another land: what, from which way, when, how many, and how it is doing.</summary>
    public sealed class NewcomerKind
    {
        public string def;
        public bool animal, tree;
        public NewcomerDir dir;
        public string cause = "drift";
        /// <summary>The land day it came, the local year it came, how many came.</summary>
        public int day, year, count;
        public NewcomerState state;
        /// <summary>The local year it took hold or was gone, and the last year more of it came onto the land (animals that took hold).</summary>
        public int settledYear = -1, goneYear = -1, topYear = -1;
    }

    /// <summary>A line of the land's record of its newcomers: the local year, what happened, to which def, and from which way.</summary>
    public sealed class NewcomerNote
    {
        public int year;
        public NewcomerNoteKind what;
        public string def;
        public NewcomerDir dir;
        public bool animal;
    }

    /// <summary>
    /// The newcomers from other lands (B4) and the tree not of this land (B2) as pure rules (docs/design/living-land-newcomers.md):
    /// which way a turn of the climate sends newcomers, which other lands are its neighbours that way (a little warmer, colder,
    /// wetter or drier, by their own temperature and rain), how many come and how they spread, when one has taken hold, how
    /// often a tree from far away takes root, and the record's short lines. No game types, so Tools/Tests checks it.
    /// </summary>
    public static class NewcomerMath
    {
        // ---------------- When newcomers are due ----------------

        /// <summary>The drift's step that sends a wave: each whole degree warmer or colder, each tenth of a lean wetter or drier.</summary>
        public const float DriftStep = 1f, WetStep = 0.1f;

        /// <summary>Once in a lifetime sends newcomers only now and then, and fewer.</summary>
        public const float RareWaveChance = 0.5f;

        /// <summary>A wave starts at least this long after the last one began (land days); newcomers wait for it.</summary>
        public const int WaveGapDays = 45;

        /// <summary>The first newcomer of a wave comes this many days after it is due; the next ones after these many more.</summary>
        public const int FirstAfterMin = 3, FirstAfterMax = 12, NextAfterMin = 4, NextAfterMax = 10;

        /// <summary>Caps on what is kept: waves waiting, kinds watched, the record's lines; kinds still spreading at once.</summary>
        public const int MaxWaves = 3, MaxKinds = 16, MaxNotes = 24, MaxSpreading = 6;

        /// <summary>The direction a year's own extreme sends newcomers from: colder lands after a year without a summer, drier after a drought, wetter after floods.</summary>
        public static NewcomerDir OfYear(YearKind k)
        {
            switch (k)
            {
                case YearKind.NoSummer: return NewcomerDir.Cold;
                case YearKind.Drought: return NewcomerDir.Dry;
                case YearKind.Floods: return NewcomerDir.Wet;
                default: return NewcomerDir.None;
            }
        }

        /// <summary>The direction once in a lifetime sends newcomers from: colder after snow, frost or a blizzard, warmer after a great heat, drier after dust, wetter after a deluge or a great storm.</summary>
        public static NewcomerDir OfRare(RareKind k)
        {
            switch (k)
            {
                case RareKind.Snow:
                case RareKind.Frost:
                case RareKind.Blizzard:
                    return NewcomerDir.Cold;
                case RareKind.Heat: return NewcomerDir.Warm;
                case RareKind.Dust: return NewcomerDir.Dry;
                case RareKind.Deluge:
                case RareKind.GreatStorm:
                    return NewcomerDir.Wet;
                default: return NewcomerDir.None;
            }
        }

        /// <summary>Whole steps of a drift so far: a value of 2.4 at a step of 1 is 2; below 0 is 0.</summary>
        public static int Steps(float value, float step) => value <= 0f || step <= 0f ? 0 : (int)Math.Floor(value / step + 1e-4);

        /// <summary>
        /// The next drift wave due, if the drift has gone a step further than any told so far (warmer and colder first, then wetter
        /// and drier, one a day): <paramref name="told"/> holds the steps told each way (warm, cold, wet, dry) and is moved on.
        /// </summary>
        public static NewcomerDir DriftDue(int[] told, float temp, float wet)
        {
            if (told == null || told.Length < 4) return NewcomerDir.None;
            int[] now = { Steps(temp, DriftStep), Steps(-temp, DriftStep), Steps(wet, WetStep), Steps(-wet, WetStep) };
            for (int i = 0; i < 4; i++)
            {
                if (now[i] <= told[i]) continue;
                told[i]++;
                return (NewcomerDir)(i + 1);
            }
            return NewcomerDir.None;
        }

        /// <summary>The drift's steps so far, to begin from (a save that already has a drift sends nothing for what came before).</summary>
        public static int[] StepsNow(float temp, float wet) => new[] { Steps(temp, DriftStep), Steps(-temp, DriftStep), Steps(wet, WetStep), Steps(-wet, WetStep) };

        /// <summary>A wave may start: none began in the last <see cref="WaveGapDays"/> days.</summary>
        public static bool CanStart(int lastWave, int today) => lastWave < 0 || today - lastWave >= WaveGapDays;

        // ---------------- How many ----------------

        /// <summary>
        /// The kinds a wave brings: one or two plants and, as often as not, one animal (northern animals after a cold turn, most
        /// times, with one plant); once in a lifetime's wave, one kind only, a plant or an animal.
        /// </summary>
        public static (int plants, int animals) WaveKinds(NewcomerDir dir, bool small, float r1, float r2)
        {
            if (dir == NewcomerDir.None) return (0, 0);
            if (small) return r1 < 0.5f ? (1, 0) : (0, 1);
            int plants = r1 < 0.6f ? 1 : 2;
            float animalChance = dir == NewcomerDir.Cold ? 0.9f : dir == NewcomerDir.Warm ? 0.6f : 0.5f;
            int animals = r2 < animalChance ? 1 : 0;
            if (dir == NewcomerDir.Cold && animals == 1) plants = 1;
            return (plants, animals);
        }

        /// <summary>Patches a plant newcomer comes up in: a tree in one or two, another plant in two.</summary>
        public static int Clusters(bool tree, float r) => tree ? (r < 0.6f ? 1 : 2) : 2;

        /// <summary>Plants in a patch: a tree one or two, another plant two to four.</summary>
        public static int ClusterSize(bool tree, float r) => tree ? (r < 0.5f ? 1 : 2) : 2 + (int)Math.Min(2f, r * 3f);

        /// <summary>Animals that come onto the land: a herd's two or three, another kind one or two (a pair most times).</summary>
        public static int AnimalCount(bool herd, float r) => herd ? (r < 0.5f ? 2 : 3) : (r < 0.4f ? 1 : 2);

        /// <summary>A plant newcomer's young: a tree a little grown, another plant a third to two thirds.</summary>
        public const float TreeGrowthMin = 0.08f, TreeGrowthMax = 0.2f, PlantGrowthMin = 0.3f, PlantGrowthMax = 0.65f;

        // ---------------- Where from ----------------

        /// <summary>0 outside lo..hi, 1 between the peaks, a straight line between.</summary>
        public static float Tent(float x, float lo, float peakLo, float peakHi, float hi)
        {
            if (x <= lo || x >= hi) return 0f;
            if (x < peakLo) return (x - lo) / Math.Max(0.001f, peakLo - lo);
            if (x > peakHi) return (hi - x) / Math.Max(0.001f, hi - peakHi);
            return 1f;
        }

        /// <summary>How much more (above 0) or less rain a land gets than this one, as a log of the ratio (a land with twice the rain is about 0.7).</summary>
        public static float RainLean(float rain0, float rain) => (float)Math.Log(Math.Max(30f, rain) / Math.Max(30f, rain0));

        /// <summary>
        /// How much another land is this one's neighbour the way the climate turned, 0 to 1, by its mean temperature and rain against
        /// this land's: warmer by 3 to 9 °C (none under 1.5 or over 16) with rain within about half again or a half less; colder the
        /// same way down; wetter with a third more to two and a half times the rain (none beyond five times), within 3 °C (none beyond
        /// 8); drier the same way down. Lands far off every way never send anything: snow doesn't come to a desert this way.
        /// </summary>
        public static float Neighbour(NewcomerDir dir, float temp0, float rain0, float temp, float rain)
        {
            float dt = temp - temp0, rr = RainLean(rain0, rain);
            switch (dir)
            {
                case NewcomerDir.Warm: return Tent(dt, 1.5f, 3f, 9f, 16f) * Tent(rr, -1.1f, -0.45f, 0.45f, 1.1f);
                case NewcomerDir.Cold: return Tent(-dt, 1.5f, 3f, 9f, 16f) * Tent(rr, -1.1f, -0.45f, 0.45f, 1.1f);
                case NewcomerDir.Wet: return Tent(rr, 0.15f, 0.3f, 0.95f, 1.6f) * Tent(dt, -8f, -3f, 3f, 8f);
                case NewcomerDir.Dry: return Tent(-rr, 0.15f, 0.3f, 0.95f, 1.6f) * Tent(dt, -8f, -3f, 3f, 8f);
                default: return 0f;
            }
        }

        /// <summary>
        /// A tree from far away: any land may send it, a land like this one most (1), one far off in warmth and rain least (0.15); a
        /// tree that grows wild in no land the world knows (an orchard's, a landmark's) as one from a land part way off.
        /// </summary>
        public static float TreeFrom(float temp0, float rain0, float temp, float rain)
        {
            float dt = (temp - temp0) / 10f, rr = RainLean(rain0, rain) / 1.2f;
            float d = (float)Math.Sqrt(dt * dt + rr * rr);
            return Math.Max(0.15f, Math.Min(1f, 1.2f - d * 0.6f));
        }

        public const float TreeFromNowhere = 0.35f;

        /// <summary>A tree from one of the strange lands (Alpha Biomes', the wastelands, the scarlands) comes as a tree from far away, but seldom.</summary>
        public const float TreeFromStrange = 0.35f;

        /// <summary>
        /// The lands whose life is too strange to come in on a turn of the climate (B4): Alpha Biomes' lands, the toxic wastelands,
        /// the scarlands, the lava field, the glowforest under its dark sky, the boiling forest. By name, so nothing is needed of
        /// them; any land with a permanent condition of its own counts too (the game side asks).
        /// </summary>
        public static readonly string[] StrangeLands =
        {
            "RG_TemperateWasteland", "RG_FrigidWasteland", "RG_AridWasteland", "Scarlands", "LavaField", "Glowforest", "RG_BoilingForest"
        };

        public static bool Strange(string biome) => biome != null && (biome.StartsWith("AB_", StringComparison.Ordinal) || Array.IndexOf(StrangeLands, biome) >= 0);

        /// <summary>
        /// A plant or tree that may come from far away by its name: none of the eerie or made ones (flesh, a machine's, a tooth, eyes, toxic
        /// blooms, sweets, a hive) and none of the great trees with powers (anima, Gauranlen, polux, harbinger, archean and the like),
        /// which the game and their mods bring their own way.
        /// </summary>
        public static readonly string[] NotTreeWords =
        {
            "flesh", "mech", "tumor", "tooth", "ocular", "alien", "techno", "cube", "anima", "gauranlen", "gautree", "polux", "harbinger", "archean", "myrlox", "phorax",
            "xyril", "hive", "toxic", "toxi", "corrupt", "remnant", "calcified", "alcyonite", "chocolate", "dessert", "candy", "stump", "wilted", "burned", "dead", "bonsai"
        };

        public static bool TreeNameAllowed(string defName, string label)
        {
            string n = ((defName ?? "") + " " + (label ?? "")).ToLowerInvariant();
            for (int i = 0; i < NotTreeWords.Length; i++)
                if (n.Contains(NotTreeWords[i]))
                    return false;
            return true;
        }

        /// <summary>A plant newcomer that can live here: it grows in this land's warmest season, and one that dies once leafless is less likely where winter freezes.</summary>
        public static float PlantFit(float minOptimalGrowth, float warmest, bool dieIfLeafless, float coldest)
        {
            if (minOptimalGrowth > warmest) return 0f;
            return dieIfLeafless && coldest < 0f ? 0.4f : 1f;
        }

        /// <summary>An animal newcomer: a wild animal of a fair size (body 3.5 at most) and no great danger (combat power 150 at most); no insect, dryad, machine or entity.</summary>
        public static bool AnimalFits(bool animal, bool humanlike, bool insect, bool dryad, bool mechanoid, bool entity, float bodySize, float combatPower) =>
            animal && !humanlike && !insect && !dryad && !mechanoid && !entity && bodySize > 0f && bodySize <= MaxBodySize && combatPower <= MaxCombatPower;

        public const float MaxBodySize = 3.5f, MaxCombatPower = 150f;

        /// <summary>An animal that can live through this land's year: its comfort reaches within 15 °C of the coldest season and of the warmest.</summary>
        public static bool AnimalYearFits(float comfyMin, float comfyMax, float coldest, float warmest) => comfyMin <= coldest + 15f && comfyMax >= warmest - 15f;

        // ---------------- Spreading and taking hold ----------------

        /// <summary>A year after it came, a newcomer has taken hold with this many: ten plants, three trees, two animals.</summary>
        public const int HoldAfterDays = 60, HoldPlants = 10, HoldTrees = 3, HoldAnimals = 2;

        /// <summary>The most a newcomer spreads to: sixty plants, sixteen trees.</summary>
        public const int CapPlants = 60, CapTrees = 16;

        /// <summary>On a growing day, each grown newcomer looked at sets one young plant nearby at this chance: a plant 6%, a tree 1%.</summary>
        public const float SpreadPlant = 0.06f, SpreadTree = 0.01f;

        /// <summary>How far a young one comes up from its parent: a plant 4 cells, a tree 6.</summary>
        public const int ReachPlant = 4, ReachTree = 6;

        /// <summary>Grown ones looked at a day for each kind, and young ones set a day at most for each kind.</summary>
        public const int SpreadLooks = 8, SpreadMadeMax = 6;

        /// <summary>Grown enough to spread.</summary>
        public const float SpreadGrowth = 0.6f;

        public static int Hold(bool animal, bool tree) => animal ? HoldAnimals : tree ? HoldTrees : HoldPlants;

        public static int Cap(bool tree) => tree ? CapTrees : CapPlants;

        public static float SpreadChance(bool tree) => tree ? SpreadTree : SpreadPlant;

        public static int Reach(bool tree) => tree ? ReachTree : ReachPlant;

        /// <summary>A newcomer's state a day on: gone with none left, taken hold a year on with enough, else as it was.</summary>
        public static NewcomerState Judge(NewcomerKind k, int today, int alive)
        {
            if (k == null || k.state == NewcomerState.Gone) return NewcomerState.Gone;
            if (alive <= 0 && today - k.day >= 2) return NewcomerState.Gone;
            if (k.state == NewcomerState.Arrived && today - k.day >= HoldAfterDays && alive >= Hold(k.animal, k.tree)) return NewcomerState.Settled;
            return k.state;
        }

        /// <summary>An animal kind that took hold: when fewer than two are left, once a year a few more come onto the land.</summary>
        public const int TopUpBelow = 2;

        public static bool TopUp(NewcomerKind k, int alive, int year) => k != null && k.animal && k.state == NewcomerState.Settled && alive < TopUpBelow && k.topYear != year;

        // ---------------- The tree not of this land ----------------

        /// <summary>
        /// A tree from far away takes root: about once in five years where it can (a day's chance 1 in 300), never in the colony's
        /// first year on the land nor within two years of the last, three times as likely for two months after newcomers came or an
        /// extreme of the climate ended. One at a time.
        /// </summary>
        public const int TreeMtbDays = 300, TreeFirstDays = 60, TreeGapDays = 120, TreeBoostDays = 60;

        public const float TreeBoost = 3f;

        public static float TreeChance(int sinceFirst, int sinceLast, bool boosted)
        {
            if (sinceFirst < TreeFirstDays || sinceLast < TreeGapDays) return 0f;
            return Math.Min(1f, (boosted ? TreeBoost : 1f) / TreeMtbDays);
        }

        /// <summary>The tree when it is found: grown more than half (it took root unseen a few seasons ago).</summary>
        public const float TreeFoundGrowthMin = 0.55f, TreeFoundGrowthMax = 0.8f;

        /// <summary>Where: open wild ground 15 to 50 cells from the colony's people.</summary>
        public const float TreeMinDist = 15f, TreeMaxDist = 50f;

        /// <summary>
        /// When it is found: by one of the colony within 12 cells who can see it; after 10 days, within 40; after 30, by whoever
        /// walks the land (the nearest).
        /// </summary>
        public const float FoundNear = 12f, FoundFar = 40f;

        public const int FoundFarDays = 10, FoundAnyDays = 30;

        public static float FoundReach(int days) => days >= FoundAnyDays ? 9999f : days >= FoundFarDays ? FoundFar : FoundNear;

        /// <summary>Tended: the ground round it cleared within 1.5 cells and a tenth more grown; its kind then spreads from it as a newcomer's does.</summary>
        public const float TendClear = 1.5f, TendGrowth = 0.1f;

        /// <summary>Its seeds taken: three young trees of its kind planted by the colony's ground, 4 to 12 cells out from the home area.</summary>
        public const int SeedTrees = 3, SeedMinOut = 4, SeedMaxOut = 12;

        public const float SeedGrowth = 0.12f;

        /// <summary>The tree grown enough to bear seed.</summary>
        public const float SeedFrom = 0.5f;

        /// <summary>The council's work on it waits for a free hand at most three days, then is let go.</summary>
        public const int WorkGiveUpDays = 3, TendTicks = 1500, GatherTicks = 1200, PlantTicks = 300;

        // ---------------- The record, as short lines ----------------

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string I(int v) => v.ToString(Inv);

        private static bool Int(string s, out int v) => int.TryParse(s, NumberStyles.Integer, Inv, out v);

        public static string Pack(NewcomerWave w) => string.Join("|", I((int)w.dir), w.cause ?? "", I(w.day), I(w.next), I(w.plants), I(w.animals), w.started ? "s" : "w");

        public static NewcomerWave UnpackWave(string s)
        {
            var p = (s ?? "").Split('|');
            if (p.Length < 7 || !Int(p[0], out int dir) || dir <= 0 || dir > 4 || !Int(p[2], out int day) || !Int(p[3], out int next) || !Int(p[4], out int plants) || !Int(p[5], out int animals)
                || plants < 0 || animals < 0 || plants + animals == 0 || (p[6] != "s" && p[6] != "w")) return null;
            return new NewcomerWave { dir = (NewcomerDir)dir, cause = p[1].Length > 0 ? p[1] : "drift", day = day, next = next, plants = plants, animals = animals, started = p[6] == "s" };
        }

        public static string Pack(NewcomerKind k) => string.Join("|", k.def ?? "", k.animal ? "a" : k.tree ? "t" : "p", I((int)k.dir), k.cause ?? "", I(k.day), I(k.year), I(k.count), I((int)k.state),
            I(k.settledYear), I(k.goneYear), I(k.topYear));

        public static NewcomerKind UnpackKind(string s)
        {
            var p = (s ?? "").Split('|');
            if (p.Length < 11 || p[0].Length == 0 || (p[1] != "a" && p[1] != "t" && p[1] != "p") || !Int(p[2], out int dir) || dir < 0 || dir > 4 || !Int(p[4], out int day) || !Int(p[5], out int year)
                || !Int(p[6], out int count) || !Int(p[7], out int state) || state < 0 || state > 2 || !Int(p[8], out int settled) || !Int(p[9], out int gone) || !Int(p[10], out int top)) return null;
            return new NewcomerKind
            {
                def = p[0], animal = p[1] == "a", tree = p[1] == "t", dir = (NewcomerDir)dir, cause = p[3].Length > 0 ? p[3] : "drift", day = day, year = year, count = count,
                state = (NewcomerState)state, settledYear = settled, goneYear = gone, topYear = top
            };
        }

        public static string Pack(NewcomerNote n) => string.Join("|", I(n.year), I((int)n.what), n.def ?? "", I((int)n.dir), n.animal ? "a" : "p");

        public static NewcomerNote UnpackNote(string s)
        {
            var p = (s ?? "").Split('|');
            if (p.Length < 5 || !Int(p[0], out int year) || !Int(p[1], out int what) || what < 0 || what > (int)NewcomerNoteKind.TreeLost || p[2].Length == 0 || !Int(p[3], out int dir) || dir < 0 || dir > 4)
                return null;
            return new NewcomerNote { year = year, what = (NewcomerNoteKind)what, def = p[2], dir = (NewcomerDir)dir, animal = p[4] == "a" };
        }

        /// <summary>A list cut to its newest <paramref name="max"/>.</summary>
        public static void Trim<T>(List<T> list, int max)
        {
            if (list != null && list.Count > max) list.RemoveRange(0, list.Count - max);
        }

        /// <summary>Room for one more kind watched: the oldest gone first, then the oldest taken hold; a kind still arriving is never let go.</summary>
        public static bool MakeRoom(List<NewcomerKind> kinds)
        {
            if (kinds.Count < MaxKinds) return true;
            int i = kinds.FindIndex(k => k.state == NewcomerState.Gone);
            if (i < 0) i = kinds.FindIndex(k => k.state == NewcomerState.Settled);
            if (i < 0) return false;
            kinds.RemoveAt(i);
            return true;
        }

        /// <summary>Kinds still spreading (come and not gone), the newest first, at most <see cref="MaxSpreading"/>.</summary>
        public static List<NewcomerKind> Spreading(IEnumerable<NewcomerKind> kinds) =>
            kinds.Where(k => !k.animal && k.state != NewcomerState.Gone).OrderByDescending(k => k.day).Take(MaxSpreading).ToList();
    }
}
