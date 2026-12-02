using System;
using LudeonTK;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the content round 9's three happenings of the gods on the land now (Debug actions, "Rimfolk", "Gods: &lt;god&gt;'s
    /// ... now"), kept out of Gods/OnMap as the others' are. Each calls the happening as its hour would, past its pace and its
    /// reason (what it needs on the map it still needs: young trees the colony planted, open ground past the colony, a door to the
    /// open). The three between two are in OwnBetweenDebug.cs.
    /// </summary>
    public static class R9GDebug
    {
        private static void Say(string text) => Messages.Message("Gods: " + text, MessageTypeDefOf.SilentInput, false);

        private static void Now(OwnHappening h, Func<OwnHappeningsBook, God, Map, int, bool> fire, string none)
        {
            var b = OwnHappenings.Book;
            var map = Find.CurrentMap;
            var g = OwnHappenings.GodOf(h);
            if (b == null || map == null || g == null)
            {
                Say("the gods are off, no game, or no " + OwnHappeningsMath.GodOf(h) + " in this pantheon.");
                return;
            }
            OwnHappenings.forced = h;
            bool done;
            try
            {
                done = fire(b, g, map, Find.TickManager.TicksGame);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods' own happenings, round 9: a dev action", e);
                done = false;
            }
            finally
            {
                OwnHappenings.forced = null;
            }
            Say(done ? Gods.Name(g) + "'s " + OwnHappeningsMath.Name(h).ToLowerInvariant() + ": under way." : none);
        }

        [DebugAction("Rimfolk", "Gods: Helios's saplings taken now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void Saplings() => Now(OwnHappening.HeliosSaplings, (b, g, m, n) => R9GLand.Saplings(b, g, m, n), "no young trees the colony planted near its middle.");

        [DebugAction("Rimfolk", "Gods: Murmur's spring on the hillside now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void Spring() => Now(OwnHappening.MurmurSpring, (b, g, m, n) => R9GLand.Spring(b, g, m, R9GLand.SpringSpot(m), n), "no open natural ground out past the colony.");

        [DebugAction("Rimfolk", "Gods: Tamiu's stray cat on the doorstep now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void StrayCat() => Now(OwnHappening.MogStrayCat, (b, g, m, n) => R9GLand.StrayCat(b, g, m, R9GLand.Doorstep(m), n), "no door of the colony's to the open, or no cat in the game.");
    }
}
