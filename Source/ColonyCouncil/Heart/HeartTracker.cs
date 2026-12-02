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
    /// The heart of each colonist (strain, feelings, the heart's needs), in a game component of its own so it keeps its
    /// own save data. Each colonist is looked at once an hour, a tenth of the colony at a time. Nothing runs per tick
    /// beyond a modulo check, and nothing here changes vanilla mood: the layer reaches the game only through its own
    /// situational thought, a stat part, the episode mental state and Rimfolk's own systems.
    /// </summary>
    public class HeartTracker : GameComponent
    {
        private Dictionary<Pawn, PawnHeart> hearts = new Dictionary<Pawn, PawnHeart>();
        private List<Pawn> tmpPawns;
        private List<PawnHeart> tmpHearts;
        /// <summary>The last episode anywhere in the colony (one per two days at most).</summary>
        public int lastColonyEpisodeTick = -999999;
        /// <summary>The last release of the heart's good side anywhere in the colony (one a day at most; Heart/GoodRelease.cs).</summary>
        public int lastColonyReleaseTick = -999999;
        /// <summary>The last bad afternoon anywhere in the colony (one in two days at most; Heart/HeartTimeOff.cs).</summary>
        public int lastColonyBadDayTick = -999999;

        private static HeartTracker cached;
        private static Game cachedGame;

        /// <summary>Ten slices an hour, every 250 ticks (Sched.SliceTurn): each colonist is in one of them (by ID), so the colony is spread over the hour.</summary>
        private const int Slices = 10;

        public static HeartTracker Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<HeartTracker>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public HeartTracker(Game game)
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
            HeartMapContext.Clear();
            HeartView.Reset();
            HeartMeter.Reset();
            HeartLogic.ResetSession();
            Heart.ResetCaches();
            Feelings.Reset();
            peekPending = true;
        }

        /// <summary>After a load, feelings and needs (not saved) are worked out once, without touching strain.</summary>
        [Unsaved] private bool peekPending;

        /// <summary>The colonist's heart, or null when they have none (not one of the colony's people, a baby).</summary>
        public PawnHeart For(Pawn p, bool create = false)
        {
            if (p == null) return null;
            if (hearts.TryGetValue(p, out var h)) return h;
            if (!create || !Heart.Eligible(p)) return null;
            h = new PawnHeart();
            h.EnsureLists();
            hearts[p] = h;
            return h;
        }

        public IEnumerable<KeyValuePair<Pawn, PawnHeart>> All => hearts;

        public override void ExposeData()
        {
            base.ExposeData();
            // A clean-up that fails must never stop the game from saving.
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                try
                {
                    Prune(true);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("heart clean-up before saving", e);
                }
            }
            // Someone the save no longer has (a pawn from a removed mod) loads as a null key: dropped quietly below.
            Scribe_Collections.Look(ref hearts, "hearts", LookMode.Reference, LookMode.Deep, ref tmpPawns, ref tmpHearts, false);
            Scribe_Values.Look(ref lastColonyEpisodeTick, "lastColonyEpisodeTick", -999999);
            Scribe_Values.Look(ref lastColonyReleaseTick, "lastColonyReleaseTick", -999999);
            Scribe_Values.Look(ref lastColonyBadDayTick, "lastColonyBadDayTick", -999999);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (hearts == null) hearts = new Dictionary<Pawn, PawnHeart>();
                hearts.RemoveAll(kv => kv.Key == null || kv.Value == null);
                foreach (var h in hearts.Values) h.EnsureLists();
            }
        }

        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (peekPending && Heart.On)
            {
                peekPending = false;
                foreach (var kv in hearts)
                {
                    if (kv.Value.evaluated || !Heart.Eligible(kv.Key)) continue;
                    try
                    {
                        HeartLogic.Peek(kv.Key, kv.Value, HeartMapContext.For(kv.Key.MapHeld, now), now);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("heart after loading", e);
                    }
                }
            }
            int slice = Sched.SliceTurn(now, GenDate.TicksPerHour, Slices, Sched.RareHeart);
            if (slice < 0) return;
            // Time off under way (a day off, a bad afternoon): over when its hours are up, cut short when danger comes, put back
            // quietly with the heart switched off. Every slice, so nobody sits out a raid for long; a plain loop over the hearts.
            try
            {
                HeartTimeOff.Check(this, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("heart time off", e);
            }
            if (!Heart.On) return;
            using var clock = PassClock.Time(Pass.RareHeart);
            try
            {
                Slice(slice, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("heart", e);
            }

            // Once an hour: forget the dead and those who left.
            if (slice == 0)
            {
                try
                {
                    Prune();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("heart clean-up", e);
                }
            }
        }

        private readonly List<Pawn> sliceTmp = new List<Pawn>();
        private static readonly int PawnErrorKey = "ColonyCouncilheart of a colonist".GetHashCode();

        private void Slice(int slice, int now)
        {
            sliceTmp.Clear();
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToList())
                if (p != null && p.thingIDNumber % Slices == slice) sliceTmp.Add(p);
            foreach (var p in sliceTmp)
            {
                if (!Heart.Eligible(p)) continue;
                var h = For(p, true);
                if (h == null) continue;
                try
                {
                    HeartLogic.Evaluate(p, h, HeartMapContext.For(p.MapHeld, now), now);
                }
                catch (Exception e)
                {
                    // Logged once for the whole colony: the same fault would otherwise come up once per colonist.
                    Log.ErrorOnce("[Rimfolk] heart of " + p.LabelShort + ": " + e, PawnErrorKey);
                }
            }
            sliceTmp.Clear();
        }

        /// <summary>
        /// Drops the hearts of the dead, the destroyed and those no longer the colony's (kidnapped, gone, banished). A
        /// colonist away on a caravan or at an outpost keeps theirs.
        /// </summary>
        public void Prune(bool saving = false)
        {
            if (hearts.Count == 0) return;
            List<Pawn> gone = null;
            foreach (var kv in hearts)
            {
                var p = kv.Key;
                bool keep = p != null && !p.Dead && !p.Destroyed && !p.Discarded && p.Faction == Faction.OfPlayer && !p.IsPrisoner && Heart.Eligible(p, false);
                if (keep) continue;
                // Time off under way is put back first, on the hour rather than while the game saves (their timetable is the pawn's).
                if (saving && kv.Value != null && kv.Value.AnyOff) continue;
                (gone ??= new List<Pawn>()).Add(p);
            }
            if (gone == null) return;
            foreach (var p in gone) Forget(p);
        }

        /// <summary>
        /// Forgets one colonist at once (they died, left, or were arrested). A day off or a bad afternoon under way ends quietly
        /// first, so the hours it gave to recreation go back to what they were: an arrested colonist let out again, or one who
        /// came back, kept them as recreation for good.
        /// </summary>
        public void Forget(Pawn p)
        {
            if (p == null) return;
            if (hearts.TryGetValue(p, out var h) && h != null && h.AnyOff)
            {
                try
                {
                    HeartTimeOff.End(p, h, Find.TickManager?.TicksGame ?? 0, false, null, true);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("heart time off at a farewell", e);
                }
            }
            hearts.Remove(p);
        }
    }

    /// <summary>
    /// What the heart needs to know about a map, worked out at most once an hour (the threat flag every few minutes of
    /// game time): danger, food and medicine, what's coming, visitors, how long the colony has been there.
    /// </summary>
    public class HeartMapContext
    {
        public Map map;
        public int tick = -999999;
        public int threatTick = -999999;
        public bool threat;
        public int ticksSinceBigThreat = 999999;
        public float foodDays = 999f;
        public int medicine;
        public int colonists;
        public float defense = 1f;
        public Season season;
        public int filth;
        public bool visitors;
        public bool comet;
        public int newcomers;
        public int colonyDays;
        public bool home;
        /// <summary>What the colony knows is coming, each with how much dread it carries.</summary>
        public readonly List<(string cause, float amount)> dread = new List<(string, float)>();
        /// <summary>
        /// The colony's people badly ill here (a sickness that can kill, a third of the way or more), with how far along and
        /// what it is: a sickness in the house weighs on those close to them (Heart/HeartFelt.cs). Worked out hourly.
        /// </summary>
        public readonly List<(Pawn pawn, float share, string illness)> sick = new List<(Pawn, float, string)>();
        /// <summary>While there is danger, how many of the colony's people here are down (a fight going badly).</summary>
        public int downed;

        private static readonly Dictionary<Map, HeartMapContext> cache = new Dictionary<Map, HeartMapContext>();
        private static readonly HeartMapContext none = new HeartMapContext();

        public static void Clear() => cache.Clear();

        /// <summary>The context for a map (a colonist on no map, in a caravan, gets an empty one).</summary>
        public static HeartMapContext For(Map map, int now)
        {
            if (map == null) return none;
            if (!cache.TryGetValue(map, out var c))
            {
                if (cache.Count > 8) cache.Clear();
                c = new HeartMapContext { map = map };
                cache[map] = c;
            }
            if (now - c.threatTick >= 250 || now < c.threatTick)
            {
                c.threatTick = now;
                // The map's shared facts (Lean/MapFacts): worked out once per 250 ticks for every pass that asks.
                c.threat = MapFacts.Of(map).Threat;
                c.downed = c.threat ? Downed(map) : 0;
            }
            if (now - c.tick >= GenDate.TicksPerHour || now < c.tick) c.Refresh(now);
            return c;
        }

        private void Refresh(int now)
        {
            tick = now;
            home = map.IsPlayerHome;
            int last = map.storyState?.LastThreatBigTick ?? -1;
            ticksSinceBigThreat = last > 0 ? now - last : 999999;
            var facts = MapFacts.Of(map);
            colonists = facts.Colonists;
            season = GenLocalDate.Season(map);
            foodDays = facts.FoodDays;
            medicine = facts.Medicine;
            filth = home ? SafeInt(() => WishWorker_Tidy.Filth(map)) : 0;
            defense = home ? SafeFloat(() => DefenseUtil.Assess(map).ratio, 1f) : 1f;
            comet = CouncilDefOf.Council_Comet != null && (map.gameConditionManager?.ConditionIsActive(CouncilDefOf.Council_Comet) ?? false);
            visitors = false;
            foreach (var p in map.mapPawns.AllHumanlikeSpawned)
            {
                if (p.Faction == null || p.Faction == Faction.OfPlayer || p.HostileTo(Faction.OfPlayer) || p.IsPrisoner) continue;
                visitors = true;
                break;
            }
            newcomers = 0;
            foreach (var p in map.mapPawns.FreeColonistsSpawned)
            {
                int asColonist = p.records?.GetAsInt(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 999999;
                if (asColonist < GenDate.TicksPerDay * 3) newcomers++;
            }
            colonyDays = Find.TickManager.TicksGame / GenDate.TicksPerDay;
            sick.Clear();
            foreach (var p in map.mapPawns.FreeColonistsSpawned)
            {
                float share = HeartFelt.SickShare(p, out string illness);
                if (share >= HeartFeltMath.SickCloseFrom) sick.Add((p, share, illness));
            }
            try
            {
                Dread(now);
            }
            catch (Exception e)
            {
                dread.Clear();
                CouncilLog.ErrorOnce("heart dread", e);
            }
        }

        /// <summary>What's coming, as the colony knows it: promised fights, debts, bad times in the region, a lean winter.</summary>
        private void Dread(int now)
        {
            dread.Clear();
            if (!home) return;
            var comp = CouncilGameComponent.Instance;
            var t = comp?.happenings;
            if (t != null)
            {
                // A fight promised by a people since at peace with the colony, or gone, never comes (HappeningTracker drops it when due):
                // no dread of it meanwhile.
                int fights = t.raids.Count(r => r != null && r.faction != null && !r.faction.defeated && r.faction.HostileTo(Faction.OfPlayer)
                                                && (r.map == null || r.map == map) && r.tick - now < GenDate.TicksPerDay * 15);
                if (fights > 0) dread.Add(("CC_Heart_Cause_FightComing".Translate(), Mathf.Min(8f, 4f * fights)));
                if (Debts.AnyOwed(t)) dread.Add(("CC_Heart_Cause_Debt".Translate(), 3f));
            }
            var world = WorldSituations.Instance;
            if (world != null)
            {
                int bad = 0;
                bool war = false;
                foreach (var s in world.Running)
                {
                    if (s?.def == null) continue;
                    if (s.def.battle) war = true;
                    else if (s.def.bad) bad++;
                }
                if (war) dread.Add(("CC_Heart_Cause_Warband".Translate(), 3f));
                if (bad > 0) dread.Add(("CC_Heart_Cause_BadTimes".Translate(), Mathf.Min(4f, 2f * bad)));
            }
            if (foodDays < 5f) dread.Add(("CC_Heart_Cause_FoodLow".Translate(), 4f));
            else if ((season == Season.Fall || season == Season.Winter || season == Season.PermanentWinter) && foodDays < 20f)
                dread.Add(("CC_Heart_Cause_WinterFood".Translate(), 3f));
            if (colonists >= 2 && medicine < colonists / 2) dread.Add(("CC_Heart_Cause_FewMedicine".Translate(), 2f));
            if (colonyDays > 10 && defense < 0.5f) dread.Add(("CC_Heart_Cause_WeakDefenses".Translate(), 2f));
        }

        private static int Downed(Map map)
        {
            int n = 0;
            foreach (var p in map.mapPawns.FreeColonistsSpawned)
                if (p.Downed) n++;
            return n;
        }

        private static float SafeFloat(Func<float> f, float fallback)
        {
            try
            {
                return f();
            }
            catch
            {
                return fallback;
            }
        }

        private static int SafeInt(Func<int> f)
        {
            try
            {
                return f();
            }
            catch
            {
                return 0;
            }
        }
    }
}
