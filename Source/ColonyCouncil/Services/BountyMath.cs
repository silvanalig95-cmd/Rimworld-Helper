using System;

namespace ColonyCouncil
{
    /// <summary>What kind of enemy a bounty is on, for who would come for it and what they would want of it. Saved by number.</summary>
    public enum EnemyKind : byte
    {
        /// <summary>People of a hostile people (raiders, an outlaw band).</summary>
        People,
        /// <summary>Machines: mechanoids, drones, a mech cluster's guns and buildings.</summary>
        Machines,
        /// <summary>Beasts: a manhunter, a predator that keeps coming, insects.</summary>
        Beasts,
        /// <summary>Anything else (an entity of the void).</summary>
        Other
    }

    /// <summary>How a bounty's hunt ended. Saved by number.</summary>
    public enum BountyEnd : byte
    {
        /// <summary>The enemies are dead or gone while the hunters were at it: paid in full.</summary>
        Done,
        /// <summary>They gave up after days at it.</summary>
        GaveUp,
        /// <summary>None of them is left standing on the land (fallen, fled or carried off).</summary>
        Fled,
        /// <summary>They found no way to the enemies.</summary>
        NoWay,
        /// <summary>The enemies were gone before they came.</summary>
        Gone,
        /// <summary>The colony turned on them.</summary>
        Betrayed
    }

    /// <summary>
    /// A bounty on enemies on the colony's land (docs/bounties.md): the enemy's kind and who comes for it, the band's size and
    /// the price (by the frame's knobs, ServiceMath), why a people would take it and what they ask (silver, goods, or the
    /// spoils), how long the hunters stay at it, what is paid as it ends, and the enemies that stay on the land long enough
    /// for someone to come with an offer unasked. Pure: Tools/Tests/BountyTests.cs checks it.
    /// </summary>
    public static class BountyMath
    {
        // ================= The enemy =================

        /// <summary>The kind of enemy a thing is: a building of a mech cluster or a machine; a person; a beast; anything else.</summary>
        public static EnemyKind KindOf(bool humanlike, bool mechanoid, bool animal, bool building)
        {
            if (building || mechanoid) return EnemyKind.Machines;
            if (humanlike) return EnemyKind.People;
            if (animal) return EnemyKind.Beasts;
            return EnemyKind.Other;
        }

        /// <summary>The calling whose people come for such an enemy for what it leaves: salvagers for machines, hunters for beasts.</summary>
        public static string CallingFor(EnemyKind k) => k == EnemyKind.Machines ? PeoplesMath.Salvagers : k == EnemyKind.Beasts ? PeoplesMath.Hunters : null;

        /// <summary>
        /// A wild animal counts as an enemy for a bounty when it is dangerous: hostile to the colony now (a manhunter, an
        /// insect), or a predator big enough to kill a person (the game's combat power).
        /// </summary>
        public static bool DangerousBeast(bool predator, float combatPower, bool hostile) => hostile || predator && combatPower >= 60f;

        /// <summary>
        /// A wild beast a bounty (and the hired guards) may be set on: one that is a danger to the colony now, hostile to it (a
        /// manhunter), hunting its people or animals, or one that has attacked them lately; never a big predator merely there.
        /// </summary>
        public static bool BeastThreat(bool hostile, bool huntingOurs, bool attackedOurs) => hostile || huntingOurs || attackedOurs;

        /// <summary>Two of one group of enemies: the same people (or kind of beast), and this near each other.</summary>
        public const float GroupCells = 20f;

        // ================= The band and the price =================

        /// <summary>The strength the hunters come with (read as a threat by WarCamps.MakeFightersFor): enough to beat the enemies, a small band at least.</summary>
        public static float BandThreat(float points) => ServiceMath.Clamp((float.IsNaN(points) ? 0f : points) * 2.2f, 300f, 3000f);

        /// <summary>How many hunters come (CampStoryMath.Fighters of the band's threat): three to seven.</summary>
        public static int Fighters(float points) => ServiceMath.Clamp((int)Math.Round(BandThreat(points) / 120f), 3, 7);

        /// <summary>A bounty's fair price: the enemies' strength and the hunters' wages for the road (the frame's knobs).</summary>
        public static int Price(float points, float tiles) => ServiceMath.Price(points, Fighters(points), tiles);

        /// <summary>The road the colony reckons with when it posts a bounty to anyone (tiles): about a day's walk.</summary>
        public const float UsualTiles = 8f;

        // ================= Who takes it =================

        /// <summary>
        /// A people at peace whose goodwill is below this won't take the colony's work (mercenaries and allies aside). It was 0
        /// until 0.419.4; a people a little cool toward the colony still takes paid work (the player, 5 December 2026).
        /// </summary>
        public const int LeastGoodwill = -25;

        /// <summary>
        /// Why this people would take a bounty, or None: they can send fighters, aren't friends of the enemy's people, and are
        /// at peace with the colony (mercenaries work for anyone who pays and isn't at war with them).
        /// </summary>
        public static TakerWhy Why(bool canFight, bool hostileToColony, bool friendOfEnemy, int goodwill, bool ally, bool mercenaries, bool callingFits, bool oldFoe)
        {
            if (!canFight || hostileToColony || friendOfEnemy) return TakerWhy.None;
            if (ally) return TakerWhy.Ally;
            if (mercenaries) return TakerWhy.Mercenaries;
            if (goodwill < LeastGoodwill) return TakerWhy.None;
            if (callingFits) return TakerWhy.Calling;
            if (oldFoe) return TakerWhy.OldFoe;
            return TakerWhy.Peace;
        }

        /// <summary>They would take the spoils instead: what is left of the enemies is what their calling lives by, or what an old foe carried.</summary>
        public static bool SpoilsFit(EnemyKind kind, TakerWhy why, bool remains) =>
            remains && (why == TakerWhy.Calling && (kind == EnemyKind.Machines || kind == EnemyKind.Beasts) || why == TakerWhy.OldFoe && kind == EnemyKind.People);

        /// <summary>They would take goods from the colony's stores instead of silver (mercenaries are paid in silver).</summary>
        public static bool GoodsFit(TakerWhy why) => why != TakerWhy.Mercenaries && why != TakerWhy.None;

        // ================= The hunt =================

        /// <summary>The hunters give up after this many days at it with the enemies still on the land.</summary>
        public const float GiveUpDays = 3f;

        /// <summary>With no way to the enemies, they look for one this many hours before they go home.</summary>
        public const int NoWayHours = 8;

        /// <summary>A share of the price for each of theirs who fell, when the bounty wasn't done; half of it at most.</summary>
        public const float FallenShareEach = 0.15f, FallenShareMost = 0.5f;

        /// <summary>The share of the price owed as a hunt ends: all of it done; a part for those who fell when they gave up or none is left; nothing for no way or nobody there to hunt.</summary>
        public static float Share(BountyEnd end, int fell)
        {
            switch (end)
            {
                case BountyEnd.Done: return 1f;
                case BountyEnd.GaveUp:
                case BountyEnd.Fled:
                    return fell <= 0 ? 0f : Math.Min(FallenShareMost, FallenShareEach * fell);
                default: return 0f;
            }
        }

        /// <summary>What is owed as a hunt ends, in the offer's own coin (silver rounded to tens, goods rounded up; the spoils, 1, only when it is done).</summary>
        public static int Owed(BountyEnd end, int fell, int whole, ServicePay pay)
        {
            if (pay == ServicePay.Spoils) return end == BountyEnd.Done ? 1 : 0;
            return ServiceMath.Part(whole, Share(end, fell), pay == ServicePay.Silver);
        }

        /// <summary>Their people's goodwill as it ends: done and paid, a little; done and short, less; the colony turning on them, much less.</summary>
        public static int Goodwill(BountyEnd end, bool paidInFull) =>
            end == BountyEnd.Betrayed ? -25 : end == BountyEnd.Done ? (paidInFull ? 4 : -8) : 0;

        // ================= An enemy that stays =================

        /// <summary>Enemies on the land this many days (counted only while they stay) may bring someone with an offer.</summary>
        public const float StayDays = 10f;

        /// <summary>Once a day after that, the chance of an offer; never sooner than this after the last for the same group, nor at the colony.</summary>
        public const float OfferDaily = 0.08f, OfferGapDays = 30f, HomeGapDays = 12f;

        /// <summary>An hour more of their stay, counted only while they stay: a gap in the counting (the game was off, a load) counts as an hour or two at most.</summary>
        public static int Stayed(int stayed, int lastSeen, int now)
        {
            if (lastSeen < 0 || now <= lastSeen) return Math.Max(0, stayed);
            int step = Math.Min(now - lastSeen, ServiceMath.HourTicks * 2);
            return Math.Max(0, stayed) + step;
        }

        /// <summary>Someone may come with an offer now: they have stayed long enough, and none came lately for them or at the colony.</summary>
        public static bool MayOffer(int stayedTicks, int lastOffer, int colonyLastOffer, int now)
        {
            if (stayedTicks < (int)(StayDays * ServiceMath.DayTicks)) return false;
            if (lastOffer >= 0 && now - lastOffer < (int)(OfferGapDays * ServiceMath.DayTicks)) return false;
            if (colonyLastOffer >= 0 && now - colonyLastOffer < (int)(HomeGapDays * ServiceMath.DayTicks)) return false;
            return true;
        }

        /// <summary>The day's roll for an offer.</summary>
        public static bool OfferRoll(float roll) => !float.IsNaN(roll) && roll < OfferDaily;

        /// <summary>The key a group of enemies is kept by: their people's, else their kind of beast.</summary>
        public static string GroupKey(string people, string race) => !string.IsNullOrEmpty(people) ? "p:" + people : "r:" + (race ?? "?");

        /// <summary>Groups kept at a home at most.</summary>
        public const int MaxStays = 8;
    }
}
