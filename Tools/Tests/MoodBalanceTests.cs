using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ColonyCouncil;

/// <summary>
/// The moods brought back to their balance targets (the balance review of 2 December 2026, DESIGN.md "Balance targets"):
/// Rimfolk's own good moods together count in full only up to a line of their own (GoodLifeMath.OwnLine, half of the rest
/// no longer lifting them) before the one rule of good things growing ordinary looks at all of them; a single good mood
/// under the line is untouched, the game's and other mods' good moods never lose to Rimfolk's part, every good thing still
/// helps, and it eases in hard times like the rule. Small letdowns build a little less strain a day, so a neglected colony's
/// day off stays under once a colonist-year. The balance report on record is read against the targets.
/// </summary>
public static class MoodBalanceTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "mood balance: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        // ---------------- Rimfolk's own good moods together ----------------
        float line = GoodLifeMath.OwnLine;
        C(line >= 6f && line <= 12f && GoodLifeMath.OwnShare > 0f && GoodLifeMath.OwnShare < 1f,
            $"Rimfolk's own line ({line}) and the share above it ({GoodLifeMath.OwnShare:P0}) are a soft cap, not a wall");
        C(GoodLifeMath.OwnTakeBack(0f) == 0f && GoodLifeMath.OwnTakeBack(line) == 0f && GoodLifeMath.OwnTakeBack(-5f) == 0f
          && GoodLifeMath.OwnTakeBack(float.NaN) == 0f, "nothing taken up to the line, nor from nothing or an unknown sum");
        C(Math.Abs(GoodLifeMath.OwnTakeBack(line + 10f) - 10f * GoodLifeMath.OwnShare) < 0.001f, $"ten points over the line: {GoodLifeMath.OwnShare:P0} of them taken");
        for (float own = 0f; own <= 80f; own += 0.5f)
        {
            float kept = own - GoodLifeMath.OwnTakeBack(own), keptMore = own + 0.5f - GoodLifeMath.OwnTakeBack(own + 0.5f);
            C(kept <= Math.Max(own, line + (own - line) * (1f - GoodLifeMath.OwnShare)) + 0.001f, $"the cap holds (+{own})");
            C(keptMore > kept, $"one more of Rimfolk's good moods still lifts them (+{own})");
        }

        // A single good memory under the line, whatever else is on their mind, counts in full.
        foreach (float single in new[] { 1f, 3f, 5f, line })
            foreach (float game in new[] { 0f, 10f, 30f })
            {
                GoodLifeMath.TakeBacks(single + game, single, 45f, 0f, out float own, out float rest);
                var shares = Shares(new[] { single, game }, new[] { 0.6f, 1f }, new[] { true, false }, own, rest);
                C(own == 0f && rest == 0f && shares[0] == 1f, $"one good memory of +{single} beside +{game} of the game's: in full");
            }

        // The game's and other mods' good moods never lose to Rimfolk's part: with the one rule taking nothing, only Rimfolk's shrink.
        {
            GoodLifeMath.TakeBacks(30f, 20f, 45f, 0f, out float own, out float rest);
            var shares = Shares(new[] { 20f, 10f }, new[] { 1f, 1f }, new[] { true, false }, own, rest);
            C(Math.Abs(own - (20f - line) * GoodLifeMath.OwnShare) < 0.001f && rest == 0f, "+20 of Rimfolk's beside +10 of the game's, modest: only Rimfolk's part");
            C(shares[1] == 1f && Math.Abs(20f * shares[0] - (20f - own)) < 0.01f, "the game's in full, Rimfolk's shrunk by just that part");
        }
        // Rimfolk's part comes off the everyday ones of Rimfolk's first, a fresh one least.
        {
            GoodLifeMath.TakeBacks(20f, 20f, 45f, 0f, out float own, out float rest);
            var shares = Shares(new[] { 10f, 10f }, new[] { 1f, GoodLifeMath.FreshWeight }, new[] { true, true }, own, rest);
            C(shares[0] < shares[1] && shares[1] > 0.9f, $"a lasting one loses more ({shares[0]:P0}) than a fresh one ({shares[1]:P0})");
        }

        // Then the one rule on what is left: the shrunk moods add up to what both parts keep, and a well-run colony's whole
        // good mood moves little (each point of Rimfolk's part frees most of a point under the line).
        foreach (float game in new[] { 10f, 25f, 40f })
            foreach (float rim in new[] { 5f, 12f, 20f, 30f })
                foreach (int lvl in new[] { 0, 3 })
                {
                    float lineAll = GoodLifeMath.LineFor(lvl), positives = game + rim;
                    GoodLifeMath.TakeBacks(positives, rim, lineAll, 0f, out float own, out float rest);
                    var values = new[] { rim * 0.4f, rim * 0.6f, game };
                    var shares = Shares(values, new[] { 1f, 0.3f, GoodLifeMath.Weight(true, 0f, 1, 0f, 0f) * 0.9f }, new[] { true, true, false }, own, rest);
                    float felt = values.Select((v, i) => v * shares[i]).Sum();
                    C(Math.Abs(felt - (positives - own - rest)) < 0.05f, $"+{game} of the game's and +{rim} of Rimfolk's, level {lvl}: the moods add up to what is kept");
                    float without = GoodLifeMath.Kept(positives, lineAll);
                    C(felt <= without + 0.001f, $"+{game} and +{rim}, level {lvl}: never more than the one rule alone keeps");
                    if (positives - own > lineAll + GoodLifeMath.FirstStretch)
                        C(without - felt <= own * (1f - GoodLifeMath.BeyondShare) + 0.01f, $"+{game} and +{rim}, level {lvl}: the whole loses at most a quarter of Rimfolk's part");
                    GoodLifeMath.TakeBacks(positives + 1f, rim + 1f, lineAll, 0f, out float own2, out float rest2);
                    C(positives + 1f - own2 - rest2 > positives - own - rest, $"+{game} and +{rim}, level {lvl}: one more good mood of Rimfolk's still helps");
                }

        // Hard times ease it as they ease the rule, to nothing at the minor-break line.
        GoodLifeMath.TakeBacks(30f, 30f, 45f, 1f, out float hardOwn, out float hardRest);
        GoodLifeMath.TakeBacks(30f, 30f, 45f, 0.5f, out float halfOwn, out _);
        C(hardOwn == 0f && hardRest == 0f, "near a break nothing is taken");
        C(Math.Abs(halfOwn - GoodLifeMath.OwnTakeBack(30f) * 0.5f) < 0.001f, "halfway there, half of Rimfolk's part");
        GoodLifeMath.TakeBacks(0f, 10f, 45f, 0f, out float noneOwn, out float noneRest);
        GoodLifeMath.TakeBacks(float.NaN, 10f, 45f, 0f, out float nanOwn, out float nanRest);
        C(noneOwn == 0f && noneRest == 0f && nanOwn == 0f && nanRest == 0f, "no good moods, or an unknown sum: nothing taken");

        // ---------------- Small letdowns on the heart ----------------
        float cap = HeartMath.SourceCap(StrainSource.Letdowns);
        C(cap > 0f && cap <= 1.25f, $"small letdowns build at most {cap} strain a day (was 1.5: a neglected colony's day off stays under once a colonist-year)");

        // ---------------- The game's side and the simulator ----------------
        string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { root }.Concat(parts).ToArray()));
        string code = Read("Source", "ColonyCouncil", "Moods", "GoodLife.cs");
        C(code.Contains("GoodLifeMath.TakeBacks(r.positives, r.own, r.line, r.hard, out r.ownFelt, out r.felt)")
          && code.Contains("GoodLifeMath.SpreadBoth(tmpValues, tmpWeights, tmpOwn,") && code.Contains("tmpOwn.Add(IsRimfolk(first.def));"),
            "the game works out both parts by the same arithmetic, Rimfolk's own known by its defs");
        C(code.Contains("\"CC_GoodLife_Own\""), "the readout's tooltip says what Rimfolk's own line took");
        string sim = Read("Tools", "Balance", "Sim.cs");
        C(sim.Contains("GoodLifeMath.TakeBacks("), "the balance simulator plays the same rule");
        string keys = Read("Languages", "English", "Keyed", "Rimfolk_GoodLife.xml");
        C(keys.Contains("<CC_GoodLife_Own>") && keys.Contains("{OWN}") && keys.Contains("{OWNLINE}"), "the tooltip's words");

        // ---------------- The report on record against the targets ----------------
        string report = Read("docs", "balance-report.md");
        double[] Row(string label)
        {
            var line2 = report.Split('\n').FirstOrDefault(l => l.StartsWith("| " + label));
            if (line2 == null) return null;
            var cells = line2.Split('|').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            // Label, target, 6 colonists, 12 colonists (and before).
            if (cells.Length < 4) return null;
            return new[] { Num(cells[2]), Num(cells[3]) };
        }
        void Band(string label, double lo, double hi, bool both = true)
        {
            var r = Row(label);
            C(r != null, $"the report has \"{label}\"");
            if (r == null) return;
            C(r[0] >= lo && r[0] <= hi, $"{label}, 6 colonists: {r[0]} within {lo} to {hi}");
            if (both) C(r[1] >= lo && r[1] <= hi, $"{label}, 12 colonists: {r[1]} within {lo} to {hi}");
        }
        Band("Rimfolk's mood, well run", 3, 6);
        Band("Rimfolk's mood, average", 0, 3);
        Band("Rimfolk's mood, neglectful", -10, -4);
        Band("Rimfolk's good moods at a high point (P99), well run", 0, 16.5);
        Band("Time with +12 or more from Rimfolk's good moods, well run", 0, 20);
        Band("The heart's day off a colonist-year, neglectful", 0, 0.99, false);
        Band("The colony's whole mood, well run", 67, 100);
        return n;
    }

    /// <summary>Each mood's share with both parts, as the game spreads them.</summary>
    private static float[] Shares(float[] values, float[] weights, bool[] own, float ownPart, float rest)
    {
        var shares = Enumerable.Repeat(1f, values.Length).ToList();
        GoodLifeMath.SpreadBoth(values, weights, own, ownPart, rest, shares, new List<float>(), new List<float>(), new List<float>());
        return shares.ToArray();
    }

    /// <summary>A report cell as a number: "+7.6" or "36%" or "69 %".</summary>
    private static double Num(string cell)
    {
        string s = cell.Replace("%", "").Replace(" ", "").Replace("+", "");
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : double.NaN;
    }
}
