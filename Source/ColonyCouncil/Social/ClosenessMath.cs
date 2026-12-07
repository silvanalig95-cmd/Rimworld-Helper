using System;

namespace ColonyCouncil
{
    /// <summary>
    /// Who is close to whom in a colonist's own life, one rule for all of it: the setbacks' and troubles' "someone close",
    /// the heart's, the wishes', the life goals', the stories', a founding's "parted" (FoundingMath.Close). The colony is the
    /// family (CLAUDE.md; the player's answer of 7 December 2026 to B2's question 2), so closeness is what the two feel,
    /// with a relation one part of it and blood never the whole:
    /// <list type="bullet">
    /// <item>a partner (spouse, lover, betrothed) is always close;</item>
    /// <item>a parent or child (by blood, by marriage or by the council's adoption), a brother or sister is close when
    /// they get on: an opinion of <see cref="KinOpinion"/> or more, about what the game's own regard for the relation gives
    /// by itself. One they dislike is not;</item>
    /// <item>anyone else, the other relatives among them (grandparents, cousins, uncles), by how they feel, as a friend
    /// is: an opinion of <see cref="FriendOpinion"/> or more, or a friend's tie in the social web.</item>
    /// </list>
    /// The vendetta (VendettaMath) and what the dead leave (FamilyLifeMath.Closeness) weigh the same parts on one scale.
    /// No game types, so Tools/Tests checks it (ClosenessTests).
    /// </summary>
    public static class ClosenessMath
    {
        /// <summary>A parent, child, brother or sister counts as close from this opinion on.</summary>
        public const int KinOpinion = 10;

        /// <summary>Anyone else is close from this opinion on (a friend's tie in the social web counts as well).</summary>
        public const int FriendOpinion = 60;

        /// <summary>
        /// A parent or child (by blood, by marriage, or the adoptive parent the council named and the child they took in), a
        /// brother or sister (half ones too): the game's relations by their defName. Grandparents, grandchildren, aunts,
        /// uncles, cousins and the rest are not near kin; they are close as anyone is.
        /// </summary>
        public static bool NearKin(string relation)
        {
            switch (relation)
            {
                case "Parent":
                case "Child":
                case "Sibling":
                case "HalfSibling":
                case "Stepparent":
                case "Stepchild":
                case "ParentInLaw":
                case "ChildInLaw":
                case FamilyMath.AdoptiveParentDef:
                case FamilyMath.AdoptedChildDef:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Near kin who count as their own: the two get on (their opinion <see cref="KinOpinion"/> or more).</summary>
        public static bool OwnKin(bool nearKin, int opinion) => nearKin && opinion >= KinOpinion;

        /// <summary>The closest there are: a partner, or near kin they get on with.</summary>
        public static bool Closest(bool partner, bool nearKin, int opinion) => partner || OwnKin(nearKin, opinion);

        /// <summary>Close at all: the closest, a friend the social web knows as one, or anyone they think this well of.</summary>
        public static bool Close(bool partner, bool nearKin, int opinion, bool friendTie) =>
            Closest(partner, nearKin, opinion) || friendTie || opinion >= FriendOpinion;

        // ---------------- Family set right (Council_Asp4_ElderFamily) ----------------

        /// <summary>Two have fallen out: either thinks less of the other than this.</summary>
        public const int FallenOutBelow = 10;

        /// <summary>Two are at peace again: each thinks at least this well of the other.</summary>
        public const int AtPeaceFrom = 20;

        public static bool FallenOut(int mine, int theirs) => Math.Min(mine, theirs) < FallenOutBelow;

        public static bool AtPeace(int mine, int theirs) => Math.Min(mine, theirs) >= AtPeaceFrom;

        /// <summary>The goal's share done: those close to them at peace with them, of all those close to them.</summary>
        public static float PeaceShare(int atPeace, int close) => close <= 0 ? 0f : Math.Max(0f, Math.Min(1f, atPeace / (float)close));
    }
}
