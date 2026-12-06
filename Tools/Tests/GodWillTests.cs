using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// How much a god wants to involve itself (the player, 2 December 2026: "it should not just be completely random, otherwise
/// it's not as convincing"; Gods/GodWillMath.cs, docs/review-gods-pace.md): an indifferent god nobody believes in is rare; a
/// fitting stir, believers and a strong temper each raise it, glad and angry alike; the random base stays above nothing; and
/// every one of the gods' own doings goes through it (the colonists' own acts toward the gods keep their own pace).
/// </summary>
public static class GodWillTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the gods' will: " + what);
        }

        bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;

        // ================= The rule =================

        float none = GodWillMath.Will(0f, 0f, 0f);
        C(Near(none, GodWillMath.Base) && GodWillMath.Base > 0f && GodWillMath.Base <= 0.25f,
            "an indifferent god nobody on the map believes in, with nothing calling it, keeps only a small share of its chance, never none");
        C(GodWillMath.Most > 1f && GodWillMath.Most <= 1.6f && GodWillMath.Will(1f, 1f, 1f) <= GodWillMath.Most + 0.001f,
            "every reason at once raises a god a little past its old chance, never without end");
        float stir = GodWillMath.Will(1f, 0f, 0f), held = GodWillMath.Will(0f, 1f, 0f), temper = GodWillMath.Will(0f, 0f, 1f);
        C(stir > none && held > none && temper > none, "a fitting stir, believers and a strong temper each raise it alone");
        C(stir >= 0.8f && held >= 0.8f && temper >= 0.8f && stir <= 1.2f && held <= 1.2f && temper <= 1.2f,
            "one reason at its strongest brings a god about as often as before the rule, or a little less (the gods rarer by default)");
        C(GodWillMath.Will(1f, 1f, 0f) > stir && GodWillMath.Will(1f, 1f, 1f) > GodWillMath.Will(1f, 1f, 0f), "two reasons count more than one, three more than two");
        bool rising = true;
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f, b = (i + 1) / 10f;
            rising &= GodWillMath.Will(b, 0.3f, 0.3f) > GodWillMath.Will(a, 0.3f, 0.3f) && GodWillMath.Will(0.3f, b, 0.3f) > GodWillMath.Will(0.3f, a, 0.3f)
                      && GodWillMath.Will(0.3f, 0.3f, b) > GodWillMath.Will(0.3f, 0.3f, a);
        }
        C(rising, "each reason, the stronger it is, the more the god wants to act");
        C(Near(GodWillMath.Will(float.NaN, -1f, 2f), GodWillMath.Will(0f, 0f, 1f)), "a reason out of bounds is read within 0 and 1");

        // ---- Its temper: glad and angry alike ----
        C(GodWillMath.Temper(0f) == 0f && GodWillMath.Temper(GodsMath.NoticedFrom - 1f) < 0.05f && GodWillMath.Temper(-GodsMath.NoticedFrom + 1f) < 0.05f,
            "an indifferent god (a standing near nothing) has no temper to act on");
        C(Near(GodWillMath.Temper(80f), GodWillMath.Temper(-80f)) && GodWillMath.Temper(GodsMath.BelovedFrom) == 1f && GodWillMath.Temper(-80f) == 1f,
            "a glad god and an angry one act on their temper alike (to reward, to punish)");
        C(GodWillMath.Temper(GodsMath.PleasedFrom) > 0f && GodWillMath.Temper(GodsMath.DispleasedFrom) > GodWillMath.Temper(GodsMath.PleasedFrom),
            "a pleased god has some temper to act on, a displeased one more");
        C(GodWillMath.Will(0f, 0f, GodWillMath.Temper(70f)) > none && Near(GodWillMath.Will(0f, 0f, GodWillMath.Temper(70f)), GodWillMath.Will(0f, 0f, GodWillMath.Temper(-70f))),
            "a strong temper raises the will the same either way");

        // ---- Interest and belief ----
        C(GodWillMath.Believer(GodWillMath.BelieverFrom - 1f, 0f) == 0f && GodWillMath.Believer(GodWillMath.BelieverFull, 0f) == 1f
          && GodWillMath.Believer(0f, GodWillMath.BelieverFull) == 1f, "one who leans toward it counts a little, one devoted fully, one who dreads it as much");
        C(GodWillMath.BelieverFrom == PawnGodsMath.LeansFrom && GodWillMath.BelieverFull == PawnGodsMath.DevotedFrom,
            "a belief counts from leaning toward the god and fully from devotion, as the colonists' beliefs are worded");
        C(GodWillMath.Interest(0f, 0, 0, 0, false, false) == 0f, "a god nobody on the map knows or minds has no interest in it");
        C(GodWillMath.Interest(1f, 0, 0, 0, false, false) > 0f && GodWillMath.Interest(3f, 0, 0, 0, false, false) > GodWillMath.Interest(1f, 0, 0, 0, false, false),
            "the more of the map's people hold it, the more it is minded");
        C(GodWillMath.Interest(0f, 1, 0, 0, false, false) > 0f && GodWillMath.Interest(0f, 0, 2, 0, false, false) > GodWillMath.Interest(0f, 0, 1, 0, false, false)
          && GodWillMath.Interest(0f, 0, 0, 1, false, false) > 0f && GodWillMath.Interest(0f, 0, 0, 0, true, false) > 0f && GodWillMath.Interest(0f, 0, 0, 0, false, true) > 0f,
            "a place of its own, offerings and prayers lately, the colony knowing it and its faith holding it each count");
        C(GodWillMath.Interest(50f, 5, 9, 9, true, true) <= 1f && GodWillMath.Interest(-3f, -1, -1, -1, false, false) == 0f, "interest stays within 0 and 1");
        C(GodWillMath.Will(0f, GodWillMath.Interest(0f, 0, 0, 0, true, false), 0f) < 0.4f,
            "a god the colony has only heard of, nobody here holding it, comes seldom");

        // ---- The world's call ----
        C(GodWillMath.Call(0f, 0, 0, 0, false) == 0f, "nothing on the map calling a god is no call");
        C(GodWillMath.Call(0.5f, 0, 0, 0, false) == 0.5f && GodWillMath.Call(1f, 0, 0, 0, false) == 1f, "its stir is its call as strongly as it holds");
        C(GodWillMath.Call(0f, 1, 0, 0, false) > GodWillMath.Call(0f, 0, 1, 0, false) && GodWillMath.Call(0f, 0, 1, 0, false) > 0f,
            "a deed in its own domain calls it, one in its second domain less");
        C(GodWillMath.Call(0f, 0, 0, 1, false) > 0f && GodWillMath.Call(0f, 0, 0, 2, false) > GodWillMath.Call(0f, 0, 0, 1, false) && GodWillMath.Call(0f, 0, 0, 0, true) > 0f,
            "what the colony did that moved it, and a quarrel it is in, call it");
        C(GodWillMath.Call(0.9f, 9, 9, 9, true) <= 1f, "the call stays within 0 and 1");

        // ---- Using it ----
        C(Near(GodWillMath.Chance(0.1f, GodWillMath.Base), 0.1f * GodWillMath.Base) && GodWillMath.Chance(0.9f, GodWillMath.Most) <= 1f
          && GodWillMath.Chance(float.NaN, 1f) == 0f && Near(GodWillMath.Chance(0.3f, float.NaN), 0.3f), "a chance times the will, kept within 0 and 1");
        C(GodWillMath.Weight(2f, 1.5f) == 3f && GodWillMath.Weight(-1f, 1f) == 0f, "a god's weight in a pick times its will");
        C(GodWillMath.Lean(0f, 0f) == 1f && GodWillMath.Lean(GodWillMath.BelieverFull, 0f) == 1f + GodWillMath.LeanMost && GodWillMath.Lean(0f, GodWillMath.BelieverFull) > 1f,
            "whom a god's doing is about leans to those who hold it or dread it, never leaving anyone out");

        // ---- What it does to the gods' own pace (the pure rules) ----
        C(GodsOnMapMath.Due(100, 99999, 99999, 99999, true, true, 0.02f, 0.5f) != ComingKind.None
          && GodsOnMapMath.Due(100, 99999, 99999, 99999, true, true, 0.02f, 0.5f, GodWillMath.Base) == ComingKind.None
          && GodsOnMapMath.Due(100, 99999, 99999, 99999, true, true, 0.04f, 0.5f, GodWillMath.Most) != ComingKind.None,
            "a god sets out for the colony as often as the god who most wants to come wants to");
        C(GodsOnMapMath.RisingDue(200, 99999, 99999, true, 0.003f) && !GodsOnMapMath.RisingDue(200, 99999, 99999, true, 0.003f, 0f, GodWillMath.Base),
            "a god with no body rises as much as it wants to");
        C(GodsOnMapMath.Returns(GodsOnMapMath.MoonFace.Full, 999, GodPaceMath.Trigger.Strong, 0.01f)
          && !GodsOnMapMath.Returns(GodsOnMapMath.MoonFace.Full, 999, GodPaceMath.Trigger.Strong, GodsOnMapMath.ReturnTonight(GodsOnMapMath.MoonFace.Full, 999, GodPaceMath.Trigger.Strong) * 0.5f, GodWillMath.Base),
            "the moon returns a deed as much as she wants to");
        C(GodsOnMapMath.GuestInHerSeason(999, true, 0.02f) && !GodsOnMapMath.GuestInHerSeason(999, true, 0.02f, GodWillMath.Base), "the Guest comes in her season as much as it wants to");
        float rare = 0f, wanted = 0f;
        for (int d = 0; d < 400; d++)
        {
            rare += GodWillMath.Chance(OwnHappeningsMath.DayChance(OwnHappening.HushWord, 12f + d % 60, GodPaceMath.Trigger.Ordinary, 0f), GodWillMath.Base);
            wanted += GodWillMath.Chance(OwnHappeningsMath.DayChance(OwnHappening.HushWord, 12f + d % 60, GodPaceMath.Trigger.Ordinary, 0f), GodWillMath.Will(1f, 0.6f, 0.5f));
        }
        C(rare * 4f < wanted, "one of a god's own happenings comes several times as often where it is called, held and has a temper as where it is none of these");

        // ================= Every one of the gods' own doings goes through it =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));

        // ---- The one call, and how it is read ----
        var will = Code("Gods/GodWill.cs");
        C(will.Contains("public static float Chance(God g, Map map, float chance) => g == null ? chance : GodWillMath.Chance(chance, Of(g, map));"),
            "one call puts a god's will on any chance, and leaves what is no one god's as it is");
        C(will.Contains("GodNear.Situation(g, home)") && will.Contains("book.deeds") && will.Contains("book.acts") && will.Contains("\"quarrel\""),
            "the call is read from its stirs, deeds in its domain, what the colony did that moved it and a quarrel it is in");
        C(will.Contains("PawnGods.Of(p, false)?.Of(g.id)") && will.Contains("worship.offerings") && will.Contains("worship.prayers") && will.Contains("Shrines.Of(home, g)")
          && will.Contains("Gods.Known(g)") && will.Contains("Gods.ColonyGods(home).Contains(g)"),
            "interest is read from the map's believers and those who dread it, its places, offerings and prayers lately, the book and the faith");
        C(will.Contains("GodWillMath.Temper(Gods.FavourValue(g, home))"), "its temper is read from its standing with the colony");
        C(will.Contains("GenDate.TicksPerHour) return c.will;"), "worked out at most once an hour for each god at each home");
        C(!will.Contains(".Translate(") && !will.Contains("Tell.") && !will.Contains("Speech.") && !will.Contains("Messages."),
            "the gods are unseen: nothing of a god's will is ever shown or told (the dev tools write the log only)");
        var near = Code("Gods/GodNear.cs");
        C(near.Contains("case GodStir.Fire:") && File.ReadAllText(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_GodsOnMap_Shapes.xml")).Contains("<li>DeepMine</li><li>Heat</li><li>Fire</li>"),
            "fire loose on the land stirs the god of the fire under the mountain");

        // ---- The gods' own happenings: the two gates and each one's own chance ----
        var own = Code("Gods/OnMap/OwnHappenings.cs");
        // The will now takes the happening, so it is scaled by what the happening is in its god's intention (Gods/GodIntentions.cs).
        C(own.Contains("return Rand.Chance(GodWill.Of(g, map, h) * OwnHappeningsMath.CheckChance("), "a drawn happening of a god's comes as much as its god wants to (OwnHappenings.Due)");
        C(Code("Gods/OnMap/OwnSeven.cs").Contains("if (Due(b, h, g, map, t, now, 24f)) return true;"), "a called one goes through the same gate (OwnHappenings.Calls)");
        C(Code("Gods/OnMap/Between/Between.cs").Contains("return Rand.Chance(GodWill.Chance(g, map, OwnHappeningsMath.FollowChance(")
          && Code("Gods/OnMap/Between/Between.cs").Contains("* GodTouch.Turn(g, map), h));"),
            "one between the colony's people that follows something comes as much as its god wants to (OwnBetween.Follows)");

        // Every kind between the colony's people goes through one of the two gates.
        var betweenDir = Path.Combine(src, "Gods", "OnMap", "Between");
        var kinds = new List<string>();
        var ungated = new List<string>();
        foreach (var f in Directory.GetFiles(betweenDir, "*.cs"))
        {
            var parts = Regex.Split(File.ReadAllText(f), @"\n    (?:public |internal )?(?:sealed )?class (\w+) : BetweenKind");
            for (int i = 1; i + 1 < parts.Length; i += 2)
            {
                kinds.Add(parts[i]);
                if (!parts[i + 1].Contains("Calls(") && !parts[i + 1].Contains("Follows(")) ungated.Add(parts[i]);
            }
        }
        C(kinds.Count >= 48 && ungated.Count == 0, "every happening between the colony's people goes through a gate the will is on" + (ungated.Count > 0 ? " (not: " + string.Join(", ", ungated) + ")" : ""));

        // On the land: each drawn one (with a pace of its own) through the gate; each with a chance of its own wrapped; the rest follow another of the gods'.
        var gods = Directory.GetFiles(Path.Combine(src, "Gods"), "*.cs", SearchOption.AllDirectories).Where(f => !f.EndsWith("Math.cs")).Select(File.ReadAllText).ToList();
        var gated = new List<string>();
        foreach (var h in OwnHappeningsMath.All)
        {
            if (kinds.Contains(h.ToString()) || OwnHappeningsMath.PaceOf(h).mean <= 0f) continue;
            var line = new Regex(@"^.*OwnHappening\." + h + @"\b.*$", RegexOptions.Multiline);
            if (!gods.Any(t => line.Matches(t).Cast<Match>().Any(m => m.Value.Contains("Due(") || m.Value.Contains("Calls(")))) gated.Add(h.ToString());
        }
        C(gated.Count == 0, "every drawn happening of a god's on the land goes through the gate" + (gated.Count > 0 ? " (not: " + string.Join(", ", gated) + ")" : ""));

        var ownChance = new (string h, string file, string line)[]
        {
            ("SmoulderName", "Gods/OnMap/OwnSmoulder.cs", "GodWill.Roll(g, map, OwnHappeningsMath.NameChance("),
            ("PipWontStop", "Gods/OnMap/OwnPip.cs", "GodWill.Roll(g, map, OwnHappeningsMath.FlickChance("),
            ("PipTurret", "Gods/OnMap/OwnPip.cs", "GodWill.Roll(It, map, OwnHappeningsMath.TurretChance, OwnHappening.PipTurret)"),
            ("CirrusAurora", "Gods/OnMap/OwnCirrus.cs", "GodWill.Roll(g, map, OwnHappeningsMath.AuroraChance, OwnHappening.CirrusAurora)"),
            ("EnnuBowl", "Gods/OnMap/OwnEnnu.cs", "GodWill.Roll(g, map, GodPaceMath.PerCheck(OwnHappeningsMath.BowlChance(why), 3f), OwnHappening.EnnuBowl)"),
            ("BellwetherLast", "Gods/OnMap/OwnBellwether.cs", "GodWill.Roll(g, map, OwnHappeningsMath.LastChance, OwnHappening.BellwetherLast)"),
            ("UndertowEar", "Gods/OnMap/OwnUndertow.cs", "GodWill.Roll(g, map, OwnHappeningsMath.EarChance, OwnHappening.UndertowEar)"),
            ("RevelBinge", "Gods/OnMap/OwnRevel.cs", "GodWill.Roll(g, map, OwnHappeningsMath.BingeSeenChance, OwnHappening.RevelBinge)"),
            ("BellwetherNewborn", "Gods/OnMap/OwnRound3.cs", "GodWill.Chance(g, map, OwnHappeningsMath.NewbornChance("),
            ("MurmurSong", "Gods/OnMap/OwnMurmur.cs", "GodWill.Roll(g, map, OwnHappeningsMath.SongAnswered("),
            ("RevelLongNight", "Gods/OnMap/OwnRevel.cs", "GodWill.Roll(g, map, 0.6f, OwnHappening.RevelLongNight)"),
            ("DucatPurse", "Gods/OnMap/OwnDucat.cs", "GodWill.Roll(g, map, 0.35f, OwnHappening.DucatPurse)")
        };
        // Each passes its happening to the will, so the will is scaled by what it is in its god's intention (Gods/GodIntentions.cs).
        foreach (var (h, file, line) in ownChance) C(Code(file).Contains(line) && Code(file).Contains(", OwnHappening." + h + ")"), h + " comes at its own chance as much as its god wants to");

        // The ones with no chance of their own follow another of the gods' doings (which took the will) or are earned by a deed.
        var follows = new HashSet<string>
        {
            "HollinWalk", "HollinOldTree", "SmoulderHeat", "SmoulderStretch", "BellwetherRoad", "BellwetherHorn", "MorelThreads", "MorelBreath", "EnnuTest", "EnnuTales",
            "EnnuKindest", "PipSulk", "CirrusStar", "CirrusFall", "UndertowShun", "HeliosLookBack", "HeliosFruit", "SeleneMorning", "DucatTrail"
        };
        var own0 = new HashSet<string>(ownChance.Select(x => x.h));
        var loose = OwnHappeningsMath.All.Where(h => !kinds.Contains(h.ToString()) && OwnHappeningsMath.PaceOf(h).mean <= 0f && !own0.Contains(h.ToString()) && !follows.Contains(h.ToString()))
            .Select(h => h.ToString()).ToList();
        C(loose.Count == 0, "every other happening of a god's follows another of the gods' doings or a deed it was earned by (a new one is wired or listed here)"
                            + (loose.Count > 0 ? " (not: " + string.Join(", ", loose) + ")" : ""));

        // ---- The comings, the rising, the weather, the moon, the deep, the keeper of the dead, the dreams, the debts ----
        var book = Code("Gods/OnMap/GodsOnMapBook.cs");
        // A coming is its god's act, heralded by its omens: the will is asked as for one (GodBeat.Herald, Gods/GodIntentions.cs).
        C(book.Contains("float will = GodWill.Most(") && book.Contains("GodBeat.Herald, GodIntentionsMath.ComingFits);") && book.Contains("Rand.Value, Rand.Value, will);"),
            "a god sets out for the colony as often as the one who most wants to");
        C(book.Contains("GodWill.Weight(g, home, 0.25f + GodNear.Of(g, home), GodBeat.Herald, GodIntentionsMath.ComingFits)")
          && book.Contains("GodNear.Of(riser, home), GodWill.Of(riser, home, GodBeat.Herald, GodIntentionsMath.ComingFits))"),
            "the god that rises is picked by its will and rises as much as it wants to");
        C(book.Contains("GodStranger.CanCome(at), Rand.Value, GodWill.Of(ennu, at, GodBeat.Herald, GodIntentionsMath.ComingFits))"), "the Guest in her season, as much as it wants to");
        C(Code("Gods/OnMap/GodStranger.cs").Contains("GodWill.Weight(g, home, GodsOnMapMath.StrangerWeight(") && Code("Gods/OnMap/SacredAnimal.cs").Contains("GodWill.Weight(g, home, GodsOnMapMath.AnimalWeight(")
          && Code("Gods/OnMap/GodStranger.cs").Contains("GodBeat.Herald, GodIntentionsMath.ComingFits));") && Code("Gods/OnMap/SacredAnimal.cs").Contains("GodBeat.Herald, GodIntentionsMath.ComingFits));"),
            "which god comes as the stranger or the sacred animal, picked by its will");
        C(Code("Gods/OnMap/SacredAnimal.cs").Contains("RandomElementByWeightWithFallback(p => GodWill.Lean(s.God, p))"),
            "the small sacred beast follows one who holds or dreads its god the likelier");
        C(Code("Gods/OnMap/GodWeather.cs").Contains("GodWill.Roll(god, map, GodsOnMapMath.VoiceChance("), "a god answers in the weather as much as it wants to");
        C(Code("Gods/OnMap/GodReturn.cs").Contains("t, Rand.Value, GodWill.Of(moon, map, GodBeat.Act, GodIntentionsMath.ReturnFits))"), "the moon returns a deed as much as she wants to");
        C(Code("Gods/OnMap/GodOmensOwn.cs").Contains("GodWill.Roll(god, map, GodsOnMapMath.DeepNow("), "the rock rumbles over the deep as much as the sleeper wants to");
        C(Code("Gods/OnMap/MogsWays.cs").Contains("GodWill.Roll(god, map, MogMath.KeptChance("), "the keeper of the dead keeps a new grave as much as she wants to");
        C(Code("Gods/Worship/GodDreams.cs").Contains("GodWill.Roll(g, p.MapHeld, share, GodBeat.Sign, GodIntentionsMath.DreamFits)"), "a god speaks in a dream as much as it wants to");
        var debts = Code("Gods/Among/DucatDebts.cs");
        C(debts.Contains("GodWill.Roll(OwnDucat.God, home, GodsAmongMath.PaidChance, GodBeat.Act, GodIntent.Reward)")
          && debts.Contains("GodWill.Roll(OwnDucat.God, home, GodsAmongMath.LapsedChance, GodBeat.Act, GodIntent.Punish)"),
            "the god of silver answers a debt paid or let lapse as much as he wants to");

        // ---- The gods in the world ----
        var world = Code("Gods/World/GodWorld.cs");
        C(world.Contains("GodNearMath.WorldFactor(GodNear.Of(g, map ?? Homes.Seat)) * GodWill.Of(g, map ?? Homes.Seat, beat, fits);")
          && world.Contains("=> Factor(g, map, beat, fits) * StoryDirection.Factor(StoryWaysMath.Gods);"),
            "a god's own doing in the world (its kindness, its anger, its gifts, a rival's undoing, the void's ear) comes as much as it wants to; the way to play still leans it");
        var health = Code("Gods/World/GodHealth.cs");
        // Each is an act in its god's intention (Gods/GodIntentions.cs): its anger punishes, its kindness and gifts reward, a rival's undoing and a quarrel oppose.
        C(health.Contains("GodWorldMath.DayChance(days, GodWorld.Factor(g, map, GodBeat.Act, GodIntent.Punish))") && health.Contains("GodWorldMath.DayChance(days, GodWorld.Lean(g, map, GodBeat.Act, GodIntent.Reward))")
          && health.Contains("GodWorldMath.BlessingChance(Gods.Favour(g, map)) * GodWorld.Lean(g, map, GodBeat.Act, GodIntent.Reward)"),
            "its anger and its kindness at a home take that scale");
        C(Code("Gods/World/GodWorldGifts.cs").Contains("GodWorldMath.DayChance(days, GodWorld.Lean(g, map, GodBeat.Act, GodIntent.Reward))")
          && Code("Gods/World/GodWorldGifts.cs").Contains("GodWorld.Factor(r, gift.pawn.Map, GodBeat.Act, GodIntent.Oppose)")
          && Code("Gods/World/GodVoid.cs").Contains("GodWorld.Factor(g, map, GodBeat.Act, GodIntentionsMath.VoidFits)"), "its gifts, a rival's undoing and the void's ear take it too");
        var drama = Code("Gods/World/GodDrama.cs");
        C(drama.Contains("GodWorld.Lean() * GodWill.Most(sides, home, GodBeat.Act, GodIntent.Oppose)") && drama.Contains("GodWorld.Lean() * GodWill.Most(near, home, GodBeat.Act, GodIntent.Oppose)")
          && drama.Contains("OrderByDescending(g => GodWill.Of(g, home, GodBeat.Act, GodIntent.Oppose) * Rand.Value)")
          && drama.Contains("OrderByDescending(x => GodWill.Of(x, home, GodBeat.Act, GodIntent.Oppose) * Rand.Value)"),
            "a quarrel between gods and one hunted at the gate come as much as the gods in them want to, the most willing likelier first");

        // ---- The colonists' own acts keep their own pace ----
        C(!Code("Gods/Worship/Prayers.cs").Contains("GodWill") && !Code("Gods/Worship/Offerings.cs").Contains("GodWill") && !Code("Gods/Worship/Festivals.cs").Contains("GodWill")
          && !Code("Gods/Worship/Vows.cs").Contains("GodWill") && !Code("Gods/Saints/SaintsPlaces.cs").Contains("GodWill") && !Code("Gods/OnMap/GodMarks.cs").Contains("GodWill"),
            "prayers, offerings, festivals, vows, the saints' places and the marks visited are the colony's doing, at their own pace");

        // ---- The estimator and the notes ----
        C(File.Exists(Path.Combine(root, "Tools", "Balance", "gods_pace.py")) && File.Exists(Path.Combine(root, "docs", "review-gods-pace.md")),
            "the estimator and the notes with the table before and after");
        return n;
    }
}
