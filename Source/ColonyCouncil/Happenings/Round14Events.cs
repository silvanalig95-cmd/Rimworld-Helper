using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 14, faith, drink and the neighbours (docs/content-round-14-faith-drink-neighbours.md, R14-E1 to R14-E12;
    // Defs/IncidentDefs/Rimfolk_Round14_Events.xml): events on the map for the three subjects the coverage tool counted fewest
    // events for. Faith is the colonists' own beliefs as the game has them (Ideology's faiths, rites, roles; without Ideology the
    // plain prayers of the colony's people), never the gods: nowhere to hold the rites, an hour of prayer taken from the working
    // day, a guest of another faith who asks to pray at the colony's place, a role of the faith nobody holds, two of the colony
    // quarrelling across their faiths. Drink: a hangover on a working morning, too little drink before a feast of the calendar, a
    // cup every night. The neighbours, a people at peace through the visitor and courier frames: hands for their harvest, seed
    // grain lent, a shared hunt, their woodcutters at the colony's trees. Every event is told from data (HappeningWorker_Setting)
    // with one more thing the colony must show, read from the map. The answers are trade-offs the game keeps: blueprints, the
    // game's timetables, roles, conversion and drug policies, work handed over, bills, couriers both ways, colonists away on the
    // world's roads, trees felled. Quiet Wonders' effects where something shows, the game's own after. The rules without game
    // types are in R14Math. Nothing is saved but what the letter, the couriers and the season away already keep.

    /// <summary>What a round 14 event needs on the map besides its <see cref="HappeningSetting"/> (<see cref="R14Math.Needs"/>), and its hours.</summary>
    public class R14Setting : DefModExtension
    {
        public string need;
        public int hourFrom = -1, hourTo = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (!R14Math.IsNeed(need)) yield return "unknown need " + need;
            if (hourFrom < -1 || hourFrom > 23 || hourTo < -1 || hourTo > 23) yield return "hours out of the day";
        }
    }

    /// <summary>What a round 14 event found on the map for its letter: who it is about (A), who else (B), and what.</summary>
    public sealed class R14Found
    {
        public ThingDef thing;
        public string tale, beast, note, placeName;
        public Thing place;
        public Pawn who, second;
        public Faction faction;
        public int count;
    }

    /// <summary>A round 14 event: a <see cref="HappeningWorker_Setting"/> with the state its <see cref="R14Setting"/> asks for.</summary>
    public class HappeningWorker_R14 : HappeningWorker_Setting
    {
        public R14Setting R14 => def.GetModExtension<R14Setting>() ?? NoR14;

        private static readonly R14Setting NoR14 = new R14Setting();

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            var r = R14;
            if (map == null || !R14Math.HourIn(GenLocalDate.HourOfDay(map), r.hourFrom, r.hourTo)) return false;
            if (!base.CanHappen(map, ext)) return false;
            return R14Events.Find(map, r.need, out _);
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var r = R14;
            if (!R14Events.Find(ctx.map, r.need, out var found)) return false;
            if (!base.Cast(ctx, ext)) return false;
            if (found != null)
            {
                // The one it is about first (the guide, the one hung over, the hunter), the other as B.
                if (found.who != null && found.who != ctx.a)
                {
                    if (ctx.b == found.who) ctx.b = ctx.a;
                    ctx.a = found.who;
                }
                if (found.second != null && found.second != ctx.a) ctx.b = found.second;
                if (ctx.b == ctx.a) ctx.b = null;
                if (found.thing != null) ctx.thing = found.thing;
                if (!found.tale.NullOrEmpty()) ctx.tale = found.tale;
                if (!found.beast.NullOrEmpty()) ctx.beast = found.beast;
                if (!found.placeName.NullOrEmpty()) ctx.placeName = found.placeName;
                if (found.place != null) ctx.place = found.place;
                if (found.faction != null && ctx.stranger == null) ctx.faction = found.faction;
                if (!found.note.NullOrEmpty()) ctx.note = found.note;
                if (found.count > 0) ctx.count = found.count;
            }
            // What the visitor must be: a guest of another faith than the colony's, a people with a town in reach.
            return R14Events.VisitorFits(ctx, r.need);
        }

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext)
        {
            if (!base.Begin(ctx, ext)) return false;
            R14Events.Begin(ctx, R14.need);
            return true;
        }

        /// <summary>The land as the lines read it (land:jungle and the rest) and what the event found ([faith] or [plain], and the like).</summary>
        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (ctx?.map == null) return;
            Lands.AddTags(ctx.map, tags);
            if (!ctx.note.NullOrEmpty())
                foreach (var n in ctx.note.Split(','))
                    if (!n.NullOrEmpty())
                        tags.Add(n);
        }
    }

    /// <summary>The round's readings of the colony.</summary>
    public static class R14Events
    {
        public static IntVec3 Middle(Map map) => TemplatePlanner.ColonyCenter(map);

        public static List<Pawn> Grown(Map map) => VarietyThree.Grown(map).Where(p => !p.IsSlave && !p.IsQuestLodger()).ToList();

        public static bool Find(Map map, string need, out R14Found found)
        {
            found = null;
            if (map == null) return false;
            try
            {
                switch (need)
                {
                    case R14Math.RitePlace: return RitePlaceNow(map, out found);
                    case R14Math.PrayerHour: return PrayerHourNow(map, out found);
                    case R14Math.FaithGuest: return FaithGuestNow(map, out found);
                    case R14Math.EmptyRole: return EmptyRoleNow(map, out found);
                    case R14Math.FaithQuarrel: return FaithQuarrelNow(map, out found);
                    case R14Math.Hangover: return HangoverNow(map, out found);
                    case R14Math.FeastDrink: return FeastDrinkNow(map, out found);
                    case R14Math.NightCup: return NightCupNow(map, out found);
                    case R14Math.HarvestHands: return HarvestHandsNow(map, out found);
                    case R14Math.SeedLoan: return SeedLoanNow(map, out found);
                    case R14Math.SharedHunt: return SharedHuntNow(map, out found);
                    case R14Math.Woodcutters: return WoodcuttersNow(map, out found);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14 event's state " + need, e);
            }
            return false;
        }

        /// <summary>A note's part that starts with <paramref name="key"/> ("work:Cooking", "h18", "role:IdeoRole_PlantSpecialist"), without the key; null when there is none.</summary>
        public static string NotePart(DilemmaContext ctx, string key)
        {
            string note = (ctx as HappeningContext)?.note;
            if (note.NullOrEmpty()) return null;
            foreach (var n in note.Split(','))
                if (n.StartsWith(key, StringComparison.Ordinal))
                    return n.Substring(key.Length);
            return null;
        }

        /// <summary>The faith the event names ({BEAST}: by its name, as the letter keeps it), or null.</summary>
        public static Ideo FaithOf(DilemmaContext ctx) => Faiths.On ? FaithEvenings.Named((ctx as HappeningContext)?.beast) : null;

        /// <summary>The event was told in its form for Ideology's faiths ([faith]), so it is about one faith's believers, not everyone.</summary>
        public static bool FaithForm(DilemmaContext ctx) => NotePart(ctx, "faith") != null;

        // ================= Faith: the places =================

        public static ThingDef RitualSpot => DefDatabase<ThingDef>.GetNamedSilentFail("RitualSpot");

        public static ThingDef GatherSpotDef => DefDatabase<ThingDef>.GetNamedSilentFail("PartySpot");

        /// <summary>Where the game's rites are held: a ritual spot, an altar or an ideogram (Ideology's, any mod's), a shrine.</summary>
        public static bool IsRitePlace(ThingDef d) =>
            d?.building != null && !d.IsFrame && !d.IsBlueprint && (d.isAltar || d.defName == "RitualSpot" || d.defName == "Ideogram" || GroupPlaces.IsShrine(d));

        public static Thing RitePlaceOn(Map map) => map == null ? null : Avail.ColonyBuildings(map, IsRitePlace).FirstOrDefault(b => b.Spawned);

        /// <summary>
        /// A place for the rites (or, with <paramref name="gathering"/>, a gathering spot) the colony has marked to build and not yet
        /// built: a blueprint or a frame of its own. The review of the open ends: the event came, and its answer marked another,
        /// while the player's own altar was being built.
        /// </summary>
        public static bool PlaceMarked(Map map, bool gathering = false)
        {
            if (map == null) return false;
            foreach (var group in new[] { ThingRequestGroup.Blueprint, ThingRequestGroup.BuildingFrame })
                foreach (var t in map.listerThings.ThingsInGroup(group))
                    if (t.Faction == Faction.OfPlayer && t.def.entityDefToBuild is ThingDef d && (gathering ? d == GatherSpotDef : IsRitePlace(d)))
                        return true;
            return false;
        }

        public static Thing GatherSpot(Map map)
        {
            var d = GatherSpotDef;
            return d == null || map == null ? null : map.listerBuildings.AllBuildingsColonistOfDef(d).FirstOrDefault(b => b.Spawned);
        }

        /// <summary>Where the colony's people pray: its place for the rites, else its gathering spot, else a fire of its own.</summary>
        public static Thing PrayPlace(Map map) =>
            RitePlaceOn(map) ?? GatherSpot(map) ?? map?.listerBuildings.allBuildingsColonist.FirstOrDefault(b => b.Spawned && GroupPlaces.IsFire(b.def));

        /// <summary>
        /// The colony's halls: the rooms it eats or relaxes in (by what is in them, RoomUtil) and its throne room, indoors, the biggest
        /// first; never a cell, a room with a bed in it, or one below freezing (a freezer).
        /// </summary>
        public static List<Room> Halls(Map map)
        {
            if (map == null) return new List<Room>();
            return RoomUtil.ColonyRooms(map).Where(r => !r.IsHuge && !r.IsPrisonCell && !r.ContainedBeds.Any() && r.Temperature > 0f
                                                        && (RoomUtil.IsCommonRoom(r) || r.Role?.defName == "ThroneRoom"))
                .OrderByDescending(r => r.CellCount).ToList();
        }

        /// <summary>
        /// A cell for a place of the rites: in a hall (the biggest first, each searched to its end before the next), away from its
        /// walls and doors, the room's middle first; else open ground near the colony's middle, never where a tree grows.
        /// </summary>
        public static IntVec3 PlaceCell(Map map, ThingDef def, ThingDef stuff)
        {
            if (map == null || def == null) return IntVec3.Invalid;
            foreach (var hall in Halls(map))
            {
                var cs = hall.Cells.ToList();
                if (cs.Count == 0) continue;
                var mid = new IntVec3((int)cs.Average(c => c.x), 0, (int)cs.Average(c => c.z));
                foreach (var c in cs.OrderBy(c => c.DistanceToSquared(mid)))
                    if (Fits(map, c, def, stuff))
                        return c;
            }
            foreach (var c in GenRadial.RadialCellsAround(Middle(map), 14f, true))
                if (c.InBounds(map) && map.areaManager.Home[c] && !c.Roofed(map) && !(c.GetPlant(map) is Plant p && p.def.plant.IsTree) && Fits(map, c, def, stuff))
                    return c;
            return IntVec3.Invalid;
        }

        private static bool Fits(Map map, IntVec3 c, ThingDef def, ThingDef stuff)
        {
            if (!c.InBounds(map) || !c.Standable(map) || c.GetEdifice(map) != null || c.GetFirstItem(map) != null) return false;
            if (map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) return false;
            if (GenAdj.CellsAdjacent8Way(new TargetInfo(c, map)).Any(n => n.InBounds(map) && n.GetEdifice(map) is Building e && (e is Building_Door || e.def.passability == Traversability.Impassable)))
                return false;
            return GenConstruct.CanPlaceBlueprintAt(def, c, Rot4.North, map, false, null, null, stuff).Accepted;
        }

        /// <summary>What the words call where a cell is: its room (the dining room), else open ground near the middle.</summary>
        public static string PlaceName(Map map, IntVec3 c) =>
            c.IsValid && c.GetRoom(map) is Room r && !r.PsychologicallyOutdoors ? r.GetRoomRoleLabel() : "CC_R14_TheOpen".Translate().Resolve();

        /// <summary>The smallest altar the colony can build (Ideology's small altar first, any mod's), or null.</summary>
        public static ThingDef Altar(Map map)
        {
            var small = DefDatabase<ThingDef>.GetNamedSilentFail("Altar_Small");
            if (small != null && Avail.CanBuild(small, map)) return small;
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(d => d.isAltar && d.building != null && !d.IsFrame && !d.IsBlueprint && !d.defName.Contains("Smash") && Avail.CanBuild(d, map))
                .OrderBy(d => d.size.x * d.size.z).ThenBy(d => d.BaseMarketValue).FirstOrDefault();
        }

        /// <summary>The stuff for something to build: the most plentiful in store it takes and that covers it, else its own default.</summary>
        public static ThingDef StuffFor(Map map, ThingDef def)
        {
            if (def == null || !def.MadeFromStuff) return null;
            var best = GenStuff.AllowedStuffsFor(def).Where(s => map.resourceCounter.GetCount(s) >= def.CostStuffCount).OrderByDescending(s => map.resourceCounter.GetCount(s)).FirstOrDefault();
            return best ?? GenStuff.DefaultStuffFor(def);
        }

        private static bool RitePlaceNow(Map map, out R14Found found)
        {
            found = null;
            var grown = Grown(map);
            bool faiths = Faiths.On;
            if (!R14Math.NoRitePlace(faiths, RitePlaceOn(map) != null || PlaceMarked(map), GatherSpot(map) != null || PlaceMarked(map, true), grown.Count)) return false;
            var spot = faiths ? RitualSpot : GatherSpotDef;
            var cell = spot == null || !Avail.CanBuild(spot, map) ? IntVec3.Invalid : PlaceCell(map, spot, null);
            if (!cell.IsValid) return false;
            Pawn a;
            string faith = null;
            if (faiths)
            {
                var colony = R12GEvents.ColonyFaith;
                a = FaithEvenings.Speaker(map, colony) ?? grown.Where(Faiths.Holds).OrderByDescending(Faiths.Devout).ThenByDescending(Faiths.Certainty).FirstOrDefault();
                faith = Faiths.Of(a)?.name;
                if (a == null || faith.NullOrEmpty()) return false;
            }
            else a = VarietyThree.Best(grown, SkillDefOf.Social);
            found = new R14Found { who = a, beast = faith, note = faiths ? "faith" : "plain", placeName = PlaceName(map, cell) };
            return a != null;
        }

        // ================= Faith: an hour for prayer =================

        public static bool Working(Pawn p, int hour)
        {
            var t = p?.timetable?.GetAssignment(hour);
            return t != null && (t == TimeAssignmentDefOf.Work || t == TimeAssignmentDefOf.Anything);
        }

        /// <summary>
        /// They already have an hour off work among the evening's prayer hours (recreation or meditation: one this event gave them,
        /// or the player's own), so the event asks no second hour of them.
        /// </summary>
        public static bool HourKept(Pawn p) => p?.timetable != null && RR14Math.EveningHourKept(R14Math.PrayerHours.Select(h => p.timetable.GetAssignment(h)?.defName));

        /// <summary>Those who would keep the hour: the faith's believers at home (without Ideology, everyone grown), with a timetable and no evening hour off yet.</summary>
        public static List<Pawn> Keepers(Map map, Ideo faith) =>
            Grown(map).Where(p => p.timetable != null && (faith == null || Faiths.Of(p) == faith) && !HourKept(p)).ToList();

        private static bool PrayerHourNow(Map map, out R14Found found)
        {
            found = null;
            var place = PrayPlace(map);
            if (place == null) return false;
            bool faiths = Faiths.On;
            var grown = Grown(map);
            if (faiths)
            {
                // The most devout who keeps a faith whose believers work through an evening hour.
                foreach (var a in grown.Where(Faiths.Devout).OrderByDescending(Faiths.Certainty))
                {
                    var faith = Faiths.Of(a);
                    var keepers = Keepers(map, faith);
                    foreach (int h in R14Math.PrayerHours)
                    {
                        int working = keepers.Count(p => Working(p, h));
                        if (!R14Math.WantsPrayerHour(working, true)) continue;
                        found = new R14Found { who = a, beast = faith.name, place = FaithEvenings.Place(map, faith) ?? place, count = working, placeName = (FaithEvenings.Place(map, faith) ?? place).def.label, note = "faith,h" + h };
                        return true;
                    }
                }
                return false;
            }
            if (grown.Count < R14Math.GrownFrom) return false;
            var all = Keepers(map, null);
            foreach (int h in R14Math.PrayerHours)
            {
                int working = all.Count(p => Working(p, h));
                if (!R14Math.WantsPrayerHour(working, true)) continue;
                found = new R14Found { who = VarietyThree.Best(grown, SkillDefOf.Social), place = place, placeName = place.def.label, count = working, note = "plain,h" + h };
                return found.who != null;
            }
            return false;
        }

        /// <summary>The evening hour the event found ("h18"), or -1.</summary>
        public static int HourOf(DilemmaContext ctx) => int.TryParse(NotePart(ctx, "h"), out int h) && h >= 0 && h <= 23 ? h : -1;

        // ================= Faith: a guest of another faith =================

        private static bool FaithGuestNow(Map map, out R14Found found)
        {
            found = null;
            var place = PrayPlace(map);
            if (place == null) return false;
            var grown = Grown(map);
            Pawn a = null;
            string faith = null;
            if (Faiths.On)
            {
                var colony = R12GEvents.ColonyFaith;
                a = FaithEvenings.Speaker(map, colony);
                faith = colony?.name;
                if (a == null || faith.NullOrEmpty()) return false;
            }
            found = new R14Found { who = a, beast = faith, place = place, placeName = place.def.label, note = Faiths.On ? "faith" : "plain" };
            return grown.Count >= 2;
        }

        // ================= Faith: a role left empty =================

        private static bool Specialist(Precept_Role r) =>
            r?.def != null && r.def != PreceptDefOf.IdeoRole_Leader && r.def != PreceptDefOf.IdeoRole_Moralist;

        private static bool Empty(Precept_Role r)
        {
            try
            {
                return !r.ChosenPawns().Any();
            }
            catch
            {
                return false;
            }
        }

        /// <summary>The game holds the role active (enough believers of the faith in the colony): only then does its holder get its powers.</summary>
        private static bool Active(Precept_Role r)
        {
            try
            {
                return r.Active;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>The skills a role asks for (its requirements' skills, read softly), none when it names none.</summary>
        public static List<SkillDef> RoleSkills(Precept_Role r)
        {
            var list = new List<SkillDef>();
            var reqs = r?.def?.roleRequirements;
            if (reqs == null) return list;
            foreach (var req in reqs)
            {
                if (req == null) continue;
                foreach (var f in req.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    object v;
                    try
                    {
                        v = f.GetValue(req);
                    }
                    catch
                    {
                        continue;
                    }
                    if (v is SkillDef s) list.Add(s);
                    else if (v is IDictionary dict)
                    {
                        foreach (var k in dict.Keys)
                            if (k is SkillDef ks)
                                list.Add(ks);
                    }
                    else if (v is IEnumerable e && !(v is string))
                        foreach (var item in e)
                        {
                            if (item is SkillDef es) list.Add(es);
                            else if (item?.GetType().GetField("skill")?.GetValue(item) is SkillDef inner) list.Add(inner);
                        }
                }
            }
            return list.Distinct().ToList();
        }

        /// <summary>How fit for the role: their best level of its skills, else their Social.</summary>
        public static int Fitness(Pawn p, List<SkillDef> skills) =>
            skills.Count > 0 ? skills.Max(s => VarietyThree.Level(p, s)) : VarietyThree.Level(p, SkillDefOf.Social);

        /// <summary>The role the event named (its def kept in the note), while nobody holds it; null else.</summary>
        public static Precept_Role RoleOf(DilemmaContext ctx)
        {
            string name = NotePart(ctx, "role:");
            var faith = FaithOf(ctx);
            if (name.NullOrEmpty() || faith == null) return null;
            try
            {
                return faith.RolesListForReading.FirstOrDefault(r => r?.def?.defName == name && Empty(r) && Active(r));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: the role", e);
                return null;
            }
        }

        /// <summary>The work the role keeps them from that they do now.</summary>
        public static List<WorkTypeDef> WorkLost(Precept_Role r, Pawn p)
        {
            var list = new List<WorkTypeDef>();
            if (r == null || p?.workSettings == null) return list;
            try
            {
                foreach (var w in r.DisabledWorkTypes)
                    if (w != null && !p.WorkTypeIsDisabled(w) && p.workSettings.GetPriority(w) > 0)
                        list.Add(w);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: a role's work", e);
            }
            return list;
        }

        private static bool EmptyRoleNow(Map map, out R14Found found)
        {
            found = null;
            if (!Faiths.On) return false;
            var faith = R12GEvents.ColonyFaith;
            if (faith == null) return false;
            var grown = Grown(map);
            foreach (var r in faith.RolesListForReading)
            {
                if (!Specialist(r) || !Empty(r)) continue;
                var fit = grown.Where(p => YearFour.CanGuide(r, p)).ToList();
                // Never a role the game holds inactive (too few believers): its holder would get none of its powers.
                if (!RR14Math.RoleOffered(true, Active(r), fit.Count)) continue;
                var skills = RoleSkills(r);
                fit = fit.OrderByDescending(p => Fitness(p, skills)).ThenByDescending(Faiths.Certainty).ToList();
                found = new R14Found { who = fit[0], second = fit[1], beast = faith.name, tale = r.LabelCap, note = "faith,role:" + r.def.defName };
                return true;
            }
            return false;
        }

        // ================= Faith: two faiths, one quarrel =================

        private static bool FaithQuarrelNow(Map map, out R14Found found)
        {
            found = null;
            if (!Faiths.On) return false;
            var q = FaithClash.Quarrel(map);
            if (q == null) return false;
            var (p, o) = q.Value;
            if (!R14Math.FaithQuarrelNow(true, !Faiths.Same(p, o), true, TwoFaiths.Settled)) return false;
            if (p.DevelopmentalStage.Juvenile() || o.DevelopmentalStage.Juvenile() || p.IsSlave || o.IsSlave) return false;
            // A: the one of the colony's own faith when one of them is, else the one who remembers the quarrel.
            var colony = R12GEvents.ColonyFaith;
            Pawn a = Faiths.Of(o) == colony && Faiths.Of(p) != colony ? o : p, b = a == p ? o : p;
            found = new R14Found { who = a, second = b, beast = Faiths.Of(a).name, tale = Faiths.Of(b).name, note = "faith" };
            return true;
        }

        // ================= Drink: a hangover on a working morning =================

        private static HediffDef HangoverDef => DefDatabase<HediffDef>.GetNamedSilentFail("Hangover");

        public static bool HungOver(Pawn p) => HangoverDef is HediffDef h && p?.health?.hediffSet?.HasHediff(h) == true;

        public static bool Drunk(Pawn p) => R12GEvents.Alcohol(p) >= R12GMath.DrunkFrom;

        /// <summary>Their main skilled work today: the doctor's when someone needs tending and they are the best at it, else their most pressing skilled work.</summary>
        public static WorkTypeDef MainWork(Pawn p, Map map)
        {
            if (p?.workSettings == null) return null;
            var doctor = WorkTypeDefOf.Doctor;
            bool patients = map.mapPawns.FreeColonistsSpawned.Any(x => x != p && HealthAIUtility.ShouldBeTendedNowByPlayer(x));
            var grown = Grown(map);
            if (patients && doctor != null && p.workSettings.GetPriority(doctor) > 0 && VarietyThree.Best(grown, SkillDefOf.Medicine, doctor) == p) return doctor;
            return DefDatabase<WorkTypeDef>.AllDefsListForReading
                .Where(w => w.visible && !w.relevantSkills.NullOrEmpty() && !p.WorkTypeIsDisabled(w) && p.workSettings.GetPriority(w) > 0)
                .OrderBy(w => p.workSettings.GetPriority(w)).ThenByDescending(w => w.relevantSkills.Max(s => VarietyThree.Level(p, s))).FirstOrDefault();
        }

        public static WorkTypeDef WorkOf(DilemmaContext ctx) => DefDatabase<WorkTypeDef>.GetNamedSilentFail(NotePart(ctx, "work:") ?? "");

        private static bool HangoverNow(Map map, out R14Found found)
        {
            found = null;
            if (HangoverDef == null) return false;
            int hour = GenLocalDate.HourOfDay(map);
            var grown = Grown(map);
            foreach (var a in grown.Where(p => !p.Drafted && !p.InMentalState && !p.InBed()))
            {
                if (!R14Math.HangoverOnWorkday(HungOver(a), Drunk(a), Working(a, hour))) continue;
                var work = MainWork(a, map);
                if (work == null) continue;
                var b = grown.Where(x => x != a && !x.WorkTypeIsDisabled(work) && !HungOver(x) && !Drunk(x)).OrderByDescending(x => work.relevantSkills.Max(s => VarietyThree.Level(x, s))).FirstOrDefault();
                if (b == null) continue;
                found = new R14Found { who = a, second = b, tale = work.gerundLabel, note = "work:" + work.defName };
                return true;
            }
            return false;
        }

        // ================= Drink: drink for the feast =================

        private static bool FeastWay(DayWay w) => w == DayWay.Feast || w == DayWay.Games || w == DayWay.Bonfire;

        /// <summary>A day of the colony's calendar kept with a gathering, one to three days ahead and not yet kept for this coming round; null when none.</summary>
        public static CalendarDay FeastAhead(Map map, out int ahead)
        {
            ahead = -1;
            if (map == null || !ColonyCalendar.On) return null;
            var cal = ColonyCalendar.For(map);
            if (cal == null) return null;
            int today = GenLocalDate.DayOfYear(map), year = GenLocalDate.Year(map);
            foreach (var d in cal.days)
            {
                if (d == null || d.Personal || !d.Dated || !FeastWay(d.way)) continue;
                int until = CalendarMath.DaysUntil(today, d.day);
                int occurrence = d.day < today ? year + 1 : year;
                if (!R14Math.FeastAhead(until) || d.lastYear >= occurrence) continue;
                ahead = until;
                return d;
            }
            return null;
        }

        public static int DrinksInStore(Map map) => R12GCouncil.DrinkInStores(map, ToastDrinks.IsToastDrink).Sum(x => x.count);

        /// <summary>A drink with alcohol a people might bring by the cask: of any mod, tradeable, no dearer than fine wine, the game's beer most often.</summary>
        public static ThingDef CaskDrink()
        {
            // Never Alpha Memes' rum made from the dead or Vanilla Factions Expanded - Settlers' chemshine: not a cask a people sells for a feast.
            var all = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => ToastDrinks.IsToastDrink(d) && R12GCouncil.Drink(d) && d.tradeability != Tradeability.None
                                                                              && d.BaseMarketValue > 1f && d.BaseMarketValue <= 40f
                                                                              && d.defName.IndexOf("Corpse", StringComparison.Ordinal) < 0 && d.defName.IndexOf("Chemshine", StringComparison.Ordinal) < 0).ToList();
            var beer = all.FirstOrDefault(d => d.defName == "Beer");
            if (beer != null && (all.Count == 1 || Rand.Chance(0.5f))) return beer;
            return all.RandomElementWithFallback(beer);
        }

        private static bool FeastDrinkNow(Map map, out R14Found found)
        {
            found = null;
            var day = FeastAhead(map, out int ahead);
            if (day == null) return false;
            if (!R14Math.ShortOfDrink(DrinksInStore(map), Grown(map).Count)) return false;
            var drink = CaskDrink();
            var people = R12GCouncil.PeacePeople(map);
            if (people == null) return false;
            found = new R14Found { tale = day.label.NullOrEmpty() ? ColonyCalendar.DefaultLabel(day) : day.label, count = ahead, faction = people, thing = drink };
            return true;
        }

        /// <summary>
        /// A drink without alcohol to make for the feast: a fluid a teetotaler may have, never a dessert the game files as a social
        /// drug (Vanilla Cooking Expanded's) nor one made from people (Vanilla Brewing Expanded's cannibal coffee).
        /// </summary>
        public static bool SoftDrink(ThingDef d) =>
            d?.ingestible != null && RR14Math.SoftDrink((d.ingestible.foodType & FoodTypeFlags.Fluid) != 0,
                d.GetCompProperties<CompProperties_Drug>()?.teetotalerCanConsume == true, d.ingestible.sourceDef?.race?.Humanlike == true);

        /// <summary>How many one batch of a recipe makes (two cups of tea from one go at the bench, say).</summary>
        public static int PerBatch(RecipeDef r) => Math.Max(1, r?.products?.FirstOrDefault(p => p?.thingDef != null && p.thingDef == r.ProducedThingDef)?.count ?? 1);

        /// <summary>A drink with no alcohol the colony's own benches make (tea, coffee, juice of any mod), the bench and the recipe; false when none.</summary>
        public static bool SoftDrinkBill(Map map, out Building_WorkTable bench, out RecipeDef recipe)
        {
            bench = null;
            recipe = null;
            if (map == null) return false;
            // One whose ingredients the stores hold first (tea from the leaves in store, not coffee with no beans to brew); else the
            // first that fits, whose bill waits for them (the review of the open ends).
            Dictionary<ThingDef, int> stock = null;
            foreach (var b in map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(b => b.Spawned && b.CurrentlyUsableForBills()))
                foreach (var r in b.def.AllRecipes?.Where(x => x?.ProducedThingDef != null && x.AvailableNow && ToastDrinks.IsToastDrink(x.ProducedThingDef)
                                                               && x.ProducedThingDef.GetCompProperties<CompProperties_Drug>()?.teetotalerCanConsume == true && SoftDrink(x.ProducedThingDef))
                                  ?? Enumerable.Empty<RecipeDef>())
                {
                    if (recipe == null)
                    {
                        bench = b;
                        recipe = r;
                    }
                    stock ??= Making.Stock(map);
                    if (!Stocked(r, stock)) continue;
                    bench = b;
                    recipe = r;
                    return true;
                }
            return recipe != null;
        }

        /// <summary>The stores hold enough of each ingredient for one go of the recipe.</summary>
        private static bool Stocked(RecipeDef r, Dictionary<ThingDef, int> stock)
        {
            foreach (var ing in r.ingredients ?? new List<IngredientCount>())
            {
                if (ing?.filter == null) continue;
                if (!ing.filter.AllowedThingDefs.Any(d => d != null && r.IsIngredient(d) && stock.TryGetValue(d, out int n) && n >= ing.CountRequiredOfFor(d, r, null))) return false;
            }
            return true;
        }

        // ================= Drink: a cup every night =================

        public static float Tolerance(Pawn p) =>
            DefDatabase<HediffDef>.GetNamedSilentFail("AlcoholTolerance") is HediffDef d ? p?.health?.hediffSet?.GetFirstHediffOfDef(d)?.Severity ?? 0f : 0f;

        public static bool Addicted(Pawn p) =>
            DefDatabase<HediffDef>.GetNamedSilentFail("AlcoholAddiction") is HediffDef d && p?.health?.hediffSet?.HasHediff(d) == true;

        public static bool DrinksForPleasure(Pawn p) => R12GEvents.DrinkEntries(p?.drugs?.CurrentPolicy).Any();

        private static bool NightCupNow(Map map, out R14Found found)
        {
            found = null;
            var stores = R12GCouncil.DrinkInStores(map);
            int drink = stores.Sum(x => x.count);
            var grown = Grown(map);
            foreach (var a in grown.OrderByDescending(Tolerance))
            {
                if (!R14Math.NightlyCup(Tolerance(a), Addicted(a), DrinksForPleasure(a), drink)) continue;
                var b = grown.Where(x => x != a && (a.relations?.OpinionOf(x) ?? 0) >= 0).OrderByDescending(x => a.relations?.OpinionOf(x) ?? 0).FirstOrDefault();
                if (b == null) continue;
                // {THING}: the drink the colony holds most of, the one they reach for.
                found = new R14Found { who = a, second = b, thing = stores.Count > 0 ? stores[0].def : null };
                return true;
            }
            return false;
        }

        // ================= The neighbours =================

        /// <summary>The visitor's people's town within reach of a colonist on foot, or null.</summary>
        public static Settlement TownInReach(Map map, Faction f)
        {
            if (map == null || f == null) return null;
            var town = WorldSituationWorker.NearestTown(f, map);
            if (town == null || town.Destroyed || town.Tile.Layer != map.Tile.Layer || !Verse.Find.WorldReachability.CanReach(map.Tile, town.Tile)) return null;
            return FarErrandMath.InReach(SeasonAway.RoadDays(map, town.Tile)) ? town : null;
        }

        /// <summary>The land beside the colony where a hunt goes (the hills first), or an invalid tile.</summary>
        public static PlanetTile HuntGround(Map map)
        {
            var t = FarErrands.NearTile(map, "hills");
            return t.Valid && Verse.Find.WorldReachability.CanReach(map.Tile, t) ? t : PlanetTile.Invalid;
        }

        private static bool HarvestHandsNow(Map map, out R14Found found)
        {
            found = null;
            var grown = Grown(map);
            if (grown.Count < R14Math.HandsFrom) return false;
            var hands = grown.Where(p => PeopleEvents2.MayLeave(p, map) && !p.WorkTypeIsDisabled(WorkTypeDefOf.Growing))
                .OrderByDescending(p => VarietyThree.Level(p, SkillDefOf.Plants)).ToList();
            if (hands.Count < 2) return false;
            found = new R14Found { who = hands[0], second = hands[1], thing = DilemmaWorker_R12GNeighboursWood.Grain() };
            return true;
        }

        /// <summary>The colony's most plentiful raw plant food in store (rice, corn, potatoes, any mod's), and how much.</summary>
        public static ThingDef PlantFood(Map map, out int count)
        {
            count = 0;
            if (map == null || ThingCategoryDefOf.PlantFoodRaw == null) return null;
            ThingDef best = null;
            foreach (var d in ThingCategoryDefOf.PlantFoodRaw.DescendantThingDefs)
            {
                if (d?.ingestible == null || d.IsDrug) continue;
                int n = VarietyUtil.InStores(map, d);
                if (n > count)
                {
                    count = n;
                    best = d;
                }
            }
            return best;
        }

        private static bool SeedLoanNow(Map map, out R14Found found)
        {
            found = null;
            var d = PlantFood(map, out int n);
            if (d == null || !R14Math.CanLend(n)) return false;
            found = new R14Found { thing = d, count = n };
            return true;
        }

        /// <summary>The colony's hunter who could go: good with a gun, who hunts, carrying a ranged weapon, and free to leave.</summary>
        private static bool SharedHuntNow(Map map, out R14Found found)
        {
            found = null;
            if (!HuntGround(map).Valid) return false;
            var hunting = WorkTypeDefOf.Hunting;
            var a = Grown(map).Where(p => R14Math.HunterFit(VarietyThree.Level(p, SkillDefOf.Shooting), hunting != null && !p.WorkTypeIsDisabled(hunting) && p.workSettings?.GetPriority(hunting) > 0,
                                              p.equipment?.Primary?.def?.IsRangedWeapon == true) && PeopleEvents2.MayLeave(p, map))
                .OrderByDescending(p => VarietyThree.Level(p, SkillDefOf.Shooting)).FirstOrDefault();
            if (a == null || GameMeat(map) == null) return false;
            // The meat given instead is any raw meat in the stores, human and insect meat last (the errand's "meat").
            found = new R14Found { who = a };
            return true;
        }

        /// <summary>The meat of the land's own game (the commonest wild beast that isn't a predator, never a Pokémon), for the hunt's share.</summary>
        public static ThingDef GameMeat(Map map)
        {
            var biome = map?.Biome;
            if (biome == null) return null;
            var kind = BiomeAnimals.Of(biome).Where(k => k?.race?.race != null && !k.race.race.predator && k.race.race.meatDef != null && k.race.race.baseBodySize >= 0.5f
                                                        && !k.defName.StartsWith("PW_", StringComparison.Ordinal))
                .OrderByDescending(k => BiomeAnimals.Commonality(biome, k)).FirstOrDefault();
            return kind?.race?.race?.meatDef;
        }

        /// <summary>
        /// Grown trees near the colony that a woodcutter could fell: those the felling itself takes (DilemmaEffect_Felled.Fellable:
        /// outside the home ground and its zones, nothing sown, marked or special), grown.
        /// </summary>
        public static int TreesNear(Map map)
        {
            if (map == null) return 0;
            var mid = Middle(map);
            int n = 0;
            foreach (var t in GenRadial.RadialDistinctThingsAround(mid, map, R14Math.TreesReach, true).OfType<Plant>())
            {
                if (!DilemmaEffect_Felled.Fellable(t, map) || t.Growth < 0.9f || t.YieldNow() <= 0) continue;
                n++;
            }
            return n;
        }

        /// <summary>Someone at home holds felling wrong: anyone of the colony on the map (a child, a slave, one laid up too), as the felling itself reads it.</summary>
        public static bool FellingWrong(Map map) => MapFacts.ResidentsOf(map).Any(p => Beliefs.Forbids(p, Belief.NoTreeCutting));

        private static bool WoodcuttersNow(Map map, out R14Found found)
        {
            found = null;
            int trees = TreesNear(map);
            if (!R14Math.TreesToSpare(trees, FellingWrong(map))) return false;
            found = new R14Found { count = trees, thing = ThingDefOf.WoodLog };
            return true;
        }

        /// <summary>The visitor the event brought is the one it needs: a guest of another faith than the colony's; a people with a town within reach.</summary>
        public static bool VisitorFits(HappeningContext ctx, string need)
        {
            var map = ctx?.map;
            if (map == null) return false;
            var x = ctx.stranger;
            switch (need)
            {
                case R14Math.FaithGuest:
                {
                    if (x == null) return false;
                    var colony = Faiths.On ? R12GEvents.ColonyFaith : null;
                    if (!R14Math.OtherFaith(Faiths.On, x.Ideo != null && x.Ideo == colony)) return false;
                    if (Faiths.On)
                    {
                        if (x.Ideo == null) return false;
                        ctx.tale = x.Ideo.name;
                    }
                    return true;
                }
                case R14Math.HarvestHands:
                {
                    var town = TownInReach(map, ctx.faction);
                    if (town == null) return false;
                    ctx.placeName = town.Label;
                    return true;
                }
                case R14Math.SharedHunt:
                    return ctx.faction != null && HuntGround(map).Valid;
                case R14Math.SeedLoan:
                case R14Math.Woodcutters:
                    return ctx.faction != null && Couriers.Usable(ctx.faction);
            }
            return true;
        }

        // ---------------- As the letter comes ----------------

        /// <summary>What the event found, shown where it is: leaves stirring over the trees the woodcutters want.</summary>
        public static void Begin(HappeningContext ctx, string need)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                switch (need)
                {
                    case R14Math.PrayerHour:
                    case R14Math.FaithGuest:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.Scatter(map, "QW_Glint", ctx.place.TrueCenter(), 2, 0.6f) == 0)
                            FleckMaker.ThrowLightningGlow(ctx.place.TrueCenter(), map, 0.4f);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14 event begun " + need, e);
            }
        }
    }

    // ===================== The round's effects =====================

    /// <summary>
    /// A place for the rites marked for the builders: <see cref="mode"/> "spot", the game's ritual spot (with Ideology's faiths;
    /// without them a gathering spot, where the game's parties gather first); "altar", the smallest altar the colony can build, of
    /// the stuff it has most of. In the hall (the biggest dining, rec or throne room), else on open ground near the middle. Can't be
    /// chosen once there is such a place, or with nothing to build or nowhere for it.
    /// </summary>
    public class DilemmaEffect_R14RitePlace : DilemmaEffect
    {
        public string mode = "spot";

        public override bool ChanceEach => false;

        private bool Plan(Map map, out ThingDef def, out ThingDef stuff, out IntVec3 at)
        {
            def = mode == "altar" ? R14Events.Altar(map) : Faiths.On ? R14Events.RitualSpot : R14Events.GatherSpotDef;
            stuff = R14Events.StuffFor(map, def);
            at = IntVec3.Invalid;
            if (map == null || def == null || !Avail.CanBuild(def, map)) return false;
            at = R14Events.PlaceCell(map, def, stuff);
            return at.IsValid;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return null;
            bool rites = R14Events.RitePlaceOn(map) != null || R14Events.PlaceMarked(map);
            if (Faiths.On ? rites : R14Events.GatherSpot(map) != null || R14Events.PlaceMarked(map, true) || rites) return "CC_R14_PlaceThere".Translate().Resolve();
            if (mode == "altar" && R14Events.Altar(map) == null) return "CC_R14_NoAltar".Translate().Resolve();
            return Plan(map, out _, out _, out _) ? null : "CC_R14_NoRoomFor".Translate().Resolve();
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Plan(ctx?.map, out var def, out var stuff, out var at)) return;
            string room = R14Events.PlaceName(ctx.map, at);
            sheet.Play("CC_R14_Impact_Place".Translate(def.label.Named("WHAT"), room.Named("ROOM")).Resolve(), "CC_R14_Impact_PlaceBrief".Translate(def.label.Named("WHAT")).Resolve());
            if (stuff != null && def.CostStuffCount > 0) sheet.Goods(-1, stuff, def.CostStuffCount);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (!Plan(map, out var def, out var stuff, out var at)) return;
            try
            {
                if (GenConstruct.PlaceBlueprintForBuild(def, at, map, Rot4.North, Faction.OfPlayer, stuff) == null) return;
                // The outcome names where it went: an altar too big for the hall the letter named goes to the next (the review of the
                // open ends: the outcome said the hall of the letter).
                if (ctx is HappeningContext h) h.placeName = R14Events.PlaceName(map, at);
                if (QuietWondersFx.Scatter(map, "QW_BuildDust", at.ToVector3Shifted(), 2, 0.5f) == 0) FleckMaker.ThrowDustPuff(at, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R14_PlaceMarked".Translate(def.label.Named("WHAT")).Resolve(), new LookTargets(new TargetInfo(at, map)),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: a place for the rites", e);
            }
        }
    }

    /// <summary>
    /// An hour of prayer in the evening, in the game's own timetables from now on: the hour the event found becomes recreation for
    /// <see cref="who"/> "all" (the faith's believers at home who work through it; without Ideology everyone grown at home) or "a"
    /// (A alone). Stays until the player changes the timetables. Can't be chosen once nobody works through that hour.
    /// </summary>
    public class DilemmaEffect_R14PrayerHour : DilemmaEffect
    {
        public string who = "all";

        public override bool ChanceEach => false;

        private List<Pawn> Changed(DilemmaContext ctx, out int hour)
        {
            hour = R14Events.HourOf(ctx);
            var list = new List<Pawn>();
            if (ctx?.map == null || hour < 0) return list;
            var faith = R14Events.FaithOf(ctx);
            // The faith it was about is gone (the game let it go): nobody's hour, never everyone's in its place.
            if (who != "a" && R14Events.FaithForm(ctx) && faith == null) return list;
            var pool = who == "a" ? new List<Pawn> { ctx.a } : R14Events.Keepers(ctx.map, faith);
            int h = hour;
            // Never a second evening hour for one who already keeps one (A too, alone).
            return pool.Where(p => p != null && !p.Dead && p.timetable != null && R14Events.Working(p, h) && !R14Events.HourKept(p)).ToList();
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Changed(ctx, out _).Count == 0 ? "CC_R14_NoHourToGive".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var list = Changed(ctx, out int hour);
            if (list.Count == 0) return;
            string names = TextUtil.JoinAnd(list.Select(p => p.LabelShort).Take(5).ToList());
            sheet.Add(ImpactKind.People, -1, "CC_R14_Impact_Hour".Translate(names.Named("WHO"), hour.Named("FROM"), ((hour + 1) % 24).Named("TO"), R14Math.HoursLost(list.Count).Named("N")).Resolve(),
                "CC_R14_Impact_HourBrief".Translate().Resolve(), "r14hour");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var list = Changed(ctx, out int hour);
            if (list.Count == 0) return;
            try
            {
                foreach (var p in list) p.timetable.SetAssignment(hour, TimeAssignmentDefOf.Joy);
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map,
                    "CC_R14_HourSet".Translate(TextUtil.JoinAnd(list.Select(p => p.LabelShort).Take(5).ToList()).Named("WHO"), hour.Named("FROM"), ((hour + 1) % 24).Named("TO")).Resolve(),
                    new LookTargets(list), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: the hour of prayer", e);
            }
        }
    }

    /// <summary>
    /// This evening's prayers at the colony's place (the event's {PLACE}, its altar, ritual spot, gathering spot or fire): a
    /// gathering of the faith's believers at home (without Ideology everyone), led by A.
    /// </summary>
    public class DilemmaEffect_R14Prayers : DilemmaEffect_Gathering
    {
        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            if (!base.Fill(p, ctx)) return false;
            var faith = R14Events.FaithOf(ctx);
            if (faith != null) p.invited = p.invited.Where(x => Faiths.Of(x) == faith).ToList();
            else if (R14Events.FaithForm(ctx)) return false;
            if (p.invited.Count == 0) return false;
            if (p.organizer != null && !p.invited.Contains(p.organizer)) p.organizer = null;
            if (p.place != null && p.place.Spawned && p.place.Map == ctx.map)
            {
                p.spots.Remove(PlaySpot.Place);
                p.spots.Insert(0, PlaySpot.Place);
            }
            return true;
        }
    }

    /// <summary>
    /// A guest let pray at the colony's place: they rest here tonight, as they asked and the answer says (their visit kept to first
    /// light, asleep by the colony's wall from nightfall, PlayStrangers.StayTheNight), and their prayers, once over, draw the colony's
    /// wavering people a little toward the guest's faith (the game's own certainty and conversion, through Faiths.Sway): only those of
    /// another faith than the guest's whose faith already wavers, and nothing of that without Ideology's faiths.
    /// </summary>
    public class DilemmaEffect_R14GuestSway : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<Pawn> Wavering(DilemmaContext ctx)
        {
            var x = ctx?.stranger;
            if (!Faiths.On || x?.Ideo == null || ctx.map == null) return new List<Pawn>();
            return R14Events.Grown(ctx.map).Where(p => Faiths.Wavering(p) && Faiths.Of(p) != x.Ideo).ToList();
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var list = Wavering(ctx);
            if (list.Count == 0) return;
            sheet.Add(ImpactKind.People, -1, "CC_R14_Impact_GuestSway".Translate(TextUtil.JoinAnd(list.Select(p => p.LabelShort).Take(4).ToList()).Named("WHO"), ctx.stranger.Ideo.name.Named("FAITH")).Resolve(),
                "CC_R14_Impact_GuestSwayBrief".Translate().Resolve(), "r14sway");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx?.stranger;
            // The night they asked for: here for the evening's prayers, then asleep by the gate until first light.
            if (PlayOuts.On && x != null && x.Spawned && x.Map == ctx.map)
                try
                {
                    PlayStrangers.StayTheNight(x);
                    // Answered once this evening's hours for the prayers are past, they wait for the next evening: the guest stays
                    // for them (the review of the open ends: gone at first light, the prayers were held without them).
                    var prayers = PlayOuts.Collected().FirstOrDefault(p => p != null && p.IsGathering && p.state != PlayState.Done);
                    if (prayers != null)
                        PlayStrangers.StayFor(x, Mathf.RoundToInt(AnswerShiftMath.HoursUntil(GenLocalDate.HourFloat(ctx.map), prayers.hourTo, 0f) * GenDate.TicksPerHour) + prayers.durationTicks);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 14: a guest's night", e);
                }
            foreach (var p in Wavering(ctx))
                try
                {
                    string cause = "CC_R14_GuestSwayCause".Translate(x.LabelShort.Named("X")).Resolve(), note = "CC_R14_GuestSwayNote".Translate(x.LabelShort.Named("X")).Resolve();
                    // When the prayers are over this evening, while the guest is still here, not at the answer: nobody comes round to
                    // the guest's faith before the guest has prayed (the review of the open ends).
                    if (!PlayOuts.HoldSway(p, x, R14Math.GuestSway, cause, note, true)) FaithPeople.Sway(p, x, R14Math.GuestSway, cause, note);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 14: a guest's prayers", e);
                }
        }
    }

    /// <summary>
    /// The faith's empty role given (the game's own role, Precept_Role.Assign) to A, or B with <see cref="b"/>: its powers and
    /// what it asks come with it, the work it keeps them from among them. Can't be chosen once the role is held or they can't take it.
    /// </summary>
    public class DilemmaEffect_R14NameRole : DilemmaEffect
    {
        public bool b;

        public override bool ChanceEach => false;

        private Pawn Who(DilemmaContext ctx) => b ? ctx?.b : ctx?.a;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            var role = R14Events.RoleOf(ctx);
            var p = Who(ctx);
            if (role == null) return "CC_R14_RoleTaken".Translate().Resolve();
            return p == null || p.Dead || !YearFour.CanGuide(role, p) ? "CC_Y4_CantGuide".Translate(p?.LabelShort ?? "?").ToString() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var role = R14Events.RoleOf(ctx);
            var p = Who(ctx);
            if (role == null || p == null) return;
            var skills = R14Events.RoleSkills(role);
            sheet.Play("CC_R14_Impact_Role".Translate(p.LabelShort.Named("PAWN"), role.LabelCap.Named("ROLE")).Resolve(), "CC_R14_Impact_RoleBrief".Translate(p.LabelShort.Named("PAWN")).Resolve());
            if (skills.Count > 0)
                sheet.Add(ImpactKind.Skill, 0, "CC_R14_Impact_RoleSkill".Translate(p.LabelShort.Named("PAWN"), skills.OrderByDescending(s => VarietyThree.Level(p, s)).First().label.Named("SKILL"),
                    R14Events.Fitness(p, skills).Named("LEVEL")).Resolve(), null, "r14roleskill");
            var lost = R14Events.WorkLost(role, p);
            if (lost.Count > 0)
                sheet.Add(ImpactKind.People, -1, "CC_R14_Impact_RoleWork".Translate(p.LabelShort.Named("PAWN"), TextUtil.JoinAnd(lost.Select(w => w.gerundLabel).ToList()).Named("WORK")).Resolve(),
                    "CC_R14_Impact_RoleWorkBrief".Translate().Resolve(), "r14rolework");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var role = R14Events.RoleOf(ctx);
            var p = Who(ctx);
            if (role == null || p == null || !YearFour.CanGuide(role, p)) return;
            try
            {
                role.Assign(p, true);
                // Told only once the game holds them in it.
                if (!role.IsAssigned(p)) return;
                if (p.Spawned && QuietWondersFx.Scatter(p.Map, "QW_Glint", p.TrueCenter(), 2, 0.4f) == 0) FleckMaker.ThrowLightningGlow(p.TrueCenter(), p.Map, 0.5f);
                Tell.Message(NewsKind.People, Importance.Notable, ctx.map, "CC_R14_RoleNamed".Translate(p.Named("PAWN"), role.LabelCap.Named("ROLE")).Resolve(), new LookTargets(p),
                    MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: a role named", e);
            }
        }
    }

    /// <summary>
    /// A speaks for their faith to B at the table, the pull given when the talk is over (the game's own certainty and conversion,
    /// through Faiths.Sway: B may come round to A's faith in time, or not at all). Can't be chosen once they share a faith or one of them is gone.
    /// </summary>
    public class DilemmaEffect_R14Sway : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Fits(DilemmaContext ctx) => Faiths.On && ctx?.a != null && ctx.b != null && !ctx.a.Dead && !ctx.b.Dead && Faiths.Holds(ctx.a) && Faiths.Holds(ctx.b) && !Faiths.Same(ctx.a, ctx.b);

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !Fits(ctx) ? "CC_R14_SameFaith".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Fits(ctx)) return;
            float moved = FaithPeople.Expected(ctx.b, ctx.a, R14Math.QuarrelSway);
            sheet.Add(ImpactKind.People, 0, "CC_R14_Impact_Sway".Translate(ctx.b.LabelShort.Named("B"), Faiths.Of(ctx.a).name.Named("FAITH"), Mathf.RoundToInt(moved * 100f).Named("PCT")).Resolve(),
                "CC_R14_Impact_SwayBrief".Translate().Resolve(), "r14convert");
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (!Fits(ctx)) return;
            try
            {
                string cause = "CC_R14_SwayCause".Translate(ctx.a.LabelShort.Named("A")).Resolve(), note = "CC_R14_SwayNote".Translate(ctx.a.LabelShort.Named("A")).Resolve();
                // At the table this evening, when the talk is over, not at the answer: nobody comes round before sitting down (the review
                // of the open ends).
                if (!PlayOuts.HoldSway(ctx.b, ctx.a, R14Math.QuarrelSway, cause, note)) FaithPeople.Sway(ctx.b, ctx.a, R14Math.QuarrelSway, cause, note);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: speaking for a faith", e);
            }
        }
    }

    /// <summary>
    /// A's work of the day (the work the event named) handed to B for the rest of the day (AnswerShifts: the game's own work
    /// settings, both put back after). Can't be chosen once either of them can't do it, or A no longer does it.
    /// </summary>
    public class DilemmaEffect_R14HandWork : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Fits(DilemmaContext ctx, out WorkTypeDef work)
        {
            work = R14Events.WorkOf(ctx);
            var a = ctx?.a;
            var b = ctx?.b;
            return work != null && a != null && b != null && !a.Dead && !b.Dead && !b.WorkTypeIsDisabled(work) && a.workSettings != null && a.workSettings.GetPriority(work) > 0;
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !Fits(ctx, out _) ? "CC_R14_NoHandOver".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Fits(ctx, out var work)) return;
            sheet.Add(ImpactKind.People, 0, "CC_R14_Impact_HandWork".Translate(ctx.a.LabelShort.Named("A"), ctx.b.LabelShort.Named("B"), work.gerundLabel.Named("WORK")).Resolve(),
                "CC_R14_Impact_HandWorkBrief".Translate(ctx.b.LabelShort.Named("B")).Resolve(), "r14handwork");
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (!Fits(ctx, out var work) || AnswerShifts.Instance == null) return;
            try
            {
                string label = "CC_R14_HandWorkLabel".Translate(work.gerundLabel.Named("WORK")).Resolve();
                if (!AnswerShifts.Instance.HandOver(ctx.map, ctx.a, ctx.b, work, R14Math.HangoverHandDays, label)) return;
                // apart: the council's word on who does which work today, told as news; nobody meets for it.
                Tell.Message(NewsKind.People, Importance.Notable, ctx.map, "CC_R14_HandedWork".Translate(ctx.a.Named("A"), ctx.b.Named("B"), work.gerundLabel.Named("WORK")).Resolve(),
                    new LookTargets(new[] { ctx.a, ctx.b }), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: work handed over for the day", e);
            }
        }
    }

    /// <summary>
    /// A cask of drink bought from a people at peace for the feast (R14Math.Cask: two cups a head, the event's {THING}, paid at its
    /// worth and a share more in the colony's silver): their courier sets it down by the gate and takes the silver. Can't be
    /// chosen without such a people or the silver.
    /// </summary>
    public class DilemmaEffect_R14BuyDrink : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Faction People(DilemmaContext ctx) => R12GCouncil.Usable(ctx?.faction) ? ctx.faction : null;

        private static int Cups(DilemmaContext ctx) => R14Math.Cask(ctx?.map == null ? 0 : R14Events.Grown(ctx.map).Count);

        private static int Price(DilemmaContext ctx) => ctx?.thing == null ? 0 : R14Math.CaskPrice(ctx.thing.BaseMarketValue, Cups(ctx));

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (People(ctx) == null || ctx.thing == null) return "CC_R12G_NoPeople".Translate().Resolve();
            return VarietyUtil.InStores(ctx.map, ThingDefOf.Silver) < Price(ctx) ? "CC_R14_NoSilver".Translate(Price(ctx).Named("PRICE")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var f = People(ctx);
            if (f == null || ctx.thing == null) return;
            sheet.Goods(1, ctx.thing, Cups(ctx));
            sheet.Silver(-Price(ctx));
            sheet.Play("CC_R12G_Impact_Courier".Translate(f.Name.Named("PEOPLE")).Resolve(), "CC_R12G_Impact_CourierBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var f = People(ctx);
            int cups = Cups(ctx), price = Price(ctx);
            if (map == null || f == null || ctx.thing == null || VarietyUtil.InStores(map, ThingDefOf.Silver) < price) return;
            try
            {
                if (!Couriers.Exchange(map, "silver", ThingDefOf.Silver, price, Couriers.Make(ctx.thing, cups), f))
                {
                    if (!VarietyUtil.TakeFromStores(map, ThingDefOf.Silver, price)) return;
                    Couriers.Hand(ctx.thing, cups, map, R14Events.Middle(map), f);
                }
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R14_DrinkBought".Translate(cups.Named("N"), ctx.thing.label.Named("DRINK"), price.Named("PRICE"), f.Name.Named("PEOPLE")).Resolve(),
                    null, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: drink bought for the feast", e);
            }
        }
    }

    /// <summary>
    /// A drink without alcohol for the feast made at the colony's own bench (tea, coffee or juice of any mod, the first bench that
    /// makes one), as many as the cups missing, first in line. Can't be chosen when no bench of the colony's makes one.
    /// </summary>
    public class DilemmaEffect_R14SoftDrink : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static int Count(DilemmaContext ctx) => ctx?.map == null ? 0 : R14Math.BrewFor(R14Events.Grown(ctx.map).Count, R14Events.DrinksInStore(ctx.map));

        /// <summary>The times the bill is done (a batch can make more than one cup), and the cups that makes.</summary>
        private static int Batches(DilemmaContext ctx, RecipeDef recipe, out int cups)
        {
            int per = R14Events.PerBatch(recipe), batches = RR14Math.Batches(Count(ctx), per);
            cups = batches * per;
            return batches;
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !R14Events.SoftDrinkBill(ctx.map, out _, out _) ? "CC_R14_NoSoftDrink".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!R14Events.SoftDrinkBill(ctx?.map, out var bench, out var recipe)) return;
            Batches(ctx, recipe, out int cups);
            sheet.Play("CC_R14_Impact_SoftDrink".Translate(cups.Named("N"), recipe.ProducedThingDef.label.Named("DRINK"), bench.LabelShort.Named("BENCH")).Resolve(),
                "CC_R14_Impact_SoftDrinkBrief".Translate(recipe.ProducedThingDef.label.Named("DRINK")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (!R14Events.SoftDrinkBill(map, out var bench, out var recipe)) return;
            int batches = Batches(ctx, recipe, out int n);
            try
            {
                if (R12LLives.Bill(bench, recipe, batches, null) == null) return;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R14_SoftDrinkOrdered".Translate(n.Named("N"), recipe.ProducedThingDef.label.Named("DRINK"), bench.LabelShort.Named("BENCH")).Resolve(),
                    new LookTargets(bench), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: a drink for the feast", e);
            }
        }
    }

    /// <summary>
    /// A drug policy of A's own that gives no drink for pleasure: the colony's policy that already does so and is otherwise the
    /// same as theirs, else a copy of theirs with drink for pleasure turned off (named for them). A habit is still fed and a drink on
    /// a schedule stays, as the game's policy has it. Stays until the player sets another.
    /// </summary>
    public class DilemmaEffect_R14OwnPolicy : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Dry(DrugPolicy d) => d != null && !R12GEvents.DrinkEntries(d).Any();

        private static RR14Math.DrugEntry Entry(DrugPolicyEntry e) => new RR14Math.DrugEntry(e.allowedForJoy, e.allowedForAddiction, e.allowScheduled, e.daysFrequency);

        /// <summary>
        /// <paramref name="other"/> is <paramref name="theirs"/> with no drink for pleasure and nothing else changed: every other
        /// drug as theirs, every drink's habit and schedule as theirs (a policy one line off would take more than the card says).
        /// </summary>
        private static bool SameButDrink(DrugPolicy other, DrugPolicy theirs)
        {
            for (int i = 0; i < theirs.Count; i++)
            {
                var t = theirs[i];
                if (t?.drug == null) continue;
                DrugPolicyEntry o = null;
                for (int j = 0; j < other.Count && o == null; j++)
                    if (other[j]?.drug == t.drug)
                        o = other[j];
                if (o == null || !RR14Math.SameButDrink(R12GCouncil.Drink(t.drug), Entry(t), Entry(o))) return false;
            }
            return true;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (ctx.a != null && ctx.a.Dead) return "CC_St_Gone".Translate(ctx.a.LabelShort).Resolve();
            return ctx.a?.drugs?.CurrentPolicy == null || !R14Events.DrinksForPleasure(ctx.a) ? "CC_R14_NoDrinkPolicy".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.a?.drugs?.CurrentPolicy == null || ctx.a.Dead || !R14Events.DrinksForPleasure(ctx.a)) return;
            sheet.Play("CC_R14_Impact_Policy".Translate(ctx.a.LabelShort.Named("A")).Resolve(), "CC_R14_Impact_PolicyBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var a = ctx?.a;
            var current = a?.drugs?.CurrentPolicy;
            var db = Current.Game?.drugPolicyDatabase;
            if (current == null || db == null || a.Dead || !R14Events.DrinksForPleasure(a)) return;
            try
            {
                // One of the colony's own that is theirs but for drink (never one that also takes their smokeleaf or a schedule away).
                var policy = db.AllPolicies.FirstOrDefault(d => d != current && Dry(d) && SameButDrink(d, current));
                if (policy == null)
                {
                    policy = db.MakeNewDrugPolicy();
                    for (int i = 0; i < policy.Count; i++)
                    {
                        var e = policy[i];
                        for (int j = 0; j < current.Count; j++)
                        {
                            var c = current[j];
                            if (c?.drug != e?.drug) continue;
                            e.allowedForAddiction = c.allowedForAddiction;
                            e.allowedForJoy = c.allowedForJoy;
                            e.allowScheduled = c.allowScheduled;
                            e.daysFrequency = c.daysFrequency;
                            e.onlyIfMoodBelow = c.onlyIfMoodBelow;
                            e.onlyIfJoyBelow = c.onlyIfJoyBelow;
                            e.takeToInventory = c.takeToInventory;
                        }
                        if (e?.drug != null && R12GCouncil.Drink(e.drug)) e.allowedForJoy = false;
                    }
                    policy.label = "CC_R14_PolicyLabel".Translate(a.LabelShort.Named("A")).Resolve();
                }
                a.drugs.CurrentPolicy = policy;
                Tell.Message(NewsKind.People, Importance.Notable, ctx.map, "CC_R14_PolicySet".Translate(a.Named("A"), policy.label.Named("POLICY")).Resolve(), new LookTargets(a),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: a drug policy of their own", e);
            }
        }
    }

    /// <summary>
    /// Someone sent to the neighbours for days and home again (SeasonAway, kind <see cref="R14Away.AwayKey"/>): <see cref="mode"/>
    /// "harvest", A (and B with <see cref="two"/>) to the visitor's people's town to help bring in their harvest, home with grain;
    /// "hunt", A out on the land beside the colony with the neighbours' hunters, home with a share of the meat. A walk to the map's
    /// edge, a caravan of one on the game's own roads, their days there kept in the world, a caravan home. Greyed while one can't
    /// leave (down, drafted, away, one of the colony's last hands) or the place is out of reach.
    /// </summary>
    public class DilemmaEffect_R14Away : DilemmaEffect
    {
        public string mode = "harvest";
        public bool two;

        public override bool ChanceEach => false;

        private float Days => mode == "hunt" ? R14Math.HuntDays : R14Math.HarvestDays;

        private List<Pawn> Who(DilemmaContext ctx) => (two ? new[] { ctx?.a, ctx?.b } : new[] { ctx?.a }).Where(p => p != null).ToList();

        private bool Place(DilemmaContext ctx, out PlanetTile tile, out string name)
        {
            tile = PlanetTile.Invalid;
            name = null;
            var map = ctx?.map;
            if (map == null) return false;
            if (mode == "hunt")
            {
                tile = R14Events.HuntGround(map);
                name = "CC_R14_HuntGround".Translate().Resolve();
            }
            else
            {
                var town = R14Events.TownInReach(map, ctx.faction);
                if (town != null)
                {
                    tile = town.Tile;
                    name = town.Label;
                }
            }
            return tile.Valid;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || SeasonAway.OutJob == null) return null;
            if (ctx.faction == null || ctx.faction.HostileTo(Faction.OfPlayer)) return "CC_R12G_NoPeople".Translate().Resolve();
            var who = Who(ctx);
            if (who.Count < (two ? 2 : 1)) return "CC_WS_Away_Nobody".Translate().Resolve();
            foreach (var p in who)
                if (p.Dead || !PeopleEvents2.MayLeave(p, map))
                    return "CC_PEv2_CantLeave".Translate(p.Named("PAWN")).Resolve();
            if (!R14Math.CanSpareHands(R14Events.Grown(map).Count, who.Count)) return "CC_WS_Away_FewHands".Translate(who[0].Named("PAWN")).Resolve();
            if (!Place(ctx, out _, out string name)) return "CC_WS_Away_NoRoad".Translate((name ?? (ctx as HappeningContext)?.placeName ?? "").Named("PLACE")).Resolve();
            return null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var map = ctx?.map;
            if (map == null || !Place(ctx, out var tile, out string name)) return;
            int away = FarErrandMath.AwayDaysShown(SeasonAway.RoadDays(map, tile), Days);
            foreach (var p in Who(ctx))
            {
                sheet.Add(ImpactKind.People, -1, "CC_PEv2_Impact_Away".Translate(p.LabelShort, TextUtil.DaysString(away * GenDate.TicksPerDay), name).Resolve(), "CC_PEv2_Impact_AwayBrief".Translate().Resolve(), "r14away");
                sheet.Add(ImpactKind.Health, -1, "CC_PEv2_Impact_Road".Translate(p.LabelShort).Resolve(), "CC_PEv2_Impact_RoadBrief".Translate().Resolve(), "r14road");
            }
            int n = Who(ctx).Count;
            var what = mode == "hunt" ? R14Events.GameMeat(map) : DilemmaWorker_R12GNeighboursWood.Grain();
            if (what != null) sheet.Goods(1, what, mode == "hunt" ? R14Math.HuntMeat : R14Math.HarvestPay * n);
            if (ctx.faction != null) sheet.Goodwill(ctx.faction, (mode == "hunt" ? R14Math.HuntGoodwill : R14Math.HarvestGoodwill) * n);
        }

        /// <summary>
        /// What a day's work with the neighbours brings home, as they come in (R14Away.Home): their grain or the land's meat at the
        /// feet of the one home, practice in growing or shooting, and the neighbours' thanks.
        /// </summary>
        public static void Brought(Pawn p, Map home, Faction f, string mode, out ThingDef what, out int n)
        {
            bool hunt = mode == "hunt";
            what = hunt ? R14Events.GameMeat(home) : DilemmaWorker_R12GNeighboursWood.Grain();
            n = hunt ? R14Math.HuntMeat : R14Math.HarvestPay;
            if (p == null) return;
            if (what != null && p.Spawned)
            {
                foreach (var t in Couriers.Make(what, n)) GenPlace.TryPlaceThing(t, p.Position, p.Map, ThingPlaceMode.Near);
                if (QuietWondersFx.Scatter(p.Map, hunt ? "QW_Dust" : "QW_Seed", p.TrueCenter(), 2, 0.6f) == 0) FleckMaker.ThrowDustPuff(p.Position, p.Map, 0.4f);
            }
            p.skills?.Learn(hunt ? SkillDefOf.Shooting : SkillDefOf.Plants, 600f, true);
            if (f != null && !f.HostileTo(Faction.OfPlayer)) WorldSituationWorker.Goodwill(f, hunt ? R14Math.HuntGoodwill : R14Math.HarvestGoodwill, GoodwillWhy.Helped);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || Unavailable(ctx) != null || !Place(ctx, out var tile, out string name)) return;
            try
            {
                var incident = (ctx as HappeningContext)?.incident;
                foreach (var p in Who(ctx))
                    SeasonAway.Send(R14Away.AwayKey, incident, p, null, ctx.faction, tile, name, Days, map, mode);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: sent to the neighbours", e);
            }
        }
    }

    /// <summary>A round 14 season away: the word as they get there, and what they bring home (grain or meat at their feet, practice, the neighbours' thanks).</summary>
    public class R14Away : AwayKind
    {
        public const string AwayKey = "r14:away";

        public override string Key => AwayKey;

        public override void Arrived(Visit v, Map home, Faction f, string place)
        {
            string mode = SeasonAway.ExtraOf(v) ?? "harvest";
            Tell.Message(NewsKind.World, Importance.Notable, home, ("CC_R14_AwayThere_" + mode).Translate(v.x.Named("PAWN"), place.Named("PLACE"), (f?.Name ?? "?").Named("FACTION")).Resolve(),
                LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        public override void Home(Visit v, Map home, Faction f, bool served)
        {
            var p = v.x;
            string mode = SeasonAway.ExtraOf(v) ?? "harvest";
            ThingDef what = null;
            int n = 0;
            if (served) DilemmaEffect_R14Away.Brought(p, home, f, mode, out what, out n);
            Tell.Message(NewsKind.World, Importance.Notable, home,
                (served ? "CC_R14_AwayHome_" + mode : "CC_R14_AwayHomeEarly").Translate(p.Named("PAWN"), SeasonAway.PlaceOf(v).Named("PLACE"), (f?.Name ?? "?").Named("FACTION"), n.Named("N"),
                    (what?.label ?? "").Named("WHAT")).Resolve(),
                p.Spawned ? new LookTargets(p) : LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
        }
    }

    /// <summary>
    /// Seed grain lent to the visitor's people (R14Math.Loan of the colony's most plentiful raw plant food, the event's {THING}):
    /// carried out to the visitor now, and a third more brought back by their courier some ten days on, the letter when they set
    /// it down. Can't be chosen without goods coming and going on the map (nobody would bring it back), their people, or the food.
    /// </summary>
    public class DilemmaEffect_R14Loan : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Faction People(DilemmaContext ctx) => R12GCouncil.Usable(ctx?.faction) ? ctx.faction : null;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (!Couriers.On) return "CC_R14_NoCouriers".Translate().Resolve();
            if (People(ctx) == null) return "CC_R12G_NoPeople".Translate().Resolve();
            return ctx.thing == null || VarietyUtil.InStores(ctx.map, ctx.thing) < R14Math.Loan ? "CC_R14_NoFoodToLend".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var f = People(ctx);
            if (f == null || ctx.thing == null) return;
            sheet.Goods(-1, ctx.thing, R14Math.Loan);
            sheet.Add(ImpactKind.Goods, 1, "CC_R14_Impact_LoanBack".Translate(R14Math.LoanBack(R14Math.Loan).Named("N"), ctx.thing.label.Named("WHAT"), f.Name.Named("PEOPLE"),
                Mathf.RoundToInt(R14Math.LoanDays).Named("DAYS")).Resolve(), "CC_R14_Impact_LoanBackBrief".Translate().Resolve(), "r14loan");
            sheet.Goodwill(f, R14Math.LoanGoodwill);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var f = People(ctx);
            var def = ctx?.thing;
            if (map == null || f == null || def == null || !Couriers.On || VarietyUtil.InStores(map, def) < R14Math.Loan) return;
            try
            {
                int back = R14Math.LoanBack(R14Math.Loan);
                // What comes back first, so nothing is lent that no one would bring back.
                if (!Couriers.DeliverTrip(map, Couriers.Make(def, back), f, R14Events.Middle(map), null, null, out var trip) || trip == null) return;
                trip.due = Math.Max(trip.due, Find.TickManager.TicksGame + Mathf.RoundToInt(R14Math.LoanDays * GenDate.TicksPerDay));
                trip.giveUp = trip.due + CourierMath.GiveUpTicks;
                var title = "CC_R14_LoanBackTitle".Translate(f.Name.Named("FACTION")).Resolve();
                var text = "CC_R14_LoanBackText".Translate(f.Name.Named("FACTION"), back.Named("N"), def.label.Named("WHAT"), R14Math.Loan.Named("LENT")).Resolve();
                Couriers.TellWhenThere(trip, ctx as HappeningContext, new List<string> { title }, new List<string> { text }, new List<string>(), LetterDefOf.PositiveEvent);
                if (!Couriers.TakeFor(ctx, null, def, R14Math.Loan)) VarietyUtil.TakeFromStores(map, def, R14Math.Loan);
                WorldSituationWorker.Goodwill(f, R14Math.LoanGoodwill, GoodwillWhy.ForEffects);
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R14_Lent".Translate(R14Math.Loan.Named("LENT"), def.label.Named("WHAT"), f.Name.Named("PEOPLE")).Resolve(), null,
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: seed grain lent", e);
            }
        }
    }

    /// <summary>
    /// The neighbours' woodcutters fell trees near the colony (DilemmaEffect_Felled: outside the home ground and its zones, the
    /// visitors with the axes, the logs by the stumps for the colony), as far out as the event counted the trees, their visit kept
    /// for as long as the felling may take. Can't be chosen while someone at home holds felling wrong,
    /// or once the woodcutters have gone on (with nobody of theirs to swing the axes, the felling would fall to nobody there).
    /// </summary>
    public class DilemmaEffect_R14Fell : DilemmaEffect_Felled
    {
        public DilemmaEffect_R14Fell()
        {
            // As far out as the event counted the trees (R14Events.TreesNear), not the felling's own twenty-four cells (the review of
            // the open ends).
            radius = R14Math.TreesReach;
        }

        public override void Apply(DilemmaContext ctx)
        {
            base.Apply(ctx);
            // Their visit lasts as long as the felling may (OnMapTimed's own time for it), so they don't go home with the work half
            // done (the review of the open ends: their visit wasn't stretched for it).
            var x = ctx?.stranger;
            if (ctx?.map != null && Couriers.InPerson(x, ctx.map))
                try
                {
                    PlayStrangers.StayFor(x, OnMapMath.FellingTicks);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 14: the woodcutters' stay", e);
                }
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return null;
            if (R14Events.FellingWrong(map)) return "CC_R14_FellingWrong".Translate().Resolve();
            if (Couriers.InPerson(ctx.stranger, map)) return null;
            return ctx.stranger != null ? "CC_Stranger_Gone".Translate(ctx.stranger.LabelShort).Resolve() : "CC_Play_Why_VisitorGone".Translate().Resolve();
        }
    }

    /// <summary>
    /// Logs sold from the woodpile to the visitor's people at their worth (R14Math.SoldLogs): carried out to the visitor (or fetched
    /// by their courier), the silver set down by them. Can't be chosen with too little wood or no people to take it.
    /// </summary>
    public class DilemmaEffect_R14SellLogs : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static int Price => R14Math.LogPrice(ThingDefOf.WoodLog.BaseMarketValue, R14Math.SoldLogs);

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (!R12GCouncil.Usable(ctx.faction)) return "CC_R12G_NoPeople".Translate().Resolve();
            return VarietyUtil.InStores(ctx.map, ThingDefOf.WoodLog) < R14Math.SoldLogs ? "CC_R14_FewLogs".Translate(R14Math.SoldLogs.Named("N")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null || !R12GCouncil.Usable(ctx.faction)) return;
            sheet.Goods(-1, ThingDefOf.WoodLog, R14Math.SoldLogs);
            sheet.Silver(Price);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || !R12GCouncil.Usable(ctx.faction) || VarietyUtil.InStores(map, ThingDefOf.WoodLog) < R14Math.SoldLogs) return;
            try
            {
                if (!Couriers.TakeFor(ctx, "wood", ThingDefOf.WoodLog, R14Math.SoldLogs) && !VarietyUtil.TakeFromStores(map, ThingDefOf.WoodLog, R14Math.SoldLogs)) return;
                var x = ctx.stranger != null && ctx.stranger.Spawned && ctx.stranger.Map == map ? ctx.stranger : null;
                Couriers.PaySilver(map, x?.Position ?? R14Events.Middle(map), Price, ctx.faction, x);
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R14_LogsSold".Translate(R14Math.SoldLogs.Named("N"), Price.Named("PRICE"), ctx.faction.Name.Named("PEOPLE")).Resolve(), null,
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 14: logs sold", e);
            }
        }
    }
}
