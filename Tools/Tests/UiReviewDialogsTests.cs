using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The looks review of Rimfolk's dialogs (docs/ui-review/dialogs.md): money as a chip with the silver's own icon, goods and
/// meals and a hand-over's stays by the game's own pictures with their counts, people as faces (a camp's, a feast's guests,
/// a founding party, the landing's sides, a hand-over's head, a journal's writer, the news), a party's best in each skill as
/// bars, a journey's route as steps, states as pills, checks as the game's tick box, places by their own world icons; each
/// worked out with its window's rows, not every frame. The numbers in DialogsLooksMath.
/// </summary>
public static class UiReviewDialogsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "dialogs looks: " + what);
        }

        // ================= The numbers =================

        C(DialogsLooksMath.SkillTone(0) == 0 && DialogsLooksMath.SkillTone(3) == 0 && DialogsLooksMath.SkillTone(4) == 1 && DialogsLooksMath.SkillTone(7) == 1
          && DialogsLooksMath.SkillTone(8) == 2 && DialogsLooksMath.SkillTone(20) == 2, "a party's best in a skill shaded weak, fair or good");
        C(DialogsLooksMath.SkillFill(0) == 0f && DialogsLooksMath.SkillFill(-3) == 0f && Near(DialogsLooksMath.SkillFill(10), 0.5f) && DialogsLooksMath.SkillFill(20) == 1f
          && DialogsLooksMath.SkillFill(25) == 1f, "a skill's bar: its share of the top level, never past full or below empty");

        var top = DialogsLooksMath.Top(new List<float> { 10f, 50f, 0f, 50f, 30f, -4f, 20f }, 3, out int more);
        C(top.SequenceEqual(new[] { 1, 3, 4 }) && more == 2, "a deal's goods: the most worth first (the earlier first when even), at most so many, the rest counted");
        var all = DialogsLooksMath.Top(new List<float> { 5f, 15f }, 6, out int none);
        C(all.SequenceEqual(new[] { 1, 0 }) && none == 0, "fewer goods than the most: all of them, none left over");
        C(DialogsLooksMath.Top(null, 6, out int nil).Count == 0 && nil == 0 && DialogsLooksMath.Top(new List<float> { 3f }, 0, out int cut).Count == 0 && cut == 1,
            "no goods, nothing; room for none, all counted as more");

        C(DialogsLooksMath.FaceRows(5, 120f, 26f, 4f, out int per) == 2 && per == 4, "faces in rows: as many as fit across, the rest on the next row");
        C(DialogsLooksMath.FaceRows(3, 10f, 26f, 4f, out int one) == 3 && one == 1, "a row narrower than a face still holds one");
        C(DialogsLooksMath.FaceRows(0, 120f, 26f, 4f, out _) == 0 && DialogsLooksMath.FacesHeight(0, 26f, 4f) == 0f, "nobody, no rows and no height");
        C(Near(DialogsLooksMath.FacesHeight(2, 26f, 4f), 56f) && Near(DialogsLooksMath.FacesHeight(1, 24f, 4f), 24f), "rows of faces: their heights and the gaps between");

        C(DialogsLooksMath.Route(true, true).SequenceEqual(new[] { DialogsLooksMath.RouteStep.SetsOff, DialogsLooksMath.RouteStep.There, DialogsLooksMath.RouteStep.Home }),
            "a journey there and back: sets off, the place, home");
        C(DialogsLooksMath.Route(true, false).SequenceEqual(new[] { DialogsLooksMath.RouteStep.SetsOff, DialogsLooksMath.RouteStep.There }), "a journey one way: sets off, the place");
        C(DialogsLooksMath.Route(false, false).SequenceEqual(new[] { DialogsLooksMath.RouteStep.SetsOff, DialogsLooksMath.RouteStep.Home })
          && DialogsLooksMath.Route(false, true).SequenceEqual(new[] { DialogsLooksMath.RouteStep.SetsOff, DialogsLooksMath.RouteStep.Home }), "a journey with no place: out and home again");

        // ================= The code =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => Regex.Replace(File.ReadAllText(Path.Combine(src, rel)), @"//[^\n]*", "");

        // The kit: the game's own pictures, softly, on the planning kit's chips.
        string kit = Code("UI/UiKitDialogs.cs");
        C(kit.Contains("[StaticConstructorOnStartup]") && kit.Contains("ContentFinder<Texture2D>.Get(\"UI/Designators/ZoneCreate_Growing\", false)"),
            "the kit's one texture (the game's growing zone) loaded once and softly");
        C(kit.Contains("new PlanningUi.Chip(ThingDefOf.Silver, amount.ToStringCached(), per, tip, null, shortOf)"), "silver as a chip with the silver's own icon, a red foot when short");
        C(kit.Contains("Widgets.ThingIcon(r, thing);") && kit.Contains("catch (Exception)") && kit.Contains("{ icon = BaseContent.ClearTex }"),
            "a thing as the game draws it in its own material inside a chip, nothing when it can't be drawn");
        C(kit.Contains("UiKit.Portrait(r, p, ring ?? UiKit.TrustRing(p));") && kit.Contains("ThingPicture(r.ContractedBy(Mathf.Round(r.width * 0.12f)), p);"),
            "a person as their portrait, an animal or a mech by the game's picture of it");
        C(kit.Contains("DefDatabase<SkillDef>.AllDefsListForReading") && kit.Contains("if (s == null || s.TotallyDisabled) continue;"),
            "a party's skills: every skill the game and the mods have, one nobody can do shown as nothing");
        C(kit.Contains("ok ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex"), "a check as the game's own tick box");
        C(kit.Contains("wishWords[i] ??=") && kit.Contains("againstWord ??="), "a founder's wish as a pill, its words looked up once");
        C(!kit.Contains("Scribe_") && !Code("UI/DialogsLooksMath.cs").Contains("Scribe_"), "nothing saved");

        // Camps: who is there as faces, the silver at hand and each act's price as chips.
        string camp = Code("Camps/CampUI.cs");
        C(camp.Contains("UiCache.Get(c, 78, () => c.Here)") && camp.Contains("DialogsUi.Faces(r.x + 10f, cy, textW, here, CampFace, UiKit.StrangerColor);"),
            "a camp's card: who is there by their faces, looked at once a second");
        C(camp.Contains("hereNow = camp.Here;") && camp.Contains("DialogsUi.Faces(0f, y, w, hereNow, CampPanel.CampFace, UiKit.StrangerColor)"),
            "the camp's talk: who is there by their faces, with its rows");
        C(camp.Contains("DialogsUi.Silver(r.xMax + 8f, y + (r.height - DialogsUi.ChipH) / 2f, cost, null, null, silverNow < cost);")
          && Regex.Matches(camp, @"NotEnough\((gift|price)\), [^\n]*, (gift|price)\)").Count >= 3, "a gift, a hire and a paid leave: each one's price as a silver chip beside it");

        // The feast: guests by their faces and people's chip, the prize by its picture and worth, the meals by theirs.
        string feast = Code("Diplomacy/FeastDialog.cs");
        C(feast.Contains("faces[n.id] = WorldLedger.PawnOf(n.person);") && feast.Contains("UiKit.Picture(face, pawn, n.faction, Icons.Visitor"),
            "a feast's guest by their face (else their people's icon), found with the list");
        C(feast.Contains("UiKit.FactionChip(x + w - chipW - 4f, y + 3f, n.faction, 20f, chipMax);"), "a guest's people as their chip in its colour");
        C(feast.Contains("UiKit.ItemPortrait(new Rect(0f, y - 2f, 32f, 32f), prize") && feast.Contains("DialogsUi.Silver(px + prizeW + 8f, y + 3f, prizeWorth, worthWord);"),
            "the prize by its own picture, its worth as a silver chip that stays inside the row");
        C(feast.Contains("foreach (var t in PlaySpots.Meals(home))") && feast.Contains("DialogsUi.Items(0f, y, w, mealChips)")
          && feast.Contains("PlanningLooksMath.Fill(meals, wanted)"), "the meals as a meter against those wanted, each kind by its own icon");
        C(feast.Contains("DialogsUi.Face(new Rect(0f, y - 1f, 30f, 30f), writer);"), "who writes, by their face");

        // A gift to an outsider.
        string gift = Code("Outsiders/OutsiderMenu.cs");
        C(gift.Contains("UiKit.PawnChip(inRect.x, y, c, 28f, true, 200f, null, null, false)") && gift.Contains("UiKit.PawnChip(gx + 26f, y, x, 28f, true, 200f, UiKit.StrangerColor, null, false);"),
            "a gift: who gives and who is given to, by their faces");
        C(gift.Contains("DialogsUi.Silver(row.xMax - sw - 2f") && gift.Contains("UiKit.Pill(row.x + row.width * 0.5f"), "each good's fit as a pill, its worth as a silver chip");
        C(gift.Contains("UiKit.EmptyState(0f, 0f, view.width, Icons.Promise, \"CC_Out_Why_NoGoods\""), "no goods to give: an empty state");

        // A new colony and handing one over.
        string found = Code("Colonies/FoundingWindow.cs");
        C(found.Contains("partyBest = DialogsUi.Best(party);") && found.Contains("DialogsUi.Faces(4f, y, w - 8f, party, 28f, UiKit.Gold)")
          && found.Contains("DialogsUi.Skills(4f, y, w - 8f, partyBest)"), "the founding party by their faces and their best in each skill, worked out with the rows");
        C(found.Contains("DialogsUi.WishPill(row.xMax - 4f") && found.Contains("DialogsUi.Silver(4f, y, FoundingMath.MinPassage"),
            "a founder's wish as a pill; newcomers' passage as a silver chip");
        string hand = Code("Colonies/HandOverWindow.cs");
        C(hand.Contains("UiCache.Get(this, 79, StaysChips)") && hand.Contains("ThingDefOf.Wall") && hand.Contains("GenStuff.DefaultStuffFor(wall)")
          && hand.Contains("{ tex = DialogsUi.FieldIcon }") && hand.Contains("new DialogsUi.Item(beasts[0]"), "what stays: a wall, the growing zone, silver and an animal as chips, counted once a second");
        C(hand.Contains("if (DialogsUi.FieldIcon == null) list.RemoveAt(1);"), "no growing zone picture: the fields' chip left out, the sentence on the others' hover");
        C(hand.Contains("DialogsUi.Ticked(4f, y, w - 8f, ok, text.CapitalizeFirst()"), "the hand-over's checks as the game's tick boxes");
        C(hand.Contains("DialogsUi.Face(new Rect(labelW + 8f, y, 26f, 26f), head, UiKit.Gold);") && hand.Contains("GoesPill(pr, py, goes);"),
            "the head and the second by their faces; goes or stays as a pill");

        // Landing elsewhere, newcomers' passage.
        string land = Code("Colonies/LandingWindow.cs");
        C(land.Contains("ReadPlan(plan);") && land.Contains("Landing.KitCounts(p)") && land.Contains("DialogsUi.Items(4f, y, w - 8f, kitChips)"),
            "the landing's kit as chips in their material, read with the plan");
        C(land.Contains("DialogsUi.Faces(4f + sideW, y, w - 8f - sideW, who, 28f)") && land.Contains("\"CC_Landing_ComesKit\".Translate("),
            "who comes by their faces, side by side; the kit's sentence kept on its hover");
        string newc = Code("Colonies/NewcomersWindow.cs");
        C(newc.Contains("Passage(new Rect(0f, confirm.y, confirm.x - 16f, confirm.height), silver, food, line, need)") && newc.Contains("PlanningUi.FirstNamed(\"MealSimple\", \"Pemmican\")"),
            "the newcomers' passage: the silver by its icon, the food by a meal's");

        // Trading.
        string trade = Code("Trade/Window_RimfolkTrade.cs");
        C(trade.Contains("giveMore = DealChips(give, giveItems);") && trade.Contains("DialogsLooksMath.Top(worths, DealChipsMost, out int more)")
          && trade.Contains("DialogsUi.Items(x, y, w, giveItems, giveMore, w)") && trade.Contains("DialogsUi.Items(x, y, w, getItems, getMore, w)"),
            "a deal's goods as chips by their own pictures, the most worth first, made when the counts change");
        C(trade.Contains("TradeSession.TradeCurrency == TradeCurrency.Silver ? HiredUi.IconOf(ThingDefOf.Silver) : null"), "the purse with the silver's own icon, none in a trade for favour");
        string market = Code("Trade/Window_TradeMarket.cs");
        C(market.Contains("var coin = Money(c.col) ? HiredUi.IconOf(ThingDefOf.Silver) : null;") && market.Contains("c == Col.LastSold || c == Col.LastBought || c == Col.BestSold || c == Col.BestBought"),
            "the market: the price columns' heads with the silver's own icon");
        string stall = Code("UI/Window_StallCounter.cs");
        C(stall.Contains("DialogsUi.Silver(r.xMax - 10f - allW, r.y + 23f, lineWorth, ForAllWord") && stall.Contains("DialogsUi.Silver(px + sliderW + 6f + pctW, cy + 1f, each, EachWord")
          && stall.Contains("DialogsUi.Silver(r.x, r.y + 1f, silver, null,"), "the stall: a line's total, the price of one and the whole as silver chips");
        C(stall.Contains("eachWord ??=") && stall.Contains("forAllWord ??="), "the stall's chip words looked up once");

        // A journey's route, role clothes, the news, the search, a journal.
        string journey = Code("UI/JourneyDialog.cs");
        C(journey.Contains("UiKit.Steps(4f, y + 2f, Mathf.Min(w - 8f, 520f), RouteWords(), 0)") && journey.Contains("if (routeWords != null && routeFor.Equals(key)) return routeWords;"),
            "a journey's route as steps, its words made again only when the plan changes");
        string clothes = Code("Faith/RoleClothesWindow.cs");
        C(clothes.Contains("UiKit.Pill(pr - tw, py, tag, tagColor, null, null, tw);") && clothes.Contains("UiKit.Pill(pr - hw, py, row.has, hasColor, null, null, hw);"),
            "role clothes: whether the colony has one, and out of reach or kept, as pills");
        string news = Code("UI/News.cs");
        C(news.Contains("if (about.TryGetValue(item, out var o)) return o;") && news.Contains("if (o is Pawn p) DialogsUi.Face(r, p);")
          && news.Contains("DialogsUi.ThingPicture(r, t)") && news.Contains("UiKitRegion.Draw(r, pic)"), "the news: who or what each piece is about by their picture, found once a piece");
        string search = Code("UI/Search.cs");
        C(search.Contains("places.Clear();") && search.Contains("UiKitRegion.Of(ThingRefs.WorldObject(wr))") && search.Contains("icon = Icons.World;"),
            "the search: a place by its own world icon, found once per index, the world's glyph when it has none");
        string journal = Code("Journal.cs");
        C(journal.Contains("PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.FirstOrDefault(p => p != null && p.ThingID == journal.pawnId)")
          && journal.Contains("DialogsUi.Face(new Rect(inRect.x, top, FaceSize, FaceSize), writer);"), "a journal: its writer's face, found once when it opens");
        C(journal.Contains("UiKit.DiscFill(new Rect(Rail / 2f - 4f, y + 5f, 8f, 8f)") && journal.Contains("UiKit.EmptyState(outRect.x, outRect.y, outRect.width, Icons.Journal, \"CC_Journal_Empty\""),
            "a journal's days as a timeline of dots; an empty one as an empty state");

        // ================= The words =================

        string keysFile = Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_Dialogs.xml");
        C(File.Exists(keysFile), "the group's words in a file of its own");
        if (File.Exists(keysFile))
        {
            string words = File.ReadAllText(keysFile);
            var keys = new HashSet<string>(Regex.Matches(words, @"<(CC_UiDlg_\w+)>").Cast<Match>().Select(m => m.Groups[1].Value));
            C(!words.Contains("—") && !Regex.IsMatch(words, @">[^<]*![^<]*<"), "the group's words: no em dashes, no exclamation marks");
            string every = string.Join("\n", new[] { "UI/UiKitDialogs.cs", "Camps/CampUI.cs", "Diplomacy/FeastDialog.cs", "Outsiders/OutsiderMenu.cs", "Colonies/FoundingWindow.cs",
                "Colonies/HandOverWindow.cs", "Colonies/LandingWindow.cs", "Colonies/NewcomersWindow.cs", "Trade/Window_RimfolkTrade.cs", "Trade/Window_TradeMarket.cs", "UI/Window_StallCounter.cs",
                "UI/JourneyDialog.cs", "Faith/RoleClothesWindow.cs", "UI/News.cs", "UI/Search.cs", "Journal.cs" }.Select(Code));
            var used = new HashSet<string>(Regex.Matches(every, "\"(CC_UiDlg_\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
            // The landing's sides, a stem and the side's name.
            var sides = Regex.Match(land, @"LandingSide\[\] Sides = \{([^}]*)\}");
            C(sides.Success, "the landing's sides found");
            foreach (Match m in Regex.Matches(sides.Groups[1].Value, @"LandingSide\.(\w+)")) used.Add("CC_UiDlg_Side_" + m.Groups[1].Value);
            used.Remove("CC_UiDlg_Side_");
            var missing = used.Where(k => !keys.Contains(k)).ToList();
            var unused = keys.Where(k => !used.Contains(k)).ToList();
            C(missing.Count == 0, $"every word the dialogs ask for is in the file ({string.Join(", ", missing)})");
            C(unused.Count == 0, $"every word in the file is used ({string.Join(", ", unused)})");
        }

        // ================= The preview =================

        string previewScript = Path.Combine(root, "Tools", "ui_review_dialogs_preview.py");
        C(File.Exists(previewScript) && File.Exists(Path.Combine(root, "docs", "ui-review-dialogs-preview.png"))
          && File.ReadAllText(previewScript).Contains("from preview_icons import") && File.ReadAllText(previewScript).Contains("SkinMath.cs"),
            "a preview of the dialogs, drawn in the house style with the game's own icons where it can fetch them");
        return n;
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;
}
