using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// What the living land's ties keep (docs/design/living-land-ties.md), saved with the game as short lines (TiesMath.Pack),
    /// each list capped: the colony's readings of hard seasons as a god's temper (TiesMath.MaxReadings), the fields counted
    /// for a rest (MaxFields), the rites' and offerings' answers waiting for their dawn (MaxAnswers), the keeper's readings a
    /// season leaned on (MaxTemper), the newcomer kinds asked about (MaxKinds), the old trees kept (MaxKept), the land's
    /// trends asked about (MaxTrends), the neighbours drawing water (MaxDrawn) and the season each home was last seen in
    /// (MaxSeen). Its hour runs on its own 250-tick slot (Sched.RareTies), once an hour. Models in Tools/save_estimate.py.
    /// </summary>
    public class TiesBook : GameComponent
    {
        public List<string> seasons = new List<string>();
        public List<string> fields = new List<string>();
        public List<string> answers = new List<string>();
        public List<string> temper = new List<string>();
        public List<string> kinds = new List<string>();
        public List<string> kept = new List<string>();
        public List<string> trends = new List<string>();
        public List<string> drawn = new List<string>();
        public List<string> seen = new List<string>();

        public TiesBook(Game game)
        {
        }

        private static TiesBook cached;
        private static Game cachedGame;

        public static TiesBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<TiesBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref seasons, "seasons", LookMode.Value);
            Scribe_Collections.Look(ref fields, "fields", LookMode.Value);
            Scribe_Collections.Look(ref answers, "answers", LookMode.Value);
            Scribe_Collections.Look(ref temper, "temper", LookMode.Value);
            Scribe_Collections.Look(ref kinds, "kinds", LookMode.Value);
            Scribe_Collections.Look(ref kept, "kept", LookMode.Value);
            Scribe_Collections.Look(ref trends, "trends", LookMode.Value);
            Scribe_Collections.Look(ref drawn, "drawn", LookMode.Value);
            Scribe_Collections.Look(ref seen, "seen", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                seasons ??= new List<string>();
                fields ??= new List<string>();
                answers ??= new List<string>();
                temper ??= new List<string>();
                kinds ??= new List<string>();
                kept ??= new List<string>();
                trends ??= new List<string>();
                drawn ??= new List<string>();
                seen ??= new List<string>();
            }
        }

        /// <summary>Its slot on the 250-tick cycle, the first of each hour: the ties' hour (TiesSeasons.Hourly).</summary>
        public override void GameComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (!Sched.Every(tick, Sched.RareTicks, Sched.RareTies) || Sched.Mod(tick, Sched.HourTicks) >= Sched.RareTicks) return;
            using var clock = PassClock.Time(Pass.RareTies);
            TiesSeasons.Hourly(this, tick);
        }

        // ================= The readings of hard seasons =================

        public List<TiesSeasonRec> Readings() => seasons.Select(TiesMath.UnpackSeason).Where(r => r != null).ToList();

        public void SaveReadings(List<TiesSeasonRec> list)
        {
            seasons = list.Where(r => r != null).Select(TiesMath.Pack).ToList();
            TiesMath.Cap(seasons, TiesMath.MaxReadings);
        }

        public void AddReading(TiesSeasonRec r)
        {
            if (r == null) return;
            seasons.Add(TiesMath.Pack(r));
            TiesMath.Cap(seasons, TiesMath.MaxReadings);
        }

        // ================= Fields =================

        public List<TiesFieldRec> Fields() => fields.Select(TiesMath.UnpackField).Where(r => r != null).ToList();

        public void SaveFields(List<TiesFieldRec> list)
        {
            fields = list.Where(r => r != null).Select(TiesMath.Pack).ToList();
            TiesMath.Cap(fields, TiesMath.MaxFields);
        }

        // ================= Rites waiting for their dawn =================

        public List<TiesAnswerRec> Answers() => answers.Select(TiesMath.UnpackAnswer).Where(r => r != null).ToList();

        public void SaveAnswers(List<TiesAnswerRec> list)
        {
            answers = list.Where(r => r != null).Select(TiesMath.Pack).ToList();
            TiesMath.Cap(answers, TiesMath.MaxAnswers);
        }

        // ================= Pairs: a home and a value =================

        public static bool Has(List<string> list, int home, string value) => list != null && list.Contains(TiesMath.Pair(home, value));

        public static void Add(List<string> list, int home, string value, int max)
        {
            if (list == null || value.NullOrEmpty()) return;
            string line = TiesMath.Pair(home, value);
            list.Remove(line);
            list.Add(line);
            TiesMath.Cap(list, max);
        }

        /// <summary>The value kept for a home (the last one), or null.</summary>
        public static string Of(List<string> list, int home)
        {
            if (list == null) return null;
            for (int i = list.Count - 1; i >= 0; i--)
                if (TiesMath.PairOf(list[i], out int h, out string v) && h == home) return v;
            return null;
        }

        public static void Remove(List<string> list, int home)
        {
            list?.RemoveAll(s => TiesMath.PairOf(s, out int h, out _) && h == home);
        }
    }
}
