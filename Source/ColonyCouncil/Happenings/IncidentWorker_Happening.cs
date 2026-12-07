using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The base of every Rimfolk world event. On its own it picks A (and B) from the extension's roles, applies the
    /// effects and sends a letter, or a choice letter when there are options. Subclasses cast strangers, spawn things
    /// and act on the answer.
    /// </summary>
    public class IncidentWorker_Happening : IncidentWorker
    {
        public HappeningExtension Ext => def.GetModExtension<HappeningExtension>();

        protected static CouncilSettings S => ColonyCouncilMod.Settings;

        protected static int Now => Find.TickManager.TicksGame;

        /// <summary>Drawn by the storyteller: about the odds of one of the game's own events (see HappeningTracker.StorytellerFactor).</summary>
        public override float BaseChanceThisGame
        {
            get
            {
                float b = base.BaseChanceThisGame;
                // A retired event (another tells the same thing better) is never drawn.
                if (Ext?.retired ?? false) return 0f;
                if (b <= 0f || S == null || !S.eventsFromStoryteller || def.category == HappeningTracker.Category) return b;
                try
                {
                    return b * HappeningTracker.StorytellerFactor(def);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("event chance " + def.defName, e);
                    return b;
                }
            }
        }

        /// <summary>An event that comes because a fight is on (help in a fight): the storyteller may draw it then.</summary>
        protected virtual bool ComesInAFight => false;

        /// <summary>
        /// It asks the colony to send a caravan to a town or a place on the world map (a journey to a people's town, word carried
        /// to a far town, the ruins' cache, a contract on an enemy camp, a vault's call for fighters): drawn at the share of the
        /// setting "Quests out on the world map" (QuestPlaces.EventFactor), as the game's quests out there are. A colonist who
        /// walks off on their own (a season away) is not one: the player has nothing to send.
        /// </summary>
        public virtual bool NeedsCaravan => false;

        /// <summary>
        /// Not while another of Rimfolk's letters waits for an answer, nor on top of a fight at the home unless it comes for
        /// the fight (as Rimfolk's own timer waits for both: the storyteller's slot goes to one of its own events then), and
        /// rarely right after one.
        /// </summary>
        public override float ChanceFactorNow(IIncidentTarget target)
        {
            float f = base.ChanceFactorNow(target);
            if (HappeningTracker.WaitingAt(target as Map) || !ComesInAFight && MapFacts.ThreatOn(target as Map)) return 0f;
            var t = CouncilGameComponent.Instance?.happenings;
            if (t != null && Find.TickManager.TicksGame - t.lastFiredTick < GenDate.TicksPerDay * 1.5f) f *= 0.3f;
            // With more than one colony, a quarantine shuts only its own colony's gates (with one, it is in the base chance).
            if (ColonyState.Several && S != null && S.eventsFromStoryteller && def.category != HappeningTracker.Category && Ext?.group == HappeningGroup.Visitors)
                f *= DecreeWork.VisitorFactor(target as Map);
            // Drawn by the storyteller, a remote home's visitors weigh more in its pool (World/Region/TravelLand.cs).
            if (S != null && S.eventsFromStoryteller && def.category != HappeningTracker.Category && Ext?.group == HappeningGroup.Visitors)
                f *= TravelLand.VisitorFactor(target as Map);
            // A town struggling in this home's reach asks for help more often (World/Region/RiseFallEffects.cs).
            if (S != null && S.eventsFromStoryteller && def.category != HappeningTracker.Category) f *= RiseFallEffects.EventFactor(def, target as Map);
            // A colony (or one of its people by name) known for something draws the world's events of its kind (Diplomacy/Renown.cs).
            if (S != null && S.eventsFromStoryteller && def.category != HappeningTracker.Category) f *= Renown.EventFactor(def, target as Map);
            // A people bound to the colony sends its own events more often, one it broke its word with less (Peoples/PeopleTies.cs).
            if (S != null && S.eventsFromStoryteller && def.category != HappeningTracker.Category) f *= PeopleTies.EventFactor(def);
            return f;
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            var map = parms.target as Map;
            var ext = Ext;
            if (map == null || ext == null || !map.IsPlayerHome) return false;
            // Retired: another question or event tells the same thing better.
            if (ext.retired) return false;
            // An event that asks something waits out the gap after Rimfolk's last question (the storyteller sends another).
            if (!ext.options.NullOrEmpty() && !Tell.CanAsk) return false;
            // The subject's memory: not while another question or event of its group came within its wait (Dilemmas/SubjectMemory.cs).
            if (SubjectMemory.EventWaits(def, ext, map)) return false;
            try
            {
                return Gates(map, ext) && CanHappen(map, ext);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("event check " + def.defName, e);
                return false;
            }
        }

        /// <summary>Settings, mods, season, the colony's character, enough people.</summary>
        protected virtual bool Gates(Map map, HappeningExtension ext)
        {
            if (!S.worldEvents && !forScenario) return false;
            float temp = map.mapTemperature.OutdoorTemp;
            if (temp < ext.minTemp || temp > ext.maxTemp) return false;
            // An event that speaks of the weather only comes after that weather (the colony's record of it).
            if (!ext.weather.NullOrEmpty() && !(WeatherBook.Of(map)?.Fits(ext.weather) ?? false)) return false;
            if (ext.battle && !(forScenario ? ScenarioBattlesAllowed(map) : BattlesAllowed(map))) return false;
            if (!ext.mods.NullOrEmpty() && !ext.mods.Any(m => ModsConfig.IsActive(m) || People.ModActive(m))) return false;
            if (!ext.seasons.NullOrEmpty() && !ext.seasons.Contains(GenLocalDate.Season(map))) return false;
            if ((!ext.colonyIs.NullOrEmpty() || !ext.colonyIsNot.NullOrEmpty()) && !(CharacterTracker.For(map)?.Fits(ext.colonyIs, ext.colonyIsNot) ?? false)) return false;
            if (Colonists(map).Count < Mathf.Max(1, ext.minColonists)) return false;
            return true;
        }

        /// <summary>Fights only when the player wants them and the storyteller sends them, and not on top of another.</summary>
        public static bool BattlesAllowed(Map map) =>
            FightsPossible
            && !MapFacts.ThreatOn(map)
            && Now - map.storyState.LastThreatBigTick > GenDate.TicksPerDay * 2
            && !(CouncilGameComponent.Instance?.happenings.raids.Any(r => r.map == map) ?? false);

        /// <summary>Fights at all: the setting is on and the storyteller sends threats (whatever is happening right now).</summary>
        public static bool FightsPossible =>
            S.worldEvents && S.worldEventBattles && Find.Storyteller.difficulty.threatScale > 0.01f && Find.Storyteller.difficulty.allowBigThreats;

        /// <summary>Asked or fired for a scenario (see <see cref="ScenarioCanFire"/>): the world-event switches don't apply.</summary>
        internal static bool forScenario;

        /// <summary>
        /// A scenario wants this event now: everything an event needs except the world-event switches (a fight
        /// needs only a storyteller that sends threats, and a quiet moment).
        /// </summary>
        public bool ScenarioCanFire(Map map)
        {
            var ext = Ext;
            if (map == null || ext == null || !map.IsPlayerHome || ext.retired) return false;
            forScenario = true;
            try
            {
                return Gates(map, ext) && CanHappen(map, ext);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("event check " + def.defName, e);
                return false;
            }
            finally
            {
                forScenario = false;
            }
        }

        /// <summary>Fires it for a scenario: its fights come whatever the battle switch says.</summary>
        public bool ScenarioFire(Map map)
        {
            var parms = StorytellerUtility.DefaultParmsNow(HappeningTracker.Category, map);
            parms.forced = true;
            forScenario = true;
            try
            {
                return TryExecute(parms);
            }
            finally
            {
                forScenario = false;
            }
        }

        private static bool ScenarioBattlesAllowed(Map map) =>
            ScenarioFightsPossible
            && !MapFacts.ThreatOn(map)
            && Now - map.storyState.LastThreatBigTick > GenDate.TicksPerDay * 2;

        /// <summary>
        /// Fights a scenario promised (a hunt, a debt collector): the player chose them with the scenario, so they come
        /// even with world events or their battles switched off, as long as the storyteller sends threats at all.
        /// </summary>
        public static bool ScenarioFightsPossible =>
            Find.Storyteller.difficulty.threatScale > 0.01f && Find.Storyteller.difficulty.allowBigThreats;

        /// <summary>A cheap check that the event could find its people now (nobody is made or spawned).</summary>
        protected virtual bool CanHappen(Map map, HappeningExtension ext) =>
            ext.colonist == null || Colonists(map).Any(p => ext.colonist.Allows(p, null));

        /// <summary>
        /// The colonists at home who have an inner life (no quest lodgers, no mechanoids): worked out once for the moment and
        /// shared (Lean/MapFacts.cs), since every event asks it as the storyteller draws; a copy each caller may change.
        /// </summary>
        public static List<Pawn> Colonists(Map map) => MapFacts.PeopleOf(map);

        /// <summary>
        /// One of the colony's grown-ups, up and in their right mind: who an event names when it has no role of its own (the
        /// one who meets the visitors, hears the news, speaks for the colony), as a role's people are (DilemmaRole.Allows).
        /// Events, camps and world events named a colonist lying down in a sickbed after a raid, or in a mental break, as the
        /// one who went to the gate (the review of casting, docs/review-casting.md).
        /// </summary>
        public static bool GrownAndUp(Pawn p) => p != null && ReviewCastingMath.MayBeNamed(p.DevelopmentalStage.Juvenile(), p.Downed, p.InMentalState);

        /// <summary>
        /// The one of the colony a world event names in its letters (who hears the news, who the town asks for): a grown-up up
        /// and in their right mind (<see cref="GrownAndUp"/>), else any grown-up, as before, for a world event goes ahead
        /// whoever is at home. Null with no grown-up at all.
        /// </summary>
        public static Pawn OneToName(Map map)
        {
            var pawns = Colonists(map);
            return pawns.Where(GrownAndUp).RandomElementWithFallback() ?? pawns.Where(p => !p.DevelopmentalStage.Juvenile()).RandomElementWithFallback();
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            var map = parms.target as Map;
            var ext = Ext;
            if (map == null || ext == null) return false;
            var ctx = new HappeningContext { incident = def, map = map, points = parms.points, scenario = forScenario };
            Regular face = null;
            try
            {
                // A world event that makes this event likelier draws its people to it (World/Home/WorldHome.cs, B2).
                // One of the peoples' own events: cast first with its gift going to the colonist who carries the colony's tie
                // with them (Peoples/PeopleTies.cs); when that can't be, cast as ever.
                var carrier = PeopleTies.CarrierFor(def, map);
                bool cast;
                bool CastOnce()
                {
                    bool done;
                    using (WorldSteer.During(def))
                    {
                        if (carrier != null)
                        {
                            using (PeopleTies.Giving(carrier))
                                done = Cast(ctx, ext);
                            if (!done)
                            {
                                Abort(ctx);
                                ctx = new HappeningContext { incident = def, map = map, points = parms.points, scenario = forScenario };
                                done = Cast(ctx, ext);
                            }
                        }
                        else done = Cast(ctx, ext);
                    }
                    return done;
                }
                // A people's event may cast the face the colony knows of theirs (Peoples/After/PeopleFaces.cs): when it
                // didn't end up as the visitor after all, cast again without them (they go back to the world as they were).
                using (var offer = PeopleFaces.Casting(def, map))
                {
                    cast = CastOnce();
                    if (offer?.face != null)
                    {
                        if (cast && ctx.stranger == offer.face.pawn) face = offer.face;
                        else
                        {
                            Abort(ctx);
                            ctx = new HappeningContext { incident = def, map = map, points = parms.points, scenario = forScenario };
                            offer.Off();
                            cast = CastOnce();
                        }
                    }
                }
                if (!cast || !Begin(ctx, ext))
                {
                    Abort(ctx);
                    return false;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("event " + def.defName, e);
                Abort(ctx);
                return false;
            }
            // It has happened (people may already be walking in): a broken letter mustn't make it happen again.
            try
            {
                Send(ctx, ext);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("event letter " + def.defName, e);
            }
            CouncilGameComponent.Instance?.happenings.Notify_Fired(def, ext);
            // The face the colony knows, come back: greeted by name, asking after their friend (Peoples/After/PeopleFaces.cs).
            if (face != null)
            {
                try
                {
                    PeopleFaces.Came(face, ctx);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("a known face come back " + def.defName, e);
                }
            }
            // A visitor of a trade the colony will see again (Happenings/Regulars.cs).
            if (!ext.regular.NullOrEmpty())
            {
                try
                {
                    Regulars.Note(ext.regular, ctx);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("regular " + def.defName, e);
                }
            }
            // What it does to the weather after (the long rains bring more rain).
            try
            {
                WeatherDynamics.PullFor(map, ext.weatherAfter);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("event weather " + def.defName, e);
            }
            return true;
        }

        /// <summary>Who it happens to: A (and B) from the roles. Subclasses add a stranger, a faction, a thing.</summary>
        protected virtual bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var pawns = Colonists(ctx.map);
            ctx.a = ext.colonist != null ? PickA(pawns, ext) : pawns.Where(GrownAndUp).RandomElementWithFallback();
            if (ctx.a == null) return false;
            if (ext.second != null)
            {
                ctx.b = pawns.Where(p => p != ctx.a && ext.second.Allows(p, ctx.a)).RandomElementWithFallback();
                if (ctx.b == null) return false;
            }
            if (ext.amount.max > 0) ctx.count = Mathf.RoundToInt(ext.amount.RandomInRange / 10f) * 10;
            return true;
        }

        protected virtual Pawn PickA(List<Pawn> pawns, HappeningExtension ext)
        {
            var options = pawns.Where(p => ext.colonist.Allows(p, null)).ToList();
            if (ext.colonist.bestAt != null) return options.OrderByDescending(p => p.skills?.GetSkill(ext.colonist.bestAt)?.Level ?? 0).FirstOrDefault();
            return options.RandomElementWithFallback();
        }

        /// <summary>Spawns whatever comes (visitors, a beast, a condition). False = it can't happen after all.</summary>
        protected virtual bool Begin(HappeningContext ctx, HappeningExtension ext) => true;

        /// <summary>Undoes what Cast made when the event can't go ahead.</summary>
        protected virtual void Abort(HappeningContext ctx)
        {
            if (ctx.xWaiting && ctx.stranger != null) Arrivals.Discard(ctx.stranger);
            ctx.stranger = null;
        }

        /// <summary>Tags for picking the text: the colony's era is already in; add the event's own (A's past, the skill).</summary>
        protected virtual void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
        }

        protected string Pick(List<string> lines, HappeningContext ctx)
        {
            if (lines.NullOrEmpty()) return null;
            var tags = TextTags(ctx);
            // A world event's season: the lines written for it first, when it steered this event here (B2).
            return Flavor.Pick(WorldSteer.Prefer(lines, tags), tags) ?? Flavor.PickText(lines);
        }

        /// <summary>
        /// The tags the event's lines are picked by: the era, the season, the event's own (<see cref="AddTags"/>), and who
        /// the people are and what the colony is known for (<see cref="LetterTags"/>). Also used for the outcome.
        /// </summary>
        public HashSet<string> TextTags(HappeningContext ctx)
        {
            var tags = new HashSet<string>();
            Flavor.AddEraTags(tags);
            if (ctx?.map != null)
            {
                switch (GenLocalDate.Season(ctx.map))
                {
                    case Season.Spring: tags.Add("spring"); break;
                    case Season.Summer:
                    case Season.PermanentSummer: tags.Add("summer"); break;
                    case Season.Fall: tags.Add("fall"); break;
                    case Season.Winter:
                    case Season.PermanentWinter: tags.Add("winter"); break;
                }
            }
            if (ctx == null) return tags;
            try
            {
                AddTags(ctx, tags);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("event tags " + def.defName, e);
            }
            LetterTags.Add(tags, ctx.a, ctx.b, ctx.stranger, ctx.faction, false);
            AddFactTags(tags, ctx.Facts);
            // The world event that made this event likelier: ws:sickness, wsdef:Council_WS_Plague, ws:theirs (B2).
            WorldSteer.AddTags(ctx, tags);
            return tags;
        }

        /// <summary>
        /// What is true of the event's people (the facts service's event scene: deed:, deedbest:, wrongbest:, tie:,
        /// town:lately, the region's town: and region: tags), for lines written to their memory. An event about one deed of
        /// theirs (it set its own deed: tags) keeps to that deed.
        /// </summary>
        public static void AddFactTags(HashSet<string> tags, FactSet facts)
        {
            if (tags == null || facts == null) return;
            bool ownDeed = tags.Any(t => t.StartsWith("deed:", StringComparison.Ordinal));
            foreach (var t in facts.tags)
            {
                if (ownDeed && t.StartsWith("deed:", StringComparison.Ordinal)) continue;
                tags.Add(t);
            }
        }

        /// <summary>Something to add under the letter's text (what's at stake, a tip).</summary>
        protected virtual string Extra(HappeningContext ctx) => null;

        protected virtual LookTargets Look(HappeningContext ctx)
        {
            var targets = new List<GlobalTargetInfo>();
            foreach (var p in new[] { ctx.stranger, ctx.a, ctx.b, ctx.pet })
                if (p != null && p.Spawned) targets.Add(p);
            if (ctx.place != null && ctx.place.Spawned) targets.Add(ctx.place);
            else if (ctx.spot.IsValid && ctx.map != null) targets.Add(new GlobalTargetInfo(ctx.spot, ctx.map));
            return targets.Count > 0 ? new LookTargets(targets) : LookTargets.Invalid;
        }

        protected virtual void Send(HappeningContext ctx, HappeningExtension ext)
        {
            string label = ctx.Format(Pick(ext.titles, ctx) ?? def.letterLabel ?? def.label).CapitalizeFirst();
            ctx.text = ctx.Format(Pick(ext.texts, ctx));
            ctx.why = label;
            ctx.cause = label;
            string extra = Extra(ctx);
            string body = ctx.text + (extra.NullOrEmpty() ? "" : "\n\n" + extra);
            // One of the peoples' own events from a people bound to the colony: its letter names the tie (Peoples/PeopleTies.cs).
            string tie = PeopleTies.LetterLine(ctx);
            if (!tie.NullOrEmpty()) body += "\n\n" + tie;
            // The event's own effects: a people's goodwill they move is for how the event turned out (World/GoodwillWhy.cs).
            using (Causes.Push("CC_Cause_EventHappened".Translate(label).Resolve()))
            using (GoodwillWhy.During(GoodwillWhy.Event))
            using (PlayOuts.Collect())
            {
                // What the event sets going on the map (PlayOut/: the colony gathering to hear a storyteller) comes first,
                // so it can hold the moods of those taking part.
                foreach (var e in PlayOuts.Ordered(ext.effects)) HappeningTracker.Safe(e, ctx);
            }
            if (ext.options.NullOrEmpty())
            {
                Tell.Letter(NewsKind.World, Importance.Notable, ctx.map, label, body, LetterFor(ctx, ext), Look(ctx));
                Happened(ctx, ext, label);
                return;
            }
            var letterDef = ext.threat ? CouncilDefOf.Council_EventLetterThreat : CouncilDefOf.Council_EventLetter;
            int ticks = Mathf.RoundToInt(Mathf.Max(0.1f, ext.answerDays) * GenDate.TicksPerDay);
            body += "\n\n" + "CC_Evt_Deadline".Translate(TextUtil.DaysString(ticks), ctx.Format(ext.options[Mathf.Clamp(ext.defaultOption, 0, ext.options.Count - 1)].label)).Resolve();
            var letter = (ChoiceLetter_Happening)LetterMaker.MakeLetter(label, body, letterDef, Look(ctx));
            letter.ctx = ctx;
            letter.StartTimeout(ticks);
            Tell.Ask(letter, ctx.map);
            Asked(ctx, ext);
        }

        protected virtual LetterDef LetterFor(HappeningContext ctx, HappeningExtension ext) =>
            ext.letter ?? (ext.threat ? LetterDefOf.ThreatSmall : LetterDefOf.NeutralEvent);

        /// <summary>A plain event happened: the chronicle, A's journal and the colony's character.</summary>
        protected virtual void Happened(HappeningContext ctx, HappeningExtension ext, string label)
        {
            var comp = CouncilGameComponent.Instance;
            if (comp == null) return;
            if (ext.ways != null) CharacterTracker.For(ctx.map)?.Shift(ext.ways, label);
            if (ext.notable) comp.AddChronicle(new ChronicleEntry(ChronicleKind.World, label + ": " + Flavor.Strip(FirstSentence(ctx.text)), ctx.a));
            Journal(ctx, ext);
        }

        /// <summary>A question was put to the colony (the journal waits for the answer).</summary>
        protected virtual void Asked(HappeningContext ctx, HappeningExtension ext)
        {
        }

        /// <summary>A's journal: lines may be tagged with the answer the council gave ([opt0], [opt1]...) and [risk].</summary>
        protected void Journal(HappeningContext ctx, HappeningExtension ext, params string[] tags)
        {
            if (ext == null || ext.journal.NullOrEmpty() || ctx.a == null) return;
            var args = new List<NamedArgument>
            {
                (ctx.stranger != null ? ctx.stranger.Named("X") : "?".Named("X")),
                (ctx.relation ?? "").Named("RELATION"),
                (ctx.dead ?? "").Named("DEAD"),
                (ctx.beast ?? "").Named("BEAST"),
                (ctx.faction?.Name ?? "").Named("FACTION"),
                (ctx.enemy?.Name ?? "").Named("ENEMY"),
                ctx.SkillText.Named("SKILL"),
                (ctx.tale ?? "").Named("TALE")
            };
            CouncilGameComponent.Instance?.journals.WriteTagged(ctx.a, ext.journal, tags, null, args.ToArray());
        }

        private static string FirstSentence(string text)
        {
            if (text.NullOrEmpty()) return "";
            int cut = text.IndexOfAny(new[] { '.', '!', '?' });
            if (cut > 0 && cut < 220) return text.Substring(0, cut + 1);
            return text.Length > 220 ? text.Substring(0, 220) + "..." : text;
        }

        // ---------------- The answer ----------------

        /// <summary>Why this option can't be picked now (beyond its effects), or null.</summary>
        public virtual string Unavailable(HappeningContext ctx, int option) => null;

        /// <summary>The chance that the option's risk happens. The extension's risk skill (A's) lowers it.</summary>
        public virtual float RiskChance(HappeningContext ctx, int option, float chance)
        {
            var ext = Ext;
            // A risk that is a fight can't happen when fights are off: then it's simply safe.
            var opt = ext != null && option >= 0 && option < ext.options.Count ? ext.options[option] : null;
            if (opt?.riskEffects != null && opt.riskEffects.Any(e => e is DilemmaEffect_RaidLater) && !FightsPossible) return 0f;
            var r = ext?.riskSkill != null && (ext.riskSkillOption < 0 || ext.riskSkillOption == option) ? ctx.a?.skills?.GetSkill(ext.riskSkill) : null;
            if (r != null && !r.TotallyDisabled) chance -= r.Level * 0.035f;
            // The answer's own skill (a helper it picked as B counts): see DilemmaOption.riskSkill.
            if (opt?.riskSkill != null) chance -= DilemmaChoices.BestLevel(opt.riskSkill, ctx.a, ctx.b) * 0.035f;
            return Mathf.Clamp(chance, 0.05f, 0.95f);
        }

        /// <summary>After the option's effects: anything code must do. Returns the outcome to tell (may change it).</summary>
        public virtual string Resolved(HappeningContext ctx, int option, bool risk, bool byDefault, string outcome)
        {
            Journal(ctx, Ext, "opt" + option, risk ? "risk" : "safe");
            return outcome;
        }

        /// <summary>Lets go of anyone kept waiting for the answer who didn't join.</summary>
        public virtual void Cleanup(HappeningContext ctx)
        {
            var x = ctx.stranger;
            if (ctx.xWaiting && x != null && !x.Spawned && x.Faction != Faction.OfPlayer) Arrivals.Release(x);
        }

        // ---------------- Helpers for subclasses ----------------

        protected static float PointsNow(Map map, FloatRange factor) => StorytellerUtility.DefaultThreatPointsNow(map) * factor.RandomInRange;

        protected static string Hours(float hours) => TextUtil.DaysString(Mathf.RoundToInt(hours * GenDate.TicksPerHour));
    }
}
