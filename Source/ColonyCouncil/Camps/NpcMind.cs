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
    /// <summary>One person's stay on the map as their mind keeps it (NpcMind): values only, saved.</summary>
    public class NpcStay : IExposable
    {
        /// <summary>The person (thing id) and their group (NpcMind.GroupKey).</summary>
        public int pawn = -1, group;
        public string name;
        public int arrived, seen;
        public NpcWant want1, want2;
        public bool met1, met2;
        /// <summary>The colonist they came to see (an old friend, the colony's best crafter), by thing id; -1 none.</summary>
        public int with = -1;
        /// <summary>How their last stay went: -1 let down, 1 content, 0 neither or none.</summary>
        public int back;
        /// <summary>The colonist they know from before, greeted by name once (-1 none); the greeting's job.</summary>
        public int greet = -1, greetJob = -1;
        public bool greeted;
        public int quarrelled = -99999;
        public bool gave, leaving;
        /// <summary>How they feel about their stay at the last hour (0 to 1; -1 not yet known).</summary>
        public float mood = -1f;
        /// <summary>The colonist they liked best this stay (thing id; -1 none).</summary>
        public int liked = -1;

        public int Wants => (want1 != NpcWant.None ? 1 : 0) + (want2 != NpcWant.None ? 1 : 0);

        public int Met => (want1 != NpcWant.None && met1 ? 1 : 0) + (want2 != NpcWant.None && met2 ? 1 : 0);

        /// <summary>The first want still open, or None.</summary>
        public NpcWant Open => want1 != NpcWant.None && !met1 ? want1 : want2 != NpcWant.None && !met2 ? want2 : NpcWant.None;

        public bool Opens(NpcWant w) => w != NpcWant.None && (want1 == w && !met1 || want2 == w && !met2);

        public void SetMet(NpcWant w)
        {
            if (want1 == w) met1 = true;
            if (want2 == w) met2 = true;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawn, "pawn", -1);
            Scribe_Values.Look(ref group, "group");
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref arrived, "arrived");
            Scribe_Values.Look(ref seen, "seen");
            Scribe_Values.Look(ref want1, "want1");
            Scribe_Values.Look(ref want2, "want2");
            Scribe_Values.Look(ref met1, "met1");
            Scribe_Values.Look(ref met2, "met2");
            Scribe_Values.Look(ref with, "with", -1);
            Scribe_Values.Look(ref back, "back");
            Scribe_Values.Look(ref greet, "greet", -1);
            Scribe_Values.Look(ref greetJob, "greetJob", -1);
            Scribe_Values.Look(ref greeted, "greeted");
            Scribe_Values.Look(ref quarrelled, "quarrelled", -99999);
            Scribe_Values.Look(ref gave, "gave");
            Scribe_Values.Look(ref leaving, "leaving");
            Scribe_Values.Look(ref mood, "mood", -1f);
            Scribe_Values.Look(ref liked, "liked", -1);
        }
    }

    /// <summary>What one of them remembers of their last stay, for the next (NpcMind): values only, saved.</summary>
    public class NpcKnown : IExposable
    {
        public int pawn = -1;
        public int left;
        /// <summary>How they left: -1 let down, 1 content, 0 neither.</summary>
        public int parting;
        /// <summary>A want they didn't get, wanted again next time.</summary>
        public NpcWant missed;
        /// <summary>The colonist they liked best (thing id; -1 none).</summary>
        public int liked = -1;
        public int stays;

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawn, "pawn", -1);
            Scribe_Values.Look(ref left, "left");
            Scribe_Values.Look(ref parting, "parting");
            Scribe_Values.Look(ref missed, "missed");
            Scribe_Values.Look(ref liked, "liked", -1);
            Scribe_Values.Look(ref stays, "stays");
        }
    }

    /// <summary>The stays of the people on the colony's maps and what they remember of earlier ones (NpcMind).</summary>
    public class NpcMindBook : GameComponent
    {
        public List<NpcStay> stays = new List<NpcStay>();
        public List<NpcKnown> known = new List<NpcKnown>();
        /// <summary>Groups whose stay was made shorter or longer (once a stay), and those whose parting was told.</summary>
        public List<int> shifted = new List<int>(), told = new List<int>();

        [Unsaved] private Dictionary<int, NpcStay> index;

        private static Game cachedGame;
        private static NpcMindBook cached;

        public NpcMindBook(Game game)
        {
        }

        public static NpcMindBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<NpcMindBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public NpcStay StayOf(int pawn)
        {
            if (index == null)
            {
                index = new Dictionary<int, NpcStay>();
                foreach (var s in stays)
                    if (s != null)
                        index[s.pawn] = s;
            }
            return index.TryGetValue(pawn, out var x) ? x : null;
        }

        public void Add(NpcStay s)
        {
            stays.Add(s);
            while (stays.Count > NpcMindMath.MaxStays) stays.RemoveAt(0);
            index = null;
        }

        public void Drop(Predicate<NpcStay> gone)
        {
            if (stays.RemoveAll(gone) > 0) index = null;
        }

        public NpcKnown KnownOf(int pawn) => known.FirstOrDefault(k => k != null && k.pawn == pawn);

        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            // Once an hour, on the tick of the outsiders' talk pass (Sched.RareOutsiderTalk, no slot of its own).
            if (!Sched.Every(now, Sched.HourTicks, Sched.RareOutsiderTalk)) return;
            using var clock = PassClock.Time(Pass.NpcMind);
            try
            {
                NpcMind.Hour(this, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the people staying on the map", e);
            }
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                stays.RemoveAll(s => s == null);
                known.RemoveAll(k => k == null);
            }
            Scribe_Collections.Look(ref stays, "stays", LookMode.Deep);
            Scribe_Collections.Look(ref known, "known", LookMode.Deep);
            Scribe_Collections.Look(ref shifted, "shifted", LookMode.Value);
            Scribe_Collections.Look(ref told, "told", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                stays ??= new List<NpcStay>();
                known ??= new List<NpcKnown>();
                shifted ??= new List<int>();
                told ??= new List<int>();
                stays.RemoveAll(s => s == null);
                known.RemoveAll(k => k == null);
                index = null;
            }
        }
    }

    /// <summary>
    /// The people staying on the map as persons (NPC mind 2, the player's go, 5 December 2026: "B. Each one a person", for
    /// every group: camps, the game's visitors and caravans, Rimfolk's visits, envoys, feast guests, parties waiting at the
    /// gate, Hospitality's guests, hired hands and guards, war bands standing by). Their traits, skills, passions and mood
    /// weigh in every choice (NpcMindMath.IdleFactor, CampFactor; their own day's rhythm, NpcRhythms). Each comes with one
    /// or two wants for the stay, from who they are and what the colony actually has, and goes after them on the map; met or
    /// not, they leave content or let down, and remember it next time (the colonist they liked, what they missed). Their
    /// mood shows: the unhappy work less and sit about, quarrel with their own (a fist fight only ever at the game's own
    /// chance for an insult, and told) and leave sooner; the content keep company, give a small thing of their own to a
    /// colonist they liked, and stay a little longer. They seek out those they like and keep away from those they don't, and
    /// greet an old face by name. Once an hour (Sched.RareOutsiderTalk's tick of the hour), nothing per tick.
    /// </summary>
    public static class NpcMind
    {
        public static bool On => IdleHours.On;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        public const string Pool = "Rimfolk_Pool_NpcMind";

        // ---------------- Who ----------------

        /// <summary>
        /// One of the people staying on a home map whose mind this keeps: a person of a people at peace with the colony, of a
        /// camp that stands or a group whose idle hours Rimfolk fills.
        /// </summary>
        public static bool Person(Pawn p, out Camp camp, out IdleGroup g)
        {
            camp = null;
            g = IdleGroup.None;
            if (p == null || !p.Spawned || p.Dead || p.Map == null || !p.Map.IsPlayerHome || !p.RaceProps.Humanlike || p.DevelopmentalStage.Baby()) return false;
            if (p.Faction == null || p.Faction.IsPlayer || p.HostileTo(Faction.OfPlayer) || p.IsPrisoner || p.IsSlave) return false;
            camp = CampTracker.CampOf(p);
            if (camp != null) return camp.Settled && !camp.Hostile && camp.map == p.Map;
            g = IdleHours.GroupOf(p, p.GetLord());
            return g != IdleGroup.None;
        }

        /// <summary>The group's key: a camp by its id, any other group by its lord.</summary>
        public static int GroupKey(Pawn p, Camp camp) => camp != null ? -1 - camp.id : p.GetLord()?.loadID ?? 0;

        public static NpcStay StayOf(Pawn p) => p == null ? null : NpcMindBook.Instance?.StayOf(p.thingIDNumber);

        /// <summary>How they feel about their stay, as at the last hour (Fine when not known).</summary>
        public static NpcMood MoodOf(Pawn p) => NpcMindMath.MoodOf(StayOf(p)?.mood ?? -1f);

        private static Pawn Colonist(Map map, int id)
        {
            if (map == null || id < 0) return null;
            foreach (var c in map.mapPawns.FreeColonistsSpawned)
                if (c.thingIDNumber == id)
                    return c;
            return null;
        }

        // ---------------- Friends and grudges ----------------

        private static readonly Dictionary<long, (float fond, int at)> fondCache = new Dictionary<long, (float, int)>();
        private static Game fondGame;

        /// <summary>
        /// How fond <paramref name="p"/> is of <paramref name="o"/> (NpcMindMath.Fondness): their opinion of them, what passed
        /// between them on earlier visits, the colonist's time at their camp, their camp's friend; kept an hour.
        /// </summary>
        public static float Fondness(Pawn p, Pawn o)
        {
            if (p == null || o == null || p == o) return 0f;
            if (fondGame != Current.Game)
            {
                fondGame = Current.Game;
                fondCache.Clear();
            }
            int now = Now;
            long key = ((long)p.thingIDNumber << 32) ^ (uint)o.thingIDNumber;
            if (fondCache.TryGetValue(key, out var c) && now >= c.at && now - c.at < GenDate.TicksPerHour) return c.fond;
            float f = 0f;
            try
            {
                float opinion = p.relations != null && o.RaceProps.Humanlike ? p.relations.OpinionOf(o) : 0f;
                float pair = 0f;
                int campWarmth = 0;
                bool friendOf = false;
                if (o.IsColonist)
                {
                    pair = OutsiderBook.Instance?.Pair(o, p, false)?.warmth ?? 0f;
                    var camp = CampTracker.CampOf(p);
                    if (camp != null)
                    {
                        campWarmth = camp.warmth.TryGetValue(o, out int w) ? w : 0;
                        var past = camp.returnOf > 0 ? CampReturns.Past.FirstOrDefault(x => x.id == camp.returnOf) : null;
                        friendOf = past != null && past.friendOf == o;
                    }
                    var known = NpcMindBook.Instance?.KnownOf(p.thingIDNumber);
                    if (known != null && known.liked == o.thingIDNumber && known.parting >= 0) friendOf = true;
                }
                f = NpcMindMath.Fondness(opinion, pair, campWarmth, friendOf);
            }
            catch
            {
                f = 0f;
            }
            if (fondCache.Count > 3000) fondCache.Clear();
            fondCache[key] = (f, now);
            return f;
        }

        public static bool KeepsAway(Pawn p, Pawn o) => NpcMindMath.KeepsAway(Fondness(p, o));

        /// <summary>Who to go over to, lower better (NpcMindMath.CompanionScore); the kind go to one of the colony who looks unhappy first.</summary>
        public static float CompanyScore(Pawn p, Pawn o, bool kind)
        {
            float s = NpcMindMath.CompanionScore(o.Position.DistanceToSquared(p.Position), Fondness(p, o));
            if (kind && s < float.MaxValue && o.IsColonist && (o.needs?.mood?.CurLevelPercentage ?? 1f) < NpcMindMath.UneasyBelow) s *= 0.5f;
            return s;
        }

        // ---------------- In their choices ----------------

        /// <summary>Who they are and how they feel, for the visitors' idle hours (IdleHoursMath.Weights): their traits, skills, mood and the thing they came for.</summary>
        public static void Fill(IdleFacts f, Pawn p)
        {
            if (f == null || p == null) return;
            var t = NpcRhythms.TraitsOf(p);
            f.industry = t.industry;
            f.social = t.social;
            f.kind = t.kind;
            f.abrasive = t.abrasive;
            f.greedy = t.greedy;
            var a = NpcRhythms.AptsOf(p);
            f.aptFight = a.fight;
            f.aptArt = a.art;
            f.aptMind = a.mind;
            f.aptSocial = a.social;
            f.aptAnimals = a.animals;
            f.aptCraft = a.craft;
            var s = On ? StayOf(p) : null;
            if (s == null) return;
            f.mood = s.mood;
            var w = s.Open;
            if (w != NpcWant.None && w != NpcWant.Market) f.want = NpcMindMath.WantDoing(w);
        }

        /// <summary>The same for one of a camp's people (NpcMindMath.CampFactor).</summary>
        public static void Fill(CamperFacts f, Pawn p)
        {
            if (f == null || p == null) return;
            var t = NpcRhythms.TraitsOf(p);
            f.kind = t.kind;
            f.abrasive = t.abrasive;
            f.greedy = t.greedy;
            var s = On ? StayOf(p) : null;
            if (s == null) return;
            f.mood = s.mood;
            f.want = NpcMindMath.WantCampDoing(s.Open);
        }

        /// <summary>The colonist they came to see, at their leisure on the map now: their old friend, the colony's best crafter, the nearest of its children at play; null when none is.</summary>
        public static Pawn WantWith(Pawn p)
        {
            var s = On ? StayOf(p) : null;
            if (s == null || p.Map == null) return null;
            var w = s.Open;
            if (!NpcMindMath.WithSomeone(w)) return null;
            if (w == NpcWant.Children)
                return p.Map.mapPawns.FreeColonistsSpawned.Where(c => c.DevelopmentalStage.Juvenile() && SmallHabits.CanListen(c))
                    .OrderBy(c => c.Position.DistanceToSquared(p.Position)).FirstOrDefault();
            var o = Colonist(p.Map, s.with);
            return o != null && SmallHabits.CanListen(o) ? o : null;
        }

        /// <summary>A greeting due: the colonist they know from before, at their leisure now, to go over to and greet by name.</summary>
        public static Pawn GreetDue(Pawn p)
        {
            var s = On ? StayOf(p) : null;
            if (s == null || s.greeted || s.greet < 0 || s.leaving) return null;
            var o = Colonist(p.Map, s.greet);
            return o != null && SmallHabits.CanListen(o) && o.Position.InHorDistOf(p.Position, 45f) ? o : null;
        }

        /// <summary>The greeting is under way (its job): not sought again.</summary>
        public static void Greeting(Pawn p, Job job)
        {
            var s = StayOf(p);
            if (s == null || job == null) return;
            s.greeted = true;
            s.greetJob = job.loadID;
        }

        private static readonly Dictionary<int, int> wantTried = new Dictionary<int, int>();

        /// <summary>
        /// One of a camp's people goes after the thing they came for, now and then from their own choice (not at night, not
        /// while the camp goes up, mostly out of their working hours): an old face greeted first; then a prayer at the colony's
        /// shrine, a word with its crafter, a look at its art and the rest, by the visitors' own jobs. Null when not now.
        /// </summary>
        public static Job CampWantJob(Camp camp, Pawn p, CampHour part)
        {
            if (!On || camp == null || p == null || part == CampHour.Night || camp.phase != CampPhase.Living || camp.packingFor != null) return null;
            var s = StayOf(p);
            if (s == null || s.leaving) return null;
            int now = Now;
            if (wantTried.TryGetValue(p.thingIDNumber, out int at) && now >= at && now - at < GenDate.TicksPerHour) return null;
            if (part == CampHour.Work && !Rand.Chance(0.3f)) return null;
            Job job = null;
            var greet = GreetDue(p);
            if (greet != null)
            {
                job = IdleHours.WantJob(p, IdleDoing.Company, greet, 60f);
                if (job != null)
                {
                    Greeting(p, job);
                    return job;
                }
            }
            var w = s.Open;
            if (w == NpcWant.None || NpcMindMath.WantCampDoing(w) != CampDoing.None || !Rand.Chance(NpcMindMath.CampWantChance)) return null;
            var d = NpcMindMath.WantDoing(w);
            var with = d == IdleDoing.Company ? WantWith(p) : null;
            if (d != IdleDoing.None && (d != IdleDoing.Company || with != null)) job = IdleHours.WantJob(p, d, with, 60f);
            if (job == null)
            {
                if (wantTried.Count > 300) wantTried.Clear();
                wantTried[p.thingIDNumber] = now;
            }
            return job;
        }

        /// <summary>How long a stint of theirs lasts against the usual (NpcMindMath.StintScale).</summary>
        public static float StintScale(Pawn p, IdleDoing d)
        {
            if (p == null) return 1f;
            bool hired = IdleHours.GroupOf(p, p.GetLord()) == IdleGroup.Hired;
            return NpcMindMath.StintScale(d, NpcRhythms.TraitsOf(p).industry, MoodOf(p), hired);
        }

        /// <summary>The chance of a stint of the work they came for, against the usual, by their mood (NpcMindMath.WorkMood).</summary>
        public static float WorkMood(Pawn p) => On ? NpcMindMath.WorkMood(MoodOf(p)) : 1f;

        /// <summary>How long a stint of the work they came for lasts against the usual (NpcMindMath.WorkPace).</summary>
        public static float WorkPace(Pawn p) => p == null ? 1f : NpcMindMath.WorkPace(NpcRhythms.TraitsOf(p).industry, On ? MoodOf(p) : NpcMood.Fine);

        // ---------------- At a stint ----------------

        /// <summary>The want a stint serves, or None: the doing that meets it, at the colony's own thing or with the one they came to see.</summary>
        private static NpcWant Serves(NpcStay s, Pawn p, IdleDoing d, Job job)
        {
            if (s == null || d == IdleDoing.None || job == null) return NpcWant.None;
            foreach (var w in new[] { s.want1, s.want2 })
            {
                if (!s.Opens(w) || NpcMindMath.WantDoing(w) != d) continue;
                var other = job.targetA.Thing as Pawn;
                switch (w)
                {
                    case NpcWant.OldFriend:
                    case NpcWant.Crafter:
                        if (other != null && other.thingIDNumber == s.with) return w;
                        continue;
                    case NpcWant.Children:
                        if (other != null && other.IsColonist && other.DevelopmentalStage.Juvenile()) return w;
                        continue;
                    case NpcWant.Games:
                        // The colony's game, not one of their camp's own.
                        if (job.targetB.Thing is Thing g && g.Faction == Faction.OfPlayer) return w;
                        continue;
                    case NpcWant.Books:
                        if (job.count != IdleHoursMath.ReadOwn) return w;
                        continue;
                    default:
                        return w;
                }
            }
            return NpcWant.None;
        }

        /// <summary>
        /// A stint of theirs begins (JobDriver_VisitIdle.Begin): a word by name to an old face they came over to greet; now
        /// and then a word on the thing they came for, a grumble to the colonist beside them when they're unhappy, a kind word
        /// to one who looks unhappy. True when it had its say (the stint's own line is left out then).
        /// </summary>
        public static bool Begun(Pawn p, IdleDoing d, Job job, Pawn other)
        {
            var s = On ? StayOf(p) : null;
            if (s == null || job == null) return false;
            try
            {
                if (s.greetJob >= 0 && job.loadID == s.greetJob && other != null)
                {
                    var known = NpcMindBook.Instance?.KnownOf(p.thingIDNumber);
                    string tone = known == null ? null : known.parting > 0 ? "glad" : known.parting < 0 ? "wary" : null;
                    return SayTo(p, other, "greet", tone);
                }
                var w = Serves(s, p, d, job);
                if (w != NpcWant.None && Rand.Chance(NpcMindMath.WantLineChance))
                    return other != null && d == IdleDoing.Company ? SayTo(p, other, "want", "want:" + w) : Say(p, "want", "want:" + w);
                if (d == IdleDoing.Company && other != null && other.IsColonist && Rand.Chance(NpcMindMath.MoodLineChance))
                {
                    if (NpcMindMath.MoodOf(s.mood) == NpcMood.Low) return SayTo(p, other, "grumble", null);
                    if (NpcRhythms.TraitsOf(p).kind && (other.needs?.mood?.CurLevelPercentage ?? 1f) < NpcMindMath.UneasyBelow) return SayTo(p, other, "comfort", null);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a person's word as a stint begins", e);
            }
            return false;
        }

        /// <summary>
        /// A stint of theirs is over (IdleHours.Ended), <paramref name="ran"/> ticks of it: the thing they came for met when
        /// they had a fair while at it (and with the colonist they came to see: remembered between the two); the colonist
        /// they kept company with liked; a content guest gives that colonist a small thing of their own, once a stay.
        /// </summary>
        public static void StintDone(Pawn p, IdleDoing d, Job job, int ran)
        {
            var s = On ? StayOf(p) : null;
            if (s == null || job == null || p?.Map == null) return;
            try
            {
                var other = job.targetA.Thing as Pawn;
                var w = Serves(s, p, d, job);
                if (w != NpcWant.None && ran >= NpcMindMath.MetAfter)
                {
                    s.SetMet(w);
                    if (Rand.Chance(NpcMindMath.WantLineChance)) Say(p, "met", "want:" + w);
                    if (other != null && other.IsColonist) Remembered(p, other);
                }
                if (d != IdleDoing.Company || other == null || !other.IsColonist || ran < NpcMindMath.MetAfter) return;
                if (NpcMindMath.Likes(Fondness(p, other)) || w != NpcWant.None) s.liked = other.thingIDNumber;
                if (!s.gave && s.liked == other.thingIDNumber && NpcMindMath.MoodOf(s.mood) == NpcMood.Content && Rand.Chance(NpcMindMath.GiveChance)) Give(s, p, other);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a person's stint ends", e);
            }
        }

        /// <summary>A greedy buyer haggles over the price at the counter, to its keeper when one stands behind it; true when the word was said.</summary>
        public static bool Haggled(Pawn p, Pawn keeper)
        {
            if (!On || p == null || !Rand.Chance(0.6f)) return false;
            // together: the keeper behind the counter and the buyer at it (SayTo checks Together.Can).
            return keeper != null && SayTo(p, keeper, "haggle", null) || Say(p, "haggle", null);
        }

        /// <summary>They bought at the market (VisitorTrade.Buy): the want met.</summary>
        public static void Bought(Pawn p)
        {
            var s = On ? StayOf(p) : null;
            if (s != null && s.Opens(NpcWant.Market)) s.SetMet(NpcWant.Market);
        }

        /// <summary>A want met with a colonist: a little more warmth between the two in the outsiders' book, and at their camp.</summary>
        private static void Remembered(Pawn p, Pawn colonist)
        {
            var pair = OutsiderBook.Instance?.Pair(colonist, p, true);
            if (pair != null)
            {
                pair.warmth = Mathf.Clamp(pair.warmth + NpcMindMath.MetWarmth, -OutsiderMath.WarmthMax, OutsiderMath.WarmthMax);
                pair.fam = Mathf.Min(OutsiderMath.KnowMax, pair.fam + NpcMindMath.MetFamiliarity);
                pair.outsiderName = p.LabelShort;
            }
            CampTracker.CampOf(p)?.Warm(colonist, 1);
        }

        /// <summary>
        /// A small thing of their own handed to the colonist they liked keeping company with: a little silver from their purse,
        /// else a bite of their own food; put down beside the colonist, with a word and a message. Not the trader's goods, not
        /// a camp's (a camp gives as a camp).
        /// </summary>
        private static void Give(NpcStay s, Pawn p, Pawn colonist)
        {
            // together: the stint of company with the colonist has just ended, and Together.Can checks they're still side by side.
            if (!Together.Can(p, colonist) || CampTracker.CampOf(p) != null || p.trader?.traderKind != null || (p.kindDef?.trader ?? false)) return;
            if (IdleHours.GroupOf(p, p.GetLord()) == IdleGroup.Caravan) return;
            var inv = p.inventory?.innerContainer;
            if (inv == null) return;
            Thing gift = null;
            var silver = inv.FirstOrDefault(t => t.def == ThingDefOf.Silver && t.stackCount >= 10);
            if (silver != null) gift = silver.SplitOff(Mathf.Clamp(silver.stackCount / 10, 5, NpcMindMath.GiftSilverMost));
            else
            {
                var food = inv.FirstOrDefault(t => t.def.IsNutritionGivingIngestible && !t.def.IsDrug && t.def.ingestible.preferability >= FoodPreferability.MealAwful);
                if (food != null) gift = food.SplitOff(1);
            }
            if (gift == null) return;
            s.gave = true;
            if (!GenPlace.TryPlaceThing(gift, colonist.Position, colonist.Map, ThingPlaceMode.Near))
            {
                if (!gift.Destroyed) gift.Destroy();
                return;
            }
            gift.SetForbidden(false, false);
            SayTo(p, colonist, "give", null);
            QWDays.Gift(colonist);
            string text = "CC_NpcMind_Gift".Translate(p.Named("PAWN"), colonist.Named("OTHER"), (p.Faction?.Name ?? "?").Named("FACTION"), gift.LabelCap.Named("THING")).Resolve();
            Tell.Message(NewsKind.World, Importance.Notable, p.Map, text, new LookTargets(new Thing[] { gift, colonist }), MessageTypeDefOf.PositiveEvent);
        }

        // ---------------- Why ----------------

        /// <summary>Why they are at what they're doing, in a few words, when their mind sent them (a want, an old face, their mood); null when it's their plain choice.</summary>
        public static string WhyFor(Pawn p)
        {
            var s = On ? StayOf(p) : null;
            var job = p?.CurJob;
            if (s == null || job == null) return null;
            try
            {
                var other = job.targetA.Thing as Pawn;
                if (s.greetJob >= 0 && job.loadID == s.greetJob && other != null) return Why("CC_NpcMind_Why_Greet", other);
                var d = (p.jobs?.curDriver as JobDriver_VisitIdle)?.Doing ?? IdleDoing.None;
                var w = Serves(s, p, d, job);
                if (w != NpcWant.None) return Why(NpcMindMath.WhyKey(w), other);
                bool sitting = NpcMindMath.Idle(d) || job.def == JobDefOf.LayDown && p.Awake() || job.def == CampDefOf.Council_CampSit;
                if (sitting && NpcMindMath.MoodOf(s.mood) == NpcMood.Low) return Why("CC_NpcMind_Why_Low", null);
                if (d == IdleDoing.Company && other != null && other.IsColonist)
                {
                    if (NpcRhythms.TraitsOf(p).kind && (other.needs?.mood?.CurLevelPercentage ?? 1f) < NpcMindMath.UneasyBelow) return Why("CC_NpcMind_Why_Comfort", other);
                    if (NpcMindMath.Likes(Fondness(p, other))) return Why("CC_NpcMind_Why_Likes", other);
                }
            }
            catch
            {
                // No reason to give.
            }
            return null;
        }

        private static string Why(string key, Pawn other) =>
            key != null && key.CanTranslate() ? key.Translate((other?.LabelShort ?? "").Named("COLONIST")).Resolve() : null;

        // ---------------- Their words ----------------

        private static List<string> Tags(Pawn p, string moment, string extra)
        {
            var tags = new List<string> { moment };
            if (extra != null) tags.Add(extra);
            if (p.Faction?.def != null) tags.Add(Peoples.TechOf(p.Faction) <= TechLevel.Medieval ? "theirLowtech" : "theirHightech");
            if (p.DevelopmentalStage.Juvenile()) tags.Add("young");
            return tags;
        }

        /// <summary>A line of theirs (Rimfolk_Pool_NpcMind) over their head; true when it showed.</summary>
        private static bool Say(Pawn p, string moment, string extra)
        {
            if (p == null || !p.Spawned || !Speech.On) return false;
            string line = Flavor.FromPool(Pool, p, null, null, Tags(p, moment, extra).ToArray());
            return !line.NullOrEmpty() && Speech.Say(p, line.Formatted(p.Named("PAWN")).Resolve());
        }

        /// <summary>A line of theirs said to someone beside them ({OTHER}), by name where the line has it; true when it showed.</summary>
        private static bool SayTo(Pawn p, Pawn other, string moment, string extra)
        {
            if (p == null || other == null || !p.Spawned || !Speech.On || !Together.Can(p, other)) return false;
            string line = Flavor.FromPool(Pool, p, null, null, Tags(p, moment, extra).ToArray());
            // together: the two side by side (Together.Can just above; Speech.Say checks again).
            return !line.NullOrEmpty() && Speech.Say(p, line.Formatted(p.Named("PAWN"), other.Named("OTHER")).Resolve(), other);
        }

        // ---------------- The hour ----------------

        private sealed class Group
        {
            public Camp camp;
            public Lord lord;
            public Faction faction;
            public readonly List<(NpcStay s, Pawn p)> people = new List<(NpcStay, Pawn)>();
            public int parted, content, letDown;
        }

        private static readonly Dictionary<int, Group> groups = new Dictionary<int, Group>();

        /// <summary>
        /// The hour: each person staying on a home map seen; a new one's stay begun (who they know, what they want); their
        /// mood read; a quarrel now and then among the unhappy; each group's stay made a little shorter or longer once; those
        /// setting off remember their stay; those gone let go.
        /// </summary>
        internal static void Hour(NpcMindBook book, int now)
        {
            if (!On) return;
            groups.Clear();
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                foreach (var p in map.mapPawns.AllPawnsSpawned.ToList())
                {
                    if (!Person(p, out var camp, out var g)) continue;
                    int key = GroupKey(p, camp);
                    var s = book.StayOf(p.thingIDNumber);
                    if (s == null || s.group != key)
                    {
                        if (s != null) book.Drop(x => x == s);
                        s = Arrive(book, p, camp, key, now);
                    }
                    s.seen = now;
                    if (!groups.TryGetValue(key, out var grp))
                        groups[key] = grp = new Group { camp = camp, lord = camp == null ? p.GetLord() : null, faction = p.Faction };
                    bool leaving = camp != null ? camp.packingFor != null || !camp.Settled : Outsiders.Leaving(p);
                    if (leaving)
                    {
                        if (!s.leaving) Part(book, s, p, grp, now);
                        continue;
                    }
                    Feel(s, p, camp, now);
                    Quarrel(s, p, now);
                    grp.people.Add((s, p));
                }
            }
            foreach (var kv in groups)
            {
                try
                {
                    Shift(book, kv.Key, kv.Value, now);
                    Told(book, kv.Key, kv.Value);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("a group's stay", e);
                }
            }
            // Gone between two looks without being seen to set off: what they remember is kept, quietly.
            foreach (var s in book.stays.Where(s => s != null && !s.leaving && now - s.seen > GenDate.TicksPerHour * 2).ToList())
                Remember(book, s, NpcMindMath.Parting(s.mood, s.Met, s.Wants), now);
            book.Drop(s => s == null || now - s.seen > GenDate.TicksPerHour * 3);
            book.known.RemoveAll(k => k == null || now - k.left > NpcMindMath.KnownDays * GenDate.TicksPerDay);
            while (book.known.Count > NpcMindMath.MaxKnown) book.known.RemoveAt(0);
            while (book.shifted.Count > 60) book.shifted.RemoveAt(0);
            while (book.told.Count > 60) book.told.RemoveAt(0);
        }

        /// <summary>
        /// A new stay: how their last one went, the colonist they know from before (greeted by name once), and one or two
        /// wants from who they are and what the colony has near enough (what they missed last time first).
        /// </summary>
        private static NpcStay Arrive(NpcMindBook book, Pawn p, Camp camp, int key, int now)
        {
            var s = new NpcStay { pawn = p.thingIDNumber, group = key, name = p.LabelShort, arrived = now, seen = now };
            var known = book.KnownOf(p.thingIDNumber);
            s.back = known?.parting ?? 0;
            var old = OldFace(p, camp, known);
            if (old != null) s.greet = old.thingIDNumber;
            try
            {
                var f = WantFactsFor(p, camp, known, old, out var crafter);
                var (a, b) = NpcMindMath.PickWants(f, Rand.Value, Rand.Value, Rand.Value);
                s.want1 = a;
                s.want2 = b;
                if (a == NpcWant.OldFriend || b == NpcWant.OldFriend) s.with = old?.thingIDNumber ?? -1;
                else if (a == NpcWant.Crafter || b == NpcWant.Crafter) s.with = crafter?.thingIDNumber ?? -1;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a person's wants", e);
            }
            book.Add(s);
            return s;
        }

        /// <summary>
        /// A colonist they know from before, on the map now: the one they liked best last time, a friend or a familiar face
        /// in the outsiders' book, their camp's friend from its last stay.
        /// </summary>
        private static Pawn OldFace(Pawn p, Camp camp, NpcKnown known)
        {
            var map = p.Map;
            var liked = known != null && known.parting >= 0 ? Colonist(map, known.liked) : null;
            if (liked != null) return liked;
            var pairs = OutsiderBook.Instance?.pairs;
            if (pairs != null)
            {
                var best = pairs.Where(r => r != null && r.outsider == p && r.colonist != null && r.colonist.Spawned && r.colonist.Map == map && r.colonist.IsColonist
                                            && r.warmth > NpcMindMath.KeepsAwayBelow && NpcMindMath.Knows(r.friends, r.fam, r.visits, false, false))
                    .OrderByDescending(r => r.warmth).FirstOrDefault();
                if (best != null) return best.colonist;
            }
            if (camp != null && camp.returnOf > 0)
            {
                var past = CampReturns.Past.FirstOrDefault(x => x.id == camp.returnOf);
                var friend = past?.friendOf;
                if (friend != null && past.people.Contains(p) && friend.Spawned && friend.Map == map && friend.IsColonist) return friend;
            }
            return null;
        }

        /// <summary>Who they are and what the colony has near enough to their stay, for their wants.</summary>
        private static WantFacts WantFactsFor(Pawn p, Camp camp, NpcKnown known, Pawn old, out Pawn crafter)
        {
            var t = NpcRhythms.TraitsOf(p);
            var a = NpcRhythms.AptsOf(p);
            var map = p.Map;
            int age = IdleHoursMath.TheirAge((int)Peoples.TechOf(p.Faction, TechLevel.Undefined));
            var f = new WantFacts
            {
                child = p.DevelopmentalStage.Juvenile(),
                devout = NpcRhythms.Devout(p),
                kind = t.kind,
                greedy = t.greedy,
                titled = p.royalty?.MostSeniorTitle != null || p.Faction?.leader == p,
                trader = p.trader?.traderKind != null || (p.kindDef?.trader ?? false),
                lettered = age >= 1,
                art = a.artPassion,
                mind = a.mindPassion,
                craft = a.craftPassion,
                animals = a.animalsPassion,
                calling = Peoples.CallingOf(p.Faction),
                again = known?.missed ?? NpcWant.None,
                oldFriend = old != null
            };
            // The colony's best crafter, worth a word: skilled, and the best of them.
            crafter = map.mapPawns.FreeColonistsSpawned.Where(c => c.skills?.GetSkill(SkillDefOf.Crafting) is SkillRecord r && !r.TotallyDisabled && r.Level >= 10)
                .OrderByDescending(c => c.skills.GetSkill(SkillDefOf.Crafting).Level).FirstOrDefault();
            f.crafter = crafter != null;
            f.children = map.mapPawns.FreeColonistsSpawned.Any(c => c.DevelopmentalStage.Juvenile() && !c.Downed);
            f.market = (VisitorTrade.On || VisitorTrade.GuestsOn) && RimMarketStall.StockedStalls(map).Count > 0;
            // What the colony has within a long walk of where they are: its shrine of their faith, art, games, instruments, books, telescope, pets.
            var have = IdleHours.WideLook(p);
            if (have != null)
            {
                f.temple = have.shrines.Count > 0;
                f.artThere = have.art.Count > 0;
                f.games = have.games.Count > 0;
                f.music = have.music.Count > 0;
                f.books = have.books.Count > 0;
                f.stars = have.stars.Count > 0;
                f.pets = have.pets.Count > 0;
            }
            return f;
        }

        /// <summary>Their mood for the stay this hour (NpcMindMath.StayMood): the game's own, their wants met or open late in the stay, their last stay, a quarrel lately.</summary>
        private static void Feel(NpcStay s, Pawn p, Camp camp, int now)
        {
            float game = p.needs?.mood?.CurLevelPercentage ?? -1f;
            bool late = camp != null ? camp.DaysHere >= 1.5f : now - s.arrived >= GenDate.TicksPerHour * 10;
            int open = late ? s.Wants - s.Met : 0;
            s.mood = NpcMindMath.StayMood(game, s.Met, open, s.back, now - s.quarrelled < NpcMindMath.QuarrelHours * GenDate.TicksPerHour);
        }

        /// <summary>
        /// The unhappy now and then quarrel with one of their own beside them (NpcMindMath.QuarrelChance): a sharp word, and
        /// the game's own insult, which may come to blows at the game's own chance; a fight is told.
        /// </summary>
        private static void Quarrel(NpcStay s, Pawn p, int now)
        {
            var mood = NpcMindMath.MoodOf(s.mood);
            var t = NpcRhythms.TraitsOf(p);
            if (!Rand.Chance(NpcMindMath.QuarrelChance(mood, t.abrasive, t.kind))) return;
            if (p.interactions == null || p.interactions.InteractedTooRecentlyToInteract() || p.DevelopmentalStage.Juvenile()) return;
            var lord = p.GetLord();
            // together: only one of their own already beside them (Together.Can).
            var o = lord?.ownedPawns.Where(x => x != p && x.Faction == p.Faction && x.RaceProps.Humanlike && !x.DevelopmentalStage.Juvenile() && Together.Can(p, x)
                                                && p.interactions.CanInteractNowWith(x, InteractionDefOf.Insult))
                .OrderBy(x => Fondness(p, x)).FirstOrDefault();
            if (o == null) return;
            SayTo(p, o, "quarrel", null);
            if (!p.interactions.TryInteractWith(o, InteractionDefOf.Insult)) return;
            s.quarrelled = now;
            var os = StayOf(o);
            if (os != null) os.quarrelled = now;
            if (p.MentalStateDef != MentalStateDefOf.SocialFighting && o.MentalStateDef != MentalStateDefOf.SocialFighting) return;
            string text = "CC_NpcMind_Fight".Translate(p.Named("A"), o.Named("B"), (p.Faction?.Name ?? "?").Named("FACTION")).Resolve();
            Tell.Message(NewsKind.World, Importance.Notable, p.Map, text, new LookTargets(new[] { p, o }), MessageTypeDefOf.NegativeEvent);
        }

        /// <summary>
        /// A group's stay a little shorter when it is unhappy, a little longer when it is content and has had half of what it
        /// came for (NpcMindMath.Shift), once a stay, after its first hours: a camp's days, the game's visitors' and a
        /// caravan's hours at their spot. Told in a message.
        /// </summary>
        private static void Shift(NpcMindBook book, int key, Group g, int now)
        {
            if (g.people.Count == 0 || book.shifted.Contains(key)) return;
            int arrived = g.people.Min(x => x.s.arrived);
            if (now - arrived < NpcMindMath.ShiftAfterHours * GenDate.TicksPerHour) return;
            var moods = g.people.Where(x => x.s.mood >= 0f).Select(x => x.s.mood).ToList();
            if (moods.Count == 0) return;
            float mood = moods.Average();
            int wants = g.people.Sum(x => x.s.Wants), met = g.people.Sum(x => x.s.Met);
            float share = wants == 0 ? 1f : (float)met / wants;
            var who = g.people.Select(x => x.p).ToList();
            string faction = g.faction?.Name ?? "?";
            if (g.camp != null)
            {
                var c = g.camp;
                if (c.phase != CampPhase.Living || c.holding || c.untilTick == int.MaxValue || c.packingFor != null || c.arrivedTick < 0) return;
                int shift = NpcMindMath.Shift(mood, share, c.untilTick - now, now - c.arrivedTick, GenDate.TicksPerDay, GenDate.TicksPerHour * 6);
                // The colony's limit on their stay holds: never longer than it.
                if (shift == 0 || shift > 0 && c.termLimit) return;
                c.untilTick += shift;
                book.shifted.Add(key);
                string text = (shift < 0 ? "CC_NpcMind_CampSooner" : "CC_NpcMind_CampLonger").Translate(c.Label.Named("NAME"), faction.Named("FACTION")).Resolve();
                Tell.Message(NewsKind.World, Importance.Notable, c.map, text, new LookTargets(who), shift < 0 ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.PositiveEvent);
                return;
            }
            var lord = g.lord;
            if (!(lord?.LordJob is LordJob_VisitColony) && !(lord?.LordJob is LordJob_TradeWithColony)) return;
            var timer = StayTimer(lord, out var data);
            if (timer == null) return;
            int s2 = NpcMindMath.Shift(mood, share, timer.TicksLeft, lord.ticksInToil, GenDate.TicksPerHour * 6, GenDate.TicksPerHour * 2);
            // Never sooner while a story of Rimfolk's holds one of them (a dilemma, a caller's task, a visit playing out).
            if (s2 == 0 || s2 < 0 && who.Any(VisitorTrade.HeldByStory)) return;
            data.ticksPassed = Math.Max(0, data.ticksPassed - s2);
            book.shifted.Add(key);
            string words = (s2 < 0 ? "CC_NpcMind_Sooner" : "CC_NpcMind_Longer").Translate(faction.Named("FACTION")).Resolve();
            Tell.Message(NewsKind.World, Importance.Notable, lord.Map, words, new LookTargets(who), s2 < 0 ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>The timed trigger that sends a group off from where it is now (the way out), as the weather's keeping of a caravan finds it.</summary>
        private static Trigger_TicksPassed StayTimer(Lord lord, out TriggerData_TicksPassed data)
        {
            data = null;
            var graph = lord.Graph;
            if (graph?.transitions == null || lord.CurLordToil == null) return null;
            foreach (var t in graph.transitions)
            {
                if (t?.sources == null || !t.sources.Contains(lord.CurLordToil) || t.triggers == null || t.target == null) continue;
                if (!t.target.GetType().Name.Contains("Exit")) continue;
                foreach (var trigger in t.triggers)
                    if (trigger is Trigger_TicksPassed timer && trigger.data is TriggerData_TicksPassed d)
                    {
                        data = d;
                        return timer;
                    }
            }
            return null;
        }

        /// <summary>One of them sets off: how they leave (content, let down or neither) remembered, their notable's regard of the colony moved a little.</summary>
        private static void Part(NpcMindBook book, NpcStay s, Pawn p, Group g, int now)
        {
            int parting = NpcMindMath.Parting(s.mood, s.Met, s.Wants);
            Remember(book, s, parting, now);
            g.parted++;
            if (parting > 0) g.content++;
            else if (parting < 0) g.letDown++;
            if (parting == 0 || !NotableBook.On) return;
            var n = Outsiders.NotableOf(p);
            if (n == null) return;
            n.personal += NpcMindMath.RegardShift(parting);
            NotableBook.Changed();
        }

        private static void Remember(NpcMindBook book, NpcStay s, int parting, int now)
        {
            s.leaving = true;
            var k = book.KnownOf(s.pawn);
            if (k == null)
            {
                k = new NpcKnown { pawn = s.pawn };
                book.known.Add(k);
            }
            k.left = now;
            k.parting = parting;
            k.missed = s.Open;
            if (s.liked >= 0) k.liked = s.liked;
            k.stays++;
        }

        /// <summary>A group setting off content or let down, most of it one way: told once, plainly.</summary>
        private static void Told(NpcMindBook book, int key, Group g)
        {
            if (g.parted == 0 || book.told.Contains(key)) return;
            bool content = g.content * 2 > g.parted, letDown = g.letDown * 2 > g.parted;
            if (!content && !letDown) return;
            book.told.Add(key);
            string text = (content ? "CC_NpcMind_LeftContent" : "CC_NpcMind_LeftLetDown").Translate((g.faction?.Name ?? "?").Named("FACTION")).Resolve();
            News.Post(text, LookTargets.Invalid, NewsKind.World, MessageTypeDefOf.NeutralEvent, Importance.Flavor);
        }

        // ---------------- Dev mode ----------------

        /// <summary>Each person staying on the map: their mood, wants and what became of them, who they know (the dev tools' log).</summary>
        public static List<string> Report(Map map)
        {
            var lines = new List<string>();
            var book = NpcMindBook.Instance;
            if (book == null || map == null) return lines;
            foreach (var p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (!Person(p, out _, out _)) continue;
                var s = book.StayOf(p.thingIDNumber);
                if (s == null) continue;
                string Want(NpcWant w, bool met) => w == NpcWant.None ? null : w + (met ? " (met)" : "");
                var wants = new[] { Want(s.want1, s.met1), Want(s.want2, s.met2) }.Where(x => x != null);
                lines.Add($"{p.LabelShort}: mood {s.mood:0.00} ({NpcMindMath.MoodOf(s.mood)}), wants {string.Join(", ", wants)}{(s.back != 0 ? ", back " + s.back : "")}"
                          + $"{(s.greet >= 0 ? ", knows " + (Colonist(map, s.greet)?.LabelShort ?? "?") + (s.greeted ? " (greeted)" : "") : "")}{(s.gave ? ", gave a gift" : "")}{(s.leaving ? ", leaving" : "")}");
            }
            return lines;
        }
    }
}
