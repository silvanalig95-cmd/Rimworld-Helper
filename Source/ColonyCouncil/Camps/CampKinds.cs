using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Words a camp's texts can use beyond its own: {IDEO}, the faith of the people camped (with Ideology), and
    /// {SITUATION}, the world event that put them on the road (a famine, a plague) when one is running that the camp
    /// kind lists. And the tags its lines can ask for: [ideology] and [sameFaith] (they share the colony's faith),
    /// [ws:hunger], [ws:sickness]... (a world event of that kind is running), and the season.
    /// </summary>
    public static class CampWords
    {
        /// <summary>The faith of a people, by name (with Ideology), or "".</summary>
        public static string Ideo(Faction f)
        {
            if (!ModsConfig.IdeologyActive || f == null) return "";
            try
            {
                return f.ideos?.PrimaryIdeo?.name ?? "";
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp ideo", e);
                return "";
            }
        }

        /// <summary>A people shares the colony's own faith.</summary>
        public static bool SameFaith(Faction f)
        {
            if (!ModsConfig.IdeologyActive || f == null) return false;
            try
            {
                var theirs = f.ideos?.PrimaryIdeo;
                return theirs != null && theirs == Faction.OfPlayer?.ideos?.PrimaryIdeo;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>A people's faith holds one of these memes (MemeDef names). Never without Ideology.</summary>
        public static bool HasMeme(Faction f, List<string> memes)
        {
            if (!ModsConfig.IdeologyActive || f == null || memes.NullOrEmpty()) return false;
            try
            {
                var ideo = f.ideos?.PrimaryIdeo;
                return ideo?.memes != null && ideo.memes.Any(m => m != null && memes.Contains(m.defName));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp memes", e);
                return false;
            }
        }

        /// <summary>The memes of a people's faith, as tags (meme:NaturePrimacy, meme:Guilty...), and otherFaith when it isn't the colony's.</summary>
        private static void AddFaithTags(HashSet<string> tags, Faction f)
        {
            if (!ModsConfig.IdeologyActive || f == null) return;
            try
            {
                var ideo = f.ideos?.PrimaryIdeo;
                if (ideo == null) return;
                if (ideo.memes != null)
                    foreach (var m in ideo.memes)
                        if (m != null) tags.Add("meme:" + m.defName);
                if (ideo != Faction.OfPlayer?.ideos?.PrimaryIdeo) tags.Add("otherFaith");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp faith tags", e);
            }
        }

        /// <summary>The running world event that brings this kind of camp (the first listed kind that runs), or null.</summary>
        public static WorldSituation Situation(CampKindDef kind)
        {
            if (kind == null || kind.situationKinds.NullOrEmpty()) return null;
            var inst = WorldSituations.Instance;
            if (inst == null) return null;
            return inst.Running.FirstOrDefault(s => s.def != null && (kind.situationKinds.Contains(s.def.kind) || kind.situationKinds.Contains(s.def.defName)));
        }

        /// <summary>The name the texts use for a world event: "the gray cough", or the event itself.</summary>
        public static string SituationName(WorldSituation s) => s == null ? "" : !s.ctx.name.NullOrEmpty() ? s.ctx.name : s.def.label;

        /// <summary>{IDEO} and {SITUATION} filled in (before the usual placeholders), each looked up only when the text has it.</summary>
        public static string Fill(string s, CampKindDef kind, Faction f)
        {
            if (s.NullOrEmpty()) return s;
            if (s.Contains("{IDEO}")) s = Texts.Fill(s, ("IDEO", Ideo(f)));
            if (s.Contains("{SITUATION}")) s = Texts.Fill(s, ("SITUATION", SituationName(Situation(kind))));
            return s;
        }

        /// <summary>The camp's own tags: faith, the world event behind it, their people's age (their:tribal..., their:lowtech or their:hightech), the season.</summary>
        public static void AddTags(HashSet<string> tags, CampKindDef kind, Faction f, Map map)
        {
            if (tags == null) return;
            if (!Ideo(f).NullOrEmpty()) tags.Add("ideology");
            if (SameFaith(f)) tags.Add("sameFaith");
            AddFaithTags(tags, f);
            // What their people remember: their:grateful, their:grudge, their:friend ({FRIEND})...
            Interplay.AddMemoryTags(tags, f);
            KinMemory.AddTags(tags, f, null);
            var s = Situation(kind);
            if (s?.def?.kind != null) tags.Add("ws:" + s.def.kind);
            // Their own age (their:tribal...), so a kind of every age speaks as its people are (the scholars).
            if (f != null)
            {
                tags.Add("their:" + Ages.Tag(Ages.Of(f)));
                tags.Add(Peoples.TechOf(f) <= TechLevel.Medieval ? "their:lowtech" : "their:hightech");
                // One of Rimfolk's peoples, by what it lives by: their:traders, their:healers, their:herders (Peoples/).
                Peoples.AddTags(f, tags);
            }
            // The sky and the water (CampWinter.cs): snow falling, a blizzard, water frozen over somewhere on the land.
            if (map != null)
            {
                if (CampLand.SnowNow(map)) tags.Add("snow");
                if (CampLand.Blizzard(map)) tags.Add("blizzard");
                if (CampLand.IceOn(map)) tags.Add("ice");
            }
            if (map != null && !tags.Contains("spring") && !tags.Contains("summer") && !tags.Contains("fall") && !tags.Contains("winter"))
            {
                switch (GenLocalDate.Season(map))
                {
                    case Season.Spring: tags.Add("spring"); break;
                    case Season.Summer:
                    case Season.PermanentSummer: tags.Add("summer"); break;
                    case Season.Fall: tags.Add("fall"); break;
                    case Season.Winter:
                    case Season.PermanentWinter: tags.Add("winter"); break;
                }
            }
        }
    }

    public partial class Camp
    {
        /// <summary>How many times surveyors have shown the colony a seam (once is enough).</summary>
        public int surveys;

        /// <summary>
        /// A help line of the camp's own kind (its helpTexts tagged with the help: [heal], [show], [wood]...), or the general
        /// one from the translations; every good turn is told through here, so a kind's own words are the ones shown
        /// (Tools/Tests/CampWordsSaidTests.cs). {X} is whoever helped, {A} the colonist it was for, {COUNT} and {THING} what;
        /// <paramref name="where"/> is a tag for where it was done (a blessing at the colony's "fields" or its "gate").
        /// </summary>
        private string HelpText(string help, Pawn x = null, Pawn a = null, int count = 0, string thing = null, string where = null)
        {
            var lines = kind?.helpTexts?.Where(l => HasTag(l, help)).ToList();
            if (!lines.NullOrEmpty())
            {
                var tags = new HashSet<string> { help };
                if (!where.NullOrEmpty()) tags.Add(where);
                Flavor.AddEraTags(tags);
                CampWords.AddTags(tags, kind, faction, map);
                string line = Flavor.Pick(lines, tags) ?? Flavor.PickText(lines);
                if (!line.NullOrEmpty()) return Format(line, x, a, count, thing);
            }
            return Text("CC_Camp_Help_" + help, x, a, count, thing);
        }

        private static bool HasTag(string line, string tag)
        {
            Flavor.Strip(line, out var t);
            return t != null && t.Any(x => x.Split('|').Any(a => a.Trim() == tag));
        }

        /// <summary>
        /// Their blessing given at the colony at dusk (the errand that took them there is over): the colony's people feel
        /// it, and the colony hears how it went, at its fields or its gate.
        /// </summary>
        private void Blessed()
        {
            // apart: a blessing said over the colony itself, at its fields or its gate, not to anyone face to face.
            var colonists = IncidentWorker_Happening.Colonists(map);
            if (colonists.Count == 0) return;
            var elder = errandPeople.FirstOrDefault(p => p != null && !p.Dead) ?? Speaker;
            var blessed = DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Camp_Blessing");
            foreach (var c in colonists.Where(c => !(c.story?.traits?.HasTrait(TraitDefOf.Psychopath) ?? false)))
                CouncilGameComponent.GiveThought(c, blessed);
            Tell(Text("CC_Camp_HelpTitle"), HelpText("blessing", elder, IncidentWorker_Happening.OneToName(map), 0, null, errandTo), LetterDefOf.PositiveEvent, false);
        }

        /// <summary>The good turns of the newer kinds of camp. False if none came about today.</summary>
        private bool MoreHelp(string h)
        {
            var colonists = IncidentWorker_Happening.Colonists(map);
            var here = Here.Where(p => !p.Downed && !p.DevelopmentalStage.Juvenile()).ToList();
            if (here.Count == 0 || colonists.Count == 0) return false;
            switch (h)
            {
                case "heal":
                {
                    // A colonist with an everyday ailment who has come by the camp is seen to, by the best healer of
                    // those beside them (Together); failing that, herbs gathered at dawn and carried over for the
                    // colony's stores (CampCarry.cs).
                    int Medicine(Pawn p) => p.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
                    var patient = colonists.Where(p => HappeningWorker_Setting.Ailment(p) != null && here.Any(h => Together.Can(h, p))).RandomElementWithFallback();
                    if (patient == null) return StartHerbs("herbs");
                    var healer = here.Where(h => Together.Can(h, patient)).OrderByDescending(Medicine).First();
                    var ail = HappeningWorker_Setting.Ailment(patient);
                    string what = ail.LabelBase;
                    ail.Severity = Mathf.Max(0.01f, ail.Severity * 0.4f);
                    Warm(patient, 2);
                    CouncilGameComponent.GiveThought(patient, DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Camp_Healed"), healer);
                    Tell(Text("CC_Camp_HelpTitle"), HelpText("heal", healer, patient, 0, what), LetterDefOf.PositiveEvent, false);
                    return true;
                }
                case "show":
                {
                    // An evening performance at their fire: everyone at home who can come, comes.
                    int hour = GenLocalDate.HourOfDay(map);
                    if (hour < 16 || hour > 21) return false;
                    // The colony's own doing (PlayOut/Stage.cs): offered only on an evening the colony's week has room for.
                    if (PlayOuts.On && !Stage.Room(map, Find.TickManager.TicksGame)) return false;
                    var star = here.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Artistic)?.Level ?? 0).First();
                    var show = DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Camp_Show");
                    if (PlayOuts.On)
                    {
                        // The colony walks over to their fire for it: a gathering at the camp (answers on the map), and
                        // the evening is remembered by those who came. With nobody free tonight, nobody has it.
                        var effects = new List<DilemmaEffect>
                        {
                            new DilemmaEffect_Gathering
                            {
                                music = true, organizer = PlayWho.None, spots = new List<PlaySpot> { PlaySpot.Camp, PlaySpot.Stranger, PlaySpot.Outdoors },
                                label = "CC_Together_CampShowLabel".Translate().Resolve(), hours = new IntRange(hour, 23), waitHours = 2f,
                                duration = new FloatRange(1.5f, 2.5f)
                            }
                        };
                        if (show != null) effects.Add(new DilemmaEffect_Thought { thought = show, target = DilemmaTarget.Colony });
                        PlayOuts.Run(effects, new DilemmaContext { map = map, stranger = star, why = Label }, "camp show");
                    }
                    else
                    {
                        foreach (var c in colonists.Where(c => !c.Downed && !c.InMentalState))
                        {
                            c.needs?.joy?.GainJoy(0.2f, JoyKindDefOf.Social);
                            CouncilGameComponent.GiveThought(c, show);
                        }
                        Arrivals.Say(star, Bubble(star));
                    }
                    Tell(Text("CC_Camp_HelpTitle"), HelpText("show", star, IncidentWorker_Happening.OneToName(map)), LetterDefOf.PositiveEvent, false);
                    return true;
                }
                case "blessing":
                {
                    // Their eldest and a few more walk to the colony at dusk (to its fields, else its gate) and bless it
                    // there, an errand (CampRequests.cs); it is felt and told when they're done (Blessed).
                    if (ErrandSet) return false;
                    var elder = ErrandPeople("elder", 1).FirstOrDefault();
                    if (elder == null) return false;
                    var words = kind?.momentLines?.Where(l => HasTag(l, "blessing")).Select(l => Flavor.Strip(l)).Where(l => !l.NullOrEmpty()).ToList();
                    var errand = new DilemmaEffect_CampComes
                    {
                        to = ErrandCell("fields", null, elder).IsValid ? "fields" : "gate", who = "elder", count = 4, doing = "blessing",
                        hours = new FloatRange(1f, 1.5f), when = new IntRange(17, 20), lines = words
                    };
                    return StartErrand(errand, null);
                }
                case "song":
                {
                    // Minstrels: an evening's music at their fire. With answers playing out, the colony walks over to
                    // listen (a gathering at the camp) and those who came remember it; otherwise it carries to everyone awake.
                    int hour = GenLocalDate.HourOfDay(map);
                    if (hour < 17 || hour > 22) return false;
                    // The colony's own doing (PlayOut/Stage.cs): offered only on an evening the colony's week has room for.
                    if (PlayOuts.On && !Stage.Room(map, Find.TickManager.TicksGame)) return false;
                    var player = here.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Artistic)?.Level ?? 0).First();
                    var heard = DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Camp_SongHeard");
                    if (PlayOuts.On)
                    {
                        var effects = new List<DilemmaEffect>
                        {
                            new DilemmaEffect_Gathering
                            {
                                music = true, organizer = PlayWho.None, spots = new List<PlaySpot> { PlaySpot.Camp, PlaySpot.Stranger, PlaySpot.Outdoors },
                                label = "CC_Camp_SongLabel".Translate().Resolve(), hours = new IntRange(hour, 23), waitHours = 2f,
                                duration = new FloatRange(1.5f, 2.5f)
                            }
                        };
                        if (heard != null) effects.Add(new DilemmaEffect_Thought { thought = heard, target = DilemmaTarget.Colony });
                        PlayOuts.Run(effects, new DilemmaContext { map = map, stranger = player, why = Label }, "camp song");
                    }
                    else
                    {
                        foreach (var c in colonists.Where(c => !c.Downed && !c.InMentalState && c.Awake()))
                            CouncilGameComponent.GiveThought(c, heard);
                        Arrivals.Say(player, Bubble(player));
                    }
                    Tell(Text("CC_Camp_HelpTitle"), HelpText("song", player, IncidentWorker_Happening.OneToName(map)), LetterDefOf.PositiveEvent, false);
                    return true;
                }
                case "milk":
                    // Drovers: a beast of their herd that's ready for it milked or shorn, and what it gives carried over
                    // to the camp's edge for the colony (CampCarry.cs).
                    return StartMilk();
                case "goods":
                    // Caravaners: something from their trader's stock, carried over to the camp's edge for the colony's
                    // hospitality (CampCarry.cs).
                    return StartGoods();
                case "tales":
                {
                    // News from the road: a colonist sitting with one of them right now hears it (Together), the one who
                    // has spent the most time at their fire first, and learns a little of how to listen; never a baby crawling
                    // by (the review of casting, second part).
                    var listener = colonists.Where(c => !c.DevelopmentalStage.Baby() && here.Any(h => Together.Can(h, c))).OrderByDescending(c => warmth.TryGetValue(c, out int w) ? w : 0).FirstOrDefault();
                    if (listener == null) return false;
                    var teller = here.Where(h => Together.Can(h, listener)).RandomElement();
                    listener.skills?.Learn(SkillDefOf.Social, 300f);
                    listener.needs?.joy?.GainJoy(0.12f, JoyKindDefOf.Social);
                    Warm(listener, 1);
                    Tell(Text("CC_Camp_HelpTitle"), HelpText("tales", teller, listener), LetterDefOf.PositiveEvent, false);
                    return true;
                }
                case "repair":
                    // A smith mends one of the colony's damaged buildings as a gift (the gate first): the smith walks over
                    // and does the work, and the colony hears of it when it's done (CampLook.cs).
                    return StartRepair();
                case "survey":
                {
                    // Once per camp: their sightings turn up a seam of ore in the colony's own rock.
                    if (surveys > 0 || !StorytellerEvents.TryRockFace(map, 10f, out var cell)) return false;
                    var ore = StorytellerEvents.Ore(false);
                    if (ore == null) return false;
                    var seam = StorytellerEvents.Seam(map, cell, ore, Rand.RangeInclusive(4, 7));
                    if (seam.Count == 0) return false;
                    surveys++;
                    var surveyor = here.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Mining)?.Level ?? 0).First();
                    ColonyCouncil.Tell.Letter(NewsKind.World, Importance.Notable, null, Text("CC_Camp_HelpTitle"), HelpText("survey", surveyor, IncidentWorker_Happening.OneToName(map), 0, ore.label),
                        LetterDefOf.PositiveEvent, new LookTargets(seam[0]), faction);
                    return true;
                }
            }
            // The land kinds' good turns: some of the fishers' catch, a piece of the salvagers' haul (CampKindsLand.cs).
            return LandHelp(h);
        }
    }
}
