using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Good and bad everyday events set apart (the player, 3 December 2026; the rules are EventPaceMath's): each everyday
    /// event's sign read once from its def (its letter, the game's own sorting, or one of Rimfolk's events' own letter), and
    /// its weight by the settings "Good everyday events" and "Bad everyday events" where a storyteller draws one event among
    /// many. Threats (by their category) are left to the threats' own setting. Nothing is weighed with both at 100% or with
    /// the deeper game hooks off.
    /// <list type="bullet">
    /// <item>the game's, the DLCs' and the mods' storytellers' draws by an event's chance (the everyday pool, a pool
    /// storyteller's categories, a cycle of a kind): <see cref="Patch_EventSignWeight"/> on the chance itself;</item>
    /// <item>Rimfolk's events drawn by a storyteller: the same chance, which their own builds on, and their half-share cap
    /// weighed alike (HappeningTracker.ShareFactor);</item>
    /// <item>Rimfolk's events on its own timer: HappeningTracker's own draw;</item>
    /// <item>a way's named happenings: their picks' weights, their whole kept so they come as often (StoryPace).</item>
    /// </list>
    /// Parts that send one event they name (traders, visitors, a single event on its clock) draw nothing and are left as they are.
    /// </summary>
    public static class EventSigns
    {
        private static CouncilSettings S => ColonyCouncilMod.Settings;

        public static float Good => EventPaceMath.Clamp(S?.goodEvents ?? EventPaceMath.Default);
        public static float Bad => EventPaceMath.Clamp(S?.badEvents ?? EventPaceMath.Default);

        /// <summary>Good and bad events are weighed now: the deeper game hooks on, and one of the two settings away from 100%.</summary>
        public static bool Weighing => RimfolkPatches.On && !EventPaceMath.AsTheGame(Good, Bad);

        private static readonly Dictionary<IncidentDef, EventSign> signs = new Dictionary<IncidentDef, EventSign>();

        /// <summary>A threat by its category: left to the threats' setting.</summary>
        public static bool IsThreat(IncidentDef def) =>
            def?.category != null && (def.category == IncidentCategoryDefOf.ThreatBig || def.category == IncidentCategoryDefOf.ThreatSmall);

        /// <summary>The event's sign, read once: one of Rimfolk's by its own letter, any other by its def's letter or the game's own sorting.</summary>
        public static EventSign Sign(IncidentDef def)
        {
            if (def == null) return EventSign.Neutral;
            if (signs.TryGetValue(def, out var s)) return s;
            var ext = def.GetModExtension<HappeningExtension>();
            s = ext != null ? EventPaceMath.OfRimfolk(ext.letter?.defName, ext.threat, ext.battle) : EventPaceMath.Of(def.defName, def.letterDef?.defName);
            signs[def] = s;
            return s;
        }

        /// <summary>The factor on an everyday event's chance where it is drawn: by its sign while weighing, 1 for a threat or anything else.</summary>
        public static float Weight(IncidentDef def)
        {
            if (def == null || !Weighing || IsThreat(def)) return 1f;
            return EventPaceMath.Weight(Sign(def), Good, Bad);
        }

        // ---------------- The everyday pool as the game has it, for the settings' line ----------------

        private static (float weight, string biome) poolKey = (-1f, null);
        private static float poolGood = EventPaceMath.GameGoodShare, poolBad = EventPaceMath.GameBadShare;

        /// <summary>An event's own chance as the game sets it (Royalty's own where it has one), before anything weighs it.</summary>
        private static float BaseOf(IncidentDef d) => d.baseChanceWithRoyalty >= 0f && ModsConfig.RoyaltyActive ? d.baseChanceWithRoyalty : d.baseChance;

        /// <summary>
        /// The shares of good and bad events in the everyday pool at home as the game has it, by weight, from the defs loaded:
        /// the game's, the DLCs' and the mods' everyday events at home that can come on this land (the map's, or any land's
        /// on the main menu), and Rimfolk's among them at their setting and never more than half of them. Read again only when
        /// Rimfolk's events' weight or the land changes; the base game's shares when nothing can be read.
        /// </summary>
        public static void PoolShares(out float good, out float bad)
        {
            float weight = S == null || !S.eventsFromStoryteller ? 0f : Math.Max(0.05f, Math.Min(4f, S.storytellerEventWeight));
            BiomeDef biome = Current.ProgramState == ProgramState.Playing ? Find.CurrentMap?.Biome : null;
            var key = (weight, biome?.defName);
            if (key != poolKey)
            {
                poolKey = key;
                try
                {
                    float[] theirs = new float[3], ours = new float[3];
                    var misc = IncidentCategoryDefOf.Misc;
                    foreach (var d in DefDatabase<IncidentDef>.AllDefsListForReading)
                    {
                        if (d == null || d.category != misc || !d.TargetTagAllowed(IncidentTargetTagDefOf.Map_PlayerHome)) continue;
                        float w = BaseOf(d);
                        if (w <= 0f) continue;
                        var ext = d.GetModExtension<HappeningExtension>();
                        if (ext != null)
                        {
                            if (!ext.retired) ours[(int)Sign(d)] += w * weight;
                            continue;
                        }
                        if (biome != null ? !d.allowedBiomes.NullOrEmpty() && !d.allowedBiomes.Contains(biome) || d.disallowedBiomes != null && d.disallowedBiomes.Contains(biome)
                                : !d.allowedBiomes.NullOrEmpty()) continue;
                        theirs[(int)Sign(d)] += w;
                    }
                    float t = theirs[0] + theirs[1] + theirs[2], o = ours[0] + ours[1] + ours[2];
                    // Rimfolk's events are never more than half of the pool (HappeningTracker.ShareFactor).
                    float cut = o > t && o > 0f ? t / o : 1f;
                    float all = t + o * cut;
                    if (all > 0f)
                    {
                        poolGood = (theirs[(int)EventSign.Good] + ours[(int)EventSign.Good] * cut) / all;
                        poolBad = (theirs[(int)EventSign.Bad] + ours[(int)EventSign.Bad] * cut) / all;
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("good and bad events: the everyday pool's shares", e);
                    poolGood = EventPaceMath.GameGoodShare;
                    poolBad = EventPaceMath.GameBadShare;
                }
            }
            good = poolGood;
            bad = poolBad;
        }
    }

    /// <summary>
    /// An everyday event's chance where a storyteller draws one among many (StorytellerComp.IncidentChanceFinal reads it, and
    /// so does Rimfolk's half-share cap): times the setting for its sign while good and bad events are weighed. A threat, an
    /// event with neither sign, or both settings at 100% keep the chance as the game has it.
    /// </summary>
    [HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.BaseChanceThisGame), MethodType.Getter)]
    public static class Patch_EventSignWeight
    {
        public static void Postfix(IncidentWorker __instance, ref float __result)
        {
            if (__result <= 0f || !EventSigns.Weighing) return;
            try
            {
                var def = __instance?.def;
                if (def != null) __result *= EventSigns.Weight(def);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("good and bad events: an event's chance", e);
            }
        }
    }
}
