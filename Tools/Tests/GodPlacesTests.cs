using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The gods' places and their rites (Source/ColonyCouncil/Gods/Worship/GodPlaces*.cs, GodRites.cs; the player's request of
/// 24 November 2026, docs/gods-altars-proposals.md): who may have a place, how many, what suits, upkeep, a rite's outcome
/// and what each outcome brings (never nothing), the week's service, pilgrims, oaths, keepsakes; and in the source: the
/// dedication no longer pleases a god by itself, it waits for an offering and gathers the believers, the rites' fruit is
/// shared, the god's answer goes through the gods' touch, and every rite's blessing exists for every god's own.
/// </summary>
public static class GodPlacesTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "gods' places: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil", "Gods");
        string Read(string rel) => File.ReadAllText(Path.Combine(src, rel));

        // ================= Who, and how many (the player, 6 December 2026: "they should be selective, and it should make sense") =================

        C(GodPlacesMath.Seeker(5f, 3f) && !GodPlacesMath.Seeker(5f, 12f) && !GodPlacesMath.Seeker(0f, 1f) && !GodPlacesMath.Seeker(PawnGodsMath.LeansFrom, 1f)
          && !GodPlacesMath.Seeker(5f, -1f),
            "a seeker: some belief lately grown, not yet leaning (they grow at its rites, and give it no place)");
        C(GodPlacesMath.TrulyHolds(BeliefWord.None, true) && GodPlacesMath.TrulyHolds(BeliefWord.Holds, false) && GodPlacesMath.TrulyHolds(BeliefWord.Devoted, false)
          && GodPlacesMath.TrulyHolds(BeliefWord.Fervent, false) && !GodPlacesMath.TrulyHolds(BeliefWord.Leans, false) && !GodPlacesMath.TrulyHolds(BeliefWord.None, false),
            "truly holding a god: one's own, or holding it or more; leaning is not enough");
        C(GodPlacesMath.MayKeep(BeliefWord.Holds, false, false) && !GodPlacesMath.MayKeep(BeliefWord.Leans, false, false) && GodPlacesMath.MayKeep(BeliefWord.Leans, false, true)
          && !GodPlacesMath.MayKeep(BeliefWord.Dread, false, true) && GodPlacesMath.MayKeep(BeliefWord.None, true, false),
            "a keeper truly holds the god, or leans toward one that has shown itself; never one in dread of it");
        C(GodPlacesMath.KeeperRefuses(true, false, BeliefWord.None) && GodPlacesMath.KeeperRefuses(false, true, BeliefWord.Devoted) && GodPlacesMath.KeeperRefuses(false, true, BeliefWord.Fervent)
          && !GodPlacesMath.KeeperRefuses(false, true, BeliefWord.Holds) && !GodPlacesMath.KeeperRefuses(false, false, BeliefWord.Fervent),
            "one who holds its rival, or is devoted to another god of their own, won't keep its place");

        PlaceGate G(PlaceSuit suit = PlaceSuit.Yes, bool known = true, int places = 0, bool temple = false, bool hasTemple = false, bool? fits = null, bool keeper = true,
            bool pending = false, float since = -1f, bool council = false, bool gift = true) =>
            GodPlacesMath.Gate(suit, known, places, temple, hasTemple, fits, keeper, pending, since, council, gift);
        C(G() == PlaceGate.Open && G(since: GodPlacesMath.SeasonDays) == PlaceGate.Open && G(fits: true) == PlaceGate.Open,
            "a god the colony knows, a keeper, a gift, the last place a season old: it may be given");
        C(G(PlaceSuit.No) == PlaceGate.NotAPlace && G(PlaceSuit.GraveNotDead, false) == PlaceGate.GraveNotDead && G(PlaceSuit.ArtTooPoor, places: 2) == PlaceGate.ArtTooPoor,
            "the thing itself is said first");
        C(G(known: false) == PlaceGate.Unknown && G(known: false, keeper: false, gift: false, since: 1f) == PlaceGate.Unknown,
            "a god nobody truly holds and that has never shown itself has no place");
        C(G(places: 1) == PlaceGate.TempleOnly && G(places: 1, temple: true) == PlaceGate.Open && G(places: 1, temple: true, hasTemple: true) == PlaceGate.HasTemple
          && G(places: GodPlacesMath.MostPlaces, temple: true) == PlaceGate.HasTemple,
            "one place a god at a home; a second only as its temple; never a third");
        C(G(fits: false) == PlaceGate.Unsuited && G(places: 1, temple: true, fits: false) == PlaceGate.Open,
            "its first place only where its believers would have it; a temple is the fine room itself");
        C(G(keeper: false) == PlaceGate.NoKeeper && G(pending: true) == PlaceGate.OnePending, "nobody to keep it, or another place being given: not now");
        C(G(since: 0f) == PlaceGate.TooSoon && G(since: GodPlacesMath.SeasonDays - 0.5f) == PlaceGate.TooSoon && G(since: 2f, council: true) == PlaceGate.Open
          && G(since: -1f) == PlaceGate.Open,
            "a new place at a home once the last has stood a season, sooner if the council agrees; the first at any time");
        C(G(gift: false) == PlaceGate.NoGift, "no founding gift in the stores: not yet");
        C(G(keeper: false, pending: true, since: 1f, gift: false) == PlaceGate.NoKeeper && G(pending: true, since: 1f, gift: false) == PlaceGate.OnePending
          && G(since: 1f, gift: false) == PlaceGate.TooSoon,
            "the reasons in the order the colony would say them");

        // ================= The founding gift =================

        float tribe = GodPlacesMath.FoundingWorth(5, 20000f, 0), spacer = GodPlacesMath.FoundingWorth(5, 20000f, 3);
        float poor = GodPlacesMath.FoundingWorth(5, 0f, 1), rich = GodPlacesMath.FoundingWorth(5, 300000f, 1);
        C(tribe < spacer && poor < rich && GodPlacesMath.FoundingWorth(1, 0f, 0) >= 20f && GodPlacesMath.FoundingWorth(60, 1e7f, 3) == 300f,
            "the founding gift is worth more for a richer colony and a later age, from 20 to 300 silver");
        C(poor >= WorshipMath.OfferingValueTarget(5), "a gift of real value: at least one of the colony's everyday gifts");
        C(GodPlacesMath.FoundingEnough(50f, 100f) && !GodPlacesMath.FoundingEnough(49f, 100f) && GodPlacesMath.FoundingFit >= 0.8f,
            "at least half its worth, and of the kinds its believers say it loves");

        // ================= What each place does nearby, and each god's own rite =================

        foreach (GodDomain d in Enum.GetValues(typeof(GodDomain)))
        {
            if (d == GodDomain.None || d == GodDomain.Way) continue;
            C(GodPlacesMath.EffectOf(d, GodDomain.None) != PlaceEffect.None, "every domain's place does its own thing nearby (" + d + ")");
            C(GodPlacesMath.WayOf(d, GodDomain.None) != RiteWay.Plain, "every domain has its own rite (" + d + ")");
        }
        C(GodPlacesMath.EffectOf(GodDomain.Way, GodDomain.Harvest) == PlaceEffect.Fields && GodPlacesMath.WayOf(GodDomain.Way, GodDomain.Hearth) == RiteWay.Fire
          && GodPlacesMath.WayOf(GodDomain.None, GodDomain.None) == RiteWay.Plain && GodPlacesMath.EffectOf(GodDomain.None, GodDomain.None) == PlaceEffect.None,
            "a god of the way goes by its second domain; one of none keeps a plain rite");
        C(GodPlacesMath.EffectOn(true, false, false) && !GodPlacesMath.EffectOn(false, false, false) && !GodPlacesMath.EffectOn(true, true, false)
          && !GodPlacesMath.EffectOn(true, false, true),
            "only a kept place does its thing: not a cold one, a defiled one or one held unlucky");
        C(GodPlacesMath.EffectReach(true) > GodPlacesMath.EffectReach(false) && GodPlacesMath.EffectStage(true) == 1 && GodPlacesMath.EffectStage(false) == 0,
            "a holy place reaches a little further and is felt a little more");
        foreach (RiteWay w in Enum.GetValues(typeof(RiteWay)))
        {
            int hours = Enumerable.Range(0, 24).Count(h => GodPlacesMath.WayHour(w, h));
            C(hours >= 4 && hours <= 12, "a rite's hours are a window of a few hours (" + w + ", " + hours + ")");
        }
        C(GodPlacesMath.WayHour(RiteWay.Candle, 23) && GodPlacesMath.WayHour(RiteWay.Candle, 2) && !GodPlacesMath.WayHour(RiteWay.Candle, 12)
          && GodPlacesMath.WayHour(RiteWay.Fire, 18) && !GodPlacesMath.WayHour(RiteWay.Fire, 8) && GodPlacesMath.WayHour(RiteWay.Grain, 7) && !GodPlacesMath.WayHour(RiteWay.Grain, 20)
          && GodPlacesMath.WayHour(RiteWay.Dark, 1) && !GodPlacesMath.WayHour(RiteWay.Dark, 22) && GodPlacesMath.WayHour(RiteWay.Tool, 12),
            "the night's candles past midnight, the hearth's fire in the evening, the grain in the morning, the tools by day");
        C(GodPlacesMath.WaySilent(RiteWay.Silence) && GodPlacesMath.WaySilent(RiteWay.Dark) && !GodPlacesMath.WaySilent(RiteWay.Fire),
            "the dead's and the void's rites are kept without a chant");

        // ================= The place shows its care; holy, unlucky, defiled =================

        C(GodPlacesMath.CareOf(1f, 0f, false) == PlaceCare.New && GodPlacesMath.CareOf(10f, 1f, false) == PlaceCare.Kept
          && GodPlacesMath.CareOf(GodPlacesMath.LongKeptDays, 2f, false) == PlaceCare.LongKept
          && GodPlacesMath.CareOf(GodPlacesMath.LongKeptDays, GodPlacesMath.WellTendedDays + 1f, false) == PlaceCare.Kept
          && GodPlacesMath.CareOf(60f, GodPlacesMath.NeglectDays + 1f, false) == PlaceCare.Cold && GodPlacesMath.CareOf(60f, 0f, true) == PlaceCare.Defiled,
            "new, kept, long kept (a month, tended within the week), gone cold (a season untended), defiled");
        C(GodPlacesMath.ShowsCare(PlaceCare.LongKept) && !GodPlacesMath.ShowsCare(PlaceCare.Kept) && !GodPlacesMath.ShowsCare(PlaceCare.Cold) && !GodPlacesMath.ShowsCare(PlaceCare.Defiled),
            "only a long-kept place gets things set out by it");
        C(GodPlacesMath.NightGlow(PlaceCare.LongKept, true) > GodPlacesMath.NightGlow(PlaceCare.LongKept, false) && GodPlacesMath.NightGlow(PlaceCare.LongKept, false) > 0f
          && GodPlacesMath.NightGlow(PlaceCare.Kept, false) == 0f && GodPlacesMath.NightGlow(PlaceCare.Kept, true) > 0f && GodPlacesMath.NightGlow(PlaceCare.Cold, true) == 0f
          && GodPlacesMath.NightGlow(PlaceCare.Defiled, true) == 0f && GodPlacesMath.NightGlow(PlaceCare.LongKept, true) < 0.5f,
            "a faint glow at night where it is long kept or holy; none where it is cold or defiled");
        C(GodPlacesMath.TendEveryDays < GodPlacesMath.WellTendedDays && GodPlacesMath.WellTendedDays < GodPlacesMath.NeglectDays,
            "a keeper who tends it every couple of days keeps it well");
        C(GodPlacesMath.MakesUnlucky(RiteOutcome.Poor, false) && !GodPlacesMath.MakesUnlucky(RiteOutcome.Poor, true) && !GodPlacesMath.MakesUnlucky(RiteOutcome.Plain, false)
          && GodPlacesMath.LiftsUnlucky(RiteOutcome.Good) && GodPlacesMath.LiftsUnlucky(RiteOutcome.Fine) && !GodPlacesMath.LiftsUnlucky(RiteOutcome.Plain),
            "a rite gone badly makes its place unlucky (not a holy one); a good rite there lifts it");
        float evenRite = GodPlacesMath.RiteScore(3, 6, false, 5, false, 0f, 1f, true, false, false, 0.5f);
        C(GodPlacesMath.RiteScore(3, 6, false, 5, false, 0f, 1f, true, false, false, 0.5f, 1) > evenRite
          && GodPlacesMath.RiteScore(3, 6, false, 5, false, 0f, 1f, true, false, false, 0.5f, -1) < evenRite,
            "a rite at a holy place goes a little better, at an unlucky one a little worse");
        C(GodPlacesMath.HolyAnswer > 1f && GodPlacesMath.HolyAnswer < 1.5f, "a prayer at a holy place is answered a little more often");
        C(GodPlacesMath.DefileChance <= 0.5f && GodPlacesMath.DefileGapDays >= 10 && GodPlacesMath.TempleSign(true) > GodPlacesMath.TempleSign(false)
          && GodPlacesMath.TempleSign(true) <= 0.05f && GodPlacesMath.TempleSignDays >= 30 && GodPlacesMath.BeastChance < 0.25f,
            "raiders defile a place rarely; an animal comes rarely; a temple's sign rarer still, a little less rare where it is holy");

        // ================= What suits (A3) =================

        C(GodPlacesMath.Suits(true, false, false, false, -1) == PlaceSuit.No, "a shield generator called a shrine is no place");
        C(GodPlacesMath.Suits(false, true, false, true, 4) == PlaceSuit.GraveNotDead && GodPlacesMath.Suits(false, true, true, true, 0) == PlaceSuit.Yes,
            "a grave or a sarcophagus only for a god of the dead, whatever its art");
        C(GodPlacesMath.Suits(false, false, false, true, 2) == PlaceSuit.ArtTooPoor && GodPlacesMath.Suits(false, false, false, true, GodPlacesMath.ArtQualityLeast) == PlaceSuit.Yes
          && GodPlacesMath.Suits(false, false, false, false, -1) == PlaceSuit.Yes,
            "a sculpture only of good quality or better; an altar always");
        C(GodPlacesMath.FitFactor(true) > 1f && GodPlacesMath.FitFactor(false) < 1f && GodPlacesMath.FitFactor(false) > 0.8f && GodPlacesMath.FitFactor(null) == 1f,
            "a place its believers say the god likes counts a little more; one that isn't, a little less; no liking known, as it is");

        // ================= Upkeep (A5, A6) =================

        C(!GodPlacesMath.Neglected(GodPlacesMath.NeglectDays) && GodPlacesMath.Neglected(GodPlacesMath.NeglectDays + 1), "untended for a season: neglected");
        C(GodPlacesMath.UndedicateFavour(0f) == -1f && GodPlacesMath.UndedicateFavour(30f) < GodPlacesMath.UndedicateFavour(5f) && GodPlacesMath.UndedicateFavour(1000f) == -7f,
            "taken from its god: felt the more the longer it was kept, to a limit");

        // ================= A rite's outcome and what it brings =================

        float plain = GodPlacesMath.RiteScore(2, 4, false, 6, false, 0.2f, 1f, true, false, false, 0.5f);
        C(GodPlacesMath.Outcome(plain) == RiteOutcome.Plain, "an ordinary rite with an offering goes as such rites go (" + plain.ToString("0.00") + ")");
        float best = GodPlacesMath.RiteScore(6, 6, true, 15, true, 1f, 1.2f, true, true, false, 0.9f);
        C(GodPlacesMath.Outcome(best) == RiteOutcome.Fine, "everyone there, a priest, a fine temple, a keepsake: a fine rite");
        float worst = GodPlacesMath.RiteScore(1, 6, false, 0, false, 0f, 0.9f, false, false, true, 0.1f);
        C(GodPlacesMath.Outcome(worst) == RiteOutcome.Poor, "alone at a neglected place on a bad day: a poor rite");
        C(GodPlacesMath.RiteScore(3, 6, false, 5, false, 0f, 1f, false, false, true, 0.5f) < GodPlacesMath.RiteScore(3, 6, false, 5, false, 0f, 1f, false, false, false, 0.5f)
          && GodPlacesMath.RiteScore(3, 6, false, 5, true, 0f, 1f, false, false, false, 0.5f) > GodPlacesMath.RiteScore(3, 6, false, 5, false, 0f, 1f, false, false, false, 0.5f)
          && GodPlacesMath.RiteScore(6, 6, false, 5, false, 0f, 1f, false, false, false, 0.5f) > GodPlacesMath.RiteScore(1, 6, false, 5, false, 0f, 1f, false, false, false, 0.5f),
            "neglect lowers it; a temple and more of the believers raise it");
        foreach (RiteOutcome o in Enum.GetValues(typeof(RiteOutcome)))
        {
            // The player: "not just be for flavor only. They should then always have some game impact".
            C(GodPlacesMath.RiteFavour(o, RiteKind.Service) > 0f && GodPlacesMath.BeliefScale(o, 1f) > 0f, "every rite moves belief and the god's regard (" + o + ")");
            C(o == RiteOutcome.Poor ? GodPlacesMath.BlessLevel(o) == 0 && GodPlacesMath.AnswerChance(o, RiteKind.Festival, 1.2f) == 0f
                    : GodPlacesMath.BlessLevel(o) == (int)o && GodPlacesMath.AnswerChance(o, RiteKind.Service, 1f) > 0f,
                "a blessing of the god's kind and a chance of its answer for all but a poor rite (" + o + ")");
            C(GodPlacesMath.MoodStage(o) == (int)o, "the mood's stage follows how it went (" + o + ")");
        }
        C(GodPlacesMath.BlessLevel(RiteOutcome.Fine) > GodPlacesMath.BlessLevel(RiteOutcome.Plain)
          && GodPlacesMath.AnswerChance(RiteOutcome.Fine, RiteKind.Service, 1f) > GodPlacesMath.AnswerChance(RiteOutcome.Good, RiteKind.Service, 1f)
          && GodPlacesMath.AnswerChance(RiteOutcome.Good, RiteKind.Dedication, 1f) > GodPlacesMath.AnswerChance(RiteOutcome.Good, RiteKind.Service, 1f)
          && GodPlacesMath.AnswerChance(RiteOutcome.Fine, RiteKind.Festival, 2f) <= 0.5f,
            "the better it went the more it brings; a dedication or a festival more than a week's service; never more than even odds of an answer");
        C(GodPlacesMath.AnswerLean(RiteOutcome.Fine, 1.2f) > GodPlacesMath.AnswerLean(RiteOutcome.Plain, 1f) && GodPlacesMath.AnswerLean(RiteOutcome.Plain, 0.9f) >= 0.5f,
            "what follows an answered rite leans by how it went");
        C(GodPlacesMath.RoomFine(true, 100f, 0, 0) == 1f && GodPlacesMath.RoomFine(true, 20f, 0, 0) == 0f && GodPlacesMath.RoomFine(false, 0f, 3, 1) > GodPlacesMath.RoomFine(false, 0f, 0, 0)
          && GodPlacesMath.RoomFine(false, 0f, 20, 0) <= 0.6f,
            "the place's room: indoors by its impressiveness, outdoors by what stands round it");

        // ================= Service, pilgrims, oaths, keepsakes =================

        C(GodPlacesMath.ServiceDays == 7, "a temple's service once a week, at its god's own hour");
        C(GodPlacesMath.PilgrimGift(3) >= 30 && GodPlacesMath.PilgrimGift(100) == 150 && GodPlacesMath.PilgrimGoodwill > 0, "pilgrims leave a gift by the home's size, and their people's goodwill");
        C(GodPlacesMath.OathWeight > 1f && GodPlacesMath.OathKeptFavour > 0f, "an oath sworn at the place weighs more");

        // ================= In the source =================

        string shrines = Read("Worship/Shrines.cs");
        string rites = Read("Worship/GodRites.cs");
        string places = Read("Worship/GodPlaces.cs");
        C(!shrines.Contains("WorshipMath.DedicateFavour"), "the dedication itself pleases no god (A5)");
        string window = Read("Worship/GodPlaceWindow.cs");
        string keep = Read("Worship/GodPlacesKeep.cs");
        string keys = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_GodPlaces.xml"));
        string worshipKeys = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Worship.xml"));
        string keepDefs = File.ReadAllText(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Worship_Keep.xml"));
        C(shrines.Contains("GodPlaces.WhyNot(t, g)") && window.Contains("GodPlaces.GateOf(place, g)") && window.Contains("GodPlaces.GateWords(gate, place, g)"),
            "asking and the place's window both follow who may have a place, the window with why not");
        C(window.Contains("class Dialog_GodPlace : FramedWindow") && window.Contains(": base(\"GodPlace\")")
          && File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "FramedWindowsMath.cs")).Contains("new FrameKey(\"GodPlace\""),
            "the place's window is in Rimfolk's frame, with its least size");
        C(window.Contains("UiKit.Portrait(") && window.Contains("UiKit.ThingChip(0f, y, gift.def") && window.Contains("DialogsUi.Silver(") && window.Contains("UiKit.Pill(")
          && window.Contains("UiKit.DiscFill(") && !window.Contains("GodSigns"),
            "the window shows keepers by portrait, the gift by its own icon and its worth by silver's, pills, and each god by its colours (no sign by a shrine)");
        C(shrines.Contains("Find.WindowStack.Add(new Dialog_GodPlace(t))") && window.Contains("Shrines.Ask(place, chosen, keeper)"),
            "the place's button opens its window, and the window asks for the place with its keeper");
        C(shrines.Contains("founding = true") && Read("Worship/Offerings.cs").Contains("if (o.founding)") && Read("Worship/Offerings.cs").Contains("public static Thing PickFounding("),
            "the founding gift is of the god's own kind and carried by its keeper");
        C(places.Contains("GodPlacesKeep.Grandfather(s, map)") && keep.Contains("public static void Grandfather(ShrineRecord s, Map map)"),
            "a place from an older save gets a keeper of its own, its most devout believer");
        C(shrines.Contains("!s.Defiled") && places.Contains("Shrines.Of(map, g).Where(s => !Neglected(s))"),
            "a defiled place counts for nothing until it is cleaned");
        C(Regex.IsMatch(Read("Worship/Offerings.cs"), @"public static void Daily\(WorshipBook b, Map map, int now\)[\s\S]*?foreach \(var s in Shrines\.Of\(map, null\)\)"),
            "no offering is carried to a defiled place before it is cleansed (the day's offerings go to the places that count)");
        C(rites.Contains("GodPlacesKeep.Luck(place)") && rites.Contains("GodPlacesKeep.RiteWent(place, g, o)") && rites.Contains("GodPlacesKeep.Answered(place, g, leader)")
          && Read("Worship/Prayers.cs").Contains("GodPlacesKeep.Answered(at, g, p)") && Read("Worship/Prayers.cs").Contains("GodPlacesMath.HolyAnswer"),
            "an answered prayer or rite makes the place holy; a rite gone badly, unlucky; both felt at the next rite and prayer");
        C(rites.Contains("GodPlacesMath.WayHour(GodPlacesKeep.WayOf(g), hour)") && shrines.Contains("GodPlacesMath.WayHour(GodPlacesKeep.WayOf(g), GenLocalDate.HourOfDay(map))"),
            "each god's service and dedication at its own hour");
        C(keep.Contains("QWGodFx.On") && keep.Contains("FleckMaker."), "each rite's look: Quiet Wonders' effects, the game's own when it is off");
        C(keep.Contains("Tell.Message(") && keep.Contains("MessageTypeDefOf.NegativeEvent") && keep.Contains("class JobDriver_DefilePlace"),
            "raiders defile a place on the map, and it is shown");
        C(keep.Contains("Worship.Sign(g, map, s.thing.Position, PresenceKind.Omen"), "a temple's sign goes through the gods' own signs, told as what was seen");
        foreach (RiteWay w in Enum.GetValues(typeof(RiteWay)))
        {
            C(keys.Contains("<CC_GP_Way_" + w + ">") && keys.Contains("<CC_GP_WayHour_" + w + ">") && keys.Contains("<CC_GP_WayDo_" + w + ">"), "the rite of " + w + " in words");
            int from = GodPlacesMath.WayHours(w).from;
            C(from >= 0 && from < 24, "the rite of " + w + " starts within the day");
        }
        foreach (PlaceEffect e in Enum.GetValues(typeof(PlaceEffect)))
        {
            if (e == PlaceEffect.None) continue;
            C(keys.Contains("<CC_GP_Card_Near_" + e + ">"), "what a place does nearby, on its card (" + e + ")");
            C(Regex.Matches(keepDefs, "<defName>Rimfolk_Place_" + e + @"</defName>[\s\S]*?</ThoughtDef>").Cast<Match>().FirstOrDefault()?.Value.Split("<baseMoodEffect>").Length - 1 == 2,
                "its mood, kept and holy (" + e + ")");
        }
        foreach (PlaceCare care in Enum.GetValues(typeof(PlaceCare)))
            C(keys.Contains("<CC_GP_Care_" + care + ">"), "how a place is kept, as a pill (" + care + ")");
        foreach (PlaceGate gate in Enum.GetValues(typeof(PlaceGate)))
        {
            if (gate == PlaceGate.Open) continue;
            C(keys.Contains("<CC_GP_Why_" + gate + ">") || worshipKeys.Contains("<CC_Wsh_Why_" + gate + ">"), "why not, in words (" + gate + ")");
        }
        foreach (OfferingKind k in Enum.GetValues(typeof(OfferingKind)))
            C(keys.Contains("<CC_GP_Kind_" + k + ">"), "what a god's believers say it loves, in words (" + k + ")");
        foreach (GodDomain d in Enum.GetValues(typeof(GodDomain)))
            if (d != GodDomain.None && d != GodDomain.Way)
                C(keys.Contains("<CC_GP_TempleSign_" + d + ">"), "a temple's sign of its own kind (" + d + ")");
        string pools = File.ReadAllText(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Worship_Pools.xml"));
        string placeDefs = File.ReadAllText(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Worship_Places.xml"));
        foreach (var gk in GodLoreMath.Keys)
        {
            string tag = "[godkey:" + gk.ToLowerInvariant() + "]";
            C(Regex.Match(pools, @"<defName>Rimfolk_Pool_Worship_Dedicate</defName>[\s\S]*?</ColonyCouncil.FlavorPoolDef>").Value.Contains(tag), "each god's own words at its dedication (" + gk + ")");
            C(Regex.Match(placeDefs, @"<defName>Rimfolk_Pool_Worship_Service</defName>[\s\S]*?</ColonyCouncil.FlavorPoolDef>").Value.Contains(tag), "each god's own words at its service (" + gk + ")");
        }
        C(shrines.Contains("OfferingRecord { shrine = r.thing") && shrines.Contains("OwnFeasts.Gather(who, r.thing, g, GodPlacesMath.DedicationTicks"),
            "the dedication waits for an offering and gathers the believers (A4)");
        C(shrines.Contains("GodRites.Held(RiteKind.Dedication"), "the dedication is a rite with its fruit");
        C(Read("Worship/Festivals.cs").Contains("GodRites.Held(RiteKind.Festival") && rites.Contains("Held(RiteKind.Service") && rites.Contains("Held(RiteKind.GameRite"),
            "the festival's rite, the service and the game's rites at the place share the fruit");
        C(rites.Contains("GodTouch.Rite(") && Read("Touch/GodTouch.cs").Contains("public static void Rite("), "the god's answer to a rite goes through the gods' touch, with its own waits");
        C(Read("Worship/Prayers.cs").Contains("GodPlaces.Neglected(shrine)") && Read("Worship/Prayers.cs").Contains("GodPlaces.Tend(shrine)"),
            "a prayer at a neglected place counts for less and tends it");
        C(Read("Worship/Vows.cs").Contains("GodRites.SwearAtPlace(p, g)") && Read("Worship/Vows.cs").Contains("GodRites.OathEnded(r, g, kept)"), "vows are sworn at the place and weigh more");
        C(places.Contains("[HarmonyPatch(typeof(Building), nameof(Building.Destroy))]") && places.Contains("DestroyMode.Deconstruct"), "a place torn down by the colony is felt");
        C(Regex.IsMatch(rites, @"\[HarmonyPatch\(typeof\(LordJob_Ritual\), nameof\(LordJob_Ritual\.ApplyOutcome\)\)\]"), "the game's rites at a god's place carry the god");

        // ================= The defs =================

        string defs = File.ReadAllText(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Worship_Places.xml"));
        string touch = File.ReadAllText(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_GodTouch.xml"));
        var gods = Regex.Matches(touch, @"<defName>Rimfolk_GodTouch_Bless_(\w+)</defName>").Select(m => m.Groups[1].Value).ToList();
        C(gods.Count >= 14, "the gods' own blessings are there to follow");
        foreach (var g in gods)
            C(defs.Contains("<defName>Rimfolk_Rite_Bless_" + g + "</defName>"), "a rite's blessing of " + g + "'s own kind");
        C(defs.Contains("<defName>Rimfolk_Rite_Bless</defName>"), "a plain blessing for a god without its own");
        foreach (var d in new[] { "Rimfolk_Worship_Service", "Rimfolk_Worship_Swear", "Rimfolk_Worship_Visit", "Rimfolk_Rite_Kept", "Rimfolk_GodKeepsake", "Rimfolk_Dlm_PlaceAsked", "Rimfolk_Dlm_RivalFeasts",
                     "Rimfolk_Worship_PlaceNeglected", "Rimfolk_Worship_RivalPlaces", "Rimfolk_Pool_Worship_Service", "Rimfolk_Pool_Worship_Swear", "Rimfolk_Pool_Worship_Pilgrim" })
            C(defs.Contains("<defName>" + d + "</defName>"), d + " is defined");
        C(Regex.Matches(defs, @"<defName>Rimfolk_Rite_Kept</defName>[\s\S]*?</ThoughtDef>").Cast<Match>().First().Value.Split("<baseMoodEffect>").Length - 1 == 4,
            "the rite's mood has a stage for each outcome");
        C(File.Exists(Path.Combine(root, "Textures", "ColonyCouncil", "Things", "GodKeepsake.png")), "the keepsake has its picture");

        // ================= Pictures (C1 to C4) =================

        var probs = new System.Collections.Generic.List<string>();
        BackdropRecord Rec(string name, string place, string outdoors, string era, string god)
        {
            var fields = new System.Collections.Generic.Dictionary<string, string> { ["texPath"] = "x/" + name, ["place"] = place, ["outdoors"] = outdoors, ["era"] = era, ["god"] = god };
            return BackdropMath.Record(name, f => fields.TryGetValue(f, out var v) ? v : null, f => new string[0], probs);
        }
        var shore = Rec("shore", "outdoors", "coast", "any", null);
        var seaShrine = Rec("seaShrine", "outdoors", "coast", "medieval", "waters");
        var seaShrineSpacer = Rec("seaShrineSpacer", "outdoors", "coast", "spacer", "waters");
        C(probs.Count == 0 && seaShrine.god == "waters" && shore.god == "", "a backdrop of a god's place names its god's domain");
        Rec("bad", "outdoors", "coast", "any", "sea");
        C(probs.Any(x => x.StartsWith("god:")), "an unknown domain is a problem in the record");
        var recs = new System.Collections.Generic.List<BackdropRecord> { shore, seaShrine, seaShrineSpacer };
        var atShore = new BackdropWhere { place = BackdropPlace.Outdoors, group = "coast", seed = 3 };
        C(BackdropMath.Choose(atShore, recs).index == 0, "an ordinary shore never gets a god's place");
        var atShrine = new BackdropWhere { place = BackdropPlace.Outdoors, group = "coast", seed = 3, god = "waters", era = PortraitEra.Medieval };
        C(BackdropMath.Choose(atShrine, recs).index == 1, "praying at a god's place of the waters: its place, of the colony's age");
        var atOther = new BackdropWhere { place = BackdropPlace.Outdoors, group = "coast", seed = 3, god = "hearth", era = PortraitEra.Medieval };
        C(BackdropMath.Choose(atOther, recs).index == 0, "a god with no place backdrop of its own: the ordinary one");
        C(atShrine.Key != atShore.Key, "being at a god's place changes the backdrop's key");
        C(CreaturePortraitMath.GodKeys("Hollin", "Harvest", "Medieval").SequenceEqual(new[] { "god:Hollin:medieval", "god:Hollin", "god:harvest:medieval", "god:harvest" })
          && CreaturePortraitMath.GodKeys(null, "Night", "").SequenceEqual(new[] { "god:night" }) && CreaturePortraitMath.GodKeys(null, "None", "").Count == 0,
            "a god walking the map: its own pictures first, then its domain's, the colony's age before any");
        C(CreaturePortraitMath.BeastKeys("Bellwether", "Thrumbo").SequenceEqual(new[] { "godbeast:Bellwether", "Thrumbo" }), "a god's beast: its god's pictures, then its kind's");
        var creatures = new System.Collections.Generic.List<CreatureRecord>
        {
            new CreatureRecord { name = "a", race = "god:harvest", sex = "any", stage = CreatureStage.Adult },
            new CreatureRecord { name = "b", race = "Thrumbo", sex = "any", stage = CreatureStage.Adult }
        };
        C(CreaturePortraitMath.FirstCandidates(creatures, CreaturePortraitMath.GodKeys("Hollin", "Harvest", "Medieval"), CreatureStage.Adult, "").SequenceEqual(new[] { 0 })
          && CreaturePortraitMath.FirstCandidates(creatures, CreaturePortraitMath.BeastKeys("Bellwether", "Thrumbo"), CreatureStage.Adult, "").SequenceEqual(new[] { 1 }),
            "the first key with pictures stands");
        string reader = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "Faces", "PortraitReader.cs"));
        C(reader.Contains("Worship.IsPriest(p)) return \"priest\";"), "the colony's own priest is painted as a priest (C4)");
        string backdrops = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "Faces", "Backdrops.cs"));
        C(backdrops.Contains("GodPlaces.DomainAt(p)"), "the backdrop knows when someone is at a god's place (C1)");
        C(GodPlacesMath.RoomIsTheGods("WorshipRoom") && GodPlacesMath.RoomIsTheGods("Tomb") && GodPlacesMath.RoomIsTheGods("") && GodPlacesMath.RoomIsTheGods(null)
          && GodPlacesMath.RoomIsTheGods("None") && GodPlacesMath.RoomIsTheGods("Room"),
            "a worship room, a tomb or a room of no other kind holding a god's place is the god's for the backdrop");
        C(!GodPlacesMath.RoomIsTheGods("DiningRoom") && !GodPlacesMath.RoomIsTheGods("RecRoom") && !GodPlacesMath.RoomIsTheGods("Bedroom")
          && !GodPlacesMath.RoomIsTheGods("Barracks") && !GodPlacesMath.RoomIsTheGods("Kitchen") && !GodPlacesMath.RoomIsTheGods("Workshop"),
            "a living room, bedroom, kitchen or workshop with a dedicated piece in it keeps its own backdrop (the player's report, 5 December 2026)");
        C(places.Contains("!room.PsychologicallyOutdoors && GodPlacesMath.RoomIsTheGods(room.Role?.defName)"),
            "and the game asks it before giving someone in the room the god's backdrop");
        return n;
    }
}
