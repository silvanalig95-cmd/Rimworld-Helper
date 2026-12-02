using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // ================= The context =================

    /// <summary>
    /// A council question about the land (Defs/DilemmaDefs/Rimfolk_Ties_Dilemmas.xml): a god of it where there is one ({GOD},
    /// {PLACE}: the question's god as the colony knows it), {SEASON} the hard season ("the very dry summer"), {FIELD} the field,
    /// {TREE} the old tree, {CROP} a crop, {TREND} what the land's record shows, {WAY} the way to it ("to the north"), {SILVER}
    /// the silver asked for the water; {COUNT} and {THING} as the question sets them, the beast as {X}.
    /// </summary>
    public class TiesContext : GodDilemmaContext
    {
        public Thing place;
        public Zone zone;
        public ThingDef other;
        public string season = "", trendText = "";
        public int hard, trend = -1, block = -1, from = -1, price;
        public IntVec3 spot = IntVec3.Invalid;

        public Zone_Growing Field => zone is Zone_Growing z && map != null && z.Map == map && map.zoneManager.AllZones.Contains(z) ? z : null;

        public Plant Tree => place is Plant p && p.Spawned && !p.Destroyed && p.Map == map ? p : null;

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            args.Add((season ?? "").Named("SEASON"));
            args.Add((zone?.label ?? "").Named("FIELD"));
            args.Add((place?.def?.label ?? "").Named("TREE"));
            args.Add((other?.label ?? "").Named("CROP"));
            args.Add((trendText ?? "").Named("TREND"));
            args.Add((map != null && spot.IsValid ? StorytellerEvents.Direction(map, spot) : "").Named("WAY"));
            args.Add(price.Named("SILVER"));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref place, "place");
            Scribe_References.Look(ref zone, "zone");
            Scribe_Defs.Look(ref other, "other");
            Scribe_Values.Look(ref season, "season", "");
            Scribe_Values.Look(ref trendText, "trendText", "");
            Scribe_Values.Look(ref hard, "hard");
            Scribe_Values.Look(ref trend, "trend", -1);
            Scribe_Values.Look(ref block, "block", -1);
            Scribe_Values.Look(ref from, "from", -1);
            Scribe_Values.Look(ref price, "price");
            Scribe_Values.Look(ref spot, "spot", IntVec3.Invalid);
        }
    }

    /// <summary>Who answers the land's questions: the best at a skill among the grown at home, never the one already asking.</summary>
    internal static class TiesWho
    {
        public static Pawn Best(IEnumerable<Pawn> pawns, SkillDef skill, WorkTypeDef work = null, Pawn not = null) => VarietyThree.Best(pawns, skill, work, not);

        public static Pawn Other(IEnumerable<Pawn> pawns, Pawn not, SkillDef skill) => VarietyThree.Other(pawns, not, skill);

        /// <summary>One who holds a god (leaning toward it at least, not in dread of it), the strongest holder first.</summary>
        public static Pawn Holder(IEnumerable<Pawn> pawns, God g, Pawn not = null) => g == null
            ? null
            : pawns.Where(p => p != not && Worship.Ours(p) && PawnGods.HoldOf(p, g) >= PawnGodsMath.LeansFrom && !PawnGods.Dreads(p, g)).OrderByDescending(p => PawnGods.HoldOf(p, g)).FirstOrDefault();

        /// <summary>A god of the land by its key, when the colony knows it (its name can be said), else null.</summary>
        public static God Known(string key)
        {
            var g = Gods.On ? Gods.ByKey(key) : null;
            return g != null && Gods.Known(g) ? g : null;
        }
    }

    // ================= The workers =================

    /// <summary>
    /// A rite or an offering in a hard season (E1): the colony took a drought or a long winter for a god's temper (TiesSeasons),
    /// and the believer who said so (else the priest, or the most devout of that god's people) asks the council for a rite at
    /// its place or an offering, while
    /// someone else (a scoffer first, else the colony's grower in a drought or its woodcutter in a winter) would rather the
    /// colony put the hours into the work. Asked in its moment, once a season.
    /// </summary>
    public class DilemmaWorker_TiesRite : DilemmaWorker_Gods
    {
        public static TiesSeasonRec Askable(Map map)
        {
            var r = TiesSeasons.Reading(map);
            if (r == null || r.asked || r.answered || !TiesMath.AsksRite(r.hard)) return null;
            var g = Gods.ById(r.god);
            return g != null && Gods.Known(g) && g.kind != GodKind.Dead ? r : null;
        }

        public override bool CanHappenNow(Map map) => Worship.On && base.CanHappenNow(map) && Askable(map) != null;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || map.mapPawns.FreeColonistsSpawnedCount < def.minColonists) return false;
            var r = Askable(map);
            var g = Gods.ById(r.god);
            // The believer who said it, while here; else the priest or the most devout of the god's people; else one who holds it.
            var all = TiesLand.Grown(map);
            var a = all.FirstOrDefault(p => !r.by.NullOrEmpty() && p.LabelShort == r.by && Worship.Ours(p) && !Worship.Scoffer(p) && def.roleA.Allows(p, null))
                    ?? GodSpeaker.Of(map, def.roleA, g) ?? TiesWho.Holder(all.Where(p => def.roleA.Allows(p, null) && !Worship.Scoffer(p)), g);
            if (a == null) return false;
            var grown = all.Where(p => p != a).ToList();
            var b = grown.Where(Worship.Scoffer).OrderByDescending(p => VarietyThree.Level(p, SkillDefOf.Plants)).FirstOrDefault()
                    ?? (r.hard == TiesHard.Drought ? TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing) : TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.PlantCutting))
                    ?? grown.FirstOrDefault();
            if (b == null) return false;
            ctx = new TiesContext { def = def, map = map, a = a, b = b, god1 = g.id, season = TiesSeasons.The(r.label), hard = (int)r.hard, from = r.from };
            r.asked = true;
            TiesSeasons.Update(r);
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            var c = ctx as TiesContext;
            if (c == null) return;
            tags.Add(c.hard == (int)TiesHard.Drought ? "drought" : "winter");
            var g = c.God1;
            if (g != null && c.map != null && Shrines.Of(c.map, g).Count == 0) tags.Add("noplace");
            if (c.b != null && Worship.Scoffer(c.b)) tags.Add("scoffer");
        }
    }

    /// <summary>
    /// The old tree (E2): in fall or winter, with the colony's wood short of what a winter wants, the oldest tree of the land's
    /// own stands out on its land. A is the colony's best woodcutter, who would fell it; B one who holds Hollin, or one whose faith
    /// forbids felling trees, else the next best at the plants. Hollin is {GOD} where the colony knows her.
    /// </summary>
    public class DilemmaWorker_TiesOldTree : DilemmaWorker
    {
        private static bool Season(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == RimWorld.Season.Fall || s == RimWorld.Season.Winter || s == RimWorld.Season.PermanentWinter;
        }

        public override bool CanHappenNow(Map map) => base.CanHappenNow(map) && Season(map) && TiesLand.WoodShort(map) && TiesLand.OldTree(map) != null;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var tree = TiesLand.OldTree(map);
            var grown = TiesLand.Grown(map);
            if (tree == null || grown.Count < def.minColonists) return false;
            var a = TiesWho.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.PlantCutting);
            if (a == null) return false;
            var hollin = TiesWho.Known("Hollin");
            var b = TiesWho.Holder(grown, hollin, a) ?? grown.FirstOrDefault(p => p != a && Beliefs.Forbids(p, Belief.NoTreeCutting))
                    ?? TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? TiesWho.Other(grown, a, SkillDefOf.Plants);
            if (b == null) return false;
            ctx = new TiesContext { def = def, map = map, a = a, b = b, place = tree, thing = tree.def, god1 = hollin?.id ?? -1, spot = tree.Position };
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var c = ctx as TiesContext;
            if (c?.b == null) return;
            if (Beliefs.Forbids(c.b, Belief.NoTreeCutting)) tags.Add("sacred");
            if (c.God1 != null && PawnGods.HoldOf(c.b, c.God1) >= PawnGodsMath.LeansFrom) tags.Add("hollin");
        }
    }

    /// <summary>
    /// A field to lie fallow (E2): early in a growing season, a field sown season after season (TiesMath.FallowAfter) on ground a
    /// rest would better. A is the colony's best grower, who asks to rest it; B the cook, who counts what the field feeds.
    /// {COUNT} the seasons it was sown, {THING} its crop, {CROP} a fodder crop the colony can sow there, if any.
    /// </summary>
    public class DilemmaWorker_TiesFallow : DilemmaWorker
    {
        /// <summary>A crop for the beasts the colony can sow in the field (its harvest not for people: hay and its like, from any mod).</summary>
        public static ThingDef Fodder(Zone_Growing z) =>
            TiesLand.Crops(z).Where(d => d.plant.harvestedThingDef?.ingestible != null && !d.plant.harvestedThingDef.ingestible.HumanEdible).OrderBy(d => d.plant.growDays).FirstOrDefault();

        public override bool CanHappenNow(Map map) =>
            base.CanHappenNow(map) && TiesLand.DayInSeason(map) < TiesMath.EarlyDays && LandBook.GrowingToday(map) && TiesLand.TiredField(map).zone != null;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var (z, rec) = TiesLand.TiredField(map);
            var grown = TiesLand.Grown(map);
            if (z == null || grown.Count < def.minColonists) return false;
            var a = TiesWho.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.Growing);
            if (a == null) return false;
            var b = TiesWho.Best(grown, SkillDefOf.Cooking, VarietyThree.Work("Cooking"), a) ?? TiesWho.Other(grown, a, SkillDefOf.Cooking);
            if (b == null) return false;
            ctx = new TiesContext { def = def, map = map, a = a, b = b, zone = z, count = rec.seasons, thing = z.GetPlantDefToGrow(), other = Fodder(z), spot = z.Cells[z.Cells.Count / 2] };
            rec.asked = true;
            TiesLand.Save(rec);
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var c = ctx as TiesContext;
            if (c?.map == null) return;
            if (TiesLand.Lean(c.map)) tags.Add("lean");
            if (c.other != null) tags.Add("fodder");
        }
    }

    /// <summary>
    /// How much to hunt in a lean year (E2): early in a hard season (TiesLand.Lean), with game on the land and someone to hunt
    /// it. A is the colony's best hunter; B one who holds Bellwether, else the best handler, else the best grower. {COUNT} head
    /// of good game on the land, {THING} the kind there is most of. Asked in its moment.
    /// </summary>
    public class DilemmaWorker_TiesLeanHunt : DilemmaWorker
    {
        public override bool CanHappenNow(Map map) =>
            base.CanHappenNow(map) && TiesLand.DayInSeason(map) < TiesMath.EarlyDays && TiesLand.Lean(map) && TiesLand.AnyHunter(map) && TiesLand.Game(map).Count >= TiesMath.LeanGameMin;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var grown = TiesLand.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = TiesWho.Best(grown.Where(p => def.roleA.Allows(p, null) && p.workSettings != null && p.workSettings.WorkIsActive(WorkTypeDefOf.Hunting)), SkillDefOf.Shooting, WorkTypeDefOf.Hunting);
            if (a == null) return false;
            var bell = TiesWho.Known("Bellwether");
            var b = TiesWho.Holder(grown, bell, a) ?? TiesWho.Best(grown, SkillDefOf.Animals, WorkTypeDefOf.Handling, a) ?? TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a);
            if (b == null) return false;
            var game = TiesLand.Game(map);
            var most = game.GroupBy(x => x.def).OrderByDescending(g => g.Count()).First().Key;
            var c = LandClimate.SeasonNow(map);
            // "the hard winter", or plainly "the winter" for a season of no character of its own.
            string label = LandClimate.SeasonLabel(map, c);
            string season = c.kind == SeasonKind.Ordinary ? Find.ActiveLanguageWorker.WithDefiniteArticle(label) : TiesSeasons.The(LandClimate.Phrase(c.kind, c.extreme, Math.Max(1, c.role), label));
            ctx = new TiesContext { def = def, map = map, a = a, b = b, count = game.Count, thing = most, god1 = bell?.id ?? -1, season = season };
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var c = ctx as TiesContext;
            if (c?.map == null) return;
            var s = LandClimate.SeasonNow(c.map);
            if (s.yearKind == YearKind.NoSummer || s.kind == SeasonKind.Cold || s.kind == SeasonKind.Snowy) tags.Add("cold");
            else if (s.yearKind == YearKind.Drought || s.kind == SeasonKind.Dry) tags.Add("dry");
            else tags.Add("short");
            if (c.God1 != null && c.b != null && PawnGods.HoldOf(c.b, c.God1) >= PawnGodsMath.LeansFrom) tags.Add("bellwether");
        }
    }

    /// <summary>
    /// Sharing water in a drought (E2): the land is dry (TiesSeasons.Drought), the colony has water a person can reach, and
    /// the people of a settlement near the colony send to ask whether a few of them may come and draw from it. A is the
    /// colony's best talker, B its best grower, who minds how low the water stands. The herders' own drought camp
    /// (Peoples/Events2/DryWater.cs) is left to itself. {COUNT} who would come, {SILVER} the silver the colony could ask.
    /// Asked in its moment.
    /// </summary>
    public class DilemmaWorker_TiesShareWater : DilemmaWorker
    {
        public static Faction Neighbour(Map map) =>
            Find.FactionManager.AllFactionsVisible
                .Where(f => !f.IsPlayer && !f.Hidden && !f.defeated && f.HasGoodwill && !f.HostileTo(Faction.OfPlayer) && Arrivals.PersonKind(f) != null)
                .Select(f => (f, s: Find.WorldObjects.Settlements.Where(s => s.Faction == f).Select(s => Find.WorldGrid.ApproxDistanceInTiles(map.Tile, s.Tile)).DefaultIfEmpty(9999f).Min()))
                .Where(x => x.s < 30f).OrderBy(x => x.s).Select(x => x.f).FirstOrDefault();

        public override bool CanHappenNow(Map map)
        {
            if (!base.CanHappenNow(map) || !TiesSeasons.Drought(map) || DryWater.On(map) != null) return false;
            var book = TiesBook.Instance;
            if (book == null || TiesBook.Of(book.drawn, Homes.KeyOf(map)) != null) return false;
            return PlaySpots.WaterCell(map, null).IsValid && Neighbour(map) != null;
        }

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var grown = TiesLand.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = TiesWho.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            if (a == null) return false;
            var b = TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? TiesWho.Other(grown, a, SkillDefOf.Plants);
            var f = Neighbour(map);
            if (b == null || f == null) return false;
            int n = Rand.RangeInclusive(TiesMath.WaterPeopleMin, TiesMath.WaterPeopleMax);
            ctx = new TiesContext { def = def, map = map, a = a, b = b, faction = f, count = n, price = TiesMath.WaterPrice(n), spot = PlaySpots.WaterCell(map, null) };
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags) => PeopleEvents.AgeTags(tags, ctx?.faction);
    }

    /// <summary>
    /// A beast new to the land (E2): a wild animal of a kind the land doesn't have is on the map (TiesLand.NewBeast; the
    /// newcomers from other lands among them). A is the colony's best handler, B its best hunter. The beast is {X}. Asked in
    /// its moment, once for each kind.
    /// </summary>
    public class DilemmaWorker_TiesNewBeast : DilemmaWorker
    {
        public override bool CanHappenNow(Map map) => base.CanHappenNow(map) && TiesLand.NewBeast(map) != null;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var beast = TiesLand.NewBeast(map);
            var grown = TiesLand.Grown(map);
            if (beast == null || grown.Count < def.minColonists) return false;
            var a = TiesWho.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Animals, WorkTypeDefOf.Handling);
            if (a == null) return false;
            var b = TiesWho.Best(grown, SkillDefOf.Shooting, WorkTypeDefOf.Hunting, a) ?? TiesWho.Other(grown, a, SkillDefOf.Shooting);
            if (b == null) return false;
            ctx = new TiesContext { def = def, map = map, a = a, b = b, stranger = beast, spot = beast.Position };
            var book = TiesBook.Instance;
            if (book != null) TiesBook.Add(book.kinds, Homes.KeyOf(map), beast.def.defName, TiesMath.MaxKinds);
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var x = ctx?.stranger;
            if (x?.RaceProps == null) return;
            if (x.RaceProps.predator) tags.Add("predator");
            if (x.RaceProps.baseBodySize >= 2f) tags.Add("big");
            if (TiesLand.CantTame(x, ctx.a) == null) tags.Add("tameable");
        }
    }

    /// <summary>
    /// A pasture grazed bare (E2): a stretch of the colony's grazing has been overgrazed for days (the land's record,
    /// Nature/LandPasture.cs) and the colony keeps a herd of grazers. A is the herdmaster or best handler, B the best grower.
    /// {COUNT} how many the herd would be thinned by.
    /// </summary>
    public class DilemmaWorker_TiesWornPasture : DilemmaWorker
    {
        public override bool CanHappenNow(Map map) =>
            base.CanHappenNow(map) && TiesLand.WornBlock(map, out _) >= 0 && YearFour.Grazers(map).Count >= TiesMath.PastureGrazersMin;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            int block = TiesLand.WornBlock(map, out var at);
            var grown = TiesLand.Grown(map);
            if (block < 0 || grown.Count < def.minColonists) return false;
            var a = grown.FirstOrDefault(p => def.roleA.Allows(p, null) && Interplay.Holds(p, "Council_Office_Herdmaster"))
                    ?? TiesWho.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Animals, WorkTypeDefOf.Handling);
            if (a == null) return false;
            var b = TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? TiesWho.Other(grown, a, SkillDefOf.Plants);
            if (b == null) return false;
            var herd = YearFour.Grazers(map);
            ctx = new TiesContext { def = def, map = map, a = a, b = b, block = block, spot = at, count = TiesMath.Thin(herd.Count), thing = herd.GroupBy(x => x.def).OrderByDescending(g => g.Count()).First().Key };
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var c = ctx as TiesContext;
            var b = c?.map != null ? LandBook.Of(c.map) : null;
            if (b != null && b.Worn.Any(w => w.block == c.block)) tags.Add("worn");
        }
    }

    /// <summary>
    /// A land that changes (E2): early in a season, the land's record shows a trend (ClimateMath.Trends: milder winters, drier
    /// years, a shorter growing season...), and a crop of the colony's would suit the land as it is now better than the one its
    /// biggest food field grows. A is the colony's eldest, who remembers the land as it was; B its best grower. {TREND} the
    /// record's words, {FIELD} the field, {THING} its crop, {CROP} the crop the land asks for. Each trend once in ten years.
    /// </summary>
    public class DilemmaWorker_TiesChangingLand : DilemmaWorker
    {
        private static bool Asked(Map map, TrendKind t)
        {
            var book = TiesBook.Instance;
            if (book == null) return true;
            int hk = Homes.KeyOf(map), year = GenLocalDate.Year(map);
            foreach (var s in book.trends)
                if (TiesMath.PairOf(s, out int h, out string v) && h == hk)
                {
                    var p = v.Split('@');
                    if (p.Length == 2 && p[0] == t.ToString() && int.TryParse(p[1], out int y) && year - y < TiesMath.TrendAgainYears) return true;
                }
            return false;
        }

        public static bool Pick(Map map, out Zone_Growing field, out TrendKind trend, out float by, out ThingDef crop)
        {
            field = null;
            trend = TrendKind.Wetter;
            by = 0f;
            crop = null;
            if (map == null || !LandClimate.Works(map)) return false;
            field = YearFour.Fields(map).Where(YearFour.FoodField).OrderByDescending(z => z.Cells.Count).FirstOrDefault();
            if (field == null) return false;
            foreach (var (kind, amount) in TiesLand.Trends(map))
            {
                if (Asked(map, kind)) continue;
                var c = TiesLand.CropFor(kind, field);
                if (c == null) continue;
                trend = kind;
                by = amount;
                crop = c;
                return true;
            }
            return false;
        }

        public override bool CanHappenNow(Map map) => base.CanHappenNow(map) && TiesLand.DayInSeason(map) < TiesMath.EarlyDays && Pick(map, out _, out _, out _, out _);

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || !Pick(map, out var z, out var t, out float by, out var crop)) return false;
            var grown = TiesLand.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = grown.Where(p => def.roleA.Allows(p, null)).OrderByDescending(p => p.ageTracker?.AgeBiologicalYearsFloat ?? 0f).FirstOrDefault();
            if (a == null) return false;
            var b = TiesWho.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? TiesWho.Other(grown, a, SkillDefOf.Plants);
            if (b == null) return false;
            ctx = new TiesContext
            {
                def = def, map = map, a = a, b = b, zone = z, thing = z.GetPlantDefToGrow(), other = crop, trend = (int)t, trendText = TiesLand.TrendWords(t, by), spot = z.Cells[z.Cells.Count / 2]
            };
            var book = TiesBook.Instance;
            if (book != null) TiesBook.Add(book.trends, Homes.KeyOf(map), t + "@" + GenLocalDate.Year(map), TiesMath.MaxTrends);
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var c = ctx as TiesContext;
            if (c == null || c.trend < 0) return;
            tags.Add(TiesMath.CropWant((TrendKind)c.trend));
        }
    }

    // ================= The effects =================

    /// <summary>
    /// A rite (or, with <see cref="offering"/>, an offering) for the god the colony took the hard season for: the colony's book
    /// keeps the rite among the god's rites, the keeper's reading of the god eases, and at first light rain may come to the dry
    /// land (or the cold snap break), as the god's hidden standing and nearness allow (TiesSeasons.Answered). Its sheet says
    /// nothing of that: the gods are unseen.
    /// </summary>
    public class DilemmaEffect_TiesRite : DilemmaEffect
    {
        public bool offering;

        public override bool ChanceEach => false;

        public override void Apply(DilemmaContext ctx)
        {
            // apart: the council's answer to the gods, for the colony as a whole.
            var c = ctx as TiesContext;
            var g = c?.God1;
            if (g == null || c.map == null) return;
            try
            {
                var book = TiesBook.Instance;
                var rec = book?.Readings().FirstOrDefault(r => r.home == Homes.KeyOf(c.map) && r.from == c.from);
                TiesSeasons.Answered(c.map, g, rec, (TiesHard)c.hard, offering);
                if (!offering) GodLore.Kept(g, "CC_Ties_Kept_Rite".Translate((c.season ?? "").Named("SEASON"), Worship.Called(g).Named("GOD")).Resolve());
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: a rite", e);
            }
        }
    }

    /// <summary>
    /// The hours put into the work instead (a hard season's rite refused): in a drought the dry grass and brush round the fields
    /// marked for cutting (a break against fire, TiesWork.Firebreak); in a long winter the nearest wild trees marked for the
    /// winter's wood (DilemmaEffect_MarkTrees). The answer's work party does it.
    /// </summary>
    public class DilemmaEffect_TiesWork : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Winter(DilemmaContext ctx) => (ctx as TiesContext)?.hard == (int)TiesHard.Winter;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            if (Winter(ctx))
            {
                new DilemmaEffect_MarkTrees { forWood = true }.Describe(ctx, sheet);
                return;
            }
            int n = TiesWork.Firebreak(ctx.map, false);
            if (n > 0) sheet.Play("CC_Ties_Impact_Firebreak".Translate(n).Resolve(), "CC_Ties_Impact_FirebreakBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (ctx?.map == null) return;
            try
            {
                if (Winter(ctx))
                {
                    new DilemmaEffect_MarkTrees { forWood = true }.Apply(ctx);
                    return;
                }
                int n = TiesWork.Firebreak(ctx.map, true);
                if (n > 0) Tell.Message(NewsKind.Land, Importance.Notable, ctx.map, "CC_Ties_FirebreakMarked".Translate(n.Named("N")).Resolve(), null, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the work instead", e);
            }
        }
    }

    internal static class TiesWork
    {
        public const int FirebreakMax = 40, FirebreakReach = 2;

        /// <summary>The wild grass and brush (no trees, nothing sown) within two cells round the colony's fields, outside them: counted, or marked for cutting.</summary>
        public static int Firebreak(Map map, bool mark)
        {
            var seen = new HashSet<Plant>();
            var dm = map.designationManager;
            foreach (var z in YearFour.Fields(map))
                foreach (var c in z.Cells)
                {
                    if (seen.Count >= FirebreakMax) break;
                    foreach (var n in GenRadial.RadialCellsAround(c, FirebreakReach, false))
                    {
                        if (seen.Count >= FirebreakMax) break;
                        if (!n.InBounds(map) || n.GetZone(map) != null) continue;
                        var p = n.GetPlant(map);
                        if (p == null || p.sown || p.def.plant == null || p.def.plant.IsTree || p.Blighted || seen.Contains(p) || dm.DesignationOn(p) != null) continue;
                        seen.Add(p);
                    }
                }
            if (mark)
                foreach (var p in seen)
                    dm.AddDesignation(new Designation(p, DesignationDefOf.CutPlant));
            return seen.Count;
        }
    }

    /// <summary>
    /// The old tree: <c>fell</c> it (marked for cutting, its wood the colony's), take only its <c>deadwood</c> (A walks out to it
    /// and the fallen wood under it is the colony's), or <c>keep</c> it (the council won't be asked about it again).
    /// </summary>
    public class DilemmaEffect_TiesTree : DilemmaEffect
    {
        public string mode = "keep";

        public override bool ChanceEach => false;

        private static ThingDef WoodOf(Plant t) => t.def.plant.harvestedThingDef ?? ThingDefOf.WoodLog;

        public override string Unavailable(DilemmaContext ctx) => (ctx as TiesContext)?.Tree == null ? "CC_Ties_TreeGone".Translate().ToString() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var t = (ctx as TiesContext)?.Tree;
            if (t == null) return;
            switch (mode)
            {
                case "fell":
                    sheet.Play("CC_Ties_Impact_Fell".Translate(t.LabelShort).Resolve(), "CC_Ties_Impact_FellBrief".Translate().Resolve());
                    int y = Mathf.RoundToInt(t.def.plant.harvestYield * t.Growth);
                    if (y > 0) sheet.Goods(1, WoodOf(t), y);
                    break;
                case "deadwood":
                    sheet.Play("CC_Ties_Impact_DeadWood".Translate((ctx.a?.LabelShort ?? "?").Named("PAWN"), t.LabelShort.Named("TREE")).Resolve(), "CC_Ties_Impact_DeadWoodBrief".Translate().Resolve());
                    sheet.Goods(1, WoodOf(t), TiesMath.DeadWood(t.def.plant.harvestYield));
                    break;
            }
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            var t = c?.Tree;
            if (t == null) return;
            try
            {
                var map = c.map;
                switch (mode)
                {
                    case "fell":
                        map.designationManager.RemoveAllDesignationsOn(t);
                        map.designationManager.AddDesignation(new Designation(t, DesignationDefOf.CutPlant));
                        Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_Ties_TreeMarked".Translate(t.LabelShort.Named("TREE")).Resolve(), new LookTargets(t), MessageTypeDefOf.NeutralEvent);
                        break;
                    case "deadwood":
                        var wood = ThingMaker.MakeThing(WoodOf(t));
                        wood.stackCount = TiesMath.DeadWood(t.def.plant.harvestYield);
                        GenPlace.TryPlaceThing(wood, t.Position, map, ThingPlaceMode.Near);
                        if (c.a != null && c.a.Spawned && c.a.Map == map) OwnHappenings.GoTo(c.a, t.Position);
                        Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_Ties_DeadWood".Translate(wood.stackCount.Named("N"), t.LabelShort.Named("TREE")).Resolve(), new LookTargets(wood),
                            MessageTypeDefOf.PositiveEvent);
                        Keep(c, t);
                        break;
                    default:
                        Keep(c, t);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the old tree", e);
            }
        }

        private static void Keep(TiesContext c, Plant t)
        {
            var book = TiesBook.Instance;
            if (book != null) TiesBook.Add(book.kept, Homes.KeyOf(c.map), t.thingIDNumber.ToString(), TiesMath.MaxKept);
        }
    }

    /// <summary>Words said under the old tree (a short gathering there: the place is the tree itself).</summary>
    public class DilemmaEffect_TiesTreeWords : DilemmaEffect_Words
    {
        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            if (!base.Fill(p, ctx)) return false;
            var t = (ctx as TiesContext)?.Tree;
            if (t == null) return true;
            p.place = t;
            p.spots.Remove(PlaySpot.Place);
            p.spots.Insert(0, PlaySpot.Place);
            return true;
        }
    }

    /// <summary>
    /// A field's rest: <c>rest</c> (nothing new sown in it this season, its ground a step better here and there when the next
    /// season begins), <c>fodder</c> (a fodder crop sown in it for the season, its own crop back after, the ground bettered half as
    /// much), or <c>keep</c> (sown on as it is; the grower asks again in a few seasons).
    /// </summary>
    public class DilemmaEffect_TiesFallow : DilemmaEffect
    {
        public string mode = "rest";

        public override bool ChanceEach => false;

        private static TiesFieldRec Rec(TiesContext c)
        {
            var z = c?.Field;
            var book = TiesBook.Instance;
            if (z == null || book == null) return null;
            int hk = Homes.KeyOf(c.map);
            return book.Fields().FirstOrDefault(f => f.home == hk && f.zone == z.ID) ?? new TiesFieldRec { home = hk, zone = z.ID };
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            if (c?.Field == null) return "CC_Ties_FieldGone".Translate().ToString();
            return mode == "fodder" && (c.other == null || !PlantUtility.CanSowOnGrower(c.other, c.Field)) ? "CC_Ties_NoFodder".Translate().ToString() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = ctx as TiesContext;
            var z = c?.Field;
            if (z == null) return;
            int n = TiesMath.FallowCells(TiesLand.Improvable(z).Count, mode == "fodder");
            string crop = z.GetPlantDefToGrow()?.label ?? "";
            switch (mode)
            {
                case "rest":
                    sheet.Play("CC_Ties_Impact_Rest".Translate(z.label.Named("FIELD"), n.Named("N")).Resolve(), "CC_Ties_Impact_RestBrief".Translate().Resolve());
                    sheet.Add(ImpactKind.Goods, -1, "CC_Ties_Impact_NoHarvest".Translate(crop.Named("CROP")).Resolve(), "CC_Ties_Impact_NoHarvestBrief".Translate().Resolve(), "tiesrest");
                    break;
                case "fodder":
                    sheet.Play("CC_Ties_Impact_Fodder".Translate(z.label.Named("FIELD"), (c.other?.label ?? "").Named("CROP"), n.Named("N")).Resolve(), "CC_Ties_Impact_FodderBrief".Translate().Resolve());
                    sheet.Add(ImpactKind.Goods, -1, "CC_Ties_Impact_NoHarvest".Translate(crop.Named("CROP")).Resolve(), "CC_Ties_Impact_NoHarvestBrief".Translate().Resolve(), "tiesrest");
                    break;
            }
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            var z = c?.Field;
            var rec = Rec(c);
            if (z == null || rec == null) return;
            try
            {
                switch (mode)
                {
                    case "rest":
                        z.allowSow = false;
                        rec.rest = TiesLand.SeasonKey(c.map);
                        Tell.Message(NewsKind.Land, Importance.Notable, c.map, "CC_Ties_FieldRests".Translate(z.label.Named("FIELD")).Resolve(), new LookTargets(c.spot, c.map), MessageTypeDefOf.NeutralEvent);
                        break;
                    case "fodder":
                        if (c.other == null) return;
                        rec.crop = z.GetPlantDefToGrow()?.defName ?? "";
                        rec.fodder = true;
                        rec.rest = TiesLand.SeasonKey(c.map);
                        z.SetPlantDefToGrow(c.other);
                        Tell.Message(NewsKind.Land, Importance.Notable, c.map, "CC_Ties_FieldFodder".Translate(z.label.Named("FIELD"), c.other.label.Named("CROP")).Resolve(), new LookTargets(c.spot, c.map),
                            MessageTypeDefOf.NeutralEvent);
                        break;
                    default:
                        rec.seasons = Math.Max(0, TiesMath.FallowAfter - 3);
                        rec.asked = false;
                        break;
                }
                TiesLand.Save(rec);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: a field's rest", e);
            }
        }
    }

    /// <summary>
    /// The hunt in a lean year: <c>hard</c> (a third of the good game marked, 2 to 6 head), <c>few</c> (two of the kind there is
    /// most of, the oldest), or <c>spare</c> (the colony's hunting marks on the wild taken off; the answer's foraging feeds it).
    /// </summary>
    public class DilemmaEffect_TiesHunt : DilemmaEffect
    {
        public string mode = "hard";

        public override bool ChanceEach => false;

        private static List<Pawn> Few(Map map)
        {
            var game = TiesLand.Game(map).Where(a => map.designationManager.DesignationOn(a) == null).ToList();
            var most = game.GroupBy(a => a.def).OrderByDescending(g => g.Count()).FirstOrDefault();
            return most == null ? new List<Pawn>() : most.OrderByDescending(a => a.ageTracker?.AgeBiologicalYearsFloat ?? 0f).Take(TiesMath.FewHunt).ToList();
        }

        private static List<Pawn> Marked(Map map) =>
            map.mapPawns.AllPawnsSpawned.Where(a => a.Faction == null && a.RaceProps?.Animal == true && map.designationManager.DesignationOn(a, DesignationDefOf.Hunt) != null).ToList();

        private static DilemmaEffect_Hunt Hard(Map map) => new DilemmaEffect_Hunt { count = TiesMath.HardHunt(TiesLand.Game(map).Count), always = true };

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null || mode == "spare") return null;
            return !TiesLand.AnyHunter(ctx.map) || TiesLand.Game(ctx.map).Count == 0 ? "CC_Ties_NoGame".Translate().ToString() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var map = ctx?.map;
            if (map == null) return;
            switch (mode)
            {
                case "hard":
                    Hard(map).Describe(ctx, sheet);
                    break;
                case "few":
                    var few = Few(map);
                    if (few.Count > 0) sheet.Play("CC_Ties_Impact_HuntFew".Translate(TextUtil.JoinAnd(few.Select(a => a.LabelShort).ToList())).Resolve(), "CC_Ties_Impact_HuntFewBrief".Translate().Resolve());
                    break;
                default:
                    int n = Marked(map).Count;
                    if (n > 0) sheet.Add(ImpactKind.Other, 0, "CC_Ties_Impact_Spare".Translate(n).Resolve(), "CC_Ties_Impact_SpareBrief".Translate().Resolve(), "tiesspare");
                    break;
            }
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                switch (mode)
                {
                    case "hard":
                        Hard(map).Apply(ctx);
                        break;
                    case "few":
                        if (!TiesLand.AnyHunter(map)) return;
                        var few = Few(map);
                        foreach (var a in few) map.designationManager.AddDesignation(new Designation(a, DesignationDefOf.Hunt));
                        if (few.Count > 0)
                            Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_Ties_HuntFew".Translate(TextUtil.JoinAnd(few.Select(a => a.LabelShort).ToList()).Named("NAMES")).Resolve(),
                                new LookTargets(few), MessageTypeDefOf.NeutralEvent);
                        break;
                    default:
                        foreach (var a in Marked(map)) map.designationManager.RemoveAllDesignationsOn(a);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the lean year's hunt", e);
            }
        }
    }

    /// <summary>
    /// The water shared: <see cref="paid"/> or not, the neighbours' few ({COUNT}) walk in and spend some hours at the colony's
    /// water, then go; they think better of the colony (more when it asked nothing), the colony has the silver when it asked, and
    /// the still water stands a little lower for a few days (LandWet: the land's water reads drier while they draw).
    /// </summary>
    public class DilemmaEffect_TiesWater : DilemmaEffect
    {
        public bool paid;

        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.faction == null || ctx.faction.defeated || ctx.faction.HostileTo(Faction.OfPlayer) ? "CC_Ties_NoNeighbours".Translate().ToString() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = ctx as TiesContext;
            if (c?.faction == null) return;
            sheet.Play("CC_Ties_Impact_Water".Translate(c.faction.Name.Named("PEOPLE"), c.count.Named("N"), TiesMath.WaterHours.Named("HOURS")).Resolve(), "CC_Ties_Impact_WaterBrief".Translate().Resolve());
            sheet.Goodwill(c.faction, paid ? TiesMath.WaterGoodwillPaid : TiesMath.WaterGoodwillShared);
            if (paid) sheet.Silver(c.price);
            sheet.Add(ImpactKind.Other, -1, "CC_Ties_Impact_WaterLower".Translate(TiesMath.DrawnDays).Resolve(), "CC_Ties_Impact_WaterLowerBrief".Translate().Resolve(), "tieswater");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            var f = c?.faction;
            var map = c?.map;
            if (f == null || map == null) return;
            try
            {
                var at = PlaySpots.WaterCell(map, null);
                if (!at.IsValid) at = c.spot;
                var kind = Arrivals.PersonKind(f);
                var people = new List<Pawn>();
                for (int i = 0; i < Math.Max(1, c.count) && kind != null; i++)
                {
                    var req = new PawnGenerationRequest(kind, f, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true, canGeneratePawnRelations: false, colonistRelationChanceFactor: 0f);
                    var p = PawnGenerator.GeneratePawn(req);
                    if (p != null) people.Add(p);
                }
                if (people.Count > 0 && Arrivals.Visit(people, map, f, at.IsValid ? at : (IntVec3?)null, TiesMath.WaterHours) != null)
                    Tell.Message(NewsKind.World, Importance.Notable, map, "CC_Ties_WaterCome".Translate(f.Name.Named("PEOPLE"), people.Count.Named("N")).Resolve(), new LookTargets(people),
                        MessageTypeDefOf.NeutralEvent);
                WorldSituationWorker.Goodwill(f, paid ? TiesMath.WaterGoodwillPaid : TiesMath.WaterGoodwillShared, GoodwillWhy.ForEffects);
                if (paid) Couriers.PaySilver(map, at.IsValid ? at : IntVec3.Invalid, c.price, f, people.FirstOrDefault(p => p.Spawned));
                var book = TiesBook.Instance;
                if (book != null) TiesBook.Add(book.drawn, Homes.KeyOf(map), (Find.TickManager.TicksGame + TiesMath.DrawnDays * GenDate.TicksPerDay).ToString(), TiesMath.MaxDrawn);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the water shared", e);
            }
        }
    }

    /// <summary>The beast new to the land marked for taming (the game's own taming, the handler's work); not for a kind that can't be, or a handler not skilled enough.</summary>
    public class DilemmaEffect_TiesTame : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => TiesLand.CantTame(ctx?.stranger, ctx?.a);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (x == null || TiesLand.CantTame(x, ctx.a) != null) return;
            sheet.Play("CC_Ties_Impact_Tame".Translate(x.LabelShort.Named("BEAST"), (ctx.a?.LabelShort ?? "?").Named("PAWN")).Resolve(), "CC_Ties_Impact_TameBrief".Translate().Resolve());
            float revenge = PawnUtility.GetManhunterOnTameFailChance(x);
            if (revenge > 0f)
                sheet.Add(ImpactKind.Health, -1, "CC_PEv_Impact_Revenge".Translate(x.LabelShort, revenge.ToStringPercent()).Resolve(), "CC_PEv_Impact_RevengeBrief".Translate().Resolve(), "tiestame");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx?.stranger;
            if (x == null || TiesLand.CantTame(x, ctx.a) != null) return;
            var dm = x.Map.designationManager;
            dm.RemoveAllDesignationsOn(x);
            dm.AddDesignation(new Designation(x, DesignationDefOf.Tame));
        }
    }

    /// <summary>The beast new to the land watched: A walks out to a few cells from it (the answer's lesson is what they learn by it).</summary>
    public class DilemmaEffect_TiesWatch : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (x == null || !x.Spawned || ctx.a == null) return;
            sheet.Play("CC_Ties_Impact_Watch".Translate((ctx.a.LabelShort).Named("PAWN"), x.LabelShort.Named("BEAST")).Resolve(), "CC_Ties_Impact_WatchBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx?.stranger;
            var a = ctx?.a;
            if (x == null || !x.Spawned || a == null || !a.Spawned || a.Map != x.Map) return;
            if (CellFinder.TryFindRandomCellNear(x.Position, x.Map, 8, c => c.Standable(x.Map) && c.DistanceTo(x.Position) >= 5f && a.CanReach(c, PathEndMode.OnCell, Danger.Some), out var at))
                OwnHappenings.GoTo(a, at);
        }
    }

    /// <summary>The worn pasture sown again (TiesLand.Resow): B, the grower, walks out to it, its worn ground given back, the land's grass set on the bare, its grazing begun again.</summary>
    public class DilemmaEffect_TiesResow : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => (ctx as TiesContext)?.block < 0 ? "CC_Ties_PastureGone".Translate().ToString() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = ctx as TiesContext;
            if (c == null || c.block < 0) return;
            sheet.Play("CC_Ties_Impact_Resow".Translate((c.b?.LabelShort ?? "?").Named("PAWN")).Resolve(), "CC_Ties_Impact_ResowBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            if (c?.map == null || c.block < 0) return;
            try
            {
                int n = TiesLand.Resow(c.map, c.block);
                if (c.b != null && c.b.Spawned && c.b.Map == c.map && c.spot.IsValid) OwnHappenings.GoTo(c.b, c.spot);
                // Seed blowing over the pasture as it is sown (Quiet Wonders', where it is on), as where the land grows back.
                if (n > 0 && c.spot.IsValid) QWLand.Seeds(c.map, c.spot, QWLandMath.SeedsWhereNew, LandMath.Block / 3f);
                if (n > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, c.map, "CC_Ties_Resown".Translate(n.Named("N"), (c.spot.IsValid ? StorytellerEvents.Direction(c.map, c.spot) : "").Named("PLACE")).Resolve(),
                        c.spot.IsValid ? new LookTargets(c.spot, c.map) : LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the pasture sown again", e);
            }
        }
    }

    /// <summary>The field set to the crop the land asks for ({CROP}): the whole of it, or (<see cref="half"/>) the half farther from the colony as a field of its own.</summary>
    public class DilemmaEffect_TiesCrop : DilemmaEffect
    {
        public bool half;

        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            var z = c?.Field;
            if (z == null) return "CC_Ties_FieldGone".Translate().ToString();
            return c.other == null || z.GetPlantDefToGrow() == c.other || !PlantUtility.CanSowOnGrower(c.other, z) ? "CC_Ties_CropNo".Translate((c.other?.label ?? "").Named("CROP")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = ctx as TiesContext;
            var z = c?.Field;
            if (z == null || c.other == null) return;
            string was = z.GetPlantDefToGrow()?.label ?? "";
            sheet.Play((half ? "CC_Ties_Impact_CropHalf" : "CC_Ties_Impact_Crop").Translate(z.label.Named("FIELD"), c.other.label.Named("CROP"), was.Named("WAS")).Resolve(),
                "CC_Ties_Impact_CropBrief".Translate(c.other.label.Named("CROP")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = ctx as TiesContext;
            var z = c?.Field;
            if (z == null || c.other == null) return;
            try
            {
                Zone_Growing set = z;
                if (half && z.Cells.Count >= 2)
                {
                    var center = TemplatePlanner.ColonyCenter(c.map);
                    var far = z.Cells.OrderByDescending(x => x.DistanceToSquared(center)).Take(z.Cells.Count / 2).ToList();
                    foreach (var x in far) z.RemoveCell(x);
                    set = Sowing.MakeZone(c.map, c.other, far);
                    if (set == null)
                    {
                        foreach (var x in far) z.AddCell(x);
                        return;
                    }
                }
                else set.SetPlantDefToGrow(c.other);
                Tell.Message(NewsKind.Land, Importance.Notable, c.map, "CC_Ties_CropSet".Translate(set.label.Named("FIELD"), c.other.label.Named("CROP")).Resolve(), new LookTargets(set.Cells[0], c.map),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: the crop for a changing land", e);
            }
        }
    }
}
