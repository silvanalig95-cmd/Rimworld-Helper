using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the wild life of the land (Debug actions, "Rimfolk", "Wild: ..."): what the wild's record holds, a season's
    /// turn now, the land set green, brown or under deep snow, the deer driven to the fields, hunters on a herd's trail,
    /// scavengers at a carcass, a hungry hunter come close and its night, the birds leaving and coming back, a fire's run.
    /// </summary>
    public static class WildDebug
    {
        private static void Say(string text) => Messages.Message("Wild: " + text, MessageTypeDefOf.SilentInput, false);

        private static WildBook Book => WildBook.Of(Find.CurrentMap);

        private static int Now => Find.TickManager.TicksGame;

        [DebugAction("Rimfolk", "Wild: what the wild's record holds (log)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugRecord()
        {
            var b = Book;
            if (b == null) return;
            Log.Message("[Rimfolk] The wild's record here:\n" + b.Describe() + "\nRimKeeper: " + (WildRimKeeper.Loaded ? WildRimKeeper.BreedsWild ? "breeds the wild" : "loaded, not breeding the wild" : "not loaded"));
            Say("written to the log.");
        }

        [DebugAction("Rimfolk", "Wild: the season turns now (the numbers a season on)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugSeason()
        {
            var b = Book;
            if (b == null) return;
            b.seasonKey = b.SeasonKeyNow - 1;
            WildNumbers.Day(Find.CurrentMap, b, Now);
            Say(b.Describe().Replace("\n", " | "));
        }

        [DebugAction("Rimfolk", "Wild: the land's look now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugLand()
        {
            var b = Book;
            if (b == null) return;
            Find.WindowStack.Add(new FloatMenu(new[] { WildLand.Usual, WildLand.Green, WildLand.Brown, WildLand.DeepSnow }.Select(l => new FloatMenuOption(l.ToString(), () =>
            {
                b.land = l;
                b.landSince = b.Today;
                b.toldGreen = b.toldBrown = -1;
                b.Refresh();
                if (l == WildLand.Brown) WildWeather.DieBack(Find.CurrentMap);
                Say("the land is " + l + " (it is read again from the weather at the day's pass).");
            })).ToList()));
        }

        [DebugAction("Rimfolk", "Wild: the deep snow drives the grazers to the fields now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugDeer()
        {
            var b = Book;
            if (b != null) Say(WildWeather.Deer(Find.CurrentMap, b, b.Today));
        }

        [DebugAction("Rimfolk", "Wild: small game after a mild winter now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugSpring()
        {
            var b = Book;
            if (b == null) return;
            WildWeather.Spring(Find.CurrentMap, b, SeasonKind.Warm, true);
            Say("done (nothing comes where the land has no small game that suits the season).");
        }

        [DebugAction("Rimfolk", "Wild: hunters on the trail of a herd here now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugFollow()
        {
            var map = Find.CurrentMap;
            var b = Book;
            if (b == null) return;
            foreach (var lord in map.lordManager.lords.ToList())
            {
                if (!(lord?.LordJob is LordJob_ExitMapNear)) continue;
                var herd = lord.ownedPawns.Where(p => WildLife.Wild(p) && WildMath.Prey(WildLife.ClassOf(p.kindDef))).ToList();
                if (herd.Count < WildMath.HerdMin) continue;
                var kind = herd.GroupBy(p => p.kindDef).OrderByDescending(g => g.Count()).First().Key;
                string why = WildHunt.TryFollow(map, b, herd.Where(p => p.kindDef == kind).ToList(), Now, true);
                var p0 = b.Pending.LastOrDefault();
                if (p0 != null)
                {
                    b.Pending.Remove(p0);
                    why = WildHunt.Followers(map, p0, Now);
                }
                Say(why);
                return;
            }
            Say("no herd crossing this map (start a great herd or the game's migration first).");
        }

        [DebugAction("Rimfolk", "Wild: scavengers to a carcass lying out now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugCarcass()
        {
            var b = Book;
            if (b != null) Say(WildHunt.Carcasses(Find.CurrentMap, b, Now, true));
        }

        [DebugAction("Rimfolk", "Wild: a hungry hunter comes close now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBold()
        {
            var b = Book;
            if (b != null) Say(WildHunt.Dusk(Find.CurrentMap, b, Now, true));
        }

        [DebugAction("Rimfolk", "Wild: the hungry hunter's night now (it goes for someone if it can)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBoldNight()
        {
            var b = Book;
            if (b != null) Say(WildHunt.BoldHour(Find.CurrentMap, b, Now, true));
        }

        [DebugAction("Rimfolk", "Wild: the birds leave for the winter now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBirdsLeave()
        {
            var map = Find.CurrentMap;
            var b = Book;
            if (b == null) return;
            Say(WildMigrations.BirdsLeave(map, b, WildLife.On(map)));
        }

        [DebugAction("Rimfolk", "Wild: the birds come back now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBirdsBack()
        {
            var b = Book;
            if (b == null) return;
            if (b.birdsAway < 0) b.birdsAway = b.SeasonKeyNow;
            Say(WildMigrations.BirdsBack(Find.CurrentMap, b, b.birdsAway));
        }

        [DebugAction("Rimfolk", "Wild: animals run from the fire now (needs a big fire)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugFire()
        {
            var b = Book;
            if (b == null) return;
            b.lastFire = -99999;
            Say(WildMigrations.Fire(Find.CurrentMap, b, Now));
        }

        [DebugAction("Rimfolk", "Wild: animals come to drink at the colony's water now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugDrink()
        {
            var b = Book;
            if (b == null) return;
            b.lastDrink = -99999;
            Say(WildMigrations.Drink(Find.CurrentMap, b, b.Today, Now));
        }
    }
}
