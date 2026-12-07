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
    public static class StrangerAnimalsDefOf
    {
        public static JobDef Rimfolk_AnimalBark;
        public static JobDef Rimfolk_AnimalGrowl;
        public static JobDef Rimfolk_AnimalSniff;

        static StrangerAnimalsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StrangerAnimalsDefOf));
        }
    }

    /// <summary>A visitor who petted one of the colony's animals: it knows them again on their next visit (Animals/StrangerAnimals.cs).</summary>
    public class AnimalFriend : IExposable
    {
        public int animal, visitor;
        public string name;
        public int tick = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref animal, "animal");
            Scribe_Values.Look(ref visitor, "visitor");
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref tick, "tick", -1);
        }
    }

    /// <summary>
    /// The colony's animals notice strangers (content round B1, proposal 2, the player's go of 6 December 2026). A dog of the
    /// colony barks at a group that has just come; one that remembers a newcomer who petted it on an earlier visit runs over
    /// to them instead. A colony animal and a visitor's animal go over to each other and sniff, play or growl, by the colony
    /// animal's temperament; a growl brings its person over to call it off, and two animals nobody pulls apart may, rarely,
    /// come to blows (a few bites on each, shown with a message). A bad-tempered animal (brave, proud, a hunter by its kind)
    /// growls at a visitor close to it, and where nobody calls it off it may nip them, within the shared harm budget
    /// (HarmKinds.StrangerNip, the player's answer of 6 December 2026: "Also a bad-tempered animal may nip a visitor"): shown
    /// with a message, and their people note it lightly ("nipped"). The colony's herd shies from a visitor's predator; a
    /// visitor's child plays chase with a colony dog. Herders and tamers among the visitors pet the herd as well as the pets
    /// (IdleHours), and an animal remembers a visitor who petted it (AnimalBook.visitorFriends). Once an hour
    /// (AnimalLife.Hourly), on the home maps out of danger, at the animals' moments' pace.
    /// </summary>
    public static class StrangerAnimals
    {
        public static bool On => AnimalTempers.On && AnimalTempers.Rate > 0f;

        private const string Pool = "Rimfolk_Pool_StrangerAnimals";

        private static readonly HashSet<int> seenLords = new HashSet<int>();
        private static bool primed;
        private static Game game;

        private static int Now => Find.TickManager.TicksGame;

        private static void Fresh()
        {
            if (game == Current.Game) return;
            game = Current.Game;
            seenLords.Clear();
            primed = false;
        }

        private static float Rate => AnimalTempers.Rate;

        /// <summary>A visitor: someone not of the colony, up and about, not hostile, not a prisoner, with a group of their own on the map.</summary>
        private static bool Stranger(Pawn p) =>
            p?.RaceProps != null && p.RaceProps.Humanlike && p.Spawned && !p.Dead && !p.Downed && p.Faction != null && p.Faction != Faction.OfPlayer
            && !p.IsPrisoner && !p.HostileTo(Faction.OfPlayer) && p.GetLord() != null;

        /// <summary>A visitor's animal: brought along by a visiting group, not hostile, calm.</summary>
        private static bool TheirAnimal(Pawn a) =>
            a?.RaceProps != null && a.RaceProps.Animal && a.Spawned && !a.Dead && !a.Downed && !a.InMentalState && a.Faction != null && a.Faction != Faction.OfPlayer
            && !a.HostileTo(Faction.OfPlayer) && a.GetLord() != null;

        private static bool Dog(Pawn a) => a != null && AnimalBonds.Family(a) == "canine";

        // ---------------- The hour ----------------

        internal static void Hourly()
        {
            if (!On) return;
            Fresh();
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                try
                {
                    Hour(map);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("animals: strangers", e);
                }
            }
            primed = true;
        }

        private static void Hour(Map map)
        {
            var strangers = map.mapPawns.AllPawnsSpawned.Where(Stranger).ToList();
            // Groups come and go: the new ones are the arrivals (none on the first hour of a session: those were here before).
            var newcomers = new List<Pawn>();
            foreach (var s in strangers)
            {
                var lord = s.GetLord();
                if (lord == null || seenLords.Contains(lord.loadID)) continue;
                if (primed) newcomers.AddRange(lord.ownedPawns.Where(Stranger));
            }
            foreach (var s in strangers)
                if (s.GetLord() is Lord l)
                    seenLords.Add(l.loadID);
            if (seenLords.Count > 400) seenLords.Clear();
            if (strangers.Count == 0 || MapFacts.DangerOf(map) != StoryDanger.None || MapFacts.ThreatOn(map)) return;
            var ours = map.mapPawns.SpawnedColonyAnimals.Where(AnimalTempers.Free).ToList();
            var theirs = map.mapPawns.AllPawnsSpawned.Where(TheirAnimal).ToList();
            if (newcomers.Count > 0) Arrivals(map, newcomers, ours);
            Meetings(ours, theirs);
            Growls(ours, strangers);
            HerdShies(map, theirs);
            ChildPlay(ours, strangers);
        }

        // ---------------- Arrivals ----------------

        /// <summary>A new group: an animal that remembers one of them runs over to them; else a dog near them barks at them.</summary>
        private static void Arrivals(Map map, List<Pawn> newcomers, List<Pawn> ours)
        {
            var book = AnimalBook.Instance;
            var byId = newcomers.ToDictionary(p => p.thingIDNumber);
            int now = Now;
            if (book?.visitorFriends != null)
                foreach (var f in book.visitorFriends.Where(f => byId.ContainsKey(f.visitor) && StrangerAnimalsMath.Remembers(f.tick, now, GenDate.TicksPerDay)).ToList())
                {
                    var a = ours.FirstOrDefault(x => x.thingIDNumber == f.animal);
                    var x = byId[f.visitor];
                    if (a == null || !a.Position.InHorDistOf(x.Position, StrangerAnimalsMath.GreetRange) || !Rand.Chance(StrangerAnimalsMath.GreetChance)) continue;
                    if (KnowsAgain(a, x, f)) ours.Remove(a);
                }
            if (!Rand.Chance(Mathf.Min(1f, StrangerAnimalsMath.BarkChance * Rate))) return;
            foreach (var x in newcomers.InRandomOrder())
            {
                var dog = ours.Where(a => Dog(a) && a.Position.InHorDistOf(x.Position, StrangerAnimalsMath.BarkRange) && a.Awake())
                    .OrderBy(a => a.Position.DistanceToSquared(x.Position)).FirstOrDefault();
                if (dog == null || StrangerAnimalsDefOf.Rimfolk_AnimalBark == null) continue;
                // It runs to the edge of where they are and stands barking at them, its kind's own call again and again.
                if (!AnimalTempers.CellNear(dog, x.Position, 6, out var cell, c => !c.InHorDistOf(x.Position, 3f))) continue;
                if (!AnimalDays.Start(dog, AnimalTempers.Linger(StrangerAnimalsDefOf.Rimfolk_AnimalBark, cell, x, StrangerAnimalsMath.BarkTicks, x))) continue;
                dog.CurJob.locomotionUrgency = LocomotionUrgency.Jog;
                AnimalTempers.Noted(dog, "CC_Stranger_Did_Barked", x.Named("OTHER"));
                AnimalTempers.Remark(dog, Pool, new[] { "barked" }, AnimalFacts.PersonOf(dog), x.Named("OTHER"));
                ours.Remove(dog);
                return;
            }
        }

        /// <summary>It knows them again: runs over to them at a trot and stays at their side a while, a heart over it; they say hello to it.</summary>
        private static bool KnowsAgain(Pawn a, Pawn x, AnimalFriend f)
        {
            if (!a.CanReach(x, PathEndMode.Touch, Danger.Some)) return false;
            var come = AnimalDays.FollowJob(x, 1.5f, 1200, LocomotionUrgency.Jog);
            if (!AnimalDays.StartThen(a, come, () =>
                {
                    // together: the two side by side as it reaches them (SocialLog.Add and Speech.Say check it).
                    FleckMaker.ThrowMetaIcon(a.Position, a.Map, FleckDefOf.Heart, 0.42f);
                    SocialLog.Add(a, x, "CC_BondLog_KnowsYou".Translate(a.Named("PET"), x.Named("OTHER")).Resolve());
                    SayTo(x, a, "knowsyou");
                })) return false;
            f.tick = Now;
            AnimalTempers.Noted(a, "CC_Stranger_Did_KnewAgain", x.Named("OTHER"));
            return true;
        }

        // ---------------- Animal meets animal ----------------

        private static void Meetings(List<Pawn> ours, List<Pawn> theirs)
        {
            if (theirs.Count == 0) return;
            foreach (var a in ours.ToList())
            {
                if (!AnimalTempers.Has(a) && !Dog(a)) continue;
                var b = theirs.Where(t => t.Position.InHorDistOf(a.Position, StrangerAnimalsMath.MeetRange) && a.CanReach(t, PathEndMode.Touch, Danger.None))
                    .OrderBy(t => t.Position.DistanceToSquared(a.Position)).FirstOrDefault();
                if (b == null || !Rand.Chance(Mathf.Min(1f, StrangerAnimalsMath.MeetChance * Rate))) continue;
                if (!AnimalTempers.Ready("stranger:meet|" + a.thingIDNumber + "|" + b.thingIDNumber, StrangerAnimalsMath.MeetDays)) continue;
                var how = StrangerAnimalsMath.MeetingOf(AnimalTempers.Of(a), AnimalBonds.Family(a) == AnimalBonds.Family(b), AnimalFacts.Young(a) || AnimalFacts.Young(b), Rand.Value);
                if (Meet(a, b, how)) ours.Remove(a);
            }
        }

        private static bool Meet(Pawn a, Pawn b, AnimalMeeting how)
        {
            switch (how)
            {
                case AnimalMeeting.Play:
                {
                    // The two bound about each other a while, a heart over them.
                    var play = JobMaker.MakeJob(AnimalDaysDefOf.Rimfolk_AnimalPlay, b, LocalTargetInfo.Invalid, b);
                    play.count = 900;
                    play.locomotionUrgency = LocomotionUrgency.Jog;
                    if (!AnimalDays.Start(a, play)) return false;
                    var back = JobMaker.MakeJob(AnimalDaysDefOf.Rimfolk_AnimalPlay, a, LocalTargetInfo.Invalid, a);
                    back.count = 900;
                    back.locomotionUrgency = LocomotionUrgency.Jog;
                    AnimalDays.Start(b, back);
                    FleckMaker.ThrowMetaIcon(a.Position, a.Map, FleckDefOf.Heart, 0.42f);
                    AnimalTempers.Noted(a, "CC_Stranger_Did_Played", b.Named("OTHER"));
                    return true;
                }
                case AnimalMeeting.Growl:
                    return GrowlAt(a, b, false);
                default:
                {
                    // It goes over and the two sniff each other a moment.
                    if (StrangerAnimalsDefOf.Rimfolk_AnimalSniff == null || !AnimalTempers.CellNear(a, b.Position, 1, out var cell)) return false;
                    if (!AnimalDays.Start(a, AnimalTempers.Linger(StrangerAnimalsDefOf.Rimfolk_AnimalSniff, cell, b, 360, b))) return false;
                    AnimalTempers.Noted(a, "CC_Stranger_Did_Sniffed", b.Named("OTHER"));
                    return true;
                }
            }
        }

        // ---------------- Growls ----------------

        /// <summary>A bad-tempered animal free near a visitor growls at them now and then.</summary>
        private static void Growls(List<Pawn> ours, List<Pawn> strangers)
        {
            foreach (var a in ours.ToList())
            {
                if (!StrangerAnimalsMath.BadTempered(AnimalTempers.Of(a), a.RaceProps.predator)) continue;
                var x = strangers.Where(s => s.Position.InHorDistOf(a.Position, StrangerAnimalsMath.GrowlRange) && s.Awake())
                    .OrderBy(s => s.Position.DistanceToSquared(a.Position)).FirstOrDefault();
                if (x == null || !Rand.Chance(Mathf.Min(1f, StrangerAnimalsMath.GrowlChance * Rate))) continue;
                if (!AnimalTempers.Ready("stranger:growl|" + a.thingIDNumber, StrangerAnimalsMath.GrowlDays)) continue;
                if (GrowlAt(a, x, true)) ours.Remove(a);
            }
        }

        /// <summary>
        /// It stands facing them and growls (in the log and over its head). Its person, near, calls it off and it follows them
        /// away; nobody does, and a visitor may be nipped (the harm budget), two animals may come to blows (rarely).
        /// </summary>
        private static bool GrowlAt(Pawn a, Pawn at, bool person)
        {
            if (StrangerAnimalsDefOf.Rimfolk_AnimalGrowl == null) return false;
            if (!AnimalDays.Start(a, AnimalTempers.Linger(StrangerAnimalsDefOf.Rimfolk_AnimalGrowl, a.Position, at, 300, at))) return false;
            // together: written in the log only when the two are close and in sight (SocialLog.Add checks).
            SocialLog.Add(a, at, AnimalBonds.HissKey(a).Translate(a.Named("PET"), at.Named("OTHER")).Resolve());
            AnimalTempers.Noted(a, "CC_Stranger_Did_Growled", at.Named("OTHER"));
            if (CallOff(a, at, person)) return true;
            if (person) Nip(a, at);
            else if (Rand.Chance(StrangerAnimalsMath.ScuffleChance)) Scuffle(a, at);
            return true;
        }

        /// <summary>Its person, near and free to, calls it off: a word, and it follows them away a while.</summary>
        private static bool CallOff(Pawn a, Pawn at, bool person)
        {
            var who = AnimalFacts.PersonOf(a);
            if (who == null || !who.Spawned || who.Map != a.Map || who.Downed || who.Dead || !who.Awake() || who.Drafted || who.InMentalState) return false;
            if (!who.Position.InHorDistOf(a.Position, StrangerAnimalsMath.CallOffRange) || !PlayOuts.Interruptible(who)) return false;
            string line = Line(who, person ? "calloff" : "calloffbeast", a, at);
            // apart: called out across the yard to its animal; it comes away to them.
            if (!line.NullOrEmpty()) Speech.Say(who, line);
            AnimalDays.Start(a, AnimalDays.FollowJob(who, 2.5f, 900, LocomotionUrgency.Jog));
            AnimalTempers.Noted(a, "CC_Stranger_Did_CalledOff", who.Named("PAWN"));
            return true;
        }

        /// <summary>A nip at the visitor it growled at, within the shared harm budget: a small bite, a message, their people's note.</summary>
        private static void Nip(Pawn a, Pawn x)
        {
            if (!Harm.On || !Harm.SystemOn(HarmKinds.StrangerNip.system)) return;
            if (!x.Position.InHorDistOf(a.Position, 2.5f) && !a.CanReach(x, PathEndMode.Touch, Danger.Some)) return;
            if (!Harm.Roll(x, HarmKinds.StrangerNip, StrangerAnimalsMath.NipBase)) return;
            var where = Rand.Element(HurtWhere.Hand, HurtWhere.Arm, HurtWhere.Leg);
            var wound = Harm.Injure(x, HurtKind.Bite, where, StrangerAnimalsMath.NipLow, StrangerAnimalsMath.NipHigh, HarmKinds.StrangerNip, HurtClass.Injury, a);
            if (wound == null) return;
            a.rotationTracker?.FaceTarget(x);
            SayTo(x, a, "nipped");
            AnimalTempers.Noted(a, "CC_Stranger_Did_Nipped", x.Named("OTHER"));
            // together: the bite is on the map where the animal stands by them; the message names both.
            Notify.Message("CC_Stranger_Nip".Translate(a.Named("PET"), x.Named("VISITOR"), (x.Faction?.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                new LookTargets(x), MessageTypeDefOf.NegativeEvent, Importance.Notable);
            if (x.Faction != null && !x.Faction.IsPlayer) FactionMemory.Note(x.Faction, "nipped", x.LabelShort);
        }

        /// <summary>Two animals come to blows: a few bites on each (the game's own damage), shown with a message.</summary>
        private static void Scuffle(Pawn a, Pawn b)
        {
            if (!a.Position.InHorDistOf(b.Position, 4f)) return;
            foreach (var (one, other) in new[] { (a, b), (b, a) })
            {
                if (one.Dead || one.Destroyed) continue;
                var def = Rand.Bool ? DamageDefOf.Bite : DamageDefOf.Scratch;
                one.TakeDamage(new DamageInfo(def, Rand.Range(StrangerAnimalsMath.ScuffleLow, StrangerAnimalsMath.ScuffleHigh), 0f, -1f, null));
            }
            if (!QuietWondersFx.Show(a.Map, "QW_RunDust", a.DrawPos, null, 0.8f)) FleckMaker.ThrowDustPuff(a.DrawPos, a.Map, 1f);
            AnimalTempers.Noted(a, "CC_Stranger_Did_Scuffled", b.Named("OTHER"));
            // together: the two animals at each other on the map; the message names both.
            Notify.Message("CC_Stranger_Scuffle".Translate(a.Named("PET"), b.Named("OTHER"), (b.Faction?.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                new LookTargets(new[] { a, b }), MessageTypeDefOf.NegativeEvent, Importance.Notable);
        }

        // ---------------- The herd ----------------

        /// <summary>A visitor's predator near the colony's herd: a few of them shy off from it.</summary>
        private static void HerdShies(Map map, List<Pawn> theirs)
        {
            foreach (var w in theirs.Where(t => t.RaceProps.predator))
            {
                if (!Rand.Chance(Mathf.Min(1f, StrangerAnimalsMath.ShyChance * Rate))) continue;
                var herd = map.mapPawns.SpawnedColonyAnimals.Where(h => AnimalFacts.Livestock(h) && !h.RaceProps.predator && h.Position.InHorDistOf(w.Position, StrangerAnimalsMath.ShyRange)
                                                                      && AnimalTempers.Free(h)).Take(StrangerAnimalsMath.ShyMost).ToList();
                if (herd.Count == 0 || !AnimalTempers.Ready("stranger:shy|" + w.thingIDNumber, StrangerAnimalsMath.ShyHours / 24f)) continue;
                foreach (var h in herd)
                {
                    var flee = FleeUtility.FleeJob(h, w, 12);
                    if (flee != null) AnimalDays.Start(h, flee);
                }
                AnimalTempers.Noted(herd[0], "CC_Stranger_Did_Shied", w.Named("OTHER"));
            }
        }

        // ---------------- A visitor's child ----------------

        /// <summary>A visitor's child near a colony dog, both free: a game of chase.</summary>
        private static void ChildPlay(List<Pawn> ours, List<Pawn> strangers)
        {
            foreach (var c in strangers.Where(s => s.DevelopmentalStage == DevelopmentalStage.Child && s.Awake() && Together.Able(s)))
            {
                if (c.CurJobDef == AnimalDaysDefOf.Rimfolk_PlayWithAnimal || VisitorTrade.HeldByStory(c)) continue;
                var dog = ours.Where(a => Dog(a) && a.Position.InHorDistOf(c.Position, StrangerAnimalsMath.ChildPlayRange) && c.CanReach(a, PathEndMode.Touch, Danger.None))
                    .OrderBy(a => a.Position.DistanceToSquared(c.Position)).FirstOrDefault();
                if (dog == null || !Rand.Chance(Mathf.Min(1f, StrangerAnimalsMath.ChildPlayChance * Rate))) continue;
                if (!AnimalTempers.Ready("stranger:play|" + c.thingIDNumber, 0.5f)) continue;
                // together: the child and the dog run about each other (AnimalDays.Play).
                if (!AnimalDays.Play(c, dog, StrangerAnimalsMath.ChildPlayTicks)) continue;
                ours.Remove(dog);
                return;
            }
        }

        // ---------------- Remembered ----------------

        /// <summary>A visitor petted (or threw a stick for) one of the colony's animals: it will know them again.</summary>
        internal static void Petted(Pawn a, Pawn x)
        {
            if (a == null || x == null || !AnimalFacts.Ours(a) || x.Faction == Faction.OfPlayer) return;
            var book = AnimalBook.Instance;
            if (book?.visitorFriends == null) return;
            var f = book.visitorFriends.FirstOrDefault(v => v.animal == a.thingIDNumber && v.visitor == x.thingIDNumber);
            if (f == null)
            {
                f = new AnimalFriend { animal = a.thingIDNumber, visitor = x.thingIDNumber };
                book.visitorFriends.Add(f);
            }
            f.name = x.LabelShort;
            f.tick = Now;
            book.TrimFriends(Now);
        }

        // ---------------- Words ----------------

        private static string Line(Pawn who, string moment, Pawn a, Pawn other)
        {
            if (!Speech.On) return null;
            string line = Flavor.FromPool(Pool, who, null, null, moment);
            return line.NullOrEmpty() ? null : line.Formatted(who.Named("PAWN"), a.Named("PET"), (other ?? a).Named("OTHER")).Resolve();
        }

        /// <summary>A visitor's word to the animal (or about it) beside them.</summary>
        private static void SayTo(Pawn x, Pawn a, string moment)
        {
            if (x == null || !x.Spawned || !Together.Able(x)) return;
            string line = Line(x, moment, a, null);
            // apart: said to the animal beside them (an animal can't answer; Speech shows it over their head).
            if (!line.NullOrEmpty()) Speech.Say(x, line);
        }
    }
}
