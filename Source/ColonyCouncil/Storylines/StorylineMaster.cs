using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // S13, the master's last work (content round 10: docs/content-round-10-quests.md; the rules in Flows/MasterFlow.cs, the
    // words in Defs/MissionDefs/Rimfolk_Round10_Storylines.xml and Defs/StorylineDefs/Rimfolk_Round10_Storylines.xml). An old
    // master carver of a people at peace with the colony (the artisans first). Part 1: the master stays three or four days as
    // the colony's guest and carves at its art bench a few hours each day (a block of their own: wood for a tribe, stone for
    // the old ages, metal for the modern), and the colony's carvers may work beside them and learn (the game's own learning in
    // Artistic, part of their art work). At the end the master leaves the piece (excellent, now and then a masterwork, with the
    // master's name on it) and a card asks: keep it, or send it to their people's hall (their people come for it). Part 2, if
    // someone learned: the master asks to see a piece of that carver's own, good or better; their people come for it and pay its
    // worth. Part 3, a season later: the master has put the chisel down for good and comes once more with one or two of their
    // people, bringing a last small piece of theirs for the colony, and spends an evening with its carvers (the pupil learning
    // the last of it when the two sit together). Nobody learned, or nothing made: the master simply goes home.

    /// <summary>The master's last work beyond its parts: who asks, the master's block, the endings.</summary>
    public class R10QMasterRules : StorylineRules
    {
        public override string Kind => MasterFlow.Key;

        public override Faction Giver(Map map) =>
            Arrivals.Friendly(f => VarietyUtil.OnGoodTerms(f) && Peoples.CallingOf(f) == PeoplesMath.Artisans && LivingEvents.TownOf(f, map) != null)
            ?? Arrivals.Friendly(f => VarietyUtil.OnGoodTerms(f) && LivingEvents.TownOf(f, map) != null);

        /// <summary>The master's own block by their people's age: wood for a tribe, marble (or any stone's blocks) for the middle ages and the Empire, steel for the rest.</summary>
        public static ThingDef Block(Faction f)
        {
            int age = HomeQuests.AgeOf(f);
            if (Ages.IsEmpire(f) || age == HomeQuestsMath.Medieval)
                return DefDatabase<ThingDef>.GetNamedSilentFail("BlocksMarble") ?? ThingDefOf.BlocksGranite ?? ThingDefOf.WoodLog;
            if (age <= HomeQuestsMath.Tribal) return ThingDefOf.WoodLog;
            return ThingDefOf.Steel;
        }

        /// <summary>A work of art in that block: the game's large sculpture, else its small one, else any art the block makes.</summary>
        public static ThingDef ArtDef(ThingDef block, bool large)
        {
            bool Fits(ThingDef d) => d != null && d.Minifiable && d.HasComp(typeof(CompArt)) && d.MadeFromStuff && block?.stuffProps?.categories != null
                                     && d.stuffCategories != null && d.stuffCategories.Any(c => block.stuffProps.categories.Contains(c));
            foreach (var n in large ? new[] { "SculptureLarge", "SculptureSmall" } : new[] { "SculptureSmall", "SculptureLarge" })
            {
                var d = DefDatabase<ThingDef>.GetNamedSilentFail(n);
                if (Fits(d)) return d;
            }
            return DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(Fits);
        }

        /// <summary>A piece of the master's: of their block, excellent or a masterwork, their name on it, packed to carry.</summary>
        public static Thing Piece(ThingDef block, bool large, bool masterwork, Pawn master)
        {
            var def = ArtDef(block, large);
            if (def == null) return null;
            try
            {
                var t = ThingMaker.MakeThing(def, block);
                t.TryGetComp<CompQuality>()?.SetQuality(masterwork ? QualityCategory.Masterwork : QualityCategory.Excellent, ArtGenerationContext.Outsider);
                if (master != null) t.TryGetComp<CompArt>()?.JustCreatedBy(master);
                return MinifyUtility.MakeMinified(t);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("storyline: the master's piece", e);
                return null;
            }
        }

        /// <summary>The carver of the colony who worked longest beside the master ("thingID:ticks" in the storyline's list), or null.</summary>
        public static Pawn Pupil(Storyline s, Map map)
        {
            if (s == null || map == null || s.amount <= 0) return null;
            return map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => p.thingIDNumber == s.amount && !p.Dead);
        }

        public override bool Ending(Storyline s, string key, Map map, HappeningContext ctx)
        {
            switch (key)
            {
                case "heir":
                    FactionMemory.Note(s.giver, "taught", Storylines.Label(s));
                    return true;
                case "remembered":
                    FactionMemory.Note(s.giver, "welcomed", Storylines.Label(s));
                    return true;
                case "refused":
                    StoryChains.Goodwill(s.giver, MasterFlow.RefusedGoodwill, GoodwillWhy.Of(GoodwillReasonMath.TurnedAway));
                    FactionMemory.Note(s.giver, "refused", Storylines.Label(s));
                    return true;
                case "harmed":
                    FactionMemory.Note(s.giver, "prisonerDied", Storylines.Label(s));
                    return true;
            }
            return true;
        }

        /// <summary>Their people at war with the colony or gone: whoever of theirs is here goes home.</summary>
        public override void Gone(Storyline s, Map map)
        {
            var here = new[] { s.x, s.y }.Concat(s.group).Where(p => p != null && p.Spawned && p.Map == map && p.Faction != Faction.OfPlayer && !p.HostileTo(Faction.OfPlayer)).ToList();
            if (here.Count > 0) Arrivals.SendAway(here);
        }
    }

    // ===================== Part 1: the master's stay =====================

    /// <summary>
    /// The old master stays three or four days as the colony's guest and carves at its art bench each day from eight, a few
    /// hours, the colony's carvers working beside them when they can (their art work). At the end the master leaves the piece
    /// by the bench and the card asks whether it stays at the colony or goes to their people's hall. The stay's outcome is how
    /// much the colony's carvers learned: taught (six hours or more beside the master), watched (two or more), or alone.
    /// </summary>
    public class HappeningWorker_R10QMasterStay : HappeningWorker_StorylineHost, IStorylineDebugNow
    {
        public const string Card = "Rimfolk_R10Q_MasterGift";

        protected override int Rating => 2;

        protected override bool Possible(Map map) =>
            Storylines.Rules(MasterFlow.Key).Giver(map) != null && R10Q.Bench(map, null, R10Q.IsArtBench) != null
            && StorytellerEvents.Adults(map).Any(p => !p.WorkTagIsDisabled(WorkTags.Artistic));

        /// <summary>The master carving at a bench on this map now, with the bench and the stay's mission; null when not.</summary>
        public static Pawn Carving(Map map, out Thing bench, out Mission mission)
        {
            bench = null;
            mission = null;
            if (map == null) return null;
            foreach (var m in Missions.All)
            {
                if (!m.Open || m.state != MissionState.Active || m.stage != 1 || !(Missions.Worker(m) is HappeningWorker_R10QMasterStay) || m.Map != map) continue;
                var x = m.x;
                if (x == null || !x.Spawned || x.Map != map || x.CurJobDef != R10QDefOf.Rimfolk_R10Q_Carve) continue;
                bench = x.CurJob?.targetA.Thing;
                mission = m;
                return bench != null ? x : null;
            }
            return null;
        }

        /// <summary>A stint of a carver beside the master counted, for them and in all (the storyline's list, "thingID:ticks").</summary>
        public static void Watched(Pawn p, int delta)
        {
            var master = Carving(p?.Map, out _, out var m);
            var s = m == null ? null : Storylines.OfMission(m.id);
            if (master == null || s == null) return;
            s.goalB += delta;
            string key = p.thingIDNumber + ":";
            int i = s.wet.FindIndex(w => w.StartsWith(key));
            int before = i >= 0 && int.TryParse(s.wet[i].Substring(key.Length), out int t) ? t : 0;
            string now = key + (before + delta);
            if (i >= 0) s.wet[i] = now;
            else s.wet.Add(now);
        }

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var s = Storylines.making;
            var map = ctx.map;
            var f = Storylines.Rules(MasterFlow.Key).Giver(map);
            if (s == null || f == null) return false;
            var master = Make(f, new FloatRange(64f, 82f));
            if (master == null) return false;
            var block = R10QMasterRules.Block(f);
            if (block == null || R10QMasterRules.ArtDef(block, true) == null) return false;
            s.giver = f;
            s.x = master;
            s.xName = master.LabelShort;
            s.place = LivingEvents.TownOf(f, map) ?? f.Name;
            s.what = block.defName;
            s.tale = ("CC_R10Q_Master_Block_" + (Ages.IsEmpire(f) ? "empire" : Ages.Tag(Ages.Of(f)))).Translate().Resolve();
            s.goalB = 0;
            s.wet.Clear();
            m.x = master;
            m.faction = f;
            m.place = s.place;
            m.a = R10Q.Best(map, SkillDefOf.Artistic);
            if (m.a == null) return false;
            m.wait = Rand.Range(0.3f, 0.7f);
            m.days = m.wait + Rand.Range(MasterFlow.StayMinDays, MasterFlow.StayMaxDays);
            m.goodwill = MasterFlow.StayGoodwill;
            m.penalty = 8;
            Fill(m, ctx);
            ctx.stranger = master;
            ctx.tale = s.tale;
            return true;
        }

        public override bool Start(Mission m, Map map)
        {
            if (!base.Start(m, map)) return false;
            StorylineKit.Accepted(P, Story(m), m, map, null);
            return true;
        }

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
                    var bench = R10Q.Bench(map, null, R10Q.IsArtBench);
                    var spot = bench != null ? bench.InteractionCell : PeoplesD.GateSpot(map) ?? IntVec3.Invalid;
                    if (!Arrive(m, map, spot.IsValid ? spot : (IntVec3?)null, (m.deadline - now) / (float)GenDate.TicksPerHour + 8f))
                    {
                        End(m, MissionState.Failed, StorylineMath.Ended);
                        return;
                    }
                    m.stage = 1;
                    m.lastLook = now;
                    m.lacks = 0;
                    s.baseA = -1;
                    Note(m, map, "came", new LookTargets(x));
                    return;
                }
                case 1:
                    Carve(m, s, map, now);
                    if (Stay(m, map, now, s.xName ?? x.LabelShort)) return;
                    Finished(m, s, map, now);
                    return;
                default:
                    // Waiting for the colony's answer, still the colony's guest; a card lost without one keeps the piece here.
                    m.lacks |= (int)Tend(m, map);
                    if (!StorylineKit.CardOut(s) && now - m.lastLook > GenDate.TicksPerHour * 2) Answered(m, s, StorylineKit.Context(s, m, map), 0, true);
                    return;
            }
        }

        /// <summary>Each day from eight in the morning: a few hours at the colony's art bench, once a day, when the master is free and rested.</summary>
        private static void Carve(Mission m, Storyline s, Map map, int now)
        {
            var p = m.x;
            int day = now / GenDate.TicksPerDay;
            int hour = GenLocalDate.HourOfDay(map);
            if (s.baseA == day || hour < MasterFlow.CarveFrom || hour >= MasterFlow.CarveTo || p == null || !p.Spawned || p.Map != map) return;
            if (!Hosting.Free(p) || (p.needs?.food?.CurLevelPercentage ?? 1f) < Hosting.EatBelow || Hosting.WantsSleep(p)) return;
            var bench = R10Q.Bench(map, p, R10Q.IsArtBench);
            if (bench == null) return;
            s.baseA = day;
            var j = JobMaker.MakeJob(R10QDefOf.Rimfolk_R10Q_Carve, bench);
            j.count = Mathf.RoundToInt(MasterFlow.CarveHoursPerDay * GenDate.TicksPerHour);
            j.thingDefToCarry = DefDatabase<ThingDef>.GetNamedSilentFail(s.what);
            p.jobs.StartJob(j, JobCondition.InterruptForced, null, false, true);
            if (s.goalA == 0)
            {
                s.goalA = 1;
                StorylineKit.Say(p, m.def, s, m, "carving");
            }
        }

        /// <summary>The stay is over: the piece set down by the bench, the pupil remembered, and the card asked.</summary>
        private void Finished(Mission m, Storyline s, Map map, int now)
        {
            var x = m.x;
            var block = DefDatabase<ThingDef>.GetNamedSilentFail(s.what) ?? ThingDefOf.WoodLog;
            var piece = R10QMasterRules.Piece(block, true, Rand.Chance(MasterFlow.MasterworkChance), x);
            var bench = R10Q.Bench(map, null, R10Q.IsArtBench);
            var at = bench != null ? bench.InteractionCell : x != null && x.Spawned ? x.Position : DropCellFinder.TradeDropSpot(map);
            if (piece != null && GenPlace.TryPlaceThing(piece, at, map, ThingPlaceMode.Near, out var placed))
            {
                s.thing = placed ?? piece;
                // The last chips swept off the finished piece: Quiet Wonders' chips of its block, the game's dust where it is off.
                if (!QWSweep.Wreck(map, s.thing.Position, block, 0.4f)) FleckMaker.ThrowDustPuff(s.thing.TrueCenter(), map, 0.6f);
            }
            if (m.misses > 0) s.Set("poorly");
            // The carver who worked longest beside the master.
            int best = 0;
            foreach (var w in s.wet)
            {
                var bits = w.Split(':');
                if (bits.Length == 2 && int.TryParse(bits[0], out int id) && int.TryParse(bits[1], out int ticks) && ticks > best)
                {
                    var p = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(c => c.thingIDNumber == id);
                    if (p == null) continue;
                    best = ticks;
                    s.amount = id;
                    s.name = p.LabelShort;
                }
            }
            m.stage = 2;
            m.lastLook = now;
            if (s.thing == null)
            {
                Answered(m, s, StorylineKit.Context(s, m, map), 0, true);
                return;
            }
            if (!StorylineKit.Ask(Card, s, m, map, c => c.count = Mathf.RoundToInt(s.goalB / (float)GenDate.TicksPerHour))) Answered(m, s, StorylineKit.Context(s, m, map), 0, true);
        }

        public override void Answered(Mission m, Storyline s, HappeningContext ctx, int option, bool byDefault)
        {
            if (m.stage != 2) return;
            var map = m.Map;
            var x = m.x;
            m.stage = 3;
            var piece = s.thing;
            if (option == 1 && piece != null && !piece.Destroyed)
            {
                // To their people's hall: their people come for it; with nobody to send, the master carries it home.
                s.Set("sent");
                bool sent = piece.Spawned && Couriers.CollectThings(map, new List<Thing> { piece }, s.giver, null);
                if (!sent && piece.Spawned && x != null && x.Spawned)
                {
                    piece.DeSpawn();
                    if (!x.inventory.innerContainer.TryAdd(piece)) piece.Destroy();
                }
                Missions.Goodwill(m, MasterFlow.SentGoodwill);
                FactionMemory.Note(s.giver, "gaveGift", Storylines.Label(s));
            }
            else
            {
                s.Set("kept");
                Missions.Goodwill(m, m.goodwill);
            }
            FactionMemory.Note(s.giver, "taught", Storylines.Label(s));
            string how = MasterFlow.Teaching(s.goalB / (float)GenDate.TicksPerHour);
            if (how == "alone") s.amount = 0;
            StorylineKit.Say(x, def, s, m, how);
            if (map != null) SeeOff(m, map);
            End(m, MissionState.Done, how, piece != null && piece.Spawned ? new LookTargets(piece) : null);
        }

        public override void Describe(Mission m, Storyline s, string choice, HappeningContext ctx, ImpactSheet sheet)
        {
            switch (choice)
            {
                case "keep":
                    sheet.Play("CC_R10Q_Master_ImpactKeep".Translate().Resolve(), "CC_R10Q_Master_ImpactKeepBrief".Translate().Resolve());
                    sheet.Goodwill(s.giver, m.goodwill);
                    break;
                case "send":
                    sheet.Play("CC_R10Q_Master_ImpactSend".Translate().Resolve(), "CC_R10Q_Master_ImpactSendBrief".Translate().Resolve());
                    sheet.Goodwill(s.giver, MasterFlow.SentGoodwill);
                    break;
            }
        }

        public override string Status(Mission m)
        {
            var s = Story(m);
            if (s == null) return null;
            if (m.stage == 0) return "CC_R10Q_Master_Coming".Translate((s.xName ?? "?").Named("NAME"), TextUtil.DaysString(Mathf.Max(0, m.due - Find.TickManager.TicksGame)).Named("DAYS")).Resolve();
            return "CC_R10Q_Master_Watched".Translate(Mathf.RoundToInt(s.goalB / (float)GenDate.TicksPerHour).Named("HOURS"), Mathf.RoundToInt(MasterFlow.TaughtHours).Named("TAUGHT")).Resolve() + " "
                   + MealsText(m);
        }

        public string DebugNow(Mission m, Map map)
        {
            var s = Story(m);
            if (m.stage == 0)
            {
                m.due = Find.TickManager.TicksGame;
                return "the master comes now.";
            }
            if (m.stage == 1)
            {
                if (s != null) s.baseA = -1;
                m.deadline = Find.TickManager.TicksGame;
                return "the stay ends at the next look (today's carving given first).";
            }
            return "waiting for the card's answer.";
        }
    }

    // ===================== Part 2: a piece of the pupil's own =====================

    /// <summary>
    /// The master asks to see a piece by the colony's carver who worked beside them: a work of art with that carver's name on
    /// it, good or better, packed to carry and not forbidden, within eight to ten days. Their people come for it and pay its
    /// worth (a quarter more for an excellent one).
    /// </summary>
    public class HappeningWorker_R10QMasterTest : HappeningWorker_StorylinePart, IStorylineDebugNow
    {
        protected override int Rating => 2;

        protected override bool Possible(Map map) => Storylines.current?.giver != null && R10QMasterRules.Pupil(Storylines.current, map) != null;

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var s = Storylines.current;
            var map = ctx.map;
            var pupil = R10QMasterRules.Pupil(s, map);
            if (s?.giver == null || pupil == null) return false;
            s.name = pupil.LabelShort;
            m.a = pupil;
            m.faction = s.giver;
            m.place = s.place;
            m.x = s.x != null && !s.x.Dead && !s.x.Discarded ? s.x : null;
            m.days = Rand.Range(MasterFlow.TestMinDays, MasterFlow.TestMaxDays);
            m.goodwill = MasterFlow.TestGoodwill;
            m.penalty = 4;
            Fill(m, ctx);
            ctx.a = pupil;
            if (m.x != null) ctx.stranger = m.x;
            return true;
        }

        public override bool Start(Mission m, Map map)
        {
            StorylineKit.Accepted(P, Story(m), m, map, null);
            return true;
        }

        /// <summary>The pupil's name as a piece's author would carry it.</summary>
        private static bool By(CompArt art, Pawn pupil)
        {
            if (art == null || pupil?.Name == null) return false;
            string author = art.AuthorName.RawText?.StripTags() ?? "";
            return author.Length > 0 && (author == pupil.Name.ToStringFull || author == pupil.LabelShort);
        }

        /// <summary>The pupil's best piece ready to hand over (packed, not forbidden, not about to be placed), and its quality.</summary>
        public static Thing Best(Map map, Pawn pupil, out QualityCategory q)
        {
            q = QualityCategory.Awful;
            Thing best = null;
            if (map == null || pupil == null) return null;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing))
            {
                if (!t.Spawned || t.IsForbidden(Faction.OfPlayer) || !(t is MinifiedThing mt) || InstallBlueprintUtility.ExistingBlueprintFor(t) != null) continue;
                var inner = mt.InnerThing;
                if (!By(inner?.TryGetComp<CompArt>(), pupil) || !inner.TryGetQuality(out var tq)) continue;
                if (best == null || tq > q)
                {
                    best = t;
                    q = tq;
                }
            }
            return best;
        }

        public override void Check(Mission m, Map map, int now)
        {
            var s = Story(m);
            if (s == null)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            var pupil = m.a;
            if (m.stage == 0)
            {
                if (pupil == null || pupil.Dead || pupil.Faction != Faction.OfPlayer)
                {
                    End(m, MissionState.Failed, StorylineMath.Ended);
                    return;
                }
                StorylineKit.Remind(P, s, m, map, now);
                var piece = Best(map, pupil, out var q);
                string how = piece == null ? "none" : MasterFlow.TestOutcome((int)q);
                if (how != "none")
                {
                    m.thing = piece;
                    m.lacks = (int)q;
                    m.stage = 1;
                    m.lastLook = now;
                    m.reward = MasterFlow.TestPay(piece.MarketValue, how == "fine");
                    piece.SetForbidden(true, false);
                    Note(m, map, "ready", new LookTargets(piece), MessageTypeDefOf.PositiveEvent, null, m.reward.ToString());
                    if (!Couriers.CollectThings(map, new List<Thing> { piece }, s.giver, Couriers.Make(ThingDefOf.Silver, m.reward))) Handed(m, s, map, true);
                    return;
                }
                if (now < m.deadline) return;
                Missions.Goodwill(m, -m.penalty);
                End(m, MissionState.Failed, "none");
                return;
            }
            var t = m.thing;
            if (t == null || t.Destroyed || HomeQuests.HeldBy(t, s.giver) || !HomeQuests.OnMap(t, map)) Handed(m, s, map, false);
            else if (now - m.lastLook > GenDate.TicksPerDay * 3 / 2) Handed(m, s, map, true);
        }

        /// <summary>The piece is the master's now: the pay was carried in with their people, or is left at the gate now.</summary>
        private void Handed(Mission m, Storyline s, Map map, bool now)
        {
            if (now)
            {
                if (m.thing != null && !m.thing.Destroyed) m.thing.Destroy();
                Couriers.PaySilver(map, DropCellFinder.TradeDropSpot(map), m.reward, s.giver);
            }
            string how = MasterFlow.TestOutcome(m.lacks);
            s.Set(how);
            Missions.Goodwill(m, m.goodwill);
            End(m, MissionState.Done, how, null, m.a?.LabelShort, m.reward.ToString());
        }

        protected override string Silver(Mission m, Storyline s) => m?.reward.ToString();

        /// <summary>Left with the colony when the part ends some other way: the piece is the colony's again.</summary>
        public override void Release(Mission m)
        {
            if (m.thing != null && m.thing.Spawned && m.state != MissionState.Done) m.thing.SetForbidden(false, false);
        }

        public override LookTargets Targets(Mission m) => m.thing != null && m.thing.Spawned ? new LookTargets(m.thing) : m.a != null && m.a.Spawned ? new LookTargets(m.a) : LookTargets.Invalid;

        public override string Status(Mission m) =>
            m.stage == 0
                ? "CC_R10Q_Master_TestStatus".Translate((m.a?.LabelShort ?? "?").Named("NAME")).Resolve()
                : "CC_R10Q_Master_TestCollect".Translate((m.faction?.Name ?? "?").Named("FACTION")).Resolve();

        public string DebugNow(Mission m, Map map)
        {
            m.deadline = Find.TickManager.TicksGame;
            return "the days are up at the next look: judged as the pupil's pieces stand.";
        }
    }

    // ===================== Part 3: the master's last visit =====================

    /// <summary>
    /// A season later the master has put the chisel down for good, too old now to carve, and comes to the colony once more
    /// with one or two of their people, bringing a last small piece of theirs for it; they stay the evening and the night as
    /// the colony's guests. If the pupil's piece was a fine one, the master sits with the pupil that evening and shows them the
    /// last of it (the game's own learning in Artistic). Their people come alone if the master can no longer travel.
    /// </summary>
    public class HappeningWorker_R10QMasterLegacy : HappeningWorker_StorylineHost, IStorylineDebugNow
    {
        protected override int Rating => 1;

        /// <summary>What the master shows the pupil that evening (experience in Artistic).</summary>
        public const float HeirXp = 4000f;

        protected override bool Possible(Map map) => Storylines.current?.giver != null;

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var s = Storylines.current;
            var map = ctx.map;
            if (s?.giver == null) return false;
            var master = s.x != null && !s.x.Dead && !s.x.Discarded && !s.x.Spawned && s.x.Faction == s.giver ? s.x : null;
            int n = MasterFlow.Mourners(Rand.Value) - (master != null ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                var p = Make(s.giver, new FloatRange(20f, 55f));
                if (p != null) m.group.Add(p);
            }
            m.x = master ?? m.group.FirstOrDefault();
            if (m.x == null) return false;
            if (master == null)
            {
                m.group.Remove(m.x);
                s.Set("noMaster");
            }
            m.faction = s.giver;
            m.place = s.place;
            m.a = R10QMasterRules.Pupil(s, map) ?? R10Q.Best(map, SkillDefOf.Artistic);
            if (m.a == null) return false;
            m.wait = Rand.Range(0.3f, 0.8f);
            m.days = m.wait + 1.5f;
            m.goodwill = MasterFlow.LegacyGoodwill;
            m.penalty = 6;
            Fill(m, ctx);
            ctx.stranger = m.x;
            return true;
        }

        public override bool Start(Mission m, Map map)
        {
            if (!base.Start(m, map)) return false;
            StorylineKit.Accepted(P, Story(m), m, map, null);
            return true;
        }

        public override void Check(Mission m, Map map, int now)
        {
            var s = Story(m);
            var x = m.x;
            if (s == null || x == null)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            if (m.stage >= 1 && Harmed(m))
            {
                Missions.Goodwill(m, -m.penalty * 2);
                End(m, MissionState.Failed, StorylineMath.Ended);
                return;
            }
            switch (m.stage)
            {
                case 0:
                {
                    Remind(m, map, now);
                    if (now < m.due) return;
                    var spot = map.gatherSpotLister.activeSpots.FirstOrDefault()?.parent?.Position ?? Hosting.Spot(Beds(m, map), map);
                    if (!Arrive(m, map, spot.IsValid ? spot : (IntVec3?)null, (m.deadline - now) / (float)GenDate.TicksPerHour + 6f))
                    {
                        End(m, MissionState.Failed, StorylineMath.Ended);
                        return;
                    }
                    m.stage = 1;
                    m.lastLook = now;
                    m.lacks = 0;
                    Gift(m, s, map);
                    Note(m, map, "came", Targets(m));
                    return;
                }
                default:
                    Heir(m, s, map);
                    if (Stay(m, map, now, s.xName ?? x.LabelShort)) return;
                    // The heir's ending only with the master here to see it: their people alone tell of an evening remembering them.
                    bool heir = MasterFlow.Heir(s.Has("fine"), s.Has("noMaster"));
                    Say(x, m, heir ? "heir" : "remembered");
                    SeeOff(m, map);
                    Missions.Goodwill(m, m.goodwill);
                    End(m, MissionState.Done, heir ? "heir" : "remembered", Targets(m), m.a?.LabelShort);
                    return;
            }
        }

        /// <summary>The master's last small piece, handed over at once by whoever of them is here.</summary>
        private static void Gift(Mission m, Storyline s, Map map)
        {
            var block = DefDatabase<ThingDef>.GetNamedSilentFail(s.what) ?? ThingDefOf.WoodLog;
            var master = s.Has("noMaster") ? null : s.x;
            var piece = R10QMasterRules.Piece(block, false, s.Has("fine"), master);
            if (piece == null) return;
            var near = m.x != null && m.x.Spawned ? m.x.Position : DropCellFinder.TradeDropSpot(map);
            if (!Couriers.Deliver(map, new List<Thing> { piece }, s.giver, near, m.x)) GenPlace.TryPlaceThing(piece, near, map, ThingPlaceMode.Near);
        }

        /// <summary>With a fine piece seen, the master sits with the pupil that evening and shows them the last of it (when the two are together).</summary>
        private static void Heir(Mission m, Storyline s, Map map)
        {
            var master = m.x;
            var pupil = R10QMasterRules.Pupil(s, map);
            if (!s.Has("fine") || s.Has("noMaster") || s.Has("shown") || master == null || pupil == null || !master.Spawned) return;
            int id = m.id;
            Together.When("r10q-master-" + id, pupil, master, () =>
            {
                if (s.Has("shown")) return;
                s.Set("shown");
                pupil.skills?.Learn(SkillDefOf.Artistic, HeirXp, true);
                // together: the two sat down side by side; the master's word to the pupil, the pupil's back.
                StorylineKit.Say(master, m.def, s, m, "shown");
            }, 18f, 0.5f);
        }

        public override string Status(Mission m)
        {
            var s = Story(m);
            if (s == null) return null;
            if (m.stage == 0) return "CC_R10Q_Master_LegacyComing".Translate((m.x?.LabelShort ?? "?").Named("NAME"), TextUtil.DaysString(Mathf.Max(0, m.due - Find.TickManager.TicksGame)).Named("DAYS")).Resolve();
            return MealsText(m);
        }

        public string DebugNow(Mission m, Map map)
        {
            if (m.stage == 0) m.due = Find.TickManager.TicksGame;
            else m.deadline = Find.TickManager.TicksGame;
            return m.stage == 0 ? "they come now." : "the evening is over at the next look.";
        }
    }
}
