using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The world situations ("world events") of this game: which are running, what they've changed, and when the next
    /// may come. They come on Rimfolk's own slow rhythm (about one every 30 to 60 days by default), at most two at a
    /// time and never two of one kind, and only while no fight is on at home. A game component of its own, so it
    /// keeps its own save data.
    /// </summary>
    public class WorldSituations : GameComponent
    {
        public List<WorldSituation> active = new List<WorldSituation>();
        /// <summary>The ones that have ended (newest last), for "the region remembers" and the World page.</summary>
        public List<SituationRecord> history = new List<SituationRecord>();
        private Dictionary<string, int> lastEnded = new Dictionary<string, int>();
        public int nextTick = -1;
        private int nextId = 1;

        /// <summary>An ending key that ends a situation without a letter.</summary>
        public const string Quietly = "__quiet";

        public const int MaxActive = 2;

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        private static int Now => Find.TickManager.TicksGame;

        private static WorldSituations cached;
        private static Game cachedGame;

        public static WorldSituations Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<WorldSituations>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public WorldSituations(Game game)
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
            Changed();
        }

        /// <summary>The one whose ending is being told: no longer among the active ones, but its ending's effects still read its flags.</summary>
        private WorldSituation closing;

        public WorldSituation Get(int id) => active.FirstOrDefault(s => s.id == id) ?? (closing != null && closing.id == id ? closing : null);

        public IEnumerable<WorldSituation> Running => active.Where(s => !s.ended);

        public WorldSituation ActiveOf(WorldSituationDef def) => active.FirstOrDefault(s => !s.ended && s.def == def);

        /// <summary>A people already at the heart of a running situation (one thing at a time for them).</summary>
        public bool Busy(Faction f) => f != null && active.Any(s => !s.ended && s.ctx.faction == f);

        /// <summary>A people in hard times: bad news running for them now (a famine, a plague, a war).</summary>
        public bool HardTimes(Faction f) => f != null && active.Any(s => !s.ended && s.def != null && s.def.bad && s.ctx.faction == f);

        /// <summary>Another running situation still needs this person.</summary>
        public bool HoldsElsewhere(WorldSituation except, Pawn p) => active.Any(s => s != except && !s.ended && (s.held.Contains(p) || s.ctx.stranger == p || s.ctx.other == p));

        /// <summary>A running situation still needs this person (the warlord, a healer): not for the rest of Rimfolk to let go of.</summary>
        public static bool Holds(Pawn p) => p != null && (Instance?.HoldsElsewhere(null, p) ?? false);

        /// <summary>The colony helped this people in an earlier world event (or in this one, when it's over).</summary>
        public bool Helped(Faction f) => f != null && history.Any(r => r.faction == f && r.helped);

        // ---------------- The rhythm ----------------

        public override void GameComponentTick()
        {
            int t = Now;
            if (Sched.Every(t, Sched.RareTicks, Sched.RareWorldKeep) && active.Count > 0)
            {
                using var keep = PassClock.Time(Pass.RareWorldKeep);
                try
                {
                    foreach (var s in active)
                        if (!s.ended) Keep(s);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world situation people", e);
                }
            }
            if (!Sched.Hourly(t, Sched.WorldSituations)) return;
            using var clock = PassClock.Time(Pass.WorldSituations);
            try
            {
                Hourly(t);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situations", e);
            }
            // What the running world events bring home: kept apart, the great ones in the book, the vows (World/Home/).
            WorldHome.Hourly(t);
            // The times, once a day in this hour (Story/Times/TimesTracker.cs).
            if (Sched.FirstHourOfDay(t)) TimesTracker.Daily(t);
        }

        /// <summary>
        /// Keeps the people a situation made (the warlord, a healer, the claimants) from the world's clean-up while it
        /// runs, also while they're on a map: a raider or visitor goes back to the world the moment they walk off it,
        /// and the clean-up could take them before anyone looked again. The colony's own people and prisoners aren't
        /// the world's to keep. Let go when it ends (<see cref="WorldSituation.ReleaseAll"/>).
        /// </summary>
        private static void Keep(WorldSituation s)
        {
            foreach (var p in s.held)
            {
                if (p == null || p.Dead || p.Discarded || p.Faction == Faction.OfPlayer || p.IsPrisoner) continue;
                if (p.Spawned || Find.WorldPawns.Contains(p) && p.GetCaravan() == null) WorldLedger.Keep(p, KeepFor.Situation(s.id));
            }
        }

        private void Hourly(int now)
        {
            bool daily = now % GenDate.TicksPerDay < GenDate.TicksPerHour;
            foreach (var s in active.ToList())
            {
                if (s.ended)
                {
                    active.Remove(s);
                    continue;
                }
                // Switched off: whatever is running ends quietly, and nothing new comes.
                if (!S.worldSituations)
                {
                    End(s, Quietly);
                    continue;
                }
                Tick(s, now, daily);
            }
            if (!S.worldSituations) return;
            // The first comes sooner than the rest, once the colony has found its feet (around days 20 to 35 by default).
            if (nextTick < 0) nextTick = Mathf.Max(now, GenDate.TicksPerDay * 10) + Mathf.RoundToInt(Interval() * 0.35f);
            if (now < nextTick || active.Count(s => !s.ended) >= MaxActive) return;
            // Near any home, picked by its people (the player's decision 14A); the seat with one colony, as always.
            var map = PlaceNear();
            if (map == null) return;
            // Not in the middle of a fight, and not while the last one's question is still open.
            if (MapFacts.ThreatOn(map) || Waiting || !Tell.CanAsk)
            {
                nextTick = now + GenDate.TicksPerHour * 6;
                return;
            }
            nextTick = now + GenDate.TicksPerDay;
            if (TryStart(map, null, false) != null) nextTick = now + Interval();
        }

        /// <summary>
        /// The home a world event is placed near: each home on the ground weighted by its people (ManyColoniesMath.PickHome),
        /// so a far colony hears of the world near it; with one home on the ground the seat, without a roll.
        /// </summary>
        public static Map PlaceNear()
        {
            var homes = Homes.All.Where(m => !MapFacts.InVacuum(m)).ToList();
            if (!ManyColoniesMath.RollsForHome(homes.Count)) return HappeningTracker.HomeMap();
            var key = ManyColoniesMath.PickHome(homes.Select(Homes.KeyOf).ToList(), homes.Select(m => Homes.People(m).Count).ToList(), Rand.Value);
            return Homes.MapOf(key) ?? HappeningTracker.HomeMap();
        }

        /// <summary>A world event's question nobody has answered yet.</summary>
        public static bool Waiting => Find.LetterStack.LettersListForReading.Any(l => l is ChoiceLetter_Situation c && !c.resolved);

        /// <summary>
        /// A world event could start at this home now, as the rhythm above would let one: world events on, a slot free,
        /// no fight on the map, no question of the world's waiting, and the letters' gap open. (The region's welcome of a
        /// new town asks: World/Region/RegionWelcome.cs.)
        /// </summary>
        public bool SlotFree(Map map) =>
            S.worldSituations && map != null && active.Count(s => !s.ended) < MaxActive && !MapFacts.ThreatOn(map) && !Waiting && Tell.CanAsk;

        /// <summary>The setting, varied: by default 30 to 60 days. A second one at once is less likely to come soon.</summary>
        private int Interval()
        {
            float days = Mathf.Max(5f, S.daysBetweenWorldSituations) * Rand.Range(0.67f, 1.33f) / Mathf.Max(0.25f, StoryDirection.Factor(StoryWaysMath.Situations));
            if (active.Any(s => !s.ended)) days *= 1.25f;
            return Mathf.RoundToInt(days * GenDate.TicksPerDay);
        }

        private void Tick(WorldSituation s, int now, bool daily)
        {
            var worker = s.Worker;
            if (worker == null || s.def == null)
            {
                End(s, Quietly);
                return;
            }
            // Someone its letters name was lost from the save (a pawn gone, a people's mod removed): it ends without a letter.
            if (s.Num("hasX") == 1 && s.ctx.stranger == null || s.Num("hasOther") == 1 && s.ctx.other == null || s.Num("hasEnemy") == 1 && s.ctx.enemy == null)
            {
                End(s, Quietly);
                return;
            }
            if (s.ctx.map != null && !Find.Maps.Contains(s.ctx.map)) s.ctx.map = HappeningTracker.HomeMap();
            string ending = null;
            try
            {
                ending = worker.Hourly(s);
                if (ending == null && daily) ending = worker.Daily(s);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation " + s.def.defName, e);
            }
            if (ending != null)
            {
                End(s, ending);
                return;
            }
            // A colonist it sent to a far town is still away: it ends once they are home (its letters name them and what they did).
            bool due = s.pendingTick > 0 && now >= s.pendingTick && !s.pendingEnding.NullOrEmpty() || now >= s.endTick;
            if (due && FarErrandMath.HoldsEnd(FarErrands.Out(s), now, Math.Max(s.endTick, s.pendingTick)))
            {
                s.SetNum(FarErrands.HeldKey, 1);
                Beats(s, now);
                return;
            }
            // Home again after it was held: a little while for the letters that waited for them, then it ends.
            if (due && s.Num(FarErrands.HeldKey) == 1)
            {
                s.SetNum(FarErrands.HeldKey, 0);
                s.endTick = FarErrandMath.EndAfterHome(now, s.endTick);
                if (s.pendingTick > 0) s.pendingTick = FarErrandMath.EndAfterHome(now, s.pendingTick);
                Beats(s, now);
                return;
            }
            if (s.pendingTick > 0 && now >= s.pendingTick && !s.pendingEnding.NullOrEmpty())
            {
                End(s, s.pendingEnding);
                return;
            }
            if (now >= s.endTick)
            {
                SituationEnding e = null;
                try
                {
                    e = worker.TimeoutEnding(s);
                }
                catch (Exception ex)
                {
                    CouncilLog.ErrorOnce("world situation ending " + s.def.defName, ex);
                }
                End(s, e?.key ?? Quietly);
                return;
            }
            Beats(s, now);
        }

        // ---------------- Starting ----------------

        /// <summary>
        /// Starts a situation that fits now (one of those <paramref name="only"/> allows). With <paramref name="force"/>
        /// (dev mode), the settings, the day, cooldowns and the limit of two don't apply.
        /// </summary>
        public WorldSituation TryStart(Map map, Func<WorldSituationDef, bool> only, bool force)
        {
            if (map == null) return null;
            int day = Now / GenDate.TicksPerDay;
            var pool = new List<WorldSituationDef>();
            foreach (var d in DefDatabase<WorldSituationDef>.AllDefsListForReading)
            {
                if (only != null && !only(d)) continue;
                if (active.Any(s => !s.ended && (s.def == d || (!d.kind.NullOrEmpty() && s.def.kind == d.kind)))) continue;
                if (!force)
                {
                    if (day < d.earliestDay) continue;
                    if (lastEnded.TryGetValue(d.defName, out int t) && Now - t < d.cooldownDays * GenDate.TicksPerDay) continue;
                }
                try
                {
                    if (d.Worker.CanStart(map)) pool.Add(d);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world situation check " + d.defName, e);
                }
            }
            while (pool.Count > 0)
            {
                // A trading post near the home draws robbers to the road (World/Region/TradingPost.cs).
                var def = pool.RandomElementByWeight(d => Weight(d, map) * TradingPosts.EventFactor(d, map));
                pool.Remove(def);
                var s = Start(def, map);
                if (s != null) return s;
            }
            return null;
        }

        /// <summary>Ones that ran recently (or never) weigh a little less (or more), for variety over a long game.</summary>
        private float Weight(WorldSituationDef d, Map map = null)
        {
            float w = Mathf.Max(0.01f, d.weight);
            // What the home it is placed near is known for (each colony its own character).
            var ch = d.drawnBy.NullOrEmpty() ? null : CharacterTracker.For(map);
            if (ch != null && d.drawnBy.Any(ch.Is)) w *= 2f;
            int times = history.Count(r => r.defName == d.defName);
            // The way to play leaning the game draws the kinds it is about (Story/StoryDirection.cs).
            w *= StoryDirection.SituationFactor(d.kind);
            // What its own worker says of now (World/Variety/: cloth after the flocks were lost).
            try
            {
                w *= UnityEngine.Mathf.Max(0f, d.Worker.WeightFactor(map));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation weight " + d.defName, e);
            }
            return w / (1f + times * 0.5f);
        }

        private WorldSituation Start(WorldSituationDef def, Map map)
        {
            // What comes of it is noted as it runs, for its card on the World events page (UI/Region/WorldEventsView.cs).
            var s = new WorldSituation { id = nextId++, def = def, startTick = Now, stepsKept = true };
            s.ctx.situationId = s.id;
            s.ctx.map = map;
            var worker = def.Worker;
            try
            {
                if (!worker.Cast(s, map))
                {
                    worker.Abort(s);
                    return null;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation start " + def.defName, e);
                worker.Abort(s);
                return null;
            }
            s.endTick = s.startTick + Mathf.RoundToInt(def.durationDays.RandomInRange * GenDate.TicksPerDay);
            // Who its letters name from the start, so it can end quietly if one is lost from the save later. (Not the dead,
            // like a chief who died as it began: the world may let go of them, and the letters name them by {DEAD}.)
            if (s.ctx.stranger != null && !s.ctx.stranger.Dead) s.SetNum("hasX", 1);
            if (s.ctx.other != null && !s.ctx.other.Dead) s.SetNum("hasOther", 1);
            if (s.ctx.enemy != null) s.SetNum("hasEnemy", 1);
            active.Add(s);
            // A name with its place in it ("the timber rafts of {PLACE}"; the player, 29 November 2026, of a letter titled so):
            // filled in once, now that its people and place are known, so every letter, warning and note shows it whole.
            s.ctx.name = SituationContext.Filled(s.ctx, s.ctx.name);
            string label = worker.Line(def.titles, s) ?? def.LabelCap.ToString();
            string cause = "CC_WS_Cause".Translate(def.LabelCap).Resolve();
            s.ctx.why = label;
            s.ctx.cause = cause;
            try
            {
                using (Causes.Push(cause))
                {
                    worker.Begin(s);
                    foreach (var e in def.effects) HappeningTracker.Safe(e, s.ctx);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation begin " + def.defName, e);
            }
            // The beats' days, from the start.
            foreach (var b in def.beats)
            {
                if (b.called) continue;
                int due = s.startTick + Mathf.RoundToInt(b.day.RandomInRange * GenDate.TicksPerDay);
                if (due < s.endTick - GenDate.TicksPerHour * 12) s.beats.Add(new BeatState { key = b.key, due = due });
            }
            try
            {
                // Its chronicle line goes into the world's history at its place, with its peoples (World/Ledger/History.cs).
                using var began = History.Situation(s, "began");
                string body = worker.Line(def.texts, s) ?? "";
                string text = body;
                // In the people's own ways, when it is about one of Rimfolk's peoples (World/Home/, B1).
                string theirs = worker.Theirs(def.theirs, s);
                if (!theirs.NullOrEmpty()) text += "\n\n" + theirs;
                string extra = worker.StartExtra(s);
                if (!extra.NullOrEmpty()) text += "\n\n" + extra;
                // What it is about, as the letter tells it, for the World events page.
                s.about = text.NullOrEmpty() ? null : text;
                string summary = WorldSituationsPanel.Summary(s);
                if (!summary.NullOrEmpty()) text += "\n\n" + "CC_WS_ForTheColony".Translate(summary, TextUtil.DaysString(s.Duration)).Resolve();
                var letterDef = def.letter ?? (def.bad ? WorldSituationDefOf.Council_WorldNewsBad : WorldSituationDefOf.Council_WorldNews);
                Tell.Letter(NewsKind.World, Importance.Notable, map, label, text, letterDef, worker.StartLook(s));
                CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World,
                    "CC_WS_ChronicleStart".Translate(label, FirstSentence(body)).Resolve(), s.ctx.a));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation letter " + def.defName, e);
            }
            Changed();
            return s;
        }

        private static string FirstSentence(string text)
        {
            if (text.NullOrEmpty()) return "";
            int cut = text.IndexOfAny(new[] { '.', '!', '?' });
            if (cut > 0 && cut < 240) return text.Substring(0, cut + 1);
            return text.Length > 240 ? text.Substring(0, 240) + "..." : text;
        }

        // ---------------- Beats ----------------

        private void Beats(WorldSituation s, int now)
        {
            foreach (var bs in s.beats.Where(b => now >= b.due).ToList())
            {
                var beat = s.def.Beat(bs.key);
                if (beat == null)
                {
                    s.beats.Remove(bs);
                    continue;
                }
                var map = s.ctx.map != null && Find.Maps.Contains(s.ctx.map) ? s.ctx.map : HappeningTracker.HomeMap();
                if (map == null) return;
                s.ctx.map = map;
                bool retry;
                bool can;
                try
                {
                    can = s.Worker.BeatCanHappen(s, beat, map, out retry);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world situation beat " + s.def.defName + "/" + beat.key, e);
                    can = false;
                    retry = false;
                }
                // While a colonist it sent is away: a letter written from the far town comes on their last day there, one that
                // would fall to them waits until they are home (FarErrands).
                if (can)
                {
                    var turn = FarErrands.Turn(s, beat, map, now);
                    if (turn == FarErrandMath.BeatTurn.Drop)
                    {
                        s.beats.Remove(bs);
                        continue;
                    }
                    if (turn == FarErrandMath.BeatTurn.Wait)
                    {
                        bs.due = now + FarErrandMath.WaitTicks;
                        continue;
                    }
                }
                // One question at a time from the world: a beat with a question waits for the last one's answer.
                if (can && !beat.options.NullOrEmpty() && Waiting)
                {
                    can = false;
                    retry = true;
                }
                // Whoever its letter says is at the gate must be able to come (no danger, room for another group): until
                // then it waits, so the letter never speaks of a rider who isn't there (the great caravan's, 15 November 2026).
                if (can && AtGate(beat, s.ctx).Count > 0 && !HappeningWorker_AtGate2.CanCome(map))
                {
                    can = false;
                    retry = true;
                }
                if (!can)
                {
                    if (!Postpone(s, bs, retry, now)) s.beats.Remove(bs);
                    continue;
                }
                s.beats.Remove(bs);
                if (beat.chance < 1f && !Rand.Chance(beat.chance)) continue;
                bool happened = Run(s, beat, map, out bool wait);
                // They couldn't reach the gate after all (no way in from the edge): it waits as above, its letter unsent.
                if (wait)
                {
                    if (Postpone(s, bs, true, now)) s.beats.Add(bs);
                    continue;
                }
                bs.times += happened ? 1 : 0;
                // It comes back, while there's time and it hasn't come too often.
                if (beat.repeatDays.max > 0f && bs.times < beat.maxTimes)
                {
                    int due = now + Mathf.RoundToInt(beat.repeatDays.RandomInRange * GenDate.TicksPerDay);
                    if (due < s.endTick - GenDate.TicksPerHour * 12) s.beats.Add(new BeatState { key = beat.key, due = due, times = bs.times });
                }
            }
        }

        /// <summary>
        /// A beat that can't come yet tries again in six hours, eight times at most and while the event runs (or waits for the
        /// colonist it sent to a far town); false: it doesn't come.
        /// </summary>
        private static bool Postpone(WorldSituation s, BeatState bs, bool retry, int now)
        {
            if (!retry || bs.postponed >= 8 || now + GenDate.TicksPerHour * 6 >= s.endTick && !FarErrands.Out(s)) return false;
            bs.postponed++;
            bs.due = now + GenDate.TicksPerHour * 6;
            return true;
        }

        /// <summary>The beat's effects that bring someone to the gate with its letter and would do it now (the setting on, its people at peace, the colony's era).</summary>
        public static List<VisitEffect_AtGate> AtGate(SituationBeat beat, DilemmaContext ctx) =>
            beat?.effects == null ? new List<VisitEffect_AtGate>() : beat.effects.OfType<VisitEffect_AtGate>().Where(g => g.Brings(ctx)).ToList();

        /// <summary>Brings a beat on now, or after some days (an answer's next step, or the worker's).</summary>
        public void Call(WorldSituation s, string key, float days)
        {
            if (s == null || s.ended || s.def.Beat(key) == null) return;
            s.beats.RemoveAll(b => b.key == key);
            s.beats.Add(new BeatState { key = key, due = Now + Mathf.RoundToInt(Mathf.Max(0f, days) * GenDate.TicksPerDay) });
        }

        /// <summary>
        /// The beat comes: its people cast, its effects (whoever it brings to the gate first), its letter or message. False when
        /// it couldn't come; <paramref name="wait"/>: those its letter says are at the gate couldn't get there, so nothing of it
        /// happened and it tries again later.
        /// </summary>
        private bool Run(WorldSituation s, SituationBeat beat, Map map, out bool wait)
        {
            wait = false;
            var worker = s.Worker;
            var ctx = s.ctx.Copy();
            ctx.map = map;
            try
            {
                if (!worker.CastBeat(s, beat, ctx, map)) return false;
                if (beat.count.max > 0)
                {
                    float n = beat.count.RandomInRange * (beat.wealthScaled ? LivingEvents.WealthFactor(map) : 1f);
                    ctx.count = VarietyUtil.Round(Mathf.Max(1, Mathf.RoundToInt(n)));
                }
                if (!worker.PrepareBeat(s, beat, ctx)) return false;
                // The beat's own person stays the situation's from now on (the doctor asked for is the one remembered), but
                // not over the one it sent to a far town while they are away: its later letters name them.
                if (!FarErrands.Out(s)) s.ctx.a = ctx.a;
                s.ctx.count = ctx.count;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation beat " + s.def.defName + "/" + beat.key, e);
                return false;
            }
            // Its lines are picked now and filled in once its effects are done, so whoever it brings to the gate (the foreman
            // at the gate, {X}) is named in its letter (the player's save, 3 December 2026: ", who poles the biggest raft").
            string titleLine = worker.Pick(beat.titles, s), textLine = worker.Pick(beat.texts, s);
            string label = Worded(titleLine, ctx) ?? s.Label;
            ctx.why = label;
            ctx.cause = "CC_WS_Cause".Translate(s.def.LabelCap).Resolve();
            // What its effects change (goodwill, fortunes), for its step on the World events page.
            moved.Clear();
            recording = true;
            try
            {
                if (beat.effects != null)
                    using (Causes.Push(ctx.cause))
                    using (PlayOuts.Collect())
                    {
                        // Whoever the letter says is at the gate comes first; if they can't get there, nothing of the beat
                        // happens yet (no letter about someone who isn't there).
                        var gates = AtGate(beat, ctx);
                        if (gates.Count > 0)
                        {
                            // The event's own person who walks in at their head ({X} at the gate again) must be free to come.
                            var x = ctx.stranger;
                            if (x != null && !x.Spawned && gates.Any(g => g.withStranger && !(WorldSituationWorker.FreeInWorld(x) && x.Faction == Visitors.PeopleOf(ctx, g.enemy) && !x.Downed)))
                            {
                                wait = true;
                                return false;
                            }
                            foreach (var g in gates) HappeningTracker.Safe(g, ctx);
                            if (VisitorTracker.Instance?.CameWith(ctx) != true)
                            {
                                wait = true;
                                return false;
                            }
                        }
                        // What the beat sets going on the map (PlayOut/) comes first, so it can hold the moods of those taking part.
                        foreach (var e in PlayOuts.Ordered(beat.effects))
                            if (!(e is VisitEffect_AtGate g && gates.Contains(g)))
                                HappeningTracker.Safe(e, ctx);
                    }
            }
            finally
            {
                recording = false;
            }
            string changed = moved.Count > 0 ? TextUtil.JoinAnd(moved.Distinct().ToList()) : null;
            try
            {
                worker.BeatHappened(s, beat, ctx);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation beat " + s.def.defName + "/" + beat.key, e);
            }
            label = Worded(titleLine, ctx) ?? s.Label;
            string text = Worded(textLine, ctx) ?? "";
            var look = Look(ctx);
            if (beat.options.NullOrEmpty())
            {
                if (text.NullOrEmpty()) return true;
                if (beat.message) News.Post(text, look, NewsKind.World, MessageTypeDefOf.NeutralEvent, Importance.Notable);
                else Tell.Letter(NewsKind.World, Importance.Notable, map, label, text, beat.letter ?? WorldSituationDefOf.Council_WorldNews, look);
                s.Step(new SituationStep { beat = beat.key, title = beat.message ? null : label, text = WorldEventsMath.Short(text), moved = changed });
                return true;
            }
            s.Step(new SituationStep { beat = beat.key, title = label, text = WorldEventsMath.Short(text), asked = true, moved = changed });
            int ticks = Mathf.RoundToInt(Mathf.Max(0.1f, beat.answerDays) * GenDate.TicksPerDay);
            var def = beat.options[Mathf.Clamp(beat.defaultOption, 0, beat.options.Count - 1)];
            text += "\n\n" + "CC_Evt_Deadline".Translate(TextUtil.DaysString(ticks), ctx.Format(def.label)).Resolve();
            var letter = (ChoiceLetter_Situation)LetterMaker.MakeLetter(label, text, beat.threat ? WorldSituationDefOf.Council_WorldChoiceThreat : WorldSituationDefOf.Council_WorldChoice, look);
            letter.ctx = ctx;
            letter.beatKey = beat.key;
            letter.StartTimeout(ticks);
            Tell.Ask(letter, map);
            return true;
        }

        /// <summary>A line picked earlier, filled in and given its capitals now; null for none.</summary>
        private static string Worded(string line, SituationContext ctx) => line.NullOrEmpty() ? null : WorldSituationWorker.Sentences(ctx.Format(line));

        private static LookTargets Look(SituationContext ctx)
        {
            var targets = new List<GlobalTargetInfo>();
            foreach (var p in new[] { ctx.stranger, ctx.other, ctx.a })
                if (p != null && p.Spawned) targets.Add(p);
            return targets.Count > 0 ? new LookTargets(targets) : LookTargets.Invalid;
        }

        // ---------------- Answers ----------------

        public void Resolve(ChoiceLetter_Situation letter, int index, bool byDefault)
        {
            if (letter == null || letter.resolved) return;
            letter.resolved = true;
            var ctx = letter.ctx;
            var s = Get(ctx?.situationId ?? -1);
            var beat = s?.def?.Beat(letter.beatKey);
            if (s == null || s.ended || beat == null || beat.options.NullOrEmpty()) return;
            var worker = s.Worker;
            int i = Mathf.Clamp(index, 0, beat.options.Count - 1);
            var o = beat.options[i];
            var comp = CouncilGameComponent.Instance;
            try
            {
                ctx.map = ctx.map != null && Find.Maps.Contains(ctx.map) ? ctx.map : HappeningTracker.HomeMap();
                ctx.cause = "CC_Cause_Event".Translate(s.def.LabelCap, ctx.Format(o.label)).Resolve();
                using var _cause = Causes.Push(ctx.cause);
                // What the answer sets going on the map (PlayOut/: an errand to the gate, a vigil, a work party) comes
                // first, so it can hold the moods of those taking part.
                using var _plays = PlayOuts.Collect();
                bool risk = o.riskChance > 0f && Rand.Chance(worker.RiskChance(s, ctx, o));
                // A colonist sent to a far town brings home how it went: the gamble's words are told then (WorldEffect_Away).
                FarErrands.AnswerRisk = risk;
                // The goods and silver it moves, as the answer's sheet under it in the letter had them, for its step's chips.
                string gave = Gave(ctx, o, risk, byDefault);
                // What the answer changes (goodwill, fortunes), for its step on the World events page.
                moved.Clear();
                recording = true;
                if (!risk || !o.riskReplaces)
                {
                    foreach (var e in PlayOuts.Ordered(o.effects))
                        if (!byDefault || !e.onlyIfChosen) HappeningTracker.Safe(e, ctx);
                    if (o.flags != null) foreach (var f in o.flags) s.Set(f);
                    if (o.clears != null) foreach (var f in o.clears) s.Clear(f);
                    s.help += o.help;
                    // Answering a neighbour's call counts for the one who went (a name: the Good Neighbour).
                    if (o.help > 0 && !byDefault && ctx.a != null && ctx.a.IsColonist) CouncilRecords.Add(ctx.a, CouncilRecords.WorldCallsAnswered);
                    if (!o.deed.NullOrEmpty()) s.deeds.Add(ctx.Format(o.deed));
                    if (!o.next.NullOrEmpty() && !(risk && !o.riskNext.NullOrEmpty())) Call(s, o.next, o.nextDays.RandomInRange);
                    if (!o.end.NullOrEmpty())
                    {
                        s.pendingEnding = o.end;
                        s.pendingTick = Now + Mathf.RoundToInt(o.endDays.RandomInRange * GenDate.TicksPerDay);
                    }
                }
                if (risk)
                {
                    if (o.riskEffects != null)
                        foreach (var e in PlayOuts.Ordered(o.riskEffects))
                            if (!byDefault || !e.onlyIfChosen) HappeningTracker.Safe(e, ctx);
                    if (o.riskFlags != null) foreach (var f in o.riskFlags) s.Set(f);
                    if (!o.riskNext.NullOrEmpty()) Call(s, o.riskNext, o.nextDays.RandomInRange);
                }
                recording = false;
                string changed = moved.Count > 0 ? TextUtil.JoinAnd(moved.Distinct().ToList()) : null;
                // The risk's words when it came true, else the plain ones, picked among their variants by the situation's tags.
                // "visitorGone": the one the letter came with isn't on the map now (an answer's words for going out without them).
                var tags = worker.Tags(s);
                if (!DilemmaEffect_Visit.Here(ctx.stranger, ctx)) tags.Add(VisitorGone);
                string outcome = DilemmaChoices.Outcome(o.outcome, o.outcomes, o.riskOutcome, o.riskOutcomes, risk, tags);
                outcome = worker.Chosen(s, ctx, beat, i, risk, byDefault, outcome);
                if (comp != null) CharacterTracker.For(ctx.map)?.Shift(byDefault ? o.ways?.Scaled(0.5f) : o.ways, "CC_Ways_Why_Event".Translate(s.def.label, ctx.Format(o.label)).Resolve());
                Setbacks.Notify_Answer(ctx, o.ways, byDefault, risk, s.def.label, ctx.Format(o.label));
                string told = WorldSituationWorker.Sentences(ctx.Format(outcome));
                // What the answer set going on the map (still being collected here) tells its outcome when it's over.
                if (!told.NullOrEmpty() && !PlayOuts.TellWhenDone(PlayOuts.Collected(), told, byDefault ? "CC_Evt_NoAnswer".Translate().ToString() : null))
                {
                    if (byDefault) told = "CC_Evt_NoAnswer".Translate() + " " + told;
                    Tell.Message(NewsKind.World, Importance.Notable, ctx.map, told, new LookTargets(new[] { ctx.a, ctx.stranger, ctx.other }.Where(p => p != null && p.Spawned)), MessageTypeDefOf.NeutralEvent);
                }
                // How it went, in the history's answers' log (a line of the chronicle).
                Answers.Record("worldEvent", s.def.LabelCap, ctx.Format(o.label), told, ctx.a, ctx.faction, ctx.map, byDefault, risk, plays: PlayOuts.Collected());
                // And on its card on the World events page: the question, the answer and what it changed.
                s.Step(new SituationStep
                {
                    beat = beat.key, title = letter.Label.Resolve(), answer = ctx.Format(o.label), text = WorldEventsMath.Short(told), byDefault = byDefault, risk = risk,
                    moved = changed, gave = gave
                });
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation answer " + s.def.defName, e);
            }
            finally
            {
                recording = false;
                FarErrands.AnswerRisk = false;
                // The letter's text is written; let go of the people so the save doesn't hold them twice.
                ctx.a = ctx.b = ctx.stranger = ctx.other = null;
                ctx.map = null;
            }
            Changed();
        }

        /// <summary>
        /// The colony's goods and silver an answer moves, one to a line ("-40 silver", "+100 wood"): the sure lines of the
        /// sheet the letter shows under it (DilemmaImpact), of the effects that are applied (the gamble's when it went
        /// wrong, none that only come when chosen if nobody answered). Null for none.
        /// </summary>
        private static string Gave(SituationContext ctx, SituationOption o, bool risk, bool byDefault)
        {
            try
            {
                var effects = new List<DilemmaEffect>();
                if ((!risk || !o.riskReplaces) && o.effects != null) effects.AddRange(o.effects.Where(e => e != null && (!byDefault || !e.onlyIfChosen)));
                if (risk && o.riskEffects != null) effects.AddRange(o.riskEffects.Where(e => e != null && (!byDefault || !e.onlyIfChosen)));
                if (effects.Count == 0) return null;
                var items = new List<string>();
                foreach (var l in DilemmaImpact.Of(ctx, effects))
                {
                    if (l == null || l.kind != ImpactKind.Goods || !l.sum || l.chance < 1f) continue;
                    bool silver = l.topic == HintTopic.Silver;
                    int amount = Mathf.RoundToInt(silver ? l.amount : l.sign * l.amount);
                    items.Add(WorldEventsMath.GaveItem(amount, silver ? ThingDefOf.Silver.label : l.about));
                }
                return WorldEventsMath.JoinItems(items);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation answer's goods " + o?.label, e);
                return null;
            }
        }

        // ---------------- Ending ----------------

        /// <summary>The tag an answer's words are picked by when the one its letter came with isn't on the map (gone on, or never came).</summary>
        public const string VisitorGone = "visitorGone";

        /// <summary>What an ending's effects changed, as they apply (goodwill, prosperity), for its letter: kept only while they apply.</summary>
        private static readonly List<string> moved = new List<string>();

        private static bool recording;

        /// <summary>An ending's effect tells what it changed ("+4 goodwill with Ararcoler League"), for the ending's letter.</summary>
        public static void Moved(string line)
        {
            if (recording && !line.NullOrEmpty() && moved.Count < 8) moved.Add(line);
        }

        /// <summary>Ends a situation with one of its endings (its letter, effects and chronicle), or quietly.</summary>
        public void End(WorldSituation s, string key)
        {
            if (s == null || s.ended) return;
            s.ended = true;
            s.endingKey = key;
            active.Remove(s);
            // Its ending's effects find it still (a flag they require, the colonists it hurt, a loan to pay back).
            closing = s;
            var def = s.def;
            var worker = s.Worker;
            var ending = def?.Ending(key);
            int days = Mathf.Max(1, Mathf.RoundToInt((Now - s.startTick) / (float)GenDate.TicksPerDay));
            var comp = CouncilGameComponent.Instance;
            // How it ended, for its card among the ended ones on the World events page.
            string endTitle = null, endText = null, endMoved = null;
            // The goods and silver it moved, added up: its answers', and the silver it was owed, paid now.
            var gave = new List<string>();
            foreach (var st in s.steps) gave.AddRange(WorldEventsMath.SplitItems(st?.gave));
            if (def != null && worker != null)
            {
                var map = s.ctx.map != null && Find.Maps.Contains(s.ctx.map) ? s.ctx.map : HappeningTracker.HomeMap();
                s.ctx.map = map;
                // Silver the colony is owed (a cart's takings, a share of a strike) comes now, and the letter can say how much.
                int owed = s.Num("owed");
                if (owed > 0 && ending != null) s.ctx.count = owed;
                if (ending != null && map != null)
                {
                    try
                    {
                        // Carried home by their courier (Couriers/), or left where traders leave goods.
                        if (owed > 0)
                        {
                            Couriers.PaySilver(map, IntVec3.Invalid, owed, s.ctx.faction);
                            gave.Add(WorldEventsMath.GaveItem(owed, ThingDefOf.Silver.label));
                        }
                        string cause = "CC_WS_Cause".Translate(def.LabelCap).Resolve();
                        s.ctx.cause = cause;
                        moved.Clear();
                        recording = true;
                        try
                        {
                            using (Causes.Push(cause))
                            using (PlayOuts.Collect())
                            {
                                if (ending.effects != null)
                                    foreach (var e in PlayOuts.Ordered(ending.effects)) HappeningTracker.Safe(e, s.ctx);
                            }
                        }
                        finally
                        {
                            recording = false;
                        }
                        string label = worker.Line(ending.titles, s) ?? s.Label;
                        string text = worker.Line(ending.texts, s) ?? "";
                        string theirs = worker.Theirs(def.theirEnds, s, ending.key);
                        if (!theirs.NullOrEmpty()) text += (text.Length > 0 ? "\n\n" : "") + theirs;
                        string note = worker.EndingNote(s, ending, text);
                        if (!note.NullOrEmpty()) text += (text.Length > 0 ? "\n\n" : "") + note;
                        // What the ending changed, in numbers: the goodwill it gave and the prosperity it moved.
                        if (moved.Count > 0) text += (text.Length > 0 ? "\n\n" : "") + "CC_WS_Moved".Translate(TextUtil.JoinAnd(moved.Distinct().ToList())).Resolve();
                        if (s.deeds.Count > 0) text += "\n\n" + "CC_WS_YourPart".Translate(TextUtil.JoinAnd(s.deeds.Distinct().ToList())).Resolve();
                        var look = new LookTargets(new[] { s.ctx.stranger, s.ctx.other }.Where(p => p != null && p.Spawned));
                        Tell.Letter(NewsKind.World, Importance.Notable, null, label, text, ending.letter ?? WorldSituationDefOf.Council_WorldNews, look);
                        string line = ending.chronicle.NullOrEmpty() ? Flavor.Strip(FirstSentence(text)) : WorldSituationWorker.Sentences(s.ctx.Format(ending.chronicle));
                        endTitle = label;
                        endText = line;
                        if (moved.Count > 0) endMoved = TextUtil.JoinAnd(moved.Distinct().ToList());
                        string part = s.deeds.Count > 0 ? " " + "CC_WS_ChroniclePart".Translate(TextUtil.JoinAnd(s.deeds.Distinct().ToList())).Resolve() : "";
                        using (History.Situation(s, "ended"))
                            comp?.AddChronicle(new ChronicleEntry(ChronicleKind.World, "CC_WS_ChronicleEnd".Translate(s.Label, TextUtil.DaysString(days * GenDate.TicksPerDay), line).Resolve() + part, s.ctx.a));
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("world situation end " + def.defName, e);
                    }
                }
                else
                {
                    // Ended without its letter: the silver still comes, since the colony's goods already went out for it.
                    if (owed > 0 && map != null)
                    {
                        try
                        {
                            Couriers.PaySilver(map, IntVec3.Invalid, owed, s.ctx.faction);
                            gave.Add(WorldEventsMath.GaveItem(owed, ThingDefOf.Silver.label));
                            News.Post("CC_WS_OwedPaid".Translate(owed, s.Label).Resolve(), LookTargets.Invalid, NewsKind.World, MessageTypeDefOf.PositiveEvent, Importance.Notable);
                        }
                        catch (Exception e)
                        {
                            CouncilLog.ErrorOnce("world situation owed " + def.defName, e);
                        }
                    }
                    if (key == Quietly)
                        using (History.Situation(s, "ended"))
                            comp?.AddChronicle(new ChronicleEntry(ChronicleKind.World, "CC_WS_ChronicleQuiet".Translate(s.Label, TextUtil.DaysString(days * GenDate.TicksPerDay)).Resolve(), null));
                }
                try
                {
                    worker.Ended(s, ending);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world situation ended " + def.defName, e);
                }
                // The colony's part, remembered and talked of; or a kind heart minding it stood by (Social/Talk/SharedTimes.cs).
                SharedTimes.SituationEnded(s, ending);
                lastEnded[def.defName] = Now;
                history.Add(new SituationRecord
                {
                    defName = def.defName, label = s.Label, faction = s.ctx.faction, ending = key, help = s.help,
                    helped = ending != null && ending.helped, startTick = s.startTick, endTick = Now,
                    name = s.ctx.name, flags = s.flags.ToList(), place = s.place,
                    deeds = s.deeds.Distinct().ToList(), endTitle = endTitle, endText = endText, moved = endMoved, placeName = s.ctx.placeName,
                    gave = WorldEventsMath.JoinItems(WorldEventsMath.Merge(gave))
                });
                while (history.Count > 40) history.RemoveAt(0);
            }
            // Its questions can't be answered any more.
            foreach (var l in Find.LetterStack.LettersListForReading.OfType<ChoiceLetter_Situation>().Where(l => !l.resolved && l.ctx?.situationId == s.id).ToList())
            {
                l.resolved = true;
                Find.LetterStack.RemoveLetter(l);
            }
            s.ReleaseAll();
            s.ctx.a = s.ctx.b = null;
            s.sufferers.Clear();
            closing = null;
            Changed();
        }

        // ---------------- What they change ----------------

        private static int version;
        private static int cacheVersion = -1;
        private static int cacheHour = -1;
        // Rimfolk's events and the game's own are weighed apart (a Rimfolk event's own weight passes through the game's too).
        private static readonly Dictionary<IncidentDef, float> eventCache = new Dictionary<IncidentDef, float>();
        private static readonly Dictionary<IncidentDef, float> incidentCache = new Dictionary<IncidentDef, float>();
        private static bool anyVanilla;

        /// <summary>Something changed (a situation began or ended, a flag): weights are worked out again.</summary>
        public static void Changed() => version++;

        private static void Refresh()
        {
            int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
            if (cacheVersion == version && cacheHour == hour) return;
            cacheVersion = version;
            cacheHour = hour;
            eventCache.Clear();
            incidentCache.Clear();
            var inst = Instance;
            anyVanilla = inst != null && S != null && S.worldSituations && inst.active.Any(s => !s.ended && s.def != null && s.def.modifiers.Any(m => !m.incident.NullOrEmpty()));
        }

        private static float Factor(IncidentDef def, HappeningExtension ext)
        {
            var inst = Instance;
            if (def == null || inst == null || S == null || !S.worldSituations || inst.active.Count == 0) return 1f;
            Refresh();
            var cache = ext != null ? eventCache : incidentCache;
            if (cache.TryGetValue(def, out float f)) return f;
            f = 1f;
            foreach (var s in inst.active)
            {
                if (s.ended || s.Worker == null) continue;
                try
                {
                    f *= s.Worker.Factor(s, def, ext);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world situation factor " + s.def.defName, e);
                }
            }
            f = Mathf.Clamp(f, 0.05f, 6f);
            cache[def] = f;
            return f;
        }

        /// <summary>How the running world situations change one of Rimfolk's events' odds (1: not at all).</summary>
        public static float EventFactor(IncidentDef def, HappeningExtension ext) => ext == null ? 1f : Factor(def, ext);

        /// <summary>How the running world situations change one of the game's own incidents' odds (1: not at all).</summary>
        public static float IncidentFactor(IncidentDef def)
        {
            if (def == null || Current.Game == null) return 1f;
            Refresh();
            if (!anyVanilla) return 1f;
            return Factor(def, null);
        }

        /// <summary>The strength of a people's raids while a situation (a warlord's rise) lasts.</summary>
        public static float RaidPointsFactor(Faction f)
        {
            var inst = Instance;
            if (f == null || inst == null || S == null || !S.worldSituations) return 1f;
            float factor = 1f;
            foreach (var s in inst.active)
                if (!s.ended && s.Worker != null)
                    factor *= s.Worker.RaidPointsFactor(s, f);
            return Mathf.Clamp(factor, 0.5f, 2f);
        }

        /// <summary>A people whose raids come more often while a situation lasts (or null).</summary>
        public static Faction RaidFaction()
        {
            var inst = Instance;
            if (inst == null || S == null || !S.worldSituations) return null;
            foreach (var s in inst.active)
            {
                if (s.ended || s.Worker == null) continue;
                var f = s.Worker.RaidFaction(s);
                if (f != null) return f;
            }
            return null;
        }

        // ---------------- Saving ----------------

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref active, "active", LookMode.Deep);
            Scribe_Collections.Look(ref history, "history", LookMode.Deep);
            Scribe_Collections.Look(ref lastEnded, "lastEnded", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref nextTick, "nextTick", -1);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (active == null) active = new List<WorldSituation>();
                // A situation whose mod part is gone can't go on.
                active.RemoveAll(s => s == null || s.def == null || s.ended);
                if (history == null) history = new List<SituationRecord>();
                history.RemoveAll(r => r == null);
                if (lastEnded == null) lastEnded = new Dictionary<string, int>();
                Changed();
            }
        }
    }

    [DefOf]
    public static class WorldSituationDefOf
    {
        public static LetterDef Council_WorldNews;
        public static LetterDef Council_WorldNewsBad;
        public static LetterDef Council_WorldChoice;
        public static LetterDef Council_WorldChoiceThreat;

        static WorldSituationDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(WorldSituationDefOf));
        }
    }
}
