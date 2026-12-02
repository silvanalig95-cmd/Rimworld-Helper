using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // The content round 8's ten council questions (docs/content-round-8-gods-council.md, R8G-C1 to R8G-C10; Defs/DilemmaDefs/
    // Rimfolk_Round8_Council.xml), in the flavour style of the council's questions: the sea too rough, travellers in the cold,
    // the one made for the cold in the heat, the damp floors, their fire at the edge, the hard winter remembered, the sleeper's
    // casket, short of power at night, the child afraid of the dark and the newcomer's own ways. Each answer plays out on the
    // map with what exists; the few effects here are thin pieces over the game's own ways: a fire built for the travellers with
    // the colony's wood, floors marked for the builders, a casket lain down in, the lights in the empty rooms switched off by
    // hand, a lamp set in a child's room. No saved collection: one context with a word, a floor and the rest of the round's.
    // The pure rules are Gods/OnMap/Round8GodsCouncilMath.cs (R8GCouncilMath).

    /// <summary>
    /// A council question of the eighth round: beside the third round's (a place, a recipe), a word of its own (the kind of
    /// person, the weather, the winter remembered, the people: {KIND}, {WEATHER}, {WINTER}, {PEOPLE}), a floor ({FLOOR}) and a
    /// light ({LIGHT}, the question's thing).
    /// </summary>
    public class R8GContext : DilemmaContextMore
    {
        public string word;
        public TerrainDef floor;

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            string w = word ?? "";
            args.Add(w.Named("KIND"));
            args.Add(w.Named("WEATHER"));
            args.Add(w.Named("WINTER"));
            args.Add(w.Named("PEOPLE"));
            args.Add((floor?.label ?? "").Named("FLOOR"));
            args.Add((thing?.label ?? "").Named("LIGHT"));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref word, "word");
            Scribe_Defs.Look(ref floor, "floor");
        }
    }

    /// <summary>Shared look-ups of the eighth round's council questions.</summary>
    public static class R8GCouncil
    {
        private static int Now => Find.TickManager.TicksGame;

        /// <summary>The colony's age as 0 tribal, 1 medieval, 2 industrial, 3 spacer.</summary>
        public static int AgeOf(TechLevel t) => t <= TechLevel.Neolithic ? 0 : t <= TechLevel.Medieval ? 1 : t <= TechLevel.Industrial ? 2 : 3;

        public static int OurAge => AgeOf(Avail.EffectiveTech);

        /// <summary>A visitor or trader of a people at peace, grown, here on the map (not a guest staying at an inn).</summary>
        public static bool Visiting(Pawn x)
        {
            if (x == null || x.Dead || !x.Spawned || x.Faction == null || x.Faction.IsPlayer || x.Faction.HostileTo(Faction.OfPlayer) || Strangers.IsHospitalityGuest(x)) return false;
            var k = Strangers.KindOf(x);
            return (k == StrangerKind.Visitor || k == StrangerKind.Trader) && x.RaceProps?.Humanlike == true && !x.DevelopmentalStage.Juvenile();
        }

        // ---------------- The sea too rough ----------------

        /// <summary>The colony fishes: a fishing zone of Odyssey's (or a mod's, by its kind's name) on the map.</summary>
        public static bool HasFishingZone(Map map) => map?.zoneManager?.AllZones.Any(z => z.GetType().Name.IndexOf("Fish", StringComparison.OrdinalIgnoreCase) >= 0) ?? false;

        /// <summary>The work type of fishing (Odyssey's, else a mod's by name), or null.</summary>
        public static WorkTypeDef FishingWork => DefDatabase<WorkTypeDef>.GetNamedSilentFail("Fishing")
                                                 ?? DefDatabase<WorkTypeDef>.AllDefsListForReading.FirstOrDefault(w => w.defName.IndexOf("Fish", StringComparison.OrdinalIgnoreCase) >= 0);

        // ---------------- Travellers in the cold ----------------

        public static float Chill(Pawn p) => HediffDefOf.Hypothermia == null ? 0f : p?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Hypothermia)?.Severity ?? 0f;

        /// <summary>The colony's wood in its stores (any wood the game counts as wood: the game's own logs, and a mod's of the same category).</summary>
        public static List<Thing> StoredWood(Map map) =>
            map?.listerThings.ThingsOfDef(ThingDefOf.WoodLog).Where(t => t.Spawned && t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer)).ToList() ?? new List<Thing>();

        public static int WoodCount(Map map) => StoredWood(map).Sum(t => t.stackCount);

        // ---------------- The one made for the cold, in the heat ----------------

        /// <summary>What they are, in a word: their xenotype (Biotech), else their kind's.</summary>
        public static string KindWord(Pawn p) => p?.genes?.Xenotype != null && p.genes.Xenotype != XenotypeDefOf.Baseliner ? p.genes.XenotypeLabel : p?.def?.label ?? "";

        /// <summary>
        /// The comfortable warmth at most of their kind, not of what they wear: their race's own (any race of the player's mods)
        /// with their active genes' offsets on it (the game's heat weakness, a mod's); a coat in summer doesn't count.
        /// </summary>
        public static float ComfyMax(Pawn p)
        {
            try
            {
                if (p?.def == null) return float.NaN;
                float v = p.def.GetStatValueAbstract(StatDefOf.ComfyTemperatureMax);
                var genes = p.genes?.GenesListForReading;
                if (genes != null)
                    foreach (var g in genes)
                        if (g != null && g.Active && g.def?.statOffsets != null)
                            v += g.def.statOffsets.GetStatOffsetFromList(StatDefOf.ComfyTemperatureMax);
                return v;
            }
            catch
            {
                return float.NaN;
            }
        }

        public static float RoomTemp(Pawn p)
        {
            var room = RoomUtil.BedRoom(p);
            return room == null || room.PsychologicallyOutdoors ? float.NaN : room.Temperature;
        }

        // ---------------- The damp floors ----------------

        /// <summary>A cell of bare ground: the land's own, no floor laid over it.</summary>
        public static bool Bare(Map map, IntVec3 c)
        {
            var t = c.GetTerrain(map);
            return t != null && !t.layerable && !t.IsWater && t.passability != Traversability.Impassable && map.terrainGrid.UnderTerrainAt(c) == null;
        }

        /// <summary>The bare cells of a room that a floor could be laid on (nothing standing there that a floor can't go under).</summary>
        public static List<IntVec3> BareCells(Room room, TerrainDef floor, int max)
        {
            var list = new List<IntVec3>();
            var map = room?.Map;
            if (map == null || floor == null || room.PsychologicallyOutdoors || !room.ProperRoom) return list;
            foreach (var c in room.Cells)
            {
                if (list.Count >= max) break;
                if (!Bare(map, c) || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(floor, c, Rot4.North, map).Accepted) continue;
                list.Add(c);
            }
            return list;
        }

        /// <summary>The cheapest floor the colony can build (any mod's that its age allows), else the game's wooden floor.</summary>
        public static TerrainDef FloorToLay(Map map)
        {
            bool Ok(TerrainDef t) => t != null && t.layerable && t.BuildableByPlayer && Avail.CanBuild(t, map) && t.costList != null && !t.IsWater
                                     && (t.researchPrerequisites == null || t.researchPrerequisites.All(r => r.IsFinished));
            var wood = DefDatabase<TerrainDef>.GetNamedSilentFail("WoodPlankFloor");
            if (Ok(wood)) return wood;
            return DefDatabase<TerrainDef>.AllDefsListForReading.Where(Ok).OrderBy(t => t.costList.Sum(c => c.count * c.thingDef.BaseMarketValue)).ThenBy(t => t.defName).FirstOrDefault();
        }

        /// <summary>The bedrooms of the colony's grown people with bare ground in them, the dampest (most bare cells) first.</summary>
        public static List<Room> BareBedrooms(Map map, TerrainDef floor) =>
            map.mapPawns.FreeColonistsSpawned.Select(RoomUtil.BedRoom).Where(r => r != null && r.Map == map && r.ProperRoom && !r.PsychologicallyOutdoors).Distinct()
                .Where(r => BareCells(r, floor, R8GCouncilMath.BareFrom).Count >= R8GCouncilMath.BareFrom)
                .OrderByDescending(r => BareCells(r, floor, R8GCouncilMath.FloorOneRoom).Count).ToList();

        // ---------------- The hard winter remembered ----------------

        /// <summary>The hardest winter the colony's record keeps from before this year (named for its cold or its storms), and its name.</summary>
        public static string HardWinter(Map map)
        {
            var book = WeatherBook.Of(map);
            if (book?.Quarters == null) return null;
            int year = GenLocalDate.Year(map);
            var q = book.Quarters.Where(x => x != null && x.year < year && x.name != null && (x.name == "cold" || x.name == "storms") && WeatherMath.SeasonWord(x.season) == "winter")
                .OrderByDescending(x => x.year).FirstOrDefault();
            return q == null ? null : WeatherBook.NameText(q);
        }

        public static float YearsHere(Pawn p) => (p?.records?.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0f) / GenDate.TicksPerYear;

        // ---------------- The sleeper's casket ----------------

        /// <summary>An empty cryptosleep casket of the colony's (the game's or a mod's of its kind) that someone could lie down in.</summary>
        public static Building_CryptosleepCasket EmptyCasket(Map map, Pawn forWhom) =>
            map?.listerBuildings.allBuildingsColonist.OfType<Building_CryptosleepCasket>()
                .Where(c => c.Spawned && !c.HasAnyContents && (forWhom == null || forWhom.Map == map))
                .OrderBy(c => forWhom == null ? 0 : c.Position.DistanceToSquared(forWhom.Position)).FirstOrDefault();

        /// <summary>The illness someone is losing to (the game's immunity behind its severity), or null.</summary>
        public static Hediff LosingTo(Pawn p)
        {
            var list = p?.health?.hediffSet?.hediffs;
            if (list == null) return null;
            foreach (var h in list)
            {
                var imm = h.TryGetComp<HediffComp_Immunizable>();
                if (imm == null || !h.Visible) continue;
                if (R8GCouncilMath.Losing(h.Severity, imm.Immunity)) return h;
            }
            return null;
        }

        // ---------------- Short of power at night ----------------

        /// <summary>The colony's power nets' stored power, what they could hold, and their gain now (all the nets with batteries together).</summary>
        public static (float stored, float capacity, float gain) Power(Map map)
        {
            float stored = 0f, cap = 0f, gain = 0f;
            foreach (var net in map?.powerNetManager?.AllNetsListForReading ?? new List<PowerNet>())
            {
                if (net?.batteryComps == null || net.batteryComps.Count == 0) continue;
                foreach (var b in net.batteryComps)
                {
                    stored += b.StoredEnergy;
                    cap += b.Props.storedEnergyMax;
                }
                gain += net.CurrentEnergyGainRate();
            }
            return (stored, cap, gain);
        }

        /// <summary>A room nobody is in now, that isn't a sickroom or a cell, under a roof.</summary>
        public static bool EmptyRoom(Room room, Map map) =>
            room != null && room.ProperRoom && !room.PsychologicallyOutdoors && room.Role != RoomRoleDefOf.Hospital && !room.IsPrisonCell
            && !map.mapPawns.FreeColonistsSpawned.Any(p => p.GetRoom() == room);

        /// <summary>The powered lights switched on in rooms nobody is in (bedrooms only, if asked), that can be switched off by hand.</summary>
        public static List<Thing> LightsLeftOn(Map map, bool bedroomsOnly)
        {
            var list = new List<Thing>();
            if (map == null) return list;
            foreach (var b in map.listerBuildings.allBuildingsColonist)
            {
                if (b?.def == null || !b.Spawned || b.TryGetComp<CompGlower>() == null) continue;
                var power = b.TryGetComp<CompPowerTrader>();
                var flick = b.TryGetComp<CompFlickable>();
                if (power == null || flick == null || !flick.SwitchIsOn || !power.PowerOn) continue;
                var room = b.GetRoom();
                if (!EmptyRoom(room, map) || bedroomsOnly && room.Role != RoomRoleDefOf.Bedroom && room.Role != RoomRoleDefOf.Barracks) continue;
                if (map.designationManager.DesignationOn(b, DesignationDefOf.Flick) != null) continue;
                list.Add(b);
            }
            return list;
        }

        // ---------------- The child afraid of the dark ----------------

        /// <summary>A light in a room already (anything that glows).</summary>
        public static bool HasLight(Room room) => room != null && room.ContainedAndAdjacentThings.Any(t => t.TryGetComp<CompGlower>() != null && t.GetRoom() == room);

        /// <summary>
        /// The light to set in a child's room: the finest small light the colony can build and that suits its means (a powered
        /// one only where the colony has power), any mod's, else the game's torch or standing lamp by name; or null.
        /// </summary>
        public static ThingDef LightToSet(Map map)
        {
            bool powered = map?.powerNetManager?.AllNetsListForReading.Any(n => n.CurrentEnergyGainRate() > 0f) ?? false;
            bool Ok(ThingDef d) => d != null && d.category == ThingCategory.Building && d.size.x == 1 && d.size.z == 1 && d.HasComp(typeof(CompGlower)) && d.BuildableByPlayer
                                   && Avail.CanBuild(d, map) && (d.techLevel == TechLevel.Undefined || d.techLevel <= Avail.EffectiveTech)
                                   && (powered || !d.HasComp(typeof(CompPowerTrader))) && d.building != null && !d.building.isSittable;
            var any = DefDatabase<ThingDef>.AllDefsListForReading.Where(Ok).OrderByDescending(d => d.HasComp(typeof(CompPowerTrader)) == powered ? 1 : 0)
                .ThenBy(d => d.BaseMarketValue).ThenBy(d => d.defName).FirstOrDefault();
            return any ?? new[] { powered ? "StandingLamp" : "TorchLamp", "TorchLamp" }.Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).FirstOrDefault(Ok);
        }

        // ---------------- The newcomer's own ways ----------------

        /// <summary>The age of the people someone came from (their kind's own people), or -1 when it isn't known.</summary>
        public static int OriginAge(Pawn p)
        {
            var f = p?.kindDef?.defaultFactionDef;
            return f == null || f.isPlayer ? -1 : AgeOf(f.techLevel);
        }

        /// <summary>The skill someone is best at of those they can teach (six or better), or null.</summary>
        public static SkillDef BestSkill(Pawn p) =>
            p?.skills?.skills.Where(s => !s.TotallyDisabled && s.Level >= R8GCouncilMath.ShowSkillFrom).OrderByDescending(s => s.Level).Select(s => s.def).FirstOrDefault();
    }

    // ===================================================================================================
    // R8G-C1. The sea too rough
    // ===================================================================================================

    /// <summary>
    /// The colony fishes (a fishing zone), foul weather is on (rain or snow falling, a storm or a strong wind), and the stores
    /// are short. A is the best at fishing, B the eldest other grown-up; {WEATHER} the weather.
    /// </summary>
    public class DilemmaWorker_R8GRoughWater : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || !R8GCouncil.HasFishingZone(map)) return false;
            var w = map.weatherManager?.curWeather;
            bool falling = w != null && (w.rainRate > 0.01f || w.snowRate > 0.01f);
            if (!R8GCouncilMath.RoughWater(true, falling, Flavor.IsStorm(w), map.windManager?.WindSpeed ?? 0f, OwnHappenings.FoodDays(map))) return false;
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var work = R8GCouncil.FishingWork;
            var a = work != null ? VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Animals, work) : null;
            a ??= VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Animals, WorkTypeDefOf.Hunting);
            if (a == null) return false;
            var b = grown.Where(p => p != a).OrderByDescending(Flavor.HumanAge).FirstOrDefault();
            if (b == null) return false;
            ctx = new R8GContext { def = def, map = map, a = a, b = b, word = w?.label ?? "" };
            return true;
        }
    }

    // ===================================================================================================
    // R8G-C2. Travellers in the cold
    // ===================================================================================================

    /// <summary>
    /// Visitors or traders of a people at peace (X, the coldest of them) are on the map in the hard cold, one of them chilled
    /// (the game's hypothermia) or the cold bitter. A is the best at talk, who would have them in; B another grown-up.
    /// </summary>
    public class DilemmaWorker_R8GColdTravellers : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var visitors = map.mapPawns.AllPawnsSpawned.Where(R8GCouncil.Visiting).ToList();
            if (visitors.Count == 0) return false;
            var x = visitors.OrderByDescending(R8GCouncil.Chill).First();
            if (!R8GCouncilMath.TravellersChilled(map.mapTemperature.OutdoorTemp, R8GCouncil.Chill(x) > 0f)) return false;
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            if (a == null) return false;
            var b = grown.Where(p => p != a).OrderBy(p => Round3Council.Opinion(p, x)).ThenBy(_ => Rand.Value).FirstOrDefault();
            if (b == null) return false;
            ctx = new R8GContext { def = def, map = map, a = a, b = b, stranger = x, faction = x.Faction };
            return true;
        }
    }

    /// <summary>
    /// A fire built for the travellers where they stand (the game's own campfire, out in the open near X), fed from the colony's
    /// own wood: the logs taken from the stores, the fire left to burn out (OnMapTimed's fire) and gone when it has. Can't be
    /// chosen with too little wood in the stores, or once they have gone.
    /// </summary>
    public class DilemmaEffect_R8GVisitorFire : DilemmaEffect
    {
        public int wood = R8GCouncilMath.FireWood;

        public override bool ChanceEach => false;

        private static bool Here(DilemmaContext ctx) => ctx?.stranger != null && !ctx.stranger.Dead && ctx.stranger.Spawned && ctx.stranger.Map == ctx.map;

        /// <summary>The logs taken: the answer's, no more than the fire holds (the game's campfire takes 20: the rest would vanish unburned).</summary>
        private int Logs => R8GCouncilMath.FireLogs(wood, ThingDefOf.Campfire?.GetCompProperties<CompProperties_Refuelable>()?.fuelCapacity ?? float.NaN);

        public override string Unavailable(DilemmaContext ctx)
        {
            if (!Here(ctx)) return "CC_R8G_Gone".Translate((ctx?.stranger?.LabelShort ?? "").Named("PAWN")).Resolve();
            return R8GCouncil.WoodCount(ctx.map) < Logs ? "CC_R8G_NoWood".Translate(Logs.Named("COUNT")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Here(ctx) || ThingDefOf.Campfire == null) return;
            sheet.Play("CC_R8G_Impact_Fire".Translate(ctx.stranger.LabelShort, Logs).Resolve(), "CC_R8G_Impact_FireBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var x = ctx?.stranger;
            if (!Here(ctx) || ThingDefOf.Campfire == null) return;
            try
            {
                var def = ThingDefOf.Campfire;
                var cell = CellFinder.RandomClosewalkCellNear(x.Position, map, 4, c => c.Standable(map) && !c.Roofed(map) && c.GetEdifice(map) == null && c.GetFirstItem(map) == null
                                                                                      && GenConstruct.CanPlaceBlueprintAt(def, c, Rot4.North, map).Accepted);
                if (!cell.IsValid || cell == x.Position) return;
                // The colony's own wood, taken from its stores: as much as the fire holds.
                int logs = Logs, need = logs;
                foreach (var log in R8GCouncil.StoredWood(map))
                {
                    if (need <= 0) break;
                    int n = Math.Min(need, log.stackCount);
                    log.SplitOff(n).Destroy();
                    need -= n;
                }
                var fire = ThingMaker.MakeThing(def);
                fire.SetFaction(Faction.OfPlayer);
                fire = GenSpawn.Spawn(fire, cell, map, Rot4.North, WipeMode.VanishOrMoveAside);
                var fuel = fire.TryGetComp<CompRefuelable>();
                if (fuel != null)
                {
                    fuel.allowAutoRefuel = false;
                    fuel.Refuel(Mathf.Min(logs - need, fuel.Props.fuelCapacity));
                }
                OnMapTimed.Instance?.Add(new TimedThing { kind = TimedKind.Fire, map = map, things = new List<Thing> { fire }, until = Find.TickManager.TicksGame + GenDate.TicksPerDay });
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R8G_FireLit".Translate(x.Named("PAWN"), (x.Faction?.Name ?? "").Named("FACTION")).Resolve(), new LookTargets(fire),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 council: the travellers' fire", e);
            }
        }
    }

    // ===================================================================================================
    // R8G-C3. The one made for the cold, in the heat
    // ===================================================================================================

    /// <summary>
    /// A hot day, and a grown-up (A) whose kind is made for the cold (their comfortable warmth well under the day's heat: fur,
    /// a cold land's genes, a race of the player's mods), low in mood. B is one whose bedroom is cooler (for the trade), else
    /// the most hard-working other grown-up; {KIND} what A is.
    /// </summary>
    public class DilemmaWorker_R8GFurInHeat : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            float heat = map.mapTemperature.OutdoorTemp;
            if (heat < R8GCouncilMath.HeatFrom) return false;
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            foreach (var a in grown.Where(p => def.roleA.Allows(p, null)).InRandomOrder())
            {
                if (!R8GCouncilMath.TooHot(heat, R8GCouncil.ComfyMax(a), a.needs?.mood?.CurLevelPercentage ?? 1f)) continue;
                float mine = R8GCouncil.RoomTemp(a);
                var b = grown.Where(p => p != a && a.ownership?.OwnedBed != null && p.ownership?.OwnedBed != null && R8GCouncilMath.Cooler(mine, R8GCouncil.RoomTemp(p)))
                            .OrderBy(R8GCouncil.RoomTemp).FirstOrDefault()
                        ?? grown.Where(p => p != a).OrderByDescending(R4CCouncil.Industry).ThenBy(_ => Rand.Value).FirstOrDefault();
                if (b == null) continue;
                ctx = new R8GContext { def = def, map = map, a = a, b = b, word = R8GCouncil.KindWord(a) };
                return true;
            }
            return false;
        }

        /// <summary>"cooler": B's bedroom is the cooler one, for the words of the trade.</summary>
        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            if (ctx?.a != null && ctx.b != null && R8GCouncilMath.Cooler(R8GCouncil.RoomTemp(ctx.a), R8GCouncil.RoomTemp(ctx.b))) tags.Add("cooler");
        }
    }

    // ===================================================================================================
    // R8G-C4. The damp floors
    // ===================================================================================================

    /// <summary>
    /// On wet land (the jungle, the marsh) or after a wet run in the warm, a grown-up (A) sleeps in a room on bare ground the
    /// colony could floor. B is the best builder; {FLOOR} the floor the colony can lay.
    /// </summary>
    public class DilemmaWorker_R8GDampFloor : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var lands = Lands.Of(map);
            if (!R8GCouncilMath.Damp(lands.Contains("jungle") || lands.Contains("swamp"), OwnHappenings.WetRun(map), map.mapTemperature.OutdoorTemp)) return false;
            var floor = R8GCouncil.FloorToLay(map);
            if (floor == null) return false;
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            foreach (var a in grown.Where(p => def.roleA.Allows(p, null)).InRandomOrder())
            {
                var room = RoomUtil.BedRoom(a);
                if (room == null || R8GCouncil.BareCells(room, floor, R8GCouncilMath.BareFrom).Count < R8GCouncilMath.BareFrom) continue;
                var b = VarietyThree.Best(grown, SkillDefOf.Construction, WorkTypeDefOf.Construction, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Construction);
                if (b == null) continue;
                ctx = new R8GContext { def = def, map = map, a = a, b = b, floor = floor };
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The question's floor ({FLOOR}) marked for the builders over the bare ground of A's bedroom, or (<see cref="allRooms"/>) of
    /// every bedroom of the colony's that has bare ground (the game's own blueprints; the builders lay it and its stuff).
    /// </summary>
    public class DilemmaEffect_R8GFloor : DilemmaEffect
    {
        public bool allRooms;

        public override bool ChanceEach => false;

        private List<IntVec3> Cells(DilemmaContext ctx)
        {
            var floor = (ctx as R8GContext)?.floor;
            var map = ctx?.map;
            if (floor == null || map == null) return new List<IntVec3>();
            if (!allRooms) return R8GCouncil.BareCells(RoomUtil.BedRoom(ctx.a), floor, R8GCouncilMath.FloorOneRoom);
            var list = new List<IntVec3>();
            foreach (var r in R8GCouncil.BareBedrooms(map, floor))
            {
                list.AddRange(R8GCouncil.BareCells(r, floor, R8GCouncilMath.FloorAllRooms - list.Count));
                if (list.Count >= R8GCouncilMath.FloorAllRooms) break;
            }
            return list;
        }

        public override string Unavailable(DilemmaContext ctx) => Cells(ctx).Count == 0 ? "CC_R8G_NoBare".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var floor = (ctx as R8GContext)?.floor;
            int n = Cells(ctx).Count;
            if (floor == null || n == 0) return;
            sheet.Play("CC_R8G_Impact_Floor".Translate(n, floor.label).Resolve(), "CC_R8G_Impact_FloorBrief".Translate(floor.label).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var floor = (ctx as R8GContext)?.floor;
            var map = ctx?.map;
            if (floor == null || map == null) return;
            try
            {
                var cells = Cells(ctx);
                int n = 0;
                foreach (var c in cells)
                    if (GenConstruct.PlaceBlueprintForBuild(floor, c, map, Rot4.North, Faction.OfPlayer, null) != null)
                        n++;
                if (n == 0) return;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R8G_FloorMarked".Translate(n.Named("N"), floor.label.Named("FLOOR")).Resolve(),
                    new LookTargets(cells.Take(20).Select(c => new TargetInfo(c, map)).ToArray()), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 council: the floors", e);
            }
        }
    }

    // ===================================================================================================
    // R8G-C5. Their fire at the edge
    // ===================================================================================================

    /// <summary>
    /// Toward evening, visitors of a people whose age is not the colony's (X, their leader where they have one here, else the
    /// eldest) are on the map. A is the best at talk, who would go and sit with them; B the grown-up who thinks least of X.
    /// </summary>
    public class DilemmaWorker_R8GTheirFire : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < R8GCouncilMath.TheirFireFrom || hour > R8GCouncilMath.TheirFireTo) return false;
            var visitors = map.mapPawns.AllPawnsSpawned.Where(p => R8GCouncil.Visiting(p) && Strangers.KindOf(p) == StrangerKind.Visitor
                                                                  && R8GCouncilMath.OtherAge(R8GCouncil.AgeOf(Peoples.TechOf(p.Faction)), R8GCouncil.OurAge)).ToList();
            if (visitors.Count == 0) return false;
            var x = visitors.FirstOrDefault(p => p.Faction?.leader == p) ?? visitors.OrderByDescending(p => p.ageTracker?.AgeBiologicalYearsFloat ?? 0f).First();
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            if (a == null) return false;
            var b = grown.Where(p => p != a).OrderBy(p => Round3Council.Opinion(p, x)).ThenBy(_ => Rand.Value).FirstOrDefault();
            if (b == null) return false;
            ctx = new R8GContext { def = def, map = map, a = a, b = b, stranger = x, faction = x.Faction };
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            if (ctx?.faction == null) return;
            tags.Add(VarietyMath.TheirAgeTags[Mathf.Clamp(R8GCouncil.AgeOf(Peoples.TechOf(ctx.faction)), 0, 3)]);
        }
    }

    // ===================================================================================================
    // R8G-C6. The hard winter remembered
    // ===================================================================================================

    /// <summary>
    /// Autumn, and the colony's record keeps a hard winter from before this year ({WINTER}). A is one who has been here a year
    /// or more and remembers it; B one who came this year.
    /// </summary>
    public class DilemmaWorker_R8GHardWinter : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var winter = R8GCouncil.HardWinter(map);
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = grown.Where(p => def.roleA.Allows(p, null) && R8GCouncil.YearsHere(p) >= R8GCouncilMath.OldHandYears).OrderByDescending(R8GCouncil.YearsHere).FirstOrDefault();
            var b = grown.Where(p => p != a && R8GCouncil.YearsHere(p) < 0.5f).OrderBy(R8GCouncil.YearsHere).FirstOrDefault();
            var season = GenLocalDate.Season(map);
            if (!R8GCouncilMath.Remembered(season == Season.Fall, winter != null, a != null, b != null)) return false;
            ctx = new R8GContext { def = def, map = map, a = a, b = b, word = winter };
            return true;
        }
    }

    // ===================================================================================================
    // R8G-C7. The sleeper's casket
    // ===================================================================================================

    /// <summary>
    /// One of the colony (A) is losing to an illness (the game's immunity behind it), and the colony has an empty cryptosleep
    /// casket (built, or found in the ruins and kept). B is the best doctor other than A; the casket the question's place.
    /// </summary>
    public class DilemmaWorker_R8GCasket : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var people = map.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && p.RaceProps.Humanlike && !p.DevelopmentalStage.Baby()).ToList();
            if (people.Count < def.minColonists) return false;
            foreach (var a in people.Where(p => def.roleA.Allows(p, null) && R8GCouncil.LosingTo(p) != null).InRandomOrder())
            {
                var casket = R8GCouncil.EmptyCasket(map, a);
                if (casket == null) continue;
                var grown = Round3Council.Grown(map);
                var b = VarietyThree.Best(grown, SkillDefOf.Medicine, WorkTypeDefOf.Doctor, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Medicine);
                if (b == null) continue;
                ctx = new R8GContext { def = def, map = map, a = a, b = b, place = casket, thing = casket.def };
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// A lies down in the question's casket (the game's own cryptosleep: they walk to it and climb in, or the doctor carries them
    /// if they can't walk), there to sleep until a cure is found. Can't be chosen once the casket is taken or gone.
    /// </summary>
    public class DilemmaEffect_R8GCasket : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Building_CryptosleepCasket Casket(DilemmaContext ctx)
        {
            var c = (ctx as DilemmaContextMore)?.place as Building_CryptosleepCasket;
            if (c != null && c.Spawned && c.Map == ctx.map && !c.HasAnyContents) return c;
            return R8GCouncil.EmptyCasket(ctx?.map, ctx?.a);
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.a == null || ctx.a.Dead || !ctx.a.Spawned || Casket(ctx) == null ? "CC_R8G_NoCasket".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.a == null || Casket(ctx) == null) return;
            sheet.Play("CC_R8G_Impact_Casket".Translate(ctx.a.LabelShort).Resolve(), "CC_R8G_Impact_CasketBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var a = ctx?.a;
            var casket = Casket(ctx);
            if (a == null || casket == null || a.Dead || !a.Spawned) return;
            try
            {
                Job job;
                Pawn by;
                if (!a.Downed && !a.InMentalState && a.CanReach(casket, PathEndMode.InteractionCell, Danger.Some))
                {
                    job = JobMaker.MakeJob(JobDefOf.EnterCryptosleepCasket, casket);
                    by = a;
                }
                else
                {
                    by = ctx.b != null && !ctx.b.Dead && ctx.b.Spawned && !ctx.b.Downed && !ctx.b.Drafted && !ctx.b.InMentalState ? ctx.b : null;
                    if (by == null || !by.CanReserveAndReach(a, PathEndMode.OnCell, Danger.Some)) return;
                    job = JobMaker.MakeJob(JobDefOf.CarryToCryptosleepCasket, a, casket);
                    job.count = 1;
                }
                if (by.Drafted || (by.CurJob?.playerForced ?? false)) return;
                by.jobs.StartJob(job, JobCondition.InterruptForced);
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R8G_CasketGoing".Translate(a.Named("PAWN")).Resolve(), new LookTargets(casket), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 council: the casket", e);
            }
        }
    }

    // ===================================================================================================
    // R8G-C8. Short of power at night
    // ===================================================================================================

    /// <summary>
    /// Toward evening, the colony's batteries are low and running down, with lights on in rooms nobody is in ({COUNT}). A is the
    /// best builder (who keeps the power), B the most lettered other grown-up (who reads by lamplight).
    /// </summary>
    public class DilemmaWorker_R8GPowerShort : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < R8GCouncilMath.PowerFrom || hour > R8GCouncilMath.PowerTo) return false;
            var (stored, cap, gain) = R8GCouncil.Power(map);
            int on = R8GCouncil.LightsLeftOn(map, false).Count;
            if (!R8GCouncilMath.PowerShort(stored, cap, gain, on)) return false;
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Construction, WorkTypeDefOf.Construction);
            if (a == null) return false;
            var b = VarietyThree.Best(grown, SkillDefOf.Intellectual, null, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Intellectual);
            if (b == null) return false;
            ctx = new R8GContext { def = def, map = map, a = a, b = b, count = on };
            return true;
        }
    }

    /// <summary>
    /// The lights left on in rooms nobody is in (in the bedrooms only, with <see cref="bedroomsOnly"/>) marked to be switched
    /// off, and the colony's people walk round and switch them off (the game's own switching); for the night only, as the
    /// question asks: at first light they are marked to be switched on again (<see cref="R8GLightsBack"/>), so no room is
    /// left dark for the days after.
    /// </summary>
    public class DilemmaEffect_R8GLightsOut : DilemmaEffect
    {
        public bool bedroomsOnly;

        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => R8GCouncil.LightsLeftOn(ctx?.map, bedroomsOnly).Count == 0 ? "CC_R8G_NoLights".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            int n = R8GCouncil.LightsLeftOn(ctx?.map, bedroomsOnly).Count;
            if (n > 0) sheet.Play("CC_R8G_Impact_Lights".Translate(n).Resolve(), "CC_R8G_Impact_LightsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var lights = R8GCouncil.LightsLeftOn(map, bedroomsOnly);
                if (!R8GLightsBack.CanSwitch || lights.Count == 0) return;
                foreach (var t in lights) R8GLightsBack.Want(t, false);
                // For the night only: switched on again at first light.
                OnMapTimed.Instance?.Add(new TimedThing { kind = TimedKind.R8GLights, map = map, things = lights.ToList(), until = R8GLightsBack.Morning(map) });
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R8G_LightsMarked".Translate(lights.Count.Named("N")).Resolve(), new LookTargets(lights.Take(20).ToArray()),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 council: the lights", e);
            }
        }
    }

    /// <summary>
    /// The lights switched off for a short night (R8G-C8; OnMapTimed's TimedKind.R8GLights) switched on again at first light:
    /// each still switched off is marked to be switched on by hand (the game's own switching), one someone switched on already
    /// left as it is. Nothing kept but the lights and the hour.
    /// </summary>
    public static class R8GLightsBack
    {
        private static readonly System.Reflection.FieldInfo want = AccessTools.Field(typeof(CompFlickable), "wantSwitchOn");

        /// <summary>The game's switch can be set from here (its field is where it was).</summary>
        public static bool CanSwitch => want != null;

        /// <summary>A light marked to be switched on or off by hand, as the game's own switch button does.</summary>
        public static void Want(Thing t, bool on)
        {
            var flick = t?.TryGetComp<CompFlickable>();
            if (flick == null || want == null) return;
            want.SetValue(flick, on);
            FlickUtility.UpdateFlickDesignation(t);
        }

        private static bool Wanted(Thing t)
        {
            var flick = t?.TryGetComp<CompFlickable>();
            return flick == null || want == null || (bool)want.GetValue(flick);
        }

        /// <summary>The tick of the coming first light on this map (R8GCouncilMath.HoursToMorning).</summary>
        public static int Morning(Map map) => Find.TickManager.TicksGame + R8GCouncilMath.HoursToMorning(GenLocalDate.HourOfDay(map)) * GenDate.TicksPerHour;

        /// <summary>Over at first light, or once none of the lights is left.</summary>
        public static bool Step(TimedThing k, int now) => now >= k.until || k.things.All(t => t == null || !t.Spawned);

        /// <summary>First light: the lights still off are switched on again.</summary>
        public static void End(TimedThing k)
        {
            int n = 0;
            foreach (var t in k.things)
            {
                if (t == null || !t.Spawned || t.Map != k.map || Wanted(t)) continue;
                Want(t, true);
                n++;
            }
            if (n > 0 && k.map != null)
                Tell.Message(NewsKind.Colony, Importance.Flavor, k.map, "CC_R8G_LightsBack".Translate(n.Named("N")).Resolve(),
                    new LookTargets(k.things.Where(t => t != null && t.Spawned).Take(20).ToArray()), MessageTypeDefOf.NeutralEvent);
        }
    }

    // ===================================================================================================
    // R8G-C9. The child afraid of the dark
    // ===================================================================================================

    /// <summary>
    /// The long nights of winter, and a child of the colony (A, Biotech) sleeps in a room with no light in it, low in mood. B is
    /// the grown-up who sleeps in the same room, else the one fondest of A; {LIGHT} the light the colony could set there.
    /// </summary>
    public class DilemmaWorker_R8GDarkRoom : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!ModsConfig.BiotechActive || !CanHappenNow(map)) return false;
            var light = R8GCouncil.LightToSet(map);
            if (light == null) return false;
            var season = GenLocalDate.Season(map);
            bool longNights = season == Season.Winter || season == Season.PermanentWinter || season == Season.Fall;
            var people = map.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && p.RaceProps.Humanlike && !p.Downed && !p.InMentalState).ToList();
            if (people.Count < def.minColonists) return false;
            foreach (var a in people.Where(p => p.DevelopmentalStage == DevelopmentalStage.Child).InRandomOrder())
            {
                var room = RoomUtil.BedRoom(a);
                if (room == null || !room.ProperRoom || room.PsychologicallyOutdoors) continue;
                if (!R8GCouncilMath.DarkFear(true, R8GCouncil.HasLight(room), longNights, a.needs?.mood?.CurLevelPercentage ?? 1f)) continue;
                var grown = people.Where(p => p != a && !p.DevelopmentalStage.Juvenile()).ToList();
                var b = grown.FirstOrDefault(p => RoomUtil.BedRoom(p) == room) ?? grown.OrderByDescending(p => Round3Council.Opinion(p, a)).FirstOrDefault();
                if (b == null) continue;
                ctx = new R8GContext { def = def, map = map, a = a, b = b, thing = light };
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The question's light ({LIGHT}) set up in a corner of the child's bedroom (built, the colony's own; a torch fed with a
    /// little wood to start). Can't be chosen once the room has a light, or the child has no room.
    /// </summary>
    public class DilemmaEffect_R8GLamp : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx)
        {
            var room = RoomUtil.BedRoom(ctx?.a);
            if (room == null || !room.ProperRoom) return "CC_R8G_NoRoom".Translate((ctx?.a?.LabelShort ?? "").Named("PAWN")).Resolve();
            return R8GCouncil.HasLight(room) ? "CC_R8G_HasLight".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.a == null || ctx.thing == null) return;
            sheet.Play("CC_R8G_Impact_Lamp".Translate(ctx.thing.label, ctx.a.LabelShort).Resolve(), "CC_R8G_Impact_LampBrief".Translate(ctx.thing.label).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var a = ctx?.a;
            var def = ctx?.thing;
            var room = RoomUtil.BedRoom(a);
            if (map == null || def == null || room == null || room.Map != map || R8GCouncil.HasLight(room) || !Avail.CanBuild(def, map)) return;
            try
            {
                var cell = OnMapRooms.FreeCorner(room, map, def, Rot4.North);
                if (!cell.IsValid) return;
                var stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
                var lamp = ThingMaker.MakeThing(def, stuff);
                lamp.SetFaction(Faction.OfPlayer);
                lamp = GenSpawn.Spawn(lamp, cell, map, Rot4.North, WipeMode.VanishOrMoveAside);
                var fuel = lamp.TryGetComp<CompRefuelable>();
                if (fuel != null && fuel.Fuel < fuel.Props.fuelCapacity * 0.5f) fuel.Refuel(fuel.Props.fuelCapacity * 0.5f - fuel.Fuel);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R8G_LampSet".Translate(def.label.Named("LIGHT"), a.Named("PAWN")).Resolve(), new LookTargets(lamp),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 council: the light in the child's room", e);
            }
        }
    }

    // ===================================================================================================
    // R8G-C10. The newcomer's own ways
    // ===================================================================================================

    /// <summary>
    /// A grown-up (A) who came to the colony lately from a people of another age (their kind's own people), good at something
    /// ({SKILL}, the best of their skills, six or better). B is the colony's longest-standing other grown-up.
    /// </summary>
    public class DilemmaWorker_R8GNewcomerWays : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var grown = Round3Council.Grown(map);
            if (grown.Count < def.minColonists) return false;
            foreach (var a in grown.Where(p => def.roleA.Allows(p, null)).InRandomOrder())
            {
                float days = R8GCouncil.YearsHere(a) * GenDate.DaysPerYear;
                if (!R8GCouncilMath.OtherWays(days, R8GCouncil.OriginAge(a), R8GCouncil.OurAge)) continue;
                var skill = R8GCouncil.BestSkill(a);
                if (skill == null) continue;
                var b = grown.Where(p => p != a).OrderByDescending(R8GCouncil.YearsHere).FirstOrDefault();
                if (b == null) continue;
                ctx = new R8GContext { def = def, map = map, a = a, b = b, skill = skill, word = a.kindDef?.defaultFactionDef?.label ?? "" };
                return true;
            }
            return false;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            int age = R8GCouncil.OriginAge(ctx?.a);
            if (age >= 0) tags.Add(VarietyMath.TheirAgeTags[Mathf.Clamp(age, 0, 3)]);
        }
    }
}
