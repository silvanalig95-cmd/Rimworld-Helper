using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

/// <summary>
/// Texts that open with a placeholder the game fills in lower case ({A_pronoun}, {X_definite}...). The game's grammar
/// capitalizes the first letter after ". ", "!", "?", ":" and a line break inside a text, but leaves the text's own first
/// letter as it is: the player's 1.7 save has "...where it meets the walls. She wants a firebreak cut" for a question's
/// "{A_pronoun} wants", and "Myst wished for a small bookcase for the colony" for the wish label "{THING} for the colony".
/// So no text may open with one (STYLE.md), except a piece the code puts inside another sentence, after a colon, or
/// capitalizes itself: those are listed here by family, each with the slot it goes into, and each slot is checked.
/// </summary>
public static class TextOpeningTests
{
    private static readonly Regex Opens = new Regex(@"^(\[[^\]]*\]\s*)?\{[A-Z0-9]+_(pronoun|possessive|objective|definite|indefinite)\}");

    /// <summary>The keyed pieces that may open in lower case, by the start of their keys, and where they go.</summary>
    private static readonly (string prefix, string slot)[] Pieces =
    {
        ("CC_ApparelPick_Why_", "a reason in a suggestion's line, after its colon; the windows capitalize the reasons"),
        ("CC_WeaponPick_Why_", "a reason in a suggestion's line, after its colon; the windows capitalize the reasons"),
        ("CC_WeaponPick_Cost_", "a cost after \"Though\", or a warning the windows capitalize"),
        ("CC_WeaponKit_Why_", "a reason in a suggestion's line, after its colon; the windows capitalize the reasons"),
        ("CC_Rest_Wound_", "after \"Rests in bed until it heals:\""),
        ("CC_Rest_Why_", "after \"Rests in bed ...:\""),
        ("CC_Med_Why_", "after the care and a colon"),
        ("CC_Count_Cut_", "after \"... was cut short:\""),
        ("CC_Promise_Kept_", "after \"... promised ..., and\""),
        ("CC_Trouble_Cause_", "a cause, after \"Why:\", as its fellow causes"),
        ("CC_GuestWill_Tie_", "a line in the guest tab's list, which capitalizes it"),
        ("CC_GuestWill_Reason_", "a line in the guest tab's list, which capitalizes it"),
        ("CC_Nature_Side_", "after \"against\", \"which suits\" and the like"),
        ("CC_WeaponKit_Bar_", "after the chip's label and a colon in its tooltip, as its fellow bars"),
        ("CC_WeaponKit_Card_Lacks_", "a note beside the colonist's name on the weapon card, as its fellow notes"),
        ("CC_PEv4_PageExpert", "capitalized by the code before it is added to the message"),
    };

    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "texts that open in lower case: " + what);
        }

        if (root == null)
        {
            C(false, "the repository is found");
            return n;
        }

        // The keyed texts.
        var keyed = new Dictionary<string, string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(file).Root!.Elements())
                keyed[e.Name.LocalName] = e.Value;
        var used = new HashSet<string>();
        foreach (var (key, text) in keyed)
        {
            if (!Opens.IsMatch(text.Trim())) continue;
            var piece = Pieces.FirstOrDefault(p => key.StartsWith(p.prefix, StringComparison.Ordinal));
            C(piece.prefix != null, $"{key} opens with a placeholder the game shows in lower case and isn't a piece placed inside a sentence: \"{text}\"");
            if (piece.prefix != null) used.Add(piece.prefix);
        }
        foreach (var (prefix, _) in Pieces) C(used.Contains(prefix), $"the family {prefix} still has a piece that opens in lower case (else it leaves the list)");

        // The defs: only a wish's label, which is capitalized where it leads (Wish.Label) and sits in a sentence as written (Wish.LabelInline).
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(file);
            }
            catch
            {
                continue;
            }
            foreach (var def in doc.Root!.Elements())
                foreach (var el in def.Descendants().Where(x => !x.HasElements))
                {
                    if (!Opens.IsMatch(el.Value.Trim())) continue;
                    bool wishLabel = def.Name.LocalName.EndsWith("WishDef", StringComparison.Ordinal) && el.Name.LocalName == "label" && el.Parent == def;
                    C(wishLabel, $"{Path.GetFileName(file)} {def.Element("defName")?.Value} {el.Name.LocalName}: opens with a placeholder the game shows in lower case: \"{el.Value.Trim()}\"");
                }
        }

        // Each piece's slot is as listed.
        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        string K(string key) => keyed.TryGetValue(key, out var v) ? v : "";
        C(Src("Apparel/ApparelPickUi.cs").Contains("ApparelPick.Why(picks, s).CapitalizeFirst()") && Src("Apparel/ApparelPickUi.cs").Contains("string.Join(\"; \", costs).CapitalizeFirst()"),
            "the apparel window capitalizes the reasons and the costs");
        C(Src("Weapons/WeaponPickUi.cs").Contains("WeaponPick.Why(picks, s).CapitalizeFirst()") && Src("Weapons/WeaponPickUi.cs").Contains("string.Join(\"; \", costs).CapitalizeFirst()"),
            "the weapon window capitalizes the reasons and the costs");
        C(K("CC_ApparelPick_Full").Contains(": {WHY}") && K("CC_WeaponPick_Full").Contains(": {WHY}") && K("CC_WeaponPick_Costs").StartsWith("Though {COST}"),
            "a suggestion's line has its reasons after a colon and its costs after \"Though\"");
        C(new[] { "CC_Rest_Line_Heals", "CC_Rest_Line_Stage", "CC_Rest_Line_Rests" }.All(k => K(k).Contains(": {WHY}")), "bed rest's reasons come after a colon");
        C(K("CC_Med_Line").Contains(": {WHY}"), "the medicine's reason comes after a colon");
        C(K("CC_Count_DayOff_Cut").Contains(": {WHY}") && K("CC_Count_BadDay_Cut").Contains(": {WHY}"), "why a day off was cut short comes after a colon");
        C(K("CC_Promise_KeptLine").Contains("and {EVIDENCE}"), "a kept promise's evidence comes after \"and\"");
        C(keyed.Values.All(v => !Regex.IsMatch(v, @"^(\[[^\]]*\]\s*)?\{EVIDENCE\}")), "no keyed text opens with a promise's evidence");
        C(K("CC_Cause_Line").Contains(": {0}"), "a cause is shown after \"Why:\"");
        C(Src("Integrations/GuestWill.cs").Contains("t.text.CapitalizeFirst()") && Src("Integrations/GuestWill.cs").Contains("r.CapitalizeFirst()"), "the guest tab capitalizes its ties and reasons");
        var natureWhy = keyed.Where(kv => Regex.IsMatch(kv.Key, @"^CC_Nature_Why(Eased)?(_\d+)?$")).ToList();
        C(natureWhy.Count > 0 && natureWhy.All(kv => kv.Value.Contains("{SIDE}") && !kv.Value.TrimStart().StartsWith("{SIDE}")), "the side of their nature always comes inside the sentence");
        C(Src("Weapons/WeaponKitUi.cs").Contains("chip.label + \": \" + BarWords("), "a kit's bar is told after the chip's label and a colon");
        C(K("CC_WeaponPick_Card_Holds").Length > 0 && char.IsLower(K("CC_WeaponPick_Card_Holds")[0]), "the weapon card's notes beside the names open in lower case");
        C(Src("Peoples/Events4/WardensPage.cs").Contains("\"CC_PEv4_PageExpert\".Translate(hunter.Named(\"PAWN\")).Resolve().CapitalizeFirst()"), "the page's expertise line is capitalized by the code");
        C(Src("Wishes/Wish.cs").Contains("Format(def.label, def.label).CapitalizeFirst()"), "a wish's label is capitalized where it leads");

        // The texts reworded for this: each now opens with a name or a word.
        foreach (var key in new[] { "CC_ApparelPick_TitleQuality", "CC_ApparelPick_Head_Outfit", "CC_ApparelPick_OutfitBars", "CC_Advice_Pain", "CC_TownAfter_HomeWhy_Kin", "CC_Weapon_Pair" })
            C(K(key).Length > 0 && !Opens.IsMatch(K(key)), $"{key} opens with a name or a word: \"{K(key)}\"");
        return n;
    }
}
