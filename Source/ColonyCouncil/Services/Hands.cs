using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// Hired work and skills (docs/hired-work.md, "Work and skills"): a building crew, harvest hands, a travelling doctor, a
    /// master who teaches and a tamer come from a people at peace with the colony, stay on its map while they work (in their
    /// own camp, Rimfolk_Camp_HandsOnContract, or in the colony's beds on its meals, as the guards do), work by the game's own
    /// jobs (Services/HandsWork.cs), are paid by the work done, by the day, by the piece or by a share, and leave when the work
    /// is done, the term is kept, the pay stops or the colony ends it. Carriers to a town are their own (Services/Haulers.cs).
    /// The frame's flow (Services.cs) hands each kind's offers, terms, coming and hour to this file. They are never the
    /// colony's to command; after long enough and by a circumstance worth a story, one of them may rarely ask to stay.
    /// </summary>
    public static class Hands
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        public static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        public static bool Is(HiredWork k) => HandsMath.IsHands(k);

        public static CampKindDef CampKind => DefDatabase<CampKindDef>.GetNamedSilentFail("Rimfolk_Camp_HandsOnContract");

        // ================= Words =================

        /// <summary>Who they send by their people's age: "3 masons", "a barber-surgeon" (keys CC_Work_Who_*).</summary>
        public static string Who(HiredWork kind, int age, int count) => W("CC_Work_Who_" + kind + "_" + Hired.AgeWord(age), Mathf.Max(1, count).Named("COUNT"));

        /// <summary>A rate in silver with one decimal at most: "2.8".</summary>
        public static string Rate(float rate) => (Mathf.Round(rate * 10f) / 10f).ToString("0.#");

        /// <summary>A share as words: "15 in 100".</summary>
        public static string Share(float share) => W("CC_Work_InHundred", Mathf.RoundToInt(share * 100f).Named("COUNT"));

        /// <summary>
        /// What a piece of work costs, in words for messages and the board's tips: "2.8 silver for each 1000 work", "40 silver a
        /// day", "a tenth of what they reap", "15 in 100 of the sale", "60 silver for the trip", "18 silver a day and 25 an
        /// operation", "38 silver an animal tamed". Goods: the same in the goods named.
        /// </summary>
        public static string Price(HiredWork kind, ServicePay pay, int silver, string goods, int count, float rate, int fee, WorkOrder w)
        {
            if (pay == ServicePay.Share) return W("CC_Work_Price_Share");
            string coin = Services.Coin(pay, silver, goods, count);
            switch (kind)
            {
                case HiredWork.Builders:
                    return W("CC_Work_Price_Builders", Rate(rate).Named("RATE"), coin.Named("TOTAL"));
                case HiredWork.Haulers:
                    var errand = w?.errand ?? HaulErrand.Sell;
                    return errand == HaulErrand.Sell ? W("CC_Work_Price_HaulSell", Share(rate).Named("CUT"), silver.Named("SILVER"))
                        : W("CC_Work_Price_HaulFee", coin.Named("PRICE"));
                case HiredWork.Doctor:
                    return W("CC_Work_Price_Doctor", coin.Named("PRICE"), fee.Named("FEE"));
                case HiredWork.Tamer:
                    return W("CC_Work_Price_Tamer", coin.Named("PRICE"), fee.Named("FEE"));
                default:
                    return W("CC_Hire_PricePer", coin.Named("PRICE"), W("CC_Hire_Per_Day").Named("PER"));
            }
        }

        /// <summary>What a payment is for, after the amount on a chip: "a day", "for the whole", "an animal tamed", "of the sale".</summary>
        public static string Per(HiredWork kind, WorkOrder w)
        {
            switch (kind)
            {
                case HiredWork.Builders: return W("CC_Work_Per_Whole");
                case HiredWork.Haulers: return W((w?.errand ?? HaulErrand.Sell) == HaulErrand.Sell ? "CC_Work_Per_Sale" : "CC_Work_Per_Trip");
                case HiredWork.Tamer: return W("CC_Work_Per_Tamed");
                default: return W("CC_Hire_Per_Day");
            }
        }

        /// <summary>What they did so far, in words for the board and the letter at the end: "built 12 pieces", "reaped 340"...</summary>
        public static string Done(ServiceContract c)
        {
            var w = c.work;
            if (w == null) return "";
            switch (c.kind)
            {
                case HiredWork.Builders: return W("CC_Work_Done_Builders", w.built.Named("COUNT"));
                case HiredWork.Harvest: return W("CC_Work_Done_Harvest", w.reaped.Named("COUNT"), w.units.Named("UNITS"));
                case HiredWork.Doctor: return W("CC_Work_Done_Doctor", w.tended.Named("COUNT"), w.ops.Named("OPS"));
                case HiredWork.Teacher: return W("CC_Work_Done_Teacher", w.lessons.Named("COUNT"));
                case HiredWork.Tamer: return W("CC_Work_Done_Tamer", w.tamed.Named("COUNT"), w.trained.Named("TRAINED"));
                case HiredWork.Haulers: return Haulers.DoneWords(c);
                default: return "";
            }
        }

        // ================= Who would take it =================

        /// <summary>
        /// The peoples who would take this work now: any people at peace with the colony with people to send, not at war with a
        /// camp on the land; their ally likeliest, a people whose ways fit next (a builders' guild, farmers, a healers' order, a
        /// people known for beasts; the player's mods' peoples by name), a neighbour by its goodwill last. Never sure. Carriers
        /// go only for a people at peace with the town's.
        /// </summary>
        public static List<Bounties.Taker> Takers(Map home, HiredWork kind, bool generous, WorkOrder w)
        {
            var list = new List<Bounties.Taker>();
            if (home == null || Find.FactionManager == null) return list;
            bool winter = GenLocalDate.Season(home) == Season.Winter || GenLocalDate.Season(home) == Season.PermanentWinter;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (f == null || f.IsPlayer || f.Hidden || f.defeated || f.temporary || f.def == null || !f.def.humanlikeFaction || f.HostileTo(Faction.OfPlayer)) continue;
                try
                {
                    if (Arrivals.PersonKind(f) == null || !CampCrowds.AtPeaceHere(home, f)) continue;
                    if (kind == HiredWork.Haulers && w?.townPeople != null && f != w.townPeople && f.HostileTo(w.townPeople)) continue;
                    int goodwill = f.HasGoodwill ? f.PlayerGoodwill : 0;
                    bool fits = HandsMath.Fits(kind, Peoples.CallingOf(f), f.def.defName, w?.skill?.defName);
                    var why = Allies.IsAlly(f) ? TakerWhy.Ally : fits ? TakerWhy.Calling : TakerWhy.Peace;
                    var town = WorldSituationWorker.NearestTown(f, home);
                    float tiles = town != null ? WorldSituationWorker.Distance(home, town) : 60f;
                    var fortune = town != null ? RegionFortunes.Of(town.ID) : null;
                    float chance = HandsMath.FindChance(ServiceMath.AnswerChance(why, goodwill, generous, tiles, winter, fortune.HasValue ? (int)fortune.Value : -1, Hired.Towns(f)), kind);
                    if (chance <= 0f) continue;
                    list.Add(new Bounties.Taker { people = f, why = why, chance = chance, tiles = tiles });
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hands: who would take it", e);
                }
            }
            return list.OrderBy(t => (int)t.why).ThenByDescending(t => t.chance).ToList();
        }

        /// <summary>The word is out: each people it reaches decides now whether it answers and what it asks; their answers come some hours later.</summary>
        public static void Offers(ServiceRequest r)
        {
            var takers = Takers(r.home, r.kind, r.generous, r.work).Where(t => (r.to == null || t.people == r.to) && Bounties.Reached(t, r)).ToList();
            int before = r.offers.Count;
            foreach (var t in takers)
            {
                if (r.offers.Count >= ServiceMath.MaxOffers) break;
                if (!Rand.Chance(t.chance)) continue;
                try
                {
                    r.offers.Add(MakeOffer(r, t, r.wordOut, r.way == WordWay.Comms));
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hands: an offer", e);
                }
            }
            // Nobody answered by their own chance: the likeliest of those reached most often answers all the same.
            if (ServiceMath.LikeliestAnyway(r.offers.Count > before, takers.Count, r.furtherNow, Rand.Value))
            {
                try
                {
                    r.offers.Add(MakeOffer(r, Bounties.Likeliest(takers), r.wordOut, r.way == WordWay.Comms));
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hands: an offer", e);
                }
            }
        }

        /// <summary>
        /// One people's offer: who they send and how skilled (the right person is not always to be found: a people whose ways
        /// fit sends a better one), and what they ask by the kind of work, by their age and skill, by why they take it, give or
        /// take a tenth, now and then dear; goods they value instead, and harvest hands' share.
        /// </summary>
        public static ServiceOffer MakeOffer(ServiceRequest r, Bounties.Taker t, int from, bool comms)
        {
            var w = r.work ?? new WorkOrder();
            int age = Peoples.AgeOf(t.people);
            bool fits = t.why == TakerWhy.Calling;
            float gen = r.generous ? 1.5f : 1f;
            float roll = Rand.Value;
            bool dear = ServiceMath.Dear(Rand.Value);
            float ask = ServiceMath.AskFactor(t.why) * (0.9f + roll * 0.2f) * (dear ? ServiceMath.DearFactor : 1f);
            var o = new ServiceOffer
            {
                people = t.people, why = t.why, tiles = t.tiles, fighters = 1,
                at = from + Mathf.RoundToInt(ServiceMath.AnswerHours(t.tiles, comms) * GenDate.TicksPerHour)
            };
            float camp = r.living == GuardLiving.Camp && HandsMath.Stays(r.kind) ? ServiceMath.CampExtra : 1f;
            switch (r.kind)
            {
                case HiredWork.Builders:
                    o.fighters = HiredMath.Sends(Mathf.Max(1, r.fighters), Hired.Towns(t.people), Rand.Value);
                    o.skill = HandsMath.SkillRoll(ServiceMath.HandSkillLeast, ServiceMath.HandSkillMost, fits, Rand.Value);
                    o.rate = Mathf.Max(0.1f, Mathf.Round(HandsMath.BuildRate(age, o.skill) * gen * camp * ask * 10f) / 10f);
                    o.silver = Mathf.Max(1, HandsMath.ForWork(w.workTotal, o.rate) + RoadPay(o.fighters, age, t.tiles));
                    break;
                case HiredWork.Harvest:
                    o.fighters = HiredMath.Sends(Mathf.Max(1, r.fighters), Hired.Towns(t.people), Rand.Value);
                    o.skill = HandsMath.SkillRoll(ServiceMath.HandSkillLeast, ServiceMath.HandSkillMost, fits, Rand.Value);
                    o.silver = HiredMath.Asking(Mathf.RoundToInt(HandsMath.HandsDayWage(o.fighters, age) * gen * camp), t.why, roll, dear, ServicePayWhen.PerDay);
                    // Farmers take a share of what they reap readily; others half the time.
                    o.share = fits || Rand.Chance(0.5f);
                    break;
                case HiredWork.Haulers:
                    Haulers.Offer(r, o, t, age, gen, ask);
                    break;
                case HiredWork.Doctor:
                    o.skill = HandsMath.SkillRoll(ServiceMath.DoctorSkillLeast, 16, fits, Rand.Value);
                    o.silver = HiredMath.Asking(Mathf.RoundToInt(HandsMath.DoctorDayWage(age, o.skill) * gen * camp), t.why, roll, dear, ServicePayWhen.PerDay);
                    o.fee = Mathf.Max(1, Mathf.RoundToInt(HandsMath.SurgeryFee(age) * ask));
                    break;
                case HiredWork.Teacher:
                    o.skill = ServiceMath.Clamp(w.level + Rand.RangeInclusive(-2, 2) + (fits ? 1 : 0), ServiceMath.MasterSkillLeast, 20);
                    o.silver = HiredMath.Asking(Mathf.RoundToInt(HandsMath.MasterDayWage(age, o.skill) * gen * camp), t.why, roll, dear, ServicePayWhen.PerDay);
                    break;
                case HiredWork.Tamer:
                    o.skill = HandsMath.SkillRoll(ServiceMath.HandSkillLeast + 2, ServiceMath.HandSkillMost + 2, fits, Rand.Value);
                    o.rate = Mathf.Round(ask * gen * camp * 100f) / 100f;
                    o.fee = Mathf.Max(1, Mathf.RoundToInt(HandsMath.TrainFee(age) * o.rate));
                    // What an animal tamed comes to on average for those named (only training asked: the fee a skill learnt).
                    var wild = r.targets.OfType<Pawn>().Where(a => a.Faction == null).ToList();
                    o.silver = wild.Count == 0 ? o.fee : Mathf.Max(1, Mathf.RoundToInt(wild.Sum(a => HandsMath.TameFee(age, Wildness(a))) * o.rate / wild.Count));
                    break;
            }
            if (r.goodsOk && r.kind != HiredWork.Haulers && o.silver > 0 && BountyMath.GoodsFit(t.why))
            {
                // What their people value: the plain goods the colony can spare, the kinds their age uses first (Pacts.CartChoices).
                foreach (var (def, _, valuable) in Pacts.CartChoices(r.home, t.people))
                {
                    if (valuable || def == null) continue;
                    if (!ServiceMath.GoodsFit(o.silver, def.BaseMarketValue, PlayCarry.Have(r.home, def.defName, def) / 2)) continue;
                    o.goods = def.defName;
                    o.count = ServiceMath.GoodsCount(o.silver, def.BaseMarketValue);
                    break;
                }
            }
            return o;
        }

        /// <summary>A crew's pay for the road there and back: each one's day wage for the days on it, to whole silver.</summary>
        public static int RoadPay(int people, int age, float tiles) =>
            Mathf.RoundToInt(Mathf.Max(1, people) * ServiceMath.HandDayWageByAge[ServiceMath.Clamp(age, 0, 3)] * 2f * ServiceMath.ArriveHours(tiles) / 24f);

        /// <summary>An animal's wildness (the game's stat), 1 when it can't be read.</summary>
        public static float Wildness(Pawn a)
        {
            try
            {
                return a == null ? 1f : a.GetStatValue(StatDefOf.Wildness);
            }
            catch (Exception)
            {
                return 1f;
            }
        }

        // ================= Taking an offer =================

        /// <summary>Why the colony can't take this offer of work now (beyond the coin), or null.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o)
        {
            if (HandsMath.Stays(r.kind) && r.living == GuardLiving.Camp && !CampTracker.Enabled) return W("CC_Work_Why_CampsOff");
            if (Services.LiveAt(r.home, r.kind).Any()) return W("CC_Work_Why_OneLive", KindWord(r.kind).Named("KIND"));
            var w = r.work;
            switch (r.kind)
            {
                case HiredWork.Builders:
                    return w != null && HandsWork.Set(r.home, w).Count > 0 ? null : W("CC_Work_Why_NothingToBuild");
                case HiredWork.Haulers:
                    return Haulers.AcceptWhyNot(r, o);
                case HiredWork.Teacher:
                    return w != null && w.students.Any(p => p != null && !p.Dead && p.Faction == Faction.OfPlayer) ? null : W("CC_Work_Why_NoStudents");
                case HiredWork.Tamer:
                    return r.targets.OfType<Pawn>().Any(a => !a.Dead && a.Spawned) ? null : W("CC_Work_Why_NoAnimals");
            }
            return null;
        }

        /// <summary>The kind in words for the why-nots: "a building crew", "a doctor".</summary>
        public static string KindWord(HiredWork kind) => W("CC_Work_Kind_" + kind);

        /// <summary>The contract's terms from the request and the offer taken (Services.Accept): who, how they live, how long, how paid, the work.</summary>
        public static void Terms(ServiceContract c, ServiceRequest r, ServiceOffer o)
        {
            c.fighters = Mathf.Max(1, o.fighters);
            c.living = r.living;
            c.spot = r.spot;
            c.days = r.kind == HiredWork.Tamer ? ServiceMath.TamerMostDays : Mathf.Max(0, r.days);
            c.when = r.kind == HiredWork.Builders ? ServicePayWhen.ByWork
                : r.kind == HiredWork.Tamer ? ServicePayWhen.PerPiece
                : r.kind == HiredWork.Haulers || c.pay == ServicePay.Share ? ServicePayWhen.OnDone : ServicePayWhen.PerDay;
            c.morale = ServiceMath.MoraleStart;
            c.about = r.about;
            c.work = r.work?.Copy() ?? new WorkOrder();
            c.work.age = Peoples.AgeOf(o.people);
            c.work.rate = o.rate;
            c.work.fee = o.fee;
            c.work.skillOf = o.skill;
            // A tamer's tries at each wild animal named (0 and up); the colony's own, to train, have none (-1).
            c.work.tries = r.targets.Select(t => t is Pawn a && a.Faction == null ? 0 : -1).ToList();
            if (r.kind == HiredWork.Teacher) c.work.level = o.skill;
            c.beds = HandsMath.Stays(r.kind) && r.living == GuardLiving.Beds ? Guards.MarkedBeds(r.home) : new List<Thing>();
            if (r.kind == HiredWork.Haulers) Haulers.Terms(c, r, o);
        }

        // ================= They come =================

        /// <summary>The work type and skill each kind does (null work type: a master teaches whatever their skill is).</summary>
        public static WorkTypeDef WorkTypeOf(HiredWork kind)
        {
            switch (kind)
            {
                case HiredWork.Builders: return WorkTypeDefOf.Construction;
                case HiredWork.Harvest: return WorkTypeDefOf.Growing;
                case HiredWork.Doctor: return WorkTypeDefOf.Doctor;
                case HiredWork.Tamer: return WorkTypeDefOf.Handling;
                default: return null;
            }
        }

        public static SkillDef SkillOf(ServiceContract c) => SkillOf(c.kind, c.work);

        public static SkillDef SkillOf(HiredWork kind, WorkOrder w)
        {
            switch (kind)
            {
                case HiredWork.Builders: return SkillDefOf.Construction;
                case HiredWork.Harvest: return SkillDefOf.Plants;
                case HiredWork.Doctor: return SkillDefOf.Medicine;
                case HiredWork.Tamer: return SkillDefOf.Animals;
                case HiredWork.Teacher: return w?.skill;
                default: return null;
            }
        }

        /// <summary>
        /// Their people's ordinary folk, grown, who can do the work (a few tries for one whose story allows it), with the skill
        /// the offer named (the rest of a crew a little either side of it) and a liking for it; a doctor carries their own
        /// medicine when that was the bargain.
        /// </summary>
        public static List<Pawn> MakeBand(ServiceContract c)
        {
            var list = new List<Pawn>();
            var f = c.people;
            var kind = Arrivals.PersonKind(f);
            if (kind == null) return list;
            var work = WorkTypeOf(c.kind);
            var skill = SkillOf(c);
            bool master = c.kind == HiredWork.Teacher;
            for (int i = 0; i < Mathf.Max(1, c.fighters); i++)
            {
                try
                {
                    Pawn p = null;
                    for (int tries = 0; tries < 4; tries++)
                    {
                        var made = Arrivals.Make(kind, f, master ? new FloatRange(35f, 62f) : new FloatRange(20f, 52f));
                        if (made == null) continue;
                        bool can = (work == null || !made.WorkTypeIsDisabled(work)) && (skill == null || made.skills?.GetSkill(skill) is SkillRecord rec && !rec.TotallyDisabled);
                        if (can || tries == 3)
                        {
                            p = made;
                            break;
                        }
                        Arrivals.Discard(made);
                    }
                    if (p == null) continue;
                    var r = skill != null ? p.skills?.GetSkill(skill) : null;
                    if (r != null && !r.TotallyDisabled)
                    {
                        int level = c.work?.skillOf ?? 8;
                        if (i > 0) level += Rand.RangeInclusive(-2, 1);
                        r.Level = Mathf.Clamp(level, 0, 20);
                        if (r.passion == Passion.None) r.passion = master ? Passion.Major : Passion.Minor;
                    }
                    if (c.kind == HiredWork.Doctor && c.work != null && c.work.ownMedicine) GiveMedicine(p, c.work.age, c.days);
                    list.Add(p);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hands: one of them made", e);
                }
            }
            return list;
        }

        /// <summary>The medicine a doctor brings by their age: herbs before industry, made medicine after; enough for a few doses a day.</summary>
        public static ThingDef MedicineOf(int age) => age <= 1 ? ThingDefOf.MedicineHerbal : ThingDefOf.MedicineIndustrial;

        private static void GiveMedicine(Pawn p, int age, int days)
        {
            var def = MedicineOf(age);
            if (def == null || p.inventory == null) return;
            var m = ThingMaker.MakeThing(def);
            m.stackCount = Mathf.Clamp(4 + days, 4, 14);
            p.inventory.innerContainer.TryAdd(m);
        }

        /// <summary>
        /// Their band is due: they walk in from the edge, to their camp's spot (pitched as a camp of theirs) or to the colony
        /// (housed by it). A camp that can't be pitched now is tried each hour; after half a day they take the colony's beds.
        /// </summary>
        public static void Arrive(ServiceContract c)
        {
            var home = c.home;
            var f = c.people;
            if (home == null || !Find.Maps.Contains(home) || f == null || f.defeated || f.HostileTo(Faction.OfPlayer))
            {
                c.hireEnd = HireEnd.Gone;
                Services.End(c, DealStage.Ended);
                return;
            }
            var pawns = MakeBand(c);
            if (pawns.Count == 0)
            {
                c.due = Now + GenDate.TicksPerHour;
                return;
            }
            // A few days' food of their own for a camp (the colony's beds come with a couple of days', GuardBillets.Start).
            if (c.living == GuardLiving.Camp)
                foreach (var p in pawns)
                    Hosting.Provision(p, 3f);
            Camp camp = null;
            if (c.living == GuardLiving.Camp)
            {
                camp = StartCamp(c, pawns);
                if (camp == null)
                {
                    if (c.noWaySince < 0) c.noWaySince = Now;
                    if (Now - c.noWaySince < GenDate.TicksPerHour * 12)
                    {
                        foreach (var p in pawns) Arrivals.Discard(p);
                        c.due = Now + GenDate.TicksPerHour;
                        return;
                    }
                    c.living = GuardLiving.Beds;
                    // apart: told as they come; they walk to the colony instead of pitching.
                    Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Work_NoCampSpot", Services.People(f).Named("PEOPLE")), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
                }
            }
            if (camp == null && !GuardBillets.Start(c, pawns))
            {
                foreach (var p in pawns) Arrivals.Discard(p);
                c.due = Now + GenDate.TicksPerHour;
                return;
            }
            int now = Now;
            c.pawns = pawns.ToList();
            c.fighters = pawns.Count;
            c.campId = camp?.id ?? -1;
            c.stage = DealStage.Running;
            c.came = now;
            c.settled = now;
            c.dayKey = GenDate.DaysPassed;
            c.termEnd = c.days > 0 ? now + c.days * GenDate.TicksPerDay : -1;
            c.nextPay = now + HiredMath.PayTicks(ServicePayWhen.PerDay);
            if (c.work != null) c.work.lastWorked = now;
            if (c.living == GuardLiving.Beds) c.beds = Guards.MarkedBeds(home);
            Inbox.Dirty();
            VisualTouches.BandArrives(home, pawns);
            Speech.Say(pawns[0], W("CC_Work_Line_Arrive_" + c.kind));
            int age = c.work?.age ?? Peoples.AgeOf(f);
            string body = W("CC_Work_Arrived_" + c.kind, Who(c.kind, age, pawns.Count).Named("WHO"), Services.People(f).Named("PEOPLE"),
                Price(c.kind, c.pay, c.silver, c.goods, c.count, c.work?.rate ?? 0f, c.work?.fee ?? 0, c.work).Named("PRICE"), (c.work?.skillOf ?? 0).Named("SKILL"),
                (SkillOf(c)?.label ?? "").Named("SKILLNAME"), c.days.Named("DAYS"));
            body += "\n\n" + W(camp != null ? "CC_Work_Living_Camp" : "CC_Work_Living_Beds", (camp?.place ?? "").Named("PLACE"));
            if (c.living == GuardLiving.Beds)
            {
                int beds = Guards.BedsFor(c).Sum(b => b.SleepingSlotsCount);
                if (beds < pawns.Count) body += " " + W("CC_Work_BedsShort", beds.Named("COUNT"), pawns.Count.Named("NEED"));
            }
            body += "\n\n" + W("CC_Work_NotYours");
            Tell.Letter(NewsKind.World, Importance.Important, home, W("CC_Work_ArrivedLabel_" + c.kind, Services.People(f).Named("PEOPLE")), body, LetterDefOf.PositiveEvent,
                new LookTargets(pawns.Cast<Thing>()), f);
        }

        /// <summary>Their camp, at the colony's spot where it still holds one, else where they see fit, walking in from the edge nearest it.</summary>
        private static Camp StartCamp(ServiceContract c, List<Pawn> pawns)
        {
            var map = c.home;
            var kind = CampKind;
            var tracker = CampTracker.Instance;
            if (kind == null || tracker == null || !CampTracker.Enabled) return null;
            try
            {
                int stay = (c.days > 0 ? c.days + 3 : 20) * GenDate.TicksPerDay;
                var usual = CampWeather.StayRange(map, stay);
                bool hot = CampWeatherMath.PitchForHeat(usual.high);
                IntVec3 center;
                if (Guards.SpotOk(map, c.spot)) center = c.spot;
                else if (!CampSite.TryFind(map, out center, hot)) return null;
                center = CampLand.SiteFor(kind, map, center, hot);
                if (!center.IsValid) return null;
                var setup = tracker.Make(map, center, CampSite.ColonyCenter(map), kind, c.people, hot, null, null, pawns);
                if (setup == null) return null;
                setup.stayTicks = stay;
                return tracker.Start(setup, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hands: their camp", e);
                return null;
            }
        }

        /// <summary>The live contract of work a camp of theirs keeps, or null.</summary>
        public static ServiceContract ContractOfCamp(Camp camp) =>
            camp == null ? null : Book?.contracts.FirstOrDefault(c => c != null && c.Live && HandsMath.Stays(c.kind) && c.campId == camp.id);

        // ================= Their hour =================

        /// <summary>
        /// Their hour: the fallen counted, their camp or group kept, the colony turned on them; the wounded; the day's spirits;
        /// the work's own hour (a lesson, what is left to build); the pay due or missed; the work done, the term kept, nothing
        /// left to do; and, rarely, one of them asking to stay.
        /// </summary>
        public static void Hour(ServiceContract c, int now)
        {
            var map = c.home;
            var f = c.people;
            if (map == null || !Find.Maps.Contains(map) || f == null)
            {
                End(c, HireEnd.Gone);
                return;
            }
            if (f.HostileTo(Faction.OfPlayer))
            {
                End(c, HireEnd.Betrayed);
                return;
            }
            var camp = Guards.CampOf(c);
            if (c.campId >= 0)
            {
                if (camp == null || camp.Hostile || camp.phase == CampPhase.Over || camp.phase == CampPhase.Leaving || camp.phase == CampPhase.Fighting)
                {
                    End(c, camp != null && (camp.Hostile || camp.phase == CampPhase.Fighting || camp.ending == "harmed" || camp.ending == "arrest") ? HireEnd.Betrayed : HireEnd.Gone);
                    return;
                }
            }
            else if (GuardBillets.Scattered(c) || !GuardBillets.Keep(c))
            {
                End(c, GuardBillets.Scattered(c) ? HireEnd.Betrayed : HireEnd.Gone);
                return;
            }
            var here = Hired.Here(c);
            int fell = HiredMath.Fell(c.fellSeen, c.fighters, Hired.Alive(c).Count);
            c.fell = fell;
            if (fell > c.fellSeen)
            {
                c.morale = HiredMath.Morale(c.morale, ServiceMath.MoraleComrade * (fell - c.fellSeen));
                c.fellSeen = fell;
                // apart: one of theirs died on the colony's land; told as it happened.
                Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_Work_Fell", Services.People(f).Named("PEOPLE")), here.Count > 0 ? new LookTargets(here[0]) : LookTargets.Invalid,
                    MessageTypeDefOf.NegativeEvent);
            }
            if (here.Count == 0)
            {
                End(c, HireEnd.Gone);
                return;
            }
            if (HiredMath.TooManyLost(c.fighters, fell))
            {
                End(c, HireEnd.Losses);
                return;
            }
            Wounded(c, now);
            Guards.Day(c, here, now);
            try
            {
                HandsWork.Hour(c, here, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hands: the work's hour", e);
            }
            if (now >= c.nextPay && !Settle(c, now) && HiredMath.UnpaidTooLong(c.missedAt, now))
            {
                End(c, HireEnd.Unpaid);
                return;
            }
            if (HandsWork.Finished(c))
            {
                End(c, HireEnd.Done);
                return;
            }
            if (HiredMath.TermOver(c.termEnd, now))
            {
                End(c, HireEnd.Kept);
                return;
            }
            if (c.kind == HiredWork.Builders && HandsMath.IdleTooLong(c.work?.lastWorked ?? -1, now))
            {
                End(c, HireEnd.Idle);
                return;
            }
            Guards.AskToStay(c, here, now, ServiceMath.HandsJoinAfterDays);
        }

        /// <summary>One of them badly hurt and untended: once a day they ask for the colony's doctor (the board and This week have the act).</summary>
        private static void Wounded(ServiceContract c, int now)
        {
            var hurt = Guards.Hurt(c);
            if (hurt.Count == 0 || c.doctorAsked >= 0 && now - c.doctorAsked < GenDate.TicksPerDay) return;
            // A travelling doctor tends their own.
            if (c.kind == HiredWork.Doctor) return;
            c.doctorAsked = now;
            Inbox.Dirty();
            // apart: their word comes to the colony; its doctor goes from the board's act or This week.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, W("CC_Work_AskDoctor", hurt[0].Named("PAWN"), Services.People(c.people).Named("PEOPLE")), new LookTargets(hurt[0]),
                MessageTypeDefOf.CautionInput);
        }

        // ================= Pay =================

        /// <summary>A payment in the contract's coin from so much silver: silver as it is, goods by their worth (rounded up).</summary>
        public static int ToCoin(ServiceContract c, int silver)
        {
            if (silver <= 0) return 0;
            if (c.pay != ServicePay.Goods || c.goods.NullOrEmpty()) return silver;
            var def = PlayCarry.DefOf(c.goods, null);
            return def == null ? silver : ServiceMath.GoodsCount(silver, def.BaseMarketValue);
        }

        /// <summary>What is earned and not yet paid, in silver: the days' wages since the last settling, and the work's or the pieces' since.</summary>
        public static int OwingSilver(ServiceContract c, int now)
        {
            if (c == null || c.stage != DealStage.Running || c.pay == ServicePay.Share && c.kind == HiredWork.Harvest) return 0;
            var w = c.work;
            int day = c.when == ServicePayWhen.PerDay ? Mathf.Max(0, c.silver) * HiredMath.DaysOwed(c.settled, now) : 0;
            return day + (w == null ? 0 : Mathf.Max(0, w.earned - w.earnedPaid));
        }

        /// <summary>What a live contract of work holds of the stores until paid, in its coin.</summary>
        public static int Owing(ServiceContract c, int now) => c.kind == HiredWork.Haulers ? Haulers.Owing(c) : ToCoin(c, OwingSilver(c, now));

        /// <summary>
        /// A payment due every few days: what was earned since the last, carried out to them when the shelves hold it, and their
        /// spirits rise; else missed once (their spirits fall, the colony is told) and tried each hour. False while unpaid.
        /// </summary>
        public static bool Settle(ServiceContract c, int now)
        {
            int silver = OwingSilver(c, now);
            if (silver <= 0)
            {
                c.nextPay = now + HiredMath.PayTicks(ServicePayWhen.PerDay);
                if (c.when != ServicePayWhen.PerDay) c.settled = now;
                return true;
            }
            int n = ToCoin(c, silver);
            if (Hired.Stocked(c) < n)
            {
                if (c.missedAt < 0)
                {
                    c.missedAt = now;
                    c.morale = HiredMath.Morale(c.morale, ServiceMath.MoraleMissed);
                    Inbox.Dirty();
                    // apart: their word at the gate; they go if it stays unpaid.
                    Tell.Message(NewsKind.World, Importance.Important, c.home, W("CC_Work_Missed", Services.People(c.people).Named("PEOPLE"),
                        Services.Coin(c.pay, n, c.goods, n).Named("PRICE")), LookTargets.Invalid, MessageTypeDefOf.NegativeEvent);
                }
                return false;
            }
            Hired.PayOut(c, n);
            c.paid += n;
            if (c.work != null) c.work.earnedPaid = c.work.earned;
            c.settled = now;
            c.nextPay = now + HiredMath.PayTicks(ServicePayWhen.PerDay);
            if (c.missedAt < 0) c.morale = HiredMath.Morale(c.morale, ServiceMath.MoralePaid);
            c.missedAt = -1;
            Inbox.Dirty();
            return true;
        }

        /// <summary>The colony ends the contract: what is owed is paid, and they go in good order.</summary>
        public static void Dismiss(ServiceContract c) => End(c, HireEnd.Dismissed);

        // ================= The end =================

        /// <summary>
        /// The contract ends: what is still owed is paid (carried out to their camp's fire, or collected by their people's courier),
        /// their people remember how it went, they go (their camp struck, their group off the land, the colony's beds given back,
        /// a student's lesson ended), and the colony is told plainly what they did.
        /// </summary>
        public static void End(ServiceContract c, HireEnd end)
        {
            if (c == null || !c.Live) return;
            if (c.kind == HiredWork.Haulers)
            {
                Haulers.End(c, end);
                return;
            }
            var f = c.people;
            var map = c.home;
            int now = Now;
            c.hireEnd = end;
            int owed = end != HireEnd.Betrayed && end != HireEnd.Unpaid && c.stage == DealStage.Running ? ToCoin(c, OwingSilver(c, now)) : 0;
            var here = Hired.Here(c);
            Services.End(c, end == HireEnd.Betrayed || end == HireEnd.Unpaid ? DealStage.Broken : end == HireEnd.Kept || end == HireEnd.Done ? DealStage.Kept : DealStage.Ended);
            bool paidInFull = true;
            if (owed > 0)
            {
                int n = Mathf.Min(owed, Hired.Stocked(c));
                paidInFull = n >= owed;
                if (n > 0)
                {
                    if (c.campId >= 0 && here.Any(p => !p.Downed))
                    {
                        Hired.PayOut(c, n);
                        c.paid += n;
                    }
                    else Services.Pay(c, n, out _);
                }
                if (c.work != null) c.work.earnedPaid = c.work.earned;
                if (!paidInFull) c.stage = DealStage.Broken;
            }
            HandsWork.Ended(c);
            var kept = end == HireEnd.Done || end == HireEnd.Kept ? HireEnd.Kept : end == HireEnd.Idle ? HireEnd.Dismissed : end;
            int goodwill = HiredMath.Goodwill(kept, paidInFull);
            if (f != null && goodwill != 0 && !f.IsPlayer && f.HasGoodwill) WorldSituationWorker.Goodwill(f, goodwill, goodwill > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken);
            if (f != null && (kept == HireEnd.Kept || kept == HireEnd.Dismissed) && paidInFull) FactionMemory.Note(f, "contractKept", c.about);
            if (f != null && (end == HireEnd.Unpaid || end == HireEnd.Betrayed || !paidInFull)) FactionMemory.Note(f, "contractBroken", c.about);
            var camp = Guards.CampOf(c);
            if (camp != null && camp.Active && camp.phase != CampPhase.Leaving && camp.phase != CampPhase.Fighting)
                camp.Leave(end == HireEnd.Unpaid ? "hiredUnpaid" : end == HireEnd.Losses ? "hiredLosses" : end == HireEnd.Quit ? "hiredQuit" : "time");
            else if (c.campId < 0) GuardBillets.Leave(c, end == HireEnd.Betrayed);
            var speaker = here.FirstOrDefault(p => !p.Downed);
            if (speaker != null && end != HireEnd.Betrayed && end != HireEnd.Gone && end != HireEnd.Joined) Speech.Say(speaker, W("CC_Work_Line_End_" + EndWord(end)));
            int age = c.work?.age ?? Peoples.AgeOf(f);
            // None of them here: fallen, or alive and off the land (walked off, carried away), said apart; the last of them
            // taken into the colony is said as that (Guards.TakeIn).
            string word = end == HireEnd.Joined ? "Joined" : end == HireEnd.Gone && Hired.Alive(c).Count > 0 ? "Left" : EndWord(end);
            string text = W("CC_Work_End_" + word, Services.People(f).Named("PEOPLE"), Who(c.kind, age, c.fighters).Named("WHO"), Done(c).Named("DONE"),
                Services.Coin(c.pay, c.paid, c.goods, c.paid).Named("PAID"));
            if (c.pay == ServicePay.Share && c.work != null && c.work.shareUnits > 0) text += " " + W("CC_Work_ShareKept", c.work.shareUnits.Named("COUNT"));
            if (owed > 0 && !paidInFull) text += " " + W("CC_Hire_Short", Services.People(f).Named("PEOPLE"));
            if (camp != null && end != HireEnd.Betrayed)
                // apart: their camp's farewell letter tells the rest.
                Tell.Message(NewsKind.World, Importance.Notable, map, text, LookTargets.Invalid, end == HireEnd.Done || end == HireEnd.Kept ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent);
            else
                Tell.Letter(NewsKind.World, Importance.Notable, map, W("CC_Work_EndLabel_" + c.kind, Services.People(f).Named("PEOPLE")), text,
                    end == HireEnd.Done || end == HireEnd.Kept || end == HireEnd.Dismissed || end == HireEnd.Idle || end == HireEnd.Joined ? LetterDefOf.NeutralEvent : LetterDefOf.NegativeEvent,
                    here.Count > 0 ? new LookTargets(here.Cast<Thing>()) : LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text));
            Inbox.Dirty();
        }

        /// <summary>The endings the words know for work (others read as the nearest): done, kept, dismissed, idle, unpaid, losses, gone, betrayed.</summary>
        public static string EndWord(HireEnd end)
        {
            switch (end)
            {
                case HireEnd.Done:
                case HireEnd.Kept:
                case HireEnd.Dismissed:
                case HireEnd.Idle:
                case HireEnd.Unpaid:
                case HireEnd.Losses:
                case HireEnd.Betrayed:
                case HireEnd.Robbed:
                    return end.ToString();
                default:
                    return "Gone";
            }
        }
    }
}
