using System;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>
    /// Content round 9, the people (docs/content-round-9-people.md): the rules of its stories, wishes and quirks without game
    /// types, so Tools/Tests checks them. Who a story or a wish can be about, how much is enough, and how what a story keeps
    /// is written into its key. The code that reads the map is in Round9People.cs.
    /// </summary>
    public static class R9PMath
    {
        // ================= A coat for the winter =================

        /// <summary>A tailor good enough to make a coat, and fond enough of the one it is for.</summary>
        public const int CoatTailorMin = 5, CoatOpinion = 10;

        /// <summary>Not dressed for the cold: comfortable no lower than this (°C), with nothing worn over the body's top layer.</summary>
        public const float CoatColdComfort = -4f;

        /// <summary>A coat worth making: this much cold insulation at least, in its usual stuff.</summary>
        public const float CoatMinInsulation = 10f;

        /// <summary>A coat, not armour: it stops a blade less than this (the game's sharp armour rating; a parka's is about 0.1).</summary>
        public const float CoatMaxArmour = 0.3f;

        public static bool CoatTailor(int crafting) => crafting >= CoatTailorMin;

        public static bool NeedsCoat(float comfortableDownTo, bool outerWorn) => !outerWorn && comfortableDownTo >= CoatColdComfort;

        public static bool WarmEnough(float insulation) => insulation >= CoatMinInsulation;

        /// <summary>What the story keeps: the recipe, and the newest thing of its kind when the bill was set (anything newer is the coat).</summary>
        public static string CoatKey(string recipe, int newest) => (recipe ?? "") + "|" + newest.ToString(CultureInfo.InvariantCulture);

        public static bool ReadCoatKey(string key, out string recipe, out int newest)
        {
            recipe = null;
            newest = -1;
            if (string.IsNullOrEmpty(key)) return false;
            int i = key.IndexOf('|');
            if (i <= 0) return false;
            recipe = key.Substring(0, i);
            return int.TryParse(key.Substring(i + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out newest);
        }

        /// <summary>Made since the bill was set: one of its kind newer than the newest then.</summary>
        public static bool NewerThan(int id, int newest) => id > newest && newest >= -1;

        // ================= Nursed through =================

        /// <summary>A doctor who can nurse, and someone ill they like (or who likes them), never two who dislike each other.</summary>
        public const int NurseMinMedicine = 4, NurseFondness = 5, NurseDislike = -10;

        public static bool NursePair(int medicine, int opinionOfSick, int sickOpinion) =>
            medicine >= NurseMinMedicine && Math.Max(opinionOfSick, sickOpinion) >= NurseFondness && Math.Min(opinionOfSick, sickOpinion) > NurseDislike;

        /// <summary>An illness worth nursing someone through: one the body has to fight off, tended, and not yet beaten.</summary>
        public static bool NursedIllness(bool tendable, bool immunizable, bool fullyImmune) => tendable && immunizable && !fullyImmune;

        // ================= A piece for the hall =================

        /// <summary>An artist (a good hand, or a keen one), here long enough to want to give the colony something.</summary>
        public const int HallArtMin = 6, HallKeenMin = 3;

        public const float HallDaysHere = 30f;

        public static bool HallArtist(int artistic, bool passion, float daysHere) => (artistic >= HallArtMin || passion && artistic >= HallKeenMin) && daysHere >= HallDaysHere;

        /// <summary>How far from a door a piece is set up, so nobody's way in is blocked.</summary>
        public const int HallDoorGap = 1;

        // ================= The year in a book =================

        /// <summary>Someone who likes to know things, here a while, and the one longest at the colony to ask about the years before.</summary>
        public const int BookMin = 5, BookKeenMin = 3;

        public const float BookDaysHere = 20f;

        public static bool BookKeeper(int intellectual, bool passion, float daysHere) => (intellectual >= BookMin || passion && intellectual >= BookKeenMin) && daysHere >= BookDaysHere;

        /// <summary>A season by its year and quadrum (0 to 3), counted up so a later one is always more.</summary>
        public static int SeasonKey(int year, int quadrum) => year * 4 + Math.Max(0, Math.Min(3, quadrum));

        public static bool SeasonTurned(int startKey, int nowKey) => startKey >= 0 && nowKey > startKey;

        /// <summary>What the book shows the work in hand: a share of what is left of the research, this much at most.</summary>
        public const float BookResearchShare = 0.08f, BookResearchMax = 500f;

        /// <summary>
        /// The living land's character of the season (Weather/ClimateMath.cs, SeasonKind) as a tag for the story's lines:
        /// "wetseason", "dryseason", "warmseason", "coldseason", "snowyseason", "snowless"; none for an ordinary season.
        /// </summary>
        public static string SeasonTag(string kind)
        {
            switch (kind)
            {
                case "Wet": return "wetseason";
                case "Dry": return "dryseason";
                case "Warm": return "warmseason";
                case "Cold": return "coldseason";
                case "Snowy": return "snowyseason";
                case "Snowless": return "snowless";
                default: return null;
            }
        }

        public static readonly string[] SeasonTags = { "wetseason", "dryseason", "warmseason", "coldseason", "snowyseason", "snowless" };

        // ================= An evening bout =================

        /// <summary>The one who asks loves fighting up close; the partner is good at it, and at least as good as them.</summary>
        public const int BoutPartnerMin = 6;

        public static bool BoutPair(int mine, int theirs, int opinionMine, int opinionTheirs, bool rivals) =>
            mine >= 0 && theirs >= Math.Max(BoutPartnerMin, mine) && opinionMine >= 0 && opinionTheirs >= 0 && !rivals;

        /// <summary>What a finished bout teaches the two (the same as a sparring story's), and without bouts on the map instead.</summary>
        public const float BoutXpAsker = 300f, BoutXpPartner = 100f, BoutXpOwn = 250f;

        /// <summary>One bout called a day at most.</summary>
        public static bool BoutCallDue(int lastDay, int today) => lastDay < today;

        // ================= Shown how to tend a wound =================

        /// <summary>Someone who can hardly tend a wound, and the colony's doctor to show them, a good deal better at it.</summary>
        public const int FirstAidMax = 3, FirstAidTeacherMin = 6, FirstAidLead = 3;

        public static bool FirstAidPair(int learner, int teacher) => learner >= 0 && learner <= FirstAidMax && teacher >= Math.Max(FirstAidTeacherMin, learner + FirstAidLead);

        /// <summary>The lesson: hours at the doctor's side, and what it teaches an hour (with answers not played out, the practice at once).</summary>
        public const float FirstAidXpPerHour = 200f, FirstAidXpOwn = 300f;

        // ================= The herd in before dark =================

        /// <summary>A hunter of the wild this near the colony's middle, and the herd out with a barn or a pen to go to.</summary>
        public const float PredatorNear = 45f;

        public const int HerdOutMin = 2;

        public static bool HerdInWorth(int predatorsNear, int herdOut, bool shelter) => predatorsNear > 0 && herdOut >= HerdOutMin && shelter;

        /// <summary>Evening or night: the hours the herd belongs under a roof.</summary>
        public static bool Dusk(int hour) => hour >= 17 || hour < 6;

        // ================= A hot meal out to the field =================

        /// <summary>Hands at the harvest, and meals enough in store to carry one to each.</summary>
        public const int FieldHandsMin = 3;

        public static bool HotMealWorth(bool autumn, int ripeCrops, int growers, int meals) => autumn && ripeCrops >= 8 && growers >= FieldHandsMin && meals >= growers;

        // ================= The old ruins =================

        /// <summary>Old walls and wrecks out on the land, this far from the colony's home ground at least, and not too far off.</summary>
        public const float RuinsFromHome = 8f, RuinsReach = 90f;

        /// <summary>A building of no one's from the old days, by its name (the game's "Ancient", a mod's ruins).</summary>
        public static bool RuinName(string defName)
        {
            if (string.IsNullOrEmpty(defName)) return false;
            if (defName.IndexOf("Cryptosleep", StringComparison.OrdinalIgnoreCase) >= 0 || defName.IndexOf("Turret", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("Mech", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return defName.StartsWith("Ancient", StringComparison.Ordinal) || defName.IndexOf("Ruin", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ================= The quirks =================

        /// <summary>Worn: below half its hit points (the eye for clothes notices it).</summary>
        public static bool Worn(int hp, int max) => max > 0 && hp >= 0 && hp * 2 < max;

        /// <summary>How near someone in worn clothes must be for the tailor's eye to catch it, in cells.</summary>
        public const float WornNear = 5f;

        // ================= The callers' prices =================

        /// <summary>A caller's price against the game's own worth of the goods: within a third either way.</summary>
        public static bool FairPrice(float price, float worth) => worth > 0f && price >= worth * 0.67f && price <= worth * 1.34f;
    }
}
