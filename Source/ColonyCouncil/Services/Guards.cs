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
    /// <summary>
    /// Guards on contract (docs/hired-work.md): a band of a few fighters of a people at peace with the colony stays on its
    /// map while the contract runs, for a season or open-ended (renewed while paid), paid by the day (settled every few
    /// days, carried out to them) or by the season (paid at its start, for less). They live in their own camp at a spot the
    /// colony picks, feeding themselves (the camps' frame, Rimfolk_Camp_GuardsOnContract, Services/GuardCamp.cs), or in the
    /// colony's beds on its meals (Services/GuardBillets.cs). They keep watch in turns, go for raiders and the beasts that
    /// threaten the colony by the game's own fighting, hold their post against a hopeless fight, are hurt and can die, tend
    /// their own and ask for the colony's doctor. Their spirits (fed, housed, paid on time, comrades lost) decide whether they
    /// renew or give up an open-ended watch. Unpaid, they go, and their people remember. Never the colony's to command; after
    /// long service and by a circumstance worth a story, one of them may rarely ask to stay (ChoiceLetter_HiredStay).
    /// </summary>
    public static class Guards
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        private static string W(string key, params NamedArgument[] args) => Hired.W(key, args);

        public static CampKindDef CampKind => DefDatabase<CampKindDef>.GetNamedSilentFail("Rimfolk_Camp_GuardsOnContract");

        // ================= Reading =================

        /// <summary>The live guards' contract a camp of theirs works for, or null.</summary>
        public static ServiceContract ContractOfCamp(Camp camp) =>
            camp == null ? null : Book?.contracts.FirstOrDefault(c => c != null && c.Live && c.kind == HiredWork.Guards && c.campId == camp.id);

        /// <summary>The live guards' contract at a home, or null.</summary>
        public static ServiceContract At(Map home) => Services.LiveAt(home, HiredWork.Guards).FirstOrDefault();

        public static Camp CampOf(ServiceContract c) => c == null || c.campId < 0 ? null : CampTracker.Instance?.ById(c.campId);

        /// <summary>The beds the colony marked for its hired guards at a home (the gizmo on a bed).</summary>
        public static List<Thing> MarkedBeds(Map home) => Marks?.Where(b => b != null && b.Spawned && b.Map == home).Cast<Thing>().ToList() ?? new List<Thing>();

        /// <summary>The beds marked for hired guards, kept by the book (a contract takes them over while it runs).</summary>
        private static List<Building_Bed> Marks => Book?.guardBeds;

        public static bool Marked(Building_Bed bed) => bed != null && Marks != null && Marks.Contains(bed);

        public static void Mark(Building_Bed bed, bool on)
        {
            var b = Book;
            if (b == null || bed == null) return;
            b.guardBeds.RemoveAll(x => x == null || x.Destroyed);
            if (on && !b.guardBeds.Contains(bed)) b.guardBeds.Add(bed);
            if (!on) b.guardBeds.Remove(bed);
            foreach (var c in b.contracts.Where(c => c != null && c.Live && c.kind == HiredWork.Guards && c.home == bed.Map)) c.beds = MarkedBeds(c.home);
        }

        // ================= They come =================

        /// <summary>Fighters of theirs as their people fight (a kind of theirs that fights), grown and up.</summary>
        public static List<Pawn> MakeBand(Faction f, int n)
        {
            var list = new List<Pawn>();
            for (int i = 0; i < Mathf.Max(1, n); i++)
            {
                try
                {
                    var p = Arrivals.Make(PeoplesD.FighterKind(f), f, new FloatRange(20f, 50f));
                    if (p != null) list.Add(p);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hired: a guard made", e);
                }
            }
            return list;
        }

        /// <summary>
        /// Their band is due: they walk in from the edge, to their camp's spot (pitched as a camp of theirs) or to the colony's
        /// gate (housed by it). A camp that can't be pitched now is tried each hour; after half a day they take the colony's
        /// beds instead, and say so.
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
            var pawns = MakeBand(f, c.fighters);
            if (pawns.Count == 0)
            {
                c.due = Now + GenDate.TicksPerHour;
                return;
            }
            Camp camp = null;
            if (c.living == GuardLiving.Camp)
            {
                camp = StartCamp(c, pawns);
                if (camp == null)
                {
                    // Since when a camp could not be pitched (the bounty's "no way" mark, unused by guards).
                    if (c.noWaySince < 0) c.noWaySince = Now;
                    if (Now - c.noWaySince < GenDate.TicksPerHour * 12)
                    {
                        foreach (var p in pawns) Arrivals.Discard(p);
                        c.due = Now + GenDate.TicksPerHour;
                        return;
                    }
                    c.living = GuardLiving.Beds;
                    // apart: told as they come; they walk to the gate instead of pitching.
                    Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Hire_NoCampSpot", Services.People(f).Named("PEOPLE")), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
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
            c.seasonMark = now;
            c.dayKey = GenDate.DaysPassed;
            c.termEnd = c.days > 0 ? now + c.days * GenDate.TicksPerDay : -1;
            // By the season the first is paid as they come; by the day, after the first few days.
            c.nextPay = c.when == ServicePayWhen.PerSeason ? now : now + HiredMath.PayTicks(c.when);
            if (c.living == GuardLiving.Beds) c.beds = MarkedBeds(home);
            Inbox.Dirty();
            VisualTouches.BandArrives(home, pawns);
            Speech.Say(pawns[0], W("CC_Hire_Line_Arrive_" + Hired.AgeWord(Peoples.AgeOf(f))));
            string body = W(camp != null ? "CC_Hire_Guards_ArrivedCamp" : "CC_Hire_Guards_ArrivedBeds", Hired.FightersOf(f).Named("FIGHTERS"), pawns.Count.Named("COUNT"),
                (camp?.place ?? "").Named("PLACE"), Hired.Price(HiredWork.Guards, c.when, c.pay, c.silver, c.goods, c.count).Named("PRICE"),
                W(c.days > 0 ? "CC_Hire_Term_Season" : "CC_Hire_Term_Open").Named("TERM"));
            if (c.living == GuardLiving.Beds)
            {
                int beds = BedsFor(c).Sum(b => b.SleepingSlotsCount);
                body += "\n\n" + W(beds >= pawns.Count ? "CC_Hire_Guards_BedsEnough" : "CC_Hire_Guards_BedsShort", beds.Named("COUNT"), pawns.Count.Named("NEED"));
            }
            body += "\n\n" + W("CC_Hire_Guards_NotYours");
            Tell.Letter(NewsKind.World, Importance.Important, home, W("CC_Hire_Guards_ArrivedLabel", Services.People(f).Named("PEOPLE")), body, LetterDefOf.PositiveEvent,
                new LookTargets(pawns.Cast<Thing>()), f);
        }

        /// <summary>A spot the colony picked that a camp can stand on: open ground, off the colony's home area and its buildings.</summary>
        public static bool SpotOk(Map map, IntVec3 c)
        {
            if (map == null || !c.IsValid || !c.InBounds(map) || !c.Standable(map) || c.Roofed(map)) return false;
            if (map.areaManager.Home != null && map.areaManager.Home[c]) return false;
            if (map.listerBuildings.allBuildingsColonist.Any(b => b.Position.InHorDistOf(c, 6f))) return false;
            return c.GetEdifice(map) == null;
        }

        /// <summary>Their camp, at the colony's spot where it still holds one, else where they see fit (CampSite), walking in from the edge nearest it.</summary>
        private static Camp StartCamp(ServiceContract c, List<Pawn> pawns)
        {
            var map = c.home;
            var kind = CampKind;
            var tracker = CampTracker.Instance;
            if (kind == null || tracker == null || !CampTracker.Enabled) return null;
            try
            {
                int stay = (c.days > 0 ? c.days + 3 : 60) * GenDate.TicksPerDay;
                var usual = CampWeather.StayRange(map, stay);
                bool hot = CampWeatherMath.PitchForHeat(usual.high);
                IntVec3 center;
                if (SpotOk(map, c.spot)) center = c.spot;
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
                CouncilLog.ErrorOnce("hired: the guards' camp", e);
                return null;
            }
        }

        /// <summary>The beds the guards in the colony's beds may use: those marked for them first, then any the colony keeps free.</summary>
        public static List<Building_Bed> BedsFor(ServiceContract c)
        {
            var map = c?.home;
            var list = new List<Building_Bed>();
            if (map == null) return list;
            bool Ours(Pawn o) => c.pawns.Contains(o);
            var like = c.pawns.FirstOrDefault(p => p != null && !p.Dead);
            foreach (var b in c.beds.OfType<Building_Bed>()) if (Hosting.Usable(b, Ours, like)) list.Add(b);
            foreach (var b in Hosting.Beds(map, Ours, like)) if (!list.Contains(b)) list.Add(b);
            return list;
        }

        // ================= Their hour =================

        /// <summary>
        /// The guards' hour: the fallen counted, a camp broken up or the colony turned on them, too many lost; a fight seen and
        /// a hopeless one held back from; the wounded; the day's spirits; the pay due or missed; the term's end, an open-ended
        /// watch's season turning; and, rarely, one of them asking to stay.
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
            var camp = CampOf(c);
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
            // Those serving less those alive (a fallen one's record may be let go with their body), never fewer than counted.
            int fell = HiredMath.Fell(c.fellSeen, c.fighters, Hired.Alive(c).Count);
            c.fell = fell;
            if (fell > c.fellSeen)
            {
                c.morale = HiredMath.Morale(c.morale, ServiceMath.MoraleComrade * (fell - c.fellSeen));
                c.fellSeen = fell;
                // apart: one of theirs fell on the colony's land; told as it happened.
                Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_Hire_Guards_Fell", Services.People(f).Named("PEOPLE")), here.Count > 0 ? new LookTargets(here[0]) : LookTargets.Invalid,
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
            Fight(c, camp, here, map);
            Wounded(c, here, map, now);
            Day(c, here, now);
            if (now >= c.nextPay && !Settle(c, now) && HiredMath.UnpaidTooLong(c.missedAt, now))
            {
                End(c, HireEnd.Unpaid);
                return;
            }
            if (HiredMath.TermOver(c.termEnd, now))
            {
                End(c, HireEnd.Kept);
                return;
            }
            if (c.days == 0 && c.seasonMark >= 0 && now - c.seasonMark >= HiredMath.SeasonDays * GenDate.TicksPerDay)
            {
                c.seasonMark = now;
                if (HiredMath.Quits(c.morale))
                {
                    End(c, HireEnd.Quit);
                    return;
                }
            }
            AskToStay(c, here, now);
        }

        // ================= A fight =================

        /// <summary>
        /// A fight on the land: they go out against it by the game's own fighting (their camp's call to arms, their group's hunt),
        /// unless it is hopeless (the attackers three times their side's strength with the colony's own fighters), when they
        /// hold their post and fight only what comes to them. Once it is over with them in it, their spirits rise.
        /// </summary>
        private static void Fight(ServiceContract c, Camp camp, List<Pawn> here, Map map)
        {
            bool threat = MapFacts.ThreatOn(map);
            if (!threat)
            {
                if (c.fightSeen)
                {
                    c.fightSeen = false;
                    c.morale = HiredMath.Morale(c.morale, ServiceMath.MoraleFight);
                }
                if (c.holding)
                {
                    c.holding = false;
                    if (camp != null && camp.LordAlive) camp.lord.ReceiveMemo(LordJob_Camp.MemoAtEase);
                }
                if (camp == null) GuardBillets.Calm(c);
                return;
            }
            c.fightSeen = true;
            if (c.holding) return;
            float enemy = EnemyPoints(map, c.people);
            float ours = here.Where(p => !p.Downed).Sum(Points) + IncidentWorker_Happening.Colonists(map).Where(p => !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent)).Sum(Points);
            if (enemy <= 0f) return;
            if (HiredMath.Hopeless(enemy, ours))
            {
                c.holding = true;
                if (camp != null)
                {
                    // Their camp's own call to arms is held back: they stand guard by their fire (CampLife.Ends reads fighting).
                    camp.fighting = true;
                    if (camp.LordAlive) camp.lord.ReceiveMemo(LordJob_Camp.MemoGuard);
                }
                else GuardBillets.Hold(c);
                // apart: told as the fight begins; they stay at their post on the map.
                Tell.Message(NewsKind.World, Importance.Important, map, W("CC_Hire_Guards_Hold", Services.People(c.people).Named("PEOPLE")), new LookTargets(here[0]),
                    MessageTypeDefOf.NeutralEvent);
                return;
            }
            if (camp == null) GuardBillets.Fight(c);
        }

        /// <summary>A pawn's strength (the game's combat power of its kind).</summary>
        private static float Points(Pawn p) => Mathf.Max(10f, p?.kindDef?.combatPower ?? 40f);

        /// <summary>The strength of those up on the land who are hostile to the colony and to the guards' people alike.</summary>
        private static float EnemyPoints(Map map, Faction f)
        {
            float n = 0f;
            foreach (var t in map.attackTargetsCache.TargetsHostileToColony)
                if (t.Thing is Pawn p && !p.Dead && !p.Downed && (f == null || p.HostileTo(f)))
                    n += Points(p);
            return n;
        }

        // ================= The wounded =================

        /// <summary>One of them badly hurt and untended: once a day they ask for the colony's doctor (the board and This week have the act).</summary>
        private static void Wounded(ServiceContract c, List<Pawn> here, Map map, int now)
        {
            var hurt = Hurt(c);
            if (hurt.Count == 0 || c.doctorAsked >= 0 && now - c.doctorAsked < GenDate.TicksPerDay) return;
            c.doctorAsked = now;
            Inbox.Dirty();
            // apart: their word comes to the colony; its doctor goes from the board's act or This week.
            Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_Hire_Guards_AskDoctor", hurt[0].Named("PAWN"), Services.People(c.people).Named("PEOPLE")), new LookTargets(hurt[0]),
                MessageTypeDefOf.CautionInput);
        }

        /// <summary>Those of them hurt enough to need a doctor: down, or bleeding, or badly hurt, with something left untended.</summary>
        public static List<Pawn> Hurt(ServiceContract c) =>
            Hired.Here(c).Where(p => p.health?.hediffSet != null && p.health.HasHediffsNeedingTend() && (p.Downed || p.health.hediffSet.BleedRateTotal > 0.1f || p.health.summaryHealth.SummaryHealthPercent < 0.6f))
                .ToList();

        /// <summary>The colony's best doctor free to go, or null.</summary>
        public static Pawn Doctor(Map map) =>
            IncidentWorker_Happening.Colonists(map).Where(p => !p.Downed && !p.Drafted && !p.WorkTagIsDisabled(WorkTags.Caring) && !p.InMentalState)
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0).FirstOrDefault();

        public static string DoctorWhyNot(ServiceContract c)
        {
            if (Hurt(c).Count == 0) return W("CC_Hire_Why_NobodyHurt");
            return Doctor(c.home) == null ? W("CC_Hire_Why_NoDoctor") : null;
        }

        /// <summary>The colony's doctor goes to their wounded with medicine from the stores (OutsiderTend): their spirits rise, and a life saved is remembered.</summary>
        public static void SendDoctor(ServiceContract c)
        {
            var doctor = Doctor(c?.home);
            var hurt = Hurt(c);
            if (doctor == null || hurt.Count == 0) return;
            if (!OutsiderTend.Send(doctor, hurt.Take(3))) return;
            c.morale = HiredMath.Morale(c.morale, ServiceMath.MoraleTended);
            if (hurt.Any(p => p.Downed)) c.debtOfLife = true;
            Inbox.Dirty();
        }

        // ================= Their day =================

        /// <summary>
        /// Their spirits, a day at a time: in their own camp they are housed and feed themselves; in the colony's beds a night
        /// on the floor or a day going hungry weighs on them (seen each hour: GuardBillets marks it).
        /// </summary>
        internal static void Day(ServiceContract c, List<Pawn> here, int now)
        {
            foreach (var p in here)
                if ((p.needs?.food?.CurLevelPercentage ?? 1f) < 0.12f)
                    c.hungryToday = true;
            int day = GenDate.DaysPassed;
            if (c.dayKey == day) return;
            if (c.dayKey >= 0)
            {
                bool camp = c.campId >= 0;
                c.morale = HiredMath.Day(c.morale, camp || !c.roughToday, c.roughToday, camp || c.fedToday, c.hungryToday);
            }
            c.dayKey = day;
            c.fedToday = c.hungryToday = c.roughToday = false;
        }

        // ================= Pay =================

        /// <summary>
        /// A payment due: by the day, the days since the last; by the season, the season's. Paid when the shelves hold it
        /// (carried out to them), and their spirits rise; else it is missed once (their spirits fall, the colony is told) and
        /// tried again each hour. False while it stays unpaid.
        /// </summary>
        public static bool Settle(ServiceContract c, int now)
        {
            int n = c.when == ServicePayWhen.PerSeason ? Hired.Payment(c) : Hired.Payment(c) * HiredMath.DaysOwed(c.settled, now);
            // A season paid ahead that would only run past the term's end: the term's last days are paid already.
            if (c.when == ServicePayWhen.PerSeason && c.termEnd >= 0 && now + GenDate.TicksPerDay >= c.termEnd)
            {
                c.nextPay = c.termEnd + GenDate.TicksPerDay;
                return true;
            }
            if (n <= 0)
            {
                c.nextPay = now + HiredMath.PayTicks(c.when);
                return true;
            }
            if (Hired.Stocked(c) < n)
            {
                if (c.missedAt < 0)
                {
                    c.missedAt = now;
                    c.morale = HiredMath.Morale(c.morale, ServiceMath.MoraleMissed);
                    Inbox.Dirty();
                    // apart: their paymaster's word at the gate; they go if it stays unpaid.
                    Tell.Message(NewsKind.World, Importance.Important, c.home, W("CC_Hire_Guards_Missed", Services.People(c.people).Named("PEOPLE"),
                        Services.Coin(c.pay, n, c.goods, n).Named("PRICE")), LookTargets.Invalid, MessageTypeDefOf.NegativeEvent);
                }
                return false;
            }
            Hired.PayOut(c, n);
            c.paid += n;
            c.settled = now;
            c.nextPay = now + HiredMath.PayTicks(c.when);
            if (c.missedAt < 0) c.morale = HiredMath.Morale(c.morale, ServiceMath.MoralePaid);
            c.missedAt = -1;
            Inbox.Dirty();
            return true;
        }

        // ================= The colony's acts =================

        /// <summary>Why the guards would not renew for another season now, or null.</summary>
        public static string RenewWhyNot(ServiceContract c)
        {
            if (c == null || c.stage != DealStage.Running || c.days <= 0) return W("CC_Hire_Why_NotRenewable");
            return HiredMath.Renews(c.morale) ? null : W("CC_Hire_Why_WontRenew", Services.People(c.people).Named("PEOPLE"));
        }

        /// <summary>Another season: the term runs a season longer, for a little less from guards in good spirits.</summary>
        public static void Renew(ServiceContract c)
        {
            if (RenewWhyNot(c) != null) return;
            c.termEnd += HiredMath.SeasonDays * GenDate.TicksPerDay;
            c.renewals++;
            if (c.pay == ServicePay.Goods) c.count = HiredMath.Renewed(c.count, c.morale);
            else c.silver = HiredMath.Renewed(c.silver, c.morale);
            Inbox.Dirty();
            var leader = Hired.Leader(c);
            if (leader != null) Speech.Say(leader, W("CC_Hire_Line_Renewed"));
            // apart: the colony's word to them, answered at once by the one who speaks for them.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, W("CC_Hire_Guards_Renewed", Services.People(c.people).Named("PEOPLE"),
                Hired.Price(HiredWork.Guards, c.when, c.pay, c.silver, c.goods, c.count).Named("PRICE")), leader != null ? new LookTargets(leader) : LookTargets.Invalid,
                MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>The colony ends the contract: what is owed is paid, and they go in good order.</summary>
        public static void Dismiss(ServiceContract c) => End(c, HireEnd.Dismissed);

        // ================= The end =================

        /// <summary>
        /// The contract ends: wages by the day still owed are paid (carried out to them, or collected by their people's courier
        /// when none of them is left here), their people remember how it went, they go (their camp struck, or their group off
        /// the land, the colony's beds given back), and the colony is told plainly.
        /// </summary>
        public static void End(ServiceContract c, HireEnd end)
        {
            if (c == null || !c.Live) return;
            var f = c.people;
            var map = c.home;
            int now = Now;
            c.hireEnd = end;
            int owed = c.when == ServicePayWhen.PerDay && end != HireEnd.Betrayed && end != HireEnd.Unpaid && c.stage == DealStage.Running
                ? Hired.Payment(c) * HiredMath.DaysOwed(c.settled, now) : 0;
            var here = Hired.Here(c);
            Services.End(c, end == HireEnd.Betrayed || end == HireEnd.Unpaid ? DealStage.Broken : end == HireEnd.Kept ? DealStage.Kept : DealStage.Ended);
            bool paidInFull = true;
            if (owed > 0)
            {
                int stocked = Hired.Stocked(c);
                int n = Mathf.Min(owed, stocked);
                paidInFull = n >= owed;
                if (n > 0)
                {
                    // Carried out to their camp's fire while they pack; a band in the colony's beds is off at once, so their
                    // people's courier comes to the gate for it (Services.Pay counts it paid).
                    if (c.campId >= 0 && here.Any(p => !p.Downed))
                    {
                        Hired.PayOut(c, n);
                        c.paid += n;
                    }
                    else Services.Pay(c, n, out _);
                }
                if (!paidInFull) c.stage = DealStage.Broken;
            }
            int goodwill = HiredMath.Goodwill(end, paidInFull);
            if (f != null && goodwill != 0 && !f.IsPlayer && f.HasGoodwill) WorldSituationWorker.Goodwill(f, goodwill, goodwill > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken);
            if (f != null && (end == HireEnd.Kept || end == HireEnd.Dismissed) && paidInFull) FactionMemory.Note(f, "contractKept", c.about);
            if (f != null && (end == HireEnd.Unpaid || end == HireEnd.Betrayed || !paidInFull)) FactionMemory.Note(f, "contractBroken", c.about);
            var camp = CampOf(c);
            if (camp != null && camp.Active && camp.phase != CampPhase.Leaving && camp.phase != CampPhase.Fighting)
            {
                camp.fighting = false;
                camp.Leave(end == HireEnd.Kept || end == HireEnd.Dismissed || end == HireEnd.Joined ? "time" : end == HireEnd.Unpaid ? "hiredUnpaid" : end == HireEnd.Losses ? "hiredLosses" : "hiredQuit");
            }
            else if (c.campId < 0) GuardBillets.Leave(c, end == HireEnd.Betrayed);
            var speaker = here.FirstOrDefault(p => !p.Downed);
            if (speaker != null && end != HireEnd.Betrayed && end != HireEnd.Gone && end != HireEnd.Joined) Speech.Say(speaker, W("CC_Hire_Line_End_" + end));
            // "Came": those serving and those who joined the colony.
            string text = W("CC_Hire_Guards_End_" + end, Services.People(f).Named("PEOPLE"), HiredMath.Came(c.fighters, c.joined).Named("COUNT"), c.fell.Named("FELL"),
                Services.Coin(c.pay, c.paid, c.goods, c.paid).Named("PAID"));
            if (owed > 0 && !paidInFull) text += " " + W("CC_Hire_Short", Services.People(f).Named("PEOPLE"));
            // Their camp's own farewell letter tells their going; the end of a band in the colony's beds is a letter of its own.
            if (camp != null && end != HireEnd.Betrayed)
                // apart: their camp's farewell letter tells the rest.
                Tell.Message(NewsKind.World, Importance.Notable, map, text, LookTargets.Invalid, end == HireEnd.Kept ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent);
            else
                Tell.Letter(NewsKind.World, Importance.Notable, map, W("CC_Hire_Guards_EndLabel", Services.People(f).Named("PEOPLE")), text,
                    end == HireEnd.Kept || end == HireEnd.Dismissed || end == HireEnd.Joined ? LetterDefOf.NeutralEvent : LetterDefOf.NegativeEvent,
                    here.Count > 0 ? new LookTargets(here.Cast<Thing>()) : LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text));
            Inbox.Dirty();
        }

        // ================= One of them asks to stay =================

        /// <summary>
        /// Rarely, one of them asks to stay with the colony: after long service, in good spirits, with a circumstance worth a
        /// story (a bond with one of the colony, their own people gone, a life the colony's doctor saved), once a week at the
        /// knob's small chance, once a contract and once in a long while at the colony. A letter asks; never for pay. Hired
        /// work and skills ask after fewer days of service (<paramref name="afterDays"/>: most work takes less than a season).
        /// </summary>
        internal static void AskToStay(ServiceContract c, List<Pawn> here, int now, float afterDays = ServiceMath.JoinAfterDays)
        {
            var b = Book;
            if (b == null || c.came < 0 || GenLocalDate.HourOfDay(c.home) != 18 || GenDate.DaysPassed % 7 != (c.id % 7)) return;
            float served = (now - c.came) / (float)GenDate.TicksPerDay;
            Pawn who = null, friend = null;
            string why = null;
            foreach (var p in here.Where(p => !p.Downed && !p.DevelopmentalStage.Juvenile()))
            {
                if (p.Faction == null || p.Faction.defeated) { who = p; why = "PeopleGone"; break; }
                var bond = IncidentWorker_Happening.Colonists(c.home).Where(x => x.relations != null).OrderByDescending(x => x.relations.OpinionOf(p)).FirstOrDefault();
                if (bond != null && HiredMath.Bond(bond.relations.OpinionOf(p)) && HiredMath.Bond(p.relations?.OpinionOf(bond) ?? 0)) { who = p; friend = bond; why = "Bond"; break; }
            }
            if (who == null && c.debtOfLife)
            {
                who = here.FirstOrDefault(p => !p.Downed);
                why = "DebtOfLife";
            }
            if (who == null || !HiredMath.MayAskToStay(served, c.morale, true, c.stayAsked, b.lastStayAsk, now, afterDays) || !HiredMath.JoinRoll(Rand.Value)) return;
            c.stayAsked = true;
            b.lastStayAsk = now;
            ChoiceLetter_HiredStay.Send(c, who, friend, why);
        }

        /// <summary>
        /// The colony takes them in: they leave the band and join it (the camps' and visitors' own way of joining). Counted as
        /// joined, never as fallen; the last of them taken in (a doctor, a master or a tamer comes alone), the contract is over.
        /// </summary>
        public static void TakeIn(ServiceContract c, Pawn p)
        {
            if (c == null || p == null || p.Dead || !p.Spawned) return;
            c.pawns.Remove(p);
            c.fighters = HiredMath.ServingAfterJoin(c.fighters);
            c.joined++;
            Hosting.GiveBack(p, c.home);
            var camp = CampOf(c);
            if (camp != null && camp.Has(p) && !camp.joined.Contains(p)) camp.joined.Add(p);
            Arrivals.Join(p, c.home);
            Inbox.Dirty();
            if (c.Live && Hired.Alive(c).Count == 0)
            {
                if (HandsMath.IsHands(c.kind)) Hands.End(c, HireEnd.Joined);
                else End(c, HireEnd.Joined);
            }
        }
    }
}
