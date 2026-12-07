using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// One god's intention toward the colony while it runs, and after it ended (the last few, for the god's rest and its
    /// next intention): what it wants, from what, at which home, where its arc stands (its signs, its act, what follows),
    /// who it is meant for, and what one of the colony made of it. Hidden state: never shown, told or put in a number.
    /// </summary>
    public class GodArc : IExposable
    {
        public int god = -1, home = HomesMath.None;
        public GodIntent intent;
        public IntentCause cause;
        public GodArcStage stage;
        public int since, stageAt, signs;
        public bool acted;
        public int actAt = -1;
        /// <summary>The colony's standing with the god when the arc began (how far it moved tells how it ended).</summary>
        public float favourAt;
        /// <summary>The one it is meant for (a devotee, the one who made a vow, a newcomer, the dying): their happenings lean to them.</summary>
        public Pawn target;
        /// <summary>What one of the colony took it for after its first sign, who, and the god they took it for (-1: none they could name).</summary>
        public GodIntent guessed;
        public Pawn guesser;
        public string guesserName;
        public int taken = -1;
        /// <summary>When the guess is said (a little after the first sign), and when its coming true is (a little after the act).</summary>
        public int sayAt = -1, foretoldAt = -1;
        public GodArcEnd end;
        public int endAt = -1;

        public bool Running => stage != GodArcStage.None;

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (target != null && (target.Discarded || target.Dead)) target = null;
                if (guesser != null && (guesser.Discarded || guesser.Dead)) guesser = null;
            }
            Scribe_Values.Look(ref god, "god", -1);
            Scribe_Values.Look(ref home, "home", HomesMath.None);
            Scribe_Values.Look(ref intent, "intent");
            Scribe_Values.Look(ref cause, "cause");
            Scribe_Values.Look(ref stage, "stage");
            Scribe_Values.Look(ref since, "since");
            Scribe_Values.Look(ref stageAt, "stageAt");
            Scribe_Values.Look(ref signs, "signs");
            Scribe_Values.Look(ref acted, "acted");
            Scribe_Values.Look(ref actAt, "actAt", -1);
            Scribe_Values.Look(ref favourAt, "favourAt");
            Scribe_References.Look(ref target, "target");
            Scribe_Values.Look(ref guessed, "guessed");
            Scribe_References.Look(ref guesser, "guesser");
            Scribe_Values.Look(ref guesserName, "guesserName");
            Scribe_Values.Look(ref taken, "taken", -1);
            Scribe_Values.Look(ref sayAt, "sayAt", -1);
            Scribe_Values.Look(ref foretoldAt, "foretoldAt", -1);
            Scribe_Values.Look(ref end, "end");
            Scribe_Values.Look(ref endAt, "endAt", -1);
        }
    }

    /// <summary>The gods' intentions in a game (an older save starts with none): the arcs running, the last ones ended, and the colony's last act of a god.</summary>
    public class GodIntentionsBook : GameComponent
    {
        public List<GodArc> arcs = new List<GodArc>();
        public List<GodArc> past = new List<GodArc>();
        public int lastActAt = -999999, lastActGod = -1, lastFormedAt = -999999;

        /// <summary>The ended arcs kept: enough for every god's rest and its next intention.</summary>
        public const int MaxPast = 40;

        private static GodIntentionsBook cached;
        private static Game cachedGame;

        public GodIntentionsBook(Game game)
        {
        }

        public static GodIntentionsBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<GodIntentionsBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public GodArc ArcOf(int god) => arcs.FirstOrDefault(a => a != null && a.god == god && a.Running);

        public GodArc LastOf(int god) => past.LastOrDefault(a => a != null && a.god == god);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref arcs, "arcs", LookMode.Deep);
            Scribe_Collections.Look(ref past, "past", LookMode.Deep);
            Scribe_Values.Look(ref lastActAt, "lastActAt", -999999);
            Scribe_Values.Look(ref lastActGod, "lastActGod", -1);
            Scribe_Values.Look(ref lastFormedAt, "lastFormedAt", -999999);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                arcs ??= new List<GodArc>();
                past ??= new List<GodArc>();
                arcs.RemoveAll(a => a == null || !a.Running);
                past.RemoveAll(a => a == null);
            }
        }
    }

    /// <summary>
    /// The gods' intentions in the game (GodIntentionsMath has the rules; docs/gods-intentions.md the design and the numbers).
    /// Once a day each god without one may take up an intention toward a home, from what happened there and by its character;
    /// every chance of the gods' doings goes through <see cref="Scale"/> (GodWill's overloads); every doing that came tells
    /// <see cref="Happened"/>, which moves its god's arc on. What the colony learns of it is only what its people make of it:
    /// one of them says what they think a god's first sign means, the keeper writes it in the book as theirs, the act may
    /// bear them out, and the keeper writes how it went when it is over, attributed and possibly wrong. Never a message,
    /// a meter or a window.
    /// </summary>
    public static class GodIntentions
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static GodIntentionsBook Book => Gods.On ? GodIntentionsBook.Instance : null;

        /// <summary>
        /// The times' lean on how often the gods take something up at a home (Story/Times/: a time of signs draws them most at
        /// its height, a hard time a little, a quiet one lets them be), by the times' own setting (GodIntentionsMath.TimeLean).
        /// </summary>
        public static float TimeLean(Map map)
        {
            try
            {
                var lean = ColonyCouncilMod.Settings?.timesLean ?? TimesLean.Light;
                var now = TimesTracker.CurrentFor(map);
                return GodIntentionsMath.TimeLean(now.key, now.stage, (int)lean);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the gods and the times", e);
                return 1f;
            }
        }

        // ================= The gate =================

        /// <summary>
        /// A doing's will with its god's intention on it (GodWill.Of with its beat): an act only in its god's act and only if it
        /// serves it, a sign mostly in an arc, a moment between the colony's people more where its god is at work, a quiet
        /// stretch after another god's act (GodIntentionsMath.Scale). Unchanged for no god or without the book.
        /// </summary>
        public static float Scale(God g, Map map, GodBeat beat, GodIntent fits, float will)
        {
            var b = Book;
            if (g == null || b == null || beat == GodBeat.Follow) return will;
            int now = Now;
            int key = Gods.HomeKey(map);
            var arc = b.ArcOf(g.id);
            if (arc != null && arc.home != key) arc = null;
            bool resting = arc == null && RestUntil(b, g) > now;
            bool quiet = Quiet(b, g, arc, now);
            return GodIntentionsMath.Scale(beat, arc?.stage ?? GodArcStage.None, arc?.intent ?? GodIntent.None, arc != null && (fits & arc.intent) != 0, resting, quiet, will);
        }

        /// <summary>Another god's act lately keeps this one waiting, except at its own festival (the colony called it).</summary>
        private static bool Quiet(GodIntentionsBook b, God g, GodArc arc, int now) =>
            b.lastActGod >= 0 && b.lastActGod != g.id && now - b.lastActAt < GodIntentionsMath.QuietDays * GenDate.TicksPerDay && arc?.cause != IntentCause.Festival;

        /// <summary>
        /// A shown god's own act on the map that no chance of the gate paces (the walking god's anger, GodWalk) waits as the
        /// gate's acts do: through another god's quiet stretch, and while its intention here is to be left alone.
        /// </summary>
        public static bool HeldBack(God g, Map map)
        {
            var b = Book;
            if (g == null || map == null || b == null) return false;
            var arc = b.ArcOf(g.id);
            if (arc != null && arc.home != Gods.HomeKey(map)) arc = null;
            return GodIntentionsMath.HeldBack(Quiet(b, g, arc, Now), arc?.intent ?? GodIntent.None);
        }

        /// <summary>A happening of the gods' own (OwnHappenings, Between) came: its god's arc moves on.</summary>
        public static void Happened(God g, Map map, OwnHappening h)
        {
            var (beat, fits) = GodIntentionsMath.Of(h);
            Happened(g, map, beat, fits);
        }

        private static int noteGod = -1, noteAt = -1;
        private static GodBeat noteBeat;

        /// <summary>
        /// A doing of a god came at a home (<paramref name="beat"/>: a sign, an act, a moment; <paramref name="fits"/>: what it
        /// can serve): an act that serves its god's intention moves the arc to what follows (a guess it bears out is credited a
        /// little after), any act starts the quiet stretch for the other gods, a sign that serves it is counted (the first one
        /// is talked about a little after).
        /// </summary>
        public static void Happened(God g, Map map, GodBeat beat, GodIntent fits)
        {
            var b = Book;
            if (g == null || b == null || beat == GodBeat.Follow) return;
            try
            {
                int now = Now;
                // One doing can tell twice (its frame and its own code): once within two hours is enough.
                if (noteGod == g.id && noteBeat == beat && now - noteAt >= 0 && now - noteAt < 2 * GenDate.TicksPerHour) return;
                noteGod = g.id;
                noteBeat = beat;
                noteAt = now;
                var arc = b.ArcOf(g.id);
                // A doing at another home leaves its arc here as it is (Scale reads it the same way).
                if (arc != null && map != null && arc.home != Gods.HomeKey(map)) arc = null;
                bool serves = arc != null && (fits & arc.intent) != 0;
                if (beat == GodBeat.Act || beat == GodBeat.Herald)
                {
                    b.lastActAt = now;
                    b.lastActGod = g.id;
                    if (serves && (arc.stage == GodArcStage.Signs || arc.stage == GodArcStage.Act))
                    {
                        arc.acted = true;
                        arc.actAt = now;
                        arc.stage = GodArcStage.After;
                        arc.stageAt = now;
                        if (arc.guessed != GodIntent.None && GodIntentionsMath.CameTrue(arc.guessed, fits)) arc.foretoldAt = now + Rand.RangeInclusive(2, 5) * GenDate.TicksPerHour;
                    }
                    return;
                }
                if (!serves) return;
                arc.signs++;
                if (arc.guessed == GodIntent.None && arc.sayAt < 0) arc.sayAt = now + Rand.RangeInclusive(1, 3) * GenDate.TicksPerHour;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: an intention's doing", e);
            }
        }

        // ================= What a god could act on =================

        private static readonly Dictionary<(int god, int home, GodIntent fits), (int at, GodPaceMath.Trigger t)> ready = new Dictionary<(int, int, GodIntent), (int, GodPaceMath.Trigger)>();
        private static Game readyGame;

        /// <summary>
        /// One of a god's acts found its reason on the land (OwnHappenings.Due with a reason, a doing's chance asked with
        /// one): the god's eye falls on it for a few days (GodIntentionsMath.ReadyDays).
        /// </summary>
        public static void Ready(God g, Map map, GodIntent fits, GodPaceMath.Trigger t)
        {
            if (g == null || map == null || fits == GodIntent.None || t == GodPaceMath.Trigger.None || Book == null) return;
            Fresh();
            var k = (g.id, Gods.HomeKey(map), fits);
            if (ready.TryGetValue(k, out var was) && was.t == GodPaceMath.Trigger.Strong && t == GodPaceMath.Trigger.Ordinary && Now - was.at < GenDate.TicksPerDay) return;
            ready[k] = (Now, t);
        }

        private static readonly Dictionary<(int god, int home), int> festivals = new Dictionary<(int, int), int>();

        /// <summary>
        /// A god's festival kept at a home (OwnHappenings.FestivalKept): the colony called it by name, so a god with nothing
        /// else in mind takes up a reward at once, in its act (the festival was its sign; its own customs answer it the same
        /// day), past the home's count and its rest; and it is a cause for it the next few days.
        /// </summary>
        public static void Festival(God g, Map map)
        {
            var b = Book;
            if (g == null || map == null || b == null) return;
            Fresh();
            festivals[(g.id, Gods.HomeKey(map))] = Now;
            if (b.ArcOf(g.id) == null) Begin(b, g, map, GodIntent.Reward, IntentCause.Festival, null, Now, GodArcStage.Act);
        }

        /// <summary>What the gods' eyes fell on belongs to one game (a loaded one starts with none).</summary>
        private static void Fresh()
        {
            if (readyGame == Current.Game) return;
            readyGame = Current.Game;
            ready.Clear();
            festivals.Clear();
        }

        private static IEnumerable<(GodIntent fits, float strength)> ReadyOf(God g, int key, int now)
        {
            Fresh();
            foreach (var kv in ready)
                if (kv.Key.god == g.id && kv.Key.home == key && now - kv.Value.at <= GodIntentionsMath.ReadyDays * GenDate.TicksPerDay)
                    yield return (kv.Key.fits, GodIntentionsMath.ReadyStrength(kv.Value.t));
        }

        /// <summary>
        /// What a god could act on at a home today (GodIntentionsMath.Open): its acts whose reason was found lately, its own
        /// acts that come with an occasion and are free of their gap, its coming where it can come and the comings are free,
        /// a kindness where it is pleased, an anger where it is displeased, a rival to oppose.
        /// </summary>
        private static GodIntent Ways(God g, Map home, int key, int now)
        {
            var ways = GodIntent.None;
            foreach (var r in ReadyOf(g, key, now)) ways |= r.fits;
            var ob = OwnHappenings.Book;
            if (ob != null)
                foreach (var h in OwnHappeningsMath.Of(g.Key))
                {
                    var (beat, fits) = GodIntentionsMath.Of(h);
                    if (beat != GodBeat.Act || OwnHappeningsMath.PaceOf(h).mean > 0f) continue;
                    if (OwnHappeningsMath.Free(h, OwnHappenings.DaysSince(ob, h, now))) ways |= fits;
                }
            if (CanCome(g, home) && ComingsFree(now)) ways |= GodIntentionsMath.ComingFits;
            var word = Gods.Favour(g, home);
            // Helios gives to everyone alike, whatever the colony's standing (GodWays.Blind).
            if (word >= FavourWord.Pleased || GodWays.Blind(g)) ways |= GodIntent.Reward;
            if (word <= FavourWord.Displeased) ways |= GodIntent.Punish;
            if (Gods.Rivals(g).Count > 0) ways |= GodIntent.Oppose;
            return ways;
        }

        private static bool CanCome(God g, Map home)
        {
            try
            {
                return GodShapes.Stranger(g) || GodShapes.Rises(g) || SacredAnimal.KindsFor(g, home).Count > 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool ComingsFree(int now)
        {
            var c = GodsOnMapBook.Instance;
            if (c == null || now < GodsOnMapMath.EarliestDay * GenDate.TicksPerDay) return false;
            float Days(int at) => (now - at) / (float)GenDate.TicksPerDay;
            return Days(c.lastAny) >= GodsOnMapMath.AnyGapDays && (Days(c.lastStranger) >= GodsOnMapMath.StrangerGapDays || Days(c.lastAnimal) >= GodsOnMapMath.AnimalGapDays);
        }

        // ================= The gods' day =================

        /// <summary>The gods' day (GodBook.Daily): each arc a step on; each home a chance that one god takes up an intention.</summary>
        public static void Daily(int now)
        {
            var b = Book;
            if (b == null) return;
            Fresh();
            foreach (var arc in b.arcs.ToList())
            {
                try
                {
                    Step(b, arc, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: an intention's day", e);
                    Close(b, arc, GodArcEnd.Faded, now, false);
                }
            }
            foreach (var home in Homes.All.Where(m => m != null && m.IsPlayerHome).ToList())
            {
                try
                {
                    Form(b, home, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: an intention taken up", e);
                }
            }
        }

        /// <summary>The gods' hour (GodBook.Hourly): a guess said after a first sign, a guess borne out after the act.</summary>
        public static void Hourly(int now)
        {
            var b = Book;
            if (b == null) return;
            foreach (var arc in b.arcs.ToList())
            {
                try
                {
                    if (arc.sayAt >= 0 && now >= arc.sayAt)
                    {
                        arc.sayAt = -1;
                        Guess(arc);
                    }
                    if (arc.foretoldAt >= 0 && now >= arc.foretoldAt)
                    {
                        arc.foretoldAt = -1;
                        Foretold(arc);
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: an intention's words", e);
                }
            }
        }

        private static void Step(GodIntentionsBook b, GodArc arc, int now)
        {
            var g = Gods.ById(arc.god);
            if (g == null || g.kind == GodKind.Dead || Homes.MapOf(arc.home) == null)
            {
                Close(b, arc, GodArcEnd.Faded, now, false);
                return;
            }
            var next = GodIntentionsMath.Step(arc.intent, arc.stage, (now - arc.stageAt) / (float)GenDate.TicksPerDay, arc.signs, arc.acted, out var end);
            if (end != GodArcEnd.None)
            {
                Close(b, arc, end, now, true);
                return;
            }
            if (next == arc.stage) return;
            arc.stage = next;
            arc.stageAt = now;
        }

        /// <summary>An arc is over: how it went (by how the standing moved), kept for the god's rest and its next; the keeper writes how they read it, when the colony saw any of it.</summary>
        private static void Close(GodIntentionsBook b, GodArc arc, GodArcEnd end, int now, bool read)
        {
            var g = Gods.ById(arc.god);
            var home = Homes.MapOf(arc.home);
            float moved = g != null && home != null ? Gods.FavourValue(g, home) - arc.favourAt : 0f;
            arc.end = GodIntentionsMath.Outcome(end, moved);
            arc.endAt = now;
            arc.stage = GodArcStage.None;
            arc.sayAt = arc.foretoldAt = -1;
            b.arcs.Remove(arc);
            b.past.Add(arc);
            while (b.past.Count > GodIntentionsBook.MaxPast) b.past.RemoveAt(0);
            if (read && g != null && (arc.signs > 0 || arc.acted)) Read(arc, g);
            // The one it was meant for stays on the past arc while they live: the next arc it calls (Chain) is for them too.
            if (arc.target != null && (arc.target.Dead || arc.target.Discarded)) arc.target = null;
            arc.guesser = null;
        }

        /// <summary>When a god's rest after its last arc ends (by its nature after an act, else a short while).</summary>
        private static int RestUntil(GodIntentionsBook b, God g)
        {
            var last = b.LastOf(g.id);
            return last == null ? -1 : last.endAt + (int)(GodIntentionsMath.RestAfter(g.nature, last.acted) * GenDate.TicksPerDay);
        }

        // ================= An intention taken up =================

        /// <summary>What on a home's map calls the gods today, worked out once for all of them.</summary>
        private sealed class Facts
        {
            public Pawn died, dying, newborn, despair, newcomer;
            public bool hard, hungry, danger;
        }

        private static Facts FactsOf(Map map)
        {
            var f = new Facts();
            f.died = Round2Council.DiedLately(map, 3f);
            foreach (var p in map.mapPawns.FreeColonistsSpawned)
            {
                if (p == null || p.Dead) continue;
                if (f.dying == null && p.Downed && p.health?.hediffSet?.hediffs != null && p.health.hediffSet.hediffs.Any(h => h?.CurStage != null && h.CurStage.lifeThreatening)) f.dying = p;
                if (f.newborn == null && p.DevelopmentalStage.Baby() && p.ageTracker != null && p.ageTracker.AgeBiologicalTicks < 3 * GenDate.TicksPerDay) f.newborn = p;
                var br = p.mindState?.mentalBreaker;
                var mood = p.needs?.mood;
                if (f.despair == null && br != null && mood != null && !p.DevelopmentalStage.Baby() && mood.CurLevel < br.BreakThresholdMajor) f.despair = p;
                if (f.newcomer == null && !p.DevelopmentalStage.Baby() && (p.records?.GetAsInt(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? int.MaxValue) < 7 * GenDate.TicksPerDay) f.newcomer = p;
            }
            var cm = map.gameConditionManager;
            f.hard = cm != null && (cm.ConditionIsActive(GameConditionDefOf.ColdSnap) || cm.ConditionIsActive(GameConditionDefOf.HeatWave)
                                    || cm.ConditionIsActive(GameConditionDefOf.ToxicFallout) || cm.ConditionIsActive(GameConditionDefOf.VolcanicWinter));
            f.hungry = OwnHappenings.FoodDays(map) < 4f;
            f.danger = MapFacts.ThreatOn(map);
            return f;
        }

        /// <summary>A day's look at a home: room for another arc there, one god (in a random order) may take up an intention.</summary>
        private static void Form(GodIntentionsBook b, Map home, int now)
        {
            int key = Gods.HomeKey(home);
            if (b.arcs.Count(a => a.home == key) >= GodIntentionsMath.MaxActive) return;
            if (now - b.lastFormedAt < GodIntentionsMath.FormGapDays * GenDate.TicksPerDay) return;
            Facts facts = null;
            foreach (var g in Gods.All.Where(x => x != null && x.kind != GodKind.Dead).InRandomOrder().ToList())
            {
                if (b.ArcOf(g.id) != null || RestUntil(b, g) > now || !OwnHappenings.Acts(g, home)) continue;
                facts ??= FactsOf(home);
                var causes = Causes(b, g, home, key, now, facts);
                var readyNow = ReadyOf(g, key, now).ToList();
                var ways = Ways(g, home, key, now);
                bool comes = CanCome(g, home);
                var scores = GodIntentionsMath.Scores(causes.Select(c => (c.cause, c.strength)), g.Key, g.nature,
                    i => GodIntentionsMath.Can(g.Key, i, comes) && GodIntentionsMath.Open(i, ways), readyNow);
                var (intent, score) = GodIntentionsMath.Choose(scores, Rand.Value);
                if (intent == GodIntent.None) continue;
                float chance = GodIntentionsMath.FormChance(score, GodWill.Of(g, home), StoryDirection.Factor(StoryWaysMath.Gods), TimeLean(home));
                if (!Rand.Chance(chance)) continue;
                // What called it most, and the one it is meant for when that was someone.
                var why = causes.Where(c => GodIntentionsMath.Calls(c.cause).Any(x => x.intent == intent)).OrderByDescending(c => c.strength).FirstOrDefault();
                bool fromReady = readyNow.Any(r => (r.fits & intent) != 0 && r.strength > (why.cause == IntentCause.Whim ? 0f : why.strength));
                Begin(b, g, home, intent, fromReady ? IntentCause.Ready : why.cause, why.who, now);
                return;
            }
        }

        /// <summary>Begins an arc: its signs first.</summary>
        private static GodArc Begin(GodIntentionsBook b, God g, Map home, GodIntent intent, IntentCause cause, Pawn who, int now, GodArcStage stage = GodArcStage.Signs)
        {
            var arc = new GodArc
            {
                god = g.id,
                home = Gods.HomeKey(home),
                intent = intent,
                cause = cause,
                stage = stage,
                since = now,
                stageAt = now,
                favourAt = Gods.FavourValue(g, home),
                target = intent == GodIntent.Test || intent == GodIntent.Claim || intent == GodIntent.Reward ? who : null
            };
            b.arcs.Add(arc);
            b.lastFormedAt = now;
            return arc;
        }

        /// <summary>The causes on the map that call a god now, each with its strength and, where it is someone, who.</summary>
        private static List<(IntentCause cause, float strength, Pawn who)> Causes(GodIntentionsBook b, God g, Map home, int key, int now, Facts f)
        {
            var list = new List<(IntentCause, float, Pawn)> { (IntentCause.Whim, GodIntentionsMath.WhimStrength, null) };
            void Add(IntentCause c, float s, Pawn who = null)
            {
                if (s > 0f) list.Add((c, Math.Min(1f, s), who));
            }
            void Domain(IntentCause c, float s, Pawn who)
            {
                float cares = GodIntentionsMath.Cares(c, g.domain, g.second);
                if (cares > 0f) Add(c, s * cares, who);
            }
            // Its stir (GodNear's situation), the colony's belief in it and its devoted.
            Add(IntentCause.Stir, GodNear.Situation(g, home) * 0.6f);
            float believers = 0f;
            Pawn devotee = null;
            float most = 0f;
            foreach (var p in home.mapPawns.FreeColonistsSpawned)
            {
                var h = PawnGods.Of(p, false)?.Of(g.id);
                if (h == null) continue;
                believers += GodWillMath.Believer(h.hold, h.dread);
                if (h.hold >= PawnGodsMath.DevotedFrom && h.hold > most)
                {
                    most = h.hold;
                    devotee = p;
                }
            }
            Add(IntentCause.Believers, 0.4f * GodWillMath.People(believers));
            if (devotee != null) Add(IntentCause.Devotee, GodIntentionsMath.DevoteeStrength, devotee);
            // A vow to it, open.
            var vow = Gods.Vows.FirstOrDefault(v => v != null && v.Open && v.god == g.id && v.home == key && v.pawn != null && !v.pawn.Dead);
            if (vow != null) Add(IntentCause.Vow, GodIntentionsMath.VowStrength, vow.pawn);
            // Prayers and gifts to it lately; too many to a cold god.
            int prayers = 0, gifts = 0;
            var worship = WorshipBook.Instance;
            int lately = GodWillMath.WorshipDays * GenDate.TicksPerDay;
            if (worship?.prayers != null) prayers = worship.prayers.Count(r => r != null && r.god == g.id && r.home == key && r.said && now - r.tick <= lately);
            if (worship?.offerings != null) gifts = worship.offerings.Count(o => o != null && o.god == g.id && o.home == key && now - o.chosen <= lately);
            Add(IntentCause.Prayers, GodIntentionsMath.Counted(prayers, GodIntentionsMath.PrayerStrength));
            Add(IntentCause.Gifts, GodIntentionsMath.Counted(gifts, GodIntentionsMath.GiftStrength));
            if (prayers + gifts >= GodIntentionsMath.PesteredFrom && (g.nature == GodNature.Cold || g.nature == GodNature.Grieving)) Add(IntentCause.Pestered, GodIntentionsMath.PesteredStrength);
            if (festivals.TryGetValue((g.id, key), out int fest) && now - fest <= 3 * GenDate.TicksPerDay) Add(IntentCause.Festival, GodIntentionsMath.FestivalStrength);
            // What the colony did that moved it lately, either way (a deed, an offence; a great offence as a desecration).
            var book = GodBook.Instance;
            if (book?.acts != null)
            {
                float good = 0f, bad = 0f;
                foreach (var a in book.acts)
                    if (a != null && a.god == g.id && a.home == key && a.kind == GodActKind.Favour && now - a.tick <= GodWillMath.DeedDays * GenDate.TicksPerDay)
                    {
                        if (a.favour >= GodWillMath.ActFrom) good = Math.Max(good, a.favour);
                        else if (a.favour <= -GodWillMath.ActFrom) bad = Math.Min(bad, a.favour);
                    }
                if (good > 0f) Add(IntentCause.Deed, GodIntentionsMath.DeedStrength);
                if (bad <= -GreatOffence) Add(IntentCause.Desecration, GodIntentionsMath.DesecrationStrength);
                else if (bad < 0f) Add(IntentCause.Offence, GodIntentionsMath.OffenceStrength);
            }
            if (book?.deeds != null && book.deeds.Any(d => d != null && d.home == key && d.domain == g.domain && now - d.tick <= GodWillMath.DeedDays * GenDate.TicksPerDay))
                Add(IntentCause.Deed, GodIntentionsMath.DeedStrength * 0.6f);
            // Its places on the land (GodIntentionPlaces): neglected, desecrated, a rival's.
            if (GodIntentionPlaces.Neglected(home, g)) Add(IntentCause.Neglect, GodIntentionsMath.NeglectStrength);
            if (GodIntentionPlaces.Desecrated(home, g)) Add(IntentCause.Desecration, GodIntentionsMath.DesecrationStrength);
            if (GodIntentionPlaces.RivalPlace(home, g)) Add(IntentCause.RivalPlace, GodIntentionsMath.RivalPlaceStrength);
            // A rival at work here, a quarrel it is in.
            var rivals = Gods.Rivals(g);
            if (rivals.Count > 0 && b.arcs.Any(a => a.home == key && rivals.Any(r => r.id == a.god))) Add(IntentCause.RivalActing, GodIntentionsMath.RivalActingStrength);
            var world = GodWorld.Book;
            if (world != null && world.Of("quarrel").Any(d => d != null && (d.god == g.id || d.other == g.id))) Add(IntentCause.Quarrel, GodIntentionsMath.QuarrelStrength);
            // The colony's people: a death, the dying, a newborn, one in despair, a newcomer (by its domains).
            if (f.died != null) Domain(IntentCause.Death, GodIntentionsMath.DeathStrength, null);
            if (f.dying != null) Domain(IntentCause.Dying, GodIntentionsMath.DyingStrength, f.dying);
            if (f.newborn != null) Domain(IntentCause.Birth, GodIntentionsMath.BirthStrength, f.newborn);
            if (f.despair != null) Domain(IntentCause.Despair, GodIntentionsMath.DespairStrength, f.despair);
            if (f.newcomer != null) Domain(IntentCause.Newcomer, GodIntentionsMath.NewcomerStrength, f.newcomer);
            // The land: a hard season, hunger, danger on the map.
            if (f.hard) Add(IntentCause.HardSeason, HardSeasonStrength);
            if (f.hungry) Domain(IntentCause.Hunger, GodIntentionsMath.HungerStrength, null);
            if (f.danger) Domain(IntentCause.Danger, GodIntentionsMath.DangerStrength, null);
            // How its last arc ended.
            var last = b.LastOf(g.id);
            var chain = last == null ? null : GodIntentionsMath.Chain(last.intent, last.end);
            if (chain != null && now - last.endAt <= GodIntentionsMath.ChainDays * GenDate.TicksPerDay) Add(chain.Value, GodIntentionsMath.ChainStrength, last.target);
            return list;
        }

        /// <summary>An offence this great (favour lost at once) counts as a desecration.</summary>
        private const float GreatOffence = 10f;

        /// <summary>A hard season's call (every god minds it, by character).</summary>
        private const float HardSeasonStrength = 0.5f;

        /// <summary>The one an intention is meant for weighs this much more when a doing of its god picks someone (GodWill.Lean).</summary>
        public const float TargetLean = 3f;

        /// <summary>A doing of a god picks whom it is about: the one its intention is meant for, more (GodWill.Lean).</summary>
        public static float Lean(God g, Pawn p)
        {
            var b = Book;
            if (g == null || p == null || b == null) return 1f;
            var arc = b.ArcOf(g.id);
            return arc != null && arc.target == p && (arc.stage == GodArcStage.Signs || arc.stage == GodArcStage.Act) ? TargetLean : 1f;
        }

        // ================= What the colony makes of it =================

        /// <summary>
        /// A little after a god's first sign, one of the colony (not a scoffer, the more readily the more they believe, or
        /// hold that god) says what they think it means, and the keeper writes it in the book as theirs: right more often than
        /// not (GodIntentionsMath.Guess), the god they take it for as the book's rules have it (GodLoreMath.Attribute).
        /// </summary>
        private static void Guess(GodArc arc)
        {
            var g = Gods.ById(arc.god);
            var map = Homes.MapOf(arc.home);
            if (g == null || map == null) return;
            var people = map.mapPawns.FreeColonistsSpawned.Where(p => OwnBetween.Able(p) && !Worship.Scoffer(p)).ToList();
            if (people.Count == 0) return;
            var others = people.Where(p => p != arc.target).ToList();
            if (others.Count > 0) people = others;
            var speaker = people.RandomElementByWeight(p => 0.2f + GodLore.Credence(p) + PawnGods.HoldOf(p, g) / 100f);
            var lore = GodLore.Instance;
            var taken = lore == null ? null : Gods.ByKey(GodLoreMath.Attribute(g.Key, lore.KnownOf(), Rand.Value));
            var guessed = GodIntentionsMath.Guess(arc.intent, GodLore.Credence(speaker), Rand.Value, Rand.Value);
            var target = arc.target != null && arc.target != speaker && arc.target.Spawned && arc.target.Map == map ? arc.target : null;
            string line = SayLine(guessed, taken, speaker, target);
            if (line.NullOrEmpty()) return;
            arc.guessed = guessed;
            arc.guesser = speaker;
            arc.guesserName = speaker.LabelShort;
            arc.taken = taken?.id ?? -1;
            Speech.Say(speaker, line);
            GodLore.Believes(speaker, taken, line);
        }

        /// <summary>The act bore the guess out: the one who said it says so, the book has it, and they hold the god they took it for a little more.</summary>
        private static void Foretold(GodArc arc)
        {
            var p = arc.guesser;
            if (p == null || p.Dead || !p.IsColonist) return;
            var taken = arc.taken >= 0 ? Gods.ById(arc.taken) : null;
            string line = Pick("CC_GodIntent_Foretold_", 2);
            if (line.NullOrEmpty()) return;
            if (p.Spawned && OwnBetween.Able(p)) Speech.Say(p, line);
            GodLore.Believes(p, taken, line);
            if (taken != null) PawnGods.Credited(p, taken);
        }

        /// <summary>When an arc is over, the keeper writes how they read it: what the god wanted (their own reading) and how it went.</summary>
        private static void Read(GodArc arc, God g)
        {
            var keeper = GodLore.Keeper(out _);
            var lore = GodLore.Instance;
            if (keeper == null || lore == null) return;
            var taken = Gods.ByKey(GodLoreMath.Attribute(g.Key, lore.KnownOf(), Rand.Value));
            var reading = arc.end == GodArcEnd.Faded ? arc.guessed != GodIntent.None ? arc.guessed : GodIntentionsMath.Guess(arc.intent, GodLore.Credence(keeper), Rand.Value, Rand.Value)
                : GodIntentionsMath.Guess(arc.intent, GodLore.Credence(keeper), Rand.Value, Rand.Value);
            string name = taken != null ? GodLore.NameOf(taken, keeper) : null;
            string what = ("CC_GodIntent_Read_" + reading + (name != null ? "_Named" : "_Unnamed")).Translate((name ?? "").Named("GOD")).Resolve();
            string how = ("CC_GodIntent_End_" + arc.end).Translate().Resolve();
            GodLore.Believes(keeper, taken, what + " " + how);
        }

        private static string SayLine(GodIntent guessed, God taken, Pawn speaker, Pawn target)
        {
            string name = taken != null ? GodLore.NameOf(taken, speaker) : null;
            string named = name != null ? "_Named" : "_Unnamed";
            string root = "CC_GodIntent_Say_" + guessed + named;
            if (target != null && (guessed == GodIntent.Test || guessed == GodIntent.Claim || guessed == GodIntent.Reward) && (root + "_Target").CanTranslate())
                return (root + "_Target").Translate((name ?? "").Named("GOD"), target.LabelShort.Named("TARGET")).Resolve();
            string key = root + "_" + Rand.RangeInclusive(0, 1);
            if (!key.CanTranslate()) key = root + "_0";
            return key.CanTranslate() ? key.Translate((name ?? "").Named("GOD")).Resolve() : null;
        }

        /// <summary>One of <paramref name="count"/> lines keyed <paramref name="root"/> and a number ("CC_GodIntent_Foretold_" and 0, 1).</summary>
        private static string Pick(string root, int count)
        {
            string key = root + Rand.Range(0, count);
            if (!key.CanTranslate()) key = root + "0";
            return key.CanTranslate() ? key.Translate().Resolve() : null;
        }

        // ================= The dev tools =================

        /// <summary>Dev: each god's intention, its stage, what called it and what was made of it; the last ended; for the log.</summary>
        public static string Report()
        {
            var b = Book;
            if (b == null) return "  (no book: the gods are off)";
            int now = Now;
            var lines = new List<string>();
            string D(int at) => ((now - at) / (float)GenDate.TicksPerDay).ToString("0.0") + "d";
            foreach (var a in b.arcs)
            {
                var g = Gods.ById(a.god);
                lines.Add("  " + (g?.name ?? "god " + a.god) + " at " + Homes.Name(Homes.MapOf(a.home)) + ": " + a.intent + " (from " + a.cause + "), " + a.stage + " for " + D(a.stageAt)
                          + ", begun " + D(a.since) + " ago, signs " + a.signs + (a.acted ? ", acted " + D(a.actAt) + " ago" : "") + (a.target != null ? ", meant for " + a.target.LabelShort : "")
                          + (a.guessed != GodIntent.None ? ", " + a.guesserName + " took it for " + a.guessed + " by " + (a.taken >= 0 ? Gods.ById(a.taken)?.name : "something") : ""));
            }
            if (lines.Count == 0) lines.Add("  no god pursues anything now");
            lines.Add("  last act: " + (b.lastActGod >= 0 ? Gods.ById(b.lastActGod)?.name + " " + D(b.lastActAt) + " ago" : "none") + "; last taken up " + (b.lastFormedAt > 0 ? D(b.lastFormedAt) + " ago" : "never"));
            foreach (var g in Gods.All.Where(x => x != null))
            {
                int rest = RestUntil(b, g);
                var last = b.LastOf(g.id);
                if (last == null && rest <= now) continue;
                lines.Add("  " + g.name + ": last " + last?.intent + " " + last?.end + " " + (last != null ? D(last.endAt) + " ago" : "") + (rest > now ? ", rests " + ((rest - now) / (float)GenDate.TicksPerDay).ToString("0.0") + "d more" : ""));
            }
            return string.Join("\n", lines);
        }

        /// <summary>Dev: a god takes up an intention at a home now, in its act (to see its acts come).</summary>
        public static string DevBegin(God g, Map map, GodIntent intent)
        {
            var b = Book;
            if (g == null || map == null || b == null) return "no book";
            var old = b.ArcOf(g.id);
            if (old != null) Close(b, old, GodArcEnd.Faded, Now, false);
            Begin(b, g, map, intent, IntentCause.Whim, null, Now, GodArcStage.Act);
            return g.name + " now means " + intent + " at " + Homes.Name(map) + ", in its act";
        }
    }
}
