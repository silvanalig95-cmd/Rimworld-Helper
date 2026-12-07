using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// When one of the colony dies and a people comes for them (docs/content-B1-proposals.md, proposal 11: the bell-keeper's
    /// funeral, the Roll read at the grave, the Mossborn's tree, the Wardens' lantern). At the grave, once a funeral: the one
    /// who was closest to the dead says one sentence while the others stand, memory lights rise in the dead's own colour,
    /// a candle burns there from dusk, and the animal bonded to the dead comes and lies by it. The people note the grief
    /// shared, named for the dead, so a second people coming for the same dead knows the first came and their visitor says
    /// so. The Mossborn's tree is the dead's tree: its inspect line names them, a cut order on it asks first, and felling
    /// it is felt by the dead's friends and remembered by the Mossborn (the player's answer, 7 December 2026).
    /// </summary>
    public static class PeopleMourn
    {
        private static int Now => Find.TickManager.TicksGame;

        public const string ClosestPool = "Rimfolk_Pool_MournClosest", SecondPool = "Rimfolk_Pool_MournSecond";

        public const string FelledKind = "felledGraveTree";

        private static ThoughtDef felledThought;

        public static ThoughtDef FelledThought => felledThought ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_Mourn_TreeFelled");

        /// <summary>The graves mourned at lately, by the grave's id (unsaved: the vigil and the bell's moment are one funeral).</summary>
        private static readonly Dictionary<int, int> mourned = new Dictionary<int, int>();

        /// <summary>A second people's word waiting to be said: who says it, the first people, the dead, when (unsaved).</summary>
        private static readonly List<(Pawn x, string first, string dead, int due)> seconds = new List<(Pawn, string, string, int)>();

        /// <summary>The dead's trees the player has said may be cut (unsaved), and the one being asked about.</summary>
        private static readonly HashSet<int> mayCut = new HashSet<int>();

        private static int asking = -1;

        public static void Forget()
        {
            mourned.Clear();
            seconds.Clear();
            mayCut.Clear();
            asking = -1;
        }

        // ================= At the grave =================

        /// <summary>One of the colony's own dead in this grave, or null.</summary>
        public static Pawn DeadAt(Building_Grave g) => g?.Corpse?.InnerPawn is Pawn d && d.RaceProps?.Humanlike == true && d.Faction != null && d.Faction.IsPlayer ? d : null;

        /// <summary>A vigil kept at a grave (PlayGroups.Arrived), once the first of them has stood there a while.</summary>
        public static void AtVigil(PlayOut p)
        {
            if (p == null || p.patrol || !(p.place is Building_Grave g) || !g.Spawned) return;
            try
            {
                AtGrave(g, p.hands.Select(h => h.pawn).Where(x => x != null && x.Spawned && x.Map == g.Map).ToList(), true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("one of ours mourned: the vigil", e);
            }
        }

        /// <summary>A bell rung, a name read or a tree planted at a grave (PeopleSigns.Show): the same, those near the grave among them.</summary>
        public static void AtGrave(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map)) return;
            try
            {
                var g = cell.GetFirstThing<Building_Grave>(map);
                if (g != null) AtGrave(g, null, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("one of ours mourned: at the grave", e);
            }
        }

        private static void AtGrave(Building_Grave g, List<Pawn> among, bool lightsHere)
        {
            var dead = DeadAt(g);
            var map = g.Map;
            if (dead == null || map == null) return;
            int now = Now;
            if (mourned.TryGetValue(g.thingIDNumber, out int t) && now >= t && now - t < PeopleLateMath.MournedAgainHours * GenDate.TicksPerHour) return;
            if (mourned.Count > 30) mourned.Clear();
            mourned[g.thingIDNumber] = now;
            // Memory lights in the dead's own colour; the game's glow when Quiet Wonders is off (the moments light their own).
            var at = g.TrueCenter();
            if (!FaceEngine.ColourOf(dead, out var color)) color = new Color(0.78f, 0.86f, 1f);
            if (!QWPeople.RememberedIn(map, at, color) && lightsHere) FleckMaker.ThrowLightningGlow(at, map, 0.8f);
            // A candle at the grave from dusk through the night.
            VisualTouches.Candle(map, g.Position, now + PeopleLateMath.CandleHours * GenDate.TicksPerHour);
            Closest(dead, g, among);
            AnimalBonds.ComeToGrave(dead, g);
        }

        /// <summary>The one who was closest to the dead, there at the grave, says one sentence.</summary>
        private static void Closest(Pawn dead, Building_Grave g, List<Pawn> among)
        {
            if (!Speech.On) return;
            var near = among ?? g.Map.mapPawns.FreeColonistsSpawned.Where(p => p.Position.InHorDistOf(g.Position, 6f)).ToList();
            Pawn best = null;
            int most = 0;
            foreach (var p in near)
            {
                if (p == null || p.Dead || p.Downed || !p.Awake() || p.InMentalState || p.relations == null || !p.RaceProps.Humanlike || p.DevelopmentalStage.Baby()) continue;
                bool partner = p.relations.DirectRelationExists(PawnRelationDefOf.Spouse, dead) || p.relations.DirectRelationExists(PawnRelationDefOf.Lover, dead)
                               || p.relations.DirectRelationExists(PawnRelationDefOf.Fiance, dead);
                bool kin = CloseTo.OwnKin(p, dead);  // a parent, child, brother or sister who got on with them; never blood alone
                int c = PeopleLateMath.Closeness(partner, kin, p.relations.OpinionOf(dead));
                if (c > most)
                {
                    most = c;
                    best = p;
                }
            }
            string tag = PeopleLateMath.ClosestTag(most);
            if (best == null || tag == null) return;
            string line = Flavor.FromPool(ClosestPool, best, null, null, tag);
            if (line.NullOrEmpty()) return;
            // apart: said aloud at the grave of one who is dead, to nobody in particular.
            Speech.Say(best, line.Formatted(dead.LabelShort.Named("DEAD")).Resolve());
        }

        // ================= A second people for the same dead =================

        /// <summary>
        /// An answer sharing the colony's grief with a people (PeopleAfter.Answered, before it is noted): when another people
        /// did so for the same dead lately, this one's visitor says they know, a little later.
        /// </summary>
        public static void Second(HappeningContext hc)
        {
            var f = hc?.faction;
            var x = hc?.stranger;
            string dead = hc?.dead;
            var mem = FactionMemory.Instance;
            if (f == null || x == null || mem == null || dead.NullOrEmpty() || dead == "?") return;
            int now = Now;
            var first = mem.deeds.Where(d => d != null && d.kind == PeopleAfterMath.SharedGrief && d.faction != null && d.faction != f && d.name == dead
                                             && now >= d.tick && now - d.tick <= PeopleLateMath.SecondWithinDays * GenDate.TicksPerDay)
                .OrderByDescending(d => d.tick).FirstOrDefault();
            if (first == null) return;
            if (seconds.Count > 8) seconds.RemoveAt(0);
            seconds.Add((x, first.faction.Name, dead, now + PeopleLateMath.SecondAfterTicks));
        }

        /// <summary>The hour (PeopleAfter.Hourly): a second people's word said, when its visitor is still here and up.</summary>
        public static void Hourly(int now)
        {
            for (int i = seconds.Count - 1; i >= 0; i--)
            {
                var (x, first, dead, due) = seconds[i];
                if (now < due) continue;
                if (now - due > PeopleLateMath.SecondDropHours * GenDate.TicksPerHour || x == null || x.Dead || x.Map == null || !x.Map.IsPlayerHome)
                {
                    seconds.RemoveAt(i);
                    continue;
                }
                if (!x.Spawned || x.Downed || !x.Awake() || x.InMentalState) continue;
                try
                {
                    string line = Flavor.FromPool(SecondPool, x, null, null, "second");
                    // apart: said aloud by their visitor to whoever is near, naming a people and one who is dead.
                    if (line.NullOrEmpty() || Speech.Say(x, line.Formatted(first.Named("FACTION"), dead.Named("DEAD")).Resolve())) seconds.RemoveAt(i);
                }
                catch (Exception e)
                {
                    seconds.RemoveAt(i);
                    CouncilLog.ErrorOnce("one of ours mourned: the second people", e);
                }
            }
        }

        // ================= The dead's tree =================

        /// <summary>The Mossborn's sapling planted beside a grave (MossPlanting.GraveTree): it is the dead's tree, kept.</summary>
        public static void TreePlanted(Plant tree, Pawn by)
        {
            var book = PeopleAfterBook.Instance;
            if (tree == null || !tree.Spawned || book == null) return;
            try
            {
                var map = tree.Map;
                Pawn dead = null;
                foreach (var c in GenRadial.RadialCellsAround(tree.Position, 2.5f, true))
                {
                    if (!c.InBounds(map)) continue;
                    dead = DeadAt(c.GetFirstThing<Building_Grave>(map));
                    if (dead != null) break;
                }
                if (dead == null) return;
                var f = by?.Faction != null && !by.Faction.IsPlayer ? by.Faction : PeoplesD.Friendly(PeoplesMath.Grovekeepers);
                PeopleLateMath.KeepTree(book.deadTrees, PeopleLateMath.TreeEntry(tree.thingIDNumber, dead.thingIDNumber, dead.LabelShort, f?.loadID ?? -1));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("one of ours mourned: the dead's tree", e);
            }
        }

        private static bool TreeFor(Thing t, out int deadId, out string deadName, out Faction f)
        {
            deadId = -1;
            deadName = null;
            f = null;
            var book = PeopleAfterBook.Instance;
            if (!(t is Plant) || book == null || book.deadTrees.Count == 0) return false;
            string entry = PeopleLateMath.TreeOf(book.deadTrees, t.thingIDNumber);
            if (entry == null || !PeopleLateMath.ParseTree(entry, out _, out deadId, out deadName, out int fid)) return false;
            int id = fid;
            f = id < 0 ? null : Find.FactionManager.AllFactionsListForReading.FirstOrDefault(x => x.loadID == id);
            return true;
        }

        private static string PeopleName(Faction f) => f?.Name ?? "CC_Mourn_TheMossborn".Translate().Resolve();

        /// <summary>The dead's tree's inspect line: who planted it, and for whom.</summary>
        public static string InspectLine(Plant p)
        {
            if (!TreeFor(p, out _, out string dead, out var f)) return null;
            return "CC_Mourn_TreeInspect".Translate(PeopleName(f).Named("FACTION"), dead.Named("DEAD")).Resolve();
        }

        /// <summary>
        /// A cut or chop order on the dead's tree (the plant designators): asks first. True lets the order through: not the
        /// dead's tree, or the player has said yes.
        /// </summary>
        public static bool MayDesignate(Thing t, DesignationDef def)
        {
            if (t == null || def == null || mayCut.Contains(t.thingIDNumber)) return true;
            if (!TreeFor(t, out _, out string dead, out var f)) return true;
            if (asking >= 0) return false;
            asking = t.thingIDNumber;
            var tree = t;
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("CC_Mourn_CutAsk".Translate(PeopleName(f).Named("FACTION"), dead.Named("DEAD")), () =>
            {
                asking = -1;
                mayCut.Add(tree.thingIDNumber);
                if (mayCut.Count > 40) mayCut.Clear();
                if (tree.Spawned && tree.Map.designationManager.DesignationOn(tree, def) == null) tree.Map.designationManager.AddDesignation(new Designation(tree, def));
            }, () => asking = -1, true));
            return false;
        }

        /// <summary>
        /// The dead's tree cut down by one of the colony: those who were close to the dead feel it, the Mossborn remember
        /// it, and a message says so.
        /// </summary>
        public static void Felled(Plant tree, Pawn by)
        {
            var book = PeopleAfterBook.Instance;
            if (tree == null || by == null || book == null || !TreeFor(tree, out int deadId, out string deadName, out var f)) return;
            book.deadTrees.RemoveAll(e => PeopleLateMath.ParseTree(e, out int id, out _, out _, out _) && id == tree.thingIDNumber);
            var map = tree.Map;
            Pawn dead = map == null ? null : HappeningWorker_Setting.Graves(map).Select(g => g.Corpse?.InnerPawn).FirstOrDefault(d => d != null && d.thingIDNumber == deadId);
            int felt = 0;
            var thought = FelledThought;
            if (dead != null && thought != null)
                foreach (var p in map.mapPawns.FreeColonistsSpawned.ToList())
                {
                    if (p.relations == null || p.needs?.mood == null) continue;
                    bool partner = p.relations.DirectRelationExists(PawnRelationDefOf.Spouse, dead) || p.relations.DirectRelationExists(PawnRelationDefOf.Lover, dead)
                                   || p.relations.DirectRelationExists(PawnRelationDefOf.Fiance, dead);
                    bool kin = CloseTo.OwnKin(p, dead);  // a parent, child, brother or sister who got on with them; never blood alone
                    if (PeopleLateMath.Closeness(partner, kin, p.relations.OpinionOf(dead)) <= 0) continue;
                    CouncilGameComponent.GiveThought(p, thought);
                    felt++;
                }
            if (f != null && FactionMemory.On && FactionMemory.Remembers(f)) FactionMemory.Note(f, FelledKind, deadName, PeopleLateMath.FelledWeight);
            Notify.Message("CC_Mourn_TreeFelled".Translate(by.Named("PAWN"), deadName.Named("DEAD"), PeopleName(f).Named("FACTION")).Resolve().CapitalizeFirst()
                           + (felt > 0 ? " " + "CC_Mourn_TreeFelledFelt".Translate(deadName.Named("DEAD")).Resolve() : ""),
                new LookTargets(by), MessageTypeDefOf.NegativeEvent, Importance.Notable);
        }
    }

    /// <summary>The Mossborn's tree at a grave names the dead in its inspect text (PeopleMourn).</summary>
    [HarmonyPatch(typeof(Plant), nameof(Plant.GetInspectString))]
    public static class Patch_PeopleMournTreeInspect
    {
        public static void Postfix(Plant __instance, ref string __result)
        {
            if (!RimfolkPatches.On) return;
            try
            {
                string line = PeopleMourn.InspectLine(__instance);
                if (line.NullOrEmpty()) return;
                __result = __result.NullOrEmpty() ? line : __result.TrimEndNewlines() + "\n" + line;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("one of ours mourned: the tree's inspect line", e);
            }
        }
    }

    /// <summary>A cut order on the dead's tree asks first (PeopleMourn.MayDesignate).</summary>
    [HarmonyPatch(typeof(Designator_PlantsCut), nameof(Designator_PlantsCut.DesignateThing))]
    public static class Patch_PeopleMournCut
    {
        public static bool Prefix(Thing t) => !RimfolkPatches.On || PeopleMourn.MayDesignate(t, DesignationDefOf.CutPlant);
    }

    /// <summary>A chop order on the dead's tree asks first (PeopleMourn.MayDesignate).</summary>
    [HarmonyPatch(typeof(Designator_PlantsHarvestWood), nameof(Designator_PlantsHarvestWood.DesignateThing))]
    public static class Patch_PeopleMournChop
    {
        public static bool Prefix(Thing t) => !RimfolkPatches.On || PeopleMourn.MayDesignate(t, DesignationDefOf.HarvestPlant);
    }

    /// <summary>The dead's tree felled by one of the colony (counted before it is gone from the map; PeopleMourn.Felled).</summary>
    [HarmonyPatch(typeof(Plant), nameof(Plant.PlantCollected))]
    public static class Patch_PeopleMournFelled
    {
        public static void Prefix(Plant __instance, Pawn by)
        {
            if (!RimfolkPatches.On || by?.Faction == null || !by.Faction.IsPlayer) return;
            try
            {
                PeopleMourn.Felled(__instance, by);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("one of ours mourned: the tree felled", e);
            }
        }
    }
}
