using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of hired help for the world and goods (docs/hired-work.md, "The world and goods"): scouts' range, wages
    /// and chance of finding a place; a guide's wage and what they change on a journey; a messenger's price, days and the
    /// road's risks; an order's price by the town's own and how rare the goods are in the region; a commissioned piece's
    /// price, days and the odds of its quality by the craftsman's skill (a model of the game's own roll). Every number comes
    /// from ServiceMath's knobs. Tools/Tests/HiredWorldTests.cs checks them.
    /// </summary>
    public static class HiredWorldMath
    {
        /// <summary>The kinds of the world and goods: scouts, a guide, a messenger, an order, a commission.</summary>
        public static bool IsWorld(HiredWork k) => k >= HiredWork.Scouts && k <= HiredWork.Commission;

        /// <summary>The kinds whose people come with a caravan or stay out of sight with it (a guide), not only to the gate.</summary>
        public static bool Travels(HiredWork k) => k == HiredWork.Guide;

        /// <summary>The kinds paid for goods (an order, a commission): their own price, no "half again", no goods instead.</summary>
        public static bool Goods(HiredWork k) => k == HiredWork.Order || k == HiredWork.Commission;

        private static float ByAge(float[] table, int age) => table[ServiceMath.Clamp(age, 0, table.Length - 1)];

        private static float Num(float v, float otherwise) => float.IsNaN(v) || float.IsInfinity(v) ? otherwise : v;

        // ================= Who answers =================

        /// <summary>A people's chance to answer a request of the world and goods: a bounty's chance for them, times the kind's share; never above 0.9.</summary>
        public static float FindChance(float answer, HiredWork kind)
        {
            if (float.IsNaN(answer) || answer <= 0f) return 0f;
            float f;
            switch (kind)
            {
                case HiredWork.Scouts: f = ServiceMath.ScoutFind; break;
                case HiredWork.Guide: f = ServiceMath.GuideFind; break;
                case HiredWork.Messenger: f = ServiceMath.MessengerFind; break;
                case HiredWork.Order: f = ServiceMath.OrderFind; break;
                case HiredWork.Commission: f = ServiceMath.CommissionFind; break;
                default: f = 1f; break;
            }
            return ServiceMath.Clamp(answer * f, 0f, 0.9f);
        }

        /// <summary>
        /// The callings whose people fit each kind (PeoplesMath): hunters, herders and salvagers know the land and its ruins;
        /// traders, pilgrims and herders the roads; traders, brokers and pilgrims carry word; traders and brokers sell what
        /// others make; artisans and salvagers make things.
        /// </summary>
        public static readonly Dictionary<HiredWork, string[]> Callings = new Dictionary<HiredWork, string[]>
        {
            { HiredWork.Scouts, new[] { PeoplesMath.Hunters, PeoplesMath.Herders, PeoplesMath.Salvagers, PeoplesMath.Grovekeepers } },
            { HiredWork.Guide, new[] { PeoplesMath.Traders, PeoplesMath.Pilgrims, PeoplesMath.Herders, PeoplesMath.Hunters } },
            { HiredWork.Messenger, new[] { PeoplesMath.Traders, PeoplesMath.Brokers, PeoplesMath.Pilgrims, PeoplesMath.Citizens } },
            { HiredWork.Order, new[] { PeoplesMath.Traders, PeoplesMath.Brokers, PeoplesMath.Salvagers } },
            { HiredWork.Commission, new[] { PeoplesMath.Artisans, PeoplesMath.Salvagers, PeoplesMath.Drillers } }
        };

        /// <summary>
        /// The player's mods' peoples whose ways fit each kind, by name (the active rows of docs/player-mods/factions.tsv):
        /// the wood elves, the nomads and the junkers know the land; the convoys and the pilgrims the roads; the merchants'
        /// guild, the kingdom and the demigryph knights carry word; the trade convoys and the merchants' guild sell; the
        /// stoneborn and the high elves make things.
        /// </summary>
        public static readonly Dictionary<HiredWork, string[]> ModPeoples = new Dictionary<HiredWork, string[]>
        {
            { HiredWork.Scouts, new[] { "DevDesigner_WoodElvesFaction", "Maal_Nomad", "VFEP_Junkers", "ResearchExpedition" } },
            { HiredWork.Guide, new[] { "Maal_Nomad", "Maal_Car_Nomad", "Maal_Nomad_Market", "DevDesigner_WoodElvesFaction" } },
            { HiredWork.Messenger, new[] { "VFEM2_MerchantGuild", "VFEM2_KingdomCivil", "pphhyy_Demigryph_DemigryphKnights", "VFEC_CentralRepublic" } },
            { HiredWork.Order, new[] { "TradersGuild", "VFEM2_MerchantGuild", "Maal_Car_Market_Nomad", "Maal_Nomad_Market" } },
            { HiredWork.Commission, new[] { "OutlanderRoughStoneborn", "DevDesigner_HighElvesFaction", "VFEM2_KingdomCivil" } }
        };

        /// <summary>Whether a people's ways fit the kind: by its calling, or by its name among the player's mods' peoples.</summary>
        public static bool Fits(HiredWork kind, string calling, string factionDef)
        {
            if (!string.IsNullOrEmpty(calling) && Callings.TryGetValue(kind, out var cs) && Array.IndexOf(cs, calling) >= 0) return true;
            return !string.IsNullOrEmpty(factionDef) && ModPeoples.TryGetValue(kind, out var ps) && Array.IndexOf(ps, factionDef) >= 0;
        }

        /// <summary>Their asking against the fair price (by why they take it, give or take a tenth, now and then dear): ServiceMath.AskFactor and DearFactor.</summary>
        public static float Ask(TakerWhy why, float roll, bool dear) =>
            ServiceMath.AskFactor(why) * (0.9f + ServiceMath.Clamp(Num(roll, 0.5f), 0f, 1f) * 0.2f) * (dear ? ServiceMath.DearFactor : 1f);

        // ================= Scouts =================

        /// <summary>How far scouts look from the colony, in tiles: half the ground they cover in their days out (there and back).</summary>
        public static float ScoutRange(int days) => Math.Max(1, days) * ServiceMath.ScoutTilesPerDay / 2f;

        /// <summary>Scouts' wages for their days out, all of them, by their people's age.</summary>
        public static int ScoutWages(int scouts, int age, int days) =>
            Math.Max(1, (int)Math.Round(Math.Max(1, scouts) * Math.Max(1, days) * ByAge(ServiceMath.ScoutDayWageByAge, age)));

        /// <summary>Their fee for a place found, by their people's age.</summary>
        public static int ScoutFindFee(int age) => Math.Max(1, (int)Math.Round(ByAge(ServiceMath.ScoutFindFeeByAge, age)));

        /// <summary>
        /// The chance they come back with a place, when there is one within their range: by what they look for, each scout
        /// beyond the first, each day out beyond the shortest offer, and a people whose ways fit; never above the most.
        /// </summary>
        public static float ScoutFindChance(ScoutSeek seek, int scouts, int days, bool fits)
        {
            var t = ServiceMath.ScoutFindBySeek;
            float c = t[ServiceMath.Clamp((int)seek, 0, t.Length - 1)];
            c += ServiceMath.ScoutMoreEach * Math.Max(0, Math.Min(ServiceMath.ScoutsMost, scouts) - 1);
            c += ServiceMath.ScoutLongerEach * Math.Max(0, days - ServiceMath.ScoutDays[0]);
            if (fits) c += ServiceMath.ScoutCallingMore;
            return ServiceMath.Clamp(c, 0f, ServiceMath.ScoutFindMost);
        }

        /// <summary>What scouts are owed when back: their wages, and their fee when they found something.</summary>
        public static int ScoutOwed(int wages, int fee, bool found) => Math.Max(0, wages) + (found ? Math.Max(0, fee) : 0);

        // ================= A guide =================

        /// <summary>A guide's wage a day away, by their people's age.</summary>
        public static int GuideDayWage(int age) => Math.Max(1, (int)Math.Round(ByAge(ServiceMath.GuideDayWageByAge, age)));

        /// <summary>The game's ticks a tile for a caravan with a guide: the guide's share of them, never below one.</summary>
        public static int GuidedTicks(int ticks) => ticks <= 0 ? ticks : Math.Max(1, (int)Math.Round(ticks * ServiceMath.GuideSpeed));

        /// <summary>What a caravan with a guide forages: the guide's factor on the game's own.</summary>
        public static float GuidedForage(float forage) => Math.Max(0f, Num(forage, 0f)) * ServiceMath.GuideForage;

        /// <summary>An ambush or a demand on the road is led around (the roll under the guide's chance).</summary>
        public static bool LedAround(float roll) => Num(roll, 1f) < ServiceMath.GuideAvoid;

        /// <summary>The strength of an ambush that comes all the same, seen coming.</summary>
        public static float Warned(float points) => Math.Max(0f, Num(points, 0f)) * ServiceMath.GuideWarnedPoints;

        /// <summary>A guide's pay for a journey: a day's wage for each day away, a day's at least (no caravan set out: that one day for coming).</summary>
        public static int GuideOwed(int dayWage, int daysAway) => Math.Max(0, dayWage) * Math.Max(1, daysAway);

        // ================= A messenger =================

        /// <summary>A messenger's price for a trip: their fee, a wage for each day on the road there, and so much for each letter beyond the first.</summary>
        public static int MessengerPrice(int age, float days, int letters) =>
            ServiceMath.Round10(ByAge(ServiceMath.MessengerFeeByAge, age) + ByAge(ServiceMath.MessengerDayWageByAge, age) * Math.Max(0.5f, Num(days, 1f))
                                + ServiceMath.MessengerPerLetter * Math.Max(0, letters - 1));

        /// <summary>The days a hired messenger takes where the same means take these: their haste, half a day at least.</summary>
        public static float MessengerDays(float days) => Math.Max(0.5f, Num(days, 1f) * ServiceMath.MessengerHaste);

        /// <summary>The chance they are held up on the road, and the rarer chance they are lost with what they carry: more on a longer road (a ten-day road twice) and in winter.</summary>
        public static float MessengerDelayChance(float days, bool winter) =>
            ServiceMath.Clamp(ServiceMath.MessengerDelayChance * (1f + Math.Max(0f, Num(days, 0f)) / 10f) * (winter ? 1.5f : 1f), 0f, 0.5f);

        public static float MessengerLossChance(float days, bool winter) =>
            ServiceMath.Clamp(ServiceMath.MessengerLossChance * (1f + Math.Max(0f, Num(days, 0f)) / 10f) * (winter ? 1.5f : 1f), 0f, 0.25f);

        /// <summary>A people's goodwill for a warning brought: an ally's more.</summary>
        public static int WarnGoodwill(bool ally) => ally ? ServiceMath.WarnAllyGoodwill : ServiceMath.WarnGoodwill;

        /// <summary>A warning may go to a people again once its gap is over since the last (-1 never warned).</summary>
        public static bool MayWarn(int lastWarned, int now) => lastWarned < 0 || now - lastWarned >= (int)(ServiceMath.WarnGapDays * ServiceMath.DayTicks);

        // ================= An order for goods =================

        /// <summary>Rare in the region: all its towns together hold less than so many times what is asked, or one town alone has it.</summary>
        public static bool Rare(int regionStock, int asked, int townsWithIt) =>
            townsWithIt <= 1 || regionStock < Math.Max(1, asked) * ServiceMath.OrderRareStock;

        /// <summary>
        /// The goods' price: the town's own for what it sells (by its fortune, HandsMath.TownPrice), dearer when rare in the
        /// region, a twentieth less paid half up front.
        /// </summary>
        public static int OrderGoodsPrice(float worth, int fortune, bool rare, bool halfAhead)
        {
            int town = HandsMath.TownPrice(worth, fortune, true);
            if (town <= 0) return 0;
            return Math.Max(1, (int)Math.Round(town * (rare ? ServiceMath.OrderRare : 1f) * (halfAhead ? ServiceMath.OrderAhead : 1f)));
        }

        /// <summary>Their carriers' fee for the road: carriers by the load's weight (their pack animals carry more), their day wage for the trip there and back.</summary>
        public static int OrderRoadFee(float kg, bool beasts, int age, float tiles) => HandsMath.HaulFee(HandsMath.Carriers(kg, beasts), age, tiles);

        /// <summary>The days until an order is at the gate: a day to gather it, the road here.</summary>
        public static float OrderDays(float tiles) => ServiceMath.OrderGatherDays + Math.Max(1f, Num(tiles, 10f)) / ServiceMath.HaulTilesPerDay;

        /// <summary>The most of a thing one order may come to, by its price each.</summary>
        public static int OrderMostCount(float priceEach) => priceEach <= 0f || float.IsNaN(priceEach) ? 0 : Math.Max(1, (int)(ServiceMath.OrderMost / priceEach));

        /// <summary>Half of a price, rounded up (paid up front; the rest on delivery).</summary>
        public static int Half(int price) => price <= 0 ? 0 : (price + 1) / 2;

        /// <summary>What is still owed for an order on delivery: the price for what came (a part lost on the road is not paid), less what was paid.</summary>
        public static int OrderOwed(int price, int asked, int came, int paid)
        {
            if (price <= 0 || asked <= 0) return 0;
            int forCame = (int)Math.Round(price * Math.Max(0, Math.Min(asked, came)) / (float)asked);
            return Math.Max(0, forCame - Math.Max(0, paid));
        }

        // ================= A commissioned piece =================

        /// <summary>The game's factor on a thing's worth by its quality (awful, poor, normal, good, excellent, masterwork, legendary).</summary>
        public static float QualityFactor(int quality)
        {
            var t = ServiceMath.QualityValue;
            return t[ServiceMath.Clamp(quality, 0, t.Length - 1)];
        }

        /// <summary>A piece's worth at a quality from its worth at normal.</summary>
        public static float PieceWorth(float normalWorth, int quality) => Math.Max(0f, Num(normalWorth, 0f)) * QualityFactor(quality) / QualityFactor(2);

        /// <summary>A craftsman's price for a piece: its worth at the quality hoped for, made to order, by their skill (a better hand asks more).</summary>
        public static int CommissionPrice(float normalWorth, int quality, int skill)
        {
            float worth = PieceWorth(normalWorth, quality);
            if (worth <= 0f) return 0;
            return Math.Max(10, ServiceMath.Round10(worth * ServiceMath.CommissionMarkup * HandsMath.SkillFactor(skill)));
        }

        /// <summary>The days a piece takes: its work by a craftsman's day, a day more for each step of care above normal hoped, within the least and the most.</summary>
        public static float CommissionDays(float work, int quality) =>
            ServiceMath.Clamp(Math.Max(0f, Num(work, 0f)) / ServiceMath.CraftWorkPerDay + Math.Max(0, quality - 2) * ServiceMath.QualityCareDays,
                ServiceMath.CommissionDaysLeast, ServiceMath.CommissionDaysMost);

        /// <summary>
        /// The second half of a commission's price on delivery: the rest of it, falling with the piece's worth when it came out
        /// worse than hoped (never below nothing); a better piece costs no more than agreed.
        /// </summary>
        public static int SecondHalf(int price, int paid, int hoped, int got)
        {
            int rest = Math.Max(0, price - Math.Max(0, paid));
            if (got >= hoped || got < 0) return rest;
            float whole = price * QualityFactor(got) / QualityFactor(hoped);
            return Math.Max(0, (int)Math.Round(whole) - Math.Max(0, paid));
        }

        /// <summary>The middle of the game's quality roll by the maker's skill (QualityUtility.GenerateQualityCreatedByPawn).</summary>
        private static readonly float[] QualityCenter = { 0.7f, 1.1f, 1.5f, 1.8f, 2f, 2.2f, 2.4f, 2.6f, 2.8f, 2.95f, 3.1f, 3.25f, 3.4f, 3.5f, 3.6f, 3.7f, 3.8f, 3.9f, 4f, 4.1f, 4.2f };

        /// <summary>
        /// The odds of each quality (awful to legendary) a maker of this skill makes, as the game rolls it: a value about the
        /// skill's middle, narrower below than above, cut to a quality; a masterwork rolled again half the time, a little
        /// wider above. Legendary only by inspiration, never here. The window shows them as a bar; the game itself rolls the piece.
        /// </summary>
        public static float[] QualityOdds(int skill)
        {
            float c = QualityCenter[ServiceMath.Clamp(skill, 0, QualityCenter.Length - 1)];
            var first = Spread(c, 0.6f, 0.8f);
            var again = Spread(c, 0.6f, 0.95f);
            var odds = new float[7];
            for (int q = 0; q < 5; q++) odds[q] = first[q] + first[5] * 0.5f * again[q];
            odds[5] = first[5] * 0.5f + first[5] * 0.5f * again[5];
            return odds;
        }

        /// <summary>The chance of each quality (0 to 5) from one roll about <paramref name="center"/>: whole numbers by cutting toward nothing, held between awful and masterwork.</summary>
        private static float[] Spread(float center, float lower, float upper)
        {
            var p = new float[6];
            for (int q = 0; q < 6; q++)
            {
                double lo = q == 0 ? double.NegativeInfinity : q, hi = q == 5 ? double.PositiveInfinity : q + 1;
                // (int) of a value between -1 and 0 is 0 too: awful takes everything below 1.
                p[q] = (float)Math.Max(0, Cdf(hi, center, lower, upper) - Cdf(lo, center, lower, upper));
            }
            return p;
        }

        private static double Cdf(double x, double c, double lower, double upper)
        {
            if (double.IsNegativeInfinity(x)) return 0;
            if (double.IsPositiveInfinity(x)) return 1;
            return Phi((x - c) / (x <= c ? lower : upper));
        }

        /// <summary>The normal distribution's share below z (Abramowitz and Stegun 7.1.26, close to a ten-thousandth).</summary>
        private static double Phi(double z)
        {
            double t = 1.0 / (1.0 + 0.3275911 * Math.Abs(z) / Math.Sqrt(2.0));
            double erf = 1.0 - ((((1.061405429 * t - 1.453152027) * t + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.Exp(-z * z / 2.0);
            return z >= 0 ? 0.5 * (1.0 + erf) : 0.5 * (1.0 - erf);
        }

        /// <summary>The chance a maker of this skill makes the quality hoped for or better.</summary>
        public static float AtLeast(int skill, int quality)
        {
            var odds = QualityOdds(skill);
            float s = 0f;
            for (int q = ServiceMath.Clamp(quality, 0, 6); q < odds.Length; q++) s += odds[q];
            return ServiceMath.Clamp(s, 0f, 1f);
        }
    }
}
