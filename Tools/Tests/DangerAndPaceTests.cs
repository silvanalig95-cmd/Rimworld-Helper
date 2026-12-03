using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Danger that keeps away (Source/ColonyCouncil/Lean/MapFacts.cs, MapFactsMath.cs) and the storytellers' pace
/// (Story/StoryPace.cs, StoryPaceMath.cs). The player, 28 November 2026: a colonist at the most strain for days with no
/// break ("not while in danger": three of Odyssey's wasp drones wandering 16 cells outside the home area for eleven days),
/// and "could you please just increase the general event density of the game (all storytellers) by a little bit?".
/// </summary>
public static class DangerAndPaceTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "danger and pace: " + what);
        }

        // ================= A hostile that keeps away =================

        int now = 1350325, hour = 2500;
        C(MapFactsMath.Quiet(now, -99999, 665727, hour), "the drones: never attacked, last went for anyone eleven days ago: quiet");
        C(!MapFactsMath.Quiet(now, now - 100, -99999, hour) && !MapFactsMath.Quiet(now, -99999, now - 2499, hour), "attacked or went for someone within the hour: not quiet");
        C(MapFactsMath.Quiet(now, now - 2500, now - 3000, hour), "an hour since: quiet again");
        C(!MapFactsMath.Quiet(100, 5000, -99999, hour), "a tick ahead of now (a load) counts as just now");
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string facts = File.ReadAllText(Path.Combine(src, "Lean", "MapFacts.cs"));
        C(facts.Contains("threat = ColonyThreat(map, out threatWhat);") && facts.Contains("GenHostility.IsActiveThreatToPlayer(target, false)"),
            "the colony's danger starts from the game's own test of an active threat");
        C(facts.Contains("p.GetLord() != null || p.InMentalState") && facts.Contains("p.mindState.enemyTarget != null") && facts.Contains("t.Faction == Faction.OfPlayer")
          && facts.Contains("KeepAwayRange = 15f") && facts.Contains("KeepAwayTicks = GenDate.TicksPerHour"),
            "a raid or group, a manhunter or berserk, one with a target or after one of the colony, or within 15 cells of the colony's own still counts");
        // The player, 3 December 2026: the wasp drones shut in a room of an ancient building beside the base broke up every
        // meeting and election whenever a colonist walked past outside its wall.
        C(facts.Contains("<= range2 && CanGetTo(p, o)) return false;") && facts.Contains("p.CanReach(o, Verse.AI.PathEndMode.Touch, Danger.Deadly)"),
            "within 15 cells counts only for someone it could get to by its own way (doors it can't open stay shut); one shut in keeps away");
        C(facts.Contains("catch\n            {\n                return true;\n            }") || facts.Contains("catch\r\n            {\r\n                return true;\r\n            }"),
            "a fault in the reach test counts the hostile as able to get there (danger, as before)");
        // Since the storyteller review (2 December 2026): high by a far-off group's strength alone is none too (ReviewStorytellerPaceTests).
        C(facts.Contains("(StoryDanger)MapFactsMath.Danger((int)r, threat)"), "the game's danger rating: none when the only hostiles keep away, low or high");
        var direct = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => !f.EndsWith("MapFacts.cs") && !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"\.dangerWatcher\??\.DangerRating")).Select(Path.GetFileName).ToList();
        C(direct.Count == 0, "every reading of the game's danger rating goes through MapFacts.DangerOf" + (direct.Count > 0 ? " (not: " + string.Join(", ", direct) + ")" : ""));
        foreach (var f in new[] { "Secrets/VendettaEnds.cs", "Gods/GodDeeds.cs", "Gods/Worship/Prayers.cs", "Weapons/WeaponAsks.cs", "Missions/Workers_MissionRoad.cs", "Integrations/GuestHelp.cs" })
            C(!File.ReadAllText(Path.Combine(src, f)).Contains("AnyHostileActiveThreatToPlayer"), f + ": its quiet things wait for the colony's danger, not every hostile anywhere");

        // ================= The storytellers' pace =================

        C(StoryPaceMath.EventsDefault == 1.35f && StoryPaceMath.ThreatsDefault == 1f, "by default the everyday events come about a third more often, the threats as the game has them");
        C(Math.Abs(StoryPaceMath.Mtb(4.8f, 1.25f) - 3.84f) < 1e-4 && StoryPaceMath.Mtb(4.8f, 1f) == 4.8f && StoryPaceMath.Mtb(-1f, 2f) == -1f && StoryPaceMath.Mtb(0f, 2f) == 0f,
            "about every 4.8 days becomes about every 3.8; never stays never");
        C(Math.Abs(StoryPaceMath.Count(6f, 1.25f) - 7.5f) < 1e-4 && StoryPaceMath.Count(2f, 1f) == 2f, "six traders a year become seven and a half");
        C(StoryPaceMath.Clamp(9f) == StoryPaceMath.Max && StoryPaceMath.Clamp(0f) == StoryPaceMath.Min && StoryPaceMath.Clamp(float.NaN) == 1f, "kept between half and twice");
        // A pool storyteller (Randy): threats a fifth of its draws.
        float mtb = StoryPaceMath.MixedMtb(1.35f, 0.2f, 1.25f, 1f);
        float everyday = (1f / mtb) * StoryPaceMath.MixedWeight(0.8f, false, 1.25f, 1f) / (StoryPaceMath.MixedWeight(0.8f, false, 1.25f, 1f) + StoryPaceMath.MixedWeight(0.2f, true, 1.25f, 1f));
        float threats = (1f / mtb) * StoryPaceMath.MixedWeight(0.2f, true, 1.25f, 1f) / (StoryPaceMath.MixedWeight(0.8f, false, 1.25f, 1f) + StoryPaceMath.MixedWeight(0.2f, true, 1.25f, 1f));
        C(Math.Abs(everyday / (0.8f / 1.35f) - 1.25f) < 1e-3 && Math.Abs(threats / (0.2f / 1.35f) - 1f) < 1e-3,
            "a pool storyteller: its everyday draws a quarter more often, its threats as before");
        string pace = File.ReadAllText(Path.Combine(src, "Story", "StoryPace.cs"));
        C(pace.Contains("\"mtbDays\"") && pace.Contains("\"baseIncidentsPerYear\"") && pace.Contains("\"numIncidentsRange\"") && pace.Contains("StorytellerCompProperties_RandomMain"),
            "every storyteller's parts: days between, yearly counts, cycles' counts, the pool");
        C(pace.Contains("IncidentCategoryDefOf.ThreatBig") && pace.Contains("IncidentCategoryDefOf.ThreatSmall") && pace.Contains("StorytellerCompProperties_ThreatsGenerator"),
            "threats told apart by their category, the threats generator a threat");
        C(pace.Contains("LongEventHandler.ExecuteWhenFinished(Apply)") && File.ReadAllText(Path.Combine(src, "ColonyCouncilMod.cs")).Contains("StoryPace.Apply();"),
            "applied at startup and when the settings change, from the numbers read once");
        string settings = File.ReadAllText(Path.Combine(src, "CouncilSettings.cs")), catalog = File.ReadAllText(Path.Combine(src, "UI", "SettingsCatalog.cs"));
        C(settings.Contains("public float eventDensity = 1.35f;") && settings.Contains("public float threatDensity = 1f;")
          && settings.Contains("Scribe_Values.Look(ref eventDensity, \"eventDensity\", StoryPaceMath.EventsDefault);")
          && catalog.Contains("Slider(\"eventDensity\"") && catalog.Contains("Slider(\"threatDensity\""), "two settings on the pace page, saved");
        string keyed = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        C(new[] { "CC_Settings_EventDensity", "CC_Settings_EventDensity_Tip", "CC_SetNote_EventDensity", "CC_Settings_ThreatDensity", "CC_Settings_ThreatDensity_Tip", "CC_SetNote_ThreatDensity" }
            .All(k => keyed.Contains("<" + k + ">")), "their words");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
