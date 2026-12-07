using System;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The one closeness rule (<see cref="ClosenessMath"/>) read from the game, for a colonist's own life: a partner always;
    /// a parent, child, brother or sister (by blood, by marriage or by adoption) when they get on; anyone else, other
    /// relatives among them, by how they feel. Everything is read from the first one's side: how <c>a</c> feels about
    /// <c>b</c>.
    /// </summary>
    public static class CloseTo
    {
        /// <summary>A spouse, lover or betrothed of theirs now.</summary>
        public static bool Partner(Pawn a, Pawn b) => a?.relations != null && b != null && a != b && LovePartnerRelationUtility.LovePartnerRelationExists(a, b);

        /// <summary>
        /// A parent or child, a brother or sister (<see cref="ClosenessMath.NearKin"/>). Every relation between the two is
        /// read (the game's GetRelations): a child and a brother or sister are the game's implied relations, never among the
        /// direct ones.
        /// </summary>
        public static bool NearKin(Pawn a, Pawn b)
        {
            if (a?.relations == null || b == null || a == b) return false;
            try
            {
                return a.GetRelations(b).Any(r => r != null && ClosenessMath.NearKin(r.defName));
            }
            catch (Exception)
            {
                // Relations half torn down (one of them just died or is leaving the world): not kin for this.
                return false;
            }
        }

        /// <summary>Their opinion of the other, as the game has it (0 for nobody).</summary>
        public static int Opinion(Pawn a, Pawn b) => a?.relations != null && b != null && a != b ? a.relations.OpinionOf(b) : 0;

        /// <summary>Near kin they get on with (their opinion <see cref="ClosenessMath.KinOpinion"/> or more).</summary>
        public static bool OwnKin(Pawn a, Pawn b) => a?.relations != null && b != null && Opinion(a, b) >= ClosenessMath.KinOpinion && NearKin(a, b);

        /// <summary>The closest there are: a partner, or near kin they get on with.</summary>
        public static bool Closest(Pawn a, Pawn b) => Partner(a, b) || OwnKin(a, b);

        /// <summary>The closest, or anyone they think at least this well of (the heart's, a prayer's, a kind word's "someone close").</summary>
        public static bool Fond(Pawn a, Pawn b, int fromOpinion) => Closest(a, b) || a?.relations != null && b != null && a != b && Opinion(a, b) >= fromOpinion;
    }
}
