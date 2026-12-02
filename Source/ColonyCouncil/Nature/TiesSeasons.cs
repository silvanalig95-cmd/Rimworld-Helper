using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// E1, the gods in the seasons (docs/design/living-land-ties.md; the player, 28 November 2026: "some say Helios is angry"
    /// in a drought summer, Selene in a long winter). When the land's climate tells a season's or a year's extreme
    /// (LandClimate.ExtremeBegan), the colony may read it as a god's temper, through the gods' hands (GodHands.ShowWith): a
    /// believer says whose anger (or gift) they take it for, by the name they know it by, in a line of the season's own; a
    /// scoffer may answer; the colony's book keeps it as they saw it (maybe wrongly). While it lasts and a few days after, the
    /// keeper's reading of that god's temper leans on it (Gods/GodTemper.cs: words only, said as some say, "since the very dry
    /// summer began"), and the gods whose shapes are stirred by a drought, a hard winter or the heat are drawn a little nearer
    /// in such a season (Gods/GodNear.cs). In a drought or a long winter the council is asked for a rite or an offering
    /// (Rimfolk_Ties_HardSeasonRite); a rite to a god people hold to keep the rain (or the cold) may be followed at first light
    /// by rain (or the cold snap breaking), as the god's hidden standing and nearness allow. Once in a lifetime is the
    /// climate's own (its believer's word, LandClimate.SignOfGods), and is not read twice.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class TiesSeasons
    {
        public const string Pool = "Rimfolk_Ties_Pool_Season";

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        static TiesSeasons()
        {
            LandClimate.ExtremeBegan += Began;
            LandClimate.ExtremeEnded += Ended;
        }

        /// <summary>"a very dry summer" as "the very dry summer", for the lines and the book.</summary>
        public static string The(string label)
        {
            if (label.NullOrEmpty()) return "";
            string s = label;
            if (s.StartsWith("a ")) s = s.Substring(2);
            else if (s.StartsWith("an ")) s = s.Substring(3);
            else return s;
            return Find.ActiveLanguageWorker.WithDefiniteArticle(s);
        }

        // ================= A hard season told =================

        private static void Began(Map map, ClimateExtreme x)
        {
            if (x == null || map == null || !Homes.IsHome(map) || x.scope == ExtremeScope.Rare) return;
            var book = TiesBook.Instance;
            if (book == null) return;
            var c = LandClimate.SeasonNow(map);
            var r = TiesMath.ReadingOf(x.scope, x.seasonKind, x.yearKind, c.role);
            if (!r.Valid) return;
            int now = Now;
            var rec = new TiesSeasonRec
            {
                home = Homes.KeyOf(map), from = now, year = x.year, quadrum = x.quadrum, kind = r.kind, hard = r.hard, severe = TiesMath.Severe(x.scope), tag = r.tag,
                label = x.label ?? ""
            };
            if (Gods.On) Read(map, r, rec, now);
            book.AddReading(rec);
        }

        /// <summary>The believers' word on it, through the gods' hands; the god they named (or, with nobody to say it now, the god the colony prays to among those tied to it) kept with the reading.</summary>
        private static void Read(Map map, TiesReading r, TiesSeasonRec rec, int now)
        {
            try
            {
                var truth = r.gods.Select(Gods.ByKey).FirstOrDefault(g => g != null);
                var lore = GodLore.Instance;
                if (truth == null || lore == null) return;
                rec.truth = truth.id;
                int home = Homes.KeyOf(map);
                int lastGod = lore.lastHand.TryGetValue(truth.Key, out int lg) ? lg : -1;
                int lastAny = lore.lastHandAt.TryGetValue(home, out int la) ? la : -1;
                string season = The(rec.label);
                if (GodHandsMath.Remarked(lastGod, lastAny, now, TiesMath.ReadChance, Rand.Value, GenDate.TicksPerDay))
                {
                    Pawn by = null;
                    bool shown = GodHands.ShowWith(map, truth, r.kind, rec.label, now,
                        (g, p) =>
                        {
                            by = p;
                            return Line(p, g, g == null ? "unnamed" : "named", r.tag, season);
                        },
                        (g, p) => Line(p, g, "scoff", r.tag, season), out var taken);
                    if (shown)
                    {
                        rec.god = taken?.id ?? -1;
                        rec.by = by?.LabelShort ?? "";
                        return;
                    }
                }
                var prayed = Worship.PrayedTo(map).FirstOrDefault(g => r.gods.Contains(g.Key));
                if (prayed != null) rec.god = prayed.id;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: a season read as a god's temper", e);
            }
        }

        /// <summary>A line of the season's own for a believer ("named", "unnamed") or a scoffer ("scoff"), by the speaker's name for the god.</summary>
        private static string Line(Pawn p, God g, string role, string tag, string season) =>
            Worship.LineWith(Pool, p, g, null, new[] { season.Named("SEASON") }, role, tag);

        private static void Ended(Map map, ClimateExtreme x)
        {
            if (x == null || map == null || x.scope != ExtremeScope.Season) return;
            var book = TiesBook.Instance;
            if (book == null) return;
            int home = Homes.KeyOf(map), now = Now;
            var list = book.Readings();
            bool changed = false;
            foreach (var r in list)
            {
                if (r.home != home || r.severe || r.until >= 0 || r.year != x.year || r.quadrum != x.quadrum) continue;
                r.until = now + TiesMath.AfterDays * GenDate.TicksPerDay;
                changed = true;
            }
            if (changed) book.SaveReadings(list);
        }

        /// <summary>The reading going on at a home (the newest), or null.</summary>
        public static TiesSeasonRec Reading(Map map)
        {
            var book = TiesBook.Instance;
            if (book == null || map == null) return null;
            int home = Homes.KeyOf(map), now = Now;
            return book.Readings().LastOrDefault(r => r.home == home && r.Open(now));
        }

        /// <summary>A reading changed (asked, answered): saved back.</summary>
        public static void Update(TiesSeasonRec rec)
        {
            var book = TiesBook.Instance;
            if (book == null || rec == null) return;
            var list = book.Readings();
            int i = list.FindIndex(r => r.home == rec.home && r.from == rec.from && r.tag == rec.tag);
            if (i < 0) return;
            list[i] = rec;
            book.SaveReadings(list);
        }

        // ================= The keeper's reading, and the gods drawn near =================

        /// <summary>
        /// Gods/GodTemper.cs: the god's true standing the keeper reads toward, leaned while the colony takes a hard season for
        /// this god's temper (<paramref name="lean"/>: then said as some say). The reading is noted, so its words can say which
        /// season it leans on.
        /// </summary>
        public static int KeeperTruth(God g, int truth, int now, out bool lean)
        {
            lean = false;
            var book = TiesBook.Instance;
            if (book == null || g == null) return truth;
            try
            {
                var rec = book.Readings().LastOrDefault(r => r.god == g.id && r.Open(now) && r.kind != HandKind.Sign);
                TiesBook.Remove(book.temper, g.id);
                if (rec == null) return truth;
                lean = true;
                TiesBook.Add(book.temper, g.id, now + "~" + (int)rec.kind + "~" + rec.label, TiesMath.MaxTemper);
                return TiesMath.Tilted(truth, rec.kind, rec.severe, rec.answered);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the keeper's reading", e);
                return truth;
            }
        }

        /// <summary>Gods/GodTemper.cs: the words a reading leaned on a season adds ("since the very dry summer began"), or null.</summary>
        public static string TemperWords(God g, int readTick, int band)
        {
            var book = TiesBook.Instance;
            if (book == null || g == null) return null;
            string v = TiesBook.Of(book.temper, g.id);
            if (v.NullOrEmpty()) return null;
            var p = v.Split('~');
            if (p.Length < 3 || !int.TryParse(p[0], out int tick) || tick != readTick || !int.TryParse(p[1], out int kind)) return null;
            if (!TiesMath.BandFits(band, (HandKind)kind) || p[2].NullOrEmpty()) return null;
            return "CC_Ties_TemperSince".Translate(The(p[2]).Named("SEASON")).Resolve();
        }

        /// <summary>Gods/GodNear.cs: how strongly the season draws the gods this stir moves (0 to 1), with the climate working on the land.</summary>
        public static float Stir(Map map, GodStir s)
        {
            if (map == null || !LandClimate.Works(map)) return 0f;
            var c = LandClimate.SeasonNow(map);
            return TiesMath.Stir(s, c.kind, c.extreme, c.role, c.yearKind);
        }

        // ================= A hard season now =================

        /// <summary>A drought on the land now: the season reads as a dry spell (LandWet), a drought is on, or the season or year is dry beyond the usual.</summary>
        public static bool Drought(Map map)
        {
            if (map == null) return false;
            if (LandWet.Drought(map)) return true;
            if (LandMath.State(LandWet.SeasonWet(map)) == LandWetness.Dry) return true;
            if (!LandClimate.Works(map)) return false;
            var c = LandClimate.SeasonNow(map);
            return c.yearKind == YearKind.Drought || c.kind == SeasonKind.Dry && c.extreme;
        }

        // ================= The answer at first light =================

        /// <summary>A rite or an offering in a hard season (the council's answer): kept in the book, the reading eased, and its chance of an answer at first light.</summary>
        public static void Answered(Map map, God g, TiesSeasonRec rec, TiesHard hard, bool offering)
        {
            var book = TiesBook.Instance;
            if (book == null || map == null || g == null) return;
            try
            {
                if (rec != null && !rec.answered)
                {
                    rec.answered = true;
                    Update(rec);
                }
                string what = hard == TiesHard.Winter ? "cold" : hard == TiesHard.Drought ? "rain" : null;
                if (what == null) return;
                bool keeps = what == "rain" ? TiesMath.KeepsRain(g.Key) || (GodWorshipDef.For(g)?.rainKeeper ?? false) : TiesMath.KeepsCold(g.Key);
                float chance = TiesMath.AnswerChance(keeps, GodWorshipDef.Moved(g), (int)Gods.Favour(g, map), GodNear.Near(g, map), offering);
                if (chance <= 0f) return;
                int hour = GenLocalDate.HourOfDay(map);
                // The rite is said in the evening (17 to 21): its answer comes at the first dawn after it.
                int toDawn = (24 - hour + TiesMath.DawnHour) % 24;
                if (toDawn < 9) toDawn += 24;
                var list = book.Answers();
                list.RemoveAll(a => a.home == Homes.KeyOf(map));
                list.Add(new TiesAnswerRec
                {
                    home = Homes.KeyOf(map), god = g.id, at = Now + toDawn * GenDate.TicksPerHour, chance = (int)(chance * 100f), what = what
                });
                book.SaveAnswers(list);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: a rite answered", e);
            }
        }

        // ================= The ties' hour =================

        /// <summary>The ties' hour (TiesBook's own slot): readings let go, the rites' first light, the fields' seasons, the water drawn.</summary>
        internal static void Hourly(TiesBook book, int now)
        {
            Safe("the readings", () => Prune(book, now));
            Safe("first light", () => Dawn(book, now));
            Safe("the fields", () => TiesLand.Fields(book, now));
            Safe("the water drawn", () => book.drawn.RemoveAll(s => !TiesMath.PairOf(s, out _, out string v) || !int.TryParse(v, out int until) || now > until));
        }

        private static void Safe(string what, Action a)
        {
            try
            {
                a();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: " + what, e);
            }
        }

        /// <summary>A year's reading lasts its year (and a few days); a season's was given an end when it ended; past it, let go.</summary>
        private static void Prune(TiesBook book, int now)
        {
            var list = book.Readings();
            bool changed = false;
            foreach (var r in list)
            {
                if (!r.severe || r.until >= 0) continue;
                var map = Homes.MapOf(r.home);
                if (map != null && GenLocalDate.Year(map) == r.year) continue;
                r.until = now + TiesMath.AfterDays * GenDate.TicksPerDay;
                changed = true;
            }
            changed |= list.RemoveAll(r => r.until >= 0 && now > r.until) > 0;
            if (changed) book.SaveReadings(list);
        }

        /// <summary>The rites' answers at first light: rain on the dry land, or the cold snap broken, at their chance; nothing said of why.</summary>
        private static void Dawn(TiesBook book, int now)
        {
            var list = book.Answers();
            if (list.Count == 0) return;
            bool changed = false;
            foreach (var a in list.ToList())
            {
                if (now < a.at) continue;
                var map = Homes.MapOf(a.home);
                int hour = map != null ? GenLocalDate.HourOfDay(map) : 0;
                if (map != null && hour >= TiesMath.DawnHour - 1 && hour <= TiesMath.DawnHour + 3 && now - a.at < GenDate.TicksPerDay / 2)
                {
                    if (Rand.Chance(a.chance / 100f)) Answer(map, Gods.ById(a.god), a);
                }
                else if (now - a.at < GenDate.TicksPerDay / 2) continue;
                list.Remove(a);
                changed = true;
            }
            if (changed) book.SaveAnswers(list);
        }

        private static void Answer(Map map, God g, TiesAnswerRec a)
        {
            // A long winter: the game's cold snap broken where one is on, else the land's own hard cold eased for the day.
            string told = a.what;
            bool came;
            if (a.what == "rain") came = Rain(map);
            else if (ColdBroken(map)) came = true;
            else
            {
                came = LandClimate.EaseCold(map);
                told = "coldeased";
            }
            if (!came) return;
            Tell.Minor(NewsKind.Land, Importance.Notable, map, ("CC_Ties_Dawn_" + told).Translate().Resolve(), null, MessageTypeDefOf.PositiveEvent);
            // A believer of the god says it was answered, and the book keeps it as their belief.
            if (g == null || !Gods.On) return;
            var p = map.mapPawns.FreeColonistsSpawned.Where(x => x.Awake() && !x.Downed && !x.InMentalState && !x.Drafted && Worship.Ours(x) && !Worship.Scoffer(x)
                                                                && PawnGods.HoldOf(x, g) >= PawnGodsMath.LeansFrom && !PawnGods.Dreads(x, g))
                .OrderByDescending(x => PawnGods.HoldOf(x, g)).FirstOrDefault();
            if (p == null) return;
            string line = Worship.LineWith(Pool, p, g, null, null, "named", a.what == "rain" ? "rainafter" : "coldbroke");
            // apart: a believer's word on the weather everyone at home can see, said to nobody in particular.
            if (!line.NullOrEmpty()) Speech.Say(p, line);
            GodLore.Believes(p, g, ("CC_Ties_Belief_" + a.what).Translate(Worship.Called(g, p).Named("GOD")).Resolve());
        }

        /// <summary>The land's own rain, for some hours, where it can rain now (nothing holding the rain off, a rain the land has at this warmth).</summary>
        private static bool Rain(Map map)
        {
            if (map.weatherDecider == null || map.weatherDecider.ForcedWeather != null || WeatherDynamics.WeatherMakerOn(map) || TutorSystem.TutorialMode) return false;
            if (map.gameConditionManager.ActiveConditions.Any(c => c?.def != null && c.def.preventRain)) return false;
            float temp = map.mapTemperature.OutdoorTemp;
            var rains = map.Biome?.baseWeatherCommonalities?.Where(r => r?.weather != null && r.commonality > 0f && WeatherDynamics.KindOf(r.weather) == WeatherKind.Rain
                                                                        && r.weather.temperatureRange.Includes(temp)).Select(r => r.weather).ToList();
            if (rains == null || rains.Count == 0) return false;
            if (WeatherDynamics.KindOf(map.weatherManager.curWeather) == WeatherKind.Rain) return false;
            WeatherDynamics.ForgetForecast(map);
            map.weatherManager.TransitionTo(rains.RandomElement());
            WeatherDynamics.SetDuration(map, Rand.RangeInclusive(TiesMath.RainHoursMin, TiesMath.RainHoursMax) * GenDate.TicksPerHour);
            return true;
        }

        /// <summary>A cold snap on the land ended (the game's own condition).</summary>
        private static bool ColdBroken(Map map)
        {
            var snap = map.gameConditionManager.GetActiveCondition(GameConditionDefOf.ColdSnap);
            if (snap == null || snap.Permanent) return false;
            snap.End();
            return true;
        }

        // ================= Dev =================

        /// <summary>Dev: this season read as a god's temper now, as if its extreme had just been told (any season, as a dry one if it is ordinary).</summary>
        internal static string DevRead(Map map)
        {
            var c = LandClimate.SeasonNow(map);
            var kind = c.kind == SeasonKind.Ordinary ? SeasonKind.Dry : c.kind;
            var x = new ClimateExtreme
            {
                scope = ExtremeScope.Season, seasonKind = kind, year = GenLocalDate.Year(map), quadrum = GenLocalDate.DayOfYear(map) / WeatherMath.QuarterDays,
                label = LandClimate.Phrase(kind, true, Math.Max(1, c.role), LandClimate.SeasonLabel(map, c))
            };
            var lore = GodLore.Instance;
            if (lore != null)
            {
                lore.lastHand.Clear();
                lore.lastHandAt.Remove(Homes.KeyOf(map));
            }
            Began(map, x);
            var r = Reading(map);
            return r == null ? "not read (no season, or the ties' book missing)." : "read: " + r.tag + ", god " + (Gods.ById(r.god)?.Key ?? "none") + (r.by.NullOrEmpty() ? ", nobody said it" : ", said by " + r.by) + ".";
        }

        /// <summary>Dev: the rites' answers come at the next hour.</summary>
        internal static string DevDawn(Map map)
        {
            var book = TiesBook.Instance;
            if (book == null) return "no ties' book.";
            var list = book.Answers();
            foreach (var a in list) a.at = Now;
            book.SaveAnswers(list);
            return list.Count + " answer(s) due.";
        }
    }
}
