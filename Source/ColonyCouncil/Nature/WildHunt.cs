using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// C3, predators and prey on the map (docs/design/living-land-life.md). The game's own animals and the game's own hunt
    /// throughout; every hurt to the colony within the shared harm budget (<see cref="HarmKinds.Wild"/>), and each shown where
    /// it happens.
    /// <list type="bullet">
    /// <item>Hunters follow the herds: a herd crossing the land (a great herd, the game's own migration) draws a few of the
    /// land's hunters that would take its kind onto its trail a few hours later, about one herd in three; they go after the
    /// herd and move on after a day and a half.</item>
    /// <item>A carcass draws scavengers: an animal's carcass left out fresh past the home area six hours or more, one a day at
    /// three in ten, brings one or two of the land's meat eaters to it (from the land, or in from the edge, leaving after).</item>
    /// <item>Hunters come close in hard winters and lean years: at dusk, in a hard winter (a cold or snowy one, a year without
    /// a summer, deep snow) one day in seven, in a lean year (the land's prey at seven tenths of the usual or less) or a
    /// brown land one in twelve, six days apart at least, a hungry hunter comes close to the colony, told at once. That night, if
    /// someone of the colony is out alone within its reach (or one of its animals out in the open), it may go for them, once,
    /// by the shared harm budget (the game's own hunt, which stops once they are down); at dawn it leaves.</item>
    /// </list>
    /// </summary>
    public static class WildHunt
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>Animal Traits System's traits (by name, soft): the bold among the hunters come first, the peaceful never.</summary>
        private static readonly string[] BoldTraits = { "AnimalTrait_Vicious", "AnimalTrait_BearManEater", "AnimalTrait_Hungry", "AnimalTrait_Territorial", "AnimalTrait_WolfLoneHunter" };
        private static readonly string[] MildTraits = { "AnimalTrait_Peaceful", "AnimalTrait_Docile", "AnimalTrait_Sated" };

        private static List<HediffDef> boldDefs, mildDefs;

        private static bool Has(Pawn p, ref List<HediffDef> defs, string[] names)
        {
            defs ??= names.Select(n => DefDatabase<HediffDef>.GetNamedSilentFail(n)).Where(d => d != null).ToList();
            if (defs.Count == 0 || p?.health?.hediffSet == null) return false;
            foreach (var d in defs)
                if (p.health.hediffSet.HasHediff(d)) return true;
            return false;
        }

        /// <summary>A hunter that would come close: a predator by the game, a hunter or apex in the food chain, half a body or more, none of the peaceful.</summary>
        public static bool Hungry(Pawn p) =>
            p?.RaceProps != null && p.RaceProps.predator && p.BodySize >= 0.5f && !WildMath.Prey(WildLife.ClassOf(p.kindDef)) && WildLife.ClassOf(p.kindDef) != WildClass.SmallHunter
            && !Has(p, ref mildDefs, MildTraits);

        // ---------------- The hour ----------------

        /// <summary>The hour: herds new on the land looked at for their hunters, and the hunters waiting their hour let in.</summary>
        internal static void Hour(Map map, WildBook b, int now)
        {
            var lords = map.lordManager?.lords;
            if (lords != null)
            {
                var here = new HashSet<int>();
                foreach (var lord in lords.ToList())
                {
                    if (!(lord?.LordJob is LordJob_ExitMapNear)) continue;
                    here.Add(lord.loadID);
                    if (b.herdsSeen.Contains(lord.loadID)) continue;
                    b.herdsSeen.Add(lord.loadID);
                    var herd = Herd(lord);
                    if (herd.Count < WildMath.HerdMin) continue;
                    bool known = herd.Any(p => b.herdPawns.Contains(p.thingIDNumber));
                    if (b.herdPawns.Count > 300) b.herdPawns.Clear();
                    foreach (var p in herd) b.herdPawns.Add(p.thingIDNumber);
                    if (!known) TryFollow(map, b, herd, now);
                }
                b.herdsSeen.RemoveWhere(id => !here.Contains(id));
            }
            for (int i = b.Pending.Count - 1; i >= 0; i--)
            {
                var p = b.Pending[i];
                if (now < p.tick) continue;
                b.Pending.RemoveAt(i);
                Followers(map, p, now);
            }
        }

        /// <summary>A herd of a group: its wild prey of the kind there is most of, up and on the map.</summary>
        private static List<Pawn> Herd(Lord lord)
        {
            var wild = lord.ownedPawns.Where(p => WildLife.Wild(p) && WildMath.Prey(WildLife.ClassOf(p.kindDef))).ToList();
            if (wild.Count < WildMath.HerdMin) return new List<Pawn>();
            var kind = wild.GroupBy(p => p.kindDef).OrderByDescending(g => g.Count()).First().Key;
            return wild.Where(p => p.kindDef == kind).ToList();
        }

        /// <summary>The land's hunters that would take this herd's kind (a pack of them on its young and weak), by their weight and number on the land.</summary>
        private static List<(PawnKindDef kind, float weight)> HuntersOf(Map map, PawnKindDef prey)
        {
            float size = prey.RaceProps.baseBodySize;
            return WildLife.LandKinds(map, k =>
            {
                var cls = WildLife.ClassOf(k);
                if (cls != WildClass.Hunter && cls != WildClass.Apex || !k.RaceProps.predator) return false;
                var j = PetHunts.Judge(k.race);
                float gameMax = k.RaceProps.maxPreyBodySize >= 9999f ? 0f : k.RaceProps.maxPreyBodySize;
                return HuntMath.PreyLimit(j.level, k.RaceProps.baseBodySize, gameMax, true, false) >= size * 0.6f;
            });
        }

        /// <summary>A herd new on the land: about one in three draws its hunters onto its trail a few hours behind, from the edge it came in by.</summary>
        internal static string TryFollow(Map map, WildBook b, List<Pawn> herd, int now, bool force = false)
        {
            if (b.Pending.Count >= WildMath.MaxPending) return "hunters already wait on a trail";
            var kind = herd[0].kindDef;
            var hunters = HuntersOf(map, kind);
            if (hunters.Count == 0) return "no hunter of this land takes " + kind.label;
            var pick = hunters.RandomElementByWeight(x => x.weight).kind;
            if (!force && !Rand.Chance(WildMath.FollowOdds(WildNumbers.NumberOf(map, pick)))) return "no hunters followed this herd";
            if (!WildLife.Edge(map, WildLife.Middle(herd), out var edge)) return "no way in";
            b.Pending.Add(new WildMath.Pending
            {
                hunter = pick.defName, herd = kind.defName, tick = now + Rand.RangeInclusive(WildMath.FollowMinHours, WildMath.FollowMaxHours) * WildMath.HourTicks, x = edge.x, z = edge.z
            });
            return pick.defName + " on the trail of the " + kind.defName;
        }

        /// <summary>The hunters come in on the herd's trail and go after it (the game's own hunt), told where they come; they move on after a day and a half.</summary>
        internal static string Followers(Map map, WildMath.Pending p, int now)
        {
            var hunterKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(p.hunter);
            var herdKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(p.herd);
            if (hunterKind == null || herdKind == null) return "the kinds are gone";
            var herd = WildLife.On(map).Where(x => x.kindDef == herdKind).ToList();
            if (herd.Count == 0) return "the herd has gone: the trail is cold";
            var at = new IntVec3(p.x, 0, p.z);
            if (!at.InBounds(map) || !at.Standable(map)) WildLife.Edge(map, WildLife.Middle(herd), out at);
            var came = WildLife.Arrive(map, hunterKind, WildMath.Followers(WildLife.ClassOf(hunterKind), Rand.Value), at);
            if (came.Count == 0) return "none came";
            foreach (var h in came)
            {
                h.mindState.exitMapAfterTick = now + (int)(WildMath.MoveOnDays * WildMath.DayTicks);
                // Dust where they come in on the trail (Quiet Wonders', where it is on; nothing without it, as before).
                QWLand.Running(map, h);
                var prey = herd.OrderBy(x => x.BodySize).ThenBy(x => x.Position.DistanceToSquared(h.Position)).FirstOrDefault(x => h.CanReach(x, PathEndMode.Touch, Danger.Deadly));
                if (prey == null) continue;
                var job = JobMaker.MakeJob(JobDefOf.PredatorHunt, prey);
                job.killIncappedTarget = true;
                h.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            }
            string hunters = came.Count == 1 ? hunterKind.label : WildLife.Many(hunterKind).CapitalizeFirst();
            Tell.Message(NewsKind.Land, Importance.Notable, map, (came.Count == 1 ? "CC_Wild_FollowOne" : "CC_Wild_Follow").Translate(hunters.Named("HUNTERS"), WildLife.Many(herdKind).Named("HERD")).Resolve(),
                new LookTargets(came.Cast<Thing>()), MessageTypeDefOf.ThreatSmall);
            // apart: someone who sees them come after the herd, to nobody in particular.
            WildLife.Say(WildLife.Seer(map, came[0].Position), "follow", WildLife.Many(hunterKind));
            return came.Count + " " + hunterKind.defName + " after the " + herdKind.defName;
        }

        // ---------------- Carcasses ----------------

        /// <summary>
        /// The day's carcass: an animal's carcass out past the home area, fresh, six hours dead or more, nobody of the colony on
        /// their way to it; at three in ten one or two of the land's meat eaters come to it (from the land, else in from the edge
        /// nearest, leaving after a day).
        /// </summary>
        internal static string Carcasses(Map map, WildBook b, int now, bool force = false)
        {
            int today = b.Today;
            if (!force && today == b.lastScavenge) return "scavengers came today";
            Corpse best = null;
            var corpses = map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse);
            for (int i = 0; i < corpses.Count && i < 200; i++)
            {
                if (!(corpses[i] is Corpse c) || !c.Spawned || c.Destroyed) continue;
                var inner = c.InnerPawn;
                var rot = c.GetComp<CompRottable>();
                if (inner?.RaceProps == null || !inner.RaceProps.Animal || rot == null || map.areaManager.Home[c.Position]) continue;
                bool claimed = map.reservationManager.IsReservedByAnyoneOf(c, Faction.OfPlayer);
                if (!FreshCarcassMath.LyingOut(true, rot.Stage == RotStage.Fresh, c.Position.Fogged(map), c.IsInAnyStorage(), claimed, c.Age)) continue;
                if (c.Age < WildMath.CarcassHours * WildMath.HourTicks) continue;
                if (best == null || inner.BodySize > best.InnerPawn.BodySize) best = c;
            }
            if (best == null) return "no carcass lying out";
            if (!force && !Rand.Chance(WildMath.ScavengeChance)) return "nothing came to the carcass today";
            b.lastScavenge = today;
            bool Eater(PawnKindDef k) => !WildMath.Prey(WildLife.ClassOf(k)) && k.RaceProps.Eats(FoodTypeFlags.Corpse) && k.RaceProps.baseBodySize >= 0.25f;
            var here = WildLife.On(map).Where(p => WildLife.Free(p) && Eater(p.kindDef) && p.Position.InHorDistOf(best.Position, 60f) && p.CanReach(best, PathEndMode.Touch, Danger.Some))
                .OrderBy(p => p.Position.DistanceToSquared(best.Position)).ToList();
            List<Pawn> come;
            if (here.Count > 0)
            {
                var kind = here[0].kindDef;
                come = here.Where(p => p.kindDef == kind).Take(WildMath.ScavengersMax).ToList();
            }
            else
            {
                var kinds = WildLife.LandKinds(map, Eater);
                if (kinds.Count == 0 || !WildLife.Edge(map, best.Position, out var edge)) return "no meat eater of this land comes";
                come = WildLife.Arrive(map, kinds.RandomElementByWeight(x => x.weight).kind, Rand.RangeInclusive(1, WildMath.ScavengersMax), edge);
                foreach (var p in come) p.mindState.exitMapAfterTick = now + WildMath.DayTicks;
            }
            if (come.Count == 0) return "none came";
            foreach (var p in come)
            {
                var eat = JobMaker.MakeJob(JobDefOf.Ingest, best);
                eat.count = 1;
                p.jobs.StartJob(eat, JobCondition.InterruptForced, null, false, true);
            }
            var k0 = come[0].kindDef;
            string what = best.InnerPawn.KindLabel;
            string place = StorytellerEvents.Direction(map, best.Position);
            string text = come.Count == 1
                ? "CC_Wild_ScavengeOne".Translate(k0.label.Named("KIND"), what.Named("DEAD"), place.Named("PLACE")).Resolve()
                : "CC_Wild_ScavengeMany".Translate(come.Count.Named("COUNT"), WildLife.Many(k0).Named("KIND"), what.Named("DEAD"), place.Named("PLACE")).Resolve();
            Tell.Minor(NewsKind.Land, Importance.Notable, map, text, new LookTargets(come.Cast<Thing>().Concat(new[] { (Thing)best })), MessageTypeDefOf.NeutralEvent);
            return come.Count + " " + k0.defName + " to the " + what;
        }

        // ---------------- A hungry hunter close ----------------

        /// <summary>A hard winter on this map now: a winter cold or snowy, a year without a summer, the region's hard winter, or deep snow.</summary>
        public static bool HardWinter(Map map, WildBook b)
        {
            if (WildNumbers.RoleNow(map) != 4) return false;
            if (b.hardFrom >= 0 && b.hardFrom == b.SeasonKeyNow || b.land == WildLand.DeepSnow) return true;
            var c = LandClimate.SeasonNow(map);
            return WildMath.HardWinter(c.kind, c.extreme, c.role, c.yearKind) || LandWet.Running("Council_WS_HardWinter", map);
        }

        /// <summary>A lean year for the land's hunters: its prey seven tenths of the usual or less, or a brown land.</summary>
        public static bool Lean(Map map, WildBook b) => b.land == WildLand.Brown || WildBook.NumbersOn && b.Kinds.Count > 0 && WildMath.PreyMean(b.Kinds) <= WildMath.LeanBelow;

        /// <summary>
        /// Dusk: in a hard winter or a lean year, now and then a hungry hunter comes close to the colony (one of the land's,
        /// the bold first; else one in from the edge), told at once where it is.
        /// </summary>
        internal static string Dusk(Map map, WildBook b, int now, bool force = false)
        {
            if (b.bold != null) return "a hungry hunter is close already";
            int today = b.Today;
            bool hard = HardWinter(map, b), lean = Lean(map, b);
            float chance = WildMath.BoldChance(hard, lean);
            if (!force && (chance <= 0f || today - b.lastBold < WildMath.BoldGapDays || !Rand.Chance(chance))) return "no hungry hunter tonight";
            if (MapFacts.ThreatOn(map)) return "a threat is on the map";
            var colony = WildLife.Colony(map);
            var wolf = WildLife.On(map).Where(p => WildLife.Free(p) && Hungry(p) && p.CanReach(colony, PathEndMode.Touch, Danger.Some))
                .OrderByDescending(p => Has(p, ref boldDefs, BoldTraits) ? 1 : 0).ThenBy(p => p.Position.DistanceToSquared(colony)).FirstOrDefault();
            if (wolf == null)
            {
                var kinds = WildLife.LandKinds(map, k => k.RaceProps.predator && k.RaceProps.baseBodySize >= 0.5f && (WildLife.ClassOf(k) == WildClass.Hunter || WildLife.ClassOf(k) == WildClass.Apex));
                if (kinds.Count == 0 || !WildLife.Edge(map, colony, out var edge)) return "no hunter of this land suits the season";
                wolf = WildLife.Arrive(map, kinds.RandomElementByWeight(x => x.weight).kind, 1, edge).FirstOrDefault();
                if (wolf == null) return "none came";
                // One come in from beyond the land leaves again after its night, also when the game is saved and loaded between
                // (the hungry hunter's watch isn't saved), never staying on as a predator by the colony outside the harm budget.
                if (wolf.mindState != null) wolf.mindState.exitMapAfterTick = now + WildMath.BoldStayHours * WildMath.HourTicks;
            }
            if (!CellFinder.TryFindRandomCellNear(colony, map, 18, c => c.Standable(map) && !c.Roofed(map) && !map.areaManager.Home[c] && c.DistanceTo(colony) >= 8f
                                                                         && wolf.CanReach(c, PathEndMode.OnCell, Danger.Some), out var close)
                && !CellFinder.TryFindRandomCellNear(colony, map, 18, c => c.Standable(map) && !c.Roofed(map) && wolf.CanReach(c, PathEndMode.OnCell, Danger.Some), out close))
                return "nowhere near the colony to come to";
            wolf.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, close), JobCondition.InterruptForced, null, false, true);
            b.bold = wolf;
            b.boldUntil = now + 12 * WildMath.HourTicks;
            b.boldWent = false;
            b.boldWhy = hard ? "Winter" : b.land == WildLand.Brown ? "Brown" : "Lean";
            b.lastBold = today;
            Tell.Message(NewsKind.Land, Importance.Notable, map, ("CC_Wild_Bold_" + b.boldWhy).Translate(wolf.KindLabel.Named("KIND")).Resolve(), new LookTargets(wolf), MessageTypeDefOf.ThreatSmall);
            // apart: someone who sees it come close, to nobody in particular.
            WildLife.Say(WildLife.Seer(map, close), "bold", WildLife.Many(wolf.kindDef));
            return wolf.LabelShort + " close (" + b.boldWhy + ")";
        }

        /// <summary>
        /// The hungry hunter's hour: at night, once, someone of the colony out alone within its reach (or one of its animals out
        /// in the open) may be gone for, by the shared harm budget; at dawn (or once it has gone for someone) it leaves the land.
        /// </summary>
        internal static string BoldHour(Map map, WildBook b, int now, bool force = false)
        {
            var w = b.bold;
            if (w == null) return "no hungry hunter close";
            if (!WildLife.Wild(w) || w.Map != map)
            {
                b.bold = null;
                return "it is gone";
            }
            if (now > b.boldUntil)
            {
                if (w.mindState != null && w.CurJobDef != JobDefOf.PredatorHunt) w.mindState.exitMapAfterTick = now + 2 * WildMath.HourTicks;
                b.bold = null;
                return "dawn: it leaves";
            }
            if (b.boldWent || !force && !WildMath.Night(GenLocalDate.HourOfDay(map))) return "not tonight";
            if (!Harm.SystemOn(HarmKinds.Wild.system)) return "the harm system is off";
            var victim = Victim(map, w);
            if (victim == null) return "nobody in its reach";
            b.boldWent = true;
            bool person = victim.RaceProps.Humanlike;
            if (person ? !Harm.Roll(victim, HarmKinds.Wild, force ? 1f : WildMath.BoldNight, HurtClass.Injury) : !Harm.Roll(HarmKinds.Wild, force ? 1f : WildMath.BoldNightAnimal))
                return "it watched " + victim.LabelShort + " and kept off";
            if (person)
            {
                if (!NightWalks.Hunt(w, victim, HarmKinds.Wild)) return "it couldn't go for them";
            }
            else
            {
                var job = JobMaker.MakeJob(JobDefOf.PredatorHunt, victim);
                job.killIncappedTarget = false;
                w.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                if (w.CurJobDef != JobDefOf.PredatorHunt) return "it couldn't go for it";
                HarmBook.Instance?.Came(HarmKinds.Wild, now);
            }
            w.mindState.exitMapAfterTick = now + 6 * WildMath.HourTicks;
            Tell.Message(NewsKind.Land, Importance.Important, map, "CC_Wild_BoldGoes".Translate(w.KindLabel.Named("KIND"), victim.LabelShort.Named("VICTIM")).Resolve(),
                new LookTargets(new Thing[] { w, victim }), MessageTypeDefOf.ThreatBig);
            return "it goes for " + victim.LabelShort;
        }

        /// <summary>Who it may go for: someone of the colony outdoors, alone and able to be hurt, or one of its animals out in the open; within its reach, the nearest.</summary>
        private static Pawn Victim(Map map, Pawn w)
        {
            Pawn best = null;
            float bestD = WildMath.BoldReach * WildMath.BoldReach;
            foreach (var c in map.mapPawns.FreeColonistsSpawned)
            {
                if (c.Downed || c.Position.Roofed(map) || !Harm.May(c, HurtClass.Injury)) continue;
                float d = c.Position.DistanceToSquared(w.Position);
                if (d >= bestD) continue;
                if (map.mapPawns.FreeColonistsSpawned.Any(o => o != c && !o.Downed && o.Position.InHorDistOf(c.Position, WildMath.AloneRange))) continue;
                if (!w.CanReach(c, PathEndMode.Touch, Danger.Deadly)) continue;
                best = c;
                bestD = d;
            }
            if (best != null) return best;
            foreach (var a in map.mapPawns.SpawnedColonyAnimals)
            {
                if (a.Downed || a.Position.Roofed(map) || a.BodySize > w.BodySize * 1.2f) continue;
                float d = a.Position.DistanceToSquared(w.Position);
                if (d >= bestD || !w.CanReach(a, PathEndMode.Touch, Danger.Deadly)) continue;
                best = a;
                bestD = d;
            }
            return best;
        }
    }
}
