using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// What other people are doing (the player, 2 December 2026: "Same as I do, you know, for my own colonists, right? I
    /// don't know why this information is hidden for NPCs."). The game's inspect text says what someone is doing only for
    /// the colony's own people and those it hosts (prisoners, guests); a visitor, a trader, a camper, an envoy, a raider,
    /// another people's animal or machine and a wild animal get no such line. This builds the same line for them: the
    /// game's words for their job ("Sitting by the camp fire.", "Hauling steel."), the lord's own report before it where
    /// their group has one (a ritual, a party), and where the job only says they stand, wait or walk about, what their
    /// group is there for, in plain words ("Visiting the colony: wandering.", "At their camp: waiting.", "Leaving."). It goes
    /// into the inspect text (Patch_NpcDoingInspect), RimHUD's panel (RimHud_Doing) and the hover card for everyone on the
    /// map (Hud/HudHoverCard.cs). Built at most once a frame for each pawn (the inspect text is asked for several times a
    /// frame while someone is selected); the group's words are looked up once for each duty and kind of group.
    /// </summary>
    public static class NpcDoing
    {
        /// <summary>The setting ("Show what other people are doing", on the map), with the deeper game hooks the inspect line needs.</summary>
        public static bool On => RimfolkPatches.On && (ColonyCouncilMod.Settings?.othersDoing ?? true);

        /// <summary>Whether the game leaves the line out for them and Rimfolk adds it (NpcDoingMath.ShouldAdd).</summary>
        public static bool Applies(Pawn p) =>
            p != null && NpcDoingMath.ShouldAdd(true, p.Spawned, p.Dead, p.jobs != null, p.Faction != null && p.Faction.IsPlayer,
                p.HostFaction != null && p.HostFaction.IsPlayer, p.InMentalState);

        private static readonly Dictionary<int, (int frame, string line, string job)> built = new Dictionary<int, (int, string, string)>();
        private static Game game;

        /// <summary>The line for them this frame ("Visiting the colony: wandering."), or null when there's nothing to say.</summary>
        public static string LineFor(Pawn p) => p == null ? null : Get(p).line;

        private static (int frame, string line, string job) Get(Pawn p)
        {
            if (game != Current.Game)
            {
                game = Current.Game;
                built.Clear();
            }
            int frame = Time.frameCount;
            if (built.TryGetValue(p.thingIDNumber, out var b) && b.frame == frame) return b;
            string line = null, job = null;
            try
            {
                (line, job) = Build(p);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("what other people are doing", e);
            }
            if (built.Count > 64) built.Clear();
            var made = (frame, line, job);
            built[p.thingIDNumber] = made;
            return made;
        }

        private static (string line, string job) Build(Pawn p)
        {
            var jobs = p.jobs;
            var job = jobs?.curJob;
            string jobWords = job != null ? jobs.curDriver?.GetReport() : null;
            var lord = p.GetLord();
            // The lord's own report goes first, as the game writes it for its own people ("Attending party: standing.").
            string lordWords = lord?.LordJob?.GetReport(p);
            string group = !lordWords.NullOrEmpty() ? lordWords : NpcDoingMath.IsPlain(job?.def?.defName) ? GroupWords(p, lord) : null;
            // Why they're at it, when the camp's need sent them (CampMind.cs): "the camp has food for a day"; else when their
            // own mind did (NpcMind.cs): the thing they came for, an old face, their mood.
            string why = CampTracker.CampOf(p)?.WhyFor(p) ?? NpcMind.WhyFor(p);
            return (NpcDoingMath.WithWhy(NpcDoingMath.Compose(group, jobWords), why), jobWords);
        }

        /// <summary>
        /// The game's inspect text with the line under what they carry or hold, where the game puts its own colonists' line;
        /// left as it is when it already says what they're doing (a version of the game or another mod that shows it).
        /// </summary>
        public static string AddTo(string text, Pawn p)
        {
            var b = Get(p);
            if (b.line.NullOrEmpty() || NpcDoingMath.AlreadyShown(text, b.line) || NpcDoingMath.AlreadyShown(text, b.job)) return text;
            LookPrefixes();
            return NpcDoingMath.Insert(text, b.line, carrying, equipped);
        }

        // ---------------- The game's own words for the lines above it ----------------

        private static LoadedLanguage prefixesIn;
        private static string carrying, equipped;

        private static void LookPrefixes()
        {
            var lang = LanguageDatabase.activeLanguage;
            if (prefixesIn == lang && lang != null) return;
            prefixesIn = lang;
            carrying = "Carrying".CanTranslate() ? "Carrying".Translate().Resolve() + ":" : null;
            equipped = "Equipped".CanTranslate() ? "Equipped".Translate().Resolve() + ":" : null;
        }

        // ---------------- What their group is there for ----------------

        private static readonly Dictionary<string, (string home, string away)> dutyWords = new Dictionary<string, (string, string)>();
        private static readonly Dictionary<Type, (string home, string away)> lordWords = new Dictionary<Type, (string, string)>();

        /// <summary>
        /// What their group is there for, in plain words: by their duty where it says the same whatever the group (leaving,
        /// stealing, digging through), else by the kind of group (visiting the colony, trading, at their camp), the kind's
        /// own words first and then those of the kind it is made from. Away from the colony's home map, the words for there
        /// where they differ ("Fighting" for "Attacking the colony"). Null for a group with no words.
        /// </summary>
        public static string GroupWords(Pawn p, Lord lord)
        {
            (string home, string away) keys = (null, null);
            string duty = p?.mindState?.duty?.def?.defName;
            if (duty != null && !dutyWords.TryGetValue(duty, out keys))
            {
                string key = NpcDoingMath.IsLeaving(duty) ? Known(NpcDoingMath.LeavingKey) : Known(NpcDoingMath.DutyKey(duty));
                keys = (key, key == null ? null : Known(key + NpcDoingMath.AwaySuffix));
                dutyWords[duty] = keys;
            }
            if (keys.home == null && lord?.LordJob != null) keys = LordKeys(lord.LordJob.GetType());
            if (keys.home == null) return null;
            string use = keys.away != null && p?.Map != null && !p.Map.IsPlayerHome ? keys.away : keys.home;
            return use.Translate().Resolve();
        }

        private static (string home, string away) LordKeys(Type t)
        {
            if (lordWords.TryGetValue(t, out var keys)) return keys;
            string key = null;
            for (var x = t; x != null && x != typeof(LordJob) && x != typeof(object) && key == null; x = x.BaseType) key = Known(NpcDoingMath.LordKey(x.Name));
            keys = (key, key == null ? null : Known(key + NpcDoingMath.AwaySuffix));
            lordWords[t] = keys;
            return keys;
        }

        private static string Known(string key) => key != null && key.CanTranslate() ? key : null;
    }
}
