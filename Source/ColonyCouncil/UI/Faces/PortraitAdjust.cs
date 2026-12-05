using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>One look changed towards a person's picture, kept with them so it can be put back (About this picture).</summary>
    public sealed class AdjustChange : IExposable
    {
        /// <summary>The person's id (thingIDNumber).</summary>
        public int id;
        public AdjustField field;
        /// <summary>The balance's group and values (<see cref="PortraitAdjustMath.Group"/>): a gene's name, or a hairstyle's, beard's or build's word.</summary>
        public string group = "", fromValue = "", toValue = "";
        /// <summary>What they had and what they have now: a gene, a hairstyle, a beard or a body type by its def name.</summary>
        public string from = "", to = "";
        /// <summary>The exact colour before and after (hair colour and skin), put back as it was.</summary>
        public Color fromColour = Color.white, toColour = Color.white;
        public string picture = "";
        public int tick;
        /// <summary>One of the colony's own when it was made (their changes are let go last past the cap).</summary>
        public bool own;

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref field, "field");
            Scribe_Values.Look(ref group, "group", "");
            Scribe_Values.Look(ref fromValue, "fromValue", "");
            Scribe_Values.Look(ref toValue, "toValue", "");
            Scribe_Values.Look(ref from, "from", "");
            Scribe_Values.Look(ref to, "to", "");
            Scribe_Values.Look(ref fromColour, "fromColour", Color.white);
            Scribe_Values.Look(ref toColour, "toColour", Color.white);
            Scribe_Values.Look(ref picture, "picture", "");
            Scribe_Values.Look(ref tick, "tick");
            Scribe_Values.Look(ref own, "own");
        }
    }

    /// <summary>
    /// What the adjuster keeps in the save (<see cref="PortraitAdjust"/>): the balance count from the start (per group and value,
    /// how many new people the game made with it and how many have it now), each change kept for putting back, the people
    /// already met (so no one is adjusted twice, nor anyone who was on a map before), and the starting colonists.
    /// </summary>
    public class PortraitAdjustKeeper : GameComponent
    {
        /// <summary>The most people kept as met; past it the earliest go first. Those no longer in the game are let go on load.</summary>
        public const int MaxMet = 4000;

        private Dictionary<string, int> made = new Dictionary<string, int>(), now = new Dictionary<string, int>();
        private List<string> madeKeys, nowKeys;
        private List<int> madeValues, nowValues;
        public List<AdjustChange> changes = new List<AdjustChange>();
        private List<int> met = new List<int>();
        private List<int> starting = new List<int>();

        [Unsaved] private readonly HashSet<int> metSet = new HashSet<int>();
        [Unsaved] private PortraitAdjustMath.Balance balance;
        [Unsaved] private bool swept;

        private static PortraitAdjustKeeper cached;
        private static Game cachedGame;

        public PortraitAdjustKeeper(Game game)
        {
        }

        public static PortraitAdjustKeeper Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<PortraitAdjustKeeper>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public PortraitAdjustMath.Balance Balance => balance ??= new PortraitAdjustMath.Balance(made, now);

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
            try
            {
                Prune();
                if (PortraitAdjust.On) Sweep(null);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: the adjuster's people when a game starts", e);
            }
        }

        /// <summary>A new game: the starting colonists are never adjusted, nor anyone already on the map.</summary>
        public override void StartedNewGame()
        {
            base.StartedNewGame();
            try
            {
                var init = Find.GameInitData?.startingAndOptionalPawns;
                if (init != null)
                    foreach (var p in init)
                        if (p != null && !starting.Contains(p.thingIDNumber))
                            starting.Add(p.thingIDNumber);
                foreach (var p in PawnsFinder.AllMaps_FreeColonists)
                    if (p != null && !starting.Contains(p.thingIDNumber))
                        starting.Add(p.thingIDNumber);
                foreach (int id in starting) Meet(id);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: the starting colonists, for the adjuster", e);
            }
        }

        /// <summary>Every frame: the people who arrived on a worker thread (a map made in the background) adjusted on the game's own.</summary>
        public override void GameComponentUpdate()
        {
            base.GameComponentUpdate();
            try
            {
                PortraitAdjust.Pump();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: adjusting the people who arrived", e);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Saving the game writes adjusted.csv's new lines too (on a worker thread).
            if (Scribe.mode == LoadSaveMode.Saving) PortraitAdjust.Write();
            Scribe_Collections.Look(ref made, "made", LookMode.Value, LookMode.Value, ref madeKeys, ref madeValues);
            Scribe_Collections.Look(ref now, "now", LookMode.Value, LookMode.Value, ref nowKeys, ref nowValues);
            Scribe_Collections.Look(ref changes, "changes", LookMode.Deep);
            Scribe_Collections.Look(ref met, "met", LookMode.Value);
            Scribe_Collections.Look(ref starting, "starting", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                made ??= new Dictionary<string, int>();
                now ??= new Dictionary<string, int>();
                changes ??= new List<AdjustChange>();
                changes.RemoveAll(c => c == null);
                met ??= new List<int>();
                starting ??= new List<int>();
                balance = null;
                metSet.Clear();
                foreach (int id in met) metSet.Add(id);
            }
        }

        public bool Met(int id) => metSet.Contains(id);

        public bool Starting(int id) => starting.Contains(id);

        /// <summary>Someone met: never adjusted again.</summary>
        public void Meet(int id)
        {
            if (!metSet.Add(id)) return;
            met.Add(id);
            while (met.Count > MaxMet)
            {
                metSet.Remove(met[0]);
                met.RemoveAt(0);
            }
        }

        /// <summary>
        /// Once a game, the first time it matters: everyone already in the game but the world's own (on a map, in a caravan
        /// or a pod) counted as met, so someone who was here before the adjuster was switched on is never taken for new.
        /// </summary>
        public void Sweep(ICollection<Pawn> besides)
        {
            if (swept) return;
            swept = true;
            var world = Find.WorldPawns;
            foreach (var q in PawnsFinder.AllMapsWorldAndTemporary_Alive)
                if (q != null && (besides == null || !besides.Contains(q)) && q.RaceProps != null && q.RaceProps.Humanlike && (world == null || !world.Contains(q)))
                    Meet(q.thingIDNumber);
        }

        public bool Swept => swept;

        /// <summary>On load: the met and the kept changes of people no longer in the game let go.</summary>
        private void Prune()
        {
            if (met.Count == 0 && changes.Count == 0) return;
            var there = new HashSet<int>();
            foreach (var q in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
                if (q != null)
                    there.Add(q.thingIDNumber);
            if (there.Count == 0) return;
            met.RemoveAll(id => !there.Contains(id) && !starting.Contains(id));
            metSet.Clear();
            foreach (int id in met) metSet.Add(id);
            changes.RemoveAll(c => !there.Contains(c.id));
        }

        public void Keep(AdjustChange c)
        {
            changes.Add(c);
            while (changes.Count > PortraitAdjustMath.MostKept)
            {
                int i = PortraitAdjustMath.LetGo(changes.Select(x => (x.tick, x.own)).ToList());
                if (i < 0) break;
                changes.RemoveAt(i);
            }
        }

        public void Drop(AdjustChange c) => changes.Remove(c);

        public List<AdjustChange> ChangesOf(int id) => changes.Where(c => c.id == id).ToList();
    }

    /// <summary>
    /// A new person adjusted towards the picture the portrait library picks for them, in looks only (docs/HANDOFF.md, 5 December
    /// 2026; the pure rules in <see cref="PortraitAdjustMath"/>). At their first arrival on a map, before anything is drawn:
    /// the picture is picked and kept the way the large portrait would (<see cref="PortraitLibrary.PickAtArrival"/>), and each
    /// look the picture's record names (the skin's exact colour, the hair colour, the hairstyle, a man's beard, a grown-up's
    /// build) is brought to the nearest the game itself could have given them, while the balance count allows it. Only people
    /// of the kinds that look human (<see cref="PortraitAdjustMath.LetIn(string, string, bool, AdjustField)"/>). Off by default
    /// (the setting "Adjust new people to their picture"), a chip per look; every change kept with the person and undoable in
    /// About this picture; every look changed or held back is a line of library\adjusted.csv.
    /// </summary>
    public static class PortraitAdjust
    {
        public static bool On
        {
            get
            {
                var s = ColonyCouncilMod.Settings;
                return s != null && s.portraitAdjust && s.portraitLibrary && RimfolkPatches.On;
            }
        }

        public static bool FieldOn(AdjustField f) => SettingsWordsMath.On(ColonyCouncilMod.Settings?.portraitAdjustFieldsOff ?? "", PortraitAdjustMath.Word(f), true);

        /// <summary>The looks in the order they are adjusted: the skin first, as the hair colours the game gives depend on it.</summary>
        private static readonly AdjustField[] Order = { AdjustField.Skin, AdjustField.HairColour, AdjustField.Hair, AdjustField.Beard, AdjustField.Build };

        /// <summary>The game's grey hair gene, given with age.</summary>
        private const string GreyGene = "Hair_Gray";

        /// <summary>adjusted.csv's lines not written yet; past this many the earliest go (no library folder set).</summary>
        private const int MostPending = 500;

        /// <summary>Written at this many lines, and at every save.</summary>
        private const int WriteAt = 60;

        private static readonly List<(Pawn p, bool seen)> waiting = new List<(Pawn, bool)>();
        private static volatile bool anyWaiting;
        private static readonly List<AdjustRow> pending = new List<AdjustRow>();
        private static bool writing;

        private static HashSet<int> alive;
        private static int aliveAt = -1;

        // ---------------- Arriving ----------------

        /// <summary>
        /// A person comes onto a map (<see cref="Patch_PortraitAdjust"/>, before the game spawns them). What was true before they
        /// came is read now (the game takes a world pawn out of the world as it spawns them); the rest on the game's thread, at
        /// once or, for a map made in the background, the next frame.
        /// </summary>
        public static void Arriving(Pawn p)
        {
            if (p == null || p.RaceProps == null || !p.RaceProps.Humanlike || p.story == null || p.Dead || !On) return;
            if (Current.ProgramState != ProgramState.Playing) return;
            var keeper = PortraitAdjustKeeper.Instance;
            if (keeper == null || keeper.Met(p.thingIDNumber)) return;
            bool seen = PortraitKeeper.Instance?.Get(p.thingIDNumber) != null || Find.WorldPawns != null && Find.WorldPawns.Contains(p);
            if (UnityData.IsInMainThread)
            {
                Arrive(p, seen, false);
                return;
            }
            lock (waiting)
            {
                waiting.Add((p, seen));
                anyWaiting = true;
            }
        }

        /// <summary>The people who arrived on a worker thread, on the game's thread.</summary>
        public static void Pump()
        {
            if (!anyWaiting) return;
            List<(Pawn p, bool seen)> now;
            lock (waiting)
            {
                now = new List<(Pawn, bool)>(waiting);
                waiting.Clear();
                anyWaiting = false;
            }
            // Those arriving together are new, though spawned by now: never counted as met by the first sweep.
            var keeper = PortraitAdjustKeeper.Instance;
            if (keeper != null && !keeper.Swept) keeper.Sweep(now.Select(x => x.p).ToList());
            foreach (var (p, seen) in now)
                if (p != null && !p.Destroyed && !p.Dead)
                    Arrive(p, seen, false);
        }

        /// <summary>
        /// One new person: who they are checked (<see cref="PortraitAdjustMath.Who"/>), each look of theirs counted for the
        /// balance as the game made it, their picture picked and kept, and each look the picture names adjusted.
        /// <paramref name="force"/> (the debug tool) takes them as new whoever they are.
        /// </summary>
        public static void Arrive(Pawn p, bool seenBefore, bool force)
        {
            try
            {
                ArriveNow(p, seenBefore, force);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: adjusting a new person to their picture", e);
            }
        }

        private static void ArriveNow(Pawn p, bool seenBefore, bool force)
        {
            var keeper = PortraitAdjustKeeper.Instance;
            if (keeper == null || !PortraitReader.LookOf(p, out var look)) return;
            if (!keeper.Swept) keeper.Sweep(new[] { p });
            int id = p.thingIDNumber;
            bool counted = keeper.Met(id);
            bool grown = p.DevelopmentalStage.Adult();
            var fields = Order.Where(f => FieldOn(f) && PortraitAdjustMath.LetIn(look.race, look.xenotype, look.baseliner, f) && PortraitAdjustMath.Applies(f, look.sex, grown))
                .ToList();
            var skip = PortraitAdjustMath.Who(keeper.Starting(id) || StartingNow(p), MadeByHand(p), !PortraitAdjustMath.AnyLetIn(look.race, look.xenotype, look.baseliner),
                !force && (seenBefore || counted));
            keeper.Meet(id);
            if (skip != AdjustSkip.None || fields.Count == 0) return;
            var balance = keeper.Balance;
            // Counted as the game made them, whatever comes after: the spread of each look among everyone new.
            if (!counted)
                foreach (var f in fields)
                    balance.Arrived(PortraitAdjustMath.Group(f, look.sex), ValueOf(p, f, look));
            var rec = PortraitLibrary.Source.PickAtArrival(p, out var kept);
            var after = PortraitAdjustMath.AfterPick(rec != null, kept != null && (kept.pinned || kept.byHand), rec != null && FaceKeptByAnother(kept.character, id));
            if (after != AdjustSkip.None) return;
            var c = new Ctx { p = p, look = look, rec = rec, balance = balance, keeper = keeper };
            foreach (var f in fields)
            {
                switch (f)
                {
                    case AdjustField.Skin:
                        Skin(c);
                        break;
                    case AdjustField.HairColour:
                        HairColour(c);
                        break;
                    case AdjustField.Hair:
                        Hair(c);
                        break;
                    case AdjustField.Beard:
                        Beard(c);
                        break;
                    case AdjustField.Build:
                        Build(c);
                        break;
                }
            }
            if (c.changed)
            {
                Refresh(p);
                // A raid brings many: told in the log only in development mode (adjusted.csv has every line).
                if (Prefs.DevMode)
                    Log.Message("[Rimfolk] Portraits: " + p.LabelShort + " was adjusted towards " + rec.name + " (" + string.Join(", ", c.rows.Where(r => r.result == PortraitAdjustMath.Word(AdjustResult.Changed))
                    .Select(r => r.field + " " + r.from + " to " + r.to)) + ").");
            }
            AddRows(c.rows);
        }

        /// <summary>A starting colonist of a game that is starting now (the game's own list, before the keeper's).</summary>
        private static bool StartingNow(Pawn p) => Find.GameInitData?.startingAndOptionalPawns?.Contains(p) ?? false;

        /// <summary>Made after another or by an outside hand: a creepjoiner, a mutant, a duplicate.</summary>
        private static bool MadeByHand(Pawn p) => p.IsCreepJoiner || p.IsMutant || p.IsDuplicate;

        /// <summary>Whether someone else alive keeps this face (the living looked up once a tick: a raid comes in one).</summary>
        private static bool FaceKeptByAnother(string character, int id)
        {
            var holders = PortraitKeeper.Instance?.HoldersOf(character, id);
            if (holders == null || holders.Count == 0) return false;
            int tick = Find.TickManager?.TicksGame ?? 0;
            if (alive == null || aliveAt != tick)
            {
                alive = new HashSet<int>();
                foreach (var q in PawnsFinder.AllMapsWorldAndTemporary_Alive)
                    if (q != null)
                        alive.Add(q.thingIDNumber);
                aliveAt = tick;
            }
            return holders.Any(h => alive.Contains(h.id));
        }

        /// <summary>A look's value for the balance: the gene that gives the colour ("fixed" where none), or the word.</summary>
        private static string ValueOf(Pawn p, AdjustField f, PortraitLook look)
        {
            switch (f)
            {
                case AdjustField.Skin:
                    return Endogene(p, EndogeneCategory.Melanin)?.def.defName ?? "fixed";
                case AdjustField.HairColour:
                    return Endogene(p, EndogeneCategory.HairColor)?.def.defName ?? "fixed";
                case AdjustField.Hair:
                    return PortraitAdjustMath.Word(look.hair);
                case AdjustField.Beard:
                    return PortraitAdjustMath.Word(look.beard);
                default:
                    return PortraitAdjustMath.Word(look.build);
            }
        }

        // ---------------- Each look ----------------

        private sealed class Ctx
        {
            public Pawn p;
            public PortraitLook look;
            public PortraitRecord rec;
            public PortraitAdjustMath.Balance balance;
            public PortraitAdjustKeeper keeper;
            public readonly List<AdjustRow> rows = new List<AdjustRow>();
            public bool changed;

            public void Row(AdjustField f, string from, string to, AdjustResult result) => rows.Add(RowOf(p, look, f, from, to, rec.name, result));

            /// <summary>
            /// A change the genes and the game allow, made where the balance allows it (B stays at or under its share as made, A
            /// at or over): kept for putting back and written as a line. Held by the balance otherwise.
            /// </summary>
            public void Settle(AdjustField f, string fromValue, string toValue, string from, string to, Action apply, Func<Color> colour)
            {
                string group = PortraitAdjustMath.Group(f, look.sex);
                if (!balance.MayMove(group, fromValue, toValue))
                {
                    Row(f, from, to, AdjustResult.HeldByBalance);
                    return;
                }
                Color before = colour?.Invoke() ?? Color.white;
                apply();
                balance.Moved(group, fromValue, toValue);
                keeper.Keep(new AdjustChange
                {
                    id = p.thingIDNumber, field = f, group = group, fromValue = fromValue, toValue = toValue, from = from, to = to, fromColour = before,
                    toColour = colour?.Invoke() ?? Color.white, picture = rec.name, tick = Find.TickManager?.TicksGame ?? 0, own = p.Faction != null && p.Faction == Faction.OfPlayerSilentFail
                });
                Row(f, from, to, AdjustResult.Changed);
                changed = true;
            }
        }

        private static PortraitColour Pc(Color c) => new PortraitColour(c.r, c.g, c.b);

        /// <summary>The person's own gene of a kind (their skin's, their hair colour's), an endogene.</summary>
        private static Gene Endogene(Pawn p, EndogeneCategory cat)
        {
            var genes = p.genes;
            if (genes == null) return null;
            var def = genes.GetFirstEndogeneByCategory(cat);
            return def == null ? null : genes.Endogenes.FirstOrDefault(g => g.def == def);
        }

        /// <summary>
        /// Whether the gene is fixed for them: their xenotype names it, they have parents in the game (they inherited it), or
        /// another active gene sets the same colour.
        /// </summary>
        private static bool GeneFixed(Pawn p, Gene gene, Func<GeneDef, bool> sets)
        {
            if (gene == null || !gene.Active) return true;
            var genes = p.genes;
            if (genes.Xenotype?.genes != null && genes.Xenotype.genes.Contains(gene.def)) return true;
            if (genes.CustomXenotype?.genes != null && genes.CustomXenotype.genes.Contains(gene.def)) return true;
            if (p.GetMother() != null || p.GetFather() != null) return true;
            foreach (var g in genes.GenesListForReading)
                if (g != gene && g.Active && sets(g.def))
                    return true;
            return false;
        }

        /// <summary>The endogene swapped for another: the old one removed, the new one added as the game adds one.</summary>
        private static void SwapGene(Pawn p, Gene old, GeneDef to)
        {
            p.genes.RemoveGene(old);
            p.genes.AddGene(to, false);
        }

        /// <summary>The skin's exact colour, through their skin gene, within the tone the picture was matched by.</summary>
        private static void Skin(Ctx c)
        {
            var p = c.p;
            if (!c.rec.skinSet) return;
            var now = c.look.skin;
            var wanted = c.rec.skin;
            if (PortraitLibraryMath.SkinApart(now, wanted) <= PortraitLibraryMath.SkinSlack) return;
            string want = PortraitAdjustMath.Hex(wanted);
            var gene = Endogene(p, EndogeneCategory.Melanin);
            string from = gene?.def.defName ?? PortraitAdjustMath.Hex(now);
            if (p.kindDef?.skinColorOverride != null)
            {
                c.Row(AdjustField.Skin, from, want, AdjustResult.NotTheirs);
                return;
            }
            if (p.story.skinColorOverride.HasValue || gene?.def.skinColorBase == null
                || GeneFixed(p, gene, d => d.skinColorBase.HasValue || d.skinColorOverride.HasValue || d.skinIsHairColor))
            {
                c.Row(AdjustField.Skin, from, want, AdjustResult.NotByGenes);
                return;
            }
            var defs = new List<GeneDef>();
            var options = new List<AdjustOption>();
            // Every skin gene of the player's mods the game gives by melanin, as the game's own list holds them.
            foreach (var g in DefDatabase<GeneDef>.AllDefsListForReading)
            {
                if (g.endogeneCategory != EndogeneCategory.Melanin || g.skinColorBase == null) continue;
                defs.Add(g);
                options.Add(new AdjustOption(g.defName, Pc(g.skinColorBase.Value), 1f));
            }
            var res = PortraitAdjustMath.SkinFor(now, wanted, options, out int chosen);
            if (res == null)
            {
                c.Row(AdjustField.Skin, from, want, AdjustResult.NotByGenes);
                return;
            }
            var to = defs[chosen];
            if (to == gene.def) return;
            c.Settle(AdjustField.Skin, gene.def.defName, to.defName, gene.def.defName, to.defName, () =>
            {
                SwapGene(p, gene, to);
                p.story.SkinColorBase = to.skinColorBase.Value;
            }, () => p.story.SkinColorBase);
        }

        /// <summary>The hair colour, through their hair colour gene: the nearest the game gives people like them, grey only by age.</summary>
        private static void HairColour(Ctx c)
        {
            var p = c.p;
            if (!c.rec.hairColourSet) return;
            var now = c.look.hairColour;
            var wanted = c.rec.hairColour;
            if (PortraitLibraryMath.ColourApart(now, wanted) <= PortraitLibraryMath.HairSlack) return;
            string want = PortraitAdjustMath.Hex(wanted);
            var gene = Endogene(p, EndogeneCategory.HairColor);
            string from = gene?.def.defName ?? PortraitAdjustMath.Hex(now);
            if (p.kindDef?.forcedHairColor != null)
            {
                c.Row(AdjustField.HairColour, from, want, AdjustResult.NotTheirs);
                return;
            }
            if (gene?.def.hairColorOverride == null || GeneFixed(p, gene, d => d.hairColorOverride.HasValue || d.skinIsHairColor))
            {
                c.Row(AdjustField.HairColour, from, want, AdjustResult.NotByGenes);
                return;
            }
            // Dyed, or a colour from something else than the gene: the game's dye, a style, a mod.
            if (PortraitLibraryMath.ColourApart(now, Pc(gene.def.hairColorOverride.Value)) > PortraitAdjustMath.HairReach)
            {
                c.Row(AdjustField.HairColour, from, want, AdjustResult.NotTheirs);
                return;
            }
            bool dark = PawnSkinColors.IsDarkSkin(p.story.SkinColor);
            var defs = new List<GeneDef>();
            var options = new List<AdjustOption>();
            // Every hair colour gene of the player's mods, weighted as the game picks one for a new person (its own list is not public).
            foreach (var g in DefDatabase<GeneDef>.AllDefsListForReading)
            {
                if (g.endogeneCategory != EndogeneCategory.HairColor && g.defName != GreyGene || g.hairColorOverride == null) continue;
                float weight = g.RandomChosen ? g.selectionWeight * (dark ? g.selectionWeightFactorDarkSkin : 1f) : 0f;
                defs.Add(g);
                options.Add(new AdjustOption(g.defName, Pc(g.hairColorOverride.Value), weight, g.defName == GreyGene));
            }
            bool neverGrey = p.genes.GenesListForReading.Any(g => g.Active && g.def.neverGrayHair);
            float age = p.ageTracker?.AgeBiologicalYearsFloat ?? 30f;
            var res = PortraitAdjustMath.HairColourFor(now, wanted, options, age, neverGrey, out int chosen);
            if (res == null) return;
            if (res != AdjustResult.Changed)
            {
                c.Row(AdjustField.HairColour, from, want, res.Value);
                return;
            }
            var to = defs[chosen];
            if (to == gene.def) return;
            c.Settle(AdjustField.HairColour, gene.def.defName, to.defName, gene.def.defName, to.defName, () =>
            {
                SwapGene(p, gene, to);
                var target = to.hairColorOverride.Value;
                if (PortraitLibraryMath.ColourApart(Pc(p.story.HairColor), Pc(target)) > PortraitAdjustMath.HairReach) p.story.HairColor = target;
            }, () => p.story.HairColor);
        }

        /// <summary>Whether their genes allow a hairstyle or beard (the genes' style filters, a gene it needs; never a mutant's).</summary>
        private static bool GenesAllow(Pawn p, StyleItemDef def)
        {
            if (def.requiredMutant != null) return false;
            if (p.genes == null) return def.requiredGene == null;
            return p.genes.StyleItemAllowed(def) && (def.requiredGene == null || p.genes.HasActiveGene(def.requiredGene));
        }

        /// <summary>How often the game gives them a hairstyle or beard (their style's and faith's weights, their sex, their age); 0 never.</summary>
        private static float Weight(Pawn p, StyleItemDef def)
        {
            if (!PawnStyleItemChooser.WantsToUseStyle(p, def, null)) return 0f;
            if (def is HairDef h && !PawnStyleItemChooser.AgeAppropriateHairStyle(p, h)) return 0f;
            return Mathf.Max(0f, PawnStyleItemChooser.TotalStyleItemLikelihood(def, p));
        }

        private static uint Seed(Pawn p, AdjustField f) => unchecked((uint)(p.thingIDNumber * 31 + (int)f));

        /// <summary>The hairstyle: one of the picture's word, as the game itself would pick among those it gives them.</summary>
        private static void Hair(Ctx c)
        {
            var p = c.p;
            var want = c.rec.hair;
            var nowWord = c.look.hair;
            if (want == nowWord) return;
            string wantText = PortraitAdjustMath.Word(want), nowText = PortraitAdjustMath.Word(nowWord);
            string from = p.story.hairDef?.defName ?? nowText;
            if (p.kindDef?.forcedHair != null)
            {
                c.Row(AdjustField.Hair, from, wantText, AdjustResult.NotTheirs);
                return;
            }
            if (p.genes != null && p.genes.GenesListForReading.Any(g => g.Active && g.def.forcedHair != null))
            {
                c.Row(AdjustField.Hair, from, wantText, AdjustResult.NotByGenes);
                return;
            }
            var defs = new List<HairDef>();
            var options = new List<AdjustOption>();
            foreach (var h in DefDatabase<HairDef>.AllDefsListForReading)
            {
                if (PortraitReader.HairWordOf(h) != want) continue;
                defs.Add(h);
                options.Add(new AdjustOption(h.defName, true, GenesAllow(p, h), Weight(p, h)));
            }
            var res = PortraitAdjustMath.StyleFor(options, Seed(p, AdjustField.Hair), out int chosen);
            if (res != AdjustResult.Changed)
            {
                c.Row(AdjustField.Hair, from, wantText, res);
                return;
            }
            var to = defs[chosen];
            c.Settle(AdjustField.Hair, nowText, wantText, from, to.defName, () => p.story.hairDef = to, null);
        }

        /// <summary>A grown man's beard: one of the picture's word (none, stubble, short, full, a moustache) that his genes and ways allow.</summary>
        private static void Beard(Ctx c)
        {
            var p = c.p;
            if (p.style == null) return;
            var want = c.rec.beard;
            var nowWord = c.look.beard;
            if (want == nowWord) return;
            string wantText = PortraitAdjustMath.Word(want), nowText = PortraitAdjustMath.Word(nowWord);
            string from = p.style.beardDef?.defName ?? nowText;
            if (want != PortraitBeard.None)
            {
                if (p.genes != null && !p.genes.CanHaveBeard)
                {
                    c.Row(AdjustField.Beard, from, wantText, AdjustResult.NotByGenes);
                    return;
                }
                if (!p.style.CanWantBeard)
                {
                    c.Row(AdjustField.Beard, from, wantText, AdjustResult.NotTheirs);
                    return;
                }
            }
            var defs = new List<BeardDef>();
            var options = new List<AdjustOption>();
            foreach (var b in DefDatabase<BeardDef>.AllDefsListForReading)
            {
                if (PortraitReader.BeardWordOf(b) != want) continue;
                defs.Add(b);
                options.Add(new AdjustOption(b.defName, true, GenesAllow(p, b), Weight(p, b)));
            }
            var res = PortraitAdjustMath.StyleFor(options, Seed(p, AdjustField.Beard), out int chosen);
            if (res != AdjustResult.Changed)
            {
                c.Row(AdjustField.Beard, from, wantText, res);
                return;
            }
            var to = defs[chosen];
            c.Settle(AdjustField.Beard, nowText, wantText, from, to.defName, () => p.style.beardDef = to, null);
        }

        /// <summary>A grown-up's build: the body type of the picture's build, where no gene sets the body and their clothes fit it.</summary>
        private static void Build(Ctx c)
        {
            var p = c.p;
            var want = c.rec.build;
            var nowWord = c.look.build;
            if (want == nowWord) return;
            string wantText = PortraitAdjustMath.Word(want), nowText = PortraitAdjustMath.Word(nowWord);
            string from = p.story.bodyType?.defName ?? nowText;
            var to = DefDatabase<BodyTypeDef>.GetNamedSilentFail(PortraitAdjustMath.BodyTypeFor(want, c.look.sex));
            if (to == null || p.story.bodyType == null)
            {
                c.Row(AdjustField.Build, from, wantText, AdjustResult.NotTheirs);
                return;
            }
            if (p.genes != null && p.genes.GenesListForReading.Any(g => g.Active && g.def.bodyType.HasValue))
            {
                c.Row(AdjustField.Build, from, to.defName, AdjustResult.NotByGenes);
                return;
            }
            if (!ClothesFit(p, p.story.bodyType, to))
            {
                c.Row(AdjustField.Build, from, to.defName, AdjustResult.NotTheirs);
                return;
            }
            c.Settle(AdjustField.Build, nowText, wantText, from, to.defName, () => p.story.bodyType = to, null);
        }

        /// <summary>Whether everything they wear that has a look for their body now also has one for the new body (no garment drawn wrong).</summary>
        private static bool ClothesFit(Pawn p, BodyTypeDef from, BodyTypeDef to)
        {
            if (p.apparel == null) return true;
            foreach (var a in p.apparel.WornApparel)
            {
                string path = a?.WornGraphicPath;
                if (path.NullOrEmpty()) continue;
                var layer = a.def.apparel?.LastLayer;
                if (layer == ApparelLayerDefOf.Overhead || layer == ApparelLayerDefOf.EyeCover) continue;
                bool had = ContentFinder<Texture2D>.Get(path + "_" + from.defName + "_south", false) != null;
                if (had && ContentFinder<Texture2D>.Get(path + "_" + to.defName + "_south", false) == null) return false;
            }
            return true;
        }

        /// <summary>After a change: the kept picture's words and distance read again, and every portrait of them drawn afresh.</summary>
        private static void Refresh(Pawn p)
        {
            var kept = PortraitKeeper.Instance?.Get(p.thingIDNumber);
            if (kept != null && PortraitReader.LookOf(p, out var look))
            {
                kept.words = look.Words;
                var lib = PortraitLibrary.Source;
                var r = lib.RecordAt(lib.IndexOf(kept.picture));
                if (r != null) kept.distance = PortraitLibraryMath.Distance(look, r);
            }
            PortraitSources.Forget(p.thingIDNumber);
            p.Drawer?.renderer?.SetAllGraphicsDirty();
            PortraitsCache.SetDirty(p);
        }

        // ---------------- Putting back ----------------

        /// <summary>The changes kept for a person, the earliest first.</summary>
        public static List<AdjustChange> ChangesOf(Pawn p) => p == null ? new List<AdjustChange>() : PortraitAdjustKeeper.Instance?.ChangesOf(p.thingIDNumber) ?? new List<AdjustChange>();

        /// <summary>
        /// A change put back: the look the game made them with, its exact colour too, where they still have what it was changed
        /// to (else it is left as it is now and let go). Written as a line "put back"; the balance counts them back.
        /// </summary>
        public static bool PutBack(Pawn p, AdjustChange ch, bool tell = true)
        {
            var keeper = PortraitAdjustKeeper.Instance;
            if (p == null || ch == null || keeper == null) return false;
            bool done = false;
            try
            {
                switch (ch.field)
                {
                    case AdjustField.Skin:
                    case AdjustField.HairColour:
                    {
                        var gene = Endogene(p, ch.field == AdjustField.Skin ? EndogeneCategory.Melanin : EndogeneCategory.HairColor);
                        var was = DefDatabase<GeneDef>.GetNamedSilentFail(ch.from);
                        if (gene == null || gene.def.defName != ch.to || was == null) break;
                        SwapGene(p, gene, was);
                        if (ch.field == AdjustField.Skin) p.story.SkinColorBase = ch.fromColour;
                        else p.story.HairColor = ch.fromColour;
                        done = true;
                        break;
                    }
                    case AdjustField.Hair:
                    {
                        var was = DefDatabase<HairDef>.GetNamedSilentFail(ch.from);
                        if (p.story?.hairDef?.defName != ch.to || was == null) break;
                        p.story.hairDef = was;
                        done = true;
                        break;
                    }
                    case AdjustField.Beard:
                    {
                        var was = DefDatabase<BeardDef>.GetNamedSilentFail(ch.from);
                        if (p.style?.beardDef?.defName != ch.to || was == null) break;
                        p.style.beardDef = was;
                        done = true;
                        break;
                    }
                    case AdjustField.Build:
                    {
                        var was = DefDatabase<BodyTypeDef>.GetNamedSilentFail(ch.from);
                        if (p.story?.bodyType?.defName != ch.to || was == null) break;
                        p.story.bodyType = was;
                        done = true;
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: putting back a look the adjuster changed", e);
            }
            keeper.Drop(ch);
            string field = FieldLabel(ch.field).UncapitalizeFirst();
            if (done)
            {
                keeper.Balance.Moved(ch.group, ch.toValue, ch.fromValue);
                if (PortraitReader.LookOf(p, out var look)) AddRows(new[] { RowOf(p, look, ch.field, ch.to, ch.from, ch.picture, AdjustResult.PutBack) });
                Refresh(p);
                if (tell)
                    Messages.Message("CC_PortraitAdjust_PutBackDone".Translate(p.Named("PAWN"), field.Named("FIELD")).Resolve(), p.Spawned ? new LookTargets(p) : LookTargets.Invalid,
                        MessageTypeDefOf.SilentInput, false);
            }
            else if (tell)
            {
                Messages.Message("CC_PortraitAdjust_ChangedSince".Translate(p.Named("PAWN"), field.Named("FIELD")).Resolve(), p.Spawned ? new LookTargets(p) : LookTargets.Invalid,
                    MessageTypeDefOf.SilentInput, false);
            }
            return done;
        }

        /// <summary>A look's name as the settings and the window show it.</summary>
        public static string FieldLabel(AdjustField f) => ("CC_PortraitAdjust_Field_" + PortraitAdjustMath.Word(f)).Translate().Resolve();

        // ---------------- adjusted.csv ----------------

        private static AdjustRow RowOf(Pawn p, PortraitLook look, AdjustField f, string from, string to, string picture, AdjustResult result) =>
            new AdjustRow
            {
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), pawn = p.thingIDNumber.ToString(CultureInfo.InvariantCulture),
                name = p.Name?.ToStringFull ?? p.LabelShort ?? "", kind = look.Kind, sex = PortraitLibraryMath.Word(look.sex), age = PortraitLibraryMath.Word(look.age),
                field = PortraitAdjustMath.Word(f), from = from ?? "", to = to ?? "", picture = picture ?? "", result = PortraitAdjustMath.Word(result)
            };

        private static void AddRows(IEnumerable<AdjustRow> rows)
        {
            pending.AddRange(rows);
            if (pending.Count > MostPending) pending.RemoveRange(0, pending.Count - MostPending);
            if (pending.Count >= WriteAt) Write();
        }

        /// <summary>The new lines added to library\adjusted.csv, on a worker thread (at a save, and every so many lines).</summary>
        public static void Write()
        {
            if (writing || pending.Count == 0 || PortraitFolder.Folder.Length == 0) return;
            string path = Path.Combine(PortraitFolder.Folder, PortraitAdjustMath.ListFile);
            var rows = new List<AdjustRow>(pending);
            pending.Clear();
            writing = true;
            PortraitStore.Run(() =>
            {
                bool fresh = !File.Exists(path) || new FileInfo(path).Length == 0;
                File.AppendAllText(path, PortraitAdjustMath.Append(rows, fresh));
                return rows.Count;
            }, (n, ex) =>
            {
                writing = false;
                if (ex == null) return;
                // Kept for the next time (a cloud drive busy with the file, the folder offline).
                pending.InsertRange(0, rows);
                if (pending.Count > MostPending) pending.RemoveRange(0, pending.Count - MostPending);
                CouncilLog.WarnOnce("Portraits: adjusted.csv in the library folder could not be written (" + ex.Message + "); tried again later.");
            }, false);
        }

        // ---------------- Debug ----------------

        [DebugAction("Rimfolk", "Portraits: adjusting new people, the balance and the changes (log)", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugLog()
        {
            var keeper = PortraitAdjustKeeper.Instance;
            if (keeper == null) return;
            var lines = keeper.changes.Select(ch => ch.id + " " + PortraitAdjustMath.Word(ch.field) + ": " + ch.from + " to " + ch.to + " (" + ch.picture + ")");
            Log.Message("[Rimfolk] Portraits: adjusting new people to their pictures is " + (On ? "on" : "off") + ". The balance (made/now per value):\n"
                        + keeper.Balance.Describe() + "Changes kept (" + keeper.changes.Count + "):\n" + string.Join("\n", lines));
            Messages.Message("Portraits: the adjuster's balance and changes are in the log.", MessageTypeDefOf.SilentInput, false);
        }

        [DebugAction("Rimfolk", "Portraits: adjust this person to their picture now", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugAdjust(Pawn p)
        {
            if (p == null || p.RaceProps == null || !p.RaceProps.Humanlike) return;
            Arrive(p, false, true);
        }
    }

    /// <summary>
    /// A person coming onto a map, before the game spawns them (not on a load): for the adjuster
    /// (<see cref="PortraitAdjust.Arriving"/>). Stands down with the deeper game hooks off.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SpawnSetup))]
    public static class Patch_PortraitAdjust
    {
        public static void Prefix(Pawn __instance, bool respawningAfterLoad)
        {
            if (respawningAfterLoad || !RimfolkPatches.On) return;
            try
            {
                PortraitAdjust.Arriving(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: a person arriving, for the adjuster", e);
            }
        }
    }
}
