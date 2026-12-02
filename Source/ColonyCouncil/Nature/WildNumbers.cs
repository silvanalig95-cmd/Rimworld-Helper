using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// C1, numbers that boom and crash (docs/design/living-land-life.md). Each season's turn, every wild kind followed on a
    /// home map moves by the season behind it (the land's climate, Weather/LandClimate.cs, and what the land showed: green,
    /// brown, deep snow, a drought), its hunters or its prey, and what the colony took of it (<see cref="WildMath.Season"/>).
    /// The numbers steer the game's own wild animal spawner (Nature/WildPatches.cs: a kind's weight, how many the land
    /// carries); a kind that crashed sees some of it move off the land; nothing here makes a birth (RimKeeper's wild breeding
    /// stays RimKeeper's, held back a little for a kind in a hard season). The hunters say what they see: at a season's turn
    /// the biggest change, on a kill now and then the kind's state, and when the colony has taken too many of a kind. The
    /// Almanac's beasts page shows each kind the colony has seen in words, never a number.
    /// </summary>
    public static class WildNumbers
    {
        public const string AlmanacPage = "Council_Alm_C_Beasts";

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>The part it plays in the year now (1 spring .. 4 winter): the land's climate's, else the game's season.</summary>
        public static int RoleNow(Map map)
        {
            int role = LandClimate.SeasonNow(map).role;
            if (role > 0) return role;
            switch (GenLocalDate.Season(map))
            {
                case Season.Spring: return 1;
                case Season.Summer:
                case Season.PermanentSummer: return 2;
                case Season.Fall: return 3;
                default: return 4;
            }
        }

        // ---------------- The day ----------------

        /// <summary>The wild's day for its numbers: a season's turn when one has come, the kinds seen, the factors and the Almanac.</summary>
        internal static void Day(Map map, WildBook b, int now)
        {
            var on = WildLife.On(map);
            var counts = new Dictionary<PawnKindDef, int>();
            foreach (var p in on) counts[p.kindDef] = (counts.TryGetValue(p.kindDef, out int n) ? n : 0) + 1;
            if (WildBook.NumbersOn) Track(map, b, counts);
            int key = b.SeasonKeyNow;
            if (b.seasonKey != key)
            {
                int before = b.seasonKey, beforeRole = b.seasonRole;
                b.seasonKey = key;
                b.seasonRole = RoleNow(map);
                if (before >= 0) Turn(map, b, before, beforeRole, counts, on, now);
                b.greenDays = b.brownDays = b.snowDays = b.droughtDays = 0;
            }
            foreach (var k in b.Kinds)
            {
                var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                if (def != null && counts.TryGetValue(def, out int c) && c > 0) k.seen = true;
            }
            b.Refresh();
            FillAlmanac(map);
        }

        /// <summary>
        /// The kinds followed: the land's ten commonest by what its spawner brings (WildLife.Shares: PokéWorld's slider first, as
        /// its spawner picks), and the four most seen on the map now, as room allows. One followed only for being common that no
        /// longer is, never seen and nothing taken of it, is let go first (WildMath.LetGo).
        /// </summary>
        private static void Track(Map map, WildBook b, Dictionary<PawnKindDef, int> counts)
        {
            var weights = new List<(PawnKindDef, float)>();
            var had = new HashSet<PawnKindDef>();
            foreach (var biome in map.Biomes)
                foreach (var k in BiomeAnimals.Of(biome))
                {
                    if (k == null || !had.Add(k) || !WildLife.KindOk(k)) continue;
                    float w = WildBook.LandWeight(map, k);
                    if (w > 0f) weights.Add((k, w));
                }
            var common = WildLife.Shares(weights).Where(kv => kv.Value > 0f).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.defName).Take(WildMath.CommonKinds)
                .Select(kv => kv.Key).ToList();
            var names = new HashSet<string>(common.Select(k => k.defName));
            b.Kinds.RemoveAll(k => WildMath.LetGo(k, names.Contains(k.def)) && !OnMap(k, counts));
            foreach (var k in common) b.Follow(k);
            foreach (var k in counts.Where(kv => kv.Value >= 2).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.defName).Take(4).Select(kv => kv.Key)) b.Follow(k);
        }

        /// <summary>Some of a followed kind are on the map now (it is seen today).</summary>
        private static bool OnMap(WildKind k, Dictionary<PawnKindDef, int> counts)
        {
            var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
            return def != null && counts.TryGetValue(def, out int n) && n > 0;
        }

        /// <summary>
        /// A season has turned: what it was (the climate's character, else what the land showed most of it), every kind a season
        /// on, a crashed kind thinned, the hunters' word on the biggest change; then the new season's own turns (the small game
        /// after a mild winter, the birds leaving or coming back).
        /// </summary>
        private static void Turn(Map map, WildBook b, int key, int role, Dictionary<PawnKindDef, int> counts, List<Pawn> on, int now)
        {
            int year = key / 4, quadrum = key % 4;
            var c = LandClimate.SeasonAt(map, year, quadrum);
            if (c.role > 0) role = c.role;
            var kind = c.kind;
            bool extreme = c.extreme;
            // With no character from the climate (or the climate off), the season is what the land showed.
            if (kind == SeasonKind.Ordinary && c.yearKind == YearKind.Ordinary)
            {
                if (b.brownDays >= 6)
                {
                    kind = SeasonKind.Dry;
                    extreme = b.brownDays >= 11;
                }
                else if (b.greenDays >= 6) kind = SeasonKind.Wet;
                else if (role == 4 && b.snowDays >= 8) kind = SeasonKind.Snowy;
            }
            bool drought = b.droughtDays >= 4;
            if (WildBook.NumbersOn && b.Kinds.Count > 0)
            {
                int OnLand(WildKind k)
                {
                    var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                    return def != null && counts.TryGetValue(def, out int n) ? n : 0;
                }
                WildMath.Season(b.Kinds, kind, extreme, role, c.yearKind, drought, OnLand);
                Thin(map, b, on, now);
                SeasonWord(map, b);
            }
            int roleNow = b.seasonRole;
            if (roleNow == 1)
            {
                if (WildBook.WeatherOn && role == 4) WildWeather.Spring(map, b, kind, extreme);
                if (WildBook.MigrationsOn) WildMigrations.BirdsBack(map, b, key);
            }
            else if (roleNow == 4 && WildBook.MigrationsOn) WildMigrations.BirdsLeave(map, b, on);
        }

        /// <summary>A kind that crashed for the season (not the colony's hunting): a few of it on the map move off the land over the next day or so.</summary>
        private static void Thin(Map map, WildBook b, List<Pawn> on, int now)
        {
            WildKind told = null;
            var leaving = new List<Pawn>();
            foreach (var k in b.Kinds.Where(k => k.number - k.last <= -0.2f && k.why != WildWhy.Hunted).OrderBy(k => k.number - k.last))
            {
                var of = on.Where(p => p.kindDef.defName == k.def && WildLife.Free(p)).ToList();
                int n = Math.Min(4, (int)Math.Round(of.Count * (k.last - k.number) / Math.Max(0.2f, k.last)));
                if (n <= 0) continue;
                var go = of.InRandomOrder().Take(n).ToList();
                foreach (var p in go) p.mindState.exitMapAfterTick = now + Rand.Range(2 * WildMath.HourTicks, 36 * WildMath.HourTicks);
                if (told == null)
                {
                    told = k;
                    leaving = go;
                }
            }
            if (told == null) return;
            var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(told.def);
            if (def == null) return;
            Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_Wild_Fewer".Translate(WildLife.Many(def).Named("KIND")).Resolve(), new LookTargets(leaving.Cast<Thing>()),
                MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>The season's word: the biggest change among the kinds the colony has seen, in the news and from the colony's hunter.</summary>
        private static void SeasonWord(Map map, WildBook b)
        {
            var k = b.Kinds.Where(x => x.seen && WildMath.Notable(x.last, x.number)).OrderByDescending(x => Math.Abs(x.number - x.last)).FirstOrDefault();
            if (k == null) return;
            var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
            if (def == null) return;
            int level = WildMath.Level(k.number);
            string text = ("CC_Wild_News_" + level).Translate(WildLife.Many(def).Named("KIND")).Resolve();
            Tell.Minor(NewsKind.Land, Importance.Flavor, map, text, LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
            // apart: the colony's hunter on what they see out on the land this season.
            WildLife.Say(WildLife.Hunter(map), k.number > k.last ? "season:more" : "season:fewer", WildLife.Many(def));
        }

        // ---------------- A kill ----------------

        /// <summary>
        /// A wild animal the colony killed on a home map (a hunt, a fight, one of its animals): counted against its kind for the
        /// season; the hunter warns when the colony has taken too many of it, and now and then says how it stands.
        /// </summary>
        public static void Taken(Map map, Pawn dead, Pawn by)
        {
            var b = WildBook.Of(map);
            if (b == null || dead?.kindDef == null) return;
            var k = b.Follow(dead.kindDef);
            if (k == null) return;
            k.taken++;
            k.seen = true;
            int onLand = 0;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
                if (p.kindDef == dead.kindDef && WildLife.Wild(p)) onLand++;
            var hunter = by?.RaceProps?.Humanlike == true ? by : null;
            string kinds = WildLife.Many(dead.kindDef);
            if (!k.warned && WildMath.TooMany(k.taken, onLand))
            {
                k.warned = true;
                Tell.Minor(NewsKind.Land, Importance.Notable, map,
                    "CC_Wild_TooMany".Translate(k.taken.Named("COUNT"), kinds.Named("KIND")).Resolve(), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
                // apart: the hunter, on the kind they have been taking, to nobody in particular.
                WildLife.Say(WildLife.Hunter(map, hunter), "toomany", kinds);
                return;
            }
            int today = b.Today;
            if (hunter == null || b.lastRemark == today || !Rand.Chance(WildMath.RemarkChance)) return;
            string tag = WildMath.RemarkTag(k.number, k.why);
            if (tag == null) return;
            b.lastRemark = today;
            // apart: the hunter over the kill, on how many of its kind there are.
            WildLife.Say(hunter, tag, kinds);
        }

        // ---------------- What steers the game ----------------

        /// <summary>A kind's number on this map (1 when not followed or the numbers are off), for the great herds' choice.</summary>
        public static float NumberOf(Map map, PawnKindDef def)
        {
            if (!WildBook.NumbersOn || map == null || def == null) return 1f;
            var k = WildBook.Of(map)?.KindOf(def);
            return k?.number ?? 1f;
        }

        /// <summary>With RimKeeper breeding the wild: this wild animal's mating is held back now (its kind down for a hard season).</summary>
        public static bool HoldMating(Pawn p)
        {
            if (p == null || p.Faction != null || !p.Spawned || p.Map == null || !p.Map.IsPlayerHome) return false;
            var k = WildBook.Of(p.Map)?.KindOf(p.kindDef);
            if (k == null) return false;
            float hold = WildMath.MateHold(k.number, k.why);
            return hold > 0f && Rand.Chance(hold);
        }

        // ---------------- The Almanac ----------------

        private static AlmanacSection live;

        /// <summary>
        /// The Almanac's beasts page: a part on the wild of the colony's land as its hunters tell it, each kind the colony has
        /// seen in words (scarce, fewer than usual, about as usual, more than usual, far more) and why, made again each day.
        /// </summary>
        public static void FillAlmanac(Map map)
        {
            var page = DefDatabase<AlmanacArticleDef>.GetNamedSilentFail(AlmanacPage);
            if (page == null) return;
            try
            {
                var home = Find.CurrentMap != null && Find.CurrentMap.IsPlayerHome ? Find.CurrentMap : map;
                var b = WildBook.Of(home);
                var section = new AlmanacSection
                {
                    heading = (Homes.All.Count > 1 ? "CC_Wild_Alm_HeadingAt".Translate(Homes.Name(home).Named("PLACE")) : "CC_Wild_Alm_Heading".Translate()).Resolve()
                };
                var points = new List<string>();
                if (WildBook.NumbersOn && b != null)
                    foreach (var k in b.Kinds.Where(x => x.seen).OrderByDescending(x => x.number))
                    {
                        var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                        if (def == null) continue;
                        var kind = WildLife.Many(def).CapitalizeFirst().Named("KIND");
                        var level = ("CC_Wild_Level_" + WildMath.Level(k.number)).Translate().Named("LEVEL");
                        points.Add(k.why == WildWhy.None
                            ? "CC_Wild_Alm_Line".Translate(kind, level).Resolve()
                            : "CC_Wild_Alm_LineWhy".Translate(kind, level, WhyWords(k).Named("WHY")).Resolve());
                    }
                if (points.Count > 0) section.points = points;
                else section.text = (WildBook.NumbersOn ? "CC_Wild_Alm_None" : "CC_Wild_Alm_Off").Translate().Resolve();
                page.sections ??= new List<AlmanacSection>();
                int at = live != null ? page.sections.IndexOf(live) : -1;
                if (at >= 0) page.sections[at] = section;
                else page.sections.Add(section);
                live = section;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: the Almanac", e);
            }
        }

        /// <summary>Why a kind stands where it does, in the Almanac's words (a hunter with plenty to hunt; prey with few hunting it).</summary>
        private static TaggedString WhyWords(WildKind k)
        {
            if (k.why == WildWhy.PreyPlenty) return (WildMath.Prey(k.cls) ? "CC_Wild_Why_FewHunters" : "CC_Wild_Why_PreyPlenty").Translate();
            return ("CC_Wild_Why_" + k.why).Translate();
        }
    }
}
