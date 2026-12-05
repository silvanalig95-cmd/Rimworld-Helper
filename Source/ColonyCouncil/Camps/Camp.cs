using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    public enum CampPhase
    {
        /// <summary>Walking in to their spot.</summary>
        Coming,
        /// <summary>Putting the camp up.</summary>
        Building,
        Living,
        Leaving,
        /// <summary>At war with the colony, holding their camp.</summary>
        Fighting,
        Over
    }

    /// <summary>
    /// A group camped on the colony's map: who they are, where, for how long, what they've built and taken, the terms
    /// the colony set, and how tense things are. As many at once as the setting and the map take (see <see cref="CampTracker"/>,
    /// CampCrowds.cs), each on its own site. Their everyday work is
    /// done by the pawns themselves (<see cref="CampWork"/>); this keeps the books, tells the story and decides when
    /// they go.
    /// </summary>
    public partial class Camp : IExposable
    {
        public int id;
        public CampKindDef kind;
        public Map map;
        public Faction faction;
        public Lord lord;
        public List<Pawn> members = new List<Pawn>();
        public Pawn leader;
        public Pawn trader;
        public IntVec3 center = IntVec3.Invalid;
        public IntVec3 stash = IntVec3.Invalid;
        public IntVec3 share = IntVec3.Invalid;
        public IntVec3 colonyCenter = IntVec3.Invalid;
        public string place;
        public List<CampPlan> plans = new List<CampPlan>();

        public CampPhase phase;
        public int startTick;
        public int arrivedTick = -1;
        public int stayTicks;
        /// <summary>How they came dressed and pitched for the weather (CampTracker.Prepare), for the letter that brings them; not saved.</summary>
        public CampPitch pitch;
        public int untilTick = int.MaxValue;
        public int buildDeadline = -1;
        public int builtTick = -1;
        public int leftTick = -1;

        public float tension;
        /// <summary>Highest tension mark the colony was told about (40, 70).</summary>
        public int warned;
        /// <summary>Dried food they brought, in meals.</summary>
        public int provisions;

        // Terms the colony set (and they took).
        public bool termFee, termShare, termBoundary, termLimit;
        public int fee;
        public int nextFeeTick = -1;
        /// <summary>Today they bend a term: work on the colony's side, keep the meat, pay late.</summary>
        public bool bendBoundary, skipShare, feeLate;

        public bool asked;
        public int refusals;
        public bool extendAsked;
        public bool extended;

        // What they did.
        public int treesFelled, animalsHunted, tradeDays, gifts, helps, timesTaken;
        public int dayKey = -1, dayHunts, dayChops, huntsToday, chopsToday, eventHour = 12, lastEventDay = -1, lastCookDay = -1, lastTradeDay = -1, lastJoinAskTick = -999999;
        public int traderSilver = -1;
        /// <summary>Hours in a row none of them could reach their camp.</summary>
        public int stuckHours;
        /// <summary>Colonists who spent time with them (talked at their fire, were tended, traded): the likeliest to make a friend.</summary>
        public Dictionary<Pawn, int> warmth = new Dictionary<Pawn, int>();
        private List<Pawn> warmthKeys;
        private List<int> warmthValues;
        public List<Pawn> willing = new List<Pawn>();
        public List<Pawn> joined = new List<Pawn>();
        public List<Pawn> arrested = new List<Pawn>();
        /// <summary>Animals being hunted, and those killed whose bodies they still mean to fetch.</summary>
        public List<Pawn> prey = new List<Pawn>();
        public List<Pawn> kills = new List<Pawn>();
        public List<Thing> trees = new List<Thing>();
        public List<IntVec3> felled = new List<IntVec3>();
        public List<int> felledTicks = new List<int>();
        /// <summary>The camp's own goods on the map, by thing id: only these are ever theirs to use.</summary>
        public List<int> owned = new List<int>();
        /// <summary>Why it ended (time, asked, forced, raid, weather, hunger, crowded, fallout, harmed, arrest, fight, brawl, brawlTheirs, empty).</summary>
        public string ending;
        public bool told;

        [Unsaved] private HashSet<int> ownedSet;

        private static int Now => Find.TickManager.TicksGame;

        // ---------------- Who and where ----------------

        public string Label => kind?.label ?? "camp";

        public bool Settled => phase == CampPhase.Building || phase == CampPhase.Living;

        public bool Active => phase != CampPhase.Over;

        /// <summary>Their people are at war with the colony.</summary>
        public bool Hostile => faction != null && faction.HostileTo(Faction.OfPlayer);

        /// <summary>Still here to deal with: on their way in or camped, and at peace with the colony.</summary>
        public bool CanTalk => (phase == CampPhase.Coming || Settled) && !Hostile;

        public bool LordAlive => lord != null && map != null && Find.Maps.Contains(map) && map.lordManager.lords.Contains(lord);

        /// <summary>Those of them still with the group on the map.</summary>
        public List<Pawn> Here => members.Where(p => p != null && !p.Dead && p.Spawned && p.Map == map && lord != null && p.GetLord() == lord).ToList();

        public bool Has(Pawn p) => p != null && members.Contains(p);

        public float DaysHere => arrivedTick < 0 ? 0f : (Now - arrivedTick) / (float)GenDate.TicksPerDay;

        public IntVec3 FireCell => plans.FirstOrDefault(p => p.role == "fire")?.cell ?? center;

        public Building Fire => plans.FirstOrDefault(p => p.role == "fire")?.Built(map, faction);

        public bool AnyTerms => termFee || termShare || termBoundary || termLimit;

        private HashSet<int> OwnedSet => ownedSet ??= new HashSet<int>(owned);

        public bool Owns(Thing t) => t != null && OwnedSet.Contains(t.thingIDNumber);

        /// <summary>It's theirs now: kept out of the colony's hands (forbidden to colonists).</summary>
        public void Own(Thing t)
        {
            if (t == null) return;
            if (OwnedSet.Add(t.thingIDNumber)) owned.Add(t.thingIDNumber);
            if (t.Spawned) t.SetForbidden(true, false);
        }

        public void Disown(Thing t)
        {
            if (t == null) return;
            if (OwnedSet.Remove(t.thingIDNumber)) owned.Remove(t.thingIDNumber);
        }

        /// <summary>The camp's goods lying at the camp.</summary>
        public List<Thing> Goods()
        {
            var list = new List<Thing>();
            if (map == null || owned.Count == 0) return list;
            float r = CampSite.CoreRadius + 6;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
                if (t.Spawned && OwnedSet.Contains(t.thingIDNumber) && t.Position.InHorDistOf(center, r)) list.Add(t);
            return list;
        }

        /// <summary>Their blueprints and half-built frames.</summary>
        public List<Thing> Unfinished()
        {
            var list = new List<Thing>();
            if (map == null || faction == null) return list;
            float r = CampSite.CoreRadius + 4;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint))
                if (t.Faction == faction && t.Position.InHorDistOf(center, r)) list.Add(t);
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
                if (t.Faction == faction && t.Position.InHorDistOf(center, r)) list.Add(t);
            return list;
        }

        public List<Building> Buildings() => plans.Where(p => p.placed).Select(p => p.Built(map, faction)).Where(b => b != null).Distinct().ToList();

        /// <summary>Is this cell on the colony's side of the camp (closer to the colony than the camp is)?</summary>
        public bool ColonySide(IntVec3 c) => colonyCenter.IsValid && c.DistanceToSquared(colonyCenter) < center.DistanceToSquared(colonyCenter);

        /// <summary>Somewhere they may take wood or game: near the camp, well clear of the colony's home area and zones.</summary>
        public bool MayWork(IntVec3 c)
        {
            if (map == null || !c.InBounds(map)) return false;
            float radius = termBoundary && !bendBoundary ? CampSite.WorkRadius * 0.6f : CampSite.WorkRadius;
            if (!c.InHorDistOf(center, radius)) return false;
            if (termBoundary && !bendBoundary && ColonySide(c)) return false;
            return ClearOfColony(c);
        }

        /// <summary>Well clear of the colony: no zone, nothing planned or marked there, nowhere near the home area.</summary>
        public bool ClearOfColony(IntVec3 c)
        {
            if (map == null || !c.InBounds(map)) return false;
            if (map.zoneManager.ZoneAt(c) != null || CampSite.Marked(c, map)) return false;
            var home = map.areaManager.Home;
            if (home != null)
                foreach (var x in GenRadial.RadialCellsAround(c, CampSite.HomeMargin, true))
                    if (x.InBounds(map) && home[x]) return false;
            return true;
        }

        // ---------------- Words ----------------

        public string DaysText => TextUtil.DaysString(Mathf.Max(GenDate.TicksPerHour, (untilTick == int.MaxValue ? stayTicks : untilTick - Now)));

        /// <summary>Camp text with {X} (whoever speaks for them, unless given), {A}, {FACTION}, {NAME}, {PLACE}, {DAYS}, {COUNT} and {THING}.</summary>
        public string Format(string s, Pawn x = null, Pawn a = null, int count = 0, string thing = null)
        {
            if (s.NullOrEmpty()) return "";
            s = CampWords.Fill(s, kind, faction);
            // A kind with ways of its own fills its own placeholders (Camps/CampWorker.cs).
            if (kind?.Worker != null) s = kind.Worker.Fill(this, s);
            var speaker = x ?? (leader != null && !leader.Dead ? leader : Here.FirstOrDefault() ?? members.FirstOrDefault());
            // With nobody given, the first grown-up up and about, else the first grown-up: never a child or a baby named as the
            // one the camp met (the review of casting, second part).
            var home = a == null && map != null ? IncidentWorker_Happening.Colonists(map) : null;
            var colonist = a ?? home?.FirstOrDefault(IncidentWorker_Happening.GrownAndUp) ?? home?.FirstOrDefault(p => !p.DevelopmentalStage.Juvenile());
            var args = new List<NamedArgument>
            {
                speaker != null ? speaker.Named("X") : "?".Named("X"),
                colonist != null ? colonist.Named("A") : "?".Named("A"),
                (faction?.Name ?? "").Named("FACTION"),
                Label.Named("NAME"),
                (place ?? "").Named("PLACE"),
                DaysText.Named("DAYS"),
                count.Named("COUNT"),
                (thing ?? "").Named("THING"),
                KinMemory.FriendArg(faction)
            };
            return s.Formatted(args.ToArray()).Resolve();
        }

        public string Text(string key, Pawn x = null, Pawn a = null, int count = 0, string thing = null) => Format(key.Translate().RawText, x, a, count, thing);

        public string Pick(List<string> lines, Pawn x = null, Pawn a = null)
        {
            if (lines.NullOrEmpty()) return null;
            var tags = new HashSet<string>();
            Flavor.AddEraTags(tags);
            CampWords.AddTags(tags, kind, faction, map);
            // What they built to sleep in, so the words match what stands (CampTracker.ShelterOf): shelter:hut, huts, tents, tentbeds, ring.
            if (plans != null && plans.Count > 0) tags.Add("shelter:" + CampTracker.ShelterOf(plans.Where(p => !p.dropped).ToList()));
            return Format(Flavor.Pick(lines, tags) ?? Flavor.PickText(lines.Where(l => !l.Contains("[shelter:")).DefaultIfEmpty(lines[0]).ToList()), x, a);
        }

        /// <summary>
        /// A line of the kind's own over <paramref name="speaker"/>'s head: by the camp's tags (their faith, their people's
        /// age, the world event behind them, a camp come back, a war party's enemy) and the speaker's moment (the hour,
        /// the weather, the season), not one the kind gave out lately while another fits. Null when none fits.
        /// </summary>
        public string Bubble(Pawn speaker)
        {
            if (kind == null || kind.lines.NullOrEmpty()) return null;
            var tags = Flavor.TagsFor(speaker);
            CampWords.AddTags(tags, kind, faction, map);
            AddStoryTags(tags);
            AddFoeTags(tags);
            string line = Flavor.PickFresh(kind.lines, tags, kind.lines);
            return line.NullOrEmpty() ? null : Format(line, speaker);
        }

        /// <summary>A war party's enemy as its lines are tagged: foe:mechs, foe:lowtech or foe:hightech, and oldfoe when their people were at war with it already.</summary>
        private void AddFoeTags(HashSet<string> tags)
        {
            if (enemy?.def == null) return;
            if (enemy == Faction.OfMechanoids) tags.Add("foe:mechs");
            else tags.Add(Peoples.TechOf(enemy) <= TechLevel.Medieval ? "foe:lowtech" : "foe:hightech");
            if (faction != null && enemy.def.humanlikeFaction && faction.HostileTo(enemy)) tags.Add("oldfoe");
        }

        public LookTargets Look => map != null && center.IsValid ? new LookTargets(new TargetInfo(center, map)) : LookTargets.Invalid;

        /// <summary>A letter about the camp; it also goes in the chronicle when it matters.</summary>
        public void Tell(string label, string text, LetterDef def, bool chronicle = true, Pawn about = null)
        {
            if (text.NullOrEmpty()) return;
            ColonyCouncil.Tell.Letter(NewsKind.World, Importance.Notable, map, label, text, def, Look, faction);
            if (chronicle) CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, label + ": " + FirstSentence(text), about));
        }

        /// <summary>A message about the camp's life; it waits for the evening's colony news unless it's news <paramref name="now"/> (the camp arriving).</summary>
        public void Note(string text, MessageTypeDef type, Importance importance = Importance.Notable, Thing look = null, bool now = false)
        {
            if (text.NullOrEmpty()) return;
            if (now) Notify.Message(text, look != null && look.Spawned ? new LookTargets(look) : Look, type, importance);
            else News.Post(text, look != null && look.Spawned ? new LookTargets(look) : Look, NewsKind.World, type, importance);
        }

        private static string FirstSentence(string text)
        {
            if (text.NullOrEmpty()) return "";
            int cut = text.IndexOfAny(new[] { '.', '!', '?' });
            if (cut > 0 && cut < 220) return text.Substring(0, cut + 1);
            return text.Length > 220 ? text.Substring(0, 220) + "..." : text;
        }

        /// <summary>A choice for the colony, by letter (see <see cref="ChoiceLetter_Camp"/>); <paramref name="def"/>: a camp's letter of another colour (a band seen coming).</summary>
        public void Ask(string what, string label, string text, Pawn pawn = null, float days = 1f, string askKey = null, LetterDef def = null)
        {
            var letter = (ChoiceLetter_Camp)LetterMaker.MakeLetter(label, text, def ?? CampDefOf.Council_CampLetter, Look, faction);
            letter.campId = id;
            letter.what = what;
            letter.pawn = pawn;
            letter.askKey = askKey;
            int ticks = Mathf.RoundToInt(days * GenDate.TicksPerDay);
            letter.Text = text + "\n\n" + "CC_Camp_Deadline".Translate(TextUtil.DaysString(ticks), CampAnswers.DefaultLabel(this, what, pawn, askKey)).Resolve();
            letter.StartTimeout(ticks);
            ColonyCouncil.Tell.Ask(letter, map);
        }

        // ---------------- Tension ----------------

        public void AddTension(float amount)
        {
            tension = Mathf.Clamp(tension + amount, 0f, 100f);
        }

        public string TensionWord => ("CC_Camp_Tension_" + (tension >= 70f ? "High" : tension >= 40f ? "Raised" : tension >= 15f ? "Some" : "Low")).Translate();

        private void CheckTension()
        {
            if (!Settled) return;
            if (tension >= 100f)
            {
                LoseGoodwill(8, GoodwillWhy.CampSour);
                Leave("fallout");
                return;
            }
            if (tension >= 70f && warned < 70)
            {
                warned = 70;
                Ask("tension", Text("CC_Camp_TensionHighTitle"), Text("CC_Camp_TensionHigh") + TookLine());
            }
            else if (tension >= 40f && warned < 40)
            {
                warned = 40;
                Ask("tension", Text("CC_Camp_TensionTitle"), Text("CC_Camp_Tension") + TookLine());
            }
        }

        /// <summary>
        /// Their people think less of the colony (asked to go, or a stay gone sour), but never so much that this alone
        /// makes them enemies: only driving them off, or harming or arresting one of them, can do that. The game's message
        /// names <paramref name="reason"/> (World/GoodwillWhy.cs).
        /// </summary>
        public void LoseGoodwill(int amount, HistoryEventDef reason)
        {
            if (faction == null || faction.IsPlayer || amount <= 0 || Hostile) return;
            try
            {
                // A people turns hostile at -75 goodwill (the game's own line); stop short of it.
                while (amount > 0 && faction.PlayerGoodwill + faction.CalculateAdjustedGoodwillChange(Faction.OfPlayer, -amount) <= -75) amount--;
                if (amount > 0) faction.TryAffectGoodwillWith(Faction.OfPlayer, -amount, true, false, reason);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp goodwill", e);
            }
        }

        /// <summary>What they've taken so far, for the letters.</summary>
        public string TookLine()
        {
            if (treesFelled == 0 && animalsHunted == 0) return "";
            return "\n\n" + "CC_Camp_Took".Translate(treesFelled, animalsHunted).Resolve();
        }

        // ---------------- Save ----------------

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                // Only what can still be found again after loading.
                members.RemoveAll(p => p == null || p.Discarded);
                willing.RemoveAll(p => p == null || p.Discarded || p.Dead);
                joined.RemoveAll(p => p == null || p.Discarded);
                arrested.RemoveAll(p => p == null || p.Discarded);
                prey.RemoveAll(p => p == null || p.Discarded || p.Dead);
                kills.RemoveAll(p => p == null || p.Discarded || p.Corpse == null || p.Corpse.Destroyed);
                trees.RemoveAll(t => t == null || t.Destroyed);
                if (leader != null && leader.Discarded) leader = null;
                if (trader != null && (trader.Discarded || trader.Dead)) trader = null;
                foreach (var k in warmth.Keys.Where(k => k == null || k.Discarded || k.Dead).ToList()) warmth.Remove(k);
                // A group that ended, or a map that was abandoned, since the last check (the books close within seconds):
                // saved as gone, not as a reference the game can't find again on loading.
                if (lord != null && !LordAlive) lord = null;
                if (map != null && !Find.Maps.Contains(map)) map = null;
            }
            Scribe_Values.Look(ref id, "id");
            CouncilScribe.LookDef(ref kind, "kind");
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref faction, "faction");
            Scribe_References.Look(ref lord, "lord");
            Scribe_Collections.Look(ref members, "members", LookMode.Reference);
            Scribe_References.Look(ref leader, "leader");
            Scribe_References.Look(ref trader, "trader");
            Scribe_Values.Look(ref center, "center", IntVec3.Invalid);
            Scribe_Values.Look(ref stash, "stash", IntVec3.Invalid);
            Scribe_Values.Look(ref share, "share", IntVec3.Invalid);
            Scribe_Values.Look(ref colonyCenter, "colonyCenter", IntVec3.Invalid);
            Scribe_Values.Look(ref place, "place");
            Scribe_Collections.Look(ref plans, "plans", LookMode.Deep);
            Scribe_Values.Look(ref phase, "phase");
            Scribe_Values.Look(ref startTick, "startTick");
            Scribe_Values.Look(ref arrivedTick, "arrivedTick", -1);
            Scribe_Values.Look(ref stayTicks, "stayTicks");
            Scribe_Values.Look(ref untilTick, "untilTick", int.MaxValue);
            Scribe_Values.Look(ref buildDeadline, "buildDeadline", -1);
            Scribe_Values.Look(ref builtTick, "builtTick", -1);
            Scribe_Values.Look(ref leftTick, "leftTick", -1);
            Scribe_Values.Look(ref tension, "tension");
            Scribe_Values.Look(ref warned, "warned");
            Scribe_Values.Look(ref provisions, "provisions");
            Scribe_Values.Look(ref termFee, "termFee");
            Scribe_Values.Look(ref termShare, "termShare");
            Scribe_Values.Look(ref termBoundary, "termBoundary");
            Scribe_Values.Look(ref termLimit, "termLimit");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref nextFeeTick, "nextFeeTick", -1);
            Scribe_Values.Look(ref bendBoundary, "bendBoundary");
            Scribe_Values.Look(ref skipShare, "skipShare");
            Scribe_Values.Look(ref feeLate, "feeLate");
            Scribe_Values.Look(ref asked, "asked");
            Scribe_Values.Look(ref refusals, "refusals");
            Scribe_Values.Look(ref extendAsked, "extendAsked");
            Scribe_Values.Look(ref extended, "extended");
            Scribe_Values.Look(ref treesFelled, "treesFelled");
            Scribe_Values.Look(ref animalsHunted, "animalsHunted");
            Scribe_Values.Look(ref tradeDays, "tradeDays");
            Scribe_Values.Look(ref gifts, "gifts");
            Scribe_Values.Look(ref helps, "helps");
            Scribe_Values.Look(ref surveys, "surveys");
            Scribe_Values.Look(ref timesTaken, "timesTaken");
            Scribe_Values.Look(ref dayKey, "dayKey", -1);
            Scribe_Values.Look(ref dayHunts, "dayHunts");
            Scribe_Values.Look(ref dayChops, "dayChops");
            Scribe_Values.Look(ref huntsToday, "huntsToday");
            Scribe_Values.Look(ref chopsToday, "chopsToday");
            Scribe_Values.Look(ref eventHour, "eventHour", 12);
            Scribe_Values.Look(ref lastEventDay, "lastEventDay", -1);
            Scribe_Values.Look(ref lastCookDay, "lastCookDay", -1);
            Scribe_Values.Look(ref lastTradeDay, "lastTradeDay", -1);
            Scribe_Values.Look(ref lastJoinAskTick, "lastJoinAskTick", -999999);
            Scribe_Values.Look(ref traderSilver, "traderSilver", -1);
            Scribe_Values.Look(ref stuckHours, "stuckHours");
            Scribe_Collections.Look(ref warmth, "warmth", LookMode.Reference, LookMode.Value, ref warmthKeys, ref warmthValues);
            Scribe_Collections.Look(ref willing, "willing", LookMode.Reference);
            Scribe_Collections.Look(ref joined, "joined", LookMode.Reference);
            Scribe_Collections.Look(ref arrested, "arrested", LookMode.Reference);
            Scribe_Collections.Look(ref prey, "prey", LookMode.Reference);
            Scribe_Collections.Look(ref kills, "kills", LookMode.Reference);
            Scribe_Collections.Look(ref trees, "trees", LookMode.Reference);
            Scribe_Collections.Look(ref felled, "felled", LookMode.Value);
            Scribe_Collections.Look(ref felledTicks, "felledTicks", LookMode.Value);
            Scribe_Collections.Look(ref owned, "owned", LookMode.Value);
            Scribe_Values.Look(ref ending, "ending");
            Scribe_Values.Look(ref told, "told");
            Scribe_Collections.Look(ref asksMade, "asksMade", LookMode.Value);
            // Their animals, goods put out, farewell walk and mending (CampLook.cs).
            ExposeLook();
            // Their requests and errands into the colony (CampRequests.cs).
            ExposeRequests();
            // What they're bringing over for the colony by hand (CampCarry.cs).
            ExposeCarries();
            // The dead mourners carry home (CampDead.cs).
            ExposeDead();
            // A child of theirs lost out on the land (CampLost.cs).
            ExposeLost();
            // The stay's beats, a camp come back, a war party's enemy (CampStory.cs).
            ExposeStory();
            // Neighbours settled for good (Holding.cs), and the load they sent down the road for the colony (RoadPost.cs).
            ExposeHolding();
            ExposeRoadPost();
            // Their trips to the colony's market stalls (CampMarket.cs).
            ExposeMarket();
            // The land kinds' work: the catch, the ruins stripped, the harvest, the hull, the watch (CampKindsLand.cs).
            ExposeLand();
            // What brought travellers, and what they told and did of it (CampSeekers.cs).
            ExposeSeek();
            // A quarrel come to blows (Harm/CampBrawls.cs).
            ExposeBrawl();
            // The day's newer work and the packing up (CampDay.cs, CampPack.cs).
            ExposeDay();
            // What they add over their stay (CampGrow.cs).
            ExposeGrow();
            // What they brought to build with, to go back in their packs (CampStore.cs).
            ExposeStore();
            // The old site they hold, a band fated to come against them, a second party for the site (CampRaid.cs).
            ExposeCrowd();
            // Their stand against a beast at their fire (CampHarm.cs).
            ExposeHarm();
            // What the camp keeps in mind: the grove told of, the animals tamed, the places seen (CampMind.cs).
            ExposeMind();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                asksMade ??= new List<string>();
                members ??= new List<Pawn>();
                plans ??= new List<CampPlan>();
                willing ??= new List<Pawn>();
                joined ??= new List<Pawn>();
                arrested ??= new List<Pawn>();
                prey ??= new List<Pawn>();
                kills ??= new List<Pawn>();
                trees ??= new List<Thing>();
                felled ??= new List<IntVec3>();
                felledTicks ??= new List<int>();
                owned ??= new List<int>();
                warmth ??= new Dictionary<Pawn, int>();
                if (warmth.Keys.Any(k => k == null)) warmth = warmth.Where(kv => kv.Key != null).ToDictionary(kv => kv.Key, kv => kv.Value);
                members.RemoveAll(p => p == null);
                willing.RemoveAll(p => p == null);
                joined.RemoveAll(p => p == null);
                arrested.RemoveAll(p => p == null);
                prey.RemoveAll(p => p == null);
                kills.RemoveAll(p => p == null);
                trees.RemoveAll(t => t == null);
                plans.RemoveAll(p => p == null || p.def == null);
                while (felledTicks.Count < felled.Count) felledTicks.Add(Now);
                ownedSet = null;
            }
        }
    }
}
