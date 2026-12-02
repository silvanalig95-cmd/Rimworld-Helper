using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The review of the answers' shared effects (docs/review-answer-effects.md): the rules its fixes read, kept pure (no
    /// game types) for the tests.
    /// </summary>
    public static class RAEMath
    {
        /// <summary>
        /// The open part of a room's roof is a gap to patch: some of it is open, and under a quarter of the room, the game's
        /// own line for a room that keeps its own warmth (Room.UsesOutdoorTemperature). A walled yard, a garden or a pen left
        /// open on purpose is no gap, and a work party never roofs it over.
        /// </summary>
        public static bool RoofGap(int cells, int open) => cells > 0 && open > 0 && open < (int)Math.Ceiling(cells * 0.25);

        /// <summary>
        /// The plant on a cell keeps a new planting off it: a tree, one somebody sowed (the colony's crop in its field), or
        /// one of the very kind being planted (it grows there already). Wild grass and weeds give way to it.
        /// </summary>
        public static bool PlantKeeps(bool tree, bool sown, bool same) => tree || sown || same;

        /// <summary>
        /// A lesson for a student from outside (the master builder at the gate, another people's apprentice), with one of
        /// the colony to teach them: they aren't the colony's to send anywhere, so the teacher goes to them and teaches them
        /// where they are. One taken in by the same answer is the colony's by then, and goes to their teacher as anyone does.
        /// </summary>
        public static bool TeachWhereTheyAre(bool studentOurs, bool teacherOurs) => !studentOurs && teacherOurs;

        /// <summary>Work handed over to someone who can take it now: alive, one of the colony, and at home on the same map.</summary>
        public static bool CanTakeOver(bool dead, bool ours, bool sameMap) => !dead && ours && sameMap;
    }
}
