using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The council window's Council and Colony views' review for looks (the player's rule since 3 December 2026, "Looks matter":
/// the game's own pictures beside what they name; docs/ui-review/council-colony.md, UI/UiKitCouncilColony.cs, its pure rules
/// UI/UiKitCouncilColonyMath.cs): a day on the calendar by what it is about (a face, a couple, the enemy's icon, the crop, the
/// animal, the faith, the game's harvest, hunt and caravan marks, the silver, a wall) and how it is kept by the game's picture
/// on its pill; the chronicle's lines, the wishes' and the ambitions' histories and the overview's lines with who or what
/// they are about; an ambition's goals by the thing they are about and a meeting's faces; the dilemmas' letters by their own
/// look, who by their face and how it went as a status chip; the offices' competence as a bar and the appoint menu with each
/// candidate's picture; the Ways page's lines made once a second. Each with the kit's own glyph where the game has no picture,
/// nothing new saved, no god shown, no new words.
/// </summary>
public static class UiReviewCouncilColonyTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the council window's looks: " + what);
        }

        // ================= A day's picture =================

        const UiKitCouncilColonyMath.DaySource Own = UiKitCouncilColonyMath.DaySource.Own, Person = UiKitCouncilColonyMath.DaySource.Person,
            Couple = UiKitCouncilColonyMath.DaySource.Couple, People = UiKitCouncilColonyMath.DaySource.People, Thing = UiKitCouncilColonyMath.DaySource.Thing,
            Race = UiKitCouncilColonyMath.DaySource.Race, Faith = UiKitCouncilColonyMath.DaySource.Faith, Harvest = UiKitCouncilColonyMath.DaySource.Harvest,
            Hunt = UiKitCouncilColonyMath.DaySource.Hunt, Caravan = UiKitCouncilColonyMath.DaySource.Caravan, Silver = UiKitCouncilColonyMath.DaySource.Silver,
            Wall = UiKitCouncilColonyMath.DaySource.Wall;
        UiKitCouncilColonyMath.DaySource Day(string kind, string way = "Feast", string id = "x") => UiKitCouncilColonyMath.DayPicture(kind, way, id);

        C(new[] { "Birthday", "Arrival", "FirstChild", "Rescue", "Death" }.All(k => Day(k) == Person), "a person's day by their face (a birthday, an arrival, a first child, a rescue, a death)");
        C(Day("Companion", "Remembrance") == Person && UiKitCouncilColonyMath.DayFallback("Companion") == Race,
            "a companion's day by the animal itself, else by its kind");
        C(Day("Wedding") == Couple, "a wedding by both faces");
        C(Day("Battle", "Feast", "battle|12") == People && Day("Battle", "Remembrance", "raid|Pirates|3") == People, "a battle by the enemy people's icon");
        C(Day("Battle", "Feast", "nemesis|abc") == Own && Day("Battle", "Feast", "return|abc") == Own, "a nemesis brought down or come back keeps Rimfolk's own mark");
        C(UiKitCouncilColonyMath.IsNemesis("nemesis|x") && UiKitCouncilColonyMath.IsNemesis("return|x") && !UiKitCouncilColonyMath.IsNemesis("battle|x")
          && !UiKitCouncilColonyMath.IsNemesis(null) && !UiKitCouncilColonyMath.IsNemesis("Nemesis|x"), "a nemesis's day known by its id, as the calendar names it");
        C(Day("NewCrop") == Thing && Day("CampGift", "Walk") == Thing, "a new crop, a camp's gift by the thing itself");
        C(Day("Foal") == Race && Day("GreatHunt", "Hunt") == Race && UiKitCouncilColonyMath.DayFallback("GreatHunt") == Hunt,
            "a foal by its kind, a great hunt by its game, else the game's hunt mark");
        C(Day("FaithDay", "Faith") == Faith && Day("Holiday", "Faith") == Faith && Day("Holiday", "Feast") == Own,
            "a faith's day by the faith; a named day only when it is kept as an evening of faith");
        C(Day("Harvest") == Harvest && Day("Homecoming") == Caravan && Day("FirstTrade", "Gifts") == Silver && Day("Walls", "Bonfire") == Wall,
            "the harvest, a homecoming, the first trade and the walls by the game's own marks and things");
        C(new[] { "Founding", "FirstSnow", "Situation", "Ambition", "Custom", "Parting", "Holiday" }.All(k => Day(k) == Own), "Rimfolk's own days keep their glyphs");
        C(Day("GodFestival") == Own && Day("GodFestival", "Faith") == Own && UiKitCouncilColonyMath.DayFallback("GodFestival") == Own,
            "a god's festival keeps Rimfolk's own glyph: the gods are unseen");
        C(Day(null, null, null) == Own && Day("SomethingNew") == Own && UiKitCouncilColonyMath.DayFallback(null) == Own, "an unknown kind keeps its glyph");
        C(new[] { "Birthday", "Wedding", "Battle", "NewCrop", "Foal", "FaithDay", "Harvest", "Homecoming", "FirstTrade", "Walls" }
            .All(k => UiKitCouncilColonyMath.DayFallback(k) == Own), "no second choice where the first has none to give");

        // ================= How a day is kept =================

        C(UiKitCouncilColonyMath.WayPicture("Feast") == UiKitCouncilColonyMath.WaySource.Meal && UiKitCouncilColonyMath.WayPicture("Remembrance") == UiKitCouncilColonyMath.WaySource.Grave
          && UiKitCouncilColonyMath.WayPicture("Games") == UiKitCouncilColonyMath.WaySource.Games && UiKitCouncilColonyMath.WayPicture("Bonfire") == UiKitCouncilColonyMath.WaySource.Fire
          && UiKitCouncilColonyMath.WayPicture("Hunt") == UiKitCouncilColonyMath.WaySource.Hunt && UiKitCouncilColonyMath.WayPicture("Planting") == UiKitCouncilColonyMath.WaySource.Sow
          && UiKitCouncilColonyMath.WayPicture("Faith") == UiKitCouncilColonyMath.WaySource.Faith,
            "a feast by a fine meal, a remembrance by a grave, games by the horseshoes, a bonfire by the campfire, a hunt, a planting, an evening of faith");
        C(new[] { "Rest", "Personal", "Gifts", "Walk", "Custom", null, "" }.All(w => UiKitCouncilColonyMath.WayPicture(w) == UiKitCouncilColonyMath.WaySource.None),
            "a rest day, a person's own day, gifts, a walk and a custom keep the pill's dot");

        // ================= Sizes, a meeting's faces, competence =================

        C(UiKitCouncilColonyMath.LineShift(false) == 0f && UiKitCouncilColonyMath.LineShift(true) == UiKitCouncilColonyMath.LineMark + UiKitCouncilColonyMath.LineMarkGap,
            "a line's words move only for a face");
        C(UiKitCouncilColonyMath.DayMark <= 24f && UiKitCouncilColonyMath.LineMark <= 20f && UiKitCouncilColonyMath.ColumnMark <= 16f,
            "a day's picture fits the glyph's place; a line's face fits its line");
        C(UiKitCouncilColonyMath.MeetingRank(true, false) == 0 && UiKitCouncilColonyMath.MeetingRank(true, true) == 0 && UiKitCouncilColonyMath.MeetingRank(false, true) == 1
          && UiKitCouncilColonyMath.MeetingRank(false, false) == -1, "a meeting's row: who came, then who is coming; nobody else");
        C(UiKitCouncilColonyMath.CompetenceFill(10f) == 0.5f && UiKitCouncilColonyMath.CompetenceFill(0f) == 0f && UiKitCouncilColonyMath.CompetenceFill(20f) == 1f
          && UiKitCouncilColonyMath.CompetenceFill(31f) == 1f && UiKitCouncilColonyMath.CompetenceFill(-3f) == 0f && UiKitCouncilColonyMath.CompetenceFill(float.NaN) == 0f,
            "competence on the skills' scale, a master's full, never past the bar");

        // ================= The code =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string kit = Code("UI/UiKitCouncilColony.cs"), kitMath = Code("UI/UiKitCouncilColonyMath.cs");
        string calendar = Code("Calendar/CalendarPanel.cs"), days = Code("Calendar/CalendarDay.cs"), chronicle = Code("UI/ChroniclePanel.cs");
        string wishes = Code("UI/WishesPanel.cs"), ambition = Code("UI/AmbitionPanel.cs"), goals = Code("Ambitions/AmbitionGoals.cs");
        string goals2 = Code("Ambitions/AmbitionGoals2.cs"), goals3 = Code("Ambitions/AmbitionGoals3.cs"), dilemmas = Code("UI/DilemmasPanel.cs");
        string overview = Code("UI/OverviewPanel.cs"), decrees = Code("UI/DecreePanel.cs"), ways = Code("UI/WaysPanel.cs");

        // Every kind of day and way of keeping one has a deliberate picture (or its glyph), so a new one is not left out unseen.
        List<string> EnumNames(string text, string name)
        {
            var m = Regex.Match(text, @"public enum " + name + @"\s*\{(?<body>[^}]*)\}");
            if (!m.Success) return new List<string>();
            string body = Regex.Replace(m.Groups["body"].Value, @"///[^\n]*|//[^\n]*", "");
            return body.Split(',').Select(s => s.Split('=')[0].Trim()).Where(s => s.Length > 0).ToList();
        }
        var kinds = EnumNames(days, "CalendarKind");
        var knownOwn = new HashSet<string> { "Founding", "FirstSnow", "Situation", "Ambition", "Custom", "Parting", "GodFestival", "Holiday" };
        C(kinds.Count >= 20, "the calendar's kinds read from their enum");
        C(kinds.All(k => Day(k) != Own || knownOwn.Contains(k)), "every kind of day has a picture of the game's, or is one of Rimfolk's own on purpose");
        var waysOf = EnumNames(days, "DayWay");
        var knownNone = new HashSet<string> { "Rest", "Personal", "Gifts", "Walk", "Custom" };
        C(waysOf.Count >= 10, "the ways of keeping a day read from their enum");
        C(waysOf.All(w => UiKitCouncilColonyMath.WayPicture(w) != UiKitCouncilColonyMath.WaySource.None || knownNone.Contains(w)),
            "every way of keeping a day has a picture, or keeps the pill's dot on purpose");
        C(!kitMath.Contains("using RimWorld") && !kitMath.Contains("using Verse") && !kitMath.Contains("UnityEngine"), "the rules plain .NET, tested as they are");

        // The kit: the game's own pictures, people by their faces, animals by the game's drawing, nothing found every frame.
        C(kit.Contains("\"UI/Designators/Hunt\"") && kit.Contains("\"UI/Designators/Harvest\"") && kit.Contains("\"UI/Designators/ZoneCreate_Growing\"")
          && kit.Contains("\"UI/Designators/Tame\"") && kit.Contains("\"UI/Commands/FormCaravan\"") && kit.Contains("t == BaseContent.BadTex ? null : t"),
            "the game's hunt, harvest, growing, tame and caravan marks, none where a version lacks one");
        C(kit.Contains("UiKit.Portrait(r, m.pawn, ring)") && kit.Contains("FaceTurn.Left") && kit.Contains("FaceTurn.Right"),
            "a person by their face, a couple by both faces turned to each other");
        C(kit.Contains("m.pawn.RaceProps?.Humanlike != true") && kit.Contains("Widgets.ThingIcon(r, m.pawn, m.pawn.Dead ? 0.5f : 1f)") && kit.Contains("An animal names itself"),
            "an animal by the game's own drawing of it (faded when dead), named on hover, never a person's card");
        C(kit.Contains("Previews.Hover(who, r)") && kit.Contains("Cards.Open(who)") && kit.Contains("m.pic.def?.LabelCap"),
            "a face shows its preview and opens its card; a thing names itself");
        C(kit.Contains("lineMarks.TryGetValue(e, out var m)") && kit.Contains("lineMarks.Count >= 3000") && kit.Contains("lineMarks[e] = m;"),
            "a line's mark found once for the line and kept");
        C(kit.Contains("return f == null || f.IsPlayer || f.Hidden ? null : f;") && kit.Contains("UiKitRegionMath.LeadParty"),
            "a line's people by the region's rule, never the colony's own nor a hidden one");
        C(kit.Contains("Time.realtimeSinceStartup - goneAt > GoneFor || goneGame != Current.Game") && kit.Contains("const float GoneFor = 30f")
          && kit.Contains("if (!missing) return found;"), "the dead looked for at most twice a minute, only while a day needs them, afresh in a new game");
        C(kit.Contains("AllBuildingsColonistOfClass<Building_Grave>()") && kit.Contains("PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead"),
            "the dead found in the world and in the colony's graves");
        C(kit.Contains("public static bool Same(UiKitRegion.Picture a, UiKitRegion.Picture b)") && calendar.Contains("if (UiKitCouncilColony.Same(r.mark.pic, r.wayPic)) r.wayPic = UiKitRegion.None;"),
            "the same picture never twice on a row (a faith's day kept as an evening of faith)");
        C(kit.Contains("if (races == null)") && kit.Contains("StringComparer.OrdinalIgnoreCase"), "an animal's kind by its name, the names made once");
        C(kit.Contains("BandFits(") && kit.Contains("mores[n] ??=") && kit.Contains("UiKit.KeptWidth(\"+99\", GameFont.Tiny)"),
            "a row of faces as many as fit, then how many more, the count's words made once");
        C(kit.Contains("CouncilLog.ErrorOnce(\"calendar: a day's picture\", e)") && kit.Contains("CouncilLog.ErrorOnce(\"ambition: a goal's picture\", e)")
          && kit.Contains("CouncilLog.ErrorOnce(\"council window: a line's mark\", ex)"), "a picture that can't be found leaves the glyph, once in the log");
        C(!kit.Contains("Scribe") && !kit.Contains("ExposeData") && !kitMath.Contains("Scribe"), "nothing new saved");
        C(!kit.Contains("Translate(") && !kitMath.Contains("Translate("), "no new words: the pictures name what the words already say");
        C(!kit.Contains("Gods.") && !kit.Contains("Favour") && !kit.Contains("GodLore"), "no god shown, no favour");

        // The calendar: each day by what it is about, its way by its picture, worked out with the rows once a second.
        int rows = calendar.IndexOf("private static List<Row> Rows(", StringComparison.Ordinal), drawDay = calendar.IndexOf("private static float DrawDay(", StringComparison.Ordinal);
        C(rows > 0 && drawDay > rows, "the calendar's rows and their drawing found");
        if (rows > 0 && drawDay > rows)
        {
            string rowsBody = calendar.Substring(rows, drawDay - rows), drawBody = calendar.Substring(drawDay);
            C(rowsBody.Contains("UiKitCouncilColony.PeopleById(cal.days, map)") && rowsBody.Contains("r.mark = UiKitCouncilColony.DayMark(d, byId)")
              && rowsBody.Contains("r.wayPic = UiKitCouncilColony.WayPicture(d.way, d.subject)"), "a day's picture and its way's made with its row");
            C(calendar.Contains("UiCache.Get(cal, 4101, () => Rows(cal, map, today))"), "the rows made once a second, as before");
            C(drawBody.Contains("if (row.mark.Has)") && drawBody.Contains("UiKitCouncilColony.DrawLinked(") && drawBody.Contains("else UiKit.Icon(new Rect(x + 6f, y + 6f, 20f, 20f), KindIcon(d)"),
                "the day's picture where it has one, else its glyph, gold when near either way");
            C(drawBody.Contains("UiKitRegion.PicturePill(px, y + 5f, new UiKit.PillSpec(row.way, WayColor(d.way), null, row.wayTip), row.wayPic)"),
                "the way's pill with its picture, its colour and tooltip as before");
            C(!drawBody.Substring(0, drawBody.IndexOf("private static List<FloatMenuOption> Options", StringComparison.Ordinal)).Contains("DayMark(d"),
                "no picture looked for while drawing");
        }
        C(calendar.Contains("private readonly Dictionary<DayWay, UiKitRegion.Picture> wayPics") && calendar.Contains("UiKitRegion.Draw(new Rect(0f, y + 3f, 20f, 20f), WayPic(wy))")
          && calendar.Contains("new Rect(26f, y, inRect.width - 26f, 26f)"), "naming a day: each way with its picture beside its choice, the pictures made once");

        // The chronicle, the wishes' and the ambitions' histories: who each line is about before its words.
        C(chronicle.Contains("var mark = UiKitCouncilColony.MarkOf(e, colonists);") && chronicle.Contains("UiKitCouncilColony.LineMark(TextX, y + 4f, mark, UiKit.WithAlpha(color, 0.8f))")
          && chronicle.Contains("LinkText.Height(TextOf(e, comp), width - TextX - shift - 6f)") && chronicle.Contains("new Rect(TextX + shift, y + 3f, width - TextX - shift - 6f, h - 6f)"),
            "a chronicle line's face before its words, its height measured for the room left");
        C(chronicle.Contains("internal static Dictionary<Ref, Pawn> Colonists(CouncilGameComponent comp)") && chronicle.Contains("UiCache.Get(comp, 94,"),
            "the colony's people found every few seconds, as before, shared with the other histories");
        C(wishes.Contains("UiKitCouncilColony.MarkOf(e, ChroniclePanel.Colonists(comp))") && wishes.Contains("UiKitCouncilColony.LineMark(dateW + 22f, y + 3f, mark,")
          && wishes.Contains("width - dateW - 28f - shift"), "the wishes' history with whose wish it was");
        C(ambition.Contains("var mark = UiKitCouncilColony.MarkOf(e, colonists);") && ambition.Contains("UiKitCouncilColony.LineMark(dateW + 22f, y + 3f, mark,"),
            "the ambitions' history with who put it forward or saw it through");

        // An ambition's goals by the thing they are about, a meeting's faces.
        C(goals.Contains("public virtual ThingDef Pictured(Map map) => null;") && goals.Contains("it changes nothing"), "a goal's picture none unless the goal names one, and read only");
        C(goals.Contains("protected ThingDef BuiltOr(Map map, System.Func<ThingDef, bool> pred, params string[] preferred)")
          && goals.Contains("var piece = Showpiece(map)?.def;") && goals.Contains("return Avail.BestBuildable(map, pred, preferred);"),
            "what was built for it, else the colony's own, else the best it could build (any mod's thing alike)");
        int pictured = Regex.Matches(goals + goals2 + goals3, @"public override ThingDef Pictured\(Map map\)").Count;
        C(pictured >= 20, "the goals about one thing name it (" + pictured + ")");
        C(!Regex.IsMatch(goals + goals2 + goals3, @"Pictured\(Map map\)[^\n]*((?<![=!<>])=(?![=>])|\+\+|--|\.Add\(|\.Remove\()"), "a goal's picture sets nothing");
        C(goals.Contains("public static ThingDef PictureOf(Map map, string kind)") && goals3.Contains("Goal_Stock.PictureOf(map, kind)")
          && goals.Contains("resourceCounter.GetCount"), "a stock by what the colony keeps most of (its medicine, its drink, its firewood)");
        C(kit.Contains("if (g is Goal_Animals) return Of(TameTex);"), "taming by the game's tame mark");
        C(ambition.Contains("UiCache.Get(a, 100 + gi, () => UiKitCouncilColony.GoalPicture(g, a.map), 3f)") && ambition.Contains("float textW = width - 40f - picW - barW - 12f;"),
            "a goal's picture found a few times a minute, its words in the room left");
        C(ambition.Contains("UiCache.Get(tracker, -4, () => MeetingFaces(m))") && ambition.Contains("UiKitCouncilColony.Faces(") && ambition.Contains("facesH"),
            "a meeting's faces under its words, made once a second, the card measured for them");
        C(ambition.Contains("rank == 0 ? UiKit.Done : UiKit.Faint") && ambition.Contains("m.attendees"), "who came ringed as done, who is coming faint; those in the room for an older meeting");

        // The dilemmas: the letter's own look, who by their face, how it went as a chip.
        C(dilemmas.Contains("look?.Icon ?? Icons.Decree, look?.color ?? UiKit.Gold"), "a waiting question by its letter's own look, as it waits in the letter stack");
        C(dilemmas.Contains("UiKit.StateChip(x, chipY, l.went, l.wentColor, w)") && dilemmas.Contains("l.wentSub, UiKit.Faint, GameFont.Tiny"),
            "how it went as a status chip, what came of it beneath");
        C(dilemmas.Contains("whoMark = WhoMark(r.who, colonists)") && dilemmas.Contains("whoMark = WhoMark(a.who, colonists)")
          && dilemmas.Contains("UiKitCouncilColony.Draw(new Rect(x, r.y + (r.height - side) / 2f, side, side), mark, UiKit.Faint)"),
            "who it was about by their face (a people by its icon), found with the table once a second");
        C(dilemmas.Contains("f == null || f.IsPlayer || f.Hidden ? UiKitCouncilColony.None"), "never the colony's own people's icon nor a hidden one's");

        // The overview: the wealth by its silver, each line by what it is about.
        C(overview.Contains("m.silver = UiKitRegion.Of(ThingDefOf.Silver);") && overview.Contains("m.tiles[m.tiles.Count - 1].pic = m.silver;")
          && overview.Contains("if (t.pic.Has) UiKitRegion.Draw(ir, t.pic);") && overview.Contains("Icons.Trader,\n                    m.silver);"),
            "the wealth's tile and graph by the silver it is counted in");
        C(overview.Contains("s.suggestThing != null ? new UiKitCouncilColony.Mark(UiKitRegion.Of(s.suggestThing))") && overview.Contains("new UiKitCouncilColony.Mark(UiKitRegion.Of(r.faction))")
          && overview.Contains("marks.Add(new UiKitCouncilColony.Mark(leader));") && overview.Contains("marks.Add(UiKitCouncilColony.MarkOf(e, colonists));"),
            "a need by the thing that answers it, a fight by its people, the herd's leader as itself, the chronicle's lines by who they are about");
        C(Regex.Matches(overview, @"list\.Add\(").Count <= Regex.Matches(overview, @"marks\.Add\(").Count + 1,
            "each line's picture added with its words, the lists in step");
        C(overview.Contains("else UiKit.DiscFill(new Rect(marked ? x + 8f + (side - 4f) / 2f : x + 8f, ly + 5f, 4f, 4f), dot);"),
            "a line with no picture keeps its dot, in the picture's place when the card has pictures");

        // The offices: competence as a bar, the candidates by their pictures; the support's tooltip joined once.
        C(decrees.Contains("UiKit.Bar(new Rect(cx, y + rh / 2f - 3f, 40f, 6f), UiKitCouncilColonyMath.CompetenceFill(competence), UiKit.Gold)") && decrees.Contains("if (cw >= 90f)"),
            "an office holder's competence as a small bar beside its number, where there is room");
        C(decrees.Contains("() => AppointNow(comp, offices, office, p, seatNow),\n                                p, Color.white)") && decrees.Contains("null, p, Color.white)"),
            "the appoint menu with each candidate by the game's own picture of them");
        C(decrees.Contains("l.reactionTip = string.Join(") && decrees.Contains("TooltipHandler.TipRegion(new Rect(textX, cy - 2f, textW, 16f), l.reactionTip)")
          && !decrees.Contains("string.Join(\"\\n\", l.reactionTips.Where(t => t != null)));"), "the support bar's tooltip joined with the card, not every frame");

        // The Ways page: its lines once a second, the kit's bar.
        C(ways.Contains("UiCache.Get(ch, 82, () => HistoryLines(ch))") && ways.Contains("UiKit.Bar(bar, progress, known ? Pos : UiKit.Faint)"),
            "what shaped the ways made once a second; the traits' bars the kit's own");

        // Left as they were: the region's files, the People and Week panels, the window's tabs.
        C(!Code("UI/MainTabWindow_Council.cs").Contains("UiKitCouncilColony") && !Code("UI/PageButtons.cs").Contains("UiKitCouncilColony"),
            "the window's tabs and page buttons untouched by this review");
        return n;
    }
}
