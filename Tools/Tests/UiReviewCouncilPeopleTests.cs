using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of the looks of the council window's People pages and This week (the player, 3 December 2026: "please review all
/// the current uis you have created for improvements like these"; docs/ui-review/council-people.md). What it changed, held
/// here so a later change can't quietly undo it: the People table's trust as a bar from the middle with the week's move as a
/// mark, strain as a bar with its bands' starts (no number in brackets), a wish's patience as a bar and a promise's mark, a
/// story's stages as marks; This week's mood beside a name as a small bar with its break lines; the Moods page's sources as
/// chips with little bars; the Bonds page's vendettas by their people's icon in its colour and their debt as marks, a nemesis
/// by their face or their kind's picture; the Faiths page's memes by their own icons, its cards in their faith's colour drawn
/// under their contents (they covered them in Rimfolk's own look), the colony's faiths as one bar of shares; the Renown
/// page's people by their portraits, how far each name carries as marks, the people of their best-known deed by its icon,
/// those with no name yet as small portraits. The arithmetic is CouncilPeopleLooksMath's (UI/CouncilPeopleLooksMath.cs).
/// </summary>
public static class UiReviewCouncilPeopleTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the People pages' looks: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Raw(string rel) => File.ReadAllText(Path.Combine(src, rel));
        // The code without its comments: a form named in a comment is not a form drawn.
        string Code(string rel) => Regex.Replace(Raw(rel), @"//[^\n]*", "");
        string kit = Code("UI/UiKitCouncilPeople.cs");
        string table = Code("UI/PeopleTable.cs"), week = Code("UI/WeekPanel.cs"), weekModel = Code("UI/WeekModel.cs"), inbox = Code("UI/InboxProviders.cs");
        string moods = Code("Moods/MoodsPanel.cs"), bonds = Code("UI/SocialPanel.cs"), faiths = Code("UI/FaithsPanel.cs"), renown = Code("UI/RenownPage.cs");

        // ================= The arithmetic =================

        CouncilPeopleLooksMath.TrustSpan(0f, out float f0, out float t0);
        CouncilPeopleLooksMath.TrustSpan(100f, out float f1, out float t1);
        CouncilPeopleLooksMath.TrustSpan(-50f, out float f2, out float t2);
        CouncilPeopleLooksMath.TrustSpan(250f, out float f3, out float t3);
        C(f0 == 0.5f && t0 == 0.5f && f1 == 0.5f && t1 == 1f && f2 == 0.25f && t2 == 0.5f && f3 == 0.5f && t3 == 1f,
            "trust fills from the middle: right for trust, left for bitterness, held to the bar");
        C(CouncilPeopleLooksMath.TrustLow == -100f && CouncilPeopleLooksMath.TrustHigh == 100f, "trust's bar runs -100 to 100, as trust is held (Standing.cs)");
        C(Raw("Standing.cs").Contains("trust = Mathf.Clamp(trust + delta, -100f, 100f);"), "trust is still held to -100 and 100");
        C(CouncilPeopleLooksMath.StrainTicks.SequenceEqual(new[] { HeartMath.BandStart(StrainBand.Strained), HeartMath.BandStart(StrainBand.Worn), HeartMath.BandStart(StrainBand.Breaking) }),
            "the strain bar's ticks are where the heart's bands begin");
        C(CouncilPeopleLooksMath.StrainFill(62f) == 0.62f && CouncilPeopleLooksMath.StrainFill(140f) == 1f && CouncilPeopleLooksMath.StrainFill(-3f) == 0f, "strain fills to a hundred");
        C(CouncilPeopleLooksMath.PatienceLeft(30, 120) == 0.25f && CouncilPeopleLooksMath.PatienceLeft(-5, 120) == 0f && CouncilPeopleLooksMath.PatienceLeft(10, 0) == 0f
          && CouncilPeopleLooksMath.PatienceLeft(200, 120) == 1f, "a wish's patience is the share of its time left");
        bool marksFit = true;
        foreach (int stages in new[] { 1, 3, 5, 6, 8, 12, 20 })
            foreach (float width in new[] { 80f, 100f, 160f, 260f })
            {
                CouncilPeopleLooksMath.StageMarks(stages, width, out float size, out float step);
                float span = (stages - 1) * step + size;
                if (size <= 0f || step <= 0f || span > Math.Max(size, width * 0.5f) + size + 0.01f) marksFit = false;
            }
        C(marksFit, "a story's marks fit in half its cell, however many stages, at every width the table gives");
        CouncilPeopleLooksMath.StageMarks(4, 160f, out float s4, out float st4);
        CouncilPeopleLooksMath.StageMarks(10, 160f, out float s10, out float st10);
        C(s4 == 7f && st4 == 11f && s10 == 5f && st10 <= 8f, "a short story's marks roomy, a long one's smaller");
        C(CouncilPeopleLooksMath.ReachMarks == 3 && CouncilPeopleLooksMath.ReachLit(RenownBand.Unknown) == 0 && CouncilPeopleLooksMath.ReachLit(RenownBand.Town) == 1
          && CouncilPeopleLooksMath.ReachLit(RenownBand.Region) == 2 && CouncilPeopleLooksMath.ReachLit(RenownBand.Peoples) == 3 && CouncilPeopleLooksMath.ReachLit(RenownBand.Infamous) == 2,
            "how far a name carries: none at home only, then the town, the region, the peoples; the infamous across the region");
        var shares = CouncilPeopleLooksMath.Shares(new[] { 9, 3, 1 }, 300f, 10f);
        C(shares.Length == 3 && Math.Abs(shares.Sum() - 300f) < 0.01f && shares[0] > shares[1] && shares[1] > shares[2] && shares[2] >= 10f - 0.01f,
            "the faiths' shares fill the bar by their believers, the smallest still wide enough to see");
        var tiny = CouncilPeopleLooksMath.Shares(new[] { 200, 1, 1 }, 200f, 12f);
        C(tiny[1] >= 12f - 0.01f && tiny[2] >= 12f - 0.01f && Math.Abs(tiny.Sum() - 200f) < 0.01f, "a lone believer's faith keeps its least width beside a large one");
        var crowded = CouncilPeopleLooksMath.Shares(new[] { 1, 1, 1, 1, 1 }, 30f, 10f);
        C(crowded.All(x => Math.Abs(x - 6f) < 0.01f), "too many faiths for the least width share the bar evenly");
        C(CouncilPeopleLooksMath.Shares(new int[0], 100f, 10f).Length == 0 && CouncilPeopleLooksMath.Shares(new[] { 0, 0 }, 100f, 10f).Sum() == 0f, "no believers, no shares");
        C(CouncilPeopleLooksMath.Widest(new[] { -12f, 4f, 0.6f }) == 12f && CouncilPeopleLooksMath.SourceShare(-12f, 12f) == 1f && CouncilPeopleLooksMath.SourceShare(4f, 12f) == 4f / 12f
          && CouncilPeopleLooksMath.SourceShare(3f, 0f) == 0f, "each mood source's bar is its size against the largest");
        C(CouncilPeopleLooksMath.Paid(2, 3) == 2 && CouncilPeopleLooksMath.Paid(5, 3) == 3 && CouncilPeopleLooksMath.Paid(-1, 3) == 0, "a vendetta's marks: those paid, never more than settle it");
        C(Raw("Secrets/Vendettas.cs").Contains("public const int KillsToSettle = 3;"), "a vendetta still settles at three");
        C(File.ReadAllText(Path.Combine(root, "Tools", "Tests", "Tests.csproj")).Contains("UI/CouncilPeopleLooksMath.cs"), "the arithmetic is linked into the tests");
        C(!Regex.IsMatch(Raw("UI/CouncilPeopleLooksMath.cs"), @"using (RimWorld|Verse|UnityEngine)"), "the arithmetic has no game types");

        // ================= The kit's small forms =================

        C(kit.Contains("public static void CentredBar(") && kit.Contains("r.center.x - 0.5f"), "a bar from the middle, with its middle marked");
        C(kit.Contains("public static void TickedBar(") && kit.Contains("public static void MoodBar(") && kit.Contains("UiKit.Soon") && kit.Contains("UiKit.Sour"),
            "a bar with ticks, and a mood bar with its minor and major break lines");
        C(kit.Contains("public static float Marks(") && kit.Contains("public static float StageMarks(") && kit.Contains("var c = i < at ? UiKit.Done : i == at ? UiKit.Gold : UiKit.Dim;"),
            "marks, and stages as the kit's steps draw them: done, gold where it is, quiet ahead");
        C(kit.Contains("public static void ShareBar(") && kit.Contains("CouncilPeopleLooksMath.ShareIconFrom") && kit.Contains("TooltipHandler.TipRegion(seg, p.tip)"),
            "shares of one bar, each with its icon where it fits and its tooltip");
        C(kit.Contains("public static float SourceChip(") && kit.Contains("CentredBar(bar,") && kit.Contains("UiKit.OwnLook"), "a mood source as a chip with its little bar, in either look");
        C(kit.Contains("public static float Faces(") && Regex.IsMatch(kit, @"UiKit\.PawnChip\([^;]*link: true"), "people as small portraits with their names, links to their cards");
        C(!Regex.IsMatch(kit, @"new Color\(|DefDatabase|\.Where\(|\.Select\("), "the kit's forms make no colour and search nothing while drawing");

        // ================= People → Table =================

        C(table.Contains("case Col.Trust:") && table.Contains("DrawTrust(cr, row, ref cell)") && table.Contains("CouncilPeopleLooksMath.TrustSpan(row.trust, out float from, out float to)")
          && table.Contains("UiKitCouncilPeople.CentredBar("), "trust: its word, and a bar from the middle under it");
        C(table.Contains("row.trendDown ? Icons.TrendDown : Icons.TrendUp") && table.Contains("CouncilPeopleLooksMath.TrendShownFrom"), "trust's week's move as an arrow and its number beside the bar");
        C(table.Contains("if (row.leaving)") && table.Contains("\"CC_Trust_Leaving\""), "someone leaving still says so in words");
        C(table.Contains("sub = leaving ? \"CC_Trust_Leaving\"") && table.Contains(": null,") && !table.Contains(": trust.ToString(\"0\")")
          && Code("UI/PeopleTable.cs").Contains("st.trust.ToString(\"0\")"), "trust's bare number left the cell; its tooltip keeps it");
        C(table.Contains("DrawStrain(cr, row, ref cell)") && table.Contains("UiKitCouncilPeople.TickedBar(") && table.Contains("CouncilPeopleLooksMath.StrainFill(row.strain)")
          && table.Contains("StrainTicks"), "strain: a bar to a hundred with ticks where its bands begin");
        C(!table.Contains("\" (\" + h.strain.ToString(\"0\") + \")\"") && table.Contains("HeartView.StrainTip(p, h)"), "strain's number in brackets left the cell; its tooltip says it");
        C(table.Contains("HeartView.StrainedColor, 0.55f"), "strain's bar in its band's colour, faint below strained, as the Mood tab's meter");
        C(table.Contains("DrawWish(cr, row, ref cell)") && table.Contains("UiKit.Bar(new Rect(x, cr.y + 27f") && table.Contains("Icons.Promise, UiKit.Gold")
          && table.Contains("CouncilPeopleLooksMath.PatienceLeft("), "a wish: its patience as a bar in the colour of how near it runs out, a promise's mark");
        C(table.Contains("\"CC_Week_Left\"") && table.Contains("\"CC_PromisedTag\""), "the wish's time left and promise in words in its tooltip");
        C(table.Contains("DrawStory(cr, row, ref cell)") && table.Contains("UiKitCouncilPeople.StageMarks(") && table.Contains("row.stageName"),
            "a personal story: a mark for each stage, the one now lit, with the stage's name");
        C(table.Contains("if (row.hasStrain) DrawStrain") && table.Contains("if (row.patience >= 0f) DrawWish") && table.Contains("if (row.stage >= 0) DrawStory"),
            "without a heart, a wish or a story, the cell is its plain dash as before");
        C(Regex.IsMatch(table, @"row\.strainWordWidth = UiKit\.KeptWidth\(") && !Regex.IsMatch(Regex.Match(table, @"private static void DrawStrain[\s\S]*?\n        }").Value, @"Translate\(|CalcSize"),
            "the strain word measured with the rows, not each frame");

        // ================= This week =================

        C(weekModel.Contains("public float meter = -1f, meterMinor = -1f, meterMajor = -1f;") && weekModel.Contains("public Color meterColor"), "a row of This week can carry a mood bar");
        C(inbox.Contains("meter = mood,") && inbox.Contains("meterMinor = minor,") && inbox.Contains("meterMajor = major,"), "How people are: someone near a break shows their mood as a bar with the break lines");
        C(week.Contains("UiKitCouncilPeople.MoodBar(bar, row.meter, row.meterMinor, row.meterMajor, row.meterColor)") && week.Contains("CouncilPeopleLooksMath.WeekMoodBar * 2.5f"),
            "the bar beside the note, and only where the line keeps room for its words");
        C(Code("UI/FollowWords.cs").Contains("WeekModel.MoodMeter(row, pawn, mood);") && weekModel.Contains("internal static void BreakLines(Pawn p, out float minor, out float major)"),
            "the people followed show their mood as the same bar, from the same break lines");
        C(kit.Contains("private static void BreakLine(") && kit.Contains("UiKit.Ground, 0.85f"), "the break lines keep a dark edge, so they show over a fill of their own colour");
        C(week.Contains("UiKit.Picture(face, row.pawn, row.faction") && week.Contains("UiKit.StepsLine(second, row.steps, row.step)"), "the rows' portraits, peoples and steps kept");

        // ================= People → Moods =================

        C(moods.Contains("y += DrawSources(r, y, w);") && moods.Contains("UiKitCouncilPeople.SourceChip(") && moods.Contains("CouncilPeopleLooksMath.SourceShare("),
            "where the moods come from as chips, each with its little bar against the largest");
        C(moods.Contains("r.sourceParts.Add(") && Regex.IsMatch(moods, @"private static Report Build\(\)[\s\S]*?sourceParts\.Add"), "the sources worked out with the report, once a second");
        C(moods.Contains("if (r.sourceParts.Count == 0) return UiKit.Paragraph(0f, y, w, r.sources"), "the sentence stays as the chips' tooltip and where no chip shows");
        C(moods.Contains("UiKit.DaysLineWithWord(") && moods.Contains("MoodView.DrawBar("), "the week's line and the mood bars kept");

        // ================= People → Bonds =================

        C(bonds.Contains("v.faction?.def?.FactionIcon") && bonds.Contains("v.faction.Color") && bonds.Contains("BaseContent.BadTex"),
            "a vendetta's people by their own icon in their colour, none where it has none");
        C(bonds.Contains("UiKitCouncilPeople.Marks(") && bonds.Contains("Vendetta.KillsToSettle") && bonds.Contains("\"CC_UiRevCP_VendettaPaid\""), "an open vendetta's debt as marks, its count on hover");
        C(bonds.Contains("v.settled ? v.LineKey : v.kidnapped ? \"CC_UiRevCP_VendettaTaken\" : \"CC_UiRevCP_Vendetta\""), "its line without the count the marks show; a settled one's as before");
        C(bonds.Contains("NemesisPicture(") && bonds.Contains("UiKit.Portrait(r, who, ring") && bonds.Contains("Widgets.DefIcon(r.ContractedBy(3f), kind)")
          && bonds.Contains("Icons.Nemesis, ring") && bonds.Contains("!who.Discarded"), "a nemesis by their face, a beast by its kind's picture, the mark when neither can be drawn");
        C(bonds.Contains("t.a, color, 1f, FaceTurn.Right") && bonds.Contains("UiKit.Bar(new Rect(bx, r.y + 10f, barW, 8f), t.strength / 100f, color)"), "the bonds' faces and strength bars kept");

        // ================= People → Faiths =================

        C(faiths.Contains("new UiKit.PillSpec(meme.LabelCap, icon != null ? Color.white : UiKit.Info, icon, meme.description)") && faiths.Contains("var icon = meme.Icon;")
          && faiths.Contains("icon == BaseContent.BadTex ? null : icon"), "each meme by its own picture in its own colours, a plain pill where it has none");
        int box = faiths.IndexOf("UiKit.Card(new Rect(x, y, w, was), card.color, false, false);", StringComparison.Ordinal);
        int content = faiths.IndexOf("float cy = y + Pad;", StringComparison.Ordinal);
        C(box > 0 && content > box && !faiths.Contains("UiKit.Card(new Rect(x, y, w, cy - y)"), "a faith's card is drawn under its contents (it covered them in Rimfolk's own look), in its colour");
        C(faiths.Contains("cardHeights[key] = cy - y;") && faiths.Contains("cardHeights.TryGetValue(key, out float was)"), "its height from the pass before, kept by the faith");
        C(faiths.Contains("if (m.cards.Count > 1) y += DrawShares(m, y, w);") && faiths.Contains("UiKitCouncilPeople.ShareBar(") && faiths.Contains("CouncilPeopleLooksMath.Shares(m.counts")
          && faiths.Contains("Mathf.Abs(m.sharesFor - w) > 0.5f"), "with more than one faith, the colony's shares as one bar, worked out again only when the width changes");
        C(faiths.Contains("icon = card.icon, tip = card.name + \"\\n\" + card.countText"), "each share by its faith's colour and icon, its name and believers on hover");
        C(faiths.Contains("UiKit.Portrait(face, p, color)") && faiths.Contains("UiKit.Bar(new Rect(x + 8f, y + Face + 18f"), "the believers' faces and certainty bars kept");

        // ================= People → Renown =================

        C(renown.Contains("UiKit.Portrait(face, n.pawn,") && renown.Contains("Cards.Open(n.thing)"), "each named person by their portrait, a link to their card");
        C(renown.Contains("UiKitCouncilPeople.Marks(x, r.y + 14f, CouncilPeopleLooksMath.ReachMarks, n.reach") && renown.Contains("CouncilPeopleLooksMath.ReachLit(band)")
          && renown.Contains("\"CC_UiRevCP_RenownReach\""), "how far their name carries as three marks, in words on hover");
        C(renown.Contains("n.infamous ? UiKit.Sour : UiKit.Gold"), "the infamous in the bad colour");
        C(renown.Contains("Refs.Faction(k.abroad.people)") && renown.Contains("UiKit.FactionChip(x, r.y + 3f, n.people"), "the people of their best-known deed by its icon in its colour");
        C(renown.Contains("UiKitCouncilPeople.Faces(8f, y, w - 16f, m.unnamed)") && renown.Contains("public readonly List<Pawn> unnamed"), "those with no name yet as small portraits with their names");
        C(renown.Contains("KnownAs.Line(k)") && renown.Contains("KnownAs.Details(p, k)"), "the one name and its details as before");

        // ================= Words =================

        string mine = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_CouncilPeople.xml"));
        var keys = Regex.Matches(mine, @"<(CC_UiRevCP_\w+)>([^<]*)</\1>").Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        var used = Regex.Matches(kit + table + week + inbox + moods + bonds + faiths + renown, "\"(CC_UiRevCP_\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.Count >= 6 && used.All(keys.ContainsKey), "every new word the pages use is in the group's own file");
        C(keys.Keys.All(used.Contains), "every word in the group's file is used");
        C(keys.Values.All(v => !v.Contains("—") && !v.Contains("!")), "no em dash or exclamation mark in the new words");
        C(keys["CC_UiRevCP_Vendetta"].Contains("{0}") && keys["CC_UiRevCP_Vendetta"].Contains("{1}") && keys["CC_UiRevCP_Vendetta"].Contains("{2}") && !keys["CC_UiRevCP_Vendetta"].Contains("{3}"),
            "the vendetta's line names who, against whom and for whom, its count left to the marks");

        // ================= The gods stay unseen =================

        C(!Regex.IsMatch(kit + Raw("UI/CouncilPeopleLooksMath.cs") + mine, @"\b[Gg]ods?\b|\b[Ff]avou?r\b"), "nothing new names a god or shows a favour");

        // ================= The preview =================

        string preview = File.ReadAllText(Path.Combine(root, "Tools", "ui_review_council_people_preview.py"));
        C(File.Exists(Path.Combine(root, "docs", "ui-review-council-people-preview.png")) && preview.Contains("from preview_icons import") && preview.Contains("SkinMath.cs"),
            "a preview of the pages, drawn in the house style with the game's own icons where it can fetch them");
        C(File.Exists(Path.Combine(root, "docs", "ui-review", "council-people.md")), "the verdicts are written down");
        return n;
    }
}
