using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The game's taming for PokéWorld's Pokémon (the player, 28 November 2026: "I think I should also be able to tame them
    /// in addition to catching. And taming should be difficult according to the Pokemon, but should also be an alternative
    /// way to make them join you"; their pick "Tame, hard by rarity"). PokéWorld turns the game's taming off for every
    /// Pokémon (a postfix on TameUtility.CanTame, another on the animals tab's tame box). With the setting pokemonTaming on:
    /// <list type="bullet">
    /// <item>Its "no" is undone for a Pokémon wherever the game's own answer was yes (the answer is read before its postfix
    /// and given back after), so the Tame order and the animals tab's box work on them as on any wild animal.</item>
    /// <item>A tame attempt on a Pokémon is rolled as if it were at least this wild, by PokéWorld's rarity
    /// (<see cref="PokeWorldWildMath.TamingWildness"/>): up to 3 as itself (first stages tame like ordinary animals), 4 to 6
    /// at 0.75, 7 to 9 at 0.9, a legendary at 0.985, the thrumbo's (the game's own curve of the chance against wildness,
    /// held flat at that value for the one attempt). Its legendaries' wildness is 0.985 meanwhile (Integrations/PokeWorldWild.cs),
    /// since the game tames nothing at 1.</item>
    /// <item>A tamed Pokémon learns obedience at once, as one caught in a ball does (PokéWorld's commands need it); PokéWorld
    /// itself counts it as caught in the Pokédex once it is the colony's.</item>
    /// </list>
    /// Found by name; nothing without PokéWorld.
    /// </summary>
    public static class PokeWorldTaming
    {
        public static bool On => RimfolkPatches.On && (ColonyCouncilMod.Settings?.pokemonTaming ?? true);

        /// <summary>The game's own answer to the last CanTame or tame box, read before PokéWorld's postfix.</summary>
        internal static bool canTameBefore, boxBefore;

        private static FieldInfo curveField;
        private static bool curveLooked;
        private static SimpleCurve curve;
        private static List<CurvePoint> held;

        /// <summary>The game's curve of the tame chance against wildness (InteractionWorker_RecruitAttempt's), or null.</summary>
        private static SimpleCurve Curve()
        {
            if (curveLooked) return curve;
            curveLooked = true;
            try
            {
                curveField = AccessTools.Field(typeof(InteractionWorker_RecruitAttempt), "TameChanceFactorCurve_Wildness");
                curve = curveField?.GetValue(null) as SimpleCurve;
            }
            catch (Exception e)
            {
                curve = null;
                CouncilLog.ErrorOnce("PokéWorld taming: the game's tame chance curve", e);
            }
            if (curve == null) CouncilLog.WarnOnce("PokéWorld taming: the game's tame chance curve wasn't found, so Pokémon tame by their own wildness alone.");
            return curve;
        }

        /// <summary>A wild Pokémon about to be tamed: the curve held at the chance its rarity gives, for this one attempt.</summary>
        internal static void Hold(Pawn recipient)
        {
            if (held != null || !On || recipient == null || recipient.Faction != null || !PokeWorldLink.IsPokemon(recipient) || recipient.RaceProps?.Animal != true) return;
            var c = Curve();
            if (c == null) return;
            float own;
            try
            {
                own = recipient.GetStatValue(StatDefOf.Wildness);
            }
            catch
            {
                return;
            }
            float w = PokeWorldWildMath.TamingWildness(PokeWorldLink.RarityOf(recipient.def), PokeWorldLink.LegendaryRace(recipient.def), own);
            float factor = c.Evaluate(w);
            held = new List<CurvePoint>(c.Points);
            c.SetPoints(new[] { new CurvePoint(0f, factor), new CurvePoint(1f, factor) });
        }

        /// <summary>The curve as the game has it, after the attempt.</summary>
        internal static void Release()
        {
            if (held == null) return;
            try
            {
                curve?.SetPoints(held);
            }
            finally
            {
                held = null;
            }
        }

        /// <summary>A Pokémon just tamed (or caught) learns obedience, as PokéWorld gives one caught in a ball.</summary>
        internal static void Joined(Pawn recruiter, Pawn recruitee)
        {
            if (!On || recruitee?.training == null || recruitee.Faction != Faction.OfPlayer || !PokeWorldLink.IsPokemon(recruitee)) return;
            try
            {
                var obedience = TrainableDefOf.Obedience;
                if (obedience == null || recruitee.training.HasLearned(obedience) || !recruitee.training.CanAssignToTrain(obedience).Accepted) return;
                recruitee.training.Train(obedience, recruiter, complete: true);
                recruitee.training.SetWantedRecursive(obedience, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("PokéWorld taming: obedience for a tamed one", e);
            }
        }
    }

    /// <summary>The game's own answer to "can this be tamed", read before PokéWorld's postfix turns it to no (<see cref="PokeWorldTaming"/>).</summary>
    [HarmonyPatch(typeof(TameUtility), nameof(TameUtility.CanTame))]
    public static class Patch_PokemonCanTameBefore
    {
        public static bool Prepare() => PokeWorldLink.Active;

        public static string StandsDownWhy() => PokeWorldLink.Active ? "" : "PokéWorld isn't loaded";

        [HarmonyPriority(Priority.First)]
        public static void Postfix(bool __result) => PokeWorldTaming.canTameBefore = __result;
    }

    /// <summary>PokéWorld's "no" undone for a Pokémon the game would tame (<see cref="PokeWorldTaming"/>).</summary>
    [HarmonyPatch(typeof(TameUtility), nameof(TameUtility.CanTame))]
    public static class Patch_PokemonCanTameAfter
    {
        public static bool Prepare() => PokeWorldLink.Active;

        public static string StandsDownWhy() => PokeWorldLink.Active ? "" : "PokéWorld isn't loaded";

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (!__result && PokeWorldTaming.canTameBefore && PokeWorldTaming.On && PokeWorldLink.IsPokemon(pawn)) __result = true;
        }
    }

    /// <summary>The animals tab's tame box, as the game has it, read before PokéWorld hides it on Pokémon.</summary>
    [HarmonyPatch(typeof(PawnColumnWorker_Tame), "HasCheckbox")]
    public static class Patch_PokemonTameBoxBefore
    {
        public static bool Prepare() => PokeWorldLink.Active;

        public static string StandsDownWhy() => PokeWorldLink.Active ? "" : "PokéWorld isn't loaded";

        [HarmonyPriority(Priority.First)]
        public static void Postfix(bool __result) => PokeWorldTaming.boxBefore = __result;
    }

    /// <summary>The tame box shown again on a Pokémon the game would show it on.</summary>
    [HarmonyPatch(typeof(PawnColumnWorker_Tame), "HasCheckbox")]
    public static class Patch_PokemonTameBoxAfter
    {
        public static bool Prepare() => PokeWorldLink.Active;

        public static string StandsDownWhy() => PokeWorldLink.Active ? "" : "PokéWorld isn't loaded";

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (!__result && PokeWorldTaming.boxBefore && PokeWorldTaming.On && PokeWorldLink.IsPokemon(pawn)) __result = true;
        }
    }

    /// <summary>A tame attempt on a Pokémon rolled at its rarity's wildness (<see cref="PokeWorldTaming.Hold"/>), the game's curve put back after.</summary>
    [HarmonyPatch(typeof(InteractionWorker_RecruitAttempt), nameof(InteractionWorker_RecruitAttempt.Interacted))]
    public static class Patch_PokemonTameChance
    {
        public static bool Prepare() => PokeWorldLink.Active;

        public static string StandsDownWhy() => PokeWorldLink.Active ? "" : "PokéWorld isn't loaded";

        public static void Prefix(Pawn recipient)
        {
            try
            {
                PokeWorldTaming.Hold(recipient);
            }
            catch (Exception e)
            {
                PokeWorldTaming.Release();
                CouncilLog.ErrorOnce("PokéWorld taming: the chance by rarity", e);
            }
        }

        public static Exception Finalizer(Exception __exception)
        {
            PokeWorldTaming.Release();
            return __exception;
        }
    }

    /// <summary>A Pokémon tamed learns obedience, as one caught does (<see cref="PokeWorldTaming.Joined"/>).</summary>
    [HarmonyPatch]
    public static class Patch_PokemonTamedObeys
    {
        public static bool Prepare() => PokeWorldLink.Active && TargetMethod() != null;

        public static string StandsDownWhy() => PokeWorldLink.Active ? "" : "PokéWorld isn't loaded";

        public static MethodBase TargetMethod() => AccessTools.Method(typeof(InteractionWorker_RecruitAttempt), nameof(InteractionWorker_RecruitAttempt.DoRecruit),
            new[] { typeof(Pawn), typeof(Pawn), typeof(string).MakeByRefType(), typeof(string).MakeByRefType(), typeof(bool), typeof(bool) });

        public static void Postfix(Pawn recruiter, Pawn recruitee) => PokeWorldTaming.Joined(recruiter, recruitee);
    }
}
