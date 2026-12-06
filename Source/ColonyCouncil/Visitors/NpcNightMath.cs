using System;

namespace ColonyCouncil
{
    /// <summary>What a visitor sleeps on for the night, by their people's means (Visitors/NpcNights.cs).</summary>
    public enum NightForm
    {
        None,
        /// <summary>A free guest bed of the colony's, rented for silver (Hospitality).</summary>
        GuestBed,
        /// <summary>Furs on the ground: a tribal people's bedroll of fur or leather.</summary>
        Furs,
        /// <summary>The game's bedroll, carried and laid out.</summary>
        Bedroll,
        /// <summary>The game's double bedroll, for two who sleep together.</summary>
        DoubleBedroll,
        /// <summary>Alpha Memes' stone-framed bedroll, a medieval people's.</summary>
        StoneBedroll,
        DoubleStoneBedroll,
        /// <summary>VFE Classical's tent, for a medieval people with the means (a caravan with its beasts, a titled one).</summary>
        Tent
    }

    /// <summary>One sleeper's night as the rules see it (NpcNights.Plan fills it).</summary>
    public sealed class NightFacts
    {
        /// <summary>Their people's age: 0 tribal, 1 medieval, 2 industrial, 3 spacer, 4 beyond (IdleHoursMath.AgeOf).</summary>
        public int age = 2;
        /// <summary>A free guest bed of the colony's for them, and the fee in their purse.</summary>
        public bool rent;
        /// <summary>They sleep beside their partner, who is of the same group.</summary>
        public bool couple;
        /// <summary>Their group has the means for a tent: a caravan with pack beasts, a titled one among them.</summary>
        public bool means;
        public bool child;
        /// <summary>The mods in the player's list: VFE Classical's tent, Alpha Memes' stone-framed bedrolls.</summary>
        public bool tentOn, stoneOn;
    }

    /// <summary>
    /// The plain rules for the nights of the people staying on the map who sleep out (NPC mind 3, point 13, the player's go,
    /// 6 December 2026): a free guest bed rented for silver where the colony has Hospitality's, else what their people carry
    /// (furs for a tribe, a bedroll, a double bedroll for two, Alpha Memes' stone-framed ones for a medieval people, VFE
    /// Classical's tent for those with the means) laid out at dusk and packed at first light, and a small fire with one of
    /// them on watch in turns; the guards' turns by day. No game types, so the tests can check them.
    /// </summary>
    public static class NpcNightMath
    {
        // ---------------- What they sleep on ----------------

        /// <summary>What this one sleeps on tonight, by their means and their people's age.</summary>
        public static NightForm FormFor(NightFacts f)
        {
            if (f == null) return NightForm.None;
            if (f.rent) return NightForm.GuestBed;
            bool two = f.couple && !f.child;
            if (f.age <= 0) return NightForm.Furs;
            if (f.age == 1)
            {
                if (f.tentOn && f.means && !two && !f.child) return NightForm.Tent;
                if (f.stoneOn) return two ? NightForm.DoubleStoneBedroll : NightForm.StoneBedroll;
            }
            return two ? NightForm.DoubleBedroll : NightForm.Bedroll;
        }

        /// <summary>The def laid out for a form (the game's own, or the mods' by name), null for none or a rented bed.</summary>
        public static string DefName(NightForm f)
        {
            switch (f)
            {
                case NightForm.Furs:
                case NightForm.Bedroll:
                    return "Bedroll";
                case NightForm.DoubleBedroll:
                    return "BedrollDouble";
                case NightForm.StoneBedroll:
                    return "AM_StoneBedroll";
                case NightForm.DoubleStoneBedroll:
                    return "AM_DoubleStoneBedroll";
                case NightForm.Tent:
                    return "VFEC_Tent";
                default:
                    return null;
            }
        }

        /// <summary>The game's own form to fall back on when a mod's def isn't there: a bedroll, a double one for two.</summary>
        public static NightForm Fallback(NightForm f) =>
            f == NightForm.DoubleStoneBedroll ? NightForm.DoubleBedroll : f == NightForm.StoneBedroll || f == NightForm.Tent ? NightForm.Bedroll : f;

        /// <summary>Two sleep in it.</summary>
        public static bool Shared(NightForm f) => f == NightForm.DoubleBedroll || f == NightForm.DoubleStoneBedroll;

        /// <summary>Something of their own laid out on the ground (not a rented bed, not nothing).</summary>
        public static bool Laid(NightForm f) => f != NightForm.None && f != NightForm.GuestBed;

        /// <summary>
        /// What it is made of, by their people's age, the first that the game has: a tribe's furs and leathers, a medieval
        /// people's cloth or leather, an industrial people's cloth, a spacer's synthread; a stone frame of stone blocks; a tent of
        /// cloth or leather.
        /// </summary>
        public static string[] StuffFor(NightForm f, int age)
        {
            if (f == NightForm.Furs) return FurStuff;
            if (f == NightForm.StoneBedroll || f == NightForm.DoubleStoneBedroll) return StoneStuff;
            if (f == NightForm.Tent) return new[] { "Cloth", "Leather_Plain" };
            if (age <= 0) return FurStuff;
            if (age == 1) return new[] { "Leather_Plain", "Cloth" };
            if (age == 2) return new[] { "Cloth", "Leather_Plain" };
            return new[] { "Synthread", "Cloth" };
        }

        public static readonly string[] FurStuff = { "Leather_Bear", "Leather_Wolf", "Leather_Fox", "Leather_Plain" };
        public static readonly string[] StoneStuff = { "BlocksGranite", "BlocksLimestone", "BlocksSandstone", "BlocksSlate", "BlocksMarble" };

        // ---------------- When ----------------

        /// <summary>Dusk: their beds are laid out (from seven in the evening till eleven).</summary>
        public const int LayFrom = 19, LayTo = 23;

        /// <summary>First light: packed up (from six in the morning till ten); what's still out at one is put away quietly.</summary>
        public const int PackFrom = 6, PackTo = 10, ClearFrom = 13;

        public static bool LayHour(int hour) => hour >= LayFrom && hour < LayTo;

        public static bool PackHour(int hour) => hour >= PackFrom && hour < PackTo;

        /// <summary>The hours their night lasts, from dusk to first light: they lie down in their own bed then, not on the ground.</summary>
        public static bool NightHour(int hour) => hour >= LayFrom || hour < PackFrom;

        private const int HourTicks = 2500;

        /// <summary>Ticks from this hour (and ticks into it) to the next first light.</summary>
        public static int TicksToDawn(int hour, int tickInHour)
        {
            hour = ((hour % 24) + 24) % 24;
            int hours = hour < PackFrom ? PackFrom - hour : 24 - hour + PackFrom;
            return Math.Max(0, hours * HourTicks - Math.Max(0, Math.Min(HourTicks - 1, tickInHour)));
        }

        /// <summary>They stay the night: their stay goes on to within two hours of first light, or its end isn't known (-1).</summary>
        public static bool Overnight(int ticksLeft, int hour, int tickInHour) => ticksLeft < 0 || ticksLeft >= TicksToDawn(hour, tickInHour) - 2 * HourTicks;

        // ---------------- The fire and the watch ----------------

        /// <summary>The fewest grown-ups sleeping out for a small fire of their own.</summary>
        public const int MinFire = 2;

        /// <summary>
        /// A small fire of their own: two grown-ups or more sleeping out, a people below the spacers' (whose lamps and heaters
        /// are their own), and no fire of theirs there already (Rimfolk's camping visits light one: VisitorCamp).
        /// </summary>
        public static bool FireFor(int grownOut, int age, bool ownFire) => !ownFire && grownOut >= MinFire && age <= 2;

        /// <summary>
        /// The guards' turns by day: one guard keeps watch from six in the morning till ten at night; two or more share it in
        /// four-hour turns, half of them (rounded up) on watch, the turns going round from day to day. Off watch, a guard
        /// does as the others do.
        /// </summary>
        public static bool GuardOnDuty(int index, int guards, int hour, int day)
        {
            if (guards <= 0 || index < 0 || index >= guards) return false;
            hour = ((hour % 24) + 24) % 24;
            if (guards == 1) return hour >= 6 && hour < 22;
            int onDuty = (guards + 1) / 2;
            int shift = hour / 4 + Math.Max(0, day) * 6;
            for (int k = 0; k < onDuty; k++)
                if (((shift * onDuty + k) % guards + guards) % guards == index) return true;
            return false;
        }

        // ---------------- Rent ----------------

        /// <summary>The fee for a rented guest bed: the bed's own (Hospitality's, the player's to set) or, not known, a fair price.</summary>
        public static int Fee(int bedFee) => bedFee < 0 ? FallbackFee : bedFee;

        public const int FallbackFee = 15;

        // ---------------- How long ----------------

        /// <summary>Ticks to lay it out: furs thrown down quickest, a bedroll unrolled, a tent pitched longest; the fire built.</summary>
        public static (int min, int max) LayTicks(NightForm f, bool fire)
        {
            if (fire) return (500, 750);
            switch (f)
            {
                case NightForm.Furs: return (200, 320);
                case NightForm.Tent: return (900, 1300);
                case NightForm.StoneBedroll:
                case NightForm.DoubleStoneBedroll:
                    return (450, 650);
                case NightForm.GuestBed: return (120, 200);
                default: return (300, 450);
            }
        }

        /// <summary>Ticks to pack it up again: about half the laying out, the fire put out quickly.</summary>
        public static (int min, int max) PackTicks(NightForm f, bool fire)
        {
            if (fire) return (200, 300);
            var (lo, hi) = LayTicks(f, false);
            return (Math.Max(120, lo / 2), Math.Max(180, hi / 2));
        }

        /// <summary>Groups' nights kept at most (the oldest go first): a few groups at a time is usual.</summary>
        public const int MaxNights = 24;

        /// <summary>Beds laid out at most for one group (a big caravan's people share).</summary>
        public const int MaxBeds = 14;

        /// <summary>How far from the middle of their spot their beds go, and how much room is kept round each.</summary>
        public const int BedRadius = 9;

        /// <summary>The chance of a word as they lay out, rent or pack their bed.</summary>
        public const float LineChance = 0.15f;
    }
}
