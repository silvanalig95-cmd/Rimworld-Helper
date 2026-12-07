using System;

namespace ColonyCouncil
{
    /// <summary>How a colony animal and a visitor's animal take to each other.</summary>
    public enum AnimalMeeting
    {
        Sniff,
        Play,
        Growl
    }

    /// <summary>
    /// The colony's animals notice strangers (content round B1, proposal 2): the rules behind it, with no game types so the
    /// tests can run them. Every chance here is at the animals' moments' pace of 1 (the setting scales them).
    /// </summary>
    public static class StrangerAnimalsMath
    {
        // ---------------- Arrivals ----------------

        /// <summary>A new group on the map: the chance a dog of the colony, free and near, barks at them.</summary>
        public const float BarkChance = 0.6f;
        /// <summary>How near the newcomers a dog must be to bark at them, and how long it stands barking (ticks).</summary>
        public const float BarkRange = 30f;
        public const int BarkTicks = 450;

        // ---------------- Animal meets animal ----------------

        /// <summary>The chance in an hour that a colony animal free near a visitor's animal goes over to it.</summary>
        public const float MeetChance = 0.25f;
        /// <summary>How near the visitor's animal must be (cells).</summary>
        public const float MeetRange = 12f;
        /// <summary>The same two meet at most once in this many days.</summary>
        public const float MeetDays = 1f;

        /// <summary>
        /// How a colony animal of this temperament takes to a visitor's animal: the brave and the proud growl more, the
        /// mischievous and the curious play more, the rest mostly sniff; two of a family (dog and dog), or a young one,
        /// play more.
        /// </summary>
        public static AnimalMeeting MeetingOf(Temper? ours, bool sameFamily, bool young, float roll)
        {
            float growl, play;
            switch (ours)
            {
                case Temper.Brave:
                case Temper.Proud:
                    growl = 0.4f;
                    play = 0.15f;
                    break;
                case Temper.Mischievous:
                case Temper.Curious:
                    growl = 0.08f;
                    play = 0.45f;
                    break;
                case Temper.Timid:
                    growl = 0.03f;
                    play = 0.1f;
                    break;
                default:
                    growl = 0.1f;
                    play = 0.25f;
                    break;
            }
            if (sameFamily) play *= 1.4f;
            if (young) play *= 1.4f;
            play = Math.Min(play, 1f - growl);
            if (roll < growl) return AnimalMeeting.Growl;
            return roll < growl + play ? AnimalMeeting.Play : AnimalMeeting.Sniff;
        }

        // ---------------- A growl, a scuffle, a nip ----------------

        /// <summary>A colonist whose animal it is, this near, calls it off (cells).</summary>
        public const float CallOffRange = 20f;

        /// <summary>
        /// Two animals that growled at each other and were not called off come to blows this often: rare, about once in a
        /// few years in a colony with dogs and visitors with animals (a few such growls a year).
        /// </summary>
        public const float ScuffleChance = 0.08f;
        /// <summary>A scuffle's bites and scratches: small, on either of them (the game's damage, no instigator).</summary>
        public const float ScuffleLow = 2f, ScuffleHigh = 4f;

        /// <summary>
        /// A bad-tempered animal of the colony: the brave and the proud, or a hunter by its kind. Only such an animal growls
        /// at a visitor near it, and only such an animal may nip one.
        /// </summary>
        public static bool BadTempered(Temper? t, bool predator) => t == Temper.Brave || t == Temper.Proud || predator;

        /// <summary>The chance in an hour that a bad-tempered animal, free and within a few cells of a visitor, growls at them.</summary>
        public const float GrowlChance = 0.1f;
        /// <summary>How near the visitor must be (cells), and how seldom one animal growls at visitors (days).</summary>
        public const float GrowlRange = 6f, GrowlDays = 2f;

        /// <summary>
        /// The nip's base chance after a growl at a visitor nobody called it off from, before the shared harm budget: with a
        /// few such growls a year this comes to about one nip in four or five years at the usual settings.
        /// </summary>
        public const float NipBase = 0.05f;
        /// <summary>A nip's size: a small bite on a hand, an arm or a leg.</summary>
        public const float NipLow = 1.5f, NipHigh = 3.5f;

        // ---------------- The herd, the children, the hands ----------------

        /// <summary>A visitor's predator this near the colony's herd sets them shying off, up to this many of them.</summary>
        public const float ShyRange = 10f;
        public const int ShyMost = 4;
        /// <summary>The chance in an hour, for each visitor's predator near the herd; at most once in this many hours for each.</summary>
        public const float ShyChance = 0.5f;
        public const int ShyHours = 6;

        /// <summary>The chance in an hour that a visitor's child near a colony dog plays with it, and how far it may be (cells).</summary>
        public const float ChildPlayChance = 0.3f;
        public const float ChildPlayRange = 15f;
        public const int ChildPlayTicks = 900;

        /// <summary>Herders and tamers also go over to the colony's herd to pet them (the herd, not only its pets).</summary>
        public static bool PetsHerd(string calling) => calling == "herders" || calling == "tamers";

        // ---------------- Remembered ----------------

        /// <summary>An animal remembers a visitor who petted or fed it: this many at most, for this many days.</summary>
        public const int MaxFriends = 60;
        public const int FriendDays = 120;

        /// <summary>It still remembers them: within <see cref="FriendDays"/> (time turned back counts as remembered).</summary>
        public static bool Remembers(int tick, int now, int ticksPerDay) => tick >= 0 && (now < tick || now - tick <= FriendDays * ticksPerDay);

        /// <summary>The chance an animal that remembers a newcomer runs over to greet them (if free and near enough).</summary>
        public const float GreetChance = 0.8f;
        public const float GreetRange = 40f;
    }
}
