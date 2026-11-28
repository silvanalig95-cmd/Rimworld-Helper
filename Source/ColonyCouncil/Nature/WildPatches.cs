using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The land's climate as the wild hears it (Weather/LandClimate.cs): a hard winter or a year without a summer, told as it
    /// shows, marks the season hard for the hungry hunters (Nature/WildHunt.cs) and the colony's hunter says what such a winter
    /// brings. Listened to once a game.
    /// </summary>
    public static class WildClimate
    {
        private static bool listening;

        public static void Listen()
        {
            if (listening) return;
            listening = true;
            LandClimate.ExtremeBegan += Began;
        }

        private static void Began(Map map, ClimateExtreme x)
        {
            if (map == null || x == null || !WildBook.PredatorsOn) return;
            bool hard = x.yearKind == YearKind.NoSummer || x.scope == ExtremeScope.Season && (x.seasonKind == SeasonKind.Cold || x.seasonKind == SeasonKind.Snowy) && WildNumbers.RoleNow(map) == 4;
            var b = WildBook.Of(map);
            if (!hard || b == null || b.hardFrom == b.SeasonKeyNow) return;
            b.hardFrom = b.SeasonKeyNow;
            // apart: the colony's hunter, on what a winter like this brings, to nobody in particular.
            WildLife.Say(WildLife.Hunter(map), "hardwinter", null);
        }
    }

    /// <summary>
    /// RimKeeper - Wild Animal Procreation, read and steered softly by name (Keepercraft.RimKeeperAnimals): its settings
    /// (whether it breeds the wild) and its wild animals' mating job giver, which the wild holds back a little for a kind in a
    /// hard season (<see cref="WildMath.MateHold"/>). Rimfolk never makes a wild birth of its own, with RimKeeper or without.
    /// </summary>
    public static class WildRimKeeper
    {
        public const string SettingsType = "Keepercraft.RimKeeperAnimals.Models.RimKeeperAnimalsModSettings";
        public const string MateType = "Keepercraft.RimKeeperAnimals.ThinkNodes.AnimalMateWild_JobGiver";

        private static bool looked;
        private static MethodBase mate;
        private static FieldInfo wildOn;

        private static void Look()
        {
            if (looked) return;
            looked = true;
            try
            {
                var t = AccessTools.TypeByName(MateType);
                mate = t == null ? null : AccessTools.Method(t, "TryGiveJob", new[] { typeof(Pawn) });
                var s = AccessTools.TypeByName(SettingsType);
                wildOn = s == null ? null : AccessTools.Field(s, "ActiveMateWild");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: reading RimKeeper", e);
            }
        }

        public static bool Loaded
        {
            get
            {
                Look();
                return mate != null;
            }
        }

        /// <summary>RimKeeper is loaded and breeds the wild (its own setting).</summary>
        public static bool BreedsWild
        {
            get
            {
                Look();
                if (mate == null) return false;
                try
                {
                    return wildOn == null || wildOn.GetValue(null) is bool b && b;
                }
                catch
                {
                    return true;
                }
            }
        }

        public static MethodBase MateMethod()
        {
            Look();
            return mate;
        }
    }

    /// <summary>With RimKeeper: a wild animal's mating held back now and then while its kind is down for a hard season.</summary>
    [HarmonyPatch]
    public static class Patch_WildRimKeeperMate
    {
        public static bool Prepare() => WildRimKeeper.MateMethod() != null;

        public static MethodBase TargetMethod() => WildRimKeeper.MateMethod();

        public static string StandsDownWhy() => AccessTools.TypeByName(WildRimKeeper.MateType) == null ? "RimKeeper isn't loaded" : "RimKeeper's wild mating isn't the one Rimfolk knows";

        public static bool Prefix(Pawn pawn, ref Job __result)
        {
            if (!RimfolkPatches.On || !WildBook.NumbersOn || pawn == null) return true;
            try
            {
                if (!WildNumbers.HoldMating(pawn)) return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: RimKeeper's mating", e);
                return true;
            }
            __result = null;
            return false;
        }
    }

    /// <summary>How many wild animals the land carries: the game's wish times the wild's (the weather's look, the numbers).</summary>
    [HarmonyPatch(typeof(WildAnimalSpawner), "DesiredAnimalDensity", MethodType.Getter)]
    public static class Patch_WildDensity
    {
        private static readonly AccessTools.FieldRef<WildAnimalSpawner, Map> MapOf = AccessTools.FieldRefAccess<WildAnimalSpawner, Map>("map");

        public static void Postfix(WildAnimalSpawner __instance, ref float __result)
        {
            if (!RimfolkPatches.On || __result <= 0f) return;
            var f = WildBook.FactorsOf(MapOf(__instance));
            if (f != null) __result *= f.animals;
        }
    }

    /// <summary>A kind's weight when the game's spawner picks what comes onto the land: its number, and next to nothing for a bird away for the winter.</summary>
    [HarmonyPatch(typeof(WildAnimalSpawner), "CommonalityOfAnimalNow")]
    public static class Patch_WildCommonality
    {
        private static readonly AccessTools.FieldRef<WildAnimalSpawner, Map> MapOf = AccessTools.FieldRefAccess<WildAnimalSpawner, Map>("map");

        public static void Postfix(WildAnimalSpawner __instance, PawnKindDef def, ref float __result)
        {
            if (!RimfolkPatches.On || __result <= 0f || def == null) return;
            var f = WildBook.FactorsOf(MapOf(__instance));
            if (f == null) return;
            if (f.kinds.TryGetValue(def, out float k)) __result *= k;
            if (f.birdsAway && WildLife.Bird(def)) __result *= WildMath.BirdsAway;
        }
    }

    /// <summary>How many wild plants the land keeps: the game's wish times the weather's look (green more, brown fewer).</summary>
    [HarmonyPatch(typeof(WildPlantSpawner), nameof(WildPlantSpawner.CurrentPlantDensityFactor), MethodType.Getter)]
    public static class Patch_WildPlantDensity
    {
        private static readonly AccessTools.FieldRef<WildPlantSpawner, Map> MapOf = AccessTools.FieldRefAccess<WildPlantSpawner, Map>("map");

        public static void Postfix(WildPlantSpawner __instance, ref float __result)
        {
            if (!RimfolkPatches.On || __result <= 0f) return;
            var f = WildBook.FactorsOf(MapOf(__instance));
            if (f != null) __result *= f.plants;
        }
    }

    /// <summary>How fast a wild plant grows (never one sown): faster on green land, slower on brown.</summary>
    [HarmonyPatch(typeof(Plant), nameof(Plant.GrowthRate), MethodType.Getter)]
    public static class Patch_WildGrowth
    {
        public static void Postfix(Plant __instance, ref float __result)
        {
            if (!WildBook.AnyGrowth || __result <= 0f || __instance.sown || !RimfolkPatches.On || !__instance.Spawned) return;
            var f = WildBook.FactorsOf(__instance.Map);
            if (f != null) __result *= f.growth;
        }
    }

    /// <summary>A wild animal the colony killed on a home map (only once it is really dead: another mod may stop a death), counted against its kind.</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_WildTaken
    {
        public static void Prefix(Pawn __instance, out Map __state)
        {
            __state = null;
            if (!RimfolkPatches.On || !WildBook.NumbersOn || __instance == null || __instance.Dead || !__instance.Spawned || __instance.Faction != null) return;
            if (__instance.RaceProps?.Animal != true || !__instance.Map.IsPlayerHome) return;
            __state = __instance.Map;
        }

        public static void Postfix(Pawn __instance, DamageInfo? dinfo, Map __state)
        {
            if (__state == null || __instance == null || !__instance.Dead) return;
            try
            {
                var by = dinfo?.Instigator as Pawn ?? BeastBook.Slayer(__instance);
                if (by == null || by.Faction != Faction.OfPlayer) return;
                WildNumbers.Taken(__state, __instance, by);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: a kill", e);
            }
        }
    }
}
