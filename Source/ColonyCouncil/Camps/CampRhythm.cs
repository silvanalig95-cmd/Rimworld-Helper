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
    public static class CampRhythmDefOf
    {
        public static JobDef Rimfolk_CampTalk;
        public static JobDef Rimfolk_CampStories;
        public static JobDef Rimfolk_CampListen;
        public static JobDef Rimfolk_CampKeepWatch;
        public static JobDef Rimfolk_CampWalkRound;
        public static JobDef Rimfolk_CampTendFire;
        public static JobDef Council_CampPray;

        static CampRhythmDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(CampRhythmDefOf));
        }
    }

    /// <summary>
    /// Each person's own rhythm (NpcRhythmMath.Of): from who they are and their traits, worked out once a day and kept for
    /// the session, never saved (the same person always gets the same rhythm).
    /// </summary>
    public static class NpcRhythms
    {
        private sealed class Entry
        {
            public NpcRhythm rhythm;
            public RhythmTraits traits;
            public bool devout, scoffer;
            public int at;
            public NpcApts apts;
        }

        private static Game game;
        private static readonly Dictionary<int, Entry> cache = new Dictionary<int, Entry>();

        private static Entry Get(Pawn p)
        {
            if (game != Current.Game)
            {
                game = Current.Game;
                cache.Clear();
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            if (cache.TryGetValue(p.thingIDNumber, out var e) && now >= e.at && now - e.at < GenDate.TicksPerDay) return e;
            if (cache.Count > 600) cache.Clear();
            var t = TraitsOf(p.story?.traits);
            e = new Entry { traits = t, rhythm = NpcRhythmMath.Of(p.thingIDNumber, t), at = now, apts = ReadApts(p) };
            try
            {
                e.devout = Worship.Devout(p);
                e.scoffer = Worship.Scoffer(p);
            }
            catch
            {
                // A faith that can't be read: neither.
            }
            cache[p.thingIDNumber] = e;
            return e;
        }

        /// <summary>The traits that set a rhythm apart, by the game's own trait names (a mod's trait of the same name counts too).</summary>
        private static RhythmTraits TraitsOf(TraitSet traits)
        {
            var t = new RhythmTraits();
            if (traits?.allTraits == null) return t;
            foreach (var tr in traits.allTraits)
            {
                switch (tr?.def?.defName)
                {
                    case "NightOwl":
                        t.nightOwl = true;
                        break;
                    case "QuickSleeper":
                        t.quickSleeper = true;
                        break;
                    case "Gourmand":
                        t.gourmand = true;
                        break;
                    case "Ascetic":
                        t.ascetic = true;
                        break;
                    case "Industriousness":
                        t.industry = tr.Degree;
                        break;
                    case "Kind":
                        if (t.social == 0) t.social = 1;
                        t.kind = true;
                        break;
                    case "Abrasive":
                        t.social = -1;
                        t.abrasive = true;
                        break;
                    case "Recluse":
                    case "Psychopath":
                        t.social = -1;
                        break;
                    case "Greedy":
                        t.greedy = true;
                        break;
                }
            }
            return t;
        }

        /// <summary>Their aptitudes and passions, read once a day with their rhythm (NPC mind 2).</summary>
        private static NpcApts ReadApts(Pawn p)
        {
            var a = new NpcApts();
            if (p.skills == null) return a;
            try
            {
                (float apt, int passion) Of(SkillDef def)
                {
                    var r = def == null ? null : p.skills.GetSkill(def);
                    if (r == null) return (-1f, 0);
                    return r.TotallyDisabled ? (0f, 0) : (NpcRhythmMath.Apt(r.Level, (int)r.passion), (int)r.passion);
                }
                var shoot = Of(SkillDefOf.Shooting);
                var melee = Of(SkillDefOf.Melee);
                a.fight = Math.Max(shoot.apt, melee.apt);
                (a.art, a.artPassion) = Of(SkillDefOf.Artistic);
                (a.mind, a.mindPassion) = Of(SkillDefOf.Intellectual);
                (a.social, _) = Of(SkillDefOf.Social);
                (a.animals, a.animalsPassion) = Of(SkillDefOf.Animals);
                (a.craft, a.craftPassion) = Of(SkillDefOf.Crafting);
                a.craftLevel = p.skills.GetSkill(SkillDefOf.Crafting) is SkillRecord c && !c.TotallyDisabled ? c.Level : -1;
            }
            catch
            {
                // Skills that can't be read: nothing known of them.
            }
            return a;
        }

        public static NpcRhythm Of(Pawn p) => p == null ? NpcRhythmMath.Of(0, default) : Get(p).rhythm;

        public static RhythmTraits TraitsOf(Pawn p) => p == null ? default : Get(p).traits;

        /// <summary>Their aptitudes and passions (NpcRhythmMath.Apt; -1 where nothing is known).</summary>
        public static NpcApts AptsOf(Pawn p) => p == null ? new NpcApts() : Get(p).apts ?? new NpcApts();

        public static bool Devout(Pawn p) => p != null && Get(p).devout;

        public static bool Scoffer(Pawn p) => p != null && Get(p).scoffer;

        /// <summary>The clock on the map, in hours with their fraction.</summary>
        public static float Clock(Map map) => map == null ? 12f : GenLocalDate.HourFloat(map);

        /// <summary>The part of their own day it is for someone (NpcRhythmMath.PartOf).</summary>
        public static CampHour PartOf(Pawn p) => p?.Map == null ? CampHour.Work : NpcRhythmMath.PartOf(Clock(p.Map), Of(p));

        /// <summary>The hour as they live it (NpcRhythmMath.OwnHour), for rules read by the hour.</summary>
        public static int OwnHour(Pawn p) => p?.Map == null ? 12 : (int)NpcRhythmMath.OwnHour(Clock(p.Map), Of(p));
    }

    /// <summary>
    /// A group's change of plan (called to a fight, standing guard, at ease again) reaching each of them in their own time
    /// (NpcRhythmMath.JoinDelay): the leader and those whose moment comes first drop what they were at at once, the rest
    /// over the spread, woken first when <see cref="wake"/>; in place of the game's ending everyone's work on the same tick.
    /// Who is still to hear of it is kept with their camp, unsaved: after a load they carry on until their work ends.
    /// </summary>
    public class TransitionAction_InTurn : TransitionAction
    {
        private readonly int spread;
        private readonly bool wake;

        public TransitionAction_InTurn(int spread, bool wake = false)
        {
            this.spread = spread;
            this.wake = wake;
        }

        public override void DoAction(Transition trans)
        {
            var lord = trans?.target?.lord;
            if (lord == null) return;
            var camp = CampTracker.Instance?.All.FirstOrDefault(c => c.lord == lord);
            int now = Find.TickManager.TicksGame;
            foreach (var p in lord.ownedPawns.ToList())
            {
                if (p == null || p.Dead) continue;
                int delay = camp == null || !p.RaceProps.Humanlike ? 0 : NpcRhythmMath.JoinDelay(p.thingIDNumber, now / GenDate.TicksPerHour, spread, p == camp.leader);
                try
                {
                    if (delay < Sched.RareTicks / 2) Camp.TellNow(p, wake);
                    else camp.TellLater(p, now + delay, wake);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp: the change of plan in turn", e);
                }
            }
        }
    }

    // How each of a camp's people decides what to do (the player's request, 2 December 2026; NpcRhythmMath): their needs
    // and their turn at the watch first, by their own rhythm; then a doing of their choosing among what is open to them,
    // held a while; the group's moments joined at each one's own pace. What each is about is kept for the session, unsaved:
    // after a load each chooses again as their work ends.
    public partial class Camp
    {
        private struct Held
        {
            public CampDoing doing;
            public int until;
        }

        /// <summary>The camp's look at itself, every 250 ticks: what all of them read when they choose.</summary>
        private sealed class Snapshot
        {
            public int tick = -99999;
            public bool build, chores, cookDue, toDress, labour, market, fire, herd, rain, games;
            public int children;
            public float temperature;
            /// <summary>The best cook among them up and about.</summary>
            public Pawn cook;
            /// <summary>Their grown-ups up and about (not their trader), in a fixed order, for the turns at the watch.</summary>
            public readonly List<Pawn> watchOrder = new List<Pawn>();
            /// <summary>How many of them are at each doing (by <see cref="CampDoing"/>).</summary>
            public int[] counts = new int[NpcRhythmMath.Count];
        }

        private sealed class Turn
        {
            public Pawn p;
            public int at;
            public Job job;
            /// <summary>When the change of plan was made: work they took up since is already the new plan's.</summary>
            public int from;
            public bool wake;
        }

        [Unsaved] private Dictionary<int, Held> doings;
        [Unsaved] private Snapshot snap;
        [Unsaved] private List<Turn> turns;
        /// <summary>When they last found no chores at all (not looked for again for an hour), and when they began to pack.</summary>
        [Unsaved] private int noChoresAt = -99999, packNoticed = -1;

        /// <summary>What this one of them is about now (None when nothing, or its while is long up).</summary>
        public CampDoing DoingOf(Pawn p)
        {
            if (p == null || doings == null || !doings.TryGetValue(p.thingIDNumber, out var h)) return CampDoing.None;
            return Now < h.until + GenDate.TicksPerHour / 2 ? h.doing : CampDoing.None;
        }

        private void Hold(Pawn p, CampDoing d, int until)
        {
            doings ??= new Dictionary<int, Held>();
            if (doings.Count > 80) doings.Clear();
            var s = snap;
            if (s != null)
            {
                var was = DoingOf(p);
                if (was != CampDoing.None && s.counts[(int)was] > 0) s.counts[(int)was]--;
                if (d != CampDoing.None) s.counts[(int)d]++;
            }
            doings[p.thingIDNumber] = new Held { doing = d, until = until };
        }

        /// <summary>A need or a turn met now: noted, so the others know what they are at.</summary>
        internal Job Doing(Pawn p, CampDoing d, Job job)
        {
            if (job != null) Hold(p, d, Now + NpcRhythmMath.HoldTicks(d, 0.5));
            return job;
        }

        // ---------------- The camp's look at itself ----------------

        private Snapshot LookNow()
        {
            if (snap == null || Now - snap.tick >= 300 || Now < snap.tick) LookRound();
            return snap;
        }

        /// <summary>The camp's look at itself (each 250 ticks, CampLife.Tick250): what is open, who is about, who is at what.</summary>
        internal void LookRound()
        {
            snap ??= new Snapshot();
            var s = snap;
            s.tick = Now;
            if (map == null) return;
            var here = Here;
            s.children = here.Count(p => p.DevelopmentalStage.Juvenile());
            s.watchOrder.Clear();
            s.watchOrder.AddRange(here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && p != trader).OrderBy(p => p.thingIDNumber));
            s.build = BuildWork();
            s.chores = Now - noChoresAt >= GenDate.TicksPerHour
                       && (kills.Any(k => k?.Corpse is Corpse c && c.Spawned && !c.Position.InHorDistOf(KillSpot, 2.5f)) || FireLow() != null);
            s.cookDue = lastCookDay != GenDate.DaysPassed && GenLocalDate.HourOfDay(map) >= 16;
            s.toDress = (ButchersByDay || GenLocalDate.HourOfDay(map) >= 17) && KillsAtCamp().Any(c => !RottableUtility.IsDessicated(c));
            // The land's share for the day, then the rest of the working day (their benches, beasts, garden, the camp's keeping), looked at each hour (CampWorkday.cs).
            s.labour = dayHunts < huntsToday || dayChops < chopsToday || dayMines < minesToday || dayGathers < gathersToday || dayFish < fishToday || moreWork;
            s.games = Standing("games") != null;
            s.market = VisitorTrade.On && phase == CampPhase.Living && !Hostile && (holding || marketBuys < VisitorTradeMath.CampBuys) && (marketNext < 0 || Now >= marketNext);
            s.fire = Burning(Fire);
            s.herd = herd.Any(a => a != null && a.Spawned && !a.Dead && a.Map == map);
            s.temperature = map.mapTemperature.OutdoorTemp;
            s.rain = map.weatherManager.RainRate > 0.1f || map.weatherManager.SnowRate > 0.1f;
            s.cook = here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Cooking))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0).ThenBy(p => p.thingIDNumber).FirstOrDefault();
            Array.Clear(s.counts, 0, s.counts.Length);
            foreach (var p in here)
            {
                var d = DoingOf(p);
                if (d != CampDoing.None) s.counts[(int)d]++;
            }
            if (packingFor == null) packNoticed = -1;
            WakeWatch(s);
        }

        /// <summary>The one whose turn at the night's watch has come is woken for it, once rested enough (the watcher before wakes them).</summary>
        private void WakeWatch(Snapshot s)
        {
            if (s.watchOrder.Count < NpcRhythmMath.MinWatchAdults) return;
            int hour = GenLocalDate.HourOfDay(map);
            if (hour >= 6 && hour < 21) return;
            foreach (var p in s.watchOrder)
            {
                if (p.Awake() || (p.needs?.rest?.CurLevelPercentage ?? 0f) <= NpcRhythmMath.WakeForWatch || !OnWatchNow(p, hour)) continue;
                try
                {
                    RestUtility.WakeUp(p);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp: woken for the watch", e);
                }
            }
        }

        private static bool Burning(Thing fire)
        {
            if (fire == null || !fire.Spawned) return false;
            var fuel = fire.TryGetComp<CompRefuelable>();
            return fuel == null || fuel.HasFuel;
        }

        /// <summary>Their fire burning low (below four fifths of its fuel), with nobody at it already, or null.</summary>
        internal Building FireLow()
        {
            var fire = Fire;
            var fuel = fire?.TryGetComp<CompRefuelable>();
            if (fuel == null || fuel.FuelPercentOfMax >= 0.8f) return null;
            return Here.Any(o => o.CurJobDef == CampRhythmDefOf.Rimfolk_CampTendFire) ? null : fire;
        }

        // ---------------- What one of them knows as they choose ----------------

        private static float AptOf(Pawn p, SkillDef skill)
        {
            var r = p.skills?.GetSkill(skill);
            if (r == null || r.TotallyDisabled) return 0f;
            return NpcRhythmMath.Apt(r.Level, (int)r.passion);
        }

        /// <summary>Their aptitude for the camp's day work: the best of their skills for the work it does.</summary>
        private float LabourApt(Pawn p)
        {
            int best = -1;
            foreach (var w in CampDayMath.Order(kind?.works, x => SkillFor(p, x)))
                if (w != CampLabour.Haul && w != CampLabour.Mend)
                    best = Math.Max(best, SkillFor(p, w));
            return NpcRhythmMath.Apt(best, 0);
        }

        /// <summary>The most worn of their own clothes (below four fifths), or null.</summary>
        internal static Apparel OwnWorn(Pawn p)
        {
            Apparel worst = null;
            float least = 1f;
            var worn = p.apparel?.WornApparel;
            if (worn == null) return null;
            foreach (var a in worn)
            {
                if (a?.def == null || !a.def.useHitPoints || !IdleHoursMath.Worn(a.HitPoints, a.MaxHitPoints)) continue;
                float share = (float)a.HitPoints / Mathf.Max(1, a.MaxHitPoints);
                if (share >= least) continue;
                least = share;
                worst = a;
            }
            return worst;
        }

        /// <summary>At something one may join: by the fire, talking, at a pastime, out walking, or wandering about.</summary>
        private static bool AtLeisure(Pawn o)
        {
            var d = o.CurJobDef;
            return d == null || d == JobDefOf.GotoWander || d == JobDefOf.Wait_Wander || d == CampDefOf.Council_CampSit || d == CampRhythmDefOf.Rimfolk_CampTalk
                   || d == CampRhythmDefOf.Rimfolk_CampWalkRound || d == IdleDefOf.Rimfolk_IdlePipe || d == IdleDefOf.Rimfolk_IdleSing || d == IdleDefOf.Rimfolk_IdleCarve;
        }

        /// <summary>
        /// The grown-up of theirs at leisure, awake and near enough to join, that they'd most like to: the nearest, those they
        /// like as if nearer, never one they keep away from (NpcMindMath.CompanionScore); none: null.
        /// </summary>
        private Pawn Companion(Pawn p)
        {
            Pawn best = null;
            float bestS = 18f;
            foreach (var o in members)
            {
                if (o == null || o == p || o.Dead || !o.Spawned || o.Map != map || o.GetLord() != lord) continue;
                if (o.DevelopmentalStage.Juvenile() || o.Downed || !o.Awake() || o.InMentalState || !AtLeisure(o)) continue;
                float d = o.Position.DistanceToSquared(p.Position);
                if (d >= 18f * 18f) continue;
                float s = NpcMind.CompanyScore(p, o, false);
                if (s >= bestS || !p.CanReach(o, PathEndMode.Touch, Danger.Some)) continue;
                best = o;
                bestS = s;
            }
            return best;
        }

        private int[] OthersFor(Pawn p, Snapshot s)
        {
            var o = (int[])s.counts.Clone();
            var own = DoingOf(p);
            if (own != CampDoing.None && o[(int)own] > 0) o[(int)own]--;
            return o;
        }

        private CamperFacts FactsFor(Pawn p, CampHour part)
        {
            var s = LookNow();
            var t = NpcRhythms.TraitsOf(p);
            bool child = p.DevelopmentalStage.Juvenile();
            bool canTalk = p.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false;
            var f = new CamperFacts
            {
                seed = p.thingIDNumber,
                part = part,
                child = child,
                settingUp = phase == CampPhase.Building,
                living = phase == CampPhase.Living,
                afterRoad = arrivedTick >= 0 && Now - arrivedTick < NpcRhythmMath.AfterRoadHours * GenDate.TicksPerHour,
                food = p.needs?.food?.CurLevelPercentage ?? 1f,
                rest = p.needs?.rest?.CurLevelPercentage ?? 1f,
                temperature = s.temperature,
                rain = s.rain,
                industry = t.industry,
                social = t.social,
                devout = NpcRhythms.Devout(p),
                scoffer = NpcRhythms.Scoffer(p),
                fights = kind?.fights ?? false,
                aptBuild = CampWork.CanBuild(p) ? AptOf(p, SkillDefOf.Construction) : 0f,
                aptCook = p.WorkTagIsDisabled(WorkTags.Cooking) ? 0f : AptOf(p, SkillDefOf.Cooking),
                aptCraft = p.WorkTagIsDisabled(WorkTags.Crafting) ? 0f : AptOf(p, SkillDefOf.Crafting),
                aptAnimals = child ? 0.7f : p.WorkTypeIsDisabled(WorkTypeDefOf.Handling) ? 0f : AptOf(p, SkillDefOf.Animals),
                aptFight = Mathf.Max(AptOf(p, SkillDefOf.Shooting), AptOf(p, SkillDefOf.Melee)),
                aptTalk = canTalk ? Mathf.Max(0.7f, AptOf(p, SkillDefOf.Social)) : 0f,
                aptLabour = child ? 0f : LabourApt(p),
                canHaul = !p.WorkTagIsDisabled(WorkTags.Hauling),
                bestCook = p == s.cook,
                buildWork = s.build,
                choresWaiting = s.chores,
                cookDue = s.cookDue,
                toDress = s.toDress,
                labourOpen = s.labour,
                marketOpen = s.market,
                fire = s.fire,
                herd = s.herd,
                children = s.children > (child ? 1 : 0),
                companions = !child && Companion(p) != null,
                games = !child && s.games,
                worn = !child && OwnWorn(p) != null,
                weapon = p.equipment?.Primary != null,
                trader = p == trader && kind?.task != null,
                ownWork = kind != null && (kind.work != null || kind.Worker != null || kind.task != null),
                others = OthersFor(p, s)
            };
            // Who they are and how they feel, and the thing they came for (NPC mind 2).
            NpcMind.Fill(f, p);
            return f;
        }

        // ---------------- Their choice ----------------

        /// <summary>
        /// What they do next of their own choosing (CampWork.JobFor asks, once their needs, their turn and what they were
        /// sent to do are seen to): what they are about goes on while it holds (NpcRhythmMath.Keeps); else a doing drawn by
        /// its weight among what is open to them, held a while; a seat by their fire when nothing they'd choose can be done
        /// now. <paramref name="hour"/> is the hour as they live it.
        /// </summary>
        internal Job Chosen(Pawn p, int hour, CampHour part)
        {
            int now = Now;
            var f = FactsFor(p, part);
            var held = doings != null && doings.TryGetValue(p.thingIDNumber, out var h) ? h : default;
            if (held.doing != CampDoing.None && NpcRhythmMath.Keeps(held.doing, held.until, now, f))
            {
                var job = CampWork.JobOf(this, p, held.doing, hour, f);
                if (job != null) return job;
            }
            // Now and then the thing they came for, or an old face of the colony's to greet (NpcMind.CampWantJob).
            var want = NpcMind.CampWantJob(this, p, part);
            if (want != null)
            {
                Hold(p, CampDoing.Pastime, now + NpcRhythmMath.HoldTicks(CampDoing.Pastime, Rand.Value));
                return want;
            }
            var w = NpcRhythmMath.Weights(f);
            if (held.doing != CampDoing.None) w[(int)held.doing] *= NpcRhythmMath.Again(held.doing, f);
            for (int tries = 0; tries < 6; tries++)
            {
                var d = NpcRhythmMath.Pick(w, Rand.Value);
                if (d == CampDoing.None) break;
                Job job = null;
                try
                {
                    job = CampWork.JobOf(this, p, d, hour, f);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp doing " + d, e);
                }
                if (job != null)
                {
                    Hold(p, d, now + NpcRhythmMath.HoldTicks(d, Rand.Value));
                    return job;
                }
                w[(int)d] = 0f;
            }
            // Nothing they'd choose can be done just now: a seat by their fire, by night too (up and rested, they sat it out
            // by the fire rather than wandering about the camp: NPC mind 2, "never nothing").
            var sit = CampWork.FireJob(this, p);
            if (sit != null)
            {
                Hold(p, CampDoing.Fire, now + GenDate.TicksPerHour / 2);
                return sit;
            }
            Hold(p, CampDoing.None, now);
            return null;
        }

        /// <summary>No chores found at all just now: not looked for again for an hour.</summary>
        internal void NoChores() => noChoresAt = Now;

        // ---------------- Turns and the group's moments ----------------

        /// <summary>Their turn at the night's watch now (NpcRhythmMath.OnWatch): a camp living here, of three grown-ups or more, not a kind keeping its own watch or sheltering in the colony.</summary>
        public bool OnWatchNow(Pawn p, int hour)
        {
            if (kind == null || map == null || phase != CampPhase.Living || Hostile || holding || kind.work == "watch" || shelterDay >= 0) return false;
            var s = LookNow();
            int day = GenLocalDate.Year(map) * GenDate.DaysPerYear + GenLocalDate.DayOfYear(map);
            return NpcRhythmMath.OnWatch(s.watchOrder.IndexOf(p), s.watchOrder.Count, hour, day);
        }

        /// <summary>The one grown-up who keeps the children while the rest pack: the most sociable, not their leader or trader.</summary>
        private Pawn ChildMinder()
        {
            var s = LookNow();
            if (!NpcRhythmMath.MindsChildren(s.children > 0, s.watchOrder.Count)) return null;
            return s.watchOrder.Where(p => p != leader).OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).ThenBy(p => p.thingIDNumber).FirstOrDefault();
        }

        /// <summary>
        /// Packing up: each joins at their own pace over a quarter of their packing hours (an hour at most), the leader at
        /// once; the one keeping the children joins last. Until then they go on with what they were about.
        /// </summary>
        public bool JoinsPacking(Pawn p)
        {
            if (packingFor == null || p == null) return false;
            int now = Now;
            if (packNoticed < 0 || packNoticed > now) packNoticed = now;
            int spread = NpcRhythmMath.PackSpread(packUntil - packNoticed);
            int delay = NpcRhythmMath.JoinDelay(p.thingIDNumber, packNoticed / GenDate.TicksPerHour, spread, p == leader);
            if (p == ChildMinder()) delay += spread;
            return now - packNoticed >= delay;
        }

        /// <summary>Just at their spot: each takes it in a moment before setting to, over a spread of minutes (the leader at once).</summary>
        public bool TakingItIn(Pawn p)
        {
            if (phase != CampPhase.Building || arrivedTick < 0) return false;
            int since = Now - arrivedTick;
            return since >= 0 && since < NpcRhythmMath.JoinDelay(p.thingIDNumber, arrivedTick / GenDate.TicksPerHour, NpcRhythmMath.ArriveSpread, p == leader);
        }

        /// <summary>The group's change of plan reaches them now: woken if asked, and what they were at dropped.</summary>
        public static void TellNow(Pawn p, bool wake)
        {
            if (p == null || p.Dead || !p.Spawned) return;
            if (wake && !p.Awake()) RestUtility.WakeUp(p);
            if (p.jobs?.curJob != null) p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }

        /// <summary>The group's change of plan reaches them at <paramref name="at"/> (Tick250 tells them).</summary>
        public void TellLater(Pawn p, int at, bool wake)
        {
            turns ??= new List<Turn>();
            turns.RemoveAll(t => t.p == p && t.job == null);
            turns.Add(new Turn { p = p, at = at, wake = wake, from = Now });
        }

        /// <summary>
        /// One of them joining a moment of the group's (a rite, kneeling at a place of their god, a dance): the first at once,
        /// the others over a spread of minutes (NpcRhythmMath.JoinDelay), each finishing what they were at first. False when
        /// the job can't be given.
        /// </summary>
        public bool JoinInTurn(Pawn p, Job job, int order, int spread = NpcRhythmMath.MomentSpread)
        {
            if (p == null || job == null || p.jobs == null) return false;
            int delay = NpcRhythmMath.JoinDelay(p.thingIDNumber, Now / GenDate.TicksPerHour + order, spread, order == 0);
            if (delay < Sched.RareTicks / 2)
            {
                p.jobs.StartJob(job, JobCondition.InterruptOptional, null, true, true);
                return true;
            }
            turns ??= new List<Turn>();
            turns.Add(new Turn { p = p, at = Now + delay, job = job });
            return true;
        }

        /// <summary>Those whose moment has come hear of the change of plan or join the group's moment (Tick250).</summary>
        internal void Turns()
        {
            if (turns == null || turns.Count == 0) return;
            int now = Now;
            for (int i = turns.Count - 1; i >= 0; i--)
            {
                var t = turns[i];
                if (now < t.at && t.at - now < GenDate.TicksPerHour * 2) continue;
                turns.RemoveAt(i);
                var p = t.p;
                if (p == null || p.Dead || !p.Spawned || p.Map != map || !Has(p)) continue;
                try
                {
                    // Work taken up since the change of plan is already the new plan's: left as it is (woken all the same).
                    if (t.job == null)
                    {
                        if (p.CurJob == null || p.CurJob.startTick < t.from) TellNow(p, t.wake);
                        else if (t.wake && !p.Awake()) RestUtility.WakeUp(p);
                    }
                    else if (!p.Downed && !p.InMentalState && p.Awake() && LordAlive && p.GetLord() == lord) p.jobs.StartJob(t.job, JobCondition.InterruptOptional, null, true, true);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp: one of them joins in", e);
                }
            }
        }

        // ---------------- At something of their own (the visitors' idle jobs, IdleHours) ----------------

        /// <summary>
        /// A stint of theirs at their own camp still holds (IdleHours.Still asks, for the visitors' jobs they borrow: a game of
        /// cards, mending, seeing to a weapon, sparring, a pipe, a song, whittling, an animal brushed down, a child at play):
        /// the camp stands and is at peace, no threat on the map, not their time to pack, not starving or worn out.
        /// </summary>
        public bool StintHolds(Pawn p, IdleDoing d)
        {
            if (!Settled || Hostile || map == null || p == null || p.Map != map || !LordAlive || p.GetLord() != lord) return false;
            if (CampHarm.RealThreatOn(map, faction)) return false;
            if (packingFor != null && !p.DevelopmentalStage.Juvenile() && JoinsPacking(p)) return false;
            if ((p.needs?.food?.CurLevelPercentage ?? 1f) < NpcRhythmMath.Starving) return false;
            if ((p.needs?.rest?.CurLevelPercentage ?? 1f) < 0.15f && d != IdleDoing.Nap && d != IdleDoing.Sleep) return false;
            return true;
        }

        // ---------------- Their doings' jobs ----------------

        /// <summary>A spot near their fire to sit at, facing it.</summary>
        private Job AtFire(JobDef def, Pawn p) => def == null ? null : JobMaker.MakeJob(def, CampWork.SitCell(this, p), FireCell);

        /// <summary>A talk with one of their own at leisure near them: over to them, a while at their side.</summary>
        internal Job TalkJob(Pawn p)
        {
            var o = Companion(p);
            return o == null ? null : JobMaker.MakeJob(CampRhythmDefOf.Rimfolk_CampTalk, o);
        }

        /// <summary>
        /// A game: at their own game in the camp where one stands (horseshoes thrown at the pin, a board at the table: the
        /// visitors' own play at a joy building, CampWorkday.cs), now and then or with nobody to play cards with; else cards,
        /// dice or stones with one of their own at leisure (the visitors' own game, their people's form of it).
        /// </summary>
        internal Job GameJob(Pawn p)
        {
            // Now and then one of the colony's games near them, free while nobody of the colony wants it (NPC mind 3, point 11).
            if (NpcMind.On && phase == CampPhase.Living && Rand.Chance(NpcShopMath.ColonyGameChance))
            {
                var colony = IdleHours.WantJob(p, IdleDoing.Game, null, NpcShopMath.ColonyReach);
                if (colony != null) return colony;
            }
            var o = Companion(p);
            var own = Standing("games");
            if (own != null && (o == null || Rand.Chance(0.6f)))
            {
                var cell = GameCell(own, p);
                if (cell.IsValid) return JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleGame, cell, own);
            }
            if (o == null) return null;
            var job = JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleCards, o);
            job.count = IdleHoursMath.CardsForm(IdleHoursMath.TheirAge((int)Peoples.TechOf(faction, TechLevel.Undefined)), Rand.Value);
            return job;
        }

        /// <summary>A story for the children by the fire, while no other of them is telling one.</summary>
        internal Job StoriesJob(Pawn p)
        {
            if (!Here.Any(o => o.DevelopmentalStage.Juvenile() && o.Awake()) || Here.Any(o => o != p && o.CurJobDef == CampRhythmDefOf.Rimfolk_CampStories)) return null;
            return AtFire(CampRhythmDefOf.Rimfolk_CampStories, p);
        }

        /// <summary>A child to whoever is telling a story by the fire.</summary>
        internal Job ListenJob(Pawn p)
        {
            var teller = Here.FirstOrDefault(o => o != p && o.CurJobDef == CampRhythmDefOf.Rimfolk_CampStories);
            return teller == null || !p.CanReach(teller, PathEndMode.Touch, Danger.Some) ? null : JobMaker.MakeJob(CampRhythmDefOf.Rimfolk_CampListen, teller);
        }

        /// <summary>
        /// Prayer at their shrine when it stands, else by their fire; now and then at the colony's altar of their faith or
        /// shrine of their god near them, when there is one (NPC mind 3, point 11).
        /// </summary>
        internal Job PrayJob(Pawn p)
        {
            if (NpcMind.On && phase == CampPhase.Living && Rand.Chance(NpcShopMath.ColonyAltarChance))
            {
                var colony = IdleHours.WantJob(p, IdleDoing.Pray, null, NpcShopMath.ColonyReach);
                if (colony != null) return colony;
            }
            var shrine = plans.FirstOrDefault(x => x.role == "shrine" && !x.dropped)?.Built(map, faction);
            if (shrine != null && CellFinder.TryFindRandomCellNear(shrine.Position, map, 2, c => c != shrine.Position && c.Standable(map) && c.GetFirstPawn(map) == null
                                                                                         && p.CanReach(c, PathEndMode.OnCell, Danger.Some), out var at))
                return JobMaker.MakeJob(CampRhythmDefOf.Council_CampPray, at, shrine);
            return AtFire(CampRhythmDefOf.Council_CampPray, p);
        }

        /// <summary>
        /// Practice with their weapon: a gun cleaned or a bow oiled where they sit, a blade sharpened or swung at the air out on
        /// open ground (the visitors' own jobs, with their look); unarmed, sparring with their shadow.
        /// </summary>
        internal Job PractiseJob(Pawn p)
        {
            var w = p.equipment?.Primary;
            int kindOf = 0;
            if (w?.def != null)
            {
                bool melee = w.def.IsMeleeWeapon;
                bool sharp = melee && (w.def.tools?.Any(t => t?.capacities != null && t.capacities.Any(c => c != null && (c.defName == "Cut" || c.defName == "Stab"))) ?? false);
                kindOf = IdleHoursMath.WeaponKind(true, melee, sharp, !melee && IdleHoursMath.IsBow(w.def.defName, w.def.Verbs?.FirstOrDefault()?.defaultProjectile?.defName));
            }
            bool tend = kindOf != 0 && (!w.def.IsMeleeWeapon || Rand.Chance(0.5f));
            if (tend)
            {
                var job = AtFire(IdleDefOf.Rimfolk_IdleSharpen, p);
                if (job == null) return null;
                job.targetC = w;
                job.count = IdleHoursMath.SharpenForm(kindOf);
                return job;
            }
            var home = map.areaManager.Home;
            if (!CellFinder.TryFindRandomCellNear(center, map, CampSite.CoreRadius + 3, c => c.Standable(map) && !c.Roofed(map) && c.GetEdifice(map) == null
                                                                                         && c.GetFirstPawn(map) == null && !(home != null && home[c]) && map.zoneManager.ZoneAt(c) == null
                                                                                         && p.CanReach(c, PathEndMode.OnCell, Danger.Some), out var open)) return null;
            var spar = JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleTrain, open, open + p.Rotation.FacingCell);
            spar.count = 1;
            return spar;
        }

        /// <summary>Their worn clothes mended by the fire; else a piece of their camp that has taken knocks; else a bit of whittling.</summary>
        internal Job MendOwnJob(Pawn p)
        {
            var worn = OwnWorn(p);
            if (worn != null)
            {
                var job = AtFire(IdleDefOf.Rimfolk_IdleMend, p);
                if (job != null) job.targetC = worn;
                return job;
            }
            return LabourJob(p, CampLabour.Mend) ?? AtFire(IdleDefOf.Rimfolk_IdleCarve, p);
        }

        /// <summary>A pipe (not for one who keeps off drugs), a song or a bit of whittling, by the fire.</summary>
        internal Job PastimeJob(Pawn p)
        {
            var choices = new List<JobDef> { IdleDefOf.Rimfolk_IdleCarve };
            if ((p.story?.traits?.DegreeOfTrait(TraitDefOf.DrugDesire) ?? 0) >= 0) choices.Add(IdleDefOf.Rimfolk_IdlePipe);
            if (p.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false) choices.Add(IdleDefOf.Rimfolk_IdleSing);
            return AtFire(choices.RandomElement(), p);
        }

        /// <summary>A cell at the edge of their camp, standable and open, clear of the colony's ground, and the way out to face.</summary>
        private bool EdgeCell(Pawn p, float from, float to, out IntVec3 at, out IntVec3 face)
        {
            at = face = IntVec3.Invalid;
            var home = map.areaManager.Home;
            for (int i = 0; i < 12; i++)
            {
                float angle = Rand.Range(0f, 360f);
                float r = Rand.Range(from, to);
                var v = Vector3Utility.FromAngleFlat(angle) * r;
                var c = center + new IntVec3(Mathf.RoundToInt(v.x), 0, Mathf.RoundToInt(v.z));
                if (!c.InBounds(map) || !c.Standable(map) || c.Roofed(map) || c.GetEdifice(map) != null || c.GetFirstPawn(map) != null || (home != null && home[c])) continue;
                if (map.zoneManager.ZoneAt(c) != null || !p.CanReach(c, PathEndMode.OnCell, Danger.Some)) continue;
                at = c;
                var o = Vector3Utility.FromAngleFlat(angle) * (r + 4f);
                face = (center + new IntVec3(Mathf.RoundToInt(o.x), 0, Mathf.RoundToInt(o.z))).ClampInsideMap(map);
                return true;
            }
            return false;
        }

        /// <summary>A stretch of a walk round their camp's ground: to a spot at its edge, a look out from there.</summary>
        internal Job WalkRoundJob(Pawn p) =>
            EdgeCell(p, CampSite.CoreRadius + 2f, CampSite.CoreRadius + 7f, out var at, out var face) ? JobMaker.MakeJob(CampRhythmDefOf.Rimfolk_CampWalkRound, at, face) : null;

        /// <summary>Their turn at the night's watch: at the camp's edge, looking out.</summary>
        internal Job WatchJob(Pawn p) =>
            EdgeCell(p, CampSite.CoreRadius + 1f, CampSite.CoreRadius + 4f, out var at, out var face) ? JobMaker.MakeJob(CampRhythmDefOf.Rimfolk_CampKeepWatch, at, face) : null;

        /// <summary>A child at play near their fire: running from spot to spot (the visitors' own play).</summary>
        internal Job PlayJob(Pawn p)
        {
            var route = new List<LocalTargetInfo>();
            var fire = FireCell;
            for (int i = 0; i < 8 && route.Count < 4; i++)
                if (CellFinder.TryFindRandomCellNear(fire, map, CampSite.CoreRadius, c => c.Standable(map) && c.GetEdifice(map) == null && !c.Roofed(map)
                                                                                         && p.CanReach(c, PathEndMode.OnCell, Danger.Some), out var c2))
                    route.Add(c2);
            if (route.Count < 2) return null;
            var job = JobMaker.MakeJob(IdleDefOf.Rimfolk_IdlePlay);
            job.targetQueueA = route;
            job.locomotionUrgency = LocomotionUrgency.Jog;
            return job;
        }

        /// <summary>Their animals seen to: the drovers at the herd, anyone else brushing down one of their beasts.</summary>
        internal Job AnimalJob(Pawn p)
        {
            if (kind?.task != null && kind.taskAt == "herd" && !p.DevelopmentalStage.Juvenile()) return CampWork.HerdTask(this, p);
            var beast = herd.Where(a => a != null && a.Spawned && !a.Dead && !a.Downed && a.Map == map && a.Awake() && GroupOf(a)?.follow != true
                                        && !Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Thing == a) && p.CanReach(a, PathEndMode.Touch, Danger.Some))
                .OrderBy(a => a.Position.DistanceToSquared(p.Position)).FirstOrDefault();
            return beast == null ? null : JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleAnimal, beast);
        }

        /// <summary>
        /// A lie-down for an hour or so: in their own bed (out of the sun under their tent or hut), else on the ground by the
        /// fire; over by itself after its while.
        /// </summary>
        internal Job RestJob(Pawn p)
        {
            Job job;
            var bed = BedFor(p);
            if (bed != null && p.CanReserveAndReach(bed, PathEndMode.OnCell, Danger.Some, bed.SleepingSlotsCount, 0)) job = JobMaker.MakeJob(JobDefOf.LayDown, bed);
            else
            {
                if (!CellFinder.TryFindRandomCellNear(FireCell, map, 4, c => c.Standable(map) && c != FireCell && c.GetFirstPawn(map) == null && c.GetEdifice(map) == null
                                                                            && p.CanReach(c, PathEndMode.OnCell, Danger.Some), out var cell)) return null;
                job = JobMaker.MakeJob(JobDefOf.LayDown, cell);
            }
            var (lo, hi) = NpcRhythmMath.HoldHours(CampDoing.Rest);
            job.expiryInterval = Mathf.RoundToInt(Rand.Range(lo, hi) * GenDate.TicksPerHour);
            job.checkOverrideOnExpire = false;
            return job;
        }

        /// <summary>Their fire burning low: one of them goes to it and builds it up.</summary>
        internal Job TendFireJob(Pawn p)
        {
            var fire = FireLow();
            return fire == null || !p.CanReach(fire, PathEndMode.Touch, Danger.Some) ? null : JobMaker.MakeJob(CampRhythmDefOf.Rimfolk_CampTendFire, fire);
        }

        /// <summary>The fire built up: back to full, with a few of their logs when they have them.</summary>
        internal void FireTended(Pawn p, Thing fire)
        {
            var fuel = fire?.TryGetComp<CompRefuelable>();
            if (fuel == null || fire.Destroyed) return;
            var wood = Goods().FirstOrDefault(t => t.def == ThingDefOf.WoodLog);
            if (wood != null) wood.SplitOff(Mathf.Min(wood.stackCount, 3)).Destroy();
            fuel.Refuel(fuel.Props.fuelCapacity - fuel.Fuel);
            // Embers going up as it catches (Quiet Wonders' own, the game's smoke without it).
            if (fire.Spawned && !QWSweep.Embers(fire.Map, fire.DrawPos, 3)) FleckMaker.ThrowSmoke(fire.DrawPos, fire.Map, 0.6f);
        }

        // ---------------- What they say as they begin ----------------

        /// <summary>A camp job of theirs begins (JobDriver_CampTask): a word to the one they talk with, the story begun, now and then a word on the watch or a walk.</summary>
        internal void Begun(Pawn p, Job job)
        {
            var def = job?.def;
            if (def == null || p == null) return;
            if (def == CampRhythmDefOf.Rimfolk_CampTalk) SayTo(p, job.targetA.Thing as Pawn, "talk", 0.35f);
            else if (def == CampRhythmDefOf.Rimfolk_CampStories)
            {
                var child = Here.Where(o => o.DevelopmentalStage.Juvenile() && Together.Can(p, o)).RandomElementWithFallback();
                if (child != null) SayTo(p, child, "stories", 0.6f);
            }
            // A child sits down to listen: the teller's word to them.
            else if (def == CampRhythmDefOf.Rimfolk_CampListen) SayTo(job.targetA.Thing as Pawn, p, "stories", 0.4f);
            else if (def == CampRhythmDefOf.Rimfolk_CampKeepWatch) SayLine(p, "watch", 0.12f);
            else if (def == CampRhythmDefOf.Rimfolk_CampWalkRound) SayLine(p, "walk", 0.06f);
            else if (def == CampRhythmDefOf.Rimfolk_CampTendFire) SayLine(p, "fire", 0.15f);
        }

        /// <summary>A line of the camp's (Rimfolk_Pool_CampWork, by <paramref name="what"/>) said to another of them beside them.</summary>
        private void SayTo(Pawn p, Pawn other, string what, float chance)
        {
            if (p == null || other == null || !Rand.Chance(chance) || !Together.Can(p, other)) return;
            try
            {
                string line = Flavor.FromPool("Rimfolk_Pool_CampWork", p, null, null, what, "their:" + CampKit.AgeOf(faction));
                // together: the two of them side by side at their own camp (Together.Can just above).
                if (!line.NullOrEmpty()) Speech.Say(p, line.Formatted(p.Named("PAWN"), other.Named("OTHER")).Resolve(), other);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp: a word to another", e);
            }
        }
    }
}
