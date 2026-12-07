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
    /// A hunt two groups go on together (NPC mind 6, point 19 of the deep mind): a camp and another group on the land, both
    /// with hunters free, go after bigger game than one hunter takes alone (NpcTogetherMath.PreyFits), once a stay. Their
    /// hunters gather at a meeting place between their fires and the game; the colony is asked by letter whether to send
    /// hunters of its own (ChoiceLetter_NpcMeet, when it can be asked). After an hour they set out with the game's own
    /// shooting (JobDriver_NpcHunt); a hurt beast may turn on them at the game's own chance. The kill is dressed where it
    /// fell by the best cook among the hunters, the others standing by, and shared out by how many hunters each sent: a
    /// camp's share carried to its stash, a visiting group's into their packs, the colony's left at the kill for it. The
    /// two peoples think better of each other, and of the colony when it hunted with them; the camp remembers the
    /// colonists who came, and the colony's book keeps it. A beast that gets away or a hunt given up ends it.
    /// </summary>
    public static class NpcMeetHunt
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static readonly Dictionary<int, (int at, List<Pawn> list)> gameSeen = new Dictionary<int, (int, List<Pawn>)>();
        private static Game seenGame;

        private static string W(string key, params NamedArgument[] args) => NpcMeet.W(key, args);

        // ---------------- Who and what ----------------

        /// <summary>A group's hunters free to go: grown, armed for it and able, not their trader, not a camp's sick; the best shots first.</summary>
        internal static List<Pawn> Hunters(NpcMeet.Side s)
        {
            if (s == null) return new List<Pawn>();
            var trader = s.Trader;
            return s.people.Where(p => NpcMeet.Free(p) && NpcMeet.Grown(p) && p != trader && GamePrey.CanHunt(p) && (s.camp == null || s.camp.sick != p))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0).Take(NpcTogetherMath.MostHunters).ToList();
        }

        /// <summary>The colony's people who could go: free, awake or not, armed for hunting and able; the best shots first.</summary>
        internal static List<Pawn> ColonyHunters(Map map)
        {
            if (map == null) return new List<Pawn>();
            return map.mapPawns.FreeColonistsSpawned.Where(c => !c.Downed && !c.Drafted && !c.InMentalState && GamePrey.CanHunt(c) && !(c.CurJob?.playerForced ?? false))
                .OrderByDescending(c => c.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0).Take(NpcTogetherMath.MostColonists).ToList();
        }

        /// <summary>A beast fit to be hunted together, where it stands now: off the colony's ground, seen, and fair game (NpcTogetherMath.PreyFits).</summary>
        internal static bool Fits(Pawn a, Pawn hunter)
        {
            if (a?.RaceProps == null || !a.Spawned || a.Dead || a.Downed || a.InMentalState || a.IsPrisoner) return false;
            var race = a.RaceProps;
            if (!race.Animal || race.Insect || race.Dryad || race.IsMechanoid || race.IsAnomalyEntity) return false;
            var map = a.Map;
            var home = map.areaManager?.Home;
            if (home != null && home[a.Position] || a.Position.Fogged(map)) return false;
            bool livesHere = BiomeAnimals.LivesIn(map.Biome, a.kindDef);
            bool marked = map.designationManager.DesignationOn(a) != null;
            bool tameOnce = a.Name != null && !a.Name.Numerical;
            float revenge = PawnUtility.GetManhunterOnDamageChance(a, hunter);
            return NpcTogetherMath.PreyFits(a.Faction == null, race.predator, a.BodySize, livesHere, marked, tameOnce, revenge);
        }

        /// <summary>The game on a map fit for a hunt together, looked over once an hour.</summary>
        private static List<Pawn> GameOn(Map map, Pawn hunter)
        {
            if (seenGame != Current.Game)
            {
                seenGame = Current.Game;
                gameSeen.Clear();
            }
            int now = Now;
            if (gameSeen.TryGetValue(map.uniqueID, out var seen) && now - seen.at < GenDate.TicksPerHour) return seen.list.Where(a => a.Spawned && !a.Dead).ToList();
            var list = map.mapPawns.AllPawnsSpawned.Where(a => a.RaceProps?.Animal == true && a.Faction == null && Fits(a, hunter)).ToList();
            gameSeen[map.uniqueID] = (now, list);
            return list;
        }

        /// <summary>
        /// Could these two hunt together now (MeetFacts.hunt): it is the hour for it, one of them is a camp (whose people
        /// know the land), both have hunters free, there is game about, they have not hunted together this stay, and no
        /// other hunt is under way on the map.
        /// </summary>
        internal static bool Could(NpcMeetBook book, NpcMeet.Side guest, NpcMeet.Side host, int hour)
        {
            if (!NpcTogetherMath.HuntHour(hour) || guest.passing || host.passing || guest.camp == null && host.camp == null) return false;
            if (book.Pair(guest.key, host.key, false)?.hunted ?? false) return false;
            if (book.meetings.Any(m => m != null && m.map == host.map && m.kind == MeetKind.Hunt && m.step < 3)) return false;
            var hg = Hunters(guest);
            if (hg.Count == 0 || Hunters(host).Count == 0) return false;
            return GameOn(host.map, hg[0]).Count > 0;
        }

        // ---------------- The gathering ----------------

        /// <summary>
        /// The hunt begins: the camp's hunters and the other group's walk to a meeting place between their fires and the
        /// game, and the colony is asked whether to send its own.
        /// </summary>
        internal static bool Begin(NpcMeetBook book, NpcMeet.Side guest, NpcMeet.Side host, int now)
        {
            var map = host.map;
            var a = host.camp != null ? host : guest;
            var b = a == host ? guest : host;
            var ha = Hunters(a);
            var hb = Hunters(b);
            if (ha.Count == 0 || hb.Count == 0 || !a.place.IsValid) return false;
            var mid = b.place.IsValid ? new IntVec3((a.place.x + b.place.x) / 2, 0, (a.place.z + b.place.z) / 2) : a.place;
            var prey = GameOn(map, ha[0]).Where(x => x.Position.InHorDistOf(mid, NpcTogetherMath.HuntRange) && Fits(x, ha[0]))
                .Select(x => (x, w: NpcTogetherMath.PreyWeight(x.BodySize, x.Position.DistanceTo(mid)))).Where(x => x.w > 0f).ToList();
            if (prey.Count == 0) return false;
            var beast = prey.RandomElementByWeight(x => x.w).x;
            var spot = Spot(map, mid, beast.Position, ha[0]);
            if (!spot.IsValid) return false;
            var m = book.Add(new NpcMeeting
            {
                kind = MeetKind.Hunt, a = a.key, b = b.key, fa = a.faction, fb = b.faction, map = map, started = now, next = now + NpcTogetherMath.GatherTicks,
                step = 0, thing = beast, thingDef = beast.def, spot = spot
            });
            m.sideA.AddRange(ha);
            m.sideB.AddRange(hb);
            foreach (var p in ha.Concat(hb)) Gather(p, m);
            book.Pair(a.key, b.key, true).hunted = true;
            string an = Words(a), bn = Words(b);
            if (ColonyCouncil.Tell.CanAsk && ColonyHunters(map).Count > 0) ChoiceLetter_NpcMeet.AskHunt(m, an, bn, beast);
            else
                // together: the two groups' hunters walk to one meeting place (the gather jobs just given).
                Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_NpcHunt_Gather", an.Named("A"), bn.Named("B"), WithArticle(beast.KindLabel).Named("GAME")).CapitalizeFirst(),
                    new LookTargets(ha.Concat(hb).Cast<Thing>().Append(beast)), MessageTypeDefOf.NeutralEvent);
            return true;
        }

        private static string Words(NpcMeet.Side s) => NpcMeet.Words(s);

        /// <summary>The beast named with "a" or "an", as the language has it.</summary>
        internal static string WithArticle(string label) => Find.ActiveLanguageWorker?.WithIndefiniteArticle(label) ?? label;

        /// <summary>A place to meet: a little way from the middle toward the game, off the colony's ground, reachable.</summary>
        private static IntVec3 Spot(Map map, IntVec3 mid, IntVec3 game, Pawn p)
        {
            var toward = mid + new IntVec3((int)((game.x - mid.x) * 0.3f), 0, (int)((game.z - mid.z) * 0.3f));
            foreach (var at in new[] { toward, mid })
            {
                if (!at.InBounds(map)) continue;
                var c = NpcMeet.CellNear(map, at, 0, 6, p);
                if (c.IsValid && Visitors.ClearOfColony(c, map)) return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>A hunter walks to the meeting place and waits there for the others, facing the way of the game.</summary>
        private static void Gather(Pawn p, NpcMeeting m)
        {
            if (p?.jobs == null || m.map == null) return;
            var cell = NpcMeet.CellNear(m.map, m.spot, 1, 4, p);
            if (!cell.IsValid) return;
            var job = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcHuntGather, m.thing, cell);
            job.count = Math.Max(300, m.next - Now);
            job.playerForced = p.IsColonist;
            NpcTogether.Start(p, job);
        }

        /// <summary>The colony sends its hunters (the letter's answer): they walk to the meeting place and go with the others.</summary>
        internal static bool Join(NpcMeeting m, List<Pawn> colonists)
        {
            if (m == null || m.step != 0 || colonists.NullOrEmpty()) return false;
            var sent = colonists.Where(c => c != null && c.Spawned && c.Map == m.map && !c.Downed && !c.Drafted && GamePrey.CanHunt(c)).Take(NpcTogetherMath.MostColonists).ToList();
            if (sent.Count == 0) return false;
            foreach (var c in sent)
            {
                if (!m.colony.Contains(c)) m.colony.Add(c);
                Gather(c, m);
            }
            string names = sent.Select(c => c.LabelShort).ToCommaList(true);
            // together: the colony's hunters walk out to the meeting place where the others wait (the gather jobs just given).
            Tell.Message(NewsKind.World, Importance.Notable, m.map, W("CC_NpcHunt_Joined", names.Named("PAWNS"), Words(m, m.a, m.fa).Named("A"), Words(m, m.b, m.fb).Named("B")).CapitalizeFirst(),
                new LookTargets(sent), MessageTypeDefOf.PositiveEvent);
            return true;
        }

        private static string Words(NpcMeeting m, int key, Faction f) => NpcMeet.Words(m.map, key, f);

        /// <summary>A hunter's wait at the meeting place is over: once the hour is up, they all set out.</summary>
        internal static void Gathered(Pawn p)
        {
            var book = NpcMeetBook.Instance;
            var m = book?.meetings.FirstOrDefault(x => x != null && x.kind == MeetKind.Hunt && x.step == 0 && Of(x).Contains(p));
            if (m == null) return;
            if (Now >= m.next - 250) SetOut(book, m);
        }

        /// <summary>Everyone of the hunt: both groups' hunters and the colony's.</summary>
        private static List<Pawn> Of(NpcMeeting m) => m.sideA.Concat(m.sideB).Concat(m.colony).Where(p => p != null).ToList();

        // ---------------- The hunt ----------------

        /// <summary>They set out after the beast (or another fit one near, if it wandered off), each with the game's own shooting.</summary>
        private static void SetOut(NpcMeetBook book, NpcMeeting m)
        {
            var hunters = Of(m).Where(p => p.Spawned && !p.Dead && !p.Downed && p.Map == m.map).ToList();
            var prey = m.thing as Pawn;
            var first = hunters.FirstOrDefault();
            if (first == null)
            {
                book.meetings.Remove(m);
                return;
            }
            if (prey == null || !Fits(prey, first))
                prey = GameOn(m.map, first).Where(x => x.Position.InHorDistOf(m.spot, NpcTogetherMath.HuntRange) && Fits(x, first))
                    .OrderByDescending(x => NpcTogetherMath.PreyWeight(x.BodySize, x.Position.DistanceTo(m.spot))).FirstOrDefault();
            if (prey == null)
            {
                End(book, m, "CC_NpcHunt_NoGame", null);
                return;
            }
            m.thing = prey;
            m.thingDef = prey.def;
            m.step = 1;
            m.tries = 0;
            int sent = 0;
            foreach (var p in hunters)
            {
                // The colony's own only if still on their way or waiting there: the player may have called them back.
                if (p.IsColonist && (p.Drafted || p.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcHuntGather)) continue;
                if (!p.IsColonist && !NpcMeet.Free(p) && p.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcHuntGather) continue;
                if (Chase(p, prey)) sent++;
            }
            if (sent == 0)
            {
                book.meetings.Remove(m);
                return;
            }
            NpcMeet.Say(hunters[0], "huntSet");
            // together: the hunters of both groups set out side by side from the meeting place (the hunt jobs just given).
            Tell.Message(NewsKind.World, Importance.Flavor, m.map, W("CC_NpcHunt_Set", Words(m, m.a, m.fa).Named("A"), Words(m, m.b, m.fb).Named("B"), prey.KindLabel.Named("ANIMAL")).CapitalizeFirst(),
                new LookTargets(hunters.Cast<Thing>().Append(prey)), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>One hunter after the beast (JobDriver_NpcHunt), finishing it off if it falls.</summary>
        private static bool Chase(Pawn p, Pawn prey)
        {
            if (p?.jobs == null || prey == null || !prey.Spawned || !GamePrey.CanHunt(p) || !p.CanReach(prey, PathEndMode.Touch, Danger.Deadly)) return false;
            var job = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcHunt, prey);
            job.killIncappedTarget = true;
            job.playerForced = p.IsColonist;
            NpcTogether.Start(p, job);
            return true;
        }

        /// <summary>
        /// The hour (NpcMeet's): a gathering that ran its time sets out; hunters pulled away go back after the beast; a beast
        /// down is seen to; one that got away, or a hunt that ran too long or met danger, ends it; a kill left undressed is
        /// dressed by another.
        /// </summary>
        internal static void Watch(NpcMeetBook book, NpcMeeting m, int now)
        {
            if (m.map == null || !Find.Maps.Contains(m.map))
            {
                book.meetings.Remove(m);
                return;
            }
            // A danger on the map breaks off the hunt, unless it's the hunted beast itself turned on them: then they finish it.
            if (MapFacts.ThreatOn(m.map) && m.step < 2 && !(m.thing is Pawn turned && turned.Spawned && turned.InMentalState))
            {
                End(book, m, "CC_NpcHunt_Threat", null);
                return;
            }
            m.tries++;
            switch (m.step)
            {
                case 0:
                    if (now >= m.next) SetOut(book, m);
                    return;
                case 1:
                {
                    var prey = m.thing as Pawn;
                    if (prey != null && prey.Dead)
                    {
                        Down(book, m, null);
                        return;
                    }
                    if (prey == null || !prey.Spawned || prey.Map != m.map)
                    {
                        End(book, m, "CC_NpcHunt_GotAway", null);
                        return;
                    }
                    var home = m.map.areaManager?.Home;
                    if (m.tries > NpcTogetherMath.HuntHours || home != null && home[prey.Position])
                    {
                        End(book, m, "CC_NpcHunt_GaveUp", null);
                        return;
                    }
                    foreach (var p in Of(m))
                    {
                        if (!p.Spawned || p.Dead || p.Downed || p.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcHunt) continue;
                        if (p.IsColonist ? p.Drafted || (p.CurJob?.playerForced ?? false) : !NpcMeet.Free(p)) continue;
                        Chase(p, prey);
                    }
                    return;
                }
                case 2:
                {
                    var corpse = m.thing as Corpse;
                    if (corpse == null || corpse.Destroyed || !corpse.Spawned || m.tries > 3)
                    {
                        if (corpse != null && corpse.Spawned) corpse.SetForbidden(false, false);
                        book.meetings.Remove(m);
                        return;
                    }
                    if (m.who == null || m.who.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcHuntDress) Dress(m, corpse);
                    return;
                }
                case 3:
                    ShareWatch(book, m);
                    return;
                default:
                    book.meetings.Remove(m);
                    return;
            }
        }

        /// <summary>
        /// The colony has switched the NPC mind off (NpcMeet.Hour): the hunters go back to their own, quietly, and a kill not
        /// yet dressed is left to whoever wants it (no longer kept from the colony's haulers).
        /// </summary>
        internal static void WindDown(NpcMeeting m)
        {
            foreach (var p in Of(m).Where(p => p.Spawned && !p.Dead))
            {
                var d = p.CurJobDef;
                if (d == NpcTogetherDefOf.Rimfolk_NpcHunt || d == NpcTogetherDefOf.Rimfolk_NpcHuntGather || d == NpcTogetherDefOf.Rimfolk_NpcHuntWait || d == NpcTogetherDefOf.Rimfolk_NpcHuntDress)
                    NpcTogether.Stop(p, JobCondition.InterruptForced);
            }
            if (m.thing is Corpse corpse && corpse.Spawned) corpse.SetForbidden(false, false);
            foreach (var t in m.wares)
                if (t != null && t.Spawned)
                    t.SetForbidden(false, false);
        }

        /// <summary>The hunt ends without a kill: they go back to their own, and it's told.</summary>
        private static void End(NpcMeetBook book, NpcMeeting m, string key, Pawn who)
        {
            book.meetings.Remove(m);
            var hunters = Of(m).Where(p => p.Spawned && !p.Dead).ToList();
            foreach (var p in hunters)
                if (p.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcHunt || p.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcHuntGather)
                    NpcTogether.Stop(p, JobCondition.InterruptForced);
            // An hour or more out together counts for something between the two peoples all the same.
            if (m.fa != m.fb) NpcMeet.Relation(m.fa, m.fb, NpcMeetMath.Relation(MeetKind.Call));
            if (key == "CC_NpcHunt_Threat" || hunters.Count == 0) return;
            string animal = m.thingDef?.label ?? (m.thing as Pawn)?.KindLabel ?? "?";
            // together: the hunters of both groups were out together until now (the hunt's jobs).
            Tell.Message(NewsKind.World, Importance.Flavor, m.map, W(key, Words(m, m.a, m.fa).Named("A"), Words(m, m.b, m.fb).Named("B"), animal.Named("ANIMAL")).CapitalizeFirst(),
                new LookTargets(hunters), MessageTypeDefOf.NeutralEvent);
        }

        // ---------------- The kill ----------------

        /// <summary>A hunter's chase is over (JobDriver_NpcHunt): the beast is down, or gone.</summary>
        internal static void ChaseOver(Pawn p, Job job)
        {
            var book = NpcMeetBook.Instance;
            var prey = job?.targetA.Thing as Pawn;
            var m = book?.meetings.FirstOrDefault(x => x != null && x.kind == MeetKind.Hunt && x.step == 1 && x.thing == prey);
            if (m == null) return;
            if (prey != null && prey.Dead) Down(book, m, p);
        }

        /// <summary>
        /// The beast is down: who brought it down is the one whose shot last struck it; it's kept from the colony's haulers
        /// while it's dressed where it fell by the best cook among the hunters, the others standing by.
        /// </summary>
        private static void Down(NpcMeetBook book, NpcMeeting m, Pawn by)
        {
            var prey = m.thing as Pawn;
            var corpse = prey?.Corpse;
            if (corpse == null || !corpse.Spawned || corpse.Map != m.map)
            {
                End(book, m, "CC_NpcHunt_GotAway", null);
                return;
            }
            var hunters = Of(m).Where(p => p.Spawned && !p.Dead).ToList();
            var killer = hunters.Where(p => p.mindState != null && p.mindState.lastAttackedTarget.Thing == prey).OrderByDescending(p => p.mindState.lastAttackTargetTick).FirstOrDefault() ?? by;
            m.thing = corpse;
            m.other = killer;
            m.step = 2;
            m.tries = 0;
            corpse.SetForbidden(true, false);
            if (killer != null) NpcMeet.Say(killer, "huntKill");
            Dress(m, corpse);
            string animal = prey.KindLabel;
            string text = killer != null
                ? W("CC_NpcHunt_Down", killer.Named("PAWN"), animal.Named("ANIMAL"), Words(m, m.a, m.fa).Named("A"), Words(m, m.b, m.fb).Named("B"))
                : W("CC_NpcHunt_DownNoOne", animal.Named("ANIMAL"), Words(m, m.a, m.fa).Named("A"), Words(m, m.b, m.fb).Named("B"));
            // together: the hunters gather at the kill (the dressing and waiting jobs just given).
            Tell.Message(NewsKind.World, Importance.Notable, m.map, text.CapitalizeFirst(), new LookTargets(hunters.Cast<Thing>().Append(corpse)), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>The best cook among the groups' hunters dresses the kill where it lies; the rest stand by it.</summary>
        private static void Dress(NpcMeeting m, Corpse corpse)
        {
            var near = Of(m).Where(p => p.Spawned && !p.Dead && !p.Downed && p.Map == m.map && !p.Drafted).ToList();
            var dresser = near.Where(p => !p.IsColonist && !p.InMentalState && p.CanReach(corpse, PathEndMode.Touch, Danger.Deadly))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0).FirstOrDefault();
            if (dresser == null) return;
            m.who = dresser;
            var job = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcHuntDress, corpse);
            job.count = NpcTogetherMath.DressTicks;
            NpcTogether.Start(dresser, job);
            foreach (var p in near)
            {
                // The colony's own only if still out with the hunt: the player may have called them back.
                if (p == dresser || p.IsColonist && (p.CurJob?.playerForced ?? false) && p.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcHunt && p.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcHuntWait) continue;
                if (!p.IsColonist && !NpcMeet.Free(p) && p.CurJobDef != NpcTogetherDefOf.Rimfolk_NpcHunt) continue;
                var cell = NpcMeet.CellNear(m.map, corpse.Position, 2, 4, p);
                if (!cell.IsValid) continue;
                var wait = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcHuntWait, corpse, cell);
                wait.count = NpcTogetherMath.WaitTicks;
                wait.playerForced = p.IsColonist;
                NpcTogether.Start(p, wait);
            }
        }

        /// <summary>One group's part of the kill: who, and how many of them hunted.</summary>
        private sealed class Party
        {
            public Faction faction;
            public Camp camp;
            public List<Pawn> hunters;
            public bool colony;
            public string name;
        }

        /// <summary>
        /// The kill dressed (JobDriver_NpcTogether): the meat shared out by how many hunters each group sent, the hide and the
        /// rest to the group whose shot brought it down; a camp's share carried to its stash, a visiting group's into their
        /// packs, the colony's left at the kill. The two peoples, the colony and the camp remember it.
        /// </summary>
        internal static void Dressed(Pawn p, Job job)
        {
            var book = NpcMeetBook.Instance;
            var corpse = job?.targetA.Thing as Corpse;
            var m = book?.meetings.FirstOrDefault(x => x != null && x.kind == MeetKind.Hunt && x.step == 2 && x.thing == corpse);
            if (m == null || corpse == null || corpse.Destroyed || !corpse.Spawned) return;
            book.meetings.Remove(m);
            var map = corpse.Map;
            var at = corpse.Position;
            string animal = corpse.InnerPawn?.KindLabel ?? "?";
            var products = corpse.ButcherProducts(p, 0.85f).ToList();
            corpse.Destroy();
            // The groups, the one whose shot brought it down first.
            var campA = CampTracker.Instance?.All.FirstOrDefault(c => c != null && -1 - c.id == m.a);
            var campB = CampTracker.Instance?.All.FirstOrDefault(c => c != null && -1 - c.id == m.b);
            var parties = new List<Party>
            {
                new Party { faction = m.fa, camp = campA, hunters = m.sideA.Where(x => x != null && !x.Dead).ToList(), name = Words(m, m.a, m.fa) },
                new Party { faction = m.fb, camp = campB, hunters = m.sideB.Where(x => x != null && !x.Dead).ToList(), name = Words(m, m.b, m.fb) }
            };
            var colonists = m.colony.Where(c => c != null && !c.Dead).ToList();
            if (colonists.Count > 0) parties.Add(new Party { faction = Faction.OfPlayer, hunters = colonists, colony = true, name = W("CC_NpcHunt_TheColony") });
            var killer = m.other;
            var first = parties.FirstOrDefault(x => killer != null && x.hunters.Contains(killer));
            if (first != null)
            {
                parties.Remove(first);
                parties.Insert(0, first);
            }
            var counts = parties.Select(x => x.hunters.Count).ToArray();
            var told = new List<string>();
            var look = new List<Thing>();
            var left = new List<(Thing thing, Party party)>();
            foreach (var group in products.Where(t => t.def.IsMeat).GroupBy(t => t.def))
            {
                int total = group.Sum(t => t.stackCount);
                var shares = NpcTogetherMath.Shares(counts, total);
                for (int i = 0; i < parties.Count; i++)
                    if (shares[i] > 0 && Give(parties[i], group.Key, shares[i], at, map, look, left))
                        told.Add(W("CC_NpcHunt_Part", shares[i].Named("COUNT"), group.Key.label.Named("THING"), parties[i].name.Named("GROUP")));
            }
            foreach (var t in products.Where(t => !t.def.IsMeat))
                if (Give(parties[0], t.def, t.stackCount, at, map, look, left))
                    told.Add(W("CC_NpcHunt_Part", t.stackCount.Named("COUNT"), t.def.label.Named("THING"), parties[0].name.Named("GROUP")));
            foreach (var t in products) if (!t.Destroyed && !t.Spawned) t.Destroy();
            if (left.Count > 0) LeaveFor(book, m, left);
            NpcMeet.Say(p, "huntShare");
            // What follows: the two peoples, the colony with each, and the camps with the colonists who came.
            if (m.fa != m.fb) NpcMeet.Relation(m.fa, m.fb, NpcMeetMath.Relation(MeetKind.Hunt));
            if (colonists.Count > 0)
            {
                NpcMeet.Goodwill(m.fa, NpcTogetherMath.TogetherGoodwill, GoodwillWhy.Together);
                if (m.fb != m.fa) NpcMeet.Goodwill(m.fb, NpcTogetherMath.TogetherGoodwill, GoodwillWhy.Together);
                foreach (var c in colonists)
                {
                    campA?.Warm(c, NpcTogetherMath.HuntWarmth);
                    campB?.Warm(c, NpcTogetherMath.HuntWarmth);
                }
            }
            string a = Words(m, m.a, m.fa), b = Words(m, m.b, m.fb);
            string line = colonists.Count > 0
                ? W("CC_NpcHunt_Book_With", a.Named("A"), b.Named("B"), WithArticle(animal).Named("GAME"), colonists.Select(c => c.LabelShort).ToCommaList(true).Named("PAWNS"))
                : W("CC_NpcHunt_Book", a.Named("A"), b.Named("B"), WithArticle(animal).Named("GAME"));
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, line.CapitalizeFirst(), colonists.FirstOrDefault()));
            if (told.Count == 0) return;
            string text = W("CC_NpcHunt_Shared", animal.Named("ANIMAL"), told.ToCommaList(true).Named("SHARES"));
            if (colonists.Count > 0) text += " " + W("CC_NpcHunt_ColonyShare");
            // together: the hunters stand round the kill as it is shared out (the waiting jobs).
            Tell.Message(NewsKind.World, Importance.Notable, map, text.CapitalizeFirst(), new LookTargets(look.Where(t => t.Spawned).Cast<Thing>().Append(p)), MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>
        /// One group's share: the colony's laid at the kill for it to take; a camp's laid there as theirs and carried to their
        /// stash; a visiting group's into the pack of one of their hunters there, else laid as theirs for one of their hunters
        /// to walk over and pack (<paramref name="laid"/>, LeaveFor).
        /// </summary>
        private static bool Give(Party party, ThingDef def, int count, IntVec3 at, Map map, List<Thing> look, List<(Thing thing, Party party)> laid)
        {
            if (def == null || count <= 0 || map == null) return false;
            bool any = false;
            int left = count;
            var carrier = party.hunters.FirstOrDefault(x => x.Spawned && !x.Downed && x.Map == map && x.Position.InHorDistOf(at, 12f));
            while (left > 0)
            {
                var t = ThingMaker.MakeThing(def);
                t.stackCount = Math.Min(left, Math.Max(1, def.stackLimit));
                left -= t.stackCount;
                if (!party.colony && party.camp == null && carrier?.inventory != null && carrier.inventory.innerContainer.TryAdd(t))
                {
                    any = true;
                    continue;
                }
                if (!GenPlace.TryPlaceThing(t, at, map, ThingPlaceMode.Near, out var put) || put == null)
                {
                    if (!t.Destroyed) t.Destroy();
                    continue;
                }
                any = true;
                if (party.colony)
                {
                    put.SetForbidden(false, false);
                    look.Add(put);
                    continue;
                }
                if (party.camp != null)
                {
                    party.camp.Own(put);
                    var haul = carrier != null && !carrier.IsColonist ? CampWork.HaulToStash(party.camp, carrier, put) : null;
                    if (haul != null)
                    {
                        if (carrier.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcHuntWait || carrier.CurJob == null) NpcTogether.Start(carrier, haul);
                        else carrier.jobs.jobQueue.EnqueueLast(haul);
                    }
                    continue;
                }
                put.SetForbidden(true, false);
                laid.Add((put, party));
            }
            return any;
        }

        /// <summary>
        /// A visiting group's share laid at the kill with none of their hunters beside it: one of their hunters walks over and
        /// packs it, followed each hour (ShareWatch); with none who can (all gone, down, or their group setting off) it is no
        /// longer kept for them and lies unforbidden, so nothing of the kill is left lying forbidden for good.
        /// </summary>
        private static void LeaveFor(NpcMeetBook book, NpcMeeting m, List<(Thing thing, Party party)> left)
        {
            m.wares.Clear();
            m.wareOwners.Clear();
            foreach (var (t, party) in left)
            {
                if (t == null || t.Destroyed || !t.Spawned) continue;
                var by = Picker(party.hunters, t);
                if (by == null)
                {
                    t.SetForbidden(false, false);
                    continue;
                }
                m.wares.Add(t);
                m.wareOwners.Add(by);
                Pack(by, t);
            }
            if (m.wares.Count == 0) return;
            m.step = 3;
            m.tries = 0;
            m.who = null;
            book.Add(m);
        }

        /// <summary>The share left at the kill, each hour: packed, still being fetched, fetched by another of theirs, or let go.</summary>
        private static void ShareWatch(NpcMeetBook book, NpcMeeting m)
        {
            for (int i = Math.Min(m.wares.Count, m.wareOwners.Count) - 1; i >= 0; i--)
            {
                var t = m.wares[i];
                var by = m.wareOwners[i];
                if (t == null || t.Destroyed || !t.Spawned)
                {
                    // Packed (or gone): done with.
                    m.wares.RemoveAt(i);
                    m.wareOwners.RemoveAt(i);
                    continue;
                }
                if (by != null && m.tries <= NpcTogetherMath.ShareHours)
                {
                    if (Fetching(by, t)) continue;
                    var party = m.sideB.Contains(by) ? m.sideB : m.sideA;
                    var next = Able(by, t) ? by : Picker(party, t);
                    if (next != null)
                    {
                        m.wareOwners[i] = next;
                        Pack(next, t);
                        continue;
                    }
                }
                // Nobody of theirs can, or it has waited too long: no longer kept for them.
                t.SetForbidden(false, false);
                m.wares.RemoveAt(i);
                m.wareOwners.RemoveAt(i);
            }
            if (m.wares.Count == 0) book.meetings.Remove(m);
        }

        /// <summary>One of the group who can walk over and pack it now: on their feet, on the map, not setting off.</summary>
        private static bool Able(Pawn p, Thing t) =>
            p != null && p.Spawned && !p.Dead && !p.Downed && !p.InMentalState && p.Map == t.Map && p.inventory != null && !p.IsColonist && !Outsiders.Leaving(p)
            && p.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some);

        /// <summary>The nearest of these hunters who can fetch it; null with none.</summary>
        private static Pawn Picker(List<Pawn> hunters, Thing t) =>
            hunters?.Where(p => Able(p, t)).OrderBy(p => p.Position.DistanceToSquared(t.Position)).FirstOrDefault();

        /// <summary>On their way to pack it, or about to be (the job at it under way, or waiting in line).</summary>
        private static bool Fetching(Pawn p, Thing t)
        {
            if (p?.jobs == null || !p.Spawned) return false;
            if (p.CurJobDef == JobDefOf.TakeInventory && p.CurJob.targetA.Thing == t) return true;
            return p.jobs.jobQueue.Any(q => q?.job != null && q.job.def == JobDefOf.TakeInventory && q.job.targetA.Thing == t);
        }

        /// <summary>The walk over to it and into their pack: at once when free or standing by the kill, else after what they are at.</summary>
        private static void Pack(Pawn p, Thing t)
        {
            var job = JobMaker.MakeJob(JobDefOf.TakeInventory, t);
            job.count = t.stackCount;
            // apart: one of the group walks over to their share of the kill and puts it in their pack; nobody else takes part.
            if (NpcMeet.Free(p) || p.CurJobDef == NpcTogetherDefOf.Rimfolk_NpcHuntWait || p.CurJob == null) NpcTogether.Start(p, job);
            else p.jobs.jobQueue.EnqueueLast(job);
        }
    }
}
