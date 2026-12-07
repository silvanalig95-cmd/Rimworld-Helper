using System;

namespace ColonyCouncil
{
    /// <summary>
    /// Something one of the people staying on the map would like from their stay (Camps/NpcMind.cs), from who they are and
    /// what the colony actually has: a prayer at its shrine, a word with its best crafter, the colonist they liked last time,
    /// a game with its children, its art, its games, its instruments, its books, its telescope, its animals, its market.
    /// </summary>
    public enum NpcWant
    {
        None,
        Temple,
        Crafter,
        OldFriend,
        Children,
        Art,
        Games,
        Music,
        Books,
        Stars,
        Pets,
        Market
    }

    /// <summary>Whose stay a group's is, for how its mood moves its end (NpcMind.EndOf).</summary>
    public enum NpcStayKind
    {
        None,
        /// <summary>A camp: its days.</summary>
        Camp,
        /// <summary>The game's visitors and a trade caravan: their hours at their spot.</summary>
        GameVisit,
        /// <summary>Rimfolk's own visit: a stop on the way, or hours at the gate when nothing was asked.</summary>
        Visit,
        /// <summary>Rimfolk's visitors given a bed for their nights: they go on at first light.</summary>
        Guests,
        /// <summary>An envoy's season.</summary>
        Envoy,
        /// <summary>A feast's guests, from the night after the meal.</summary>
        Feast,
        /// <summary>Hospitality's guests (its own, and those the colony invited whom it sends home).</summary>
        Hospitality,
        /// <summary>A party at the gate waiting for the colony's own to come out to them (a match's escort, a ward's kin): their patience.</summary>
        Waiting,
        /// <summary>A stay a story keeps to its own clock (a letter's time, the speaker sent out at once): never moved.</summary>
        Story,
        /// <summary>The colony's hired hands and guards on contract, a war band standing by: not visitors, never moved.</summary>
        Contract
    }

    /// <summary>How someone feels about their stay so far, in four steps.</summary>
    public enum NpcMood
    {
        Low,
        Uneasy,
        Fine,
        Content
    }

    /// <summary>Someone's aptitudes (NpcRhythmMath.Apt; -1 not known, 0 can't at all) and passions (0 to 2), read once a day.</summary>
    public sealed class NpcApts
    {
        public float fight = -1f, art = -1f, mind = -1f, social = -1f, animals = -1f, craft = -1f;
        public int artPassion, mindPassion, animalsPassion, craftPassion;
        /// <summary>Their crafting level (-1: none, or can't).</summary>
        public int craftLevel = -1;
    }

    /// <summary>Who someone is and what the colony has for them, for their wants (NpcMind fills it; no game types here).</summary>
    public sealed class WantFacts
    {
        public bool child, devout, kind, greedy, titled, trader;
        /// <summary>Their people keep letters (any age but the tribal).</summary>
        public bool lettered = true;
        /// <summary>Their passion (0 none, 1 minor, 2 burning) for art, for the mind's work, for crafting, for animals.</summary>
        public int art, mind, craft, animals;
        public string calling;
        /// <summary>What the colony has near enough to their stay: a shrine of their faith, a crafter worth meeting, a colonist they liked before, children, art, games, an instrument, books, a telescope, pets, a market.</summary>
        public bool temple, crafter, oldFriend, children, artThere, games, music, books, stars, pets, market;
        /// <summary>What they wanted last time and didn't get, wanted again when it's still there.</summary>
        public NpcWant again;
    }

    /// <summary>
    /// The people staying on the map as persons (the player's request, 5 December 2026, NPC mind 2, "each one a person"):
    /// their traits, skills and passions and their mood in every choice; one or two wants of their own for the stay, met on
    /// the map or not, and remembered next time; a mood that shows (the unhappy slow down, quarrel and leave sooner, the
    /// content help, give and stay a little longer); company with those they like and keeping away from those they don't;
    /// and never nothing to do. Pure (no game types), so Tools/Tests can check it.
    /// </summary>
    public static class NpcMindMath
    {
        // ---------------- Mood ----------------

        /// <summary>The steps of mood: below these they are low or uneasy, from <see cref="ContentFrom"/> content.</summary>
        public const float LowBelow = 0.3f, UneasyBelow = 0.45f, ContentFrom = 0.65f;

        /// <summary>The mood of someone the game keeps no mood for: neither low nor content.</summary>
        public const float UnknownMood = 0.55f;

        /// <summary>A want met lifts their stay this much; one still open late in it lowers it; a good or a poor stay last time; a quarrel.</summary>
        public const float MetLift = 0.08f, OpenDrop = 0.06f, BackLift = 0.05f, QuarrelDrop = 0.08f;

        public static NpcMood MoodOf(float mood)
        {
            if (mood < 0f) return NpcMood.Fine;
            if (mood < LowBelow) return NpcMood.Low;
            if (mood < UneasyBelow) return NpcMood.Uneasy;
            return mood >= ContentFrom ? NpcMood.Content : NpcMood.Fine;
        }

        /// <summary>
        /// How they feel about their stay (0 to 1): the game's own mood for them (<see cref="UnknownMood"/> when it keeps
        /// none), lifted by each want met, lowered by each still open once half their stay is gone, by a poor stay last time
        /// (<paramref name="back"/> -1; a good one +1) and by a quarrel lately.
        /// </summary>
        public static float StayMood(float game, int met, int openLate, int back, bool quarrelled)
        {
            float m = game < 0f ? UnknownMood : game;
            m += MetLift * Math.Max(0, met) - OpenDrop * Math.Max(0, openLate) + BackLift * Math.Sign(back);
            if (quarrelled) m -= QuarrelDrop;
            return Clamp(m, 0f, 1f);
        }

        // ---------------- Who they are, in their idle hours ----------------

        /// <summary>Doings that are work of a sort: something made, mended, practised or caught.</summary>
        public static bool Busy(IdleDoing d) =>
            d == IdleDoing.Mend || d == IdleDoing.Sharpen || d == IdleDoing.Carve || d == IdleDoing.Write || d == IdleDoing.Train || d == IdleDoing.Archery
            || d == IdleDoing.Fish || d == IdleDoing.Count || d == IdleDoing.Kit;

        /// <summary>Doings that are sitting about: a seat, the fire, a nap, a smoke or a drink, a pipe.</summary>
        public static bool Idle(IdleDoing d) =>
            d == IdleDoing.Seat || d == IdleDoing.Fire || d == IdleDoing.Nap || d == IdleDoing.OwnDrug || d == IdleDoing.Pipe;

        /// <summary>Doings with others: a talk, company, a game of their own.</summary>
        public static bool Social(IdleDoing d) => d == IdleDoing.Chat || d == IdleDoing.Company || d == IdleDoing.Cards;

        /// <summary>
        /// How much who they are draws them to an idle doing, against the plain rules (1 for someone the rules know nothing
        /// more of): the industrious to the busy things, the lazy to sitting about; the kind to company, a loner or the
        /// abrasive away from it and out for a walk or a book; the greedy to games and their coin; their skills and
        /// passions; their mood (the low sit, keep to themselves and work less; the content seek company and sing); and the
        /// thing they came for most.
        /// </summary>
        public static float IdleFactor(IdleDoing d, IdleFacts f)
        {
            float x = 1f;
            if (f.industry != 0)
            {
                if (Busy(d)) x *= Clamp(1f + 0.2f * f.industry, 0.6f, 1.4f);
                else if (Idle(d)) x *= Clamp(1f - 0.15f * f.industry, 0.7f, 1.3f);
            }
            if (f.kind)
            {
                if (d == IdleDoing.Company) x *= 1.6f;
                else if (d == IdleDoing.Pet) x *= 1.4f;
                else if (d == IdleDoing.Chat) x *= 1.2f;
            }
            if (f.abrasive || f.social < 0)
            {
                if (d == IdleDoing.Company) x *= 0.4f;
                else if (d == IdleDoing.Chat) x *= 0.6f;
                else if (d == IdleDoing.Cards) x *= 0.7f;
                else if (d == IdleDoing.Walk) x *= 1.4f;
                else if (d == IdleDoing.Read) x *= 1.3f;
            }
            if (f.greedy)
            {
                if (d == IdleDoing.Cards) x *= 1.5f;
                else if (d == IdleDoing.Game) x *= 1.2f;
            }
            x *= SkillFactor(SkillFor(d, f));
            switch (MoodOf(f.mood))
            {
                case NpcMood.Low:
                    if (Idle(d)) x *= 1.4f;
                    else if (Social(d)) x *= 0.6f;
                    else if (d == IdleDoing.Sing || d == IdleDoing.Play) x *= 0.6f;
                    else if (Busy(d) || d == IdleDoing.Walk) x *= 0.75f;
                    break;
                case NpcMood.Content:
                    if (d == IdleDoing.Company || d == IdleDoing.Sing) x *= 1.3f;
                    else if (d == IdleDoing.Chat || d == IdleDoing.Cards || d == IdleDoing.Play || d == IdleDoing.Pet || d == IdleDoing.Music) x *= 1.2f;
                    break;
            }
            if (f.want != IdleDoing.None && d == f.want) x *= WantBoost;
            // A war band standing by keeps its weapons ready.
            if (f.group == IdleGroup.WarBand && (d == IdleDoing.Sharpen || d == IdleDoing.Train)) x *= 2f;
            return x;
        }

        /// <summary>The thing they came for weighs this many times as much while it's open.</summary>
        public const float WantBoost = 4f;

        /// <summary>Their aptitude that bears on an idle doing (-1: none does, or it isn't known).</summary>
        public static float SkillFor(IdleDoing d, IdleFacts f)
        {
            switch (d)
            {
                case IdleDoing.Train:
                case IdleDoing.Archery:
                case IdleDoing.Sharpen:
                    return f.aptFight;
                case IdleDoing.Art:
                case IdleDoing.Carve:
                case IdleDoing.Sing:
                case IdleDoing.Music:
                    return f.aptArt;
                case IdleDoing.Read:
                case IdleDoing.Write:
                case IdleDoing.Stars:
                    return f.aptMind;
                case IdleDoing.Chat:
                case IdleDoing.Company:
                case IdleDoing.Cards:
                    return f.aptSocial;
                case IdleDoing.Animal:
                case IdleDoing.Pet:
                case IdleDoing.Fish:
                    return f.aptAnimals;
                case IdleDoing.Mend:
                    return f.aptCraft;
                default:
                    return -1f;
            }
        }

        /// <summary>An aptitude (NpcRhythmMath.Apt) as a draw: unknown 1, none at all 0.4, else from 0.7 for a beginner to 1.8 with a burning passion.</summary>
        public static float SkillFactor(float apt)
        {
            if (apt < 0f) return 1f;
            if (apt == 0f) return 0.4f;
            return Clamp(apt, 0.7f, 1.8f);
        }

        // ---------------- Who they are, at their camp ----------------

        /// <summary>
        /// How much who they are and how they feel draws one of a camp's people to a doing, on top of the rhythm's own rules
        /// (1 when nothing more is known): the kind talk, tell stories and help with the chores more, the abrasive talk less,
        /// the greedy go to the market and to games; the low work less and sit by the fire, the content talk, tell stories
        /// and play; the thing they came for most.
        /// </summary>
        public static float CampFactor(CampDoing d, CamperFacts f)
        {
            float x = 1f;
            if (f.kind)
            {
                if (d == CampDoing.Talk) x *= 1.3f;
                else if (d == CampDoing.Stories) x *= 1.2f;
                else if (d == CampDoing.Chores) x *= 1.1f;
            }
            if (f.abrasive && d == CampDoing.Talk) x *= 0.6f;
            if (f.greedy)
            {
                if (d == CampDoing.Market) x *= 1.6f;
                else if (d == CampDoing.Game) x *= 1.3f;
            }
            switch (MoodOf(f.mood))
            {
                case NpcMood.Low:
                    switch (d)
                    {
                        case CampDoing.Labour: x *= 0.75f; break;
                        case CampDoing.Build: if (!f.settingUp) x *= 0.85f; break;
                        case CampDoing.Chores: x *= 0.8f; break;
                        case CampDoing.Rest: x *= 1.4f; break;
                        case CampDoing.Fire:
                        case CampDoing.Pastime: x *= 1.3f; break;
                        case CampDoing.Walk: x *= 1.2f; break;
                        case CampDoing.Talk: x *= 0.7f; break;
                        case CampDoing.Game: x *= 0.8f; break;
                        case CampDoing.Stories: x *= 0.7f; break;
                    }
                    break;
                case NpcMood.Content:
                    switch (d)
                    {
                        case CampDoing.Talk:
                        case CampDoing.Game: x *= 1.2f; break;
                        case CampDoing.Stories: x *= 1.3f; break;
                        case CampDoing.Labour: x *= 1.05f; break;
                        case CampDoing.Pastime: x *= 1.1f; break;
                    }
                    break;
            }
            if (f.want != CampDoing.None && d == f.want) x *= CampWantBoost;
            return x;
        }

        /// <summary>The camp doing they came for weighs this many times as much while it's open.</summary>
        public const float CampWantBoost = 3f;

        /// <summary>
        /// The share of a stint they spend at it, against the usual: the industrious longer at something busy, the lazy longer
        /// sitting about; the low longer sitting and shorter at anything else; hired hands off duty short, back to their work.
        /// </summary>
        public static float StintScale(IdleDoing d, int industry, NpcMood mood, bool hired)
        {
            float x = 1f;
            if (Busy(d)) x *= 1f + 0.15f * industry;
            else if (Idle(d)) x *= 1f - 0.1f * industry;
            if (mood == NpcMood.Low) x *= Idle(d) ? 1.25f : 0.85f;
            if (hired) x *= 0.5f;
            return Clamp(x, 0.4f, 1.5f);
        }

        /// <summary>How long a stint of the work they came for lasts against the usual: the industrious longer, the lazy shorter, the low a little shorter.</summary>
        public static float WorkPace(int industry, NpcMood mood) => Clamp(1f + 0.15f * industry, 0.7f, 1.3f) * (mood == NpcMood.Low ? 0.85f : 1f);

        /// <summary>The chance one of Rimfolk's visitors takes a stint of the work they came for, against the usual: less when low, a little more when content.</summary>
        public static float WorkMood(NpcMood mood) => mood == NpcMood.Low ? 0.7f : mood == NpcMood.Uneasy ? 0.9f : mood == NpcMood.Content ? 1.05f : 1f;

        // ---------------- Wants ----------------

        public static readonly NpcWant[] Wants =
        {
            NpcWant.Temple, NpcWant.Crafter, NpcWant.OldFriend, NpcWant.Children, NpcWant.Art, NpcWant.Games, NpcWant.Music, NpcWant.Books,
            NpcWant.Stars, NpcWant.Pets, NpcWant.Market
        };

        public static readonly int WantCount = Enum.GetValues(typeof(NpcWant)).Length;

        /// <summary>
        /// How much a want draws them (0: not for them, or the colony hasn't it): the devout the colony's shrine, the crafty
        /// its best crafter, the friend of last time that friend, a child the colony's children, the artistic its art and
        /// instruments, the lettered and the thoughtful its books and its telescope, the kind and the children its animals,
        /// the greedy and the traders its market, the grown its games; what they missed last time first of all.
        /// </summary>
        public static float WantWeight(NpcWant w, WantFacts f)
        {
            float x;
            switch (w)
            {
                case NpcWant.Temple:
                    if (!f.temple || f.child) return 0f;
                    x = f.devout ? 2f : 0.15f;
                    if (Calls(f.calling, "pilgrims", "seers", "sextons", "listeners", "grovekeepers")) x *= 2f;
                    break;
                case NpcWant.Crafter:
                    if (!f.crafter || f.child) return 0f;
                    x = 0.2f + 0.6f * f.craft;
                    if (Calls(f.calling, "artisans", "traders", "brokers")) x *= 1.6f;
                    // The callings of tools and machines come to see the colony's best hand at the bench (content round B1, proposal 1).
                    else if (Calls(f.calling, "salvagers", "mechanitors", "linesmen", "drillers", "vaultfolk")) x *= 1.4f;
                    break;
                case NpcWant.OldFriend:
                    if (!f.oldFriend) return 0f;
                    x = 2.5f;
                    break;
                case NpcWant.Children:
                    if (!f.children || !f.child) return 0f;
                    x = 2.5f;
                    break;
                case NpcWant.Art:
                    if (!f.artThere) return 0f;
                    x = 0.2f + 0.5f * f.art;
                    if (f.titled) x *= 1.5f;
                    if (Calls(f.calling, "artisans", "scholars")) x *= 1.5f;
                    break;
                case NpcWant.Games:
                    if (!f.games || f.child) return 0f;
                    x = f.greedy ? 0.8f : 0.4f;
                    if (Calls(f.calling, "mercenaries", "traders", "drillers", "crew")) x *= 1.4f;
                    break;
                case NpcWant.Music:
                    if (!f.music || f.child) return 0f;
                    x = 0.1f + 0.5f * f.art;
                    break;
                case NpcWant.Books:
                    if (!f.books || f.child || !f.lettered) return 0f;
                    x = 0.15f + 0.5f * f.mind;
                    if (Calls(f.calling, "scholars", "editors")) x *= 2f;
                    else if (Calls(f.calling, "citizens", "mechanitors")) x *= 1.5f;
                    break;
                case NpcWant.Stars:
                    if (!f.stars || f.child) return 0f;
                    x = 0.05f + 0.4f * f.mind;
                    if (Calls(f.calling, "scholars", "seers", "crew")) x *= 2f;
                    else if (Calls(f.calling, "linesmen")) x *= 1.4f;
                    break;
                case NpcWant.Pets:
                    if (!f.pets) return 0f;
                    x = f.child ? 1.2f : 0.2f + 0.4f * f.animals;
                    if (f.kind) x *= 1.5f;
                    if (Calls(f.calling, "herders", "tamers")) x *= 1.5f;
                    else if (!f.child && Calls(f.calling, "mechanitors", "vaultfolk")) x *= 0.6f;
                    break;
                case NpcWant.Market:
                    if (!f.market || f.child) return 0f;
                    x = f.greedy ? 1.5f : f.trader ? 1f : 0.35f;
                    // The Wheel's people trade what they mend.
                    if (Calls(f.calling, "salvagers")) x *= 1.3f;
                    break;
                default:
                    return 0f;
            }
            if (x <= 0f) return 0f;
            if (w == f.again) x *= 3f;
            return x;
        }

        private static bool Calls(string calling, params string[] any) => calling != null && Array.IndexOf(any, calling) >= 0;

        /// <summary>The chance they come with a second want as well as the first.</summary>
        public const float SecondWant = 0.35f;

        /// <summary>
        /// One or two wants for the stay (<paramref name="roll"/>, <paramref name="roll2"/> and <paramref name="rollTwo"/>
        /// from 0 to 1), the second unlike the first; none when nothing draws them.
        /// </summary>
        public static (NpcWant first, NpcWant second) PickWants(WantFacts f, double roll, double roll2, double rollTwo)
        {
            var w = new float[WantCount];
            foreach (var x in Wants) w[(int)x] = WantWeight(x, f);
            var a = Pick(w, roll);
            if (a == NpcWant.None) return (NpcWant.None, NpcWant.None);
            if (rollTwo >= SecondWant) return (a, NpcWant.None);
            w[(int)a] = 0f;
            return (a, Pick(w, roll2));
        }

        /// <summary>A want drawn by its weight; None when nothing draws them.</summary>
        public static NpcWant Pick(float[] w, double roll)
        {
            float total = 0f;
            foreach (var x in w) if (x > 0f) total += x;
            if (total <= 0f) return NpcWant.None;
            double left = Math.Max(0, Math.Min(0.999999, roll)) * total;
            int last = 0;
            for (int i = 0; i < w.Length; i++)
            {
                if (w[i] <= 0f) continue;
                last = i;
                left -= w[i];
                if (left < 0) return (NpcWant)i;
            }
            return (NpcWant)last;
        }

        /// <summary>The idle doing that meets a want (Company for the people they came to see).</summary>
        public static IdleDoing WantDoing(NpcWant w)
        {
            switch (w)
            {
                case NpcWant.Temple: return IdleDoing.Pray;
                case NpcWant.Crafter:
                case NpcWant.OldFriend:
                case NpcWant.Children:
                    return IdleDoing.Company;
                case NpcWant.Art: return IdleDoing.Art;
                case NpcWant.Games: return IdleDoing.Game;
                case NpcWant.Music: return IdleDoing.Music;
                case NpcWant.Books: return IdleDoing.Read;
                case NpcWant.Stars: return IdleDoing.Stars;
                case NpcWant.Pets: return IdleDoing.Pet;
                default: return IdleDoing.None;
            }
        }

        /// <summary>A want met with someone of the colony (they went to see them).</summary>
        public static bool WithSomeone(NpcWant w) => w == NpcWant.Crafter || w == NpcWant.OldFriend || w == NpcWant.Children;

        /// <summary>The camp doing that meets a want, where a camp's own day has one (the market); else None (a stint of the visitors' own).</summary>
        public static CampDoing WantCampDoing(NpcWant w) => w == NpcWant.Market ? CampDoing.Market : CampDoing.None;

        /// <summary>A stint long enough to count as the want met (ticks): a fair while at it, not given up at once.</summary>
        public const int MetAfter = 600;

        /// <summary>Their wants go after the thing they came for at most this often from one of a camp's own choices (the chance of a choice).</summary>
        public const float CampWantChance = 0.3f;

        /// <summary>The words for why they are at it when a want sent them (Languages/English/Keyed/Rimfolk_NpcMind.xml).</summary>
        public static string WhyKey(NpcWant w) => w == NpcWant.None ? null : "CC_NpcMind_Why_" + w;

        // ---------------- Friends and grudges ----------------

        /// <summary>From this they like someone and seek their company; below <see cref="KeepsAwayBelow"/> they keep away from them.</summary>
        public const float LikesFrom = 20f, KeepsAwayBelow = -20f;

        /// <summary>
        /// How fond they are of someone (-100 to 100): their opinion of them (the game's own), what passed between them on
        /// earlier visits (the outsiders' book, -100 to 100, at half), the time the colonist spent at their camp (each warm
        /// visit five) and whether the colonist was their camp's friend last time.
        /// </summary>
        public static float Fondness(float opinion, float pairWarmth, int campWarmth, bool friendOf)
        {
            float x = opinion + 0.5f * pairWarmth + 5f * Math.Max(0, campWarmth);
            if (friendOf) x += 30f;
            return Clamp(x, -100f, 100f);
        }

        public static bool Likes(float fondness) => fondness >= LikesFrom;

        public static bool KeepsAway(float fondness) => fondness <= KeepsAwayBelow;

        /// <summary>
        /// Who to go over to, lower better: the nearest (squared cells), those they like as if much nearer, those they keep
        /// away from never (<see cref="float.MaxValue"/>).
        /// </summary>
        public static float CompanionScore(float distanceSquared, float fondness)
        {
            if (KeepsAway(fondness)) return float.MaxValue;
            float d = (float)Math.Sqrt(Math.Max(0f, distanceSquared));
            float near = Likes(fondness) ? 0.4f : 1f - 0.004f * Math.Max(0f, fondness);
            return d * near;
        }

        /// <summary>A place is worse for them by this much (on the spread's measure) for each one they keep away from near it.</summary>
        public const float AvoidScore = 0.8f;

        /// <summary>
        /// They know someone from before, to greet them by name: a friend in the outsiders' book, one they met often enough,
        /// a camp's friend, or the colonist they liked on their last stay.
        /// </summary>
        public static bool Knows(bool friends, float familiarity, int visits, bool friendOf, bool lastLiked) =>
            friends || friendOf || lastLiked || familiarity >= 20f || visits >= 2;

        // ---------------- Mood that shows ----------------

        /// <summary>
        /// The chance an hour of a quarrel with one of their own near them: one in twenty for the low, rarer when uneasy,
        /// none otherwise; twice as likely for the abrasive, a third as likely for the kind. The words are theirs; a fist
        /// fight only ever at the game's own chance for an insult.
        /// </summary>
        public static float QuarrelChance(NpcMood mood, bool abrasive, bool kind)
        {
            float x = mood == NpcMood.Low ? 0.05f : mood == NpcMood.Uneasy ? 0.015f : 0f;
            if (abrasive) x *= 2f;
            if (kind) x *= 0.3f;
            return x;
        }

        /// <summary>A quarrel lowers their stay for this many hours.</summary>
        public const int QuarrelHours = 12;

        /// <summary>The chance a content guest gives a small thing of their own to the colonist they liked keeping company with, once a stay.</summary>
        public const float GiveChance = 0.5f;

        /// <summary>The most silver given as a small gift.</summary>
        public const int GiftSilverMost = 15;

        /// <summary>
        /// How much sooner (negative) or longer they stay, in ticks, from the group's mood and its wants met, once a stay
        /// (0: as planned): the unhappy a quarter of what is left sooner (never under <paramref name="floor"/> left), the
        /// content with half their wants met or more a seventh of their stay longer; at most <paramref name="most"/> either way.
        /// </summary>
        public static int Shift(float groupMood, float metShare, int ticksLeft, int ticksStayed, int most, int floor)
        {
            if (ticksLeft <= 0 || most <= 0) return 0;
            if (groupMood >= 0f && groupMood < LowBelow)
            {
                int sooner = Math.Min(most, ticksLeft / 4);
                sooner = Math.Min(sooner, ticksLeft - floor);
                return sooner > 0 ? -sooner : 0;
            }
            if (groupMood >= ShiftContentFrom && metShare >= 0.5f)
            {
                int longer = Math.Min(most, Math.Max(0, ticksStayed + ticksLeft) / 7);
                return longer;
            }
            return 0;
        }

        /// <summary>A group this content (and with half its wants met) stays a little longer.</summary>
        public const float ShiftContentFrom = 0.68f;

        /// <summary>A group is looked at for leaving sooner or staying longer once it has stayed this many hours.</summary>
        public const int ShiftAfterHours = 4;

        // ---------------- Every kind of visit's stay (the player, 5 December 2026: "on all the visitors") ----------------

        /// <summary>The most a stay of this kind moves either way, in hours: a camp's and an envoy's a day, a visit's a few hours.</summary>
        public static int MostHours(NpcStayKind k)
        {
            switch (k)
            {
                case NpcStayKind.Camp:
                case NpcStayKind.Envoy:
                    return 24;
                case NpcStayKind.GameVisit:
                case NpcStayKind.Hospitality:
                    return 6;
                case NpcStayKind.Guests:
                    return 4;
                case NpcStayKind.Visit:
                case NpcStayKind.Feast:
                case NpcStayKind.Waiting:
                    return 3;
                default:
                    return 0;
            }
        }

        /// <summary>The least left of a stay of this kind made shorter, in hours.</summary>
        public static int FloorHours(NpcStayKind k)
        {
            switch (k)
            {
                case NpcStayKind.Envoy: return 12;
                case NpcStayKind.Camp: return 6;
                case NpcStayKind.Waiting: return 3;
                case NpcStayKind.GameVisit:
                case NpcStayKind.Hospitality:
                case NpcStayKind.Feast:
                    return 2;
                default:
                    return 1;
            }
        }

        /// <summary>A stay of this kind follows its group's mood: every visit; never the colony's hired hands and guards, a war band, or a stay a story keeps to its own clock.</summary>
        public static bool Moves(NpcStayKind k) => k != NpcStayKind.None && k != NpcStayKind.Story && k != NpcStayKind.Contract;

        /// <summary>
        /// How much sooner (negative) or longer a stay of this kind runs, in ticks (<see cref="Shift"/> by the kind's own
        /// most and floor): never sooner while a beat of its story is under way (<paramref name="beat"/>) or while its own
        /// story reads the stay as good (<paramref name="storyMood"/> 1: an envoy's word for it); never longer when the story
        /// reads it as poor (-1), nor past the colony's limit (<paramref name="room"/>, the ticks more it allows).
        /// </summary>
        public static int ShiftFor(NpcStayKind k, float groupMood, float metShare, int ticksLeft, int ticksStayed, int room, int storyMood, bool beat, int ticksPerHour = 2500)
        {
            if (!Moves(k)) return 0;
            int s = Shift(groupMood, metShare, ticksLeft, ticksStayed, MostHours(k) * ticksPerHour, FloorHours(k) * ticksPerHour);
            if (s < 0 && (beat || storyMood > 0)) return 0;
            if (s > 0)
            {
                if (storyMood < 0) return 0;
                s = Math.Min(s, Math.Max(0, room));
            }
            return s;
        }

        /// <summary>A visit of Rimfolk's moves with its mood unless it waits on the colony's letter (the letter is its beat): guests for the night, a stop on the way, hours at the gate with nothing asked.</summary>
        public static NpcStayKind VisitKindOf(VisitKind k, bool letter) =>
            k == VisitKind.Stay ? NpcStayKind.Guests : k == VisitKind.Pass || !letter ? NpcStayKind.Visit : NpcStayKind.Story;

        /// <summary>
        /// A party at the gate has waited long enough (<paramref name="waited"/> of <paramref name="wait"/>, with
        /// <paramref name="patience"/> more or less by its mood): a wait made shorter never runs out while the colony's own is
        /// on the way out to them (<paramref name="comingOut"/>, the errand's beat), before the story's own wait is through.
        /// </summary>
        public static bool PatienceOver(int waited, int wait, int patience, bool comingOut)
        {
            if (waited <= wait + patience) return false;
            return !(comingOut && patience < 0 && waited <= wait);
        }

        // ---------------- Their wants in the game's own mood ----------------

        /// <summary>The stage of the want's memory (Rimfolk_GuestWantMet, Rimfolk_GuestWantMissed): the wants in order; -1 none.</summary>
        public static int ThoughtStage(NpcWant w) => w == NpcWant.None ? -1 : (int)w - 1;

        /// <summary>
        /// The game's mood (0 to 1) without what their wants' own memories add to it (<paramref name="ownOffset"/>, in mood
        /// points), so the stay's mood counts each want met or open once (<see cref="StayMood"/>), not again through the game's.
        /// </summary>
        public static float WithoutOwn(float game, float ownOffset) => game < 0f ? game : Clamp(game - ownOffset / 100f, 0f, 1f);

        // ---------------- What they remember ----------------

        /// <summary>How they left: content (1) when their stay was good and most of their wants met, let down (-1) when it was poor or most went unmet, else 0.</summary>
        public static int Parting(float mood, int met, int wants)
        {
            if (mood >= 0f && mood < UneasyBelow) return -1;
            if (wants > 0 && met * 2 < wants && mood < ContentFrom) return -1;
            if (mood >= ContentFrom - 0.05f && (wants == 0 || met * 2 >= wants)) return 1;
            return 0;
        }

        /// <summary>A notable's regard of the colony after a stay: a little up for a content one, a little down for a let-down one.</summary>
        public static float RegardShift(int parting) => parting > 0 ? 2f : parting < 0 ? -2f : 0f;

        /// <summary>What a want met with a colonist adds to what passed between the two (the outsiders' book): warmth and familiarity.</summary>
        public const float MetWarmth = 3f, MetFamiliarity = 2f;

        /// <summary>The most people remembered between stays (the oldest go first).</summary>
        public const int MaxKnown = 150;

        /// <summary>The most stays kept at once (the oldest go first).</summary>
        public const int MaxStays = 120;

        /// <summary>A memory of a stay is let go after this many days.</summary>
        public const int KnownDays = 240;

        // ---------------- Never nothing ----------------

        /// <summary>
        /// When nothing they'd choose could be done, the quiet things tried last, in order, where they have what they need:
        /// a seat, the fire, a word with one of their own, a pipe, whittling, mending, their weapon, a song. A stroll is left
        /// as the one small choice when none of these can be had.
        /// </summary>
        public static readonly IdleDoing[] Fallbacks =
        {
            IdleDoing.Seat, IdleDoing.Fire, IdleDoing.Chat, IdleDoing.Pipe, IdleDoing.Carve, IdleDoing.Mend, IdleDoing.Sharpen, IdleDoing.Kit, IdleDoing.Sing
        };

        /// <summary>A fallback is open to them: what it needs is about, and their group and role allow it (the hour aside, but no song at night).</summary>
        public static bool FallbackFits(IdleDoing d, IdleFacts f)
        {
            if (IdleHoursMath.NotFor(d, f) != null) return false;
            bool night = IdleHoursMath.Night(f.hour);
            switch (d)
            {
                case IdleDoing.Seat: return f.seat;
                case IdleDoing.Fire: return f.fire;
                case IdleDoing.Chat: return f.companion;
                case IdleDoing.Pipe: return !f.child;
                case IdleDoing.Carve: return !f.child && !night;
                case IdleDoing.Mend: return f.worn;
                case IdleDoing.Sharpen: return f.weaponKind != 0;
                // The things of their calling, laid out and seen to (content round B1, proposal 1).
                case IdleDoing.Kit: return !night;
                case IdleDoing.Sing: return !night;
                default: return false;
            }
        }

        // ---------------- Their words ----------------

        /// <summary>The chance of a word as they set off for the thing they came for (not every time).</summary>
        public const float WantLineChance = 0.3f;

        /// <summary>The chance of a word on keeping company while unhappy (a grumble) or with someone who looks unhappy (the kind).</summary>
        public const float MoodLineChance = 0.3f;

        private static float Clamp(float x, float lo, float hi) => x < lo ? lo : x > hi ? hi : x;
    }
}
