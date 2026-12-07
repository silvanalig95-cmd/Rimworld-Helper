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
    /// What follows the peoples' visits (docs/content-B1-proposals.md, proposals 5 to 8): every answer of the touchpoints at
    /// the gate and the callers notes a deed their people remember (a warm one, or the light note of a refusal that fades
    /// within the year); the colonist named in it gets a memory and a journal line for the main beats (a lesson, work
    /// beside them, a grave, their sick seen to), and the chronicle keeps the gifts and the rescues it would leave out.
    /// The next visitor of a people turned away speaks of it once, and a welcome after a refusal is greeted the same way.
    /// After a fight the order's litters say a word and show a lamp, those who fought stop to watch, the kind and the
    /// bloodlusting feel it, the raiders' people and the order note it, and the order's book is read out by its visitors.
    /// The rule is a table (PeopleAfterMath.Answers), set into each answer at startup as one more effect, so it runs inside
    /// the answer's play-out and shows on its sheet.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class PeopleAfter
    {
        private static int Now => Find.TickManager.TicksGame;

        static PeopleAfter()
        {
            try
            {
                int set = 0;
                foreach (var kv in PeopleAfterMath.Answers)
                {
                    var def = DefDatabase<IncidentDef>.GetNamedSilentFail(PeopleAfterMath.Prefix + kv.Key);
                    var ext = def?.GetModExtension<HappeningExtension>();
                    if (ext?.options == null) continue;
                    for (int i = 0; i < ext.options.Count && i < kv.Value.Length; i++)
                    {
                        var a = PeopleAfterMath.For(def.defName, i);
                        if (a == null) continue;
                        var o = ext.options[i];
                        o.effects ??= new List<DilemmaEffect>();
                        if (o.effects.Any(e => e is DilemmaEffect_PeopleAfter)) continue;
                        // A refusal's note only when it was the answer given, not when nobody answered in time.
                        o.effects.Add(new DilemmaEffect_PeopleAfter { option = i, onlyIfChosen = a.cold });
                        set++;
                    }
                }
                if (Prefs.DevMode) Log.Message("[Rimfolk] what the peoples remember: " + set + " answers");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("what the peoples remember: the answers", e);
            }
        }

        /// <summary>A new game or a load: what is kept only between hours is let go.</summary>
        public static void Forget()
        {
            welcomes.Clear();
            readOut.Clear();
            watched.Clear();
        }

        // ================= An answer =================

        /// <summary>The colonist the beat is for: A, or B (none when there is no B, so it never doubles A's own).</summary>
        private static Pawn Who(HappeningContext hc, AfterAnswer a) =>
            a.who == 'A' ? hc.a : a.who == 'B' ? hc.b : null;

        private static bool Ours(Pawn p) => p != null && !p.Dead && p.IsColonist && p.RaceProps.Humanlike;

        /// <summary>The answer given at the gate: the deed their people note, the beat for the colonist named, what the colony keeps.</summary>
        public static void Answered(HappeningContext hc, int option)
        {
            var a = PeopleAfterMath.For(hc?.incident?.defName, option);
            if (a == null) return;
            var f = hc.faction;
            var x = hc.stranger;
            var who = Who(hc, a);
            if (FactionMemory.On && FactionMemory.Remembers(f))
            {
                if (a.cold) FactionMemory.Note(f, PeopleAfterMath.TurnedAway, x?.LabelShort, PeopleAfterMath.TurnedAwayWeight);
                else if (a.deed != null)
                {
                    string name = PeopleAfterMath.NamesVisitor(a.deed) ? x?.LabelShort
                        : PeopleAfterMath.NamesDead(a.deed) ? hc.dead
                        : a.deed == "lentHands" && who == null ? hc.placeName : null;
                    // A second people mourning the same dead knows the first came (Peoples/After/PeopleMourn.cs); read before this one is noted.
                    if (a.deed == PeopleAfterMath.SharedGrief) PeopleMourn.Second(hc);
                    int count = a.deed == PeopleAfterMath.Nursed ? 1 + (hc.group?.Count(p => p != null && p != x) ?? 0) : 1;
                    int weight = PeopleAfterMath.WeightOf(a.deed);
                    if (Ours(who)) KinMemory.Name(FactionMemory.Note(f, a.deed, name, weight, count), who);
                    else FactionMemory.Note(f, a.deed, name, weight, count);
                }
                if (PeopleAfterMath.Warm(a)) WelcomeBack(f, x);
            }
            // A warm answer: their people's known face from now on, if they have none (Peoples/After/PeopleFaces.cs).
            if (PeopleAfterMath.Warm(a)) PeopleFaces.Note(x, Ours(who) ? who : hc.a, true);
            if (Ours(who)) Beat(hc, a, who);
            if (PeopleAfterMath.Chronicled(a, hc.Ext?.notable ?? true)) Chronicle(hc, a, who);
            if (a.gift) PeopleSigns.Gifts(PlayOuts.Collected());
            PeopleSigns.Answered(hc, option);
        }

        /// <summary>The colonist's memory and journal line for the beat.</summary>
        private static void Beat(HappeningContext hc, AfterAnswer a, Pawn who)
        {
            try
            {
                if (PeopleAfterMath.GivesThought(a) && who.needs?.mood != null)
                {
                    var def = DefDatabase<ThoughtDef>.GetNamedSilentFail(PeopleAfterMath.ThoughtFor(a.beat) ?? "");
                    // together: held to the visit, the lesson or the work the answer set going, and given there when it is
                    // done (PlayOuts.Hold); else at the answer, the visitor at the gate with them.
                    if (def != null && !PlayOuts.Hold(who, def, hc.stranger)) CouncilGameComponent.GiveThought(who, def, hc.stranger);
                }
                if (PeopleAfterMath.WritesJournal(a, !(hc.Ext?.journal).NullOrEmpty()))
                    CouncilGameComponent.Instance?.journals.WriteTagged(who, "Rimfolk_Journal_After", new[] { PeopleAfterMath.JournalTag(a.beat) }, null,
                        (hc.stranger != null ? hc.stranger.Named("X") : "?".Named("X")), (hc.faction?.Name ?? "").Named("FACTION"), (hc.dead ?? "").Named("DEAD"),
                        (hc.incident?.label ?? "").Named("EVENT"));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("what the colony remembers of a visit", e);
            }
        }

        /// <summary>A gift or a rescue of an event the chronicle leaves out, kept there.</summary>
        private static void Chronicle(HappeningContext hc, AfterAnswer a, Pawn who)
        {
            string key = a.beat == AfterBeat.Rescuer || a.deed == PeopleAfterMath.Nursed ? "CC_After_Chronicle_Rescuer"
                : a.deed == "foundLost" ? "CC_After_Chronicle_Found"
                : a.deed == "sheltered" ? "CC_After_Chronicle_Sheltered" : "CC_After_Chronicle_Gift";
            string text = key.Translate((hc.stranger?.LabelShort ?? "?").Named("X"), (who?.LabelShort ?? "?").Named("PAWN"), (hc.faction?.Name ?? "?").Named("FACTION"),
                (hc.incident?.label ?? "").Named("EVENT")).Resolve();
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text, who));
        }

        // ================= A refusal remembered softly =================

        /// <summary>Their visitors said this many words of a welcome after a refusal, waiting a little after the answer's own word (unsaved).</summary>
        private static readonly List<(Pawn x, int deed, int due)> welcomes = new List<(Pawn, int, int)>();

        /// <summary>A welcome after a refusal of theirs not yet put right: it is now, and the visitor says so a little later.</summary>
        private static void WelcomeBack(Faction f, Pawn x)
        {
            var mem = FactionMemory.Instance;
            var old = mem?.deeds.Where(d => d.faction == f && d.kind == PeopleAfterMath.TurnedAway && !d.settled && Now - d.tick >= PeopleAfterMath.SpeakAfterDays * GenDate.TicksPerDay)
                .OrderByDescending(d => d.tick).FirstOrDefault();
            if (old == null) return;
            FactionMemory.Settle(old);
            PeopleAfterBook.Instance?.Said(old.id);
            if (x != null) welcomes.Add((x, old.id, Now + PeopleAfterMath.WelcomeBackAfterTicks));
        }

        /// <summary>"Last spring", "the other day": when the deed was, in words.</summary>
        private static string When(FactionDeed d, Map map)
        {
            int age = Now - d.tick;
            switch (PeopleAfterMath.WhenKey(age))
            {
                case "days": return "CC_After_WhenDays".Translate();
                case "season": return "CC_After_WhenSeason".Translate();
            }
            try
            {
                var season = GenDate.Season(Find.TickManager.TicksAbs - age, Find.WorldGrid.LongLatOf(map.Tile));
                if (season == Season.Spring || season == Season.Summer || season == Season.Fall || season == Season.Winter)
                    return "CC_After_WhenNamed".Translate(season.Label()).Resolve();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("what the peoples remember: a season", e);
            }
            return "CC_After_WhenAgo".Translate();
        }

        private static bool Able(Pawn p) => p != null && p.Spawned && !p.Dead && !p.Downed && p.Awake() && p.RaceProps.Humanlike && !p.IsPrisoner && !p.InMentalState;

        /// <summary>A visitor of theirs on one of the colony's maps, at peace with it, who could speak; or null.</summary>
        internal static Pawn VisitorOf(Faction f, out Map on)
        {
            on = null;
            if (f == null || f.HostileTo(Faction.OfPlayer)) return null;
            var homes = Homes.All;
            for (int i = 0; i < homes.Count; i++)
            {
                var map = homes[i];
                var p = map?.mapPawns.SpawnedPawnsInFaction(f).FirstOrDefault(Able);
                if (p == null) continue;
                on = map;
                return p;
            }
            return null;
        }

        /// <summary>A line of the pool, as <paramref name="speaker"/> would say it.</summary>
        private static bool Say(Pawn speaker, string pool, string tag, params NamedArgument[] args)
        {
            string line = Flavor.FromPool(pool, speaker, null, null, tag);
            if (line.NullOrEmpty()) return false;
            var all = new List<NamedArgument> { speaker.Named("PAWN") };
            all.AddRange(args);
            return Speech.Say(speaker, line.Formatted(all.ToArray()).Resolve());
        }

        // ================= The hour =================

        /// <summary>The hour (PeopleEvents3.Hourly): a refusal spoken of, a welcome after one, the order's book read out.</summary>
        public static void Hourly(int now)
        {
            if (welcomes.Count > 0) Welcomes(now);
            PeopleMourn.Hourly(now);
            PeopleFaces.Hourly(now);
            PeopleCarried.Hourly(now);
            var mem = FactionMemory.On ? FactionMemory.Instance : null;
            var book = PeopleAfterBook.Instance;
            if (mem != null && book != null)
            {
                // The first refusal due whose people have a visitor here; one people's refusal does not hold back another's.
                var deeds = mem.deeds;
                int i = PeopleAfterMath.SpokenOf(deeds.Count,
                    k => deeds[k].kind == PeopleAfterMath.TurnedAway && PeopleAfterMath.MaySpeak(now - deeds[k].tick, book.Has(deeds[k].id), deeds[k].settled),
                    k => VisitorOf(deeds[k].faction, out _) != null);
                if (i >= 0) TurnedAwaySpoken(deeds[i], book);
                if (now % GenDate.TicksPerDay < GenDate.TicksPerHour) book.Tidy(mem);
            }
            if (book != null) OrderBook(book);
        }

        private static void Welcomes(int now)
        {
            for (int i = welcomes.Count - 1; i >= 0; i--)
            {
                var (x, id, at) = welcomes[i];
                if (now < at) continue;
                welcomes.RemoveAt(i);
                var d = FactionMemory.Instance?.ById(id);
                if (d == null || !Able(x) || x.Map == null || !x.Map.IsPlayerHome) continue;
                Say(x, "Rimfolk_Pool_AfterWelcomeBack", x.LabelShort == d.name ? "self" : "other", (d.name ?? "?").Named("NAME"), When(d, x.Map).Named("WHEN"));
            }
        }

        private static void TurnedAwaySpoken(FactionDeed d, PeopleAfterBook book)
        {
            var p = VisitorOf(d.faction, out var map);
            if (p == null) return;
            if (Say(p, "Rimfolk_Pool_AfterTurnedAway", p.LabelShort == d.name ? "self" : "other", (d.name ?? "?").Named("NAME"), When(d, map).Named("WHEN")))
                book.Said(d.id);
        }

        // ================= The order's book =================

        /// <summary>The order's visitors that have read out its book this visit (unsaved: after a load, once more).</summary>
        private static readonly HashSet<int> readOut = new HashSet<int>();

        /// <summary>A visitor of the hospitaller order at the colony says what its book holds of the colony, once a visit.</summary>
        private static void OrderBook(PeopleAfterBook book)
        {
            var b = PeopleEvents3Book.Instance;
            if (b == null || b.carried + b.kept <= 0) return;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (f == null || f.IsPlayer || f.defeated || Peoples.CallingOf(f) != PeoplesMath.Healers) continue;
                var p = VisitorOf(f, out var map);
                if (p == null || readOut.Contains(p.thingIDNumber)) continue;
                // One of them speaks, and the rest of the party with them this visit are counted as told.
                foreach (var q in map.mapPawns.SpawnedPawnsInFaction(f)) readOut.Add(q.thingIDNumber);
                if (!PeopleAfterMath.TellsBook(b.carried, b.kept, book.bookTold, Rand.Value)) continue;
                if (Say(p, "Rimfolk_Pool_AfterOrderBook", PeopleAfterMath.BookTag(b.carried, b.kept), b.carried.Named("CARRIED"), b.kept.Named("KEPT")))
                    book.bookTold = b.carried + b.kept;
            }
            if (readOut.Count > 200) readOut.Clear();
        }

        // ================= After a fight: the litters =================

        /// <summary>The litters' visits whose first lift has been watched (unsaved).</summary>
        private static readonly HashSet<Visit> watched = new HashSet<Visit>();

        /// <summary>
        /// A bearer lifts a downed raider onto the litter (JobDriver_LitterCarry): now and then a word, dust where they lay;
        /// at a visit's first lift those who fought nearby stop to watch, and one of them who was hurt says a line.
        /// </summary>
        public static void Lifted(Pawn bearer, Thing load)
        {
            try
            {
                if (bearer?.Map == null || !(load is Pawn)) return;
                var map = bearer.Map;
                var cell = bearer.Position;
                if (!QWSweep.Dust(map, cell, 0.5f)) FleckMaker.ThrowDustPuff(cell, map, 0.5f);
                var def = DefDatabase<IncidentDef>.GetNamedSilentFail(Litters.EventDef);
                if (Rand.Chance(PeopleAfterMath.LiftWordChance)) PeoplesF.SayLine(bearer, def, Litters.LiftLine);
                var v = CouncilGameComponent.Instance?.happenings?.visits?.FirstOrDefault(x => x != null && x.kind == Litters.Kind && !x.done && (x.x == bearer || x.group.Contains(bearer)));
                if (v == null || !watched.Add(v)) return;
                if (watched.Count > 20) watched.RemoveWhere(x => x.done);
                int now = Now;
                var fought = map.mapPawns.FreeColonistsSpawned.Where(p => p.mindState != null && p.Position.InHorDistOf(cell, PeopleAfterMath.FoughtRadius)
                    && (now - p.mindState.lastAttackTargetTick < PeopleAfterMath.FoughtWithinHours * GenDate.TicksPerHour
                        || now - p.mindState.lastHarmTick < PeopleAfterMath.FoughtWithinHours * GenDate.TicksPerHour)).ToList();
                PeopleSigns.LookUp(map, bearer, "CC_After_Watch_Litters", fought, PeopleAfterMath.FoughtRadius);
                var hurt = fought.Where(p => now - p.mindState.lastHarmTick < PeopleAfterMath.FoughtWithinHours * GenDate.TicksPerHour && p.health.hediffSet.GetInjuredParts().Any() && Able(p))
                    .RandomElementWithFallback();
                if (hurt != null) PeoplesF.SayLine(hurt, def, Litters.HurtLine);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the litters: lifted", e);
            }
        }

        /// <summary>On the way to the edge with one on the litter, after dark: a lamp's light at the bearer now and then.</summary>
        public static void LitterWalk(Pawn bearer, int delta)
        {
            if (bearer?.Map == null || !bearer.IsHashIntervalTick(PeopleAfterMath.LampEveryTicks, delta) || !(bearer.carryTracker?.CarriedThing is Pawn)) return;
            var map = bearer.Map;
            if (map.skyManager.CurSkyGlow >= PeopleAfterMath.DarkGlow) return;
            if (!QWSweep.LanternLight(map, bearer.DrawPos)) FleckMaker.ThrowFireGlow(bearer.DrawPos, map, 0.7f);
        }

        /// <summary>
        /// The litters done (Litters.Done): the raiders' people note their wounded carried off, the order notes the colony
        /// let it carry them, the kind and the bloodlusting of the colony feel it, and the chronicle keeps it.
        /// </summary>
        public static void LittersDone(Visit v, Dictionary<Faction, int> counts, int all, Faction order)
        {
            if (v == null || all <= 0) return;
            try
            {
                foreach (var kv in counts)
                    if (FactionMemory.Remembers(kv.Key) && kv.Value > 0)
                        FactionMemory.Note(kv.Key, PeopleAfterMath.CarriedOff, null, PeopleAfterMath.CarriedWeight(kv.Value), kv.Value);
                if (order != null && FactionMemory.Remembers(order)) FactionMemory.Note(order, PeopleAfterMath.LetCarry, null, PeopleAfterMath.LetCarryWeight, all);
                var kind = DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_After_LittersKind");
                var sour = DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_After_LittersBloodlust");
                foreach (var p in v.map?.mapPawns.FreeColonistsSpawned ?? new List<Pawn>())
                {
                    var traits = p.story?.traits;
                    if (traits == null || p.needs?.mood == null) continue;
                    if (kind != null && traits.HasTrait(TraitDefOf.Kind)) CouncilGameComponent.GiveThought(p, kind);
                    else if (sour != null && traits.HasTrait(TraitDefOf.Bloodlust)) CouncilGameComponent.GiveThought(p, sour);
                }
                string peoples = TextUtil.JoinAnd(counts.Keys.Select(f => f.Name).ToList());
                CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World,
                    "CC_After_Chronicle_Litters".Translate((order?.Name ?? "?").Named("FACTION"), all.Named("COUNT"), peoples.Named("PEOPLES")).Resolve()));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the litters: what follows", e);
            }
        }

        // ================= After a fight: the bell =================

        /// <summary>The Bell for the dead answered: the raiders' people note their dead laid to rest by a bell-keeper.</summary>
        public static void LaidToRest(Faction f, int n)
        {
            if (n > 0 && FactionMemory.Remembers(f)) FactionMemory.Note(f, PeopleAfterMath.LaidToRest, null, PeopleAfterMath.LaidToRestWeight, n);
        }
    }

    /// <summary>
    /// One more effect on every answer of the touchpoints and the callers (set at startup, PeopleAfter): their people
    /// remember it, as its sheet says.
    /// </summary>
    public class DilemmaEffect_PeopleAfter : DilemmaEffect
    {
        public int option;

        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var hc = ctx as HappeningContext;
            var f = hc?.faction;
            var a = PeopleAfterMath.For(hc?.incident?.defName, option);
            if (a == null || !FactionMemory.On || !FactionMemory.Remembers(f) || (a.deed == null && !a.cold)) return;
            if (a.cold) sheet.Add(ImpactKind.Goodwill, 0, "CC_After_Impact_Cold".Translate(f.Name).Resolve(), "", "after|" + f.loadID);
            else sheet.Add(ImpactKind.Goodwill, 0, "CC_Impact_Remember".Translate(f.Name).Resolve(), "", "remember|" + f.loadID);
        }

        public override void Apply(DilemmaContext ctx)
        {
            try
            {
                PeopleAfter.Answered(ctx as HappeningContext, option);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("what the peoples remember of an answer", e);
            }
        }
    }

    /// <summary>
    /// What the peoples' visitors have said of a refusal (the turned-away notes spoken of, by the deed's id, kept while the
    /// note lasts) and the order's count last read out. A save from before has none of it.
    /// </summary>
    public class PeopleAfterBook : GameComponent
    {
        public List<int> said = new List<int>();
        public int bookTold;

        /// <summary>The trees the Mossborn planted at the colony's graves, the dead's trees (PeopleMourn; PeopleLateMath.TreeEntry), the newest PeopleLateMath.MaxDeadTrees.</summary>
        public List<string> deadTrees = new List<string>();

        /// <summary>The peoples' known faces who died out in the world, until their people say so (PeopleFaces; PeopleLateMath.DeathEntry), the newest PeopleLateMath.MaxFaceDeaths.</summary>
        public List<string> faceDeaths = new List<string>();

        /// <summary>The peoples' gifts the colonists carry, and how each stands (PeopleCarried; PeopleLateMath.GiftEntry), the newest PeopleLateMath.MaxCarried.</summary>
        public List<string> carried = new List<string>();

        private static PeopleAfterBook cached;
        private static Game cachedGame;

        public PeopleAfterBook(Game game)
        {
        }

        public static PeopleAfterBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<PeopleAfterBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public bool Has(int deed) => said.Contains(deed);

        public void Said(int deed)
        {
            if (said.Contains(deed)) return;
            said.Add(deed);
            while (said.Count > PeopleAfterMath.MaxSaid) said.RemoveAt(0);
        }

        /// <summary>Once a day: the notes forgotten since are let go of here too.</summary>
        public void Tidy(FactionMemory mem) => said.RemoveAll(id => mem.ById(id) == null);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref said, "said", LookMode.Value);
            Scribe_Values.Look(ref bookTold, "bookTold");
            Scribe_Collections.Look(ref deadTrees, "deadTrees", LookMode.Value);
            Scribe_Collections.Look(ref faceDeaths, "faceDeaths", LookMode.Value);
            Scribe_Collections.Look(ref carried, "carried", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                said ??= new List<int>();
                deadTrees ??= new List<string>();
                faceDeaths ??= new List<string>();
                carried ??= new List<string>();
            }
        }
    }
}
