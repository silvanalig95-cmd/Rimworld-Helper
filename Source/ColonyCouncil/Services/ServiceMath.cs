using System;

namespace ColonyCouncil
{
    /// <summary>
    /// What the colony asks for when it hires people from outside for a piece of work (Services/; docs/bounties.md). The
    /// bounty on enemies on the land is the first; later kinds (guards on contract, escorts, work crews, healers, teachers,
    /// scouts, goods on order) go at the end. Saved by number: new ones go at the end.
    /// </summary>
    public enum HiredWork : byte
    {
        /// <summary>A band of hunters comes for enemies on the land and is paid when they are dead or gone.</summary>
        Bounty
    }

    /// <summary>How the colony pays for a piece of work. Saved by number: new ones go at the end.</summary>
    public enum ServicePay : byte
    {
        Silver,
        /// <summary>Goods from the colony's stores they value (a defName, or PlayCarry's word), so many.</summary>
        Goods,
        /// <summary>What the work leaves (a machine's parts, a beast's hide and meat, what the enemies carried), carried off by them.</summary>
        Spoils
    }

    /// <summary>When the colony pays. A bounty is paid when it is done; guards would be paid by the day. Saved by number.</summary>
    public enum ServicePayWhen : byte
    {
        OnDone,
        UpFront,
        PerDay
    }

    /// <summary>Where a request stands. Saved by number: new ones go at the end.</summary>
    public enum RequestStage : byte
    {
        /// <summary>The word is being sent (the caller at the console, the fire being laid).</summary>
        Sending,
        /// <summary>The word is out: offers come in, and the colony may take one.</summary>
        Open,
        /// <summary>An offer was taken: a contract was made from it.</summary>
        Taken,
        /// <summary>Nobody took it, or nobody was chosen, by the time it closed.</summary>
        Lapsed,
        /// <summary>The colony took it back.</summary>
        Withdrawn
    }

    /// <summary>Why a people would take a piece of work, the strongest reason first. Saved by number.</summary>
    public enum TakerWhy : byte
    {
        None,
        /// <summary>The colony's ally.</summary>
        Ally,
        /// <summary>Their living is fighting for pay (the Ashen Banner, a mod's mercenaries).</summary>
        Mercenaries,
        /// <summary>Their calling fits the work: salvagers for machines, hunters for beasts.</summary>
        Calling,
        /// <summary>At war with the enemy's people.</summary>
        OldFoe,
        /// <summary>Only at peace with the colony, for the pay.</summary>
        Peace
    }

    /// <summary>How the colony sends the word out, by its means. Saved by number.</summary>
    public enum WordWay : byte
    {
        None,
        /// <summary>A call over the comms console, where both sides have one.</summary>
        Comms,
        /// <summary>A signal fire laid and lit by the gate, which the neighbours' watchers see.</summary>
        Fire
    }

    /// <summary>
    /// The rules of the frame every hired piece of work shares (docs/bounties.md, "The frame"): a request posted, offers
    /// answering it over some hours, one taken as a contract, the work done on the map, payment settled; and the balance's
    /// knobs, in one place. The bounty's own rules are in <see cref="BountyMath"/>. Pure: Tools/Tests/BountyTests.cs checks them.
    /// </summary>
    public static class ServiceMath
    {
        public const int HourTicks = 2500, DayTicks = 60000;

        // ================= Balance: the knobs =================
        // Every piece of hired work reads its price and whether anyone answers from here, so the balance is tuned in one
        // place (the player, 3 December 2026: "the prices should be according, and maybe it's not that easy to find a
        // specific person for the job ... if it's too OP or so, we can adjust"; docs/bounties.md, "Balance").

        /// <summary>The price: silver a point of the work's danger (the enemies' strength, as the Banner's contract prices a camp).</summary>
        public const float DangerPerPoint = 0.6f;

        /// <summary>The price: what each of their people asks for the risk, and a day's wage each for the road there and back.</summary>
        public const float FeeEach = 40f, DayWage = 10f;

        /// <summary>No piece of work is cheaper than this or dearer than that.</summary>
        public const int MinPrice = 150, MaxPrice = 2500;

        /// <summary>
        /// The chance a people answers at all, by why they would (an ally, mercenaries, a calling that fits, an old foe, merely
        /// at peace: that one by their goodwill, from <see cref="PeaceLeast"/> to <see cref="PeaceMost"/>).
        /// </summary>
        public const float AllyChance = 0.75f, MercenaryChance = 0.65f, CallingChance = 0.55f, OldFoeChance = 0.45f, PeaceLeast = 0.08f, PeaceMost = 0.35f;

        /// <summary>A price half again as high draws this much more.</summary>
        public const float GenerousMore = 0.15f;

        /// <summary>Nearer than this many tiles is close enough; past <see cref="FarTiles"/> few will come, never less than <see cref="FarLeast"/> of the chance.</summary>
        public const float NearTiles = 6f, FarTiles = 40f, FarLeast = 0.25f;

        /// <summary>In winter the roads are hard and fewer set out.</summary>
        public const float WinterFactor = 0.7f;

        /// <summary>Their nearest town's fortune (struggling, poor, steady, thriving, flourishing): a struggling town spares few fighters.</summary>
        public static readonly float[] FortuneFactors = { 0.55f, 0.8f, 1f, 1.1f, 1.15f };

        /// <summary>Their strength: a people of one town spares fewer than one of many.</summary>
        public const float OneTownFactor = 0.8f, ManyTownsFactor = 1.1f;

        /// <summary>Their asking against what the colony offered: an ally less, a calling or an old foe a little less, a mere neighbour more.</summary>
        public const float AllyAsks = 0.85f, CallingAsks = 0.95f, OldFoeAsks = 0.95f, PeaceAsks = 1.15f;

        /// <summary>Now and then an answer is a dear one: they ask half again as much.</summary>
        public const float DearChance = 0.25f, DearFactor = 1.5f;

        /// <summary>Requests open at once at a home (one bounty at a time for now).</summary>
        public const int MaxOpen = 1;

        /// <summary>A signal fire is seen by peoples whose nearest town is this near (tiles); a call over the comms console reaches any people with a radio.</summary>
        public const float FireTiles = 25f;

        // ================= The price =================

        /// <summary>Their people's pay for a piece of work: a fee each for the risk and a day's wage each for the road there and back.</summary>
        public static float Wages(int people, float tiles) => Math.Max(0, people) * (FeeEach + DayWage * 2f * ArriveHours(tiles) / 24f);

        /// <summary>A fair price: the work's danger and their wages, within reason, rounded to tens.</summary>
        public static int Price(float dangerPoints, int people, float tiles)
        {
            float danger = Clamp(float.IsNaN(dangerPoints) ? 0f : dangerPoints, 0f, 10000f) * DangerPerPoint;
            return Clamp(Round10(danger + Wages(people, tiles)), MinPrice, MaxPrice);
        }

        /// <summary>Half again as much: more answer, and sooner.</summary>
        public static int Generous(int price) => Round10(price * 1.5f);

        // ================= Who answers =================

        /// <summary>The chance a people answers, by why they would and their goodwill, before the road, the season and their fortunes.</summary>
        public static float BaseChance(TakerWhy why, int goodwill)
        {
            switch (why)
            {
                case TakerWhy.Ally: return AllyChance;
                case TakerWhy.Mercenaries: return MercenaryChance;
                case TakerWhy.Calling: return CallingChance;
                case TakerWhy.OldFoe: return OldFoeChance;
                case TakerWhy.Peace: return PeaceLeast + (PeaceMost - PeaceLeast) * Clamp(goodwill, 0, 100) / 100f;
                default: return 0f;
            }
        }

        /// <summary>How the distance to their nearest town weighs: full when near, falling off to <see cref="FarLeast"/> far away.</summary>
        public static float DistanceFactor(float tiles)
        {
            if (float.IsNaN(tiles) || tiles <= NearTiles) return 1f;
            if (tiles >= FarTiles) return FarLeast;
            return 1f - (1f - FarLeast) * (tiles - NearTiles) / (FarTiles - NearTiles);
        }

        /// <summary>Their nearest town's fortune (0 struggling to 4 flourishing; -1 unknown, as steady).</summary>
        public static float FortuneFactor(int fortune) => fortune < 0 || fortune >= FortuneFactors.Length ? 1f : FortuneFactors[fortune];

        /// <summary>Their strength by their towns in the world.</summary>
        public static float StrengthFactor(int towns) => towns <= 1 ? OneTownFactor : towns >= 4 ? ManyTownsFactor : 1f;

        /// <summary>The chance they answer with an offer: why, goodwill, a generous price, the road, the season, their fortunes and strength; never sure.</summary>
        public static float AnswerChance(TakerWhy why, int goodwill, bool generous, float tiles, bool winter, int fortune, int towns)
        {
            float c = BaseChance(why, goodwill);
            if (c <= 0f) return 0f;
            if (generous) c += GenerousMore;
            c *= DistanceFactor(tiles) * (winter ? WinterFactor : 1f) * FortuneFactor(fortune) * StrengthFactor(towns);
            return Clamp(c, 0f, 0.9f);
        }

        /// <summary>The chance in words for the window: "likely", "may", "unlikely" (keys CC_Svc_Likely_*).</summary>
        public static string Likely(float chance) => chance >= 0.5f ? "likely" : chance >= 0.25f ? "may" : "unlikely";

        public static float AskFactor(TakerWhy why)
        {
            switch (why)
            {
                case TakerWhy.Ally: return AllyAsks;
                case TakerWhy.Calling: return CallingAsks;
                case TakerWhy.OldFoe: return OldFoeAsks;
                case TakerWhy.Peace: return PeaceAsks;
                default: return 1f;
            }
        }

        /// <summary>
        /// Their asking price in silver: what the colony offered by why they take it, give or take a tenth, more for a longer
        /// road than the colony reckoned with (<paramref name="extraWages"/>), and now and then a dear one (<paramref name="dear"/>).
        /// </summary>
        public static int Asking(int offered, TakerWhy why, float roll, float extraWages, bool dear)
        {
            float r = float.IsNaN(roll) ? 0.5f : Clamp(roll, 0f, 1f);
            float v = Math.Max(0, offered) * AskFactor(why) * (0.9f + r * 0.2f) + Math.Max(0f, float.IsNaN(extraWages) ? 0f : extraWages);
            if (dear) v *= DearFactor;
            return Round10(v);
        }

        /// <summary>The roll for a dear answer.</summary>
        public static bool Dear(float roll) => !float.IsNaN(roll) && roll < DearChance;

        // ================= Time =================

        /// <summary>
        /// The hours after the word is out until a people's answer comes, by the tiles to their nearest town: soon by comms, a
        /// rider's road for a fire seen by their watchers.
        /// </summary>
        public static float AnswerHours(float tiles, bool comms)
        {
            float t = float.IsNaN(tiles) ? 6f : Math.Max(0f, tiles);
            return comms ? Clamp(1f + t * 0.25f, 1f, 6f) : Clamp(3f + t * 0.6f, 3f, 18f);
        }

        /// <summary>The hours until their band walks in once the colony took their offer: some hours, a day or two from far off.</summary>
        public static float ArriveHours(float tiles)
        {
            float t = float.IsNaN(tiles) ? 6f : Math.Max(0f, tiles);
            return Clamp(4f + t, 4f, 36f);
        }

        /// <summary>A request stays open for offers and the colony's choice this long after the word went out.</summary>
        public const float OpenDays = 3f;

        /// <summary>The word is out and it has been open long enough: it closes, taken or not.</summary>
        public static bool Closes(int wordOut, int now) => wordOut >= 0 && now - wordOut >= (int)(OpenDays * DayTicks);

        /// <summary>A word being sent that nobody finished (the caller called away, the fire never lit) is let go after this long.</summary>
        public const int StaleSendingTicks = 6 * HourTicks;

        /// <summary>Offers on one request at most, and records closed kept for the page.</summary>
        public const int MaxOffers = 6, MaxClosed = 8;

        /// <summary>Closed requests and contracts are let go after this long (the newest <see cref="MaxClosed"/> at most).</summary>
        public const float KeepClosedDays = 30f;

        // ================= Goods =================

        /// <summary>Goods worth so much silver, counted by their worth a unit: at least one, rounded up.</summary>
        public static int GoodsCount(int silver, float unitValue)
        {
            if (silver <= 0 || float.IsNaN(unitValue) || unitValue <= 0f) return 0;
            return Math.Max(1, (int)Math.Ceiling(silver / unitValue));
        }

        /// <summary>Goods a people would take for this much silver: no more than 300 of them (else it is no fair load), and the stores hold them.</summary>
        public static bool GoodsFit(int silver, float unitValue, int inStores)
        {
            int n = GoodsCount(silver, unitValue);
            return n > 0 && n <= 300 && inStores >= n;
        }

        /// <summary>Rounded to tens, never below ten.</summary>
        public static int Round10(float v) => float.IsNaN(v) ? 10 : Math.Max(10, (int)Math.Round(v / 10f) * 10);

        /// <summary>
        /// What is owed of a share of a whole: all of it, or the part for a share (0..1); silver rounded to tens, goods rounded
        /// up (a part of a stack is still one).
        /// </summary>
        public static int Part(int whole, float share, bool silver)
        {
            if (whole <= 0 || float.IsNaN(share) || share <= 0f) return 0;
            if (share >= 1f) return whole;
            return silver ? Round10(whole * share) : Math.Max(1, (int)Math.Ceiling(whole * share));
        }

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
