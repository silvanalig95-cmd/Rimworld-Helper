using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    [DefOf]
    public static class CalendarDefOf
    {
        public static ThoughtDef Council_Cal_Remembered;
        public static ThoughtDef Council_Cal_Birthday;
        public static ThoughtDef Council_Cal_FeastDay;
        public static ThoughtDef Council_Cal_GamesDay;
        public static ThoughtDef Council_Cal_RestDay;
        public static ThoughtDef Council_Cal_BonfireNight;
        public static ThoughtDef Council_Cal_GiftDay;
        public static ThoughtDef Council_Cal_HuntDay;
        public static ThoughtDef Council_Cal_WalkDay;

        static CalendarDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CalendarDefOf));
    }

    /// <summary>
    /// What happens when a day comes round. A feast, games, a rest day, a bonfire, a day of gifts or a hunt comes as a letter the council answers (keep it,
    /// keep it with the faith's own rite where Ideology has one, or let it pass this year); a remembrance comes as a
    /// letter and is kept; a birthday or a founding member's arrival comes as a message. Keeping a day does the thing (a
    /// vanilla party for a feast, recreation and a lift for games, work hours turned to recreation for a rest day, a quiet
    /// bittersweet hour for those who knew the dead), writes journal lines, sets people talking, and counts toward a
    /// tradition: three years running and the colony expects it, through the same moods, letters, chronicle and annals
    /// as the council's other traditions. The founding day is the founding event's to keep when Rimfolk events are on.
    /// </summary>
    public partial class ColonyCalendar
    {
        // The game's own rites and other mods' that can be held any day: Alpha Memes' tea ceremony, coffee roasting and
        // banquet, Vanilla Ideology Expanded - Memes' bonfire, trading fair, wicker man and star-gazing.
        private static readonly string[] FeastWords =
        {
            "feast", "party", "celebrat", "festival", "dance", "drum", "skylantern", "banquet", "bonfire", "concert", "teaceremony", "coffeeroasting",
            "tradingfair", "wickerman", "divinethestars"
        };

        public static int YearsOf(CalendarDay d, int occurrence) => Mathf.Max(d.byPlayer ? 0 : 1, occurrence - d.sinceYear);

        /// <summary>Which line pools speak for a day: its own kind's, or, for the player's days and a day kept another way, the way's.</summary>
        public static string LinesKey(CalendarDay d)
        {
            // A parting day is kept as its way is (a remembrance), in the way's own words.
            if (d.kind == CalendarKind.Holiday || d.kind == CalendarKind.Parting) return d.way.ToString();
            if (d.way == DayWay.Personal || d.way == DefaultWayOf(d)) return d.kind.ToString();
            return d.way.ToString();
        }

        public static string WayLabel(DayWay way) => ("CC_Cal_Way_" + way).Translate();

        /// <summary>One of the colony's own people, alive, wherever they are (at home, with a caravan, at an outpost).</summary>
        private static Pawn FindOurs(string id)
        {
            if (id == null) return null;
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists.ToList())
                if (p.ThingID == id) return Ours(p) ? p : null;
            foreach (var p in People.OffMapColonists())
                if (p.ThingID == id) return Ours(p) ? p : null;
            return null;
        }

        /// <summary>Who stands for the day: the one it's about, the closest to the dead, the best grower, the longest here.</summary>
        private static Pawn Keeper(CalendarDay d, List<Pawn> home)
        {
            if (home.Count == 0) return null;
            var adults = home.Where(p => !p.DevelopmentalStage.Juvenile()).ToList();
            if (adults.Count == 0) adults = home;
            switch (d.kind)
            {
                case CalendarKind.Death:
                case CalendarKind.Battle:
                    return adults.Where(p => d.knew.Contains(p.ThingID)).OrderByDescending(p => d.kin.Contains(p.ThingID)).ThenByDescending(YearsWithUs).FirstOrDefault()
                           ?? adults.OrderByDescending(YearsWithUs).First();
                case CalendarKind.Wedding:
                case CalendarKind.Birthday:
                case CalendarKind.Arrival:
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId) ?? home.FirstOrDefault(p => p.ThingID == d.otherId) ?? adults.RandomElement();
                case CalendarKind.Harvest:
                case CalendarKind.NewCrop:
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId && !p.DevelopmentalStage.Juvenile())
                           ?? adults.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Plants)?.Level ?? 0).First();
                case CalendarKind.FirstChild:
                    // The child's parent stands for the day (the child is too young to), else whoever has been here longest.
                    return home.FirstOrDefault(p => p.ThingID == d.otherId) ?? adults.OrderByDescending(YearsWithUs).First();
                case CalendarKind.Walls:
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId)
                           ?? adults.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Construction)?.Level ?? 0).First();
                case CalendarKind.Homecoming:
                case CalendarKind.GreatHunt:
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId) ?? adults.Where(p => d.knew.Contains(p.ThingID)).FirstOrDefault()
                           ?? adults.OrderByDescending(YearsWithUs).First();
                case CalendarKind.FirstTrade:
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId)
                           ?? adults.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).First();
                case CalendarKind.Foal:
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId && !p.DevelopmentalStage.Juvenile())
                           ?? adults.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Animals)?.Level ?? 0).First();
                case CalendarKind.Companion:
                    return home.FirstOrDefault(p => p.ThingID == d.otherId) ?? adults.Where(p => d.knew.Contains(p.ThingID)).FirstOrDefault()
                           ?? adults.OrderByDescending(YearsWithUs).First();
                case CalendarKind.CampGift:
                case CalendarKind.Rescue:
                case CalendarKind.Ambition:
                    // The colonist closest to the camp, the one brought home, the one who proposed the ambition; else one who knew them, else the longest here.
                    return home.FirstOrDefault(p => p.ThingID == d.pawnId && !p.DevelopmentalStage.Juvenile()) ?? adults.Where(p => d.knew.Contains(p.ThingID)).FirstOrDefault()
                           ?? adults.OrderByDescending(YearsWithUs).First();
                case CalendarKind.Situation:
                    return adults.Where(p => d.knew.Contains(p.ThingID)).OrderByDescending(YearsWithUs).FirstOrDefault() ?? adults.OrderByDescending(YearsWithUs).First();
                default:
                    return adults.OrderByDescending(YearsWithUs).First();
            }
        }

        private static List<string> Tags(CalendarDay d, int years, Map land)
        {
            var t = new List<string> { years <= 1 ? "first" : "years", "kind:" + d.kind.ToString().ToLowerInvariant(), "way:" + d.way.ToString().ToLowerInvariant() };
            if (d.tradition) t.Add("tradition");
            if (d.byPlayer) t.Add("named");
            // What it's about: a camp's gift ([about:bird]), a world event's kind ([ws:hunger]).
            if (!d.about.NullOrEmpty()) t.Add((d.kind == CalendarKind.Situation ? "ws:" : "about:") + d.about);
            if (d.kind == CalendarKind.Battle)
            {
                // A nemesis brought down has lines of its own; a battle won cleanly or at a cost, its own.
                if (d.fallen.Count > 0) t.Add("fallen");
                else t.Add(d.id.StartsWith("nemesis|") ? "nemesis" : d.id.StartsWith("return|") ? "nemesisreturn" : "clean");
            }
            // The land the colony stands on (land:desert, land:coast...) and, with Ideology, whether it has a faith of its
            // own ([faith]); the speaker's own beliefs come with them ([meme:...], [devout]).
            try
            {
                foreach (var l in Lands.Of(land)) t.Add("land:" + l);
                if (DecreeWork.ColonyFaith != null) t.Add("faith");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar land tags", e);
            }
            return t;
        }

        /// <summary>
        /// The values a day's lines may use: {NAME}, {YEARS}, {DEAD}, {ENEMY}, {COUNT}, {PLACE}, {SUBJECT} (a new crop,
        /// the game of a great hunt, the travellers home, the first child's name, a camp's gift, a world event, a faith),
        /// {CAMP} (the camp that left a gift) and {WHO} (the camp's leader, a world event's people, a faith's rite, a
        /// captive's captors).
        /// </summary>
        private static List<NamedArgument> Args(CalendarDay d, int years, Map map)
        {
            string dead = d.kind == CalendarKind.Death || d.kind == CalendarKind.Companion ? d.pawnName : d.kind == CalendarKind.Battle ? TextUtil.JoinAnd(d.fallen) : "";
            return new List<NamedArgument>
            {
                (d.label ?? "").Named("NAME"), years.Named("YEARS"), (dead ?? "").Named("DEAD"), (d.enemy ?? "").Named("ENEMY"),
                d.kills.Named("COUNT"), (map?.Biome?.label ?? "").Named("PLACE"), (d.subject ?? "").Named("SUBJECT"),
                (d.kind == CalendarKind.CampGift ? d.enemy ?? "" : "").Named("CAMP"), (d.otherName ?? "").Named("WHO")
            };
        }

        private static string Fill(string line, CalendarDay d, int years, Map map, Pawn a, Pawn b)
        {
            if (line.NullOrEmpty()) return line;
            var args = Args(d, years, map);
            if (a != null) args.Add(a.Named("A"));
            if (b != null) args.Add(b.Named("B"));
            return line.Formatted(args.ToArray()).Resolve();
        }

        // ---------------- Coming round ----------------

        /// <summary>
        /// The founding event (Rimfolk's events, on the game's own anniversary at the seat) keeps the founding day of the
        /// colony settled first; a colony founded later keeps its own day itself.
        /// </summary>
        private bool FoundingEventKeepsIt(CalendarDay d) =>
            S.worldEvents && GenDate.DaysPassed >= GenDate.DaysPerYear - 2 && DefDatabase<IncidentDef>.GetNamedSilentFail(HappeningWorker_Founding.DefName) != null
            && d.tick == 0 && AtSeat;

        private void ComeRound(CalendarDay d, int occurrence, Map map)
        {
            // A custom comes as the council's question (CalendarCustoms.cs), never with the calendar's own letter.
            if (d.Custom) return;
            d.lastYear = occurrence;
            if (d.kind == CalendarKind.FirstSnow) snowPendingTick = -1;
            var home = AtHome(map);
            // Nobody at home to mark it: it passes this year, without blame.
            if (home.Count == 0) return;
            // The winter's first snow told by its day: the first snow's event isn't drawn within the day.
            if (d.kind == CalendarKind.FirstSnow) WeatherBook.FirstSnowTold(map, Find.TickManager.TicksGame);
            int years = YearsOf(d, occurrence);
            if (d.Personal)
            {
                Personal(d, occurrence, map, years);
                return;
            }
            if (d.way == DayWay.Remembrance)
            {
                // Within two days of another gathering, remembered at supper (the colony's pace).
                bool supper = AtSupper(d, map);
                RemembranceLetter(d, map, home, years, supper);
                KeepDay(d, occurrence, map, null, false, false, supper);
                return;
            }
            // (Kept another way than a feast, it's the calendar's own day again.)
            if (d.kind == CalendarKind.Founding && d.way == DayWay.Feast && FoundingEventKeepsIt(d))
            {
                // The founding event comes today with its own letter and choices; whatever the colony does with it keeps the day.
                foundingWaitYear = occurrence;
                foundingWaitUntil = Find.TickManager.TicksGame + GenDate.TicksPerDay * 3;
                return;
            }
            // A god's festival the council already answered for on its eve (Gods/Worship/WorshipCouncilMore.cs, the feast in a
            // hard season): only its rite, held that evening, so the day itself is not kept; or let pass.
            if (d.kind == CalendarKind.GodFestival)
            {
                string eve = WorshipCouncilMore.EveAnswer(GodOfDay(d), map);
                if (eve == "rite") return;
                if (eve == "pass")
                {
                    PassDay(d, map);
                    return;
                }
            }
            SendLetter(d, occurrence, map, home, years);
        }

        private string Opening(CalendarDay d, Map map, Pawn keeper, Pawn other, int years)
        {
            string line = Flavor.FromPool("Council_Cal_Letter_" + LinesKey(d), keeper, null, null, Tags(d, years, map).ToArray());
            return Fill(line, d, years, map, keeper, other);
        }

        /// <summary>A wedding day's couple, as {A} and {B} in its lines (the keeper otherwise, and nobody as {B}).</summary>
        private static void Couple(CalendarDay d, Pawn keeper, out Pawn a, out Pawn b)
        {
            a = keeper;
            b = null;
            if (d.kind != CalendarKind.Wedding) return;
            var first = FindOurs(d.pawnId);
            var second = FindOurs(d.otherId);
            if (first == null || second == null) return;
            a = first;
            b = second;
        }

        private static string StatusLine(CalendarDay d)
        {
            if (d.tradition) return "CC_Cal_Status_Tradition".Translate(d.timesKept).Resolve();
            int left = CalendarMath.YearsToTradition(d.keptYears, false);
            if (d.keptYears <= 0) return "CC_Cal_Status_New".Translate(CalendarMath.TraditionAfter).Resolve();
            if (left == 1) return "CC_Cal_Status_Close".Translate(d.keptYears).Resolve();
            return "CC_Cal_Status_Count".Translate(d.keptYears, left).Resolve();
        }

        private void SendLetter(CalendarDay d, int occurrence, Map map, List<Pawn> home, int years)
        {
            var def = DefDatabase<LetterDef>.GetNamedSilentFail("Council_CalendarLetter");
            if (def == null)
            {
                KeepDay(d, occurrence, map, null, true);
                return;
            }
            Couple(d, Keeper(d, home), out var keeper, out var other);
            // A wedding day whose couple can't be found this year (away somewhere the game doesn't look) passes quietly.
            if (d.kind == CalendarKind.Wedding && other == null) return;
            // A faith's own day offers the faith's own rite for it (the game's date ritual), whatever way the colony keeps it.
            var faithRite = FaithRite(d);
            var ritual = faithRite ?? RitualFor(d.way);
            // The colony's pace (PlayOut/Stage.cs): days coming round within three days of this one are kept with it, and a
            // day that gathers the colony within two days of another gathering is kept at supper.
            var with = KeptWith(d, map);
            bool supper = AtSupper(d, map);
            string title = TitleOf(d, with);
            var parts = new List<string> { Opening(d, map, keeper, other, years), (supper ? "CC_Cal_Way_Supper_Letter" : "CC_Cal_Way_" + d.way + "_Letter").Translate().Resolve() };
            // A hunting day's game may hold a head that can turn on its hunters (Harm/HuntsBite.cs): named before it's kept.
            if (!supper && d.way == DayWay.Hunt) parts.Add(HuntsBite.CalendarLine(map));
            if (with.Count > 0) parts.Add((with.Count == 1 ? "CC_Cal_Together_Letter_One" : "CC_Cal_Together_Letter_Many").Translate(TextUtil.JoinAnd(with.Select(x => x.label).ToList()).CapitalizeFirst().Named("DAYS")).Resolve());
            parts.Add(StatusLine(d));
            if (faithRite != null) parts.Add("CC_Cal_Ritual_FaithDay".Translate(IdeoName(), faithRite.LabelCap).Resolve());
            else if (ritual != null) parts.Add("CC_Cal_Ritual_Feast".Translate(IdeoName(), ritual.LabelCap).Resolve());
            int hour = GenLocalDate.HourOfDay(map);
            int ticks = Mathf.Max(2, 22 - hour) * GenDate.TicksPerHour;
            string keepLabel = (supper ? "CC_Cal_Keep_Supper" : "CC_Cal_Keep_" + d.way).Translate();
            parts.Add("CC_Cal_Deadline".Translate(TextUtil.DaysString(ticks), keepLabel).Resolve());
            var look = new LookTargets(new[] { keeper, other }.Where(p => p != null && p.Spawned).Distinct());
            var letter = LetterMaker.MakeLetter(title, string.Join("\n\n", parts.Where(p => !p.NullOrEmpty())), def, look) as ChoiceLetter_CalendarDay;
            if (letter == null)
            {
                KeepDay(d, occurrence, map, null, true);
                return;
            }
            letter.dayId = d.id;
            letter.occurrence = occurrence;
            letter.ritual = ritual?.LabelCap;
            letter.ritualId = RiteId(ritual);
            letter.keepLabel = keepLabel;
            letter.home = Homes.KeyOf(map);
            letter.atSupper = supper;
            // The days kept with it come round with it: their year is spent by this letter, kept or let pass with it.
            foreach (var x in with)
            {
                letter.withIds.Add(x.id);
                letter.withYears.Add(OccurrenceAhead(x, map));
                x.lastYear = OccurrenceAhead(x, map);
            }
            letter.StartTimeout(ticks);
            Tell.Ask(letter, map);
        }

        // ---------------- The colony's pace ----------------

        /// <summary>A way of keeping a day that gathers people for it (a feast, games, a fire, a faith's evening, a quiet hour at a grave): kept at supper beside another gathering.</summary>
        private static bool Gathers(DayWay w) => w == DayWay.Feast || w == DayWay.Games || w == DayWay.Bonfire || w == DayWay.Faith || w == DayWay.Remembrance;

        /// <summary>A way the colony keeps two days together with: a feast, games, a fire.</summary>
        private static bool Joins(DayWay w) => w == DayWay.Feast || w == DayWay.Games || w == DayWay.Bonfire;

        /// <summary>
        /// The colony's other days that come round within three days after this one this year, kept together with it
        /// (StageMath.KeptTogether): only days kept with the colony gathered (a feast, games, a fire), not one's own day,
        /// a remembrance or the first snow, and not the founding day its own event keeps.
        /// </summary>
        private List<CalendarDay> KeptWith(CalendarDay d, Map map)
        {
            var list = new List<CalendarDay>();
            if (d == null || map == null || !Joins(d.way) || d.Personal || d.kind == CalendarKind.Founding) return list;
            int today = GenLocalDate.DayOfYear(map);
            foreach (var x in days)
            {
                if (x == d || x.Personal || !x.Dated || x.kind == CalendarKind.Founding || !Joins(x.way)) continue;
                // A god's festival whose eve the council answered (only its rite, or let pass) comes on its own day, as answered.
                if (x.kind == CalendarKind.GodFestival && WorshipCouncilMore.EveAnswer(GodOfDay(x), map) is string eve && eve != "lean") continue;
                int ahead = CalendarMath.Wrap(x.day - today);
                if (!StageMath.KeptTogether(ahead) || x.lastYear >= OccurrenceAhead(x, map)) continue;
                list.Add(x);
            }
            return list;
        }

        /// <summary>The year a day still ahead comes round in: this year, or next when it falls past the year's end.</summary>
        private static int OccurrenceAhead(CalendarDay x, Map map)
        {
            int today = GenLocalDate.DayOfYear(map);
            int year = GenLocalDate.Year(map);
            return x.day >= today ? year : year + 1;
        }

        /// <summary>
        /// The day gathers the colony and another gathering was held in the last two days, or one the council chose is on
        /// its way: it is kept at supper instead (StageMath.AtSupper).
        /// </summary>
        private static bool AtSupper(CalendarDay d, Map map)
        {
            if (d == null || map == null || !Gathers(d.way) || !PlayOuts.On) return false;
            int now = Find.TickManager.TicksGame;
            if (Stage.AtSupper(map, now)) return true;
            var t = PlayOutTracker.Instance;
            return t != null && t.plays.Any(p => p.map == map && p.state == PlayState.Pending && p.IsGathering && !p.routine);
        }

        /// <summary>The letter's title: the day, or the days kept together ("The harvest and the victory over Hive").</summary>
        private static string TitleOf(CalendarDay d, List<CalendarDay> with) =>
            with.Count == 0 ? d.label.CapitalizeFirst() : TextUtil.JoinAnd(new[] { d.label }.Concat(with.Select(x => x.label)).ToList()).CapitalizeFirst();

        /// <summary>
        /// Kept at supper: no gathering of its own. That evening, when the keeper sits down with another of the colony, they
        /// say a word over the meal for the day, and everyone at home has the day's good memory (the better supper). Told when
        /// it is said.
        /// </summary>
        private static bool KeepAtSupper(CalendarDay d, Map map, List<Pawn> home)
        {
            bool remembrance = d.way == DayWay.Remembrance;
            // A remembrance is kept by those who knew them; the rest by everyone at home.
            var who = remembrance ? Mourners(d, home) : home;
            var keeper = (remembrance ? null : Interplay.CalendarOrganizer(d, who)) ?? (who.Count > 0 ? Keeper(d, who) : null);
            var thought = remembrance ? CalendarDefOf.Council_Cal_Remembered : d.way == DayWay.Games ? CalendarDefOf.Council_Cal_GamesDay
                : d.way == DayWay.Bonfire ? CalendarDefOf.Council_Cal_BonfireNight : CalendarDefOf.Council_Cal_FeastDay;
            var other = home.Where(p => p != keeper && !p.DevelopmentalStage.Baby()).OrderBy(p => keeper != null && p.Spawned && keeper.Spawned ? p.Position.DistanceToSquared(keeper.Position) : 0).FirstOrDefault();
            string label = d.label.CapitalizeFirst();
            string subject = d.kind == CalendarKind.Death || d.kind == CalendarKind.Companion ? d.pawnName
                : d.kind == CalendarKind.Battle ? "CC_Cal_Subject_Battle".Translate(d.enemy ?? "?").Resolve() : d.label;
            string cause = remembrance ? "CC_Cal_Cause_Remembered".Translate(subject ?? "?").Resolve() : Causes.Current;
            var ids = new HashSet<Pawn>(who);
            void Say()
            {
                // together: the keeper says it over supper, with another of the colony at the table beside them.
                string line = remembrance ? Flavor.FromPool("Council_Pool_PlayRemembrance", keeper) : Flavor.FromPool("Council_Pool_PlayToast", keeper, null, null, "raise");
                if (!line.NullOrEmpty()) Speech.Say(keeper, line, other);
                foreach (var p in AtHome(map).Where(p => !remembrance || ids.Contains(p))) CouncilGameComponent.GiveThought(p, thought, null, -1f, cause);
                Tell.Minor(NewsKind.Colony, Importance.Notable, map, (remembrance ? "CC_Cal_RememberedAtSupper" : "CC_Cal_KeptAtSupper").Translate(label.Named("DAY"), keeper.Named("PAWN")).Resolve(),
                    new LookTargets(keeper), remembrance ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.PositiveEvent);
            }
            if (keeper == null || other == null || thought == null) return false;
            Together.When("calsupper|" + d.id, keeper, other, Say, 8f, -1f, () => Supper(map));
            return true;
        }

        /// <summary>Supper time at the colony's home, from five to ten in the evening.</summary>
        private static bool Supper(Map map)
        {
            int h = GenLocalDate.HourOfDay(map);
            return h >= 17 && h <= 22;
        }

        private void RemembranceLetter(CalendarDay d, Map map, List<Pawn> home, int years, bool supper = false)
        {
            var keeper = Keeper(d, home);
            var who = Mourners(d, home);
            var parts = new List<string> { Opening(d, map, keeper, null, years) };
            string all = supper ? "CC_Cal_Way_RemembranceSupperAll_Letter" : "CC_Cal_Way_RemembranceAll_Letter";
            string some = supper ? "CC_Cal_Way_RemembranceSupper_Letter" : "CC_Cal_Way_Remembrance_Letter";
            if (d.kind == CalendarKind.Holiday || d.knew.Count == 0 || who.Count == 0) parts.Add(all.Translate().Resolve());
            else parts.Add(some.Translate(TextUtil.JoinAnd(who.Select(p => p.LabelShort).ToList())).Resolve());
            var ritual = RitualFor(DayWay.Remembrance);
            if (ritual != null) parts.Add("CC_Cal_Ritual_Remembrance".Translate(IdeoName(), ritual.LabelCap).Resolve());
            Tell.Letter(NewsKind.Colony, Importance.Notable, map, d.label.CapitalizeFirst(), string.Join("\n\n", parts.Where(p => !p.NullOrEmpty())), LetterDefOf.NeutralEvent,
                new LookTargets(who.Count > 0 ? who : new List<Pawn> { keeper }));
        }

        /// <summary>
        /// Those at home who keep a remembrance: the ones who knew the dead or fought that day; for a named day, or a day
        /// that isn't about anyone in particular, everyone.
        /// </summary>
        private static List<Pawn> Mourners(CalendarDay d, List<Pawn> home)
        {
            if (d.kind == CalendarKind.Holiday || d.knew.Count == 0) return home.Where(p => !IsPsychopath(p)).ToList();
            return home.Where(p => d.knew.Contains(p.ThingID) && !IsPsychopath(p)).ToList();
        }

        private static bool IsPsychopath(Pawn p) => p.story?.traits?.HasTrait(TraitDefOf.Psychopath) ?? false;

        private static bool Industrious(Pawn p) => TraitDefOf.Industriousness != null && (p.story?.traits?.DegreeOfTrait(TraitDefOf.Industriousness) ?? 0) >= 2;

        /// <summary>The council answered a day's letter (or it ran out of time: the day is kept).</summary>
        public void Resolve(ChoiceLetter_CalendarDay letter, int choice, bool byDefault)
        {
            if (letter == null || letter.resolved) return;
            letter.resolved = true;
            var d = Get(letter.dayId);
            var map = HomeMap;
            if (d == null || map == null) return;
            // The answer as the letter put it, for its record in the history (the answers' log).
            answerLabel = choice == ChoiceLetter_CalendarDay.PassChoice ? "CC_Cal_Pass".Translate().Resolve()
                : choice == ChoiceLetter_CalendarDay.RitualChoice ? "CC_Cal_KeepRitual".Translate(letter.ritual).Resolve()
                : letter.keepLabel.NullOrEmpty() ? "CC_Cal_Keep_Feast".Translate().Resolve() : letter.keepLabel;
            answerByDefault = byDefault;
            // The days kept together with it go its way, kept or let pass with it.
            var with = new List<(CalendarDay day, int year)>();
            for (int i = 0; i < letter.withIds.Count; i++)
            {
                var x = Get(letter.withIds[i]);
                if (x != null && x != d) with.Add((x, i < letter.withYears.Count ? letter.withYears[i] : letter.occurrence));
            }
            string title = TitleOf(d, with.Select(w => w.day).ToList());
            try
            {
                if (choice == ChoiceLetter_CalendarDay.PassChoice)
                {
                    PassDay(d, map);
                    foreach (var w in with) PassDay(w.day, map);
                    // Let pass: kept in the answers' log; a tradition broken by it has its own line in the chronicle.
                    Answers.Record("calendar", title, answerLabel, null, null, null, map, byDefault, minor: true);
                }
                else if (choice == ChoiceLetter_CalendarDay.RitualChoice && RiteWaits(letter, d, with, map))
                {
                    // Kept once the rite is held (WatchRite, Notify_RiteHeld); not held in its time, the day passes.
                }
                else
                {
                    keepingWith = with;
                    KeepDay(d, letter.occurrence, map, choice == ChoiceLetter_CalendarDay.RitualChoice ? letter.ritual : null, byDefault, false, letter.atSupper);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar answer", e);
            }
            finally
            {
                answerLabel = null;
                keepingWith = null;
            }
        }

        // ---------------- Kept with the faith's own rite ----------------

        /// <summary>
        /// A day the council chose to keep with the faith's own rite, waiting for it to be held: the day, the year it came round
        /// in, from when a rite held counts and until when, the rite (its load id and name), and the days kept with it
        /// ("id@year;id@year"). Null day: none waits.
        /// </summary>
        private string riteDayId, riteId, riteName, riteWith;
        private int riteYear, riteFrom = -1, riteUntil = -1;

        private void ExposeRite()
        {
            Scribe_Values.Look(ref riteDayId, "riteDayId");
            Scribe_Values.Look(ref riteId, "riteId");
            Scribe_Values.Look(ref riteName, "riteName");
            Scribe_Values.Look(ref riteWith, "riteWith");
            Scribe_Values.Look(ref riteYear, "riteYear");
            Scribe_Values.Look(ref riteFrom, "riteFrom", -1);
            Scribe_Values.Look(ref riteUntil, "riteUntil", -1);
        }

        /// <summary>A rite's load id, or null.</summary>
        private static string RiteId(Precept_Ritual r)
        {
            try
            {
                return r?.GetUniqueLoadID();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar rite id", e);
                return null;
            }
        }

        /// <summary>The colony's faith's rite by its load id (an older letter's by its name), or null.</summary>
        private static Precept_Ritual RiteOf(string id, string name)
        {
            if (!ModsConfig.IdeologyActive || (id.NullOrEmpty() && name.NullOrEmpty())) return null;
            try
            {
                var rites = Faction.OfPlayer?.ideos?.PrimaryIdeo?.PreceptsListForReading.OfType<Precept_Ritual>().ToList();
                if (rites == null) return null;
                return id.NullOrEmpty() ? rites.FirstOrDefault(r => r.LabelCap.ToString() == name) : rites.FirstOrDefault(r => RiteId(r) == id);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar rite", e);
                return null;
            }
        }

        /// <summary>
        /// The council chose to keep a day with the faith's own rite: it is kept once the rite is held, today or tomorrow (its
        /// letter says holding it keeps the day), or at once if it was held since the letter came. False when nothing can hear
        /// of a rite held (the deeper game hooks off, the rite gone, another day already waiting for one): kept at once, on the
        /// council's word, as before.
        /// </summary>
        private bool RiteWaits(ChoiceLetter_CalendarDay letter, CalendarDay d, List<(CalendarDay day, int year)> with, Map map)
        {
            if (!RimfolkPatches.On || riteDayId != null || letter.ritual.NullOrEmpty()) return false;
            var rite = RiteOf(letter.ritualId, letter.ritual);
            string id = RiteId(rite);
            if (id == null) return false;
            int now = Find.TickManager.TicksGame;
            riteDayId = d.id;
            riteYear = letter.occurrence;
            riteId = id;
            riteName = letter.ritual;
            riteFrom = Mathf.Min(letter.arrivalTick, now);
            riteUntil = now + CalendarMath.RiteHours(GenLocalDate.HourOfDay(map)) * GenDate.TicksPerHour;
            riteWith = string.Join(";", with.Select(w => w.day.id + "@" + w.year));
            // Held already, between the letter and the answer.
            var book = CalendarTracker.Instance;
            if (book != null && book.ritesHeld.TryGetValue(id, out int held) && held >= riteFrom)
            {
                KeepWithRite();
                return true;
            }
            Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_Cal_Ritual_Waits".Translate(TitleOf(d, with.Select(w => w.day).ToList()).Named("DAY"), riteName.Named("RITE")).Resolve(),
                null, MessageTypeDefOf.NeutralEvent);
            return true;
        }

        /// <summary>The days kept with the one waiting for its rite, and the year each comes round in.</summary>
        private List<(CalendarDay day, int year)> RiteWith()
        {
            var list = new List<(CalendarDay day, int year)>();
            if (riteWith.NullOrEmpty()) return list;
            foreach (var part in riteWith.Split(';'))
            {
                int at = part.LastIndexOf('@');
                if (at <= 0 || !int.TryParse(part.Substring(at + 1), out int year)) continue;
                var x = Get(part.Substring(0, at));
                if (x != null && x.id != riteDayId) list.Add((x, year));
            }
            return list;
        }

        private void ClearRite()
        {
            riteDayId = riteId = riteName = riteWith = null;
            riteFrom = riteUntil = -1;
        }

        /// <summary>The rite was held: the day it waited for is kept, with the days kept with it, as the council answered.</summary>
        private void KeepWithRite()
        {
            var map = HomeMap;
            var d = Get(riteDayId);
            string name = riteName;
            int year = riteYear;
            var with = RiteWith();
            ClearRite();
            if (d == null || map == null) return;
            answerLabel = "CC_Cal_KeepRitual".Translate(name).Resolve();
            answerByDefault = false;
            keepingWith = with;
            try
            {
                KeepDay(d, year, map, name, false, false, false, true);
            }
            finally
            {
                answerLabel = null;
                keepingWith = null;
            }
        }

        /// <summary>Once an hour while a day waits for its rite: not held in its time, the day passes this year, and the days kept with it.</summary>
        private void WatchRite(Map map, int now)
        {
            var d = Get(riteDayId);
            if (d == null)
            {
                ClearRite();
                return;
            }
            if (now <= riteUntil) return;
            string name = riteName;
            var with = RiteWith();
            ClearRite();
            string title = TitleOf(d, with.Select(w => w.day).ToList());
            Tell.Minor(NewsKind.Colony, Importance.Notable, map, "CC_Cal_Ritual_NotHeld".Translate(title.Named("DAY"), name.Named("RITE")).Resolve(), null, MessageTypeDefOf.NeutralEvent);
            PassDay(d, map, true);
            foreach (var w in with) PassDay(w.day, map, true);
        }

        /// <summary>
        /// A rite of the colony's faith was held to its end (Epithets/NameRecords.cs, the hook on the game's rituals): a day
        /// waiting for it at that home is kept now; and it is noted a while, for a day whose answer comes after it was held.
        /// </summary>
        public static void Notify_RiteHeld(Precept_Ritual rite, Map at)
        {
            var book = CalendarTracker.Instance;
            string id = RiteId(rite);
            if (book == null || id == null) return;
            try
            {
                int now = Find.TickManager.TicksGame;
                if (book.ritesHeld.Count > 40) book.ritesHeld.Clear();
                book.ritesHeld[id] = now;
                foreach (var cal in book.colonies.ToList())
                    if (cal != null && cal.riteDayId != null && cal.riteId == id && now >= cal.riteFrom && (at == null || at == cal.HomeMap))
                        cal.KeepWithRite();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar a rite held", e);
            }
        }

        /// <summary>The answer to a day's letter while it is carried out (KeepDay writes its record), else null.</summary>
        [Unsaved] private string answerLabel;
        [Unsaved] private bool answerByDefault;
        /// <summary>The days kept together with the one being kept (and the year each comes round in), while KeepDay runs; else null.</summary>
        [Unsaved] private List<(CalendarDay day, int year)> keepingWith;

        // ---------------- Keeping a day ----------------

        /// <summary>
        /// The colony keeps the day: the way it's kept (unless the faith's rite keeps it, or the founding event already
        /// did), a step toward a tradition, journal lines, talk, and a line in the chronicle. <paramref name="atSupper"/>:
        /// kept at supper instead of with a gathering of its own (the colony's pace). The days kept together with it
        /// (<see cref="keepingWith"/>) share its gathering, and each takes its step toward a tradition.
        /// </summary>
        private void KeepDay(CalendarDay d, int occurrence, Map map, string ritual, bool byDefault, bool quiet = false, bool atSupper = false, bool riteHeld = false)
        {
            var comp = CouncilGameComponent.Instance;
            var home = AtHome(map);
            int years = YearsOf(d, occurrence);
            var with = keepingWith ?? new List<(CalendarDay day, int year)>();
            string title = TitleOf(d, with.Select(w => w.day).ToList());
            using var _cause = Causes.Push("CC_Cal_Cause_Day".Translate(with.Count > 0 ? title : d.label).Resolve());
            bool told = false;
            if (ritual != null)
            {
                // Held (the rite was waited for), or kept on the council's word where nothing hears of a rite held.
                string said = riteHeld
                    ? "CC_Cal_Ritual_Kept".Translate((with.Count > 0 ? title : d.label).CapitalizeFirst().Named("DAY"), ritual.Named("RITE")).Resolve()
                    : "CC_Cal_Ritual_Chosen".Translate(d.label, ritual).Resolve();
                Tell.Message(NewsKind.Colony, Importance.Notable, map, said, null, MessageTypeDefOf.NeutralEvent);
                told = true;
            }
            else if (!quiet && atSupper && Gathers(d.way)) told = KeepAtSupper(d, map, home);
            else if (!quiet) told = DoWay(d, map, home, with.Count > 0 ? title : null);
            var result = CalendarMath.Keep(ref d.keptYears, ref d.tradition, ref d.breaks);
            d.timesKept++;
            d.lastKeptYear = occurrence;
            Tradition(d, result, home, comp, map);
            foreach (var w in with)
            {
                var r = CalendarMath.Keep(ref w.day.keptYears, ref w.day.tradition, ref w.day.breaks);
                w.day.timesKept++;
                w.day.lastKeptYear = w.year;
                Tradition(w.day, r, home, comp, map);
            }
            // The council of the colony keeping it (Offices: the keeper of days).
            if (!quiet) (ColonyState.For(map)?.offices ?? comp?.offices)?.Notify_CustomKept(home);
            if (!quiet) Journals(d, map, home, years);
            if (!quiet) Interplay.Notify_DayKept(d, home);
            // A god's festival: its rite at the god's place, an offering, its people's visit (Gods/Worship/Festivals.cs); one kept
            // together with another day is kept as fully as on its own (let pass with it, it is let pass as on its own).
            if (!quiet && d.kind == CalendarKind.GodFestival) Safe("calendar a god's festival", () => Festivals.Kept(d, map, home));
            if (!quiet)
                foreach (var w in with.Where(w => w.day.kind == CalendarKind.GodFestival))
                    Safe("calendar a god's festival kept with another day", () => Festivals.Kept(w.day, map, home));
            // The colony's midwinter (the winter god's festival, or the midwinter custom) with Vanilla Christmas Expanded's things (Gods/Among/Midwinter.cs).
            if (!quiet) Safe("calendar midwinter", () =>
            {
                Midwinter.DayKept(d, map);
                foreach (var w in with) Midwinter.DayKept(w.day, map);
            });
            // Kept together, and an empty place at the table (Social/Talk/SharedTimes.cs).
            if (!quiet) SharedTimes.DayKept(d, map, home);
            // The neighbours for good come to a day kept with a gathering (Camps/HoldingDays.cs).
            if (!quiet) Safe("calendar the neighbours for good", () => HoldingDays.DayKept(d, map));
            talkDayId = d.id;
            talkDate = DateKey(map);
            talksLeft = Rand.RangeInclusive(2, 3);
            var keeper = Keeper(d, home);
            if (!quiet && keeper != null) CouncilRecords.Add(keeper, CouncilRecords.DaysKept);
            // The day kept is one line: the answer to its letter when it had one (the answers' log), else the chronicle's own.
            // Kept by the founding event, that event's answer already says how (quiet).
            string kept = "CC_Cal_Chronicle_Kept".Translate(with.Count > 0 ? title : d.label).Resolve();
            if (answerLabel != null)
                Answers.Record("calendar", title, answerLabel, null, keeper, null, map, answerByDefault, line: kept, weight: HistoryMath.Milestone);
            else if (!quiet) comp?.AddChronicle(new ChronicleEntry(ChronicleKind.Life, kept, keeper));
            if (!told && !quiet && d.way != DayWay.Remembrance)
                Tell.Minor(NewsKind.Colony, byDefault ? Importance.Notable : Importance.Flavor, map, "CC_Cal_Kept".Translate(d.label.CapitalizeFirst(), WayLabel(d.way)).Resolve(),
                    new LookTargets(home), MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>
        /// The way a day is kept. Returns true when something the player sees already says so (the party's own letter).
        /// <paramref name="together"/>: the name of the days kept together, for their one gathering.
        /// </summary>
        private bool DoWay(CalendarDay d, Map map, List<Pawn> home, string together = null)
        {
            switch (d.way)
            {
                case DayWay.Feast:
                    // With answers playing out: the one feast engine (PlayOut/PlayFeast.cs), a meal from the stores eaten together
                    // and a cup raised to the day; its lift comes after.
                    if (FeastDay(d, map, home, together)) return true;
                    if (StartParty(map, Interplay.CalendarOrganizer(d, home) ?? Keeper(d, home))) return true;
                    // No gathering possible (nowhere to gather, everyone busy): a better supper, and a little lift.
                    foreach (var p in home) CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_FeastDay);
                    return false;
                case DayWay.Games:
                {
                    // Out where a camp's gift stands, when the day remembers one (CalendarLived.cs).
                    var at = DayThing(d, map);
                    var spots = new List<PlaySpot> { PlaySpot.Rec, PlaySpot.Outdoors, PlaySpot.Gather, PlaySpot.Dining };
                    if (at != null) spots.Insert(0, PlaySpot.Place);
                    if (PlayDay(d, map, home, PlayKind.Gathering, CalendarDefOf.Council_Cal_GamesDay, null, spots, at, together))
                    {
                        // Its contests come once the gathering is under way (Harm/GamesDay.cs).
                        GamesDay.Kept(map, together ?? d.label);
                        return true;
                    }
                    foreach (var p in home)
                    {
                        p.needs?.joy?.GainJoy(0.15f, JoyKindDefOf.Social);
                        CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_GamesDay);
                    }
                    return false;
                }
                case DayWay.Rest:
                    GiveRest(map, home);
                    foreach (var p in home.Where(p => !Industrious(p))) CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_RestDay);
                    return false;
                case DayWay.Bonfire:
                    // With answers playing out: a fire built at nightfall (laid from the colony's wood if it has no campfire), music round it.
                    // Those whose faith despises fire stay away from it (Wishes/Beliefs.cs).
                    var round = home.Where(p => !Beliefs.Forbids(p, Belief.NoFire)).ToList();
                    if (round.Count == 0) return false;
                    // Where a camp's fire was, by what it left (out in the open only: a fire is laid there).
                    var by = DayThing(d, map);
                    if (by != null && by.Position.Roofed(map)) by = null;
                    var fireSpots = new List<PlaySpot> { PlaySpot.Fire, PlaySpot.Outdoors, PlaySpot.Gather };
                    if (by != null) fireSpots.Insert(0, PlaySpot.Place);
                    if (PlayDay(d, map, round, PlayKind.Bonfire, CalendarDefOf.Council_Cal_BonfireNight, null, fireSpots, by, together))
                        return true;
                    foreach (var p in round) CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_BonfireNight);
                    return false;
                case DayWay.Gifts:
                    GiveGifts(d, home);
                    return false;
                case DayWay.Hunt:
                    Hunt(d, map, home);
                    return false;
                case DayWay.Planting:
                    Planting(d, map, home);
                    return false;
                case DayWay.Walk:
                    return WalkDay(d, map, home);
                case DayWay.Faith:
                    // The faith's own speaker for its own faith (Faith/FaithEvenings.cs); when it can't be held, a word at supper.
                    if (FaithEvenings.FromCalendar(d, map)) return true;
                    return PlayDay(d, map, home, PlayKind.Toast, null, null, null, null);
                case DayWay.Remembrance:
                    string subject = d.kind == CalendarKind.Death || d.kind == CalendarKind.Companion ? d.pawnName
                        : d.kind == CalendarKind.Battle ? "CC_Cal_Subject_Battle".Translate(d.enemy ?? "?").Resolve()
                        : d.label;
                    string cause = "CC_Cal_Cause_Remembered".Translate(subject ?? "?").Resolve();
                    var mourners = Mourners(d, home);
                    // With answers playing out, those who knew them stand a while at the grave, if there is one here.
                    var grave = d.kind == CalendarKind.Death || d.kind == CalendarKind.Companion ? PlaySpots.GraveOf(map, d.pawnId) : null;
                    if (grave != null && PlayDay(d, map, mourners, PlayKind.Toast, CalendarDefOf.Council_Cal_Remembered, cause,
                            new List<PlaySpot> { PlaySpot.Grave }, grave))
                        return false;
                    foreach (var p in mourners) CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_Remembered, null, -1f, cause);
                    return false;
            }
            return false;
        }

        /// <summary>
        /// A day kept on the map with games, a fire or a quiet hour (PlayOut/, with "Answers play out on the map" on; a feast
        /// is the feast engine's, <see cref="FeastDay"/>): those it's for gather for it, and
        /// <paramref name="thought"/> comes to those who were there when it's over (to nobody if it never happens).
        /// False when there's nothing to set going: the day is kept the old way.
        /// </summary>
        private static bool PlayDay(CalendarDay d, Map map, List<Pawn> who, PlayKind kind, ThoughtDef thought, string cause, List<PlaySpot> spots, Thing grave, string label = null)
        {
            var tracker = PlayOutTracker.Instance;
            if (!PlayOuts.On || tracker == null || map == null || who == null || who.Count == 0) return false;
            try
            {
                int now = Find.TickManager.TicksGame;
                // The keeper of days organises the colony's own days; those deep in grief sit out a feast or games (Interplay/).
                var keeper = Interplay.CalendarOrganizer(d, who) ?? Keeper(d, who);
                var p = new PlayOut
                {
                    kind = kind,
                    map = map,
                    created = now,
                    label = label ?? d.label,
                    invited = Interplay.WithoutMourners(d, kind, grave != null, who.Where(PlayOuts.OurPerson).ToList()),
                    organizer = keeper != null && who.Contains(keeper) ? keeper : null,
                    spots = spots ?? new List<PlaySpot> { PlaySpot.Dining, PlaySpot.Rec, PlaySpot.Gather, PlaySpot.Outdoors },
                    place = grave,
                    durationTicks = PlayOutMath.DurationTicks(kind == PlayKind.Toast ? 1f : 3f),
                    pool = grave != null ? "Council_Pool_PlayRemembrance"
                        : kind == PlayKind.Bonfire ? "Council_Pool_PlaySong" : "Council_Pool_PlayParty"
                };
                if (kind == PlayKind.Bonfire)
                {
                    // A fire at nightfall, with music; one is laid in the open if the colony has none.
                    p.hourFrom = 17;
                    p.hourTo = 23;
                    p.buildFire = true;
                    p.music = true;
                }
                if (p.invited.Count == 0) return false;
                p.deadline = PlayOutMath.Deadline(now, GenLocalDate.HourOfDay(map), p.hourFrom, p.hourTo, PlayOutMath.DefaultWaitHours);
                if (thought != null)
                    foreach (var x in p.invited)
                        p.moods.Add(new HeldMood { pawn = x, thought = thought, cause = cause ?? Causes.Current });
                tracker.Add(p);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar play out", e);
                return false;
            }
        }

        /// <summary>
        /// A day kept with a feast, set going by the one feast engine as every feast is (PlayOut/PlayFeast.cs): the keeper of
        /// days or whoever stands for the day as host, those deep in grief sitting it out, the day's lift held until it's
        /// over, and a cup raised to the day. False when nothing could be set going: the day is kept the old way.
        /// </summary>
        private static bool FeastDay(CalendarDay d, Map map, List<Pawn> home, string together)
        {
            if (!PlayOuts.On || map == null || home == null || home.Count == 0) return false;
            var keeper = Interplay.CalendarOrganizer(d, home) ?? Keeper(d, home);
            var play = PlayFeast.Stage(new FeastOrder
            {
                why = FeastWhy.Day, map = map, label = together ?? d.label, organizer = keeper,
                invited = Interplay.WithoutMourners(d, PlayKind.Feast, false, home.Where(PlayOuts.OurPerson).ToList()),
                duration = new FloatRange(3f, 3f), mood = CalendarDefOf.Council_Cal_FeastDay, moodCause = Causes.Current
            });
            return play != null;
        }

        /// <summary>A vanilla party, thrown by whoever stands for the day if they can, else by anyone.</summary>
        private static bool StartParty(Map map, Pawn organizer)
        {
            var g = GatheringDefOf.Party;
            if (g?.Worker == null || map == null) return false;
            try
            {
                if (organizer != null && organizer.Spawned && organizer.Map == map && g.Worker.CanExecute(map, organizer) && g.Worker.TryExecute(map, organizer)) return true;
                return g.Worker.CanExecute(map) && g.Worker.TryExecute(map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar feast", e);
                return false;
            }
        }

        // ---------------- A day of gifts ----------------

        /// <summary>
        /// Small gifts given and taken: the colony's people pair off (each gives to the next, round the circle), and each
        /// gift is handed over face to face (Together: when the two meet that day, or the giver walking over in their free
        /// time), when the pair's friendship grows a little (the social web). Nobody's mood moves: the day is its own
        /// reward (a little recreation and a good memory, Council_Cal_GiftDay, for each who has a gift to give).
        /// </summary>
        private static void GiveGifts(CalendarDay d, List<Pawn> home)
        {
            var comp = CouncilGameComponent.Instance;
            var people = home.Where(p => !p.DevelopmentalStage.Baby() && !IsPsychopath(p)).InRandomOrder().ToList();
            string day = d.label ?? "";
            for (int i = 0; i < people.Count; i++)
            {
                var giver = people[i];
                // apart: making a gift for someone is its own small pleasure, whoever it's for.
                CouncilGameComponent.GiveThought(giver, CalendarDefOf.Council_Cal_GiftDay);
                var taker = people.Count > 1 ? people[(i + 1) % people.Count] : null;
                if (taker == null || taker == giver) continue;
                Together.When("calgift|" + d.id + "|" + giver.thingIDNumber, giver, taker, () =>
                {
                    // together: the giver is beside the one the gift is for.
                    if (S.socialWeb && comp?.social != null)
                        comp.social.Bump(giver, taker, TieKind.Friends, GiftTie, "CC_TieNote_Cal_Gift".Translate(day), true);
                    SocialLog.Add(giver, taker, "CC_Cal_GiftGiven".Translate(giver.Named("PAWN"), taker.Named("OTHER"), day.Named("DAY")).Resolve());
                    QWDays.Gift(taker);
                }, 16f, 1f);
            }
        }

        /// <summary>How much a gift given on a day of gifts does for a friendship.</summary>
        public const float GiftTie = 3f;

        // ---------------- A hunting day ----------------

        /// <summary>
        /// The hunters go out: with answers playing out, three head of good game on the map are marked for hunting (never a
        /// predator; with hurts from everyday life on, one head may be game that can turn, Harm/HuntsBite.cs, named in the
        /// day's letter); those who can hunt get a day's practice and the fun of it
        /// (Council_Cal_HuntDay, no mood), and the rest something better than usual in the pot that evening. Nobody
        /// whose faith forbids the hunt is glad of it, and nobody who eats no meat is glad of the stew (Wishes/Beliefs.cs).
        /// </summary>
        private static void Hunt(CalendarDay d, Map map, List<Pawn> home)
        {
            new DilemmaEffect_Hunt { count = 3 }.Apply(new DilemmaContext { map = map });
            foreach (var p in home)
            {
                if (Beliefs.ForbidsAny(p, NoHuntMask)) continue;
                bool hunter = !p.DevelopmentalStage.Juvenile() && p.workSettings != null && WorkTypeDefOf.Hunting != null && p.workSettings.WorkIsActive(WorkTypeDefOf.Hunting)
                              && !p.WorkTagIsDisabled(WorkTags.Violent);
                if (hunter) CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_HuntDay);
                else if (!Beliefs.ForbidsAny(p, NoMeatMask)) CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_FeastDay);
            }
        }

        /// <summary>Beliefs that make a hunting day nothing to be glad of.</summary>
        private static readonly ulong NoHuntMask = BeliefMath.Mask(new[] { Belief.NoHunting, Belief.NoViolence });

        /// <summary>Diets with no place for the game in the pot.</summary>
        private static readonly ulong NoMeatMask = BeliefMath.Mask(new[] { Belief.NoMeat, Belief.NoAnimalProducts, Belief.FungusOnly, Belief.FungusOrInsectOnly });

        // ---------------- A rest day ----------------

        /// <summary>
        /// The rest of today's work hours (Work or Anything) become recreation, for everyone at home except the
        /// industrious, who'd rather work. Sleep and other assignments are left alone. Tomorrow they go back.
        /// </summary>
        private void GiveRest(Map map, List<Pawn> home)
        {
            if (restDate >= 0) RestoreRest();
            int hour = GenLocalDate.HourOfDay(map);
            var joy = TimeAssignmentDefOf.Joy;
            if (joy == null) return;
            foreach (var p in home)
            {
                if (p.timetable == null || Industrious(p)) continue;
                var changed = new List<string>();
                for (int h = hour; h < GenDate.HoursPerDay; h++)
                {
                    var a = p.timetable.GetAssignment(h);
                    if (a != TimeAssignmentDefOf.Work && a != TimeAssignmentDefOf.Anything) continue;
                    changed.Add(h + "=" + a.defName);
                    p.timetable.SetAssignment(h, joy);
                }
                if (changed.Count > 0) restHours[p.ThingID] = string.Join(";", changed);
            }
            restDate = DateKey(map);
        }

        /// <summary>
        /// Time off for a few, from an answer that plays out (PlayOut/): the rest of today's work hours become recreation
        /// (or, with <paramref name="sleep"/>, sleep, recreation hours too) for these colonists, the industrious keeping
        /// theirs unless sent to bed, and they go back tomorrow with the calendar's own rest day. Returns who got any.
        /// </summary>
        public List<Pawn> RestFor(Map map, List<Pawn> pawns, bool sleep)
        {
            var given = new List<Pawn>();
            var to = sleep ? TimeAssignmentDefOf.Sleep : TimeAssignmentDefOf.Joy;
            if (map == null || pawns == null || to == null) return given;
            int today = DateKey(map);
            if (restDate >= 0 && restDate != today) RestoreRest();
            int hour = GenLocalDate.HourOfDay(map);
            foreach (var p in pawns)
            {
                if (p?.timetable == null || (!sleep && Industrious(p))) continue;
                restHours.TryGetValue(p.ThingID, out var had);
                var changed = had.NullOrEmpty() ? new List<string>() : had.Split(';').Where(s => !s.NullOrEmpty()).ToList();
                bool any = false;
                for (int h = hour; h < GenDate.HoursPerDay; h++)
                {
                    var a = p.timetable.GetAssignment(h);
                    bool free = a == TimeAssignmentDefOf.Work || a == TimeAssignmentDefOf.Anything || (sleep && a == TimeAssignmentDefOf.Joy);
                    if (!free || a == to) continue;
                    // An hour already given today keeps what it was first; only what it's turned into changes.
                    int i = changed.FindIndex(s => s.StartsWith(h + "="));
                    string original = i >= 0 ? changed[i].Substring(changed[i].IndexOf('=') + 1).Split('>')[0] : a.defName;
                    string entry = h + "=" + original + (to == TimeAssignmentDefOf.Joy ? "" : ">" + to.defName);
                    if (i >= 0) changed[i] = entry;
                    else changed.Add(entry);
                    p.timetable.SetAssignment(h, to);
                    any = true;
                }
                if (!any) continue;
                restHours[p.ThingID] = string.Join(";", changed);
                given.Add(p);
            }
            if (given.Count > 0) restDate = today;
            return given;
        }

        /// <summary>Someone has today's rest timetable from the calendar: a rest day, or the rest of a day given off (worn thin, CouncilLife/LifeArcs.cs).</summary>
        public bool RestingToday(Map map, Pawn p) =>
            p != null && map != null && restDate >= 0 && restDate == DateKey(map) && restHours.TryGetValue(p.ThingID, out var had) && !had.NullOrEmpty();

        /// <summary>
        /// What an hour was before today's rest day turned it (Work, Anything), or null when the day didn't touch it. Taking
        /// it over (a curfew, DecreeWork) forgets it here: whoever changes the hour now puts it back later.
        /// </summary>
        public string TakeRestHour(Pawn p, int hour)
        {
            if (p == null || restDate < 0 || !restHours.TryGetValue(p.ThingID, out var had) || had.NullOrEmpty()) return null;
            var parts = had.Split(';').Where(s => !s.NullOrEmpty()).ToList();
            int i = parts.FindIndex(s => s.StartsWith(hour + "="));
            if (i < 0) return null;
            string original = parts[i].Substring(parts[i].IndexOf('=') + 1).Split('>')[0];
            parts.RemoveAt(i);
            restHours[p.ThingID] = string.Join(";", parts);
            return original;
        }

        /// <summary>
        /// The day after a rest day: each hour turned to recreation (or to sleep, "hour=Work>Sleep") goes back to what it
        /// was, unless someone changed it since.
        /// </summary>
        private void RestoreRest()
        {
            try
            {
                var joy = TimeAssignmentDefOf.Joy;
                foreach (var kv in restHours)
                {
                    // Someone carried off since gets their own hours back too, for when they come home.
                    var p = FindOurs(kv.Key) ?? People.KidnappedById(kv.Key);
                    if (p?.timetable == null || kv.Value.NullOrEmpty()) continue;
                    foreach (var part in kv.Value.Split(';'))
                    {
                        int eq = part.IndexOf('=');
                        if (eq <= 0 || !int.TryParse(part.Substring(0, eq), out int h) || h < 0 || h >= GenDate.HoursPerDay) continue;
                        string was = part.Substring(eq + 1);
                        var set = joy;
                        int gt = was.IndexOf('>');
                        if (gt >= 0)
                        {
                            set = DefDatabase<TimeAssignmentDef>.GetNamedSilentFail(was.Substring(gt + 1));
                            was = was.Substring(0, gt);
                        }
                        var def = DefDatabase<TimeAssignmentDef>.GetNamedSilentFail(was);
                        if (def != null && set != null && p.timetable.GetAssignment(h) == set) p.timetable.SetAssignment(h, def);
                    }
                }
            }
            finally
            {
                restHours.Clear();
                restDate = -1;
            }
        }

        // ---------------- Letting a day pass ----------------

        /// <summary>
        /// The council lets the day pass this year. Nobody minds unless it was a tradition. <paramref name="quiet"/>: what let
        /// it pass has said so already (a rite not held), so a day nobody expected passes without a line of its own.
        /// </summary>
        private void PassDay(CalendarDay d, Map map, bool quiet = false)
        {
            var comp = CouncilGameComponent.Instance;
            // A god's festival let pass displeases the god (Gods/Worship/Festivals.cs).
            if (d.kind == CalendarKind.GodFestival) Safe("calendar a god's festival let pass", () => Festivals.Passed(d, map));
            var result = CalendarMath.Pass(ref d.keptYears, ref d.tradition, ref d.breaks);
            if (result == CalendarMath.PassResult.Passed)
            {
                if (quiet) return;
                // Said its own way where the day has lines for it (a camp's gift, a world event, the faith's day, one brought home).
                var home = AtHome(map);
                var keeper = home.Count > 0 ? Keeper(d, home) : null;
                int years = YearsOf(d, d.lastYear);
                string own = keeper != null ? Fill(Flavor.FromPool("Council_Cal_Pass_" + LinesKey(d), keeper, null, null, Tags(d, years, map).ToArray()), d, years, map, keeper, null) : null;
                Tell.Minor(NewsKind.Colony, Importance.Flavor, map, own.NullOrEmpty() ? "CC_Cal_LetPass".Translate(d.label.CapitalizeFirst()).Resolve() : own, null, MessageTypeDefOf.NeutralEvent);
                return;
            }
            using var _cause = Causes.Push("CC_Cause_Tradition".Translate(d.label).Resolve());
            foreach (var p in AtHome(map))
            {
                if (p.story?.traits?.HasTrait(TraitDefOf.Ascetic) ?? false) continue;
                CouncilGameComponent.GiveThought(p, CouncilDefOf.Council_TraditionBroken);
                comp?.standings.Change(p, -2f, null);
            }
            comp?.annals.Notify_Tradition(d.label, false);
            bool lapsed = result == CalendarMath.PassResult.Lapsed;
            Tell.Minor(NewsKind.Colony, null, map, (lapsed ? "CC_Tradition_Lapsed" : "CC_Tradition_Broken").Translate(d.label).Resolve(), null, MessageTypeDefOf.NegativeEvent);
            comp?.AddChronicle(new ChronicleEntry(ChronicleKind.Council, (lapsed ? "CC_Chronicle_TraditionLapsed" : "CC_Chronicle_TraditionBroken").Translate(d.label).Resolve(), null));
        }

        // ---------------- Traditions ----------------

        /// <summary>A day kept: a new tradition is announced, an old one kept is felt, as for the council's other traditions.</summary>
        private void Tradition(CalendarDay d, CalendarMath.KeepResult result, List<Pawn> home, CouncilGameComponent comp, Map map)
        {
            if (result == CalendarMath.KeepResult.Kept) return;
            // A remembrance kept every year is a tradition too, but its quiet hour is the mood.
            bool moods = d.way != DayWay.Remembrance;
            using var _cause = Causes.Push("CC_Cause_Tradition".Translate(d.label).Resolve());
            if (moods)
                foreach (var p in home) CouncilGameComponent.GiveThought(p, CouncilDefOf.Council_TraditionKept);
            VisualTouches.Tradition(home, d.label);
            if (result == CalendarMath.KeepResult.KeptTradition)
            {
                comp?.annals.Notify_Tradition(d.label, true);
                CharacterTracker.For(map)?.Shift(new WayShift { tradition = 1f }, "CC_Cal_Way_Why".Translate(d.label).Resolve());
                Interplay.Notify_DayTradition(d, false, map);
                return;
            }
            Tell.Letter(NewsKind.Colony, Importance.Notable, map, "CC_Tradition_BornTitle".Translate(d.label.CapitalizeFirst()).Resolve(), "CC_Tradition_BornText".Translate(d.label).Resolve(),
                LetterDefOf.PositiveEvent);
            QWDays.TraditionBorn(home);
            comp?.AddChronicle(new ChronicleEntry(ChronicleKind.Council, "CC_Chronicle_TraditionBorn".Translate(d.label).Resolve(), null));
            comp?.annals.Notify_TraditionBorn(d.label);
            CharacterTracker.For(map)?.Shift(new WayShift { tradition = 2f }, "CC_Cal_Way_Why".Translate(d.label).Resolve());
            Interplay.Notify_DayTradition(d, true, map);
            foreach (var p in home.Where(p => !p.DevelopmentalStage.Juvenile()).InRandomOrder().Take(2))
                comp?.journals.Write(p, "Council_Journal_TraditionBorn", null, d.label.Named("TRADITION"));
        }

        // ---------------- Personal days ----------------

        /// <summary>A birthday or a founding member's arrival: a message, a small mood for them, journal lines and good wishes.</summary>
        private void Personal(CalendarDay d, int occurrence, Map map, int years)
        {
            var comp = CouncilGameComponent.Instance;
            // A wedding day the one left keeps on their own, quietly (Social/FamilyLife.cs).
            if (d.kind == CalendarKind.Wedding)
            {
                var left = FindOurs(d.pawnId) ?? FindOurs(d.otherId);
                if (left == null) return;
                d.timesKept++;
                d.lastKeptYear = occurrence;
                bool first = left.ThingID == d.pawnId;
                FamilyLife.WeddingDayAlone(left, first ? d.otherName : d.pawnName, first ? d.otherId : d.pawnId, years, map);
                return;
            }
            var p = FindOurs(d.pawnId);
            if (p == null) return;
            d.timesKept++;
            d.lastKeptYear = occurrence;
            var home = AtHome(map);
            var friend = home.Where(f => f != p && !f.DevelopmentalStage.Juvenile() && f.relations != null && f.relations.OpinionOf(p) >= 15)
                .OrderByDescending(f => f.relations.OpinionOf(p)).FirstOrDefault();
            var args = Args(d, years, map);
            if (d.kind == CalendarKind.Arrival)
            {
                // Their own anniversary is marked by the anniversaries (when that's on): the calendar adds a friend's memory of it.
                if (!S.anniversaries)
                {
                    string msg = Fill(Flavor.FromPool("Council_Cal_Letter_Arrival", p, null, null, Tags(d, years, map).ToArray()), d, years, map, p, null);
                    if (!msg.NullOrEmpty()) News.Post(msg, new LookTargets(p), NewsKind.People, MessageTypeDefOf.PositiveEvent, Importance.Notable);
                    using (Causes.Push("CC_Cause_Anniversary".Translate().Resolve())) CouncilGameComponent.GiveThought(p, CouncilDefOf.Council_Anniversary);
                }
                if (friend != null) comp?.journals.WriteTagged(friend, "Council_Journal_Cal_Arrival", Tags(d, years, map).ToArray(), null, args.Concat(new[] { p.Named("OTHER") }).ToArray());
                if (p.MapHeld == map)
                {
                    talkDayId = d.id;
                    talkDate = DateKey(map);
                    talksLeft = 1;
                }
                return;
            }
            string line = Fill(Flavor.FromPool("Council_Cal_Letter_Birthday", p, null, null, Tags(d, years, map).ToArray()), d, years, map, p, friend);
            if (!line.NullOrEmpty()) News.Post(line, new LookTargets(p), NewsKind.People, MessageTypeDefOf.PositiveEvent, Importance.Notable);
            CouncilGameComponent.GiveThought(p, CalendarDefOf.Council_Cal_Birthday, null, -1f, "CC_Cal_Cause_Birthday".Translate().Resolve());
            var tags = Tags(d, years, map);
            comp?.journals.WriteTagged(p, "Council_Journal_Cal_Birthday", tags.Concat(new[] { "self" }).ToArray(), null, args.ToArray());
            if (friend != null)
                comp?.journals.WriteTagged(friend, "Council_Journal_Cal_Birthday", tags.Concat(new[] { "friend" }).ToArray(), null, args.Concat(new[] { p.Named("OTHER") }).ToArray());
            if (p.MapHeld == map)
            {
                talkDayId = d.id;
                talkDate = DateKey(map);
                talksLeft = Rand.RangeInclusive(1, 2);
            }
        }

        // ---------------- Journals ----------------

        private static List<Pawn> Writers(CalendarDay d, List<Pawn> home)
        {
            var adults = home.Where(p => !p.DevelopmentalStage.Juvenile()).ToList();
            var list = new List<Pawn>();
            switch (d.kind)
            {
                case CalendarKind.Death:
                case CalendarKind.Battle:
                    list.AddRange(home.Where(p => d.knew.Contains(p.ThingID)).OrderByDescending(p => d.kin.Contains(p.ThingID)).ThenBy(_ => Rand.Value).Take(2));
                    break;
                case CalendarKind.Wedding:
                    list.AddRange(home.Where(p => p.ThingID == d.pawnId || p.ThingID == d.otherId));
                    break;
                case CalendarKind.Harvest:
                    var grower = adults.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Plants)?.Level ?? 0).FirstOrDefault();
                    if (grower != null) list.Add(grower);
                    break;
                case CalendarKind.Homecoming:
                case CalendarKind.GreatHunt:
                    list.AddRange(home.Where(p => d.knew.Contains(p.ThingID) && !p.DevelopmentalStage.Juvenile()).InRandomOrder().Take(2));
                    break;
                case CalendarKind.FirstChild:
                    list.AddRange(home.Where(p => p.ThingID == d.otherId));
                    break;
                case CalendarKind.Walls:
                case CalendarKind.NewCrop:
                case CalendarKind.FirstTrade:
                case CalendarKind.Foal:
                    list.AddRange(home.Where(p => p.ThingID == d.pawnId && !p.DevelopmentalStage.Juvenile()));
                    break;
                case CalendarKind.Companion:
                    list.AddRange(home.Where(p => p.ThingID == d.otherId));
                    list.AddRange(home.Where(p => p.ThingID != d.otherId && d.knew.Contains(p.ThingID)).InRandomOrder().Take(1));
                    break;
                case CalendarKind.CampGift:
                case CalendarKind.Rescue:
                case CalendarKind.Ambition:
                    list.AddRange(home.Where(p => p.ThingID == d.pawnId && !p.DevelopmentalStage.Juvenile()));
                    list.AddRange(home.Where(p => p.ThingID != d.pawnId && d.knew.Contains(p.ThingID) && !p.DevelopmentalStage.Juvenile()).InRandomOrder().Take(1));
                    break;
                case CalendarKind.Situation:
                    list.AddRange(home.Where(p => d.knew.Contains(p.ThingID) && !p.DevelopmentalStage.Juvenile()).InRandomOrder().Take(2));
                    break;
            }
            foreach (var p in home.InRandomOrder())
            {
                if (list.Count >= 2) break;
                if (!list.Contains(p)) list.Add(p);
            }
            return list;
        }

        private static void Journals(CalendarDay d, Map map, List<Pawn> home, int years)
        {
            var comp = CouncilGameComponent.Instance;
            if (comp == null) return;
            string pool = "Council_Journal_Cal_" + LinesKey(d);
            foreach (var w in Writers(d, home))
            {
                var tags = Tags(d, years, map);
                var args = Args(d, years, map);
                if (d.kind == CalendarKind.Wedding)
                {
                    var spouse = FindOurs(w.ThingID == d.pawnId ? d.otherId : d.pawnId);
                    if (spouse == null) continue;
                    args.Add(spouse.Named("OTHER"));
                }
                if (d.kind == CalendarKind.Death && d.kin.Contains(w.ThingID)) tags.Add("kin");
                // One brought home writes as themselves; a friend of theirs as the one who waited.
                if (d.kind == CalendarKind.Rescue && w.ThingID != d.pawnId) tags.Add("friend");
                comp.journals.WriteTagged(w, pool, tags.ToArray(), null, args.ToArray());
            }
        }

        // ---------------- Talk ----------------

        private static bool CanTalk(Pawn p) =>
            p != null && p.Spawned && p.Awake() && !p.Downed && !p.Drafted && !p.InMentalState && !p.DevelopmentalStage.Baby()
            && (p.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false);

        /// <summary>
        /// Through the day a kept day is talked about (two or three conversations in the social log, by those it matters
        /// to most), and the evening before a day, someone brings it up.
        /// </summary>
        private void Talk(Map map, int hour, int today, int year)
        {
            int date = year * CalendarMath.DaysPerYear + today;
            if (talkDate == date && talksLeft > 0 && hour >= 10 && hour <= 21 && Rand.Chance(0.35f))
            {
                var d = Get(talkDayId);
                if (d == null) talksLeft = 0;
                else if (DoTalk(d, map, "Council_Cal_Talk_" + LinesKey(d), YearsOf(d, d.lastYear))) talksLeft--;
            }
            if (eveTalkDate == date || hour < 12 || hour > 20 || !Rand.Chance(0.25f)) return;
            int tomorrowYear = today + 1 >= CalendarMath.DaysPerYear ? year + 1 : year;
            // Not a custom: its question may wait a few days for its weather. Any day that comes tomorrow (as CalendarMath.Due
            // has it, by the year it last came round): a god's festival in its first year too.
            var eve = days.Where(x => x.Dated && !x.Custom && !x.Personal && CalendarMath.DaysUntil(today, x.day) == 1 && x.lastYear < tomorrowYear)
                .OrderByDescending(x => x.Standing).FirstOrDefault();
            // Brought up once that evening, by two who are together (tried again at a later hour if nobody is).
            if (eve == null || DoTalk(eve, map, "Council_Cal_Talk_Eve", YearsOf(eve, tomorrowYear))) eveTalkDate = date;
        }

        private static bool DoTalk(CalendarDay d, Map map, string pool, int years)
        {
            var home = AtHome(map).Where(CanTalk).ToList();
            if (home.Count < 2) return false;
            Pawn a = null, b = null;
            var tags = Tags(d, years, map);
            bool personal = pool != "Council_Cal_Talk_Eve" && LinesKey(d) == d.kind.ToString();
            switch (d.kind)
            {
                case CalendarKind.Death:
                case CalendarKind.Battle:
                case CalendarKind.Homecoming:
                case CalendarKind.GreatHunt:
                case CalendarKind.Situation:
                    a = home.Where(p => d.knew.Contains(p.ThingID)).RandomElementWithFallback();
                    break;
                case CalendarKind.CampGift:
                case CalendarKind.Rescue:
                case CalendarKind.Ambition:
                    a = home.FirstOrDefault(p => p.ThingID == d.pawnId) ?? home.Where(p => d.knew.Contains(p.ThingID)).RandomElementWithFallback();
                    break;
                case CalendarKind.FirstChild:
                case CalendarKind.Companion:
                    a = home.FirstOrDefault(p => p.ThingID == d.otherId);
                    break;
                case CalendarKind.Foal:
                    a = home.FirstOrDefault(p => p.ThingID == d.pawnId);
                    break;
                case CalendarKind.Birthday:
                case CalendarKind.Arrival:
                    // Good wishes go to the one whose day it is, from a friend: no talk without them.
                    b = home.FirstOrDefault(p => p.ThingID == d.pawnId);
                    if (b == null) return false;
                    a = home.Where(p => p != b).OrderByDescending(p => p.relations?.OpinionOf(b) ?? 0).FirstOrDefault();
                    if (a == null) return false;
                    break;
                case CalendarKind.Wedding:
                    a = home.FirstOrDefault(p => p.ThingID == d.pawnId);
                    b = home.FirstOrDefault(p => p.ThingID == d.otherId);
                    if (a == null) a = b;
                    if (a == b) b = null;
                    // The wedding's own lines are about one of the couple; with both there, about the two of them.
                    if (a == null && personal) return false;
                    if (a != null && b != null) tags.Add("couple");
                    break;
            }
            if (a == null) a = home.RandomElement();
            if (b == null || b == a)
                b = home.Where(p => p != a).OrderByDescending(p => SocialLog.Near(a, p) ? 2f : 0f).ThenByDescending(p => d.knew.Contains(p.ThingID) ? 1f : 0f).ThenBy(_ => Rand.Value).FirstOrDefault();
            // Only a talk between two who are really together counts; otherwise it comes up at a later hour.
            if (b == null || !Together.Can(a, b)) return false;
            string line = Flavor.FromPool(pool, a, null, null, tags.ToArray());
            if (line.NullOrEmpty()) return false;
            SocialLog.Add(a, b, Fill(line, d, years, map, a, b));
            return true;
        }

        // ---------------- The founding event ----------------

        /// <summary>
        /// The founding day with Rimfolk events on: the founding event's letter is the day's. Whatever the colony chose
        /// there (a feast, a quiet supper, the founding story) shows in its memories, and keeps the day.
        /// </summary>
        private void WatchFoundingEvent(Map map, int now)
        {
            var d = Get("founding");
            if (d == null)
            {
                foundingWaitUntil = -1;
                return;
            }
            var feast = DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Evt_FoundingFeast");
            var supper = DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Evt_FoundingDay");
            // The event's answer may have come the day before the calendar's own date (its days are the game's, the calendar's
            // the home's): any of its memories from the last few days.
            bool marked = AtHome(map).Any(p => p.needs?.mood?.thoughts?.memories?.Memories?.Any(m => m != null && (m.def == feast || m.def == supper) && m.age < FoundingMarkTicks) ?? false);
            if (marked)
            {
                foundingWaitUntil = -1;
                KeepDay(d, foundingWaitYear, map, null, false, true);
                return;
            }
            if (now <= foundingWaitUntil) return;
            // The founding event didn't come in its days (its events off, a fight through them, a question waiting): the
            // calendar keeps the day itself, with its own letter, at a daytime hour with nothing hostile about; past its
            // grace, the day is spent without blame, as any day nobody could mark.
            if (!CalendarMath.FoundingFallsBack(now, foundingWaitUntil))
            {
                foundingWaitUntil = -1;
                if (!d.Personal) Tell.Minor(NewsKind.Colony, Importance.Notable, map, "CC_Cal_Missed".Translate(d.label.CapitalizeFirst()).Resolve(), null, MessageTypeDefOf.NeutralEvent);
                return;
            }
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < 9 || hour > 20 || MapFacts.ThreatOn(map) || LetterWaiting(map)) return;
            foundingWaitUntil = -1;
            var home = AtHome(map);
            if (home.Count == 0) return;
            SendLetter(d, foundingWaitYear, map, home, YearsOf(d, foundingWaitYear));
        }

        /// <summary>The founding event's answer counts for the day from this long before the day came round.</summary>
        private const int FoundingMarkTicks = GenDate.TicksPerDay * 3;

        /// <summary>A day's letter of this colony still waiting (one of another colony's doesn't hold it back).</summary>
        private static bool LetterWaiting(Map map) =>
            Find.LetterStack.LettersListForReading.Any(l => l is ChoiceLetter_CalendarDay c && !c.resolved && Homes.HoldsBack(Homes.MapOf(c.home), map));

        // ---------------- Ideology ----------------

        private static string IdeoName()
        {
            try
            {
                return Faction.OfPlayer?.ideos?.PrimaryIdeo?.name ?? "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// With Ideology, the colony's own rite for a day like this, if its faith has one: a funeral rite for a remembrance,
        /// a feast, party, dance or festival the colony can hold any time for a feast or games. Read only, never started
        /// by Rimfolk: the letter suggests it, and the player holds it from the ritual's spot.
        /// </summary>
        public static Precept_Ritual RitualFor(DayWay way)
        {
            if (!ModsConfig.IdeologyActive || way == DayWay.Personal || way == DayWay.Rest || way == DayWay.Gifts || way == DayWay.Hunt || way == DayWay.Planting
                || way == DayWay.Faith || way == DayWay.Walk) return null;
            try
            {
                var ideo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
                if (ideo == null) return null;
                foreach (var precept in ideo.PreceptsListForReading)
                {
                    if (!(precept is Precept_Ritual r)) continue;
                    string names = ((r.def?.defName ?? "") + " " + (r.sourcePattern?.defName ?? "") + " " + (r.patternGroupTag ?? "")).ToLowerInvariant();
                    if (way == DayWay.Remembrance)
                    {
                        if (names.Contains("funeral") || names.Contains("memorial")) return r;
                    }
                    else if ((r.isAnytime || r.canBeAnytime) && FeastWords.Any(names.Contains)) return r;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar ritual", e);
            }
            return null;
        }

        // ---------------- The World page ----------------

        /// <summary>
        /// The next few days on the calendars (within five days), for the World page's list of what's coming: each colony's
        /// own (its election and its days, three at most), in the order the homes were founded, each named with more than
        /// one colony.
        /// </summary>
        public static List<WorldNote> Coming(int now)
        {
            var list = new List<WorldNote>();
            var cals = All();
            // No home at all: the election of the council its people carry still comes, as it always did.
            if (cals.Count == 0) AddElection(list, CouncilGameComponent.Instance?.offices?.election, null);
            foreach (var cal in cals) cal.ComingHere(list, now);
            return list;
        }

        /// <summary>Election day, while one is under way (Offices/OfficesElection.cs): on the calendar whatever its setting.</summary>
        private static void AddElection(List<WorldNote> list, Election election, ColonyCalendar cal)
        {
            if (election == null || !ColonyCouncilMod.Settings.offices) return;
            int day = election.ceremony ? election.countTick : election.pollTick;
            list.Add(new WorldNote
            {
                title = Named(cal, (election.ceremony ? "CC_Elect_Cal_Ceremony" : "CC_Elect_Cal_Day").Translate().ToString()),
                text = "CC_Elect_Cal_Coming".Translate(OfficeTracker.ElectionDay(election)).Resolve(),
                icon = Icons.Office,
                color = UiKit.Gold,
                due = day,
                click = Open(cal, "Decrees")
            });
        }

        /// <summary>This colony's election and its next days (three at most).</summary>
        private void ComingHere(List<WorldNote> list, int now)
        {
            int start = list.Count;
            AddElection(list, ColonyState.For(Map)?.offices?.election, this);
            var map = HomeMap;
            if (map == null || !On) return;
            int today = GenLocalDate.DayOfYear(map);
            int year = GenLocalDate.Year(map);
            int hour = GenLocalDate.HourOfDay(map);
            foreach (var d in days.Where(x => x.Dated).OrderBy(x => CalendarMath.DaysUntil(today, x.day)))
            {
                int until = CalendarMath.DaysUntil(today, d.day);
                if (until == 0 || until > 5) continue;
                int occ = today + until >= CalendarMath.DaysPerYear ? year + 1 : year;
                // Whatever comes round (CalendarMath.Due, by the year it last came round): a god's festival or a birthday in its first year too.
                if (d.lastYear >= occ) continue;
                list.Add(new WorldNote
                {
                    title = Named(this, d.label.CapitalizeFirst()),
                    text = "CC_Cal_World_Coming".Translate(WayLabel(d.way), DateText(d.day, map)).Resolve(),
                    tip = d.tradition ? "CC_Cal_Status_Tradition".Translate(d.timesKept).Resolve() : null,
                    icon = CalendarPanel.Icon,
                    color = UiKit.Gold,
                    due = now + until * GenDate.TicksPerDay + (9 - hour) * GenDate.TicksPerHour,
                    click = Open(this, "Calendar")
                });
                if (list.Count - start >= 3) break;
            }
        }

        /// <summary>With more than one colony, the settlement's name before a line about one colony's calendar.</summary>
        private static string Named(ColonyCalendar cal, string text)
        {
            var map = cal?.Map;
            if (map == null || !ColonyState.Several) return text;
            return "CC_Tell_At".Translate(Homes.Name(map).Named("PLACE"), text.Named("TEXT")).Resolve();
        }

        /// <summary>Opens a page of the Council tab; with more than one colony, at the colony it's about.</summary>
        private static Action Open(ColonyCalendar cal, string page)
        {
            var map = cal?.Map;
            return () =>
            {
                if (map != null && ColonyState.Several && Find.CurrentMap != map && Homes.IsHome(map)) Current.Game.CurrentMap = map;
                MainTabWindow_Council.OpenTab(page);
            };
        }
    }

    /// <summary>A day on the colony calendar has come: keep it, keep it with the faith's own rite, or let it pass this year.</summary>
    public class ChoiceLetter_CalendarDay : RimfolkLetter
    {
        public const int KeepChoice = 0;
        public const int RitualChoice = 1;
        public const int PassChoice = 2;

        public string dayId;
        public int occurrence;
        public bool resolved;
        /// <summary>The faith's rite that would suit the day (Ideology), by name; null when there's none.</summary>
        public string ritual;
        /// <summary>That rite as the game knows it (its load id), so the day knows it when it is held; an older letter has none (by name).</summary>
        public string ritualId;
        public string keepLabel;
        /// <summary>The colony whose day it is (its key, <see cref="Homes.KeyOf"/>); an older letter has none (the seat's).</summary>
        public int home = HomesMath.None;
        /// <summary>Kept at supper, another gathering being within two days (the colony's pace, PlayOut/Stage.cs).</summary>
        public bool atSupper;
        /// <summary>The days kept together with it (they fall within three days of it this year), and the year each comes round in.</summary>
        public List<string> withIds = new List<string>();
        public List<int> withYears = new List<int>();

        public override bool CanDismissWithRightClick => false;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly || resolved)
                {
                    yield return Option_Close;
                    yield break;
                }
                yield return Option(keepLabel.NullOrEmpty() ? "CC_Cal_Keep_Feast".Translate().ToString() : keepLabel, KeepChoice);
                if (!ritual.NullOrEmpty()) yield return Option("CC_Cal_KeepRitual".Translate(ritual).Resolve(), RitualChoice);
                yield return Option("CC_Cal_Pass".Translate(), PassChoice);
                yield return Option_Postpone;
            }
        }

        private DiaOption Option(string label, int choice)
        {
            var opt = new DiaOption(label)
            {
                action = () =>
                {
                    // The calendar of the colony whose day it is (an older letter: the seat's).
                    ColonyCalendar.ForLetter(this)?.Resolve(this, choice, false);
                    Find.LetterStack.RemoveLetter(this);
                },
                resolveTree = true
            };
            return opt;
        }

        /// <summary>Unanswered when the time runs out: the day is kept.</summary>
        public override void Removed()
        {
            base.Removed();
            if (!resolved) ColonyCalendar.ForLetter(this)?.Resolve(this, KeepChoice, true);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref dayId, "dayId");
            Scribe_Values.Look(ref occurrence, "occurrence");
            Scribe_Values.Look(ref resolved, "resolved");
            Scribe_Values.Look(ref ritual, "ritual");
            Scribe_Values.Look(ref ritualId, "ritualId");
            Scribe_Values.Look(ref keepLabel, "keepLabel");
            Scribe_Values.Look(ref home, "home", HomesMath.None);
            Scribe_Values.Look(ref atSupper, "atSupper");
            Scribe_Collections.Look(ref withIds, "withIds", LookMode.Value);
            Scribe_Collections.Look(ref withYears, "withYears", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                withIds ??= new List<string>();
                withYears ??= new List<int>();
            }
        }
    }
}
