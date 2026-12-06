using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The player's answers of 6 December 2026 to NPC mind 3 to 5's questions: a camp with no beds asks for the colony's doctor
/// too (CampDoctor, tended on the ground), Hospitality's guests buy the new way beside its own shopping (NpcShop), any
/// medieval group carries a tent (NpcNightMath), "Much" on their mark stays within the land's fair share and theft at the
/// usual rate (NpcGiveTakeMath), brave armed visitors stand with the colony in a raid as campers do (VisitorBrave), a theft
/// judged rightly brings a small gift from the wronged group (NpcMeetTheft), and a visitor's catching sickness may pass to
/// a colonist who talks with them (Catching.Talked); the code's seams.
/// </summary>
public static class NpcAnswersTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the answers of 6 December: " + what);
        }
        bool Near(float a, float b) => Math.Abs(a - b) < 1e-5f;

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string R(string rel) => File.ReadAllText(Path.Combine(src, rel));
        XDocument X(params string[] parts) => XDocument.Load(Path.Combine(new[] { root }.Concat(parts).ToArray()));
        var keyed = new[] { "Rimfolk_NpcNights.xml", "Rimfolk_NpcGiveTake.xml", "Rimfolk_NpcMeet.xml", "Rimfolk_HarmFour.xml" }
            .SelectMany(f => X("Languages", "English", "Keyed", f).Root.Elements()).ToDictionary(e => e.Name.LocalName, e => e.Value);

        // ---------------- 1. A camp with no beds asks for the doctor too ----------------
        string doctor = R("Camps/CampDoctor.cs");
        C(doctor.Contains("CC_CampDoctor_AskedGround") && keyed.ContainsKey("CC_CampDoctor_AskedGround") && doctor.Contains("JobMaker.MakeJob(JobDefOf.LayDown, ground)"),
            "a camp with no bed for them: the hurt one lies down on the ground by their fire and asks");
        C(doctor.Contains("CampDoctor.Lying(patient)") && doctor.Contains("patient.InBed() ? JobDefOf.TendPatient : CampDoctor.GroundTend"),
            "the colony's doctor tends them in bed by the game's own tending, on the ground by Rimfolk's");
        C(doctor.Contains("class JobDriver_TendCamperGround : JobDriver") && doctor.Contains("Toils_Tend.PickupMedicine(") && doctor.Contains("Toils_Tend.FinalizeTend(Patient)"),
            "the ground tending is the game's own steps: medicine picked up, the tend finished by the game (and paid for, as in bed)");
        var nights = X("Defs", "Misc", "Rimfolk_NpcNights.xml").Root;
        C(nights.Elements("JobDef").Any(j => (string)j.Element("defName") == "Rimfolk_TendCamperGround" && (string)j.Element("driverClass") == "ColonyCouncil.JobDriver_TendCamperGround"
                                            && ((string)j.Element("reportString") ?? "").EndsWith(".")), "the ground tending is a def");

        // ---------------- 2. Hospitality's guests buy the new way too ----------------
        string shop = R("Visitors/NpcShop.cs");
        C(!R("Visitors/IdleHoursMath.cs").Contains("Hospitality's guests shop by its own rules"), "Hospitality's guests are no longer kept from buying the new way (the rule itself: NpcNightTests)");
        C(shop.Contains("FirstRespectedReserver(") && Regex.Matches(shop, @"Bought\(map, t, \w+\)").Count >= 2,
            "no fight over the same meal: a thing another has reserved or is going for is left, when chosen and again at paying");

        // ---------------- 3. Any medieval group carries a tent ----------------
        string night = R("Visitors/NpcNightMath.cs");
        C(!night.Contains("public bool means") && night.Contains("f.tentOn && !two && !f.child"), "a tent for any medieval group, not only a caravan or a titled one");

        // ---------------- 4. "Much" within the fair share ----------------
        C(NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, 5) == 5 && NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, 9) == 6 && NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, 2) == 4,
            "at Much they take more, but never beyond the land's share (and never less than their needs)");
        C(Near(NpcGiveTakeMath.TheftChanceHour(true, true, false, NpcMark.Much, 3f, false), NpcGiveTakeMath.TheftChanceHour(true, true, false, NpcMark.Usual, 3f, false))
          && NpcGiveTakeMath.TheftChanceHour(true, true, false, NpcMark.Usual, 3f, false) > 0f, "a theft at Much no more often than at Usual");
        C(R("Camps/NpcGiveTake.cs").Contains("ShareToday(CampLabour."), "the day's share passed in for each kind of work");

        // ---------------- 5. Brave armed visitors stand with the colony ----------------
        string brave = R("Visitors/VisitorBrave.cs"), lordSrc = R("Visitors/VisitorLord.cs"), tracker = R("Visitors/VisitorTracker.cs"), trip = R("Visitors/VisitorTrip.cs");
        C(brave.Contains("NpcGiveTakeMath.BraveChance(") && brave.Contains("CampHarm.RealThreatOn(") && brave.Contains("p.Faction.HostileTo(t.faction)"),
            "by the campers' rule: a brave one armed, a real raid, only against raiders who are their enemies too");
        C(tracker.Contains("VisitorBrave.Stands(t)") && tracker.Contains("VisitorBrave.Over(t)") && trip.Contains("Scribe_Values.Look(ref braveStand"),
            "decided at the visit's hour instead of leaving; over when no raider is left; saved");
        C(Regex.IsMatch(lordSrc, @"class LordToil_VisitStand : LordToil_HuntEnemies") && lordSrc.Contains("if (!Fights(p))"),
            "those who carry arms hunt the raiders by the game's own toil; the rest and the animals keep to their spot");
        int lastToil = lordSrc.LastIndexOf("graph.AddToil(", StringComparison.Ordinal);
        C(lastToil > 0 && lordSrc.Substring(lastToil).StartsWith("graph.AddToil(stand)"), "the stand added last, so a visit saved before keeps its toils' places");
        C(!Regex.IsMatch(lordSrc.Substring(lastToil), @"Trigger_PawnHarmed"), "a stray shot in the fight does not send them off");
        C(brave.Contains("Council_Camp_StoodWithUs") && brave.Contains("FactionMemory.Note(t.faction, \"aid\""), "what follows: the colony glad of it, their people's memory of the aid");
        C(keyed.ContainsKey("CC_GiveTake_VisitBraveStand") && keyed.ContainsKey("CC_GiveTake_VisitBraveOver"), "told as it starts and as it ends");

        // ---------------- 6. A theft judged rightly brings a small gift ----------------
        C(NpcMeetMath.JudgedRightly(TheftJudgement.Accuser, true) && NpcMeetMath.JudgedRightly(TheftJudgement.Accused, false)
          && !NpcMeetMath.JudgedRightly(TheftJudgement.Accuser, false) && !NpcMeetMath.JudgedRightly(TheftJudgement.Accused, true)
          && !NpcMeetMath.JudgedRightly(TheftJudgement.Out, true) && !NpcMeetMath.JudgedRightly(TheftJudgement.Out, false),
            "judged rightly: with the camp when the caller took it, with the accused when it was the camp's own; staying out never");
        C(NpcMeetMath.CampThanks(true) && !NpcMeetMath.CampThanks(false), "the wronged group thanks: the camp robbed, or the group falsely accused");
        var worths = new[] { WorldAge.Tribal, WorldAge.Medieval, WorldAge.Industrial, WorldAge.Spacer }.Select(NpcMeetMath.ThanksWorth).ToList();
        C(worths.Zip(worths.Skip(1), (a, b) => a < b).All(x => x) && worths[0] >= 10 && worths[3] <= 80, "a small gift by their means, a tribe's least");
        string theft = R("Camps/NpcMeetTheft.cs"), meet = R("Camps/NpcMeet.cs"), meetJobs = R("Camps/NpcMeetJobs.cs");
        C(theft.Contains("if (NpcMeetMath.JudgedRightly(j, m.truly)) Thank(m);") && theft.Contains("ThingRoles.From(ThingRole.Gift, f, map,") && theft.Contains("NpcMeetMath.ThanksWorth(Ages.Of(f))"),
            "the gift from their people's ways (the mod pool's gifts), worth their means");
        C(meetJobs.Contains("public static JobDef Rimfolk_NpcThank;") && meet.Contains("NpcMeetTheft.Thanked(p, o)") && theft.Contains("SetForbidden(false, false)") && theft.Contains("NpcMeet.SayTo(giver, colonist, \"thanks\")"),
            "walked over and set down beside one of the colony's people, with a word of thanks");
        C(keyed.ContainsKey("CC_NpcMeet_Thanks") && keyed.ContainsKey("CC_NpcMeet_ThanksLeft"), "told as it is handed over");
        var pool = X("Defs", "FlavorPoolDefs", "Rimfolk_Pool_NpcMeet.xml").Descendants("li").Select(e => e.Value).Where(l => l.StartsWith("[thanks")).ToList();
        C(pool.Count >= 3 && pool.All(l => Regex.Matches(Regex.Replace(l, @"^\[[^\]]*\]\s*", ""), @"[.?]").Count == 1), "their thanks in one sentence each");

        // ---------------- 7. A visitor's sickness passed in talk ----------------
        C(Near(HarmFourMath.TalkCatch(false, 1f), HarmFourMath.PhysicianEveryday) && Near(HarmFourMath.TalkCatch(true, 1f), HarmFourMath.PhysicianSerious)
          && Near(HarmFourMath.TalkCatch(false, 0.5f), HarmFourMath.PhysicianEveryday / 2f) && Near(HarmFourMath.TalkCatch(false, 3f), HarmFourMath.PhysicianEveryday),
            "a day's talk as likely to pass it as a doctor's bare-handed tending; less under the quarantine decree");
        string catching = R("Harm/Catching.cs");
        C(catching.Contains("[HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.TryInteractWith))]") && catching.Contains("!RimfolkPatches.On")
          && catching.Contains("!Harm.On"), "on the game's own talk, with the deeper hooks and harm on");
        C(catching.Contains("Harm.Roll(colonist, HarmKinds.GuestCough, HarmFourMath.TalkCatch(") && catching.Contains("flag = true") && catching.Contains("talked[key] = day"),
            "once a day for each two who talk, through the harm service and its cap, shown a day or two later");
        C(catching.Contains("x.flag ? \"CC_HarmFour_GuestTalk\" : \"CC_HarmFour_GuestCough\"") && keyed.ContainsKey("CC_HarmFour_GuestTalk"), "told as caught in talk with them");

        // Plain words in what was added.
        var added = new[] { "CC_CampDoctor_AskedGround", "CC_GiveTake_VisitBraveStand", "CC_GiveTake_VisitBraveOver", "CC_NpcMeet_Thanks", "CC_NpcMeet_ThanksLeft", "CC_HarmFour_GuestTalk" };
        C(added.All(k => keyed.TryGetValue(k, out var v) && !v.Contains("—") && !v.Contains("!")), "plain words: no dashes or exclamation marks");
        return n;
    }
}
