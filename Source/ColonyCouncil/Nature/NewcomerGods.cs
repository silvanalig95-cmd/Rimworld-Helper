using System;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The newcomers and the tree not of this land as the colony's people read them (CLAUDE.md, "The gods are unseen"): nothing
    /// says a god did it. When plants from another land come up, or a tree from far away is found, the colonist who holds Hollin
    /// most (the trees and the green things, as the colony tells it) may say they take it for her doing; when animals from another
    /// land come onto it, the one who holds Bellwether most (the beasts and the herds). Each says it over their own head, by the
    /// name they call the god, and the colony's book keeps it as their belief, possibly wrong. When nobody holds her, someone may
    /// still say what "some say" a tree from far away means.
    /// </summary>
    public static class NewcomerGods
    {
        public const string Pool = "Rimfolk_Newc_Pool_Gods";
        public const string Plants = "Hollin", Animals = "Bellwether";

        private static bool Able(Pawn p) => NewcomerArrivals.Able(p) && Worship.Ours(p);

        /// <summary>A believer of the god says it ("plants", "animals", "tree"); true when someone did.</summary>
        public static bool Said(Map map, string tag, string godKey, IntVec3 at)
        {
            if (map == null || !Worship.On || tag.NullOrEmpty()) return false;
            try
            {
                var g = OwnHappenings.God(godKey);
                if (g == null) return false;
                var p = map.mapPawns.FreeColonistsSpawned.Where(Able)
                    .Where(x => GodLore.Credence(x) >= GodLoreMath.BelieverFrom && PawnGods.HoldOf(x, g) >= PawnGodsMath.LeansFrom && !PawnGods.Dreads(x, g))
                    .OrderByDescending(x => PawnGods.HoldOf(x, g)).FirstOrDefault();
                if (p == null) return false;
                string line = Worship.LineWith(Pool, p, g, null, null, tag);
                if (line.NullOrEmpty()) return false;
                // apart: a believer's word on what the whole colony can see on the land, said to nobody in particular.
                Speech.Say(p, line);
                GodLore.Believes(p, g, ("CC_Newc_Belief_" + tag).Translate(Worship.Called(g, p).Named("GOD")).Resolve());
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: a believer's word", e);
                return false;
            }
        }
    }
}
