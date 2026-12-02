using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the colony's calendar and its faith (docs/review-calendar-faith.md): the bugs found, each kept fixed, the
/// words made true and the modest improvements. The founding day the founding event didn't keep comes with the calendar's
/// own letter; a day kept with the faith's own rite is kept when the rite is held, and passes when it isn't; a letter of a
/// home no longer ours never keeps the seat's day; nobody left behind at the start is "away"; a god's festival kept with
/// another day is kept as fully as on its own, and one whose eve was answered comes on its own day; a festival or a birthday
/// in its first year is on the coming list and talked about the evening before; a death is remembered by closeness, blood
/// one part of it; no reference to an ideoligion, a speaker or an altar the game has let go of is saved; an ideoligion
/// evening and the wish to learn a faith are noted on each one's page; a shrineshield is no altar; Quiet Wonders at a gift
/// handed over, a tradition born and a good evening's end.
/// </summary>
public static class ReviewCalendarFaithTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the calendar and faith: " + what);
        }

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
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(f).Root.Elements())
                keyed[e.Name.LocalName] = e.Value;

        var calendar = Code("Calendar/ColonyCalendar.cs");
        var keeping = Code("Calendar/CalendarKeeping.cs");
        var tracker = Code("Calendar/CalendarTracker.cs");
        var qw = Code("Calendar/QWDays.cs");
        var evenings = Code("Faith/FaithEvenings.cs");
        var people = Code("Faith/FaithPeople.cs");
        var council = Code("Faith/FaithCouncilTracker.cs");
        var wish = Code("Wishes/WishWorkers_Faith.cs");
        var names = Code("Epithets/NameRecords.cs");
        var eve = Code("Gods/Worship/WorshipCouncilMore.cs");
        var dilemmas = Code("Dilemmas/Dilemmas.cs");

        // ================= 1. The founding day the founding event didn't keep =================
        int day = CalendarMath.TicksPerDay;
        C(CalendarMath.FoundingFallsBack(1000, 1000) && CalendarMath.FoundingFallsBack(1000 + CalendarMath.FoundingFallbackDays * day, 1000)
          && !CalendarMath.FoundingFallsBack(1001 + CalendarMath.FoundingFallbackDays * day, 1000),
            "(the founding day) the calendar's own letter may come for two days after the founding event's own days, not after");
        var founding = Between(keeping, "private void WatchFoundingEvent(", "/// <summary>The founding event's answer counts");
        C(founding.Contains("if (now <= foundingWaitUntil) return;") && founding.Contains("SendLetter(d, foundingWaitYear, map, home, YearsOf(d, foundingWaitYear));")
          && founding.Contains("CalendarMath.FoundingFallsBack(now, foundingWaitUntil)") && founding.Contains("\"CC_Cal_Missed\""),
            "(the founding day) not kept by the founding event in its days, it comes with the calendar's own letter, else is said to have gone by unmarked");
        C(founding.Contains("hour < 9 || hour > 20 || MapFacts.ThreatOn(map) || LetterWaiting(map)"), "(the founding day) its own letter only in the daytime, with nothing hostile about and no day's letter waiting");
        C(founding.Contains("m.age < FoundingMarkTicks") && keeping.Contains("private const int FoundingMarkTicks = GenDate.TicksPerDay * 3;"),
            "(the founding day) the event's answer counts from the days before the calendar's own date");
        C(founding.IndexOf("if (marked)", StringComparison.Ordinal) < founding.IndexOf("if (now <= foundingWaitUntil) return;", StringComparison.Ordinal),
            "(the founding day) an answer to the founding event keeps it before the wait runs out");

        // ================= 2. Kept with the faith's own rite only when the rite is held =================
        C(CalendarMath.RiteHours(0) == 48 && CalendarMath.RiteHours(10) == 38 && CalendarMath.RiteHours(23) == 25, "(the rite) waited for the rest of today and all of tomorrow");
        var resolve = Between(keeping, "public void Resolve(ChoiceLetter_CalendarDay letter", "/// <summary>The answer to a day's letter while it is carried out");
        C(resolve.Contains("choice == ChoiceLetter_CalendarDay.RitualChoice && RiteWaits(letter, d, with, map)"), "(the rite) the council's choice of the rite waits for it");
        var waits = Between(keeping, "private bool RiteWaits(", "/// <summary>The days kept with the one waiting for its rite");
        C(waits.Contains("if (!RimfolkPatches.On || riteDayId != null || letter.ritual.NullOrEmpty()) return false;"),
            "(the rite) with the deeper game hooks off (nothing hears of a rite held), or another day already waiting, kept on the council's word as before");
        C(waits.Contains("book.ritesHeld.TryGetValue(id, out int held) && held >= riteFrom") && waits.Contains("KeepWithRite();") && waits.Contains("\"CC_Cal_Ritual_Waits\""),
            "(the rite) one held since the letter came keeps it at once; else the colony is told to hold it");
        var watchRite = Between(keeping, "private void WatchRite(", "/// <summary>");
        C(watchRite.Contains("if (now <= riteUntil) return;") && watchRite.Contains("PassDay(d, map, true);") && watchRite.Contains("foreach (var w in with) PassDay(w.day, map, true);")
          && watchRite.Contains("\"CC_Cal_Ritual_NotHeld\""), "(the rite) not held in its time, the day passes, and the days kept with it");
        var held = Between(keeping, "public static void Notify_RiteHeld(", "/// <summary>The answer to a day's letter");
        C(held.Contains("cal.riteId == id && now >= cal.riteFrom && (at == null || at == cal.HomeMap)") && held.Contains("cal.KeepWithRite();")
          && held.Contains("book.ritesHeld.Count > 40"), "(the rite) held at that colony's home, it keeps the day waiting for it; the rites held are kept few");
        C(names.Contains("if (!cancelled) ColonyCalendar.Notify_RiteHeld(job.Ritual, job.lord?.Map);"), "(the rite) the game's rituals' hook tells the calendar of a rite held to its end, never one cancelled");
        var keepWith = Between(keeping, "private void KeepWithRite()", "/// <summary>Once an hour while a day waits");
        C(keepWith.Contains("KeepDay(d, year, map, name, false, false, false, true);") && keepWith.Contains("ClearRite();"), "(the rite) the day kept as the rite's, once");
        C(keeping.Contains("riteHeld\n                    ? \"CC_Cal_Ritual_Kept\"") && keeping.Contains("letter.ritualId = RiteId(ritual);")
          && keeping.Contains("Scribe_Values.Look(ref ritualId, \"ritualId\");"), "(the rite) the letter keeps the rite's load id; a day kept by it says so");
        C(calendar.Contains("if (riteDayId != null) Safe(\"calendar rite\", () => WatchRite(map, now));")
          && calendar.IndexOf("WatchRite(map, now)", StringComparison.Ordinal) < calendar.IndexOf("if (hour < 9 || hour > 20) return;", StringComparison.Ordinal),
            "(the rite) watched every hour, night included");
        C(calendar.Contains("ExposeRite();") && keeping.Contains("Scribe_Values.Look(ref riteUntil, \"riteUntil\", -1);") && tracker.Contains("[Unsaved] internal readonly Dictionary<string, int> ritesHeld"),
            "(the rite) the day waiting is saved; the rites held lately are not");
        C(keeping.Contains("private void PassDay(CalendarDay d, Map map, bool quiet = false)") && Between(keeping, "private void PassDay(", "// ---------------- Traditions").Contains("if (quiet) return;"),
            "(the rite) one line for a day that passes for want of its rite");

        // ================= 3. A letter of a home no longer ours =================
        var forLetter = Between(calendar, "public static ColonyCalendar ForLetter(", "/// <summary>The calendar of the colony in view");
        C(forLetter.Contains("if (letter.home == HomesMath.None) return Seat;") && forLetter.Contains("ColonyBook.ByKey(book.colonies, letter.home)")
          && !forLetter.Contains("var map = letter == null ? null : Homes.MapOf(letter.home);\n            return For(map);"),
            "(a lost home's letter) its own calendar, never the seat's day of the same name");

        // ================= 4. Those left behind at the start =================
        C(CalendarMath.NeverWithColony(0f) && !CalendarMath.NeverWithColony(1f), "(left behind) nothing on the record of time as a colonist is never with the colony");
        C(calendar.Contains("&& !p.IsQuestLodger() && !NeverCame(p);") && calendar.Contains("p != null && !p.Spawned && RimWorld.Planet.CaravanUtility.GetCaravan(p) == null"),
            "(left behind) the colony's people never include one who never came: off every map and caravan with no time as a colonist");

        // ================= 5. A god's festival kept with another day =================
        var keepDay = Between(keeping, "private void KeepDay(", "/// <summary>\n        /// The way a day is kept.");
        C(keepDay.Contains("foreach (var w in with.Where(w => w.day.kind == CalendarKind.GodFestival))") && keepDay.Contains("Festivals.Kept(w.day, map, home)"),
            "(festivals) a god's festival kept together with another day is kept as on its own (let pass with it, it already was let pass as on its own)");
        C(keepDay.Contains("foreach (var w in with) Midwinter.DayKept(w.day, map);"), "(festivals) the midwinter's evening for a winter festival kept with another day");
        C(Between(keeping, "private List<CalendarDay> KeptWith(", "/// <summary>The year a day still ahead").Contains("WorshipCouncilMore.EveAnswer(GodOfDay(x), map) is string eve && eve != \"lean\""),
            "(festivals) one whose eve the council answered (its rite only, or let pass) comes on its own day, as answered");
        C(Between(eve, "public static CalendarDay FestivalTomorrow(", "/// <summary>A hard season").Contains("d.lastYear < year"),
            "(festivals) no eve's question for a festival already kept this year");

        // ================= 6. The first year's days on the coming list =================
        C(!Between(keeping, "private void ComingHere(", "/// <summary>With more than one colony").Contains("sinceYear")
          && !Between(keeping, "private void Talk(", "private static bool DoTalk(").Contains("sinceYear"),
            "(the coming list) whatever comes round is listed and talked about the evening before, by the year it last came round alone");
        C(!Between(calendar, "private void MarkMissed(", "// ---------------- Who is who").Contains("occ > d.sinceYear"), "(the coming list) and said to have gone by when nobody could mark it");

        // ================= 7. The dead remembered by closeness, blood one part =================
        float Close(int opinion, float web = 0f, bool partner = false, bool kin = false) => FamilyLifeMath.Closeness(opinion, web, partner, kin);
        C(!CalendarMath.Loved(Close(0, 0f, false, true)) && CalendarMath.Loved(Close(30, 0f, false, true)) && CalendarMath.Loved(Close(40)) && CalendarMath.Loved(Close(0, 0f, true)),
            "(the dead) a relative by blood with nothing more is not loved by that alone; a friend, a partner or a fond relative is");
        C(!CalendarMath.Closest(Close(0, 0f, false, true)) && !CalendarMath.Closest(Close(30)) && CalendarMath.Closest(Close(30, 0f, true)) && CalendarMath.Closest(Close(45, 0f, false, true)),
            "(the dead) the closest (the day's [kin] lines, first to stand for it): a fond partner, a close friend, a relative who was close");
        var death = Between(calendar, "private CalendarDay AddDeath(", "// ---------------- Weddings");
        C(death.Contains("FamilyLifeMath.Closeness(opinion, warmth, partner, blood)") && death.Contains("CalendarMath.Loved(closeness)") && death.Contains("CalendarMath.Closest(closeness)")
          && !death.Contains("if (kin || opinion >= 40") && !death.Contains("FamilyMath.ByMarriage"), "(the dead) loved and closest by closeness, never kin first");
        C(CalendarMath.DeathWeight(1, 1f, true) > CalendarMath.DeathWeight(1, 1f, false), "(the dead) one very close left behind still weighs");

        // ================= 8. No reference saved to what the game let go of =================
        var prune = Between(people, "public void Prune()", "public override void ExposeData()");
        C(prune.Contains("if (r.defied != null && !FaithLeanings.Alive(r.defied))") && prune.Contains("r.defied = null;"), "(saved references) the ideoligion defied, once the game let it go");
        var saving = Between(council, "public override void ExposeData()", "Scribe_Values.Look(ref lastEvening");
        C(saving.Contains("LoadSaveMode.Saving") && saving.Contains("!FaithLeanings.Alive(decreeFaith)) decreeFaith = null;") && saving.Contains("!FaithLeanings.Alive(p.faith)")
          && saving.Contains("p.speaker = null;") && saving.Contains("if (p.place != null && p.place.Destroyed) p.place = null;"),
            "(saved references) the decree's ideoligion, an evening's ideoligion, speaker and altar");

        // ================= 9. Faith moments noted on each one's page =================
        var conclude = Between(evenings, "private static void Conclude(", "/// <summary>The speaker writes about it");
        C(conclude.Contains("FaithPeople.Sway(o, speaker, sway, cause, note)") && conclude.Contains("FaithPeople.Steady(b, steady)") && !conclude.Contains("Faiths.Sway(o, speaker")
          && keyed.ContainsKey("CC_FaithEve_Note"), "(the evening) its listeners' pages say it moved them, and their view about faith keeps in step");
        C(wish.Contains("FaithPeople.Sway(p, o, FaithCouncilMath.WishSway") && keyed.ContainsKey("CC_LearnFaith_Note"), "(the wish to learn a faith) noted on their page too");
        C(evenings.Contains("if (n.IndexOf(\"Shield\", StringComparison.OrdinalIgnoreCase) >= 0) return false;"), "(the evening) a shrineshield is no ideoligion's altar");

        // ================= 10. Quiet Wonders =================
        C(qw.Contains("QWPMath.Sparkle") && qw.Contains("QWPMath.Glow") && !qw.Contains("\"QW_") && qw.Contains("QuietWondersFx.On"),
            "(Quiet Wonders) its sparkle and glow by the names checked against the player's mods, only with it on");
        C(Between(keeping, "private static void GiveGifts(", "/// <summary>How much a gift").Contains("QWDays.Gift(taker);"), "(Quiet Wonders) a sparkle as a gift is handed over");
        C(Between(keeping, "private void Tradition(", "// ---------------- Personal days").Contains("QWDays.TraditionBorn(home);") && dilemmas.Contains("QWDays.TraditionBorn(colonists);"),
            "(Quiet Wonders) sparkles as a day or a custom becomes a tradition");
        C(conclude.Contains("QWDays.Evening(play.map, atAltar ? plan.place : null, speaker, moved, tier == EveningTier.Fine);")
          && conclude.IndexOf("QWDays.Evening(", StringComparison.Ordinal) > conclude.IndexOf("if (tier != EveningTier.Poor && there)", StringComparison.Ordinal),
            "(Quiet Wonders) a glow at a good evening's altar and a sparkle over each one it moved, never at a poor one");

        // ================= The words =================
        foreach (var k in new[] { "CC_Cal_Ritual_Waits", "CC_Cal_Ritual_Kept", "CC_Cal_Ritual_NotHeld", "CC_FaithEve_Note", "CC_LearnFaith_Note" })
            C(keyed.TryGetValue(k, out var v) && !v.Contains("—") && !v.Contains("!"), "(words) " + k + " is there, with no dash or exclamation");
        C(keyed["CC_Cal_Ritual_Waits"].Contains("{DAY}") && keyed["CC_Cal_Ritual_Waits"].Contains("{RITE}") && keyed["CC_Cal_Ritual_NotHeld"].Contains("{RITE}"),
            "(words) the rite's messages name the day and the rite");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
