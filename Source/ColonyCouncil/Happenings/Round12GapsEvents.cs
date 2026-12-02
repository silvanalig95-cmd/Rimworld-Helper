using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 12's events on the map for the gaps the second review named (docs/content-round-12-gaps.md, R12G-E1 to
    // R12G-E8; Defs/IncidentDefs/Rimfolk_Round12_EventsGaps.xml): faith, the council's rules, prisoners and drink, and winter.
    // Every event is told from data (HappeningWorker_Setting) with one more thing the colony must show, read from the map:
    // someone drunk or the worse for it the morning after, the beer barrels getting cold, a prisoner of another faith, fine meals
    // cooked in a lean winter, a winter evening for a travelling priest to come, a prisoner ready to join, a dark door on a
    // winter evening, and drink in the stores where a faith forbids it. The answers are trade-offs the game keeps: the colony's
    // drug policies, a work party, barrels moved or warmed, a prisoner's orders, bills suspended, a hunt, a sermon or a meal,
    // lamps marked, a walk to the gate, drink sold, a shelf of its own. Quiet Wonders' effects where something shows, the game's
    // own after. The rules without game types are in R12GMath. Nothing is saved but what the letter keeps.

    /// <summary>What a round 12 event needs on the map besides its <see cref="HappeningSetting"/> (<see cref="R12GMath.Needs"/>), and its hours.</summary>
    public class R12GSetting : DefModExtension
    {
        public string need;
        public int hourFrom = -1, hourTo = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (!R12GMath.IsNeed(need)) yield return "unknown need " + need;
            if (hourFrom < -1 || hourFrom > 23 || hourTo < -1 || hourTo > 23) yield return "hours out of the day";
        }
    }

    /// <summary>A round 12 event: a <see cref="HappeningWorker_Setting"/> with the state its <see cref="R12GSetting"/> asks for.</summary>
    public class HappeningWorker_R12G : HappeningWorker_Setting
    {
        public R12GSetting R12 => def.GetModExtension<R12GSetting>() ?? NoR12;

        private static readonly R12GSetting NoR12 = new R12GSetting();

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            var r = R12;
            if (map == null || !R12GMath.HourIn(GenLocalDate.HourOfDay(map), r.hourFrom, r.hourTo)) return false;
            if (!base.CanHappen(map, ext)) return false;
            return R12GEvents.Find(map, r.need, out _);
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var r = R12;
            if (!R12GEvents.Find(ctx.map, r.need, out var found)) return false;
            if (!base.Cast(ctx, ext)) return false;
            if (found == null) return true;
            // The one it is about first (the one drunk, the faithful one, the moral guide), the other as B.
            if (found.who != null && found.who != ctx.a)
            {
                if (ctx.b == found.who) ctx.b = ctx.a;
                ctx.a = found.who;
            }
            if (found.thing != null) ctx.thing = found.thing;
            if (!found.tale.NullOrEmpty()) ctx.tale = found.tale;
            if (!found.beast.NullOrEmpty()) ctx.beast = found.beast;
            if (found.place != null) ctx.place = found.place;
            if (found.other != null) ctx.stranger = found.other;
            if (found.faction != null) ctx.faction = found.faction;
            if (found.spot.IsValid) ctx.spot = found.spot;
            if (!found.note.NullOrEmpty()) ctx.note = found.note;
            if (found.count > 0) ctx.count = found.count;
            return true;
        }

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext)
        {
            if (!base.Begin(ctx, ext)) return false;
            R12GEvents.Begin(ctx, R12.need);
            return true;
        }

        /// <summary>The land as the lines read it (land:lake and the rest), the hour ([dawn], [evening], [night]) and what the event found.</summary>
        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (ctx?.map == null) return;
            Lands.AddTags(ctx.map, tags);
            int h = GenLocalDate.HourOfDay(ctx.map);
            if (h >= 4 && h <= 8) tags.Add("dawn");
            else if (h >= 15 && h <= 20) tags.Add("evening");
            else if (h >= 21 || h <= 3) tags.Add("night");
            if (!ctx.note.NullOrEmpty())
                foreach (var n in ctx.note.Split(','))
                    tags.Add(n);
        }
    }

    /// <summary>What a round 12 event found on the map for its letter.</summary>
    public sealed class R12GFound
    {
        public ThingDef thing;
        public string tale, beast, note;
        public Thing place;
        public Pawn other, who;
        public Faction faction;
        public IntVec3 spot = IntVec3.Invalid;
        public int count;
    }

    /// <summary>The round's readings of the map.</summary>
    public static class R12GEvents
    {
        public static IntVec3 Middle(Map map) => TemplatePlanner.ColonyCenter(map);

        public static bool Find(Map map, string need, out R12GFound found)
        {
            found = null;
            if (map == null) return false;
            try
            {
                switch (need)
                {
                    case R12GMath.Drunk: return DrunkNow(map, out found);
                    case R12GMath.ColdBarrel: return BarrelsNow(map, out found);
                    case R12GMath.OtherFaith: return OtherFaithNow(map, out found);
                    case R12GMath.FineMeals: return FineMealsNow(map, out found);
                    case R12GMath.Priest: return PriestNow(map, out found);
                    case R12GMath.Ready: return ReadyNow(map, out found);
                    case R12GMath.DarkGate: return DarkGateNow(map, out found);
                    case R12GMath.FaithDrink: return FaithDrinkNow(map, out found);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps event's state " + need, e);
            }
            return false;
        }

        private static List<Pawn> Grown(Map map) => VarietyThree.Grown(map);

        // ---------------- E1: a rule on drink ----------------

        private static HediffDef Hangover => DefDatabase<HediffDef>.GetNamedSilentFail("Hangover");

        public static float Alcohol(Pawn p) => p?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.AlcoholHigh)?.Severity ?? 0f;

        public static bool HungOver(Pawn p) => Hangover is HediffDef h && p?.health?.hediffSet?.HasHediff(h) == true;

        /// <summary>The policies the colony's grown people drink by, with the drink entries they allow for pleasure.</summary>
        public static List<DrugPolicy> Policies(Map map) =>
            Grown(map).Select(p => p.drugs?.CurrentPolicy).Where(d => d != null).Distinct().ToList();

        public static IEnumerable<DrugPolicyEntry> DrinkEntries(DrugPolicy policy)
        {
            if (policy == null) yield break;
            for (int i = 0; i < policy.Count; i++)
            {
                var e = policy[i];
                if (e?.drug != null && R12GCouncil.Drink(e.drug) && e.allowedForJoy) yield return e;
            }
        }

        private static bool DrunkNow(Map map, out R12GFound found)
        {
            found = null;
            var p = Grown(map).Where(x => R12GMath.DrunkNow(Alcohol(x), HungOver(x))).OrderByDescending(Alcohol).FirstOrDefault();
            if (p == null) return false;
            found = new R12GFound { who = p, note = HungOver(p) && Alcohol(p) < R12GMath.DrunkFrom ? "hangover" : "drunk", count = Policies(map).Sum(d => DrinkEntries(d).Count()) };
            return true;
        }

        // ---------------- E2: beer in the cold ----------------

        public static int Wort(Building_FermentingBarrel b) => b == null ? 0 : Building_FermentingBarrel.MaxCapacity - b.SpaceLeftForWort;

        public static bool Ruined(Thing b) => b.TryGetComp<CompTemperatureRuinable>()?.Ruined ?? false;

        /// <summary>The colony's barrels with wort working in them, getting cold, the coldest first.</summary>
        public static List<Building_FermentingBarrel> ColdBarrels(Map map) =>
            map == null ? new List<Building_FermentingBarrel>()
                : map.listerBuildings.allBuildingsColonist.OfType<Building_FermentingBarrel>()
                    .Where(b => b.Spawned && R12GMath.BarrelCold(b.AmbientTemperature, Wort(b), b.Fermented, Ruined(b)))
                    .OrderBy(b => b.AmbientTemperature).Take(R12GMath.BarrelsMax).ToList();

        private static bool BarrelsNow(Map map, out R12GFound found)
        {
            found = null;
            var cold = ColdBarrels(map);
            if (cold.Count == 0) return false;
            var room = cold[0].GetRoom();
            found = new R12GFound { place = cold[0], count = cold.Count, note = room == null || room.PsychologicallyOutdoors ? "open" : "room", tale = cold[0].AmbientTemperature.ToStringTemperature("F0") };
            return true;
        }

        /// <summary>A warm room for the barrels: a storeroom, workshop or kitchen indoors, warm enough for the beer to work.</summary>
        public static List<IntVec3> WarmCells(Map map, ThingDef barrel, int max)
        {
            var list = new List<IntVec3>();
            if (map == null || barrel == null) return list;
            var mid = Middle(map);
            // Below the heat that spoils the beer too (the barrel's own safe range; review of rounds 12 and 13).
            float spoils = barrel.GetCompProperties<CompProperties_TemperatureRuinable>()?.maxSafeTemperature ?? float.NaN;
            foreach (var room in map.regionGrid.AllRooms.Where(r => r != null && !r.PsychologicallyOutdoors && !r.IsHuge && !r.IsPrisonCell && RR12Math.WarmForBarrels(r.Temperature, spoils)
                                                                    && (RR11Math.StoreRoom(r.Role?.defName) || r.Role != null && r.Role == RoomUtil.Kitchen))
                         .OrderBy(r => r.Cells.First().DistanceToSquared(mid)))
                foreach (var c in room.Cells)
                {
                    if (list.Count >= max) return list;
                    if (c.GetEdifice(map) != null || c.GetFirstItem(map) != null || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                    if (GenAdj.CellsAdjacentCardinal(c, Rot4.North, IntVec2.One).Any(n => n.InBounds(map) && n.GetEdifice(map) is Building_Door)) continue;
                    if (!GenConstruct.CanPlaceBlueprintAt(barrel, c, Rot4.North, map, false, null, null, null).Accepted) continue;
                    list.Add(c);
                }
            return list;
        }

        /// <summary>A fire or heater for a room of barrels: the game's heater where the colony has the learning and power, else a campfire.</summary>
        public static ThingDef Warmer(Map map)
        {
            if (map == null) return null;
            bool power = map.powerNetManager?.AllNetsListForReading?.Any(n => n.CurrentEnergyGainRate() > 0f) ?? false;
            if (power && ThingDefOf.Heater != null && Avail.CanBuild(ThingDefOf.Heater, map)) return ThingDefOf.Heater;
            return Campfire(map);
        }

        /// <summary>The game's campfire, where the colony can build one, else null.</summary>
        public static ThingDef Campfire(Map map) => ThingDefOf.Campfire != null && Avail.CanBuild(ThingDefOf.Campfire, map) ? ThingDefOf.Campfire : null;

        /// <summary>
        /// A powered building marked at <paramref name="c"/> gets power there: something that carries power (a conduit, a
        /// battery, a generator) of a net with power coming in lies within the game's reach of the cell, as the game connects
        /// it (PowerConnectionMaker). The review of the open ends: a heater, a cooler or a standing lamp was marked wherever it
        /// warmed, cooled or lit, power or not, and never ran where no conduit reached.
        /// </summary>
        public static bool PoweredAt(Map map, IntVec3 c)
        {
            if (map == null || !c.IsValid || !c.InBounds(map)) return false;
            var net = PowerConnectionMaker.BestTransmitterForConnector(c, map, null)?.PowerNet;
            return ReviewOpenEndsMath.PoweredHere(net != null, net != null && (net.HasActivePowerSource || net.CurrentEnergyGainRate() > 0f));
        }

        // ---------------- E3: a prisoner of another faith ----------------

        public static Ideo ColonyFaith => Faction.OfPlayer?.ideos?.PrimaryIdeo;

        private static bool OtherFaithNow(Map map, out R12GFound found)
        {
            found = null;
            var ideo = ColonyFaith;
            var x = R12GCouncil.Prisoners(map).Where(p => !p.Downed && R12GMath.PrisonerOtherFaith(ModsConfig.IdeologyActive && ideo != null, p.Ideo == ideo, p.guest.Recruitable, p.guest.resistance))
                .OrderBy(p => p.thingIDNumber).FirstOrDefault();
            if (x == null) return false;
            // The one who speaks for the colony's faith: its moral guide, else the most able talker of that faith.
            var faithful = Grown(map).Where(p => p.Ideo == ideo).ToList();
            var guide = faithful.FirstOrDefault(p => ideo.GetRole(p)?.def?.defName == "IdeoRole_Moralist") ?? VarietyThree.Best(faithful, SkillDefOf.Social);
            if (guide == null) return false;
            found = new R12GFound { other = x, faction = x.Faction, who = guide, tale = x.Ideo?.name ?? "", beast = ideo.name };
            return true;
        }

        // ---------------- E4: the council's winter rule ----------------

        public static bool Fine(ThingDef d) => d?.ingestible != null && d.ingestible.IsMeal && d.ingestible.preferability >= FoodPreferability.MealFine;

        /// <summary>The colony's bills cooking meals finer than plain, not paused.</summary>
        public static List<Bill> FineBills(Map map) =>
            map == null ? new List<Bill>()
                : map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(b => b.Spawned && b.BillStack?.Bills != null)
                    .SelectMany(b => b.BillStack.Bills).Where(bill => bill?.recipe?.products != null && !bill.suspended && bill.recipe.products.Any(p => Fine(p.thingDef))).ToList();

        private static bool FineMealsNow(Map map, out R12GFound found)
        {
            found = null;
            var bills = FineBills(map);
            float days = R12GCouncil.FoodDays(map);
            if (!R12GMath.WinterMeals(R12GCouncil.Winter(map), days, bills.Count)) return false;
            found = new R12GFound { count = Mathf.Max(1, Mathf.FloorToInt(days)), thing = bills[0].recipe.ProducedThingDef, place = bills[0].billStack?.billGiver as Thing };
            return true;
        }

        // ---------------- E5: a priest on the winter road ----------------

        /// <summary>Somewhere to speak and be fed: a table or a fire of the colony's.</summary>
        private static bool PriestNow(Map map, out R12GFound found)
        {
            found = null;
            if (!map.listerBuildings.allBuildingsColonist.Any(b => b.def.IsTable || b.def == ThingDefOf.Campfire)) return false;
            if (ModsConfig.IdeologyActive && ColonyFaith != null) found = new R12GFound { beast = ColonyFaith.name, note = "faith" };
            return true;
        }

        // ---------------- E6: the prisoner ready ----------------

        private static bool Recruiting(Pawn x) =>
            x.guest.ExclusiveInteractionMode == PrisonerInteractionModeDefOf.AttemptRecruit || x.guest.ExclusiveInteractionMode == PrisonerInteractionModeDefOf.Release
            || x.guest.ExclusiveInteractionMode == PrisonerInteractionModeDefOf.Execution || x.guest.ExclusiveInteractionMode == PrisonerInteractionModeDefOf.Enslave;

        private static bool ReadyNow(Map map, out R12GFound found)
        {
            found = null;
            var x = R12GCouncil.Prisoners(map).Where(p => !p.Downed && R12GMath.PrisonerReady(p.guest.Recruitable, p.guest.resistance, Recruiting(p))).OrderBy(p => p.thingIDNumber).FirstOrDefault();
            if (x == null) return false;
            found = new R12GFound { other = x, faction = x.Faction };
            return true;
        }

        // ---------------- E7: lamps for the long nights ----------------

        private static bool Outdoors(IntVec3 c, Map map) => c.InBounds(map) && c.GetRoom(map) is Room r && r.PsychologicallyOutdoors;

        private static bool Indoors(IntVec3 c, Map map) => c.InBounds(map) && c.GetRoom(map) is Room r && !r.PsychologicallyOutdoors;

        /// <summary>A door of the colony's between its rooms and the open, by the home ground.</summary>
        public static bool OuterDoor(Building_Door d, Map map) =>
            d != null && d.Spawned && map.areaManager.Home[d.Position] && GenAdj.CellsAdjacentCardinal(d).Any(c => Outdoors(c, map)) && GenAdj.CellsAdjacentCardinal(d).Any(c => Indoors(c, map));

        private static bool Lit(IntVec3 at, Map map) =>
            map.listerBuildings.allBuildingsColonist.Any(b => b.Spawned && b.Position.InHorDistOf(at, R12GMath.LitWithin) && b.TryGetComp<CompGlower>() is CompGlower g && g.Glows);

        /// <summary>The colony's dark outer doors: no light of its own near them.</summary>
        public static List<Building_Door> DarkDoors(Map map) =>
            map == null ? new List<Building_Door>()
                : map.listerBuildings.allBuildingsColonist.OfType<Building_Door>().Where(d => OuterDoor(d, map) && !Lit(d.Position, map))
                    .OrderBy(d => d.Position.DistanceToSquared(Middle(map))).Take(R12GMath.LampsMax).ToList();

        /// <summary>A lamp the colony can set by a door: a standing lamp where it has the learning and power, else a torch.</summary>
        public static ThingDef Lamp(Map map)
        {
            if (map == null) return null;
            bool power = map.powerNetManager?.AllNetsListForReading?.Any(n => n.CurrentEnergyGainRate() > 0f) ?? false;
            var standing = DefDatabase<ThingDef>.GetNamedSilentFail("StandingLamp");
            if (power && standing != null && Avail.CanBuild(standing, map)) return standing;
            return Torch(map);
        }

        /// <summary>
        /// Where a lamp goes by a door: an open cell outside it, a step or two out, that the lamp can stand on; for a lamp that
        /// needs power, only where the power reaches it (<see cref="PoweredAt"/>).
        /// </summary>
        public static IntVec3 LampCell(Building_Door d, Map map, ThingDef lamp, ThingDef stuff)
        {
            bool powered = lamp?.ConnectToPower ?? false;
            foreach (var c in GenRadial.RadialCellsAround(d.Position, 2.3f, false))
            {
                if (!Outdoors(c, map) || c.GetEdifice(map) != null || c.GetFirstItem(map) != null || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                if (GenAdj.CellsAdjacentCardinal(d).Contains(c)) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(lamp, c, Rot4.North, map, false, null, null, stuff).Accepted) continue;
                if (powered && !PoweredAt(map, c)) continue;
                return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>The game's torch, where the colony can build one, else null.</summary>
        public static ThingDef Torch(Map map)
        {
            var torch = DefDatabase<ThingDef>.GetNamedSilentFail("TorchLamp");
            return torch != null && Avail.CanBuild(torch, map) ? torch : null;
        }

        private static bool DarkGateNow(Map map, out R12GFound found)
        {
            found = null;
            // Only in winter: the rest of the year the doors aren't looked at (each outer door against every building of the
            // colony's for a light near it, each time the storyteller draws).
            bool winter = R12GCouncil.Winter(map);
            if (!winter) return false;
            var dark = DarkDoors(map);
            if (!R12GMath.DarkDoors(winter, dark.Count) || Lamp(map) == null) return false;
            found = new R12GFound { place = dark[0], count = dark.Count, thing = Lamp(map) };
            return true;
        }

        // ---------------- E8: the faith and the drink ----------------

        private static PreceptDef[] Forbidding =>
            new[] { "DrugUse_Prohibited", "DrugUse_MedicalOnly" }.Select(DefDatabase<PreceptDef>.GetNamedSilentFail).Where(d => d != null).ToArray();

        public static bool Forbids(Pawn p) => p?.Ideo != null && Forbidding.Any(d => p.Ideo.HasPrecept(d));

        /// <summary>A social drug: the game's beer and smokeleaf, any mod's drink.</summary>
        public static bool Social(ThingDef d) => d != null && d.IsDrug && !d.IsMedicine && d.ingestible?.drugCategory == DrugCategory.Social;

        private static bool FaithDrinkNow(Map map, out R12GFound found)
        {
            found = null;
            if (!ModsConfig.IdeologyActive) return false;
            var a = Grown(map).Where(Forbids).OrderByDescending(p => VarietyThree.Level(p, SkillDefOf.Social)).FirstOrDefault();
            var drink = R12GCouncil.DrinkInStores(map, Social);
            int n = drink.Sum(x => x.count);
            if (a == null || !R12GMath.DrinkForbidden(true, n)) return false;
            found = new R12GFound { who = a, thing = drink[0].def, count = n, faction = R12GCouncil.PeacePeople(map), beast = a.Ideo.name };
            return true;
        }

        // ---------------- As the letter comes ----------------

        /// <summary>What the event found, shown where it is: steam over the cold barrels, a lamp's glint at the dark door.</summary>
        public static void Begin(HappeningContext ctx, string need)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                switch (need)
                {
                    case R12GMath.ColdBarrel:
                        foreach (var b in ColdBarrels(map).Take(3))
                            if (QuietWondersFx.Scatter(map, "QW_SnowPuff", b.TrueCenter(), 2, 0.5f) == 0) FleckMaker.ThrowAirPuffUp(b.TrueCenter(), map);
                        break;
                    case R12GMath.DarkGate:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.Scatter(map, "QW_SnowBokeh", ctx.place.TrueCenter(), 3, 1.5f) == 0)
                            FleckMaker.ThrowAirPuffUp(ctx.place.TrueCenter(), map);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps event begun " + need, e);
            }
        }
    }

    // ===================== The round's effects (events) =====================

    /// <summary>
    /// The council's rule on drink for the colony: in every drug policy its grown people drink by, no drink is taken for pleasure
    /// any more (the game's own policy, which asks no more of a drink for pleasure than whether it is allowed). A habit already
    /// formed is still fed and a drink on a schedule stays, as the policy has them. Stays until the player sets another.
    /// </summary>
    public class DilemmaEffect_R12GDrinkRule : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<DrugPolicyEntry> Entries(Map map) => R12GEvents.Policies(map).SelectMany(R12GEvents.DrinkEntries).ToList();

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Entries(ctx.map).Count == 0 ? "CC_R12G_RuleThere".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var entries = Entries(ctx?.map);
            if (entries.Count == 0) return;
            string drinks = TextUtil.JoinAnd(entries.Select(e => e.drug.label).Distinct().Take(4).ToList());
            sheet.Play("CC_R12G_Impact_Rule".Translate(drinks.Named("DRINKS"), R12GEvents.Policies(ctx.map).Count.Named("N")).Resolve(), "CC_R12G_Impact_RuleBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var entries = Entries(ctx?.map);
            if (entries.Count == 0) return;
            try
            {
                foreach (var e in entries) e.allowedForJoy = false;
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R12G_RuleSet".Translate().Resolve(), null, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: the drink rule", e);
            }
        }
    }

    /// <summary>
    /// The cold barrels moved into a warm room (a storeroom, workshop or kitchen indoors, warm enough for the beer to work): the
    /// game's own reinstalling, the wort in them kept, at most R12GMath.BarrelsMax. Can't be chosen with no warm room free.
    /// </summary>
    public class DilemmaEffect_R12GMoveBarrels : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<(Building_FermentingBarrel b, IntVec3 to)> Moves(Map map)
        {
            var list = new List<(Building_FermentingBarrel, IntVec3)>();
            var cold = R12GEvents.ColdBarrels(map).Where(b => b.def.Minifiable).ToList();
            if (cold.Count == 0) return list;
            var cells = R12GEvents.WarmCells(map, cold[0].def, cold.Count);
            for (int i = 0; i < Math.Min(cold.Count, cells.Count); i++) list.Add((cold[i], cells[i]));
            return list;
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Moves(ctx.map).Count == 0 ? "CC_R12G_NoWarmRoom".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var moves = Moves(ctx?.map);
            if (moves.Count == 0) return;
            string room = moves[0].to.GetRoom(ctx.map)?.GetRoomRoleLabel() ?? "";
            sheet.Play("CC_R12G_Impact_MoveBarrels".Translate(moves.Count.Named("N"), room.Named("ROOM")).Resolve(), "CC_R12G_Impact_MoveBarrelsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var moves = Moves(map);
            if (moves.Count == 0) return;
            try
            {
                int n = 0;
                foreach (var (b, to) in moves)
                {
                    InstallBlueprintUtility.CancelBlueprintsFor(b);
                    if (GenConstruct.PlaceBlueprintForReinstall(b, to, map, Rot4.North, Faction.OfPlayer) != null) n++;
                }
                if (n > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12G_BarrelsMoving".Translate(n.Named("N")).Resolve(), new LookTargets(moves.Select(m => (Thing)m.b)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: the barrels moved in", e);
            }
        }
    }

    /// <summary>
    /// A fire for the barrels' room (the game's heater where the colony has the learning and a conduit reaches it, else a
    /// campfire), marked in the room they stand in. Can't be chosen when they stand in the open, where no fire warms them.
    /// </summary>
    public class DilemmaEffect_R12GWarmBarrels : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Plan(Map map, out ThingDef warmer, out IntVec3 at)
        {
            warmer = R12GEvents.Warmer(map);
            at = IntVec3.Invalid;
            var cold = R12GEvents.ColdBarrels(map);
            if (warmer == null || cold.Count == 0) return false;
            var room = cold[0].GetRoom();
            if (room == null || room.PsychologicallyOutdoors || room.IsHuge) return false;
            at = Cell(map, room, cold[0].Position, warmer);
            // The heater only where a conduit reaches it, as the game connects it; else a campfire (the review of the open ends:
            // it was marked by the barrels wherever no conduit reached, and never ran).
            if (!at.IsValid && warmer.ConnectToPower && R12GEvents.Campfire(map) is ThingDef fire)
            {
                warmer = fire;
                at = Cell(map, room, cold[0].Position, warmer);
            }
            return at.IsValid;
        }

        private static IntVec3 Cell(Map map, Room room, IntVec3 near, ThingDef w)
        {
            foreach (var c in room.Cells.OrderBy(c => c.DistanceToSquared(near)))
            {
                if (c.GetEdifice(map) != null || c.GetFirstItem(map) != null || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(w, c, Rot4.North, map, false, null, null, null).Accepted) continue;
                if (w.ConnectToPower && !R12GEvents.PoweredAt(map, c)) continue;
                return c;
            }
            return IntVec3.Invalid;
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !Plan(ctx.map, out _, out _) ? "CC_R12G_BarrelsInOpen".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Plan(ctx?.map, out var w, out _)) return;
            sheet.Play("CC_R12G_Impact_WarmBarrels".Translate(w.label.Named("WARMER")).Resolve(), "CC_R12G_Impact_WarmBarrelsBrief".Translate(w.label.Named("WARMER")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (!Plan(map, out var w, out var at)) return;
            try
            {
                if (GenConstruct.PlaceBlueprintForBuild(w, at, map, Rot4.North, Faction.OfPlayer, null) == null) return;
                if (QuietWondersFx.Scatter(map, "QW_BuildDust", at.ToVector3Shifted(), 2, 0.5f) == 0) FleckMaker.ThrowDustPuff(at, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12G_WarmerMarked".Translate(w.label.Named("WARMER")).Resolve(), new LookTargets(new TargetInfo(at, map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: a fire for the barrels", e);
            }
        }
    }

    /// <summary>
    /// The prisoner's warden set to bring them to the colony's faith (Ideology's own conversion, to the colony's first faith), as
    /// well as whatever else the warden does. Can't be chosen once the prisoner is gone.
    /// </summary>
    public class DilemmaEffect_R12GConvert : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Pawn Prisoner(DilemmaContext ctx) => ctx?.stranger is Pawn x && !x.Dead && x.IsPrisonerOfColony && x.guest != null ? x : null;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && (Prisoner(ctx) == null || R12GEvents.ColonyFaith == null || PrisonerInteractionModeDefOf.Convert == null) ? "CC_R11C_PrisonerGone".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = Prisoner(ctx);
            var ideo = R12GEvents.ColonyFaith;
            if (x == null || ideo == null) return;
            sheet.Add(ImpactKind.People, 0, "CC_R12G_Impact_Convert".Translate(x.LabelShort.Named("X"), ideo.name.Named("FAITH")).Resolve(), "CC_R12G_Impact_ConvertBrief".Translate().Resolve(), "convert");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = Prisoner(ctx);
            var ideo = R12GEvents.ColonyFaith;
            var mode = PrisonerInteractionModeDefOf.Convert;
            if (x == null || ideo == null || mode == null) return;
            try
            {
                x.guest.ideoForConversion = ideo;
                if (mode.isNonExclusiveInteraction) x.guest.ToggleNonExclusiveInteraction(mode, true);
                else x.guest.SetExclusiveInteraction(mode);
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R12G_ConvertSet".Translate(x.LabelShort.Named("X"), ideo.name.Named("FAITH")).Resolve(), new LookTargets(x), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: the prisoner's conversion", e);
            }
        }
    }

    /// <summary>The colony's bills for meals finer than plain paused at their benches (the player can resume them): plain meals until the thaw.</summary>
    public class DilemmaEffect_R12GPlainMeals : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && R12GEvents.FineBills(ctx.map).Count == 0 ? "CC_R12G_NoFineBills".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var bills = R12GEvents.FineBills(ctx?.map);
            if (bills.Count == 0) return;
            string what = TextUtil.JoinAnd(bills.SelectMany(b => b.recipe.products).Select(p => p.thingDef).Where(R12GEvents.Fine).Select(d => d.label).Distinct().Take(3).ToList());
            sheet.Play("CC_R12G_Impact_PlainMeals".Translate(bills.Count.Named("N"), what.Named("MEALS")).Resolve(), "CC_R12G_Impact_PlainMealsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var bills = R12GEvents.FineBills(ctx?.map);
            if (bills.Count == 0) return;
            try
            {
                foreach (var b in bills) b.suspended = true;
                var benches = bills.Select(b => b.billStack?.billGiver).OfType<Thing>().Distinct().ToList();
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R12G_PlainMealsSet".Translate(bills.Count.Named("N")).Resolve(), new LookTargets(benches), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: plain meals", e);
            }
        }
    }

    /// <summary>Lamps marked by the colony's dark outer doors (a standing lamp with power and the learning, else a torch), one a door, at most R12GMath.LampsMax.</summary>
    public class DilemmaEffect_R12GLamps : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<IntVec3> Cells(Map map, out ThingDef lamp, out ThingDef stuff)
        {
            lamp = R12GEvents.Lamp(map);
            var list = Cells(map, lamp, out stuff);
            // Standing lamps only where the power reaches them (R12GEvents.LampCell); torches instead when they would light more
            // of the dark doors (the review of the open ends).
            var torch = lamp != null && lamp.ConnectToPower ? R12GEvents.Torch(map) : null;
            if (torch == null) return list;
            var torches = Cells(map, torch, out var torchStuff);
            if (torches.Count <= list.Count) return list;
            lamp = torch;
            stuff = torchStuff;
            return torches;
        }

        private static List<IntVec3> Cells(Map map, ThingDef lamp, out ThingDef stuff)
        {
            stuff = lamp != null && lamp.MadeFromStuff ? GenStuff.DefaultStuffFor(lamp) : null;
            var list = new List<IntVec3>();
            if (lamp == null) return list;
            foreach (var d in R12GEvents.DarkDoors(map))
            {
                var c = R12GEvents.LampCell(d, map, lamp, stuff);
                if (c.IsValid && !list.Contains(c)) list.Add(c);
            }
            return list;
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Cells(ctx.map, out _, out _).Count == 0 ? "CC_R12G_NoLampPlace".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var cells = Cells(ctx?.map, out var lamp, out _);
            if (cells.Count == 0) return;
            sheet.Play("CC_R12G_Impact_Lamps".Translate(cells.Count.Named("N"), lamp.label.Named("LAMP")).Resolve(), "CC_R12G_Impact_LampsBrief".Translate(lamp.label.Named("LAMP")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var cells = Cells(map, out var lamp, out var stuff);
            if (cells.Count == 0) return;
            try
            {
                int n = cells.Count(c => GenConstruct.PlaceBlueprintForBuild(lamp, c, map, Rot4.North, Faction.OfPlayer, stuff) != null);
                if (n == 0) return;
                if (QuietWondersFx.Scatter(map, "QW_Glint", cells[0].ToVector3Shifted(), 2, 0.5f) == 0) FleckMaker.ThrowDustPuff(cells[0], map, 0.4f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12G_LampsMarked".Translate(n.Named("N"), lamp.label.Named("LAMP")).Resolve(), new LookTargets(new TargetInfo(cells[0], map)),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: lamps by the doors", e);
            }
        }
    }

    /// <summary>
    /// A shelf of its own for the drink: a small store (up to R12GMath.ShelfCells cells) in a storeroom or workshop, else beside
    /// the old store, that takes only the colony's drugs, first in line, so the haulers carry the drink there out of the way.
    /// </summary>
    public class DilemmaEffect_R12GShelf : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<IntVec3> Cells(Map map) => map == null ? new List<IntVec3>() : R11CEvents.NewStoreCells(map, R12GMath.ShelfCells);

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Cells(ctx.map).Count < 2 ? "CC_R12G_NoShelf".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var cells = Cells(ctx?.map);
            if (cells.Count < 2) return;
            string room = cells[0].Roofed(ctx.map) ? cells[0].GetRoom(ctx.map)?.GetRoomRoleLabel() ?? "" : "";
            sheet.Play(("CC_R12G_Impact_Shelf_" + (room.NullOrEmpty() ? "open" : "room")).Translate(cells.Count.Named("N"), room.Named("ROOM")).Resolve(), "CC_R12G_Impact_ShelfBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var cells = Cells(map);
            if (cells.Count < 2) return;
            try
            {
                var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                foreach (var c in cells) zone.AddCell(c);
                zone.settings.filter.SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading);
                if (ThingCategoryDefOf.Drugs != null) zone.settings.filter.SetAllow(ThingCategoryDefOf.Drugs, true);
                zone.settings.Priority = StoragePriority.Important;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12G_ShelfMarked".Translate(cells.Count.Named("N")).Resolve(), new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: a shelf for the drink", e);
            }
        }
    }
}
