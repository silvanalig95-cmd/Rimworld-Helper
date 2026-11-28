using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the newcomers and the tree not of this land (Debug actions, "Rimfolk", "Newcomers: ..."): what the record holds,
    /// the lands next to this one each way, a wave of newcomers now, a year on for them, a tree from far away now and found.
    /// </summary>
    public static class NewcomerDebug
    {
        private static void Say(string text) => Messages.Message("Newcomers: " + text, MessageTypeDefOf.SilentInput, false);

        [DebugAction("Rimfolk", "Newcomers: what the record holds (log)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugRecord()
        {
            var b = NewcomerBook.Of(Find.CurrentMap);
            if (b == null) return;
            Log.Message("[Rimfolk] The newcomers' record here:\n" + b.Describe());
            Say("written to the log.");
        }

        [DebugAction("Rimfolk", "Newcomers: the lands next to this one (log)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugLands()
        {
            Log.Message("[Rimfolk] The lands next to this one, by climate:\n" + NewcomerLands.DevNeighbours(Find.CurrentMap));
            Say("written to the log.");
        }

        [DebugAction("Rimfolk", "Newcomers: newcomers from another land now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugWave()
        {
            var map = Find.CurrentMap;
            Find.WindowStack.Add(new FloatMenu(new[] { NewcomerDir.Warm, NewcomerDir.Cold, NewcomerDir.Wet, NewcomerDir.Dry }
                .Select(d => new FloatMenuOption(d.ToString().ToLowerInvariant(), () => Say(NewcomerArrivals.DevWave(map, d)))).ToList()));
        }

        [DebugAction("Rimfolk", "Newcomers: a year on (spread and judged)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugYearOn() => Say(NewcomerArrivals.DevYearOn(Find.CurrentMap));

        [DebugAction("Rimfolk", "Newcomers: a tree not of this land takes root now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugTree() => Say(StrangeTree.DevRoot(Find.CurrentMap));

        [DebugAction("Rimfolk", "Newcomers: the tree not of this land found now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugFound() => Say(StrangeTree.DevFound(Find.CurrentMap));
    }
}
