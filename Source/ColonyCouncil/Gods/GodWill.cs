using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How much a god wants to involve itself at a home now, read off the game (GodWillMath has the rule; docs/review-gods-pace.md
    /// the sources it steers): the world's call (its stirs, deeds in its domain, what the colony did that moved it, a quarrel
    /// it is in), interest and belief on the map (its believers and those who dread it, its places, offerings and prayers to
    /// it lately, the colony knowing of it, the colony's faith holding it) and its temper (its standing with the colony, glad
    /// or angry alike). Every one of the gods' own doings takes its chance through <see cref="Chance"/> (or picks its god by
    /// <see cref="Weight"/>); a new one needs that one call. Hidden state, like favour and nearness: never shown or told.
    /// Worked out at most once an hour for each god at each home.
    /// </summary>
    public static class GodWill
    {
        private static readonly Dictionary<(int god, int home), (int at, float will)> cache = new Dictionary<(int, int), (int, float)>();

        /// <summary>The dev tools' will for a god (until the game is left), or none.</summary>
        private static readonly Dictionary<int, float> forced = new Dictionary<int, float>();

        private static Game game;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static void Fresh()
        {
            if (Current.Game == game) return;
            game = Current.Game;
            cache.Clear();
            forced.Clear();
        }

        /// <summary>
        /// How much a god wants to involve itself at a home now (GodWillMath.Base to GodWillMath.Most): 1 for no god (what is no
        /// one god's keeps its own chance), or with the gods off.
        /// </summary>
        public static float Of(God g, Map map)
        {
            if (g == null || !Gods.On) return 1f;
            Fresh();
            if (forced.TryGetValue(g.id, out float f)) return f;
            var home = map != null && Homes.IsHome(map) ? map : Homes.Seat;
            if (home == null) return 1f;
            int key = Gods.HomeKey(home);
            int now = Now;
            if (cache.TryGetValue((g.id, key), out var c) && now - c.at >= 0 && now - c.at < GenDate.TicksPerHour) return c.will;
            float will = 1f;
            try
            {
                will = GodWillMath.Will(Call(g, home, key, now), Interest(g, home, key, now), GodWillMath.Temper(Gods.FavourValue(g, home)));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: how much a god wants to act", e);
            }
            cache[(g.id, key)] = (now, will);
            return will;
        }

        /// <summary>A doing's chance with its god's will on it: the one call each of the gods' own doings makes (unchanged for no god).</summary>
        public static float Chance(God g, Map map, float chance) => g == null ? chance : GodWillMath.Chance(chance, Of(g, map));

        /// <summary>The roll of a doing's chance with its god's will on it.</summary>
        public static bool Roll(God g, Map map, float chance) => Rand.Chance(Chance(g, map, chance));

        /// <summary>A god's weight when a doing picks one god among several, times its will.</summary>
        public static float Weight(God g, Map map, float weight) => g == null ? weight : GodWillMath.Weight(weight, Of(g, map));

        /// <summary>
        /// The will of the one among <paramref name="gods"/> who wants it most, for a doing that rolls before it picks its god
        /// (a coming, a quarrel): 1 when there is none (nothing comes then anyway).
        /// </summary>
        public static float Most(IEnumerable<God> gods, Map map)
        {
            float most = -1f;
            if (gods != null)
                foreach (var g in gods)
                    if (g != null)
                        most = Math.Max(most, Of(g, map));
            return most < 0f ? 1f : most;
        }

        // ================= A doing's place in its god's intention (Gods/GodIntentions.cs) =================
        // The gods' doings take their chance here with what they are in a god's arc: a sign, an act, a herald (an act with its
        // own omens), a moment between the colony's people, or a step that follows another doing (the bare will above); and
        // the intentions they can serve (GodIntentionsMath.Of has every own happening's).

        /// <summary>A god's will for a doing of this kind, with its intention on it (GodIntentions.Scale).</summary>
        public static float Of(God g, Map map, GodBeat beat, GodIntent fits) => g == null || !Gods.On ? 1f : GodIntentions.Scale(g, map, beat, fits, Of(g, map));

        /// <summary>The same for one of the gods' own happenings.</summary>
        public static float Of(God g, Map map, OwnHappening h)
        {
            var (beat, fits) = GodIntentionsMath.Of(h);
            return Of(g, map, beat, fits);
        }

        /// <summary>
        /// A doing's chance with its god's will and intention on it. An act asked with a chance has its reason on the land: the
        /// god's eye falls on it (GodIntentions.Ready), so it may take up the intention that act serves.
        /// </summary>
        public static float Chance(God g, Map map, float chance, GodBeat beat, GodIntent fits)
        {
            if (g == null) return chance;
            if (chance > 0f && (beat == GodBeat.Act || beat == GodBeat.Herald)) GodIntentions.Ready(g, map, fits, GodPaceMath.Trigger.Ordinary);
            return GodWillMath.Chance(chance, Of(g, map, beat, fits));
        }

        public static float Chance(God g, Map map, float chance, OwnHappening h)
        {
            var (beat, fits) = GodIntentionsMath.Of(h);
            return Chance(g, map, chance, beat, fits);
        }

        public static bool Roll(God g, Map map, float chance, GodBeat beat, GodIntent fits) => Rand.Chance(Chance(g, map, chance, beat, fits));

        public static bool Roll(God g, Map map, float chance, OwnHappening h) => Rand.Chance(Chance(g, map, chance, h));

        /// <summary>A god's weight when a doing picks one god among several, times its will and intention.</summary>
        public static float Weight(God g, Map map, float weight, GodBeat beat, GodIntent fits) => g == null ? weight : GodWillMath.Weight(weight, Of(g, map, beat, fits));

        /// <summary>The will of the one among <paramref name="gods"/> who wants a doing of this kind most, with their intentions on it.</summary>
        public static float Most(IEnumerable<God> gods, Map map, GodBeat beat, GodIntent fits)
        {
            float most = -1f;
            if (gods != null)
                foreach (var g in gods)
                    if (g != null)
                        most = Math.Max(most, Of(g, map, beat, fits));
            return most < 0f ? 1f : most;
        }

        /// <summary>
        /// The weight of one of the colony when a god's doing picks whom it is about: more for one who holds it or dreads it
        /// (GodWillMath.Lean), and more for the one its intention is meant for (GodIntentions.Lean).
        /// </summary>
        public static float Lean(God g, Pawn p)
        {
            if (g == null || p == null) return 1f;
            var h = PawnGods.Of(p, false)?.Of(g.id);
            return (h == null ? 1f : GodWillMath.Lean(h.hold, h.dread)) * GodIntentions.Lean(g, p);
        }

        // ================= The world's call =================

        private static float Call(God g, Map home, int key, int now)
        {
            float stir = GodNear.Situation(g, home);
            int deeds = 0, second = 0, acts = 0;
            var book = GodBook.Instance;
            if (book?.deeds != null)
                foreach (var d in book.deeds)
                {
                    if (d == null || d.home != key || now - d.tick > GodWillMath.DeedDays * GenDate.TicksPerDay) continue;
                    if (d.domain == g.domain) deeds++;
                    else if (d.domain == g.second) second++;
                }
            if (book?.acts != null)
                foreach (var a in book.acts)
                    if (a != null && a.god == g.id && a.home == key && a.kind == GodActKind.Favour && Math.Abs(a.favour) >= GodWillMath.ActFrom
                        && now - a.tick <= GodWillMath.ActDays * GenDate.TicksPerDay)
                        acts++;
            var world = GodWorld.Book;
            bool quarrel = world != null && world.Of("quarrel").Any(d => d != null && (d.god == g.id || d.other == g.id));
            return GodWillMath.Call(stir, deeds, second, acts, quarrel);
        }

        // ================= Interest and belief on the map =================

        private static float Interest(God g, Map home, int key, int now)
        {
            float believers = 0f;
            foreach (var p in home.mapPawns.FreeColonistsSpawned)
            {
                var h = PawnGods.Of(p, false)?.Of(g.id);
                if (h != null) believers += GodWillMath.Believer(h.hold, h.dread);
            }
            int offerings = 0, prayers = 0;
            var worship = WorshipBook.Instance;
            int lately = GodWillMath.WorshipDays * GenDate.TicksPerDay;
            if (worship?.offerings != null)
                foreach (var o in worship.offerings)
                    if (o != null && o.god == g.id && o.home == key && now - o.chosen <= lately)
                        offerings++;
            if (worship?.prayers != null)
                foreach (var r in worship.prayers)
                    if (r != null && r.god == g.id && r.home == key && r.said && now - r.tick <= lately)
                        prayers++;
            int places = Shrines.Of(home, g).Count;
            return GodWillMath.Interest(believers, places, offerings, prayers, Gods.Known(g), Gods.ColonyGods(home).Contains(g));
        }

        // ================= The dev tools =================

        /// <summary>Dev: a god's will at <paramref name="will"/> (below 0: as the game reads it again), until the game is left.</summary>
        public static void Force(God g, float will)
        {
            if (g == null) return;
            Fresh();
            if (will < 0f) forced.Remove(g.id);
            else forced[g.id] = Math.Min(GodWillMath.Most, will);
            cache.Clear();
        }

        /// <summary>Dev: each god's will at a home, and from what, for the log.</summary>
        public static string Report(Map map)
        {
            var home = map != null && Homes.IsHome(map) ? map : Homes.Seat;
            if (home == null) return "";
            int key = Gods.HomeKey(home);
            int now = Now;
            var lines = new List<string>();
            foreach (var g in Gods.All.Where(x => x != null).OrderByDescending(x => Of(x, home)))
                lines.Add("  " + g.name + ": will " + Of(g, home).ToString("0.00") + (forced.ContainsKey(g.id) ? " (dev)" : "") + " = call " + Call(g, home, key, now).ToString("0.00")
                          + ", interest " + Interest(g, home, key, now).ToString("0.00") + ", temper " + GodWillMath.Temper(Gods.FavourValue(g, home)).ToString("0.00"));
            return string.Join("\n", lines);
        }
    }
}
