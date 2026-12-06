using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    [DefOf]
    public static class NightDefOf
    {
        public static JobDef Rimfolk_NightLay;
        public static JobDef Rimfolk_NightPack;

        static NightDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(NightDefOf));
        }
    }

    /// <summary>One sleeper's bed for the night: what it is, where it goes, and the thing once it's laid out or rented.</summary>
    public class NightBed : IExposable
    {
        public Pawn sleeper, partner;
        public NightForm form;
        public ThingDef def, stuff;
        public IntVec3 cell = IntVec3.Invalid;
        public Rot4 rot = Rot4.South;
        /// <summary>The bed laid out (their own), or the colony's guest bed rented (once paid for).</summary>
        public Thing thing;
        /// <summary>A rented bed: the colony's guest bed, and its fee (paid at the bed).</summary>
        public Thing guestBed;
        public int fee;
        public bool paid;

        public bool Has(Pawn p) => p != null && (sleeper == p || partner == p);

        public void ExposeData()
        {
            Scribe_References.Look(ref sleeper, "sleeper");
            Scribe_References.Look(ref partner, "partner");
            Scribe_Values.Look(ref form, "form");
            Scribe_Defs.Look(ref def, "def");
            Scribe_Defs.Look(ref stuff, "stuff");
            Scribe_Values.Look(ref cell, "cell", IntVec3.Invalid);
            Scribe_Values.Look(ref rot, "rot", Rot4.South);
            Scribe_References.Look(ref thing, "thing");
            Scribe_References.Look(ref guestBed, "guestBed");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref paid, "paid");
        }
    }

    /// <summary>A group's night: their beds, their small fire and who keeps watch by it, laid out at dusk and packed at first light.</summary>
    public class NpcNight : IExposable
    {
        /// <summary>The group (NpcMind.GroupKey: its lord's id).</summary>
        public int group;
        public int planned, seen;
        public bool packing;
        public List<NightBed> beds = new List<NightBed>();
        public Thing fire;
        public IntVec3 fireCell = IntVec3.Invalid;
        /// <summary>Who keeps watch by the fire in turns, guards first.</summary>
        public List<Pawn> watch = new List<Pawn>();

        public NightBed BedOf(Pawn p) => p == null ? null : beds.FirstOrDefault(b => b != null && b.Has(p));

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                beds.RemoveAll(b => b == null || b.sleeper == null || b.sleeper.Destroyed);
                watch.RemoveAll(p => p == null || p.Destroyed);
            }
            Scribe_Values.Look(ref group, "group");
            Scribe_Values.Look(ref planned, "planned");
            Scribe_Values.Look(ref seen, "seen");
            Scribe_Values.Look(ref packing, "packing");
            Scribe_Collections.Look(ref beds, "beds", LookMode.Deep);
            Scribe_References.Look(ref fire, "fire");
            Scribe_Values.Look(ref fireCell, "fireCell", IntVec3.Invalid);
            Scribe_Collections.Look(ref watch, "watch", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                beds ??= new List<NightBed>();
                watch ??= new List<Pawn>();
                beds.RemoveAll(b => b == null || b.sleeper == null);
                watch.RemoveAll(p => p == null);
            }
        }
    }

    /// <summary>
    /// The nights of the people staying on the map who sleep out (NPC mind 3, point 13, the player's go, 6 December 2026:
    /// "Nights by their means"): the game's visitors and caravans, Rimfolk's visits camped out of doors and parties waiting at
    /// the gate. At dusk, when they stay the night, each gets a bed by their people's means (NpcNightMath.FormFor): a free
    /// guest bed of the colony's rented for silver where it has Hospitality's (walked to, the fee set down beside it, claimed
    /// as the game claims a bed), else what their people carry laid out near their spot: furs for a tribe, a bedroll, a double
    /// one for two who sleep together, Alpha Memes' stone-framed ones for a medieval people, VFE Classical's tent for a
    /// medieval caravan or a titled one (each by name, the game's bedroll in its place when the mod is off). A small fire of
    /// theirs is built in the middle when two grown-ups or more sleep out, and one of them keeps watch by it in turns, guards
    /// first (NpcRhythmMath.OnWatch). They lie down in their own bed at night, not on the ground. At first light they pack it
    /// all up again (each their own bed, the fire put out, its ash left), a rented bed given back; whatever is still out by
    /// one in the afternoon, or when they set off, goes with them. Nothing is left behind. Once an hour, in the people's
    /// pass (NpcMind.Hour); the jobs come in their idle hours (IdleHours.JobFor).
    /// </summary>
    public static class NpcNights
    {
        public static bool On => IdleHours.On;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        // ---------------- Whose ----------------

        /// <summary>Groups whose nights these are: the game's visitors and caravans, Rimfolk's visits out of doors, parties at the gate.</summary>
        public static bool Covered(IdleGroup g, Lord lord) =>
            g == IdleGroup.GameVisit || g == IdleGroup.Caravan || g == IdleGroup.Waiting || g == IdleGroup.RimfolkVisit && lord?.LordJob is LordJob_RimfolkVisit j && !j.indoors;

        public static NpcNight NightOf(Pawn p)
        {
            var book = NpcMindBook.Instance;
            var lord = p?.GetLord();
            if (book == null || lord == null || book.nights.Count == 0) return null;
            int key = lord.loadID;
            foreach (var n in book.nights)
                if (n != null && n.group == key)
                    return n;
            return null;
        }

        /// <summary>Their bed for the night, laid out or rented, while it stands on their map.</summary>
        public static Building_Bed BedOf(Pawn p)
        {
            var b = NightOf(p)?.BedOf(p);
            return b?.thing is Building_Bed bed && bed.Spawned && bed.Map == p.Map ? bed : null;
        }

        /// <summary>Their group's own fire for the night, while it stands.</summary>
        public static Thing FireOf(Pawn p)
        {
            var f = NightOf(p)?.fire;
            return f != null && f.Spawned && f.Map == p?.Map ? f : null;
        }

        private static int DayOf(Map map) => GenLocalDate.Year(map) * GenDate.DaysPerYear + GenLocalDate.DayOfYear(map);

        /// <summary>Their turn at the night's watch by their group's fire (NpcRhythmMath.OnWatch), while it burns.</summary>
        public static bool OnFireWatch(Pawn p)
        {
            var n = NightOf(p);
            if (n == null || n.packing || n.fire == null || !n.fire.Spawned || p.Map == null) return false;
            var order = n.watch.Where(x => x != null && x.Spawned && !x.Dead && !x.Downed).ToList();
            return NpcRhythmMath.OnWatch(order.IndexOf(p), order.Count, GenLocalDate.HourOfDay(p.Map), DayOf(p.Map));
        }

        /// <summary>A caravan's guard on watch now by the day's turns (NpcNightMath.GuardOnDuty); off watch they do as the others do.</summary>
        public static bool GuardOnDuty(Pawn p, Lord lord)
        {
            if (p?.Map == null || lord == null) return true;
            try
            {
                var guards = lord.ownedPawns.Where(x => x != null && x.Spawned && !x.Dead && !x.Downed && x.GetTraderCaravanRole() == TraderCaravanRole.Guard)
                    .OrderBy(x => x.thingIDNumber).ToList();
                return NpcNightMath.GuardOnDuty(guards.IndexOf(p), guards.Count, GenLocalDate.HourOfDay(p.Map), DayOf(p.Map));
            }
            catch
            {
                return true;
            }
        }

        // ---------------- The hour ----------------

        /// <summary>
        /// Once an hour, for each group on the map (NpcMind.Hour: its lord and the people of it not setting off): at dusk a
        /// group staying the night gets its night planned; at first light it packs up; by one in the afternoon what's left is
        /// put away. A group gone or setting off takes everything of its night with it.
        /// </summary>
        internal static void Hour(NpcMindBook book, IEnumerable<(int key, Lord lord, List<Pawn> people)> groups, int now)
        {
            if (book == null) return;
            if (!On)
            {
                foreach (var n in book.nights.ToList()) Clear(book, n);
                return;
            }
            foreach (var (key, lord, people) in groups)
            {
                try
                {
                    var night = book.nights.FirstOrDefault(n => n != null && n.group == key);
                    var first = people.FirstOrDefault(x => x != null && x.Spawned);
                    if (first == null || lord == null) continue;
                    var map = first.Map;
                    var g = IdleHours.GroupOf(first, lord);
                    // Not at their spot any more (gathering to go, carrying off their wounded): their night goes with them.
                    if (!Covered(g, lord) || !IdleHours.AtStay(first, lord, g)) continue;
                    int hour = GenLocalDate.HourOfDay(map);
                    if (night == null)
                    {
                        if (!NpcNightMath.LayHour(hour) || MapFacts.DangerOf(map) != StoryDanger.None) continue;
                        int left = NpcMind.StayLeft(lord, people, now);
                        if (!NpcNightMath.Overnight(left, hour, GenLocalDate.DayTick(map) % GenDate.TicksPerHour)) continue;
                        night = Plan(book, key, lord, g, people, map, now);
                        if (night != null) night.seen = now;
                        continue;
                    }
                    night.seen = now;
                    // Someone of theirs gone (left the map, joined the colony, died): their bed goes too.
                    foreach (var b in night.beds.Where(b => b.sleeper == null || !b.sleeper.Spawned || b.sleeper.Map != map || b.sleeper.GetLord() != lord).ToList())
                    {
                        Remove(b);
                        night.beds.Remove(b);
                    }
                    if (!night.packing && NpcNightMath.PackHour(hour) && now - night.planned >= 4 * GenDate.TicksPerHour)
                    {
                        night.packing = true;
                        // A rented bed is given back as they get up.
                        foreach (var b in night.beds.Where(b => b.form == NightForm.GuestBed)) GiveBack(b);
                    }
                    if (night.packing && (hour >= NpcNightMath.ClearFrom || !night.beds.Any(b => Standing(b.thing) && NpcNightMath.Laid(b.form)) && !Standing(night.fire)))
                        Clear(book, night);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("visitors' nights", e);
                }
            }
            // A group no longer on the map, or setting off: everything of its night goes with it.
            foreach (var n in book.nights.Where(n => n == null || n.seen != now).ToList()) Clear(book, n);
            while (book.nights.Count > NpcNightMath.MaxNights) Clear(book, book.nights[0]);
        }

        private static bool Standing(Thing t) => t != null && t.Spawned && !t.Destroyed;

        /// <summary>Everything of a night put away (beds rolled up and taken, the fire put out, a rented bed given back) and the night dropped.</summary>
        private static void Clear(NpcMindBook book, NpcNight n)
        {
            if (n != null)
            {
                foreach (var b in n.beds) Remove(b);
                PutOut(n);
            }
            book.nights.Remove(n);
        }

        private static void Remove(NightBed b)
        {
            if (b == null) return;
            try
            {
                if (b.form == NightForm.GuestBed) GiveBack(b);
                else if (Standing(b.thing) && b.thing.Faction == b.sleeper?.Faction) b.thing.Destroy(DestroyMode.Vanish);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: a bed put away", e);
            }
            b.thing = null;
        }

        private static void PutOut(NpcNight n)
        {
            if (!Standing(n.fire)) return;
            try
            {
                var map = n.fire.Map;
                var cell = n.fire.Position;
                n.fire.Destroy(DestroyMode.Vanish);
                FilthMaker.TryMakeFilth(cell, map, ThingDefOf.Filth_Ash, 2);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: the fire put out", e);
            }
            n.fire = null;
        }

        private static void GiveBack(NightBed b)
        {
            try
            {
                foreach (var p in new[] { b.sleeper, b.partner })
                    if (p?.ownership != null && b.guestBed != null && p.ownership.OwnedBed == b.guestBed)
                        p.ownership.UnclaimBed();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: a rented bed given back", e);
            }
            b.thing = null;
        }

        // ---------------- The plan for the night ----------------

        /// <summary>
        /// Their night planned at dusk: who sleeps where and on what, by their means (NpcNightMath.FormFor); where their
        /// fire goes, and the watch's order. Nothing is laid out yet: they do it themselves.
        /// </summary>
        private static NpcNight Plan(NpcMindBook book, int key, Lord lord, IdleGroup g, List<Pawn> people, Map map, int now)
        {
            int age = IdleHoursMath.TheirAge((int)Peoples.TechOf(lord.faction, TechLevel.Undefined));
            // The trader stays up for the trade; the caravan's goods and beasts don't sleep in beds.
            var sleepers = people.Where(p => p != null && p.Spawned && p.RaceProps.Humanlike && !p.DevelopmentalStage.Baby()
                                              && !(p.trader?.traderKind != null || p.kindDef != null && p.kindDef.trader)
                                              && (g != IdleGroup.Caravan || p.GetTraderCaravanRole() != TraderCaravanRole.Chattel))
                .OrderBy(p => p.DevelopmentalStage.Juvenile() ? 1 : 0).ThenBy(p => p.thingIDNumber).Take(NpcNightMath.MaxBeds).ToList();
            if (sleepers.Count == 0) return null;
            var center = Center(people, map);
            if (!center.IsValid) return null;
            var night = new NpcNight { group = key, planned = now };
            bool means = g == IdleGroup.Caravan && lord.ownedPawns.Any(x => x != null && x.RaceProps.Animal && x.GetTraderCaravanRole() == TraderCaravanRole.Carrier)
                         || people.Any(p => p.royalty?.MostSeniorTitle != null);
            bool tentOn = DefDatabase<ThingDef>.GetNamedSilentFail("VFEC_Tent") != null;
            bool stoneOn = DefDatabase<ThingDef>.GetNamedSilentFail("AM_StoneBedroll") != null;
            var trader = lord.ownedPawns.FirstOrDefault(x => x != null && !x.Dead && (x.trader?.traderKind != null || x.kindDef != null && x.kindDef.trader));
            var guestBeds = RentableBeds(map, people, book);
            var taken = new HashSet<IntVec3>();
            bool ownFire = g == IdleGroup.RimfolkVisit && VisitorCamp.FireOf(people[0]) != null;
            int grownOut = 0;
            foreach (var p in sleepers)
            {
                if (night.BedOf(p) != null) continue;
                var partner = PartnerOf(p, sleepers, night);
                var f = new NightFacts
                {
                    age = age, child = p.DevelopmentalStage.Juvenile(), couple = partner != null, means = means, tentOn = tentOn, stoneOn = stoneOn
                };
                var bed = new NightBed { sleeper = p, partner = partner };
                // A free guest bed of the colony's for the fee, when they (or their trader for them) can pay it.
                if (guestBeds.Count > 0 && !f.child)
                {
                    var gb = guestBeds.OrderBy(b => b.Position.DistanceToSquared(p.Position)).FirstOrDefault(b => p.CanReach(b, PathEndMode.OnCell, Danger.Some));
                    int fee = gb == null ? 0 : NpcNightMath.Fee(FeeOf(gb));
                    if (gb != null && Purse(p, trader, fee, lord))
                    {
                        f.rent = true;
                        f.couple = false;
                        bed.partner = null;
                        bed.guestBed = gb;
                        bed.fee = fee;
                        guestBeds.Remove(gb);
                    }
                }
                bed.form = NpcNightMath.FormFor(f);
                if (bed.form != NightForm.GuestBed)
                {
                    if (!Shaped(bed, f.age)) continue;
                    grownOut += (f.child ? 0 : 1) + (bed.partner != null ? 1 : 0);
                }
                night.beds.Add(bed);
            }
            if (night.beds.Count == 0) return null;
            if (NpcNightMath.FireFor(grownOut, age, ownFire)) night.fireCell = FireCell(map, center, taken, people[0]);
            var fireAt = night.fireCell.IsValid ? night.fireCell : center;
            foreach (var b in night.beds.Where(b => b.form != NightForm.GuestBed).ToList())
            {
                b.cell = BedCell(map, fireAt, b.def, taken, b.sleeper, out b.rot);
                if (!b.cell.IsValid) night.beds.Remove(b);
            }
            if (night.beds.Count == 0) return null;
            // The watch by the fire: guards first, then the other grown-ups sleeping out, never the trader.
            if (night.fireCell.IsValid)
                night.watch = people.Where(p => p.RaceProps.Humanlike && !p.DevelopmentalStage.Juvenile() && p.Spawned && !(p.trader?.traderKind != null)
                                                && (g != IdleGroup.Caravan || p.GetTraderCaravanRole() != TraderCaravanRole.Chattel)
                                                && (g != IdleGroup.Caravan || p.GetTraderCaravanRole() == TraderCaravanRole.Guard || night.BedOf(p) != null))
                    .OrderBy(p => g == IdleGroup.Caravan && p.GetTraderCaravanRole() == TraderCaravanRole.Guard ? 0 : 1).ThenBy(p => p.thingIDNumber).ToList();
            book.nights.Add(night);
            return night;
        }

        /// <summary>The middle of their spot: where their duty keeps them, else where they stand together.</summary>
        private static IntVec3 Center(List<Pawn> people, Map map)
        {
            foreach (var p in people)
            {
                var f = p?.mindState?.duty?.focus ?? LocalTargetInfo.Invalid;
                if (f.IsValid && f.Cell.InBounds(map)) return f.Cell;
            }
            var here = people.Where(p => p != null && p.Spawned).ToList();
            if (here.Count == 0) return IntVec3.Invalid;
            return new IntVec3((int)here.Average(p => p.Position.x), 0, (int)here.Average(p => p.Position.z));
        }

        /// <summary>Their partner of the same group, sleeping out with them, not already given a bed.</summary>
        private static Pawn PartnerOf(Pawn p, List<Pawn> sleepers, NpcNight night)
        {
            if (p.DevelopmentalStage.Juvenile()) return null;
            try
            {
                var o = LovePartnerRelationUtility.ExistingMostLikedLovePartner(p, false);
                return o != null && o != p && sleepers.Contains(o) && !o.DevelopmentalStage.Juvenile() && night.BedOf(o) == null ? o : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>What it's made of and its def, by name (the game's own in place of a mod's that isn't there). False when the game has none.</summary>
        private static bool Shaped(NightBed b, int age)
        {
            var form = b.form;
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(NpcNightMath.DefName(form) ?? "");
            if (def == null)
            {
                form = NpcNightMath.Fallback(form);
                def = DefDatabase<ThingDef>.GetNamedSilentFail(NpcNightMath.DefName(form) ?? "");
            }
            if (def == null || def.size.x > 2 || def.size.z > 2) return false;
            b.form = form;
            b.def = def;
            if (!NpcNightMath.Shared(form)) b.partner = null;
            if (!def.MadeFromStuff) return true;
            foreach (var name in NpcNightMath.StuffFor(form, age))
            {
                var s = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (s?.stuffProps != null && s.stuffProps.CanMake(def))
                {
                    b.stuff = s;
                    return true;
                }
            }
            b.stuff = GenStuff.DefaultStuffFor(def);
            return b.stuff != null;
        }

        /// <summary>A place for their fire near the middle of their spot: open ground, nothing on it, room round it.</summary>
        private static IntVec3 FireCell(Map map, IntVec3 center, HashSet<IntVec3> taken, Pawn p)
        {
            foreach (var c in GenRadial.RadialCellsAround(center, 4f, true))
            {
                if (!Fits(map, c, Rot4.North, IntVec2.One, taken, p, 1)) continue;
                foreach (var x in GenAdj.OccupiedRect(c, Rot4.North, IntVec2.One).ExpandedBy(2)) taken.Add(x);
                return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>A place for a bed round their fire (or the middle of their spot), with a cell's room round it so nobody is walled in.</summary>
        private static IntVec3 BedCell(Map map, IntVec3 around, ThingDef def, HashSet<IntVec3> taken, Pawn p, out Rot4 rot)
        {
            rot = Rot4.South;
            int looked = 0;
            foreach (var c in GenRadial.RadialCellsAround(around, NpcNightMath.BedRadius, true))
            {
                if (++looked > 320) break;
                if (c.DistanceTo(around) < 2f) continue;
                // Their head toward the fire, as people lie round one.
                var toward = Rot4.FromAngleFlat((around - c).AngleFlat);
                foreach (var r in new[] { toward, toward.Rotated(RotationDirection.Clockwise), toward.Rotated(RotationDirection.Counterclockwise), toward.Opposite })
                {
                    if (!Fits(map, c, r, def.size, taken, p, 1)) continue;
                    foreach (var x in GenAdj.OccupiedRect(c, r, def.size).ExpandedBy(1)) taken.Add(x);
                    rot = r;
                    return c;
                }
            }
            return IntVec3.Invalid;
        }

        /// <summary>
        /// The ground takes it: out of doors and on their side of things (never in the colony's rooms or on its fields,
        /// VisitorWork.OutsideOk), standable and dry, bare of buildings, things and trees, outside every zone and kept room,
        /// not where another of their beds goes, and within their reach.
        /// </summary>
        private static bool Fits(Map map, IntVec3 c, Rot4 rot, IntVec2 size, HashSet<IntVec3> taken, Pawn p, int margin)
        {
            foreach (var x in GenAdj.OccupiedRect(c, rot, size))
            {
                if (!x.InBounds(map) || taken.Contains(x) || !VisitorWork.OutsideOk(x, map) || x.Roofed(map)) return false;
                var terrain = x.GetTerrain(map);
                if (terrain == null || terrain.IsWater || terrain.passability != Traversability.Standable) return false;
                if (x.GetEdifice(map) != null || x.GetFirstItem(map) != null || x.GetFirstBuilding(map) != null || map.zoneManager.ZoneAt(x) != null) return false;
                var plant = x.GetPlant(map);
                if (plant != null && (plant.def.plant?.IsTree ?? false)) return false;
                if (x.ContainsStaticFire(map) || KeepOut.KeptFrom(p, x)) return false;
                if (map.areaManager.Home != null && map.areaManager.Home[x] && x.GetRoom(map) is Room room && !room.PsychologicallyOutdoors) return false;
            }
            foreach (var x in GenAdj.OccupiedRect(c, rot, size).ExpandedBy(margin))
                if (x.InBounds(map) && x.GetDoor(map) != null) return false;
            return p.CanReach(c, PathEndMode.Touch, Danger.Some);
        }

        // ---------------- Rent ----------------

        /// <summary>The colony's free guest beds (Hospitality's) these people may rent, none already promised to another group tonight.</summary>
        private static List<Building_Bed> RentableBeds(Map map, List<Pawn> people, NpcMindBook book)
        {
            var list = new List<Building_Bed>();
            if (!ModsConfig.IsActive(Guests.Mod)) return list;
            try
            {
                var promised = new HashSet<Thing>(book.nights.SelectMany(n => n.beds).Where(b => b?.guestBed != null).Select(b => b.guestBed));
                foreach (var b in VisitorBeds.Free(map, people))
                    if (!promised.Contains(b) && b.OwnersForReading.Count == 0 && b.SleepingSlotsCount >= 1)
                        list.Add(b);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: the guest beds", e);
            }
            return list;
        }

        private static bool feeLooked;
        private static FieldInfo feeField;
        private static PropertyInfo feeProp;

        /// <summary>The fee the player set on a guest bed (Hospitality's own, read by name), or -1 when it can't be read.</summary>
        public static int FeeOf(Building_Bed bed)
        {
            if (!feeLooked)
            {
                feeLooked = true;
                try
                {
                    var t = AccessTools.TypeByName("Hospitality.Building_GuestBed");
                    if (t != null)
                    {
                        feeProp = AccessTools.Property(t, "RentalFee");
                        if (feeProp != null && feeProp.PropertyType != typeof(int)) feeProp = null;
                        feeField = feeProp == null ? AccessTools.Field(t, "rentalFee") : null;
                        if (feeField != null && feeField.FieldType != typeof(int)) feeField = null;
                    }
                }
                catch
                {
                    feeProp = null;
                    feeField = null;
                }
            }
            try
            {
                if (feeProp != null && feeProp.DeclaringType.IsInstanceOfType(bed)) return (int)feeProp.GetValue(bed);
                if (feeField != null && feeField.DeclaringType.IsInstanceOfType(bed)) return (int)feeField.GetValue(bed);
            }
            catch
            {
                // Hospitality's record isn't the one Rimfolk knows: a fair price then.
            }
            return -1;
        }

        /// <summary>
        /// The fee in their purse: their own silver, else their trader's (a caravan's beds are the trade's cost, never while
        /// the colony is trading with them). A free bed costs nothing.
        /// </summary>
        private static bool Purse(Pawn p, Pawn trader, int fee, Lord lord)
        {
            if (fee <= 0) return true;
            if (RimMarketStall.SilverIn(p) >= fee) return true;
            if (trader == null || trader == p || trader.inventory == null || Outsiders.TradingNow(trader) || TradeSession.Active && TradeSession.trader == trader) return false;
            if (RimMarketStall.SilverIn(trader) < fee * 2) return false;
            trader.inventory.RemoveCount(ThingDefOf.Silver, fee);
            VisitorTrade.GivePurse(p, fee);
            return true;
        }

        // ---------------- Their jobs ----------------

        /// <summary>
        /// Something of their night to do now, in their idle hour: at dusk their bed laid out (a rented one walked to and
        /// paid for), the fire built by the first of the watch; at first light their bed packed and the fire put out. Null
        /// when there's nothing.
        /// </summary>
        public static Job JobFor(Pawn p)
        {
            if (!On || p?.Map == null) return null;
            try
            {
                var n = NightOf(p);
                if (n == null) return null;
                var map = p.Map;
                int hour = GenLocalDate.HourOfDay(map);
                if (!n.packing)
                {
                    if (!NpcNightMath.NightHour(hour)) return null;
                    var b = n.BedOf(p);
                    // The sleeper lays out their own; for two, the other when the first can't now.
                    if (b != null && b.thing == null && (b.sleeper == p || Unable(b.sleeper)) && !Someone(map, NightDefOf.Rimfolk_NightLay, b))
                    {
                        if (b.form == NightForm.GuestBed)
                        {
                            if (Standing(b.guestBed) && p.CanReach(b.guestBed, PathEndMode.Touch, Danger.Some))
                                return Make(NightDefOf.Rimfolk_NightLay, b.guestBed, 2);
                        }
                        else if (b.cell.IsValid && p.CanReach(b.cell, PathEndMode.Touch, Danger.Some))
                            return Make(NightDefOf.Rimfolk_NightLay, b.cell, 0);
                    }
                    // The fire built by one of the watch, whoever is free first.
                    if (n.fireCell.IsValid && !Standing(n.fire) && !p.DevelopmentalStage.Juvenile() && n.watch.Contains(p)
                        && !Someone(map, NightDefOf.Rimfolk_NightLay, n.fireCell) && p.CanReach(n.fireCell, PathEndMode.Touch, Danger.Some))
                        return Make(NightDefOf.Rimfolk_NightLay, n.fireCell, 1);
                    return null;
                }
                var mine = n.beds.FirstOrDefault(b => b.Has(p) && NpcNightMath.Laid(b.form) && Standing(b.thing) && b.thing.Faction == p.Faction);
                if (mine != null && !Someone(map, NightDefOf.Rimfolk_NightPack, mine.thing))
                    return Make(NightDefOf.Rimfolk_NightPack, mine.thing, 0);
                if (Standing(n.fire) && !p.DevelopmentalStage.Juvenile() && !Someone(map, NightDefOf.Rimfolk_NightPack, n.fire))
                    return Make(NightDefOf.Rimfolk_NightPack, n.fire, 1);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: their job", e);
            }
            return null;
        }

        /// <summary>The job, its form in its count: a bed (0), the fire (1), a rented bed (2).</summary>
        private static Job Make(JobDef def, LocalTargetInfo at, int form)
        {
            var job = JobMaker.MakeJob(def, at);
            job.count = form;
            job.locomotionUrgency = LocomotionUrgency.Walk;
            return job;
        }

        /// <summary>How long laying out or packing takes this time (NpcNightMath.LayTicks, PackTicks), by what it is.</summary>
        public static int TicksFor(Pawn p, Job job)
        {
            bool fire = job.count == 1;
            var n = NightOf(p);
            var form = job.count == 2 ? NightForm.GuestBed
                : job.def == NightDefOf.Rimfolk_NightPack ? n?.beds.FirstOrDefault(b => b.thing == job.targetA.Thing)?.form ?? NightForm.Bedroll
                : n?.BedOf(p)?.form ?? NightForm.Bedroll;
            var (lo, hi) = job.def == NightDefOf.Rimfolk_NightPack ? NpcNightMath.PackTicks(form, fire) : NpcNightMath.LayTicks(form, fire);
            return Rand.RangeInclusive(lo, hi);
        }

        /// <summary>The one they share a bed with can't lay it out now: away, asleep or down.</summary>
        private static bool Unable(Pawn p) => p == null || !p.Spawned || p.Downed || !p.Awake();

        /// <summary>Someone of the map is at this already: the same bed laid out or packed, the same fire.</summary>
        private static bool Someone(Map map, JobDef def, object what)
        {
            foreach (var o in map.mapPawns.AllPawnsSpawned)
            {
                var j = o.CurJob;
                if (j == null || j.def != def) continue;
                if (what is IntVec3 c && j.count == 1 && j.targetA.Cell == c) return true;
                if (what is NightBed b && (b.guestBed != null ? j.targetA.Thing == b.guestBed : j.targetA.Cell == b.cell && !j.targetA.HasThing)) return true;
                if (what is Thing t && j.targetA.Thing == t) return true;
            }
            return false;
        }

        /// <summary>The lay or pack job still makes sense: their night still stands and isn't packing (or is, for packing).</summary>
        public static bool StillFor(Pawn p, Job job)
        {
            var n = NightOf(p);
            if (n == null || p.Map == null || MapFacts.DangerOf(p.Map) != StoryDanger.None || Outsiders.Leaving(p)) return false;
            if (job.def == NightDefOf.Rimfolk_NightPack) return n.packing && Standing(job.targetA.Thing);
            if (n.packing) return false;
            if (job.count == 1) return n.fireCell.IsValid && !Standing(n.fire);
            var b = n.BedOf(p);
            return b != null && b.thing == null;
        }

        /// <summary>Laid out: their bed spawned where it was planned (theirs, claimed for them), the fire built and lit, or a rented bed paid for and claimed.</summary>
        public static void Laid(Pawn p, Job job)
        {
            var n = NightOf(p);
            var map = p.Map;
            if (n == null || map == null) return;
            try
            {
                if (job.count == 1)
                {
                    var cell = n.fireCell;
                    if (!cell.IsValid || !Fits(map, cell, Rot4.North, IntVec2.One, new HashSet<IntVec3>(), p, 0)) return;
                    var fire = ThingMaker.MakeThing(ThingDefOf.Campfire);
                    fire.SetFaction(p.Faction);
                    GenSpawn.Spawn(fire, cell, map);
                    var fuel = (fire as ThingWithComps)?.GetComp<CompRefuelable>();
                    fuel?.Refuel(fuel.Props.fuelCapacity);
                    n.fire = fire;
                    Show(map, "QW_Ember", cell, true);
                    Say(p, "lightfire");
                    return;
                }
                var b = n.BedOf(p);
                if (b == null || b.thing != null) return;
                if (b.form == NightForm.GuestBed)
                {
                    Rent(p, b);
                    return;
                }
                var taken = new HashSet<IntVec3>();
                foreach (var o in n.beds)
                    if (o != b && Standing(o.thing))
                        foreach (var x in o.thing.OccupiedRect()) taken.Add(x);
                if (!Fits(map, b.cell, b.rot, b.def.size, taken, p, 0))
                {
                    // Something stands there now: the nearest free place round their fire instead.
                    var around = n.fireCell.IsValid ? n.fireCell : b.cell;
                    b.cell = BedCell(map, around, b.def, taken, p, out b.rot);
                    if (!b.cell.IsValid) return;
                }
                var bed = ThingMaker.MakeThing(b.def, b.stuff);
                bed.SetFaction(p.Faction);
                GenSpawn.Spawn(bed, b.cell, map, b.rot, WipeMode.Vanish);
                b.thing = bed;
                if (bed is Building_Bed bb)
                {
                    b.sleeper?.ownership?.ClaimBedIfNonMedical(bb);
                    if (b.partner != null && bb.SleepingSlotsCount > 1) b.partner.ownership?.ClaimBedIfNonMedical(bb);
                }
                Show(map, "QW_Dust", b.cell, false);
                Say(p, b.form == NightForm.Tent ? "laytent" : b.form == NightForm.Furs ? "layfurs" : "laybed");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: laid out", e);
            }
        }

        /// <summary>A rented guest bed: the fee set down beside it for the colony, the bed claimed as the game claims one, and the colony told.</summary>
        private static void Rent(Pawn p, NightBed b)
        {
            if (!(b.guestBed is Building_Bed bed) || !bed.Spawned || p.ownership == null) return;
            if (bed.OwnersForReading.Any(o => o != null && o != p) || !bed.AnyUnownedSleepingSlot) return;
            int fee = b.fee;
            if (fee > 0)
            {
                if (RimMarketStall.SilverIn(p) < fee) return;
                p.inventory.RemoveCount(ThingDefOf.Silver, fee);
                var coin = ThingMaker.MakeThing(ThingDefOf.Silver);
                coin.stackCount = fee;
                GenPlace.TryPlaceThing(coin, p.Position, p.Map, ThingPlaceMode.Near);
                Show(p.Map, "QW_Glint", p.Position, false);
            }
            if (!p.ownership.ClaimBedIfNonMedical(bed)) return;
            b.thing = bed;
            b.paid = true;
            Say(p, "rent");
            Notify.Message((fee > 0 ? "CC_NpcNight_Rented" : "CC_NpcNight_RentedFree").Translate(p.Named("PAWN"), (p.Faction?.Name ?? "?").Named("FACTION"), fee.Named("COUNT")).Resolve(),
                new LookTargets(new Thing[] { p, bed }), MessageTypeDefOf.NeutralEvent, Importance.Notable);
        }

        /// <summary>Packed up: their bed rolled up into their pack, the fire put out (its ash left).</summary>
        public static void Packed(Pawn p, Thing t)
        {
            var n = NightOf(p);
            if (n == null || !Standing(t)) return;
            try
            {
                var map = t.Map;
                var cell = t.Position;
                if (t == n.fire)
                {
                    PutOut(n);
                    Show(map, "QW_Smoke", cell, false);
                    return;
                }
                var b = n.beds.FirstOrDefault(x => x.thing == t);
                if (b == null || t.Faction != p.Faction) return;
                t.Destroy(DestroyMode.Vanish);
                b.thing = null;
                Show(map, "QW_Dust", cell, false);
                Say(p, "packup");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: packed", e);
            }
        }

        private static void Show(Map map, string name, IntVec3 cell, bool fire)
        {
            if (map == null || !VisualTouches.On) return;
            var at = cell.ToVector3Shifted();
            if (QuietWondersFx.Show(map, name, at)) return;
            if (fire) FleckMaker.ThrowMicroSparks(at, map);
            else FleckMaker.ThrowDustPuff(at, map, 0.6f);
        }

        private static void Say(Pawn p, string moment)
        {
            if (Rand.Chance(NpcNightMath.LineChance)) IdleHours.Say(p, moment);
        }

        // ---------------- Their sleep ----------------

        /// <summary>To bed in their own for the night (laid out or rented), when it stands and they can get to it; null otherwise.</summary>
        public static Job SleepJob(Pawn p)
        {
            if (!On || p?.Map == null) return null;
            try
            {
                var bed = BedOf(p);
                if (bed == null || !bed.OwnersForReading.Contains(p) && !(p.ownership?.ClaimBedIfNonMedical(bed) ?? false)) return null;
                if (!p.CanReserveAndReach(bed, PathEndMode.OnCell, Danger.Some, bed.SleepingSlotsCount, 0)) return null;
                return JobMaker.MakeJob(JobDefOf.LayDown, bed);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: to bed", e);
                return null;
            }
        }

        // ---------------- Why ----------------

        /// <summary>Why they're at it, for the Doing line: their turn on watch, the bed they paid for; null otherwise.</summary>
        public static string WhyFor(Pawn p)
        {
            var job = p?.CurJob;
            if (job == null) return null;
            try
            {
                if (p.jobs?.curDriver is JobDriver_VisitIdle d && d.Doing == IdleDoing.Watch)
                    return (job.count == IdleHoursMath.WatchNight ? "CC_NpcNight_Why_NightWatch" : "CC_NpcNight_Why_Guard").Translate().Resolve();
                if (job.def == JobDefOf.LayDown && job.targetA.Thing is Building_Bed bed)
                {
                    var b = NightOf(p)?.BedOf(p);
                    if (b != null && b.form == NightForm.GuestBed && b.thing == bed && b.fee > 0) return "CC_NpcNight_Why_Rented".Translate(b.fee.Named("COUNT")).Resolve();
                }
            }
            catch
            {
                // No reason to give.
            }
            return null;
        }
    }

    /// <summary>A visitor laying out their bed for the night, building the group's fire, or walking to a rented bed to pay for it.</summary>
    public class JobDriver_NightLay : JobDriver
    {
        private int ticks = -1;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ticks, "ticks", -1);
        }

        public override string GetReport()
        {
            string key = job.count == 1 ? "CC_NpcNight_Report_Fire" : job.count == 2 ? "CC_NpcNight_Report_Rent" : "CC_NpcNight_Report_Lay";
            return key.CanTranslate() ? key.Translate().Resolve() : base.GetReport();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            if (ticks < 0) ticks = Mathf.Max(60, NpcNights.TicksFor(pawn, job));
            this.FailOn(() => !NpcNights.StillFor(pawn, job));
            if (job.targetA.HasThing)
            {
                this.FailOnDespawnedOrNull(TargetIndex.A);
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            }
            else yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            var work = ToilMaker.MakeToil("NightLay");
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = ticks;
            work.handlingFacing = true;
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.AddPreTickIntervalAction(delta =>
            {
                var at = job.targetA.HasThing ? job.targetA.Thing.Position : job.targetA.Cell;
                if (at != pawn.Position) pawn.rotationTracker.FaceCell(at);
                if (VisualTouches.On && job.count != 2 && pawn.IsHashIntervalTick(180, delta)) FleckMaker.ThrowDustPuff(at.ToVector3Shifted(), pawn.Map, 0.4f);
            });
            yield return work;
            yield return Toils_General.Do(() => NpcNights.Laid(pawn, job));
        }
    }

    /// <summary>A visitor packing up their bed at first light, or putting out the group's fire.</summary>
    public class JobDriver_NightPack : JobDriver
    {
        private int ticks = -1;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ticks, "ticks", -1);
        }

        public override string GetReport()
        {
            string key = job.count == 1 ? "CC_NpcNight_Report_PutOut" : "CC_NpcNight_Report_Pack";
            return key.CanTranslate() ? key.Translate().Resolve() : base.GetReport();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            if (ticks < 0) ticks = Mathf.Max(60, NpcNights.TicksFor(pawn, job));
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !NpcNights.StillFor(pawn, job));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var work = ToilMaker.MakeToil("NightPack");
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = ticks;
            work.handlingFacing = true;
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.AddPreTickIntervalAction(delta =>
            {
                var t = job.targetA.Thing;
                if (t != null && t.Position != pawn.Position) pawn.rotationTracker.FaceCell(t.Position);
            });
            yield return work;
            yield return Toils_General.Do(() => NpcNights.Packed(pawn, job.targetA.Thing));
        }
    }

    /// <summary>
    /// The game's own rest for the people staying on the map (a visitor's duty that has them lie down): one with a bed of
    /// their own for the night (NpcNights) lies down in it instead of on the ground.
    /// </summary>
    [HarmonyPatch(typeof(JobGiver_GetRest), "TryGiveJob")]
    public static class Patch_NightRest
    {
        public static void Postfix(Pawn pawn, ref Job __result)
        {
            try
            {
                if (__result == null || __result.def != JobDefOf.LayDown || __result.targetA.HasThing) return;
                if (pawn?.Map == null || pawn.Faction == null || pawn.Faction.IsPlayer || !pawn.Map.IsPlayerHome || !NpcNights.On) return;
                var bed = NpcNights.SleepJob(pawn);
                if (bed != null) __result = bed;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' nights: the game's rest", e);
            }
        }
    }
}
