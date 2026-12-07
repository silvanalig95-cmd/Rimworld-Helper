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
    /// Peoples at war on the colony's land at the same time (NPC mind 5, the player, 6 December 2026: "I would also love
    /// that people at war with each other can appear on the map at the same time and then fight each other, as long as I
    /// don't get involved"). A camp of a people at war with one camped here may come now and then (CampCrowds.MayCampBeside),
    /// and the game's own visitors and caravans come as they always did. Once a stay, the fighters of two such groups may
    /// come out and face each other in two lines between their fires (NpcMeetMath.StandoffChance, by the "bad events"
    /// setting), and the colony is asked (ChoiceLetter_NpcMeet): send its best talker out between them to talk them down
    /// (NpcMeetMath.CalmChance: their social skill, how both peoples stand with the colony), or stay out of it. Left alone,
    /// the standoff breaks after some hours: the weaker side backs down and leaves (NpcMeetMath.BackDownChance), or it comes
    /// to a fight. In the fight each side's fighters hold the ground between the fires (the game's own defend duty there,
    /// against each other, never the colony), a side breaks and runs once half of it is down, and the beaten group leaves
    /// the land. The dead and the wounded stay where they fell; the winners tend their own; the colony can see to the rest.
    /// A fight that breaks out between them on its own is followed the same way.
    /// </summary>
    public static class NpcMeetWar
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        // ---------------- Fighters ----------------

        /// <summary>One of the group who stands in their line: grown, armed, able and willing to fight, never their trader or their sick.</summary>
        internal static bool Fighter(Pawn p, NpcMeet.Side s) =>
            p != null && p.Spawned && !p.Dead && !p.Downed && !p.InMentalState && NpcMeet.Grown(p) && p.Faction == s.faction && p != s.Trader
            && (s.camp == null || p != s.camp.sick) && p.equipment?.Primary != null && !p.WorkTagIsDisabled(WorkTags.Violent)
            && (p.health?.capacities?.CapableOf(PawnCapacityDefOf.Moving) ?? false);

        private static float Strength(Pawn p)
        {
            var w = p.equipment?.Primary;
            bool ranged = w != null && w.def.IsRangedWeapon;
            int skill = Math.Max(p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0, p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0);
            return NpcMeetMath.Strength(w != null, ranged, skill, p.health?.summaryHealth?.SummaryHealthPercent ?? 1f);
        }

        private static bool Able(Pawn p, Map map) => p != null && p.Spawned && !p.Dead && !p.Downed && p.Map == map;

        private static float Abrasive(List<Pawn> list) => list.Count == 0 ? 0f : (float)list.Count(p => NpcRhythms.TraitsOf(p).abrasive) / list.Count;

        // ---------------- A standoff ----------------

        /// <summary>Two groups of peoples at war, both settled in: their fighters may come out and face each other, once a stay.</summary>
        internal static bool Consider(NpcMeetBook book, Map map, NpcMeet.Side x, NpcMeet.Side y, int now, bool force = false)
        {
            var pair = book.Pair(x.key, y.key, false);
            if (!force && pair != null && (pair.stood || pair.truce)) return false;
            if (!x.place.IsValid || !y.place.IsValid) return false;
            float d = x.place.DistanceTo(y.place);
            if (d < NpcMeetMath.LeastApart || d > NpcMeetMath.MostApart) return false;
            var mid = Middle(map, x.place, y.place);
            if (!mid.IsValid || !Visitors.ClearOfColony(mid, map)) return false;
            var fx = x.people.Where(p => Fighter(p, x) && NpcMeet.Free(p)).Take(NpcMeetMath.MostFighters).ToList();
            var fy = y.people.Where(p => Fighter(p, y) && NpcMeet.Free(p)).Take(NpcMeetMath.MostFighters).ToList();
            if (fx.Count == 0 || fy.Count == 0) return false;
            if (!force && !Rand.Chance(NpcMeetMath.StandoffChance(EventSigns.Bad))) return false;
            var m = new NpcMeeting
            {
                kind = MeetKind.Standoff, a = x.key, b = y.key, fa = x.faction, fb = y.faction, map = map, started = now, stage = StandStage.Facing, spot = mid,
                placeA = x.place, placeB = y.place, sideA = fx, sideB = fy, next = now + NpcMeetMath.FaceHours(Rand.Range(0, 100)) * GenDate.TicksPerHour
            };
            if (Line(m, fx, m.placeA, fy) == 0 || Line(m, fy, m.placeB, fx) == 0)
            {
                StandDown(m);
                return false;
            }
            book.Add(m);
            book.Pair(x.key, y.key, true).stood = true;
            ChoiceLetter_NpcMeet.AskStandoff(m, NpcMeet.Words(x), NpcMeet.Words(y), Calmer(map));
            return true;
        }

        /// <summary>A standable cell about halfway between the two places, out on the land; Invalid with none.</summary>
        private static IntVec3 Middle(Map map, IntVec3 a, IntVec3 b)
        {
            var c = new IntVec3((a.x + b.x) / 2, 0, (a.z + b.z) / 2);
            if (!c.InBounds(map)) return IntVec3.Invalid;
            return CellFinder.TryFindRandomCellNear(c, map, 4, x => x.Standable(map) && !x.Fogged(map) && !(x.GetTerrain(map)?.IsWater ?? true), out var cell)
                ? cell
                : IntVec3.Invalid;
        }

        /// <summary>
        /// Each of the side's fighters sent to their line a few cells from the middle on their own side, spread out across
        /// it, facing the nearest of the other side. How many were sent.
        /// </summary>
        private static int Line(NpcMeeting m, List<Pawn> side, IntVec3 home, List<Pawn> enemy)
        {
            var map = m.map;
            var dir = home.ToVector3() - m.spot.ToVector3();
            dir.y = 0f;
            if (dir.magnitude < 0.1f) dir = Vector3.forward;
            dir.Normalize();
            var across = new Vector3(-dir.z, 0f, dir.x);
            int given = 0;
            for (int i = 0; i < side.Count; i++)
            {
                var p = side[i];
                if (!Able(p, map) || p.InMentalState || p.CurJobDef == NpcMeetDefOf.Rimfolk_NpcStand) continue;
                float off = (i - (side.Count - 1) / 2f) * 2f;
                var at = (m.spot.ToVector3Shifted() + dir * NpcMeetMath.LineGap + across * off).ToIntVec3();
                var cell = NpcMeet.CellNear(map, at, 0, 2, p);
                if (!cell.IsValid) continue;
                var face = enemy.Where(e => Able(e, map)).OrderBy(e => e.Position.DistanceToSquared(cell)).FirstOrDefault();
                var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcStand, face != null ? (LocalTargetInfo)face : (LocalTargetInfo)m.spot, cell);
                job.count = NpcMeetMath.StandTicks;
                // together: the fighters of both sides face each other in two lines between their fires (JobDriver_NpcMeet).
                p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                given++;
            }
            return given;
        }

        /// <summary>A fighter in their line: now and then a word across to the other side.</summary>
        internal static void Stood(Pawn p)
        {
            if (Rand.Chance(0.3f)) NpcMeet.Say(p, "standoff");
        }

        /// <summary>Everyone still standing in a line goes back to what they were at (their group's own day).</summary>
        private static void StandDown(NpcMeeting m)
        {
            foreach (var p in m.sideA.Concat(m.sideB))
                if (p != null && p.Spawned && p.CurJobDef == NpcMeetDefOf.Rimfolk_NpcStand)
                    p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }

        /// <summary>Someone of one side has struck at the other, or been struck, since the standoff began.</summary>
        private static bool Struck(NpcMeeting m)
        {
            bool Hit(List<Pawn> own, List<Pawn> other)
            {
                foreach (var p in own)
                {
                    if (p == null) continue;
                    if (p.Dead || p.Downed) return true;
                    var ms = p.mindState;
                    if (ms == null) continue;
                    if (ms.lastHarmTick >= m.started) return true;
                    if (ms.lastAttackTargetTick >= m.started && ms.lastAttackedTarget.Thing is Pawn t && other.Contains(t)) return true;
                }
                return false;
            }

            return Hit(m.sideA, m.sideB) || Hit(m.sideB, m.sideA);
        }

        /// <summary>
        /// The hour: a standoff holds (fighters wandered off sent back to their line), is broken by a blow (a fight), fades
        /// when one group is gone or leaving, or breaks at its hour: the weaker side backs down, or it comes to a fight. A
        /// fight is followed until a side breaks.
        /// </summary>
        internal static void Watch(NpcMeetBook book, NpcMeeting m, List<NpcMeet.Side> sides, int now)
        {
            var map = m.map;
            var x = NpcMeet.SideOf(sides, m.a);
            var y = NpcMeet.SideOf(sides, m.b);
            if (m.stage == StandStage.Clash)
            {
                ClashWatch(book, m, now);
                return;
            }
            if (m.stage == StandStage.Over)
            {
                book.meetings.Remove(m);
                return;
            }
            var ax = m.sideA.Where(p => Able(p, map)).ToList();
            var ay = m.sideB.Where(p => Able(p, map)).ToList();
            if (Struck(m) && ax.Count > 0 && ay.Count > 0)
            {
                Clash(book, m, now);
                return;
            }
            if (x == null || y == null || ax.Count == 0 || ay.Count == 0)
            {
                StandDown(m);
                book.meetings.Remove(m);
                return;
            }
            // Anyone of theirs gone off (their group's own business) is sent back to the line while it holds.
            Line(m, ax.Where(NpcMeet.Free).ToList(), m.placeA, ay);
            Line(m, ay.Where(NpcMeet.Free).ToList(), m.placeB, ax);
            if (m.stage == StandStage.Calming)
            {
                if (m.calmer != null && m.calmer.Spawned && m.calmer.CurJobDef == NpcMeetDefOf.Rimfolk_NpcCalm) return;
                m.stage = StandStage.Facing;
            }
            if (now < m.next) return;
            float sa = ax.Sum(Strength), sb = ay.Sum(Strength);
            bool aWeaker = sa < sb || Math.Abs(sa - sb) < 0.01f && Rand.Bool;
            var weak = aWeaker ? ax : ay;
            if (Rand.Chance(NpcMeetMath.BackDownChance(aWeaker ? sa : sb, aWeaker ? sb : sa, Abrasive(weak)))) BackDown(book, m, aWeaker ? 0 : 1, ax, ay);
            else Clash(book, m, now);
        }

        /// <summary>
        /// The weaker side backs down without a fight: both lines go back, and the group that backed down leaves the land (a
        /// camp packs for an hour). The two peoples a little more bitter. Told in a message.
        /// </summary>
        private static void BackDown(NpcMeetBook book, NpcMeeting m, int loser, List<Pawn> ax, List<Pawn> ay)
        {
            StandDown(m);
            book.meetings.Remove(m);
            var lose = loser == 0 ? ax : ay;
            var win = loser == 0 ? ay : ax;
            NpcMeet.Say(lose.RandomElementWithFallback(), "backDown");
            NpcMeet.Say(win.RandomElementWithFallback(), "won");
            int loseKey = loser == 0 ? m.a : m.b, winKey = loser == 0 ? m.b : m.a;
            var loseF = loser == 0 ? m.fa : m.fb;
            var winF = loser == 0 ? m.fb : m.fa;
            string loseWords = NpcMeet.Words(m.map, loseKey, loseF), winWords = NpcMeet.Words(m.map, winKey, winF);
            LeaveLand(m.map, loseKey, "backedDown");
            NpcMeet.Relation(m.fa, m.fb, NpcMeetMath.BackDownRelation);
            // apart: two whole groups, told as what each did; nobody meets anyone here.
            Tell.Message(NewsKind.World, Importance.Notable, m.map, NpcMeet.W("CC_NpcMeet_BackedDown", loseWords.Named("LOSER"), winWords.Named("WINNER")).CapitalizeFirst(),
                new LookTargets(lose.Concat(win)), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>A group leaves the colony's land: a camp breaks camp (<paramref name="reason"/>), any other group sets off for the edge, its animals with it.</summary>
        private static void LeaveLand(Map map, int key, string reason)
        {
            var camp = CampOf(key);
            if (camp != null)
            {
                if (camp.Settled) camp.Leave(reason, reason == "clashLost");
                return;
            }
            var lord = map?.lordManager?.lords.FirstOrDefault(l => l.loadID == key);
            if (lord == null) return;
            var all = lord.ownedPawns.Where(p => p != null && p.Spawned && !p.Dead && !p.Downed).ToList();
            if (all.Count == 0) return;
            var f = lord.faction;
            Lords.Leave(lord, all);
            LordMaker.MakeNewLord(f, new LordJob_ExitMapBest(LocomotionUrgency.Jog, false, true), map, all);
        }

        private static Camp CampOf(int key) => key < 0 ? CampTracker.Instance?.All.FirstOrDefault(c => c != null && -1 - c.id == key) : null;

        // ---------------- The colony steps in ----------------

        /// <summary>The colonist best at talking who can go out between them now: grown, free, able to walk and talk.</summary>
        internal static Pawn Calmer(Map map)
        {
            if (map == null) return null;
            return map.mapPawns.FreeColonistsSpawned
                .Where(c => !c.Downed && !c.Drafted && !c.InMentalState && NpcMeet.Grown(c) && !c.WorkTagIsDisabled(WorkTags.Social)
                            && (c.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false) && (c.health?.capacities?.CapableOf(PawnCapacityDefOf.Moving) ?? false))
                .OrderByDescending(c => c.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault();
        }

        /// <summary>The colony's answer: the colonist walks out between the two lines to talk to both sides.</summary>
        internal static bool SendCalmer(NpcMeeting m, Pawn c)
        {
            if (m == null || m.stage != StandStage.Facing || c == null || !c.Spawned || c.Map != m.map || c.Downed) return false;
            var cell = NpcMeet.CellNear(m.map, m.spot, 0, 2, c);
            if (!cell.IsValid) return false;
            var face = m.sideA.FirstOrDefault(p => Able(p, m.map));
            var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcCalm, face != null ? (LocalTargetInfo)face : (LocalTargetInfo)m.spot, cell);
            job.count = NpcMeetMath.CalmTicks;
            job.playerForced = true;
            // together: the colonist walks out between the two lines and talks to both sides there (JobDriver_NpcMeet).
            if (!c.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return false;
            m.calmer = c;
            m.stage = StandStage.Calming;
            return true;
        }

        /// <summary>The colonist stands between the lines: their words, and a reply from each side.</summary>
        internal static void CalmerArrived(Pawn c)
        {
            var m = NpcMeetBook.Instance?.meetings.FirstOrDefault(x => x.kind == MeetKind.Standoff && x.calmer == c && x.stage == StandStage.Calming);
            if (m == null) return;
            NpcMeet.Say(c, "calm");
            NpcMeet.Say(m.sideA.Where(p => Able(p, m.map)).RandomElementWithFallback(), "heard");
            NpcMeet.Say(m.sideB.Where(p => Able(p, m.map)).RandomElementWithFallback(), "heard");
        }

        /// <summary>
        /// The colonist has said their piece: talked down (NpcMeetMath.CalmChance), both lines go back to their fires, the
        /// two peoples a little less bitter, each thankful to the colony, and no standoff between them again this stay; or
        /// not, and the colonist steps away and the standoff breaks at the next hour.
        /// </summary>
        internal static void CalmDone(Pawn c)
        {
            var book = NpcMeetBook.Instance;
            var m = book?.meetings.FirstOrDefault(x => x.kind == MeetKind.Standoff && x.calmer == c && x.stage == StandStage.Calming);
            if (m == null) return;
            var map = m.map;
            int social = c.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
            var all = m.sideA.Concat(m.sideB).Where(p => Able(p, map)).ToList();
            float chance = NpcMeetMath.CalmChance(social, Goodwill(m.fa), Goodwill(m.fb), Abrasive(all));
            c.skills?.Learn(SkillDefOf.Social, 300f);
            string a = NpcMeet.Words(map, m.a, m.fa), b = NpcMeet.Words(map, m.b, m.fb);
            if (Rand.Chance(chance))
            {
                StandDown(m);
                book.meetings.Remove(m);
                var pair = book.Pair(m.a, m.b, true);
                pair.truce = true;
                NpcMeet.Relation(m.fa, m.fb, NpcMeetMath.CalmRelation);
                NpcMeet.Goodwill(m.fa, NpcMeetMath.CalmGoodwill, GoodwillWhy.Calmed);
                NpcMeet.Goodwill(m.fb, NpcMeetMath.CalmGoodwill, GoodwillWhy.Calmed);
                NpcMeet.Say(all.RandomElementWithFallback(), "calmed");
                // together: the colonist stood between the two lines and talked to both (the calming job).
                Tell.Message(NewsKind.World, Importance.Important, map, NpcMeet.W("CC_NpcMeet_Calmed", c.Named("PAWN"), a.Named("A"), b.Named("B")),
                    new LookTargets(c), MessageTypeDefOf.PositiveEvent);
                return;
            }
            m.stage = StandStage.Facing;
            m.next = Now;
            m.calmer = null;
            // The colonist steps back toward the colony, out from between the lines.
            var away = StepAway(map, m.spot, c);
            if (away.IsValid) c.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(JobDefOf.Goto, away));
            // together: the colonist stood between the two lines and talked to both (the calming job).
            Tell.Message(NewsKind.World, Importance.Important, map, NpcMeet.W("CC_NpcMeet_CalmFailed", c.Named("PAWN"), a.Named("A"), b.Named("B")),
                new LookTargets(c), MessageTypeDefOf.NegativeEvent);
        }

        private static int Goodwill(Faction f) => f != null && f.HasGoodwill ? f.PlayerGoodwill : 0;

        /// <summary>A cell some way back toward the colony from the middle.</summary>
        private static IntVec3 StepAway(Map map, IntVec3 from, Pawn c)
        {
            var home = CampSite.ColonyCenter(map);
            var dir = home.ToVector3() - from.ToVector3();
            dir.y = 0f;
            if (dir.magnitude < 1f) return IntVec3.Invalid;
            dir.Normalize();
            var at = (from.ToVector3Shifted() + dir * 18f).ToIntVec3();
            return NpcMeet.CellNear(map, at, 0, 4, c);
        }

        // ---------------- A clash ----------------

        /// <summary>
        /// A fight between groups of two peoples at war that broke out by itself (the game's own fighting, one of them at the
        /// other): followed as a clash, so its end is seen to.
        /// </summary>
        internal static void FightsOfTheirOwn(NpcMeetBook book, Map map, List<NpcMeet.Side> sides, int now)
        {
            foreach (var x in sides)
            foreach (var y in sides)
            {
                if (x.key >= y.key || x.passing || y.passing || x.faction == y.faction || !x.faction.HostileTo(y.faction)) continue;
                if (book.meetings.Any(m => m.kind == MeetKind.Standoff && (m.a == x.key && m.b == y.key || m.a == y.key && m.b == x.key))) continue;
                // Only blows struck since their last fight ended: those of a fight just drawn or won never start the next one.
                int ended = book.Pair(x.key, y.key, false)?.last ?? int.MinValue;
                if (!Fighting(x, y, now, ended) && !Fighting(y, x, now, ended)) continue;
                var fx = x.people.Where(p => Fighter(p, x)).Take(NpcMeetMath.MostFighters).ToList();
                var fy = y.people.Where(p => Fighter(p, y)).Take(NpcMeetMath.MostFighters).ToList();
                if (fx.Count == 0 || fy.Count == 0) continue;
                var at = new IntVec3((fx[0].Position.x + fy[0].Position.x) / 2, 0, (fx[0].Position.z + fy[0].Position.z) / 2);
                var m = book.Add(new NpcMeeting
                {
                    kind = MeetKind.Standoff, a = x.key, b = y.key, fa = x.faction, fb = y.faction, map = map, started = now, stage = StandStage.Facing, spot = at,
                    placeA = x.place, placeB = y.place, sideA = fx, sideB = fy
                });
                book.Pair(x.key, y.key, true).stood = true;
                Clash(book, m, now);
                return;
            }
        }

        private static bool Fighting(NpcMeet.Side x, NpcMeet.Side y, int now, int ended)
        {
            foreach (var p in x.people)
            {
                var ms = p.mindState;
                if (ms == null || !NpcMeetMath.FreshBlow(ms.lastAttackTargetTick, now, ended)) continue;
                if (ms.lastAttackedTarget.Thing is Pawn t && y.people.Contains(t)) return true;
            }
            return false;
        }

        /// <summary>
        /// It comes to a fight: each side's fighters leave their group for the fight (the game's own defend duty on the ground
        /// between the fires, short of the other's fire), and the colony is told in a letter.
        /// </summary>
        private static void Clash(NpcMeetBook book, NpcMeeting m, int now)
        {
            var map = m.map;
            StandDown(m);
            float apart = m.placeA.IsValid && m.placeB.IsValid ? m.placeA.DistanceTo(m.placeB) : NpcMeetMath.LeastApart;
            float radius = Mathf.Clamp(apart / 2f - 3f, 9f, 40f);
            int sent = 0;
            for (int side = 0; side < 2; side++)
            {
                var f = side == 0 ? m.fa : m.fb;
                var line = side == 0 ? m.sideA : m.sideB;
                var fighters = line.Where(p => Able(p, map) && p.Faction == f).ToList();
                if (fighters.Count == 0 || f == null) continue;
                // Someone stays with their group: of a group that is all fighters, the weakest stays home, so the group (a
                // camp, the visitors' own) is never left with nobody and ended under them while the others fight.
                var home = HomeLord(map, side == 0 ? m.a : m.b);
                if (home != null)
                {
                    var ofHome = fighters.Where(p => p.GetLord() == home).ToList();
                    int staying = home.ownedPawns.Count(p => !fighters.Contains(p));
                    int keep = ofHome.Count - NpcMeetMath.FightersOut(ofHome.Count, staying);
                    foreach (var p in ofHome.OrderBy(Strength).Take(keep).ToList())
                    {
                        fighters.Remove(p);
                        line.Remove(p);
                    }
                }
                if (fighters.Count == 0) continue;
                try
                {
                    Lords.Leave(fighters);
                    LordMaker.MakeNewLord(f, new LordJob_NpcClash(m.id, side, m.spot, radius), map, fighters);
                    sent++;
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("groups meeting: a clash's sides", e);
                }
            }
            if (sent < 2)
            {
                // One side has nobody left to fight: whoever went out goes back.
                Home(m, 0);
                Home(m, 1);
                book.meetings.Remove(m);
                book.Pair(m.a, m.b, true).last = now;
                return;
            }
            m.stage = StandStage.Clash;
            m.clashAt = now;
            string a = NpcMeet.Words(map, m.a, m.fa), b = NpcMeet.Words(map, m.b, m.fb);
            // apart: two whole groups' fighters, told as what both sides do.
            Tell.Letter(NewsKind.World, Importance.Important, map, NpcMeet.W("CC_NpcMeet_ClashLabel"), NpcMeet.W("CC_NpcMeet_Clash", a.Named("A"), b.Named("B")).CapitalizeFirst(),
                LetterDefOf.NegativeEvent, new LookTargets(m.sideA.Concat(m.sideB).Where(p => p.Spawned)), m.fa);
        }

        /// <summary>The group a side came from: a camp's own, or the game's group (its load id the side's key); null when it is gone.</summary>
        private static Lord HomeLord(Map map, int key)
        {
            var camp = CampOf(key);
            if (camp != null) return camp.LordAlive ? camp.lord : null;
            return key < 0 ? null : map?.lordManager?.lords.FirstOrDefault(x => x.loadID == key);
        }

        /// <summary>
        /// The colony has switched the NPC mind off (NpcMeet.Hour): a standoff's lines go back to their day, and a clash's
        /// fighters on their feet go back to their own groups, so no fight's group is left holding its ground for good.
        /// </summary>
        internal static void WindDown(NpcMeeting m)
        {
            if (m.stage == StandStage.Clash)
            {
                Home(m, 0);
                Home(m, 1);
            }
            else StandDown(m);
        }

        private static Lord ClashLord(NpcMeeting m, int side) =>
            m.map?.lordManager?.lords.FirstOrDefault(l => l.LordJob is LordJob_NpcClash j && j.meeting == m.id && j.side == side);

        /// <summary>A side still in the fight: its fight's group there, not running, someone of it on their feet.</summary>
        private static bool Up(Lord l, Map map) =>
            l != null && !(l.CurLordToil is LordToil_ExitMapAndDefendSelf) && l.ownedPawns.Any(p => Able(p, map) && !p.InMentalState);

        /// <summary>The hour of a fight: one side broken (half of it down, running) and the other the winner; or both drawn back once it has gone on too long.</summary>
        private static void ClashWatch(NpcMeetBook book, NpcMeeting m, int now)
        {
            var la = ClashLord(m, 0);
            var lb = ClashLord(m, 1);
            bool aUp = Up(la, m.map), bUp = Up(lb, m.map);
            if (aUp && bUp && now - m.clashAt < NpcMeetMath.ClashHours * GenDate.TicksPerHour) return;
            book.meetings.Remove(m);
            // When it ended: blows struck before this never start another fight between them (FightsOfTheirOwn).
            book.Pair(m.a, m.b, true).last = now;
            if (aUp && !bUp) Ended(m, 0, lb);
            else if (bUp && !aUp) Ended(m, 1, la);
            else Ended(m, -1, null);
        }

        /// <summary>
        /// The fight is over: the winners back to their group (a camp at ease again, tending its hurt), the beaten side's
        /// fighters running and their whole group leaving the land; with no winner, both sides go back. The winners' healer
        /// tends their own who are down; the rest lie where they fell. The two peoples more bitter still. Told in a letter.
        /// </summary>
        private static void Ended(NpcMeeting m, int winner, Lord loserLord)
        {
            var map = m.map;
            if (winner >= 0)
            {
                loserLord?.ReceiveMemo(LordJob_NpcClash.MemoFlee);
                Home(m, winner);
                LeaveLand(map, winner == 0 ? m.b : m.a, "clashLost");
                TendOwn(m, winner);
            }
            else
            {
                Home(m, 0);
                Home(m, 1);
            }
            NpcMeet.Relation(m.fa, m.fb, NpcMeetMath.ClashRelation);
            var fought = m.sideA.Concat(m.sideB).Where(p => p != null).ToList();
            int dead = fought.Count(p => p.Dead), down = fought.Count(p => !p.Dead && p.Downed);
            string a = NpcMeet.Words(map, m.a, m.fa), b = NpcMeet.Words(map, m.b, m.fb);
            string text = winner >= 0
                ? NpcMeet.W("CC_NpcMeet_ClashWon", (winner == 0 ? a : b).Named("WINNER"), (winner == 0 ? b : a).Named("LOSER"))
                : NpcMeet.W("CC_NpcMeet_ClashDrawn", a.Named("A"), b.Named("B"));
            text = text.CapitalizeFirst();
            if (dead + down > 0) text += " " + NpcMeet.W("CC_NpcMeet_ClashCost", dead.Named("DEAD"), down.Named("DOWN"));
            if (fought.Any(p => !p.Dead && p.Downed && p.Spawned)) text += "\n\n" + NpcMeet.W("CC_NpcMeet_ClashWounded");
            var look = fought.Select(p => p.Dead ? (Thing)p.Corpse : p).Where(t => t != null && t.Spawned).ToList();
            // apart: two whole groups' fighters, told as how it ended.
            Tell.Letter(NewsKind.World, Importance.Important, map, NpcMeet.W("CC_NpcMeet_ClashOverLabel"), text, LetterDefOf.NeutralEvent,
                look.Count > 0 ? new LookTargets(look) : LookTargets.Invalid, m.fa);
        }

        /// <summary>A side's fighters still on their feet go back to their group: a camp's to its fire and at ease, any other's to its own; with their group gone, they leave the land.</summary>
        private static void Home(NpcMeeting m, int side)
        {
            var map = m.map;
            int key = side == 0 ? m.a : m.b;
            var l = ClashLord(m, side);
            var pawns = (l?.ownedPawns ?? (side == 0 ? m.sideA : m.sideB)).Where(p => Able(p, map)).ToList();
            if (pawns.Count == 0) return;
            try
            {
                var camp = CampOf(key);
                Lord back = null;
                if (camp != null)
                {
                    if (camp.LordAlive && camp.Settled) back = camp.lord;
                }
                else
                {
                    var home = HomeLord(map, key);
                    if (home != null && !(home.CurLordToil is LordToil_ExitMapAndDefendSelf)) back = home;
                }
                if (back != null)
                {
                    // Only those not with their group already move (one who never went out stays where they are).
                    var moving = pawns.Where(p => p.GetLord() != back).ToList();
                    Lords.Leave(moving);
                    foreach (var p in moving) back.AddPawn(p);
                    if (camp != null && camp.guarding) camp.AtEase();
                }
                else Arrivals.SendAway(pawns);
                // Out of the fight: the blow they were at is not struck after it is over (as the game ends a group's jobs when its duty changes).
                foreach (var p in pawns)
                {
                    if (p.mindState != null) p.mindState.enemyTarget = null;
                    if (p.Spawned && p.CurJob != null && !p.InMentalState) p.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: fighters back to their own", e);
            }
        }

        /// <summary>The winners' healer (whoever of their group can) tends their own fighters who are down where they fell: the game's own tending, without medicine.</summary>
        private static void TendOwn(NpcMeeting m, int side)
        {
            var map = m.map;
            var downed = (side == 0 ? m.sideA : m.sideB).Where(p => p != null && p.Spawned && !p.Dead && p.Downed).Take(3).ToList();
            if (downed.Count == 0) return;
            int key = side == 0 ? m.a : m.b;
            var camp = CampOf(key);
            var group = camp != null ? camp.Here : map.lordManager.lords.FirstOrDefault(x => x.loadID == key)?.ownedPawns.ToList() ?? new List<Pawn>();
            var up = group.Where(p => p.RaceProps.Humanlike && Able(p, map) && !p.InMentalState && NpcMeet.Grown(p) && !p.WorkTagIsDisabled(WorkTags.Caring)).ToList();
            foreach (var patient in downed)
            {
                var healer = up.Where(p => p.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some))
                    .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0).FirstOrDefault();
                if (healer == null) continue;
                try
                {
                    // together: the healer walks to the one who is down and tends them where they lie (the game's tending job).
                    healer.jobs.StartJob(JobMaker.MakeJob(JobDefOf.TendPatient, patient), JobCondition.InterruptForced);
                    up.Remove(healer);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("groups meeting: tending their own after a fight", e);
                }
            }
        }
    }

    /// <summary>
    /// One side's fighters in a clash between two peoples at war on the colony's land (NpcMeetWar): the game's own defend
    /// duty on the ground between the two fires, against whoever is hostile to them there (never the colony, whom they are
    /// at peace with), until half of them are down; then they run for the edge.
    /// </summary>
    public class LordJob_NpcClash : LordJob
    {
        public int meeting = -1, side;
        public IntVec3 at = IntVec3.Invalid;
        public float radius = 12f;

        public const string MemoFlee = "NpcClashFlee";

        public LordJob_NpcClash()
        {
        }

        public LordJob_NpcClash(int meeting, int side, IntVec3 at, float radius)
        {
            this.meeting = meeting;
            this.side = side;
            this.at = at;
            this.radius = radius;
        }

        public override bool AddFleeToil => false;

        public override bool ShouldExistWithoutPawns => false;

        public override StateGraph CreateGraph()
        {
            var graph = new StateGraph();
            var fight = new LordToil_DefendPoint(at, radius, 6f);
            graph.StartingToil = fight;
            var flee = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(flee);
            var run = new Transition(fight, flee);
            run.AddTrigger(new Trigger_FractionPawnsLost(0.5f));
            run.AddTrigger(new Trigger_Memo(MemoFlee));
            run.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(run);
            return graph;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref meeting, "meeting", -1);
            Scribe_Values.Look(ref side, "side");
            Scribe_Values.Look(ref at, "at", IntVec3.Invalid);
            Scribe_Values.Look(ref radius, "radius", 12f);
        }
    }
}
