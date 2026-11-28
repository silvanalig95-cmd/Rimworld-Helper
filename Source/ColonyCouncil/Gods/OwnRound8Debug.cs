using System;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the content round 8's five happenings of the gods on the land now (Debug actions, "Rimfolk", "Gods: &lt;god&gt;'s
    /// ... now"), kept out of Gods/OnMap as the others' are. Each calls the happening as its hour would, past its pace (what it
    /// needs on the map it still needs: open ground, a beast near the graves, someone out in the cold, poisoned ground by a
    /// tree, open ground out past the colony). The three between two are in OwnBetweenDebug.cs.
    /// </summary>
    public static class R8GDebug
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
                CouncilLog.ErrorOnce("gods' own happenings, round 8: a dev action", e);
                done = false;
            }
            finally
            {
                OwnHappenings.forced = null;
            }
            Say(done ? Gods.Name(g) + "'s " + OwnHappeningsMath.Name(h).ToLowerInvariant() + ": under way." : none);
        }

        [DebugAction("Rimfolk", "Gods: Murmur's fish in the rain now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FishRain() => Now(OwnHappening.MurmurFishRain, (b, g, m, n) => R8GLand.FishRain(b, g, m, n), "no fish of the game's or the mods', or no open ground at home.");

        [DebugAction("Rimfolk", "Gods: Tamiu's cat on the graves now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void GraveWatch() => Now(OwnHappening.MogGraveWatch, (b, g, m, n) =>
        {
            var graves = R8GLand.Graves(m, out var leftOut);
            var places = graves.Concat(leftOut).ToList();
            if (places.Count == 0) places.Add(OwnHappenings.Middle(m));
            var beast = R8GLand.Prowler(m, places)
                        ?? m.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.RaceProps?.Animal == true && p.RaceProps.predator && p.Faction == null && !p.Dead && !p.Downed);
            if (beast == null) return false;
            var place = places.OrderBy(c => c.DistanceToSquared(beast.Position)).First();
            return R8GLand.BeginGraveWatch(b, m, beast, place, n);
        }, "no wild beast of prey on the map, or the cat is already out (it sits until the small hours).");

        [DebugAction("Rimfolk", "Gods: Hush's snow banked up now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void Windbreak() => Now(OwnHappening.HushWindbreak, (b, g, m, n) =>
            R8GLand.Windbreak(b, g, m, R8GLand.CaughtOut(m) ?? m.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => OwnHappenings.Ours(p) && !p.Position.Roofed(m)), n),
            "nobody of the colony out of doors.");

        [DebugAction("Rimfolk", "Gods: Hollin's clean ground now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void CleanGround() => Now(OwnHappening.HollinCleanGround, (b, g, m, n) => R8GLand.CleanGround(b, g, m, R8GLand.PoisonedTree(m, out _), n),
            "no poisoned ground round a living tree near the colony (Biotech's pollution).");

        [DebugAction("Rimfolk", "Gods: Ducat's lost caravan now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void LostCaravan() => Now(OwnHappening.DucatLostCaravan, (b, g, m, n) => R8GLand.LostCaravan(b, g, m, R8GLand.SandSpot(m), n), "no open ground out past the colony.");
    }
}
