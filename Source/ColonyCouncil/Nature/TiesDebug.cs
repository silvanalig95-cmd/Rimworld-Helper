using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the living land's ties (Debug actions, "Rimfolk", "Ties: ..."): the season read as a god's temper now, a rite's
    /// answer brought forward, one of the land's questions asked now, and what the ties' book holds.
    /// </summary>
    public static class TiesDebug
    {
        private static void Say(string text) => Messages.Message("Ties: " + text, MessageTypeDefOf.SilentInput, false);

        [DebugAction("Rimfolk", "Ties: this season read as a god's temper now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugRead() => Say(TiesSeasons.DevRead(Find.CurrentMap));

        [DebugAction("Rimfolk", "Ties: a rite's answer at the next hour", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugDawn() => Say(TiesSeasons.DevDawn(Find.CurrentMap));

        [DebugAction("Rimfolk", "Ties: one of the land's questions now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugAsk()
        {
            var map = Find.CurrentMap;
            Find.WindowStack.Add(new FloatMenu(TiesMath.Questions.Select(q => new FloatMenuOption(q, () =>
            {
                var tracker = DilemmaTracker.For(map) ?? CouncilGameComponent.Instance?.dilemmas;
                Say(tracker != null && tracker.TryFire(true, d => d.defName == q) ? "asked." : "couldn't be asked now (a question is waiting, or its moment isn't here).");
            })).ToList()));
        }

        [DebugAction("Rimfolk", "Ties: what the ties' book holds (log)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBook()
        {
            var b = TiesBook.Instance;
            if (b == null) return;
            Log.Message("[Rimfolk] The ties' book:\n  seasons: " + string.Join("; ", b.seasons) + "\n  fields: " + string.Join("; ", b.fields) + "\n  answers: " + string.Join("; ", b.answers)
                        + "\n  temper: " + string.Join("; ", b.temper) + "\n  kinds: " + string.Join("; ", b.kinds) + "\n  kept: " + string.Join("; ", b.kept)
                        + "\n  trends: " + string.Join("; ", b.trends) + "\n  drawn: " + string.Join("; ", b.drawn) + "\n  seen: " + string.Join("; ", b.seen));
            Say("written to the log.");
        }
    }
}
