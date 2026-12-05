using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ColonyCouncil;

/// <summary>
/// A new person adjusted towards their picture, in looks only (UI/Faces/PortraitAdjustMath.cs, PortraitAdjust.cs; the player,
/// 5 December 2026): only the kinds that look human (the catalogue's humanLooking), any other kind only look by look where the
/// player lets it in; only what the game itself could have given them; a balance count that keeps each look's spread as the
/// game made it; adjusted.csv; off by default, a chip per look, behind the deeper game hooks.
/// </summary>
public static class PortraitAdjustTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "adjusting to the picture: " + what);
        }

        var fields = (AdjustField[])Enum.GetValues(typeof(AdjustField));

        // ---------------- The kinds let in: the catalogue's human-looking kinds, and no other ----------------
        var lines = File.ReadAllLines(Path.Combine(root, "docs", "portrait-art", "catalogue", "kinds.csv"));
        var head = lines[0].Split(',').ToList();
        int kindAt = head.IndexOf("kind"), raceAt = head.IndexOf("race"), humanAt = head.IndexOf("humanLooking");
        C(kindAt >= 0 && raceAt >= 0 && humanAt > 0, "kinds.csv has the columns kind, race and humanLooking");
        var yes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<(string kind, string race, bool human)>();
        foreach (var line in lines.Skip(1))
        {
            var cells = line.Split(',');
            if (cells.Length <= humanAt || cells[kindAt].Length == 0) continue;
            bool human = cells[humanAt] == "yes";
            rows.Add((cells[kindAt], cells[raceAt], human));
            if (human) yes.Add(cells[kindAt]);
        }
        C(yes.SetEquals(PortraitLibraryMath.HumanLookingKinds), "the kinds let in are the catalogue's human-looking kinds (" + string.Join(", ", yes.OrderBy(x => x)) + ")");
        C(yes.SetEquals(new[] { "Baseliner", "Dirtmole", "Highmate", "Hussar", "AG_RandomCustom", "MultiMind_ConjoinedHuman" }),
            "the six the player let in: baseliners, dirtmoles, highmates, hussars, the random custom xenotype and conjoined twins");
        C(rows.Count(r => !r.human) >= 20, "the catalogue lists many kinds that don't look human (" + rows.Count(r => !r.human) + ")");
        // A kind as the matcher reads a person of it: a xenotype of the human race, or a race of its own with no xenotype.
        (string race, string xeno, bool baseliner) PersonOf((string kind, string race, bool human) r) =>
            string.Equals(r.race, "Human", StringComparison.OrdinalIgnoreCase)
                ? ("human", r.kind.ToLowerInvariant(), string.Equals(r.kind, "Baseliner", StringComparison.OrdinalIgnoreCase))
                : (r.race.ToLowerInvariant(), "baseliner", true);
        foreach (var r in rows)
        {
            var (race, xeno, baseliner) = PersonOf(r);
            var allowed = fields.Where(f => PortraitAdjustMath.LetIn(race, xeno, baseliner, f)).ToList();
            if (r.human) C(allowed.Count == fields.Length, r.kind + " (looks human): let in for every look");
            else C(allowed.Count == 0, r.kind + " (a fantasy kind): refused in every look (" + string.Join(", ", allowed) + ")");
            C(PortraitAdjustMath.AnyLetIn(race, xeno, baseliner) == r.human, r.kind + ": let in at all only if it looks human");
        }
        C(fields.All(f => PortraitAdjustMath.LetIn("human", "baseliner", true, f)), "a baseliner: every look");
        C(fields.All(f => !PortraitAdjustMath.LetIn("human", "", false, f)), "a xenotype of the player's own making or a hybrid: no look, until let in by name");
        C(fields.All(f => !PortraitAdjustMath.LetIn("human", "neanderthal", false, f)), "a neanderthal: no look");
        C(fields.All(f => !PortraitAdjustMath.LetIn("creepjoiner", "baseliner", true, f)), "a creepjoiner's race: no look");
        C(fields.All(f => !PortraitAdjustMath.LetIn("someelfrace", "hussar", false, f)), "a human-looking xenotype of a race that isn't: no look");
        C(fields.All(f => PortraitAdjustMath.LetIn("multimind_conjoinedhuman", "hussar", false, f)), "conjoined twins who are hussars: every look");
        C(PortraitAdjustMath.LetInLater.Length == 0, "no other kind is let in yet: only when the player says so");
        // A kind let in later, for one look: that look only, the case aside, and for no one else.
        var later = new[] { ("Impid", AdjustField.HairColour) };
        C(PortraitAdjustMath.LetIn("human", "impid", false, AdjustField.HairColour, later), "a pair let in: its look");
        C(fields.Where(f => f != AdjustField.HairColour).All(f => !PortraitAdjustMath.LetIn("human", "impid", false, f, later)), "a pair let in: no other look");
        C(PortraitAdjustMath.LetIn("human", "IMPID", false, AdjustField.HairColour, later), "a pair let in: the case aside");
        C(!PortraitAdjustMath.LetIn("human", "yttakin", false, AdjustField.HairColour, later), "a pair let in: no other kind");
        C(PortraitAdjustMath.AnyLetIn("human", "impid", false, later) && !PortraitAdjustMath.AnyLetIn("human", "impid", false), "a kind with one look let in is let in at all, else not");
        C(PortraitAdjustMath.LetIn("someelfrace", "baseliner", true, AdjustField.Hair, new[] { ("SomeElfRace", AdjustField.Hair) }), "a race let in for a look: its baseliners too");

        // ---------------- Who ----------------
        C(PortraitAdjustMath.Who(true, true, true, true) == AdjustSkip.StartingPawn, "a starting colonist first of all");
        C(PortraitAdjustMath.Who(false, true, false, false) == AdjustSkip.MadeByHand, "made or styled by hand: never");
        C(PortraitAdjustMath.Who(false, false, true, false) == AdjustSkip.NotLetIn, "a kind not let in: never");
        C(PortraitAdjustMath.Who(false, false, false, true) == AdjustSkip.SeenBefore, "met or pictured before: never");
        C(PortraitAdjustMath.Who(false, false, false, false) == AdjustSkip.None, "someone new: yes");
        C(PortraitAdjustMath.AfterPick(false, false, false) == AdjustSkip.NoPicture, "no picture fitted: nothing");
        C(PortraitAdjustMath.AfterPick(true, true, false) == AdjustSkip.OwnPicture, "a picture pinned or chosen by hand: nothing");
        C(PortraitAdjustMath.AfterPick(true, false, true) == AdjustSkip.SharedFace, "a face another living person keeps: nothing");
        C(PortraitAdjustMath.AfterPick(true, false, false) == AdjustSkip.None, "their own face: adjusted");
        C(PortraitAdjustMath.Applies(AdjustField.Beard, PortraitSex.Male, true) && !PortraitAdjustMath.Applies(AdjustField.Beard, PortraitSex.Female, true)
          && !PortraitAdjustMath.Applies(AdjustField.Beard, PortraitSex.Male, false), "a beard for grown men only");
        C(PortraitAdjustMath.Applies(AdjustField.Build, PortraitSex.Female, true) && !PortraitAdjustMath.Applies(AdjustField.Build, PortraitSex.Male, false), "a build for grown-ups only");
        C(new[] { AdjustField.Hair, AdjustField.HairColour, AdjustField.Skin }.All(f => PortraitAdjustMath.Applies(f, PortraitSex.Female, false)), "hair and skin at every age");
        C(PortraitAdjustMath.Group(AdjustField.Hair, PortraitSex.Male) != PortraitAdjustMath.Group(AdjustField.Hair, PortraitSex.Female)
          && PortraitAdjustMath.Group(AdjustField.Build, PortraitSex.Male) != PortraitAdjustMath.Group(AdjustField.Build, PortraitSex.Female), "hairstyles and builds counted by sex");
        C(PortraitAdjustMath.Group(AdjustField.HairColour, PortraitSex.Male) == PortraitAdjustMath.Group(AdjustField.HairColour, PortraitSex.Female), "hair colours counted together");

        // ---------------- The balance ----------------
        C(PortraitAdjustMath.Slack(0) == 1 && PortraitAdjustMath.Slack(10) == 1 && PortraitAdjustMath.Slack(100) == 2 && PortraitAdjustMath.Slack(1000) == 20, "the slack: 2 in 100, at least one");
        var b = new PortraitAdjustMath.Balance(null, null);
        for (int i = 0; i < 5; i++) b.Arrived("hair/female", "short");
        for (int i = 0; i < 5; i++) b.Arrived("hair/female", "long");
        C(b.Total("hair/female") == 10 && b.Made("hair/female", "short") == 5 && b.Now("hair/female", "long") == 5, "arrivals counted as made and now");
        C(b.MayMove("hair/female", "short", "long"), "one may move while the value stays within its share as made and the slack");
        b.Moved("hair/female", "short", "long");
        C(b.Now("hair/female", "long") == 6 && b.Now("hair/female", "short") == 4 && b.Made("hair/female", "long") == 5, "a move changes now, not made");
        C(!b.MayMove("hair/female", "short", "long"), "held by the balance past the slack");
        C(b.MayMove("hair/female", "long", "short"), "the other way is free again");
        C(!b.MayMove("hair/female", "short", "bald"), "held where the value moved from would fall further under its share as made");
        C(!b.MayMove("hair/female", "short", "short"), "no move to the same value");
        var b2 = new PortraitAdjustMath.Balance(null, null);
        for (int i = 0; i < 10; i++) b2.Arrived("beard", "full");
        C(b2.MayMove("beard", "full", "stubble"), "one may take a value the game made no one with, within the slack");
        b2.Moved("beard", "full", "stubble");
        C(!b2.MayMove("beard", "full", "stubble"), "but no more than the slack");
        b.Moved("hair/female", "bald", "short");
        C(b.Now("hair/female", "short") == 4, "no move from a value no one has");
        // Whatever the pictures ask for, every value stays within the slack of its count as made.
        var rnd = new Random(7);
        var bal = new PortraitAdjustMath.Balance(new Dictionary<string, int>(), new Dictionary<string, int>());
        string[] values = { "black", "brown", "blond", "red", "grey" };
        double[] gameMakes = { 0.40, 0.30, 0.15, 0.10, 0.05 }, picturesAsk = { 0.05, 0.10, 0.15, 0.60, 0.10 };
        string Draw(double[] w)
        {
            double r = rnd.NextDouble(), s = 0;
            for (int i = 0; i < w.Length; i++)
            {
                s += w[i];
                if (r < s) return values[i];
            }
            return values[values.Length - 1];
        }
        var who = new List<string>();
        bool within = true;
        int moved = 0, held = 0;
        for (int i = 0; i < 2000; i++)
        {
            string made = Draw(gameMakes);
            bal.Arrived("haircolour", made);
            who.Add(made);
            string ask = Draw(picturesAsk);
            if (ask == made) continue;
            if (bal.MayMove("haircolour", made, ask))
            {
                bal.Moved("haircolour", made, ask);
                who[who.Count - 1] = ask;
                moved++;
            }
            else held++;
            int s2 = PortraitAdjustMath.Slack(bal.Total("haircolour"));
            foreach (var v in values)
                if (Math.Abs(bal.Now("haircolour", v) - bal.Made("haircolour", v)) > s2)
                    within = false;
        }
        C(within, "2000 new people, pictures asking mostly for red: every colour stays within the slack of the game's own count");
        C(moved > 0 && held > moved, "some change, most are held by the balance (" + moved + " changed, " + held + " held)");
        C(values.All(v => who.Count(x => x == v) == bal.Now("haircolour", v)) && values.Sum(v => bal.Now("haircolour", v)) == 2000, "the count now is what they have");
        C(bal.Describe().Contains("haircolour (2000):"), "the balance described for the log");

        // ---------------- A hairstyle or a beard: only what the game could have given them ----------------
        C(PortraitAdjustMath.StyleFor(new List<AdjustOption>(), 1, out _) == AdjustResult.NotTheirs, "no style of the word: not one the game gives them");
        C(PortraitAdjustMath.StyleFor(new List<AdjustOption> { new AdjustOption("Braids", true, false, 1f) }, 1, out _) == AdjustResult.NotByGenes, "the genes allow none: not allowed by the genes");
        C(PortraitAdjustMath.StyleFor(new List<AdjustOption> { new AdjustOption("Braids", true, true, 0f) }, 1, out _) == AdjustResult.NotTheirs, "their style or faith never gives it: not theirs");
        var styles = new List<AdjustOption>
        {
            new AdjustOption("LongA", true, true, 3f), new AdjustOption("LongB", true, true, 1f), new AdjustOption("LongC", true, false, 5f), new AdjustOption("LongD", true, true, 0f)
        };
        var picks = new Dictionary<string, int>();
        bool ok = true;
        for (uint seed = 1; seed <= 4000; seed++)
        {
            if (PortraitAdjustMath.StyleFor(styles, seed, out int at) != AdjustResult.Changed) ok = false;
            picks[styles[at].name] = (picks.TryGetValue(styles[at].name, out int k) ? k : 0) + 1;
        }
        C(ok && !picks.ContainsKey("LongC") && !picks.ContainsKey("LongD"), "never one the genes forbid or the game never gives");
        int a3 = picks.TryGetValue("LongA", out int pa) ? pa : 0, b1 = picks.TryGetValue("LongB", out int pb) ? pb : 0;
        C(b1 > 0 && a3 > 2.4 * b1 && a3 < 3.6 * b1, "picked by the game's own weights (" + a3 + " to " + b1 + ")");
        PortraitAdjustMath.StyleFor(styles, 99, out int first);
        PortraitAdjustMath.StyleFor(styles, 99, out int again);
        C(first == again, "the same person, the same pick");
        C(PortraitAdjustMath.BodyTypeFor(PortraitBuild.Slim, PortraitSex.Male) == "Thin" && PortraitAdjustMath.BodyTypeFor(PortraitBuild.Heavy, PortraitSex.Female) == "Fat"
          && PortraitAdjustMath.BodyTypeFor(PortraitBuild.Broad, PortraitSex.Male) == "Hulk" && PortraitAdjustMath.BodyTypeFor(PortraitBuild.Average, PortraitSex.Female) == "Female"
          && PortraitAdjustMath.BodyTypeFor(PortraitBuild.Average, PortraitSex.Male) == "Male", "the builds' body types");

        // ---------------- The hairstyles and beards of the picture's word (the player's real defs) ----------------
        // The adjuster chooses among the hairstyles and beards the reader gives the picture's word (PortraitReader.HairWordOf,
        // BeardWordOf: the whole def, PortraitLibraryMath.HairFromDef and BeardFromDef), so a wrong word would offer a
        // flower crown for "bald" or keep a moustache from "moustache".
        var hairDefs = LooksCensusTests.Table(root, "hairs");
        var beardDefs = LooksCensusTests.Table(root, "beards");
        List<string> TagsOf(Dictionary<string, string> r) => r["styleTags"].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        PortraitHairStyle? HairWord(Dictionary<string, string> r) => PortraitLibraryMath.HairFromDef(r["defName"], r["label"], r["texPath"], TagsOf(r));
        C(hairDefs.Count > 250 && beardDefs.Count > 40, "the player's hairstyles and beards (" + hairDefs.Count + ", " + beardDefs.Count + ")");
        var forBald = hairDefs.Where(r => HairWord(r) == PortraitHairStyle.Bald).Select(r => r["defName"]).OrderBy(x => x, StringComparer.Ordinal).ToList();
        C(forBald.SequenceEqual(new[] { "Bald", "PatchyShave", "RoughShave", "Shaved" }), "a picture asking for bald: only the hairless styles (" + string.Join(", ", forBald) + ")");
        var gene = hairDefs.Where(r => r["requiredGene"].Length > 0 && TagsOf(r).Contains("Shaved")).ToList();
        C(gene.Count == 47 && gene.All(r => HairWord(r) != PortraitHairStyle.Bald),
            "never a flower crown, a fungoid's cap or another gene hair tagged Shaved for bald (" + gene.Count + ")");
        var hairBy = hairDefs.ToDictionary(r => r["defName"]);
        C(HairWord(hairBy["Elder"]) == PortraitHairStyle.Short && HairWord(hairBy["Scatman"]) == PortraitHairStyle.Short && HairWord(hairBy["VHE_Frida"]) == null,
            "the game's Elder and Scatman for short; Vanilla Hair Expanded's Frida by its texture's shape");
        var forMoustache = beardDefs.Where(r => PortraitLibraryMath.BeardFromDef(r["defName"], r["label"], r["texPath"], TagsOf(r), r["noGraphic"] == "yes") == PortraitBeard.Moustache)
            .Select(r => r["defName"]).OrderBy(x => x, StringComparer.Ordinal).ToList();
        C(forMoustache.SequenceEqual(new[] { "BeardFurskinMoustache", "FurskinCurlyMoustache", "Machete", "Moustache" }),
            "a picture asking for a moustache: the moustaches (" + string.Join(", ", forMoustache) + ")");
        var forFull = beardDefs.Where(r => PortraitLibraryMath.BeardFromDef(r["defName"], r["label"], r["texPath"], TagsOf(r), r["noGraphic"] == "yes") == PortraitBeard.Full).ToList();
        C(forFull.Count > 30 && forFull.All(r => !r["defName"].Contains("Moustache") && r["defName"] != "Machete"), "a picture asking for a full beard: never a moustache alone");

        // ---------------- Hair colour: the nearest gene the game gives them, grey only by age ----------------
        var black = new PortraitColour(0.10f, 0.09f, 0.08f);
        var red = new PortraitColour(0.60f, 0.22f, 0.10f);
        var grey = new PortraitColour(0.62f, 0.62f, 0.62f);
        var hairs = new List<AdjustOption>
        {
            new AdjustOption("Hair_Black", black, 1f), new AdjustOption("Hair_Red", new PortraitColour(0.62f, 0.23f, 0.11f), 1f),
            new AdjustOption("Hair_Blond", new PortraitColour(0.90f, 0.80f, 0.50f), 1f), new AdjustOption("Hair_Gray", grey, 0f, true),
            new AdjustOption("Hair_Unused", new PortraitColour(0.61f, 0.22f, 0.10f), 0f)
        };
        C(PortraitAdjustMath.HairColourFor(black, black, hairs, 30f, false, out _) == null, "their colour already the picture's: nothing");
        C(PortraitAdjustMath.HairColourFor(black, red, hairs, 30f, false, out int hc) == AdjustResult.Changed && hairs[hc].name == "Hair_Red", "black to red, by the red gene the game gives");
        C(PortraitAdjustMath.HairColourFor(black, grey, hairs, 30f, false, out _) == AdjustResult.NotTheirs, "grey at thirty: not an age the game greys hair");
        C(PortraitAdjustMath.HairColourFor(black, grey, hairs, 60f, false, out hc) == AdjustResult.Changed && hairs[hc].name == "Hair_Gray", "grey at sixty");
        C(PortraitAdjustMath.HairColourFor(black, grey, hairs, 60f, true, out _) == AdjustResult.NotTheirs, "never grey with a gene that keeps hair from greying");
        C(PortraitAdjustMath.HairColourFor(black, red, hairs, 80f, false, out _) == AdjustResult.NotTheirs, "red at eighty: the game would have greyed them");
        C(PortraitAdjustMath.HairColourFor(black, red, hairs, 80f, true, out _) == AdjustResult.Changed, "red at eighty with a gene that keeps hair from greying");
        var green = new PortraitColour(0.05f, 0.75f, 0.10f);
        C(hairs.All(o => PortraitLibraryMath.ColourApart(o.colour, green) > PortraitAdjustMath.HairReach), "(a green no gene here reaches)");
        C(PortraitAdjustMath.HairColourFor(black, green, hairs, 30f, false, out _) == AdjustResult.NotByGenes, "a colour no gene of theirs gives: not allowed by the genes");
        C(PortraitAdjustMath.HairColourFor(black, red, hairs.Where(o => o.name != "Hair_Red").ToList(), 30f, false, out _) == AdjustResult.NotByGenes,
            "a gene the game never picks for a new person isn't one of theirs");

        // ---------------- The skin's exact colour, within the tone ----------------
        var skin = new PortraitColour(0.80f, 0.66f, 0.56f);
        var paler = new PortraitColour(0.86f, 0.74f, 0.64f);
        var dark = new PortraitColour(0.25f, 0.16f, 0.11f);
        var skins = new List<AdjustOption> { new AdjustOption("Skin_A", skin, 1f), new AdjustOption("Skin_B", new PortraitColour(0.855f, 0.735f, 0.635f), 1f), new AdjustOption("Skin_Dark", dark, 1f) };
        C(PortraitLibraryMath.SkinApart(skin, paler) > PortraitLibraryMath.SkinSlack && PortraitLibraryMath.SkinAgrees(skin, paler), "(a paler shade of the same tone)");
        C(PortraitAdjustMath.SkinFor(skin, skin, skins, out _) == null, "their skin already the picture's: nothing");
        C(PortraitAdjustMath.SkinFor(skin, paler, skins, out int sc) == AdjustResult.Changed && skins[sc].name == "Skin_B", "a paler shade within the tone");
        C(!PortraitLibraryMath.SkinAgrees(skin, dark) && PortraitAdjustMath.SkinFor(skin, dark, skins, out _) == null, "never across the tones");
        C(PortraitAdjustMath.SkinFor(skin, paler, skins.Where(o => o.name != "Skin_B").ToList(), out _) == null, "none nearer: nothing");

        // ---------------- The changes kept ----------------
        C(PortraitAdjustMath.LetGo(new List<(int, bool)> { (10, true), (5, false), (3, true), (7, false) }) == 1, "past the cap: the oldest stranger's change first");
        C(PortraitAdjustMath.LetGo(new List<(int, bool)> { (10, true), (3, true) }) == 1, "only the colony's own: the oldest");
        C(PortraitAdjustMath.MostKept >= 500, "enough changes kept to put back (" + PortraitAdjustMath.MostKept + ")");

        // ---------------- adjusted.csv ----------------
        C(PortraitAdjustMath.Columns.SequenceEqual(new[] { "date", "pawn", "name", "kind", "sex", "age", "field", "from", "to", "picture", "result" }), "the columns asked for, in order");
        C(PortraitAdjustMath.Word(AdjustResult.Changed) == "changed" && PortraitAdjustMath.Word(AdjustResult.HeldByBalance) == "held by the balance"
          && PortraitAdjustMath.Word(AdjustResult.NotByGenes) == "not allowed by the genes", "the results as the player named them");
        C(PortraitAdjustMath.ResultWords.Length == Enum.GetValues(typeof(AdjustResult)).Length, "a word for every result");
        C(PortraitAdjustMath.FieldWords.SequenceEqual(new[] { "haircolour", "hair", "beard", "build", "skin" }) && fields.All(f => PortraitAdjustMath.FieldOf(PortraitAdjustMath.Word(f)) == f),
            "the looks' words");
        var row = new AdjustRow
        {
            date = "2026-12-05 10:00", pawn = "123", name = "Smith, \"Red\" John", kind = "baseliner_male", sex = "male", age = "adult", field = "haircolour", from = "Hair_Black",
            to = "Hair_Red", picture = "p_001", result = "changed"
        };
        string text = PortraitAdjustMath.Append(new[] { row }, true);
        var got = text.Split(new[] { "\r\n" }, StringSplitOptions.None);
        C(got[0].StartsWith("# ") && got[1].StartsWith("# ") && got[2] == PortraitAdjustMath.ColumnsLine, "a new file: what it is, then the columns");
        C(got[3] == "2026-12-05 10:00,123,\"Smith, \"\"Red\"\" John\",baseliner_male,male,adult,haircolour,Hair_Black,Hair_Red,p_001,changed", "a line, its name quoted");
        C(!PortraitAdjustMath.Append(new[] { row }, false).StartsWith("#"), "an existing file: lines only");
        C(PortraitAdjustMath.Header.All(h => !h.Contains("!") && !h.Contains("—")), "the header in plain words");
        C(PortraitAdjustMath.Hex(new PortraitColour(1f, 0.5f, 0f)) == "#ff8000" && PortraitAdjustMath.FromHex("#ff8000", out var back) && Math.Abs(back.g - 128f / 255f) < 0.001f
          && !PortraitAdjustMath.FromHex("nope", out _), "colours as #rrggbb, and back");

        // ---------------- The game's side ----------------
        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        var settings = Src("CouncilSettings.cs");
        C(settings.Contains("public bool portraitAdjust = false;") && settings.Contains("Scribe_Values.Look(ref portraitAdjust, \"portraitAdjust\", false);"), "off by default");
        C(settings.Contains("public string portraitAdjustFieldsOff = \"\";"), "every look on by default once switched on");
        var catalog = Src("UI/SettingsCatalog.cs");
        C(catalog.Contains("Toggle(\"portraitAdjust\", \"CC_Settings_PortraitAdjust\", \"CC_SetNote_PortraitAdjust\", \"portraitLibrary,deepHooks\")"), "one switch, behind the library and the deeper hooks");
        C(catalog.Contains("Words(\"portraitAdjustFieldsOff\"") && catalog.Contains("PortraitAdjustMath.FieldWords, true"), "a chip per look");
        var game = Src("UI/Faces/PortraitAdjust.cs");
        C(game.Contains("[HarmonyPatch(typeof(Pawn), nameof(Pawn.SpawnSetup))]") && game.Contains("if (respawningAfterLoad || !RimfolkPatches.On) return;"),
            "at the first arrival on a map (not a load), standing down with the deeper hooks off");
        C(game.Contains("PortraitAdjustMath.LetIn(look.race, look.xenotype, look.baseliner, f)") && game.Contains("!PortraitAdjustMath.AnyLetIn(look.race, look.xenotype, look.baseliner)"),
            "the game asks the gate for every look");
        C(game.Contains("PortraitLibrary.Source.PickAtArrival(p, out var kept)") && Src("UI/Faces/PortraitLibrary.cs").Contains("Decide(p);"), "the picture picked as the large portrait picks it");
        C(game.Contains("balance.Arrived(") && game.IndexOf("balance.Arrived(", StringComparison.Ordinal) < game.IndexOf("PickAtArrival(p", StringComparison.Ordinal),
            "counted as made before the picture is picked, whatever comes after");
        C(game.Contains("GenesAllow(p, h)") && game.Contains("Weight(p, h)") && game.Contains("PawnStyleItemChooser.TotalStyleItemLikelihood"), "a hairstyle the genes, style and faith allow");
        var reader = Src("UI/Faces/PortraitReader.cs");
        C(game.Contains("if (PortraitReader.HairWordOf(h) != want) continue;") && game.Contains("if (PortraitReader.BeardWordOf(b) != want) continue;")
          && reader.Contains("PortraitLibraryMath.HairFromDef(def.defName, def.label, def.texPath, def.styleTags)")
          && reader.Contains("PortraitLibraryMath.BeardFromDef(def.defName, def.label, def.texPath, def.styleTags, false)"),
            "the hairstyles and beards to choose from by the reader's words for the whole def");
        C(game.Contains("g.def.bodyType.HasValue") && game.Contains("ClothesFit("), "no build where a gene sets the body or the clothes don't fit");
        C(Src("UI/Faces/PortraitAboutWindow.cs").Contains("PortraitAdjust.PutBack(pawn, c)"), "every change undoable in About this picture");
        var keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Portraits.xml"));
        C(keyed.IndexOf("only people of the kinds that look human", StringComparison.OrdinalIgnoreCase) >= 0, "the setting's tip says only the kinds that look human");
        var estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        C(new[] { "made", "now", "changes", "met", "starting" }.All(f => estimate.Contains("\"UI/Faces/PortraitAdjust.cs:" + f + "\"")), "every saved collection has a size model");
        C(File.ReadAllText(Path.Combine(root, "docs", "portrait-art", "STUDIO-HANDOVER.md")).Contains("adjusted.csv")
          && File.ReadAllText(Path.Combine(root, "docs", "portrait-art", "GUIDE.md")).Contains("adjusted.csv"), "adjusted.csv in the handover and the guide");
        return n;
    }
}
