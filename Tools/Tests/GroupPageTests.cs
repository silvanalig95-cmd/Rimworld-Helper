using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// A group's page in the inspect pane, NPC mind 7 (Source/ColonyCouncil/UI/GroupPageMath.cs, GroupPageView.cs,
/// ITab_Pawn_Group.cs; Camps/CampPage.cs, StayMoments.cs): the words for a camp's stocks and room, its stay and its warmth
/// toward the colony, the thinning of the land round it; the moments of the stay kept and when they happened; the sizes; and
/// the code's seams: the tab on every humanlike race, the moments taken at Tell, the save's model, every word in English.
/// </summary>
public static class GroupPageTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "NPC mind 7: " + what);
        }

        // ---------------- Stocks ----------------
        C(GroupPageMath.Fill(2f, 4f) == 0.5f && GroupPageMath.Fill(9f, 4f) == 1f && GroupPageMath.Fill(-1f, 4f) == 0f && GroupPageMath.Fill(3f, 0f) == 1f,
          "a bar fills by what they have against what they want, full with nothing wanted");
        C(GroupPageMath.FoodLevel(0f) == StockLevel.Enough && GroupPageMath.FoodLevel(0.02f) == StockLevel.Enough, "no shortage is enough");
        C(GroupPageMath.FoodLevel(CampMindMath.FoodOneGoes - 0.01f) == StockLevel.Little && GroupPageMath.FoodLevel(CampMindMath.FoodOneGoes) == StockLevel.Short
          && GroupPageMath.FoodLevel(CampMindMath.FoodTwoGo) == StockLevel.Low && GroupPageMath.FoodLevel(1f) == StockLevel.Out,
          "food a little short until one of them goes for it, short then, nearly out when more go, none left at the end");
        C(GroupPageMath.WoodLevel(NpcGiveTakeMath.WoodShort - 0.01f) == StockLevel.Little && GroupPageMath.WoodLevel(NpcGiveTakeMath.WoodShort) == StockLevel.Short,
          "firewood short at the give and take's own point");
        C(GroupPageMath.Level(float.NaN, 0.3f, 0.6f) == StockLevel.Enough, "a stock not yet read is not shown short");
        C(GroupPageMath.Room(2, 10, false) == RoomLevel.Plenty && GroupPageMath.Room(6, 10, false) == RoomLevel.Some && GroupPageMath.Room(9, 10, false) == RoomLevel.Nearly
          && GroupPageMath.Room(10, 10, false) == RoomLevel.Full && GroupPageMath.Room(10, 10, true) == RoomLevel.Over, "the stores' room: plenty, some, nearly full, full, full with goods lying out");
        C(GroupPageMath.Room(2, 10, true) == RoomLevel.Nearly && GroupPageMath.Room(0, 0, false) == RoomLevel.Full, "goods lying out with room left say nearly full; no store at all is full");
        C(GroupPageMath.RoomFill(3, 12) == 0.25f && GroupPageMath.RoomFill(20, 12) == 1f && GroupPageMath.RoomFill(1, 0) == 1f, "the room's bar");
        C(GroupPageMath.PerCell(3) == 3 && GroupPageMath.PerCell(0) == 1, "a shelf cell holds its stacks, a plain cell one");
        C(new[] { StockLevel.Enough, StockLevel.Little, StockLevel.Short, StockLevel.Low, StockLevel.Out }.Select(GroupPageMath.Badness).SequenceEqual(new[] { 0, 1, 2, 3, 3 }),
          "a stock's colour goes from good to bad");

        // ---------------- The stay ----------------
        C(GroupPageMath.Since(10, 10) == StaySince.Today && GroupPageMath.Since(10, 9) == StaySince.Yesterday && GroupPageMath.Since(10, 7) == StaySince.FewDays
          && GroupPageMath.Since(10, 2) == StaySince.SomeDays && GroupPageMath.Since(30, 2) == StaySince.LongWhile, "when they came, in words");
        int h = 2500;
        C(GroupPageMath.Until(5 * h, true, false, false) == StayUntil.Soon && GroupPageMath.Until(20 * h, true, false, false) == StayUntil.WithinDay
          && GroupPageMath.Until(40 * h, true, false, false) == StayUntil.DayOrTwo && GroupPageMath.Until(100 * h, true, false, false) == StayUntil.FewDays
          && GroupPageMath.Until(200 * h, true, false, false) == StayUntil.Week && GroupPageMath.Until(400 * h, true, false, false) == StayUntil.LongWhile,
          "how long they mean to stay, in words, never a count");
        C(GroupPageMath.Until(5 * h, true, false, true) == StayUntil.Leaving && GroupPageMath.Until(-1, false, true, false) == StayUntil.ForGood
          && GroupPageMath.Until(-1, false, false, false) == StayUntil.Unknown && GroupPageMath.Until(-5, true, false, false) == StayUntil.Unknown,
          "setting off, settled for good, or not known");
        C(GroupPageMath.StayFill(1, 3, false) == 0.25f && GroupPageMath.StayFill(5, 0, false) == 1f && GroupPageMath.StayFill(5, -1, false) == -1f
          && GroupPageMath.StayFill(5, -1, true) == 1f, "the stay's bar: the share gone, none when its end isn't known");

        // ---------------- Warmth and mood ----------------
        C(GroupPageMath.Warmth(80, -1f) == GroupWarmth.Close && GroupPageMath.Warmth(40, -1f) == GroupWarmth.Warm && GroupPageMath.Warmth(0, -1f) == GroupWarmth.Fair
          && GroupPageMath.Warmth(-30, -1f) == GroupWarmth.Cool && GroupPageMath.Warmth(-80, -1f) == GroupWarmth.Wary, "how their people stand toward the colony");
        C(GroupPageMath.Warmth(40, 45f) == GroupWarmth.Fair && GroupPageMath.Warmth(40, 75f) == GroupWarmth.Cool && GroupPageMath.Warmth(-80, 90f) == GroupWarmth.Wary,
          "a camp uneasy with the colony is a step colder, two near breaking");
        C(GroupPageMath.GroupMood(new[] { 0.2f, 0.6f, -1f }) == 0.4f && GroupPageMath.GroupMood(new[] { -1f }) == -1f && GroupPageMath.GroupMood(null) == -1f,
          "the group's mood: the mean of those known");
        C(GroupPageMath.Badness(NpcMood.Content) == 0 && GroupPageMath.Badness(NpcMood.Low) == 3 && GroupPageMath.Badness(GroupWarmth.Close) == 0
          && GroupPageMath.Badness(GroupWarmth.Wary) == 3, "mood and warmth coloured good to bad");

        // ---------------- The land ----------------
        C(GroupPageMath.Grove(0f) == ThinLevel.Untouched && GroupPageMath.Grove(CampMindMath.ThinStarts - 0.01f) == ThinLevel.Little
          && GroupPageMath.Grove(CampMindMath.ThinStarts) == ThinLevel.Thinned && GroupPageMath.Grove(CampMindMath.ThinMost) == ThinLevel.Much,
          "the grove: they fell less once thinned, least when much thinned (the camp mind's own points)");
        C(GroupPageMath.Game(NpcGiveTakeMath.GameStarts) == ThinLevel.Thinned && GroupPageMath.Game(NpcGiveTakeMath.GameStops) == ThinLevel.Much,
          "the game: they hunt less once thinned and stop when much thinned");
        C(GroupPageMath.ThinFill(0.25f, 0.5f) == 0.5f && GroupPageMath.ThinFill(0.9f, 0.5f) == 1f && GroupPageMath.ThinFill(-1f, 0.5f) == 0f,
          "the land's bar is full where they stop taking");

        // ---------------- The stay's moments ----------------
        C(GroupPageMath.ToneOfMessage("PositiveEvent") == MomentTone.Good && GroupPageMath.ToneOfMessage("NegativeEvent") == MomentTone.Bad
          && GroupPageMath.ToneOfMessage("NeutralEvent") == MomentTone.Neutral && GroupPageMath.ToneOfMessage(null) == MomentTone.Neutral, "a message's tone by its kind");
        C(GroupPageMath.ToneOfLetter("NeutralEvent", true) == MomentTone.Asked && GroupPageMath.ToneOfLetter("ThreatBig", false) == MomentTone.Bad
          && GroupPageMath.ToneOfLetter("PositiveEvent", false) == MomentTone.Good, "a question is asked; a letter's tone by its kind");
        C(GroupPageMath.Mentions("Bea gave Mara a carved bowl.", "Bea") && !GroupPageMath.Mentions("Beatrice came by.", "Bea") && !GroupPageMath.Mentions("Abeam", "Bea")
          && GroupPageMath.Mentions("They thanked Bea.", "Bea") && !GroupPageMath.Mentions("A came.", "A"), "a name only as a whole word, of two letters at least");
        string cut = GroupPageMath.Cut("one two three four five six", 14);
        C(cut.EndsWith("...") && cut.Length <= 14 && GroupPageMath.Cut("short", 14) == "short" && GroupPageMath.Cut(null, 5) == "", "long words cut at a word's end");
        C(GroupPageMath.Stale(0, GroupPageMath.KeepDays * 60000 + 1) && !GroupPageMath.Stale(0, GroupPageMath.KeepDays * 60000), "moments kept twenty days");
        C(GroupPageMath.DayOf(59999) == 0 && GroupPageMath.DayOf(60000) == 1 && GroupPageMath.DayOf(-1) == -1, "a moment's day");
        C(GroupPageMath.HourOf(2500 * 7) == 7 && GroupPageMath.HourOf(60000 + 2500 * 23) == 23 && GroupPageMath.HourOf(-2500) == 23, "a moment's hour");
        C(GroupPageMath.PartOf(3) == DayPart.Night && GroupPageMath.PartOf(9) == DayPart.Morning && GroupPageMath.PartOf(15) == DayPart.Afternoon
          && GroupPageMath.PartOf(20) == DayPart.Evening, "the part of the day");
        C(GroupPageMath.DaysAgo(10, 8) == 2 && GroupPageMath.DaysAgo(8, 10) == 0, "days ago, never in the future");
        C(GroupPageMath.MomentsShown <= GroupPageMath.MaxMoments && GroupPageMath.KeysMost == 3, "a page shows the newest of what is kept");

        // ---------------- Sizes ----------------
        C(GroupPageMath.PersonHeight(false, 0, false) >= GroupPageMath.FaceSize + 12f, "a person's card is never shorter than their portrait");
        C(GroupPageMath.PersonHeight(true, 1, true) > GroupPageMath.PersonHeight(true, 0, false) && GroupPageMath.PersonHeight(true, 2, true) > GroupPageMath.PersonHeight(true, 1, true),
          "a card grows with their wants and ties");

        // ---------------- The code's seams ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string R(params string[] p) => File.ReadAllText(Path.Combine(new[] { src }.Concat(p).ToArray()));
        string tab = R("UI", "ITab_Pawn_Group.cs"), view = R("UI", "GroupPageView.cs"), page = R("Camps", "CampPage.cs"), moments = R("Camps", "StayMoments.cs");
        string tell = R("UI", "Tell.cs"), startup = R("CouncilStartup.cs");
        C(startup.Contains("typeof(ITab_Pawn_Group)"), "the page's tab on every humanlike race");
        C(Regex.Matches(tell, @"StayMoments\.(Told|Lettered)\(").Count == 4, "messages, the colony news, letters and questions all noted for the stay's moments");
        C(moments.Contains("catch (Exception e)") && moments.Contains("CouncilLog.ErrorOnce"), "noting a moment never breaks a message");
        // The player, 6 December 2026: "if you show goods, you should show how many there is. Timeline can include the letter as well."
        C(GroupPageMath.CountWords(120) == "\u00d7120" && GroupPageMath.CountWords(0) == "\u00d71", "goods counted as the trade window counts them");
        C(view.Contains(".GroupBy(t => (t.def, t.Stuff))") && view.Contains("k.Sum(t => t.stackCount)") && tab.Contains("GroupPageMath.CountWords(good.count)"),
          "each kind of goods once, with how many they have of it in all");
        C(Regex.IsMatch(moments, @"HarmonyPatch\(typeof\(LetterStack\), nameof\(LetterStack\.ReceiveLetter\)") && moments.Contains("StayMoments.GameLetter(let)"),
          "the game's own letters go on the stay's timeline");
        C(Regex.Matches(tell, @"StayMoments\.telling\+\+;").Count == 2 && Regex.Matches(tell, @"StayMoments\.telling--;").Count == 2 && moments.Contains("telling > 0"),
          "Rimfolk's own letters are not noted twice");
        C(moments.Contains("GroupPageMath.LetterWaitTicks") && view.Contains("StayMoments.Retry();") && R("Camps", "NpcMind.cs").Contains("StayMoments.Retry();")
          && view.Contains("GroupPageMath.LetterBeforeStayTicks"), "a letter of a group's coming waits for their stay to be seen, and counts though it came first");
        C(moments.Contains("list.Sort((x, y) => y.tick.CompareTo(x.tick));"), "a letter that waited is shown in its own place in time");
        C(!Regex.IsMatch(moments, @"override void (GameComponentTick|Tick)\("), "nothing per tick for the letters");
        C(File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py")).Contains("\"Camps/StayMoments.cs:moments\""), "the moments kept have a model in the save's estimate");
        C(view.Contains("now - cachedAt < 0.5f"), "the page is built at most twice a second");
        C(tab.Contains("ThingDefOf.MealSimple") && tab.Contains("ThingDefOf.WoodLog") && tab.Contains("Widgets.ThingIcon(") && tab.Contains("ThingDefOf.Silver")
          && tab.Contains("UiKit.Portrait(") && tab.Contains("UiKit.FactionChip("), "the game's own icons, the people's portraits and their people's icon");
        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_GroupPage.xml"));
        var have = new HashSet<string>(Regex.Matches(keyed, @"<(CC_[A-Za-z_]+)>").Cast<Match>().Select(m => m.Groups[1].Value));
        var missing = new List<string>();
        foreach (var code in new[] { tab, view, page })
            foreach (Match m in Regex.Matches(code, "\"(CC_(?:GroupPage|Tab)_[A-Za-z_]+)\""))
                if (!m.Groups[1].Value.EndsWith("_") && !have.Contains(m.Groups[1].Value)) missing.Add(m.Groups[1].Value);
        void Each<T>(string prefix, params T[] skip) where T : struct, Enum
        {
            foreach (T v in Enum.GetValues(typeof(T)))
                if (!skip.Contains(v) && !have.Contains(prefix + v)) missing.Add(prefix + v);
        }
        Each<IdleGroup>("CC_GroupPage_Kind_");
        Each<StaySince>("CC_GroupPage_Since_");
        Each<StayUntil>("CC_GroupPage_Until_", StayUntil.Unknown);
        Each<GroupWarmth>("CC_GroupPage_Warmth_");
        Each<NpcMood>("CC_GroupPage_GroupMood_");
        Each<NpcMood>("CC_GroupPage_Mood_");
        Each<NpcMood>("CC_GroupPage_MoodTip_");
        Each<StockLevel>("CC_GroupPage_Stock_");
        Each<RoomLevel>("CC_GroupPage_Room_");
        Each<ThinLevel>("CC_GroupPage_Thin_");
        Each<DayPart>("CC_GroupPage_Part_");
        Each<CampNeed>("CC_GroupPage_Need_", CampNeed.None);
        Each<NpcWant>("CC_GroupPage_Want_", NpcWant.None);
        foreach (var r in new[] { "Leader", "Trader", "Watch", "Guard", "GuardOnWatch", "FireWatch" })
            if (!have.Contains("CC_GroupPage_Role_" + r)) missing.Add("CC_GroupPage_Role_" + r);
        C(missing.Count == 0, "every word on the page is in English" + (missing.Count > 0 ? ": " + string.Join(", ", missing.Distinct()) : ""));
        var counted = Regex.Matches(keyed, @"<(CC_GroupPage_(?:Until|Since|Stock|Room|Thin)_[A-Za-z]+)>([^<]*)<").Cast<Match>().Where(m => Regex.IsMatch(m.Groups[2].Value, @"\d|\{")).ToList();
        C(counted.Count == 0, "the stay, the stocks and the land in words, never a number");
        var words = Regex.Matches(keyed, @"<CC_[A-Za-z_]+>([^<]*)<").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        C(words.Count == have.Count && !words.Any(w => w.Contains("—") || w.Contains("!")), "no em dashes or exclamation marks in the page's words");
        return n;
    }
}
