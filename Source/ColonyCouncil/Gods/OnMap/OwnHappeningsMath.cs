using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// Each god's own happenings (docs/gods-next-proposals.md, section C; round 4, batch 1: Hollin, Smoulder, Bellwether,
    /// Morel, Ennu, Pip and Cirrus). The name starts with the god's key, so a happening knows whose it is.
    /// </summary>
    public enum OwnHappening
    {
        /// <summary>A colony that fells many trees and plants few: roots break up through a floor, a tile a morning.</summary>
        HollinRoots,
        /// <summary>The dryads stop and turn to one colonist, one walks over, and they hear one word that points at something real.</summary>
        HollinDryads,
        /// <summary>Her rising, twice more along a line across the land, new grass and flowers between, the beasts following.</summary>
        HollinWalk,
        /// <summary>The colony's oldest tree spared through a year of felling: healroot in a ring at its foot in spring.</summary>
        HollinOldTree,
        /// <summary>A miner dreams of a warm voice's bargain: silver down the deepest shaft, gold back; kept to the letter.</summary>
        SmoulderBargain,
        /// <summary>An artist names a sculpture for Aurelian the Ninth; the next day a seam of silver glints in the nearest rock.</summary>
        SmoulderName,
        /// <summary>Before stone ever falls in the deep working, its floor grows hot for hours.</summary>
        SmoulderHeat,
        /// <summary>After the winged shadow at noon, every miner dreams the same dream of something stretching.</summary>
        SmoulderStretch,
        /// <summary>Silver hoarded and never paid to the deep: a miner wakes from a warm dream with a burn on the hand.</summary>
        SmoulderBurn,
        /// <summary>The white beast stops at the colony's edge at dusk, and at dawn takes his road through it; a fence makes him wait.</summary>
        BellwetherRoad,
        /// <summary>A child who touched the horn looks at the sky and says the rain is coming, and it comes.</summary>
        BellwetherHorn,
        /// <summary>A wounded thrumbo lies down at the colony's edge; tended, it goes its way and the strange peace follows.</summary>
        BellwetherHurt,
        /// <summary>After thrumbos pass, someone dreams of a white beast searching for the rest of its kind.</summary>
        BellwetherLast,
        /// <summary>At dusk after a death, a figure of pale threads stands at the edge of the graves; at dawn a ring of mushrooms.</summary>
        MorelMourner,
        /// <summary>A ring of mushrooms overnight round something real: a body left lying, rotting stores, a small thing buried.</summary>
        MorelRing,
        /// <summary>White threads across the freezer's floor the day before her anger breaks it.</summary>
        MorelThreads,
        /// <summary>Someone walking through one of her rings hears her for a moment, soft and too close.</summary>
        MorelBreath,
        /// <summary>The stranger at the gate asks one small thing: a story at the fire, the cook's name, the graves, a coat.</summary>
        EnnuTest,
        /// <summary>A bowl set out at dusk is empty by morning, and the cook thanked by name in chalk on the table.</summary>
        EnnuBowl,
        /// <summary>While it stays, the stranger tells a piece of another god's story at the fire.</summary>
        EnnuTales,
        /// <summary>Visitors linger with the one the Guest found kindest and tell them the road's news.</summary>
        EnnuKindest,
        /// <summary>A machine switched off keeps running an hour, then stops on its own.</summary>
        PipWontStop,
        /// <summary>The comms console comes on in the night; by morning a half-written message to the stars is on its screen.</summary>
        PipStars,
        /// <summary>In a fight a turret holds its fire for a breath as a colonist crosses its line.</summary>
        PipTurret,
        /// <summary>The lights flicker slow and sad the day before Pip's short circuit.</summary>
        PipSulk,
        /// <summary>The falling star comes only to a colony that watches the sky, and the watcher saw it fall.</summary>
        CirrusStar,
        /// <summary>Whoever saw the wrong-way star dreams where something fell; the next day pods come down there.</summary>
        CirrusFall,
        /// <summary>The aurora on the coldest night, for those out of doors.</summary>
        CirrusAurora,
        /// <summary>Thunder and lightning over the far hills on a clear day, no rain, never on the colony.</summary>
        CirrusThunder,

        // ---- Round 4, batch 2 (Gods/OnMap/OwnHush.cs and beside it; the rules in OwnSevenMath.cs) ----

        /// <summary>A frosty morning: one word written in rime by the door (WARM, BREAD, WOOD, COUNT), pointing at something real.</summary>
        HushWord,
        /// <summary>In a cold snap, someone sits up the night by the bed of the old, a baby or the sick; kept, the cold breaks at dawn.</summary>
        HushVigil,
        /// <summary>On the longest night the white figure walks all the way round the colony's edge, leaving a ring of frost.</summary>
        HushEdge,
        /// <summary>A death in the lean months with food let rot: frost on the new grave and its white silence; it melts into a ring of mushrooms.</summary>
        HushGrave,
        /// <summary>After a bargain, the beasts keep away from the one who made it.</summary>
        UndertowShun,
        /// <summary>At night a darkness drifts toward someone at the edge of breaking, held off only by a lamp or someone sitting with them.</summary>
        UndertowDrift,
        /// <summary>Someone standing in a room of old ruins for the first time comes away with a hollow ear.</summary>
        UndertowEar,
        /// <summary>The day after an eclipse, his long noon in its hard form, and everyone outside shades their eyes.</summary>
        HeliosLookBack,
        /// <summary>His feast: the first fruit taken from the stores and eaten out in the noon sun by the fields.</summary>
        HeliosFruit,
        /// <summary>The morning after the longest night, those up walk out east and stand facing the sunrise.</summary>
        HeliosDawn,
        /// <summary>The morning after the moon returned a deed: they go and look, and a card says what was found by whose bed.</summary>
        SeleneMorning,
        /// <summary>At the full moon her light lies on still water, and whoever is up walks down and stands by it.</summary>
        SeleneWater,
        /// <summary>A watch kept out of doors under a moon at least half full: moonlight about them, sight and aim till dawn.</summary>
        SeleneWatch,
        /// <summary>A night with no moon: someone keeps the door, looking out, and the dark that drifts does not come.</summary>
        SeleneDarkFace,
        /// <summary>At his feast or in a dry spell, the colony stands round the well at dusk singing; answered, the rain comes.</summary>
        MurmurSong,
        /// <summary>After a wet run the water goes down and leaves things on the mud at its edge.</summary>
        MurmurGiveBack,
        /// <summary>The rain that breaks a dry spell brings frogs up out of the wet ground all over the colony.</summary>
        MurmurFrogs,
        /// <summary>Silver gone from a hoard leaves a trail of single coins from the store out to the edge.</summary>
        DucatTrail,
        /// <summary>At its feast, or by one devoted to it, coins pressed into a visitor's hand.</summary>
        DucatPurse,
        /// <summary>A golden beetle walks off a table to where a gold coin lies, and the one who saw it follows.</summary>
        DucatBeetle,
        /// <summary>Tamiu (key Mog): a cat comes to stay beside someone near death, and walks off once they come through.</summary>
        MogThreshold,
        /// <summary>Tamiu (key Mog): a cat cries by a colonist's body lying far out until someone finds it.</summary>
        MogLostDead,

        // ---- Revel, the Open Cup, the fifteenth (Gods/OnMap/OwnRevel.cs and RevelCup.cs; the rules in RevelMath.cs) ----

        /// <summary>A gathering at dusk or a late fire runs on past midnight: more joy, a short night, a slow morning.</summary>
        RevelLongNight,
        /// <summary>Someone high stops and has a vision, true or false, walks to where it showed them, and believes it.</summary>
        RevelVision,
        /// <summary>A craving gets an addict up in the night and sends them to the stores for their drug.</summary>
        RevelCraving,
        /// <summary>Someone working far out finds a small stash of drink or smoke that nobody left there.</summary>
        RevelStash,
        /// <summary>Someone on a drug binge is seen talking and laughing with an empty seat, as if somebody were egging them on.</summary>
        RevelBinge,
        /// <summary>Someone sits up the night with an addict through the worst of the craving, and by morning it has eased.</summary>
        RevelLetGo,
        /// <summary>A horned reveller walks in out of the dark to a party or a late fire, shares a drink, and is gone before dawn.</summary>
        RevelSatyr,
        /// <summary>The god takes one drink or one dose in the stores, and whoever takes it gets one of his effects (RevelCup).</summary>
        RevelCup,

        // ---- Round 6, the gods between the colony's people (Gods/OnMap/Between/; the rules in OwnBetweenMath.cs), added last ----

        /// <summary>Two who fought find two saplings come up side by side, and are brought to stand at them together.</summary>
        HollinBound,
        /// <summary>Brambles round the last stump of one who felled many trees, shown them by one who holds her.</summary>
        HollinStumps,
        /// <summary>A masterwork made: the forge throws heat and sparks; the maker proud, the next-best crafter resentful.</summary>
        SmoulderPraise,
        /// <summary>Under the mountain a few stones come down where someone stood, and the one beside them pulled them back.</summary>
        SmoulderNearMiss,
        /// <summary>At dusk an old one tells a child of the Old Horn at the edge, and the wild grazers come near.</summary>
        BellwetherTold,
        /// <summary>A hunter's beast turns and looks at them, and they let it go; the colony is of two minds about it.</summary>
        BellwetherSpared,
        /// <summary>Food left to rot in the stores: two argue whose it was, or dig it in together for her.</summary>
        MorelWasted,
        /// <summary>White threads round a sarcophagus a body was sealed in; her believers and the keeper's argue over it.</summary>
        MorelSealed,
        /// <summary>A bowl carried to someone new by the colony's kindest, who sits with them.</summary>
        EnnuWelcomed,
        /// <summary>Someone out far at night is waited up for at the door by the one who likes them best.</summary>
        EnnuWaitedUp,
        /// <summary>Two lay hands on a machine broken down a while, and it hums back.</summary>
        PipTwoHands,
        /// <summary>Someone talking to a machine is laughed at, and the machine hums and lights up for them.</summary>
        PipTalked,
        /// <summary>Two out under the night sky watch a star cross together.</summary>
        CirrusTwoWatchers,
        /// <summary>Two stop under the clouds and each sees a different god's shape in them.</summary>
        CirrusCloudShape,
        /// <summary>A warmer coat carried from the stores to one who is cold, and the frost melts round them.</summary>
        HushCoat,
        /// <summary>On a winter night someone who holds the Long White asks the loud ones for quiet.</summary>
        HushNoise,
        /// <summary>Someone with a deep grudge or in despair is seen whispering into the dark at the edge.</summary>
        UndertowWhisper,
        /// <summary>A light by the sleepers goes out in the night; two argue whose it was to keep.</summary>
        UndertowLampOut,
        /// <summary>One getting over an illness walked out into the noon sun and sat with an hour (C9).</summary>
        HeliosSun,
        /// <summary>Two at odds in the noon light, which lies gold on both alike.</summary>
        HeliosAlike,
        /// <summary>On a hot noon a friend calls someone working in the sun into the shade.</summary>
        HeliosShade,
        /// <summary>One who said a cruel word stands under the moon at night, and says sorry in the morning.</summary>
        SeleneSorry,
        /// <summary>Two tell the same dream at breakfast.</summary>
        SeleneSameDream,
        /// <summary>A cat sits on a grave, and the two who loved the dead come and sit with it.</summary>
        MogGraveCat,
        /// <summary>Two clever ones trade riddles at supper, and a cat walks at the winner's heel.</summary>
        MogRiddle,
        /// <summary>On a hot afternoon at the water's edge one splashes another, and the frogs set up croaking.</summary>
        MurmurSplash,
        /// <summary>A frog in a bedroom after rain: one would leave it be, the other wants it out.</summary>
        MurmurFrogIn,
        /// <summary>A gold coin found, passed hand to hand to those who need cheering, and at last to the stores.</summary>
        DucatPassed,
        /// <summary>A miser counts the silver at night, and it is found scattered in heaps by morning.</summary>
        DucatMiser,
        /// <summary>One cup set between two at odds at the late fire.</summary>
        RevelRivalsCup,
        /// <summary>Two drunk make a wager, and the loser scrubs the winner's floor in the morning.</summary>
        RevelWager,

        // ---- Round 7, more between the colony's people (docs/content-update-proposals-2.md, D1 to D15; Gods/OnMap/Between/BetweenFaith*.cs
        // and BetweenRound2Gods.cs; the rules in OwnBetweenFaithMath.cs), added last. Those named "Faith..." are of whichever god
        // their people hold (OwnHappeningsMath.OfAnyGod); the Guest's and the Hum's are their own. ----

        /// <summary>D1: a scoffer dares a believer's god to show itself by morning, and the two walk out together to look.</summary>
        FaithDare,
        /// <summary>D2: one who came through a near death leaves something at their god's place; the doctor says what they think.</summary>
        FaithCameThrough,
        /// <summary>D3: while two gods' quarrel shows in the weather, two believers of either side argue at supper, and someone sits them down.</summary>
        FaithSides,
        /// <summary>D4: a stranger stands at a new grave, says one true thing about the dead, and goes; something is on the grave by morning.</summary>
        EnnuBurying,
        /// <summary>D5: two children set up a little place for a god at the edge and leave part of a meal there.</summary>
        FaithLittleShrine,
        /// <summary>D7: one who turned to another god carries a thing of their old rite to the new god's place.</summary>
        FaithTurned,
        /// <summary>D8: a machine that served the colony long is lost, and its keeper and the Hum's believers stand round the wreck at dusk.</summary>
        PipWake,
        /// <summary>D9: someone takes what was left at a god's place in the night, and one who saw it tells or keeps quiet.</summary>
        FaithTakenOffering,
        /// <summary>D10: the keeper reads the newest of the colony's book of the gods aloud at the fire.</summary>
        FaithBookRead,
        /// <summary>D11: something during a wedding that the guests take for a sign, one a blessing and one a warning.</summary>
        FaithWeddingSign,
        /// <summary>D12: one of the colony who holds the god the raiders' people hold says a word over a fallen raider.</summary>
        FaithRaiderWord,
        /// <summary>D13: some days after a quarrel over their gods, one leaves something at the other's god's place.</summary>
        FaithGift,
        /// <summary>D14: one with a run of luck is told to their face they made a bargain with the dark.</summary>
        FaithBargain,
        /// <summary>D15: in a thunderstorm, lightning strikes a god's busy place or the tree beside it.</summary>
        FaithLightning,

        // ---- The content round 3, the gods on the land (docs/content-round-3-events-gods.md, G1 to G6; Gods/OnMap/OwnRound3.cs;
        // the rules in Happenings/Round3EventsMath.cs), added last. Each is its own god's, none between two people. ----

        /// <summary>G1: a newborn of the herd, born out in a frosty night, found warm at dawn in a wide ring of trodden snow.</summary>
        BellwetherNewborn,
        /// <summary>G2: at a hot clear summer noon a field nearly ripe is ripe all at once.</summary>
        HeliosRipen,
        /// <summary>G3: on a wet night a green light lies over wet or wooded ground, and by morning the soil there is rich.</summary>
        MorelFoxfire,
        /// <summary>G4: in the small hours sparks at a bench, and an unfinished piece there is nearly done by morning.</summary>
        PipFinished,
        /// <summary>G5: on a full-moon night the sea comes up the shore further than anyone has seen, and goes back at first light.</summary>
        SeleneTide,
        /// <summary>G6: on a foggy morning on high ground someone sees their own shadow huge on the mist with a ring of light round it.</summary>
        CirrusGlory,

        // ---- The content round 8, the gods' happenings (docs/content-round-8-gods-council.md; Gods/OnMap/OwnRound8.cs on the
        // land, Gods/OnMap/Between/BetweenRound8.cs between the colony's people; the rules in Round8GodsCouncilMath.cs), added
        // last. The first five are on the land, the last three between two of the colony's people. ----

        /// <summary>R8G-1: after a downpour on wet or warm land small fish lie flapping on the colony's open ground.</summary>
        MurmurFishRain,
        /// <summary>R8G-2: at night a cat sits on the colony's graves, and the wild beast prowling near them goes off the land.</summary>
        MogGraveWatch,
        /// <summary>R8G-3: someone caught out in the hard cold finds the snow banked up round them on the open side, and warms.</summary>
        HushWindbreak,
        /// <summary>R8G-4: at dawn in the growing season the poisoned ground round a living tree is clean again, grass coming up on it.</summary>
        HollinCleanGround,
        /// <summary>R8G-5: on a windy day in a dry land the sand blows off a pack beast long dead, its packs still on.</summary>
        DucatLostCaravan,
        /// <summary>R8G-6: one carried out of a fight carries the best meal in the stores to the one who carried them.</summary>
        DucatRepaid,
        /// <summary>R8G-7: in a hungry time someone brings a meal to one of the colony going hungry in the night, and sits while they eat.</summary>
        UndertowHunger,
        /// <summary>R8G-8: a cat catches the rat in the colony's stores; the one who feeds it and the one who wants it out come to look.</summary>
        MogMouser,

        // ---- The content round 9, the land and the world (docs/content-round-9-world.md; Gods/OnMap/OwnRound9.cs on the land,
        // Gods/OnMap/Between/BetweenRound9.cs between the colony's people; the rules in Happenings/Round9WorldMath.cs), added
        // last. The first three are on the land, the last three between two of the colony's people. ----

        /// <summary>R9W-G1: at sunrise the young trees the colony planted are found a season's growth taller.</summary>
        HeliosSaplings,
        /// <summary>R9W-G2: in a dry spell a spring rises at dawn on open ground past the colony, a few cells of clear water.</summary>
        MurmurSpring,
        /// <summary>R9W-G3: after a hard cold night a stray cat is found sitting on the colony's doorstep, and stays.</summary>
        MogStrayCat,
        /// <summary>R9W-G4: two of the colony beating out a fire at its edge, and a rain comes down out of a clear sky onto it.</summary>
        CirrusFireRain,
        /// <summary>R9W-G5: a newborn in the herd, and the two who look after the animals stand over it and give it a name.</summary>
        BellwetherNaming,
        /// <summary>R9W-G6: someone at the forge late at night, and another comes over and stays to watch the work.</summary>
        SmoulderForgeNight
    }

    /// <summary>The one word Hollin's dryads give, each pointing at something real on the land.</summary>
    public enum DryadWord
    {
        /// <summary>Trees marked to be cut.</summary>
        Spare,
        /// <summary>A frost coming while the fields are growing.</summary>
        Wait,
        /// <summary>A field left bare in the growing season.</summary>
        Plant,
        /// <summary>Blight in the fields.</summary>
        Burn
    }

    /// <summary>The Guest's small test: what it asks of the colony this time.</summary>
    public enum GuestTest
    {
        /// <summary>A story at the fire in the evening.</summary>
        Story,
        /// <summary>The name of whoever cooked the meal.</summary>
        Cook,
        /// <summary>To be shown the graves.</summary>
        Graves,
        /// <summary>A coat, in the cold.</summary>
        Coat
    }

    /// <summary>What Morel's ring is round: a body left lying, the rotting stores, or a small thing buried in open ground.</summary>
    public enum RingAt
    {
        Body,
        Stores,
        Buried
    }

    /// <summary>
    /// The rules of each god's own happenings (Gods/OnMap/OwnHappenings.cs and the gods' own files beside it), pure so
    /// Tools/Tests reads the same: when each may come, how strongly, and what comes of it. Every happening keeps the
    /// gods' pace (GodPaceMath): its own gap from the last, a chance that grows after it, never on a condition that is
    /// nearly always true, a little more often the nearer its god is drawn (GodNearMath.WorldFactor); the ones that answer
    /// something on the map (a rising, a sign, a fight, a death) come only with it.
    /// </summary>
    public static partial class OwnHappeningsMath
    {
        /// <summary>The gods with happenings of their own, by key: batch 1's seven, then batch 2's (Tamiu by her key, Mog), then Revel.</summary>
        public static readonly string[] Gods = { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Hush", "Undertow", "Helios", "Selene", "Murmur", "Ducat", "Mog", "Revel" };

        public static readonly OwnHappening[] All = (OwnHappening[])Enum.GetValues(typeof(OwnHappening));

        /// <summary>The key of the god a happening is of ("Hollin").</summary>
        public static string GodOf(OwnHappening h)
        {
            string n = h.ToString();
            foreach (var g in Gods)
                if (n.StartsWith(g, StringComparison.Ordinal))
                    return g;
            return null;
        }

        /// <summary>The happening's own name without its god ("Roots").</summary>
        public static string Name(OwnHappening h)
        {
            string g = GodOf(h);
            string n = h.ToString();
            return g == null ? n : n.Substring(g.Length);
        }

        /// <summary>A god's own happenings, in order.</summary>
        public static List<OwnHappening> Of(string god)
        {
            var list = new List<OwnHappening>();
            foreach (var h in All)
                if (GodOf(h) == god)
                    list.Add(h);
            return list;
        }

        // ================= The pace =================

        /// <summary>
        /// A happening's pace: never within <c>gap</c> days of its last; about every <c>mean</c> days once it is free and
        /// called for (0: it comes only with what answers it, at its own chance); its chance growing over <c>ramp</c> days.
        /// </summary>
        public static (float gap, float mean, float ramp) PaceOf(OwnHappening h)
        {
            switch (h)
            {
                case OwnHappening.HollinRoots: return (30f, 6f, 20f);
                case OwnHappening.HollinDryads: return (20f, 10f, 20f);
                case OwnHappening.HollinWalk: return (40f, 0f, 0f);
                case OwnHappening.HollinOldTree: return (50f, 0f, 0f);
                case OwnHappening.SmoulderBargain: return (45f, 20f, 30f);
                case OwnHappening.SmoulderName: return (20f, 0f, 0f);
                case OwnHappening.SmoulderHeat: return (0f, 0f, 0f);
                case OwnHappening.SmoulderStretch: return (15f, 0f, 0f);
                case OwnHappening.SmoulderBurn: return (30f, 20f, 30f);
                case OwnHappening.BellwetherRoad: return (0f, 0f, 0f);
                case OwnHappening.BellwetherHorn: return (2f, 0f, 0f);
                case OwnHappening.BellwetherHurt: return (45f, 40f, 40f);
                case OwnHappening.BellwetherLast: return (20f, 0f, 0f);
                case OwnHappening.MorelMourner: return (30f, 5f, 20f);
                case OwnHappening.MorelRing: return (14f, 8f, 20f);
                case OwnHappening.MorelThreads: return (0f, 0f, 0f);
                case OwnHappening.MorelBreath: return (8f, 0f, 0f);
                case OwnHappening.EnnuTest: return (0f, 0f, 0f);
                case OwnHappening.EnnuBowl: return (20f, 0f, 0f);
                case OwnHappening.EnnuTales: return (0f, 0f, 0f);
                case OwnHappening.EnnuKindest: return (3f, 0f, 0f);
                case OwnHappening.PipWontStop: return (12f, 0f, 20f);
                case OwnHappening.PipStars: return (25f, 12f, 30f);
                case OwnHappening.PipTurret: return (6f, 0f, 0f);
                case OwnHappening.PipSulk: return (0f, 0f, 0f);
                case OwnHappening.CirrusStar: return (0f, 0f, 0f);
                case OwnHappening.CirrusFall: return (20f, 0f, 0f);
                case OwnHappening.CirrusAurora: return (30f, 0f, 0f);
                case OwnHappening.CirrusThunder: return (25f, 30f, 30f);
                // Batch 2: the ones that follow something (a bargain, an eclipse, his feast, the moon's return, silver gone)
                // have no chance of their own; the rare ones far apart (the walk and the sun's return once a winter).
                case OwnHappening.HushWord: return (12f, 14f, 20f);
                case OwnHappening.HushVigil: return (15f, 2f, 6f);
                case OwnHappening.HushEdge: return (40f, 3f, 10f);
                case OwnHappening.HushGrave: return (20f, 1.5f, 4f);
                case OwnHappening.UndertowShun: return (0f, 0f, 0f);
                case OwnHappening.UndertowDrift: return (10f, 3f, 8f);
                case OwnHappening.UndertowEar: return (12f, 0f, 0f);
                case OwnHappening.HeliosLookBack: return (0f, 0f, 0f);
                case OwnHappening.HeliosFruit: return (0f, 0f, 0f);
                case OwnHappening.HeliosDawn: return (40f, 1.5f, 4f);
                case OwnHappening.SeleneMorning: return (0f, 0f, 0f);
                case OwnHappening.SeleneWater: return (14f, 2f, 15f);
                case OwnHappening.SeleneWatch: return (6f, 4f, 8f);
                case OwnHappening.SeleneDarkFace: return (14f, 2f, 15f);
                case OwnHappening.MurmurSong: return (12f, 2f, 6f);
                case OwnHappening.MurmurGiveBack: return (20f, 4f, 10f);
                case OwnHappening.MurmurFrogs: return (25f, 1.5f, 10f);
                case OwnHappening.DucatTrail: return (0f, 0f, 0f);
                case OwnHappening.DucatPurse: return (15f, 5f, 10f);
                case OwnHappening.DucatBeetle: return (15f, 12f, 15f);
                case OwnHappening.MogThreshold: return (6f, 0.5f, 3f);
                case OwnHappening.MogLostDead: return (5f, 1f, 3f);
                // Revel's: the binge follows the game's own and has no chance of its own; the satyr far apart.
                case OwnHappening.RevelLongNight: return (8f, 3f, 10f);
                case OwnHappening.RevelVision: return (10f, 4f, 12f);
                case OwnHappening.RevelCraving: return (6f, 3f, 8f);
                case OwnHappening.RevelStash: return (25f, 15f, 20f);
                case OwnHappening.RevelBinge: return (0f, 0f, 0f);
                case OwnHappening.RevelLetGo: return (12f, 3f, 10f);
                case OwnHappening.RevelSatyr: return (30f, 15f, 30f);
                case OwnHappening.RevelCup: return (12f, 10f, 15f);
                // Round 6, the gods between the colony's people (OwnBetweenMath.cs); the content round 3's on the land (Round3EventsMath.cs);
                // the content round 8's (Round8GodsCouncilMath.cs).
                default: return IsRound9(h) ? Round9PaceOf(h) : IsRound8(h) ? Round8PaceOf(h) : IsLand3(h) ? Land3PaceOf(h) : BetweenPaceOf(h);
            }
        }

        /// <summary>Its gap from the last is past.</summary>
        public static bool Free(OwnHappening h, float daysSince) => !float.IsNaN(daysSince) && daysSince >= PaceOf(h).gap;

        /// <summary>
        /// A day's chance of a drawn happening (one with a <c>mean</c>): none within its gap or without a reason, its share
        /// growing after the gap (GodPaceMath.DayChance), more for a strong reason, a little more the nearer its god is.
        /// </summary>
        public static float DayChance(OwnHappening h, float daysSince, GodPaceMath.Trigger why, float near)
        {
            var p = PaceOf(h);
            float w = GodPaceMath.Weight(why);
            if (p.mean <= 0f || w <= 0f) return 0f;
            return Clamp01(GodPaceMath.DayChance(daysSince, p.gap, p.mean, p.ramp) * w * GodNearMath.WorldFactor(near));
        }

        /// <summary>The same shared out over <paramref name="checks"/> looks in a day (24 for the hour).</summary>
        public static float CheckChance(OwnHappening h, float daysSince, GodPaceMath.Trigger why, float near, float checks) =>
            GodPaceMath.PerCheck(DayChance(h, daysSince, why, near), checks);

        // ================= Hollin =================

        /// <summary>Trees felled in a season from which the roots remember, and a strong reason from this many with hardly any planted.</summary>
        public const int RootsFelledFrom = 15, RootsStrongFrom = 40;

        /// <summary>The roots remember a season of felling with little planted: none below the line or with a third planted back.</summary>
        public static GodPaceMath.Trigger RootsTrigger(int felled, int planted)
        {
            if (felled < RootsFelledFrom || planted * 3 >= felled) return GodPaceMath.Trigger.None;
            return felled >= RootsStrongFrom && planted * 6 < felled ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;
        }

        /// <summary>How many mornings a tile breaks (one a morning), and how far from the cleared ground a room may be (cells).</summary>
        public const int RootsMornings = 3;
        public const float RootsReach = 40f;

        /// <summary>Trees marked for cutting that make "spare" a word.</summary>
        public const int SpareFrom = 3;

        /// <summary>
        /// The words the dryads may give now, each only for something real on the land: trees marked to be cut, a frost coming
        /// while fields grow, a field left bare in the growing season, blight in the fields.
        /// </summary>
        public static List<DryadWord> Words(int treesMarked, bool frostAhead, bool fieldsGrowing, bool bareField, int blighted)
        {
            var list = new List<DryadWord>();
            if (treesMarked >= SpareFrom) list.Add(DryadWord.Spare);
            if (frostAhead && fieldsGrowing) list.Add(DryadWord.Wait);
            if (bareField) list.Add(DryadWord.Plant);
            if (blighted > 0) list.Add(DryadWord.Burn);
            return list;
        }

        /// <summary>The dryads speak only with something to point at, more readily beside an anima tree.</summary>
        public static GodPaceMath.Trigger DryadsTrigger(int words, int dryads, bool anima) =>
            words <= 0 || dryads <= 0 ? GodPaceMath.Trigger.None : anima ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;

        /// <summary>A frost ahead: the next season's mean below this (degrees) while it is above it now.</summary>
        public const float FrostBelow = 2f;

        public static bool FrostAhead(float nowTemp, float nextSeasonMean) => !float.IsNaN(nowTemp) && !float.IsNaN(nextSeasonMean) && nextSeasonMean < FrostBelow && nowTemp > FrostBelow;

        /// <summary>Her rising walks on: half her risings in the growing season, more the nearer she is drawn; never out of it.</summary>
        public static float WalkChance(bool growing, float near) => growing ? Clamp01(0.45f + 0.35f * GodNearMath.Strength(near)) : 0f;

        /// <summary>She rises this many more times along her line, each this far from the last (cells), an hour apart.</summary>
        public const int WalkSteps = 2;
        public const float WalkSpacingMin = 18f, WalkSpacingMax = 28f;

        /// <summary>Of the cells along her line, about this share spring up green.</summary>
        public const float WalkGreen = 0.7f;

        /// <summary>The oldest tree is looked at again after this many days, a year of felling round it being this many trees, and its ring this many healroot.</summary>
        public const float OldTreeDays = 50f;
        public const int OldTreeFelledFrom = 20, HealrootRing = 6;

        /// <summary>The old tree spared: still standing in spring after a long while of felling round it.</summary>
        public static bool OldTreeSpared(float daysNoted, int felledSince, bool standing, bool spring) =>
            standing && spring && daysNoted >= OldTreeDays && felledSince >= OldTreeFelledFrom;

        // ================= Smoulder =================

        /// <summary>Silver the colony must hold before the voice offers a bargain.</summary>
        public const int BargainMinHeld = 600;

        /// <summary>What the voice asks for: about a seventh of the silver held, in tens, from 150 to 400; none below the line.</summary>
        public static int BargainSilver(int held)
        {
            if (held < BargainMinHeld) return 0;
            float want = Math.Max(150f, Math.Min(400f, held * 0.15f));
            return (int)Math.Round(want / 10f) * 10;
        }

        /// <summary>A bargain is offered only to a colony holding silver with someone mining or sleeping under the mountain, the deep stirring makes it likelier.</summary>
        public static GodPaceMath.Trigger BargainTrigger(int held, bool underRock, float deepStir) =>
            held < BargainMinHeld || !underRock ? GodPaceMath.Trigger.None : deepStir >= 0.3f ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;

        /// <summary>Kept to the letter: at least what was promised went down.</summary>
        public static bool Kept(int thrown, int promised) => promised > 0 && thrown >= promised;

        /// <summary>A kept bargain's gold comes back worth this much of what was thrown.</summary>
        public const float GoldReturn = 1.6f;

        /// <summary>The most cells a vein comes up in.</summary>
        public const int MaxVein = 8;

        /// <summary>Gold cells for what was thrown (each worth <paramref name="perCell"/> in silver): about GoldReturn times it, one at least.</summary>
        public static int GoldCells(int thrown, float perCell) =>
            thrown <= 0 || float.IsNaN(perCell) || perCell <= 0f ? 0 : Math.Max(1, Math.Min(MaxVein, (int)Math.Round(thrown * GoldReturn / perCell)));

        /// <summary>A bent bargain's vein: steel with a skin of gold, worth about what was thrown and no more.</summary>
        public static int SteelCells(int thrown, float perCell) =>
            thrown <= 0 || float.IsNaN(perCell) || perCell <= 0f ? 0 : Math.Max(1, Math.Min(MaxVein, (int)Math.Round(thrown / perCell)));

        /// <summary>The vein shows this many days after the silver went down.</summary>
        public const float VeinDaysMin = 2f, VeinDaysMax = 4f;

        /// <summary>The god's favour (hidden) for a bargain kept, bent, or refused.</summary>
        public const float KeptFavour = 3f, BentFavour = -3f, RefusedFavour = -0.5f;

        /// <summary>
        /// The chance a finished sculpture is named for Aurelian the Ninth: none unless the artist holds him or the colony has
        /// heard of him, more for one who holds him, more for good work, a little more the nearer he is drawn.
        /// </summary>
        public static float NameChance(bool artistHolds, bool known, bool good, float near)
        {
            if (!artistHolds && !known) return 0f;
            return Clamp01((artistHolds ? 0.3f : 0.1f) * (good ? 1.5f : 1f) * GodNearMath.WorldFactor(near));
        }

        /// <summary>The seam of silver the praise brings: this many cells, the next day.</summary>
        public const int NameSeamCells = 3;

        /// <summary>The heat from below comes on the turn before stone may first fall (one warning short of it).</summary>
        public static bool HeatFirst(int warnings, int stoneFrom) => stoneFrom > 1 && warnings == stoneFrom - 1;

        /// <summary>How long the deep floor stays hot, and how much heat it gives each half hour.</summary>
        public const int HeatHours = 4;
        public const float HeatPush = 18f;

        /// <summary>A miner, for the stretching dream: Mining at this level, or a passion for it.</summary>
        public const int MinerFrom = 6;

        /// <summary>Silver hoarded (held) and how long unpaid before the warm dream burns.</summary>
        public const int HoardFrom = 2000;
        public const float UnpaidDays = 60f;

        /// <summary>A burn for a bargain bent (strong), else for a hoard long unpaid; nothing otherwise.</summary>
        public static GodPaceMath.Trigger BurnTrigger(int silver, float daysSincePaid, bool bent) =>
            bent ? GodPaceMath.Trigger.Strong : silver >= HoardFrom && daysSincePaid >= UnpaidDays ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;

        /// <summary>The base chance (before the harm setting and its shared budget) the dream leaves a burn, and how deep.</summary>
        public const float BurnChance = 0.6f, BurnLow = 1.5f, BurnHigh = 4f;

        // ================= Bellwether =================

        /// <summary>Dusk, when he stops at the colony's edge, and dawn, when he takes his road (hours).</summary>
        public const int DuskFrom = 17, DuskTo = 21, DawnFrom = 5, DawnTo = 9;

        /// <summary>His last evening: he stops at the edge only when his stay ends within this many hours.</summary>
        public const float LastEveningHours = 30f;

        /// <summary>The longest he waits at a fence (hours) before he turns back; those this near who see him wait are ashamed.</summary>
        public const float WaitHoursMost = 10f, ShameRange = 25f;

        /// <summary>Where his road is: the line from where he stands, through the colony's middle, to the far edge.</summary>
        public const float RoadStep = 1.5f;

        /// <summary>A child who touched the horn speaks this near to the weather's turn (hours), each this many days apart at most, this often.</summary>
        public const float HornWithinHours = 1.2f, HornGapDays = 6f, HornChance = 0.6f;

        /// <summary>The children who touched the horn the colony remembers at most.</summary>
        public const int HornKept = 8;

        /// <summary>A horn child says so: the weather turns wet within the hour, their own gap past, at its chance.</summary>
        public static bool HornSpeaks(float hoursLeft, bool wet, float daysSince, float roll) =>
            wet && hoursLeft > 0f && hoursLeft <= HornWithinHours && daysSince >= HornGapDays && !float.IsNaN(roll) && roll < HornChance;

        /// <summary>A wounded thrumbo comes only where thrumbos can live and none was killed lately; strongly after he was let pass in peace.</summary>
        public static GodPaceMath.Trigger HurtTrigger(bool canLive, float daysSinceKinKilled, float daysSincePeace)
        {
            if (!canLive || daysSinceKinKilled < KinKilledDays) return GodPaceMath.Trigger.None;
            return daysSincePeace < PeaceDays ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;
        }

        public const float KinKilledDays = 60f, PeaceDays = 60f;

        /// <summary>How long it lies at the edge waiting (hours), and how long the one sent has to reach it.</summary>
        public const float HurtLieHours = 20f, TendWalkHours = 4f;

        /// <summary>The dream after thrumbos pass, its chance.</summary>
        public const float LastChance = 0.7f;

        // ================= Morel =================

        /// <summary>The mourner comes in the days after a death of the colony's, and is likelier after two.</summary>
        public const float MournerAfterDays = 12f;

        public static GodPaceMath.Trigger MournerTrigger(int deathsLately, int graves) =>
            deathsLately <= 0 || graves <= 0 ? GodPaceMath.Trigger.None : deathsLately >= 2 ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;

        /// <summary>Her ring answers something real: a body left lying (strong), the stores rotting, else only when she is drawn near.</summary>
        public static GodPaceMath.Trigger RingTrigger(bool unburied, bool rotting, float near) =>
            unburied ? GodPaceMath.Trigger.Strong : rotting || near >= RingNear ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;

        public const float RingNear = 0.4f;

        /// <summary>What the ring is round, the body first.</summary>
        public static RingAt RingPlace(bool unburied, bool rotting) => unburied ? RingAt.Body : rotting ? RingAt.Stores : RingAt.Buried;

        /// <summary>A body lying this long (days) unburied is one she rings.</summary>
        public const float UnburiedDays = 1f;

        /// <summary>The warning comes this many hours before her anger.</summary>
        public const float LeadHoursMin = 18f, LeadHoursMax = 30f;

        /// <summary>Someone in a ring hears her at this chance, once in this many days each; a ring is remembered this long.</summary>
        public const float BreathChance = 0.35f, BreathPawnDays = 60f, RingDays = 6f;

        /// <summary>
        /// What a god left, found (OwnHappenings.Found): the nearest of the colony is sent to look only from this many cells away
        /// at most (a short walk; the player, 17 November 2026, whose colonist walked across the map for it); farther, the
        /// first to come within sight of it says it, within <see cref="LookWaitDays"/>. One sent has <see cref="LookWalkHours"/>
        /// to get there.
        /// </summary>
        public const float LookWalkCells = 40f, LookWalkHours = 2f, LookWaitDays = 1f;

        /// <summary>The nearest of the colony, <paramref name="cells"/> away, is sent to look.</summary>
        public static bool SendToLook(float cells) => cells >= 0f && cells <= LookWalkCells;

        // ================= Ennu =================

        /// <summary>The tests the Guest may ask now: the cold's coat only in the cold, a fire's story only with a fire, the graves only with graves, the cook's name only with a cook.</summary>
        public static List<GuestTest> Tests(bool cold, bool fire, bool graves, bool cook)
        {
            var list = new List<GuestTest>();
            if (fire) list.Add(GuestTest.Story);
            if (cook) list.Add(GuestTest.Cook);
            if (graves) list.Add(GuestTest.Graves);
            if (cold) list.Add(GuestTest.Coat);
            return list;
        }

        /// <summary>The cold that asks for a coat (degrees out of doors).</summary>
        public const float CoatBelow = 0f;

        /// <summary>How the test counts toward the colony's welcome (the stay's tally), and how long the colony has to answer it (hours).</summary>
        public const int TestCredit = 3;
        public const float TestHours = 12f;

        /// <summary>The bowl: on the Open Door night (strong), or in the days after a kind welcome; never otherwise.</summary>
        public static GodPaceMath.Trigger BowlTrigger(bool openDoorNight, float daysSinceKindWelcome) =>
            openDoorNight ? GodPaceMath.Trigger.Strong : daysSinceKindWelcome <= KindWelcomeDays ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;

        public const float KindWelcomeDays = 10f;

        /// <summary>A night's chance of the bowl: every Open Door night, a quarter of the nights after a kind welcome.</summary>
        public static float BowlChance(GodPaceMath.Trigger why) => why == GodPaceMath.Trigger.Strong ? 1f : why == GodPaceMath.Trigger.Ordinary ? 0.25f : 0f;

        /// <summary>The evening's hours for the bowl, the tales and the fire.</summary>
        public const int EveningFrom = 18, EveningTo = 22;

        /// <summary>The tales a stay at most, and an evening's chance of one.</summary>
        public const int TalesAStay = 2;
        public const float TalesChance = 0.5f;

        /// <summary>How long visitors linger with the Guest's kindest after it went (days), and an hour's chance of it while visitors are here.</summary>
        public const float KindestDays = 15f, KindestChance = 0.35f;

        // ================= Pip =================

        /// <summary>A switch-off's chance to be refused: none unless Pip is known or held, a quarter of its share as felt, half near.</summary>
        public static float FlickChance(float daysSince, bool known, float near)
        {
            if (!known) return 0f;
            var p = PaceOf(OwnHappening.PipWontStop);
            return GodPaceMath.Ramp(daysSince, p.gap, p.ramp) * (0.25f + 0.25f * GodNearMath.Strength(near));
        }

        /// <summary>How long the machine runs on after it was switched off (ticks: an hour).</summary>
        public const int WontStopTicks = 2500;

        /// <summary>The console calls only for a reason: an old terminal on the land to answer it (strong), the console used lately, or Pip drawn near.</summary>
        public static GodPaceMath.Trigger StarsTrigger(bool console, float daysSinceUsed, bool terminal, float near)
        {
            if (!console) return GodPaceMath.Trigger.None;
            if (terminal) return GodPaceMath.Trigger.Strong;
            return daysSinceUsed <= ConsoleUsedDays || near >= StarsNear ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;
        }

        public const float ConsoleUsedDays = 3f, StarsNear = 0.3f;

        /// <summary>The small hours the console comes on in, and the morning the message is read.</summary>
        public const int NightFrom = 1, NightTo = 4, MorningFrom = 6, MorningTo = 11;

        /// <summary>
        /// Someone stands across a turret's line: within <see cref="LineWidth"/> cells of the line from the turret (t) to its
        /// target (g), between them (past a tenth of the way, short of nine tenths).
        /// </summary>
        public static bool CrossesLine(float tx, float tz, float gx, float gz, float px, float pz)
        {
            float dx = gx - tx, dz = gz - tz;
            float len2 = dx * dx + dz * dz;
            if (len2 < 1f) return false;
            float t = ((px - tx) * dx + (pz - tz) * dz) / len2;
            if (t <= 0.1f || t >= 0.9f) return false;
            float cx = tx + t * dx - px, cz = tz + t * dz - pz;
            return cx * cx + cz * cz <= LineWidth * LineWidth;
        }

        public const float LineWidth = 1.1f;

        /// <summary>A crossing's chance to be held for, and the breath it holds (ticks).</summary>
        public const float TurretChance = 0.5f;
        public const int HoldTicks = 90;

        // ================= Cirrus =================

        /// <summary>A colony watches the sky: looked up (a telescope, skygazing) at least this often in the last days, or kept its festival lately.</summary>
        public const float WatchDays = 10f, FestivalDays = 15f;
        public const int WatchesFrom = 2;

        public static bool Watches(int watches, float daysSinceFestival) => watches >= WatchesFrom || daysSinceFestival <= FestivalDays;

        /// <summary>The wrong-way star's dream, its chance; the pods come the next day between these hours.</summary>
        public const float FallChance = 0.6f;
        public const int PodFrom = 10, PodTo = 16;

        /// <summary>The coldest night: colder than any in the days kept (at least ten of them), and below this.</summary>
        public const float AuroraBelow = -5f;
        public const int ColdDaysKept = 10;

        public static bool Coldest(float tonight, float coldestBefore, int daysKept) =>
            !float.IsNaN(tonight) && daysKept >= ColdDaysKept && tonight <= AuroraBelow && tonight < coldestBefore;

        /// <summary>The aurora's chance on the coldest night with someone out of doors, and how long it lasts (hours).</summary>
        public const float AuroraChance = 0.4f;
        public const int AuroraHours = 5;

        /// <summary>Dry thunder only after a long clear spell with nothing of the sky's lately.</summary>
        public static GodPaceMath.Trigger ThunderTrigger(int dryDays, float daysSinceSky) =>
            dryDays >= ThunderDryDays && daysSinceSky >= ThunderQuietDays ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;

        public const int ThunderDryDays = 6;
        public const float ThunderQuietDays = 20f;

        /// <summary>The far thunder's flashes and how long it rolls (ticks).</summary>
        public const int ThunderFlashes = 6, ThunderTicks = 5000;

        private static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));
    }
}
