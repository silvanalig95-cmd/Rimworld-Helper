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
        /// One of the god's places on the map lies defiled by raiders and not yet cleansed (GodPlaces.IsDesecrated; Shrines.Of
        /// leaves defiled places out, so this looks at the book's records itself).
        /// </summary>
        public static bool Desecrated(Map map, God g)
        {
            var b = Worship.Book;
            if (b == null || map == null || g == null) return false;
            return b.shrines.Any(s => s != null && !s.pending && s.Live && s.god == g.id && s.thing.Map == map && GodPlaces.IsDesecrated(s.thing));
        }

        /// <summary>One of the god's places on the map is known as holy (a prayer was answered there).</summary>
        public static bool Holy(Map map, God g) => map != null && g != null && Shrines.Of(map, g).Any(r => GodPlaces.IsHoly(r.thing));

        /// <summary>A rival of the god has a place on the map.</summary>
        public static bool RivalPlace(Map map, God g) => map != null && g != null && Gods.Rivals(g).Any(r => r != null && Count(map, r) > 0);
    }
}
