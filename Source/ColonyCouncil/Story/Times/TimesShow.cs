using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>A time as the player sees it: its words, its picture and its colour, its stretches and what came of it.</summary>
    public sealed class TimeShown
    {
        public string key, label, name, line, tip, span;
        public int stage, start, end;
        public bool running;
        public Faction people;
        public string peopleName;
        public UiKitRegion.Picture picture;
        public Color tone;
        public List<TimeStretch> stretches = new List<TimeStretch>();
        public List<TimeCame> came = new List<TimeCame>();
        public string ending;
    }

    /// <summary>
    /// How the player sees the times (docs/the-times-proposals.md, C): in people's words, never a meter or a countdown. A
    /// short message when a time begins and when it turns to its height, the after in the evening's colony news (behind the
    /// setting "Say when a time begins"), with a place to look at where there is one; the pill with its picture on the World
    /// events and History strips; the History page's timeline of the times past; the Chronicle's seasons opened with their
    /// times; the colonists' talk, the visitors' and the letters' (by the tags the facts service sets), and the year
    /// letter's list. A time of signs is only what people say: never a god's name. The rules are TimesShowMath's; this
    /// reads the game. Nothing here changes what a time is or what it leans.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class TimesShow
    {
        /// <summary>What colonists say of the times (Immersion/StateSpeech.cs).</summary>
        public const string SayPool = "Rimfolk_Pool_SayTimes";

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        /// <summary>The setting "Say when a time begins" (on by default), with the times on.</summary>
        public static bool Says => Times.On && (S?.timesSay ?? true);

        // ================= A stage begins =================

        /// <summary>
        /// A time's stage began (TimesTracker.SetStage): its beginning and the turn to its height as a message in what people
        /// say, its after a smaller line in the evening's colony news; a click goes where there is something to look at.
        /// </summary>
        public static void Turned(TimesTracker t, int from, int to)
        {
            if (t?.current == null || !Says || Current.ProgramState != ProgramState.Playing) return;
            var how = TimesShowMath.Tell(from, to);
            if (how == TimesTell.None) return;
            try
            {
                string key = TimesShowMath.TellKey(t.current, to);
                if (!key.CanTranslate()) return;
                string text = key.Translate(PeopleName(t.people, null).Named("PEOPLE")).Resolve();
                var map = Homes.Seat ?? Find.AnyPlayerHomeMap;
                var look = LookAt(t.current, t.people, map);
                if (how == TimesTell.Message)
                    Tell.Message(NewsKind.World, Importance.Notable, map, text, look, MessageTypeDefOf.NeutralEvent, "times:" + t.current + ":" + to);
                else Tell.Minor(NewsKind.World, Importance.Notable, map, text, look);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: telling a stage", e);
            }
        }

        /// <summary>Where a click on the message goes: the people's nearest town, a raging animal, someone sick, a strange thing; none for the rest.</summary>
        private static LookTargets LookAt(string key, Faction people, Map map)
        {
            switch (key)
            {
                case TimesMath.War:
                case TimesMath.Peoples:
                    var town = NearestTown(people, map);
                    return town != null ? new LookTargets(new GlobalTargetInfo(town)) : null;
                case TimesMath.Beasts:
                    var beast = Homes.All.SelectMany(m => m.mapPawns.AllPawnsSpawned).FirstOrDefault(Raging);
                    return beast != null ? new LookTargets(beast) : null;
                case TimesMath.Sickness:
                    var sick = SickNow().FirstOrDefault();
                    return sick != null ? new LookTargets(sick) : null;
                case TimesMath.OldPowers:
                    var thing = Homes.All.SelectMany(m => m.mapPawns.AllPawnsSpawned).FirstOrDefault(StrangeThing);
                    return thing != null ? new LookTargets(thing) : null;
                default:
                    return null;
            }
        }

        private static Settlement NearestTown(Faction people, Map map)
        {
            if (people == null || people.defeated) return null;
            int home = map?.Tile ?? -1;
            Settlement best = null;
            float bestD = float.MaxValue;
            foreach (var s in Find.WorldObjects.Settlements)
            {
                if (s?.Faction != people) continue;
                float d = home >= 0 ? Find.WorldGrid.ApproxDistanceInTiles(home, s.Tile) : 0f;
                if (d < bestD)
                {
                    best = s;
                    bestD = d;
                }
            }
            return best;
        }

        /// <summary>An animal raging on the colony's land: maddened, or of a hostile people.</summary>
        private static bool Raging(Pawn p) =>
            p != null && !p.Dead && p.RaceProps != null && p.RaceProps.Animal && (p.MentalStateDef != null && p.MentalStateDef.IsAggro || p.Faction != null && p.Faction.HostileTo(Faction.OfPlayer));

        private static bool StrangeThing(Pawn p) =>
            p != null && !p.Dead && p.RaceProps != null && p.RaceProps.IsAnomalyEntity && (p.Faction == null || p.Faction.HostileTo(Faction.OfPlayer));

        /// <summary>The colony's people who are sick now (a sickness that makes one feel sick).</summary>
        private static IEnumerable<Pawn> SickNow()
        {
            foreach (var map in Homes.All)
                foreach (var p in Homes.People(map))
                    if (p?.health?.hediffSet != null && p.health.hediffSet.hediffs.Any(h => h?.def != null && h.def.makesSickThought && h.Visible))
                        yield return p;
        }

        // ================= What came =================

        /// <summary>
        /// One of the time's own events came (TimesTracker.Noted): kept to show beneath it on the timeline, and for the beasts
        /// and the weather, what it brought is the time's picture from now on (the animal, the weather's glyph).
        /// </summary>
        public static void Came(TimesTracker t, IncidentDef def, Map map, int now)
        {
            if (t?.current == null || def == null) return;
            try
            {
                TimesShowMath.Keep(t.came, now, t.stage, def.defName);
                if (t.current == TimesMath.Beasts && map?.mapPawns != null)
                {
                    var beast = map.mapPawns.AllPawnsSpawned.FirstOrDefault(Raging);
                    if (beast?.def != null) t.picture = TimesShowMath.RacePrefix + beast.def.defName;
                }
                else if (t.current == TimesMath.Weather && def.gameCondition != null)
                {
                    string glyph = TimesShowMath.WeatherGlyph(def.gameCondition.defName);
                    if (glyph != null) t.picture = TimesShowMath.WeatherPrefix + glyph;
                }
                dirty = true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: what came", e);
            }
        }

        // ================= Pictures and colours =================

        private static readonly Dictionary<string, Texture2D> glyphs = new Dictionary<string, Texture2D>();

        private static Texture2D Glyph(string name)
        {
            if (name == null) return null;
            if (glyphs.TryGetValue(name, out var tex)) return tex;
            tex = ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/" + name, false) ?? ContentFinder<Texture2D>.Get("ColonyCouncil/Symbols/" + name, false);
            glyphs[name] = tex;
            return tex;
        }

        /// <summary>A time's colour (Rimfolk's UiKit tokens): what it means, harm, worry, the world's, good.</summary>
        public static Color Tone(string key, string kept)
        {
            switch (key)
            {
                case TimesMath.War:
                case TimesMath.Beasts:
                case TimesMath.OldPowers:
                    return UiKit.Danger;
                case TimesMath.Sickness:
                    return UiKit.Sour;
                case TimesMath.HardYears:
                    return UiKit.Soon;
                case TimesMath.Sky:
                    return UiKit.Cool;
                case TimesMath.Plenty:
                    return UiKit.Gold;
                case TimesMath.Weather:
                    return WeatherTone(WeatherGlyphOf(kept));
                case TimesMath.Quiet:
                    return UiKit.Done;
                default:
                    return UiKit.World;
            }
        }

        /// <summary>A stage's shade of the time's colour: early on its way, the heart in full, the after faded.</summary>
        public static Color StageTone(Color tone, int stage) =>
            stage == 0 ? Color.Lerp(tone, UiKit.Faint, 0.4f) : stage == 2 ? Color.Lerp(tone, UiKit.Faint, 0.7f) : stage < 0 ? Color.Lerp(tone, UiKit.Faint, 0.25f) : tone;

        private static Color WeatherTone(string glyph)
        {
            switch (glyph)
            {
                case "WxCold": return UiKit.WxSnow;
                case "WxHeat":
                case "WxNoRain":
                case "WxSolar": return UiKit.WxSun;
                case "WxFlood": return UiKit.WxRain;
                case "WxFog": return UiKit.WxFog;
                case "WxMoon": return UiKit.World;
                default: return UiKit.WxStorm;
            }
        }

        private static string WeatherGlyphOf(string kept) =>
            kept != null && kept.StartsWith(TimesShowMath.WeatherPrefix) ? kept.Substring(TimesShowMath.WeatherPrefix.Length) : null;

        /// <summary>
        /// A time's picture, the game's own where it has one: the people's icon in its colour for a war (and the peoples' time
        /// about one), what falls from the sky, the weather's glyph, the beast that raged (else the land's own hunter), the
        /// medicine the colony would use, the harvest, silver, a star for what people take for signs, the strange.
        /// </summary>
        public static UiKitRegion.Picture PictureOf(string key, Faction people, string kept, Color tone)
        {
            try
            {
                switch (TimesShowMath.PictureOf(key))
                {
                    case TimesPicture.People:
                        return people != null ? UiKitRegion.Of(people) : new UiKitRegion.Picture(Glyph("WevStrife"), tone);
                    case TimesPicture.Peoples:
                        return people != null ? UiKitRegion.Of(people) : new UiKitRegion.Picture(Glyph("WevAffairs"), tone);
                    case TimesPicture.Sky:
                        var chunk = UiKitRegion.Of(ThingDefOf.ShipChunk);
                        return chunk.Has ? chunk : new UiKitRegion.Picture(Glyph("WxFlash"), tone);
                    case TimesPicture.Weather:
                        return new UiKitRegion.Picture(Glyph(WeatherGlyphOf(kept) ?? SeasonGlyph()), tone);
                    case TimesPicture.Beast:
                        var race = RaceOf(kept) ?? LandHunter();
                        return race?.uiIcon != null ? new UiKitRegion.Picture(race.uiIcon, race.uiIconColor) : new UiKitRegion.Picture(Glyph("WxSteps"), tone);
                    case TimesPicture.Sickness:
                        var med = UiKitRegion.Of(Avail.IsPreIndustrial ? ThingDefOf.MedicineHerbal : ThingDefOf.MedicineIndustrial);
                        return med.Has ? med : new UiKitRegion.Picture(Icons.CatHealth, tone);
                    case TimesPicture.Hunger:
                        var crop = UiKitRegion.Of(ThingDefOf.RawPotatoes);
                        return crop.Has ? crop : new UiKitRegion.Picture(Icons.CatFood, tone);
                    case TimesPicture.Plenty:
                        return UiKitRegion.Of(ThingDefOf.Silver);
                    case TimesPicture.Signs:
                        return new UiKitRegion.Picture(Glyph("Star"), tone);
                    case TimesPicture.Strange:
                        return new UiKitRegion.Picture(People.ModActive("ludeon.rimworld.anomaly") ? Icons.CatAnomaly : Glyph("WxMoon"), tone);
                    default:
                        return new UiKitRegion.Picture(Glyph("DayOff") ?? Glyph("WxSun"), tone);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: a picture", e);
                return new UiKitRegion.Picture(Icons.World, tone);
            }
        }

        private static ThingDef RaceOf(string kept) =>
            kept != null && kept.StartsWith(TimesShowMath.RacePrefix) ? DefDatabase<ThingDef>.GetNamedSilentFail(kept.Substring(TimesShowMath.RacePrefix.Length)) : null;

        private static BiomeDef hunterBiome;
        private static ThingDef hunter;

        /// <summary>The land's own hunter: the commonest predator of the seat's biome.</summary>
        private static ThingDef LandHunter()
        {
            var biome = (Homes.Seat ?? Find.AnyPlayerHomeMap)?.Biome;
            if (biome == null) return null;
            if (biome == hunterBiome) return hunter;
            hunterBiome = biome;
            hunter = BiomeAnimals.Of(biome).Where(k => k?.RaceProps != null && k.RaceProps.predator && k.race?.uiIcon != null)
                .OrderByDescending(k => BiomeAnimals.Commonality(biome, k)).FirstOrDefault()?.race;
            return hunter;
        }

        /// <summary>The season's glyph at the seat, when no weather has come yet.</summary>
        private static string SeasonGlyph()
        {
            var map = Homes.Seat ?? Find.AnyPlayerHomeMap;
            if (map == null) return "WxStorm";
            float lat = Find.WorldGrid.LongLatOf(map.Tile).y;
            var q = GenDate.Quadrum(Find.TickManager.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile).x);
            return TimesShowMath.SeasonGlyph((int)q, lat < 0f);
        }

        // ================= The words =================

        /// <summary>The people a time is about by name, else the one kept, else "a people of the region".</summary>
        public static string PeopleName(Faction people, string kept) => people?.Name ?? kept ?? "CC_Times_SomePeople".Translate().Resolve();

        private static string Word(string key, string people) => key.CanTranslate() ? key.Translate(people.Named("PEOPLE")).Resolve() : null;

        // ================= The time now =================

        private static TimeShown now;
        private static int nowVersion = -1, nowDay = -1;
        private static float nowAt = -1f;
        private static bool dirty;

        /// <summary>The time running, as shown (worked out again when it or its stage changes, or every few seconds); null for none.</summary>
        public static TimeShown Now
        {
            get
            {
                if (Current.Game == null) return null;
                int day = Find.TickManager.TicksGame / GenDate.TicksPerDay;
                if (dirty || nowVersion != TimesTracker.Version || nowDay != day || Time.realtimeSinceStartup - nowAt > 5f || nowAt > Time.realtimeSinceStartup)
                {
                    try
                    {
                        now = BuildNow();
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("the times: the time now", e);
                        now = null;
                    }
                    nowVersion = TimesTracker.Version;
                    nowDay = day;
                    nowAt = Time.realtimeSinceStartup;
                    dirty = false;
                    timeline = null;
                }
                return now;
            }
        }

        private static TimeShown BuildNow()
        {
            var t = TimesTracker.Instance;
            var d = Times.Now(out int stage);
            if (t == null || d == null) return null;
            var s = Shown(d.key, stage, t.startTick, Find.TickManager.TicksGame, t.people, null, t.picture, t.marks, t.came, true, null);
            s.line = d.Line(stage, PeopleName(t.people, null));
            s.tip = TipFor(s);
            return s;
        }

        private static TimeShown Shown(string key, int stage, int start, int end, Faction people, string peopleName, string kept, IList<int> marks, IList<string> came, bool running,
            string ending)
        {
            if (people != null && people.defeated && !running) people = null;
            string pn = PeopleName(people, peopleName);
            var s = new TimeShown
            {
                key = key, stage = stage, start = start, end = end, running = running, people = people, peopleName = pn, ending = ending,
                label = Word(TimesShowMath.PillKey(key, stage), pn) ?? key,
                name = Word(TimesShowMath.NameKey(key), pn) ?? key
            };
            s.tone = Tone(key, kept);
            s.picture = PictureOf(key, people, kept, s.tone);
            s.stretches = TimesShowMath.Stretches(marks, start, end);
            s.came = TimesShowMath.Beneath(came, TimesShowMath.MaxCame);
            s.span = running
                ? "CC_Times_SpanNow".Translate(MainTabWindow_Council.DayString(start).Named("FROM")).Resolve()
                : "CC_Times_Span".Translate(MainTabWindow_Council.DayString(start).Named("FROM"), MainTabWindow_Council.DayString(end).Named("TO")).Resolve();
            return s;
        }

        /// <summary>
        /// The pill's tooltip: the time's name and what people say, since when, what came of it lately, and for the times the
        /// player meets most (the weather's, the beasts', a sickness, the strange) what holds the land now; never a meter.
        /// </summary>
        private static string TipFor(TimeShown s)
        {
            var parts = new List<string> { s.name.CapitalizeFirst().Colorize(UiKit.Heading) + "\n" + "CC_Times_StripTip".Translate().Resolve().Colorize(UiKit.Faint) };
            if (!s.line.NullOrEmpty()) parts.Add(s.line);
            parts.Add(s.span.CapitalizeFirst());
            string now = HoldsNow(s.key);
            if (!now.NullOrEmpty()) parts.Add(now);
            if (s.came.Count > 0)
                parts.Add(("CC_Times_Came_" + (s.key == TimesMath.Signs ? "Signs" : "Plain")).Translate(TextUtil.JoinAnd(s.came.Select(CameLabel).ToList()).Named("LIST")).Resolve());
            parts.Add("CC_Times_PillClick".Translate().Resolve().Colorize(UiKit.Faint));
            return string.Join("\n\n", parts);
        }

        /// <summary>What holds the land now, for the times the player meets most: who is sick, which animals rage, the weather that holds, the strange things about.</summary>
        private static string HoldsNow(string key)
        {
            try
            {
                switch (key)
                {
                    case TimesMath.Sickness:
                        var sick = SickNow().Distinct().Take(5).Select(p => p.LabelShort).ToList();
                        return sick.Count > 0 ? "CC_Times_Now_Sick".Translate(TextUtil.JoinAnd(sick).Named("LIST")).Resolve() : "CC_Times_Now_NoneSick".Translate().Resolve();
                    case TimesMath.Beasts:
                        var raging = Homes.All.SelectMany(m => m.mapPawns.AllPawnsSpawned).Where(Raging).ToList();
                        if (raging.Count == 0) return null;
                        var kinds = raging.GroupBy(p => p.kindDef).OrderByDescending(g => g.Count()).Take(3)
                            .Select(g => g.Count() == 1 ? g.First().KindLabelIndefinite() : g.Count() + " " + g.Key.GetLabelPlural()).ToList();
                        return "CC_Times_Now_Beasts".Translate(TextUtil.JoinAnd(kinds).Named("LIST")).Resolve();
                    case TimesMath.Weather:
                        var held = Conditions().Select(c => c.LabelCap.ToString()).Distinct().Take(3).ToList();
                        return held.Count > 0 ? "CC_Times_Now_Weather".Translate(TextUtil.JoinAnd(held).Named("LIST")).Resolve() : null;
                    case TimesMath.OldPowers:
                        int n = Homes.All.SelectMany(m => m.mapPawns.AllPawnsSpawned).Count(StrangeThing);
                        return n > 0 ? "CC_Times_Now_Strange".Translate().Resolve() : null;
                    default:
                        return null;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: what holds now", e);
                return null;
            }
        }

        private static IEnumerable<GameCondition> Conditions()
        {
            var world = Find.World?.gameConditionManager?.ActiveConditions;
            if (world != null)
                foreach (var c in world)
                    if (c != null && !c.Permanent)
                        yield return c;
            foreach (var map in Homes.All)
            {
                var list = map?.gameConditionManager?.ActiveConditions;
                if (list == null) continue;
                foreach (var c in list)
                    if (c != null && !c.Permanent)
                        yield return c;
            }
        }

        /// <summary>An event a time kept, by the game's own name for it.</summary>
        public static string CameLabel(TimeCame c)
        {
            var def = DefDatabase<IncidentDef>.GetNamedSilentFail(c.defName);
            return def != null && !def.label.NullOrEmpty() ? def.LabelCap.ToString() : c.defName;
        }

        // ================= The times past =================

        private static List<TimeShown> timeline;

        /// <summary>Every time kept, oldest first, the running one last; worked out again with the time now.</summary>
        public static List<TimeShown> Timeline
        {
            get
            {
                var cur = Now;
                if (timeline != null) return timeline;
                var list = new List<TimeShown>();
                try
                {
                    var t = TimesTracker.Instance;
                    if (t != null)
                    {
                        foreach (var h in t.history)
                        {
                            if (h?.key == null || TimesDef.ByKey(h.key) == null) continue;
                            var s = Shown(h.key, LastStage(h.marks), h.start, h.end, h.people, h.peopleName, h.picture, h.marks, h.came, false, h.ending);
                            s.tip = s.name.CapitalizeFirst() + "\n" + s.span.CapitalizeFirst();
                            list.Add(s);
                        }
                    }
                    if (cur != null) list.Add(cur);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("the times: the times past", e);
                }
                timeline = list;
                return timeline;
            }
        }

        private static int LastStage(List<int> marks) => marks != null && marks.Count >= 2 ? marks[marks.Count - 2] : -1;

        /// <summary>A stage's word and its days on the timeline ("at its height, 18 days").</summary>
        public static string StageDays(int stage, int ticks) =>
            "CC_Times_StageDays".Translate(TimesShowMath.StageWordKey(stage).Translate().Named("STAGE"), DaysWord(TimesShowMath.Days(ticks)).Named("DAYS")).Resolve();

        /// <summary>"1 day", "18 days".</summary>
        public static string DaysWord(int days) => days == 1 ? "CC_Times_OneDay".Translate().Resolve() : "CC_Times_Days".Translate(days.Named("DAYS")).Resolve();

        // ================= Seasons =================

        /// <summary>What turns a game tick into a local absolute one at the seat (the game's start and the seat's longitude).</summary>
        public static long Offset
        {
            get
            {
                var map = Homes.Seat ?? Find.AnyPlayerHomeMap;
                float lon = map != null ? Find.WorldGrid.LongLatOf(map.Tile).x : 0f;
                return GenDate.TickGameToAbs(0) + GenDate.LocalTicksOffsetFromLongitude(lon);
            }
        }

        public static int SeasonOf(int tick, long offset) => TimesShowMath.SeasonIndex(tick + offset);

        /// <summary>A season's name as the game's calendar says it: "Aprimay 5502".</summary>
        public static string SeasonLabel(int season) =>
            "CC_Times_Season".Translate(((Quadrum)(((season % 4) + 4) % 4)).Label().Named("QUADRUM"), (5500 + Mathf.FloorToInt(season / 4f)).Named("YEAR")).Resolve();

        private static readonly Dictionary<int, List<TimeShown>> seasons = new Dictionary<int, List<TimeShown>>();
        private static int seasonsVersion = -1, seasonsDay = -1;

        /// <summary>
        /// The times of a season, for the Chronicle's season heading: each that ran in it at the stage it showed most there
        /// (its words and picture at that stage). Empty for a season with none.
        /// </summary>
        public static List<TimeShown> OfSeason(int season, long offset)
        {
            int day = Current.Game == null ? -1 : Find.TickManager.TicksGame / GenDate.TicksPerDay;
            if (seasonsVersion != TimesTracker.Version || seasonsDay != day)
            {
                seasons.Clear();
                seasonsVersion = TimesTracker.Version;
                seasonsDay = day;
            }
            if (seasons.TryGetValue(season, out var have)) return have;
            var list = new List<TimeShown>();
            try
            {
                int from = (int)(TimesShowMath.SeasonStart(season) - offset), to = (int)(TimesShowMath.SeasonStart(season + 1) - offset);
                foreach (var s in Timeline)
                {
                    int at = TimesShowMath.StageWithin(s.stretches, from, to);
                    if (at == -2) continue;
                    var shown = s.stage == at || at < 0 ? s : Restaged(s, at);
                    list.Add(shown);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: a season's", e);
            }
            seasons[season] = list;
            return list;
        }

        private static TimeShown Restaged(TimeShown s, int stage) =>
            new TimeShown
            {
                key = s.key, stage = stage, start = s.start, end = s.end, running = s.running, people = s.people, peopleName = s.peopleName, picture = s.picture, tone = s.tone,
                stretches = s.stretches, came = s.came, name = s.name, span = s.span, ending = s.ending,
                label = Word(TimesShowMath.PillKey(s.key, stage), s.peopleName) ?? s.label, tip = s.tip
            };

        // ================= The talk =================

        /// <summary>
        /// A colonist's look now and then brings the time the region is in (Immersion/StateSpeech.cs): its tags, and the people
        /// it is about as {PEOPLE}; null at no home, with no time, or most hours.
        /// </summary>
        public static string[] SayTags(Map map, out string people)
        {
            people = null;
            if (map == null || !Homes.IsHome(map)) return null;
            var d = Times.Now(out int stage);
            if (d == null || !Rand.Chance(TimesShowMath.SayChance(d.key, stage))) return null;
            people = PeopleName(TimesTracker.Instance?.people, null);
            return TimesShowMath.Tags(d.key, stage);
        }

        /// <summary>The time as the facts service tells it to visitors' and letters' lines: its key, stage and people; false for none.</summary>
        public static bool Told(out string key, out int stage, out Faction people)
        {
            key = null;
            people = null;
            var d = Times.Now(out stage);
            if (d == null) return false;
            key = d.key;
            people = TimesTracker.Instance?.people;
            return true;
        }

        // ================= The year letter =================

        /// <summary>The times the colony went through this year, for its year letter: "People spoke of ... this year." and what they say now.</summary>
        public static string YearLines(int sinceTick)
        {
            var t = TimesTracker.Instance;
            if (t == null || !Times.On) return null;
            var bits = new List<string>();
            foreach (var h in t.history)
                if (h?.key != null && h.end >= sinceTick)
                    bits.Add(Word(TimesShowMath.YearKey(h.key), PeopleName(h.people != null && !h.people.defeated ? h.people : null, h.peopleName)));
            var d = Times.Now(out _);
            if (d != null) bits.Add(Word(TimesShowMath.YearKey(d.key), PeopleName(t.people, null)));
            bits = bits.Where(b => !b.NullOrEmpty()).Distinct().ToList();
            if (bits.Count == 0) return null;
            string text = "CC_Year_TimesSpoke".Translate(TextUtil.JoinAnd(bits).Named("LIST")).Resolve();
            string line = Times.Line(out _);
            if (!line.NullOrEmpty()) text += " " + "CC_Year_TimesNow".Translate(line.UncapitalizeFirst().Named("LINE")).Resolve();
            return text;
        }
    }
}
