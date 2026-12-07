using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The same face comes back (docs/content-B1-proposals.md, proposal 12): each of the peoples keeps one known face, someone
    /// of theirs whose answer at the gate went well or who worked or talked with one of the colony, kept with the colony's
    /// regulars (Happenings/Regulars.cs, kind <see cref="RegularMath.Face"/>, four at most). Their people's later touchpoints
    /// and callers cast that person when the kind fits, half the time (<see cref="PeopleLateMath.FaceChance"/>): they are
    /// greeted by name by the colonist they knew, who walks over if need be, and ask after them (a small good feeling for
    /// that colonist); of a friend who has died or is away they say so. A cold answer loosens the tie, as with the road's
    /// regulars; the World page names them; when they die out in the world, their people say so at their next visit.
    /// </summary>
    public static class PeopleFaces
    {
        private static int Now => Find.TickManager.TicksGame;

        public const string Pool = "Rimfolk_Pool_FaceBack";

        private static ThoughtDef backThought;

        public static ThoughtDef BackThought => backThought ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_Face_Back");

        // ================= Who becomes a known face =================

        /// <summary>
        /// One of a people's visitors the colony got on with (a warm answer at the gate, a talk at their work, a warm chat with
        /// one of the colony): their people's known face, unless they have one already; <paramref name="warmAnswer"/> adds to
        /// the bond of one who is.
        /// </summary>
        public static void Note(Pawn x, Pawn friend, bool warmAnswer)
        {
            var t = CouncilGameComponent.Instance?.happenings;
            if (t == null || x == null || x.Dead || x.RaceProps?.Humanlike != true || x.Faction == null || x.Faction.IsPlayer || x.DevelopmentalStage.Juvenile()) return;
            if (x.IsPrisoner || x.IsSlave || x.Faction.HostileTo(Faction.OfPlayer) || !Peoples.IsOurs(x.Faction)) return;
            if (friend != null && (!friend.IsColonist || friend.Dead)) friend = null;
            try
            {
                var r = Regulars.Of(x);
                if (r != null)
                {
                    if (r.kind != RegularMath.Face) return;
                    r.lastTick = Now;
                    if (warmAnswer) r.bond += RegularMath.Warm;
                    if (friend != null && (r.friendOf == null || r.friendOf.Dead || !r.friendOf.IsColonist)) r.friendOf = friend;
                    return;
                }
                var theirs = t.regulars.FirstOrDefault(q => q.kind == RegularMath.Face && q.faction == x.Faction);
                if (theirs != null && theirs.Alive) return;
                if (theirs != null) Regulars.Forget(theirs);
                r = new Regular { id = t.nextRegularId++, pawn = x, kind = RegularMath.Face, faction = x.Faction, friendOf = friend, visits = 1, lastTick = Now };
                t.regulars.Add(r);
                r.bond = RegularMath.Warm;
                WorldLedger.Keep(x, KeepFor.Regular);
                var faces = t.regulars.Where(q => q.kind == RegularMath.Face).ToList();
                while (faces.Count > RegularMath.FaceMax)
                {
                    int i = RegularMath.Weakest(faces.Select(q => q.bond).ToArray(), faces.Select(q => q.DaysSince).ToArray());
                    if (i < 0) break;
                    Regulars.Forget(faces[i]);
                    faces.RemoveAt(i);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a known face noted", e);
            }
        }

        /// <summary>A talk between one of the colony and a people's visitor that left them warmer (the onlookers, the outsiders' book).</summary>
        public static void Talked(Pawn c, Pawn x) => Note(x, c, false);

        // ================= Cast again =================

        /// <summary>The faces on offer while a people's event is cast (Arrivals.Make takes one), and the one taken.</summary>
        public sealed class Offer : IDisposable
        {
            public List<Regular> faces;
            public bool offered;
            public Regular face;

            /// <summary>The cast is done again without them.</summary>
            public void Off()
            {
                face = null;
                offered = true;
            }

            public void Dispose()
            {
                if (current == this) current = null;
            }
        }

        private static Offer current;

        /// <summary>The scope of a people's event being cast (IncidentWorker_Happening): the known faces free to come, or null.</summary>
        public static Offer Casting(IncidentDef def, Map map)
        {
            if (def == null || map == null || !PeopleLateMath.CastsFace(def.defName)) return null;
            try
            {
                var faces = Regulars.All.Where(r => r.kind == RegularMath.Face && r.Alive && !r.pawn.Spawned && WorldSituationWorker.FreeInWorld(r.pawn)
                                                    && r.DaysSince >= PeopleLateMath.FaceGapDays && Arrivals.Usable(r.faction)).ToList();
                if (faces.Count == 0) return null;
                current = new Offer { faces = faces };
                return current;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a known face: casting", e);
                return null;
            }
        }

        /// <summary>
        /// The first person an event makes for a people while it is cast (Arrivals.Make): their known face when they fit the
        /// kind, sex and age asked for, half the time; else null and someone new is made, as ever.
        /// </summary>
        public static Pawn Take(PawnKindDef kind, Faction faction, FloatRange? age, Gender? gender, string lastName, bool child, Pawn kinOf)
        {
            var o = current;
            if (o == null || o.offered || faction == null) return null;
            var r = o.faces.FirstOrDefault(q => q.faction == faction);
            if (r == null) return null;
            o.offered = true;
            var p = r.pawn;
            if (p == null || p.Dead || p.Spawned) return null;
            bool kindFits = kind == null || kind == p.kindDef || kind == Arrivals.PersonKind(faction);
            bool ageOk = age == null || age.Value.Includes(p.ageTracker.AgeBiologicalYearsFloat);
            if (!PeopleLateMath.FaceFits(kindFits, child, !lastName.NullOrEmpty(), kinOf != null, gender == null || gender == p.gender, ageOk)) return null;
            if (!Rand.Chance(PeopleLateMath.FaceChance)) return null;
            o.face = r;
            return p;
        }

        /// <summary>
        /// The known face came as the event's visitor (after its letter): seen again, and the colonist they knew greets them by
        /// name when the two are together, walking over to them if no moment comes by itself.
        /// </summary>
        public static void Came(Regular r, HappeningContext ctx)
        {
            var x = r?.pawn;
            if (x == null || ctx?.map == null) return;
            r.visits++;
            r.lastTick = Now;
            var friend = r.friendOf;
            bool named = friend != null, alive = named && !friend.Dead && friend.IsColonist;
            bool here = alive && friend.Spawned && friend.Map == ctx.map;
            string tag = PeopleLateMath.ArriveTag(named, alive, here);
            if (tag == "ask")
            {
                // together: when the two are together, the colonist walking over to find them if need be (seekAfter).
                Together.When("face|" + r.id, friend, x, () => Greet(r, friend), PeopleLateMath.GreetHours, PeopleLateMath.GreetSeekHours);
                return;
            }
            if (waiting.Count > 8) waiting.RemoveAt(0);
            waiting.Add((x, tag, friend?.LabelShort ?? "", Now + GenDate.TicksPerHour * (int)PeopleLateMath.GreetHours));
        }

        /// <summary>The colonist greets their old acquaintance by name, and they ask after them: a small good feeling.</summary>
        private static void Greet(Regular r, Pawn friend)
        {
            var x = r?.pawn;
            if (x == null || friend == null) return;
            try
            {
                string greet = Flavor.FromPool(Pool, friend, null, null, "greet");
                string ask = Flavor.FromPool(Pool, x, null, null, "ask");
                // together: Together.When fired this with the two together; the greeting and the question said in turn, each
                // once the one before has been read (OutsiderTalk's scenes: not saved, dropped when the two part).
                OutsiderTalk.Play(friend, x, new List<(bool, string)>
                {
                    (true, greet.NullOrEmpty() ? null : greet.Formatted(x.LabelShort.Named("NAME")).Resolve()),
                    (false, ask.NullOrEmpty() ? null : ask.Formatted(friend.Named("FRIEND")).Resolve())
                });
                var def = BackThought;
                if (def != null && friend.needs?.mood != null) CouncilGameComponent.GiveThought(friend, def, x);
                Outsiders.Remember(friend, x, OutsiderAct.Chat, null, PeopleOnlookMath.TalkRegard, PeopleOnlookMath.TalkWarmth, setLast: false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a known face greeted", e);
            }
        }

        /// <summary>A known face whose friend is away, dead or none: what they say to the first of the colony beside them (unsaved).</summary>
        private static readonly List<(Pawn x, string tag, string friend, int until)> waiting = new List<(Pawn, string, string, int)>();

        public static void Forget()
        {
            waiting.Clear();
            current = null;
        }

        /// <summary>The hour (PeopleAfter.Hourly): a known face's word to whoever of the colony is beside them, and a death told.</summary>
        public static void Hourly(int now)
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var (x, tag, friend, until) = waiting[i];
                if (now > until || x == null || x.Dead || x.Map == null && !x.Spawned)
                {
                    waiting.RemoveAt(i);
                    continue;
                }
                if (!x.Spawned || !Together.Able(x)) continue;
                var c = x.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => Together.Can(x, p));
                if (c == null) continue;
                waiting.RemoveAt(i);
                try
                {
                    string line = Flavor.FromPool(Pool, x, null, null, tag);
                    // together: said to one of the colony beside them (Together.Can).
                    if (!line.NullOrEmpty()) Speech.Say(x, line.Formatted(friend.Named("FRIEND")).Resolve(), c);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("a known face's word", e);
                }
            }
            Deaths(now);
        }

        // ================= Their death told =================

        /// <summary>A known face died out in the world (Regulars.Daily): their people will say so at their next visit.</summary>
        public static void Died(Regular r)
        {
            var book = PeopleAfterBook.Instance;
            var p = r?.pawn;
            if (book == null || p == null || r.faction == null) return;
            // Died at the colony: it saw it for itself. Where they died is noted as they die (Dying), since their body may be
            // gone by the day's look (burned, butchered); without that note, their body at one of its homes says so.
            if (!PeopleLateMath.DeathToTell(r.diedWhere, p.Corpse?.MapHeld != null && p.Corpse.MapHeld.IsPlayerHome)) return;
            PeopleLateMath.KeepDeath(book.faceDeaths, PeopleLateMath.DeathEntry(r.faction.loadID, p.LabelShort, r.friendOf?.LabelShort, Now));
        }

        /// <summary>
        /// One about to die (Pawn.Kill): a known face's death noted as at the colony (one of its homes, or a map with its people
        /// on it, who saw it) or away.
        /// </summary>
        public static void Dying(Pawn p)
        {
            if (p == null || p.Dead || p.RaceProps?.Humanlike != true || p.IsColonist) return;
            foreach (var r in Regulars.All)
            {
                if (r?.pawn != p || r.kind != RegularMath.Face) continue;
                var map = p.MapHeld;
                bool seen = map != null && (map.IsPlayerHome || map.mapPawns.FreeColonistsSpawnedCount > 0);
                r.diedWhere = seen ? PeopleLateMath.DiedAtColony : PeopleLateMath.DiedAway;
            }
        }

        private static void Deaths(int now)
        {
            var book = PeopleAfterBook.Instance;
            if (book == null || book.faceDeaths.Count == 0) return;
            for (int i = book.faceDeaths.Count - 1; i >= 0; i--)
            {
                if (!PeopleLateMath.ParseDeath(book.faceDeaths[i], out int fid, out string name, out string friend, out int tick) || now - tick > PeopleLateMath.DeathToldDays * GenDate.TicksPerDay)
                {
                    book.faceDeaths.RemoveAt(i);
                    continue;
                }
                var f = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(q => q.loadID == fid);
                if (f == null)
                {
                    book.faceDeaths.RemoveAt(i);
                    continue;
                }
                var x = PeopleAfter.VisitorOf(f, out var map);
                if (x == null) continue;
                book.faceDeaths.RemoveAt(i);
                try
                {
                    string line = Flavor.FromPool(Pool, x, null, null, friend.NullOrEmpty() ? "died" : "diedFriend");
                    // apart: said aloud by their visitor, of one of theirs who died far away.
                    if (!line.NullOrEmpty()) Speech.Say(x, line.Formatted(name.Named("NAME"), (friend ?? "").Named("FRIEND")).Resolve());
                    Notify.Message("CC_Face_DiedTold".Translate(f.Name.Named("FACTION"), name.Named("NAME")).Resolve(), new LookTargets(x), MessageTypeDefOf.NeutralEvent, Importance.Notable);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("a known face's death told", e);
                }
            }
        }

        // ================= The World page =================

        /// <summary>A known face in the World page's line of those the colony keeps up with.</summary>
        public static string LineOf(Regular r)
        {
            var friend = r.friendOf;
            string people = r.faction?.Name ?? "?";
            return friend != null && !friend.Dead
                ? "CC_Face_One".Translate(r.pawn.Named("X"), people.Named("FACTION"), friend.Named("FRIEND")).Resolve()
                : "CC_Face_OneAlone".Translate(r.pawn.Named("X"), people.Named("FACTION")).Resolve();
        }
    }

    /// <summary>A known face about to die: where, noted (PeopleFaces.Dying).</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_PeopleFacesDying
    {
        public static void Prefix(Pawn __instance)
        {
            if (!RimfolkPatches.On || __instance == null || __instance.Dead) return;
            try
            {
                PeopleFaces.Dying(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a known face's death, where", e);
            }
        }
    }
}
