using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The colony's name for its work with each people (docs/hired-work.md, "The colony's people for hire"): a score kept by
    /// people and kind of work (ServiceBook.names), raised by good work done for them, lowered by poor work and more by an
    /// early call-back, a little for each of their camp's hurt the colony's doctor tended (Camps/CampDoctor.cs); fading a
    /// point a month. A people knows its own and a share of what others say (LendMath.Known). It makes them ask for that
    /// work more or less often and answer the colony's offers of it more or less readily. Never shown as a number: in words
    /// on their people's page (UI/Region/PeoplePage.cs), on the board and in the work's last letter.
    /// </summary>
    public static class LendNames
    {
        private static ServiceBook Book => ServiceBook.Instance;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        public static WorkName Of(Faction f, LendWork k, bool make)
        {
            var b = Book;
            if (b == null || f == null) return null;
            foreach (var n in b.names)
                if (n != null && n.people == f && n.kind == k)
                    return n;
            if (!make) return null;
            var made = new WorkName { people = f, kind = k };
            b.names.Add(made);
            return made;
        }

        /// <summary>What a people says of the colony's work of this kind from their own dealings.</summary>
        public static float Own(Faction f, LendWork k) => Of(f, k, false)?.score ?? 0f;

        /// <summary>What other peoples say of it, on average, for the share a people hears.</summary>
        public static float Others(Faction f, LendWork k)
        {
            var b = Book;
            if (b == null) return 0f;
            float sum = 0f;
            int n = 0;
            foreach (var w in b.names)
            {
                if (w == null || w.people == null || w.people == f || w.kind != k) continue;
                sum += w.score;
                n++;
            }
            return n == 0 ? 0f : sum / n;
        }

        /// <summary>The name a people knows: their own and a share of what they hear.</summary>
        public static float Known(Faction f, LendWork k) => LendMath.Known(Own(f, k), Others(f, k));

        /// <summary>All the colony's names together, for how often anyone asks.</summary>
        public static float Sum()
        {
            var b = Book;
            if (b == null) return 0f;
            float sum = 0f;
            foreach (var n in b.names)
                if (n != null)
                    sum += n.score;
            return sum;
        }

        /// <summary>A piece of work is over: the people's name for it moved by how it went, or by a broken word.</summary>
        public static void Note(Faction f, LendWork k, int outcome, bool broken)
        {
            var n = Of(f, k, true);
            if (n == null) return;
            n.score = LendMath.NameAfter(n.score, outcome, broken);
            n.jobs++;
            n.last = Now;
        }

        /// <summary>
        /// The colony's doctor tended one of a camp's hurt and was paid (Camps/CampDoctor.cs): a little toward the colony's
        /// name for doctors with their people, and one more in the doctor's record.
        /// </summary>
        public static void Tended(Pawn doctor, Faction f, int paid)
        {
            try
            {
                if (f != null && !f.IsPlayer && paid > 0)
                {
                    var n = Of(f, LendWork.Doctor, true);
                    if (n != null)
                    {
                        n.score = LendMath.Clamp(n.score + LendMath.TendCounts, LendMath.NameLow, LendMath.NameHigh);
                        n.last = Now;
                    }
                }
                CouncilRecords.Add(doctor, "Rimfolk_CampersTended");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: a camp's hurt tended", e);
            }
        }

        /// <summary>Once a day: every name fades a day's worth; those faded to nothing and long unused are let go, and the faintest past the most kept.</summary>
        public static void Daily(ServiceBook b, int now)
        {
            if (b?.names == null || b.names.Count == 0) return;
            foreach (var n in b.names)
                if (n != null)
                    n.score = LendMath.Decay(n.score, 1f);
            b.names.RemoveAll(n => n == null || n.people == null || n.people.defeated || Mathf.Abs(n.score) < 0.01f && (n.last < 0 || now - n.last > 60 * LendMath.DayTicks));
            if (b.names.Count > LendMath.MaxNames)
            {
                var faint = b.names.OrderBy(n => Mathf.Abs(n.score)).Take(b.names.Count - LendMath.MaxNames).ToList();
                foreach (var n in faint) b.names.Remove(n);
            }
        }

        /// <summary>A band's key word: -2 Poor, -1 Uneven, 1 Good, 2 Fine.</summary>
        public static string BandKey(int band) => band <= -2 ? "Poor" : band == -1 ? "Uneven" : band >= 2 ? "Fine" : "Good";

        public static Color BandColor(int band) => band <= -2 ? UiKit.Danger : band == -1 ? UiKit.Soon : band >= 2 ? UiKit.Gold : UiKit.Good;

        /// <summary>The name of the colony's work of this kind as a people knows it, in a word for a pill ("well spoken of"), or null when it has none.</summary>
        public static string Word(Faction f, LendWork k, out Color color)
        {
            int band = LendMath.Band(Known(f, k));
            color = BandColor(band);
            return band == 0 ? null : Lend.W("CC_Lend_NameWord_" + BandKey(band));
        }

        /// <summary>
        /// What a people says of the colony's work, the strongest first, at most so many lines: from their own dealings
        /// ("They speak well of your doctors."), or from what they heard of it from others.
        /// </summary>
        public static IEnumerable<string> Lines(Faction f, int most)
        {
            if (f == null || Book == null || most <= 0) yield break;
            var said = new List<(float strength, string line)>();
            foreach (var k in LendMath.All)
            {
                float own = Own(f, k);
                int band = LendMath.Band(Known(f, k));
                if (band == 0) continue;
                bool theirs = LendMath.Band(own) != 0;
                string key = (theirs ? "CC_Lend_Name_" : "CC_Lend_Name_Heard_") + BandKey(band);
                said.Add((Mathf.Abs(Known(f, k)), Lend.W(key, Lend.Kinds(k).Named("KINDS"))));
            }
            foreach (var s in said.OrderByDescending(x => x.strength).Take(most)) yield return s.line;
        }

        /// <summary>The peoples with any name for the colony's work, those with the strongest first (the board's tile).</summary>
        public static List<Faction> Speakers()
        {
            var b = Book;
            if (b == null) return new List<Faction>();
            return b.names.Where(n => n?.people != null && !n.people.defeated && LendMath.Band(n.score) != 0).GroupBy(n => n.people)
                .OrderByDescending(g => g.Max(n => Mathf.Abs(n.score))).Select(g => g.Key).ToList();
        }
    }
}
