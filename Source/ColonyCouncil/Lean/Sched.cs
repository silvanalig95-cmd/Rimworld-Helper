namespace ColonyCouncil
{
    /// <summary>
    /// Rimfolk's clock: the tick of the hour (or of the 250-tick cycle) on which each periodic pass runs. Every system
    /// still keeps its own clock (they are not merged into one scheduler); the offsets are only listed here, so that no
    /// two of them land on the same tick and the hour's work is spread over the hour instead of piling onto one frame.
    /// DESIGN.md ("Ticking") has the whole table with what each pass does. Pure (no game types): Tools/Tests checks the
    /// table and the arithmetic.
    /// </summary>
    public static class Sched
    {
        public const int HourTicks = 2500;
        public const int DayTicks = 60000;
        /// <summary>The game's "rare" tick: the short passes run this often.</summary>
        public const int RareTicks = 250;

        // ---------------- Once an hour, at this tick of the hour ----------------

        /// <summary>The council: fights and losses, decrees, wish upkeep, promises kept, event wishes, new wishes.</summary>
        public const int CouncilWishes = 157;
        /// <summary>A camp's hour (only while one is there), inside the camp's own 250-tick pass.</summary>
        public const int Camp = 327;
        /// <summary>The council's day, first half: trust, standards, decrees, anniversaries, names, journals, offices.</summary>
        public const int CouncilDayFirst = 502;
        /// <summary>Health stories, the colony's part: the cases of dangerous illness, and the day's pruning (each colonist's part runs in <see cref="RareHealth"/>'s slices).</summary>
        public const int Health = 677;
        /// <summary>The council's day, second half: the social web, life goals, secrets, vendettas, quirks, legacy, character.</summary>
        public const int CouncilDaySecond = 852;
        /// <summary>The council: ambitions, personal touches, dilemmas, annals, dreams, quirks.</summary>
        public const int CouncilLife = 1027;
        /// <summary>World situations.</summary>
        public const int WorldSituations = 1203;
        /// <summary>The colony calendar.</summary>
        public const int Calendar = 1311;
        /// <summary>Setbacks: the lasting ones, crops lost, noisy nights, long hauls, rain on gatherings; the day's in its first hour.</summary>
        public const int Setbacks = 1427;
        /// <summary>The council: nemeses, pets, PokeWorld, autonomy, who is home and which home is whose, everyday pressures.</summary>
        public const int CouncilPeople = 1544;
        /// <summary>Reputation and gossip: the fight's rescues and the brave's company, idling and tending watched; the day's deeds and names in its first hour.</summary>
        public const int Reputation = 1660;
        /// <summary>Personal stories.</summary>
        public const int Arcs = 1777;
        /// <summary>Groups: what everyone's work is, and habits kept together (Social/Groups/GroupTracker.cs).</summary>
        public const int Groups = 1903;
        /// <summary>Fields by the weather (Fields/FieldWeather.cs): the real day's cold noted, the forecast worked out again every other hour, the frost harvest's checks fed.</summary>
        public const int Fields = 1996;
        /// <summary>Story chains and missions, inside the missions' own 250-tick pass.</summary>
        public const int Stories = 2089;
        /// <summary>The council: encounters and nuisances, Rimfolk's own events.</summary>
        public const int CouncilEvents = 2280;
        /// <summary>Conversations: what people went through together (night shifts, disasters, gatherings, mishaps); views drift in the first hour of the day.</summary>
        public const int Talk = 2375;
        /// <summary>Ailments, the colony's part: the catching ailments' clock and the day's pruning, inside the slice that lands here (each colonist's part runs in <see cref="RareAilments"/>'s slices).</summary>
        public const int Ailments = 2471;
        /// <summary>The weather record (Weather/WeatherBook.cs): an hour of each home map's weather noted, days and seasons closed.</summary>
        public const int Weather = 2185;
        /// <summary>The neighbours by name and the letters to them (World/Notables.cs, NeighbourLetters.cs): towns looked over every six hours, old age once a day.</summary>
        public const int Neighbours = 64;

        /// <summary>Every hourly pass above, for the tests and the self-check.</summary>
        public static readonly int[] HourlyOffsets =
        {
            Neighbours, CouncilWishes, Camp, CouncilDayFirst, Health, CouncilDaySecond, CouncilLife, WorldSituations, Calendar, Setbacks, CouncilPeople,
            Reputation, Arcs, Groups, Fields, Stories, Weather, CouncilEvents, Talk, Ailments
        };

        /// <summary>The hourly passes that run inside a 250-tick pass of their own system on purpose (same tick, same work).</summary>
        public static readonly int[] HourlyInsideRare = { Camp, Stories, Ailments };

        /// <summary>
        /// The region's hour (World/Region/RegionBook.cs): founders to make and towns begun or built to be told. The hour's
        /// own ticks are all taken at 90 apart, so it runs once an hour on a tick of the hour's first 250-tick stretch that
        /// no other pass uses.
        /// </summary>
        public const int Region = 107;

        /// <summary>The hourly passes on a tick of the hour's first 250-tick stretch of their own (not in <see cref="HourlyOffsets"/>).</summary>
        public static readonly int[] HourlyOnCycle = { Region };

        // ---------------- Every 250 ticks, at this tick of the cycle ----------------

        /// <summary>World situations keep their people from the world's clean-up.</summary>
        public const int RareWorldKeep = 37;
        /// <summary>The room planner's queue of blueprints (only while something is queued).</summary>
        public const int RarePlanQueue = 41;
        /// <summary>One tenth of the colony's hearts (see <see cref="SliceTurn"/>).</summary>
        public const int RareHeart = 71;
        /// <summary>A camp's quarter hour of life (only while one is there).</summary>
        public const int RareCamp = 77;
        /// <summary>Missions: a quest accepted, a goal met.</summary>
        public const int RareMissions = 89;
        /// <summary>The first-run welcome letter, and the letter after an update (nothing once they have been sent).</summary>
        public const int RareWelcome = 113;
        /// <summary>One tenth of the colonists' ailments (see <see cref="SliceTurn"/>); the slice at tick 2471 also carries the colony's part (<see cref="Ailments"/>).</summary>
        public const int RareAilments = 221;
        /// <summary>One tenth of the colonists' health stories (see <see cref="SliceTurn"/>).</summary>
        public const int RareHealth = 139;

        /// <summary>How many slices the per-colonist passes spread the colony over: each colonist comes round once an hour.</summary>
        public const int Slices = 10;

        /// <summary>Defense lines watch how a raid meets them (only while raiders are on a home map that has lines).</summary>
        public const int RareDefenseLines = 233;

        /// <summary>Who stands beside whom in a fight at home (only while one is on, Social/FightSides.cs), for who remembers it together and who become comrades.</summary>
        public const int RareFightSides = 187;

        /// <summary>Light sleepers wake at the smell of smoke (only while one of them is asleep at home).</summary>
        public const int RareSmoke = 13;

        /// <summary>Build priorities: what can go ahead at each level (only while a level is set on the map).</summary>
        public const int RareBuildPriority = 19;

        /// <summary>The weather's push on each home map's outdoor temperature, eased toward what the weather makes it (Weather/WeatherDynamics.cs).</summary>
        public const int RareWeather = 97;

        /// <summary>
        /// Hurts from everyday life (Harm/HarmBook): one tenth of the colonists (see <see cref="SliceTurn"/>), their work
        /// under a work decree and a strain worked through; the first slice also carries the colony's part (the evening
        /// drill, the day's pruning). Nothing while the setting is at nothing.
        /// </summary>
        public const int RareHarm = 67;

        /// <summary>
        /// The colony's animals with powers (Animals/AnimalPowers.cs): PokéWorld's Pokémon by their type at home, A RimWorld
        /// of Magic's familiars near their mages, omen animals thriving or fallen, a sacred animal fallen on the land. Its
        /// hourly look (the colony's typed Pokémon counted, newborns under a sign, sacred deaths, bindings waiting) rides on
        /// the pass at tick 227 of the hour, and its daily one in the first hour of the day. Nothing without the mods or
        /// with every part off.
        /// </summary>
        public const int RarePowers = 227;

        /// The wild's alphas and bosses (Beasts/BeastBook.cs): an alpha fallen and its pack scattering, a hurt beast nemesis
        /// turning to run, a herd crossing spooked into a stampede and its runners' way, someone stopping to watch it pass;
        /// each home map's herds and those few beasts only, nothing when none is there. Its hour rides on the same tick
        /// (tick 193 of the hour: alphas' threats and their packs following in, beast nemeses' oaths and returns), and the
        /// day in the first hour of the day (packs led by an alpha, the season's great herd).
        /// </summary>
        public const int RareBeasts = 193;

        /// <summary>
        /// The best weapon for each colonist (Weapons/WeaponPickBook.cs): one tenth of the colonists (see <see cref="SliceTurn"/>),
        /// their ratings of the colony's weapons worked out ahead, and their look for a clearly better one to ask for; nothing
        /// with both its settings off.
        /// </summary>
        public const int RareWeaponPicks = 47;

        /// <summary>
        /// Better armour and clothes for each colonist (Apparel/ApparelPickBook.cs): one tenth of the colonists (see
        /// <see cref="SliceTurn"/>), their ratings of the colony's clothes worked out ahead, and their look for a clearly
        /// better piece to ask for; nothing with both its settings off.
        /// </summary>
        public const int RareApparelPicks = 43;

        /// <summary>
        /// The peoples' casters on the colony's homes (Peoples/Magic/PeoplesMagicWatch.cs; only with A RimWorld of Magic): a
        /// visitor naming their craft, a raider's named, a spell asked of a caster followed until it is cast; on the pass's
        /// tick of the hour (179) the visitors who may cast a helpful spell in peace roll for it.
        /// </summary>
        public const int RarePeoplesMagic = 179;

        /// <summary>
        /// Riding out to far work with Giddy-Up 2 (Integrations/GiddyUpRideOut.cs; only with Giddy-Up and riding out on): a
        /// beast waiting for its rider keeps waiting while the rider is at work out past the base.
        /// </summary>
        public const int RareRideOut = 143;

        /// <summary>
        /// The colony's casters casting on their own (Integrations/MagicAutoCast.cs; only with A RimWorld of Magic, the
        /// setting on and someone switched on): each switched-on colonist in a fight or on a hunt looked at for a spell to
        /// cast, and the casts asked for followed (a hunt kept going, Shadow Strike's draft let go).
        /// </summary>
        public const int RareMagicAutoCast = 103;

        /// <summary>
        /// The ground of each home map (Nature/GroundMap.cs): while the mountain is awake, a tremor now and then, its smoke
        /// and ash; on the pass's first tick of the hour the quakes watched and their marks, a sinkhole opening, the ash
        /// turning the soil; the rain's and the day's looks in the first hour of the day. (61, first asked for, is the
        /// calendar's hourly tick, 1311, on the cycle.)
        /// </summary>
        public const int RareGround = 206;

        /// <summary>
        /// The land's record on each home map (Nature/LandBook.cs): four small parts a day, a quarter of a day apart (the
        /// still water, the sickness of the wild plants, the patches coming back, the pasture), each on one of these cycles
        /// (LandMath.PartAt), a few hundred cells at most; nothing on the others, nor with its settings off.
        /// </summary>
        public const int RareLand = 31;

        /// <summary>
        /// The wild life of each home map (Nature/WildBook.cs): a big fire looked for every fourth pass; on the pass's tick of
        /// the hour the hunters on a herd's trail and the hungry hunter's night, and once a day at their hours the season and the
        /// numbers, the weather's touch, the carcasses, the hunter at dusk; nothing with its settings off.
        /// </summary>
        public const int RareWild = 73;

        /// <summary>
        /// The newcomers on each home map (Nature/NewcomerBook.cs): once a day on a cycle of the map's own, the climate watched, a
        /// newcomer from another land come, the plants spreading and each kind judged, the chance of a tree not of this land; about
        /// once an hour (every tenth cycle from it) the tree found and the council's work on it given out. Nothing on the others.
        /// </summary>
        public const int RareNewcomers = 79;

        /// <summary>
        /// The living land's ties (Nature/TiesBook.cs): on the pass's first tick of each hour, the readings of hard seasons let
        /// go, a rite's answer at first light, the fields' seasons counted and a rest ended, the water drawn let go.
        /// </summary>
        public const int RareTies = 85;
        /// <summary>PokéWorld's rare legendary visits (Integrations/PokeWorldVisits.cs): the visitor followed, and once a day the chance of one.</summary>
        public const int RarePokeVisits = 109;
        /// <summary>
        /// The colony's hired work (Services/ServiceBook.cs): requests being sent, offers coming in, a bounty's band due (cheap
        /// with nothing open); on the pass's tick of the hour (155) the enemies on each home's land counted while they stay,
        /// and the day's roll for someone to come with an offer for those that stay long.
        /// </summary>
        public const int RareServices = 155;
        public static readonly int[] RareOffsets = { RareWorldKeep, RarePlanQueue, RareHeart, RareCamp, RareMissions, RareWelcome, RareAilments, RareHealth, RareDefenseLines, RareFightSides, RareSmoke, RareBuildPriority, RareWeather, RareHarm, RarePowers, RareBeasts, RareWeaponPicks, RareApparelPicks, RarePeoplesMagic, RareRideOut, RareMagicAutoCast, RareGround, RareLand, RareWild, RareNewcomers, RareTies, RarePokeVisits, RareServices };

        /// <summary>Passes on the 250-tick cycle that only run while something is waiting (the news of the evening, an answer playing out, the council window's memory).</summary>
        public const int RareNews = 167;
        public const int RarePlayOut = 113;
        public const int RareWeekMemory = 199;
        /// <summary>Courier trips waiting to come or on the map (Couriers/), only while there are any.</summary>
        public const int RareCouriers = 59;
        /// <summary>Visitors waiting to come or on the map (Visitors/), only while there are any.</summary>
        public const int RareVisitors = 131;
        /// <summary>Things an answer keeps on the map for a while (PlayOut/OnMapTimed.cs: lanterns, a fire, a bolted door), only while there are any.</summary>
        public const int RareTimed = 149;
        /// <summary>
        /// Furniture moves: a room's still to be ordered (Building/RoomRearranger.cs), and a group's under way
        /// (Building/GroupMove.cs, GroupMoves); each only while there are any.
        /// </summary>
        public const int RareRearrange = 29;
        /// <summary>
        /// Medical triage with Move the Patient (Integrations/MedicalTriage.cs): a patient moved out of a better bed for
        /// someone worse off, followed while it goes on, and a map looked at again for an hour after a patient went to a
        /// lesser bed; only with the mod. On the hour (tick 53 of the hour) every home map's medical beds.
        /// </summary>
        public const int RareTriage = 53;
        /// <summary>A letter being written, a call under way or a comms console ringing (World/NeighbourLetters.cs), only while there is one.</summary>
        public const int RareNeighbours = 211;
        /// <summary>A meal shared with an outsider, a bout or a brawl with one under way (Outsiders/), only while there is one.</summary>
        public const int RareOutsiders = 241;
        /// <summary>Colonists starting a talk with an outsider near them (Outsiders/OutsiderTalk.cs), only while outsiders are on a home map.</summary>
        public const int RareOutsiderTalk = 83;
        /// <summary>A journey planned (Journeys/): its last day and hours, each traveller's next step, the hour itself; only while there is one.</summary>
        public const int RareJourneys = 173;
        /// <summary>
        /// Carrying and hauling (Hauling/HaulBook.cs): material runs whose build area needs no more, and loads waiting to
        /// go to storage when the job choice can't send them (the setting off, the standalone mod loaded), only while a
        /// pawn carries something for Rimfolk.
        /// </summary>
        public const int RareHauling = 7;
        /// <summary>
        /// Hospitality's guests helping out (Integrations/GuestHelp.cs; only while its guests are on a home map or a record
        /// waits to be let go): each guest's hours, the cap, the trouble's work types, side by side, hurt at the work, a
        /// thanks day, a farewell; and a feast's guests or an envoy in Hospitality's care, their visit's look
        /// (Integrations/InvitedGuests.cs).
        /// </summary>
        public const int RareGuestHelp = 119;
        /// <summary>
        /// A god's own presence on a home map (Gods/Presence/GodPresenceShows.cs; only while one lasts): what it does over the
        /// land at each turn (the beasts calmed, the hearths kept, the frost by the walls, the heat under the rock, the dark
        /// corner kept, Pip's prank), each presence's own.
        /// </summary>
        public const int RareGodPresence = 91;

        // ---------------- Other rhythms ----------------

        /// <summary>Every 1000 ticks: other mods' people read the play log and the tales.</summary>
        public const int PeopleLogPeriod = 1000;
        public const int PeopleLog = 433;
        /// <summary>Once a day, at this tick of the day: the advisor's wealth sample, and best friends.</summary>
        public const int DailyWealth = 433;
        public const int DailyBestFriends = 1789;
        /// <summary>Once a day: RimWorld of Magic's travel need, which the mod switches off, taken from anyone who has it (Integrations/MagicNeeds.cs).</summary>
        public const int DailyMagicNeeds = 1117;
        /// <summary>Once a day: the world's history folds its old small events into their seasons' summaries (World/Ledger/History.cs).</summary>
        public const int DailyHistory = 1489;
        /// <summary>Once a day: the region's towns in detail, each home's remoteness, the towns' fortunes (World/Region/RegionBook.cs).</summary>
        public const int DailyRegion = 1373;

        // ---------------- Arithmetic ----------------

        /// <summary>a mod b, never negative (b &gt; 0).</summary>
        public static int Mod(int a, int b)
        {
            int r = a % b;
            return r < 0 ? r + b : r;
        }

        /// <summary>This tick is the pass's tick of the hour.</summary>
        public static bool Hourly(int now, int offset) => Mod(now, HourTicks) == offset;

        /// <summary>This tick is the pass's tick of a <paramref name="period"/>-tick cycle.</summary>
        public static bool Every(int now, int period, int offset) => Mod(now, period) == offset;

        /// <summary>Within the first hour of the game day, where daily work runs (on whichever tick of the hour a pass has).</summary>
        public static bool FirstHourOfDay(int now) => Mod(now, DayTicks) < HourTicks;

        /// <summary>Which of <paramref name="slices"/> slices an id (a colonist's thingIDNumber) belongs to.</summary>
        public static int SliceOf(int id, int slices) => Mod(id, slices);

        /// <summary>
        /// Spreads a per-colonist pass over a period: the pass runs every period/slices ticks at <paramref name="offset"/>,
        /// and each time it is one slice's turn, so each slice comes round once per period. Returns that slice, or -1 when
        /// this tick isn't a turn. (The heart: period an hour, ten slices, offset 71.)
        /// </summary>
        public static int SliceTurn(int now, int period, int slices, int offset)
        {
            if (slices <= 0 || period < slices) return -1;
            int step = period / slices;
            if (Mod(now, step) != offset) return -1;
            return Mod(now / step, slices);
        }
    }
}
