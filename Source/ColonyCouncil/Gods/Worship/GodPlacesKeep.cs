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
    [DefOf]
    public static class GodPlacesDefOf
    {
        public static ThoughtDef Rimfolk_Place_Defiled;
        public static ThoughtDef Rimfolk_Place_Cleansed;
        public static ThoughtDef Rimfolk_Place_Holy;

        static GodPlacesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GodPlacesDefOf));
    }

    /// <summary>
    /// The gods' places kept, felt and reacted to (the player, 6 December 2026: "it really feels like a god, a higher power
    /// that has intentions and also character ... they should be selective, and it should make sense when they interact into
    /// the world, and it should feel special"; docs/HANDOFF.md, the gods' places, points 2 and 4 to 8). The rules are in
    /// GodPlacesMath.
    /// <list type="bullet">
    /// <item>Its keeper: the believer named to tend it walks over every few days in their free time; gone, another who would
    /// keep it takes it on; a place from an older save gets its most devout believer, without a word.</item>
    /// <item>What it does nearby: those who hold its god feel it when they work, rest or grieve near it, each god by its
    /// domain (the fields, the hearth, the sick, sleepers, fighters on guard, mourners ...): a small mood, stronger at a holy
    /// place.</item>
    /// <item>Its own rite: the hour and what is done (a fire lit, water poured, silence kept ...), with its look at the place.</item>
    /// <item>Its care shown: a long-kept place has candles, flowers or a lit brazier by it and a faint glow at night
    /// (<see cref="GodPlaceLooks"/>); a cold one gathers dust.</item>
    /// <item>Others: a visitor whose people hold the god stops there to pray; raiders of a rival faith may defile it (it then
    /// counts for nothing until its keeper cleanses it); an animal of the god's kind comes up to a long-kept place now and then;
    /// rarely the god's own sign at a long-kept temple.</item>
    /// <item>Its story: holy where a prayer or a rite was answered, unlucky where a rite went badly, each in the colony's book.</item>
    /// </list>
    /// </summary>
    public static class GodPlacesKeep
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        public const string TendJob = "Rimfolk_Worship_Tend", DefileJob = "Rimfolk_Worship_Defile";

        // ================= The keeper =================

        /// <summary>A place from before keepers (an older save): its most devout believer who keeps no other place keeps it now, without a word.</summary>
        public static void Grandfather(ShrineRecord s, Map map)
        {
            var g = Gods.ById(s.god);
            if (g == null) return;
            var k = GodPlaces.BestKeeper(map, g, s.thing, null);
            s.keeper = k;
            s.keeperName = k?.LabelShort ?? "";
        }

        /// <summary>A keeper gone (dead, no longer the colony's, no longer holding the god): another who would keep it takes it on, said once.</summary>
        private static void Keepers(WorshipBook b, Map map)
        {
            foreach (var s in b.shrines.Where(x => x != null && !x.pending && x.Live && x.thing.Map == map && x.keeperName != null).ToList())
            {
                var g = Gods.ById(s.god);
                if (g == null) continue;
                var k = s.keeper;
                if (k != null && !k.Dead && !k.Destroyed && Worship.Ours(k) && GodPlaces.HoldsFor(k, g)) continue;
                var next = GodPlaces.BestKeeper(map, g, s.thing, null);
                if (k == null && next == null) continue;
                s.keeper = next;
                s.keeperName = next?.LabelShort ?? "";
                if (next != null)
                    Tell.Minor(NewsKind.Colony, Importance.Flavor, map, "CC_GP_KeeperNew".Translate(next.LabelShort.Named("PAWN"), s.thing.LabelShort.Named("PLACE"),
                        Worship.Called(g).Named("GOD")).Resolve(), s.thing);
                else
                    Tell.Minor(NewsKind.Colony, Importance.Flavor, map, "CC_GP_KeeperNone".Translate(s.thing.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD")).Resolve(), s.thing);
            }
        }

        /// <summary>
        /// The keeper's walk: a place gone a couple of days untended is tended by its keeper in their free time (one at a home
        /// at a time); a defiled one is cleansed by its keeper, else by whoever holds its god, once the danger is past.
        /// </summary>
        private static void Tending(WorshipBook b, Map map, int now)
        {
            if (MapFacts.DangerOf(map) != StoryDanger.None) return;
            if (map.mapPawns.FreeColonistsSpawned.Any(p => p.CurJobDef?.defName == TendJob)) return;
            foreach (var s in b.shrines.Where(x => x != null && !x.pending && x.Live && x.thing.Map == map).ToList())
            {
                var g = Gods.ById(s.god);
                if (g == null) continue;
                if (s.Defiled)
                {
                    var who = new List<Pawn>();
                    if (s.keeper != null) who.Add(s.keeper);
                    who.AddRange(GodPlaces.Holders(map, g).Where(p => !p.DevelopmentalStage.Juvenile()).OrderByDescending(p => PawnGods.HoldOf(p, g)));
                    foreach (var p in who.Distinct())
                        if (p.Spawned && p.Map == map && WorshipJobs.Free(p, false) && p.CanReach(s.thing, PathEndMode.Touch, Danger.Some)
                            && WorshipJobs.Start(p, WorshipJobs.At(TendJob, s.thing, GodPlacesMath.CleanseTicks)))
                            return;
                    continue;
                }
                var k = s.keeper;
                if (k == null || !k.Spawned || k.Map != map || GodPlaces.DaysUntended(s) < GodPlacesMath.TendEveryDays) continue;
                if (!WorshipJobs.Free(k) || !k.CanReach(s.thing, PathEndMode.Touch, Danger.Some)) continue;
                if (WorshipJobs.Start(k, WorshipJobs.At(TendJob, s.thing, GodPlacesMath.TendTicks))) return;
            }
        }

        /// <summary>The keeper has walked over: a word to the god as they set to work (the cleansing's own words at a defiled place).</summary>
        public static void TendArrive(Pawn p, Thing place)
        {
            var r = Worship.Book?.ShrineOf(place);
            var g = Shrines.GodAt(place);
            if (r == null || g == null) return;
            Worship.Say(p, "Rimfolk_Pool_Worship_Tend", g, null, r.Defiled ? "defiled" : "tending", r.keeper == p ? "keeper" : null);
        }

        /// <summary>Tended: swept, the dust and litter round it cleared; or, defiled, cleansed and counting again.</summary>
        public static void TendDone(Pawn p, Thing place)
        {
            var r = Worship.Book?.ShrineOf(place);
            var g = Shrines.GodAt(place);
            if (r == null || g == null || place?.Map == null) return;
            Sweep(place, r.Defiled ? 8 : 2);
            if (r.Defiled)
            {
                Cleansed(r, g, p);
                return;
            }
            GodPlaces.Tend(place);
            FleckMaker.ThrowDustPuff(place.TrueCenter(), place.Map, 0.6f);
        }

        private static void Sweep(Thing place, int most)
        {
            var dirt = GenRadial.RadialDistinctThingsAround(place.Position, place.Map, 2.9f, true).Where(x => x is Filth).Take(most).ToList();
            foreach (var f in dirt)
                if (!f.Destroyed) f.Destroy();
        }

        /// <summary>A place gone cold: a little dust settles on it, once (swept away when it is tended again).</summary>
        public static void Dust(Thing place)
        {
            if (place?.Map == null) return;
            try
            {
                var cell = GenAdj.CellsAdjacent8Way(place).Where(c => c.InBounds(place.Map) && c.Standable(place.Map)).InRandomOrder().FirstOrDefault();
                if (cell.IsValid) FilthMaker.TryMakeFilth(cell, place.Map, ThingDefOf.Filth_Dirt, 2);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("worship: a cold place's dust", e);
            }
        }

        // ================= What it does nearby =================

        /// <summary>The mood a kept place gives those who hold its god nearby, by what it does (Rimfolk_Place_&lt;Effect&gt;).</summary>
        public static ThoughtDef EffectThought(PlaceEffect e) => e == PlaceEffect.None ? null : DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_Place_" + e);

        public static PlaceEffect EffectOf(God g) => g == null ? PlaceEffect.None : GodPlacesMath.EffectOf(g.domain, g.second);

        /// <summary>
        /// The hour: those who hold a god and are near its kept place (not cold, not defiled, not held unlucky), doing what its
        /// god is believed to look after (working the fields, cooking, lying sick, asleep, on guard, grieving ...), feel it: a
        /// small mood, stronger at a holy place. Each once in a few hours.
        /// </summary>
        private static void Effects(WorshipBook b, Map map)
        {
            var people = map.mapPawns.FreeColonistsSpawned;
            if (people.Count == 0) return;
            bool threat = MapFacts.ThreatOn(map);
            foreach (var s in Shrines.Of(map, null))
            {
                var g = Gods.ById(s.god);
                var care = GodPlaces.CareOf(s);
                if (g == null || !GodPlacesMath.EffectOn(care != PlaceCare.Cold, s.Defiled, s.unlucky >= 0 && s.holy < 0)) continue;
                var e = EffectOf(g);
                var def = EffectThought(e);
                if (def == null) continue;
                bool holy = s.holy >= 0;
                float reach = GodPlacesMath.EffectReach(holy);
                foreach (var p in people)
                {
                    if (!p.Position.InHorDistOf(s.thing.Position, reach) || !GodPlaces.HoldsFor(p, g) || !Doing(p, e, map, threat)) continue;
                    if (!Interplay.Ready("godplace-near|" + p.thingIDNumber + "|" + s.god, 0.25f)) continue;
                    CouncilGameComponent.GiveThought(p, def, null, -1f, null, GodPlacesMath.EffectStage(holy));
                }
            }
        }

        private static bool Doing(Pawn p, PlaceEffect e, Map map, bool threat)
        {
            var job = p.CurJob;
            var def = job?.def;
            var work = job?.workGiverDef?.workType;
            var recipe = job?.bill?.recipe;
            switch (e)
            {
                case PlaceEffect.Fields: return work == WorkTypeDefOf.Growing || def == JobDefOf.Sow || def == JobDefOf.Harvest || def == JobDefOf.HarvestDesignated;
                case PlaceEffect.Animals: return work == WorkTypeDefOf.Handling;
                case PlaceEffect.Butcher: return def == JobDefOf.Hunt || recipe != null && recipe.defName.IndexOf("Butcher", StringComparison.OrdinalIgnoreCase) >= 0;
                case PlaceEffect.Hearth: return def == JobDefOf.Ingest || recipe?.ProducedThingDef?.IsIngestible == true;
                case PlaceEffect.Sick: return p.InBed() && HealthAIUtility.ShouldSeekMedicalRest(p);
                case PlaceEffect.Sleep: return !p.Awake() && p.InBed();
                case PlaceEffect.Mourn:
                    var mems = p.needs?.mood?.thoughts?.memories?.Memories;
                    return mems != null && mems.Any(m => m != null && Flavor.IsGriefThought(m.def?.defName));
                case PlaceEffect.Craft:
                    return recipe != null && recipe.ProducedThingDef != null && !recipe.ProducedThingDef.IsIngestible && recipe.defName.IndexOf("Butcher", StringComparison.OrdinalIgnoreCase) < 0;
                case PlaceEffect.Water:
                    return def != null && def.defName.IndexOf("Fish", StringComparison.OrdinalIgnoreCase) >= 0
                           || def?.joyKind != null && GenRadial.RadialCellsAround(p.Position, 3f, true).Any(c => c.InBounds(map) && c.GetTerrain(map)?.IsWater == true);
                case PlaceEffect.Storm: return p.Awake() && !map.roofGrid.Roofed(p.Position) && map.weatherManager?.curWeather != null && map.weatherManager.curWeather.rainRate > 0.1f;
                case PlaceEffect.Guard: return threat && p.Drafted;
                default: return false;
            }
        }

        // ================= Each god's own rite =================

        public static RiteWay WayOf(God g) => g == null ? RiteWay.Plain : GodPlacesMath.WayOf(g.domain, g.second);

        /// <summary>What is done at the god's rite, in a sentence for the news ("A fire was lit before the shrine and bread broken over it.").</summary>
        public static string WayWords(God g, Thing place) =>
            ("CC_GP_Way_" + WayOf(g)).Translate((place?.LabelShort ?? "?").Named("PLACE"), Worship.Called(g).Named("GOD")).Resolve();

        /// <summary>When the god's rite is held, in a few words ("in the evening").</summary>
        public static string WayHourWords(God g) => ("CC_GP_WayHour_" + WayOf(g)).Translate().Resolve();

        /// <summary>A rite kept in silence: no chant (the dead's, the void's).</summary>
        public static bool Silent(Thing place) => GodPlacesMath.WaySilent(WayOf(Shrines.GodAt(place)));

        /// <summary>
        /// The way's look at the place during its rite, now and then: Quiet Wonders' effects where they are on (embers for the
        /// fire, water's signs for the waters, lights for the candles and the machine, steam for the herbs, sparks for the tools
        /// and the blade, leaves for the green and the grain), else the game's own; silence shows nothing.
        /// </summary>
        public static void WayFx(Thing place)
        {
            var map = place?.Map;
            var g = Shrines.GodAt(place);
            if (map == null || g == null) return;
            try
            {
                var at = place.TrueCenter();
                var w = WayOf(g);
                int qw = 0;
                if (QWGodFx.On)
                    switch (w)
                    {
                        case RiteWay.Fire: qw += QWGodFx.Embers(map, at, 2, 0.4f); break;
                        case RiteWay.Water: qw += QWGodFx.WaterSigns(map, at, 2, 0.6f); break;
                        case RiteWay.Candle: qw += QWGodFx.Lights(map, at, new Color(1f, 0.85f, 0.55f), 2, 0.5f); break;
                        case RiteWay.Light: qw += QWGodFx.Lights(map, at, new Color(0.75f, 0.9f, 1f), 2, 0.5f); break;
                        case RiteWay.Herbs: qw += QWGodFx.Steam(map, at, 1, 0.4f); break;
                        case RiteWay.Tool:
                        case RiteWay.Blade: qw += QWGodFx.Sparks(map, at, 2); break;
                        case RiteWay.Grain:
                        case RiteWay.Green:
                        case RiteWay.Wind:
                        case RiteWay.Bone: qw += QWGodFx.God(map, g, at, 2, 0.8f); break;
                        case RiteWay.Silence:
                        case RiteWay.Dark: return;
                        default: qw += QWGodFx.God(map, g, at, 1, 0.6f); break;
                    }
                if (qw > 0) return;
                switch (w)
                {
                    case RiteWay.Fire: FleckMaker.ThrowFireGlow(at, map, 0.8f); FleckMaker.ThrowSmoke(at, map, 0.6f); break;
                    case RiteWay.Water: FleckMaker.WaterSplash(at, map, 0.8f, 0.5f); break;
                    case RiteWay.Candle:
                    case RiteWay.Light: FleckMaker.ThrowLightningGlow(at, map, 0.6f); break;
                    case RiteWay.Herbs: FleckMaker.ThrowSmoke(at, map, 0.5f); break;
                    case RiteWay.Tool:
                    case RiteWay.Blade: FleckMaker.ThrowMicroSparks(at, map); break;
                    case RiteWay.Silence:
                    case RiteWay.Dark: break;
                    default: FleckMaker.ThrowDustPuff(at, map, 0.6f); break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("worship: a rite's look", e);
            }
        }

        // ================= Holy and unlucky =================

        /// <summary>
        /// A prayer said at the place, or a rite held there, was answered: those who hold its god say the place is holy (the
        /// first time said and written in the colony's book), and nobody calls it unlucky any more.
        /// </summary>
        public static void Answered(Thing place, God g, Pawn by)
        {
            var r = Worship.Book?.ShrineOf(place);
            var map = place?.Map;
            if (r == null || r.pending || g == null || map == null) return;
            r.answers++;
            r.unlucky = -1;
            if (r.holy >= 0) return;
            r.holy = Now;
            string text = "CC_GP_Holy".Translate(place.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD"), (by?.LabelShort ?? "?").Named("PAWN")).Resolve();
            Tell.Minor(NewsKind.Colony, Importance.Notable, map, text, place);
            Worship.Booked(g, map, place.Position, text, by);
            foreach (var p in GodPlaces.Holders(map, g)) CouncilGameComponent.GiveThought(p, GodPlacesDefOf.Rimfolk_Place_Holy);
        }

        /// <summary>A rite went badly at a place (not a holy one): some say it is unlucky now; a good or fine rite there lifts it.</summary>
        public static void RiteWent(Thing place, God g, RiteOutcome o)
        {
            var r = Worship.Book?.ShrineOf(place);
            var map = place?.Map;
            if (r == null || r.pending || g == null || map == null) return;
            if (GodPlacesMath.MakesUnlucky(o, r.holy >= 0) && r.unlucky < 0)
            {
                r.unlucky = Now;
                string text = "CC_GP_Unlucky".Translate(place.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD")).Resolve();
                Tell.Minor(NewsKind.Colony, Importance.Flavor, map, text, place);
                Worship.Booked(g, map, place.Position, text);
            }
            else if (GodPlacesMath.LiftsUnlucky(o) && r.unlucky >= 0)
            {
                r.unlucky = -1;
                Tell.Minor(NewsKind.Colony, Importance.Flavor, map, "CC_GP_UnluckyLifted".Translate(place.LabelShort.Named("PLACE")).Resolve(), place);
            }
        }

        /// <summary>The rite's luck for its score: 1 at a holy place, -1 at one held unlucky.</summary>
        public static int Luck(Thing place)
        {
            var r = Worship.Book?.ShrineOf(place);
            if (r == null) return 0;
            return r.holy >= 0 ? 1 : r.unlucky >= 0 ? -1 : 0;
        }

        // ================= Others react =================

        private static bool Visitor(Pawn p) =>
            p != null && p.RaceProps.Humanlike && p.Faction != null && !p.Faction.IsPlayer && !p.Downed && !p.InMentalState && !p.IsPrisoner && p.GetLord() != null;

        /// <summary>
        /// The hour, all quiet: a visitor or a trader whose people hold the god stops at its kept place to pray (the game's own
        /// visitors; once in a few days a place; never while pilgrims are about).
        /// </summary>
        private static void Visitors(WorshipBook b, Map map, int now)
        {
            if (MapFacts.DangerOf(map) != StoryDanger.None || b.Mark(Gods.HomeKey(map), "pilgrims") is HomeMark m && now <= m.until) return;
            var guests = map.mapPawns.AllPawnsSpawned.Where(p => Visitor(p) && !p.Faction.HostileTo(Faction.OfPlayer)).ToList();
            if (guests.Count == 0 || guests.Any(p => p.CurJobDef?.defName == WorshipJobs.VisitJob)) return;
            foreach (var s in Shrines.Of(map, null).InRandomOrder())
            {
                if (s.visited >= 0 && now - s.visited < GodPlacesMath.VisitorDays * GenDate.TicksPerDay || GodPlaces.Neglected(s)) continue;
                var g = Gods.ById(s.god);
                if (g == null || !Rand.Chance(GodPlacesMath.VisitorChance)) continue;
                foreach (var p in guests.Where(x => Gods.Of(x.Faction).Contains(g)).InRandomOrder())
                {
                    if (!p.CanReach(s.thing, PathEndMode.Touch, Danger.Some)) continue;
                    if (!WorshipJobs.Start(p, WorshipJobs.At(WorshipJobs.VisitJob, s.thing, Rand.Range(700, 1000)))) continue;
                    s.visited = now;
                    return;
                }
            }
        }

        /// <summary>A visitor has prayed at the place (not a pilgrim of the temple's): it is tended, their people a little warmer to the colony once a season, told plainly.</summary>
        public static void VisitorPrayed(Pawn p, Thing place)
        {
            var g = Shrines.GodAt(place);
            var map = place?.Map;
            if (g == null || map == null || p?.Faction == null) return;
            GodPlaces.Tend(place);
            bool warmer = Interplay.Ready("godplace-goodwill|" + p.Faction.loadID, GenDate.DaysPerQuadrum);
            if (warmer) WorldSituationWorker.Goodwill(p.Faction, GodPlacesMath.VisitorGoodwill, GoodwillWhy.SharedGod, false);
            string text = (warmer ? "CC_GP_VisitorPrayed_Goodwill" : "CC_GP_VisitorPrayed").Translate(p.LabelShort.Named("PAWN"), p.Faction.Name.Named("PEOPLE"),
                place.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD")).Resolve();
            Tell.Minor(NewsKind.World, Importance.Flavor, map, text, place);
            Worship.Witness(g, map, GodActKind.Favour, text, place.Position);
        }

        /// <summary>Whether a people holds a god that is a rival of this one (its raiders may go for the god's place).</summary>
        public static bool RivalFaith(Faction f, God g) =>
            f != null && g != null && Gods.Of(f).Any(h => h != null && h != g && (Gods.Rivals(h).Contains(g) || Gods.Rivals(g).Contains(h)));

        /// <summary>
        /// The hour of a raid: a raider whose people hold a rival of a god, near its kept place, may go for it and defile it
        /// (GodPlacesMath.DefileChance, once in DefileGapDays at a home: rarer than the game's own raiders breaking things).
        /// </summary>
        private static void Raiders(WorshipBook b, Map map)
        {
            if (MapFacts.DangerOf(map) == StoryDanger.None) return;
            var raiders = map.mapPawns.AllPawnsSpawned.Where(p => Visitor(p) && p.Faction.HostileTo(Faction.OfPlayer)).ToList();
            if (raiders.Count == 0 || raiders.Any(p => p.CurJobDef?.defName == DefileJob)) return;
            var def = WorshipJobs.Def(DefileJob);
            if (def == null) return;
            foreach (var s in Shrines.Of(map, null))
            {
                var g = Gods.ById(s.god);
                if (g == null) continue;
                var raider = raiders.FirstOrDefault(p => RivalFaith(p.Faction, g) && p.Position.InHorDistOf(s.thing.Position, GodPlacesMath.DefileNear)
                                                         && p.CanReach(s.thing, PathEndMode.Touch, Danger.Deadly));
                if (raider == null || !Rand.Chance(GodPlacesMath.DefileChance) || !Interplay.Ready("godplace-defile|" + map.uniqueID, GodPlacesMath.DefileGapDays)) continue;
                var job = JobMaker.MakeJob(def, s.thing);
                raider.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                return;
            }
        }

        /// <summary>
        /// Raiders of a rival faith have defiled a god's place: it is knocked about and littered, it counts for nothing until
        /// it is cleansed (no prayers, rites or comfort there), those who hold its god are upset, and the colony's book keeps it.
        /// </summary>
        public static void Defiled(Thing place, Pawn raider)
        {
            var r = Worship.Book?.ShrineOf(place);
            var g = Shrines.GodAt(place);
            var map = place?.Map;
            if (r == null || r.pending || r.Defiled || g == null || map == null) return;
            r.defiled = Now;
            r.defiledBy = raider?.Faction?.Name;
            try
            {
                if (place.def.useHitPoints) place.HitPoints = Math.Max(1, place.HitPoints - Mathf.RoundToInt(place.MaxHitPoints * 0.15f));
                var litter = DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Trash") ?? ThingDefOf.Filth_Dirt;
                foreach (var c in GenAdj.CellsAdjacent8Way(place).Where(c => c.InBounds(map) && c.Standable(map)).InRandomOrder().Take(3))
                    FilthMaker.TryMakeFilth(c, map, litter, 1);
                FleckMaker.ThrowDustPuff(place.TrueCenter(), map, 1.2f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("worship: a place defiled", e);
            }
            string text = "CC_GP_Defiled".Translate((r.defiledBy ?? "?").Named("PEOPLE"), place.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD")).Resolve();
            Tell.Message(NewsKind.Colony, Importance.Important, map, text, place, MessageTypeDefOf.NegativeEvent);
            Worship.Booked(g, map, place.Position, text);
            foreach (var p in GodPlaces.Holders(map, g)) CouncilGameComponent.GiveThought(p, GodPlacesDefOf.Rimfolk_Place_Defiled);
        }

        /// <summary>A defiled place cleansed by its keeper (or one who holds its god): it counts again, and the colony's book keeps it.</summary>
        private static void Cleansed(ShrineRecord r, God g, Pawn p)
        {
            var place = r.thing;
            var map = place.Map;
            r.defiled = -1;
            r.defiledBy = null;
            r.tended = Now;
            r.dusted = false;
            Worship.Glow(map, place.Position, g);
            string text = "CC_GP_Cleansed".Translate(p.LabelShort.Named("PAWN"), place.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD")).Resolve();
            Tell.Minor(NewsKind.Colony, Importance.Notable, map, text, place);
            Worship.Booked(g, map, place.Position, text, p);
            CouncilGameComponent.GiveThought(p, GodPlacesDefOf.Rimfolk_Place_Cleansed);
        }

        /// <summary>
        /// The day: an animal of the god's own kind (SacredKinds) roaming the land walks up to its long-kept place and stays by
        /// it a while, now and then; seen and told plainly, nothing more made of it.
        /// </summary>
        private static void Beasts(WorshipBook b, Map map)
        {
            foreach (var s in Shrines.Of(map, null))
            {
                var g = Gods.ById(s.god);
                if (g == null || GodPlaces.CareOf(s) != PlaceCare.LongKept || !Rand.Chance(GodPlacesMath.BeastChance)) continue;
                var kinds = SacredKinds.Of(g);
                if (kinds.Count == 0) continue;
                var beast = map.mapPawns.AllPawnsSpawned.Where(a => a.Faction == null && a.RaceProps.Animal && kinds.Contains(a.def) && !a.Downed && !a.InMentalState)
                    .InRandomOrder().FirstOrDefault(a => a.CanReach(s.thing, PathEndMode.Touch, Danger.Some));
                if (beast == null || !CellFinder.TryFindRandomCellNear(s.thing.Position, map, 3, c => c.Standable(map) && beast.CanReach(c, PathEndMode.OnCell, Danger.Some), out var cell))
                    continue;
                if (!Interplay.Ready("godplace-beast|" + s.thing.thingIDNumber, GodPlacesMath.BeastDays)) continue;
                beast.jobs.StartJob(JobMaker.MakeJob(JobDefOf.GotoWander, cell), JobCondition.InterruptForced, null, false, true);
                Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_GP_Beast".Translate(beast.KindLabel.Named("BEAST"), s.thing.LabelShort.Named("PLACE"),
                    Worship.Called(g).Named("GOD")).Resolve(), beast);
                return;
            }
        }

        /// <summary>
        /// The day: rarely, at a long-kept temple, something happens that its believers take for the god's own sign (the
        /// candles flare, the water stirs ...), through the gods' own sign (Worship.Sign: what was seen, the god named only as
        /// the colony knows it); never twice in a couple of seasons.
        /// </summary>
        private static void TempleSigns(WorshipBook b, Map map, int now)
        {
            foreach (var s in Shrines.Of(map, null))
            {
                var g = Gods.ById(s.god);
                if (g == null || g.kind == GodKind.Dead || GodPlaces.CareOf(s) != PlaceCare.LongKept || !Shrines.IsTemple(s.thing)) continue;
                if (s.signed >= 0 && now - s.signed < GodPlacesMath.TempleSignDays * GenDate.TicksPerDay) continue;
                if (!Rand.Chance(GodPlacesMath.TempleSign(s.holy >= 0))) continue;
                s.signed = now;
                var d = g.domain == GodDomain.None || g.domain == GodDomain.Way ? g.second : g.domain;
                string key = "CC_GP_TempleSign_" + d;
                if (!key.CanTranslate()) key = "CC_GP_TempleSign_None";
                string text = key.Translate(s.thing.LabelShort.Named("PLACE")).Resolve();
                Worship.Sign(g, map, s.thing.Position, PresenceKind.Omen, "CC_GP_TempleSign_Title".Translate().Resolve(), text, s.thing, false, GodActKind.Act, null, "temple");
                return;
            }
        }

        // ================= The hour and the day =================

        public static void Hourly(WorshipBook b, Map map, int now)
        {
            Keepers(b, map);
            Tending(b, map, now);
            Effects(b, map);
            Visitors(b, map, now);
            Raiders(b, map);
            GodPlaceLooks.Refresh(b, map);
        }

        public static void Daily(WorshipBook b, Map map, int now)
        {
            Worship.Safe("an animal at a god's place", () => Beasts(b, map));
            Worship.Safe("a sign at a temple", () => TempleSigns(b, map, now));
        }

        // ================= The place's story, for its inspect line =================

        /// <summary>
        /// How the place is kept and its story, in a few plain lines: who gave it and when, who keeps it, how it is kept (new,
        /// kept, long kept, cold, defiled), holy or unlucky, oaths sworn there, and its god's rite.
        /// </summary>
        public static List<string> Story(ShrineRecord r, God g, bool given = true)
        {
            var lines = new List<string>();
            var t = r?.thing;
            if (t == null || g == null || r.pending) return lines;
            var tile = t.MapHeld?.Tile ?? 0;
            if (given && r.since >= 0)
                lines.Add("CC_GP_Inspect_Given".Translate((r.byName ?? "?").Named("PAWN"), GenDate.DateFullStringAt(GenDate.TickGameToAbs(r.since), Find.WorldGrid.LongLatOf(tile)).Named("DATE"))
                    .Resolve());
            lines.Add(r.keeper != null ? "CC_GP_Inspect_Keeper".Translate(r.keeper.LabelShort.Named("PAWN")).Resolve() : "CC_GP_Inspect_NoKeeper".Translate().Resolve());
            switch (GodPlaces.CareOf(r))
            {
                case PlaceCare.Defiled:
                    lines.Add("CC_GP_Inspect_Defiled".Translate((r.defiledBy ?? "?").Named("PEOPLE")).Resolve());
                    break;
                case PlaceCare.LongKept:
                    lines.Add("CC_GP_Inspect_LongKept".Translate(Math.Max(0, Now - r.since).ToStringTicksToPeriodVague().Named("TIME"), GodPlaceLooks.PieceWords(g).Named("PIECES")).Resolve());
                    break;
                case PlaceCare.Kept:
                    lines.Add("CC_GP_Inspect_Kept".Translate().Resolve());
                    break;
                case PlaceCare.New:
                    lines.Add("CC_GP_Inspect_New".Translate().Resolve());
                    break;
            }
            if (r.holy >= 0) lines.Add((r.answers > 1 ? "CC_GP_Inspect_HolyMore" : "CC_GP_Inspect_Holy").Translate().Resolve());
            else if (r.unlucky >= 0) lines.Add("CC_GP_Inspect_Unlucky".Translate().Resolve());
            if (r.vows > 0) lines.Add("CC_GP_Inspect_Vows".Translate(r.vows.Named("COUNT")).Resolve());
            lines.Add("CC_GP_Inspect_Rite".Translate(WayHourWords(g).Named("HOUR"), ("CC_GP_WayDo_" + WayOf(g)).Translate().Named("WHAT")).Resolve());
            return lines;
        }
    }

    /// <summary>
    /// Raiders of a rival faith going for a god's place (GodPlacesKeep.Raiders): they walk up to it, knock it about for a
    /// few seconds, and leave it defiled (GodPlacesKeep.Defiled). Hurt, downed or the place gone, it ends undone.
    /// </summary>
    public class JobDriver_DefilePlace : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() => "CC_GP_Report_Defile".Translate().Resolve();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => pawn.Downed || Shrines.GodAt(job.targetA.Thing) == null || GodPlaces.IsDesecrated(job.targetA.Thing));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var knock = ToilMaker.MakeToil("DefilePlace");
            knock.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(job.targetA);
                if (pawn.IsHashIntervalTick(100, delta) && job.targetA.Thing is Thing t && t.Spawned) FleckMaker.ThrowDustPuff(t.TrueCenter(), pawn.Map, 0.7f);
            };
            knock.defaultCompleteMode = ToilCompleteMode.Delay;
            knock.defaultDuration = 420;
            knock.WithProgressBarToilDelay(TargetIndex.A);
            knock.handlingFacing = true;
            yield return knock;
            yield return Toils_General.Do(() =>
            {
                try
                {
                    GodPlacesKeep.Defiled(job.targetA.Thing, pawn);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("worship: a place defiled", e);
                }
            });
        }
    }
}
