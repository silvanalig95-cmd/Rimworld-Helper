using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// One of the colony's people who died while a time ran: who, when, how (TimesStoryMath.DeathKinds) and the people who
    /// killed them (their faction's load id, -1 for none), so the time counts only its own dead (TimesStoryMath.DeathFits).
    /// </summary>
    public class TimeDeath : IExposable
    {
        public int tick, faction = -1;
        public string who, how;

        public void ExposeData()
        {
            Scribe_Values.Look(ref tick, "tick");
            Scribe_Values.Look(ref who, "who");
            Scribe_Values.Look(ref how, "how");
            Scribe_Values.Look(ref faction, "faction", -1);
        }
    }

    /// <summary>One time the colony went through: which, when, how it ended, and the people it was about.</summary>
    public class TimeRecord : IExposable
    {
        public string key;
        public int start, end;
        public string ending;
        public Faction people;
        /// <summary>The people's name, kept for when it is gone.</summary>
        public string peopleName;
        /// <summary>Rise and Fall's arc made it.</summary>
        public bool arc;
        /// <summary>Its stages as they began (the stage, the tick, in turn), what came of it and its picture (TimesShowMath); none in an older save.</summary>
        public List<int> marks;
        public List<string> came;
        public string picture;
        /// <summary>Its story: its cause (variant), what its cause named, its turning point and how it went, how it ended, the time it came of; none in an older save.</summary>
        public string variant, cause, turn, outcome, followed;
        public int turnTick = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref key, "key");
            Scribe_Values.Look(ref start, "start");
            Scribe_Values.Look(ref end, "end");
            Scribe_Values.Look(ref ending, "ending");
            Scribe_References.Look(ref people, "people");
            Scribe_Values.Look(ref peopleName, "peopleName");
            Scribe_Values.Look(ref arc, "arc");
            Scribe_Collections.Look(ref marks, "marks", LookMode.Value);
            Scribe_Collections.Look(ref came, "came", LookMode.Value);
            Scribe_Values.Look(ref picture, "picture");
            Scribe_Values.Look(ref variant, "variant");
            Scribe_Values.Look(ref cause, "cause");
            Scribe_Values.Look(ref turn, "turn");
            Scribe_Values.Look(ref turnTick, "turnTick", -1);
            Scribe_Values.Look(ref outcome, "outcome");
            Scribe_Values.Look(ref followed, "followed");
        }
    }

    /// <summary>The time running and its stage, as the rest of Rimfolk may read it (the gods' code among them): none when <see cref="defName"/> is null.</summary>
    public readonly struct TimesNow
    {
        public readonly string defName, key, stage;
        public readonly Faction people;

        public TimesNow(string defName, string key, string stage, Faction people)
        {
            this.defName = defName;
            this.key = key;
            this.stage = stage;
            this.people = people;
        }

        public bool Any => defName != null;
    }

    /// <summary>
    /// The times (docs/the-times-proposals.md, A2, A4 to A6): which time the colony is in, its stage and what ends it, the
    /// times before it, and what the colony does that draws the next. Looked at once a day in the world events' hour (no pass
    /// of its own). A time is chosen from what the world already holds (TimesMath.Reason), never from nothing, by the time
    /// before it (its follows) and by the colony's leaning and the setting's; a quiet time comes now and then, and chance
    /// can turn the choice. A stage moves on by what has happened (the player, 6 December 2026: "as long as its story
    /// takes"), with a floor and a cap so nothing hangs. Under Rise and Fall the arc's trouble is the time and its phases its
    /// stages. What leans while it runs is <see cref="Times"/>. Each time has a cause (its variant, chosen from what the save
    /// holds: TimesCauses), which says which events lean and in what order; its story has a turning point in its heart and
    /// an ending read from what happened; and what one time leaves leans the next (docs/the-times-proposals.md, "Built:
    /// variants, storylines, sequences").
    /// </summary>
    public class TimesTracker : GameComponent
    {
        public string current;
        public int stage = -1;
        public int startTick = -1, stageTick = -1;
        /// <summary>The days the stage rolled as it began (one of its ends, not the clock).</summary>
        public float stageDays;
        /// <summary>The people it is about (a war's), and the god (a time of signs), by the god's key.</summary>
        public Faction people;
        public string god;
        /// <summary>The world situation that called it, or -1.</summary>
        public int situationId = -1;
        /// <summary>The time's own events of its heart through the whole time, of its after in this stage; the last of any of them.</summary>
        public int cameHeart, cameAfter, lastOwnTick = -1;
        /// <summary>Someone of the colony was sick in this stage.</summary>
        public bool sickSeen;
        public int stageQuarter = -1;
        /// <summary>How its heart ended (what the next time follows from).</summary>
        public string heartEnding;
        public bool arc;
        public string lastKey, lastEnding;
        /// <summary>No new time before this tick (a breath between two).</summary>
        public int nextTick = -1;
        public List<TimeRecord> history = new List<TimeRecord>();
        /// <summary>The subjects of what came lately (faded each day): one of the reasons a time comes.</summary>
        public Dictionary<string, float> seen = new Dictionary<string, float>();
        /// <summary>The colony's leaning (A6), 0 to 1 each: gods, war, trade.</summary>
        public Dictionary<string, float> leaning = new Dictionary<string, float>();
        /// <summary>
        /// How the player sees it (TimesShow): the time's stages as they began (the stage, the tick, in turn), the events of
        /// its own kept to show beneath it on the History page's timeline, and its picture (the beast that raged, the weather).
        /// </summary>
        public List<int> marks = new List<int>();
        public List<string> came = new List<string>();
        public string picture;
        /// <summary>
        /// Its story: its cause (a variant of the time, TimeVariant), the name its cause gives ({CAUSE}: a people, a town, a
        /// beast), the time it came of, its story's length against the time's, its turning point (when, and whether the
        /// colony held or was hurt) and how it ended. None in an older save: the time is then its plain form.
        /// </summary>
        public string variant, cause, followed, turn, outcome;
        public float length = 1f;
        public int turnTick = -1;
        /// <summary>
        /// What the save held as it began, to read what happened since: the colony's dead, the raids on it, the people's
        /// goodwill. -1 for the dead and the raids when nothing was kept: a time running in a save from before the times had
        /// their stories (0.449.0), read from the load on (TimesStoryMath.TallyFromLoad), or with no story at all when it was
        /// already past its heart.
        /// </summary>
        public int deathsAt = -1, raidsAt = -1, goodwillAt;
        /// <summary>A time loaded from an older save, to read what happened from the load on once the game is up (not saved).</summary>
        [Unsaved] private bool tallyFromLoad;
        /// <summary>
        /// The colony's people who died while the time ran, who, when and how (TimesStoryMath.MaxDeaths at most), begun with
        /// each time and let go as it ends: its turn and its ending count only those that were its own. A time from a save
        /// before the log (deathLogged false) counts every death from how it began (deathsAt), as 0.449 did.
        /// </summary>
        public List<TimeDeath> deathLog = new List<TimeDeath>();
        public bool deathLogged;
        /// <summary>Hard times in a row (TimesStoryMath.BadRun), the last time's cause and how its story ended: what the next follows from.</summary>
        public int badRun;
        public string lastVariant, lastOutcome;
        /// <summary>Where its cause's sign was left on the map, for the opening's message (not saved).</summary>
        [Unsaved] public LookTargets signLook;

        /// <summary>The times kept, for the History page's timeline and the Chronicle's seasons (the choice reads only the last).</summary>
        public const int MaxHistory = 24;
        public const string LeanGods = "gods", LeanWar = "war", LeanTrade = "trade";
        public static readonly string[] Leanings = { LeanGods, LeanWar, LeanTrade };

        /// <summary>Changes whenever the time or its stage does (not saved): what leans is worked out again then.</summary>
        public static int Version { get; private set; }

        private static TimesTracker cached;
        private static Game cachedGame;

        public static TimesTracker Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<TimesTracker>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public TimesTracker(Game game)
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
            if (tallyFromLoad)
            {
                tallyFromLoad = false;
                TallyFromNow();
            }
            Version++;
            Tilt();
        }

        /// <summary>What the save holds now, as what happened since is read from: the colony's dead, the raids on it, the people's goodwill.</summary>
        private void TallyFromNow()
        {
            var rec = Find.StoryWatcher?.statsRecord;
            deathsAt = rec?.colonistsKilled ?? 0;
            raidsAt = rec?.numRaidsEnemy ?? 0;
            goodwillAt = people != null && !people.defeated && !people.IsPlayer ? people.PlayerGoodwill : 0;
        }

        private static int Now => Find.TickManager.TicksGame;

        private static float Days(int ticks) => ticks / (float)GenDate.TicksPerDay;

        [Unsaved] private TimesDef def;
        [Unsaved] private string defFor;

        public TimesDef Def
        {
            get
            {
                if (current == null) return null;
                if (defFor != current)
                {
                    def = TimesDef.ByKey(current);
                    defFor = current;
                }
                return def;
            }
        }

        /// <summary>Its cause, or null for its plain form.</summary>
        public TimeVariant Variant => variant == null ? null : Def?.Variant(variant);

        // ================= The seam =================

        /// <summary>
        /// The time running at a home and its stage (none elsewhere, with the setting off, or between times): a small read-only
        /// seam for the rest of Rimfolk, the gods' code among them. The times are the region's, so every home has the same.
        /// </summary>
        public static TimesNow CurrentFor(Map map)
        {
            if (map != null && !Homes.IsHome(map)) return default;
            var d = Times.Now(out int s);
            return d == null ? default : new TimesNow(d.defName, d.key, TimesMath.StageName(s), Instance?.people);
        }

        // ================= The day =================

        /// <summary>The world events' hour, the first of each day: the colony's leaning, what came lately, the stage, the next time.</summary>
        public static void Daily(int now)
        {
            var t = Instance;
            if (t == null) return;
            try
            {
                if (Times.On) t.Day(now);
                Tilt();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: the day", e);
            }
        }

        private static float tiltApplied = 1f;

        /// <summary>A pool storyteller's threat weights follow a war's heart (StoryPace.Apply), set again only when the tilt changes.</summary>
        private static void Tilt()
        {
            float tilt = Times.ThreatTilt;
            if (Math.Abs(tilt - tiltApplied) < 0.001f) return;
            tiltApplied = tilt;
            StoryPace.Apply();
        }

        private void Day(int now)
        {
            Lean(now);
            TimesMath.Fade(seen);
            if (Times.UnderArc && Arc(now)) return;
            if (current != null) Move(now);
            else if (now >= nextTick && StoryDirection.Days >= TimesMath.FirstDay) Choose(now);
        }

        // ================= Rise and Fall =================

        /// <summary>
        /// The arc's year of the fall makes the time (its trouble's, by its phase); true when it did. In the year of growth the
        /// times come as anywhere, but never the trouble that is coming, and the arc's own time ends.
        /// </summary>
        private bool Arc(int now)
        {
            int at = TimesMath.ArcStage(StoryDirection.Phase);
            string key = TimesMath.ArcTime(StoryDirection.Trouble, ModsFit(TimesDef.ByKey(TimesMath.OldPowers)));
            if (at < 0)
            {
                if (arc && current != null) End("arc", now);
                return false;
            }
            if (TimesDef.ByKey(key) == null) return false;
            if (current != key || !arc)
            {
                if (current != null) End("arc", now);
                Start(key, now, at, true);
            }
            else if (stage != at) SetStage(at, now);
            return true;
        }

        /// <summary>The key the arc will make in its year of the fall: never chosen in its year of growth.</summary>
        private static string ArcComing() => Times.UnderArc ? TimesMath.ArcTime(StoryDirection.Trouble, ModsFit(TimesDef.ByKey(TimesMath.OldPowers))) : null;

        // ================= A stage moves on =================

        private void Move(int now)
        {
            var d = Def;
            if (d == null)
            {
                End("gone", now);
                return;
            }
            if (Days(now - startTick) >= TimesMath.MaxTimeDays)
            {
                if (stage == 1) heartEnding = TimesMath.EndCap;
                End(TimesMath.EndCap, now);
                return;
            }
            var spec = TimesStoryMath.Scaled(d.Spec(stage), length);
            if (spec != null && spec.endsWhen.Contains(TimesMath.EndSickWell) && AnySick()) sickSeen = true;
            // The turning point: the event that marks it came, or the heart ran long without.
            if (stage == 1 && turnTick < 0 && TimesStoryMath.TurnDue(cameHeart, TurnAt(d), Days(now - stageTick), d.heart, length)) Turn(now, true);
            float quiet = Days(now - Math.Max(lastOwnTick, stageTick));
            string ending = TimesMath.StageEnd(spec, Days(now - stageTick), stageDays, cameHeart, cameAfter, quiet, WorldEnds(spec));
            if (ending == null) return;
            if (stage == 1) heartEnding = ending;
            int next = TimesMath.NextStage(stage, d.StageSpecs);
            if (next < 0) End(ending, now);
            else SetStage(next, now);
        }

        /// <summary>How many of its heart's events make its turning point: its cause's, two for its plain form, none for a quiet time.</summary>
        private int TurnAt(TimesDef d) => d.key == TimesMath.Quiet ? 0 : Variant?.turnAt ?? 2;

        /// <summary>The story's turning point: when, and whether the colony held or was hurt so far; told (a message, the Chronicle) unless it came unseen as the heart ended.</summary>
        private void Turn(int now, bool tell)
        {
            turnTick = now;
            turn = TimesStoryMath.TurnOutcome(current, Tally());
            Version++;
            if (tell) TimesShow.TurnCame(this);
        }

        /// <summary>How its story ended, read as its heart ends (a turning point it never had is recorded first, unseen).</summary>
        private void Close(int now)
        {
            if (current == null || outcome != null) return;
            // An older save's time loaded past its heart: what happened in it was never kept, so no story is told of it.
            if (!TimesStoryMath.Kept(deathsAt)) return;
            if (current != TimesMath.Quiet && turnTick < 0 && stage >= 1) Turn(now, false);
            outcome = TimesStoryMath.Ending(current, heartEnding, turn, Tally());
        }

        /// <summary>What happened since it began, read off the save: the colony's dead and the raids on it, the people's goodwill, who is sick, what rages, what was done.</summary>
        public TimeTally Tally()
        {
            var t = new TimeTally();
            try
            {
                var rec = Find.StoryWatcher?.statsRecord;
                t.deaths = deathLogged ? OwnDeaths() : TimesStoryMath.Since(deathsAt, rec?.colonistsKilled ?? 0);
                t.raids = TimesStoryMath.Since(raidsAt, rec?.numRaidsEnemy ?? 0);
                t.goodwill = people != null && !people.defeated && !people.IsPlayer ? people.PlayerGoodwill - goodwillAt : 0;
                foreach (var map in Homes.All)
                {
                    foreach (var p in Homes.People(map))
                        if (p?.health?.hediffSet != null && p.health.hediffSet.hediffs.Any(h => h?.def != null && h.def.makesSickThought))
                            t.sick++;
                    if (BeastsRage(map)) t.raging++;
                    if (Strange(map)) t.strange++;
                }
                t.fed = !(WorldSituations.Instance?.Running.Any(x => x.def?.kind == "hunger" || x.def?.kind == "scarcity") ?? false) && Homes.All.All(Fed);
                var book = WorshipBook.Instance;
                if (book != null) t.answers = book.prayers.Count(p => p != null && p.tick >= startTick) + book.offerings.Count(o => o != null && o.chosen >= startTick);
                var mem = FactionMemory.Instance;
                if (mem?.deeds != null)
                    foreach (var d in mem.deeds)
                    {
                        if (d == null || d.tick < startTick) continue;
                        if (d.kind == "traded") t.traded++;
                        else if (d.side == DeedSide.Favor) t.kind++;
                    }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: what happened", e);
            }
            return t;
        }

        // ================= The time's own dead =================

        /// <summary>A time runs that keeps its dead (not one from a save before the log).</summary>
        public bool KeepsDead => current != null && deathLogged;

        /// <summary>One of the colony's people died while the time ran (Patch_Times_Death): kept, the oldest not its own let go first when the log is full.</summary>
        public void NoteDeath(TimeDeath d)
        {
            if (d == null || d.how == null || !KeepsDead) return;
            deathLog.Add(d);
            while (deathLog.Count > TimesStoryMath.MaxDeaths)
                deathLog.RemoveAt(TimesStoryMath.DropAt(deathLog.Select(OwnDeath).ToList()));
        }

        private bool OwnDeath(TimeDeath d) => d != null && TimesStoryMath.DeathFits(current, d.how, d.faction, people?.loadID ?? -1);

        /// <summary>The colony's people who died of the time since it began.</summary>
        private int OwnDeaths()
        {
            int n = 0;
            foreach (var d in deathLog)
                if (d != null && d.tick >= startTick && OwnDeath(d))
                    n++;
            return n;
        }

        /// <summary>
        /// How one of the colony's people died, read just before the death: what killed them (a people's fighters, turrets or
        /// traps, an animal, a machine, something strange, what fell from the sky), else what they died of (a sickness,
        /// hunger, the cold, the heat, a fire). One who bled out or died of a wound is put to whoever dealt the newest wound
        /// the game's battle log still holds (a raider who downed them, a beast that mauled them).
        /// </summary>
        public static TimeDeath DeathOf(Pawn p, DamageInfo? dinfo, Hediff culprit)
        {
            var d = new TimeDeath { tick = Now, who = p?.LabelShort };
            Thing by = dinfo?.Instigator;
            if (by == null && !dinfo.HasValue && (culprit is Hediff_Injury || culprit?.def == HediffDefOf.BloodLoss)) by = Wounder(p);
            if (by != null)
            {
                d.how = KillerKind(by, out d.faction);
                if (d.how != null) return d;
            }
            d.faction = -1;
            var damage = dinfo?.Def;
            if (damage != null)
            {
                if (damage == DamageDefOf.Flame || damage == DamageDefOf.Burn) d.how = TimesStoryMath.DeathFire;
                // Crushed or blown apart with nobody behind it: a skyfaller's impact, a falling roof.
                else if (damage == DamageDefOf.Crush || damage == DamageDefOf.Bomb) d.how = TimesStoryMath.DeathFalling;
                else d.how = TimesStoryMath.DeathOther;
                return d;
            }
            var h = culprit?.def;
            if (h == null) d.how = TimesStoryMath.DeathOther;
            else if (h == HediffDefOf.Malnutrition) d.how = TimesStoryMath.DeathHunger;
            else if (h == HediffDefOf.Hypothermia) d.how = TimesStoryMath.DeathCold;
            else if (h == HediffDefOf.Heatstroke) d.how = TimesStoryMath.DeathHeat;
            else if (h.makesSickThought && !h.isInfection) d.how = TimesStoryMath.DeathSickness;
            else d.how = TimesStoryMath.DeathOther;
            return d;
        }

        /// <summary>What a killer was (and its people, -1 for none or the colony's own); null for a thing of no people (then the damage says).</summary>
        private static string KillerKind(Thing by, out int faction)
        {
            faction = by.Faction != null && !by.Faction.IsPlayer ? by.Faction.loadID : -1;
            if (by is Pawn k && k.RaceProps != null)
            {
                if (k.RaceProps.IsMechanoid) return TimesStoryMath.DeathMech;
                if (k.RaceProps.IsAnomalyEntity) return TimesStoryMath.DeathStrange;
                if (k.RaceProps.Animal) return TimesStoryMath.DeathAnimal;
                return faction >= 0 ? TimesStoryMath.DeathPeople : TimesStoryMath.DeathOther;
            }
            if (by is Skyfaller)
            {
                faction = -1;
                return TimesStoryMath.DeathFalling;
            }
            return faction >= 0 ? TimesStoryMath.DeathPeople : null;
        }

        /// <summary>Whoever dealt the newest of a pawn's wounds the battle log still holds, of no people or another's than the colony's; null for none.</summary>
        private static Thing Wounder(Pawn p)
        {
            var hediffs = p?.health?.hediffSet?.hediffs;
            if (hediffs == null) return null;
            Thing by = null;
            int age = int.MaxValue;
            foreach (var h in hediffs)
            {
                var log = h is Hediff_Injury && h.ageTicks < age ? h.combatLogEntry?.Target : null;
                if (log == null) continue;
                foreach (var c in log.GetConcerns())
                    if (c != null && c != p && (c.Faction == null || !c.Faction.IsPlayer))
                    {
                        by = c;
                        age = h.ageTicks;
                        break;
                    }
            }
            return by;
        }

        /// <summary>The world's ends of a stage that hold now (only those it can end by).</summary>
        private HashSet<string> WorldEnds(TimeStageSpec spec)
        {
            var hold = new HashSet<string>();
            if (spec?.endsWhen == null) return hold;
            foreach (var e in spec.endsWhen)
            {
                if (Array.IndexOf(TimesMath.WorldEnds, e) < 0) continue;
                bool yes;
                try
                {
                    yes = Holds(e);
                }
                catch (Exception ex)
                {
                    CouncilLog.ErrorOnce("the times: what ends a stage", ex);
                    yes = false;
                }
                if (yes) hold.Add(e);
            }
            return hold;
        }

        private bool Holds(string e)
        {
            switch (e)
            {
                case TimesMath.EndTruce:
                    return people != null && !people.defeated && (!people.HostileTo(Faction.OfPlayer) || Truces.Bars(people, Homes.Seat));
                case TimesMath.EndBeaten:
                    return people == null || people.defeated || !Find.WorldObjects.Settlements.Any(s => s.Faction == people);
                case TimesMath.EndSituation:
                    if (situationId < 0) return false;
                    var s0 = WorldSituations.Instance?.Get(situationId);
                    return s0 == null || s0.ended;
                case TimesMath.EndWillFaded:
                    var g = god == null ? null : Gods.ByKey(god);
                    return g == null || !Gods.On || TimesMath.WillSignal(Will01(g)) <= 0f;
                case TimesMath.EndSeasonTurned:
                    return StoryDirection.Quarter(null) != stageQuarter;
                case TimesMath.EndSickWell:
                    return sickSeen && !AnySick();
                case TimesMath.EndConditionsOver:
                    return !AnyPassingCondition();
                case TimesMath.EndBeastsCalm:
                    return !Homes.All.Any(BeastsRage);
                case TimesMath.EndStrangeCalm:
                    return !Homes.All.Any(Strange);
                case TimesMath.EndFed:
                    return !(WorldSituations.Instance?.Running.Any(x => x.def?.kind == "hunger" || x.def?.kind == "scarcity") ?? false) && Homes.All.All(Fed);
                default:
                    return false;
            }
        }

        private static bool AnySick()
        {
            foreach (var map in Homes.All)
                foreach (var p in Homes.People(map))
                    if (p?.health?.hediffSet != null && p.health.hediffSet.hediffs.Any(h => h?.def != null && h.def.makesSickThought))
                        return true;
            return false;
        }

        /// <summary>Something passing holds a home or the world: a cold snap, a heat wave, a storm, fallout (not the land's own lasting ones).</summary>
        private static bool AnyPassingCondition()
        {
            if (Find.World?.gameConditionManager?.ActiveConditions?.Any(c => c != null && !c.Permanent) == true) return true;
            foreach (var map in Homes.All)
                if (map?.gameConditionManager?.ActiveConditions?.Any(c => c != null && !c.Permanent) == true)
                    return true;
            return false;
        }

        /// <summary>Beasts rage on the colony's land: a manhunter, a maddened animal, hostile insects.</summary>
        private static bool BeastsRage(Map map)
        {
            if (map?.mapPawns == null) return false;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (p == null || p.Dead || p.RaceProps == null || !p.RaceProps.Animal) continue;
                if (p.MentalStateDef != null && p.MentalStateDef.IsAggro) return true;
                if (p.Faction != null && p.Faction.HostileTo(Faction.OfPlayer)) return true;
            }
            return false;
        }

        /// <summary>Something strange walks a home or holds it: an entity of the void, or a passing condition from the strange mods.</summary>
        private static bool Strange(Map map)
        {
            if (map?.mapPawns == null) return false;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
                if (p != null && !p.Dead && p.RaceProps != null && p.RaceProps.IsAnomalyEntity && (p.Faction == null || p.Faction.HostileTo(Faction.OfPlayer)))
                    return true;
            return map.gameConditionManager?.ActiveConditions?.Any(c => c?.def?.modContentPack != null && !c.Permanent && StrangeMods.Contains(c.def.modContentPack.PackageId.ToLowerInvariant())) == true;
        }

        private static readonly string[] StrangeMods = { "ludeon.rimworld.anomaly", "torann.arimworldofmagic" };

        /// <summary>A home has food put by: ten days for its people.</summary>
        private static bool Fed(Map map)
        {
            if (map?.resourceCounter == null) return true;
            int n = Math.Max(1, map.mapPawns.FreeColonistsSpawnedCount);
            return map.resourceCounter.TotalHumanEdibleNutrition >= n * 1.6f * 10f;
        }

        // ================= Choosing =================

        private void Choose(int now)
        {
            var w = ReadWorld(out var godKey, out var grievanceOf);
            var defs = DefDatabase<TimesDef>.AllDefsListForReading;
            var last = TimesDef.ByKey(lastKey);
            string coming = ArcComing();
            var cands = new List<(string key, float score)>();
            foreach (var d in defs)
            {
                if (d.key == TimesMath.Quiet || d.key == coming || !ModsFit(d)) continue;
                if (d.about == TimesMath.AboutPeople && PeopleFor(d, grievanceOf) == null) continue;
                if (d.about == TimesMath.AboutGod && godKey == null) continue;
                float score = TimesMath.Score(d.chosenBy, TimesMath.Reason(d.chosenBy, w, d.subjects), TimesMath.Follow(last?.follows, d.key, lastEnding, lastOutcome, lastVariant), w.theme);
                if (score > 0f) cands.Add((d.key, score));
            }
            string key = TimesMath.Choose(cands, lastKey, Rand.Value, Rand.Value, Rand.Value, TimesStoryMath.QuietChance(badRun));
            if (key == null || TimesDef.ByKey(key) == null)
            {
                nextTick = now + (int)(Rand.Range(TimesMath.GapMin, TimesMath.GapMax) * GenDate.TicksPerDay);
                return;
            }
            Start(key, now, -1, false, godKey, grievanceOf);
        }

        /// <summary>What the world holds now, for the choice: with the god who wants the colony most and the people with the most reason.</summary>
        private TimesWorld ReadWorld(out string godKey, out Faction grievanceOf)
        {
            var w = new TimesWorld { theme = Times.Theme, quarter = StoryDirection.Quarter(null), deeds = StoryDirection.Deeds };
            var home = Homes.Seat ?? Find.AnyPlayerHomeMap;
            var ws = WorldSituations.Instance;
            if (ws != null)
                foreach (var s in ws.Running)
                    if (s.def?.kind != null)
                        w.runningKinds.Add(s.def.kind);
            grievanceOf = null;
            var mem = FactionMemory.Instance;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (f == null || f.IsPlayer || f.defeated || !Raids.CanRaid(f, home)) continue;
                float r = StoryReasons.Reason(mem, f);
                if (r > w.grievance)
                {
                    w.grievance = r;
                    grievanceOf = f;
                }
            }
            godKey = null;
            if (Gods.On)
                foreach (var g in Gods.All)
                {
                    if (g == null) continue;
                    float will = Will01(g);
                    if (will > w.godWill)
                    {
                        w.godWill = will;
                        godKey = g.Key;
                    }
                }
            if (TimesMath.WillSignal(w.godWill) <= 0f) godKey = null;
            if (home != null)
            {
                float temp = home.mapTemperature.SeasonalTemp;
                w.hardSeason = temp <= -8f || temp >= 35f;
            }
            int n = 0, low = 0, high = 0, ends = 0;
            foreach (int id in RegionTowns.InDetail())
            {
                var f = RegionFortunes.Of(id);
                if (f == null) continue;
                n++;
                if (f.Value <= Fortune.Poor) low++;
                if (f.Value >= Fortune.Thriving) high++;
                if (f.Value == Fortune.Struggling || f.Value == Fortune.Flourishing) ends++;
            }
            if (n >= 3)
            {
                w.fortunesLow = low / (float)n;
                w.fortunesHigh = high / (float)n;
                w.fortunesSwing = ends / (float)n;
            }
            foreach (var kv in seen) w.seen[kv.Key] = kv.Value;
            foreach (var kv in leaning) w.leaning[kv.Key] = kv.Value;
            return w;
        }

        /// <summary>A god's will at the seat, 0 (its least) to 1 (its most); read only (GodWill).</summary>
        private static float Will01(God g) => TimesMath.Clamp01((GodWill.Of(g, Homes.Seat) - GodWillMath.Base) / (GodWillMath.Most - GodWillMath.Base));

        /// <summary>The people a time is about: a war's is the one with the most reason that can come, else a hostile people of a war in the region.</summary>
        private static Faction PeopleFor(TimesDef d, Faction grievanceOf)
        {
            if (d.key != TimesMath.War) return Situation(d)?.ctx?.faction;
            if (grievanceOf != null && TimesMath.GrievanceSignal(StoryReasons.Reason(FactionMemory.Instance, grievanceOf)) > 0f) return grievanceOf;
            var f = Situation(d)?.ctx?.faction;
            return f != null && !f.defeated && f.HostileTo(Faction.OfPlayer) ? f : null;
        }

        /// <summary>A running world situation of a kind that calls the time, or null.</summary>
        private static WorldSituation Situation(TimesDef d)
        {
            var kinds = d?.chosenBy?.situationKinds;
            if (kinds == null || kinds.Count == 0) return null;
            return WorldSituations.Instance?.Running.FirstOrDefault(s => s.def?.kind != null && kinds.Contains(s.def.kind));
        }

        /// <summary>A time that needs a mod or DLC comes only with one of them.</summary>
        public static bool ModsFit(TimesDef d) => d != null && ModsFit(d.chosenBy?.mods);

        /// <summary>Any of these mods or DLCs is on (none named: any game).</summary>
        public static bool ModsFit(List<string> mods)
        {
            if (mods == null || mods.Count == 0) return true;
            foreach (var m in mods)
                if (People.ModActive(m))
                    return true;
            return false;
        }

        // ================= Start, stage, end =================

        /// <summary>
        /// Begins a time (at <paramref name="at"/>, or its first stage) with its cause (<paramref name="variantKey"/>, else
        /// chosen from what the save holds); a dev tool's start reads the world as a choice would.
        /// </summary>
        public void Start(string key, int now, int at = -1, bool byArc = false, string godKey = null, Faction grievanceOf = null, string variantKey = null)
        {
            var d = TimesDef.ByKey(key);
            if (d == null) return;
            if (current != null) End("turned", now);
            current = key;
            arc = byArc;
            startTick = now;
            cameHeart = cameAfter = 0;
            lastOwnTick = -1;
            heartEnding = null;
            marks = new List<int>();
            came = new List<string>();
            picture = null;
            var s = Situation(d);
            situationId = s?.id ?? -1;
            people = d.about == TimesMath.AboutPeople ? PeopleFor(d, grievanceOf ?? MostReason()) : s?.ctx?.faction;
            if (d.about == TimesMath.AboutGod && godKey == null) ReadWorld(out godKey, out _);
            god = d.about == TimesMath.AboutGod ? godKey : null;
            // What it came of: the last time leads to it (its follows), or a long run of hard ones asks for a quiet time.
            var lastDef = TimesDef.ByKey(lastKey);
            bool cameOf = lastKey != null && lastKey != key
                          && (TimesMath.Follow(lastDef?.follows, key, lastEnding, lastOutcome, lastVariant) > 0f || key == TimesMath.Quiet && badRun >= TimesStoryMath.MendingRun);
            followed = cameOf ? lastKey : null;
            // Its cause, from what the save holds and what the last time left; its story's length, what its cause names.
            var home = Homes.Seat ?? Find.AnyPlayerHomeMap;
            var v = d.Variant(variantKey) ?? ChooseVariant(d, home, cameOf ? TimesMath.FollowVariant(lastDef?.follows, key, lastEnding, lastOutcome, lastVariant) : null);
            variant = v?.key;
            length = TimesStoryMath.Length(v, Rand.Value);
            cause = TimesCauses.Name(v?.cause, home, ref people);
            TallyFromNow();
            deathLog.Clear();
            deathLogged = true;
            turnTick = -1;
            turn = outcome = null;
            picture = v?.picture.NullOrEmpty() == false ? v.picture : null;
            // What is seen of its cause on the map (a dead animal, trampled brush, smoke): the opening's message looks at it.
            ThingDef race = null;
            signLook = byArc ? null : TimesSigns.Show(v?.sign, home, out race);
            if (race != null)
            {
                picture = TimesShowMath.RacePrefix + race.defName;
                cause ??= race.label;
            }
            SetStage(at >= 0 && d.Spec(at) != null && !d.Spec(at).skip ? at : TimesMath.NextStage(-1, d.StageSpecs), now);
            signLook = null;
            if (Prefs.DevMode)
                Log.Message("[Rimfolk] the times: " + key + (variant != null ? " (" + variant + ")" : "") + " began" + (byArc ? " (Rise and Fall's arc)" : "") + (people != null ? ", about " + people.Name : "")
                            + (followed != null ? ", after " + followed : "") + ".");
        }

        /// <summary>
        /// Its cause: of the time's variants whose reason holds now (the one their words claim, TimesStoryMath.ReasonHolds),
        /// each weighed by its reasons in the save (TimesCauses), the one the last time named more. None whose reason holds:
        /// the time is its plain form.
        /// </summary>
        private TimeVariant ChooseVariant(TimesDef d, Map home, string named)
        {
            if (d?.variants == null || d.variants.Count == 0) return null;
            var signals = TimesCauses.Signals(this, home, people);
            var seasons = TimesCauses.Seasons(home);
            var kinds = new HashSet<string>();
            var ws = WorldSituations.Instance;
            if (ws != null)
                foreach (var x in ws.Running)
                    if (x.def?.kind != null)
                        kinds.Add(x.def.kind);
            int quarter = StoryDirection.Quarter(null);
            bool hard = home != null && (home.mapTemperature.SeasonalTemp <= -8f || home.mapTemperature.SeasonalTemp >= 35f);
            var scored = new List<(string, float)>();
            foreach (var v in d.variants)
                if (v != null && ModsFit(v.mods) && TimesStoryMath.ReasonHolds(v, signals, seasons, kinds))
                    scored.Add((v.key, TimesStoryMath.VariantScore(v, quarter, hard, kinds, signals, named)));
            return d.Variant(TimesStoryMath.ChooseVariant(scored, Rand.Value));
        }

        private static Faction MostReason()
        {
            var home = Homes.Seat ?? Find.AnyPlayerHomeMap;
            var mem = FactionMemory.Instance;
            return Find.FactionManager.AllFactionsListForReading.Where(f => f != null && !f.IsPlayer && !f.defeated && Raids.CanRaid(f, home))
                .OrderByDescending(f => StoryReasons.Reason(mem, f)).FirstOrDefault();
        }

        public void SetStage(int at, int now)
        {
            var d = Def;
            if (d == null || at < 0) return;
            if (at == 2 && stage != 2) Close(now);
            int from = stage;
            stage = at;
            stageTick = now;
            TimesShowMath.Mark(marks, at, now);
            stageDays = TimesMath.StageDays(TimesStoryMath.Scaled(d.Spec(at), length), Rand.Value);
            cameAfter = 0;
            sickSeen = false;
            stageQuarter = StoryDirection.Quarter(null);
            Version++;
            Tilt();
            TimesShow.Turned(this, from, at);
        }

        public void End(string ending, int now)
        {
            if (current == null) return;
            Close(now);
            // Cut off at its height by the cap: its ending is told here, as it would have been as its after began.
            if (stage == 1 && ending == TimesMath.EndCap && current != TimesMath.Quiet) TimesShow.Ended(this);
            history.Add(new TimeRecord
            {
                key = current, start = startTick, end = now, ending = ending, people = people, peopleName = people?.Name, arc = arc, marks = marks, came = came, picture = picture,
                variant = variant, cause = cause, turn = turn, turnTick = turnTick, outcome = outcome, followed = followed
            });
            while (history.Count > MaxHistory) history.RemoveAt(0);
            lastKey = current;
            lastEnding = heartEnding ?? ending;
            lastVariant = variant;
            lastOutcome = outcome;
            badRun = TimesStoryMath.BadRun(badRun, current);
            deathLog.Clear();
            deathLogged = false;
            variant = cause = followed = turn = outcome = null;
            turnTick = -1;
            length = 1f;
            current = null;
            stage = -1;
            people = null;
            god = null;
            situationId = -1;
            arc = false;
            marks = new List<int>();
            came = new List<string>();
            picture = null;
            nextTick = now + (int)(Rand.Range(TimesMath.GapMin, TimesMath.GapMax) * GenDate.TicksPerDay);
            Version++;
            Tilt();
        }

        // ================= What came =================

        /// <summary>One of the game's or Rimfolk's events came at a home: its subjects are what came lately, and it may be the time's own.</summary>
        public static void Noted(IncidentDef def, Map map)
        {
            var t = Instance;
            if (t == null || def == null || map == null || !Homes.IsHome(map) || (map.Biome?.inVacuum ?? false) || !Times.On) return;
            if (Times.SpaceOnly(def)) return;
            var e = EventSubjects.Of(def);
            if (e?.subjects != null) TimesMath.Note(t.seen, e.subjects);
            var d = t.Def;
            var cause = t.Variant;
            if (d == null || t.stage < 0 || Times.Belongs(def, d, t.god, cause) < TimesMath.StoryWeight) return;
            t.lastOwnTick = Find.TickManager.TicksGame;
            string st = Times.StageOf(def, cause);
            if (st == TimesMath.After) t.cameAfter++;
            else if (st != TimesMath.Early) t.cameHeart++;
            TimesShow.Came(t, def, map, t.lastOwnTick);
        }

        // ================= The colony's leaning =================

        /// <summary>What the colony does, a little each day (A6): its gods' places, prayers and offerings; its fights and grudges; its trade.</summary>
        private void Lean(int now)
        {
            int since = now - 15 * GenDate.TicksPerDay;
            var book = WorshipBook.Instance;
            int places = 0, prayers = 0, offerings = 0;
            if (book != null)
            {
                places = book.shrines.Count(s => s != null && s.Live);
                prayers = book.prayers.Count(p => p != null && p.tick >= since);
                offerings = book.offerings.Count(o => o != null && o.chosen >= since);
            }
            float wrongs = 0f, grudges = 0f, traded = 0f;
            var mem = FactionMemory.Instance;
            if (mem?.deeds != null && FactionMemory.On)
                foreach (var d in mem.deeds)
                {
                    if (d == null) continue;
                    float s = d.StrengthAt(now);
                    if (d.side == DeedSide.Wrong) wrongs += s;
                    else if (d.side == DeedSide.TheirWrong) grudges += s;
                    if (d.kind == "traded") traded += s;
                }
            Step(LeanGods, TimesMath.GodsNow(places, prayers, offerings));
            Step(LeanWar, TimesMath.WarNow(wrongs, grudges));
            Step(LeanTrade, TimesMath.TradeNow(traded));
        }

        private void Step(string key, float now) => leaning[key] = TimesMath.LeanStep(leaning.TryGetValue(key, out float old) ? old : 0f, now);

        // ================= For the dev tools =================

        public string Describe()
        {
            var sb = new StringBuilder();
            int now = Now;
            if (current == null) sb.AppendLine("  No time now; the next may come in " + Math.Max(0f, Days(nextTick - now)).ToString("0.0") + " days (the last: " + (lastKey ?? "none") + ", ended " + (lastEnding ?? "-") + ").");
            else
            {
                var d = Def;
                sb.AppendLine("  Now: " + current + (arc ? " (Rise and Fall's arc)" : "") + ", " + TimesMath.StageName(stage) + " for " + Days(now - stageTick).ToString("0.0") + " of its rolled "
                              + stageDays.ToString("0.0") + " days, " + Days(now - startTick).ToString("0.0") + " days in all; its heart's events " + cameHeart + ", after's " + cameAfter
                              + (lastOwnTick >= 0 ? ", the last " + Days(now - lastOwnTick).ToString("0.0") + " days ago" : ", none yet") + ".");
                sb.AppendLine("  About: " + (people?.Name ?? "no people") + ", " + (god ?? "no god") + ", the situation " + situationId + "; ends by " + string.Join(", ", d?.Spec(stage)?.endsWhen ?? new List<string>())
                              + "; holding now: " + string.Join(", ", WorldEnds(d?.Spec(stage))) + ".");
                sb.AppendLine("  Its story: " + (variant ?? "plain form") + (cause != null ? " (" + cause + ")" : "") + ", length " + length.ToString("0.00")
                              + (followed != null ? ", came of " + followed : "") + "; turning point " + (turnTick >= 0 ? Days(now - turnTick).ToString("0.0") + " days ago, " + turn : "not yet")
                              + (outcome != null ? "; ended " + outcome : "") + ".");
                var tally = Tally();
                sb.AppendLine("  Since it began: " + tally.deaths + " of ours dead of it (" + (deathLogged ? deathLog.Count + " dead kept: "
                                  + string.Join(", ", deathLog.Select(x => x.who + " " + x.how)) : "every death counted, an older save's") + "), " + tally.raids + " raids, goodwill " + tally.goodwill.ToStringWithSign() + ", " + tally.sick + " sick, "
                              + tally.raging + " homes with beasts raging, " + (tally.fed ? "fed" : "short of food") + ", " + tally.answers + " prayers and offerings, " + tally.kind
                              + " good turns, " + tally.traded + " trades.");
                sb.AppendLine("  People say: " + Times.Line(out _));
            }
            sb.AppendLine("  Hard times in a row: " + badRun + " (a quiet time next at " + (TimesStoryMath.QuietChance(badRun) * 100f).ToString("0") + "%); the last's cause " + (lastVariant ?? "-")
                          + ", ended " + (lastOutcome ?? "-") + ".");
            sb.AppendLine("  The colony leans: " + string.Join(", ", Leanings.Select(k => k + " " + (leaning.TryGetValue(k, out float v) ? v : 0f).ToString("0.00"))) + ".");
            sb.AppendLine("  Came lately: " + (seen.Count == 0 ? "nothing" : string.Join(", ", seen.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value.ToString("0.0")))) + ".");
            var w = ReadWorld(out var godKey, out var grievanceOf);
            var last = TimesDef.ByKey(current ?? lastKey);
            sb.AppendLine("  The next by the world now (" + (grievanceOf?.Name ?? "no people with reason") + ", " + (godKey ?? "no god wanting much") + "):");
            foreach (var d in DefDatabase<TimesDef>.AllDefsListForReading)
            {
                float reason = TimesMath.Reason(d.chosenBy, w, d.subjects), follow = current != null ? 0f : TimesMath.Follow(last?.follows, d.key, lastEnding, lastOutcome, lastVariant);
                sb.AppendLine("    " + d.key + ": reason " + reason.ToString("0.00") + ", follows " + follow.ToString("0.00") + ", weight " + TimesMath.Score(d.chosenBy, reason, follow, w.theme).ToString("0.00")
                              + (ModsFit(d) ? "" : " (its mods are off)"));
            }
            sb.AppendLine("  Before: " + (history.Count == 0 ? "none" : string.Join("; ", history.Select(h => h.key + (h.variant != null ? ":" + h.variant : "") + " " + Days(h.start).ToString("0") + "-" + Days(h.end).ToString("0")
                                                                                                          + " (" + h.ending + (h.outcome != null ? ", " + h.outcome : "") + (h.peopleName != null ? ", " + h.peopleName : "")
                                                                                                          + (h.followed != null ? ", after " + h.followed : "") + ")"))) + ".");
            return sb.ToString();
        }

        // ================= Save =================

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref current, "current");
            Scribe_Values.Look(ref stage, "stage", -1);
            Scribe_Values.Look(ref startTick, "startTick", -1);
            Scribe_Values.Look(ref stageTick, "stageTick", -1);
            Scribe_Values.Look(ref stageDays, "stageDays");
            Scribe_References.Look(ref people, "people");
            Scribe_Values.Look(ref god, "god");
            Scribe_Values.Look(ref situationId, "situationId", -1);
            Scribe_Values.Look(ref cameHeart, "cameHeart");
            Scribe_Values.Look(ref cameAfter, "cameAfter");
            Scribe_Values.Look(ref lastOwnTick, "lastOwnTick", -1);
            Scribe_Values.Look(ref sickSeen, "sickSeen");
            Scribe_Values.Look(ref stageQuarter, "stageQuarter", -1);
            Scribe_Values.Look(ref heartEnding, "heartEnding");
            Scribe_Values.Look(ref arc, "arc");
            Scribe_Values.Look(ref lastKey, "lastKey");
            Scribe_Values.Look(ref lastEnding, "lastEnding");
            Scribe_Values.Look(ref nextTick, "nextTick", -1);
            Scribe_Collections.Look(ref history, "history", LookMode.Deep);
            Scribe_Collections.Look(ref seen, "seen", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref leaning, "leaning", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref marks, "marks", LookMode.Value);
            Scribe_Collections.Look(ref came, "came", LookMode.Value);
            Scribe_Values.Look(ref picture, "picture");
            Scribe_Values.Look(ref variant, "variant");
            Scribe_Values.Look(ref cause, "cause");
            Scribe_Values.Look(ref followed, "followed");
            Scribe_Values.Look(ref turn, "turn");
            Scribe_Values.Look(ref outcome, "outcome");
            Scribe_Values.Look(ref length, "length", 1f);
            Scribe_Values.Look(ref turnTick, "turnTick", -1);
            // Always written, so a missing one is a save that kept nothing of how its time began (TimesStoryMath.LoadedAt).
            Scribe_Values.Look(ref deathsAt, "deathsAt", -1, true);
            Scribe_Values.Look(ref raidsAt, "raidsAt", -1, true);
            Scribe_Values.Look(ref goodwillAt, "goodwillAt");
            Scribe_Collections.Look(ref deathLog, "deathLog", LookMode.Deep);
            Scribe_Values.Look(ref deathLogged, "deathLogged");
            Scribe_Values.Look(ref badRun, "badRun");
            Scribe_Values.Look(ref lastVariant, "lastVariant");
            Scribe_Values.Look(ref lastOutcome, "lastOutcome");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                history ??= new List<TimeRecord>();
                history.RemoveAll(h => h == null || h.key == null);
                seen ??= new Dictionary<string, float>();
                leaning ??= new Dictionary<string, float>();
                marks ??= new List<int>();
                came ??= new List<string>();
                if (current != null && TimesDef.ByKey(current) == null)
                {
                    current = null;
                    stage = -1;
                }
                // The time's dead: none kept in a save before the log (its time counts every death from how it began).
                deathLog ??= new List<TimeDeath>();
                deathLog.RemoveAll(d => d == null || d.how == null);
                if (current == null)
                {
                    deathLog.Clear();
                    deathLogged = false;
                }
                // A cause the time no longer has (a def changed): its plain form.
                if (variant != null && Variant == null) variant = null;
                if (!(length > 0f)) length = 1f;
                // What the save held as the time began: 0.449.0 wrote nothing for a count of 0, a save before it nothing at
                // all. An older save's time is read from the load on while its heart is still to come or under way (once the
                // game is up, FinalizeInit); past its heart it keeps no story.
                if (current != null)
                {
                    deathsAt = TimesStoryMath.LoadedAt(deathsAt, variant != null);
                    raidsAt = TimesStoryMath.LoadedAt(raidsAt, TimesStoryMath.Kept(deathsAt));
                    tallyFromLoad = !TimesStoryMath.Kept(deathsAt) && TimesStoryMath.TallyFromLoad(stage);
                }
                defFor = null;
                Version++;
            }
        }
    }
}
