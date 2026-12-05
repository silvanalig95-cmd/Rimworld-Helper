using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The signal fire of a request for hired work, and how often anyone answers (0.419.4; the player, 5 December 2026: "I
/// haven't had any of them come ... the bonfire is just there and it doesn't even appear to be really linked with the quest
/// anymore ... I can't take a look at the request through the bonfire ... it also is not removed once the request expires").
/// The fire is laid by the mailbag (else the gate), kept by the request it sent the word for, shown on the fire with a button
/// to the request, and burns down when the request closes; when nobody reached answers, the likeliest most often does.
/// </summary>
public static class SignalFireTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "signal fire: " + what);
        }
        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));

        // Where it is laid: clear of the couriers' three rings round the bag, within reach of it.
        C(!ServiceMath.FireNear(0, 0, true) && !ServiceMath.FireNear(3, 3, true) && !ServiceMath.FireNear(-3, 1, true) && ServiceMath.FireNear(4, 0, true)
          && ServiceMath.FireNear(0, -5, true), "never on the bag's rings, where couriers stand and set goods down");
        C(!ServiceMath.FireNear(1, 1, false) && ServiceMath.FireNear(2, 0, false), "a step or two off the gate itself");
        C(!ServiceMath.FireNear(10, 0, true) && !ServiceMath.FireNear(7, 7, true) && ServiceMath.FireNear(6, 6, true), "near enough to be seen as the mailbag's fire");
        C(ServiceMath.FireFromBag == 4 && ServiceMath.FireReach == 9f, "four to nine cells from the bag");

        string calls = Src("Diplomacy/PactCalls.cs");
        var from = Regex.Match(calls, @"public static IntVec3 FireFrom\(.*?\n        }", RegexOptions.Singleline).Value;
        int bag = from.IndexOf("Outbox.Bag", StringComparison.Ordinal), gate = from.IndexOf("PlaySpots.GateCell", StringComparison.Ordinal),
            spot = from.IndexOf("DropCellFinder.TradeDropSpot", StringComparison.Ordinal);
        C(bag >= 0 && gate > bag && spot > gate, "the mailbag first, then the gate, then where traders leave goods");
        var cell = Regex.Match(calls, @"public static IntVec3 FireCell\(.*?\n        }", RegexOptions.Singleline).Value;
        C(cell.Contains("FireFrom(") && cell.Contains("ServiceMath.FireNear(") && cell.Contains("GetZone(map) != null") && cell.Contains("CanPlaceBlueprintAt"),
            "the nearest open cell off the rings, outside zones, where a campfire can go");
        C(calls.Contains("PactCalls.FireLit(pawn.Map, pawn, fire)") && calls.Contains("Services.FireLit(map, by, fire)"), "the fire just lit is handed on");
        C(calls.Contains("FirePlace(home).Named(\"PLACE\")"), "the call's message says where the fire is laid");

        // Kept by the request, shown and opened from the fire, burnt down when it closes.
        string book = Src("Services/ServiceBook.cs"), svc = Src("Services/Services.cs");
        C(book.Contains("public Thing fire;") && book.Contains("Scribe_References.Look(ref fire, \"fire\")") && book.Contains("if (fire != null && (fire.Destroyed || !fire.Spawned)) fire = null;"),
            "the request keeps its fire in the save, and forgets one that is gone");
        var lit = Regex.Match(svc, @"public static void FireLit\(.*?\n        }", RegexOptions.Singleline).Value;
        C(lit.Contains("r.fire = fire") && lit.Contains("WordOut(r, by)"), "the requests sent by this fire keep it");
        var close = Regex.Match(svc, @"private static void Close\(.*?\n        }", RegexOptions.Singleline).Value;
        C(close.Contains("PutOut(r)") && close.Contains("CC_Svc_Fire_Out"), "closing a request (taken, lapsed, withdrawn) burns its fire down and says so");
        var putOut = Regex.Match(svc, @"public static bool PutOut\(.*?\n        }", RegexOptions.Singleline).Value;
        C(putOut.Contains("o.Live && o.fire == fire") && putOut.Contains("PlaySpots.BurnDown(fire)") && putOut.Contains("QWDiplomacy.SignalFire"),
            "not while another open request holds it; down to ash, with Quiet Wonders' smoke where it is on");
        var rare = Regex.Match(svc, @"public static void Rare\(.*?\n        }", RegexOptions.Singleline).Value;
        C(rare.Contains("!b.requests[i].Live) PutOut(b.requests[i])"), "a request closed some other way still has its fire burnt down");
        string mark = Src("Services/SignalFireMark.cs");
        C(mark.Contains("[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString))]") && mark.Contains("[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetGizmos))]")
          && mark.Contains("__instance.def != ThingDefOf.Campfire") && mark.Contains("RimfolkPatches.On"), "the fire's text and button, on campfires only, under the deep hooks");
        C(mark.Contains("new Dialog_BountyOffers(r)") && mark.Contains("HiredUi.KindIcon(r.kind)") && mark.Contains("Services.RequestOfFire("), "the button opens the request with its offers, by the work's own icon");

        // Someone answers.
        foreach (var f in new[] { "Services/Bounties.cs", "Services/Hired.cs", "Services/Hands.cs", "Services/WorldHire.cs" })
        {
            var offers = Regex.Match(Src(f), @"public static void Offers\(ServiceRequest r\).*?\n        }", RegexOptions.Singleline).Value;
            C(offers.Contains("ServiceMath.LikeliestAnyway(r.offers.Count > before, takers.Count, r.furtherNow, Rand.Value)") && offers.Contains("Likeliest(takers)"),
                $"{Path.GetFileNameWithoutExtension(f)}: when nobody answered, the likeliest most often does");
        }
        foreach (var w in new[] { "Services/BountyWindow.cs", "Services/HiredWindow.cs", "Services/HandsWindow.cs", "Services/WorldWindow.cs" })
            C(Src(w).Contains("CC_Svc_Window_WhoHow"), $"{Path.GetFileNameWithoutExtension(w)} says who answers and how often");

        // The words.
        string keys = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        foreach (var k in new[] { "CC_Svc_FirePlace_Bag", "CC_Svc_FirePlace_Gate", "CC_Svc_Fire_For", "CC_Svc_Fire_Offers", "CC_Svc_Fire_NoOffers", "CC_Svc_Fire_Note",
                     "CC_Svc_Fire_Gizmo", "CC_Svc_Fire_Gizmo_Desc", "CC_Svc_Fire_Out", "CC_Svc_Window_WhoHow" })
            C(keys.Contains("<" + k + ">"), "the key " + k);
        foreach (var k in new[] { "CC_Svc_Send_Fire", "CC_Hire_Send_Fire", "CC_Work_Send_Fire", "CC_Far_Send_Fire", "CC_Pact_Call_Fire" })
            C(Regex.IsMatch(keys, "<" + k + @">[^<]*\{PLACE\}"), k + " says where the fire is laid");
        C(svc.Contains("PactCalls.FirePlace(r.home).Named(\"PLACE\")"), "the request's message names the place");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
