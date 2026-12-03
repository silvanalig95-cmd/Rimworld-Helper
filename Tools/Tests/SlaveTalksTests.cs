using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Talks that win a slave over (Slaves/SlaveTalks*.cs; the player, 3 December 2026: "there should also be some option
/// where I can convince the slave to become just a free pawn in my colony"): the measure's step and how long the talks
/// take, their ends, the words for how they stand, the eased suppression and the likelier rebellion; Ideology only on
/// every def and hook; the saved shape; the texts (one sentence a spoken line, no em dash, no exclamation mark, nothing
/// of one age); the code's paths (the game's own suppression, release and emancipation; the slave tab, the card, the
/// answers' log; the Almanac and the preview).
/// </summary>
public static class SlaveTalksTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "slave talks: " + what);
        }
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Strip(string s) => Regex.Replace(s, @"//[^\n]*", "");

        // ================= The measure =================

        var fair = new SlaveTalkInput { social = 8, mood = 0.5f, days = 10f, hasHome = true, noise = 0.5f };
        int fairTalks = SlaveTalksMath.TalksToEnd(fair, out var fairEnd);
        C(fairEnd == SlaveTalkEnd.Won && fairTalks >= 10 && fairTalks <= 14,
            $"a fair warden (Social 8), a slave in a middling mood, no ties: won over in ten to fourteen talks, about two weeks ({fairTalks})");
        var skilled = fair;
        skilled.social = 16;
        int skilledTalks = SlaveTalksMath.TalksToEnd(skilled, out var skilledEnd);
        C(skilledEnd == SlaveTalkEnd.Won && skilledTalks < fairTalks && skilledTalks >= SlaveTalksMath.MinTalks, $"a skilled warden is quicker, never in fewer than {SlaveTalksMath.MinTalks} talks ({skilledTalks})");
        var poor = fair;
        poor.social = 2;
        int poorTalks = SlaveTalksMath.TalksToEnd(poor, out var poorEnd);
        C(poorEnd == SlaveTalkEnd.Won && poorTalks > fairTalks, $"a warden poor at talking is slower ({poorTalks})");
        var hostile = fair;
        hostile.hostile = true;
        hostile.goodwill = -80;
        int hostileTalks = SlaveTalksMath.TalksToEnd(hostile, out var hostileEnd);
        C(hostileTalks >= 2 * fairTalks, $"a slave of a people at war with the colony takes at least twice as long ({hostileTalks})");
        var hostileKin = hostile;
        hostileKin.kin = 1;
        SlaveTalksMath.TalksToEnd(hostileKin, out var hostileKinEnd);
        C(hostileKinEnd == SlaveTalkEnd.Failed, "and with kin among them, the talks fail");
        var low = fair;
        low.mood = 0.25f;
        int lowTalks = SlaveTalksMath.TalksToEnd(low, out _);
        C(lowTalks > fairTalks, $"a slave in a low mood is slower ({lowTalks})");
        var none = fair;
        none.hasHome = false;
        int noneTalks = SlaveTalksMath.TalksToEnd(none, out var noneEnd);
        C(noneEnd == SlaveTalkEnd.Won && noneTalks < fairTalks, $"with no people to go back to, quicker ({noneTalks})");
        var fresh = fair;
        fresh.days = 1f;
        C(SlaveTalksMath.Step(fresh) < SlaveTalksMath.Step(fair), "a slave taken only lately holds out");
        var settled = fair;
        settled.days = 120f;
        C(SlaveTalksMath.Step(settled) > SlaveTalksMath.Step(fair) && SlaveTalksMath.TimePart(120f) == SlaveTalksMath.SettledPart, "time with the colony helps, up to two months");
        var liked = fair;
        liked.opinionOfWarden = 60f;
        liked.opinionOfColony = 40f;
        C(SlaveTalksMath.Step(liked) > SlaveTalksMath.Step(fair), "liking the warden and the colony's people helps");
        var friendly = fair;
        friendly.goodwill = 80;
        C(SlaveTalksMath.Step(friendly) > SlaveTalksMath.Step(fair) && SlaveTalksMath.HomePart(true, -80, false, 0) < 0f, "their people's goodwill counts either way");
        var worst = new SlaveTalkInput { social = 3, mood = 0.1f, opinionOfWarden = -70f, opinionOfColony = -50f, days = 1f, hasHome = true, goodwill = -90, hostile = true, kin = 3, traits = -0.05f, noise = 0f };
        int worstTalks = SlaveTalksMath.TalksToEnd(worst, out var worstEnd);
        C(worstEnd == SlaveTalkEnd.Failed && worstTalks <= 8, $"everything against them: the talks fail soon ({worstTalks})");
        C(SlaveTalksMath.Step(worst) >= SlaveTalksMath.StepMin && SlaveTalksMath.Step(new SlaveTalkInput { social = 20, mood = 1f, opinionOfWarden = 100f, opinionOfColony = 100f, days = 200f, traits = 1f, noise = 1f })
            <= SlaveTalksMath.StepMax, "one talk moves the measure within its bounds");
        var hi = fair;
        hi.noise = 1f;
        var lo = fair;
        lo.noise = 0f;
        C(Math.Abs(SlaveTalksMath.Step(hi) - SlaveTalksMath.Step(lo) - SlaveTalksMath.Spread) < 0.0001f && SlaveTalksMath.Spread <= 0.06f,
            "the day's chance spreads a talk a little, never more than the fair warden's whole step");
        C(Math.Abs(SlaveTalksMath.SkillFactor(0) - 0.4f) < 0.001f && Math.Abs(SlaveTalksMath.SkillFactor(8) - 1.04f) < 0.001f && Math.Abs(SlaveTalksMath.SkillFactor(20) - 2f) < 0.001f && SlaveTalksMath.SkillFactor(40) == SlaveTalksMath.SkillFactor(20),
            "the warden's Social: 0.4 at none, about 1 at 8, 2 at 20");
        C(SlaveTalksMath.KinOf(9) == SlaveTalksMath.KinMost * SlaveTalksMath.KinPart && SlaveTalksMath.KinOf(-1) == 0f, "kin counted up to three");
        C(SlaveTalksMath.TraitPart("Kind", 0) > 0f && SlaveTalksMath.TraitPart("Abrasive", 0) < 0f && SlaveTalksMath.TraitPart("Nerves", 2) < SlaveTalksMath.TraitPart("Nerves", 1)
          && SlaveTalksMath.TraitPart("Nerves", -1) > 0f && SlaveTalksMath.TraitPart("Psychopath", 0) == 0f, "traits: the kind and the greedy listen, the abrasive and the steady hold out");
        C(SlaveTalksMath.Traits(new[] { ("Kind", 0), ("Greedy", 0), ("Nerves", -1), ("Kind", 0) }) == SlaveTalksMath.TraitsMost
          && SlaveTalksMath.Traits(new[] { ("Abrasive", 0), ("Nerves", 2), ("Nerves", 2) }) == -SlaveTalksMath.TraitsMost && SlaveTalksMath.Traits(null) == 0f, "the traits together held to their most");

        // ================= The ends =================

        C(SlaveTalksMath.Outcome(1.2f, SlaveTalksMath.MinTalks - 1) == SlaveTalkEnd.None && SlaveTalksMath.Outcome(-1f, SlaveTalksMath.MinTalks - 1) == SlaveTalkEnd.None,
            "no end before the fifth talk, however it goes");
        C(SlaveTalksMath.Outcome(SlaveTalksMath.WonAt, SlaveTalksMath.MinTalks) == SlaveTalkEnd.Won && SlaveTalksMath.Outcome(SlaveTalksMath.FailAt, SlaveTalksMath.MinTalks) == SlaveTalkEnd.Failed
          && SlaveTalksMath.Outcome(0.5f, 10) == SlaveTalkEnd.None, "won over at 1, lost at -0.6, else the talks go on");
        C(SlaveTalksMath.Outcome(SlaveTalksMath.StallWon, SlaveTalksMath.MaxTalks) == SlaveTalkEnd.Won && SlaveTalksMath.Outcome(SlaveTalksMath.StallWon - 0.01f, SlaveTalksMath.MaxTalks) == SlaveTalkEnd.Failed
          && SlaveTalksMath.MaxTalks <= 30, "after the most talks they end either way: won when far enough, else failed");
        C(SlaveTalksMath.After(1.15f, 0.25f) == SlaveTalksMath.Ceiling && SlaveTalksMath.After(-0.95f, -0.2f) == SlaveTalksMath.Floor, "the measure is held between its bounds");
        C(SlaveTalksMath.Faded(0.5f, 3f) == 0.5f && Math.Abs(SlaveTalksMath.Faded(0.5f, 8f) - (0.5f - 5f * SlaveTalksMath.FadePerDay)) < 0.0001f && SlaveTalksMath.Faded(0.1f, 30f) == 0f
          && SlaveTalksMath.Faded(-0.4f, 30f) == 0f && SlaveTalksMath.Faded(-0.4f, 2f) == -0.4f, "a pause of more than three days fades the talks towards nothing, never past it");
        C(SlaveTalksMath.Tone(0.1f) == SlaveTalkTone.Good && SlaveTalksMath.Tone(0.02f) == SlaveTalkTone.Mixed && SlaveTalksMath.Tone(-0.01f) == SlaveTalkTone.Bad, "how a talk went by its step");

        // ================= How they stand, in words =================

        C(SlaveTalksMath.State(0.9f, 3, 1) == SlaveTalkState.AsksToStay && SlaveTalksMath.State(-0.9f, 3, 2) == SlaveTalkState.AsksToGoHome && SlaveTalksMath.State(0f, 0, 0) == SlaveTalkState.NotBegun
          && SlaveTalksMath.State(-0.3f, 4, 0) == SlaveTalkState.GoingBadly && SlaveTalksMath.State(0.1f, 4, 0) == SlaveTalkState.Unsure && SlaveTalksMath.State(0.3f, 4, 0) == SlaveTalkState.Listening
          && SlaveTalksMath.State(0.7f, 4, 0) == SlaveTalkState.ComingRound, "the state: an ask first, then none yet, then the measure's band");
        C(SlaveTalksMath.StateSign(SlaveTalkState.GoingBadly) == -1 && SlaveTalksMath.StateSign(SlaveTalkState.AsksToGoHome) == -1 && SlaveTalksMath.StateSign(SlaveTalkState.ComingRound) == 1
          && SlaveTalksMath.StateSign(SlaveTalkState.AsksToStay) == 1 && SlaveTalksMath.StateSign(SlaveTalkState.Listening) == 2 && SlaveTalksMath.StateSign(SlaveTalkState.Unsure) == 0,
            "each state's colour by meaning");
        var master = fair;
        master.social = 20;
        var parts = SlaveTalksMath.Parts(master);
        var mute = fair;
        mute.social = 0;
        C(SlaveTalksMath.Strongest(SlaveTalksMath.Parts(fair), true) == null || SlaveTalksMath.Strongest(SlaveTalksMath.Parts(fair), true) == SlaveTalkPart.Mood,
            "a fair warden's skill isn't named as what helps");
        C(SlaveTalksMath.Strongest(parts, true) == SlaveTalkPart.Skill, "a master of talk is what helps most");
        C(SlaveTalksMath.Strongest(SlaveTalksMath.Parts(hostileKin), false) == SlaveTalkPart.Hostile && SlaveTalksMath.Strongest(SlaveTalksMath.Parts(mute), false) == SlaveTalkPart.Skill,
            "a people at war, and a warden poor at talking, are named as what holds them back");
        var lw = SlaveTalksMath.LastWordAbout(parts, SlaveTalkTone.Good);
        var lb = SlaveTalksMath.LastWordAbout(SlaveTalksMath.Parts(hostileKin), SlaveTalkTone.Bad);
        C(lw.HasValue && lw.Value.helps && lb.HasValue && !lb.Value.helps && lb.Value.part == SlaveTalkPart.Hostile, "the slave's last word: what helps after a good talk, what holds them back after a bad one");

        // ================= When =================

        C(SlaveTalksMath.TalkDue(0, -1, 0, 100) && !SlaveTalksMath.TalkDue(3, 1000, 0, 1000 + SlaveTalksMath.TalkGapTicks - 1) && SlaveTalksMath.TalkDue(3, 1000, 0, 1000 + SlaveTalksMath.TalkGapTicks)
          && !SlaveTalksMath.TalkDue(3, 0, 1, 999999), "a talk about once a day, none while an ask waits");
        C(SlaveTalksMath.TalkGapTicks >= 40000 && SlaveTalksMath.TalkGapTicks <= 60000, "about once a day");
        C(SlaveTalksMath.SuppressGapTicks == 60000 && SlaveTalksMath.SuppressDue(true, 0, 60000) && !SlaveTalksMath.SuppressDue(true, 0, 59999) && !SlaveTalksMath.SuppressDue(false, 0, 999999),
            "suppression as the game has it: low enough, and a day since the last");
        C(SlaveTalksMath.AskLapsed(1, 0, false, SlaveTalksMath.AskLapseTicks) && !SlaveTalksMath.AskLapsed(1, 0, true, 999999) && !SlaveTalksMath.AskLapsed(0, 0, false, 999999),
            "an ask whose card is gone lapses after a day; one still waiting never");
        C(SlaveTalksMath.TalkTicks(100) == SlaveTalksMath.TalkTicksMin && SlaveTalksMath.TalkTicks(99999) == SlaveTalksMath.TalkTicksMax && SlaveTalksMath.TalkTicks(1000) == 1000,
            "the talk lasts as long as its lines, within its bounds");

        // ================= Suppression eased, rebellion likelier =================

        C(SlaveTalksMath.EaseStage(SlaveTalkState.Listening) == 1 && SlaveTalksMath.EaseStage(SlaveTalkState.ComingRound) == 2 && SlaveTalksMath.EaseStage(SlaveTalkState.AsksToStay) == 2
          && SlaveTalksMath.EaseStage(SlaveTalkState.Unsure) == 0 && SlaveTalksMath.EaseStage(SlaveTalkState.GoingBadly) == 0 && SlaveTalksMath.EaseStage(SlaveTalkState.AsksToGoHome) == 0,
            "suppression eased only while the talks go well");
        C(SlaveTalksMath.EaseListening < SlaveTalksMath.EaseComingRound && SlaveTalksMath.EaseComingRound <= 0.05f,
            "a little: never more than the game's slowest fall (5% a day), against 20% a day above 30% suppression");
        C(SlaveTalksMath.RebellionMtb(45f, true) == 30f && SlaveTalksMath.RebellionMtb(45f, false) == 45f && SlaveTalksMath.RebellionMtb(-1f, true) == -1f,
            "kept after asking: a rebellion half as likely again; the game's \"won't rebel\" stays");
        C(SlaveTalksMath.KeptRebellionFactor > 1f && SlaveTalksMath.KeptRebellionFactor < 1.7f, "below the game's own smallest rebellion factor (a room at the map's edge, 1.7)");

        // ================= Defs: Ideology only =================

        var defsDoc = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_SlaveTalks.xml"));
        var thoughts = XDocument.Load(Path.Combine(root, "Defs", "ThoughtDefs", "Rimfolk_Thoughts_SlaveTalks.xml"));
        var defs = defsDoc.Root!.Elements().Concat(thoughts.Root!.Elements()).ToList();
        C(defs.Count == 11 && defs.All(d => (string)d.Attribute("MayRequire") == "Ludeon.RimWorld.Ideology"), $"every def needs Ideology ({defs.Count})");
        var mode = defsDoc.Root.Element("SlaveInteractionModeDef")!;
        int order = int.Parse(mode.Element("listOrder")!.Value);
        C(mode.Element("defName")!.Value == "Rimfolk_WinOver" && order > 10 && order < 20, "the slave tab's own option, between the game's suppress (10) and imprison (20)");
        C(!Regex.IsMatch(mode.Element("description")!.Value, "!|—"), "its description: no exclamation mark, no em dash");
        var giver = defsDoc.Root.Element("WorkGiverDef")!;
        C(giver.Element("workType")!.Value == "Warden" && giver.Element("giverClass")!.Value == "ColonyCouncil.WorkGiver_WinOverSlave"
          && Math.Abs(int.Parse(giver.Element("priorityInType")!.Value) - 65) <= 2 && giver.Element("requiredCapacities")!.Elements().Any(e => e.Value == "Talking"),
            "a warden's work, beside the game's own suppressing, for a warden who can talk");
        var hediff = defsDoc.Root.Element("HediffDef")!;
        var offsets = hediff.Descendants("SlaveSuppressionFallRate").Select(e => float.Parse(e.Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();
        C(offsets.Count == 2 && Math.Abs(offsets[0] + SlaveTalksMath.EaseListening) < 0.0001f && Math.Abs(offsets[1] + SlaveTalksMath.EaseComingRound) < 0.0001f
          && hediff.Element("isBad")!.Value == "false", "the easing's stages on the game's own fall rate, as the math says");
        C(EventCardMath.Kinds.ContainsKey("Rimfolk_SlaveTalksLetter") && AnswerMath.Known("slaves"), "the card has its kind, its answers their source in the log");
        var kept = thoughts.Root.Elements().Single(e => e.Element("defName")!.Value == "Rimfolk_Thought_SlaveKept");
        var denied = thoughts.Root.Elements().Single(e => e.Element("defName")!.Value == "Rimfolk_Thought_SlaveHomeDenied");
        float Mood(XElement t) => float.Parse(t.Descendants("baseMoodEffect").First().Value, System.Globalization.CultureInfo.InvariantCulture);
        C(Mood(kept) <= -8f && Mood(kept) >= -12f && Mood(denied) < 0f && Mood(denied) >= Mood(kept), "kept or refused: a bad mood, kept after asking to stay the worst, within the game's own sizes");
        foreach (var t in thoughts.Root.Elements())
            C(!Regex.IsMatch(t.ToString(), "!|—") && !t.Descendants("label").Any(l => Regex.IsMatch(l.Value, @"[\[\]{}]")), $"{t.Element("defName")!.Value}: plain words");

        string all = string.Join("\n", Directory.GetFiles(Path.Combine(src, "Slaves"), "*.cs").Select(File.ReadAllText));
        string talks = Code("Slaves/SlaveTalks.cs"), jobs = Code("Slaves/SlaveTalksJobs.cs"), letter = Code("Slaves/SlaveTalksLetter.cs"), patches = Code("Slaves/SlaveTalksPatches.cs");
        var defOf = Regex.Match(talks, @"\[DefOf\]\s*public static class SlaveTalksDefOf\s*\{(.*?)static SlaveTalksDefOf", RegexOptions.Singleline).Groups[1].Value;
        var fields = Regex.Matches(defOf, @"((?:\[[^\]]*\]\s*)*)public static (\w+) (\w+);");
        C(fields.Count == 10 && fields.Cast<Match>().All(m => m.Groups[1].Value.Contains("[MayRequireIdeology]")), $"every DefOf field marked as Ideology's ({fields.Count})");
        foreach (Match m in fields)
            C(defs.Any(d => d.Element("defName")?.Value == m.Groups[3].Value), $"{m.Groups[3].Value} is defined");
        C(talks.Contains("public static bool On => ModsConfig.IdeologyActive && SlaveTalksDefOf.Rimfolk_WinOver != null;"), "on only with Ideology and its option loaded");
        C(Regex.Matches(patches, @"\[HarmonyPatch\(").Count == 4 && Regex.Matches(patches, @"!RimfolkPatches\.On").Count == 4 && Regex.Matches(patches, @"ModsConfig\.IdeologyActive").Count == 4,
            "every hook: with the deeper hooks on and Ideology only");
        C(patches.Contains("[HarmonyPatch(typeof(ITab_Pawn_Visitor), \"DoSlaveTab\")]") && patches.Contains("public static void Postfix(Listing_Standard listing)"),
            "the slave tab's line under its options");
        C(patches.Contains("[HarmonyPatch(typeof(SlaveRebellionUtility), \"InitiateSlaveRebellionMtbDaysHelper\")]") && patches.Contains("SlaveTalksMath.RebellionMtb(__result, SlaveTalks.KeptAfterAsking(pawn))")
          && patches.Contains("__result <= 0f"), "the rebellion's mean time: only when the game has one, by the factor");

        // ================= The code's paths =================

        string giverCode = Regex.Match(jobs, @"class WorkGiver_WinOverSlave.*?\n    }\n", RegexOptions.Singleline).Value;
        C(giverCode.Contains("ShouldTakeCareOfSlave(pawn, t, forced)") && giverCode.Contains("SlaveTalks.InTalks(slave)") && giverCode.Contains("SlaveTalks.Free(slave)")
          && giverCode.Contains("MapFacts.DangerOf(pawn.Map) != StoryDanger.None") && giverCode.Contains("pawn.IsSlave"),
            "the work: the game's own warden checks, the slave set to be won over and free to talk, no danger, never a slave warden");
        C(talks.Contains("slave.Awake() && !slave.InBed() && !slave.InMentalState && slave.GetLord() == null"), "never a slave asleep, in bed, in a break or at a gathering");
        string driver = Regex.Match(jobs, @"class JobDriver_SlaveTalk.*?\n    }\n", RegexOptions.Singleline).Value;
        C(driver.Contains("this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None);") && driver.Contains("FailOnMentalState(TargetIndex.A)")
          && driver.Contains("FailOnNotAwake(TargetIndex.A)"), "the talk ends at danger, a break or sleep");
        C(driver.Contains("SlaveTalks.Begin(pawn, x, out step, out after, out var e)") && driver.Contains("SlaveTalks.Talked(pawn, x, step, after, (SlaveTalkEnd)end)")
          && driver.Contains("SlaveTalks.Suppress(pawn, x)") && Regex.Matches(driver, @"Scribe_Values\.Look").Count == 6,
            "the talk worked out as it begins, applied as it ends, kept over a save; suppression when due");
        C(talks.Contains("OutsiderTalk.Play(warden, slave, lines)") && !Regex.IsMatch(Strip(talks), @"Speech\.Say\([^;]*,\s*(warden|slave)\s*\)"),
            "the talk's lines said in turn, each only while the two are together");
        C(talks.Contains("warden.interactions.TryInteractWith(slave, def)") && talks.Contains("SlaveRebellionUtility.IncrementInteractionSuppression(warden, slave)")
          && talks.Contains("slave.mindState.lastSlaveSuppressedTick = Now;"), "suppression by the game's own interaction and sum, marked as the game marks it");
        C(talks.Contains("DilemmaEffect_Emancipate.FreeIntoColony(slave)") && talks.Contains("DilemmaEffect_Emancipate.GoHome(slave)"),
            "let stay: a free colonist of the colony; let go: the game's own release, leaving on foot");
        C(Regex.Matches(talks, @"BackToSuppress\(slave\);").Count == 2 && talks.Contains("SlaveInteractionModeDefOf.Suppress"), "kept or refused: suppression back as before");
        C(talks.Contains("if (could) CouncilGameComponent.GiveThought(slave, SlaveTalksDefOf.Rimfolk_Thought_SlaveHomeDenied)"),
            "a refusal hurts only when going home was possible");
        C(letter.Contains("go.Disable(why)") && letter.Contains("\"CC_DlmV_NoHome\"") && letter.Contains("\"CC_DlmV_HomeHostile\""),
            "going home greyed out with why: no people, or theirs at war with the colony");
        C(Regex.Matches(letter, @"this, ""slaves"", home, x").Count == 4 && letter.Contains("yield return Option_Postpone;"), "each answer written in the answers' log; it can be put off");
        C(letter.Contains("facts.Person(slave);") && letter.Contains("facts.Person(warden);") && letter.Contains("facts.faction ??= home;") && letter.Contains("facts.status = SlaveTalks.StateWord(state);"),
            "the card: the slave's and the warden's faces, their people's emblem, how it ended as a pill");
        string window = Code("UI/EventCards/EventCardWindow.cs");
        C(window.Contains("UiKit.Pill(x + kw + 6f, y + (UiKit.ChipHeight - UiKit.PillHeight) / 2f, m.status, m.statusColour, m.statusIcon, m.statusTip"), "the card draws the pill beside its kind");
        C(!Regex.IsMatch(all, @"\bRand\.(Value|Range|Chance)\b[^;\n]*measure"), "the measure is never rolled at random outright");
        C(!Regex.IsMatch(Strip(all), @"r\.measure\b[^;\n]*\.ToString\(|measure\.ToStringPercent|\{measure"), "the measure is never shown");

        // ================= The save =================

        var record = Regex.Match(talks, @"class SlaveTalkRecord.*?public void ExposeData\(\)\s*\{(.*?)\n        \}", RegexOptions.Singleline).Groups[1].Value;
        foreach (var f in new[] { "slave", "warden", "measure", "talks", "first", "last", "asked", "askedTick", "help", "hold" })
            C(Regex.IsMatch(record, @"Look\(ref " + f + @", """ + f + @""""), $"a record keeps {f}");
        C(talks.Contains("if (Scribe.mode == LoadSaveMode.Saving) Prune();") && talks.Contains("Scribe_Collections.Look(ref records, \"records\", LookMode.Deep);")
          && talks.Contains("records.RemoveAll(r => r?.slave == null || r.slave.Dead || r.slave.Discarded || !r.slave.IsSlaveOfColony);"),
            "the records pruned when saved: only the colony's slaves, the newest at most");
        C(SlaveTalksMath.MaxRecords == 40, "forty records at most");
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        C(estimate.Contains("\"Slaves/SlaveTalks.cs:records\": (\"cap\", (const(\"Slaves/SlaveTalksMath.cs\", \"MaxRecords\", 40)"), "the save estimate has its model");
        string hediffCode = Regex.Match(jobs, @"class Hediff_SlaveTalks.*", RegexOptions.Singleline).Value;
        C(hediffCode.Contains("Find.TickManager.TicksGame > until || !SlaveTalks.InTalks(pawn)") && hediffCode.Contains("Scribe_Values.Look(ref until, \"until\", -1);"),
            "the easing goes when the talks pause for long or end, and keeps when it goes over a save");

        // ================= The words =================

        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_SlaveTalks.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        foreach (var kv in keyed)
        {
            C(!kv.Value.Contains('—') && !kv.Value.Contains('!'), $"{kv.Key}: no em dash, no exclamation mark");
            C(!Regex.IsMatch(kv.Value, @"\b(sword|spear|gun|rifle|castle|lord|knight|computer|robot|steel bars|chains)\b", RegexOptions.IgnoreCase), $"{kv.Key}: nothing of one age");
        }
        var said = keyed.Where(kv => kv.Key.StartsWith("CC_SlvT_Say_") || kv.Key.StartsWith("CC_SlvT_Line_")).ToList();
        C(said.Count >= 50, $"the lines said over heads ({said.Count})");
        foreach (var kv in said)
        {
            string body = kv.Value.Trim();
            C(OneSentence(body), $"{kv.Key}: '{body}' is one sentence");
            C(body.Length <= 90, $"{kv.Key}: '{body}' is 90 characters at most");
            C(!body.StartsWith("\"") && !body.EndsWith("\""), $"{kv.Key}: no quotes around it");
        }
        bool Has(string stem) => keyed.ContainsKey(stem + "_1");
        foreach (var slot in new[] { "OpenFirst", "Open", "AskStay", "AskHome", "AskLeave" })
            C(Has("CC_SlvT_Say_" + slot), $"the talk's {slot} has lines");
        foreach (var tone in Enum.GetNames(typeof(SlaveTalkTone)))
            foreach (var slot in new[] { "Answer", "Reply", "Last" })
                C(Has("CC_SlvT_Say_" + slot + "_" + tone), $"the talk's {slot} after a {tone} talk has lines");
        // What can help (never kin or a war) and what can hold back (never having no people), each with a line and words.
        var helps = new[] { SlaveTalkPart.Skill, SlaveTalkPart.Mood, SlaveTalkPart.Warden, SlaveTalkPart.Colony, SlaveTalkPart.Time, SlaveTalkPart.NoHome, SlaveTalkPart.Goodwill, SlaveTalkPart.Traits };
        var holds = new[] { SlaveTalkPart.Skill, SlaveTalkPart.Mood, SlaveTalkPart.Warden, SlaveTalkPart.Colony, SlaveTalkPart.Time, SlaveTalkPart.Kin, SlaveTalkPart.Hostile, SlaveTalkPart.Goodwill, SlaveTalkPart.Traits };
        foreach (var p in helps) C(Has("CC_SlvT_Say_Help_" + p) && keyed.ContainsKey("CC_SlvT_Help_" + p), $"what helps, {p}: a line and its words");
        foreach (var p in holds) C(Has("CC_SlvT_Say_Hold_" + p) && keyed.ContainsKey("CC_SlvT_Hold_" + p), $"what holds back, {p}: a line and its words");
        C(SlaveTalksMath.KinOf(3) <= 0f && SlaveTalksMath.HostilePart < 0f && SlaveTalksMath.NoHomePart > 0f, "kin and a war only hold back, no people only helps");
        foreach (SlaveTalkState s in Enum.GetValues(typeof(SlaveTalkState)))
            C(keyed.TryGetValue(SlaveTalksMath.StateKey(s), out var w) && w.Length > 0 && w.Length <= 20 && !Regex.IsMatch(w, @"\d"), $"the state {s} has a short word, no number");
        foreach (Match m in Regex.Matches(all, @"""(CC_SlvT_[A-Za-z_]*[A-Za-z])"""))
            C(keyed.ContainsKey(m.Groups[1].Value), $"{m.Groups[1].Value}, used in the code, has its words");
        foreach (var k in new[] { "CC_DlmV_NoHome", "CC_DlmV_HomeHostile" })
            C(Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Any(f => File.ReadAllText(f).Contains("<" + k + ">")), $"{k}, borrowed, exists");

        // ================= The Almanac and the preview =================

        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_DLC.xml"));
        var page = Regex.Match(almanac, @"<defName>Council_Alm_7_11_SlaveryInPractice</defName>.*?</ColonyCouncil\.AlmanacArticleDef>", RegexOptions.Singleline).Value;
        C(page.Contains("<heading>Winning a slave over (Rimfolk)</heading>") && page.Contains("\"win over\""), "the Almanac's slavery page has its section");
        var words = Regex.Matches(Regex.Match(page, "<keywords>(.*?)</keywords>", RegexOptions.Singleline).Groups[1].Value, "<li>(.*?)</li>").Select(m => m.Groups[1].Value).ToList();
        C(words.SequenceEqual(new[] { "slave", "slavery", "suppression", "rebellion", "slave collar", "warden" }), "its keywords as they were");
        C(File.Exists(Path.Combine(root, "docs", "slave-talks-preview.png")) && File.Exists(Path.Combine(root, "Tools", "slave_talks_preview.py")), "the preview and its script");
        return n;
    }

    /// <summary>One sentence: no full stop, question or exclamation mark before its end (an initial's dot early on aside).</summary>
    private static bool OneSentence(string s)
    {
        for (int i = 12; i < s.Length - 1; i++)
            if (s[i] == '.' || s[i] == '!' || s[i] == '?')
                return false;
        return true;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
