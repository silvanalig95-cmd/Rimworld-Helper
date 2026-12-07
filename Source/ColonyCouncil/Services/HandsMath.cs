using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of hired work and skills (Services/Hands*.cs, Services/Haulers.cs; docs/hired-work.md): what a building crew,
    /// harvest hands, carriers, a travelling doctor, a master who teaches and a tamer cost by their people's age and their
    /// skill, whose ways fit each work, how often the right person is found, a harvest's share, a town's prices and the
    /// road's risk, how much a lesson teaches, and a tamer's odds. Every number is a knob in ServiceMath's one block. Pure:
    /// Tools/Tests/HiredWorkTests.cs checks it.
    /// </summary>
    public static class HandsMath
    {
        /// <summary>Work and skills: the kinds after the defence ones.</summary>
        public static bool IsHands(HiredWork k) => k >= HiredWork.Builders && k <= HiredWork.Tamer;

        /// <summary>A band that comes and stays on the colony's map while it works (carriers only come for the load).</summary>
        public static bool Stays(HiredWork k) => IsHands(k) && k != HiredWork.Haulers;

        /// <summary>One person comes (a doctor, a master, a tamer); a crew of several otherwise.</summary>
        public static bool One(HiredWork k) => k == HiredWork.Doctor || k == HiredWork.Teacher || k == HiredWork.Tamer;

        private static float ByAge(float[] table, int age) => table[ServiceMath.Clamp(age, 0, table.Length - 1)];

        // ================= Skill =================

        /// <summary>Their skill moves their price: a twentieth a level from 10, within bounds.</summary>
        public static float SkillFactor(int skill) => ServiceMath.Clamp(1f + (skill - 10) * ServiceMath.SkillRateStep, ServiceMath.SkillRateLow, ServiceMath.SkillRateHigh);

        /// <summary>The skill of who comes, rolled between the bounds; a people whose ways fit sends a better one. 0 to 20.</summary>
        public static int SkillRoll(int least, int most, bool fits, float roll)
        {
            float r = float.IsNaN(roll) ? 0.5f : ServiceMath.Clamp(roll, 0f, 0.999f);
            int n = least + (int)(r * (Math.Max(least, most) - least + 1));
            return ServiceMath.Clamp(n + (fits ? ServiceMath.CallingSkill : 0), 0, 20);
        }

        // ================= A building crew =================

        /// <summary>Silver for each 1000 of the blueprints' work to build, by their age and skill.</summary>
        public static float BuildRate(int age, int skill) => ByAge(ServiceMath.BuildRateByAge, age) * SkillFactor(skill);

        /// <summary>So much work at a rate (silver a 1000 work), to whole silver; one at least for any work.</summary>
        public static int ForWork(float work, float rate)
        {
            if (float.IsNaN(work) || float.IsNaN(rate) || work <= 0f || rate <= 0f) return 0;
            return Math.Max(1, (int)Math.Round(work * rate / 1000f));
        }

        /// <summary>What is owed for the work done so far, less what was paid for it.</summary>
        public static int WorkOwing(float workDone, float rate, int paid) => Math.Max(0, ForWork(workDone, rate) - Math.Max(0, paid));

        /// <summary>Builders with nothing they can do for a while go home.</summary>
        public static bool IdleTooLong(int lastWorked, int now) => lastWorked >= 0 && now - lastWorked >= (int)(ServiceMath.IdleDays * ServiceMath.DayTicks);

        // ================= Wages by the day =================

        /// <summary>Harvest hands' wage a day: each hand's by their age, a whole silver at least.</summary>
        public static int HandsDayWage(int hands, int age) => Math.Max(1, (int)Math.Round(Math.Max(1, hands) * ByAge(ServiceMath.HandDayWageByAge, age)));

        /// <summary>A doctor's wage a day by their age and skill.</summary>
        public static int DoctorDayWage(int age, int skill) => Math.Max(1, (int)Math.Round(ByAge(ServiceMath.DoctorDayWageByAge, age) * SkillFactor(skill)));

        /// <summary>A master's wage a day by their age and level (the table is for a master of 12).</summary>
        public static int MasterDayWage(int age, int level) => Math.Max(1, (int)Math.Round(ByAge(ServiceMath.MasterDayWageByAge, age) * SkillFactor(level - 2)));

        /// <summary>A doctor's fee for one operation, by their age.</summary>
        public static int SurgeryFee(int age) => Math.Max(1, (int)Math.Round(ByAge(ServiceMath.SurgeryFeeByAge, age)));

        /// <summary>A dose of the doctor's own medicine: its worth and the markup, a whole silver at least.</summary>
        public static int MedicineDose(float worth) => float.IsNaN(worth) || worth <= 0f ? 1 : Math.Max(1, (int)Math.Round(worth * ServiceMath.OwnMedicineMarkup));

        // ================= Harvest hands =================

        /// <summary>
        /// Their share of a crop reaped (<see cref="ServiceMath.HarvestShare"/>), the part of a unit carried to the next crop so
        /// nothing is lost to rounding; never more than was reaped.
        /// </summary>
        public static int Share(int units, ref float carry)
        {
            if (units <= 0) return 0;
            float v = units * ServiceMath.HarvestShare + (float.IsNaN(carry) ? 0f : carry);
            int n = (int)Math.Floor(v);
            carry = v - n;
            return Math.Min(n, units);
        }

        // ================= Carriers =================

        /// <summary>How many carriers a load takes by its weight (twice as much a carrier with pack animals), one to five.</summary>
        public static int Carriers(float kg, bool beasts)
        {
            if (float.IsNaN(kg) || kg <= 0f) return 1;
            return ServiceMath.Clamp((int)Math.Ceiling(kg / (ServiceMath.CarryEachKg * (beasts ? 2f : 1f))), 1, ServiceMath.CarriersMost);
        }

        /// <summary>Days for the trip there and back, and a day in the town.</summary>
        public static float TripDays(float tiles) => 2f * Math.Max(1f, float.IsNaN(tiles) ? 10f : tiles) / ServiceMath.HaulTilesPerDay + 1f;

        /// <summary>A town's fortune moves its prices a little (struggling to flourishing): a struggling town pays less and asks more.</summary>
        public static float TownFortune(int fortune) => fortune < 0 || fortune > 4 ? 1f : new[] { 0.85f, 0.93f, 1f, 1.05f, 1.1f }[fortune];

        /// <summary>What a town pays for goods of this worth (selling), or asks for them (buying), to whole silver.</summary>
        public static int TownPrice(float worth, int fortune, bool buying)
        {
            if (float.IsNaN(worth) || worth <= 0f) return 0;
            float f = TownFortune(fortune);
            return Math.Max(1, (int)Math.Round(buying ? worth * ServiceMath.TownSells / f : worth * ServiceMath.TownBuys * f));
        }

        /// <summary>Their cut of a sale at their share.</summary>
        public static int Cut(int sale, float share) => sale <= 0 || float.IsNaN(share) || share <= 0f ? 0 : Math.Max(1, (int)Math.Round(sale * share));

        /// <summary>Their fee for a trip that sells nothing (a gift carried, a load bought): each carrier's wage for the days on the road, to tens.</summary>
        public static int HaulFee(int carriers, int age, float tiles) =>
            Math.Max(10, ServiceMath.Round10(Math.Max(1, carriers) * ByAge(ServiceMath.HandDayWageByAge, age) * TripDays(tiles)));

        /// <summary>The road's risk: a longer road and winter make a loss likelier.</summary>
        public static float LossChance(float tiles, bool winter) =>
            ServiceMath.RoadLossChance * (1f + Math.Max(0f, float.IsNaN(tiles) ? 0f : tiles) / 40f) * (winter ? 1.5f : 1f);

        /// <summary>
        /// What part of a load is lost when the road goes wrong, rounded up (one at least), never all of it: a load of one
        /// comes whole, so "the rest" the words speak of is always something.
        /// </summary>
        public static int Lost(int count) => count <= 1 ? 0 : Math.Min(count - 1, Math.Max(1, (int)Math.Ceiling(count * ServiceMath.RoadLossPart)));

        // ================= Lessons =================

        /// <summary>
        /// Experience an hour at the master's side: full while the student is far below, falling to nothing as they come within
        /// <see cref="ServiceMath.LessonGapLeast"/> levels of the master.
        /// </summary>
        public static float LessonXpPerHour(int master, int student)
        {
            float gap = master - student - ServiceMath.LessonGapLeast;
            float span = Math.Max(1, ServiceMath.LessonGapFull - ServiceMath.LessonGapLeast);
            return ServiceMath.LessonXpPerHour * ServiceMath.Clamp(gap / span, 0f, 1f);
        }

        /// <summary>A day's lesson (its hours at the master's side), before the student's passion and the day's limit.</summary>
        public static float LessonDayXp(int master, int student) => LessonXpPerHour(master, student) * ServiceMath.LessonHours;

        /// <summary>The master worth asking for: far enough above the best student for the lesson to count, 12 at least, 20 at most.</summary>
        public static int MasterLevelFor(int bestStudent) => ServiceMath.Clamp(Math.Max(ServiceMath.MasterSkillLeast, bestStudent + ServiceMath.LessonGapFull), ServiceMath.MasterSkillLeast, 20);

        // ================= Taming and training =================

        /// <summary>A tamer's fee for one wild animal tamed: wilder is dearer.</summary>
        public static int TameFee(int age, float wildness) =>
            Math.Max(5, (int)Math.Round(ByAge(ServiceMath.TameFeeByAge, age) * (0.5f + ServiceMath.Clamp(float.IsNaN(wildness) ? 0.5f : wildness, 0f, 1f))));

        /// <summary>A tamer's fee for one of the colony's animals trained.</summary>
        public static int TrainFee(int age) => Math.Max(1, (int)Math.Round(ByAge(ServiceMath.TrainFeeByAge, age)));

        /// <summary>
        /// How the animal's wildness weighs on a try to tame it, when the game's own curve can't be read: twice at no wildness,
        /// even at half, nothing at all for the wildest.
        /// </summary>
        public static float WildnessFactor(float wildness) => ServiceMath.Clamp((1f - (float.IsNaN(wildness) ? 1f : wildness)) * 2f, 0f, 2f);

        /// <summary>One try to tame: the tamer's own taming chance (the game's stat) by the animal's wildness; never sure.</summary>
        public static float TameChance(float stat, float wildnessFactor) =>
            ServiceMath.Clamp((float.IsNaN(stat) ? 0f : stat) * (float.IsNaN(wildnessFactor) ? 0f : wildnessFactor), 0f, 0.95f);

        /// <summary>One session of training: the trainer's chance (the game's stat), easier with a tamer beast.</summary>
        public static float TrainChance(float stat, float wildness)
        {
            float w = ServiceMath.Clamp(float.IsNaN(wildness) ? 0.5f : wildness, 0f, 1f);
            return ServiceMath.Clamp((float.IsNaN(stat) ? 0f : stat) * (1.5f - w), 0.05f, 0.95f);
        }

        // ================= Who answers =================

        /// <summary>The chance an answer comes for work: a bounty's (ServiceMath.AnswerChance) by the kind's share; never sure.</summary>
        public static float FindChance(float answer, HiredWork kind)
        {
            if (float.IsNaN(answer) || answer <= 0f) return 0f;
            float f;
            switch (kind)
            {
                case HiredWork.Builders: f = ServiceMath.BuildFind; break;
                case HiredWork.Harvest: f = ServiceMath.HarvestFind; break;
                case HiredWork.Haulers: f = ServiceMath.HaulFind; break;
                case HiredWork.Doctor: f = ServiceMath.DoctorFind; break;
                case HiredWork.Teacher: f = ServiceMath.TeacherFind; break;
                case HiredWork.Tamer: f = ServiceMath.TamerFind; break;
                default: f = 1f; break;
            }
            return ServiceMath.Clamp(answer * f, 0f, 0.9f);
        }

        /// <summary>Rimfolk's peoples whose calling fits each work (PeopleExtension.calling).</summary>
        public static readonly Dictionary<HiredWork, string[]> Callings = new Dictionary<HiredWork, string[]>
        {
            { HiredWork.Builders, new[] { PeoplesMath.Artisans, PeoplesMath.Drillers, PeoplesMath.Citizens, PeoplesMath.Salvagers } },
            { HiredWork.Harvest, new[] { PeoplesMath.Herders, PeoplesMath.Fishers, PeoplesMath.Grovekeepers, PeoplesMath.Pilgrims } },
            { HiredWork.Haulers, new[] { PeoplesMath.Traders, PeoplesMath.Brokers, PeoplesMath.Fishers } },
            { HiredWork.Doctor, new[] { PeoplesMath.Healers, PeoplesMath.Editors, PeoplesMath.Pilgrims } },
            { HiredWork.Tamer, new[] { PeoplesMath.Tamers, PeoplesMath.Herders, PeoplesMath.Hunters } }
        };

        /// <summary>
        /// The player's mods' peoples whose ways fit each work, by their faction's defName (soft: a people not in the game is
        /// never met). From docs/player-mods' active rows: the stoneborn clans and the medieval kingdoms build, settlers and
        /// gentle tribes farm, the traders' guild and the convoys carry, the research expedition doctors and teaches, the
        /// demigryph knights and the wood elves tame.
        /// </summary>
        public static readonly Dictionary<HiredWork, string[]> ModPeoples = new Dictionary<HiredWork, string[]>
        {
            { HiredWork.Builders, new[] { "OutlanderRoughStoneborn", "VFEM2_KingdomCivil", "VFEC_CentralRepublic" } },
            { HiredWork.Harvest, new[] { "SettlerCivil", "TribeCivil", "VFEM2_CivilClan", "DevDesigner_WoodElvesFaction", "Maal_Nomad" } },
            { HiredWork.Haulers, new[] { "TradersGuild", "Maal_Car_Market_Nomad", "Maal_Nomad_Market" } },
            { HiredWork.Doctor, new[] { "ResearchExpedition" } },
            { HiredWork.Teacher, new[] { "ResearchExpedition", "DevDesigner_HighElvesFaction" } },
            { HiredWork.Tamer, new[] { "pphhyy_Demigryph_DemigryphKnights", "DevDesigner_WoodElvesFaction", "Maal_Nomad" } }
        };

        /// <summary>A master who teaches a skill: the callings that live by it (the game's skills by defName).</summary>
        public static readonly Dictionary<string, string[]> SkillCallings = new Dictionary<string, string[]>
        {
            { "Shooting", new[] { PeoplesMath.Mercenaries, PeoplesMath.Hunters } },
            { "Melee", new[] { PeoplesMath.Mercenaries, PeoplesMath.Hunters } },
            { "Construction", new[] { PeoplesMath.Artisans, PeoplesMath.Drillers } },
            { "Mining", new[] { PeoplesMath.Drillers, PeoplesMath.Salvagers } },
            { "Cooking", new[] { PeoplesMath.Pilgrims, PeoplesMath.Herders } },
            { "Plants", new[] { PeoplesMath.Grovekeepers, PeoplesMath.Herders } },
            { "Animals", new[] { PeoplesMath.Tamers, PeoplesMath.Herders } },
            { "Crafting", new[] { PeoplesMath.Artisans, PeoplesMath.Salvagers } },
            { "Artistic", new[] { PeoplesMath.Artisans } },
            { "Medicine", new[] { PeoplesMath.Healers, PeoplesMath.Editors } },
            { "Social", new[] { PeoplesMath.Traders, PeoplesMath.Brokers, PeoplesMath.Citizens } },
            { "Intellectual", new[] { PeoplesMath.Scholars, PeoplesMath.Seers, PeoplesMath.Linesmen } }
        };

        /// <summary>
        /// A people's ways fit the work: its calling, its faction's name among the mods' peoples that fit, or (a master) a
        /// calling that lives by the skill taught.
        /// </summary>
        public static bool Fits(HiredWork kind, string calling, string factionDef, string skill)
        {
            if (!calling.NullOrEmptyText())
            {
                if (Callings.TryGetValue(kind, out var cs) && Array.IndexOf(cs, calling) >= 0) return true;
                if (kind == HiredWork.Teacher && skill != null && SkillCallings.TryGetValue(skill, out var sc) && Array.IndexOf(sc, calling) >= 0) return true;
            }
            return !factionDef.NullOrEmptyText() && ModPeoples.TryGetValue(kind, out var ps) && Array.IndexOf(ps, factionDef) >= 0;
        }

        private static bool NullOrEmptyText(this string s) => string.IsNullOrEmpty(s);
    }
}
