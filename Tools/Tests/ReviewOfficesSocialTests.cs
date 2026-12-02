using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the offices, the colony's social life and character (docs/review-offices-social.md): the bugs found, each
/// kept fixed, the words made true and the modest improvements. A seat's mark comes off anyone no longer the colony's free
/// people; a holder carried off by another people steps down; the peacemaker's day runs with most of the colony away; a
/// relative by blood swears a vendetta and speaks at the grave only as close as they were, never by blood alone; no secret
/// says the opposite of what everyone has seen of its owner; a secret's people the world let go are never saved by
/// reference; the warden of guests sits the hour at the camp's fire the seat's words promise; the herdmaster's mark speaks
/// of milk and wool only; the marshal's word after a fight comes from the marshal still; Quiet Wonders' sparkles round the
/// winner the count names.
/// </summary>
public static class ReviewOfficesSocialTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the offices and social life: " + what);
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
        bool Before(string text, string first, string second)
        {
            int a = text.IndexOf(first, StringComparison.Ordinal), b = text.IndexOf(second, StringComparison.Ordinal);
            return a >= 0 && b > a;
        }

        var offices = Code("Offices/Offices.cs");
        var vendettas = Code("Secrets/Vendettas.cs");
        var secrets = Code("Secrets/Secrets.cs");
        var people = Code("People.cs");
        var offices2 = Code("Interplay/Interplay_Offices2.cs");
        var seats = Code("Interplay/Interplay_Seats.cs");
        var interOffices = Code("Interplay/Interplay_Offices.cs");

        // ================= Bugs =================

        // ---- A seat's mark comes off anyone no longer the colony's free people ----
        // Before: the seats' hediffs were put on and taken off the colony's free colonists only, so a speaker arrested and
        // held kept "speaker of the council" (social impact, negotiation), anyone arrested kept "a steady marshal" or "a good
        // physician", and one sent away who came back as a visitor still carried them.
        var sync = Between(offices, "public void SyncHediffs()", "public void ExposeData()");
        C(sync.Contains("TakeOffOthers();") && Before(sync, "if (office.colonyHediff != null)", "TakeOffOthers();"),
            "every council's sync takes the seats' marks off the others too");
        var takeOff = Between(sync, "internal static void TakeOffOthers()", "/// <summary>A seat's key whose office");
        C(takeOff.Contains("PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive") && takeOff.Contains("p.IsFreeColonist) continue;")
          && takeOff.Contains("p.health.RemoveHediff(h);"), "anyone on the maps or in caravans who isn't one of the colony's free people loses them");
        var seatDefs = Between(sync, "private static HashSet<HediffDef> SeatHediffs", "private static readonly List<Hediff> takeOffTmp");
        C(seatDefs.Contains("if (o.hediff != null) seatHediffs.Add(o.hediff);") && seatDefs.Contains("if (o.colonyHediff != null) seatHediffs.Add(o.colonyHediff);")
          && seatDefs.Contains("DefRefs.Generation"), "both the holder's mark and the colony's, gathered once a game's defs");

        // ---- A holder carried off by another people steps down ----
        // Before: the game keeps a kidnapped colonist (or one given as a hostage) of the colony's faction, so the seat's
        // check (alive, a colonist, not a prisoner) held: the seat stayed theirs for good, with no by-election.
        var daily = Between(offices, "public void Daily(CouncilGameComponent comp)", "// ---------------- What the newer offices do");
        C(daily.Contains("!Valid(kv.Value) || !People.StillOurs(kv.Value)"), "the day's look lets go of a holder who isn't still the colony's");
        C(Between(people, "public static bool StillOurs(Pawn p)", ";").Contains("!Kidnapped(p)") && Between(people, "public static bool StillOurs(Pawn p)", ";").Contains("!p.Discarded"),
            "still the colony's: never kidnapped, never let go by the world");
        C(Before(daily, "!People.StillOurs(kv.Value)", "SyncHediffs();"), "and their seat's marks go with it the same day");
        // Before: a holder laid down in a cryptosleep casket kept the seat for as long as they slept, its daily work undone
        // and the seat never by-elected.
        C(daily.Contains("|| kv.Value.ParentHolder is Building_CryptosleepCasket"), "a holder asleep in a cryptosleep casket steps down too");

        // ---- The peacemaker's day runs with most of the colony away ----
        // Before: with fewer than three at home to vote (most on the road), or before the eighth day, the council's day
        // returned before the peacemaker's: rivalries didn't cool, though the seat's words say every day.
        C(!daily.Contains("if (Eligible().Count < 3) return;") && !daily.Contains("TicksPerDay * 8) return;"),
            "no early return before the peacemaker's day");
        C(daily.Contains("if (eligible.Count >= 3)") && Before(daily, "Call(comp, year, true);", "Peacemaking(comp);"),
            "an election still needs three at home, and the peacemaker's day comes after it whatever the vote's");

        // ---- A vendetta and the grave: never by blood alone ----
        // Before: any relative by blood swore vengeance for one killed or carried off, whatever they thought of them (a cousin
        // who couldn't stand them, sworn to fight harder), and any relation at all made someone the closest to speak at the
        // grave (the record toward the Mourner's name and the mood of it).
        var swore = new VendettaMath.Bond(0, 0f, false, true);
        C(!VendettaMath.Swears(swore, false), "a relative by blood who thought nothing of them doesn't swear");
        C(!VendettaMath.Swears(new VendettaMath.Bond(-40, 0f, false, true), false), "nor one who disliked them");
        C(VendettaMath.Swears(new VendettaMath.Bond(45, 0f, false, true), false) && !VendettaMath.Swears(new VendettaMath.Bond(45, 0f, false, false), false),
            "a relative close enough swears (their blood one part among the others), where a stranger as fond doesn't");
        C(VendettaMath.Swears(new VendettaMath.Bond(30, 15f, false, true), false), "the social web's warmth counts with it");
        C(VendettaMath.Swears(new VendettaMath.Bond(-50, 0f, true, false), false), "a partner always swears");
        C(VendettaMath.Swears(new VendettaMath.Bond(10, 0f, false, false), true), "a friend of the social web's always swears");
        C(VendettaMath.Swears(new VendettaMath.Bond(60, 0f, false, false), false) && !VendettaMath.Swears(new VendettaMath.Bond(59, 0f, false, false), false),
            "anyone else as fond as an opinion of 60, as before");
        var close = Between(vendettas, "private static bool Close(CouncilGameComponent comp, Pawn p, Pawn lostOne)", "// ---------------- Fights");
        C(close.Contains("return VendettaMath.Swears(bond, friend);") && !close.Contains("r.familyByBloodRelation ||"),
            "the tracker asks the one rule, with no blood short-cut");
        C(!vendettas.Contains("(p.GetRelations(dead).Any() ? 40f : 0f)") && System.Text.RegularExpressions.Regex.Matches(vendettas, "Closeness\\(Pawn p\\) => Inheritance\\.Closeness\\(comp, p, dead\\);").Count == 2,
            "the grave's speaker is the closest as the heir and the room left measure it, at the death and at the funeral");

        // ---- No secret says the opposite of what everyone has seen of its owner ----
        // Before: "can't read" could go to the colony's best researcher, "someone else's cooking" to its cook, "a relapse" to
        // a teetotaler and "afraid of the dark" to a night owl or an undergrounder.
        var fits = Between(secrets, "public bool Fits(Pawn p, out bool backstoryMatch)", "public override IEnumerable<string> ConfigErrors()");
        C(fits.Contains("ShowsSkill(r.Level, People.PassionLevel(r))) return false;") && fits.Contains("p.story.traits.HasTrait(t.def, t.degree)) return false;"),
            "a secret fits nobody good at a skill it says they can't do, nor anyone with a trait at a degree it can't sit with");
        C(secrets.Contains("public static bool ShowsSkill(int level, int passion) => level >= ShownAt || passion > 0;") && secrets.Contains("public const int ShownAt = 6;"),
            "good at it: a level of 6 or more, or a passion for it");
        XElement Secret(string file, string defName)
        {
            var doc = XDocument.Load(Path.Combine(root, "Defs", "SecretDefs", file));
            return doc.Root.Elements().FirstOrDefault(e => (string)e.Element("defName") == defName);
        }
        List<string> Lis(XElement e, string list) => e?.Element(list)?.Elements("li").Select(x => (string)x).ToList() ?? new List<string>();
        var cantRead = Secret("Council_Secrets.xml", "Council_Secret_CantRead");
        C(Lis(cantRead, "unskilled").Contains("Intellectual"), "\"can't read\" never for someone seen at the research bench");
        var cooking = Secret("Council_Secrets2.xml", "Council_Secret2_BorrowedCooking");
        C(Lis(cooking, "unskilled").Contains("Cooking"), "\"someone else's cooking\" never for a good cook");
        var relapse = Secret("Council_Secrets2.xml", "Council_Secret2_Relapsed");
        var tee = relapse?.Element("notTraitDegree")?.Elements("li").FirstOrDefault();
        C(tee != null && (string)tee.Element("def") == "DrugDesire" && (string)tee.Element("degree") == "-1", "\"a relapse\" never for a teetotaler");
        var dark = Secret("Council_Secrets.xml", "Council_Secret_AfraidOfDark");
        var notTraits = dark?.Element("who")?.Element("notTrait")?.Elements("li").Select(x => (string)x).ToList() ?? new List<string>();
        C(notTraits.Contains("NightOwl") && notTraits.Contains("Undergrounder"), "\"afraid of the dark\" never for a night owl or an undergrounder");

        // ---- A secret's people the world let go are never saved by reference ----
        // Before: a secret kept its owner, knowers and the rest after they left the colony; once the world let one go, the
        // save could hold a reference the game can't find on loading (the council's other records already left them out).
        var expose = Between(secrets, "public void ExposeData()", "Scribe_Defs.Look(ref def, \"def\");");
        C(expose.Contains("if (Scribe.mode == LoadSaveMode.Saving)") && expose.Contains("if (owner != null && owner.Discarded) owner = null;")
          && expose.Contains("knowers?.RemoveAll(k => k == null || k.Discarded);") && expose.Contains("if (confideTo != null && confideTo.Discarded) confideTo = null;"),
            "on saving, those let go are left out");
        C(Between(secrets, "private void Step(CouncilGameComponent comp, Secret s)", "// Confiding").Contains("if (owner == null || s.def == null)"),
            "and a secret left with no owner is let go on the day's look");

        // ================= The words made true =================

        // ---- The warden of guests sits the hour at the camp's fire the seat's words promise ----
        // Before: "spends an hour each day at the fire" was a word with one of the campers when the two met (or the warden
        // walking over for it), over in a moment.
        var wardenDay = Between(offices2, "private static void WardenDay(Pawn w)", "// ---------------- The council of elders");
        C(wardenDay.Contains("if (camper != null && !WardenHour(w, camp, camper))") && wardenDay.Contains("Together.When(\"warden|camp|\""),
            "with the answers playing out on the map the warden goes for the hour; otherwise the word, as before");
        var hour = Between(offices2, "private static bool WardenHour(Pawn w, Camp camp, Pawn camper)", "/// <summary>The warden's hour at the camp's fire is over");
        C(hour.Contains("if (!PlayOuts.On") && hour.Contains("to = PlaySpot.Camp") && hour.Contains("SeatMath.WardenHours") && hour.Contains("}, w, null, SeatCamp);")
          && hour.Contains("play.other = at;"), "a seat's own visit to this camp's fire, for an hour");
        C(SeatMath.WardenHours == 1f && SeatMath.WardenFrom < SeatMath.WardenTo && SeatMath.WardenTo <= 23, "an hour, in the day's waking hours");
        var sat = Between(offices2, "private static void WardenSat(PlayOut p)", "// ---------------- The council of elders");
        C(sat.Contains("!Holds(w, Warden)") && sat.Contains("camp.AddTension(-WardenTension);") && sat.Contains("p.outcome = text;"),
            "when the hour is over the camp's tension eases and the news says so, from the warden still");
        C(seats.Contains("private const string SeatCamp = SeatPrefix + \"camp\";")
          && System.Text.RegularExpressions.Regex.IsMatch(Between(seats, "public static void SeatWorkOver(", "// ---------------- Dev mode"), @"case SeatCamp:\s*WardenSat\(p\);"),
            "the seats' after-work hands it back");
        C(Code("PlayOut/PlayOutTracker.cs").Contains("Interplay.IsSeatWork(p) ? Importance.Flavor : Importance.Notable, null, begin,"),
            "it begins told as a seat's work, not an answer's");
        C(Code("Offices/SeatDebug.cs").Contains("Seat(Interplay.Warden,") && Between(seats, "internal static string DebugSeat(", "/// <summary>The words a seat's walk begins with").Contains("case Warden:"),
            "dev mode sets it going now");
        string seatWords = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Seats.xml"));
        C(seatWords.Contains("<CC_Seat_Label_Camp>") && seatWords.Contains("warden of guests</CC_Seat_Label_Camp>"), "its label names the seat as the age says it");
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council.xml"));
        C(almanac.Contains("the marshal's evening and the warden's hour at the camp's fire are seen on the map"), "the Almanac says so");

        // ---- The herdmaster's mark speaks of milk and wool only ----
        // The game's gatherers' yield counts milk and wool; eggs are laid, never gathered.
        string herd = File.ReadAllText(Path.Combine(root, "Defs", "HediffDefs", "Council_Hediffs_Offices2.xml"));
        C(!herd.Contains("wool and eggs") && herd.Contains("Milk and wool come a little more freely for everyone."), "no eggs promised");

        // ---- The marshal's word after a fight comes from the marshal still ----
        var walks = Between(interOffices, "private static void MarshalWalks(Pawn marshal, int start)", "/// <summary>Strain eased for those who fought beside the marshal");
        C(walks.Contains("if (!On || !Holds(marshal, Marshal) || !Heart.On || !Heart.Eligible(them)) return;"), "the word up to half a day later asks that they still hold the seat");

        // ================= Improvements =================

        // ---- Quiet Wonders round the winner the count names ----
        var count = Code("Offices/OfficesElection.cs");
        C(Before(count, "\"Rimfolk_Pool_CountUnopposed\" : \"Rimfolk_Pool_CountWinner\", sc.winner, sc.race.office);", "if (here.Contains(sc.winner)) QWPeople.Elected(sc.winner);"),
            "sparkles round the winner as the count names them, when they are there to hear it");
        var elected = Between(Code("Integrations/QWPeople.cs"), "public static void Elected(Pawn p)", "/// <summary>");
        C(elected.Contains("if (!QuietWondersFx.On || !Here(p)) return;") && elected.Contains("Sparkles(p, QWPMath.GrantedSparkles);"),
            "Quiet Wonders' own sparkles, only with it on and in view; nothing showed there before");

        // ================= The notes =================
        string docPath = Path.Combine(root, "docs", "review-offices-social.md");
        C(File.Exists(docPath), "the review is written (docs/review-offices-social.md)");
        if (File.Exists(docPath))
        {
            string notes = File.ReadAllText(docPath);
            foreach (var f in new[] { "Offices.cs", "Vendettas.cs", "VendettaMath.cs", "Secrets.cs", "Interplay_Offices2.cs", "Interplay_Seats.cs", "OfficesElection.cs" })
                C(notes.Contains(f), "the review names " + f);
            C(notes.Contains("Not tried in the game"), "the review says what wasn't tried in the game");
            C(notes.Contains("The colony is the family"), "the review reads the player's rule on family");
        }
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
