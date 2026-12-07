using System;

namespace ColonyCouncil
{
    /// <summary>Whether a building can be a god's place (Gods/Worship/GodPlaces.cs, the player's request of 24 November 2026).</summary>
    public enum PlaceSuit
    {
        Yes,
        /// <summary>A sculpture below good quality.</summary>
        ArtTooPoor,
        /// <summary>A grave or a sarcophagus, for a god that isn't a god of the dead.</summary>
        GraveNotDead,
        /// <summary>Not a place of worship at all (a shield generator with "shrine" in its name).</summary>
        No
    }

    /// <summary>Why a place can't be given to a god now (GodPlacesMath.Gate), or Open.</summary>
    public enum PlaceGate
    {
        Open,
        NotAPlace,
        GraveNotDead,
        ArtTooPoor,
        /// <summary>Nobody here truly holds the god, and it has not shown itself to the colony.</summary>
        Unknown,
        /// <summary>The god has its place here; a second only as its temple.</summary>
        TempleOnly,
        /// <summary>The god has its place and its temple here.</summary>
        HasTemple,
        /// <summary>The spot is not what its believers say the god wants.</summary>
        Unsuited,
        /// <summary>Nobody free to keep it: every believer keeps another place, or refuses.</summary>
        NoKeeper,
        /// <summary>Another place is being given at this home.</summary>
        OnePending,
        /// <summary>The last place given here has not stood a season, and the council has not agreed to one sooner.</summary>
        TooSoon,
        /// <summary>Nothing in the stores of the god's own kind, worth a founding gift.</summary>
        NoGift
    }

    /// <summary>What a god's place does near it, as the colony believes it (GodPlacesMath.EffectOf): a small mood, never a number shown.</summary>
    public enum PlaceEffect
    {
        None,
        /// <summary>Sowing and harvesting near it.</summary>
        Fields,
        /// <summary>Tending the animals near it.</summary>
        Animals,
        /// <summary>Butchering and dressing the hunt near it.</summary>
        Butcher,
        /// <summary>Cooking or eating near it.</summary>
        Hearth,
        /// <summary>Lying sick or hurt near it.</summary>
        Sick,
        /// <summary>Sleeping near it.</summary>
        Sleep,
        /// <summary>Grieving near it.</summary>
        Mourn,
        /// <summary>Working at a bench near it.</summary>
        Craft,
        /// <summary>Fishing or resting by the water near it.</summary>
        Water,
        /// <summary>Out in the rain near it.</summary>
        Storm,
        /// <summary>Standing guard near it while the colony is threatened.</summary>
        Guard
    }

    /// <summary>What is done at a god's rite (GodPlacesMath.WayOf): what is brought, the hour, what is done.</summary>
    public enum RiteWay
    {
        Plain,
        Fire,
        Grain,
        Green,
        Bone,
        Silence,
        Candle,
        Dark,
        Water,
        Wind,
        Tool,
        Light,
        Herbs,
        Blade
    }

    /// <summary>How a god's place is kept (GodPlacesMath.CareOf).</summary>
    public enum PlaceCare
    {
        New,
        Kept,
        LongKept,
        Cold,
        Defiled
    }

    /// <summary>What a rite at a god's place is (GodRites.Held).</summary>
    public enum RiteKind
    {
        /// <summary>The place given to its god: the words said with an offering, the believers gathered.</summary>
        Dedication,
        /// <summary>The week's service at the god's temple.</summary>
        Service,
        /// <summary>The god's festival's rite.</summary>
        Festival,
        /// <summary>A rite of the game's own (a wedding, a funeral, a naming) held at the god's place.</summary>
        GameRite
    }

    /// <summary>How a rite went.</summary>
    public enum RiteOutcome
    {
        Poor,
        Plain,
        Good,
        Fine
    }

    /// <summary>
    /// The rules for the gods' places and the rites held at them (the player, 24 November 2026: setting something as a god's
    /// altar should need conditions, "a system and logic a bit behind it", not an altar for each god "for free within a
    /// minute"; and the rites "should not just be for flavor only. They should then always have some game impact ...
    /// depending on the god and how it turns out, and the pawns"). Free of game types; docs/gods-altars-proposals.md.
    /// The player, 6 December 2026, on the places still feeling free and all alike: "they should be selective, and it should
    /// make sense when they interact into the world, and it should feel special".
    /// <list type="bullet">
    /// <item>Who may have a place: a god someone of the colony truly holds, or one that has shown itself to the colony; a
    /// keeper to tend it, one place each; a new place at a home once a season (or sooner with the council's word); a god's
    /// second place only as its temple; a spot that suits it; a founding gift of its own kind (<see cref="Gate"/>).</item>
    /// <item>What it does nearby (<see cref="EffectOf"/>), its own rite (<see cref="WayOf"/>), how it shows its care
    /// (<see cref="CareOf"/>), holy, unlucky and defiled places, and how others react to it.</item>
    /// <item>What suits (<see cref="Suits"/>), and a place the believers say the god likes (<see cref="FitFactor"/>).</item>
    /// <item>Upkeep: untended for a season, neglected (<see cref="Neglected"/>); taken from its god, felt the more the longer
    /// it was kept (<see cref="UndedicateFavour"/>).</item>
    /// <item>A rite's outcome (<see cref="RiteScore"/>, <see cref="Outcome"/>) and what it brings: a mood, belief, a short
    /// blessing of the god's own kind, the god's regard, and now and then an answer (<see cref="AnswerChance"/>).</item>
    /// </list>
    /// </summary>
    public static class GodPlacesMath
    {
        // ================= The backdrop behind the large portrait =================

        /// <summary>The game's kinds of room given over to worship or the dead (Ideology's worship room, a tomb).</summary>
        public static readonly string[] WorshipRoles = { "WorshipRoom", "Tomb" };

        /// <summary>
        /// Whether a room holding a god's place counts as the god's for the backdrop behind the large portrait (C1; the
        /// player's report, 5 December 2026: the waters god's backdrop behind someone asleep in the living room, where a
        /// piece dedicated to it stands): a room given to worship or the dead, or one of no other kind (the place is what the
        /// room is for). A bedroom, dining room, rec room, kitchen, workshop and the like stay what they are, whatever is
        /// dedicated in them; there the god's backdrop shows only while someone prays at the place.
        /// </summary>
        public static bool RoomIsTheGods(string roleDefName) =>
            string.IsNullOrEmpty(roleDefName) || roleDefName == "None" || roleDefName == "Room" || Array.IndexOf(WorshipRoles, roleDefName) >= 0;

        // ================= Who, and how many (the player, 6 December 2026) =================

        /// <summary>Someone who has turned toward a god lately (a moment, a dream, a vow) counts as seeking it for this many days.</summary>
        public const int SeekerDays = 10;

        /// <summary>
        /// Seeking a god: some belief in it, not yet enough to lean toward it (<see cref="PawnGodsMath.LeansFrom"/>), grown in
        /// the last <see cref="SeekerDays"/> days. A seeker grows in belief at a rite; it gives no god a place.
        /// </summary>
        public static bool Seeker(float hold, float daysSinceGrew) =>
            hold > 0f && hold < PawnGodsMath.LeansFrom && daysSinceGrew >= 0f && daysSinceGrew <= SeekerDays;

        /// <summary>A god has at most this many places at one home: its place, and its temple.</summary>
        public const int MostPlaces = 2;

        /// <summary>A new place at a home once the last one given there has stood this many days (a season), unless the council agreed to one sooner.</summary>
        public const int SeasonDays = 15;

        /// <summary>
        /// Truly holding a god (the player: "a place only for a god someone truly holds"): it is their own god, or they hold
        /// it, are devoted to it or fervent; leaning toward it is not enough.
        /// </summary>
        public static bool TrulyHolds(BeliefWord w, bool theirOwn) =>
            theirOwn || w == BeliefWord.Holds || w == BeliefWord.Devoted || w == BeliefWord.Fervent;

        /// <summary>
        /// Who may keep a god's place: one who truly holds it; one who leans toward it where it has shown itself to the colony.
        /// Never one in dread of it.
        /// </summary>
        public static bool MayKeep(BeliefWord w, bool theirOwn, bool shown) =>
            w != BeliefWord.Dread && (TrulyHolds(w, theirOwn) || shown && w == BeliefWord.Leans);

        /// <summary>
        /// A believer who refuses to keep a god's place: they hold its rival, or another god is their own and they are
        /// devoted to it or fervent (a keeper of one god may refuse to tend another's).
        /// </summary>
        public static bool KeeperRefuses(bool holdsRival, bool ownIsOther, BeliefWord ownWord) =>
            holdsRival || ownIsOther && (ownWord == BeliefWord.Devoted || ownWord == BeliefWord.Fervent);

        /// <summary>
        /// Whether a place can be given to a god now, and if not the first reason, in the order the colony would say it: the
        /// thing itself; nobody truly holds the god and it has not shown itself; how many places it has (one, and a second only
        /// as its temple); a spot that doesn't suit it (its first place only: a temple is the fine room itself); nobody to keep
        /// it; another place being given at the home; the last place not a season old (unless the council agreed); no gift
        /// of the god's own kind in the stores.
        /// </summary>
        public static PlaceGate Gate(PlaceSuit suit, bool known, int places, bool spotIsTemple, bool hasTemple, bool? fits, bool keeper, bool otherPending,
            float daysSinceLast, bool councilAgreed, bool gift)
        {
            switch (suit)
            {
                case PlaceSuit.No: return PlaceGate.NotAPlace;
                case PlaceSuit.GraveNotDead: return PlaceGate.GraveNotDead;
                case PlaceSuit.ArtTooPoor: return PlaceGate.ArtTooPoor;
            }
            if (!known) return PlaceGate.Unknown;
            if (places >= MostPlaces || places >= 1 && hasTemple) return PlaceGate.HasTemple;
            if (places == 1 && !spotIsTemple) return PlaceGate.TempleOnly;
            if (places == 0 && fits == false) return PlaceGate.Unsuited;
            if (!keeper) return PlaceGate.NoKeeper;
            if (otherPending) return PlaceGate.OnePending;
            if (daysSinceLast >= 0f && daysSinceLast < SeasonDays && !councilAgreed) return PlaceGate.TooSoon;
            if (!gift) return PlaceGate.NoGift;
            return PlaceGate.Open;
        }

        // ================= The founding gift =================

        /// <summary>
        /// What the founding gift is worth, in silver: about one and a half of the colony's everyday gifts, more for a richer
        /// colony (its wealth, from 0.8 to 2 times) and a later age (a tribe's 0.8 to a spacer colony's 1.6), from 20 to 300.
        /// The player's answer of 7 December 2026 on the first worth (three everyday gifts, 40 to 600): "Cheaper".
        /// </summary>
        public static float FoundingWorth(int colonists, float wealth, int age)
        {
            float everyday = WorshipMath.OfferingValueTarget(Math.Max(1, colonists));
            float means = Math.Max(0.8f, Math.Min(2f, 0.8f + Math.Max(0f, wealth) / 100000f));
            float era = age <= 0 ? 0.8f : age == 1 ? 1f : age == 2 ? 1.3f : 1.6f;
            return Math.Max(20f, Math.Min(300f, 1.5f * everyday * means * era));
        }

        /// <summary>A founding gift must come to at least this share of its worth: a gift of real value, not a token.</summary>
        public const float FoundingLeast = 0.5f;

        public static bool FoundingEnough(float given, float worth) => given >= worth * FoundingLeast;

        /// <summary>A founding gift is of the god's own kind: of the kinds its believers say it loves this much or more (GodWorshipDef.Believed).</summary>
        public const float FoundingFit = 0.9f;

        // ================= Each god's place does its own thing nearby =================

        /// <summary>Those who hold the god feel its place within this many cells (a holy place a little further).</summary>
        public const float EffectNear = 10f;

        public static float EffectReach(bool holy) => holy ? EffectNear * 1.3f : EffectNear;

        /// <summary>What a god's place does near it, as the colony believes it, by the god's domain (the way's own by its second).</summary>
        public static PlaceEffect EffectOf(GodDomain d, GodDomain second)
        {
            if (d == GodDomain.Way || d == GodDomain.None) d = second;
            switch (d)
            {
                case GodDomain.Harvest: return PlaceEffect.Fields;
                case GodDomain.Wild: return PlaceEffect.Animals;
                case GodDomain.Hunt: return PlaceEffect.Butcher;
                case GodDomain.Hearth: return PlaceEffect.Hearth;
                case GodDomain.Healing: return PlaceEffect.Sick;
                case GodDomain.Night:
                case GodDomain.Void: return PlaceEffect.Sleep;
                case GodDomain.Dead: return PlaceEffect.Mourn;
                case GodDomain.Craft:
                case GodDomain.Machine: return PlaceEffect.Craft;
                case GodDomain.Waters: return PlaceEffect.Water;
                case GodDomain.Storm: return PlaceEffect.Storm;
                case GodDomain.War: return PlaceEffect.Guard;
                default: return PlaceEffect.None;
            }
        }

        /// <summary>
        /// Whether a place does its thing now: dedicated, standing, kept (not cold), not defiled and not held unlucky. Its
        /// mood's stage: 0 for a kept place, 1 for a holy one.
        /// </summary>
        public static bool EffectOn(bool kept, bool defiled, bool unlucky) => kept && !defiled && !unlucky;

        public static int EffectStage(bool holy) => holy ? 1 : 0;

        // ================= Each god's own rite =================

        /// <summary>What is done at a god's rite, by its domain (the way's own by its second).</summary>
        public static RiteWay WayOf(GodDomain d, GodDomain second)
        {
            if (d == GodDomain.Way || d == GodDomain.None) d = second;
            switch (d)
            {
                case GodDomain.Hearth: return RiteWay.Fire;
                case GodDomain.Harvest: return RiteWay.Grain;
                case GodDomain.Wild: return RiteWay.Green;
                case GodDomain.Hunt: return RiteWay.Bone;
                case GodDomain.Dead: return RiteWay.Silence;
                case GodDomain.Night: return RiteWay.Candle;
                case GodDomain.Void: return RiteWay.Dark;
                case GodDomain.Waters: return RiteWay.Water;
                case GodDomain.Storm: return RiteWay.Wind;
                case GodDomain.Craft: return RiteWay.Tool;
                case GodDomain.Machine: return RiteWay.Light;
                case GodDomain.Healing: return RiteWay.Herbs;
                case GodDomain.War: return RiteWay.Blade;
                default: return RiteWay.Plain;
            }
        }

        /// <summary>The hours of a way's rite (from, to; to may be past midnight): the fire's in the evening, the grain's in the morning, the dead's at night...</summary>
        public static (int from, int to) WayHours(RiteWay w)
        {
            switch (w)
            {
                case RiteWay.Fire: return (17, 22);
                case RiteWay.Grain:
                case RiteWay.Water:
                case RiteWay.Herbs: return (6, 10);
                case RiteWay.Green:
                case RiteWay.Blade: return (5, 9);
                case RiteWay.Bone: return (17, 21);
                case RiteWay.Silence:
                case RiteWay.Candle: return (20, 4);
                case RiteWay.Dark: return (0, 4);
                case RiteWay.Wind: return (12, 18);
                case RiteWay.Tool: return (9, 17);
                case RiteWay.Light: return (18, 22);
                default: return (8, 20);
            }
        }

        /// <summary>Whether this hour (0 to 23) is in a way's rite hours.</summary>
        public static bool WayHour(RiteWay w, int hour)
        {
            var (from, to) = WayHours(w);
            return from <= to ? hour >= from && hour < to : hour >= from || hour < to;
        }

        /// <summary>A way kept in silence has no chant (the dead's, the void's).</summary>
        public static bool WaySilent(RiteWay w) => w == RiteWay.Silence || w == RiteWay.Dark;

        // ================= The place shows its care =================

        /// <summary>A place kept this many days, and tended within the last <see cref="WellTendedDays"/>, is long kept: candles, flowers or a brazier by it, a faint glow at night.</summary>
        public const int LongKeptDays = 30;

        public const int WellTendedDays = 7;

        /// <summary>Its keeper walks over to tend it once it has gone this many days untended.</summary>
        public const int TendEveryDays = 2;

        /// <summary>How a place is kept, by how long it has been its god's and how long since it was tended.</summary>
        public static PlaceCare CareOf(float daysKept, float daysUntended, bool defiled)
        {
            if (defiled) return PlaceCare.Defiled;
            if (Neglected(daysUntended)) return PlaceCare.Cold;
            if (daysKept >= LongKeptDays && daysUntended <= WellTendedDays) return PlaceCare.LongKept;
            return daysKept < 3f ? PlaceCare.New : PlaceCare.Kept;
        }

        /// <summary>A long-kept place shows its care on the map (the pieces by it), and a faint glow at night, brighter where it is holy.</summary>
        public static bool ShowsCare(PlaceCare c) => c == PlaceCare.LongKept;

        public static float NightGlow(PlaceCare c, bool holy) => c == PlaceCare.LongKept ? holy ? 0.32f : 0.18f : holy && (c == PlaceCare.Kept || c == PlaceCare.New) ? 0.14f : 0f;

        // ================= Holy, unlucky, defiled =================

        /// <summary>A rite at a holy place goes a little better, one at a place held unlucky a little worse (RiteScore's luck: 1, -1).</summary>
        public const float HolyRite = 0.1f, UnluckyRite = 0.12f;

        /// <summary>A prayer at a holy place is answered a little more often.</summary>
        public const float HolyAnswer = 1.15f;

        /// <summary>A rite that went badly makes its place unlucky (not a holy one); a good or fine rite there lifts it.</summary>
        public static bool MakesUnlucky(RiteOutcome o, bool holy) => o == RiteOutcome.Poor && !holy;

        public static bool LiftsUnlucky(RiteOutcome o) => o >= RiteOutcome.Good;

        /// <summary>
        /// Raiders of a rival faith near a kept place during a raid go for it by this chance an hour, once in this many days at
        /// a home at most (about one raid in several: the game's own raids break things more often).
        /// </summary>
        public const float DefileChance = 0.25f;

        public const int DefileGapDays = 20;

        /// <summary>A raider this near a place may go for it.</summary>
        public const float DefileNear = 15f;

        /// <summary>The cleansing: its keeper's work at the place, about forty minutes.</summary>
        public const int CleanseTicks = 1600;

        /// <summary>The keeper's tending: about a quarter of an hour.</summary>
        public const int TendTicks = 700;

        // ================= Others react =================

        /// <summary>A visitor of a people who hold the god stops at its place to pray by this chance an hour, once in this many days a place.</summary>
        public const float VisitorChance = 0.25f;

        public const int VisitorDays = 3;

        /// <summary>Their people's goodwill for a place they prayed at, once a season a people.</summary>
        public const int VisitorGoodwill = 1;

        /// <summary>An animal of the god's own kind comes up to a long-kept place by this chance a day, once in this many days a place.</summary>
        public const float BeastChance = 0.12f;

        public const int BeastDays = 12;

        /// <summary>
        /// At a long-kept temple, the god's own sign now and then: by this chance a day (twice it at a holy one), never twice
        /// within this many days.
        /// </summary>
        public const float TempleSignChance = 0.02f;

        public const int TempleSignDays = 60;

        public static float TempleSign(bool holy) => holy ? TempleSignChance * 2f : TempleSignChance;

        // ================= What suits =================

        /// <summary>The lowest quality a work of art must be to be a god's place: good (the game's QualityCategory.Good).</summary>
        public const int ArtQualityLeast = 3;

        /// <summary>
        /// Whether a building can be a god's place: never a thing that only has the word in its name (a shield); a grave or a
        /// sarcophagus only for a god of the dead; a work of art only of good quality or better (none, -1, is not art); else yes.
        /// </summary>
        public static PlaceSuit Suits(bool shield, bool grave, bool deadGod, bool art, int quality)
        {
            if (shield) return PlaceSuit.No;
            if (grave) return deadGod ? PlaceSuit.Yes : PlaceSuit.GraveNotDead;
            if (art && quality >= 0 && quality < ArtQualityLeast) return PlaceSuit.ArtTooPoor;
            return PlaceSuit.Yes;
        }

        /// <summary>
        /// A place the god's believers say it likes (by water for the waters, by the fields for the harvest ...) is liked
        /// more: prayers there answered a little more often, belief growing a little faster; one that isn't works, a little
        /// less; a god with no such liking known, as it is.
        /// </summary>
        public static float FitFactor(bool? fits) => fits == true ? 1.2f : fits == false ? 0.9f : 1f;

        // ================= Upkeep =================

        /// <summary>A place nobody has prayed at or left anything at for this many days (a season) is neglected.</summary>
        public const int NeglectDays = 15;

        public static bool Neglected(float daysSinceTended) => daysSinceTended > NeglectDays;

        /// <summary>A place taken from its god, or torn down by the colony: felt the more the longer it was its god's (from 1 to 7).</summary>
        public static float UndedicateFavour(float daysKept) => -(1f + Math.Min(6f, Math.Max(0f, daysKept) / 10f));

        // ================= The dedication =================

        /// <summary>The dedication's words and the believers' gathering: about two hours at the place.</summary>
        public const int DedicationTicks = 5000;

        /// <summary>A place asked for waits this many days for its offering and someone to say the words, then is let go.</summary>
        public const int DedicateWaitDays = 4;


        // ================= A rite's outcome =================

        /// <summary>
        /// How well a rite went, about 0 to 1.2: a base, more for the share of the god's believers at home who came and for
        /// numbers, a priest leading it or a good speaker, a temple or a fine room (0 to 1), a place the believers say the god
        /// likes, an offering lying there, a keepsake of the god's kept there; less at a neglected place; and the roll (0 to 1)
        /// for how the day goes.
        /// </summary>
        public static float RiteScore(int attending, int holders, bool priest, int social, bool temple, float roomFine, float fit, bool offering, bool keepsake,
            bool neglected, float roll, int luck = 0)
        {
            // A holy place (luck 1) a little better, one held unlucky (-1) a little worse.
            float l = luck > 0 ? HolyRite : luck < 0 ? -UnluckyRite : 0f;
            return Score(attending, holders, priest, social, temple, roomFine, fit, offering, keepsake, neglected, roll) + l;
        }

        private static float Score(int attending, int holders, bool priest, int social, bool temple, float roomFine, float fit, bool offering, bool keepsake,
            bool neglected, float roll)
        {
            float s = 0.3f;
            if (holders > 0) s += 0.2f * Math.Min(1f, attending / (float)holders);
            s += 0.03f * Math.Min(5, Math.Max(0, attending - 1));
            if (priest) s += 0.1f;
            s += 0.1f * Math.Min(1f, Math.Max(0, social) / 15f);
            s += temple ? 0.12f : 0f;
            s += 0.08f * Math.Max(0f, Math.Min(1f, roomFine));
            s += (fit - 1f) * 0.5f;
            if (offering) s += 0.08f;
            if (keepsake) s += 0.08f;
            if (neglected) s -= 0.2f;
            s += (Math.Max(0f, Math.Min(1f, roll)) - 0.5f) * 0.4f;
            return s;
        }

        public static RiteOutcome Outcome(float score) =>
            score < 0.35f ? RiteOutcome.Poor : score < 0.62f ? RiteOutcome.Plain : score < 0.85f ? RiteOutcome.Good : RiteOutcome.Fine;

        /// <summary>The chance the god answers a rite (its own act, through the gods' touch, with its own waits): none for a poor one.</summary>
        public static float AnswerChance(RiteOutcome o, RiteKind k, float fit)
        {
            float c = o switch { RiteOutcome.Plain => 0.06f, RiteOutcome.Good => 0.15f, RiteOutcome.Fine => 0.3f, _ => 0f };
            if (k == RiteKind.Dedication || k == RiteKind.Festival) c *= 1.3f;
            return Math.Min(0.5f, c * Math.Max(0.5f, fit));
        }

        /// <summary>How strongly what follows an answered rite leans (as an offering's worth does): from 0.8 to 2.</summary>
        public static float AnswerLean(RiteOutcome o, float fit) => Math.Max(0.5f, Math.Min(2.4f, (o == RiteOutcome.Fine ? 2f : o == RiteOutcome.Good ? 1.4f : 0.8f) * Math.Max(0.5f, fit)));

        /// <summary>The god's regard for a rite kept for it (never shown): less for a poor one, more for a fine one and a festival or a dedication.</summary>
        public static float RiteFavour(RiteOutcome o, RiteKind k)
        {
            float f = o switch { RiteOutcome.Poor => 0.5f, RiteOutcome.Plain => 1.5f, RiteOutcome.Good => 2.5f, _ => 3.5f };
            return k == RiteKind.Service || k == RiteKind.GameRite ? f * 0.7f : f;
        }

        /// <summary>How much those who came grow in their belief in the god (times the festival's step).</summary>
        public static float BeliefScale(RiteOutcome o, float fit) => (o switch { RiteOutcome.Poor => 0.3f, RiteOutcome.Plain => 0.8f, RiteOutcome.Good => 1.1f, _ => 1.5f }) * fit;

        /// <summary>The strength of the short blessing of the god's own kind on those who came and hold it: none after a poor rite, 1 to 3.</summary>
        public static int BlessLevel(RiteOutcome o) => o switch { RiteOutcome.Plain => 1, RiteOutcome.Good => 2, RiteOutcome.Fine => 3, _ => 0 };

        /// <summary>The mood's stage for those who came (Rimfolk_Rite_Kept): poor, plain, good, fine.</summary>
        public static int MoodStage(RiteOutcome o) => (int)o;

        // ================= The place's room =================

        /// <summary>
        /// How fine a god's place's surroundings are, 0 to 1: indoors by the room's impressiveness (from 20 to 100), outdoors
        /// by what stands round it (each light, plant in a pot, work of art or bench a little); and what its believers say it
        /// likes there (<paramref name="liked"/>) a little more.
        /// </summary>
        public static float RoomFine(bool indoors, float impressiveness, int around, int liked)
        {
            float f = indoors ? (impressiveness - 20f) / 80f : Math.Min(0.6f, 0.1f * Math.Max(0, around));
            f += 0.1f * Math.Min(3, Math.Max(0, liked));
            return Math.Max(0f, Math.Min(1f, f));
        }

        /// <summary>A place this fine is a fine place to pray at (a better mood).</summary>
        public const float FineFrom = 0.5f;

        // ================= The week's service =================

        /// <summary>A temple holds its service once in this many days, at its god's own hour (WayHours).</summary>
        public const int ServiceDays = 7;

        /// <summary>The service: about an hour and a half.</summary>
        public const int ServiceTicks = 3750;

        // ================= Pilgrims =================

        /// <summary>Pilgrims come to a temple once in this many days at most, by this chance a day once they may.</summary>
        public const int PilgrimDays = 20;

        public const float PilgrimChance = 0.08f;

        /// <summary>What pilgrims leave at the temple, in silver's worth, by how many live at the home.</summary>
        public static int PilgrimGift(int colonists) => Math.Min(150, 30 + 6 * Math.Max(1, colonists));

        /// <summary>The goodwill of their people for a temple they could pray at.</summary>
        public const int PilgrimGoodwill = 3;

        // ================= Oaths at the place =================

        /// <summary>An oath sworn at the god's place weighs this much more, kept or broken.</summary>
        public const float OathWeight = 1.5f;

        /// <summary>The god's regard for an oath sworn at its place and kept (beside the vow's own).</summary>
        public const float OathKeptFavour = 2f;

        // ================= A believer asks for a place =================

        /// <summary>A place agreed by the council is waited for this many days; none given by then, the one who asked is let down.</summary>
        public const int AskedWaitDays = 15;

        // ================= Keepsakes =================

        /// <summary>A keepsake of a god's moment lies at its place within this distance (cells).</summary>
        public const float KeepsakeNear = 2.9f;

        /// <summary>A god's moment that leaves something leaves a keepsake with it by this chance, once in this many days at a home at most.</summary>
        public const float KeepsakeChance = 0.5f;

        public const int KeepsakeGapDays = 20;
    }
}
