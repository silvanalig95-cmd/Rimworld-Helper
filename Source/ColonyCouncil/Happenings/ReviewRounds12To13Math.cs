using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules the review of content rounds 12 and 13 put right (docs/review-rounds-12-to-13.md), without game types, so
    /// Tools/Tests checks them: which room a bed brought in under a roof may go to, that the wish holds while the bed is being
    /// carried, when a blade set down for its new owner counts as handed over, which hot workshop the heat's event reads, which
    /// cells of a new field the growers may clear, which room a second door may be cut into, and a warm room for the barrels.
    /// </summary>
    public static class RR12Math
    {
        // ---------------- A bed under a roof (R13L-W1) ----------------

        /// <summary>
        /// Where the bed may go, best first (0 a barracks, 1 a bedroom whose bed nobody else has, 2 a storeroom, a workshop or a
        /// room of no other use), or -1: never someone else's bedroom (it would become a shared one), a dining or rec room, a
        /// throne room, a temple, a kitchen or a sickroom, which a bed would turn into a bedroom.
        /// </summary>
        public static int BedRoomRank(string role, bool bedOfAnother)
        {
            if (role == "Barracks") return 0;
            if (role == "Bedroom") return bedOfAnother ? -1 : 1;
            return RR11Math.StoreRoom(role) ? 2 : -1;
        }

        /// <summary>
        /// The wish still stands while its bed is somewhere: standing, being carried to its new place (packed, or its reinstall
        /// still marked), or they have a bed of their own (the game takes the owner off a bed while it is packed and gives it
        /// back when it is set up).
        /// </summary>
        public static bool BedWishHolds(bool onAMap, bool bedStands, bool ownsABed, bool bedMoving) => onAMap && (bedStands || ownsABed || bedMoving);

        // ---------------- A blade of their own (R12L-S3) ----------------

        /// <summary>
        /// The blade handed over: in their hands or pack; or, the hand-over shown on the map, set down for them (it waits forbidden
        /// until it lies at their feet) and still at their feet, or carried off to the stores since while they are free to go and
        /// take it up. Without hand-overs on the map it was theirs from the stores.
        /// </summary>
        public static bool BladeHandedOver(bool inHandsOrPack, bool playOuts, bool spawned, bool forbidden, bool atFeet, bool canFetch) =>
            inHandsOrPack || !playOuts || (spawned && !forbidden && (atFeet || canFetch));

        // ---------------- The workshop in the heat (R13L-E5) ----------------

        public enum HotStep
        {
            Take,
            Skip,
            Stop
        }

        /// <summary>
        /// The workshops read hottest first: one not hot enough ends the search (no cooler one is), one already cooled is passed
        /// over for the next, one hot with nothing cooling it is taken.
        /// </summary>
        public static HotStep HotShop(float roomTemp, bool cooled)
        {
            if (float.IsNaN(roomTemp) || roomTemp < R13LMath.HotRoom) return HotStep.Stop;
            return cooled ? HotStep.Skip : HotStep.Take;
        }

        // ---------------- New fields on wild ground (R13L-E2, E4, E8) ----------------

        /// <summary>A cell for a new field: a young tree on it is cut for the field only where nobody at home holds felling wrong.</summary>
        public static bool FieldCell(bool tree, bool treesAllowed) => !tree || treesAllowed;

        // ---------------- One way out (R13L-C1) ----------------

        /// <summary>A room a second door to the open may be cut into: never a prison cell, nor a freezer (a cooled room kept below freezing).</summary>
        public static bool DoorRoom(bool prisonCell, bool cooled, float temp) => !prisonCell && !(cooled && !float.IsNaN(temp) && temp < 0f);

        // ---------------- Beer in the cold (R12G-E2) ----------------

        /// <summary>A warm room for the barrels: warm enough for the beer to work, and below the heat that spoils it.</summary>
        public static bool WarmForBarrels(float temp, float spoilsAbove) =>
            !float.IsNaN(temp) && temp >= R12GMath.WarmFrom && (float.IsNaN(spoilsAbove) || temp < spoilsAbove);
    }
}
