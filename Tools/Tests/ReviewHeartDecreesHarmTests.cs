using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the heart, the decrees and harm (docs/review-heart-decrees-harm.md): the faults found, each kept fixed. A
/// downing weighs once, not again on every load; being downed wears on someone for its first day, not for as long as they
/// lie down, and lying in a bed looked after is calm; time off ends before a heart is let go, so its hours go back; a feast
/// never runs with a fast or short rations, nor a fast with short rations, nor long hours with easier days, and every card
/// names the decrees it doesn't run with; a decree's hediff comes off anyone no longer one of the colony's free people;
/// the cards' words match who minds a decree and what it sets going on the map; the heart's moments on the map show Quiet
/// Wonders' effects with the game's own as the fallback; the harm budget's notes say what its numbers are.
/// </summary>
public static class ReviewHeartDecreesHarmTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the heart, the decrees and harm: " + what);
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
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        var docs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f)).ToList();
        IEnumerable<XElement> All(string type) =>
            docs.SelectMany(d => d.Root!.Elements()).Where(e => (e.Name.LocalName == type || e.Name.LocalName == "ColonyCouncil." + type) && (string)e.Attribute("Abstract") != "True");
        XElement Def(string type, string name) => All(type).FirstOrDefault(e => (string)e.Element("defName") == name);
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var el in XDocument.Load(f).Root!.Elements())
                keyed[el.Name.LocalName] = el.Value;

        // ================= The heart =================

        // ---- A downing weighs once, not again on every load ----
        // What a downing is (wasDowned) isn't saved: after a load, someone lying down was taken for newly downed and their
        // weight grew by a downing's each time, up to the most the weights hold strain at.
        C(HeartFeltMath.NewDowning(true, false) && !HeartFeltMath.NewDowning(true, true) && !HeartFeltMath.NewDowning(false, false) && !HeartFeltMath.NewDowning(false, true),
            "a downing weighs when it begins, and only then");
        float oldWeight = 0f, newWeight = 0f;
        for (int load = 0; load < 8; load++)
        {
            // Before: every load found them "newly" down. Now: the load's first look notes the downing under way.
            if (HeartFeltMath.NewDowning(true, false)) oldWeight = HeartFeltMath.Combine(oldWeight, HeartFeltMath.DownedWeight);
            if (HeartFeltMath.NewDowning(true, load > 0)) newWeight = HeartFeltMath.Combine(newWeight, HeartFeltMath.DownedWeight);
        }
        C(oldWeight >= 70f && Math.Abs(newWeight - HeartFeltMath.DownedWeight) < 0.01f,
            $"eight loads while lying down: the weight stays a downing's ({newWeight:0}), where it climbed to {oldWeight:0}");
        var logic = Code("Heart/HeartLogic.cs");
        var peek = Between(logic, "public static void Peek(", "// ---------------- Once a day");
        C(peek.Contains("if (p.Downed && !h.wasDowned)") && peek.Contains("h.wasDowned = true;") && peek.Contains("h.downedHours = Mathf.Max(h.downedHours, HeartFeltMath.DownedShockHours);"),
            "the first look after a load notes a downing under way, its first day's shock as past");
        C(Code("Heart/HeartFelt.cs").Contains("if (HeartFeltMath.NewDowning(down, h.wasDowned))"), "the downing's weight asks the rule");
        C(Code("Heart/HeartData.cs").Contains("[Unsaved] public float downedHours;"), "how long the downing has lasted is worked out, never saved");

        // ---- Being downed wears on them for its first day, and lying in a bed looked after is calm ----
        C(HeartFeltMath.DownedBuilds(0f) && HeartFeltMath.DownedBuilds(HeartFeltMath.DownedShockHours - 0.5f) && !HeartFeltMath.DownedBuilds(HeartFeltMath.DownedShockHours)
          && !HeartFeltMath.DownedBuilds(float.NaN) && HeartFeltMath.DownedShockHours == 24f, "being downed builds strain for the first day of a downing");
        C(HeartFeltMath.Calm(false, false, false, 0.1f) && HeartFeltMath.Calm(false, true, true, 0.1f) && !HeartFeltMath.Calm(false, true, false, 0.1f)
          && !HeartFeltMath.Calm(true, false, false, 0f) && !HeartFeltMath.Calm(false, false, false, 0.3f) && !HeartFeltMath.Calm(false, true, true, float.NaN),
            "calm: no danger and little pain, up and about or down in a bed");
        // Ten days down in a bed, safe and in little pain, awake (the worst case: no sleep's ease), from no strain at all.
        float before = Downing(false), after = Downing(true);
        C(before >= 75f && after < 5f, $"ten days down in a bed: strain ends at {after:0.0}, where it reached {before:0} and stayed");
        var strain = Between(logic, "private static void Strain(", "private static readonly HeartFeltMath.Settled settled");
        C(strain.Contains("if (p.Downed && HeartFeltMath.DownedBuilds(h.downedHours)) Build(StrainSource.Downed, 3f * hours);")
          && strain.Contains("h.downedHours = p.Downed ? h.downedHours + hours : 0f;"), "the hour builds being downed by the rule, and counts the downing");
        C(strain.Contains("bool calm = HeartFeltMath.Calm(threatHere, p.Downed, p.Downed && p.InBed(), pain);"), "the hour's quiet asks the rule");
        C(Code("Heart/FeelingWorkers.cs").Contains("if (p.Downed && HeartFeltMath.DownedBuilds(heart.downedHours)) sink.Add(8f, \"CC_Heart_Cause_Downed\""),
            "the fear of lying helpless is the first day's too");

        // ---- Time off ends before a heart is let go ----
        var tracker = Code("Heart/HeartTracker.cs");
        var forget = Between(tracker, "public void Forget(Pawn p)", "\n        }\n    }");
        C(forget.Contains("h.AnyOff") && forget.Contains("HeartTimeOff.End(p, h, ") && forget.Contains("hearts.Remove(p);"),
            "forgetting someone (dead, gone, arrested) ends their time off quietly first, so its hours go back");
        var prune = Between(tracker, "public void Prune(bool saving = false)", "public void Forget(Pawn p)");
        C(prune.Contains("foreach (var p in gone) Forget(p);") && prune.Contains("if (saving && kv.Value != null && kv.Value.AnyOff) continue;")
          && tracker.Contains("Prune(true);"), "the hourly clean-up goes through it; while saving, time off waits for the hour");
        C(Between(Code("Heart/HeartTimeOff.cs"), "public static void End(", "public static void Check(").Contains("if (p == null || p.Dead || quiet || !Heart.Eligible(p)) return;"),
            "ended quietly: the hours put back, no ease and no message");

        // ---- A day off a raid cut short costs only the part of the wait it ran ----
        // It was given, an hour later a raid came, and the next could not be given for five days.
        const int day = 60000, hour = 2500;
        float ReadyAfter(int start, int now) => HeartCountMath.DayOffReadyIn((now - HeartCountMath.LastDayOffAfterCut(start, now, day)) / (float)day);
        C(Math.Abs(ReadyAfter(0, hour) - HeartCountMath.DayOffCooldownDays / 24f) < 0.01f && Math.Abs(ReadyAfter(10 * day, 10 * day + 12 * hour) - HeartCountMath.DayOffCooldownDays / 2f) < 0.01f,
            $"cut short in its first hour, the next may be given in {ReadyAfter(0, hour) * 24f:0} hours; at its half, in half the wait");
        C(HeartCountMath.LastDayOffAfterCut(5 * day, 5 * day + 24 * hour, day) == 5 * day && HeartCountMath.LastDayOffAfterCut(5 * day, 4 * day, day) == 5 * day
          && HeartCountMath.LastDayOffAfterCut(0, 23 * hour, day) <= 0, "never a longer wait than from when it was given");
        var timeOffEnd = Between(Code("Heart/HeartTimeOff.cs"), "public static void End(", "public static void Check(");
        C(timeOffEnd.Contains("(cut == \"CC_Count_Cut_Danger\" || cut == \"CC_Count_Cut_Downed\")") && timeOffEnd.Contains("HeartCountMath.LastDayOffAfterCut(started, now, GenDate.TicksPerDay)")
          && timeOffEnd.Contains("\"CC_Count_DayOff_CutSooner\""), "only danger or being downed shortens it (the player's own word, leaving or a break don't), and the message says when");
        C(keyed.TryGetValue("CC_Count_DayOff_CutSooner", out var sooner) && sooner.Contains("{DAYS}") && keyed.TryGetValue("CC_Count_DayOff_Desc", out var dayOffDesc)
          && dayOffDesc.Contains("only for the hours it ran"), "the day off's button says so");

        // ---- No dread of a fight that will never come ----
        // A people that promised a fight and made peace since (or is gone) never sends it (HappeningTracker.RaidsDue drops it
        // when due); the dread of it held until then.
        C(Between(tracker, "private void Dread(int now)", "private static int Downed(").Contains("!r.faction.defeated && r.faction.HostileTo(Faction.OfPlayer)"),
            "a fight promised by a people since at peace, or gone, is dreaded no more");

        // ================= The decrees =================

        // ---- Contradictory decrees never run together ----
        string feast = DecreeMath.FeastDay, fast = DecreeMath.Fast, hours = DecreeMath.LongHours;
        C(DecreeMath.Excludes(feast, fast) && DecreeMath.Excludes(fast, feast) && DecreeMath.Excludes(feast, DecreeMath.Rationing) && DecreeMath.Excludes(feast, DecreeMath.FamineBread),
            "a feast day never with a fast, rationing or famine bread");
        C(DecreeMath.Excludes(fast, DecreeMath.Rationing) && DecreeMath.Excludes(DecreeMath.FamineBread, fast), "a fast never on top of rationing or famine bread");
        C(DecreeMath.Excludes(hours, "Council_Decree_Rest") && DecreeMath.Excludes("Council_Decree_Festival", hours), "long hours never with days of rest or festival days");
        C(!DecreeMath.Excludes(hours, "Council_Decree_Building") && !DecreeMath.Excludes(fast, "Council_Decree_Mourning") && !DecreeMath.Excludes(feast, "Council_Decree_Alms"),
            "decrees that don't contradict each other still run together");
        var decreeNames = All("DecreeDef").Select(d => (string)d.Element("defName")).ToHashSet();
        C(new[] { feast, fast, hours }.All(decreeNames.Contains), "the decrees the new pairs name are there");
        // Every two decrees that change how fast everyone gets hungry: the more and the less, or less twice over.
        var hunger = new Dictionary<string, float>();
        foreach (var d in All("DecreeDef"))
        {
            var h = Def("HediffDef", (string)d.Element("hediff") ?? "");
            var f = h?.Descendants("hungerRateFactor").FirstOrDefault();
            if (f != null) hunger[(string)d.Element("defName")] = float.Parse(f.Value, CultureInfo.InvariantCulture);
        }
        C(hunger.Count >= 4, $"the decrees that change hunger are found ({hunger.Count})");
        foreach (var a in hunger)
            foreach (var b in hunger)
                if (string.CompareOrdinal(a.Key, b.Key) < 0 && a.Value != 1f && b.Value != 1f)
                    C(DecreeMath.Excludes(a.Key, b.Key), $"{a.Key} (hunger x{a.Value}) and {b.Key} (x{b.Value}) never run together");
        // The card names them.
        var apartFeast = DecreeMath.ApartFrom(feast);
        C(apartFeast.Contains("Council_Decree_Festival") && apartFeast.Contains(fast) && apartFeast.Contains(DecreeMath.Rationing) && apartFeast.Contains(DecreeMath.FamineBread)
          && apartFeast.Distinct().Count() == apartFeast.Count, "a feast day's card names the four it doesn't run with, once each");
        C(DecreeMath.ApartFrom(DecreeMath.Drills).SequenceEqual(new[] { DecreeMath.Militia }) && DecreeMath.ApartFrom("Council_Decree_Tithes").Count == 0 && DecreeMath.ApartFrom(null).Count == 0,
            "the drills name their other form; a decree of its own names none");
        foreach (var name in decreeNames)
            foreach (var other in DecreeMath.ApartFrom(name))
                C(DecreeMath.Excludes(name, other), $"{name}: what its card names is what is refused ({other})");
        var panel = Code("UI/DecreePanel.cs");
        C(panel.Contains("string apartLine = ApartLine(def);") && Between(panel, "private static string ApartLine(", "private static string NeedLine(").Contains("!d.Hidden"),
            "every card names the decrees it doesn't run with, those this game lists");
        C(keyed.TryGetValue("CC_Decree_NotTogether", out var together) && together.Contains("{LIST}") && !together.Contains("—") && !together.Contains("!"), "in plain words");

        // ---- A decree's hediff comes off anyone no longer one of the colony's free people ----
        var trk = Code("Decrees/Decrees.cs");
        var sync = Between(trk, "public void SyncHediffs()", "public void ExposeData()");
        C(sync.Contains("TakeOffOthers();") && sync.Contains("PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)")
          && sync.Contains("!p.RaceProps.Humanlike || p.IsFreeColonist) continue;") && sync.Contains("p.health.RemoveHediff(h);"),
            "an arrested colonist (or one gone over to another people) keeps no fast, long hours or drills");

        // ---- The cards' words: who minds it, and what it sets going on the map ----
        string Effects(string name) => string.Join("\n", Def("DecreeDef", name)?.Element("effects")?.Elements("li").Select(e => e.Value) ?? Enumerable.Empty<string>());
        C(Effects("Council_Decree_Curfew").Contains("The volatile love it and the nervous like it"), "a curfew: the volatile love it, as its reactions have it");
        C(Effects("Council_Decree_Quarantine").Contains("The sickly love it") && Effects("Council_Decree_SickBay").Contains("The sickly love it"),
            "a quarantine and rest when ill: the sickly love them, as their reactions have it");
        foreach (var d in All("DecreeDef").Where(d => d.Element("onEnact") != null))
            C(Effects((string)d.Element("defName")).Contains("\"Answers play out on the map\" on"),
                $"{(string)d.Element("defName")}: its card says what declaring it sets going on the map");

        // ================= The heart on the map: Quiet Wonders =================

        var qw = Code("Heart/QWHeart.cs");
        C(qw.Contains("QWPMath.Glow") && qw.Contains("QWPMath.Sparkle") && QWPMath.All.Contains(QWPMath.Glow) && QWPMath.All.Contains(QWPMath.Sparkle),
            "the heart's moments use Quiet Wonders' own effects, the ones the people's moments use");
        C(qw.Contains("if (!Light(p, 1)) FleckMaker.ThrowMetaIcon(p.Position, p.Map, FleckDefOf.Meditating);") && qw.Contains("if (shown == 0) FleckMaker.ThrowMetaIcon(other.Position, other.Map, FleckDefOf.Heart);")
          && qw.Contains("if (!Light(p, 2)) FleckMaker.ThrowMetaIcon"), "the game's own sign when Quiet Wonders is off");
        C(qw.Contains("p.Map == Find.CurrentMap") && qw.Contains("public const int KindSparkles = 3;"), "only on the map in view, a handful at a time");
        C(Between(Code("Heart/HeartTimeOff.cs"), "public static bool GiveDayOff(", "// ---------------- A bad afternoon").Contains("QWHeart.DayOff(p);"), "a day off shows as it begins");
        C(Between(Code("Heart/Episodes.cs"), "public static void Ended(", "private static void LogicChange(").Contains("QWHeart.LetItOut(p);"), "a worn-out day that ran its course shows");
        C(Between(Code("Heart/GoodRelease.cs"), "private static bool KindWord(", "private static List<string> OtherTags(").Contains("QWHeart.KindWord(p, other);"),
            "the good side's kind word shows over the one who hears it");

        // ================= Harm: the budget's notes say what its numbers are =================

        var budget = Code("Harm/HarmBudgetMath.cs");
        C(HarmBudgetMath.VarietyDays == 30f && Math.Abs(HarmBudgetMath.Variety(0f) - 0.25f) < 1e-4f && budget.Contains("over thirty days;") && !budget.Contains("0.4 the day it came"),
            "a kind just come weighs a quarter of its rate, all of it back over thirty days, as the notes now say");
        C(!Code("Harm/Harm.cs").Contains("in the last fifteen days"), "the budget's memory is kept thirty days, as its notes say");

        return n;
    }

    /// <summary>
    /// Ten days down in a bed (safe, in little pain, awake: no sleep's ease), from no strain: being downed built as the hour
    /// builds it, and the quiet of the hour eased as the hour eases it. <paramref name="now"/>: the rules as they are now;
    /// otherwise as they were (built every hour of the downing, nobody down ever calm).
    /// </summary>
    private static float Downing(bool now)
    {
        var settled = new HeartFeltMath.Settled();
        float strain = 0f, sourceToday = 0f, totalToday = 0f, down = 0f;
        int day = -1;
        for (int hour = 0; hour < 24 * 10; hour++)
        {
            if (hour / 24 != day)
            {
                day = hour / 24;
                sourceToday = totalToday = 0f;
            }
            float built = 0f;
            if (!now || HeartFeltMath.DownedBuilds(down))
                built = HeartMath.Add(3f, 1f, 1f, ref sourceToday, HeartMath.SourceCap(StrainSource.Downed), ref totalToday, HeartMath.DailyCap);
            down += 1f;
            bool calm = now ? HeartFeltMath.Calm(false, true, true, 0.1f) : false;
            float rest = calm ? 0.15f : 0f;
            strain = HeartMath.Clamp(HeartFeltMath.Settle(strain + built, 0f, rest, 0f, null, settled, false));
        }
        return strain;
    }
}
