using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The review of the open ends (docs/review-open-ends.md): what the five reviews of 2 December left "to watch", read
    /// against the code and the game and settled. The rules its fixes read, kept pure (no game types) for the tests.
    /// </summary>
    public static class ReviewOpenEndsMath
    {
        /// <summary>
        /// A powered building an answer marks (a heater, a wall cooler, a standing lamp) runs only where something that carries
        /// power, of a net with power coming in, lies within the game's reach of it (PowerConnectionMaker.ConnectMaxDist): the
        /// game connects it to that and to nothing farther. Anywhere else the answer takes its own fallback (a campfire, a
        /// passive cooler, a torch).
        /// </summary>
        public static bool PoweredHere(bool carrierInReach, bool netHasPower) => carrierInReach && netHasPower;

        /// <summary>
        /// The role the game gives a room: the one whose worker scores it highest, the first of equal scores (Room's own
        /// MaxBy over the room roles). -1 with none.
        /// </summary>
        public static int TopRole(IList<float> scores)
        {
            if (scores == null) return -1;
            int best = -1;
            for (int i = 0; i < scores.Count; i++)
                if (!float.IsNaN(scores[i]) && (best < 0 || scores[i] > scores[best]))
                    best = i;
            return best;
        }

        /// <summary>
        /// A courier takes the stacks that turn soonest first, after stored ones and before the nearest: 0 for one that is
        /// fresh and turns within a few days at the heat it lies in (R13LMath.Turning), else 1 (frozen, never
        /// rotting, or nothing that rots). The meat about to spoil goes before the meat in the freezer.
        /// </summary>
        public static int SpoilRank(bool turning) => turning ? 0 : 1;

        /// <summary>
        /// Too many courier trips at once: the one settled the old way is the waiting trip due soonest (the first of equal
        /// ones), never one set for a later day while another is due before it (a loan's return ten days off). -1 with none.
        /// </summary>
        public static int SettleFirst(IList<int> dues)
        {
            if (dues == null) return -1;
            int best = -1;
            for (int i = 0; i < dues.Count; i++)
                if (best < 0 || dues[i] < dues[best])
                    best = i;
            return best;
        }

        /// <summary>How long a prisoner of a colonist's family is looked at again for the council's question, held back by another waiting.</summary>
        public const float KinAskDays = 3f;

        /// <summary>
        /// The kin in the cells: still to be asked about while a question already waiting (or the council not asking just
        /// now) holds it back, for <see cref="KinAskDays"/> days after they were first seen in the cells; after that, let be.
        /// </summary>
        public static bool KinAskOver(int ticksSince, int ticksPerDay) => ticksSince >= KinAskDays * Math.Max(1, ticksPerDay);

        /// <summary>
        /// Goods promised under one word that an answer counting goods under another may lose to it: the same word; or a
        /// kind ("medicine", "rawfood", "meat", "meals") and a thing of that kind, either way round (medicine promised as a
        /// kind may be the herbal medicine another answer counts by its name). Counted in full, on the safe side.
        /// </summary>
        public static bool Overlaps(string key, bool keyIsKind, string other, bool otherIsKind, bool kindHoldsThing)
        {
            if (key == null || other == null) return false;
            if (key == other) return true;
            return keyIsKind != otherIsKind && kindHoldsThing;
        }
    }
}
