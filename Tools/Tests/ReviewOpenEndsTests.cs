using System;
using System.Collections.Generic;
using System.IO;
using ColonyCouncil;

/// <summary>
/// The review of the open ends (docs/review-open-ends.md): what the five reviews of 2 December left "to watch", settled. The
/// faults found, each kept fixed: a heater, a cooler or a standing lamp marked where no conduit reached; a school desk that could
/// make a small dining room a classroom; the frost store's meat worn by the weather; the courier and the cook taking another meat
/// than the one about to turn; a drugs-only store (and round 11's new store) in pieces across two rooms; the woodcutters reaching
/// fewer trees than the event counted, and leaving with the work half done; the courier cap settling a loan's return days early;
/// the feast's tea ordered with no leaves in store while another drink had them; a night at the bench or a late start answered at
/// the wrong hour taking two nights or two mornings, or sending them to bed before the night; a stack the game found no room for
/// lost; a Tame mark on an animal nobody can tame; a quest's people sent off in a group of Rimfolk's; the default answer telling of
/// B after B died or left; four checks reading the stores without what is promised; one setting out for a season asked about or
/// telling someone to leave the colony; goods taken from under the fog before the stores; a conversion landing at the answer
/// before the talk or the prayers; the rites' outcome naming the wrong hall, and coming while the player's altar was being built;
/// the kin in the cells never asked about once a waiting question held them back; and promises by kind and by name not counted
/// against each other.
/// </summary>
public static class ReviewOpenEndsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the open ends: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        string Keyed(string file) => File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", file));

        // ---- Power in reach: the heater, the cooler, the lamps ----
        C(ReviewOpenEndsMath.PoweredHere(true, true) && !ReviewOpenEndsMath.PoweredHere(false, true) && !ReviewOpenEndsMath.PoweredHere(true, false),
            "a powered building runs only where a carrier of power of a net with power coming in is in reach");
        var gapsEvents = Code("Happenings/Round12GapsEvents.cs");
        var powered = Between(gapsEvents, "public static bool PoweredAt(Map map, IntVec3 c)", "// ---------------- E3");
        C(powered.Contains("PowerConnectionMaker.BestTransmitterForConnector(c, map, null)?.PowerNet")
          && powered.Contains("ReviewOpenEndsMath.PoweredHere(net != null, net != null && (net.HasActivePowerSource || net.CurrentEnergyGainRate() > 0f))"),
            "power at a cell is read as the game connects a building there (the nearest carrier within its reach, and power on that net)");
        var warm = Between(gapsEvents, "public class DilemmaEffect_R12GWarmBarrels", "public class DilemmaEffect_R12GConvert");
        C(warm.Contains("if (w.ConnectToPower && !R12GEvents.PoweredAt(map, c)) continue;")
          && warm.Contains("if (!at.IsValid && warmer.ConnectToPower && R12GEvents.Campfire(map) is ThingDef fire)"),
            "the barrels' heater goes only where a conduit reaches it, else a campfire (it was marked where no conduit reached and never ran)");
        C(Between(gapsEvents, "public static IntVec3 LampCell(", "public static ThingDef Torch(").Contains("if (powered && !PoweredAt(map, c)) continue;"),
            "a standing lamp by a dark door only where the power reaches it");
        var lamps = Between(gapsEvents, "public class DilemmaEffect_R12GLamps", "public class DilemmaEffect_R12GShelf");
        C(lamps.Contains("var torches = Cells(map, torch, out var torchStuff);") && lamps.Contains("if (torches.Count <= list.Count) return list;"),
            "torches by the doors instead when they would light more of them than the standing lamps the power reaches");
        var coolerPlan = Between(Code("Happenings/Round13LandsEvents.cs"), "public static bool CoolerPlan(", "public static Pawn StandsHeatBest(");
        C(coolerPlan.Contains("if (!R12GEvents.PoweredAt(map, c)) break;") && coolerPlan.Contains("var passive = DefDatabase<ThingDef>.GetNamedSilentFail(\"PassiveCooler\");"),
            "the workshop's wall cooler only where a conduit reaches it, else the passive one inside");

        // ---- The school desk keeps the room what it is ----
        C(ReviewOpenEndsMath.TopRole(new List<float> { 1f, 3f, 3f, 2f }) == 1 && ReviewOpenEndsMath.TopRole(new List<float>()) == -1
          && ReviewOpenEndsMath.TopRole(new List<float> { float.NaN, 0f }) == 1,
            "a room's role is the one scored highest, the first of equal scores, as the game picks it");
        var gapsCouncil = Code("Dilemmas/DilemmaWorkers_Round12Gaps.cs");
        var keeps = Between(gapsCouncil, "public static bool KeepsRole(Room room, ThingDef building)", "public static IntVec3 DeskPlace(");
        C(keeps.Contains("s = r.Worker.GetScore(room) + r.Worker.GetScoreDeltaIfBuildingPlaced(room, building);") && keeps.Contains("return top >= 0 && roles[top] == now;"),
            "whether a room keeps its role with the desk in it is read from the game's own room role scores and what the desk adds");
        C(gapsCouncil.Contains("RoomUtil.IsCommonRoom(r) && KeepsRole(r, desk))"),
            "the desk goes only into a dining or rec room that stays one with it (one desk could make a small dining room a classroom)");

        // ---- The frost store roofed where a roof can be held ----
        var frost = Between(Code("Arcs/Round13Lives.cs"), "public class R13LWishWorker_FrostStore", "public override string OnPromised(Wish w)");
        C(frost.Contains("if (!map.areaManager.NoRoof[c] && RoofCollapseUtility.WithinRangeOfRoofHolder(c, map))") && frost.Contains("map.areaManager.BuildRoof[c] = true;"),
            "the store out in the frost has a roof marked over it where a wall nearby can carry one (the weather wore the frozen meat)");
        var lands = Keyed("Rimfolk_Round13_Lands.xml");
        C(lands.Contains("with a roof marked over it where a wall nearby can hold one") && !lands.Contains("under the sky near the kitchen"),
            "the wish's words say the store is roofed where it can be");

        // ---- The meat about to turn is the meat that goes ----
        C(ReviewOpenEndsMath.SpoilRank(R13LMath.Turning(true, 1f)) == 0 && ReviewOpenEndsMath.SpoilRank(R13LMath.Turning(true, 50f)) == 1
          && ReviewOpenEndsMath.SpoilRank(R13LMath.Turning(false, 1f)) == 1,
            "a stack turning within days goes before the frozen one");
        var stack = Between(Code("Couriers/CourierJobs.cs"), "public static Thing Stack(CourierTrip t, Pawn pawn)", "public class JobDriver_CourierDrop");
        C(stack.Contains(".OrderByDescending(x => x.IsInAnyStorage()).ThenBy(SpoilRank).ThenBy(x => x.Position.DistanceToSquared(spot))")
          && stack.Contains("R13LMath.Turning(rot.Stage == RotStage.Fresh, rot.TicksUntilRotAtCurrentTemp / (float)GenDate.TicksPerDay)"),
            "a courier takes the stacks that turn soonest after the stored ones, before the nearest (it took the nearest, frozen or not)");
        var keep = Between(Code("Happenings/Round13LandsEvents.cs"), "public class DilemmaEffect_R13LKeep", "public class DilemmaEffect_R13LField");
        C(keep.Contains("protected override void Narrow(Bill_Production bill, DilemmaContext ctx)") && keep.Contains("d.IsMeat && d != kind")
          && Code("Arcs/Round12Lives.cs").Contains("Narrow(bill, ctx);"),
            "the cook's bill for the meat turning in the heat takes only that meat (any meat the recipe allows was taken, the nearest first)");

        // ---- The new store in one piece ----
        var store = Between(Code("Happenings/Round11Events.cs"), "public static List<IntVec3> NewStoreCells(Map map, int max)", "public static Building_WorkTable Burner(");
        C(store.Contains("R13LEvents.Patch(map, c, max, x => Free(x) && x.Roofed(map) && x.GetRoom(map) == room, 20f)")
          && store.Contains("R13LEvents.Patch(map, c, max, x => !inStore.Contains(x) && Free(x), 8f)") && !store.Contains("list.Add(c);"),
            "the drugs' shelf and round 11's new store are one piece in one room, or one piece beside the old store (they could lie in two rooms, or apart)");

        // ---- The woodcutters ----
        var r14 = Code("Happenings/Round14Events.cs");
        var fell = Between(r14, "public class DilemmaEffect_R14Fell", "public class DilemmaEffect_R14SellLogs");
        C(fell.Contains("radius = R14Math.TreesReach;") && r14.Contains("GenRadial.RadialDistinctThingsAround(mid, map, R14Math.TreesReach, true)") && Math.Abs(R14Math.TreesReach - 40f) < 0.01f,
            "the woodcutters' felling reaches as far as the event counted the trees (twenty-four cells against forty; logs set down with no tree cut)");
        C(fell.Contains("PlayStrangers.StayFor(x, OnMapMath.FellingTicks);")
          && Between(Code("PlayOut/PlayStrangers.cs"), "public static void StayFor(Pawn to, int ticks)", "private static void Look()").Contains("Hold(lord, ticks);"),
            "their visit is kept as long as the felling may take (they went home with the work half done)");

        // ---- The courier cap ----
        C(ReviewOpenEndsMath.SettleFirst(new List<int> { 900, 100, 100, 5000 }) == 1 && ReviewOpenEndsMath.SettleFirst(new List<int>()) == -1,
            "too many trips: the waiting one due soonest is settled, the first of equal ones");
        var add = Between(Code("Couriers/CourierTracker.cs"), "public void Add(CourierTrip t)", "public override void GameComponentTick()");
        C(add.Contains("int first = ReviewOpenEndsMath.SettleFirst(waiting.Select(x => x.due).ToList());") && !add.Contains("trips.FirstOrDefault(x => x.state == CourierState.Pending && x != t)"),
            "never the oldest waiting when it is set for a later day (a loan's return ten days off was set down early)");

        // ---- The feast's soft drink ----
        var soft = Between(r14, "public static bool SoftDrinkBill(", "// ================= Drink: a cup every night");
        C(soft.Contains("stock ??= Making.Stock(map);") && soft.Contains("if (!Stocked(r, stock)) continue;") && soft.Contains("return recipe != null;"),
            "the feast's soft drink is one whose ingredients the stores hold first, else the first that fits as before");

        // ---- Hours answered at the wrong hour ----
        C(Math.Abs(AnswerShiftMath.Hours(AnswerShiftMath.Night, 3f) - 8f) < 0.01f && Math.Abs(AnswerShiftMath.Hours(AnswerShiftMath.Night, 4.5f) - 6.5f) < 0.01f,
            "a night at the bench answered between two and five in the morning is the night under way, to eleven that morning (it took that night and the next)");
        C(Math.Abs(AnswerShiftMath.StartIn(AnswerShiftMath.Night, AnswerShiftMath.Hours(AnswerShiftMath.Night, 8f)) - 3f) < 0.01f,
            "answered at eight, a night at the bench begins at eleven, not sending them to bed until ten first");
        C(Math.Abs(AnswerShiftMath.StartIn(AnswerShiftMath.Late, AnswerShiftMath.Hours(AnswerShiftMath.Late, 4f)) - 5f) < 0.01f
          && AnswerShiftMath.StartIn(AnswerShiftMath.Late, AnswerShiftMath.Hours(AnswerShiftMath.Late, 22f)) == 0f,
            "a late start answered before dawn sleeps late only the morning after (it slept late that morning and the next); answered at night, at once");
        C(AnswerShiftMath.StartIn(AnswerShiftMath.Heat, 240f) == 0f && AnswerShiftMath.StartIn(AnswerShiftMath.Apart, AnswerShiftMath.ApartDays * 24f) == 0f,
            "plans meant to run for days begin at once, as before");
        var shifts = Code("Dilemmas/AnswerShifts.cs");
        C(shifts.Contains("int from = Now + (int)(AnswerShiftMath.StartIn(plan, hours) * GenDate.TicksPerHour);")
          && shifts.Contains("if (!done && s.from > 0 && now >= s.from)") && shifts.Contains("s.changes = Lay(s.pawn, s.plan);")
          && shifts.Contains("Scribe_Values.Look(ref from, \"from\");") && shifts.Contains("Scribe_Values.Look(ref plan, \"plan\");"),
            "a plan still to begin is kept with the game and its hours set when its time comes");
        C(shifts.Contains("(s.from > 0 || AnswerShiftMath.Read(s.changes).Any(c => !c.work))"), "a plan still to begin holds back another plan for the same person");

        // ---- A stack with nowhere to go ----
        var variety = Code("Happenings/Workers_Variety.cs");
        var setDown = Between(variety, "public static bool SetDown(Thing t, IntVec3 near, Map map)", "/// <summary>\"wood x40\"");
        C(setDown.Contains("DropCellFinder.TradeDropSpot(map)") && setDown.Contains("DropCellFinder.RandomDropSpot(map, true)"),
            "something handed over the game finds no room for near the spot is set down at the trade spot, then wherever a drop lands (it was lost)");
        C(Between(variety, "public static void PaySilver(", "public static bool SetDown(").Contains("SetDown(silver, cell, map);")
          && Between(Code("Happenings/Workers_Storyteller.cs"), "public static Thing Hand(ThingDef def, int count, Map map, IntVec3 near)", "public static int Silver(").Contains("VarietyUtil.SetDown(thing, cell, map);")
          && Code("Happenings/Workers_Living.cs").Contains("VarietyUtil.SetDown(thing, cell, map);")
          && Between(Code("Dilemmas/Dilemmas.cs"), "public class DilemmaEffect_Spawn", "public class DilemmaEffect_Consume").Contains("VarietyUtil.SetDown(t, at.Position, at.Map);"),
            "the shared ways of handing things over all set them down so (silver paid, things handed, goods for the colony)");

        // ---- Taming ----
        var designate = Between(Code("Strangers/StrangerEffects.cs"), "public class DilemmaEffect_Designate", "public class DilemmaEffect_RevealSecret");
        C(designate.Contains("return TameUtility.CanTame(x) ? null : \"Rimfolk_Evt_CantTame\".Translate(x.KindLabel).ToString();")
          && designate.Contains("if (designation == DesignationDefOf.Tame && !TameUtility.CanTame(x)) return;"),
            "an animal the game won't let anyone tame can't be marked for taming (a mod's beast too wild was marked and never taken)");

        // ---- A quest's people ----
        var sendAway = Between(Code("Strangers/StrangerEffects.cs"), "public class DilemmaEffect_SendAway", "public class DilemmaEffect_PrisonerOrder");
        C(sendAway.Contains("QuestUtility.IsReservedByQuestOrQuestBeingGenerated(x) || !(x.GetLord()?.questTags).NullOrEmpty()")
          && sendAway.Contains("if (OfQuest(x)) return;") && sendAway.Contains("\"CC_ROE_QuestSendAway\""),
            "a quest's people are never sent off in a group of Rimfolk's, and the answer says why it can't be given");
        C(Keyed("Rimfolk_ReviewOpenEnds.xml").Contains("<CC_ROE_QuestSendAway>{PAWN_nameDef} is here for a quest"), "the words for it");

        // ---- The default answer that needs B ----
        var dilemmas = Code("Dilemmas/Dilemmas.cs");
        var resolve = Between(dilemmas, "public void Resolve(ChoiceLetter_Dilemma letter, int index, bool byDefault)", "ctx.cause = \"CC_Cause_Decision\"");
        C(resolve.Contains("if (gone == null && ctx.BGone && NeedsB(option, ctx))") && resolve.Contains("gone = DilemmaGoneMath.Key(ctx.b.Dead, ctx.bOurs, ctx.b.Faction == Faction.OfPlayer);")
          && resolve.Contains("about.LabelShort.Named(\"PAWN\")") && resolve.Contains("Let(ctx);"),
            "an answer given that needs B, after B died or left, falls away as one about A does (the default told of B taking on the apprentice)");
        C(Between(dilemmas, "public static bool NeedsB(DilemmaOption option, DilemmaContext ctx)", "private static void Let(").Contains("e is DilemmaEffect_Visit v && v.NeedsB(ctx) || e is DilemmaEffect_Lesson l && l.NeedsB(ctx)"),
            "the answers that need B are those where B walks, is walked to and sat with, teaches or is taught, as the greyed ones");

        // ---- The stores as every answer reads them ----
        C(Code("Happenings/Workers_Challenges.cs").Contains("stake && ctx.map != null && VarietyUtil.InStores(ctx.map, ThingDefOf.Silver) < ctx.count")
          && Code("Happenings/Workers_NewEvents.cs").Contains("if (option == 0 && ctx.map != null && VarietyUtil.InStores(ctx.map, ThingDefOf.Silver) < ctx.count) return"),
            "a contest's and a game's stake leave out the silver already promised");
        C(Code("Camps/CampStory.cs").Contains("return VarietyUtil.InStores(ctx.map, Part) < Count ?")
          && Code("Dilemmas/DilemmaWorkers_Variety.cs").Contains("if (ctx.map != null && VarietyUtil.InStores(ctx.map, ctx.thing) <= 0) return"),
            "so do the camp's carried makings and the part for an operation");

        // ---- Banishment's colony ----
        var banish = Code("Social/Banishment.cs");
        C(Between(banish, "public static List<Pawn> ColonyAt(Map map)", "public static bool Close(").Contains("People.HasInnerLife(p) && !People.SettingOut(p)")
          && Between(banish, "public static Pawn Teller(", "public static Pawn FaithLeader(").Contains("!x.IsQuestLodger() && !People.SettingOut(x);"),
            "nobody walking out to set off is asked about for banishment, counted among its colony or sent to tell someone");

        // ---- Goods taken from the stores first ----
        var consume = Between(dilemmas, "public class DilemmaEffect_Consume", "public class DilemmaEffect_ReleasePet");
        C(consume.Contains("!t.Position.Fogged(ctx.map)).OrderByDescending(t => t.IsInAnyStorage())"),
            "goods an answer takes come from the stores first, never from under the fog (silver lying in an unopened ancient room was taken)");

        // ---- A conversion held for the talk or the prayers ----
        var playOuts = Code("PlayOut/PlayOuts.cs");
        C(Between(playOuts, "public static bool HoldSway(", "public static bool Positive(").Contains("play.moods.Add(new HeldMood { pawn = p, by = by, sway = amount, cause = cause, note = note, anyone = anyone });"),
            "a faith's pull is kept with what the answer set going");
        var held = Between(playOuts, "public class HeldMood", "public class HeldRisk");
        C(held.Contains("if (by == null || by.Dead || !by.Spawned || by.Map != pawn.MapHeld) return;") && held.Contains("FaithPeople.Sway(pawn, by, sway, cause, note);")
          && held.Contains("Scribe_References.Look(ref by, \"by\");") && held.Contains("Scribe_Values.Look(ref sway, \"sway\");"),
            "given when it's over, only while the one who spoke or prayed is still here, and kept with the game");
        C(playOuts.Contains("m.thought == null && m.skill == null && (m.sway <= 0f || m.by == null)") && Code("PlayOut/PlayOutTracker.cs").Contains("if (!took.Contains(m.pawn) && !m.anyone) continue;"),
            "a held pull survives a load, and the guest's reaches the wavering whether they were at the prayers or not");
        C(r14.Contains("if (!PlayOuts.HoldSway(ctx.b, ctx.a, R14Math.QuarrelSway, cause, note)) FaithPeople.Sway(ctx.b, ctx.a, R14Math.QuarrelSway, cause, note);")
          && r14.Contains("if (!PlayOuts.HoldSway(p, x, R14Math.GuestSway, cause, note, true)) FaithPeople.Sway(p, x, R14Math.GuestSway, cause, note);"),
            "the talk at the table and the guest's prayers sway when they are over, not at the answer (one at the end of their certainty converted before sitting down)");

        C(r14.Contains("PlayStrangers.StayFor(x, Mathf.RoundToInt(AnswerShiftMath.HoursUntil(GenLocalDate.HourFloat(ctx.map), prayers.hourTo, 0f) * GenDate.TicksPerHour) + prayers.durationTicks);")
          && Math.Abs(AnswerShiftMath.HoursUntil(22f, 21, 0f) - 23f) < 0.01f && Math.Abs(AnswerShiftMath.HoursUntil(18f, 21, 0f) - 3f) < 0.01f,
            "a guest let pray, answered once the evening's hours for the prayers are past, stays for the next evening's (gone at first light, the prayers were held without them)");

        // ---- The place for the rites ----
        C(r14.Contains("if (ctx is HappeningContext h) h.placeName = R14Events.PlaceName(map, at);"),
            "the altar's outcome names the hall it went into (one too big for the hall the letter named goes to the next)");
        C(Between(r14, "public static bool PlaceMarked(Map map, bool gathering = false)", "public static Thing GatherSpot(").Contains("t.def.entityDefToBuild is ThingDef d && (gathering ? d == GatherSpotDef : IsRitePlace(d))")
          && r14.Contains("RitePlaceOn(map) != null || PlaceMarked(map), GatherSpot(map) != null || PlaceMarked(map, true)"),
            "an altar the colony is building already counts as its place for the rites (the event came while the player's own was being built)");

        // ---- The kin in the cells ----
        C(ReviewOpenEndsMath.KinAskOver(3 * 60000, 60000) && !ReviewOpenEndsMath.KinAskOver(2 * 60000, 60000),
            "a prisoner of the family is looked at again for three days while their question is held back");
        var family = Between(Code("Social/Family.cs"), "private static void KinAmongRaiders(", "public static void Reset()");
        C(family.Contains("if (asked.Contains(x.thingIDNumber)) continue;") && family.Contains("|| ReviewOpenEndsMath.KinAskOver(now - since, GenDate.TicksPerDay))")
          && !family.Contains("if (!asked.Add(x.thingIDNumber)) continue;"),
            "marked as looked at only once asked about, or after those days (a question already waiting held it back for good)");

        // ---- Promises by kind and by name ----
        C(ReviewOpenEndsMath.Overlaps("medicine", true, "MedicineHerbal", false, true) && ReviewOpenEndsMath.Overlaps("MedicineHerbal", false, "medicine", true, true)
          && ReviewOpenEndsMath.Overlaps("Silver", false, "Silver", false, false) && !ReviewOpenEndsMath.Overlaps("Silver", false, "WoodLog", false, false)
          && !ReviewOpenEndsMath.Overlaps("medicine", true, "WoodLog", false, false),
            "a kind and a thing of that kind are counted against each other, either way round; two things only by name");
        var carry = Code("PlayOut/PlayCarry.cs");
        C(Between(carry, "private static bool Same(", "public static bool KindHolds(").Contains("ReviewOpenEndsMath.Overlaps(key, keyDef == null, other, otherDef == null, holds)")
          && Between(carry, "public static bool KindHolds(string kind, ThingDef d)", "private static bool RawFoodDef(").Contains("case \"medicine\":"),
            "the promised count reads the kinds as their own stock reads them (medicine promised as a kind took the herbal medicine another answer counted by name)");

        return n;
    }
}
