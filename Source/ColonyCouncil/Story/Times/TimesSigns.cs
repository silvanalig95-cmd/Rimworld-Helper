using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// What is seen on the map as a time's cause shows itself (the player, 7 December 2026: "tracks, a sick animal found
    /// dead, smoke on the horizon"; TimesStoryMath.SignKinds): a wild animal of the land found dead near the edge of the
    /// colony's land (a sickness among the animals, a winter that starves them), wild brush trampled flat in a line in from
    /// the edge (a great beast came through), ash and smoke at the edge (a fire beyond the hills, a farmstead burned). Once,
    /// as the time begins, at the seat, never on a home in space; never on the colony's fields, its home area, its roofs, a
    /// building or what lies on the ground; with the Quiet Wonders' effects where they are on (flies, footprints, smoke), the
    /// game's own else. Nothing here hurts anyone: never an animal that bursts or burns as it dies (a boomalope), never the
    /// grass an anima tree or a gauranlen grows around it, only the land's own wild plants where the colony can see them.
    /// </summary>
    public static class TimesSigns
    {
        /// <summary>Shows a sign at the seat; where to look at it (null when there was no fit place), and the animal it was (a carcass's, else null).</summary>
        public static LookTargets Show(string sign, Map map, out ThingDef race)
        {
            race = null;
            if (sign.NullOrEmpty() || map == null || !Homes.IsHome(map) || MapFacts.InVacuum(map)) return null;
            try
            {
                switch (sign)
                {
                    case "carcass": return Carcass(map, out race);
                    case "trampled": return Trampled(map);
                    case "smoke": return Smoke(map);
                    default: return null;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: a sign on the map", e);
                return null;
            }
        }

        /// <summary>Open wild ground, away from what the colony keeps.</summary>
        private static bool Wild(IntVec3 c, Map map) =>
            c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && !c.Roofed(map) && !map.areaManager.Home[c] && c.GetZone(map) == null && c.GetFirstBuilding(map) == null
            && c.GetFirstPawn(map) == null && c.GetFirstItem(map) == null;

        /// <summary>A wild spot a few steps in from the edge of the land.</summary>
        private static bool NearEdge(Map map, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (!CellFinder.TryFindRandomEdgeCellWith(c => Wild(c, map), map, 0f, out var edge)) return false;
            return CellFinder.TryFindRandomCellNear(edge, map, 8, c => Wild(c, map) && !c.OnEdge(map), out cell);
        }

        /// <summary>A wild animal of the land, a grazer of middling size, found dead near the edge; flies over it.</summary>
        private static LookTargets Carcass(Map map, out ThingDef race)
        {
            race = null;
            var biome = map.Biome;
            if (biome == null || !NearEdge(map, out var cell)) return null;
            var kinds = BiomeAnimals.Of(biome).Where(k => k?.RaceProps != null && k.RaceProps.Animal && !k.RaceProps.predator && !k.RaceProps.Dryad
                                                          && k.RaceProps.baseBodySize >= 0.5f && k.RaceProps.baseBodySize <= 3f && QuietDeath(k.race)).ToList();
            if (!kinds.TryRandomElementByWeight(k => BiomeAnimals.Commonality(biome, k), out var kind)) return null;
            var beast = PawnGenerator.GeneratePawn(kind);
            if (beast == null) return null;
            GenSpawn.Spawn(beast, cell, map);
            beast.Kill(null);
            // Another mod may stop a death: then no living animal is left behind, and the words say only what people say.
            if (!beast.Dead)
            {
                if (!beast.Destroyed) beast.Destroy();
                return null;
            }
            race = kind.race;
            var corpse = beast.Corpse;
            if (QuietWondersFx.Scatter(map, "QW_Fly", cell.ToVector3Shifted(), 3, 0.8f) == 0) FleckMaker.ThrowDustPuff(cell, map, 0.5f);
            return corpse != null && corpse.Spawned ? new LookTargets(corpse) : new LookTargets(cell, map);
        }

        /// <summary>
        /// A kind that only lies down as it dies: no burst, fire or other death of its own (a boomalope's blast would start a
        /// fire at the edge of the land), nothing that explodes when killed.
        /// </summary>
        private static bool QuietDeath(ThingDef race)
        {
            if (race?.race == null) return false;
            var death = race.race.deathAction?.workerClass;
            if (death != null && death != typeof(DeathActionWorker_Simple)) return false;
            return !(race.GetCompProperties<CompProperties_Explosive>()?.explodeOnKilled ?? false);
        }

        /// <summary>
        /// Wild brush and grass trampled flat in a broad line in from the edge, footprints along it: only the land's own wild
        /// plants (no tree, no crop, nothing sown, never the grass an anima tree or a gauranlen grows), where the colony can see.
        /// </summary>
        private static LookTargets Trampled(Map map)
        {
            if (!CellFinder.TryFindRandomEdgeCellWith(c => Wild(c, map), map, 0f, out var edge)) return null;
            var wild = new HashSet<ThingDef>(map.wildPlantSpawner?.AllWildPlants ?? map.Biome?.AllWildPlants ?? new List<ThingDef>());
            var center = map.Center;
            int length = Rand.RangeInclusive(14, 22), flattened = 0;
            IntVec3 mid = IntVec3.Invalid;
            for (int i = 0; i < length; i++)
            {
                var at = (edge.ToVector3() + (center.ToVector3() - edge.ToVector3()).normalized * i).ToIntVec3();
                if (!at.InBounds(map)) break;
                if (map.areaManager.Home[at] || at.GetZone(map) != null) break;
                if (i == length / 2) mid = at;
                foreach (var c in GenRadial.RadialCellsAround(at, 1.5f, true))
                {
                    if (!c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || map.areaManager.Home[c] || c.GetZone(map) != null) continue;
                    if (c.GetPlant(map) is Plant p && p.Spawned && !p.sown && wild.Contains(p.def) && !p.def.plant.IsTree && p.def.plant.harvestedThingDef == null)
                    {
                        p.Destroy();
                        flattened++;
                    }
                }
                if (i % 3 == 0 && !QuietWondersFx.Show(map, "QW_Footprint", at.ToVector3Shifted())) FleckMaker.ThrowDustPuff(at, map, 0.4f);
            }
            if (flattened == 0) return null;
            return new LookTargets(mid.IsValid ? mid : edge, map);
        }

        /// <summary>Ash on the ground near the edge and smoke rising there.</summary>
        private static LookTargets Smoke(Map map)
        {
            if (!NearEdge(map, out var cell)) return null;
            var ash = DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Ash");
            if (ash != null)
                foreach (var c in GenRadial.RadialCellsAround(cell, 2.2f, true))
                    if (c.InBounds(map) && Wild(c, map) && Rand.Chance(0.6f))
                        FilthMaker.TryMakeFilth(c, map, ash);
            var at = cell.ToVector3Shifted();
            if (QuietWondersFx.Scatter(map, "QW_Smoke", at, 4, 1.5f) == 0)
                for (int k = 0; k < 4; k++)
                    FleckMaker.ThrowSmoke(at + new Vector3(Rand.Range(-1f, 1f), 0f, Rand.Range(-1f, 1f)), map, 1.5f);
            QuietWondersFx.Scatter(map, "QW_Ember", at, 2, 1f);
            return new LookTargets(cell, map);
        }
    }
}
