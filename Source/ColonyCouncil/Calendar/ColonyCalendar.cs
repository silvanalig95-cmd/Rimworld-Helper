using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A colony's calendar: the days that matter to this colony, and what happens when one comes round. One per colony
    /// (each settlement has its own founding day, its own days, and keeps them at its own home), kept in the calendars'
    /// book (<see cref="CalendarTracker"/>), which saves them and runs each hour. Days are written down from the colony's
    /// history as it happens (the founding, the first good
    /// harvest, the first snow, a battle it remembers, the death of someone loved, a wedding, the arrival of one of its
    /// first members, a long-serving colonist's birthday, and in CalendarWatch.cs the first child born here, the walls
    /// going up, a caravan home safe, a new crop's first harvest, the first trade and a great hunt), the council's customs
    /// go on it when the colony keeps them (CalendarCustoms.cs: the festive year), and the player can name days of their
    /// own. Once an hour it
    /// looks at the date; a day that is due comes round with a letter or a message, a feast, games, a rest day or a quiet
    /// hour, journal lines and talk, and a day kept three years running becomes a tradition (CalendarKeeping.cs). With
    /// the "colony calendar" setting off, days are still written down but nothing happens when they come round.
    /// An older save gets its calendar filled in from the chronicle, the dead and the nemeses on the first day it runs;
    /// a save from before there was one calendar per colony gives its calendar to the seat.
    /// </summary>
    public partial class ColonyCalendar : IExposable, IColonyEntry
    {
        // ---------------- Saved ----------------

        /// <summary>The colony's key (<see cref="Homes.KeyOf"/>), or none while it has no home (an old save's, not yet placed; or carried).</summary>
        public int home = HomesMath.None;
        /// <summary>When its home stopped being ours; -1 while it is.</summary>
        public int lostAt = ColonyStateMath.NotLost;

        public int Home
        {
            get => home;
            set => home = value;
        }

        public int LostAt
        {
            get => lostAt;
            set => lostAt = value;
        }

        public List<CalendarDay> days = new List<CalendarDay>();
        private bool initialized;
        private int nextNamedId = 1;
        /// <summary>The local date last seen (a new date runs the daily look).</summary>
        private int seenDay = -1;
        private int seenYear = -99999;
        /// <summary>The first good harvest: seen yet, and each colonist's harvest count and the raw food in store yesterday.</summary>
        private bool harvestSeen;
        private Dictionary<string, int> harvested = new Dictionary<string, int>();
        private int rawFoodYesterday = -1;
        /// <summary>Snow: seen at all, last seen, when the first snow last came round, and a first snow waiting to come round.</summary>
        private bool snowSeen;
        private int lastSnowTick = -9999999;
        private int lastSnowMarkTick = -9999999;
        private int snowPendingTick = -1;
        /// <summary>Nemeses brought down up to this tick are on the calendar (or were weighed for it).</summary>
        private int nemesisSeenTick = -1;
        /// <summary>Nemeses' first returns up to this tick are on the calendar (or were weighed for it).</summary>
        private int nemesisReturnSeenTick = -1;
        /// <summary>The founding day is the founding event's to keep; until this tick the calendar watches for it.</summary>
        private int foundingWaitUntil = -1;
        private int foundingWaitYear = -99999;
        /// <summary>A rest day: each colonist's work hours turned to recreation ("hour=TimeAssignmentDef;..."), and its date.</summary>
        private Dictionary<string, string> restHours = new Dictionary<string, string>();
        /// <summary>Days the player took off the calendar: not written down again (a birthday, an arrival).</summary>
        private HashSet<string> forgotten = new HashSet<string>();
        private int restDate = -1;
        /// <summary>Today's kept day, which people talk about, and how many more conversations it has in it.</summary>
        private string talkDayId;
        private int talkDate = -1;
        private int talksLeft;
        private int eveTalkDate = -1;

        private List<string> tmpKeys1, tmpKeys2;
        private List<int> tmpInts;
        private List<string> tmpStrings;

        // ---------------- Which colony ----------------

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        /// <summary>Days come round with their letters, gatherings and moods (else they're only written down).</summary>
        public static bool On => S != null && S.colonyCalendar;

        /// <summary>A home's calendar (the seat's for a map that isn't a home), made when it first needs one. Null without a game.</summary>
        public static ColonyCalendar For(Map map) => CalendarTracker.Instance?.Colony(map);

        /// <summary>The calendar of the colony someone belongs to (<see cref="Homes.Of"/>).</summary>
        public static ColonyCalendar Of(Pawn p)
        {
            var homes = Homes.All;
            // One home (most games): everyone's is that one, without asking whose they are.
            return For(homes.Count == 1 ? homes[0] : p == null ? null : Homes.Of(p));
        }

        /// <summary>The seat's calendar (<see cref="Homes.Seat"/>): for what the colony as a whole keeps.</summary>
        public static ColonyCalendar Seat => For(Homes.Seat);

        /// <summary>
        /// The calendar a day's letter is about: its colony's while that's still a home; an older letter (no colony), the
        /// seat's. A letter of a home no longer ours is that colony's own calendar while the book keeps it (it keeps nothing
        /// with no home), else none: never the seat's, whose day of the same name never came round.
        /// </summary>
        public static ColonyCalendar ForLetter(ChoiceLetter_CalendarDay letter)
        {
            if (letter == null) return null;
            if (letter.home == HomesMath.None) return Seat;
            var map = Homes.MapOf(letter.home);
            if (map != null) return For(map);
            var book = CalendarTracker.Instance;
            return book == null ? null : ColonyBook.ByKey(book.colonies, letter.home);
        }

        /// <summary>The calendar of the colony in view (the map on screen when it's a home, else the seat), for the pages.</summary>
        public static ColonyCalendar InView => For(Find.CurrentMap);

        /// <summary>Each home's calendar, in the order the homes were founded. A new list each time.</summary>
        public static List<ColonyCalendar> All()
        {
            var list = new List<ColonyCalendar>();
            var book = CalendarTracker.Instance;
            if (book == null) return list;
            foreach (var m in Homes.All)
            {
                var c = book.Colony(m);
                if (c != null && !list.Contains(c)) list.Add(c);
            }
            return list;
        }

        /// <summary>The colony's home while it's ours; null while it has none.</summary>
        public Map Map => home == HomesMath.None ? null : Homes.MapOf(home);

        /// <summary>The colony's home on the ground, where its days are kept; null in space (as HappeningTracker.HomeMap is for the seat).</summary>
        public Map HomeMap
        {
            get
            {
                var m = Map;
                return MapFacts.InVacuum(m) ? null : m;
            }
        }

        /// <summary>Someone of this colony (<see cref="Homes.Of"/>); with one colony, everyone.</summary>
        public bool Belongs(Pawn p)
        {
            if (p == null) return false;
            var homes = Homes.All;
            return homes.Count == 1 ? Map == homes[0] : Homes.Of(p) == Map;
        }

        /// <summary>One of this colony's own people, alive, with an inner life (<see cref="Ours"/>, and of this colony).</summary>
        private bool Mine(Pawn p) => Ours(p) && Belongs(p);

        /// <summary>
        /// A new calendar for a colony. The game's first fills itself in from what the colony lived through before (an
        /// older save, on its first day); a colony founded later starts from its own founding day.
        /// </summary>
        internal static ColonyCalendar Made(bool first) => new ColonyCalendar { initialized = !first };

        public void ExposeData()
        {
            Scribe_Values.Look(ref home, "home", HomesMath.None);
            Scribe_Values.Look(ref lostAt, "lostAt", ColonyStateMath.NotLost);
            Scribe_Collections.Look(ref days, "days", LookMode.Deep);
            Scribe_Values.Look(ref initialized, "initialized");
            Scribe_Values.Look(ref nextNamedId, "nextNamedId", 1);
            Scribe_Values.Look(ref seenDay, "seenDay", -1);
            Scribe_Values.Look(ref seenYear, "seenYear", -99999);
            Scribe_Values.Look(ref harvestSeen, "harvestSeen");
            Scribe_Collections.Look(ref harvested, "harvested", LookMode.Value, LookMode.Value, ref tmpKeys1, ref tmpInts);
            Scribe_Values.Look(ref rawFoodYesterday, "rawFoodYesterday", -1);
            Scribe_Values.Look(ref snowSeen, "snowSeen");
            Scribe_Values.Look(ref lastSnowTick, "lastSnowTick", -9999999);
            Scribe_Values.Look(ref lastSnowMarkTick, "lastSnowMarkTick", -9999999);
            Scribe_Values.Look(ref snowPendingTick, "snowPendingTick", -1);
            Scribe_Values.Look(ref nemesisSeenTick, "nemesisSeenTick", -1);
            Scribe_Values.Look(ref nemesisReturnSeenTick, "nemesisReturnSeenTick", -1);
            Scribe_Values.Look(ref foundingWaitUntil, "foundingWaitUntil", -1);
            Scribe_Values.Look(ref foundingWaitYear, "foundingWaitYear", -99999);
            Scribe_Collections.Look(ref restHours, "restHours", LookMode.Value, LookMode.Value, ref tmpKeys2, ref tmpStrings);
            Scribe_Values.Look(ref restDate, "restDate", -1);
            Scribe_Collections.Look(ref forgotten, "forgotten", LookMode.Value);
            Scribe_Values.Look(ref talkDayId, "talkDayId");
            Scribe_Values.Look(ref talkDate, "talkDate", -1);
            Scribe_Values.Look(ref talksLeft, "talksLeft");
            Scribe_Values.Look(ref eveTalkDate, "eveTalkDate", -1);
            ExposeWatch();
            ExposeRite();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (days == null) days = new List<CalendarDay>();
                // A day whose kind or way a later version no longer knows, or that lost its id, is let go quietly.
                days.RemoveAll(d => d == null || d.id.NullOrEmpty() || !Enum.IsDefined(typeof(CalendarKind), d.kind) || !Enum.IsDefined(typeof(DayWay), d.way));
                foreach (var d in days)
                {
                    d.day = CalendarMath.Wrap(d.day);
                    if (d.label.NullOrEmpty()) d.label = DefaultLabel(d);
                }
                if (harvested == null) harvested = new Dictionary<string, int>();
                if (restHours == null) restHours = new Dictionary<string, string>();
                if (forgotten == null) forgotten = new HashSet<string>();
            }
        }

        private static void Safe(string context, Action a)
        {
            try
            {
                a();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce(context, e);
            }
        }

        // ---------------- Dates ----------------

        private static float Longitude(Map map) => map != null ? Find.WorldGrid.LongLatOf(map.Tile).x : 0f;

        /// <summary>The day of the year (0 to 59) a game tick fell on, at the home map.</summary>
        public static int DayOf(int gameTick, Map map) => GenDate.DayOfYear(GenDate.TickGameToAbs(gameTick), Longitude(map));

        public static int YearOf(int gameTick, Map map) => GenDate.Year(GenDate.TickGameToAbs(gameTick), Longitude(map));

        /// <summary>A date to show: "5th of Aprimay".</summary>
        public static string DateText(int day, Map map = null)
        {
            map = map ?? HappeningTracker.HomeMap();
            if (map == null || Find.TickManager == null)
            {
                CalendarMath.Split(day, out int q, out int d);
                return d + " / " + (q + 1);
            }
            int today = GenLocalDate.DayOfYear(map);
            long abs = Find.TickManager.TicksAbs + (long)(CalendarMath.Wrap(day) - today) * GenDate.TicksPerDay;
            return GenDate.QuadrumDateStringAt(abs, Longitude(map));
        }

        /// <summary>Today's date as a single number, for "has this happened today".</summary>
        private static int DateKey(Map map) => GenLocalDate.Year(map) * CalendarMath.DaysPerYear + GenLocalDate.DayOfYear(map);

        // ---------------- The hour ----------------

        /// <summary>Once an hour (from the book): the date at this colony's home, its snow, and a day that comes round there.</summary>
        internal void Hourly()
        {
            var map = HomeMap;
            if (map == null) return;
            int now = Find.TickManager.TicksGame;
            Safe("calendar snow", () => WatchSnow(map, now));
            int today = GenLocalDate.DayOfYear(map);
            int year = GenLocalDate.Year(map);
            if (today != seenDay || year != seenYear)
            {
                seenDay = today;
                seenYear = year;
                // Yesterday's rest day is over: work hours go back to work (also with the calendar off).
                if (restDate >= 0) Safe("calendar rest day", RestoreRest);
                Safe("calendar daily", () => Daily(map, today, year));
            }
            if (!On) return;
            int hour = GenLocalDate.HourOfDay(map);
            Safe("calendar talk", () => Talk(map, hour, today, year));
            if (foundingWaitUntil >= 0) Safe("calendar founding", () => WatchFoundingEvent(map, now));
            // The rite the council chose to keep a day with, held or not (CalendarKeeping.cs).
            if (riteDayId != null) Safe("calendar rite", () => WatchRite(map, now));
            if (hour < 9 || hour > 20) return;
            // A day's letter still waiting holds back this colony's days (one of another colony's doesn't).
            if (LetterWaiting(map)) return;
            // A custom whose day has come is asked as the council's question (CalendarCustoms.cs), once nothing hostile is about.
            bool asked = false;
            if (!MapFacts.ThreatOn(map)) Safe("calendar custom", () => asked = AskCustoms(map, today, year));
            if (asked) return;
            var due = NextDue(today, year, now, out int occurrence);
            if (due == null) return;
            // A fight on the home map: the day waits (until the grace day runs out).
            if (MapFacts.ThreatOn(map)) return;
            Safe("calendar day", () => ComeRound(due, occurrence, map));
        }

        /// <summary>
        /// The first-snow day is waiting to come round: a winter's first snow fell within the day and its day hasn't come this
        /// year (with the calendar on). The first snow's event waits for it (Happenings/Workers_Setting.cs, FirstSnowMayTell).
        /// </summary>
        public bool SnowDayDue(int now, int year) =>
            On && snowPendingTick >= 0 && now - snowPendingTick <= GenDate.TicksPerDay && Get("snow") is CalendarDay d && d.lastYear < year;

        /// <summary>The most meaningful day that is due now, if any.</summary>
        private CalendarDay NextDue(int today, int year, int now, out int occurrence)
        {
            occurrence = year;
            CalendarDay best = null;
            int bestOccurrence = year;
            foreach (var d in days)
            {
                int occ;
                // A custom comes as its question (AskCustoms), not with the calendar's own letter.
                if (d.Custom) continue;
                if (d.kind == CalendarKind.FirstSnow)
                {
                    // The first snow comes with the snow, not on a date.
                    if (snowPendingTick < 0 || now - snowPendingTick > GenDate.TicksPerDay || d.lastYear >= year) continue;
                    occ = year;
                }
                else if (!CalendarMath.Due(today, year, d.day, d.lastYear, out occ)) continue;
                if (best == null || d.Standing > best.Standing)
                {
                    best = d;
                    bestOccurrence = occ;
                }
            }
            occurrence = bestOccurrence;
            return best;
        }

        // ---------------- The day ----------------

        private void Daily(Map map, int today, int year)
        {
            if (!initialized)
            {
                initialized = true;
                Safe("calendar backfill", () => Backfill(map, today, year));
            }
            EnsureFounding(map, today, year);
            var known = Known();
            Safe("calendar people", () => ScanPeople(map, known, today, year));
            Safe("calendar harvest", () => WatchHarvest(map, known, today, year));
            Safe("calendar nemeses", () => WatchNemeses(map, known, today, year));
            WatchMore(map, known, today, year);
            Prune(known);
            MarkMissed(today, year);
            if (snowPendingTick >= 0 && Find.TickManager.TicksGame - snowPendingTick > GenDate.TicksPerDay) snowPendingTick = -1;
        }

        /// <summary>Days that went by without coming round (a fight, the calendar off, nobody home): their year is spent.</summary>
        private void MarkMissed(int today, int year)
        {
            foreach (var d in days)
            {
                if (d.kind == CalendarKind.FirstSnow) continue;
                if (d.Custom)
                {
                    MarkCustomMissed(d, today, year);
                    continue;
                }
                if (CalendarMath.DaysSince(today, d.day) != CalendarMath.GraceDays + 1) continue;
                int occ = CalendarMath.LastOccurrence(today, year, d.day);
                if (d.lastYear >= occ) continue;
                d.lastYear = occ;
                if (On && !d.Personal)
                    Tell.Minor(NewsKind.Colony, Importance.Notable, HomeMap, "CC_Cal_Missed".Translate(d.label.CapitalizeFirst()).Resolve(), null, MessageTypeDefOf.NeutralEvent);
            }
        }

        // ---------------- Who is who ----------------

        /// <summary>
        /// Everyone the game knows, alive or dead, by ThingID (once a day): the calendar keeps people by id, and this is
        /// how it finds them again.
        /// </summary>
        private static Dictionary<string, Pawn> Known()
        {
            var map = new Dictionary<string, Pawn>();
            void Add(Pawn p)
            {
                if (p != null && !p.Discarded && p.RaceProps != null && p.RaceProps.Humanlike) map[p.ThingID] = p;
            }
            foreach (var p in PawnsFinder.All_AliveOrDead.ToList()) Add(p);
            foreach (var p in People.OffMapColonists()) Add(p);
            // The dead in graves and sarcophagi, and corpses lying on the colony's maps.
            foreach (var m in Find.Maps)
            {
                if (!m.IsPlayerHome) continue;
                foreach (var t in m.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
                    if (t is Corpse c) Add(c.InnerPawn);
                foreach (var b in m.listerBuildings.allBuildingsColonist)
                    if (b is Building_Grave g && g.Corpse != null) Add(g.Corpse.InnerPawn);
            }
            return map;
        }

        /// <summary>One of the colony's own people, alive, with an inner life (not a slave, prisoner or lodger, nor one who never came).</summary>
        public static bool Ours(Pawn p) => People.StillOurs(p) && People.HasInnerLife(p) && !p.IsSlave && !p.IsQuestLodger() && !NeverCame(p);

        /// <summary>
        /// One of the colony's faction who never spent an hour with it: those left behind when the colony set out (the game
        /// keeps the starting people not chosen as the player's own, in the world), off every map and caravan with nothing on
        /// their record of time as a colonist. Never "away" from a home they never had (no homecoming, no day kept for them).
        /// </summary>
        public static bool NeverCame(Pawn p) =>
            p != null && !p.Spawned && RimWorld.Planet.CaravanUtility.GetCaravan(p) == null && !(p.ParentHolder is Building)
            && CalendarMath.NeverWithColony(p.records?.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0f);

        /// <summary>The colony's people at home on this map, who can take part in a day.</summary>
        public static List<Pawn> AtHome(Map map) =>
            map == null
                ? new List<Pawn>()
                : map.mapPawns.FreeColonistsSpawned.Where(p => People.HasInnerLife(p) && !p.IsQuestLodger() && !p.DevelopmentalStage.Baby()).ToList();

        private static Pawn Living(string id, Dictionary<string, Pawn> known) =>
            id != null && known != null && known.TryGetValue(id, out var p) && !p.Dead && Ours(p) ? p : null;

        private static float YearsWithUs(Pawn p) => (p?.records?.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0f) / GenDate.TicksPerYear;

        // ---------------- The calendar itself ----------------

        public CalendarDay Get(string id) => id == null ? null : days.FirstOrDefault(d => d.id == id);

        public IEnumerable<CalendarDay> Traditions => days.Where(d => d.tradition);

        /// <summary>A colony's calendar's traditions (the seat's for a map that isn't a home), for the founding day's letter and the like.</summary>
        public static IEnumerable<string> TraditionLabels(Map map) => For(map)?.Traditions.Select(d => d.label).Where(l => !l.NullOrEmpty()) ?? Enumerable.Empty<string>();

        /// <summary>How many days of a kind the calendar keeps at most.</summary>
        private static int KindLimit(CalendarKind k)
        {
            switch (k)
            {
                case CalendarKind.Battle: return 3;
                case CalendarKind.Death: return 4;
                case CalendarKind.Wedding: return 3;
                case CalendarKind.Arrival: return 3;
                case CalendarKind.Birthday: return 4;
                case CalendarKind.NewCrop: return 2;
                case CalendarKind.GreatHunt: return 2;
                case CalendarKind.Companion: return 3;
                case CalendarKind.CampGift: return 2;
                case CalendarKind.Situation: return 3;
                case CalendarKind.FaithDay: return 3;
                case CalendarKind.Rescue: return 2;
                case CalendarKind.Ambition: return AmbitionDayMath.KindLimit;
                case CalendarKind.Parting: return 3;
                case CalendarKind.GodFestival: return WorshipMath.MaxFestivals;
                default: return 1;
            }
        }

        /// <summary>
        /// Writes a day down, if it means enough: a full calendar (or a kind with all its places taken) lets its least
        /// meaningful day go for a more meaningful one. Traditions, the founding day and the player's days never make way.
        /// Returns the day as it is on the calendar, or null.
        /// </summary>
        public CalendarDay TryAdd(CalendarDay d, bool announce)
        {
            if (d == null || d.id.NullOrEmpty()) return null;
            var existing = Get(d.id);
            if (existing != null) return existing;
            if (forgotten.Contains(d.id)) return null;
            if (d.label.NullOrEmpty()) d.label = DefaultLabel(d);
            if (d.Auto)
            {
                var same = days.Where(x => x.Auto && x.kind == d.kind).ToList();
                int drop = CalendarMath.MakeRoom(same.Select(x => x.Standing).ToList(), same.Select(x => x.Fixed).ToList(), d.weight, KindLimit(d.kind));
                if (drop == -2) return null;
                if (drop >= 0) days.Remove(same[drop]);
                var autos = days.Where(x => x.Auto).ToList();
                drop = CalendarMath.MakeRoom(autos.Select(x => x.Standing).ToList(), autos.Select(x => x.Fixed).ToList(), d.weight, CalendarMath.MaxAutoDays);
                if (drop == -2) return null;
                if (drop >= 0) days.Remove(autos[drop]);
            }
            days.Add(d);
            if (announce && On && !d.Personal)
                Tell.Minor(NewsKind.Colony, Importance.Flavor, HomeMap, "CC_Cal_NewDay".Translate(d.label, DateText(d.day, HomeMap)).Resolve(), null, MessageTypeDefOf.NeutralEvent);
            return d;
        }

        /// <summary>The player takes a day off the calendar; one the colony wrote down isn't written down again.</summary>
        public void Remove(CalendarDay d)
        {
            if (d == null) return;
            days.Remove(d);
            // A custom taken off comes back the next time the council keeps it.
            if (d.Auto) forgotten.Add(d.id);
        }

        /// <summary>The name a day gets when it's written down.</summary>
        public static string DefaultLabel(CalendarDay d)
        {
            switch (d.kind)
            {
                case CalendarKind.Founding: return "CC_Cal_Name_Founding".Translate();
                case CalendarKind.Parting: return "CC_Cal_Name_Parting".Translate((d.subject ?? "?").Named("PLACE")).Resolve();
                case CalendarKind.Harvest: return "CC_Cal_Name_Harvest".Translate();
                case CalendarKind.FirstSnow: return "CC_Cal_Name_FirstSnow".Translate();
                case CalendarKind.Battle:
                    if (d.id != null && d.id.StartsWith("nemesis|")) return "CC_Cal_Name_Nemesis".Translate(d.enemy ?? "?");
                    if (d.id != null && d.id.StartsWith("return|")) return "CC_Cal_Name_NemesisReturn".Translate(d.enemy ?? "?");
                    return (d.fallen.Count > 0 ? "CC_Cal_Name_BattleCostly" : "CC_Cal_Name_Battle").Translate(d.enemy ?? "?");
                case CalendarKind.Death: return "CC_Cal_Name_Death".Translate(d.pawnName ?? "?");
                case CalendarKind.Wedding: return "CC_Cal_Name_Wedding".Translate(d.pawnName ?? "?", d.otherName ?? "?");
                case CalendarKind.Arrival: return "CC_Cal_Name_Arrival".Translate(d.pawnName ?? "?");
                case CalendarKind.Birthday: return "CC_Cal_Name_Birthday".Translate(d.pawnName ?? "?");
                case CalendarKind.FirstChild: return "CC_Cal_Name_FirstChild".Translate(d.pawnName ?? "?");
                case CalendarKind.Walls: return "CC_Cal_Name_Walls".Translate();
                case CalendarKind.Homecoming: return "CC_Cal_Name_Homecoming".Translate();
                case CalendarKind.NewCrop: return "CC_Cal_Name_NewCrop".Translate(d.subject ?? "?");
                case CalendarKind.FirstTrade: return "CC_Cal_Name_FirstTrade".Translate();
                case CalendarKind.GreatHunt: return "CC_Cal_Name_GreatHunt".Translate();
                case CalendarKind.Foal: return "CC_Cal_Name_Foal".Translate(d.subject ?? "?");
                case CalendarKind.Companion: return "CC_Cal_Name_Companion".Translate(d.pawnName ?? "?");
                case CalendarKind.CampGift: return "CC_Cal_Name_CampGift".Translate(d.enemy ?? "?");
                case CalendarKind.Situation: return "CC_Cal_Name_Situation".Translate(d.subject ?? "?");
                case CalendarKind.FaithDay: return d.otherName.NullOrEmpty() ? "CC_Cal_Name_FaithDay".Translate(d.subject ?? "?").ToString() : d.otherName;
                case CalendarKind.Rescue: return "CC_Cal_Name_Rescue".Translate(d.pawnName ?? "?");
                case CalendarKind.Ambition: return "CC_Cal_Name_Ambition".Translate((d.subject ?? "?").Named("AMBITION")).Resolve();
                case CalendarKind.GodFestival: return GodOfDay(d) is God g ? Festivals.Name(g) : "CC_Cal_Name_Holiday".Translate().ToString();
                case CalendarKind.Custom:
                    var def = d.CustomDef;
                    return def == null ? d.about ?? "?" : def.traditionLabel.NullOrEmpty() ? def.label : def.traditionLabel;
                default: return "CC_Cal_Name_Holiday".Translate();
            }
        }

        /// <summary>How a kind of day is kept unless the player says otherwise.</summary>
        public static DayWay DefaultWay(CalendarKind kind, bool fallen = false)
        {
            switch (kind)
            {
                case CalendarKind.FirstSnow: return DayWay.Games;
                case CalendarKind.Battle: return fallen ? DayWay.Remembrance : DayWay.Feast;
                case CalendarKind.Death: return DayWay.Remembrance;
                case CalendarKind.Parting: return DayWay.Remembrance;
                case CalendarKind.Arrival:
                case CalendarKind.Birthday: return DayWay.Personal;
                case CalendarKind.FirstChild:
                case CalendarKind.FirstTrade: return DayWay.Gifts;
                case CalendarKind.Walls: return DayWay.Bonfire;
                case CalendarKind.GreatHunt: return DayWay.Hunt;
                case CalendarKind.Companion: return DayWay.Remembrance;
                case CalendarKind.CampGift: return DayWay.Walk;
                case CalendarKind.Ambition: return DayWay.Walk;
                case CalendarKind.FaithDay: return DayWay.Faith;
                case CalendarKind.Custom: return DayWay.Custom;
                default: return DayWay.Feast;
            }
        }

        /// <summary>How this day is kept unless the player says otherwise (a world event's day, by what it was).</summary>
        public static DayWay DefaultWayOf(CalendarDay d) =>
            d.kind == CalendarKind.Situation ? SituationWay(d.about)
            // An ambition's day is walked out to what was built; with nothing built to walk to, a supper.
            : d.kind == CalendarKind.Ambition && d.things.Count == 0 ? DayWay.Feast
            : DefaultWay(d.kind, d.fallen.Count > 0);

        /// <summary>A day dated at a game tick: its date, its year, and whether it has come round this year already.</summary>
        private static CalendarDay Dated(CalendarDay d, int gameTick, Map map, int today, int year, bool happenedNow)
        {
            d.tick = gameTick;
            d.day = CalendarMath.Wrap(DayOf(gameTick, map));
            d.sinceYear = YearOf(gameTick, map);
            d.lastYear = happenedNow ? year : CalendarMath.InitialLastYear(today, year, d.day, false);
            return d;
        }

        private void EnsureFounding(Map map, int today, int year)
        {
            if (Get("founding") != null) return;
            var d = new CalendarDay { id = "founding", kind = CalendarKind.Founding, way = DayWay.Feast, weight = CalendarMath.FoundingWeight };
            // The colony's founding, as a game tick: the game's first tick (0) for a colony settled in its first days, else
            // the day its own settlement was made; its date where the colony stands.
            int now = Find.TickManager.TicksGame;
            d.tick = CalendarMath.FoundedTick(SettledTick(map), now);
            long abs = GenDate.TickGameToAbs(d.tick);
            d.day = CalendarMath.Wrap(GenDate.DayOfYear(abs, Longitude(map)));
            d.sinceYear = GenDate.Year(abs, Longitude(map));
            d.lastYear = now - d.tick < GenDate.TicksPerDay * 2 ? year : CalendarMath.InitialLastYear(today, year, d.day, false);
            TryAdd(d, false);
        }

        /// <summary>When the home's settlement was made (a game tick), or -1 when the game doesn't say.</summary>
        private static int SettledTick(Map map)
        {
            if (map?.Parent != null && map.Parent.creationGameTicks >= 0) return map.Parent.creationGameTicks;
            return map?.generationTick ?? -1;
        }

        /// <summary>This colony's founding, as a game tick (0, the game's start, for the colony settled first).</summary>
        private int FoundedAt => Get("founding")?.tick ?? 0;

        /// <summary>The seat's calendar keeps what is the colony's as a whole: the nemeses brought down and the world's events.</summary>
        private bool AtSeat => Map != null && Map == Homes.Seat;

        // ---------------- People: founding members and birthdays ----------------

        private void ScanPeople(Map map, Dictionary<string, Pawn> known, int today, int year)
        {
            int now = Find.TickManager.TicksGame;
            int founded = FoundedAt;
            foreach (var p in known.Values)
            {
                if (p.Dead || !Mine(p) || p.records == null) continue;
                int here = (int)p.records.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal);
                float years = here / (float)GenDate.TicksPerYear;
                int joined = now - here;
                // One of the colony's first members: came after the founding day itself, within the colony's first year,
                // and has been here a year since.
                if (years >= 1f && CalendarMath.FirstMember(joined, founded) && Get("arrival|" + p.ThingID) == null)
                {
                    var d = Dated(new CalendarDay
                    {
                        id = "arrival|" + p.ThingID, kind = CalendarKind.Arrival, way = DayWay.Personal, pawnId = p.ThingID, pawnName = p.LabelShort,
                        weight = CalendarMath.ArrivalWeight(years)
                    }, Mathf.Max(0, joined), map, today, year, false);
                    TryAdd(d, false);
                }
                // A long-serving colonist's birthday (two years with the colony, children born here too).
                if (years >= 2f && p.ageTracker != null)
                {
                    var b = Get("birthday|" + p.ThingID);
                    int bday = CalendarMath.Wrap(p.ageTracker.BirthDayOfYear);
                    if (b != null)
                    {
                        b.day = bday;
                        b.pawnName = p.LabelShort;
                        b.weight = CalendarMath.BirthdayWeight(years);
                        continue;
                    }
                    var nd = new CalendarDay
                    {
                        id = "birthday|" + p.ThingID, kind = CalendarKind.Birthday, way = DayWay.Personal, pawnId = p.ThingID, pawnName = p.LabelShort,
                        weight = CalendarMath.BirthdayWeight(years), day = bday, sinceYear = year, tick = now,
                        lastYear = CalendarMath.InitialLastYear(today, year, bday, false)
                    };
                    TryAdd(nd, false);
                }
            }
        }

        // ---------------- The first harvest ----------------

        /// <summary>
        /// Once a day: the colony's first good harvest is a day when its people brought in at least ten plants and the raw
        /// food in store rose by twenty or more (so a day of felling trees doesn't count).
        /// </summary>
        private void WatchHarvest(Map map, Dictionary<string, Pawn> known, int today, int year)
        {
            if (harvestSeen) return;
            int delta = 0;
            var seen = new HashSet<string>();
            foreach (var p in known.Values)
            {
                if (p.Dead || !Mine(p) || p.records == null) continue;
                int n = p.records.GetAsInt(RecordDefOf.PlantsHarvested);
                if (harvested.TryGetValue(p.ThingID, out int before)) delta += Mathf.Max(0, n - before);
                harvested[p.ThingID] = n;
                seen.Add(p.ThingID);
            }
            foreach (var k in harvested.Keys.Where(k => !seen.Contains(k)).ToList()) harvested.Remove(k);
            int raw = ThingCategoryDefOf.PlantFoodRaw != null ? map.resourceCounter.GetCountIn(ThingCategoryDefOf.PlantFoodRaw) : 0;
            int rawDelta = rawFoodYesterday >= 0 ? raw - rawFoodYesterday : 0;
            rawFoodYesterday = raw;
            if (GenDate.DaysPassed < 3 || delta < 10 || rawDelta < 20) return;
            AddHarvest(map, Find.TickManager.TicksGame - GenDate.TicksPerDay, today, year, true);
        }

        private void AddHarvest(Map map, int tick, int today, int year, bool now)
        {
            harvestSeen = true;
            harvested.Clear();
            if (Get("harvest") != null) return;
            var d = Dated(new CalendarDay { id = "harvest", kind = CalendarKind.Harvest, way = DayWay.Feast, weight = CalendarMath.HarvestWeight },
                Mathf.Max(0, tick), map, today, year, now);
            if (TryAdd(d, now) != null && now && On)
            {
                var grower = AtHome(map).Where(p => !p.DevelopmentalStage.Juvenile())
                    .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Plants)?.Level ?? 0).FirstOrDefault();
                if (grower != null) CouncilGameComponent.Instance?.journals.WriteTagged(grower, "Council_Journal_Cal_Harvest", new[] { "new" }, null, d.label.Named("NAME"), 0.Named("YEARS"));
            }
        }

        // ---------------- The first snow ----------------

        /// <summary>
        /// Every hour: the colony's first snow goes on the calendar, and after that the first snow of each winter (after
        /// ten days or more without, and a month since the last) brings the day round.
        /// </summary>
        private void WatchSnow(Map map, int now)
        {
            var weather = map.weatherManager;
            if (weather == null || weather.SnowRate < 0.05f || map.mapTemperature.OutdoorTemp > 2f) return;
            bool longGap = now - lastSnowTick > GenDate.TicksPerDay * 10;
            lastSnowTick = now;
            if (!snowSeen)
            {
                snowSeen = true;
                lastSnowMarkTick = now;
                int today = GenLocalDate.DayOfYear(map);
                int year = GenLocalDate.Year(map);
                var d = new CalendarDay
                {
                    id = "snow", kind = CalendarKind.FirstSnow, way = DayWay.Games, weight = CalendarMath.SnowWeight,
                    day = today, sinceYear = year, tick = now, lastYear = year
                };
                if (TryAdd(d, false) == null || !On) return;
                bool young = now < GenDate.TicksPerYear;
                Tell.Minor(NewsKind.Land, Importance.Notable, map, (young ? "CC_Cal_FirstSnowEver" : "CC_Cal_FirstSnowNoted").Translate().Resolve(), null, MessageTypeDefOf.NeutralEvent);
                WeatherBook.FirstSnowTold(map, now);
                var writer = AtHome(map).RandomElementWithFallback();
                if (writer != null)
                    CouncilGameComponent.Instance?.journals.WriteTagged(writer, "Council_Journal_Cal_FirstSnow", new[] { "new" }, null, d.label.Named("NAME"), 0.Named("YEARS"));
                return;
            }
            if (longGap && now - lastSnowMarkTick > GenDate.TicksPerDay * 30 && Get("snow") != null)
            {
                snowPendingTick = now;
                lastSnowMarkTick = now;
            }
        }

        // ---------------- Battles ----------------

        /// <summary>
        /// A fight at home is over and won (from WorldReactions.Victory): a big one, or one that cost us, is remembered, on
        /// the calendar of the colony where it was fought (<paramref name="at"/>; the seat's when it isn't known).
        /// </summary>
        public static void Notify_Victory(List<Pawn> fighters, Faction foe, int kills, List<string> fallen, Map at)
        {
            var self = For(at);
            if (self == null) return;
            try
            {
                fallen = fallen ?? new List<string>();
                if (kills < 6 && fallen.Count == 0) return;
                var map = self.HomeMap;
                if (map == null) return;
                string foeName = foe == null ? "CC_Victory_Beasts".Translate().ToString() : foe.Hidden ? foe.def.pawnsPlural : foe.Name;
                int now = Find.TickManager.TicksGame;
                var knew = (fighters ?? new List<Pawn>()).Concat(AtHome(map)).Where(p => p != null && !p.Dead).Select(p => p.ThingID).Distinct().ToList();
                self.AddBattle(map, "battle|" + now, foeName, kills, fallen, knew, now, CalendarMath.BattleWeight(kills, fallen.Count), true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar victory", e);
            }
        }

        private CalendarDay AddBattle(Map map, string id, string enemy, int kills, List<string> fallen, List<string> knew, int tick, float weight, bool now)
        {
            int today = GenLocalDate.DayOfYear(map);
            int year = GenLocalDate.Year(map);
            // A nemesis brought down (or come back) in a battle already on the calendar is the same day: the fall names it
            // before the return, and either before a plain battle.
            var same = days.FirstOrDefault(x => x.kind == CalendarKind.Battle && Mathf.Abs(x.tick - tick) < GenDate.TicksPerDay * 1.5f);
            if (same != null)
            {
                bool nemesis = id.StartsWith("nemesis|");
                bool back = id.StartsWith("return|");
                if ((nemesis && !same.id.StartsWith("nemesis|")) || (back && same.id.StartsWith("battle|")))
                {
                    // The day takes the nemesis's name, unless the player has named it themselves.
                    bool ownName = same.byPlayer || (!same.label.NullOrEmpty() && same.label != DefaultLabel(same));
                    same.id = id;
                    same.enemy = enemy;
                    if (!ownName) same.label = null;
                }
                same.weight = Mathf.Max(same.weight, weight);
                same.kills = Mathf.Max(same.kills, kills);
                foreach (var f in fallen.Where(f => !same.fallen.Contains(f))) same.fallen.Add(f);
                foreach (var k in knew.Where(k => !same.knew.Contains(k))) same.knew.Add(k);
                if (same.label.NullOrEmpty()) same.label = DefaultLabel(same);
                return same;
            }
            var d = Dated(new CalendarDay
            {
                id = id, kind = CalendarKind.Battle, way = DefaultWay(CalendarKind.Battle, fallen.Count > 0), enemy = enemy, kills = kills,
                fallen = new List<string>(fallen), knew = new List<string>(knew), weight = weight
            }, Mathf.Max(0, tick), map, today, year, now);
            return TryAdd(d, now);
        }

        /// <summary>Once a day: a nemesis brought down goes on the calendar as the day they fell.</summary>
        private void WatchNemeses(Map map, Dictionary<string, Pawn> known, int today, int year)
        {
            var comp = CouncilGameComponent.Instance;
            // The colony's nemeses are one for the game: the seat's calendar remembers them.
            if (comp?.nemeses?.all == null || !AtSeat) return;
            int now = Find.TickManager.TicksGame;
            int newest = nemesisSeenTick;
            foreach (var n in comp.nemeses.all)
            {
                if (n == null || !n.ended || n.endedTick <= nemesisSeenTick) continue;
                newest = Mathf.Max(newest, n.endedTick);
                if (n.pawn == null || !n.pawn.Dead) continue;
                var knew = known.Values.Where(p => !p.Dead && Ours(p)).Select(p => p.ThingID).ToList();
                if (n.victim != null && !knew.Contains(n.victim.ThingID)) knew.Add(n.victim.ThingID);
                AddBattle(map, "nemesis|" + n.endedTick, n.Name, 1, new List<string>(), knew, n.endedTick, CalendarMath.NemesisWeight, now - n.endedTick < GenDate.TicksPerDay * 2);
            }
            nemesisSeenTick = newest;
            // The day one first came back, once the fight is a day behind: remembered whatever became of them after.
            int newestReturn = nemesisReturnSeenTick;
            foreach (var n in comp.nemeses.all)
            {
                // 0: never back yet (or back before the calendar kept returns), not a return on the colony's first day.
                if (n == null || !n.announced || n.firstReturnTick <= 0 || n.firstReturnTick <= nemesisReturnSeenTick || now - n.firstReturnTick < GenDate.TicksPerDay) continue;
                newestReturn = Mathf.Max(newestReturn, n.firstReturnTick);
                var knew = known.Values.Where(p => !p.Dead && Ours(p)).Select(p => p.ThingID).ToList();
                if (n.victim != null && !n.victim.Dead && !knew.Contains(n.victim.ThingID)) knew.Add(n.victim.ThingID);
                AddBattle(map, "return|" + n.firstReturnTick, n.Name, 0, new List<string>(), knew, n.firstReturnTick, CalendarMath.NemesisReturnWeight,
                    now - n.firstReturnTick < GenDate.TicksPerDay * 3);
            }
            nemesisReturnSeenTick = newestReturn;
        }

        // ---------------- Deaths ----------------

        /// <summary>
        /// A colonist has died (from the vendettas' watch on losses): if the colony loved them, their day is remembered;
        /// and a wedding day of theirs becomes the one left's own, kept quietly (Social/FamilyLife.cs).
        /// </summary>
        public static void Notify_Death(Pawn dead)
        {
            if (dead == null || dead.RaceProps == null || !dead.RaceProps.Humanlike) return;
            try
            {
                // A wedding day of theirs, on whichever colony's calendar it is.
                foreach (var cal in All())
                foreach (var d in cal.days.Where(d => d.kind == CalendarKind.Wedding && !d.Personal && (d.pawnId == dead.ThingID || d.otherId == dead.ThingID)))
                    if (FindOurs(d.pawnId == dead.ThingID ? d.otherId : d.pawnId) != null) d.way = DayWay.Personal;
                // Their day is remembered by the colony they belonged to.
                var self = Of(dead);
                var map = self?.HomeMap;
                if (map == null) return;
                self.AddDeath(map, dead, Find.TickManager.TicksGame, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar death", e);
            }
        }

        /// <summary>The dead, as the living felt about them: who knew them, how many loved them, and whether family is left.</summary>
        private CalendarDay AddDeath(Map map, Pawn dead, int tick, bool now)
        {
            if (dead == null || Get("death|" + dead.ThingID) != null) return null;
            var comp = CouncilGameComponent.Instance;
            var living = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists
                .Where(o => o != dead && People.HasInnerLife(o) && !o.DevelopmentalStage.Baby() && o.relations != null && !o.IsQuestLodger() && Belongs(o)).Distinct().ToList();
            int loved = 0;
            bool close = false;
            var knew = new List<string>();
            var kinIds = new List<string>();
            foreach (var o in living)
            {
                var rels = o.GetRelations(dead).ToList();
                bool partner = rels.Any(r => r == PawnRelationDefOf.Spouse || r == PawnRelationDefOf.Lover || r == PawnRelationDefOf.Fiance);
                bool blood = rels.Any(r => r.familyByBloodRelation);
                int opinion = o.relations.OpinionOf(dead);
                float warmth = comp?.social?.Warmth(o, dead) ?? 0f;
                if (rels.Count > 0 || opinion >= 15 || warmth >= 25f) knew.Add(o.ThingID);
                // How close they were, as the colony counts it for what the dead leave (a partner, a relative by blood one part
                // among the others; CLAUDE.md, "The colony is the family"): loved, and among those closest to them.
                float closeness = FamilyLifeMath.Closeness(opinion, warmth, partner, blood);
                if (CalendarMath.Loved(closeness)) loved++;
                if (CalendarMath.Closest(closeness))
                {
                    close = true;
                    kinIds.Add(o.ThingID);
                }
            }
            float years = YearsWithUs(dead);
            // Someone loved them, or they were here a good while and known.
            if (loved == 0 && !(years >= 2f && knew.Count >= 2)) return null;
            int today = GenLocalDate.DayOfYear(map);
            int year = GenLocalDate.Year(map);
            var d = Dated(new CalendarDay
            {
                id = "death|" + dead.ThingID, kind = CalendarKind.Death, way = DayWay.Remembrance, pawnId = dead.ThingID, pawnName = dead.LabelShort,
                knew = knew, kin = kinIds, weight = CalendarMath.DeathWeight(loved, years, close)
            }, Mathf.Max(0, tick), map, today, year, now);
            return TryAdd(d, false);
        }

        // ---------------- Weddings ----------------

        /// <summary>Two people were married (from WorldReactions.Wedding): the colony's wedding days.</summary>
        public static void Notify_Wedding(Pawn a, Pawn b)
        {
            if (a == null || b == null) return;
            try
            {
                if (!(Ours(a) || Ours(b))) return;
                // On the calendar of the colony of the one who is ours (the first, when both are).
                var self = Of(Ours(a) ? a : b);
                var map = self?.HomeMap;
                if (map == null) return;
                self.AddWedding(map, a, b, Find.TickManager.TicksGame, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar wedding", e);
            }
        }

        private CalendarDay AddWedding(Map map, Pawn a, Pawn b, int tick, bool now)
        {
            if (a == null || b == null) return null;
            // The same id whoever is named first.
            if (string.CompareOrdinal(a.ThingID, b.ThingID) > 0) (a, b) = (b, a);
            string id = "wedding|" + a.ThingID + "|" + b.ThingID;
            if (Get(id) != null) return null;
            int today = GenLocalDate.DayOfYear(map);
            int year = GenLocalDate.Year(map);
            var d = Dated(new CalendarDay
            {
                id = id, kind = CalendarKind.Wedding, way = DayWay.Feast, pawnId = a.ThingID, pawnName = a.LabelShort, otherId = b.ThingID,
                otherName = b.LabelShort, weight = CalendarMath.WeddingWeight
            }, Mathf.Max(0, tick), map, today, year, now);
            return TryAdd(d, now);
        }

        // ---------------- Named days ----------------

        /// <summary>A day the player names from the Calendar page.</summary>
        public CalendarDay AddNamed(string label, DayWay way, int day)
        {
            if (label.NullOrEmpty() || days.Count(d => d.byPlayer) >= CalendarMath.MaxNamedDays) return null;
            var map = HomeMap;
            int today = map != null ? GenLocalDate.DayOfYear(map) : 0;
            int year = map != null ? GenLocalDate.Year(map) : 0;
            int hour = map != null ? GenLocalDate.HourOfDay(map) : 0;
            day = CalendarMath.Wrap(day);
            var d = new CalendarDay
            {
                id = "holiday|" + nextNamedId++, kind = CalendarKind.Holiday, way = way == DayWay.Personal ? DayWay.Feast : way, label = label.Trim(),
                byPlayer = true, day = day, sinceYear = year, tick = Find.TickManager.TicksGame,
                // A day named for today still comes today, if there's time left in it.
                lastYear = CalendarMath.InitialLastYear(today, year, day, hour <= 18)
            };
            days.Add(d);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.Council, "CC_Cal_Chronicle_Named".Translate(d.label, DateText(day, map)).Resolve()));
            return d;
        }

        // ---------------- Letting go ----------------

        /// <summary>
        /// Once a day: a day about someone who is gone is let go quietly (a birthday, an arrival, a wedding once either
        /// is gone, or once both are when one died and the other keeps it), and so is a remembrance nobody left in the colony shares, unless it became a tradition. Someone the
        /// game can't find at all (away somewhere it doesn't look) is given three days before their day is let go.
        /// </summary>
        private void Prune(Dictionary<string, Pawn> known)
        {
            foreach (var d in days.ToList())
            {
                switch (d.kind)
                {
                    case CalendarKind.Birthday:
                    case CalendarKind.Arrival:
                        if (Gone(d, d.pawnId, known)) days.Remove(d);
                        break;
                    case CalendarKind.Wedding:
                        // Once one of them has died the one left keeps it (DayWay.Personal): it goes when they do.
                        if (d.Personal ? Gone(d, d.pawnId, known) && Gone(d, d.otherId, known) : Gone(d, d.pawnId, known) || Gone(d, d.otherId, known)) days.Remove(d);
                        break;
                    case CalendarKind.Death:
                        // Brought back (a resurrection): no day to remember.
                        if (Living(d.pawnId, known) != null) days.Remove(d);
                        else if (!d.tradition && d.knew.Count > 0 && !d.knew.Any(k => Living(k, known) != null)) days.Remove(d);
                        break;
                    case CalendarKind.Battle:
                    case CalendarKind.Homecoming:
                    case CalendarKind.GreatHunt:
                    case CalendarKind.Companion:
                    case CalendarKind.Situation:
                        if (!d.tradition && d.knew.Count > 0 && !d.knew.Any(k => Living(k, known) != null)) days.Remove(d);
                        break;
                    case CalendarKind.Parting:
                        // An old colony's founding day stays while some of its people live here (Calendar/CalendarMerge.cs).
                        if (d.id != null && d.id.StartsWith("oldfounding|") && !d.tradition && d.knew.Count > 0)
                        {
                            if (!KeepsOldFounding(d, known)) days.Remove(d);
                        }
                        else if (!d.tradition && d.knew.Count > 0 && !d.knew.Any(k => Living(k, known) != null)) days.Remove(d);
                        break;
                    case CalendarKind.Rescue:
                        if (Gone(d, d.pawnId, known)) days.Remove(d);
                        break;
                    case CalendarKind.CampGift:
                        // What they left is gone from the map (cut down, sold, burned): the day goes with it, unless kept long enough to be a tradition.
                        if (!d.tradition && GiftGone(d)) days.Remove(d);
                        break;
                    case CalendarKind.Ambition:
                        // What was built is gone (burned, torn down), or, with nothing built, nobody who reached it lives: unless a tradition.
                        if (!d.tradition && (d.things.Count > 0 ? GiftGone(d) : d.knew.Count > 0 && !d.knew.Any(k => Living(k, known) != null))) days.Remove(d);
                        break;
                    case CalendarKind.Custom:
                        PruneCustom(d);
                        break;
                }
            }
        }

        private readonly Dictionary<string, int> missing = new Dictionary<string, int>();

        private bool Gone(CalendarDay d, string id, Dictionary<string, Pawn> known)
        {
            if (id == null) return true;
            if (known.TryGetValue(id, out var p))
            {
                missing.Remove(id);
                // Carried off by raiders: theirs still, for when they come home.
                return p.Dead || (!Ours(p) && !People.Kidnapped(p));
            }
            missing.TryGetValue(id, out int n);
            missing[id] = ++n;
            return n >= 3;
        }

        // ---------------- An older save ----------------

        /// <summary>
        /// The first time the calendar runs in a game already under way: the founding day, then what the chronicle still
        /// remembers (weddings, battles, eulogies, the harvest home), the colony's dead whose bodies are still about, and
        /// the nemeses brought down. Whatever can't be read is left out.
        /// </summary>
        private void Backfill(Map map, int today, int year)
        {
            EnsureFounding(map, today, year);
            if (Find.TickManager.TicksGame < GenDate.TicksPerDay) return;
            var comp = CouncilGameComponent.Instance;
            var known = Known();
            if (comp != null)
            {
                var wedding = Pattern("CC_World_Wedding", true);
                var clean = Pattern("CC_Victory_Clean", false);
                var costly = Pattern("CC_Victory_Costly", false);
                var eulogy = Pattern("CC_Eulogy_Text", false);
                var dilemma = Pattern("CC_Chronicle_Dilemma", true);
                string harvestHome = DefDatabase<DilemmaDef>.GetNamedSilentFail("Council_Dilemma_HarvestHome")?.label;
                // What the chronicle remembers (the history's view of the colony), oldest first.
                var lines = Chronicle.Lines.Where(l => !l.Summary).Reverse().ToList();
                foreach (var e in lines)
                {
                    if (e?.text == null) continue;
                    try
                    {
                        switch (e.kind)
                        {
                            case ChronicleKind.Life:
                            {
                                var parts = CalendarMath.Parse(wedding, e.text);
                                if (parts == null || parts.Count < 2) break;
                                Pawn a = !e.about.IsNone ? known.Values.FirstOrDefault(p => Refs.Of(p) == e.about) : null;
                                a ??= ByName(known, parts[0]);
                                Pawn b = a?.relations?.GetFirstDirectRelationPawn(PawnRelationDefOf.Spouse) ?? ByName(known, a?.LabelShort == parts[0] ? parts[1] : parts[0]);
                                if (a != null && b != null && !a.Dead && !b.Dead && (Ours(a) || Ours(b))) AddWedding(map, a, b, e.tick, false);
                                break;
                            }
                            case ChronicleKind.World:
                            {
                                var parts = CalendarMath.Parse(costly, e.text);
                                bool cost = parts != null && parts.Count >= 3;
                                if (!cost) parts = CalendarMath.Parse(clean, e.text);
                                if (parts == null || parts.Count < 2 || !int.TryParse(parts[1], out int kills)) break;
                                var fallen = cost ? new List<string> { parts[2] } : new List<string>();
                                if (kills < 6 && fallen.Count == 0) break;
                                int ago = Find.TickManager.TicksGame - e.tick;
                                var knew = known.Values.Where(p => !p.Dead && Ours(p) && (p.records?.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0f) >= ago)
                                    .Select(p => p.ThingID).ToList();
                                if (knew.Count == 0) break;
                                AddBattle(map, "battle|" + e.tick, parts[0], kills, fallen, knew, e.tick, CalendarMath.BattleWeight(kills, cost ? 1 : 0), false);
                                break;
                            }
                            case ChronicleKind.Loss:
                            {
                                var parts = CalendarMath.Parse(eulogy, e.text);
                                if (parts == null || parts.Count < 1) break;
                                var dead = known.Values.FirstOrDefault(p => p.Dead && p.Faction == Faction.OfPlayer && p.LabelShort == parts[0]);
                                if (dead != null) AddDeath(map, dead, Mathf.Max(0, e.tick - GenDate.TicksPerHour * 15), false);
                                break;
                            }
                            case ChronicleKind.Council:
                            {
                                if (harvestHome.NullOrEmpty() || Get("harvest") != null) break;
                                // The harvest home answered: an answer's record names its question; an older line, in its words.
                                var parts = e.Answer ? new List<string> { AnswerMath.Get(e.entry.values, AnswerMath.Question) } : CalendarMath.Parse(dilemma, e.text);
                                if (parts != null && parts.Count >= 1 && string.Equals(parts[0], harvestHome, StringComparison.OrdinalIgnoreCase)) AddHarvest(map, e.tick, today, year, false);
                                break;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        CouncilLog.ErrorOnce("calendar backfill entry", ex);
                    }
                }
            }
            // The colony's dead whose bodies are still about (in a grave, a sarcophagus, on the map): their death's date.
            foreach (var p in known.Values.Where(p => p.Dead && p.Faction == Faction.OfPlayer).ToList())
            {
                var corpse = p.Corpse;
                if (corpse == null || corpse.timeOfDeath <= 0 || Get("death|" + p.ThingID) != null) continue;
                AddDeath(map, p, corpse.timeOfDeath, false);
            }
            WatchNemeses(map, known, today, year);
        }

        /// <summary>A chronicle line's template as a pattern (null when the key has no text).</summary>
        private static System.Text.RegularExpressions.Regex Pattern(string key, bool whole) =>
            Translator.TryTranslate(key, out TaggedString raw) && !raw.RawText.NullOrEmpty() ? CalendarMath.TemplateRegex(raw.RawText, whole) : null;

        private static Pawn ByName(Dictionary<string, Pawn> known, string name) =>
            name.NullOrEmpty() ? null : known.Values.FirstOrDefault(p => p.LabelShort == name);
    }
}
