using System.Linq;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The gods' places as the gods' intentions read them (Gods/GodIntentions.cs), through GodPlaces' and Shrines' public
    /// members only: one adapter, so the places' own rework can point these at its members (KeptPlacesOf, IsHoly,
    /// IsDesecrated) without the intentions changing.
    /// </summary>
    public static class GodIntentionPlaces
    {
        /// <summary>The god's places on a home's map (a shrine, an altar, a sacred tree).</summary>
        public static int Count(Map map, God g) => map == null || g == null ? 0 : GodPlaces.PlacesOf(map, g);

        /// <summary>The god's places on the map that are kept (tended lately).</summary>
        public static int Kept(Map map, God g) => map == null || g == null ? 0 : Shrines.Of(map, g).Count(r => !GodPlaces.Neglected(r));

        /// <summary>One of the god's places on the map is let go untended.</summary>
        public static bool Neglected(Map map, God g) => map != null && g != null && Shrines.Of(map, g).Any(GodPlaces.Neglected);

        /// <summary>
        /// One of the god's places on the map was desecrated lately. Nothing reads that yet (a place torn down already moves
        /// the god's favour, which the intentions read as an offence); the places' rework points this at its own.
        /// </summary>
        public static bool Desecrated(Map map, God g) => false;

        /// <summary>A rival of the god has a place on the map.</summary>
        public static bool RivalPlace(Map map, God g) => map != null && g != null && Gods.Rivals(g).Any(r => r != null && Count(map, r) > 0);
    }
}
