using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>How a stay beside a corpse ends: still feeding, fed, not fed by it at all, or on too long.</summary>
    public enum HelixanFeedEnd : byte
    {
        Go,
        Fed,
        NotFed,
        TooLong
    }

    /// <summary>
    /// Helixans going to corpses to feed (Integrations/HelixanFeed.cs; the player, 5 December 2026: "I just wonder if the
    /// game makes the pawn by themselves go to corpses and stand around them to feed ... I'd like to make sure the game does
    /// that by itself"; their pick: only corpses the colony doesn't need). Alpha Genes' corpse feeding gene gives its
    /// carrier a whole-body hediff that rots every corpse within five cells and feeds the carrier from it, but nothing in
    /// Alpha Genes takes them there. The rules, kept pure (no game types) for the tests.
    /// </summary>
    public static class HelixanFeedMath
    {
        /// <summary>Alpha Genes' gene, and the hediff it puts on the whole body whose comp does the feeding (radius 5, every 500 ticks).</summary>
        public const string GeneName = "AG_CorpseFeeding", HediffName = "AG_Helixien";

        /// <summary>
        /// How far round a corpse no corpse the colony needs may lie: the comp's reach (five cells) from someone standing
        /// beside it, so they never rot one of the colony's own while feeding.
        /// </summary>
        public const int GuardCells = 6;

        /// <summary>The farthest corpse they walk to, in cells as the crow flies.</summary>
        public const float MostWalk = 70f;

        /// <summary>Fed: they stop at this share of their food.</summary>
        public const float FullAt = 0.97f;

        /// <summary>After this long beside a corpse with their food no higher than it was, it isn't feeding them (a body that can't feed this way): they eat as usual for a day.</summary>
        public const int CheckAfterTicks = 1600;

        /// <summary>The longest stay beside a corpse at a time (two hours); hungry still, they come back to it.</summary>
        public const int MostTicks = 5000;

        /// <summary>
        /// The ways of the colony that eat people: there a fresh body is meat for the butcher, as an animal's is.
        /// </summary>
        public static readonly string[] EatPeoplePrecepts =
        {
            "Cannibalism_Acceptable", "Cannibalism_Preferred", "Cannibalism_RequiredStrong", "Cannibalism_RequiredRavenous"
        };

        /// <summary>The colony eats people, by its ways' precepts (defNames).</summary>
        public static bool EatsPeople(IEnumerable<string> preceptDefNames)
        {
            if (preceptDefNames == null) return false;
            foreach (var n in preceptDefNames)
                if (n != null && Array.IndexOf(EatPeoplePrecepts, n) >= 0)
                    return true;
            return false;
        }

        /// <summary>
        /// A corpse the colony doesn't need (the player's pick): never one of the colony's own people or a guest, never
        /// someone close to one of the colony (kin, a partner, a bonded animal), never something that isn't flesh (a
        /// machine), and never a fresh carcass still good for the butcher (an animal's, or a person's where the colony eats
        /// people). Raiders, strangers, wild animals and anything already rotting are theirs.
        /// </summary>
        public static bool MayFeedOn(bool flesh, bool humanlike, bool ours, bool guest, bool close, bool fresh, bool colonyEatsPeople)
        {
            if (!flesh || ours || guest || close) return false;
            if (fresh && (!humanlike || colonyEatsPeople)) return false;
            return true;
        }

        /// <summary>Another corpse within <see cref="GuardCells"/> of it (a square, as the comp's reach may be).</summary>
        public static bool Near(int dx, int dz) => Math.Abs(dx) <= GuardCells && Math.Abs(dz) <= GuardCells;

        /// <summary>How a stay beside a corpse goes, with their food now and when they began, and how long they've been there.</summary>
        public static HelixanFeedEnd Stop(float food, float startFood, int waited)
        {
            if (food >= FullAt) return HelixanFeedEnd.Fed;
            if (waited >= CheckAfterTicks && food <= startFood + 0.005f) return HelixanFeedEnd.NotFed;
            if (waited >= MostTicks) return HelixanFeedEnd.TooLong;
            return HelixanFeedEnd.Go;
        }
    }
}
