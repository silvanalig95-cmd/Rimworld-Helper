using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    // S14, the deserter (content round 10: docs/content-round-10-quests.md; the rules in Flows/DeserterFlow.cs, the words in
    // Defs/MissionDefs/Rimfolk_Round10_Storylines.xml and Defs/StorylineDefs/Rimfolk_Round10_Storylines.xml). A soldier who left
    // the fighting force of a people at peace with the colony (a war band, a lord's host, a regiment, a legion; the Empire's own
    // by its titles). Part 1: they stay three or four days as the colony's guest, and on the first or second day the searchers
    // (an officer and one or two others) come to the gate; a card asks: hand them over (they go with the searchers, and the
    // officer pays), say nobody is here (the searchers look round the colony for a few hours and may find them all the same,
    // the better the colony's speaker the less likely), or send the colony's best speaker to ask for a pardon (the two talk at
    // the gate; the better the speaker and the better the colony stands with their people, the likelier). Part 2, hidden: their
    // people hear of it and ask the colony to pay a fine, collected at the gate. Part 3, pardoned or the fine paid: the
    // deserter comes back and asks to join the colony. Nobody fights here: the searchers take their own when they find them.

    /// <summary>The deserter beyond its parts: who asks, the searchers, the endings.</summary>
    public class R10QDeserterRules : StorylineRules
    {
        public override string Kind => DeserterFlow.Key;

        /// <summary>A people that fields fighters (the game's own fighting groups of theirs).</summary>
        public static bool Fights(Faction f) => f?.def?.pawnGroupMakers != null && f.def.pawnGroupMakers.Any(g => g?.kindDef == PawnGroupKindDefOf.Combat);

        public override Faction Giver(Map map) =>
            Arrivals.Friendly(f => VarietyUtil.OnGoodTerms(f) && Fights(f) && LivingEvents.TownOf(f, map) != null, f => Peoples.CallingOf(f) == PeoplesMath.Mercenaries ? 3f : 1f);

        /// <summary>Their fighting force in words, by their ways: a war band, a lord's host, a regiment, a legion; the Empire's legion.</summary>
        public static string Force(Faction f) =>
            ("CC_R10Q_Deserter_Force_" + (Ages.IsEmpire(f) ? "empire" : Ages.Tag(Ages.Of(f)))).Translate().Resolve();

        /// <summary>The searchers and the deserter set off home together.</summary>
        public static void Take(Storyline s, Map map)
        {
            var x = s.x;
            if (x != null && x.Spawned)
            {
                Hosting.GetUp(x);
                Hosting.GiveBack(x, map);
            }
            var all = new[] { x, s.y }.Concat(s.group).Where(p => p != null && p.Spawned && p.Map == map).ToList();
            if (all.Count > 0) Arrivals.SendAway(all);
        }

        /// <summary>The searchers go home without them.</summary>
        public static void Searchers(Storyline s, Map map)
        {
            var all = new[] { s.y }.Concat(s.group).Where(p => p != null && p.Spawned && p.Map == map).ToList();
            if (all.Count > 0) Arrivals.SendAway(all);
        }

        public override bool Ending(Storyline s, string key, Map map, HappeningContext ctx)
        {
            switch (key)
            {
                case "handedover":
                    FactionMemory.Note(s.giver, "mission", Storylines.Label(s));
                    return true;
                case "grudge":
                    StoryChains.Goodwill(s.giver, DeserterFlow.GrudgeGoodwill, GoodwillWhy.Of(GoodwillReasonMath.Deserter));
                    FactionMemory.Note(s.giver, "refused", Storylines.Label(s));
                    return true;
                case "harmed":
                    FactionMemory.Note(s.giver, "prisonerDied", Storylines.Label(s));
                    return true;
            }
            return true;
        }

        /// <summary>Their people at war with the colony or gone: whoever of theirs is here goes on.</summary>
        public override void Gone(Storyline s, Map map)
        {
            var here = new[] { s.x, s.y }.Concat(s.group).Where(p => p != null && p.Spawned && p.Map == map && p.Faction != Faction.OfPlayer && !p.HostileTo(Faction.OfPlayer)).ToList();
            if (here.Count > 0) Arrivals.SendAway(here);
        }
    }

    // ===================== Part 1: the deserter's stay, and the searchers =====================

    /// <summary>
    /// The deserter stays three or four days as the colony's guest. On the first or second day the searchers come to the gate,
    /// and the card asks what the colony does: hands them over, says nobody is here, or sends its best speaker to ask for a
    /// pardon. Hidden or pardoned, the deserter stays out the days and goes on; handed over, found or refused, the searchers
    /// take them home.
    /// </summary>
    public class HappeningWorker_R10QDeserterHide : HappeningWorker_StorylineHost, IStorylineDebugNow
    {
        public const string Card = "Rimfolk_R10Q_DeserterSearchers";

        protected override int Rating => 2;

        protected override bool Possible(Map map) => Storylines.Rules(DeserterFlow.Key).Giver(map) != null && StorytellerEvents.Adults(map).Count() >= 2;

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var s = Storylines.making;
            var map = ctx.map;
            var f = Storylines.Rules(DeserterFlow.Key).Giver(map);
            if (s == null || f == null) return false;
            var x = HomeQuests.Person(f, new FloatRange(19f, 34f), HomeQuests.FighterKind(f, 150f));
            if (x == null) return false;
            s.giver = f;
            s.x = x;
            s.xName = x.LabelShort;
            s.place = LivingEvents.TownOf(f, map) ?? f.Name;
            s.tale = R10QDeserterRules.Force(f);
            s.amount = DeserterFlow.Reward(HomeQuests.AgeOf(f), Ages.IsEmpire(f), LivingEvents.WealthFactor(map), Rand.Value);
            s.goalA = -1;
            m.x = x;
            m.faction = f;
            m.place = s.place;
            m.a = R10Q.Best(map, SkillDefOf.Social);
            if (m.a == null) return false;
            m.wait = Rand.Range(0.2f, 0.5f);
            m.days = m.wait + Rand.Range(DeserterFlow.StayMinDays, DeserterFlow.StayMaxDays);
            m.goodwill = DeserterFlow.HandedGoodwill;
            m.penalty = 8;
            Fill(m, ctx);
            ctx.stranger = x;
            ctx.tale = s.tale;
            return true;
        }

        protected override string Silver(Mission m, Storyline s) => s?.amount.ToString();

        public override bool Start(Mission m, Map map)
        {
            if (!base.Start(m, map)) return false;
            StorylineKit.Accepted(P, Story(m), m, map, null);
            return true;
        }

        /// <summary>The colony's best speaker at home who could go and talk now (up and about, not drafted or in a break).</summary>
        public static Pawn Speaker(Map map) =>
            IncidentWorker_Happening.Colonists(map).Where(p => Together.Able(p) && !p.WorkTagIsDisabled(WorkTags.Social) && p.DevelopmentalStage.Adult())
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault();

        private static int Social(Pawn p) => p?.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;

        public override void Check(Mission m, Map map, int now)
        {
            var s = Story(m);
            var x = m.x;
            if (s == null || x == null)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            if (m.stage >= 1 && (x.Dead || x.IsPrisonerOfColony))
            {
                R10QDeserterRules.Searchers(s, map);
                Missions.Goodwill(m, -m.penalty * 2);
                End(m, MissionState.Failed, "harmed", x.Spawned ? new LookTargets(x) : null);
                return;
            }
            switch (m.stage)
            {
                case 0:
                {
                    Remind(m, map, now);
                    if (now < m.due) return;
                    var spot = Hosting.Spot(Beds(m, map), map);
                    if (!Arrive(m, map, spot.IsValid ? spot : (IntVec3?)null, (m.deadline - now) / (float)GenDate.TicksPerHour + 6f))
                    {
                        End(m, MissionState.Failed, StorylineMath.Ended);
                        return;
                    }
                    m.stage = 1;
                    m.lastLook = now;
                    m.lacks = 0;
                    s.goalA = now + Mathf.RoundToInt(Rand.Range(DeserterFlow.SearchersMinDays, DeserterFlow.SearchersMaxDays) * GenDate.TicksPerDay);
                    Note(m, map, "came", new LookTargets(x));
                    return;
                }
                case 1:
                {
                    bool stays = Stay(m, map, now, s.xName ?? x.LabelShort);
                    if (now >= s.goalA && !MapFacts.ThreatOn(map) && Come(m, s, map, now)) return;
                    if (stays) return;
                    // The searchers never got here: they hear later where the deserter was.
                    s.Set("unseen");
                    Leave(m, s, map, "hidden");
                    return;
                }
                case 2:
                    // Waiting for the colony's answer at the gate; a card lost without one: the searchers ask nobody and take them.
                    m.lacks |= (int)Tend(m, map);
                    if (!StorylineKit.CardOut(s) && now - m.lastLook > GenDate.TicksPerHour * 2) Answered(m, s, StorylineKit.Context(s, m, map), 0, true);
                    return;
                case 3:
                    Answer(m, s, map, now);
                    return;
                default:
                    // The rest of the stay, the searchers gone.
                    if (Stay(m, map, now, s.xName ?? x.LabelShort)) return;
                    Leave(m, s, map, s.Has("pardoned") ? "pardoned" : "hidden");
                    return;
            }
        }

        /// <summary>The searchers walk up to the gate and wait there: the card asks what the colony does.</summary>
        private bool Come(Mission m, Storyline s, Map map, int now)
        {
            var f = s.giver;
            var people = new List<Pawn>();
            int n = DeserterFlow.Searchers(Rand.Value);
            for (int i = 0; i < n; i++)
            {
                var p = HomeQuests.Person(f, new FloatRange(28f, 55f), HomeQuests.FighterKind(f, i == 0 ? 160f : 110f));
                if (p != null) people.Add(p);
            }
            if (people.Count == 0) return false;
            var gate = PeoplesD.GateSpot(map);
            if (Arrivals.Visit(people, map, f, gate, DeserterFlow.LookHours + DeserterFlow.WaitHours + 4f) == null)
            {
                foreach (var p in people) Arrivals.Discard(p);
                s.goalA = now + GenDate.TicksPerHour * 6;
                return false;
            }
            s.y = people[0];
            s.yName = people[0].LabelShort;
            s.group.AddRange(people.Skip(1));
            m.stage = 2;
            m.lastLook = now;
            Note(m, map, "searchers", new LookTargets(people));
            if (!StorylineKit.Ask(Card, s, m, map, c => c.count = s.amount)) Answered(m, s, StorylineKit.Context(s, m, map), 0, true);
            return true;
        }

        public override void Answered(Mission m, Storyline s, HappeningContext ctx, int option, bool byDefault)
        {
            if (m.stage != 2) return;
            var map = m.Map;
            int now = Find.TickManager.TicksGame;
            var officer = s.y;
            switch (option)
            {
                case 1:
                {
                    // Nobody here: the searchers look round the colony a few hours.
                    s.Set("lied");
                    var searchers = new[] { officer }.Concat(s.group).Where(p => p != null && p.Spawned && p.Map == map).ToList();
                    if (searchers.Count > 0)
                    {
                        Lords.Leave(searchers);
                        LordMaker.MakeNewLord(s.giver, new LordJob_VisitOnErrand(s.giver, CampSite.ColonyCenter(map), Mathf.RoundToInt((DeserterFlow.LookHours + 2f) * GenDate.TicksPerHour)), map,
                            searchers);
                    }
                    StorylineKit.Say(officer, def, s, m, "look");
                    m.stage = 3;
                    m.due = now + Mathf.RoundToInt(DeserterFlow.LookHours * GenDate.TicksPerHour);
                    return;
                }
                case 2:
                {
                    // The colony's best speaker goes to the gate to ask for a pardon.
                    s.Set("spoke");
                    m.stage = 3;
                    m.due = now + Mathf.RoundToInt(DeserterFlow.WaitHours * GenDate.TicksPerHour);
                    var speaker = Speaker(map);
                    m.a = speaker ?? m.a;
                    Answer(m, s, map, now);
                    return;
                }
                default:
                {
                    // Handed over: the deserter goes with the searchers, and the officer pays where they stand.
                    var x = m.x;
                    StorylineKit.Say(officer, def, s, m, "handed");
                    HomeQuests2.PayInPerson(m, map, officer, s.amount);
                    R10QDeserterRules.Take(s, map);
                    Missions.Goodwill(m, DeserterFlow.HandedGoodwill);
                    End(m, MissionState.Done, "handed", x != null && x.Spawned ? new LookTargets(x) : null, x?.LabelShort, s.amount.ToString());
                    return;
                }
            }
        }

        /// <summary>After the answer: the search done and its finding, or the talk at the gate and the officer's word.</summary>
        private void Answer(Mission m, Storyline s, Map map, int now)
        {
            m.lacks |= (int)Tend(m, map);
            var officer = s.y;
            if (s.Has("lied"))
            {
                if (now < m.due) return;
                if (Rand.Chance(DeserterFlow.FoundChance(Social(m.a))))
                {
                    StorylineKit.Say(officer, def, s, m, "found");
                    R10QDeserterRules.Take(s, map);
                    Missions.Goodwill(m, DeserterFlow.FoundGoodwill);
                    End(m, MissionState.Failed, "found", m.x != null && m.x.Spawned ? new LookTargets(m.x) : null);
                    return;
                }
                StorylineKit.Say(officer, def, s, m, "notfound");
                R10QDeserterRules.Searchers(s, map);
                s.Set("hidden");
                m.stage = 4;
                return;
            }
            // The talk: once the speaker and the officer are together (the speaker walks over in their free time).
            var speaker = m.a;
            int id = m.id;
            if (officer != null && officer.Spawned && speaker != null && speaker.Spawned && !s.Has("talked"))
                Together.When("r10q-deserter-" + id, speaker, officer, () => Talked(id, speaker), DeserterFlow.WaitHours, 0f);
            if (s.Has("talked") || now < m.due) return;
            // Nobody of the colony came to talk: the officer takes their own.
            s.Set("nospeaker");
            StorylineKit.Say(officer, def, s, m, "refused");
            R10QDeserterRules.Take(s, map);
            End(m, MissionState.Failed, "refused", m.x != null && m.x.Spawned ? new LookTargets(m.x) : null);
        }

        /// <summary>The speaker and the officer have talked: the officer grants the pardon, or not.</summary>
        private void Talked(int missionId, Pawn speaker)
        {
            var m = Missions.ById(missionId);
            var s = m == null ? null : Storylines.OfMission(m.id);
            if (m == null || !m.Open || s == null || s.Has("talked")) return;
            s.Set("talked");
            var map = m.Map;
            var officer = s.y;
            StorylineKit.Say(speaker, def, s, m, "plea");
            int goodwill = s.giver != null ? s.giver.PlayerGoodwill : 0;
            bool granted = Rand.Chance(DeserterFlow.PardonChance(Social(speaker), goodwill));
            // Sent for their way with words, the speaker learns from the talk, the game's own way.
            speaker?.skills?.Learn(SkillDefOf.Social, DeserterFlow.PleaXp, true);
            if (granted)
            {
                StorylineKit.Say(officer, def, s, m, "granted");
                R10QDeserterRules.Searchers(s, map);
                Missions.Goodwill(m, DeserterFlow.PardonGoodwill);
                s.Set("pardoned");
                m.stage = 4;
                StorylineKit.Note(P, s, m, map, "pardoned", m.x != null && m.x.Spawned ? new LookTargets(m.x) : null, MessageTypeDefOf.PositiveEvent);
                return;
            }
            StorylineKit.Say(officer, def, s, m, "refused");
            R10QDeserterRules.Take(s, map);
            End(m, MissionState.Failed, "refused", m.x != null && m.x.Spawned ? new LookTargets(m.x) : null);
        }

        /// <summary>The stay is over: the deserter thanks the colony and goes on, kept in the world for what comes next.</summary>
        private void Leave(Mission m, Storyline s, Map map, string how)
        {
            var x = m.x;
            Say(x, m, how == "pardoned" ? "goingpardoned" : "goinghidden");
            SeeOff(m, map);
            End(m, MissionState.Done, how, x != null && x.Spawned ? new LookTargets(x) : null);
        }

        public override void Describe(Mission m, Storyline s, string choice, HappeningContext ctx, ImpactSheet sheet)
        {
            var map = m.Map;
            switch (choice)
            {
                case "hand":
                    sheet.Play("CC_R10Q_Deserter_ImpactHand".Translate((s.xName ?? "?").Named("NAME")).Resolve(), "CC_R10Q_Deserter_ImpactHandBrief".Translate().Resolve());
                    sheet.Silver(s.amount);
                    sheet.Goodwill(s.giver, DeserterFlow.HandedGoodwill);
                    break;
                case "hide":
                {
                    int found = Mathf.RoundToInt(DeserterFlow.FoundChance(Social(Speaker(map) ?? m.a)) * 100f);
                    sheet.Play("CC_R10Q_Deserter_ImpactHide".Translate(found.Named("CHANCE")).Resolve(), "CC_R10Q_Deserter_ImpactHideBrief".Translate().Resolve());
                    break;
                }
                case "speak":
                {
                    var speaker = Speaker(map);
                    int chance = Mathf.RoundToInt(DeserterFlow.PardonChance(Social(speaker), s.giver?.PlayerGoodwill ?? 0) * 100f);
                    sheet.Play("CC_R10Q_Deserter_ImpactSpeak".Translate((speaker?.LabelShort ?? "?").Named("PAWN"), chance.Named("CHANCE")).Resolve(),
                        "CC_R10Q_Deserter_ImpactSpeakBrief".Translate().Resolve());
                    break;
                }
            }
        }

        /// <summary>Anyone of the searchers still here when the part ends goes home; beds go back.</summary>
        public override void Release(Mission m)
        {
            var s = Story(m);
            var map = m.Map;
            if (s != null && map != null) R10QDeserterRules.Searchers(s, map);
            base.Release(m);
        }

        public override string Status(Mission m)
        {
            var s = Story(m);
            if (s == null) return null;
            switch (m.stage)
            {
                case 0: return "CC_R10Q_Deserter_Coming".Translate((s.xName ?? "?").Named("NAME"), TextUtil.DaysString(Mathf.Max(0, m.due - Find.TickManager.TicksGame)).Named("DAYS")).Resolve();
                case 2: return "CC_R10Q_Deserter_AtGate".Translate((s.yName ?? "?").Named("RIVAL")).Resolve();
                case 3: return (s.Has("lied") ? "CC_R10Q_Deserter_Looking" : "CC_R10Q_Deserter_Talking").Translate((s.yName ?? "?").Named("RIVAL"), (m.a?.LabelShort ?? "?").Named("PAWN")).Resolve();
                default: return MealsText(m);
            }
        }

        public string DebugNow(Mission m, Map map)
        {
            var s = Story(m);
            int now = Find.TickManager.TicksGame;
            switch (m.stage)
            {
                case 0:
                    m.due = now;
                    return "the deserter comes now.";
                case 1:
                    if (s != null) s.goalA = now;
                    return "the searchers come at the next look.";
                case 3:
                    m.due = now;
                    return "the search or the wait at the gate ends now.";
                default:
                    m.deadline = now;
                    return "the stay ends at the next look.";
            }
        }
    }

    // ===================== Part 2: the fine =====================

    /// <summary>
    /// The deserter's people heard the colony hid them, and ask a fine for it: silver in the colony's stores within four to
    /// six days, collected at the gate by their people. Paid, they think no more of it; not paid, or refused, they hold it
    /// against the colony.
    /// </summary>
    public class HappeningWorker_R10QDeserterFine : HappeningWorker_StorylinePart, IStorylineDebugNow
    {
        protected override int Rating => 1;

        protected override bool Possible(Map map) => Storylines.current?.giver != null;

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var s = Storylines.current;
            var map = ctx.map;
            if (s?.giver == null) return false;
            int fine = DeserterFlow.Fine(s.amount);
            m.goals.Add(new MissionGoal { what = ThingDefOf.Silver.defName, count = fine });
            m.faction = s.giver;
            m.place = s.place;
            m.x = s.y != null && !s.y.Dead && !s.y.Discarded ? s.y : null;
            m.a = R10Q.Best(map, SkillDefOf.Social);
            if (m.a == null) return false;
            m.days = Rand.Range(DeserterFlow.FineMinDays, DeserterFlow.FineMaxDays);
            m.goodwill = DeserterFlow.PaidGoodwill;
            Fill(m, ctx);
            if (m.x != null) ctx.stranger = m.x;
            ctx.count = fine;
            return true;
        }

        protected override string Silver(Mission m, Storyline s) => m?.goals.FirstOrDefault()?.count.ToString();

        public override bool Start(Mission m, Map map)
        {
            foreach (var g in m.goals) g.have = Missions.Count(map, g.what);
            StorylineKit.Accepted(P, Story(m), m, map, null, Silver(m, Story(m)));
            return true;
        }

        public override void Check(Mission m, Map map, int now)
        {
            var s = Story(m);
            if (s == null || m.goals.Count == 0)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            var g = m.goals[0];
            g.have = Missions.Count(map, g.what);
            StorylineKit.Remind(P, s, m, map, now, g.count.ToString());
            if (g.have >= g.count)
            {
                StorylineRound3.Collect(map, s.giver, g.what, g.count, 0);
                Missions.Goodwill(m, m.goodwill);
                End(m, MissionState.Done, "paid", null, null, g.count.ToString());
                return;
            }
            if (now < m.deadline) return;
            End(m, MissionState.Failed, "unpaid", null, null, g.count.ToString());
        }

        public override string Status(Mission m) =>
            "CC_R10Q_Deserter_FineStatus".Translate((m.goals.FirstOrDefault()?.have ?? 0).Named("HAVE"), (m.goals.FirstOrDefault()?.count ?? 0).Named("COUNT")).Resolve();

        public string DebugNow(Mission m, Map map)
        {
            m.deadline = Find.TickManager.TicksGame;
            return "the day is now: judged as the stores stand.";
        }
    }

    // ===================== Part 3: the oath =====================

    /// <summary>
    /// The deserter, pardoned or with the fine paid, comes back and asks to join the colony. Taken in, they come to the gate
    /// within the day and join. Turned down, they go their own way.
    /// </summary>
    public class HappeningWorker_R10QDeserterOath : HappeningWorker_StorylinePart, IStorylineDebugNow
    {
        protected override int Rating => 1;

        protected override bool Possible(Map map)
        {
            var x = Storylines.current?.x;
            return x != null && !x.Dead && !x.Discarded && !x.Spawned;
        }

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var s = Storylines.current;
            var map = ctx.map;
            if (s?.x == null || s.x.Dead || s.x.Discarded) return false;
            m.x = s.x;
            m.faction = s.giver;
            m.place = s.place;
            m.a = R10Q.Best(map, SkillDefOf.Social);
            if (m.a == null) return false;
            m.days = 1.5f;
            Fill(m, ctx);
            ctx.stranger = s.x;
            return true;
        }

        public override bool Start(Mission m, Map map)
        {
            m.due = Find.TickManager.TicksGame + Mathf.RoundToInt(Rand.Range(DeserterFlow.OathComeMinHours, DeserterFlow.OathComeMaxHours) * GenDate.TicksPerHour);
            StorylineKit.Accepted(P, Story(m), m, map, null);
            return true;
        }

        public override void Check(Mission m, Map map, int now)
        {
            var s = Story(m);
            var x = m.x;
            if (s == null || x == null || x.Dead || x.Discarded)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            if (now < m.due) return;
            if (MapFacts.ThreatOn(map) && now < m.deadline) return;
            if (!Arrivals.Join(x, map, PeoplesD.GateSpot(map)))
            {
                End(m, MissionState.Failed, StorylineMath.Ended);
                return;
            }
            s.x = null;
            Say(x, m, "joined");
            End(m, MissionState.Done, "joined", new LookTargets(x), x.LabelShort);
        }

        public override LookTargets Targets(Mission m) => m.x != null && m.x.Spawned ? new LookTargets(m.x) : LookTargets.Invalid;

        public override string Status(Mission m) =>
            "CC_R10Q_Deserter_OathStatus".Translate((m.x?.LabelShort ?? "?").Named("NAME"), TextUtil.DaysString(Mathf.Max(0, m.due - Find.TickManager.TicksGame)).Named("DAYS")).Resolve();

        public string DebugNow(Mission m, Map map)
        {
            m.due = Find.TickManager.TicksGame;
            return "the deserter comes to the gate now.";
        }
    }
}
