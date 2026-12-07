using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    // Answers that send a few people out to do something together, each on a job of their own (never in a lord, so
    // nothing here keeps anyone from the game's own gatherings and rituals): a work party, a walk together, a vigil,
    // a search, an errand to carry something out, a hunt. Like the gatherings and visits (PlayOutEffects.cs) they wait
    // for their hours, for danger to pass and for people to be free; nobody is called from eating, sleeping, a sickbed
    // or work they were ordered to do; any danger, drafting or pressing need ends it for them. The engine is
    // PlayGroups.cs.

    /// <summary>
    /// The shared part of a work party, a walk, a vigil and a search: who may go (the effect's target; A unless given),
    /// how many go (<see cref="count"/>; the kind's own number unless given, never more than eight), who leads it
    /// (<see cref="organizer"/>, A unless given, when they're among those going), and what's said now and then while
    /// it goes on (<see cref="lines"/>, then <see cref="pool"/>, else the kind's own lines).
    /// </summary>
    public abstract class DilemmaEffect_Group : DilemmaEffect_PlayOut
    {
        /// <summary>How many go: the effect's number, else the kind's own, never more than eight, nor more than there are.</summary>
        protected virtual int Going(int there) => Math.Min(there, Math.Min(PlayOutMath.MaxGroup, count > 0 ? count : DefaultCount));

        public int count;
        public PlayWho organizer = PlayWho.A;
        public string pool;
        [MustTranslate] public List<string> lines;

        protected virtual int DefaultCount => 3;

        protected virtual bool Long => false;

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            var who = Everyone(ctx);
            if (who.Count == 0) return false;
            var lead = PlayOuts.Who(organizer, ctx);
            // The one who leads it goes first, when they're among those it's for.
            if (lead != null && who.Remove(lead)) who.Insert(0, lead);
            else lead = null;
            p.invited = who;
            p.organizer = lead;
            // The answer's own people (A, B) hold their good moods until it's done; for a party of the colony, where
            // only some go, everyone has theirs at once.
            if (target == DilemmaTarget.A || target == DilemmaTarget.B || target == DilemmaTarget.AAndB || target == DilemmaTarget.X) p.named = who.ToList();
            p.count = Math.Min(PlayOutMath.MaxGroup, count > 0 ? count : DefaultCount);
            p.durationTicks = PlayOutMath.DurationTicks(PlayOutMath.CapHours(duration.RandomInRange, Long));
            p.pool = pool;
            p.lines = lines?.Where(l => !l.NullOrEmpty()).Select(ctx.Format).ToList() ?? new List<string>();
            p.place = (ctx as HappeningContext)?.place;
            p.seed = Rand.Range(0, 360);
            return true;
        }
    }

    /// <summary>
    /// A work party: a few of those it's for (the colony unless given; three unless <see cref="DilemmaEffect_Group.count"/>
    /// says) do the colony's own work together with the game's own jobs, in the order of <see cref="tasks"/> (cleaning,
    /// then hauling, unless given): filth in the home area, things lying about, damaged buildings, blueprints and
    /// frames, the dead, snow, sowing, the harvest, plants marked for cutting, the woodpile, stone, the roofs' gaps. Only
    /// what really needs doing, and only work they're able for; the nearest to <see cref="at"/> or <see cref="near"/>
    /// first (a place, such as the dining room after a feast), else to the middle of the colony. Nothing to do: it waits,
    /// then falls through.
    /// </summary>
    public class DilemmaEffect_WorkParty : DilemmaEffect_Group
    {
        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label)
        {
            var who = Everyone(ctx);
            int n = Going(who.Count);
            if (n == 0) return;
            var work = (tasks.NullOrEmpty() ? new List<WorkTask> { WorkTask.Clean, WorkTask.Haul } : tasks.Distinct().ToList())
                .Select(t => ("CC_Impact_Task_" + t).Translate().Resolve()).ToList();
            sheet.Play("CC_Impact_WorkParty".Translate(label, n, TextUtil.JoinAnd(work), DilemmaImpact.When(hours), DilemmaImpact.Hours(duration)).Resolve(), label);
        }

        public List<WorkTask> tasks;
        public List<PlaySpot> near;
        /// <summary>The work is looked for round a place the words name: "butcher" (the butcher's table), "storeroom" (the biggest stockpile).</summary>
        public string at;

        public DilemmaEffect_WorkParty()
        {
            target = DilemmaTarget.Colony;
            duration = new FloatRange(1.5f, 2.5f);
            hours = new IntRange(6, 20);
        }

        protected override PlayKind Kind => PlayKind.WorkParty;

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            if (!base.Fill(p, ctx)) return false;
            p.tasks = tasks.NullOrEmpty() ? new List<WorkTask> { WorkTask.Clean, WorkTask.Haul } : tasks.Distinct().ToList();
            p.spots = near?.ToList() ?? new List<PlaySpot>();
            p.mode = at;
            return true;
        }
    }

    /// <summary>
    /// A walk together: those it's for (the colony unless given; six unless the count says) gather at a gather spot or
    /// in the open, walk out together to <see cref="to"/> (a grave, the gate, the fields, the water, the camp, the
    /// event's place, or a long way out, by default), stay a while, and walk back. A funeral procession, beating the
    /// bounds, seeing someone off to the road, a walk out to look at something.
    /// </summary>
    public class DilemmaEffect_Procession : DilemmaEffect_Group
    {
        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label)
        {
            int n = Going(Everyone(ctx).Count);
            if (n == 0) return;
            if (PlayRoutes.Known(route))
            {
                sheet.Play(("CC_Impact_Route_" + route).Translate(label, n, DilemmaImpact.When(hours), DilemmaImpact.Hours(duration)).Resolve(), label);
                return;
            }
            sheet.Play("CC_Impact_Procession".Translate(label, n, DilemmaImpact.Spot(to, ctx), DilemmaImpact.When(hours), DilemmaImpact.Hours(duration)).Resolve(), label);
        }

        public PlaySpot to = PlaySpot.Walk;
        /// <summary>
        /// Round from stop to stop instead of out to one place (PlayRoutes.cs): "bounds", the colony's edge walked from
        /// one turn to the next; "bounds-stones", a stone set at each turn (or found where one was set before); "hives",
        /// from one of the colony's beehives to the next.
        /// </summary>
        public string route;

        public DilemmaEffect_Procession()
        {
            target = DilemmaTarget.Colony;
            duration = new FloatRange(1.5f, 2f);
            hours = new IntRange(7, 19);
        }

        protected override PlayKind Kind => PlayKind.Procession;

        protected override int DefaultCount => 6;

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            if (!base.Fill(p, ctx)) return false;
            p.to = to;
            p.other = ctx.stranger;
            if (PlayRoutes.Known(route))
            {
                p.mode = route;
                p.to = PlaySpot.Walk;
            }
            return true;
        }
    }

    /// <summary>
    /// A vigil: those it's for (A unless given; up to three) keep watch quietly at <see cref="to"/> (a grave unless
    /// given; the gate, the fields, a fire, the event's place) or at someone's side (<see cref="to"/> Person, with
    /// <see cref="whom"/>: A unless given), through the evening and into the night unless other hours are given. Each
    /// stays until it's over, or until hunger or tiredness sends them off (a vigil isn't kept at the cost of collapsing).
    /// With <see cref="patrol"/>, a watch on the move: they walk the colony's edge from one look-out to the next (a night
    /// watch on the walls), carrying smoking torches with <see cref="torches"/>; with <see cref="untilDawn"/>, it's kept
    /// until first light, however long that is.
    /// </summary>
    public class DilemmaEffect_Vigil : DilemmaEffect_Group
    {
        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label)
        {
            var who = Everyone(ctx);
            Pawn o = null;
            if (to == PlaySpot.Person || to == PlaySpot.Stranger)
            {
                o = PlayOuts.Who(to == PlaySpot.Stranger ? PlayWho.X : whom, ctx);
                if (o == null || !DilemmaEffect_Visit.Here(o, ctx)) return;
                who.Remove(o);
            }
            int n = Going(who.Count);
            if (n == 0) return;
            string place = o != null ? DilemmaImpact.Spot(PlaySpot.Person, ctx, o) : DilemmaImpact.Spot(to, ctx);
            string how = untilDawn ? "CC_Impact_UntilDawn".Translate().Resolve() : DilemmaImpact.Hours(new FloatRange(PlayOutMath.CapHours(duration.min, true), PlayOutMath.CapHours(duration.max, true)));
            string names = n >= who.Count ? WhoOf(ctx, who) : n.ToString();
            sheet.Play((patrol && o == null ? "CC_Impact_Patrol" : "CC_Impact_Vigil").Translate(label, names, place, DilemmaImpact.When(hours), how).Resolve(), label);
            // A watch on the walls in a frost: what it can bring (Harm/ColdHurts.cs).
            if (patrol && o == null) ColdHurts.DescribeWatch(sheet, ctx?.map);
        }

        public PlaySpot to = PlaySpot.Grave;
        public PlayWho whom = PlayWho.A;
        public bool patrol;
        public bool torches;
        public bool untilDawn;

        public DilemmaEffect_Vigil()
        {
            duration = new FloatRange(4f, 6f);
            hours = new IntRange(19, 1);
        }

        protected override PlayKind Kind => PlayKind.Vigil;

        protected override bool Long => true;

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            if (!base.Fill(p, ctx)) return false;
            p.to = to;
            if (to == PlaySpot.Person || to == PlaySpot.Stranger)
            {
                var o = PlayOuts.Who(to == PlaySpot.Stranger ? PlayWho.X : whom, ctx);
                if (o == null || !DilemmaEffect_Visit.Here(o, ctx)) return false;
                // Nobody keeps watch at their own side.
                p.invited.Remove(o);
                p.named.Remove(o);
                if (p.organizer == o) p.organizer = null;
                if (p.invited.Count == 0) return false;
                p.other = o;
                p.to = PlaySpot.Person;
            }
            p.patrol = patrol && p.to != PlaySpot.Person;
            p.torches = torches && p.patrol;
            if (untilDawn) p.mode = PlayVigils.Dawn;
            return true;
        }
    }

    /// <summary>
    /// A search: a few of those it's for (A unless given; one unless the count says, never more than four) go out and
    /// look over places round the colony (or round the fields, or along the water, with <see cref="to"/>), each their own
    /// way. When they're back the find is given, at the feet of whoever found it: <see cref="thing"/>
    /// (<see cref="amount"/> of it), or things of the colony's own era worth <see cref="value"/> silver, or nothing
    /// (a search for herbs, for a lost child, whose end the answer already told).
    /// </summary>
    public class DilemmaEffect_Search : DilemmaEffect_Group
    {
        protected override int Going(int there) => Math.Min(base.Going(there), 4);

        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label)
        {
            int n = Going(Everyone(ctx).Count);
            if (n == 0) return;
            sheet.Play("CC_Impact_Search".Translate(label, n, DilemmaImpact.Spot(to, ctx), DilemmaImpact.When(hours), DilemmaImpact.Hours(duration)).Resolve(), label);
            if (thing != null && Era && amount.max > 0)
                sheet.Add(ImpactKind.Goods, 1, "CC_Impact_Find".Translate(DilemmaImpact.Range(Math.Max(1, amount.min), Math.Max(1, amount.max)), thing.label).Resolve(),
                    "CC_Impact_FindBrief".Translate(thing.label).Resolve(), "find|" + thing.defName);
            if (value.max > 0f)
                sheet.Add(ImpactKind.Goods, 1, "CC_Impact_FindValue".Translate(DilemmaImpact.Range((int)value.min, (int)value.max)).Resolve(),
                    "CC_Impact_FindValueBrief".Translate().Resolve(), "findvalue");
        }

        public PlaySpot to = PlaySpot.Walk;
        public ThingDef thing;
        public IntRange amount = new IntRange(0, 0);
        public FloatRange value = new FloatRange(0f, 0f);

        public DilemmaEffect_Search()
        {
            duration = new FloatRange(2f, 3f);
            hours = new IntRange(6, 18);
        }

        protected override PlayKind Kind => PlayKind.Search;

        protected override int DefaultCount => 1;

        private bool Era => thing == null || thing.techLevel == TechLevel.Undefined || thing.techLevel <= Avail.EffectiveTech;

        public override void Apply(DilemmaContext ctx)
        {
            PlayOut p = null;
            try
            {
                p = Create(ctx);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("play out search", e);
            }
            // Nothing set going (the setting off, nobody to send): what the answer promised is found all the same.
            if (p != null || ctx?.map == null) return;
            try
            {
                PlayGroups.Drop(ctx.map, Era ? thing : null, Math.Max(1, amount.RandomInRange), value.RandomInRange, DropCellFinder.TradeDropSpot(ctx.map));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("play out search find", e);
            }
        }

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            if (!base.Fill(p, ctx)) return false;
            p.count = Math.Min(p.count, 4);
            p.to = to;
            // Only what fits the colony's era: nothing from beyond what it knows is ever found.
            if (thing != null && (thing.techLevel == TechLevel.Undefined || thing.techLevel <= Avail.EffectiveTech))
            {
                p.thing = thing;
                p.amount = Math.Max(1, amount.RandomInRange);
            }
            p.findValue = Math.Max(0f, value.RandomInRange);
            return true;
        }
    }

    /// <summary>
    /// An errand: someone (<see cref="who"/>, A unless given; anyone free and able to carry if they aren't) takes real
    /// things from the stores and carries them out: to the visitor (X), if they're here; else to the gate, where someone
    /// of the people it's for waits to take it (a courier, Couriers/; with nobody to send, a rider or a cart, told only);
    /// or to the camp (<see cref="to"/> Camp). What goes, and how much, is as the answer's own taking
    /// was: <see cref="what"/> ("silver", "rawfood", "medicine", "meals", "wood", or a thing's defName; empty: the event's
    /// thing), <see cref="count"/> (else the letter's {COUNT}, or with <see cref="variant"/> the event's other number:
    /// the food or medicine its letter names besides a price) times <see cref="factor"/>, less the quartermaster's
    /// saving (<see cref="steward"/>), rounded to tens for a sum of silver the letter names (<see cref="tens"/>). The
    /// answer is greyed out without enough. What the carrier can't hold at once they come back for, load after load
    /// (a courier at the gate fetches the rest themselves). If it never happens, or with the setting off, what's still
    /// owed is taken from the stores at once, as always.
    /// </summary>
    public class DilemmaEffect_CarryOut : DilemmaEffect_PlayOut
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var map = ctx?.map ?? HappeningTracker.HomeMap();
            if (map == null) return;
            int need = Need(ctx);
            if (need <= 0) return;
            var def = Def(ctx);
            if (ifHave && PlayCarry.Have(map, what, def) < need) return;
            // Taken from the stores whether or not anyone carries it out.
            if (what == "silver") sheet.Silver(-need);
            else sheet.Goods(-1, PlayCarry.Label(what, def), need, what.NullOrEmpty() ? def?.defName : what);
            if (!PlayOuts.On) return;
            var carrier = PlayOuts.Who(who, ctx);
            string by = carrier != null && PlayOuts.OurPerson(carrier) ? carrier.LabelShort : "CC_Impact_Someone".Translate().Resolve();
            var x = toGroup ? (ctx as HappeningContext)?.group.FirstOrDefault(g => g != null && g.Spawned && g.Map == map) : ctx.stranger;
            string dest = to == PlaySpot.Camp ? DilemmaImpact.Spot(PlaySpot.Camp, ctx)
                : to == PlaySpot.Person ? DilemmaImpact.Spot(PlaySpot.Person, ctx, PlayOuts.Who(whom, ctx))
                : Receiver(x) != null ? x.LabelShort
                : DilemmaImpact.Spot(PlaySpot.Gate, ctx);
            string text = "CC_Impact_Carry".Translate(by, dest, DilemmaImpact.When(hours)).Resolve();
            if (eat) text += "CC_Impact_CarryEat".Translate().Resolve();
            if (night) text += "CC_Impact_CarryNight".Translate().Resolve();
            sheet.Play(text, "CC_Impact_CarryBrief".Translate(dest).Resolve());
        }

        public string what;
        public int count;
        public float factor = 1f;
        public bool steward = true;
        public bool tens;
        /// <summary>The amount is the event's own second number (HappeningContext.variant: "{TALE}", 60 raw food), not {COUNT}.</summary>
        public bool variant;
        public PlayWho who = PlayWho.A;
        public PlaySpot to = PlaySpot.Stranger;
        /// <summary>With <see cref="to"/> Person: one of the colony it's handed to, into their own pack (silver paid to someone).</summary>
        public PlayWho whom = PlayWho.B;
        /// <summary>
        /// Only when the stores hold all of it, else nothing at all (a moment told after it happened, an encounter, where
        /// nothing is greyed out beforehand: a bowl fetched only if there's a meal to fetch).
        /// </summary>
        public bool ifHave;
        /// <summary>The strangers eat it once it's handed over, there and then, a share each (PlayStrangers.cs).</summary>
        public bool eat;
        /// <summary>The strangers stay the night: until first light, sleeping by the colony's wall (PlayStrangers.cs).</summary>
        public bool night;
        /// <summary>To the ones who came with the event (a story's pilgrims), not X: the first of them here takes it.</summary>
        public bool toGroup;

        public DilemmaEffect_CarryOut()
        {
            duration = new FloatRange(1f, 2f);
            hours = new IntRange(6, 21);
            waitHours = 4f;
        }

        protected override PlayKind Kind => PlayKind.Carry;

        /// <summary>
        /// Who it is carried to: a stranger of another people, or an animal not the colony's (a wild beast fed where it
        /// stands: PlayGroups.HandOver sets the food down in front of it). Else nobody, and it goes to the gate.
        /// </summary>
        public static Pawn Receiver(Pawn x) =>
            x != null && !x.Dead && (((x.RaceProps?.Humanlike ?? false) && x.Faction != Faction.OfPlayer) || IsBeast(x)) ? x : null;

        /// <summary>
        /// An animal, wild, another people's or the colony's own (a beast that stays, a Pokémon, an orphaned young one just
        /// taken in): fed in person, the food set down in front of it, never through a courier (the player's report, 7
        /// November 2026: "events/dilemmas where you provide food to an animal shouldn't have some courier pick up the food").
        /// </summary>
        public static bool IsBeast(Pawn x) => x != null && x.RaceProps != null && x.RaceProps.Animal && !x.RaceProps.Humanlike;

        private ThingDef Def(DilemmaContext ctx) => PlayCarry.DefOf(what, ctx?.thing);

        private int Need(DilemmaContext ctx) =>
            PlayOutMath.CarryAmount(count, variant ? (ctx as HappeningContext)?.variant ?? 0 : ctx?.count ?? 0, factor,
                steward ? OfficeTracker.For(ctx?.map)?.CostFactor ?? 1f : 1f, tens);

        public override string Unavailable(DilemmaContext ctx)
        {
            var map = ctx?.map ?? HappeningTracker.HomeMap();
            int need = Need(ctx);
            var def = Def(ctx);
            // What an answer given already promised, and an errand or a courier has yet to take, counts as gone (PlayCarry.Promised),
            // weighed against the shelves as they stand (PlayCarry.Stocked).
            string why = PlayCarry.Why(map, what, def, PlayCarry.Stocked(map, what, def), need, out int promised);
            return why?.Translate(need, PlayCarry.Label(what, def), promised).ToString();
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map ?? HappeningTracker.HomeMap();
            if (map == null) return;
            if (ctx.map == null) ctx.map = map;
            if (ifHave && PlayCarry.Have(map, what, Def(ctx)) < Need(ctx)) return;
            PlayOut p = null;
            try
            {
                p = Create(ctx);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("play out errand", e);
            }
            // Nothing set going: the things leave the stores now, as an answer's taking always did.
            if (p == null)
            {
                PlayCarry.Take(map, what, Def(ctx), Need(ctx));
                return;
            }
            // Carried out to the gate (no visitor here to take it): someone of the people it's for comes and waits
            // there to receive it (Couriers/). Nobody can come: the errand goes to the gate as before.
            // Never for food left out for an animal (the beast that stays): it is carried to the animal and set down in front
            // of it, not to the gate (the player's report, 7 November 2026: a courier came and took the meat).
            if (p.to != PlaySpot.Camp && p.to != PlaySpot.Person && (p.to == PlaySpot.Gate || p.other == null) && !IsBeast(ctx.stranger))
            {
                try
                {
                    Couriers.Await(p, ctx.faction ?? (ctx.stranger?.Faction is Faction f && !f.IsPlayer ? f : null));
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("errand courier", e);
                }
            }
        }

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            var carrier = PlayOuts.Who(who, ctx);
            p.visitor = carrier != null && PlayOuts.OurPerson(carrier) ? carrier : null;
            // Whoever is free may carry it in their place.
            var all = ctx.Colonists.Where(PlayOuts.OurPerson).ToList();
            if (p.visitor != null)
            {
                all.Remove(p.visitor);
                all.Insert(0, p.visitor);
            }
            if (all.Count == 0) return false;
            p.invited = all;
            p.organizer = p.visitor;
            p.what = what;
            p.thing = Def(ctx);
            p.amount = Need(ctx);
            p.count = 1;
            p.to = to;
            if (to == PlaySpot.Person)
            {
                // To one of the colony: into their own pack, carried by someone else.
                var o = PlayOuts.Who(whom, ctx);
                if (o == null || o.Dead || !PlayOuts.OurPerson(o)) return false;
                p.other = o;
                p.invited.Remove(o);
                if (p.visitor == o) p.visitor = p.organizer = null;
                if (p.invited.Count == 0) return false;
            }
            else
            {
                var x = toGroup ? (ctx as HappeningContext)?.group.FirstOrDefault(g => g != null && g.Spawned && g.Map == ctx.map) : ctx.stranger;
                p.other = Receiver(x);
            }
            p.strangersEat = eat;
            p.strangersNight = night;
            p.durationTicks = PlayOutMath.DurationTicks(PlayOutMath.CapHours(duration.RandomInRange, false));
            return true;
        }
    }

    /// <summary>
    /// A hunt: game is marked for the hunters (with <see cref="mark"/>, on by default; else what's already marked), and
    /// the colony's hunters (<see cref="who"/> first, when they can hunt; up to <see cref="count"/>, three at most) go out after it with
    /// the game's own hunting, by its own rules. The game: the event's animal (X), else the kinds in
    /// <see cref="kinds"/> ("Elk|Deer"), else the best eating on the map; <see cref="animals"/> of them. With
    /// <see cref="eventKind"/>, the kind the event names (its note: the rut's deer) and nothing else, the answer greyed out
    /// while none of it can be hunted. Never a predator, anything likely to turn on its hunters, or anyone's animal; only
    /// hunters with a hunting weapon. Over when the game is down, or when its time is up (the game got away, though it stays
    /// marked).
    /// </summary>
    public class DilemmaEffect_HuntParty : DilemmaEffect_PlayOut
    {
        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label)
        {
            string what = ctx.stranger != null && ctx.stranger.RaceProps.Animal ? ctx.stranger.LabelShort : DilemmaImpact.Kinds(KindsFor(ctx), Math.Max(1, Math.Min(3, animals)));
            sheet.Play("CC_Impact_HuntParty".Translate(label, Math.Max(1, Math.Min(3, count)), what, DilemmaImpact.When(hours), DilemmaImpact.Hours(duration)).Resolve(), label);
            // A head of game that can turn among it (Harm/HuntsBite.cs), when the party would take one now.
            if (mark && HuntsBite.On && ctx?.map != null)
            {
                PlayHunt.ChooseGame(ctx.map, ctx.stranger, KindsFor(ctx), Math.Max(1, Math.Min(3, animals)), false, true, out var turning, eventKind);
                HuntsBite.Describe(sheet, turning);
            }
        }

        public PlayWho who = PlayWho.None;
        public int count = 1;
        public int animals = 1;
        public string kinds;
        public bool mark = true;
        /// <summary>The game is the kind the event names (HappeningContext.note, a pawn kind: the rut's deer), and only that kind.</summary>
        public bool eventKind;

        /// <summary>The kinds the hunt goes after: the event's own kind's race with <see cref="eventKind"/>, else <see cref="kinds"/>.</summary>
        private string KindsFor(DilemmaContext ctx) =>
            eventKind ? DefDatabase<PawnKindDef>.GetNamedSilentFail((ctx as HappeningContext)?.note ?? "")?.race?.defName : kinds;

        /// <summary>The hunt of the event's own kind can't be sent while none of it on the map can be hunted (the rut's deer gone, or none safe game).</summary>
        public override string Unavailable(DilemmaContext ctx)
        {
            if (!eventKind || !PlayOuts.On || ctx?.map == null) return base.Unavailable(ctx);
            string race = KindsFor(ctx);
            if (race != null && PlayHunt.ChooseGame(ctx.map, null, race, 1, !mark, mark && HuntsBite.On, out _, true).Count > 0) return base.Unavailable(ctx);
            string of = (ctx as HappeningContext)?.beast;
            return "CC_Play_Why_NoGameOfKind".Translate(of.NullOrEmpty() ? "CC_Play_Why_TheGame".Translate().Resolve() : of).Resolve();
        }

        public DilemmaEffect_HuntParty()
        {
            duration = new FloatRange(3f, 4f);
            hours = new IntRange(6, 18);
        }

        protected override PlayKind Kind => PlayKind.Hunt;

        protected override bool Fill(PlayOut p, DilemmaContext ctx)
        {
            var map = ctx.map;
            var game = PlayHunt.ChooseGame(map, ctx.stranger, KindsFor(ctx), Math.Max(1, Math.Min(3, animals)), !mark, mark && HuntsBite.On, out var turning, eventKind);
            if (game.Count == 0) return false;
            var hunters = ctx.Colonists.Where(PlayOuts.OurPerson).ToList();
            var first = PlayOuts.Who(who, ctx);
            if (first != null && hunters.Remove(first)) hunters.Insert(0, first);
            else first = null;
            if (hunters.Count == 0) return false;
            if (mark)
            {
                var dm = map.designationManager;
                foreach (var a in game)
                    if (dm.DesignationOn(a, DesignationDefOf.Hunt) == null) dm.AddDesignation(new Designation(a, DesignationDefOf.Hunt));
                if (turning != null) HuntsBite.Marked(turning);
            }
            p.game = game;
            p.invited = hunters;
            p.organizer = first;
            p.count = Math.Max(1, Math.Min(3, count));
            p.durationTicks = PlayOutMath.DurationTicks(PlayOutMath.CapHours(duration.RandomInRange, false));
            Tell.Message(NewsKind.Land, Importance.Notable, null, "CC_Play_Hunt".Translate(TextUtil.JoinAnd(game.Select(a => a.LabelShort).ToList())).Resolve() + HuntsBite.MarkedNote(turning),
                new LookTargets(game), MessageTypeDefOf.NeutralEvent);
            return true;
        }
    }
}
