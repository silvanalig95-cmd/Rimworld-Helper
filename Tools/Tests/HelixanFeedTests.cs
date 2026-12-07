using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Helixans going to corpses to feed (Integrations/HelixanFeed*.cs; the player, 5 December 2026: "I'd like to make sure
/// the game does that by itself", their pick: only corpses the colony doesn't need): which corpses, the guard round one,
/// how a stay ends, the colony's ways that eat people; the names in the player's own Alpha Genes; the hook, the job, the
/// setting and its words, the Almanac.
/// </summary>
public static class HelixanFeedTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "helixans feeding at corpses: " + what);
        }
        string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { root }.Concat(parts).ToArray()));

        // ================= Which corpses (flesh, humanlike, ours, guest, close, fresh, colony eats people) =================

        C(HelixanFeedMath.MayFeedOn(true, true, false, false, false, true, false), "a raider's or stranger's body, fresh too, where the colony doesn't eat people");
        C(HelixanFeedMath.MayFeedOn(true, false, false, false, false, false, false), "a wild animal's carcass once it rots");
        C(!HelixanFeedMath.MayFeedOn(true, false, false, false, false, true, false), "never a fresh carcass, still good for the butcher");
        C(!HelixanFeedMath.MayFeedOn(true, true, false, false, false, true, true), "never a fresh body where the colony eats people");
        C(HelixanFeedMath.MayFeedOn(true, true, false, false, false, false, true), "a rotting body even there");
        C(!HelixanFeedMath.MayFeedOn(true, true, true, false, false, false, false), "never one of the colony's own people, however rotten");
        C(!HelixanFeedMath.MayFeedOn(true, true, false, true, false, false, false), "never a guest");
        C(!HelixanFeedMath.MayFeedOn(true, true, false, false, true, false, false) && !HelixanFeedMath.MayFeedOn(true, false, false, false, true, false, false),
            "never someone's kin or partner, nor a bonded animal");
        C(!HelixanFeedMath.MayFeedOn(false, false, false, false, false, false, false), "never a machine's wreck");
        C(HelixanFeedMath.EatsPeople(new[] { "Corpses_DontCare", "Cannibalism_Preferred" }) && HelixanFeedMath.EatsPeople(new[] { "Cannibalism_Acceptable" })
          && !HelixanFeedMath.EatsPeople(new[] { "Cannibalism_Abhorrent", "Cannibalism_Horrible", "Cannibalism_Disapproved" }) && !HelixanFeedMath.EatsPeople(null),
            "the colony eats people by its ways: acceptable, preferred or required");

        // ================= The guard round a corpse, and how a stay ends =================

        C(HelixanFeedMath.Near(6, -6) && HelixanFeedMath.Near(0, 5) && !HelixanFeedMath.Near(7, 0) && !HelixanFeedMath.Near(-2, 7),
            "a needed corpse within six cells (the gas's five from beside it) keeps them from one");
        C(HelixanFeedMath.Stop(0.97f, 0.3f, 600) == HelixanFeedEnd.Fed, "fed, they stop");
        C(HelixanFeedMath.Stop(0.5f, 0.3f, 600) == HelixanFeedEnd.Go && HelixanFeedMath.Stop(0.31f, 0.3f, 1000) == HelixanFeedEnd.Go, "feeding, they stay");
        C(HelixanFeedMath.Stop(0.3f, 0.3f, HelixanFeedMath.CheckAfterTicks) == HelixanFeedEnd.NotFed
          && HelixanFeedMath.Stop(0.28f, 0.3f, HelixanFeedMath.CheckAfterTicks + 10) == HelixanFeedEnd.NotFed,
            "their food no higher after a while: the corpse isn't feeding them (they eat as usual for a day, never stand there starving)");
        C(HelixanFeedMath.Stop(0.8f, 0.3f, HelixanFeedMath.MostTicks) == HelixanFeedEnd.TooLong, "two hours at most at a time");

        // ================= The names in the player's own Alpha Genes =================

        string genes = Read("docs", "player-mods", "genes.tsv");
        C(Regex.IsMatch(genes, @"^AG_CorpseFeeding\tsarg\.alphagenes\tyes\t", RegexOptions.Multiline) && HelixanFeedMath.GeneName == "AG_CorpseFeeding",
            "Alpha Genes' corpse feeding gene is in the player's list");
        string mods = Read("docs", "player-mods", "mods.tsv");
        C(Regex.IsMatch(mods, @"^sarg\.alphagenes\t[^\n]*\tyes", RegexOptions.Multiline), "and Alpha Genes is enabled");
        C(HelixanFeedMath.HediffName == "AG_Helixien", "the gene's whole-body hediff, whose comp does the feeding, by name");

        // ================= The hook, the job, the setting =================

        string code = Read("Source", "ColonyCouncil", "Integrations", "HelixanFeed.cs");
        C(code.Contains("[HarmonyPatch(typeof(JobGiver_GetFood), \"TryGiveJob\")]") && code.Contains("Patch_PetHuntsHungry.Wants(__instance, pawn)"),
            "the game's own food search: only when it would look for food");
        C(code.Contains("pawn.Faction != Faction.OfPlayer") && code.Contains("p.Drafted") && code.Contains("p.InMentalState") && code.Contains("p.IsPrisoner"),
            "only the colony's own, never drafted, breaking or a prisoner");
        C(code.Contains("c.Position.InAllowedArea(p)") && code.Contains("home[c.Position]") && code.Contains("Fits(t, true))") && code.Contains("Fits(t, false))"),
            "inside their allowed area, outside the home area first");
        C(code.Contains("DesignationOn(c, DesignationDefOf.Strip) != null) return false;"), "never a body marked to strip: its gear would rot with it");
        C(code.Contains("!Guarded(c, all, eatsPeople)") && code.Contains("dead.IsQuestLodger()") && code.Contains("Family.AnyTie(dead, o => !o.Dead && o.Faction == Faction.OfPlayer)"),
            "the guard, the guests and those close to the colony in the game's own terms (a child, brother or sister too)");
        C(code.Contains("QuietWondersFx.Show(map, \"QW_Vapor\"") && code.Contains("FleckMaker.ThrowSmoke"), "the gas seen: Quiet Wonders' vapour, else the game's smoke");
        string job = Read("Defs", "Misc", "Rimfolk_HelixanFeed.xml");
        C(job.Contains("<defName>Rimfolk_HelixanFeed</defName>") && job.Contains("<driverClass>ColonyCouncil.JobDriver_HelixanFeed</driverClass>")
          && job.Contains("<reportString>feeding beside TargetA.</reportString>"), "the job, its line in the inspect pane");
        var row = SettingsCatalog.Find("helixanFeed");
        C(row != null && row.needs == "deepHooks", "the setting, with the deeper game hooks");
        string settings = Read("Source", "ColonyCouncil", "CouncilSettings.cs");
        C(settings.Contains("public bool helixanFeed = true;") && settings.Contains("Scribe_Values.Look(ref helixanFeed, \"helixanFeed\", true);"), "on by default, kept");
        string keys = Read("Languages", "English", "Keyed", "Rimfolk_AlphaGenes.xml");
        C(keys.Contains("<CC_Settings_HelixanFeed>") && keys.Contains("<CC_Settings_HelixanFeed_Tip>") && keys.Contains("<CC_SetNote_HelixanFeed>")
          && !keys.Contains("—") && !Regex.IsMatch(keys, @"HelixanFeed[^<]*>[^<]*!"), "its words, plain");
        string almanac = Read("Defs", "AlmanacArticleDefs", "Almanac_Mods_C_PeopleMagic.xml");
        C(almanac.Contains("<heading>Helixans and corpses</heading>"), "the Almanac's Alpha Genes page says so");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
