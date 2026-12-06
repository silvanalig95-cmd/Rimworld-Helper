using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    [DefOf]
    public static class NpcGiveTakeDefOf
    {
        /// <summary>Old wood dug out for their fire: a stump, a tree a fire left standing.</summary>
        public static JobDef Rimfolk_CampDeadwood;
        /// <summary>A sapling set where they cut a tree, before they go.</summary>
        public static JobDef Rimfolk_CampSapling;
        /// <summary>Something gone bad put on their fire.</summary>
        public static JobDef Rimfolk_CampBurn;
        /// <summary>One of the colony's ripe crops brought in, the help they offered.</summary>
        public static JobDef Rimfolk_CampHelpReap;
        /// <summary>A little taken from the colony's stores (a rare theft).</summary>
        public static JobDef Rimfolk_CampFilch;

        static NpcGiveTakeDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(NpcGiveTakeDefOf));
        }
    }

    /// <summary>
    /// Give and take (NPC mind 4, the player's go of 6 December 2026: "Sometimes the Lord giveth, sometimes the Lord taketh
    /// away"). Each hour a camp looks at the mark it leaves on the colony's land and at what it can give and ask
    /// (NpcGiveTakeMath): the setting "Their mark on our land" sets how much of the land's share they take each day; the
    /// game they have thinned slows their hunting and sends them fishing; firewood running short is a need of its own (more
    /// felling while the grove stands, else old wood dug out, else a tree further out, else wood bought of the colony by
    /// letter). What has gone bad goes on their fire, what they can't carry is given, sold or left (NpcGiveTakeTidy.cs), and
    /// a people who care for trees plant saplings where they cut before they go. Hands are offered when the colony is short
    /// (a fire, a ripe harvest, a raid for the brave), help is asked when they are (food, medicine, NpcGiveTakeAsks.cs), and
    /// now and then the greedy or desperate take a little from the colony's stores. Each is done on the map, said, and told.
    /// </summary>
    public partial class Camp
    {
        // ---------------- Saved ----------------

        /// <summary>The day the morning's mark was set on their work (the setting, the game's thinning).</summary>
        public int giveTakeDay = -1;
        /// <summary>They have said the game round their camp is thinned.</summary>
        public bool gameTold;
        /// <summary>Hours on end they have been short of firewood, and of food.</summary>
        public int woodShortHours, foodShortHours;
        /// <summary>Trees further out felled for firewood this stay, and today; old wood dug out today; things burned today.</summary>
        public int farTrees, farTreesToday, deadwoodToday, burnsToday;
        /// <summary>What has been told once a stay (bits, <see cref="GtTold"/>).</summary>
        public int gtTold;
        /// <summary>Whether they plant saplings before they go is decided (and how many); saplings set so far.</summary>
        public bool saplingsDecided;
        public int saplingsWanted, saplingsPlanted;
        /// <summary>What they can't carry has been seen to (given, offered for sale or left).</summary>
        public bool surplusDone;
        /// <summary>The sale of what they can't carry, while its letter is open: its worth, the price, its words.</summary>
        public int salePrice;
        public string saleWords;
        public List<int> saleIds = new List<int>();
        /// <summary>They offered the colony help with its harvest; the help runs until this tick; the crops they brought in.</summary>
        public bool harvestOffered;
        public int harvestUntil = -1, harvestReaped;
        /// <summary>Food given by the colony when they asked.</summary>
        public bool foodGiven;
        /// <summary>What they asked for: meals, medicine, and logs bought with the silver they pay.</summary>
        public int foodAskMeals, medAskCount, woodBuyCount, woodBuyPrice;
        /// <summary>The day they last asked to buy wood.</summary>
        public int woodAskDay = -99;
        /// <summary>Goods of the colony's on their way to them (logs, medicine): put down at the camp as theirs when they come, until this tick.</summary>
        public int expectWood, expectMed, expectUntil = -1;
        /// <summary>A theft: done (once a stay), the one who took it, what and how many; the one about to.</summary>
        public bool stole;
        public Pawn thief, filcher;
        public ThingDef stolenDef;
        public int stolenCount;
        public Thing filchTarget;
        /// <summary>A brave one among them stood with the colony against raiders; the hour they did.</summary>
        public bool braveStand;
        /// <summary>Some of them ran to a fire of the colony's; the fire told.</summary>
        public bool fireHelping;

        /// <summary>The once-a-stay words (<see cref="gtTold"/>).</summary>
        [Flags]
        public enum GtTold
        {
            None = 0,
            Deadwood = 1,
            FarWood = 2,
            Saplings = 4,
            Burn = 8,
            Fire = 16
        }

        private bool Told(GtTold t) => (gtTold & (int)t) != 0;

        private void SetTold(GtTold t) => gtTold |= (int)t;

        [Unsaved] private float gtWoodUrgency;
        [Unsaved] private WoodWay gtWoodWay;
        [Unsaved] private int gtWoodHour = -1;

        private void ExposeGiveTake()
        {
            Scribe_Values.Look(ref giveTakeDay, "giveTakeDay", -1);
            Scribe_Values.Look(ref gameTold, "gameTold");
            Scribe_Values.Look(ref woodShortHours, "woodShortHours");
            Scribe_Values.Look(ref foodShortHours, "foodShortHours");
            Scribe_Values.Look(ref farTrees, "farTrees");
            Scribe_Values.Look(ref farTreesToday, "farTreesToday");
            Scribe_Values.Look(ref deadwoodToday, "deadwoodToday");
            Scribe_Values.Look(ref burnsToday, "burnsToday");
            Scribe_Values.Look(ref gtTold, "gtTold");
            Scribe_Values.Look(ref saplingsDecided, "saplingsDecided");
            Scribe_Values.Look(ref saplingsWanted, "saplingsWanted");
            Scribe_Values.Look(ref saplingsPlanted, "saplingsPlanted");
            Scribe_Values.Look(ref surplusDone, "surplusDone");
            Scribe_Values.Look(ref salePrice, "salePrice");
            Scribe_Values.Look(ref saleWords, "saleWords");
            Scribe_Collections.Look(ref saleIds, "saleIds", LookMode.Value);
            Scribe_Values.Look(ref harvestOffered, "harvestOffered");
            Scribe_Values.Look(ref harvestUntil, "harvestUntil", -1);
            Scribe_Values.Look(ref harvestReaped, "harvestReaped");
            Scribe_Values.Look(ref foodGiven, "foodGiven");
            Scribe_Values.Look(ref foodAskMeals, "foodAskMeals");
            Scribe_Values.Look(ref medAskCount, "medAskCount");
            Scribe_Values.Look(ref woodBuyCount, "woodBuyCount");
            Scribe_Values.Look(ref woodBuyPrice, "woodBuyPrice");
            Scribe_Values.Look(ref woodAskDay, "woodAskDay", -99);
            Scribe_Values.Look(ref expectWood, "expectWood");
            Scribe_Values.Look(ref expectMed, "expectMed");
            Scribe_Values.Look(ref expectUntil, "expectUntil", -1);
            Scribe_Values.Look(ref stole, "stole");
            Scribe_References.Look(ref thief, "thief");
            Scribe_References.Look(ref filcher, "filcher");
            Scribe_Defs.Look(ref stolenDef, "stolenDef");
            Scribe_Values.Look(ref stolenCount, "stolenCount");
            Scribe_References.Look(ref filchTarget, "filchTarget");
            Scribe_Values.Look(ref braveStand, "braveStand");
            Scribe_Values.Look(ref fireHelping, "fireHelping");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) saleIds ??= new List<int>();
        }

        // ---------------- The hour ----------------

        /// <summary>The hour's give and take (CampMind.MindHour, once they live in their camp).</summary>
        internal void GiveTakeHour()
        {
            if (map == null || kind == null || phase != CampPhase.Living) return;
            var here = Here;
            if (here.Count == 0) return;
            Step("morning", Morning);
            Step("unpack", () => Unpack(here));
            Step("game", GameHour);
            Step("wood", WoodHour);
            Step("fire", () => FireHelp(here));
            Step("brave", BraveOver);
            Step("harvest", HarvestHelpOver);
            if (packingFor == null)
            {
                Step("asks", () => AsksHour(here));
                Step("offer", HarvestOfferHour);
                Step("theft", () => TheftHour(here));
                if (!holding)
                {
                    Step("surplus", Surplus);
                    Step("saplings", DecideSaplings);
                }
            }
        }

        private static void Step(string what, Action act)
        {
            try
            {
                act();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp give and take: " + what, e);
            }
        }

        // ---------------- Their mark on the land (G 21) ----------------

        /// <summary>
        /// Once a morning: the day's felling, digging, gathering and hunting at the setting's mark, and the hunting slowed by
        /// the game they have thinned (and a catch more where they can fish instead); today's counts begun afresh.
        /// </summary>
        private void Morning()
        {
            if (giveTakeDay == dayKey) return;
            giveTakeDay = dayKey;
            farTreesToday = deadwoodToday = burnsToday = 0;
            float f = NpcGiveTakeMath.MarkFactor(NpcGiveTake.Mark);
            // Never beyond the land's fair share for the day, whatever the mark.
            chopsToday = Math.Max(dayChops, NpcGiveTakeMath.AtMark(chopsToday, f, Rand.Value, ShareToday(CampLabour.Chop)));
            minesToday = Math.Max(dayMines, NpcGiveTakeMath.AtMark(minesToday, f, Rand.Value, ShareToday(CampLabour.Mine)));
            gathersToday = Math.Max(dayGathers, NpcGiveTakeMath.AtMark(gathersToday, f, Rand.Value, ShareToday(CampLabour.Gather)));
            int hunts = NpcGiveTakeMath.AtMark(huntsToday, f, Rand.Value, ShareToday(CampLabour.Hunt));
            int after = NpcGiveTakeMath.HuntsAfter(hunts, GameThin());
            huntsToday = Math.Max(dayHunts, after);
            if (hunts > after && FishesInstead) fishToday = Math.Max(fishToday, dayFish + NpcGiveTakeMath.FishMore(hunts - after, 1f));
        }

        /// <summary>A catch of the common kind is open to them: the land has water to fish and their own work isn't fishing.</summary>
        private bool FishesInstead => (CampLand.Odyssey || CampLand.FishingMod) && kind.work != "fish";

        /// <summary>The share of the fair game round their camp they have hunted over their stay.</summary>
        private float GameThin() => animalsHunted <= 0 ? 0f : NpcGiveTakeMath.GameThinned(animalsHunted, StandingNow(CampLabour.Hunt));

        /// <summary>
        /// The game thinned: a hunt for food held to what the land still bears (the morning's count kept, CampMind.FoodWorkToday
        /// raising it no further), a catch more instead while they're short of food, and said once. At a light mark the
        /// food work's raising is held to the mark too.
        /// </summary>
        private void GameHour()
        {
            if (kind.huntsPerDay <= 0f && !Calls(CampLabour.Hunt)) return;
            float thin = GameThin();
            float f = NpcGiveTakeMath.MarkFactor(NpcGiveTake.Mark);
            if (thin > NpcGiveTakeMath.GameStarts || f < 1f)
            {
                int share = ShareToday(CampLabour.Hunt);
                int cap = NpcGiveTakeMath.HuntsAfter(Mathf.CeilToInt(share * Mathf.Min(1f, f)), thin);
                int was = huntsToday;
                huntsToday = Math.Min(huntsToday, Math.Max(dayHunts, cap));
                if (was > huntsToday && FishesInstead) fishToday = Math.Max(fishToday, dayFish + NpcGiveTakeMath.FishMore(was - huntsToday, FoodShort));
                if (f < 1f) gathersToday = Math.Min(gathersToday, Math.Max(dayGathers, Mathf.CeilToInt(ShareToday(CampLabour.Gather) * f)));
            }
            if (!NpcGiveTakeMath.NoticesGame(thin, gameTold, animalsHunted)) return;
            gameTold = true;
            var say = Up().RandomElementWithFallback();
            NpcGiveTake.Say(say, "game", 1f);
            Note(Text(FishesInstead ? "CC_GiveTake_Game" : "CC_GiveTake_GameNoFish", say), MessageTypeDefOf.NeutralEvent, Importance.Flavor, say);
        }

        /// <summary>Their grown hands up and about (not asleep, not down, not in a temper).</summary>
        private List<Pawn> Up() => Here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && !p.InMentalState && p.Awake()).ToList();

        // ---------------- Firewood (C, point 9) ----------------

        /// <summary>The logs their fires take in a day, their way of feeding them.</summary>
        private float LogsADay()
        {
            float n = 0f;
            foreach (var b in Buildings())
                if (b.TryGetComp<CompRefuelable>() is CompRefuelable r && r.Props.fuelFilter != null && r.Props.fuelFilter.Allows(ThingDefOf.WoodLog))
                    n += NpcGiveTakeMath.LogsADay(r.Props.fuelConsumptionRate, r.Props.fuelCapacity);
            return n;
        }

        /// <summary>
        /// Firewood against their fires: short of it, the first way open to them (NpcGiveTakeMath.WayFor). More felling is
        /// set here; old wood and a far tree are the job giver's (GiveTakeJob); buying is a letter, once a day.
        /// </summary>
        private void WoodHour()
        {
            gtWoodWay = WoodWay.None;
            gtWoodHour = GenTicks.TicksGame;
            float perDay = LogsADay();
            if (perDay <= 0f)
            {
                woodShortHours = 0;
                return;
            }
            int logs = WoodHave();
            float daysLeft = DaysLeft;
            gtWoodUrgency = NpcGiveTakeMath.WoodUrgency(NpcGiveTakeMath.WoodDays(logs, perDay), daysLeft);
            if (gtWoodUrgency < NpcGiveTakeMath.WoodShort)
            {
                woodShortHours = 0;
                return;
            }
            woodShortHours++;
            float thin = CampMindMath.Thinned(treesFelled, StandingNow(CampLabour.Chop));
            int share = ShareToday(CampLabour.Chop);
            bool shareLeft = SkillHands(CampLabour.Chop) && chopsToday < share;
            bool boundary = termBoundary && !bendBoundary;
            int buy = NpcGiveTakeMath.WoodToBuy(perDay, logs, daysLeft);
            // Asked at most once in two days: the last letter answered or run out first.
            bool asked = GenDate.DaysPassed - woodAskDay < 2 || asksMade.Contains(NpcGiveTake.WoodKey + "@" + GenDate.DaysPassed);
            bool colonyHas = VarietyUtil.InStores(map, ThingDefOf.WoodLog) >= buy;
            var way = NpcGiveTakeMath.WayFor(gtWoodUrgency, thin, shareLeft, SkillHands(CampLabour.Chop) && DeadwoodNear(null) != null,
                SkillHands(CampLabour.Chop) && farTrees < NpcGiveTakeMath.FarTreesStay && farTreesToday < NpcGiveTakeMath.FarTreesADay && FarTree(null) != null,
                boundary, woodShortHours, colonyHas, asked);
            gtWoodWay = way;
            switch (way)
            {
                case WoodWay.FellMore:
                    chopsToday = Math.Min(Math.Max(share, dayChops), Math.Max(chopsToday, dayChops + NpcGiveTakeMath.FellsMore(gtWoodUrgency)));
                    break;
                case WoodWay.Buy:
                    if (ColonyCouncil.Tell.CanAsk) AskToBuyWood(buy);
                    break;
            }
        }

        /// <summary>Someone of theirs can do this land work.</summary>
        private bool SkillHands(CampLabour w) => Here.Any(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && SkillFor(p, w) >= 0);

        /// <summary>The stumps of the land's trees (the game's cut and smashed stumps, and any mod's in the same category).</summary>
        private static HashSet<ThingDef> stumpDefs;

        private static HashSet<ThingDef> StumpDefs
        {
            get
            {
                if (stumpDefs != null) return stumpDefs;
                stumpDefs = new HashSet<ThingDef>(DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.thingCategories != null && d.thingCategories.Any(c => c?.defName == "Stumps")));
                foreach (var name in new[] { "ChoppedStump", "SmashedStump" })
                {
                    var d = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                    if (d != null) stumpDefs.Add(d);
                }
                return stumpDefs;
            }
        }

        /// <summary>Old wood within their work's reach, nearest their fire: a tree a fire left standing, or a stump; nobody else at it.</summary>
        private Thing DeadwoodNear(Pawn p)
        {
            if (deadwoodToday >= NpcGiveTakeMath.DeadwoodADay) return null;
            Thing best = null;
            float bestD = float.MaxValue;
            void Look(Thing t)
            {
                if (t == null || !t.Spawned || t.Map != map || t.Position.Fogged(map) || !MayWork(t.Position)) return;
                if (map.designationManager.DesignationOn(t) != null || Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Thing == t)) return;
                float d = t.Position.DistanceToSquared(FireCell);
                if (d >= bestD || p != null && !p.CanReserveAndReach(t, PathEndMode.Touch, Danger.Some)) return;
                best = t;
                bestD = d;
            }
            foreach (var t in AfterFire.Burned(map, center, CampSite.WorkRadius)) Look(t);
            foreach (var def in StumpDefs)
                foreach (var t in map.listerThings.ThingsOfDef(def))
                    if (t.Position.InHorDistOf(center, CampSite.WorkRadius))
                        Look(t);
            return best;
        }

        /// <summary>A grown wild tree further out than their grove, nearest the camp, clear of the colony and of anything marked.</summary>
        private Plant FarTree(Pawn p)
        {
            Plant best = null;
            float bestD = float.MaxValue;
            foreach (var t in GenRadial.RadialDistinctThingsAround(center, map, NpcGiveTakeMath.FarReach, true))
            {
                if (!(t is Plant tree) || tree.Position.InHorDistOf(center, CampSite.WorkRadius)) continue;
                if (tree.def.plant == null || !tree.def.plant.IsTree || tree.def.plant.treeCategory == TreeCategory.Super || tree.sown || !tree.HarvestableNow) continue;
                if (tree.def.plant.harvestedThingDef != ThingDefOf.WoodLog || tree.Position.Fogged(map) || !ClearOfColony(tree.Position)) continue;
                if (map.designationManager.DesignationOn(tree) != null || !CampTake.May(tree, this) || trees.Contains(tree)) continue;
                float d = tree.Position.DistanceToSquared(center);
                if (d >= bestD || p != null && !p.CanReserveAndReach(tree, PathEndMode.Touch, Danger.Some)) continue;
                best = tree;
                bestD = d;
            }
            return best;
        }

        /// <summary>Old wood dug out: its logs left lying for them to carry to their stash (CampWork.Fetch), the stump or trunk gone.</summary>
        private void DeadwoodDone(Pawn p, Thing t)
        {
            if (t == null || t.Destroyed || !t.Spawned || p == null || !p.Position.InHorDistOf(t.Position, 2.5f)) return;
            var cell = t.Position;
            bool burned = AfterFire.BurnedDefs.Contains(t.def);
            t.Destroy(DestroyMode.Vanish);
            var wood = ThingMaker.MakeThing(ThingDefOf.WoodLog);
            wood.stackCount = NpcGiveTakeMath.DeadwoodLogs(burned);
            // Forbidden to the colony as what they cut always is, and fetched by them like any felling's logs.
            if (GenPlace.TryPlaceThing(wood, cell, map, ThingPlaceMode.Near, out var put)) put?.SetForbidden(true, false);
            Worked(cell);
            deadwoodToday++;
            if (!QWSweep.Soil(map, cell, 0.8f, 2)) FleckMaker.ThrowDustPuff(cell, map, 1f);
        }

        // ---------------- Hands at a fire (C, point 12) ----------------

        /// <summary>
        /// A fire in the open near them: one or two of them (and a brave one) run to beat it out, not while danger is on the
        /// land; the fire-watchers' own camp has its own way. Told once a stay as they run; their help remembered when it is out.
        /// </summary>
        private void FireHelp(List<Pawn> here)
        {
            if (kind.Worker is CampWorker_R4KFireWatchers) return;
            var fires = NpcGiveTake.FiresNear(map, FireCell, NpcGiveTakeMath.FireReach);
            var up = here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && !p.InMentalState && p != trader && !p.WorkTagIsDisabled(WorkTags.Firefighting)).ToList();
            if (fires.Count == 0 || MapFacts.ThreatOn(map))
            {
                if (fireHelping && fires.Count == 0)
                {
                    fireHelping = false;
                    var by = up.FirstOrDefault();
                    NpcGiveTake.Say(by, "fireout", 0.6f);
                    Note(Text("CC_GiveTake_FireOut", by), MessageTypeDefOf.PositiveEvent, Importance.Notable, by);
                    // The colonists who saw it remember who helped (the game's own thought for a camp that helped).
                    foreach (var c in map.mapPawns.FreeColonistsSpawned.Where(c => !c.Dead && c.Awake() && by != null && c.Position.InHorDistOf(by.Position, 25f)).Take(4))
                        CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_Helped);
                    FactionMemory.Note(faction, "aid", null, 4);
                    AddTension(-3f);
                }
                return;
            }
            int brave = up.Count(p => NpcGiveTake.Brave(p)), cowards = up.Count(p => NpcGiveTake.Coward(p));
            int want = NpcGiveTakeMath.FireHands(up.Count, brave, cowards, tension, Hostile);
            int sent = up.Count(p => p.CurJobDef == JobDefOf.BeatFire);
            foreach (var p in up.Where(p => p.CurJobDef != JobDefOf.BeatFire).OrderByDescending(p => NpcGiveTake.Brave(p) ? 1 : 0).ThenBy(p => p.Position.DistanceToSquared(fires[0].Position)))
            {
                if (sent >= want) break;
                if (NpcGiveTake.Coward(p)) continue;
                var f = fires.FirstOrDefault(x => p.CanReach(x, PathEndMode.Touch, Danger.Some));
                if (f == null || !NpcGiveTake.Beat(p, f)) continue;
                if (sent == 0) NpcGiveTake.Say(p, "fire", 0.7f);
                sent++;
            }
            if (sent > 0 && !fireHelping)
            {
                fireHelping = true;
                var first = up.FirstOrDefault(p => p.CurJobDef == JobDefOf.BeatFire);
                if (!Told(GtTold.Fire) || Rand.Chance(0.5f))
                {
                    SetTold(GtTold.Fire);
                    Note(Text("CC_GiveTake_FireRun", first, null, sent, StorytellerEvents.Direction(map, fires[0].Position)), MessageTypeDefOf.NeutralEvent, Importance.Notable, fires[0], true);
                }
            }
        }

        // ---------------- A raid for the brave (C, point 12) ----------------

        /// <summary>
        /// Raiders on the land who would send them off: a brave one among them who is armed may stand with the colony instead
        /// (NpcGiveTakeMath.BraveChance), decided once a raid (CampLife.Ends). Only against raiders who are their enemies too.
        /// </summary>
        internal bool BraveStands()
        {
            if (braveStand) return true;
            if (Hostile || map == null || kind == null) return false;
            try
            {
                var up = Here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && !p.InMentalState).ToList();
                int brave = up.Count(p => NpcGiveTake.Brave(p) && p.equipment?.Primary != null && !p.WorkTagIsDisabled(WorkTags.Violent));
                int armed = up.Count(p => p.equipment?.Primary != null && !p.WorkTagIsDisabled(WorkTags.Violent));
                int cowards = up.Count(NpcGiveTake.Coward);
                int warm = warmth?.Values.Sum() ?? 0;
                if (!Rand.Chance(NpcGiveTakeMath.BraveChance(brave, cowards, armed, up.Count, tension, warm))) return false;
                // Only raiders who are their enemies too: none of their own people's friends.
                if (!map.mapPawns.AllPawnsSpawned.Any(p => !p.Downed && p.Faction != null && p.Faction != faction && p.Faction.HostileTo(Faction.OfPlayer) && p.Faction.HostileTo(faction)))
                    return false;
                braveStand = true;
                var hero = up.Where(p => NpcGiveTake.Brave(p) && p.equipment?.Primary != null).RandomElementWithFallback();
                NpcGiveTake.Say(hero, "brave", 1f);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp brave stand", e);
                return false;
            }
        }

        /// <summary>The raid over that the brave stood against: thanks told, the colony in their debt, the camp warmer.</summary>
        private void BraveOver()
        {
            if (!braveStand || fighting || CampHarm.RealThreatOn(map, faction)) return;
            braveStand = false;
            var by = Up().FirstOrDefault(NpcGiveTake.Brave) ?? Up().FirstOrDefault();
            Note(Text("CC_GiveTake_BraveOver", by), MessageTypeDefOf.PositiveEvent, Importance.Notable, by, true);
            FactionMemory.Note(faction, "aid", null, 10);
            AddTension(-6f);
            foreach (var c in map.mapPawns.FreeColonistsSpawned.Where(c => !c.Dead).Take(6))
                CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_Helped);
        }

        // ---------------- What comes to them from the colony ----------------

        /// <summary>
        /// Logs or medicine the colony carried over (into one of their hands): put down at their camp as theirs, for their
        /// fire and their healer, once the one holding it is back by their fire.
        /// </summary>
        private void Unpack(List<Pawn> here)
        {
            if (expectWood <= 0 && expectMed <= 0) return;
            if (expectUntil >= 0 && Now > expectUntil)
            {
                expectWood = expectMed = 0;
                return;
            }
            foreach (var p in here)
            {
                var inv = p.inventory?.innerContainer;
                if (inv == null || p == trader && kind.trader || !p.Position.InHorDistOf(center, CampSite.CoreRadius + 4) || p.Downed) continue;
                foreach (var t in inv.ToList())
                {
                    bool wood = expectWood > 0 && t.def == ThingDefOf.WoodLog;
                    bool med = expectMed > 0 && t.def.IsMedicine;
                    if (!wood && !med) continue;
                    int n = Math.Min(t.stackCount, wood ? expectWood : expectMed);
                    if (!inv.TryDrop(t, p.Position, map, ThingPlaceMode.Near, n, out var put) || put == null) continue;
                    Own(put);
                    if (wood) expectWood -= n;
                    else expectMed -= n;
                }
            }
        }

        // ---------------- Their jobs ----------------

        /// <summary>
        /// The give and take's work for this one of them, after what the camp is short of first and their trips, before their
        /// own choice (CampWork.JobFor): the thief's errand; the colony's harvest they offered to help with; something gone
        /// bad to their fire; firewood when short (old wood, a tree further out); saplings before they go. Null for none.
        /// </summary>
        internal Job GiveTakeJob(Pawn p, CampHour part)
        {
            if (p == null || phase != CampPhase.Living || p.DevelopmentalStage.Juvenile() || p.Downed || p.InMentalState) return null;
            try
            {
                if (p == filcher)
                {
                    var take = FilchJob(p);
                    if (take != null) return take;
                }
                if (part == CampHour.Night || p == trader && kind?.task != null) return null;
                var help = HarvestHelpJob(p);
                if (help != null) return Serve(p, CampNeed.Help, help);
                var burn = BurnJob(p);
                if (burn != null) return Serve(p, CampNeed.Burn, burn);
                var wood = WoodJob(p);
                if (wood != null) return Serve(p, CampNeed.Wood, wood);
                var sapling = SaplingJob(p);
                if (sapling != null) return Serve(p, CampNeed.Sapling, sapling);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp give and take job", e);
            }
            return null;
        }

        /// <summary>Firewood short, the way chosen this hour: old wood dug out, or a tree further out felled, by one of them at a time.</summary>
        private Job WoodJob(Pawn p)
        {
            if (gtWoodWay != WoodWay.Deadwood && gtWoodWay != WoodWay.FarTree || Now - gtWoodHour > GenDate.TicksPerHour * 2) return null;
            if (SkillFor(p, CampLabour.Chop) < 0 || p.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting)) return null;
            if (Here.Any(o => o != p && ServingOf(o) == CampNeed.Wood)) return null;
            if (gtWoodWay == WoodWay.Deadwood)
            {
                var old = DeadwoodNear(p);
                if (old == null) return null;
                if (!Told(GtTold.Deadwood))
                {
                    SetTold(GtTold.Deadwood);
                    Note(Text("CC_GiveTake_Deadwood", p), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
                }
                NpcGiveTake.Say(p, "deadwood", NpcGiveTakeMath.SaysChance);
                return JobMaker.MakeJob(NpcGiveTakeDefOf.Rimfolk_CampDeadwood, old);
            }
            if (farTrees >= NpcGiveTakeMath.FarTreesStay || farTreesToday >= NpcGiveTakeMath.FarTreesADay) return null;
            var tree = FarTree(p);
            if (tree == null) return null;
            trees.Add(tree);
            farTrees++;
            farTreesToday++;
            if (!Told(GtTold.FarWood))
            {
                SetTold(GtTold.FarWood);
                Note(Text("CC_GiveTake_FarWood", p), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
            }
            NpcGiveTake.Say(p, "farwood", 0.6f);
            return JobMaker.MakeJob(JobDefOf.CutPlant, tree);
        }

        /// <summary>A give and take job of theirs ended (CampWork.Done): true when it was one.</summary>
        internal bool GiveTakeDone(Pawn p, Job job)
        {
            var def = job?.def;
            if (def == null) return false;
            if (def == NpcGiveTakeDefOf.Rimfolk_CampDeadwood) DeadwoodDone(p, job.targetA.Thing);
            else if (def == NpcGiveTakeDefOf.Rimfolk_CampSapling) SaplingDone(p, job.targetA.Cell);
            else if (def == NpcGiveTakeDefOf.Rimfolk_CampBurn) BurnDone(p, job.targetA.Thing);
            else if (def == NpcGiveTakeDefOf.Rimfolk_CampHelpReap) HelpReaped(p, job.targetA.Thing as Plant);
            else if (def == NpcGiveTakeDefOf.Rimfolk_CampFilch) Filched(p, job.targetA.Thing);
            else return false;
            return true;
        }
    }

    /// <summary>What the give and take shares with the rest of the mod: the setting, the speech, the fires, the visitors' help.</summary>
    public static class NpcGiveTake
    {
        /// <summary>The setting "Their mark on our land".</summary>
        public static NpcMark Mark => ColonyCouncilMod.Settings?.npcMark ?? NpcMark.Usual;

        public const string FoodKey = "gt_food", MedicineKey = "gt_medicine", WoodKey = "gt_wood", HarvestKey = "gt_harvest", SaleKey = "gt_sale", TheftKey = "gt_theft";

        /// <summary>The camp jobs of the give and take that hold their target while they work at it (JobDriver_CampTask).</summary>
        public static bool Reserves(JobDef def) =>
            def != null && (def == NpcGiveTakeDefOf.Rimfolk_CampDeadwood || def == NpcGiveTakeDefOf.Rimfolk_CampHelpReap || def == NpcGiveTakeDefOf.Rimfolk_CampFilch
                            || def == NpcGiveTakeDefOf.Rimfolk_CampBurn);

        /// <summary>A line of the give and take over their head (Rimfolk_Pool_CampGiveTake, by what is done), now and then.</summary>
        public static void Say(Pawn p, string what, float chance)
        {
            if (p == null || !p.Spawned || !Rand.Chance(chance) || !Together.Able(p)) return;
            try
            {
                var tags = new List<string> { what };
                // A camp's people by their camp's age; a visit's (VisitorBrave) by their own people's.
                var of = CampTracker.CampOf(p)?.faction ?? p.Faction;
                if (of != null && !of.IsPlayer) tags.Add("their:" + CampKit.AgeOf(of));
                string line = Flavor.FromPool("Rimfolk_Pool_CampGiveTake", p, null, null, tags.ToArray());
                if (!line.NullOrEmpty()) Speech.Say(p, line.Formatted(p.Named("PAWN")).Resolve());
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp give and take line", e);
            }
        }

        // ---------------- Who they are ----------------

        /// <summary>The brave: the game's bloodlust, brawler and tough, and Vanilla Traits Expanded's brave, by name.</summary>
        private static readonly string[] BraveTraits = { "VTE_Brave", "Bloodlust", "Brawler", "Tough" };
        /// <summary>The fearful: the game's wimp and Vanilla Traits Expanded's coward, by name.</summary>
        private static readonly string[] CowardTraits = { "VTE_Coward", "Wimp" };

        private static bool HasAny(Pawn p, string[] names) =>
            p?.story?.traits?.allTraits != null && p.story.traits.allTraits.Any(t => t?.def != null && Array.IndexOf(names, t.def.defName) >= 0);

        public static bool Brave(Pawn p) => HasAny(p, BraveTraits);

        public static bool Coward(Pawn p) => HasAny(p, CowardTraits);

        /// <summary>A kleptomaniac (Vanilla Traits Expanded), by name.</summary>
        public static bool Klepto(Pawn p) => p?.story?.traits?.allTraits != null && p.story.traits.allTraits.Any(t => t?.def?.defName == "VTE_Kleptomaniac");

        /// <summary>One who cares for the land (Vanilla Traits Expanded's ecologist), by name.</summary>
        public static bool Ecologist(Pawn p) => p?.story?.traits?.allTraits != null && p.story.traits.allTraits.Any(t => t?.def?.defName == "VTE_Ecologist");

        // ---------------- Fires ----------------

        /// <summary>Fires burning in the open within reach of a spot (not on anyone, not under a roof), nearest first.</summary>
        public static List<Fire> FiresNear(Map map, IntVec3 at, float reach)
        {
            if (map == null || !at.IsValid) return new List<Fire>();
            return map.listerThings.ThingsOfDef(ThingDefOf.Fire).OfType<Fire>()
                .Where(f => f.Spawned && f.parent == null && !f.Position.Roofed(map) && f.Position.InHorDistOf(at, reach))
                .OrderBy(f => f.Position.DistanceToSquared(at)).ToList();
        }

        /// <summary>One of them runs to beat out a fire (the game's own job), at a jog.</summary>
        public static bool Beat(Pawn p, Fire f)
        {
            try
            {
                var job = JobMaker.MakeJob(JobDefOf.BeatFire, f);
                job.locomotionUrgency = LocomotionUrgency.Jog;
                p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hands at a fire", e);
                return false;
            }
        }

        // ---------------- Visitors at a fire ----------------

        /// <summary>Visitors who ran to a fire this hour, by map (two a map at most), and the maps told today.</summary>
        private static readonly Dictionary<int, int> visitorFireDay = new Dictionary<int, int>();

        /// <summary>
        /// The colony's visitors, traders and caravans (not a camp's people, who have their own hour) near a fire in the open
        /// on a home map: one or two of them run to beat it out, the brave first and never the fearful, not while danger is on
        /// the land, and only those at ease with the colony (NpcMind's mood). Told once a day on the map.
        /// </summary>
        internal static void VisitorsHour()
        {
            if (Mark == NpcMark.Light && Rand.Chance(0.5f)) return;
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome || MapFacts.ThreatOn(map)) continue;
                try
                {
                    var fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire).OfType<Fire>().Where(f => f.Spawned && f.parent == null && !f.Position.Roofed(map)).ToList();
                    if (fires.Count == 0) continue;
                    var people = map.mapPawns.AllPawnsSpawned.Where(p => NpcMind.Person(p, out var camp, out _) && camp == null && !p.Downed && p.Awake() && !p.InMentalState
                                                                         && !p.DevelopmentalStage.Juvenile() && !p.WorkTagIsDisabled(WorkTags.Firefighting) && !Coward(p)
                                                                         && NpcMind.MoodOf(p) != NpcMood.Low).ToList();
                    int sent = people.Count(p => p.CurJobDef == JobDefOf.BeatFire);
                    Pawn first = null;
                    Fire at = null;
                    foreach (var p in people.Where(p => p.CurJobDef != JobDefOf.BeatFire).OrderByDescending(p => Brave(p) ? 1 : 0))
                    {
                        if (sent >= 2) break;
                        var f = fires.Where(x => x.Position.InHorDistOf(p.Position, NpcGiveTakeMath.VisitorFireReach) && p.CanReach(x, PathEndMode.Touch, Danger.Some))
                            .OrderBy(x => x.Position.DistanceToSquared(p.Position)).FirstOrDefault();
                        if (f == null || !Beat(p, f)) continue;
                        if (first == null)
                        {
                            first = p;
                            at = f;
                            Say(p, "fire", 0.6f);
                        }
                        sent++;
                    }
                    if (first == null || visitorFireDay.TryGetValue(map.uniqueID, out int day) && day == GenDate.DaysPassed) continue;
                    visitorFireDay[map.uniqueID] = GenDate.DaysPassed;
                    Notify.Message("CC_GiveTake_VisitorFire".Translate(first.Named("X"), (first.Faction?.Name ?? "").Named("FACTION")).Resolve(), new LookTargets(at),
                        MessageTypeDefOf.NeutralEvent, Importance.Notable);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("visitors at a fire", e);
                }
            }
        }

        /// <summary>A request of the give and take's, by its key, made for this camp (its numbers are the camp's own); null for another key.</summary>
        public static CampAsk AskByKey(Camp c, string key) => c == null || key == null || !key.StartsWith("gt_") ? null : NpcGiveTakeAsks.For(c, key);
    }
}
