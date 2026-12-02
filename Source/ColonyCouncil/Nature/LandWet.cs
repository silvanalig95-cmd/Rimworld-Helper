using System;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How wet the season has been on a map, for the land's still water (Nature/LandWater.cs): one method, the seam the
    /// water reads through. It reads the colony's weather record (Weather/WeatherBook.cs: the wet, snowy and dry days of the
    /// last two weeks against the land's usual rain) and any drought or flood going on (the game's, Vanilla Events
    /// Expanded's, the region's), leaned by the land's climate (Weather/LandClimate.cs; TiesMath.Wet): a dry season reads a
    /// little drier and a very dry one more so, a wet one wetter, the seasons of a drought year a drought and those of a year
    /// of floods a flood; and while the neighbours draw from the colony's water (the council's answer, Nature/TiesCouncil.cs)
    /// a little drier still.
    /// </summary>
    public static class LandWet
    {
        /// <summary>Days of the record read: the last two weeks.</summary>
        public const int Days = 14;

        /// <summary>How wet the season has been, 0 (a drought) to 1 (very wet), 0.5 as usual for this land (LandMath.Wetness).</summary>
        public static float SeasonWet(Map map)
        {
            if (map == null) return 0.5f;
            var book = WeatherBook.Of(map);
            var days = book?.Days;
            int n = 0, wet = 0, snow = 0, run = 0, longest = 0;
            if (days != null)
                foreach (var d in days.Skip(Math.Max(0, days.Count - Days)))
                {
                    if (!d.Counted) continue;
                    n++;
                    if (d.Wet) wet++;
                    if (d.Snowy) snow++;
                    run = d.Dry ? run + 1 : 0;
                    longest = Math.Max(longest, run);
                }
            float record = LandMath.Wetness(n, wet, snow, longest, map.TileInfo?.rainfall ?? 600f, Drought(map), Flood(map));
            return Climate(map, record);
        }

        /// <summary>The record's reading leaned by the season's character and the year's own extreme, and the water drawn.</summary>
        private static float Climate(Map map, float record)
        {
            bool drawn = Drawn(map);
            if (!LandClimate.Works(map)) return drawn ? TiesMath.Wet(record, SeasonKind.Ordinary, false, false, YearKind.Ordinary, true) : record;
            var c = LandClimate.SeasonNow(map);
            // The year's own extreme, in every season of it (as the region's drought or floods the climate starts for it).
            return TiesMath.Wet(record, c.kind, c.extreme, c.snowSeason, c.yearKind, drawn);
        }

        /// <summary>The neighbours draw from the colony's water now (TiesBook.drawn).</summary>
        private static bool Drawn(Map map)
        {
            var book = TiesBook.Instance;
            string until = book == null ? null : TiesBook.Of(book.drawn, Homes.KeyOf(map));
            return until != null && int.TryParse(until, out int t) && Find.TickManager.TicksGame <= t;
        }

        /// <summary>A drought going on: the game's (Odyssey's), Vanilla Events Expanded's, or the region's (a world event).</summary>
        public static bool Drought(Map map)
        {
            if (map?.gameConditionManager == null) return false;
            foreach (var c in map.gameConditionManager.ActiveConditions)
            {
                string n = c?.def?.defName;
                if (n == "Drought" || n == "VEE_Drought") return true;
            }
            return Running("Council_WS_Drought", map);
        }

        /// <summary>The region's floods going on (a world event).</summary>
        public static bool Flood(Map map) => map != null && Running("Council_WS_Flood", map);

        /// <summary>
        /// A world event of this name is running for this home (one set at another home is that home's, as the climate's own
        /// reading of them has it: LandClimate.WorldTemp); with no map, anywhere.
        /// </summary>
        public static bool Running(string defName, Map map = null)
        {
            var ws = WorldSituations.Instance;
            return ws != null && ws.Running.Any(s => s.def?.defName == defName && (map == null || s.ctx?.map == null || s.ctx.map == map));
        }
    }
}
