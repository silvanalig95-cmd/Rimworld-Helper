using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A small thing that happens between two colonists: a late-night talk, a quarrel over chores, a prank, war
    /// stories, a lesson. Picked from who they are to each other (their tie, or how they feel when there is none)
    /// and their natures. Effects reuse the dilemma effect classes (A and B are the two colonists).
    /// </summary>
    public class SocialEventDef : Def
    {
        public float weight = 1f;
        /// <summary>Needs a tie of this kind between them (A is the mentor for Mentor ties). Null = any pair.</summary>
        public TieKind tie = TieKind.None;
        public float minStrength;
        /// <summary>Without a tie requirement: their opinions of each other must lie in this range (both ways).</summary>
        public int minOpinion = -100;
        public int maxOpinion = 100;
        public DilemmaRole roleA;
        public DilemmaRole roleB;
        public float minMood;
        [MustTranslate] public List<string> texts = new List<string>();
        public List<DilemmaEffect> effects = new List<DilemmaEffect>();
        /// <summary>What it does to their bond.</summary>
        public TieKind changeTie = TieKind.None;
        public float change;
        /// <summary>Short note for the tie's history ({A}, {B}).</summary>
        [MustTranslate] public string note;
        public bool notable;
        /// <summary>Children can take part (without roles, events are for adults by default).</summary>
        public bool children;
        /// <summary>B keeps a secret A confided (not yet out).</summary>
        public bool bKeepsSecretOfA;
        /// <summary>A and B have sworn vengeance on the same faction ({FACTION}).</summary>
        public bool sharedVendetta;
        /// <summary>A has a quirk ({QUIRK}).</summary>
        public bool aHasQuirk;
        /// <summary>A is pursuing a life goal ({GOAL}).</summary>
        public bool aHasGoal;
        /// <summary>
        /// How the event stands between the two, as for moments (see <see cref="MomentTones"/>): "warm" waits until a
        /// spat between them has worn off, "friction" leaves them sore for <see cref="soreHours"/> (and isn't picked
        /// right after a warm moment), "mend" needs a spat they haven't made up for. "neutral" (the default) is neither.
        /// </summary>
        public string tone = "neutral";
        public float soreHours = 18f;
        /// <summary>A (or B) has one of Rimfolk's ailments or illnesses, visible; bSerious: a serious one.</summary>
        public bool aAiling;
        public bool bAiling;
        public bool bSerious;
        /// <summary>Both have the same one of these conditions (HediffDef names or "Prefix*"): a cold going round.</summary>
        public List<string> sharedAilment;
        /// <summary>What A (or B) feels: the heart's FeelingDef keys, at least minFeeling of full strength.</summary>
        public List<string> aFeelings;
        public List<string> bFeelings;
        public float minFeeling = 0.3f;
        /// <summary>A's feeling (aFeelings) is about B: the one A is angry at, grateful to.</summary>
        public bool aFeelingAboutB;
        /// <summary>A (or B) remembers one of these thoughts (names or "Prefix*"), at most memoryDays old.</summary>
        public List<string> aMemories;
        public List<string> bMemories;
        public float memoryDays = 2f;
        /// <summary>B's memory (bMemories) is about A: the fight between them, the one who carried them out of it.</summary>
        public bool bMemoryAboutA;
        /// <summary>
        /// Both at the same work right now, side by side, one of these work types (WorkTypeDef names; empty: any of
        /// <see cref="TogetherFourMath.SideBySideWork"/>). {WORK} names it, and its skill is the event's ({SKILL}, a lesson).
        /// </summary>
        public List<string> sameWork;
        /// <summary>B finished something excellent or better within this many days ({THING}); 0: no need.</summary>
        public float bMadeFineDays;
        /// <summary>B took a hurt of everyday life (the harm service's) within this many days, and has a wound to show; 0: no need.</summary>
        public float bHurtDays;
        /// <summary>A camp (world events) is set up on the map.</summary>
        public bool camp;
        /// <summary>A world event of one of these kinds ("sickness", "hunger") or defNames is running.</summary>
        public List<string> situations;
        /// <summary>
        /// One of the council's seasons (the content update's A25, LifeVariety/CouncilSeasons.cs): speech, handover, promisewell,
        /// promisebadly, rivalbackers, petition or elderword. Its words may say {OFFICE}, {CANDIDATE}, {RIVAL}, {PROMISE}, {WISH}.
        /// </summary>
        public string council;
        /// <summary>
        /// A scene of the fifth content round read from the map (Social/Round5Together.cs): sowing (both at the game's sowing
        /// job), oldhands (both a year or more at the colony), game (both at the same game, {THING}) or childgrief (B, a
        /// child, lost someone lately, {X_nameDef}).
        /// </summary>
        public string scene;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (texts.NullOrEmpty()) yield return "social event has no texts";
            if (!scene.NullOrEmpty() && !Round5TogetherMath.KnownScene(scene)) yield return "unknown scene " + scene;
            if (tone != "neutral" && tone != "warm" && tone != "friction" && tone != "mend") yield return "tone must be warm, friction, mend or neutral";
            if (bMemoryAboutA && bMemories.NullOrEmpty()) yield return "bMemoryAboutA needs bMemories";
            if (sameWork != null)
                foreach (var w in sameWork)
                    if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(w) == null) yield return "sameWork: no work type " + w;
        }
    }

    /// <summary>A social event's context: the work two are at side by side ({WORK}), beside a dilemma's.</summary>
    public partial class SocialEventContext : DilemmaContext
    {
        public WorkTypeDef work;

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            args.Add((work?.gerundLabel ?? work?.labelShort ?? "").Named("WORK"));
            // The council's seasons (LifeVariety/CouncilSeasons.cs).
            args.Add((candidate ?? "").Named("CANDIDATE"));
            args.Add((rival ?? "").Named("RIVAL"));
            args.Add((promise ?? "").Named("PROMISE"));
            args.Add((wishLabel ?? "").Named("WISH"));
        }
    }

    public static class SocialEvents
    {
        /// <summary>Social events still to happen today at each home (worked out each morning, spent through the waking hours).</summary>
        private static readonly Dictionary<int, int> pendingToday = new Dictionary<int, int>();

        /// <summary>
        /// A social event or two most days at each home, more in bigger ones. Worked out once a day, from the people at
        /// each home; each one then happens at some waking hour between two people who are near each other at the time
        /// (<see cref="Hourly"/>), so nobody "talks" across the map or between two colonies.
        /// </summary>
        public static void Daily(CouncilGameComponent comp)
        {
            pendingToday.Clear();
            if (!ColonyCouncilMod.Settings.socialWeb || !ColonyCouncilMod.Settings.socialEvents) return;
            foreach (var map in Homes.All)
            {
                var pawns = Available(map);
                if (pawns.Count < 2) continue;
                float expected = UnityEngine.Mathf.Clamp(pawns.Count / 5f, 0.4f, 2f) * ColonyCouncilMod.Settings.socialEventFrequency;
                pendingToday[Homes.KeyOf(map)] = (int)expected + (Rand.Chance(expected - (int)expected) ? 1 : 0);
            }
        }

        /// <summary>Each waking hour, now and then, at each home: one of its social events today, between two people who are together.</summary>
        public static void Hourly(CouncilGameComponent comp)
        {
            if (pendingToday.Count == 0 || !ColonyCouncilMod.Settings.socialWeb || !ColonyCouncilMod.Settings.socialEvents) return;
            foreach (var map in Homes.All)
            {
                int key = Homes.KeyOf(map);
                if (!pendingToday.TryGetValue(key, out int left) || left <= 0) continue;
                int hour = GenLocalDate.HourOfDay(map);
                if (hour < 7 || hour > 21 || !Rand.Chance(0.3f)) continue;
                if (comp.social.BattleOn(map) || MapFacts.ThreatOn(map)) continue;
                var pawns = Available(map).Where(p => p.Awake()).ToList();
                if (pawns.Count < 2) continue;
                if (TryOne(comp, map, pawns, true)) pendingToday[key] = left - 1;
            }
        }

        /// <summary>
        /// The colony's people at home (MapFacts.PeopleOf: never a raised undead or a ghoul, nor one walking out to set off), up,
        /// in their right mind and not under arms; babies aside. The free colonists were read, and a ghoul had a late-night talk
        /// (the review of casting, second part).
        /// </summary>
        private static List<Pawn> Available(Map map) =>
            MapFacts.PeopleOf(map).Where(p => !p.DevelopmentalStage.Baby() && !p.Downed && !p.InMentalState && !p.Drafted).ToList();

        /// <summary>One social event now; <paramref name="near"/>: only between two who are near each other (see SocialLog.Near).</summary>
        public static bool TryOne(CouncilGameComponent comp, Map map, List<Pawn> pawns, bool near = false)
        {
            foreach (var def in DefDatabase<SocialEventDef>.AllDefsListForReading.InRandomOrder().OrderByDescending(d => d.weight * Rand.Value))
            {
                Pawn a = null, b = null;
                SocialTie tie = null;
                try
                {
                    if (!Cast(def, comp, pawns, near, out a, out b, out tie)) continue;
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("social event " + def.defName, e);
                    continue;
                }
                Fire(def, comp, map, a, b, tie);
                return true;
            }
            return false;
        }

        private static bool Cast(SocialEventDef def, CouncilGameComponent comp, List<Pawn> pawns, bool near, out Pawn a, out Pawn b, out SocialTie chosen)
        {
            a = b = null;
            chosen = null;
            if (def.tie != TieKind.None)
            {
                var tie = comp.social.ties.Where(t => t.kind == def.tie && t.announced && t.strength >= def.minStrength && pawns.Contains(t.a) && pawns.Contains(t.b) && (!near || SocialLog.Near(t.a, t.b)))
                    .InRandomOrder().FirstOrDefault(t => Fits(def, t.a, t.b) || (def.tie != TieKind.Mentor && Fits(def, t.b, t.a)));
                if (tie == null) return false;
                chosen = tie;
                if (Fits(def, tie.a, tie.b)) { a = tie.a; b = tie.b; }
                else { a = tie.b; b = tie.a; }
                return true;
            }
            foreach (var x in pawns.InRandomOrder())
            {
                foreach (var y in pawns.InRandomOrder())
                {
                    if (x == y || x.relations == null || y.relations == null) continue;
                    if (near && !SocialLog.Near(x, y)) continue;
                    int xy = x.relations.OpinionOf(y), yx = y.relations.OpinionOf(x);
                    if (xy < def.minOpinion || yx < def.minOpinion || xy > def.maxOpinion || yx > def.maxOpinion) continue;
                    if (!Fits(def, x, y)) continue;
                    a = x;
                    b = y;
                    return true;
                }
            }
            return false;
        }

        private static bool Fits(SocialEventDef def, Pawn a, Pawn b)
        {
            if (def.roleA != null ? !def.roleA.Allows(a, null) : !def.children && a.DevelopmentalStage.Juvenile()) return false;
            if (def.roleB != null ? !def.roleB.Allows(b, a) : !def.children && b.DevelopmentalStage.Juvenile()) return false;
            if (def.minMood > 0f && ((a.needs?.mood?.CurLevelPercentage ?? 0f) < def.minMood || (b.needs?.mood?.CurLevelPercentage ?? 0f) < def.minMood)) return false;
            var comp = CouncilGameComponent.Instance;
            if (def.bKeepsSecretOfA && !(comp.secrets.Of(a) is Secret s && !s.revealed && s.knowers.Contains(b))) return false;
            if (def.sharedVendetta && SharedVendetta(comp, a, b) == null) return false;
            if (def.aHasQuirk && !comp.quirks.Of(a).Any()) return false;
            if (def.aHasGoal && comp.aspirations.Active(a) == null) return false;
            if (!FitsLife(def, a, b)) return false;
            return MomentTones.Allows(def.tone, a, b);
        }

        /// <summary>What's going on in their lives (see <see cref="LifeConditions"/>).</summary>
        private static bool FitsLife(SocialEventDef def, Pawn a, Pawn b)
        {
            if (def.aAiling && !LifeConditions.Ailing(a)) return false;
            if ((def.bAiling || def.bSerious) && !LifeConditions.Ailing(b, def.bSerious)) return false;
            if (def.sharedAilment != null && !LifeConditions.ShareOne(a, b, def.sharedAilment)) return false;
            if (def.camp && !LifeConditions.CampOn(a.MapHeld)) return false;
            if (def.situations != null && !LifeConditions.Situation(def.situations)) return false;
            if (!def.council.NullOrEmpty() && !CouncilSeasons.Fits(def.council, a, b)) return false;
            if (!def.scene.NullOrEmpty() && !Round5Together.Fits(def.scene, a, b)) return false;
            if (def.aMemories != null && LifeConditions.Remembered(a, def.aMemories, def.memoryDays) == null) return false;
            if (def.bMemories != null && LifeConditions.Remembered(b, def.bMemories, def.memoryDays, def.bMemoryAboutA ? a : null) == null) return false;
            if (def.sameWork != null && WorkSideBySide(def, a, b) == null) return false;
            if (def.bMadeFineDays > 0f && FineOf(b, def.bMadeFineDays) == null) return false;
            if (def.bHurtDays > 0f && !HurtShows(b, def.bHurtDays)) return false;
            if (def.aFeelings != null)
            {
                var felt = LifeConditions.Feels(a, def.aFeelings, def.minFeeling, def.aFeelingAboutB);
                if (felt == null || (def.aFeelingAboutB && felt.target != b)) return false;
            }
            if (def.bFeelings != null && LifeConditions.Feels(b, def.bFeelings, def.minFeeling) == null) return false;
            return true;
        }

        private static Faction SharedVendetta(CouncilGameComponent comp, Pawn a, Pawn b) =>
            comp.vendettas.Of(a).Select(v => v.faction).FirstOrDefault(f => comp.vendettas.Of(b).Any(v => v.faction == f));

        // ---------------- What they are doing and have done, on the map ----------------

        /// <summary>The work both are at right now, the same and side by side (they are near: SocialLog.Near), or null.</summary>
        private static WorkTypeDef WorkSideBySide(SocialEventDef def, Pawn a, Pawn b)
        {
            var wa = a.CurJob?.workGiverDef?.workType;
            var wb = b.CurJob?.workGiverDef?.workType;
            if (wa == null || wb == null) return null;
            return TogetherFourMath.SameWork(wa.defName, wb.defName, def.sameWork) ? wa : null;
        }

        /// <summary>The fine pieces the colony's people finished lately (by thingIDNumber: the tick and what it was). Not saved: a load forgets two days of them.</summary>
        private static readonly Dictionary<int, (int tick, ThingDef def)> fine = new Dictionary<int, (int, ThingDef)>();

        private static Game fineGame;

        /// <summary>Something was made with a quality (Patch_ArcMade): an excellent piece or better is kept a while to be shown round.</summary>
        public static void Notify_Made(Pawn worker, Thing thing)
        {
            if (worker == null || thing?.def == null || !thing.TryGetQuality(out var q) || !TogetherFourMath.Fine((int)q)) return;
            if (fineGame != Current.Game)
            {
                fine.Clear();
                fineGame = Current.Game;
            }
            if (fine.Count > 60) fine.Clear();
            fine[worker.thingIDNumber] = (Find.TickManager.TicksGame, thing.def);
        }

        /// <summary>What they finished that was excellent or better within <paramref name="days"/>, or null.</summary>
        public static ThingDef FineOf(Pawn p, float days)
        {
            if (p == null || fineGame != Current.Game || !fine.TryGetValue(p.thingIDNumber, out var f)) return null;
            return TogetherFourMath.FreshWithin(f.tick, Find.TickManager.TicksGame, days, GenDate.TicksPerDay) ? f.def : null;
        }

        /// <summary>A hurt of everyday life within <paramref name="days"/> (Harm), with a wound still to show for it.</summary>
        private static bool HurtShows(Pawn p, float days)
        {
            if (!Harm.On || !TogetherFourMath.HurtLately(Harm.DaysSince(p), days)) return false;
            var hs = p.health?.hediffSet?.hediffs;
            if (hs == null) return false;
            for (int i = 0; i < hs.Count; i++)
                if (hs[i] is Hediff_Injury inj && inj.Visible && !inj.IsPermanent()) return true;
            return false;
        }

        private static void Fire(SocialEventDef def, CouncilGameComponent comp, Map map, Pawn a, Pawn b, SocialTie tie)
        {
            // together: TryOne casts only two who are together (Hourly: awake, not drafted, downed or in a mental state, and near).
            var ctx = new SocialEventContext { map = map, a = a, b = b, skill = tie?.skill, why = def.label };
            if (def.sameWork != null)
            {
                ctx.work = WorkSideBySide(def, a, b);
                if (ctx.work?.relevantSkills != null && ctx.work.relevantSkills.Count > 0) ctx.skill = ctx.work.relevantSkills[0];
            }
            if (def.bMadeFineDays > 0f) ctx.thing = FineOf(b, def.bMadeFineDays);
            if (!def.council.NullOrEmpty()) CouncilSeasons.Fill(def.council, ctx);
            if (!def.scene.NullOrEmpty()) Round5Together.Fill(def.scene, ctx);
            string text = ctx.Format(Flavor.PickText(def.texts));
            ctx.cause = text;
            if (def.sharedVendetta) ctx.faction = SharedVendetta(comp, a, b);
            foreach (var e in def.effects)
            {
                try
                {
                    e.Apply(ctx);
                }
                catch (Exception ex)
                {
                    CouncilLog.ErrorOnce("social event effect " + def.defName, ex);
                }
            }
            string note = def.note.NullOrEmpty() ? null : ctx.Format(def.note);
            if (def.changeTie != TieKind.None && def.change != 0f)
            {
                // The bond the event was about (a mentorship in particular, when there are two between them).
                if (tie != null && tie.kind == def.changeTie && def.change > 0f)
                {
                    tie.strength = UnityEngine.Mathf.Min(100f, tie.strength + def.change);
                    tie.Note(note);
                }
                else if (def.change > 0f) comp.social.Bump(a, b, def.changeTie, def.change, note);
                else comp.social.Weaken(a, b, def.changeTie, -def.change, note);
            }
            try
            {
                MomentTones.RecordEvent(def.tone, a, b, def.soreHours);
            }
            catch (Exception ex)
            {
                CouncilLog.ErrorOnce("social event tone " + def.defName, ex);
            }
            News.Post(text, new LookTargets(a, b), NewsKind.People, MessageTypeDefOf.SilentInput, def.notable ? Importance.Notable : Importance.Flavor);
            // Into the social log too, where Interaction Bubbles picks it up (Integrations/SocialLog.cs).
            SocialLog.Add(a, b, text);
            if (def.notable) comp.AddChronicle(new ChronicleEntry(ChronicleKind.Bond, text, a));
        }
    }
}
