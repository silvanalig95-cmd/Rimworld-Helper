using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// A little more happening, with settings for good and bad events, and fewer quests out on the world map (the player,
/// 3 December 2026: "we can increase the overall event density a little bit ... Be it good or bad ones", and "if these
/// off-map missions could also just be reduced in general ... once I have a graph ship ... that could become more likely
/// again"): Story/EventPaceMath.cs, StoryPaceMath.cs and QuestPlaceMath.cs, with the seams in Story/EventSigns.cs,
/// StoryPace.cs, QuestPlaces.cs, Happenings/Happenings.cs and the missions. The signs, the weights and their clamps, the
/// whole kept, the defaults moved only for those still on the old ones, the year's numbers, the gravship's share, Rimfolk's
/// own events that need a caravan, the settings, the words and the Almanac.
/// </summary>
public static class EventPaceTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "event pace: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));

        // ================= The sign =================

        C(EventPaceMath.OfLetter("PositiveEvent") == EventSign.Good && EventPaceMath.OfLetter("NegativeEvent") == EventSign.Bad
          && EventPaceMath.OfLetter("ThreatSmall") == EventSign.Bad && EventPaceMath.OfLetter("ThreatBig") == EventSign.Bad
          && EventPaceMath.OfLetter("NeutralEvent") == EventSign.Neutral && EventPaceMath.OfLetter(null) == null && EventPaceMath.OfLetter("HappyGuestJoins") == null,
            "a letter's sign: good news good, bad news or a threat's letter bad, the neutral one neither, none or a mod's own unknown");
        C(EventPaceMath.Of("ResourcePodCrash", null) == EventSign.Good && EventPaceMath.Of("WandererJoin", null) == EventSign.Good
          && EventPaceMath.Of("CropBlight", null) == EventSign.Bad && EventPaceMath.Of("ShortCircuit", null) == EventSign.Bad && EventPaceMath.Of("PsychicDrone", null) == EventSign.Bad
          && EventPaceMath.Of("ThrumboPasses", null) == EventSign.Neutral && EventPaceMath.Of("HerdMigration", "NeutralEvent") == EventSign.Neutral
          && EventPaceMath.Of("SomeModEvent", null) == EventSign.Neutral,
            "the game's own events without a letter in their def as its files sort them; a mod's without one neither");
        C(EventPaceMath.Of("AmbrosiaSprout", "PositiveEvent") == EventSign.Good && EventPaceMath.Of("HeatWave", "ThreatSmall") == EventSign.Bad
          && EventPaceMath.Of("ResourcePodCrash", "NegativeEvent") == EventSign.Bad, "a def's own letter first");
        C(EventPaceMath.GameGood.Intersect(EventPaceMath.GameBad).Count() == 0 && EventPaceMath.GameGood.Length >= 7 && EventPaceMath.GameBad.Length >= 9,
            "the game's own lists, none in both");
        C(EventPaceMath.OfRimfolk("PositiveEvent", false, false) == EventSign.Good && EventPaceMath.OfRimfolk("NegativeEvent", false, false) == EventSign.Bad
          && EventPaceMath.OfRimfolk(null, true, false) == EventSign.Bad && EventPaceMath.OfRimfolk(null, false, false) == EventSign.Neutral
          && EventPaceMath.OfRimfolk(null, true, true) == EventSign.Neutral && EventPaceMath.OfRimfolk("NegativeEvent", true, true) == EventSign.Neutral,
            "Rimfolk's events: by their letter, a red one bad, a question neither, a fight a threat left to the threats' setting");

        // Rimfolk's own events, read from their defs as the game reads them.
        int good = 0, bad = 0, neither = 0, fights = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(f);
            }
            catch
            {
                continue;
            }
            foreach (var d in doc.Root!.Elements("IncidentDef"))
            {
                var ext = d.Element("modExtensions")?.Elements("li").FirstOrDefault(li => (li.Attribute("Class")?.Value ?? "").EndsWith("HappeningExtension"));
                if (ext == null) continue;
                bool battle = ext.Element("battle")?.Value == "true";
                var s = EventPaceMath.OfRimfolk(ext.Element("letter")?.Value, ext.Element("threat")?.Value == "true", battle);
                if (battle) fights++;
                else if (s == EventSign.Good) good++;
                else if (s == EventSign.Bad) bad++;
                else neither++;
            }
        }
        C(good >= 20 && bad >= 8 && neither >= 500 && fights >= 8, $"Rimfolk's events signed: {good} good, {bad} bad, {neither} neither, {fights} fights left to the threats");

        // ================= The weight =================

        C(EventPaceMath.Weight(EventSign.Good, 1.5f, 0.5f) == 1.5f && EventPaceMath.Weight(EventSign.Bad, 1.5f, 0.5f) == 0.5f && EventPaceMath.Weight(EventSign.Neutral, 2f, 0f) == 1f,
            "good by its setting, bad by its own, neither as it is");
        C(EventPaceMath.Clamp(-1f) == 0f && EventPaceMath.Clamp(5f) == 2f && EventPaceMath.Clamp(float.NaN) == 1f && EventPaceMath.Weight(EventSign.Good, 9f, 1f) == 2f
          && EventPaceMath.Weight(EventSign.Bad, 1f, -3f) == 0f, "0% to 200%, an unreadable one 100%");
        C(EventPaceMath.AsTheGame(1f, 1f) && !EventPaceMath.AsTheGame(1.05f, 1f) && !EventPaceMath.AsTheGame(1f, 0f) && EventPaceMath.AsTheGame(float.NaN, 1f),
            "nothing weighed at 100% each");
        // A way's named happenings: their whole kept, so they come as often.
        float k = EventPaceMath.Keep(2f, 1f, 1f, 2f, 0f);
        C(Math.Abs((2f + 1f * 2f + 1f * 0f) * k - 4f) < 1e-4f && EventPaceMath.Keep(2f, 1f, 1f, 1f, 1f) == 1f && EventPaceMath.Keep(0f, 1f, 1f, 0f, 0f) == 1f,
            "a pool on its own clock keeps its whole weight; all set to never, nothing to keep");
        // One draw is still one event: the shares move, never the count.
        EventPaceMath.Shares(0.2f, 0.19f, 1f, 1f, out float g1, out float b1);
        EventPaceMath.Shares(0.2f, 0.19f, 2f, 0.5f, out float g2, out float b2);
        EventPaceMath.Shares(0.2f, 0.19f, 1f, 0f, out float g3, out float b3);
        C(Math.Abs(g1 - 0.2f) < 1e-5f && Math.Abs(b1 - 0.19f) < 1e-5f, "at 100% each, the shares as the game has them");
        C(g2 > 0.2f && b2 < 0.19f && Math.Abs(g2 / b2 - 0.2f * 2f / (0.19f * 0.5f)) < 1e-3f && b3 == 0f && g3 > 0.2f, "good twice as likely and bad half: more good, fewer bad; bad at 0%, none");
        EventPaceMath.Shares(0.7f, 0.6f, 1f, 1f, out float g4, out float b4);
        C(Math.Abs(g4 + b4 - 1f) < 1e-5f && g4 > b4, "shares that add up past the whole are taken as all there is");

        // ================= The defaults, moved only for those still on the old ones =================

        C(StoryPaceMath.EventsDefault == 1.35f && StoryPaceMath.EventsDefaultBefore == 1.25f && StoryPaceMath.ThreatsDefault == 1f,
            "everyday events 135% by default (125% before), threats 100%");
        C(QuestPlaceMath.DefaultAwayShare == 0.15f && QuestPlaceMath.DefaultAwayShareBefore == 0.5f && QuestPlaceMath.MinAwayShare == 0.05f && QuestPlaceMath.DefaultGravshipShare == 0.7f,
            "quests out on the world map 15% by default (50% before), as low as 5%, 70% with a gravship");
        // The game writes a setting only when it differs from the default it is saved with, so an old file holds the event
        // density only when it was chosen apart from the old default.
        foreach (var (old, now, name) in new[] { (StoryPaceMath.EventsDefaultBefore, StoryPaceMath.EventsDefault, "event density"),
                     (QuestPlaceMath.DefaultAwayShareBefore, QuestPlaceMath.DefaultAwayShare, "quests out on the world map") })
        {
            float Load(float chosenBefore)
            {
                bool inFile = StoryPaceMath.Written(chosenBefore, old);
                return StoryPaceMath.Loaded(inFile, chosenBefore, now);
            }
            C(!StoryPaceMath.Written(old, old) && Load(old) == now, $"{name}: on the old default, never written, it loads the new one");
            C(Load(1.5f) == 1.5f && Load(0.35f) == 0.35f, $"{name}: a value chosen before stays");
            C(StoryPaceMath.Written(old, now) && StoryPaceMath.Loaded(StoryPaceMath.Written(old, now), old, now) == old,
                $"{name}: the old default chosen from now on is written, and stays");
        }
        string settings = Code("CouncilSettings.cs");
        C(settings.Contains("public float eventDensity = 1.35f;") && settings.Contains("Scribe_Values.Look(ref eventDensity, \"eventDensity\", StoryPaceMath.EventsDefault);"),
            "the event density: a new game and a file without it both at the new default");
        C(settings.Contains("public float awayQuestShare = 0.15f;") && settings.Contains("Scribe_Values.Look(ref awayQuestShare, \"awayQuestShare\", QuestPlaceMath.DefaultAwayShare);")
          && settings.Contains("public float awayQuestShareGravship = 0.7f;")
          && settings.Contains("Scribe_Values.Look(ref awayQuestShareGravship, \"awayQuestShareGravship\", QuestPlaceMath.DefaultGravshipShare);"),
            "the quests' shares: a new game and a file without them both at the new defaults");
        C(settings.Contains("public float goodEvents = 1f;") && settings.Contains("public float badEvents = 1f;")
          && settings.Contains("Scribe_Values.Look(ref goodEvents, \"goodEvents\", EventPaceMath.Default);") && settings.Contains("Scribe_Values.Look(ref badEvents, \"badEvents\", EventPaceMath.Default);"),
            "good and bad events at 100%, saved");
        C(Regex.Matches(settings, "Scribe_Values\\.Look\\(ref eventDensity").Count == 1 && !Regex.IsMatch(settings, @"eventDensity\s*==\s*1\.25"),
            "no second load that could overwrite a chosen 125%");

        // ================= A usual year =================

        var game = EventPaceMath.GameYear(EventPaceMath.GameGoodShare, EventPaceMath.GameBadShare, QuestPlaceMath.AwayBeforePlayer);
        C(Math.Abs(game.everyday - (60f / 4.8f + 19f)) < 1e-3f && Math.Abs(game.threats - 60f / 10.6f * (1.5f + 0.6f * 0.8f)) < 1e-3f && Math.Abs(game.quests - 10f) < 1e-4f,
            $"the game's own year with the classic storyteller: {game.everyday:0.0} everyday events, {game.threats:0.0} threats, {game.quests:0} quests");
        C(Math.Abs(game.good - 12.5f * 0.2f) < 1e-3f && Math.Abs(game.bad - 12.5f * 0.19f) < 1e-3f && Math.Abs(game.away - 10f * 46f / 77f) < 1e-3f,
            $"of them {game.good:0.0} good, {game.bad:0.0} bad, {game.away:0.0} quests out on the world map");
        var now0 = EventPaceMath.ClassicYear(StoryPaceMath.EventsDefault, StoryPaceMath.ThreatsDefault, 1f, 1f, EventPaceMath.GameGoodShare, EventPaceMath.GameBadShare,
            QuestPlaceMath.AwayBeforePlayer, QuestPlaceMath.DefaultAwayShare);
        C(Math.Abs(now0.everyday / game.everyday - 1.35f) < 1e-3f && Math.Abs(now0.threats - game.threats) < 1e-4f && Math.Abs(now0.good / game.good - 1.35f) < 1e-3f,
            $"at the defaults: {now0.everyday:0.0} everyday events (a third more), {now0.good:0.0} good and {now0.bad:0.0} bad, {now0.threats:0.0} threats as the game has them");
        C(now0.away < 3f && now0.away > 2f && Math.Abs(now0.quests - 13.5f) < 1e-3f, $"and {now0.away:0.0} of {now0.quests:0.0} quests out on the world map, from the game's {game.away:0.0} of {game.quests:0}");
        var leaned = EventPaceMath.ClassicYear(StoryPaceMath.EventsDefault, 1f, 2f, 0f, EventPaceMath.GameGoodShare, EventPaceMath.GameBadShare, QuestPlaceMath.AwayBeforePlayer, 0.15f);
        C(Math.Abs(leaned.everyday - now0.everyday) < 1e-4f && leaned.bad == 0f && leaned.good > now0.good * 1.5f,
            "good twice and bad never: as many everyday events, none of them bad, more good");
        C(EventPaceMath.Shown(2.5f) == 3 && EventPaceMath.Shown(2.49f) == 2 && EventPaceMath.Shown(-1f) == 0 && EventPaceMath.Shown(float.NaN) == 0, "whole numbers for the line");

        // ================= The gravship and Rimfolk's own that need a caravan =================

        C(QuestPlaceMath.ShareNow(false, 0.15f, 0.7f) == 0.15f && QuestPlaceMath.ShareNow(true, 0.15f, 0.7f) == 0.7f && QuestPlaceMath.ShareNow(true, 0.15f, 3f) == 1f
          && QuestPlaceMath.ShareNow(true, 0.15f, 0f) == QuestPlaceMath.MinAwayShare, "with a gravship its own share, within the same bounds");
        C(QuestPlaceMath.EventFactor(true, 0.15f) == 0.15f && QuestPlaceMath.EventFactor(false, 0.15f) == 1f && QuestPlaceMath.EventFactor(true, 1f) == 1f,
            "one of Rimfolk's that needs a caravan at the share, any other as it is");
        string places = Code("Story/QuestPlaces.cs");
        C(places.Contains("ModsConfig.OdysseyActive") && places.Contains("GravshipUtility.PlayerHasGravEngine()") && places.Contains("Find.CurrentGravship != null")
          && places.Contains("now - gravshipAt < GenDate.TicksPerHour") && places.Contains("QuestPlaceMath.ShareNow(HasGravship"),
            "a gravship by the game's own check, soft with Odyssey off, looked at once an hour at most");
        C(places.Contains("h.NeedsCaravan") && places.Contains("!RimfolkPatches.On || !Holding"), "Rimfolk's caravan events by their worker, as the game has them with the hooks off");
        // The workers that need a caravan, and every event of Rimfolk's whose words send one.
        var marked = new Dictionary<string, string>
        {
            ["HappeningWorker_MissionJourney"] = "Missions/Workers_MissionRemembered.cs", ["HappeningWorker_MissionWord"] = "Missions/Workers_MissionRoad.cs",
            ["HappeningWorker_MissionRuinsCache"] = "Missions/Workers_MissionHome5.cs", ["HappeningWorker_BannerContract"] = "Peoples/Events6/BannerContract.cs",
            ["HappeningWorker_SealBroken"] = "Peoples/Events9/SealBroken.cs"
        };
        foreach (var kv in marked)
            C(Regex.IsMatch(Code(kv.Value), "class " + kv.Key + @"\b[^{]*\{(?:(?!\n    \}).)*public override bool NeedsCaravan => true;", RegexOptions.Singleline),
                $"{kv.Key} needs a caravan");
        C(Code("Happenings/IncidentWorker_Happening.cs").Contains("public virtual bool NeedsCaravan => false;"), "any other does not");
        // Every class and what it is built on, to know the subclasses (an invitation's town day, a festival, the hands, the escorts).
        var bases = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"class (\w+)\s*:\s*(\w+)"))
                bases[m.Groups[1].Value] = m.Groups[2].Value;
        bool Caravan(string cls)
        {
            for (int i = 0; cls != null && i < 12; i++, cls = bases.GetValueOrDefault(cls))
                if (marked.ContainsKey(cls)) return true;
            return false;
        }
        C(Caravan("HappeningWorker_MissionFestival") && Caravan("HappeningWorker_MissionTownDay") && Caravan("HappeningWorker_MissionHands") && Caravan("HappeningWorker_MissionEscortWho")
          && Caravan("HappeningWorker_MissionHarvest") && Caravan("HappeningWorker_MissionApprentice"), "the journeys' kinds through their base");
        C(!Caravan("HappeningWorker_LeagueGuard") && !Caravan("HappeningWorker_MissionDelivery") && !Caravan("HappeningWorker_MissionLostChild") && !Caravan("HappeningWorker_MissionKeep"),
            "a guard who walks off alone (a season away), goods the carts fetch, a child lost on the land: not");
        var sends = new Regex(@"(?i)send a caravan|by caravan");
        var missed = new List<string>();
        int sending = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(f);
            }
            catch
            {
                continue;
            }
            foreach (var d in doc.Root!.Elements("IncidentDef"))
            {
                if (!float.TryParse(d.Element("baseChance")?.Value ?? "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float chance) || chance <= 0f)
                    continue;
                if (!sends.IsMatch(d.ToString())) continue;
                sending++;
                string worker = (d.Element("workerClass")?.Value ?? "").Replace("ColonyCouncil.", "");
                if (!Caravan(worker)) missed.Add(d.Element("defName")?.Value + " (" + worker + ")");
            }
        }
        C(sending >= 20 && missed.Count == 0, $"every event of Rimfolk's drawn by chance whose words send a caravan is weighed ({sending}){(missed.Count > 0 ? ": not " + string.Join(", ", missed) : "")}");

        // ================= Where they are drawn =================

        string signs = Code("Story/EventSigns.cs");
        C(signs.Contains("[HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.BaseChanceThisGame), MethodType.Getter)]")
          && signs.Contains("if (__result <= 0f || !EventSigns.Weighing) return;") && signs.Contains("RimfolkPatches.On && !EventPaceMath.AsTheGame(Good, Bad)"),
            "the weight on an event's chance where it is drawn, a [HarmonyPatch] class, nothing at 100% each or with the hooks off");
        C(signs.Contains("IncidentCategoryDefOf.ThreatBig") && signs.Contains("IncidentCategoryDefOf.ThreatSmall") && signs.Contains("signs[def] = s;"),
            "threats by their category left alone, each sign read once");
        string happenings = Code("Happenings/Happenings.cs");
        C(happenings.Contains("f *= QuestPlaces.EventFactor(def);") && happenings.Contains("* Mathf.Clamp(S.storytellerEventWeight, 0.05f, 4f) * EventSigns.Weight(d);")
          && happenings.Contains("w *= EventSigns.Weight(d) * QuestPlaces.EventFactor(d);"),
            "Rimfolk's events: drawn by the storyteller and on their own timer by the same weights, their half-share cap weighed alike");
        C(Code("Missions/Workers_MissionNeighbours4.cs").Contains("total += d.baseChance * QuestPlaces.EventFactor(d);") && Code("Missions/Workers_MissionNeighbours4.cs").Contains("away != totalAway"),
            "the missions' one draw keeps its weight, those at home taking the room");
        string pace = Code("Story/StoryPace.cs");
        C(pace.Contains("EventPaceMath.Keep(n, g, b, EventSigns.Good, EventSigns.Bad)") && pace.Contains("pick.weight *= EventSigns.Weight(pick.incident) * keep;"),
            "a way's named happenings weighed by sign, their whole kept");
        C(!Regex.IsMatch(signs + pace, @"\b(Tick|TickRare|TickLong)\s*\("), "no work on a tick: read where the game already draws");

        // ================= The settings =================

        var list = SettingsCatalog.On(SettingsPage.HowMuch).Select(e => e.id).ToList();
        var goodRow = SettingsCatalog.Find("goodEvents");
        var badRow = SettingsCatalog.Find("badEvents");
        C(goodRow != null && badRow != null && list.IndexOf("goodEvents") == list.IndexOf("threatDensity") + 1 && list.IndexOf("badEvents") == list.IndexOf("goodEvents") + 1,
            "good and bad events under the threats, on How much happens");
        C(goodRow != null && goodRow.min == 0f && goodRow.max == 2f && goodRow.needs == "deepHooks" && badRow != null && badRow.min == 0f && badRow.max == 2f && badRow.needs == "deepHooks",
            "0% to 200%, with the deeper game hooks");
        var grav = SettingsCatalog.Find("awayQuestShareGravship");
        C(grav != null && list.IndexOf("awayQuestShareGravship") == list.IndexOf("awayQuestShare") + 1 && grav.mods != null && grav.mods.SequenceEqual(new[] { "ludeon.rimworld.odyssey" })
          && grav.min == QuestPlaceMath.MinAwayShare && grav.max == 1f && grav.needs == "deepHooks", "the gravship's share under the quests', shown only with Odyssey");
        string window = Code("UI/SettingsWindow.cs"), look = Code("UI/PaceSettingsLook.cs");
        C(pace.Contains("public const string YearLineUnder = \"badEvents\";") && window.Contains("PaceSettingsLook.YearHeight(e.id, width)")
          && window.Contains("PaceSettingsLook.DrawYear(e.id, x, y + controlH + noteH, width, on)"), "the year drawn under the pace sliders, its height in the row's");
        C(pace.Contains("if (yearWords == null || key != yearKey)") && pace.Contains("EventSigns.PoolShares(out float g0, out float b0);")
          && pace.Contains("QuestPlaces.AwayBeforeNow"), "the year worked out again only when a setting moves, from the defs and quests loaded");

        // ================= How it looks =================

        // The game's own icon beside each pace slider, the letter of its kind in its colour; the year as two bars of one scale and chips.
        C(window.Contains("PaceSettingsLook.Icon(e.id, out var tint)") && look.Contains("LetterIcon(LetterDefOf.NeutralEvent)") && look.Contains("LetterIcon(LetterDefOf.ThreatBig)")
          && look.Contains("LetterIcon(LetterDefOf.PositiveEvent)") && look.Contains("LetterIcon(LetterDefOf.NegativeEvent)") && look.Contains("MainButtonDefOf.Quests?.Icon")
          && look.Contains("ModsConfig.OdysseyActive ? ThingDefOf.GravEngine?.uiIcon : null"),
            "each pace slider with the game's own icon: its letter, the Quests tab's, Odyssey's grav engine only with Odyssey");
        C(look.Contains("UiKit.Good") && look.Contains("UiKit.Warn") && look.Contains("UiKit.Danger") && look.Contains("UiKit.World") && !Regex.IsMatch(look, @"new Color\("),
            "every colour a token by its meaning");
        var now1 = EventPaceMath.ClassicYear(1.35f, 1f, 2f, 0.5f, 0.2f, 0.19f, QuestPlaceMath.AwayBeforePlayer, 0.15f);
        var game1 = EventPaceMath.GameYear(0.2f, 0.19f, QuestPlaceMath.AwayBeforePlayer);
        float longest = Math.Max(EventPaceMath.Total(now1), EventPaceMath.Total(game1));
        var barNow = EventPaceMath.Bar(now1, longest);
        var barGame = EventPaceMath.Bar(game1, longest);
        C(barNow.Length == 4 && Math.Abs(barNow.Sum() - 1f) < 1e-4f && barGame.Sum() < barNow.Sum() && Math.Abs(barGame.Sum() - EventPaceMath.Total(game1) / longest) < 1e-4f,
            "the two bars of one scale: the longer year fills its track, the other as long as it is against it");
        C(barNow[0] > barGame[0] && Math.Abs(barNow[3] - barGame[3]) < 1e-4f && Math.Abs(EventPaceMath.Neither(now1) - (now1.everyday - now1.good - now1.bad)) < 1e-4f,
            "good, neither, bad and threats in that order; threats as long in both at 100%");
        C(EventPaceMath.Bar(game1, 0f).All(v => v == 0f) && EventPaceMath.Bar(game1, float.NaN).All(v => v == 0f), "nothing for a year of none");
        C(File.Exists(Path.Combine(root, "docs", "pace-settings-preview.png")) && File.ReadAllText(Path.Combine(root, "Tools", "pace_settings_preview.py")).Contains("Design preview"),
            "a design preview of the pace settings, labelled as one (Tools/pace_settings_preview.py)");
        C(look.Contains("TooltipHandler.TipRegion(new Rect(x, top, width, y - top), words)") && look.Contains("if (chipsFor == words) return;")
          && look.Contains("if (placedFor == key && placed.Count == chips.Count)"), "the sentence as its tooltip; the chips made and laid out again only when they change");
        C(SettingsCatalog.Presets.All(p => p.values.Where(v => v.field == "awayQuestShare" && v.value != SettingsCatalog.DefaultValue)
            .All(v => float.Parse(v.value, System.Globalization.CultureInfo.InvariantCulture) <= QuestPlaceMath.DefaultAwayShare)),
            "no preset sends more quests out on the world map than the default");

        // ================= The words and the Almanac =================

        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var el in XDocument.Load(f).Root!.Elements())
                keyed[el.Name.LocalName] = el.Value;
        string[] keys =
        {
            "CC_Settings_GoodEvents", "CC_Settings_GoodEvents_Tip", "CC_SetNote_GoodEvents", "CC_Settings_BadEvents", "CC_Settings_BadEvents_Tip", "CC_SetNote_BadEvents",
            "CC_SetLine_PaceYear", "CC_Settings_AwayQuestsGravship", "CC_Settings_AwayQuestsGravship_Tip", "CC_SetNote_AwayQuestsGravship", "CC_Record_How_Signs",
            "CC_SetYear_Title", "CC_SetYear_Now", "CC_SetYear_Game", "CC_SetYear_Good", "CC_SetYear_Neither", "CC_SetYear_Bad", "CC_SetYear_Threats", "CC_SetYear_Away"
        };
        foreach (var key in keys) C(keyed.ContainsKey(key) && !keyed[key].Contains('—') && !keyed[key].Contains('!'), $"{key}: there, plain");
        string line = keyed.GetValueOrDefault("CC_SetLine_PaceYear") ?? "";
        C(new[] { "EVENTS", "GOOD", "BAD", "THREATS", "QUESTS", "AWAY" }.All(a => line.Contains("{" + a + "}") && line.Contains("{GAME" + a + "}")), "the year's line names every number, the settings' and the game's");
        C(pace.Contains("\"CC_SetLine_PaceYear\".Translate(") && new[] { "EVENTS", "GOOD", "BAD", "THREATS", "QUESTS", "AWAY" }.All(a => pace.Contains(".Named(\"" + a + "\")") && pace.Contains(".Named(\"GAME" + a + "\")")),
            "and the code fills each");
        C(new[] { "CC_SetYear_Good", "CC_SetYear_Neither", "CC_SetYear_Bad", "CC_SetYear_Threats" }.All(k => (keyed.GetValueOrDefault(k) ?? "").Contains("{COUNT}") && keyed[k].Contains("({GAME})"))
          && (keyed.GetValueOrDefault("CC_SetYear_Away") ?? "").Contains("({GAME} of {GAMEQUESTS})") && (keyed.GetValueOrDefault("CC_SetYear_Title") ?? "").Contains("the game's own in brackets"),
            "each chip its count and the game's own in brackets, as the title says");
        C((keyed.GetValueOrDefault("CC_Settings_EventDensity_Tip") ?? "").Contains("the default is 135%"), "the event density's words say its default");
        C((keyed.GetValueOrDefault("CC_Settings_GoodEvents_Tip") ?? "").Contains("as many everyday events") && (keyed.GetValueOrDefault("CC_Settings_BadEvents_Tip") ?? "").Contains("count as threats"),
            "the good and bad events' words: as many come, only which; Rimfolk's fights are threats");
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Storytellers.xml"));
        string council = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council.xml"));
        C(almanac.Contains("\"Good everyday events\" and \"Bad everyday events\"") && almanac.Contains("135% of the game's own pace"), "the Almanac's storytellers page says the pace and the new settings");
        C(council.Contains("(15% to begin with)") && council.Contains("\"Quests out on the world map with a gravship\" (70% to begin with)") && council.Contains("season away is not one of them"),
            "the Almanac's quests say the new share, the gravship's and Rimfolk's own that need a caravan");
        return n;
    }
}
