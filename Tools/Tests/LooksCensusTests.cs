using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The looks census and the looks catalogue (the player, 5 December 2026, docs/HANDOFF.md "the looks catalogue": "And
/// looks catalog, yes, please. Go ahead."). The pure parts of the census: its file (the run line, each kind and sex with
/// the people made and the values most common first, the failures), the contact sheets' grid and names, the pixel font
/// and the labels, the pixels a sheet is drawn with and the hair measured from a texture's shape. The whole bodies and the
/// creatures (the player, 6 December 2026): who is drawn, their sheets and words, a creature's ages and sexes, and a figure
/// read back from the game's drawing. The catalogue's tables
/// against the game's own words: Tools/PortraitArt/looks_census.py's hair, beard and build words, ported from
/// PortraitLibraryMath, give what the game gives for every row. And the seams: the people made in memory and discarded
/// (no relations, never spawned), the bodies and creatures likewise, the setting, the window's frame, the words, and the script reading the census's own
/// words.
/// </summary>
public static class LooksCensusTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "looks census: " + what);
        }

        Census(C);
        Sheets(C);
        Font(C);
        Pixels(C);
        Figures(C);
        Readback(C);
        CatalogueWords(root, C);
        Seams(root, C);
        return n;
    }

    // ---------------- The census's file ----------------

    private static void Census(Action<bool, string> C)
    {
        C(LooksCensusMath.MaleNext(0) && !LooksCensusMath.MaleNext(1) && LooksCensusMath.MaleNext(2), "men and women take turns, a man first");
        C(LooksCensusMath.PerKind >= 100 && LooksCensusMath.PerKind % 2 == 0, "a few hundred of each kind, as many men as women");

        var t = new LooksCensusMath.Tally();
        t.Person("Baseliner", "Human", "male");
        t.Add("Baseliner", "male", "hair", "Afro");
        t.Add("Baseliner", "male", "beard", null);
        t.Add("Baseliner", "male", "hairColour", "brown");
        t.Person("Baseliner", "Human", "male");
        t.Add("Baseliner", "male", "hair", "Mohawk");
        t.Add("Baseliner", "male", "beard", "BeardFull");
        t.Add("Baseliner", "male", "hairColour", "brown");
        t.Person("Baseliner", "Human", "male");
        t.Add("Baseliner", "male", "hair", "Mohawk");
        t.Add("Baseliner", "male", "beard", "");
        t.Add("Baseliner", "male", "hairColour", "black");
        t.Person("Baseliner", "Human", "female");
        t.Add("Baseliner", "female", "hair", "Long, wavy");
        t.Failed("Baseliner", "Human");
        t.Failed("Yttakin", "Human");
        t.Person("Kurin_Race", "Kurin_Race", "female");
        t.Add("Kurin_Race", "female", "eyeGene", null);

        C(t.People == 5 && t.Failures == 2, "people made and failures counted apart");
        C(t.Made("Baseliner", "male") == 3 && t.Made("Baseliner", "female") == 1 && t.Made("Yttakin", "male") == 0, "the people made per kind and sex");
        C(t.Count("Baseliner", "male", "beard", LooksCensusMath.None) == 2, "no beard and an empty beard both counted as none");
        C(t.Count("Baseliner", "male", "hair", "Mohawk") == 2 && t.Count("Baseliner", "male", "hair", "Afro") == 1, "each value counted");
        C(t.FailedOf("Baseliner") == 1 && t.FailedOf("Yttakin") == 1 && t.FailedOf("Kurin_Race") == 0, "the failures per kind");

        string csv = t.Csv("2026-12-05 10:00; RimWorld 1.6.4871 rev1234; 200 a kind, stopped early");
        C(!csv.Contains("\n") || csv.Split('\n').Take(csv.Split('\n').Length - 1).All(l => l.EndsWith("\r")), "the file's lines end in CRLF, as the game's other files");
        var lines = csv.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).ToList();
        C(lines[0] == "kind,race,sex,what,value,count,of" && lines[0] == string.Join(",", LooksCensusMath.Columns), "the header");
        var run = PortraitDeleteMath.Cells(lines[1], ',');
        C(run.Count == 7 && run[0] == "*" && run[3] == "run" && run[4] == "2026-12-05 10:00; RimWorld 1.6.4871 rev1234; 200 a kind, stopped early"
          && run[5] == "5" && run[6] == "7", "the run line: the date and version kept whole though it holds a comma, the people made of all tried");
        var rows = lines.Skip(2).Select(l => PortraitDeleteMath.Cells(l, ',')).ToList();
        C(rows.All(r => r.Count == 7), "every line has the seven cells");
        int I(string kind, string sex, string what, string value = null) =>
            rows.FindIndex(r => r[0] == kind && r[2] == sex && r[3] == what && (value == null || r[4] == value));
        C(I("Baseliner", "male", "pawns") >= 0 && rows[I("Baseliner", "male", "pawns")][5] == "3" && rows[I("Baseliner", "male", "pawns")][6] == "3",
            "a pawns line for each kind and sex: how many were made");
        C(I("Baseliner", "male", "pawns") < I("Baseliner", "male", "hair") && I("Baseliner", "male", "hair") < I("Baseliner", "male", "beard")
          && I("Baseliner", "male", "beard") < I("Baseliner", "male", "hairColour"), "the things in the census's own order");
        C(I("Baseliner", "male", "hair", "Mohawk") < I("Baseliner", "male", "hair", "Afro"), "the values most common first");
        C(I("Baseliner", "male", "hairColour", "brown") < I("Baseliner", "male", "hairColour", "black"), "the colour words most common first");
        var share = rows[I("Baseliner", "male", "hair", "Mohawk")];
        C(share[1] == "Human" && share[5] == "2" && share[6] == "3", "each value with its count and of how many");
        C(I("Baseliner", "female", "hair", "Long, wavy") >= 0, "a value with a comma quoted and read back whole");
        C(I("Baseliner", "male", "pawns") < I("Baseliner", "female", "pawns") && I("Baseliner", "female", "pawns") < I("Baseliner", "", "failed"),
            "men, then women, then the kind's failures");
        C(rows[I("Baseliner", "", "failed")][5] == "1", "the failures written");
        C(I("Yttakin", "", "failed") >= 0 && I("Yttakin", "male", "pawns") < 0, "a kind that made nobody still shows its failures");
        C(I("Yttakin", "", "failed") < I("Kurin_Race", "female", "pawns") && rows[I("Kurin_Race", "female", "pawns")][1] == "Kurin_Race",
            "the kinds in the order counted, a race's kind with its race");
        C(rows[I("Kurin_Race", "female", "eyeGene")][4] == LooksCensusMath.None, "a gene nobody had counted as none");
        C(rows.All(r => r[3] == "pawns" || r[3] == "failed" || LooksCensusMath.Whats.Contains(r[3])), "nothing written the census doesn't name");

        C(LooksCensusMath.Quote("a,b") == "\"a,b\"" && LooksCensusMath.Quote("say \"hi\"") == "\"say \"\"hi\"\"\"" && LooksCensusMath.Quote(null) == ""
          && LooksCensusMath.Quote("plain") == "plain", "cells quoted only where they need it");
        string idx = LooksCensusMath.IndexLine("hair-01.png", 12, "hair", "VRE_Braids", "vanillaexpanded.vre", "braids, long", "braids", "long", "found");
        var ic = PortraitDeleteMath.Cells(idx, ',');
        C(ic.Count == LooksCensusMath.IndexColumns.Length && ic[0] == "hair-01.png" && ic[1] == "12" && ic[5] == "braids, long" && ic[8] == "found",
            "an index line has the index's columns, a label with a comma kept whole");
        C(ic.Skip(9).All(c => c == ""), "a style item's line leaves the people's and creatures' columns empty");
        C(LooksCensusMath.IndexColumns.Take(9).SequenceEqual(new[] { "sheet", "cell", "what", "defName", "mod", "label", "word", "measured", "texture" }),
            "the index's first nine columns as before, in their order (the catalogue's script and the Studio read them)");
        C(LooksCensusMath.IndexColumns.Distinct().Count() == LooksCensusMath.IndexColumns.Length, "no column twice");
        var fig = new LooksCensusMath.Figure
        {
            sex = "female", stage = "", skin = "dark", skinColour = "#5a3a28", build = "thin", bodyType = "Thin", head = "Female_AverageNormal",
            hair = "Long, wavy", hairColour = "black", scale = "85"
        };
        var bc = PortraitDeleteMath.Cells(LooksCensusMath.IndexLine("body-03.png", 5, LooksCensusMath.BodyWhat, "Yttakin", "ludeon.rimworld.biotech", "yttakin", "", "", "drawn", fig), ',');
        string Col(List<string> cells, string name) => cells[Array.IndexOf(LooksCensusMath.IndexColumns, name)];
        C(bc.Count == LooksCensusMath.IndexColumns.Length && Col(bc, "what") == "body" && Col(bc, "sex") == "female" && Col(bc, "skin") == "dark"
          && Col(bc, "skinColour") == "#5a3a28" && Col(bc, "build") == "thin" && Col(bc, "bodyType") == "Thin" && Col(bc, "head") == "Female_AverageNormal"
          && Col(bc, "hair") == "Long, wavy" && Col(bc, "hairColour") == "black" && Col(bc, "scale") == "85" && Col(bc, "stage") == "",
            "a person drawn whole: their sex, skin, build, head, hair and scale in their own columns");

        var dist = new LooksCensusMath.Tally();
        dist.Person("Baseliner", "Human", "male");
        dist.Add("Baseliner", "male", "skinColour", "light");
        dist.Person("Baseliner", "Human", "male");
        dist.Add("Baseliner", "male", "skinColour", "dark");
        dist.Person("Baseliner", "Human", "male");
        dist.Add("Baseliner", "male", "skinColour", "light");
        C(dist.Distinct("Baseliner", "male", "skinColour") == 2 && dist.Distinct("Baseliner", "female", "skinColour") == 0
          && dist.Distinct("Baseliner", "male", "body") == 0, "how many different values a kind and sex had");
    }

    // ---------------- The whole bodies and the creatures ----------------

    private static void Figures(Action<bool, string> C)
    {
        // Who is drawn: four of each kind and sex, spread over their skins and builds.
        var none = new List<(string skin, string build)>();
        C(LooksCensusMath.Takes(none, "light", "Male", 1, 3, 3), "the first person made is drawn");
        C(!LooksCensusMath.Takes(null, "light", "Male", 1, 3, 3), "nobody drawn into nothing");
        var one = new List<(string skin, string build)> { ("light", "Male") };
        C(!LooksCensusMath.Takes(one, "light", "Male", 2, 3, 3), "the same skin and build again not drawn while others are to be found");
        C(!LooksCensusMath.Takes(one, "dark", "Male", 2, 3, 3) && !LooksCensusMath.Takes(one, "light", "Thin", 2, 3, 3),
            "early on, a new skin with the same build (or the other way round) waits for one bringing both");
        C(LooksCensusMath.Takes(one, "dark", "Thin", 2, 3, 3), "a new skin and a new build drawn");
        C(LooksCensusMath.Takes(one, "dark", "Male", LooksCensusMath.SpreadRelax, 3, 3), "after a few tries one new skin will do");
        C(LooksCensusMath.Takes(one, "light", "Male", LooksCensusMath.SpreadTries, 3, 3), "after many tries anyone");
        C(LooksCensusMath.Takes(one, "light", "Thin", 2, 1, 3), "a kind of one skin: a new build is enough");
        C(LooksCensusMath.Takes(one, "dark", "Male", 2, 3, 1), "a kind of one build: a new skin is enough");
        C(LooksCensusMath.Takes(one, "light", "Male", 2, 1, 1), "a kind of one skin and one build: anyone, at once");
        var two = new List<(string skin, string build)> { ("light", "Male"), ("dark", "Thin") };
        C(LooksCensusMath.Takes(two, "dark", "Male", 3, 2, 2), "the skins and builds all drawn: a new pairing of them will do");
        C(!LooksCensusMath.Takes(two, "dark", "Thin", 3, 2, 2), "the skins and builds all drawn: not the same pairing twice early on");
        C(LooksCensusMath.Takes(two, "light", "Thin", LooksCensusMath.SpreadRelax, 3, 3), "after a few tries a new pairing will do");
        var four = new List<(string skin, string build)> { ("a", "A"), ("b", "B"), ("c", "C"), ("d", "D") };
        C(!LooksCensusMath.Takes(four, "e", "E", 20, 9, 9), "never more than four");
        C(LooksCensusMath.FiguresPer == 4 && LooksCensusMath.SpreadRelax < LooksCensusMath.SpreadTries && LooksCensusMath.MostTries > LooksCensusMath.SpreadTries,
            "four people, a few tries for a spread and some more for anyone");
        // Every group ends: by its tries, any choice is taken.
        bool ends = true;
        for (int skins = 1; skins <= 3; skins++)
        for (int builds = 1; builds <= 3; builds++)
        {
            var chosen = new List<(string skin, string build)>();
            for (int t = 1; t <= LooksCensusMath.MostTries && chosen.Count < LooksCensusMath.FiguresPer; t++)
                if (LooksCensusMath.Takes(chosen, "s" + t % skins, "b" + t % builds, t, skins, builds)) chosen.Add(("s" + t % skins, "b" + t % builds));
            ends &= chosen.Count == LooksCensusMath.FiguresPer;
        }
        C(ends, "four drawn within the tries, however few skins and builds a kind has");

        // A kind's body sheet.
        C(LooksCensusMath.BodySheetW == LooksCensusMath.SheetW && LooksCensusMath.BodySheetH(2) <= 2048 && LooksCensusMath.BodySheetH(0) == LooksCensusMath.BodySheetH(1),
            "a body sheet as wide as the others and small enough to read back");
        C(LooksCensusMath.BodySheetH(2) == 2 * LooksCensusMath.BodySheetH(1), "a kind of two sexes on a sheet twice as tall");
        bool inBody = true;
        var bodyCells = new HashSet<int>();
        for (int sex = 0; sex < 2; sex++)
        for (int person = 0; person < LooksCensusMath.FiguresPer; person++)
        {
            LooksCensusMath.BodyPlace(sex, person, out int cell, out int x, out int yTop);
            inBody &= x >= 0 && yTop >= 0 && x + LooksCensusMath.BodyCellW <= LooksCensusMath.BodySheetW && yTop + LooksCensusMath.BodyCellH <= LooksCensusMath.BodySheetH(2)
                      && bodyCells.Add(cell) && cell >= 1 && (sex == 0) == (yTop + LooksCensusMath.BodyCellH <= LooksCensusMath.BodySheetH(1));
        }
        C(inBody && bodyCells.Count == 2 * LooksCensusMath.FiguresPer, "every person in their cell, men above women, none shared");
        C(LooksCensusMath.FigX(3) + LooksCensusMath.FigW <= LooksCensusMath.BodyCellW - LooksCensusMath.Pad && LooksCensusMath.FigX(0) >= LooksCensusMath.Pad + LooksCensusMath.FaceBox
          && LooksCensusMath.FigX(1) - LooksCensusMath.FigX(0) >= LooksCensusMath.FigW, "the face and the four figures side by side within the cell");
        int wordsTop = LooksCensusMath.Pad + LooksCensusMath.FigH + 6;
        C(wordsTop + 3 * (LooksCensusMath.GlyphH + 2) <= LooksCensusMath.BodyCellH && LooksCensusMath.FaceBox <= LooksCensusMath.FigH,
            "three lines of words under the figures, within the cell");
        int bodyLine = (LooksCensusMath.BodyCellW - 2 * LooksCensusMath.Pad) / LooksCensusMath.Advance;
        C(LooksCensusMath.Pad + LooksCensusMath.TextWidth(new string('W', bodyLine), 1) <= LooksCensusMath.BodyCellW - LooksCensusMath.Pad, "a full line of a person's words fits the cell");
        C(LooksCensusMath.FigH > LooksCensusMath.FigW && LooksCensusMath.FigPerUnit * 1.5f <= LooksCensusMath.FigH && LooksCensusMath.FigViewH > LooksCensusMath.FigViewW,
            "a figure's box upright, a person's textures at their own pixels fitting it");
        C(LooksCensusMath.FigViewH * LooksCensusMath.FigPerUnit * LooksCensusMath.Supersample <= LooksCensusMath.MostCanvas, "a figure first drawn within the largest picture");

        // The creature sheets.
        C(LooksCensusMath.CreatureSheetW <= 2048 && LooksCensusMath.CreatureSheetH <= 2048 && LooksCensusMath.CreaturesPerSheet == LooksCensusMath.CreatureCols * LooksCensusMath.CreatureRows,
            "a creature sheet small enough to read back");
        C(LooksCensusMath.CreatureX(1) + LooksCensusMath.CreatureBox <= LooksCensusMath.CreatureCellW - LooksCensusMath.Pad, "facing south and east side by side within the cell");
        C(LooksCensusMath.Pad + LooksCensusMath.CreatureBox + 5 + 3 * (LooksCensusMath.GlyphH + 2) <= LooksCensusMath.CreatureCellH, "three lines of words under them");
        bool inCreature = true;
        var creatureSeen = new HashSet<(int, int)>();
        for (int i = 0; i < 2 * LooksCensusMath.CreaturesPerSheet + 3; i++)
        {
            LooksCensusMath.CreaturePlace(i, out int s, out int c, out int x, out int y);
            inCreature &= s == i / LooksCensusMath.CreaturesPerSheet && c >= 1 && c <= LooksCensusMath.CreaturesPerSheet && x + LooksCensusMath.CreatureCellW <= LooksCensusMath.CreatureSheetW
                          && y + LooksCensusMath.CreatureCellH <= LooksCensusMath.CreatureSheetH && creatureSeen.Add((s, c));
        }
        LooksCensusMath.CreaturePlace(LooksCensusMath.CreaturesPerSheet, out int s30, out int c30, out int x30, out int y30);
        C(inCreature && s30 == 1 && c30 == 1 && x30 == 0 && y30 == 0, "every creature in its cell, a full sheet going on to the next");
        C(Math.Abs(LooksCensusMath.CreatureView(1f, 1f) - 1.6f) < 1e-4 && Math.Abs(LooksCensusMath.CreatureView(2f, 4f) - 5.2f) < 1e-4
          && Math.Abs(LooksCensusMath.CreatureView(0f, 0f) - LooksCensusMath.CreatureView(1.5f, 1.5f)) < 1e-4
          && Math.Abs(LooksCensusMath.CreatureView(float.NaN, 1f) - LooksCensusMath.CreatureView(1.5f, 1.5f)) < 1e-4,
            "a creature's room by its drawing's size, an odd size read as an ordinary one");

        // Which pictures a creature gets.
        var looks = LooksCensusMath.CreatureLooks(new[] { "Deer|a", "Deer|a" }, new[] { "", "" }, true);
        C(looks.Count == 1 && looks[0].sex == "any" && looks[0].stages.SequenceEqual(new[] { 0, 1 }), "a creature drawn alike at every age and sex: one picture");
        looks = LooksCensusMath.CreatureLooks(new[] { "Fawn", "Stag", "Stag" }, new[] { "", "Doe", "Doe" }, true);
        C(looks.Count == 3 && looks[0].sex == "any" && looks[0].stages.SequenceEqual(new[] { 0 })
          && looks[1].sex == "male" && looks[1].stages.SequenceEqual(new[] { 1, 2 }) && looks[2].sex == "female" && looks[2].stages.SequenceEqual(new[] { 1, 2 }),
            "a fawn, then the stag and the doe apart (the ancient deer)");
        looks = LooksCensusMath.CreatureLooks(new[] { "Stag" }, new[] { "Doe" }, false);
        C(looks.Count == 1 && looks[0].sex == "any", "a race without sexes drawn once");
        looks = LooksCensusMath.CreatureLooks(new[] { "", "", "Adult" }, null, true);
        C(looks.Count == 3 && looks.All(l => l.stages.Count == 1), "stages without a drawing of their own each drawn");
        looks = LooksCensusMath.CreatureLooks(new string[0], null, true);
        C(looks.Count == 1 && looks[0].stages.SequenceEqual(new[] { 0 }), "a race with no stages read still drawn once");
        C(LooksCensusMath.CreatureLooks(null, null, false).Count == 1, "nothing read, one picture");

        // The age a creature is made at.
        var ages = new List<float> { 0f, 0.2f, 0.5f };
        C(Math.Abs(LooksCensusMath.StageAge(ages, 0) - 0.1f) < 1e-4 && Math.Abs(LooksCensusMath.StageAge(ages, 1) - 0.35f) < 1e-4, "the middle of a stage");
        C(LooksCensusMath.StageAge(ages, 2) > 0.5f && LooksCensusMath.StageAge(ages, 2) <= 0.75f + 1e-4, "a little past the start of the last");
        C(LooksCensusMath.StageAge(new List<float> { 0f, 18f }, 1) > 18f && LooksCensusMath.StageAge(new List<float> { 0f, 18f }, 1) < 23f, "a long-lived race's last stage not far past its start");
        C(LooksCensusMath.StageAge(ages, 9) == LooksCensusMath.StageAge(ages, 2) && LooksCensusMath.StageAge(ages, -1) == LooksCensusMath.StageAge(ages, 0)
          && LooksCensusMath.StageAge(null, 0) > 0f, "a stage out of range read as the nearest");

        C(Math.Abs(LooksCensusMath.Fit(200, 100, 100, 100, 1f) - 0.5f) < 1e-4 && LooksCensusMath.Fit(10, 10, 100, 100, 1f) == 1f
          && LooksCensusMath.Fit(0, 0, 50, 50, 2f) == 2f, "a picture fitted to its box, never past the most");
        C(LooksCensusMath.Scale(85.3f) == "85" && LooksCensusMath.Scale(-2f) == "0", "the scale whole");

        // The words in a cell.
        var f = new LooksCensusMath.Figure { sex = "male", skin = "light", skinColour = "#e0c8a8", build = "thin", bodyType = "Thin", head = "Male_AverageNormal", hair = "Mohawk", hairColour = "brown" };
        var pl = LooksCensusMath.PersonLines("Baseliner", "baseliner", f, 100);
        C(pl.Count == 3 && pl[0] == "Baseliner" && pl[1] == "male, light skin #e0c8a8, thin build (Thin)" && pl[2] == "head Male_AverageNormal, hair Mohawk (brown)",
            "a person's lines: the kind, then sex, skin and build, then head and hair");
        C(LooksCensusMath.PersonLines("Yttakin", "yttakin xeno", f, 100)[0] == "Yttakin - yttakin xeno", "the kind's label beside its name where it differs");
        var cut = LooksCensusMath.PersonLines("Baseliner", "baseliner", f, 20);
        C(cut.All(l => l.Length <= 20) && cut[1].EndsWith("~"), "a line too long cut, ending in a tilde");
        C(LooksCensusMath.PersonLines("Baseliner", null, new LooksCensusMath.Figure { sex = "none" }, 50).SequenceEqual(new[] { "Baseliner", "none", "" }), "what isn't known left out");
        var cl = LooksCensusMath.CreatureLines("Cat", "cat", new[] { "baby", "adult" }, "any", 40);
        C(cl.SequenceEqual(new[] { "Cat", "cat", "baby/adult" }), "a creature's lines: its name, its label, its ages");
        cl = LooksCensusMath.CreatureLines("DevDesigner_AncientDeer", "ancient deer", new[] { "adult" }, "male", 41);
        C(cl.SequenceEqual(new[] { "DevDesigner_AncientDeer", "ancient deer", "adult, male" }), "a creature drawn as one sex says so");
        cl = LooksCensusMath.CreatureLines("VAERoy_PheasantWithAVeryLongName_Extra", "pheasant", new[] { "adult" }, "female", 25);
        C(cl.Count == 3 && cl.All(l => l.Length <= 25) && cl[2] == "pheasant - adult, female", "a long name on two lines, the label and ages on the third");
    }

    // ---------------- A whole figure read back ----------------

    private static void Readback(Action<bool, string> C)
    {
        int w = 6, h = 5;
        var px = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            px[i * 4] = LooksCensusMath.BoxR;
            px[i * 4 + 1] = LooksCensusMath.BoxG;
            px[i * 4 + 2] = LooksCensusMath.BoxB;
        }
        C(!LooksCensusMath.Bounds(px, w, h, out _, out _, out _, out _), "nothing drawn on the ground");
        // A seen pixel at (2, 1) and one unlike the ground but clear at (4, 3).
        int a = At(w, h, 2, 1), b = At(w, h, 4, 3);
        px[a] = 200;
        px[a + 3] = 255;
        px[b] = 250;
        px[b + 1] = 250;
        C(LooksCensusMath.Bounds(px, w, h, out int x0, out int y0, out int x1, out int y1) && x0 == 2 && y0 == 1 && x1 == 4 && y1 == 3,
            "the drawn part found, a clear pixel unlike the ground counted");
        C(!LooksCensusMath.TouchesEdge(x0, y0, x1, y1, w, h) && LooksCensusMath.TouchesEdge(0, 1, 3, 3, w, h) && LooksCensusMath.TouchesEdge(1, 1, 3, h - 1, w, h),
            "a drawing reaching the edge told");
        C(!LooksCensusMath.Bounds(null, w, h, out _, out _, out _, out _) && !LooksCensusMath.Bounds(new byte[3], w, h, out _, out _, out _, out _), "no picture, nothing found");
        var flat = (byte[])px.Clone();
        LooksCensusMath.Flatten(flat, w, h, 1, 2, 3);
        C(flat[At(w, h, 0, 0)] == 1 && flat[At(w, h, 0, 0) + 2] == 3 && flat[a] == 200 && flat[b] == 250 && flat.Where((v, i) => i % 4 == 3).All(v => v == 255),
            "flattened: the ground in the box's colour, the drawing kept, every pixel opaque");
        var part = LooksCensusMath.Cut(px, w, h, x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        C(part.Length == 3 * 3 * 4 && part[At(3, 3, 0, 0)] == 200 && part[At(3, 3, 2, 2)] == 250, "the drawn part cut out, the right way up");
        var edge = LooksCensusMath.Cut(px, w, h, w - 1, h - 1, 3, 3);
        C(edge.Length == 36 && edge[At(3, 3, 1, 1) + 3] == 0 && edge[At(3, 3, 2, 2) + 3] == 0, "outside the picture cut clear");
        var sheet = new byte[8 * 8 * 4];
        LooksCensusMath.Paste(sheet, 8, 8, 6, 6, part, 3, 3);
        C(sheet[At(8, 8, 6, 6)] == 200 && sheet[At(8, 8, 6, 6) + 3] == 255 && sheet[At(8, 8, 7, 7) + 3] == 255, "pasted where it goes, opaque");
        LooksCensusMath.Paste(sheet, 8, 8, -5, -5, part, 3, 3);
        LooksCensusMath.Paste(sheet, 8, 8, 0, 0, new byte[4], 3, 3);
        C(sheet[At(8, 8, 0, 0) + 3] == 0, "a picture off the sheet, or too short, left out");
    }

    // ---------------- The contact sheets ----------------

    private static void Sheets(Action<bool, string> C)
    {
        C(LooksCensusMath.CellW == LooksCensusMath.Picture + 2 * LooksCensusMath.Pad && LooksCensusMath.PerSheet == LooksCensusMath.Cols * LooksCensusMath.Rows,
            "a cell holds its picture and its padding");
        C(LooksCensusMath.SheetW <= 2048 && LooksCensusMath.SheetH <= 2048, "a sheet small enough for any graphics card to read back");
        C(LooksCensusMath.SheetsFor(0) == 0 && LooksCensusMath.SheetsFor(1) == 1 && LooksCensusMath.SheetsFor(LooksCensusMath.PerSheet) == 1
          && LooksCensusMath.SheetsFor(LooksCensusMath.PerSheet + 1) == 2, "the sheets a kind needs");
        LooksCensusMath.Place(0, out int s0, out int c0, out int x0, out int y0);
        C(s0 == 0 && c0 == 1 && x0 == 0 && y0 == 0, "the first picture top left, cell 1");
        LooksCensusMath.Place(LooksCensusMath.Cols + 1, out int s1, out int c1, out int x1, out int y1);
        C(s1 == 0 && c1 == LooksCensusMath.Cols + 2 && x1 == LooksCensusMath.CellW && y1 == LooksCensusMath.CellH, "cells by rows");
        LooksCensusMath.Place(LooksCensusMath.PerSheet, out int s2, out int c2, out int x2, out int y2);
        C(s2 == 1 && c2 == 1 && x2 == 0 && y2 == 0, "a full sheet goes on to the next");
        bool inside = true;
        var seen = new HashSet<(int, int, int)>();
        for (int i = 0; i < 3 * LooksCensusMath.PerSheet; i++)
        {
            LooksCensusMath.Place(i, out int s, out int c, out int x, out int y);
            inside &= x >= 0 && y >= 0 && x + LooksCensusMath.CellW <= LooksCensusMath.SheetW && y + LooksCensusMath.CellH <= LooksCensusMath.SheetH
                      && c >= 1 && c <= LooksCensusMath.PerSheet && seen.Add((s, x, y)) && s == i / LooksCensusMath.PerSheet;
        }
        C(inside, "every cell on its sheet, none shared");
        // The label band: two lines of the def name at scale 1 under the picture, inside the cell.
        int perLine = (LooksCensusMath.CellW - 6) / LooksCensusMath.Advance;
        C(3 + LooksCensusMath.TextWidth(new string('W', perLine), 1) <= LooksCensusMath.CellW - 3, "a full label line fits the cell's width");
        C(LooksCensusMath.Pad + LooksCensusMath.Picture + 4 + 2 * (LooksCensusMath.GlyphH + 2) <= LooksCensusMath.CellH, "two label lines fit under the picture");

        C(LooksCensusMath.SheetName("hair", 0) == "hair-01.png" && LooksCensusMath.SheetName("tattoo", 11) == "tattoo-12.png", "the sheets' names");
        C(LooksCensusMath.SheetWhats.All(w => LooksCensusMath.IsSheetFile(LooksCensusMath.SheetName(w, 0)) && LooksCensusMath.IsSheetFile(LooksCensusMath.SheetName(w, 120))),
            "every sheet the census writes is one it clears before the next");
        C(!LooksCensusMath.IsSheetFile("index.csv") && !LooksCensusMath.IsSheetFile("hair-1.png") && !LooksCensusMath.IsSheetFile("hair-01.png.bak")
          && !LooksCensusMath.IsSheetFile("P_Someone-01.png") && !LooksCensusMath.IsSheetFile("looks-census.csv") && !LooksCensusMath.IsSheetFile(null)
          && !LooksCensusMath.IsSheetFile("../hair-01.png"), "nothing else in the folder taken for a sheet");
    }

    // ---------------- The pixel font and the labels ----------------

    private static long Glyph(char c)
    {
        long v = 0;
        for (int r = 0; r < LooksCensusMath.GlyphH; r++)
        for (int k = 0; k < LooksCensusMath.GlyphW; k++)
            v = v << 1 | (LooksCensusMath.Lit(c, r, k) ? 1L : 0L);
        return v;
    }

    private static void Font(Action<bool, string> C)
    {
        const string defChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-.";
        C(defChars.All(LooksCensusMath.HasGlyph), "a glyph for every character of a def name");
        C("()#?~/:+,'= ".All(LooksCensusMath.HasGlyph), "a glyph for the notes' and the measures' characters");
        string all = defChars + "()#?~/:+,'=";
        C(all.Select(Glyph).Distinct().Count() == all.Length, "every glyph its own");
        C(all.All(c => Glyph(c) != 0), "every glyph drawn");
        C(Glyph(' ') == 0, "a space blank");
        C(Glyph('é') == Glyph('?') && !LooksCensusMath.HasGlyph('é'), "a character the font lacks drawn as a question mark");
        C(!LooksCensusMath.Lit('A', -1, 0) && !LooksCensusMath.Lit('A', 0, LooksCensusMath.GlyphW) && !LooksCensusMath.Lit('A', LooksCensusMath.GlyphH, 0),
            "nothing outside a glyph");
        C(LooksCensusMath.Lit('_', LooksCensusMath.GlyphH - 1, 0) && !LooksCensusMath.Lit('_', 0, 0) && LooksCensusMath.Lit('-', 3, 2) && !LooksCensusMath.Lit('-', 6, 2),
            "the glyphs the right way up");
        C(LooksCensusMath.Lit('I', 0, 2) && LooksCensusMath.Lit('l', 0, 1) && !LooksCensusMath.Lit('l', 0, 4), "I and l told apart");
        C(LooksCensusMath.TextWidth("ab", 1) == 11 && LooksCensusMath.TextWidth("ab", 2) == 22 && LooksCensusMath.TextWidth("", 3) == 0, "a text's width");

        C(LooksCensusMath.LabelLines("Afro", 25).SequenceEqual(new[] { "Afro" }), "a short name on one line");
        var l1 = LooksCensusMath.LabelLines("VRE_Androids_LongBraidedHairWithBeads", 25);
        C(l1.Count == 2 && l1.All(l => l.Length <= 25), "a long name on two lines, each within the line");
        C(l1[0] == "VRE_Androids_LongBraided" && l1[1] == "HairWithBeads", "split where a word begins, not in a word");
        var l2 = LooksCensusMath.LabelLines("Hair_Short_Messy", 12);
        C(l2[0] == "Hair_Short" && l2[1] == "_Messy" && string.Concat(l2) == "Hair_Short_Messy", "split at an underscore, nothing lost");
        var l3 = LooksCensusMath.LabelLines(new string('x', 70), 25);
        C(l3.Count == 2 && l3[0].Length == 25 && l3[1].Length == 25 && l3[1].EndsWith("~"), "a name too long for two lines ends in a tilde");
        C(LooksCensusMath.LabelLines(null, 25).SequenceEqual(new[] { "" }) && LooksCensusMath.LabelLines("abc", 1).Count == 0, "no name, and no room");
    }

    // ---------------- The pixels ----------------

    private static int At(int w, int h, int x, int yTop) => ((h - 1 - yTop) * w + x) * 4;

    private static void Pixels(Action<bool, string> C)
    {
        int w = 10, h = 8;
        var px = new byte[w * h * 4];
        LooksCensusMath.Fill(px, w, h, 2, 1, 3, 2, 10, 20, 30);
        C(px[At(w, h, 2, 1)] == 10 && px[At(w, h, 2, 1) + 1] == 20 && px[At(w, h, 4, 2) + 2] == 30 && px[At(w, h, 4, 2) + 3] == 255, "a filled rectangle, top down");
        C(px[At(w, h, 5, 1) + 3] == 0 && px[At(w, h, 2, 3) + 3] == 0 && px[At(w, h, 1, 1) + 3] == 0, "nothing outside it");
        C(px[(7 * w + 2) * 4 + 3] == 0 && px[((h - 2) * w + 2) * 4 + 3] == 255, "rows stored from the foot, as the graphics card reads them");
        LooksCensusMath.Fill(px, w, h, -5, -5, 100, 100, 1, 1, 1);
        C(px.Where((b, i) => i % 4 == 3).All(b => b == 255), "a rectangle past the edges clipped, not thrown");

        var fr = new byte[w * h * 4];
        LooksCensusMath.Frame(fr, w, h, 1, 1, 5, 4, 9, 9, 9);
        C(fr[At(w, h, 1, 1) + 3] == 255 && fr[At(w, h, 5, 4) + 3] == 255 && fr[At(w, h, 3, 1) + 3] == 255 && fr[At(w, h, 3, 2) + 3] == 0, "a frame, its inside left");

        var tx = new byte[40 * 10 * 4];
        LooksCensusMath.Letters(tx, 40, 10, 1, 1, "A_", 1, 200, 200, 200);
        C(tx[At(40, 10, 1 + 2, 1) + 3] == 255 && tx[At(40, 10, 1 + 6, 1 + 6) + 3] == 255 && tx[At(40, 10, 1 + 6, 1) + 3] == 0, "letters drawn where the glyphs are lit");

        // A picture laid over: by its alpha, tinted.
        var dst = new byte[2 * 1 * 4];
        LooksCensusMath.Fill(dst, 2, 1, 0, 0, 2, 1, 100, 100, 100);
        var src = new byte[] { 200, 200, 200, 255, 200, 100, 0, 128 };
        LooksCensusMath.Over(dst, 2, 1, 0, 0, src, 2, 1, 0.5f, 1f, 1f);
        C(dst[0] == 100 && dst[1] == 200 && dst[2] == 200, "an opaque pixel replaces, tinted");
        // Under 100,100,100; over 200,100,0 tinted half in red (100,100,0), half clear: 100,100,50.
        C(Math.Abs(dst[4] - 100) <= 1 && Math.Abs(dst[5] - 100) <= 1 && Math.Abs(dst[6] - 50) <= 1 && dst[7] == 255, "a half-clear pixel mixed half and half");
        var under = (byte[])dst.Clone();
        LooksCensusMath.Over(dst, 2, 1, 0, 0, new byte[] { 255, 0, 0, 0, 255, 0, 0, 0 }, 2, 1, 1f, 1f, 1f);
        C(dst.SequenceEqual(under), "a clear pixel leaves what is under it");
        LooksCensusMath.Over(dst, 2, 1, 0, 0, new byte[3], 2, 1, 1f, 1f, 1f);
        LooksCensusMath.Over(dst, 2, 1, 5, 5, src, 2, 1, 1f, 1f, 1f);
        C(dst.SequenceEqual(under), "a short or misplaced picture leaves the sheet as it was");
        var tall = new byte[1 * 3 * 4];
        var col = new byte[] { 1, 1, 1, 255, 2, 2, 2, 255, 3, 3, 3, 255 };   // rows from the foot: 1 at the foot, 3 at the top
        LooksCensusMath.Over(tall, 1, 3, 0, 0, col, 1, 3, 1f, 1f, 1f);
        C(tall.SequenceEqual(col), "a picture laid the right way up");

        var grey = new byte[16 * 4];
        var coloured = new byte[16 * 4];
        for (int i = 0; i < 16; i++)
        {
            grey[i * 4] = grey[i * 4 + 1] = grey[i * 4 + 2] = (byte)(100 + i * 5);
            grey[i * 4 + 3] = 255;
            coloured[i * 4] = 220;
            coloured[i * 4 + 1] = (byte)(i < 4 ? 220 : 60);
            coloured[i * 4 + 2] = 40;
            coloured[i * 4 + 3] = 255;
        }
        C(LooksCensusMath.IsGrey(grey) && !LooksCensusMath.IsGrey(coloured), "a pale mask told from a picture in its own colours");
        C(LooksCensusMath.IsGrey(null) && LooksCensusMath.IsGrey(new byte[16]), "no picture, or a clear one, counts as a mask");
        var faint = (byte[])coloured.Clone();
        for (int i = 0; i < 16; i++) faint[i * 4 + 3] = 30;
        C(LooksCensusMath.IsGrey(faint), "pixels hardly drawn don't count");

        // The hair's shape from its front texture (PortraitLibraryMath.HairFromShape, as the portraits measure it).
        PortraitHairStyle? Shape(int reachRows)
        {
            int s = LooksCensusMath.Picture;
            var m = new byte[s * s * 4];
            for (int y = 0; y < reachRows; y++)
            for (int x = s / 4; x < s * 3 / 4; x++)
                m[At(s, s, x, y) + 3] = 255;
            return PortraitLibraryMath.HairFromShape(LooksCensusMath.RowsFromTop(m, s, s), s);
        }
        C(Shape(0) == PortraitHairStyle.Bald, "nothing drawn is bald");
        C(Shape(LooksCensusMath.Picture * 2 / 5) == PortraitHairStyle.Short, "hair to the brow is short");
        C(Shape((int)(LooksCensusMath.Picture * 0.65f)) == PortraitHairStyle.Medium, "hair to the jaw is medium");
        C(Shape((int)(LooksCensusMath.Picture * 0.9f)) == PortraitHairStyle.Long, "hair past the jaw is long");
        var rows = LooksCensusMath.RowsFromTop(new byte[] { 0, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0, 0, 0, 0, 0, 0 }, 2, 2);
        C(rows.Length == 2 && Math.Abs(rows[1] - 2f) < 1e-4 && rows[0] == 0f, "the rows counted from the top, the foot row last");
        C(LooksCensusMath.RowsFromTop(new byte[3], 2, 2) == null && LooksCensusMath.RowsFromTop(null, 2, 2) == null, "nothing to measure");
    }

    // ---------------- The catalogue's words against the game's ----------------

    /// <summary>A table of the looks catalogue (docs/portrait-art/catalogue), its rows by column.</summary>
    internal static List<Dictionary<string, string>> Table(string root, string name)
    {
        var rows = new List<Dictionary<string, string>>();
        string path = Path.Combine(root, "docs", "portrait-art", "catalogue", name + ".csv");
        if (!File.Exists(path)) return rows;
        var lines = File.ReadAllLines(path);
        if (lines.Length == 0) return rows;
        var head = PortraitDeleteMath.Cells(lines[0].TrimStart('﻿'), ',');
        foreach (var line in lines.Skip(1))
        {
            if (line.Length == 0) continue;
            var cells = PortraitDeleteMath.Cells(line, ',');
            var row = new Dictionary<string, string>();
            for (int i = 0; i < head.Count; i++) row[head[i]] = i < cells.Count ? cells[i] : "";
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>
    /// Hair colours at the edges of the words, each with its word: the same list stands in Tools/PortraitArt/
    /// test_portrait_catalogue.py (HAIR_COLOUR_EDGES), so the game's PortraitFolderMath.HairWord and the catalogue's
    /// catalogue_words.hair_word give the same word for each.
    /// </summary>
    internal static readonly (string hex, string word, string what)[] HairColourEdges =
    {
        ("#bf5656", "red", "the game's bright red gene (Hair_BrightRed: a true red hue, saturation 0.55)"),
        ("#db1d1d", "red", "Alpha Genes' deep red"),
        ("#bd6f39", "red", "Vanilla Races Expanded's Gauranlen hair (a strong ginger, 24.5 degrees, 0.70)"),
        ("#a8481e", "red", "a strong copper red"),
        ("#c05070", "red", "a deep pinkish red (343 degrees, 0.58)"),
        ("#84532f", "brown", "the game's reddish brown (Hair_ReddishBrown: 25.4 degrees)"),
        ("#996040", "light brown", "an auburn brown of 0.58 at 22 degrees"),
        ("#8c4a3a", "brown", "an auburn of 0.59 at 12 degrees"),
        ("#824c4e", "brown", "Alpha Genes' ocular hair, a muted rose brown (0.42)"),
        ("#8c5d5a", "brown", "a fungoid's rose taupe (0.36)"),
        ("#f48f76", "blond", "a fungoid's salmon (12 degrees, pale)"),
        ("#594030", "brown", "a plain brown"),
        ("#e373ff", "purple", "the game's light purple"),
        ("#bf5695", "pink", "the game's pink gene"),
        ("#48c928", "green", "the game's light green gene (Hair_LightGreen, 108 degrees)"),
        ("#698e5b", "green", "Alpha Genes' pale green, a muted sage (0.36)"),
        ("#bd8531", "orange", "the game's orange gene (Hair_LightOrange: 36 degrees, 0.74)"),
        ("#ea9b0f", "orange", "Alpha Genes' deep orange"),
        ("#c19255", "light brown", "a sandy blonde (34 degrees, 0.56)"),
        ("#f4b459", "blond", "a pale orange, as light as a strawberry blond (0.64)"),
        ("#fde968", "blond", "Alpha Genes' golden (52 degrees)"),
        ("#6b3d10", "brown", "a dark, strong brown (30 degrees, 0.85, too dark for orange)")
    };

    private static void CatalogueWords(string root, Action<bool, string> C)
    {
        List<string> Tags(Dictionary<string, string> r) => r["styleTags"].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        var hairs = Table(root, "hairs");
        C(hairs.Count > 50, "the hairs table is there");
        int wrong = 0;
        foreach (var r in hairs)
        {
            var game = PortraitLibraryMath.HairFromDef(r["defName"], r["label"], r["texPath"], Tags(r));
            bool ok = r["wordFrom"] == "texture" ? game == null : game?.ToString().ToLowerInvariant() == r["word"];
            if (!ok && wrong++ < 5) C(false, "hair " + r["defName"] + ": the table says " + r["word"] + " (" + r["wordFrom"] + "), the game " + game);
        }
        C(wrong == 0, "every hair's word as the game reads it from its words, or measured where its words don't say");
        C(hairs.Where(r => r["wordFrom"] == "tags").All(r => PortraitLibraryMath.HairFromWords(PortraitLibraryMath.Tokens(r["defName"], r["label"], r["texPath"]))
                                                               ?.ToString().ToLowerInvariant() != r["word"]),
            "a hair marked as worded by its tags reads otherwise without them");
        var byName = hairs.ToDictionary(r => r["defName"]);
        var bald = hairs.Where(r => r["word"] == "bald").Select(r => r["defName"]).OrderBy(x => x, StringComparer.Ordinal).ToList();
        // Bald by their own words, or measured bald on the player's census (6 December 2026) where the picture shows a shaved or
        // bare head (a buzz, a shaved head with a knot or stripes, a saurid's bare head with ridges).
        var byWords = bald.Where(d => byName[d]["wordFrom"] == "words").ToList();
        var measuredBald = bald.Where(d => byName[d]["wordFrom"] != "words").ToList();
        C(byWords.SequenceEqual(new[] { "Bald", "PatchyShave", "RoughShave", "Shaved" })
          && measuredBald.All(d => byName[d]["wordFrom"] == "texture" && byName[d]["measured"] == "bald"
                                   && new[] { "shaved", "buzzed", "bare", "ridges" }.Any(w => byName[d]["looks"].Contains(w))),
            "only the hairless styles read bald: by their own words, or measured so where the picture shows a shaved or bare head (" + string.Join(", ", bald) + ")");
        var geneHairs = hairs.Where(r => r["defName"].StartsWith("VRE_", StringComparison.Ordinal) && Tags(r).Contains("Shaved")).ToList();
        C(geneHairs.Count == 47 && geneHairs.All(r => r["word"] != "bald"),
            "Vanilla Races Expanded's 47 gene hairs with the game's Shaved tags are not bald (" + geneHairs.Count + ")");
        C(byName.TryGetValue("VRE_FoliageHairPixie", out var pixie) && pixie["word"] == "short" && pixie["wordFrom"] == "words", "the phytokins' pixie cut short, by its name");
        C(byName.TryGetValue("VHE_Frida", out var frida) && frida["wordFrom"] == "texture", "Vanilla Hair Expanded's Frida by its texture's shape");
        C(byName.TryGetValue("Elder", out var elder) && elder["word"] == "short" && byName.TryGetValue("Scatman", out var scat) && scat["word"] == "short",
            "the game's Elder and Scatman, balding with hair at the sides: short");

        var beards = Table(root, "beards");
        C(beards.Count > 10, "the beards table is there");
        wrong = 0;
        foreach (var r in beards)
        {
            var game = PortraitLibraryMath.BeardFromDef(r["defName"], r["label"], r["texPath"], Tags(r), r["noGraphic"] == "yes");
            if (game.ToString().ToLowerInvariant() != r["word"] && wrong++ < 5)
                C(false, "beard " + r["defName"] + ": the table says " + r["word"] + ", the game " + game);
        }
        C(wrong == 0, "every beard's word as the game reads it");
        var moustaches = beards.Where(r => r["word"] == "moustache").Select(r => r["defName"]).OrderBy(x => x, StringComparer.Ordinal).ToList();
        C(moustaches.SequenceEqual(new[] { "BeardFurskinMoustache", "FurskinCurlyMoustache", "Machete", "Moustache" }),
            "the moustaches read moustache, the folder Beards/ aside (" + string.Join(", ", moustaches) + ")");

        var bodies = Table(root, "bodies");
        // Body types have no label of their own in the player's mods: the game reads the def name.
        C(bodies.Count >= 5 && bodies.All(r => PortraitLibraryMath.BuildFromWords(PortraitLibraryMath.Tokens(r["defName"])).ToString().ToLowerInvariant() == r["word"]),
            "every body's build as the game reads it");

        foreach (var name in new[] { "hairColours", "skinColours" })
        {
            var t = Table(root, name);
            C(t.Count > 5 && t.All(r => r["colour"].Length == 0 || PortraitLibraryMath.TryColour(r["colour"], out _)), name + ": every colour readable");
        }
        int colours = 0;
        wrong = 0;
        foreach (var r in Table(root, "hairColours").Where(r => PortraitLibraryMath.TryColour(r["colour"], out _)))
        {
            PortraitLibraryMath.TryColour(r["colour"], out var c);
            colours++;
            if (PortraitFolderMath.HairWord(c) != r["word"] && wrong++ < 5)
                C(false, "hair colour " + r["defName"] + ": " + r["word"] + " in the table, " + PortraitFolderMath.HairWord(c) + " by the game");
        }
        // The genes' forced hair colours as lookGenes.csv words them: "hair colour #bf5656 (red)".
        foreach (var r in Table(root, "lookGenes"))
            foreach (Match m in Regex.Matches(r["forces"], @"hair colour (#[0-9a-f]{6}) \(([^)]*)\)"))
            {
                PortraitLibraryMath.TryColour(m.Groups[1].Value, out var c);
                colours++;
                if (PortraitFolderMath.HairWord(c) != m.Groups[2].Value && wrong++ < 5)
                    C(false, "lookGenes " + r["defName"] + ": hair colour " + m.Groups[1].Value + " " + m.Groups[2].Value + " in the table, " + PortraitFolderMath.HairWord(c) + " by the game");
            }
        C(colours > 60 && wrong == 0, "every hair colour of hairColours.csv and lookGenes.csv: catalogue_words.hair_word's word is the game's (" + colours + ")");
        var hairRed = Table(root, "hairColours").FirstOrDefault(r => r["defName"] == "Hair_BrightRed");
        C(hairRed != null && hairRed["colour"] == "#bf5656" && hairRed["word"] == "red", "the game's own bright red hair gene reads red");
        foreach (var (hex, word, what) in HairColourEdges)
        {
            PortraitLibraryMath.TryColour(hex, out var c);
            C(PortraitFolderMath.HairWord(c) == word, "hair colour " + hex + ", " + what + ": " + word + " (the game: " + PortraitFolderMath.HairWord(c) + ")");
        }
        string pyTest = File.ReadAllText(Path.Combine(root, "Tools", "PortraitArt", "test_portrait_catalogue.py"));
        C(HairColourEdges.All(e => pyTest.Contains("('" + e.hex + "', '" + e.word + "')")), "the same edge colours and words in the catalogue's own tests");
        string words = File.ReadAllText(Path.Combine(root, "Tools", "PortraitArt", "catalogue_words.py"));
        string folder = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "Faces", "PortraitFolderMath.cs"));
        C(words.Contains("    if (h < 25 or h > 340) and s > 0.6 or (h < 10 or h > 340) and s > 0.5:\n        return 'red'")
          && folder.Contains("if ((h < 25f || h > 340f) && s > 0.6f || (h < 10f || h > 340f) && s > 0.5f) return \"red\";"),
            "red read by the same rule in the game and in catalogue_words.hair_word, line for line");
        C(words.Contains("    if 150 <= h <= 340 and s > 0.25 or 70 <= h < 150 and s > 0.3:\n        return hue_word(c)")
          && folder.Contains("if (h >= 150f && h <= 340f && s > 0.25f || h >= 70f && h < 150f && s > 0.3f) return HueWord(c);")
          && words.Contains("    if 25 <= h < 45 and s > 0.7 and v > 0.6:\n        return 'orange'")
          && folder.Contains("if (h >= 25f && h < 45f && s > 0.7f && v > 0.6f) return \"orange\";"),
            "green and orange hair read by the same rules in the game and in catalogue_words.hair_word, line for line");
        foreach (var r in Table(root, "skinColours").Where(r => r["source"] != "hair colour" && PortraitLibraryMath.TryColour(r["colour"], out _)))
        {
            PortraitLibraryMath.TryColour(r["colour"], out var c);
            if (PortraitFolderMath.SkinWord(c) != r["word"])
            {
                C(false, "skin colour " + r["defName"] + ": " + r["word"] + " in the table, " + PortraitFolderMath.SkinWord(c) + " by the game");
                break;
            }
        }

        var kinds = Table(root, "kinds").Select(r => r["kind"]).ToHashSet();
        var kl = Table(root, "kindLooks");
        C(kl.Count > 0 && kl.All(r => kinds.Contains(r["kind"])), "kindLooks names only the kinds of kinds.csv");
        C(kl.All(r => r["sex"] == "male" || r["sex"] == "female"), "kindLooks per sex");
        var lookWhats = new[] { "hair", "beard", "head", "body", "faceTattoo", "bodyTattoo", "hairColour", "skinColour", "eyes" };
        C(kl.All(r => lookWhats.Contains(r["what"])), "kindLooks's things are the nine looks");
        C(kl.GroupBy(r => (r["kind"], r["sex"], r["what"])).All(g => g.Count() == 1), "one kindLooks row for each kind, sex and thing");
        var named = new Dictionary<string, HashSet<string>>
        {
            ["hair"] = hairs.Select(r => r["defName"]).ToHashSet(),
            ["beard"] = beards.Select(r => r["defName"]).ToHashSet(),
            ["head"] = Table(root, "heads").Select(r => r["defName"]).ToHashSet(),
            ["body"] = bodies.Select(r => r["defName"]).ToHashSet(),
        };
        int unknown = 0;
        foreach (var r in kl.Where(r => named.ContainsKey(r["what"]) && r["may"] != "*" && r["may"].Length > 0))
            foreach (var part in r["may"].Split(';'))
            {
                string def = part.Split('=')[0];
                if (def != "others" && def != "none" && !named[r["what"]].Contains(def) && unknown++ < 5)
                    C(false, "kindLooks " + r["kind"] + " " + r["sex"] + " " + r["what"] + " allows " + def + ", not in its table");
            }
        C(unknown == 0, "what a kind may have is in the tables");
        C(kl.Where(r => r["may"] != "*" && r["may"].Contains("=")).All(r =>
        {
            double sum = r["may"].Split(';').Sum(p => double.TryParse(p.Split('=').Last(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0);
            return sum > 0.97 && sum < 1.03;
        }), "a kind's shares add up to the whole");
    }

    // ---------------- The seams ----------------

    private static void Seams(string root, Action<bool, string> C)
    {
        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        string census = Code("UI/Faces/LooksCensus.cs");
        string make = census.Substring(census.IndexOf("private static Pawn Make(", StringComparison.Ordinal));
        make = make.Substring(0, make.IndexOf("private void Count(", StringComparison.Ordinal));
        C(make.Contains("forceGenerateNewPawn: true") && make.Contains("canGeneratePawnRelations: false") && make.Contains("colonistRelationChanceFactor: 0f"),
            "people made new, with no relations to anyone");
        C(make.Contains("DevelopmentalStage.Adult") && make.Contains("allowPregnant: false") && make.Contains("forbidAnyTitle: true") && make.Contains("dontGiveWeapon: true"),
            "grown-ups only, no pregnancies, titles or weapons");
        C(make.Contains("fixedGender: sex") && make.Contains("forcedXenotype: k.xenotype"), "each made of its kind and the sex its turn wants");
        C(!census.Contains("GenSpawn") && !census.Contains(".SpawnSetup(") && !census.Contains("PassToWorld(p, PawnDiscardDecideMode.KeepForever"), "nobody spawned or kept");
        string discard = census.Substring(census.IndexOf("private static void Discard(Pawn p)", StringComparison.Ordinal));
        discard = discard.Substring(0, discard.IndexOf("// ---------------- The end", StringComparison.Ordinal));
        C(discard.IndexOf("ClearAllRelations", StringComparison.Ordinal) >= 0 && discard.IndexOf("ClearAllRelations", StringComparison.Ordinal) < discard.IndexOf("Arrivals.Discard(p)", StringComparison.Ordinal),
            "each person's relations cleared, then the person discarded");
        C(Regex.Matches(census, @"Discard\(p\);").Count >= 2 && census.Contains("worldBefore.Contains(p.thingIDNumber)"),
            "anyone the generator left in the world since the census began discarded too");
        C(census.Contains("f.leader == p"), "a faction's leader never discarded");
        C(census.Contains("forcePause = true") && census.Contains("absorbInputAroundWindow = true"), "the game paused while it counts");
        C(census.Contains("PortraitStore.Run(") && census.Contains("PortraitDeleteMath.WriteSafely("), "the files written on a worker, safely");
        C(census.Contains("LooksCensusMath.IsSheetFile("), "only the census's own sheets cleared before a new one");
        C(census.Contains("public override void PreClose()") && census.Contains("stopped = true"), "stopped, or closed, it writes what it has");
        C(census.Contains("FrameBudgetMs"), "a frame's work kept short");
        // The first census stopped at its first sheet (6 December 2026): a texture handed to the graphics card can't be
        // encoded, so the sheet is encoded from a readable one, and one sheet or picture that fails doesn't stop the count.
        string flush = census.Substring(census.IndexOf("private void FlushSheet()", StringComparison.Ordinal));
        flush = flush.Substring(0, flush.IndexOf("private void SheetFailed(", StringComparison.Ordinal));
        C(flush.Contains("PortraitGpu.Png(") && !flush.Contains("PortraitGpu.Make(") && !flush.Contains("EncodeToPNG"), "a sheet encoded from a readable picture");
        C(flush.Contains("catch (Exception e)") && flush.Contains("SheetFailed(name, e)") && flush.Contains("SheetFailed(name, ex)") && !flush.Contains("error ="),
            "a sheet that can't be encoded or written noted, and the census goes on");
        string store = Code("UI/Faces/PortraitStore.cs");
        string png = store.Substring(store.IndexOf("public static byte[] Png(", StringComparison.Ordinal));
        png = png.Substring(0, png.IndexOf("public static Texture2D Make(", StringComparison.Ordinal));
        C(png.Contains("Apply(false, false)") && png.Contains("EncodeToPNG()") && png.Contains("Destroy(tex)"), "the encoder keeps its texture readable and destroys it after");
        C(Regex.IsMatch(census, @"try\s*\{\s*Draw\(it, x, yTop\);\s*\}\s*catch") && census.Contains("itemsFailed++"), "one picture that can't be drawn left out, the rest drawn");
        C(census.Contains("step = it.what + \" \" + it.defName;") && census.Contains("step = k.name;") && census.Contains("\"; at \" + step"),
            "a stop names the picture or kind it was at");
        C(LooksCensusMath.Why("IndexOutOfRangeException", "Index was outside the bounds of the array.") == "IndexOutOfRangeException: Index was outside the bounds of the array."
          && LooksCensusMath.Why("IOException", "The disk is full.") == "The disk is full." && LooksCensusMath.Why("NullReferenceException", "") == "NullReferenceException",
            "an error said with its kind where the message alone says too little");
        C(!Regex.IsMatch(census, @"PortraitReader\.\w+\("), "the census reads the defs itself, not through the portraits' reader");
        C(!Regex.IsMatch(census, @"new Color\(") && LooksCensusMath.SkinTint.Length == 3 && LooksCensusMath.HairTint.Length == 3 && LooksCensusMath.InkTint.Length == 3
          && LooksCensusMath.NoTint.All(v => v == 1f), "the sheets' tints plain numbers in the census's rules, not colours of the window");
        string helpers = Code("Happenings/HappeningHelpers.cs");
        C(helpers.Contains("public static void Discard(Pawn p)") && helpers.Contains("RemoveAndDiscardPawnViaGC(p)"), "Arrivals.Discard removes the person for good");

        // The whole bodies and the creatures (the player, 6 December 2026): made, drawn as on the map, discarded.
        string figures = Code("UI/Faces/LooksCensusFigures.cs");
        C(census.Contains("public partial class Dialog_LooksCensus") && figures.Contains("public partial class Dialog_LooksCensus"), "the bodies and creatures part of the census's window");
        C(!figures.Contains("GenSpawn") && !figures.Contains(".SpawnSetup(") && !figures.Contains("PassToWorld(") && !figures.Contains("Find.WorldPawns.Add"),
            "no person or creature drawn is placed on a map or kept in the world");
        string Method(string src, string head, string next)
        {
            int i = src.IndexOf(head, StringComparison.Ordinal);
            if (i < 0) return "";
            int j = src.IndexOf(next, i + head.Length, StringComparison.Ordinal);
            return j < 0 ? src.Substring(i) : src.Substring(i, j - i);
        }
        string nextBody = Method(figures, "private void NextBody()", "private static LooksCensusMath.Figure FigureOf(");
        C(Regex.IsMatch(nextBody, @"finally\s*\{\s*Discard\(p\);\s*\}") && Regex.IsMatch(nextBody, @"catch \(Exception e\)\s*\{[^}]*Discard\(p\);\s*return;"),
            "every person made to be drawn discarded, drawn or not, whatever goes wrong");
        C(nextBody.Contains("p = Make(g.kind, g.gender,"), "the people drawn made as the census makes those it counts");
        string nextCreature = Method(figures, "private void NextCreature()", "private static string StageWord(");
        C(Regex.IsMatch(nextCreature, @"finally\s*\{\s*Discard\(p\);\s*\}") && nextCreature.IndexOf("p = MakeCreature(", StringComparison.Ordinal) > nextCreature.IndexOf("try", StringComparison.Ordinal),
            "every creature made discarded, drawn or not");
        string makeCreature = Method(figures, "private static Pawn MakeCreature(", "private string DrawCreature(");
        C(makeCreature.Contains("forceGenerateNewPawn: true") && makeCreature.Contains("canGeneratePawnRelations: false") && makeCreature.Contains("allowPregnant: false")
          && makeCreature.Contains("PawnGenerator.GeneratePawn(") && makeCreature.Contains("fixedBiologicalAge: age"), "a creature made new, without relations or a pregnancy, at an age in its stage");
        string shoot = Method(figures, "private static byte[] Shoot(", "private static Shot Fitted(");
        C(shoot.Contains("Find.PawnCacheRenderer.RenderPawn(p, rt, new Vector3(camX, 0f, camZ), zoom, 0f, rot, true, false, clothes, portrait)"),
            "drawn by the game's own renderer, with the head and without headgear");
        C(Regex.IsMatch(shoot, @"finally\s*\{[^}]*camera\.backgroundColor = was;[^}]*RenderTexture\.active = active;[^}]*ReleaseTemporary\(rt\)[^}]*Destroy\(read\)"),
            "the camera's ground, the active picture and the borrowed textures given back");
        string drawPerson = Method(figures, "private string DrawPerson(", "private void DrawFace(");
        C(drawPerson.Contains("Rot4.South : Rot4.East") && drawPerson.Contains("v < 2") && drawPerson.Contains("DrawFace(p,"),
            "a person facing south and east, clothed and bare, with their face");
        C(Method(figures, "private string DrawCreature(", "// ----").Contains("Rot4.South") && Method(figures, "private string DrawCreature(", "// ----").Contains("Rot4.East"),
            "a creature facing south and east");
        C(census.Contains("writesPending <= MostWaiting") && figures.Contains("private const int MostWaiting"), "drawing waits while sheets wait to be written");
        C(census.Contains("NextBody()") && census.Contains("NextCreature()") && figures.Contains("if (stopped) Finish();") && nextCreature.Contains("if (stopped ||"),
            "the bodies and creatures drawn after the count, and stopped like it");
        C(!Regex.IsMatch(figures, @"new Color\(") && !Regex.IsMatch(figures, @"PortraitReader\.\w+\("), "the figures' colours the census's own numbers, its defs read itself");
        C(figures.Contains("noKindRaces.Add(r)") && figures.Contains("\"nokind\""), "a creature the game can't make named in the index without a picture");

        string catalog = Code("UI/SettingsCatalog.cs"), window = Code("UI/SettingsWindow.cs");
        C(catalog.Contains("Action(\"portraitLooksCensus\", \"CC_Settings_PortraitLooksCensus\", \"CC_SetTip_PortraitLooksCensus\", \"CC_SetNote_PortraitLooksCensus\")"),
            "the setting's row in the portraits' settings");
        C(window.Contains("case \"portraitLooksCensus\":") && window.Contains("LooksCensus.CanRun(out string why)") && window.Contains("LooksCensus.Open()"),
            "the button opens the census, greyed with its reason when it can't");
        C(census.Contains("[DebugAction(\"Rimfolk\", \"Portraits: count the looks\""), "the debug action");
        C(FramedWindowsMath.Keys.Any(k => k.key == "LooksCensus"), "the window's frame");

        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Portraits.xml"));
        var used = Regex.Matches(census + figures + catalog,"\"(CC_(?:LooksCensus|Settings_PortraitLooksCensus|SetTip_PortraitLooksCensus|SetNote_PortraitLooksCensus|SetWhy_NoGameLooks)\\w*)\"")
            .Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.Count >= 20, "the census's words found in its code");
        foreach (var k in used) C(keyed.Contains("<" + k + ">"), "the word " + k + " in Rimfolk_Portraits.xml");
        C(Regex.Matches(keyed, "<(CC_LooksCensus_\\w+)>").Cast<Match>().All(m => used.Contains(m.Groups[1].Value)), "no census word left unused");

        // The script reads the census's own words.
        string py = File.ReadAllText(Path.Combine(root, "Tools", "PortraitArt", "looks_census.py"));
        string Block(string name)
        {
            int i = py.IndexOf(name + " = {", StringComparison.Ordinal);
            return i < 0 ? "" : py.Substring(i, py.IndexOf('}', i) - i);
        }
        var censusWhats = Regex.Matches(Block("CENSUS_WHAT"), "\\[([^\\]]*)\\]").Cast<Match>()
            .SelectMany(m => Regex.Matches(m.Groups[1].Value, "'(\\w+)'").Cast<Match>().Select(x => x.Groups[1].Value)).ToList();
        C(censusWhats.Count >= 8 && censusWhats.All(LooksCensusMath.Whats.Contains), "the script's tables read things the census writes");
        var kindCensus = Regex.Matches(Block("KIND_CENSUS"), "'\\w+': '(\\w+)'").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        C(kindCensus.Count == 9 && kindCensus.All(LooksCensusMath.Whats.Contains), "kindLooks reads things the census writes");
        C(py.Contains("'" + LooksCensusMath.SheetsFolder + "', 'index.csv'") && LooksCensusMath.IndexFile == "index.csv", "the script finds the sheets' index beside the census");
        C(new[] { "sheet", "cell", "what", "defName", "measured" }.All(LooksCensusMath.IndexColumns.Contains), "the index has the columns the script reads");
        C(LooksCensusMath.SheetWhats.All(w => py.Contains("'" + w + "')")), "the script reads every kind of sheet");
        C(py.Contains("def read_index(") && py.Contains("== '" + LooksCensusMath.CreatureWhat + "'") && py.Contains("('nokind', 'error')"),
            "the script keeps the bodies and creatures out of the tables and names the creatures not drawn");
        C(new[] { LooksCensusMath.BodyWhat, LooksCensusMath.CreatureWhat }.All(w => LooksCensusMath.IsSheetFile(LooksCensusMath.SheetName(w, 0)) && LooksCensusMath.IsSheetFile(LooksCensusMath.SheetName(w, 99))),
            "the body and creature sheets cleared before a new census, as the others");
        C(py.Contains("what not in ('run', 'failed')") && py.Contains("what == 'pawns'"), "the script skips the run and failure lines and takes the people made");
    }
}
