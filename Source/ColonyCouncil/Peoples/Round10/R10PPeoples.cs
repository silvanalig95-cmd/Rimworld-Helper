using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    // The content round 10's peoples' events (docs/content-round-10-peoples.md; the defs in Defs/IncidentDefs/Rimfolk_Round10_Peoples.xml):
    // one event each for the ten peoples with the fewest events of their own (counted with Tools/peoples_impact_audit.py on 2 December
    // 2026: the road league, the herding folk, the pilgrim fellowship and the Choir of the Spire had 7; the hospitaller order, the learned
    // society, the Stormglass Conclave, the Kiln Guild, the Signal Line and the Hollow Fleet 8). Each comes from a people of its calling at
    // peace with the colony, is told in that people's own age ([age0] to [age3], PeopleEvents.AgeTags) and ways, and is read from the map
    // (a crafter, the colony's hurt beasts, a dirty ward, a research bench and its project, the rain, worn buildings, a people the colony
    // isn't on good terms with, the colony's food). Every answer is made of the frame's own effects, which play out on the map: the
    // visitor at the gate, the colony's people walking out to them or working at a place, goods carried out and handed over, a lesson at
    // the visitor's side, a work party, a vigil, an evening of music with the guests. Nobody is hurt.

    /// <summary>
    /// What the ten events share: their people by calling, their visitor (and those with them) by the people's own kind, at the gate
    /// for the answer, the people's age in their lines' tags, and the visitor's word as the colony answers. Whom an event asks for is
    /// the colony's best at the work, never one drafted, in a break, down or on the player's order (PeoplesReview.Held).
    /// </summary>
    public abstract class HappeningWorker_R10P : HappeningWorker_Visitors
    {
        /// <summary>The people's calling (PeoplesMath).</summary>
        protected abstract string Calling { get; }

        /// <summary>The visitor's kind, of the people's own (their ordinary member when they have none of it).</summary>
        protected abstract string VisitorKind { get; }

        /// <summary>Those who come with the visitor: their kind and how many.</summary>
        protected virtual string GroupKind => null;

        protected virtual int GroupCount => 0;

        /// <summary>The map is in the state the event speaks of (cheap: nobody is made).</summary>
        protected abstract bool Fits(Map map);

        /// <summary>Who of the colony is asked, and what the event names (its price, its thing, its place); false when it can't be.</summary>
        protected abstract bool Fill(HappeningContext ctx);

        /// <summary>The event's own tags for its lines, besides the people's age.</summary>
        protected virtual void Tags(HappeningContext ctx, HashSet<string> tags)
        {
        }

        /// <summary>The visitor's word as the colony answers (a tag of the event's lines), or null for none.</summary>
        protected abstract string Word(int option);

        protected override bool CanHappen(Map map, HappeningExtension ext) =>
            map != null && PeoplesD.Friendly(Calling) != null && Colonists(map).Count > 0 && Fits(map);

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            ctx.faction = PeoplesD.Friendly(Calling);
            if (ctx.faction == null || !Fill(ctx)) return false;
            ctx.stranger = Arrivals.Make(PeoplesD.KindNamed(ctx.faction, VisitorKind), ctx.faction, ext.ages);
            if (ctx.stranger == null) return false;
            for (int i = 0; i < GroupCount; i++)
            {
                var g = Arrivals.Make(PeoplesD.KindNamed(ctx.faction, GroupKind ?? VisitorKind), ctx.faction, ext.ages);
                if (g != null) ctx.group.Add(g);
            }
            if (ctx.placeName.NullOrEmpty()) ctx.placeName = LivingEvents.TownOf(ctx.faction, ctx.map) ?? ctx.faction.Name;
            return true;
        }

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext) =>
            Arrivals.Visit(PeoplesG.Party(ctx), ctx.map, ctx.faction, PeoplesD.GateSpot(ctx.map), ext.stayHours.RandomInRange) != null;

        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            PeopleEvents.AgeTags(tags, ctx.faction);
            Tags(ctx, tags);
        }

        public override string Resolved(HappeningContext ctx, int option, bool risk, bool byDefault, string outcome)
        {
            string word = byDefault ? null : Word(option);
            if (word != null) PeoplesD.Say(ctx.stranger, Ext, ctx, word);
            return base.Resolved(ctx, option, risk, byDefault, outcome);
        }

        // ---------------- Shared ----------------

        /// <summary>The people's age (0 tribal to 3 spacer).</summary>
        protected static int AgeOf(HappeningContext ctx) => R10PMath.Age(PeopleEvents.AgeOf(ctx?.faction));

        /// <summary>The colony's grown people up and about, free to be asked: none drafted, in a break, down or on the player's order.</summary>
        public static IEnumerable<Pawn> Free(Map map) =>
            PeoplesD.Able(map).Where(p => !p.DevelopmentalStage.Juvenile() && !PeoplesReview.Held(p));

        /// <summary>The colony's best at a skill among those free who can do the work (null: nobody), of <paramref name="min"/> or more.</summary>
        public static Pawn Best(Map map, SkillDef skill, WorkTypeDef work = null, int min = 0, Func<Pawn, bool> can = null) =>
            Free(map).Where(p => (work == null || !p.WorkTypeIsDisabled(work)) && (can == null || can(p)) && (p.skills?.GetSkill(skill) is SkillRecord r && !r.TotallyDisabled && r.Level >= min))
                .OrderByDescending(p => p.skills.GetSkill(skill).Level).FirstOrDefault();

        public static bool Talks(Pawn p) => p?.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false;

        public static ThingDef Def(string name) => name.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(name);

        /// <summary>"25 wood": a count of a thing in words.</summary>
        public static string CountOf(ThingDef d, int n) => d == null ? "" : n + " " + (n == 1 ? d.label : Find.ActiveLanguageWorker.Pluralize(d.label, n));
    }

    // ===================== The road league: the broken axle =====================

    /// <summary>
    /// A league carter's cart has cracked its axle on the road past the colony (a truck's half-shaft, a hauler's drive coupling, by the
    /// league's age), and the carter has carried the broken part up to the gate with a guard. {A}, the colony's crafter, may take the
    /// wood or steel for a new one ({TALE}) out to the gate and mend it there, paid {COUNT} silver; or the colony sells them the wood or
    /// steel to mend it themselves, at a share of the fee; or sends them on.
    /// </summary>
    public class HappeningWorker_R10PBrokenAxle : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Traders;

        protected override string VisitorKind => "Rimfolk_League_Wayfarer";

        protected override string GroupKind => "Rimfolk_League_Guard";

        protected override int GroupCount => 1;

        private static Pawn Crafter(Map map) => Best(map, SkillDefOf.Crafting, WorkTypeDefOf.Crafting, R10PMath.AxleCrafting);

        protected override bool Fits(Map map) => Crafter(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            int age = AgeOf(ctx);
            ctx.a = Crafter(ctx.map);
            ctx.thing = Def(R10PMath.AxlePart(age));
            ctx.variant = R10PMath.AxleCount(age);
            if (ctx.a == null || ctx.thing == null || PlayCarry.Have(ctx.map, null, ctx.thing) < ctx.variant) return false;
            ctx.count = R10PMath.Fee(R10PMath.AxleFeeMin, R10PMath.AxleFeeMax, Rand.Value);
            ctx.tale = CountOf(ctx.thing, ctx.variant);
            return true;
        }

        protected override string Word(int option) => option == 0 ? "mended" : option == 1 ? "bought" : "later";
    }

    // ===================== The herding folk: the herders' beast-doctor =====================

    /// <summary>
    /// A herder who doctors beasts has heard that the colony's animals are hurt or sick ({COUNT} of them), and has come to the gate. The
    /// herders take no silver for it: a guest eats from the same pot. {X} goes round the colony's hurt and sick animals with their own
    /// medicine (the callers' vet rounds) and eats at the gate, leaving the colony a little of what they use ({THING}); or {A}, the colony's
    /// handler, goes round with them and learns; or the colony sends them on.
    /// </summary>
    public class HappeningWorker_R10PBeastDoctor : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Herders;

        protected override string VisitorKind => "Rimfolk_Herders_Herder";

        private static Pawn Handler(Map map) => Best(map, SkillDefOf.Animals, WorkTypeDefOf.Handling);

        protected override bool Fits(Map map) => HappeningWorker_Vet.Patients(map).Count > 0 && Handler(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Handler(ctx.map);
            ctx.count = HappeningWorker_Vet.Patients(ctx.map).Count;
            ctx.thing = Def(R10PMath.HerbsFor(AgeOf(ctx))) ?? ThingDefOf.MedicineHerbal;
            return ctx.a != null && ctx.count > 0;
        }

        protected override string Word(int option) => option == 0 ? "tended" : option == 1 ? "shown" : "later";
    }

    // ===================== The pilgrim fellowship: the relic at rest =====================

    /// <summary>
    /// The keeper of one of the fellowship's relics and two bearers, carrying it to {PLACE}, ask to rest it within the colony's walls for
    /// the night and to keep their vigil by it. Kept: a meal for each, they sleep by the colony's wall, and some of the colony sit the
    /// vigil with them by the relic ({A} first). Or bread for the bearers and on before dark; or the gate stays shut, and they bless it
    /// all the same.
    /// </summary>
    public class HappeningWorker_R10PRelicRest : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Pilgrims;

        protected override string VisitorKind => "Rimfolk_Pilgrims_Keeper";

        protected override string GroupKind => "Rimfolk_Pilgrims_Pilgrim";

        protected override int GroupCount => R10PMath.RelicBearers;

        protected override bool Fits(Map map) => Free(map).Count() >= 2;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Best(ctx.map, SkillDefOf.Social, null, 0, Talks);
            return ctx.a != null;
        }

        protected override string Word(int option) => option == 0 ? "vigil" : option == 1 ? "bread" : "shut";
    }

    // ===================== The Choir of the Spire: an evening of the colony's music =====================

    /// <summary>
    /// A cantor and two listeners of the Choir have come to hear the colony's music, as they listen to the Spire, and pay for it in
    /// silver ({COUNT}). {A}, the colony's best artist, plays for the colony in the evening with the Choir as its guests; or sings for them
    /// alone by the fire at the gate, for half; or the colony sends them on.
    /// </summary>
    public class HappeningWorker_R10PChoirMusic : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Listeners;

        protected override string VisitorKind => "Rimfolk_Choir_Cantor";

        protected override string GroupKind => "Rimfolk_Choir_Listener";

        protected override int GroupCount => 2;

        private static Pawn Player(Map map) => Best(map, SkillDefOf.Artistic, null, R10PMath.MusicArtistic, Talks);

        protected override bool Fits(Map map) => Player(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Player(ctx.map);
            ctx.count = R10PMath.Fee(R10PMath.MusicFeeMin, R10PMath.MusicFeeMax, Rand.Value);
            return ctx.a != null;
        }

        protected override void Tags(HappeningContext ctx, HashSet<string> tags) =>
            tags.Add(ctx.map != null && ctx.map.listerBuildings.allBuildingsColonist.Any(b => b is Building_MusicalInstrument) ? "instrument" : "noinstrument");

        protected override string Word(int option) => option == 0 ? "evening" : option == 1 ? "song" : "later";
    }

    // ===================== The hospitaller order: the clean ward =====================

    /// <summary>
    /// A hospitaller passing the colony has seen its ward (a room with a medical bed whose cleanliness is low) and says so: the order keeps
    /// its wards clean. A work party of the colony cleans up the filth about the colony and {A}, its doctor, spends the afternoon at the
    /// hospitaller's side learning how the order keeps a ward; or the colony gives linen for the order's own wards ({COUNT} cloth), and the
    /// hospitaller leaves two of the medicine of their age ({THING}); or sends them on.
    /// </summary>
    public class HappeningWorker_R10PCleanWard : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Healers;

        protected override string VisitorKind => "Rimfolk_Order_Healer";

        private static Pawn Doctor(Map map) => Best(map, SkillDefOf.Medicine, WorkTypeDefOf.Doctor);

        /// <summary>A medical bed of the colony's in a room the order would call dirty.</summary>
        public static Building_Bed Ward(Map map)
        {
            if (map == null) return null;
            foreach (var b in map.listerBuildings.allBuildingsColonist)
            {
                if (!(b is Building_Bed bed) || !bed.Medical || !bed.Spawned) continue;
                var room = bed.GetRoom();
                if (room == null || room.PsychologicallyOutdoors || room.TouchesMapEdge) continue;
                if (R10PMath.Dirty(room.GetStat(RoomStatDefOf.Cleanliness))) return bed;
            }
            return null;
        }

        protected override bool Fits(Map map) => Ward(map) != null && Doctor(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Doctor(ctx.map);
            ctx.place = Ward(ctx.map);
            ctx.thing = Def(R10PMath.HerbsFor(AgeOf(ctx))) ?? ThingDefOf.MedicineHerbal;
            ctx.count = R10PMath.Linen;
            return ctx.a != null && ctx.place != null;
        }

        protected override string Word(int option) => option == 0 ? "clean" : option == 1 ? "linen" : "later";
    }

    // ===================== The learned society: an afternoon at the bench =====================

    /// <summary>
    /// A fellow of the society on the road between archives has notes that touch on what the colony is studying now, and asks for an
    /// afternoon at the colony's research bench with its researcher. {A} works through the notes at the bench (the research in hand moved
    /// on); or copies out the colony's own notes for the society, paid {COUNT} silver; or the colony sends them on.
    /// </summary>
    public class HappeningWorker_R10PBenchNotes : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Scholars;

        protected override string VisitorKind => "Rimfolk_Scholars_Fellow";

        private static Pawn Researcher(Map map) => Best(map, SkillDefOf.Intellectual, WorkTypeDefOf.Research, R10PMath.BenchIntellectual);

        public static Building Bench(Map map) =>
            map?.listerBuildings.allBuildingsColonist.OfType<Building_ResearchBench>().Where(b => b.Spawned && !b.IsForbidden(Faction.OfPlayer)).FirstOrDefault();

        private static bool Studying
        {
            get
            {
                var proj = Find.ResearchManager?.GetProject(null);
                return proj != null && !proj.IsFinished;
            }
        }

        protected override bool Fits(Map map) => Studying && Bench(map) != null && Researcher(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Researcher(ctx.map);
            ctx.place = Bench(ctx.map);
            ctx.count = R10PMath.Fee(R10PMath.CopyFeeMin, R10PMath.CopyFeeMax, Rand.Value);
            ctx.tale = Find.ResearchManager?.GetProject(null)?.label ?? "";
            return ctx.a != null && ctx.place != null && !ctx.tale.NullOrEmpty();
        }

        protected override string Word(int option) => option == 0 ? "notes" : option == 1 ? "copy" : "later";
    }

    // ===================== The Stormglass Conclave: the storm vial =====================

    /// <summary>
    /// The Conclave keeps every storm as a sealed vial of its rain. While it rains or snows at the colony, a storm-walker comes to the
    /// gate to fill one with this storm. {A} learns the glass at their side while the vial is filled; or writes out the colony's own
    /// weather for the towers' shelves, paid {COUNT} silver; or the colony sends them on.
    /// </summary>
    public class HappeningWorker_R10PStormVial : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Seers;

        protected override string VisitorKind => "Rimfolk_Stormglass_Walker";

        private static Pawn Reader(Map map) => Best(map, SkillDefOf.Intellectual, null, 0, Talks);

        private static bool Storm(Map map)
        {
            var w = map?.weatherManager?.curWeather;
            return w != null && !MapFacts.InVacuum(map) && R10PMath.Storm(w.rainRate, w.snowRate);
        }

        protected override bool Fits(Map map) => Storm(map) && Reader(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Reader(ctx.map);
            ctx.count = R10PMath.Fee(R10PMath.RecordFeeMin, R10PMath.RecordFeeMax, Rand.Value);
            return ctx.a != null;
        }

        protected override void Tags(HappeningContext ctx, HashSet<string> tags)
        {
            var w = ctx.map?.weatherManager?.curWeather;
            tags.Add(w != null && w.snowRate > w.rainRate ? "snow" : "rain");
        }

        protected override string Word(int option) => option == 0 ? "vial" : option == 1 ? "record" : "later";
    }

    // ===================== The Kiln Guild: work said plainly =====================

    /// <summary>
    /// A journeyman of the guild on their year among other peoples has looked over the colony on the way to the gate, and says plainly
    /// that several of its buildings are badly kept, {TALE} worst of all. A work party mends what is damaged with {A}, the colony's
    /// builder, at the journeyman's side; or the colony pays the journeyman {COUNT} silver for an afternoon showing {A} the guild's way
    /// with tools (Crafting); or thanks them for the word and sends them on.
    /// </summary>
    public class HappeningWorker_R10PPlainWord : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Artisans;

        protected override string VisitorKind => "Rimfolk_KilnGuild_Journeyman";

        private static Pawn Builder(Map map) => Best(map, SkillDefOf.Construction, WorkTypeDefOf.Construction);

        /// <summary>The colony's buildings below four fifths of their hit points that the game would repair, the worst first.</summary>
        public static List<Building> WornOut(Map map) =>
            map?.listerBuildings.allBuildingsColonist.Where(b => b != null && b.Spawned && b.def.useHitPoints && (b.def.building?.repairable ?? false) && !b.def.IsFrame
                                                                 && R10PMath.Worn(b.HitPoints, b.MaxHitPoints))
                .OrderBy(b => b.HitPoints / (float)b.MaxHitPoints).ToList() ?? new List<Building>();

        protected override bool Fits(Map map) => WornOut(map).Count >= R10PMath.WornCount && Builder(map) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            var worn = WornOut(ctx.map);
            ctx.a = Builder(ctx.map);
            ctx.place = worn.FirstOrDefault();
            ctx.tale = ctx.place?.LabelNoCount ?? "";
            ctx.count = R10PMath.Fee(R10PMath.BenchLessonMin, R10PMath.BenchLessonMax, Rand.Value);
            return ctx.a != null && ctx.place != null && worn.Count >= R10PMath.WornCount;
        }

        protected override string Word(int option) => option == 0 ? "mend" : option == 1 ? "bench" : "later";
    }

    // ===================== The Signal Line: a letter on the line =====================

    /// <summary>
    /// An operator of the Line offers to carry a letter from the colony to {ENEMY}, a people at peace the colony isn't on good terms with.
    /// {A}, the colony's best talker, sits down with the operator and writes it: carried at once for {COUNT} silver, a good word with
    /// {ENEMY}; or in the Line's sack with the rest for half, a smaller one; or the colony sends the operator on.
    /// </summary>
    public class HappeningWorker_R10PLineLetter : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Linesmen;

        protected override string VisitorKind => "Rimfolk_SignalLine_Operator";

        private static Pawn Writer(Map map) => Best(map, SkillDefOf.Social, null, 0, Talks);

        /// <summary>The people at peace the colony is on the worst terms with, below the strained mark, not the Line itself.</summary>
        public static Faction Recipient(Faction line) =>
            Find.FactionManager.AllFactionsListForReading
                .Where(f => f != null && f != line && Facts.Counts(f) && f.HasGoodwill && R10PMath.Strained(f.PlayerGoodwill, f.HostileTo(Faction.OfPlayer)))
                .OrderBy(f => f.PlayerGoodwill).FirstOrDefault();

        protected override bool Fits(Map map) => Writer(map) != null && Recipient(PeoplesD.Friendly(PeoplesMath.Linesmen)) != null;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.a = Writer(ctx.map);
            ctx.enemy = Recipient(ctx.faction);
            ctx.count = R10PMath.Fee(R10PMath.LetterFeeMin, R10PMath.LetterFeeMax, Rand.Value);
            return ctx.a != null && ctx.enemy != null;
        }

        protected override string Word(int option) => option == 0 ? "carried" : option == 1 ? "sack" : "later";
    }

    // ===================== The Hollow Fleet: ship's rations for fresh food =====================

    /// <summary>
    /// The Fleet's hull lives on the ship's stores, and its quartermaster has come with a deckhand to ask for fresh food: sixty of the
    /// colony's raw food, for {TALE} from the ship's stores ({THING}, by the Fleet's age: packaged meals, canned food, pemmican), a third
    /// over its worth. Traded; or given freely; or the colony sends them on.
    /// </summary>
    public class HappeningWorker_R10PShipRations : HappeningWorker_R10P
    {
        protected override string Calling => PeoplesMath.Crew;

        protected override string VisitorKind => "Rimfolk_HollowFleet_Quartermaster";

        protected override string GroupKind => "Rimfolk_HollowFleet_Deckhand";

        protected override int GroupCount => 1;

        protected override bool Fits(Map map) => PlayCarry.Have(map, "rawfood", null) >= R10PMath.RationsFood;

        protected override bool Fill(HappeningContext ctx)
        {
            ctx.thing = R10PMath.RationsFor(AgeOf(ctx)).Select(Def).FirstOrDefault(d => d != null);
            if (ctx.thing == null) return false;
            float food = R10PMath.RationsFood * (Def("RawPotatoes")?.BaseMarketValue ?? 1.1f);
            ctx.count = R10PMath.Rations(food, ctx.thing.BaseMarketValue);
            ctx.tale = CountOf(ctx.thing, ctx.count);
            ctx.a = Free(ctx.map).FirstOrDefault();
            return ctx.a != null;
        }

        protected override string Word(int option) => option == 0 ? "traded" : option == 1 ? "gift" : "later";
    }
}
