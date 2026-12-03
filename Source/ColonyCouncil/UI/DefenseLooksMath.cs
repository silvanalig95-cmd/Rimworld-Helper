using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The numbers behind the Defense window's looks (docs/ui-review/defense.md), pure so the tests can read them: a gap's
    /// marks and state, the fighters' shares of one bar and the way each fights, a line's strength as the parts it is made
    /// of against the raids, a verdict's tone, the kinds of standing defences in the order shown and the commonest of each.
    /// </summary>
    public static class DefenseLooksMath
    {
        // ================= Where they come from =================

        /// <summary>How many of ten raids pass a gap, as ten marks: the sentence's number, at least one when any pass, at most ten.</summary>
        public static int GapMarks(float share)
        {
            if (share <= 0f || float.IsNaN(share)) return 0;
            return Math.Max(1, Math.Min(10, (int)Math.Round(share * 10f)));
        }

        public const int GapOpen = 0, GapGate = 1, GapLine = 2;

        /// <summary>A gap's state as its pill shows it: held by a defense line, closed by a gate, or open.</summary>
        public static int GapState(bool line, bool gated) => line ? GapLine : gated ? GapGate : GapOpen;

        // ================= Who fights =================

        public const int Ranged = 0, Melee = 1, Unarmed = 2;

        /// <summary>How a colonist fights: with a ranged weapon, a melee weapon, or none.</summary>
        public static int FightKind(bool armed, bool ranged) => !armed ? Unarmed : ranged ? Ranged : Melee;

        /// <summary>
        /// The fighters' shares of one bar <paramref name="width"/> wide: ranged, melee and no weapon side by side, whole pixels
        /// that add up to the width (the last part takes what rounding left). Nothing for no fighters.
        /// </summary>
        public static float[] FightWidths(int ranged, int melee, int unarmed, float width)
        {
            var w = new float[3];
            int all = Math.Max(0, ranged) + Math.Max(0, melee) + Math.Max(0, unarmed);
            if (all == 0 || width <= 0f) return w;
            int[] n = { Math.Max(0, ranged), Math.Max(0, melee), Math.Max(0, unarmed) };
            float used = 0f;
            int last = -1;
            for (int i = 0; i < 3; i++)
            {
                if (n[i] == 0) continue;
                w[i] = (float)Math.Floor(width * n[i] / all);
                used += w[i];
                last = i;
            }
            if (last >= 0) w[last] += width - used;
            return w;
        }

        // ================= A defense line =================

        /// <summary>
        /// A line's strength as the parts of one bar: its people, turrets and traps (each after the line's factor, so they add
        /// up to its total) as shares of a bar that runs to twice the raids or to the total when that is more, and the raids'
        /// size as a mark on it. Below twice the raids this fills the bar as the old single fill did, the mark at its middle.
        /// </summary>
        public static (float people, float turrets, float traps, float raid) StrengthShares(float people, float turrets, float traps, float factor, float raidPoints)
        {
            float f = Math.Max(0f, factor);
            float p = Math.Max(0f, people) * f, t = Math.Max(0f, turrets) * f, r = Math.Max(0f, traps) * f;
            float total = p + t + r;
            float whole = Math.Max(total, Math.Max(0f, raidPoints) * 2f);
            if (whole <= 0f) return (0f, 0f, 0f, 0f);
            return (p / whole, t / whole, r / whole, raidPoints > 0f ? raidPoints / whole : 0f);
        }

        public const int ToneBad = 0, ToneClose = 1, ToneHolds = 2;

        /// <summary>A verdict's tone, the card's edge and its pill alike: holds (well or just), close, or would break.</summary>
        public static int VerdictTone(int verdict) => verdict >= 1 ? ToneHolds : verdict == 0 ? ToneClose : ToneBad;

        /// <summary>The verdict's word key: holds well, holds, close, would break.</summary>
        public static string VerdictKey(int verdict) =>
            verdict >= 2 ? "CC_UiDef_Verdict_Well" : verdict == 1 ? "CC_UiDef_Verdict_Holds" : verdict == 0 ? "CC_UiDef_Verdict_Close" : "CC_UiDef_Verdict_Weak";

        // ================= What stands already =================

        public const string Wall = "wall", Door = "door", Turret = "turret", Cover = "cover", Trap = "trap", Embrasure = "embrasure", Mortar = "mortar";

        /// <summary>The kinds of standing defences in the order their chips show.</summary>
        public static readonly string[] StandKinds = { Wall, Door, Turret, Cover, Trap, Embrasure, Mortar };

        /// <summary>Whether a kind's chip shows when none stand: walls, doors, cover and traps always (the page always said them), the rest only when some stand.</summary>
        public static bool ShowsNone(string kind) => kind == Wall || kind == Door || kind == Cover || kind == Trap;

        /// <summary>The key counted most often; on a tie, the one counted first. Default for none.</summary>
        public static T Most<T>(IList<(T key, int count)> counts)
        {
            T best = default;
            int most = 0;
            if (counts == null) return best;
            for (int i = 0; i < counts.Count; i++)
                if (counts[i].count > most)
                {
                    most = counts[i].count;
                    best = counts[i].key;
                }
            return best;
        }

        /// <summary>The outer wall's share that is two thick as a meter's tone: most of it good, some of it soon, little of it short.</summary>
        public static int WallTone(float share) => share >= 0.75f ? ToneHolds : share >= 0.35f ? ToneClose : ToneBad;

        // ================= A bounty's hunt =================

        /// <summary>The hunt's step: taken, on the road, hunting.</summary>
        public static int HuntStep(bool running) => running ? 2 : 1;

        /// <summary>How many of the hunted are left, never below none.</summary>
        public static int Left(int all, int done) => Math.Max(0, all - Math.Max(0, done));

        /// <summary>How many faces of <paramref name="size"/> fit in a width, each <paramref name="step"/> apart, with room kept for a word after them.</summary>
        public static int FacesFit(int count, float width, float size, float step, float wordWidth)
        {
            if (count <= 0 || width < size) return 0;
            int fit = 1 + (int)Math.Floor((width - wordWidth - size) / step);
            return Math.Max(0, Math.Min(count, fit));
        }
    }
}
