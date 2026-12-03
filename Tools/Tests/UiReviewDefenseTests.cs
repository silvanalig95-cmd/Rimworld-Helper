using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The looks review of the Defense window (docs/ui-review/defense.md; the player, 3 December 2026: "please review all the
/// current uis you have created for improvements like these", "ideally always use existing game images when possible"):
/// the Defenses page's gaps as rows with marks and a state pill, the threats and peoples by the game's own pictures, who
/// fights as a bar and faces, what stands as chips of the colony's own buildings, a line's verdict as a pill, its aim by its
/// picture and its strength by its parts, the plans' pieces as chips; the planner's costs as chips with have and need; the
/// Hired help cards' steps and the hunted by their faces, the work's own icons in their colours and the chips in both looks.
/// The numbers in DefenseLooksMath.
/// </summary>
public static class UiReviewDefenseTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "defense looks: " + what);
        }

        // ================= The numbers =================

        C(DefenseLooksMath.GapMarks(0.42f) == 4 && DefenseLooksMath.GapMarks(0.04f) == 1 && DefenseLooksMath.GapMarks(1f) == 10 && DefenseLooksMath.GapMarks(1.7f) == 10,
            "a gap's marks: how many raids in ten pass it, at least one, at most ten");
        C(DefenseLooksMath.GapMarks(0f) == 0 && DefenseLooksMath.GapMarks(float.NaN) == 0, "a gap no raid passes has no mark lit");
        bool sameAsSentence = true;
        for (int i = 1; i <= 100; i++)
        {
            float share = i / 100f;
            int sentence = Math.Max(1, (int)Math.Round(share * 10f));
            if (DefenseLooksMath.GapMarks(share) != Math.Min(10, sentence)) sameAsSentence = false;
        }
        C(sameAsSentence, "the marks count what the gap's sentence says (its tooltip), rounded the same way");
        C(DefenseLooksMath.GapState(true, true) == DefenseLooksMath.GapLine && DefenseLooksMath.GapState(false, true) == DefenseLooksMath.GapGate
          && DefenseLooksMath.GapState(false, false) == DefenseLooksMath.GapOpen, "a gap's pill: held by a line before a gate, open otherwise");

        C(DefenseLooksMath.FightKind(true, true) == DefenseLooksMath.Ranged && DefenseLooksMath.FightKind(true, false) == DefenseLooksMath.Melee
          && DefenseLooksMath.FightKind(false, true) == DefenseLooksMath.Unarmed, "how a colonist fights: a ranged weapon, a melee one, or none");
        var fw = DefenseLooksMath.FightWidths(3, 2, 1, 300f);
        C(Near(fw.Sum(), 300f) && Near(fw[0], 150f) && Near(fw[1], 100f) && Near(fw[2], 50f), "who fights as one bar: each way's share of its width");
        var fw2 = DefenseLooksMath.FightWidths(1, 1, 1, 100f);
        C(Near(fw2.Sum(), 100f) && fw2.All(v => v >= 33f), "the bar's parts add up to its width, rounding given to the last");
        var fw3 = DefenseLooksMath.FightWidths(0, 4, 0, 120f);
        C(fw3[0] == 0f && Near(fw3[1], 120f) && fw3[2] == 0f, "one way of fighting fills the bar");
        C(DefenseLooksMath.FightWidths(0, 0, 0, 120f).All(v => v == 0f) && DefenseLooksMath.FightWidths(2, 1, 0, 0f).All(v => v == 0f), "no fighters, no parts");

        var (p, t, tr, raid) = DefenseLooksMath.StrengthShares(200f, 100f, 50f, 1f, 400f);
        C(Near(p, 0.25f) && Near(t, 0.125f) && Near(tr, 0.0625f) && Near(raid, 0.5f), "a line's strength by its parts: shares of twice the raids, the raids' mark at the middle");
        var (p2, t2, tr2, raid2) = DefenseLooksMath.StrengthShares(900f, 300f, 0f, 1f, 400f);
        C(Near(p2 + t2 + tr2, 1f) && Near(raid2, 400f / 1200f), "a line that holds more than twice the raids fills the bar, the raids' mark moved left");
        var (p3, _, _, raid3) = DefenseLooksMath.StrengthShares(100f, 0f, 0f, 1f, 0f);
        C(Near(p3, 1f) && raid3 == 0f, "no raids yet: a full bar and no mark, as before");
        C(DefenseLooksMath.StrengthShares(0f, 0f, 0f, 1f, 0f) == (0f, 0f, 0f, 0f), "nothing at all: an empty bar, no division by nothing");
        var input = new DefenseLineMath.StrengthIn { fighters = new List<float> { 120f, 90f, 60f }, positions = 2, turretWorth = 140f, traps = 6, killbox = true, closed = true };
        var st = DefenseLineMath.Strength(input);
        float raidNow = 500f;
        var (sp, sturret, strap, sraid) = DefenseLooksMath.StrengthShares(st.people, st.turrets, st.traps, st.factor, raidNow);
        float whole = Math.Max(st.total, raidNow * 2f);
        C(Near(sp + sturret + strap, Math.Min(1f, st.total / whole)) && Near(sp + sturret + strap, Math.Min(1f, st.total / (raidNow * 2f))),
            "the parts add up to the line's own total, the fill the old single bar showed");
        C(Near(sraid, raidNow / whole) && (st.total > raidNow * 2f || Near(sraid, 0.5f)),
            "the raids' mark where the old tick was, moved left only for a line that holds more than twice the raids");
        var (ep, et, etr, eraid) = DefenseLooksMath.StrengthShares(st.people, st.turrets, st.traps, st.factor, st.total);
        C(Near(eraid, 0.5f) && Near(ep + et + etr, 0.5f), "a line as strong as the raids: its parts to the middle, the raids' mark there, as the old tick");

        C(DefenseLooksMath.VerdictTone(2) == DefenseLooksMath.ToneHolds && DefenseLooksMath.VerdictTone(1) == DefenseLooksMath.ToneHolds
          && DefenseLooksMath.VerdictTone(0) == DefenseLooksMath.ToneClose && DefenseLooksMath.VerdictTone(-1) == DefenseLooksMath.ToneBad, "a verdict's tone as the card's edge has it");
        C(DefenseLooksMath.VerdictKey(2) == "CC_UiDef_Verdict_Well" && DefenseLooksMath.VerdictKey(1) == "CC_UiDef_Verdict_Holds" && DefenseLooksMath.VerdictKey(0) == "CC_UiDef_Verdict_Close"
          && DefenseLooksMath.VerdictKey(-1) == "CC_UiDef_Verdict_Weak" && DefenseLooksMath.VerdictKey(-5) == "CC_UiDef_Verdict_Weak", "a verdict's word for each of its four answers");
        C(DefenseLooksMath.VerdictKey(DefenseLineMath.Verdict(160f, 100f)) == "CC_UiDef_Verdict_Well" && DefenseLooksMath.VerdictKey(DefenseLineMath.Verdict(110f, 100f)) == "CC_UiDef_Verdict_Holds"
          && DefenseLooksMath.VerdictKey(DefenseLineMath.Verdict(80f, 100f)) == "CC_UiDef_Verdict_Close" && DefenseLooksMath.VerdictKey(DefenseLineMath.Verdict(40f, 100f)) == "CC_UiDef_Verdict_Weak",
            "the verdict's words follow DefenseLineMath.Verdict's answers");

        C(DefenseLooksMath.StandKinds.SequenceEqual(new[] { "wall", "door", "turret", "cover", "trap", "embrasure", "mortar" }), "what stands: the kinds in the order shown");
        C(DefenseLooksMath.ShowsNone("wall") && DefenseLooksMath.ShowsNone("trap") && !DefenseLooksMath.ShowsNone("mortar") && !DefenseLooksMath.ShowsNone("turret"),
            "walls, doors, cover and traps always shown (as the page always said them), the rest only when some stand");
        C(DefenseLooksMath.Most(new List<(string, int)> { ("granite", 3), ("wood", 7), ("steel", 7) }) == "wood", "the commonest building of a kind; on a tie the first counted");
        C(DefenseLooksMath.Most(new List<(string, int)>()) == null && DefenseLooksMath.Most<string>(null) == null, "none counted: none, the base game's fallback then");
        C(DefenseLooksMath.WallTone(0.8f) == DefenseLooksMath.ToneHolds && DefenseLooksMath.WallTone(0.5f) == DefenseLooksMath.ToneClose && DefenseLooksMath.WallTone(0.1f) == DefenseLooksMath.ToneBad,
            "the outer wall's meter: most of it thick good, some soon, little short");

        C(DefenseLooksMath.HuntStep(false) == 1 && DefenseLooksMath.HuntStep(true) == 2, "a bounty's steps: on the road, then hunting (as This week shows them)");
        C(DefenseLooksMath.Left(5, 2) == 3 && DefenseLooksMath.Left(2, 5) == 0 && DefenseLooksMath.Left(3, -1) == 3, "how many of the hunted are left, never below none");
        C(DefenseLooksMath.FacesFit(10, 200f, 26f, 28f, 60f) == 5 && DefenseLooksMath.FacesFit(2, 400f, 26f, 28f, 60f) == 2 && DefenseLooksMath.FacesFit(5, 20f, 26f, 28f, 0f) == 0
          && DefenseLooksMath.FacesFit(0, 400f, 26f, 28f, 0f) == 0, "the hunted's faces: as many as fit before the words, none in no room");

        // ================= The code =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "DefenseTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => Regex.Replace(File.ReadAllText(Path.Combine(src, rel)), @"//[^\n]*", "");

        // The kit: the game's own pictures, softly, with a fallback.
        string kit = Code("UI/UiKitDefense.cs");
        C(kit.Contains("[StaticConstructorOnStartup]") && kit.Contains("ContentFinder<Texture2D>.Get(path, false)") && kit.Contains("Tex(\"UI/Designators/Mine\")"),
            "the kit's texture loaded once and softly (sappers by the game's mine designator)");
        foreach (var name in new[] { "\"Door\"", "\"Turret_MiniTurret\"", "\"Sandbags\"", "\"TrapSpike\"", "\"Turret_Mortar\"", "\"Wall\"" })
            C(kit.Contains(name), $"a standing defence the colony has none of by the base game's: {name}");
        C(kit.Contains("s.commonest.TryGetValue(kind, out var v) && PlanningUi.CanDraw(v.def)"), "the colony's own commonest building of each kind first, any mod's, in its material");
        C(kit.Contains("LetterDefOf.ThreatBig") && kit.Contains("\"TransportPod\"") && kit.Contains("\"Turret_Mortar\"") && kit.Contains("Find.FactionManager?.OfMechanoids")
          && kit.Contains("Find.FactionManager?.OfInsects") && kit.Contains("\"Entities\"") && kit.Contains("\"Wastepack\""),
            "each threat by the game's picture: the threat letter, a pod, the mortar, the mechanoids', insects' and entities' icons, the wastepack");
        C(kit.Contains("var gun = s?.bestShooter?.equipment?.Primary;") && kit.Contains("\"Bow_Great\""), "an archers' wall by the best shot's own weapon (the age's own), a great bow when none");
        C(kit.Contains("Bounties.Done(things[i], home)") && kit.Contains("Widgets.CheckboxOnTex") && kit.Contains("UiKit.Portrait(r, p, gone ? UiKit.Dim : UiKit.Danger, alpha)"),
            "the hunted by their faces, those dealt with faded and ticked off");
        C(kit.Contains("verdictWords[i] ??=") && kit.Contains("if (lefts.TryGetValue((left, all), out var s)) return s;"), "the kit's words made once, not each frame");

        // The survey: the fighters and the colony's own buildings, worked out with it.
        string survey = Code("Defense/DefenseSurvey.cs");
        C(survey.Contains("s.fighterPawns.Add(p);") && survey.Contains("var most = DefenseLooksMath.Most(of);") && survey.Contains("Tally(DefenseLooksMath.Wall, b);")
          && survey.Contains("Tally(DefenseLooksMath.Turret, b);"), "the survey keeps who fights and its commonest building of each kind (with the survey, not each frame)");
        C(Code("Defense/DefenseLineFacts.cs").Contains("f.fighterPawns.Add(p);"), "a line's facts keep its fighters for their faces");

        // The Defenses page.
        string page = Code("UI/DefensePanel.cs");
        C(page.Contains("DefenseUi.GapRow(") && page.Contains("tip = gap,") && page.Contains("DefenseLooksMath.GapMarks(c.c.share)"),
            "where they come from: each gap as a row with ten marks and its state, its old sentence the tooltip");
        C(page.Contains("UiKit.FactionChip(cx, y, f, chipH, max, true)") && page.Contains("DefenseUi.Threat(\"pods\")") && page.Contains("DefenseUi.Threat(\"points\")"),
            "what you face: the peoples as chips with links, each threat by its picture");
        C(page.Contains("UiKitCouncilPeople.ShareBar(") && page.Contains("DefenseUi.FighterFaces(") && page.Contains("BestRow(x, y, w, m.shot"),
            "who fights: one bar, their faces, the best two by face, weapon and skill");
        C(page.Contains("PlanningUi.DefIcon(ir, b.weapon, b.stuff)"), "the best two's weapons by their own icons in their material");
        C(Code("UI/UiKitDefense.cs").Contains(": kind == DefenseLooksMath.Melee ? UiKit.Warm : UiKit.Soon;"),
            "a fighter with no weapon ringed in soon's colour, not a dim ring that reads as the ranged one's");
        C(page.Contains("if (m.sharesFor != w)"), "the fighters' bar made again only when its width changes");
        C(page.Contains("new PlanningUi.Chip(def, n.ToString(), (\"CC_UiDef_Stand_\" + kind).Translate(), tip, stuff)") && page.Contains("UiKit.Meter(") && page.Contains("m.walledWord"),
            "what stands: chips of the colony's own buildings with counts, walled in as a pill, the outer wall as a meter");
        C(page.Contains("chips.Add(new PlanningUi.Chip(g.Key, g.Key.LabelCap, n > 1 ? \"×\" + n : null") && page.Contains("PlanningUi.Chips(textX,"),
            "the plans: their pieces as chips with their own icons in their material and counts");
        C(page.Contains("\"CC_Build_Contains\".Translate(") && page.Contains("else if (lineH > 0f)"), "a plan the colony can't build yet keeps its reason line");
        C(page.Contains("UiKitRegion.Draw(new Rect(x, y, pic, pic), l.pic)"), "a fact's line by the game's picture of what it is about, a dot where none");

        // The defense lines.
        string lines = Code("UI/DefenseLinesPanel.cs");
        C(lines.Contains("UiKit.Pill(nameRect.xMax + 6f, y + 3f, DefenseUi.VerdictWord(r.verdict), DefenseUi.VerdictColor(r.verdict), null, r.StrengthText())"),
            "a line's verdict as a pill beside its name, its sentence the tooltip");
        C(lines.Contains("DefenseUi.AimPicture(line.aim, r.f.s)") && lines.Contains("PlanningUi.DefIcon(picRect, aimDef, aimStuff)"), "the aim's button with its picture");
        C(lines.Contains("UiKitCouncilPeople.Marks(x + 23f, y + 9f, counted, done, DoneColor, 7f, 10f)") && lines.Contains("TooltipHandler.TipRegion(new Rect(x + 22f, y, mw + 4f, 18f), row)"),
            "a folded line's steps as marks, the old row their tooltip");
        C(lines.Contains("DefenseUi.PartsBar(bar, people, turrets, traps, raid)") && lines.Contains("StrengthParts(r, x, y, w, draw)"),
            "a line's strength as its parts with the raids' mark, its fighters' faces, turrets and traps by their icons");
        C(lines.Contains("if (!parts.TryGetValue(r.line.id, out var kept) || kept.r != r)"), "the strength's chips made once for each review");
        C(lines.Contains("y = Weather(r, x, y, w, draw);") && lines.Contains("private static Color NowColor => UiKit.Gold;"), "the line's card otherwise as it was");

        // The defense planner (the game's look, as it stays).
        string planner = Code("Defense/Window_DefensePlanner.cs");
        C(!planner.Contains("new Color(") && planner.Contains("private static Color Warn => UiKit.Soon;"), "the defense planner makes no colour of its own: the kit's tokens");
        C(planner.Contains("CostChips(plan, cost, map)") && planner.Contains("PlanningLooksMath.Cover(have, kv.Value, MaterialPicker.Margin)") && planner.Contains("chip.foot = UiKit.Soon;")
          && planner.Contains("\"CC_UiPlan_CostPer\".Translate("), "the defense planner: its cost as chips with have and need, short in red, only just in amber");
        C(planner.Contains("now - costAt < 0.5f"), "the planner's chips kept half a second");
        C(planner.Contains("PlanningUi.DefIcon(ir, icon, iconStuff)") && planner.Contains("first.stuff);"), "each part by its picture in the material picked");
        C(planner.Contains("other.Icon ?? BaseContent.ClearTex, Color.white"), "another plan: each by its picture");
        C(!planner.Contains("MaterialPicker.CoverageColor("), "a material's cover in the kit's colour");

        // Hired help.
        string ui = Code("Services/HiredUi.cs"), board = Code("Services/HiredBoard.cs");
        int chipAt = ui.IndexOf("private static float ChipWidth(");
        string chipWidth = chipAt >= 0 ? ui.Substring(chipAt, Math.Min(400, ui.Length - chipAt)) : "";
        C(ui.Contains("if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Raised, UiKit.Edge, SkinMath.RadiusSmall);") && chipWidth.Contains("UiKit.KeptWidth(main ?? \"\", GameFont.Small)")
          && !chipWidth.Contains("Text.CalcSize("), "the hired chips in both looks as the kit's chips, their widths kept");
        C(ui.Contains("HandsMath.IsHands(k) ? Color.white : UiKit.Heading") && board.Contains("HiredUi.KindIcon(r.kind), HiredUi.KindTint(r.kind)")
          && board.Contains("HiredUi.KindTint(c.kind, 0.6f)"), "a request's and a closed deal's icon: the game's in its own colours, Rimfolk's in the heading's");
        C(!board.Contains("HiredUi.KindIcon(c.kind), UiKit.Heading") && !board.Contains("HiredUi.KindIcon(r.kind), UiKit.Heading"), "no game icon tinted gold");
        C(board.Contains("float h = c.kind == HiredWork.Bounty ? (wide ? 132f : 204f)"), "a bounty's card tall enough for its pay (it used to sit under the card)");
        C(board.Contains("UiKit.Steps(mx, my, mw, huntSteps, DefenseLooksMath.HuntStep(c.stage == DealStage.Running))") && board.Contains("DefenseUi.Hunted(mx, my + 36f, mw, c.targets, c.home)"),
            "a bounty's card: its steps and the hunted by their faces");
        C(board.Contains("else UiKit.Steps(mx, my, mw, c.kind == HiredWork.Guards ? guardSteps : escortSteps, 1);") && board.Contains("UiKit.Steps(mx, my, mw, escortSteps, 1);"),
            "guards and escorts on the road or at the gate show their steps, as work and world cards do");
        C(board.Contains("float hx = lx + stepsW + 16f;") && board.Contains("DefenseUi.Hunted(hx, ly + 28f, rect.xMax - 12f - hx, r.targets, r.home)"), "a bounty asked for: the enemies by their faces beside the steps, clear of the acts");

        // ================= The words, the save, the review =================

        string keysFile = Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_Defense.xml");
        C(File.Exists(keysFile), "the group's words in a file of its own");
        if (File.Exists(keysFile))
        {
            string words = File.ReadAllText(keysFile);
            var keys = new HashSet<string>(Regex.Matches(words, @"<(CC_UiDef_\w+)>").Cast<Match>().Select(m => m.Groups[1].Value));
            C(!words.Contains("—") && !Regex.IsMatch(words, @">[^<]*![^<]*<"), "the group's words: no em dashes, no exclamation marks");
            string all = string.Join("\n", new[] { "UI/UiKitDefense.cs", "UI/DefenseLooksMath.cs", "UI/DefensePanel.cs", "UI/DefenseLinesPanel.cs", "Defense/Window_DefensePlanner.cs",
                "Services/HiredBoard.cs", "Services/HiredUi.cs" }.Select(Code));
            var used = new HashSet<string>(Regex.Matches(all, "\"(CC_UiDef_\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
            foreach (var k in DefenseLooksMath.StandKinds) used.Add("CC_UiDef_Stand_" + k);
            used.Remove("CC_UiDef_Stand_");
            var missing = used.Where(k => !keys.Contains(k)).ToList();
            var unused = keys.Where(k => !used.Contains(k)).ToList();
            C(missing.Count == 0, $"every word the pages ask for is in the file ({string.Join(", ", missing)})");
            C(unused.Count == 0, $"every word in the file is used ({string.Join(", ", unused)})");
        }
        C(!Regex.IsMatch(survey, @"Scribe_\w+\.Look\([^)]*(fighterPawns|commonest)") && !Regex.IsMatch(Code("Defense/DefenseLineFacts.cs"), @"Scribe_\w+\.Look\([^)]*fighterPawns"),
            "nothing new saved: the faces and the buildings are worked out with the survey");
        string review = File.ReadAllText(Path.Combine(root, "docs", "ui-review", "defense.md"));
        C(review.Contains("| Page or window | Verdict | What and why |") && review.Contains("## What changed") && review.Contains("## Left as it was"),
            "the review: a verdict for every page and window, what changed, what was left");
        C(File.Exists(Path.Combine(root, "docs", "ui-review-defense-preview.png")) && File.Exists(Path.Combine(root, "Tools", "ui_review_defense_preview.py")),
            "a preview image of the reviewed looks");
        return n;
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;
}
