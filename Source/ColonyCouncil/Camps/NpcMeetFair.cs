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
    /// A fair day among the groups on the colony's land (NPC mind 6, point 19 of the deep mind): with three groups or more
    /// at their stay and a trader among them, or two that both have one, at peace with each other, now and then of a
    /// morning they hold a fair on open ground between their fires, off the colony's own (NpcTogetherMath.FairCan,
    /// FairChance; a week apart at least). Each trader walks to a stall there and sets out some of their wares beside it;
    /// through the day a few of each group come over to look round the stalls of the others and buy (the bargain is the
    /// groups' own, NpcMeet's), or play a game with someone of another group, talking as they go. The colony is asked
    /// whether its people may go in their free time (when it can't be asked just then, they may, as to a feast); those
    /// who do have their recreation there. At five the wares are
    /// packed up and the guests go over to a camp's fire for the evening together (NpcMeet's evening, a feast when it
    /// comes to one). The peoples think better of each other, and of the colony when its people came; the colony's book
    /// keeps it.
    /// </summary>
    public static class NpcMeetFair
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => NpcMeet.W(key, args);

        // ---------------- The morning ----------------

        /// <summary>
        /// A fair this morning? The groups settled at their stay, none at war with another here, enough of them and their
        /// traders for one, the chance by the "good events" setting; a week since the last at least.
        /// </summary>
        internal static bool Consider(NpcMeetBook book, Map map, List<NpcMeet.Side> sides, int now)
        {
            int hour = GenLocalDate.HourOfDay(map);
            if (!NpcTogetherMath.FairMorning(hour) || now - book.lastFair < NpcTogetherMath.FairGapDays * GenDate.TicksPerDay) return false;
            var groups = sides.Where(s => !s.passing && s.Settled(now) && s.place.IsValid).ToList();
            groups = groups.Where(s => !groups.Any(o => o != s && o.faction != s.faction && o.faction.HostileTo(s.faction))).ToList();
            int traders = groups.Count(s => s.Trader != null && NpcMeet.Free(s.Trader));
            if (!NpcTogetherMath.FairCan(groups.Count, traders)) return false;
            if (!Rand.Chance(NpcTogetherMath.FairChance(groups.Count, EventSigns.Good))) return false;
            try
            {
                return Begin(book, map, groups, now, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: a fair", e);
                return false;
            }
        }

        private static bool Begin(NpcMeetBook book, Map map, List<NpcMeet.Side> groups, int now, bool force)
        {
            int left = NpcTogetherMath.FairTicksLeft(GenLocalDate.HourOfDay(map), GenLocalDate.DayTick(map) % GenDate.TicksPerHour);
            if (force) left = Math.Max(left, 6 * GenDate.TicksPerHour);
            if (left < 4 * GenDate.TicksPerHour) return false;
            var keepers = groups.Select(s => s.Trader).Where(t => t != null && NpcMeet.Free(t)).ToList();
            if (keepers.Count == 0) return false;
            var mid = new IntVec3((int)groups.Average(s => s.place.x), 0, (int)groups.Average(s => s.place.z));
            var ground = Ground(map, mid, groups, keepers[0]);
            if (!ground.IsValid) return false;
            var m = book.Add(new NpcMeeting
            {
                kind = MeetKind.Fair, a = groups[0].key, b = groups[1].key, fa = groups[0].faction, fb = groups[1].faction, map = map, started = now, next = now + left,
                step = 0, spot = ground
            });
            m.keys.AddRange(groups.Select(s => s.key));
            for (int i = 0; i < keepers.Count; i++)
                if (Stall(m, keepers[i], i, keepers.Count))
                    m.sideA.Add(keepers[i]);
            if (m.sideA.Count == 0)
            {
                book.meetings.Remove(m);
                return false;
            }
            book.lastFair = now;
            string names = groups.Select(s => NpcMeet.Words(s)).ToCommaList(true);
            if (ColonyCouncil.Tell.CanAsk) ChoiceLetter_NpcMeet.AskFair(m, names, m.sideA);
            else
            {
                // Not asked (a question was put to the colony a short while ago): its people at their leisure may go, as to a feast.
                m.colonyGoes = true;
                // together: the traders of several groups walk to the fair's ground and set out their wares side by side (the stall jobs just given).
                Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_NpcFair_Open", names.Named("GROUPS")).CapitalizeFirst(), new LookTargets(m.sideA), MessageTypeDefOf.PositiveEvent);
            }
            Goers(m, groups);
            return true;
        }

        /// <summary>The fair's ground: open, standable ground near the groups' middle, off the colony's; else near one of their places.</summary>
        private static IntVec3 Ground(Map map, IntVec3 mid, List<NpcMeet.Side> groups, Pawn p)
        {
            foreach (var at in new[] { mid }.Concat(groups.Select(s => s.place)))
            {
                if (!at.InBounds(map)) continue;
                for (int i = 0; i < 4; i++)
                {
                    var c = NpcMeet.CellNear(map, at, 0, 10, p);
                    if (c.IsValid && !c.Roofed(map) && Visitors.ClearOfColony(c, map)) return c;
                }
            }
            return IntVec3.Invalid;
        }

        /// <summary>A trader walks to their stall on the ring round the fair's middle (each their own side of it) and keeps it till the close.</summary>
        private static bool Stall(NpcMeeting m, Pawn trader, int i, int n)
        {
            var map = m.map;
            double angle = 2 * Math.PI * i / Math.Max(1, n);
            var at = m.spot + new IntVec3((int)Math.Round(4 * Math.Cos(angle)), 0, (int)Math.Round(4 * Math.Sin(angle)));
            var cell = NpcMeet.CellNear(map, at.InBounds(map) ? at : m.spot, 0, 2, trader);
            if (!cell.IsValid) return false;
            var job = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcFairStall, m.spot, cell);
            job.count = Math.Max(600, m.next - Now);
            NpcTogether.Start(trader, job);
            return true;
        }

        /// <summary>A trader at their stall: some of their wares set out on the ground beside them (theirs, packed again at the close), once.</summary>
        internal static void StallArrived(Pawn p, Job job)
        {
            var m = FairOf(p);
            if (m == null || p.inventory == null || m.wareOwners.Contains(p)) return;
            var map = p.Map;
            var inv = p.inventory;
            var stock = inv.innerContainer.Where(x => x.def.category == ThingCategory.Item && !(x is Pawn) && x.def != ThingDefOf.Silver && !inv.NotForSale(x))
                .InRandomOrder().Take(NpcTogetherMath.StallWares).ToList();
            var at = p.Position;
            foreach (var x in stock)
            {
                var part = x.SplitOff(Mathf.Max(1, Mathf.Min(x.stackCount / 3, 20)));
                if (GenPlace.TryPlaceThing(part, at, map, ThingPlaceMode.Near, out var put, null,
                        c => c.InHorDistOf(at, 2.5f) && c != at && c.Standable(map) && c.GetEdifice(map) == null && c.GetFirstItem(map) == null && c.GetZone(map) == null)
                    && put != null)
                {
                    put.SetForbidden(true, false);
                    m.wares.Add(put);
                    m.wareOwners.Add(p);
                    SetOut(map, put.Position);
                }
                else if (!part.Destroyed && !part.Spawned) inv.innerContainer.TryAdd(part);
            }
            NpcMeet.Say(p, "fairStall");
        }

        /// <summary>A stall keeper's stall job is over: when it ended because their group set off, they take their wares with them.</summary>
        internal static void StallLeft(Pawn p)
        {
            var m = FairOf(p);
            if (m == null || !p.Spawned || p.Dead || !Outsiders.Leaving(p)) return;
            PackUp(m, p);
        }

        /// <summary>One keeper's wares off the ground and back into their pack (as at the close), and no longer the fair's.</summary>
        private static void PackUp(NpcMeeting m, Pawn owner)
        {
            if (owner?.inventory == null || !owner.Spawned || owner.Map != m.map) return;
            for (int i = Math.Min(m.wares.Count, m.wareOwners.Count) - 1; i >= 0; i--)
            {
                if (m.wareOwners[i] != owner) continue;
                var x = m.wares[i];
                m.wares.RemoveAt(i);
                m.wareOwners.RemoveAt(i);
                if (x == null || x.Destroyed || !x.Spawned) continue;
                x.DeSpawn();
                if (!owner.inventory.innerContainer.TryAdd(x) && !x.Destroyed && !x.Spawned) GenPlace.TryPlaceThing(x, owner.Position, m.map, ThingPlaceMode.Near);
            }
        }

        /// <summary>A little dust where a ware is set down: Quiet Wonders' own, else the game's.</summary>
        private static void SetOut(Map map, IntVec3 cell)
        {
            try
            {
                if (map == null || !VisualTouches.On) return;
                var at = cell.ToVector3Shifted();
                if (!QuietWondersFx.Show(map, QWPMath.BuildDust, at)) FleckMaker.ThrowDustPuff(at, map, 0.5f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: a fair's wares", e);
            }
        }

        /// <summary>The fair someone is part of, while it's open: a stall keeper's, or the one of their group on their map.</summary>
        private static NpcMeeting FairOf(Pawn p)
        {
            var book = NpcMeetBook.Instance;
            if (book == null || p?.Map == null) return null;
            return book.meetings.FirstOrDefault(x => x != null && x.kind == MeetKind.Fair && x.step == 0 && x.map == p.Map);
        }

        // ---------------- The day ----------------

        /// <summary>
        /// The hour (NpcMeet's): at the close, or at a danger, the fair ends; else the traders go back to their stalls if
        /// called away, a few of each group come over, and the colony's people at their leisure when it let them.
        /// </summary>
        internal static void Watch(NpcMeetBook book, NpcMeeting m, List<NpcMeet.Side> sides, int now)
        {
            if (m.map == null || !Find.Maps.Contains(m.map))
            {
                book.meetings.Remove(m);
                return;
            }
            if (MapFacts.ThreatOn(m.map) || MapFacts.DangerOf(m.map) != StoryDanger.None)
            {
                Close(book, m, sides, now, false);
                return;
            }
            if (now >= m.next - GenDate.TicksPerHour / 4)
            {
                Close(book, m, sides, now, true);
                return;
            }
            var groups = m.keys.Select(k => NpcMeet.SideOf(sides, k)).Where(s => s != null).ToList();
            if (groups.Count < 2)
            {
                Close(book, m, sides, now, false);
                return;
            }
            // A keeper whose group has set off takes their wares along, wherever they were called away to.
            foreach (var owner in m.wareOwners.Distinct().ToList())
                if (owner != null && owner.Spawned && !owner.Dead && owner.Map == m.map && Outsiders.Leaving(owner))
                    PackUp(m, owner);
            for (int i = 0; i < m.sideA.Count; i++)
            {
                var t = m.sideA[i];
                if (t != null && t.Spawned && !t.Dead && t.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcFairStall && NpcMeet.Free(t)) Stall(m, t, i, m.sideA.Count);
            }
            Goers(m, groups);
            if (m.colonyGoes) Colonists(m);
        }

        /// <summary>A few of each group (two at most an hour) go over: a look round another group's stall, or a game with someone of another group.</summary>
        private static void Goers(NpcMeeting m, List<NpcMeet.Side> groups)
        {
            var busy = new HashSet<Pawn>(m.sideA);
            foreach (var s in groups)
            {
                int n = 0;
                foreach (var p in s.people.Where(x => NpcMeet.Free(x) && NpcMeet.Grown(x) && !busy.Contains(x) && x != s.Trader).InRandomOrder().ToList())
                {
                    if (n >= NpcTogetherMath.FairGoers) break;
                    bool done = false;
                    if (Rand.Chance(NpcTogetherMath.GameChance))
                    {
                        var o = groups.Where(g => g != s).SelectMany(g => g.people).Where(x => NpcMeet.Free(x) && NpcMeet.Grown(x) && !busy.Contains(x) && x != s.Trader)
                            .InRandomOrder().FirstOrDefault();
                        if (o != null && Game(m, p, o))
                        {
                            busy.Add(o);
                            done = true;
                        }
                    }
                    if (!done) done = Visit(m, p, s);
                    if (!done) continue;
                    busy.Add(p);
                    n++;
                }
            }
        }

        /// <summary>A look round the fair: to a stall of another group (or the middle, with none), a while there, perhaps a purchase after.</summary>
        private static bool Visit(NpcMeeting m, Pawn p, NpcMeet.Side own)
        {
            var map = m.map;
            var stall = m.sideA.Where(t => t != null && t.Spawned && !t.Dead && t.Map == map && (own == null || !own.people.Contains(t))).InRandomOrder().FirstOrDefault();
            var cell = stall != null ? NpcMeet.CellNear(map, stall.Position, 1, 3, p) : NpcMeet.CellNear(map, m.spot, 1, 5, p);
            if (!cell.IsValid) return false;
            var job = stall != null ? JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcFairVisit, stall, cell) : JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcFairVisit, m.spot, cell);
            job.count = Rand.Range(NpcTogetherMath.VisitMin, NpcTogetherMath.VisitMax);
            job.playerForced = p.IsColonist;
            NpcTogether.Start(p, job);
            return true;
        }

        /// <summary>
        /// A fairgoer at a stall: a word with its keeper, and for one of the groups with silver, a bargain after their look
        /// round (the groups' own bargain: NpcMeet's, the goods and silver changing hands).
        /// </summary>
        internal static void VisitArrived(Pawn p, Job job)
        {
            var keeper = job.targetA.Thing as Pawn;
            if (p.IsColonist)
            {
                if (Rand.Chance(0.4f)) NpcMeet.Say(p, "fairLook");
                return;
            }
            if (keeper == null || keeper.Faction == null || keeper.inventory == null)
            {
                if (Rand.Chance(0.4f)) NpcMeet.Say(p, "fairLook");
                return;
            }
            NpcMeet.SayTo(p, keeper, "fairLook");
            bool silver = RimMarketStall.SilverIn(p) >= NpcMeetMath.LeastSilver || Rand.Chance(0.5f);
            if (!silver || !Rand.Chance(0.5f)) return;
            var cell = NpcMeet.CellNear(p.Map, keeper.Position, 1, 2, p);
            if (!cell.IsValid) return;
            var buy = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcBuy, keeper, cell);
            buy.count = NpcMeetMath.BuyTicks;
            p.jobs.jobQueue.EnqueueFirst(buy);
        }

        /// <summary>Two of different groups play a game side by side at the fair (cards, dice or stones, the game's own playing effect between them).</summary>
        private static bool Game(NpcMeeting m, Pawn p, Pawn o)
        {
            var map = m.map;
            var c1 = NpcMeet.CellNear(map, m.spot, 2, 7, p);
            if (!c1.IsValid) return false;
            var c2 = NpcMeet.CellNear(map, c1, 1, 1, o);
            if (!c2.IsValid) return false;
            int ticks = Rand.Range(NpcTogetherMath.GameMin, NpcTogetherMath.GameMax);
            var jp = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcFairGame, o, c1);
            jp.count = ticks;
            var jo = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcFairGame, p, c2);
            jo.count = ticks;
            // together: the two walk to the fair's middle and play side by side (the game jobs).
            NpcTogether.Start(p, jp);
            NpcTogether.Start(o, jo);
            return true;
        }

        /// <summary>A game at the fair is over: one of the two (the lower thing id, so it's told once) says who won, by luck and wit.</summary>
        internal static void Played(Pawn p, Pawn o)
        {
            if (p == null || o == null || p.thingIDNumber > o.thingIDNumber || !Together.Can(p, o)) return;
            float wp = 1f + (p.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 5) / 10f;
            float wo = 1f + (o.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 5) / 10f;
            var winner = Rand.Value * (wp + wo) < wp ? p : o;
            var loser = winner == p ? o : p;
            NpcMeet.SayTo(winner, loser, "fairWin");
            // together: the two played side by side at the fair until now (Together.Can above).
            Tell.Message(NewsKind.World, Importance.Flavor, p.Map, W("CC_NpcFair_Played", winner.Named("PAWN"), loser.Named("OTHER"), (winner.Faction?.Name ?? "?").Named("FACTION"),
                (loser.Faction?.Name ?? "?").Named("FROM")), new LookTargets(new[] { winner, loser }), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>The colony's people at their leisure go over to the fair, two an hour at most, once each.</summary>
        internal static void Colonists(NpcMeeting m)
        {
            int sent = 0;
            foreach (var c in m.map.mapPawns.FreeColonistsSpawned.Where(NpcTogether.ColonistFree).Where(c => !m.colony.Contains(c) && c.Position.InHorDistOf(m.spot, 90f)).InRandomOrder())
            {
                if (sent >= NpcTogetherMath.ColonistsJoin) break;
                if (!Visit(m, c, null)) continue;
                m.colony.Add(c);
                sent++;
            }
        }

        // ---------------- The close ----------------

        /// <summary>The colony has switched the NPC mind off (NpcMeet.Hour): the wares go back into their keepers' packs and the stalls are left, quietly.</summary>
        internal static void WindDown(NpcMeeting m)
        {
            foreach (var owner in m.wareOwners.Distinct().ToList()) PackUp(m, owner);
            foreach (var t in m.sideA)
                if (t != null && t.Spawned && t.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcFairStall)
                    NpcTogether.Stop(t, JobCondition.InterruptForced);
        }

        /// <summary>
        /// The fair closes: the wares go back into their keepers' packs, the peoples think better of each other (and of the
        /// colony, when its people came), the book keeps it, and with the evening come the guests go over to a camp's fire.
        /// </summary>
        private static void Close(NpcMeetBook book, NpcMeeting m, List<NpcMeet.Side> sides, int now, bool evening)
        {
            book.meetings.Remove(m);
            var map = m.map;
            for (int i = 0; i < m.wares.Count && i < m.wareOwners.Count; i++)
            {
                var x = m.wares[i];
                var owner = m.wareOwners[i];
                if (x == null || x.Destroyed || !x.Spawned) continue;
                if (owner == null || owner.Dead || !owner.Spawned || owner.Map != map || owner.inventory == null) continue;
                x.DeSpawn();
                if (!owner.inventory.innerContainer.TryAdd(x) && !x.Destroyed && !x.Spawned) GenPlace.TryPlaceThing(x, owner.Position, map, ThingPlaceMode.Near);
            }
            m.wares.Clear();
            m.wareOwners.Clear();
            foreach (var t in m.sideA)
                if (t != null && t.Spawned && t.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcFairStall)
                    NpcTogether.Stop(t, JobCondition.InterruptForced);
            var groups = m.keys.Select(k => NpcMeet.SideOf(sides, k)).Where(s => s != null).ToList();
            var peoples = groups.Select(s => s.faction).Where(f => f != null).Distinct().ToList();
            for (int i = 0; i < peoples.Count; i++)
            for (int j = i + 1; j < peoples.Count; j++)
                NpcMeet.Relation(peoples[i], peoples[j], NpcMeetMath.Relation(MeetKind.Fair));
            var went = m.colony.Where(c => c != null && !c.Dead).ToList();
            if (went.Count > 0)
                foreach (var f in peoples)
                    NpcMeet.Goodwill(f, NpcTogetherMath.FairGoodwill, GoodwillWhy.Together);
            string names = groups.Count > 0 ? groups.Select(s => NpcMeet.Words(s)).ToCommaList(true) : W("CC_NpcFair_TheGroups");
            string line = went.Count > 0
                ? W("CC_NpcFair_Book_With", names.Named("GROUPS"), went.Select(c => c.LabelShort).ToCommaList(true).Named("PAWNS"))
                : W("CC_NpcFair_Book", names.Named("GROUPS"));
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, line.CapitalizeFirst(), went.FirstOrDefault()));
            if (!evening || groups.Count < 2)
            {
                Tell.Message(NewsKind.World, Importance.Flavor, map, W("CC_NpcFair_Closed").CapitalizeFirst(), new LookTargets(m.sideA.Where(t => t != null && t.Spawned)),
                    MessageTypeDefOf.NeutralEvent);
                return;
            }
            // The evening together: the guests over to the largest camp's fire (NpcMeet's evening, a feast when it comes to one).
            var host = groups.Where(s => s.camp != null && s.HasFire).OrderByDescending(s => s.people.Count).FirstOrDefault();
            int went2 = 0;
            if (host != null)
                foreach (var g in groups.Where(s => s != host))
                    if (NpcMeet.Evening(book, g, host, now))
                        went2++;
            string text = went2 > 0 ? W("CC_NpcFair_ClosedEvening", NpcMeet.Words(host).Named("HOST")) : W("CC_NpcFair_Closed");
            // together: the groups leave the fair's ground for the hosts' fire, where they eat together (the evening's jobs).
            Tell.Message(NewsKind.World, Importance.Notable, map, text.CapitalizeFirst(), new LookTargets(m.sideA.Where(t => t != null && t.Spawned)), MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>Dev mode: a fair among the groups at their stay here now, past the morning, the week's gap and the chance; what it can't do, said.</summary>
        internal static string DebugStart(NpcMeetBook book, Map map, int now)
        {
            if (book.meetings.Any(x => x != null && x.map == map && x.kind == MeetKind.Fair)) return "a fair is already on here.";
            var sides = NpcMeet.Gather(map, now);
            var groups = sides.Where(s => !s.passing && s.place.IsValid).ToList();
            groups = groups.Where(s => !groups.Any(o => o != s && o.faction != s.faction && o.faction.HostileTo(s.faction))).ToList();
            int traders = groups.Count(s => s.Trader != null && NpcMeet.Free(s.Trader));
            if (!NpcTogetherMath.FairCan(groups.Count, traders)) return "not enough for a fair (" + groups.Count + " groups at peace, " + traders + " traders free).";
            return Begin(book, map, groups, now, true) ? "a fair among " + groups.Count + " groups." : "no ground for it, or no stall could be set.";
        }

        /// <summary>The colony lets its people go (the letter's answer): those at their leisure go over now, more as their free hours come.</summary>
        internal static void LetGo(NpcMeeting m)
        {
            if (m == null || m.step != 0) return;
            m.colonyGoes = true;
            Colonists(m);
        }
    }

    /// <summary>Dev mode (Debug actions, "Rimfolk"): a fair day among the groups here now.</summary>
    public static class NpcMeetFairDebug
    {
        [LudeonTK.DebugAction("Rimfolk", "Groups meeting: a fair day now", allowedGameStates = LudeonTK.AllowedGameStates.PlayingOnMap)]
        private static void DebugFair()
        {
            var map = Find.CurrentMap;
            var book = NpcMeetBook.Instance;
            string said = map == null || book == null || !NpcMeet.On ? "off (visitors' idle hours setting)." : NpcMeetFair.DebugStart(book, map, Find.TickManager.TicksGame);
            Messages.Message("Groups meeting: " + said, MessageTypeDefOf.SilentInput, false);
        }
    }
}
