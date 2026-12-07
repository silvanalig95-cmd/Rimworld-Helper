using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Why a time comes, read from the save (the player, 7 December 2026: "it should also have a reason why they occur"):
    /// the signals a variant's cause reads (TimesStoryMath.Signals) from the land and the season at the seat and the
    /// weather's own record there, the game's own record of when each event last came there, the animals on the colony's
    /// land, what the peoples did to the colony and it to them (FactionMemory), the region's world events and towns, and
    /// the times before; and the name the cause gives (the people, the trader's people, the town, the great beast). Read
    /// once, as a time begins; read only.
    /// </summary>
    public static class TimesCauses
    {
        private static int Now => Find.TickManager.TicksGame;

        /// <summary>The signals that hold now, for the time about to begin (its people, if it has one).</summary>
        public static HashSet<string> Signals(TimesTracker t, Map home, Faction people)
        {
            var s = new HashSet<string>();
            try
            {
                Land(s, home);
                Came(s, home);
                Beasts(s, home);
                Peoples(s, home, people);
                World(s);
                Before(s, t);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: reading a cause", e);
            }
            return s;
        }

        private static void Land(HashSet<string> s, Map home)
        {
            if (home == null) return;
            float temp = home.mapTemperature.SeasonalTemp;
            if (temp <= 0f || home.mapTemperature.OutdoorTemp <= -8f) s.Add("cold");
            if (temp <= 10f) s.Add("cool");
            if (temp >= 28f || home.mapTemperature.OutdoorTemp >= 38f) s.Add("hot");
            float rain = home.TileInfo?.rainfall ?? 600f;
            if (rain < 500f) s.Add("dryLand");
            if (rain > 1500f) s.Add("wetLand");
            // The weather's own record (WeatherBook): three days of frost in the last seven, five wet days in seven, twelve
            // days with nothing falling. None before the record has seen that many days.
            var book = WeatherBook.Of(home);
            if (book == null) return;
            if (book.Fits(Frosts)) s.Add("frosts");
            if (book.Fits(LongRain)) s.Add("longRain");
            if (book.Fits(DryWeeks)) s.Add("dryWeeks");
        }

        private static readonly List<string> Frosts = new List<string> { "frost:3/7" }, LongRain = new List<string> { "rain:5/7" }, DryWeeks = new List<string> { "dry:12" };

        /// <summary>The season at the seat now and the one about to begin (TimesStoryMath.SeasonAheadDays), as a cause's condition names them.</summary>
        public static HashSet<string> Seasons(Map home)
        {
            var s = new HashSet<string>();
            if (home == null) return s;
            try
            {
                string now = SeasonWord(GenLocalDate.Season(home));
                if (now != null) s.Add(now);
                long ahead = Find.TickManager.TicksAbs + (long)TimesStoryMath.SeasonAheadDays * GenDate.TicksPerDay;
                string soon = SeasonWord(GenDate.Season(ahead, Find.WorldGrid.LongLatOf(home.Tile)));
                if (soon != null) s.Add(soon);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: reading the season", e);
            }
            return s;
        }

        /// <summary>The game's season as TimesMath.Seasons words it (a season that never turns as summer or winter).</summary>
        private static string SeasonWord(Season season)
        {
            switch (season)
            {
                case Season.Spring: return "spring";
                case Season.Summer:
                case Season.PermanentSummer: return "summer";
                case Season.Fall: return "autumn";
                case Season.Winter:
                case Season.PermanentWinter: return "winter";
                default: return null;
            }
        }

        /// <summary>What came at the seat lately, by the game's own record (each with the days it counts).</summary>
        private static void Came(HashSet<string> s, Map home)
        {
            if (home?.StoryState?.lastFireTicks == null) return;
            Mark(s, home, "blight", 30, "CropBlight", "Council_Evt_Pests");
            Mark(s, home, "fire", 30, "Wildfire", "Council_Evt_FarFire", "Rimfolk_Evt_CanopyFire", "Rimfolk_Evt_Smoulder", "VEE_Scorch");
            Mark(s, home, "flood", 30, "SeasonalFlooding", "VEE_TidalFloodingIncident", "Council_Evt_HighWater", "Council_Evt_LongRains");
            Mark(s, home, "herdsMoving", 20, "HerdMigration", "ThrumboPasses", "Rimfolk_Evt_HerdCrossing", "Rimfolk_Evt_DroveCrossing", "VEE_MigratoryHerds");
            Mark(s, home, "skyLights", 30, "Aurora", "Eclipse", "SolarFlare", "Council_Evt_Eclipse", "VEE_Aurora", "AA_Eclipse");
            Mark(s, home, "mechs", 40, "MechCluster", "PsychicEmanatorShipPartCrash", "DefoliatorShipPartCrash", "Rimfolk_Evt_FeralMech", "GiveQuest_MechanoidSignal");
            Mark(s, home, "ruins", 40, "Council_Story_Door", "Rimfolk_Evt_DigCreak", "Rimfolk_Storyline_VaultCells", "Rimfolk_Evt_SealBroken");
            Mark(s, home, "dreams", 40, "Rimfolk_Storyline_DreamPlace", "Council_Evt_FortuneTeller", "Council_Story_Prophet");
            Mark(s, home, "landSigns", 40, "AnimaTreeSpawn", "GauranlenPodSpawn", "HarbingerTreeSpawn", "MonolithMigration", "Council_Evt_OmenBeast");
            Mark(s, home, "madAnimal", 20, "AnimalInsanitySingle", "Council_Evt_StrayBeast");
            Mark(s, home, "herdSick", 30, "Disease_AnimalFlu", "Disease_AnimalPlague", "Council_Evt_SickHerd");
            Mark(s, home, "greatBeast", 20, "ThrumboPasses", "Council_Evt_GreatBeast", "AA_BehemothPasses", "DragonsPasses");
            Mark(s, home, "caravan", 12, "TraderCaravanArrival", "VTE_CaravanArriveForItems", "CaravanMeeting");
            Mark(s, home, "comet", 30, "Council_Evt_Comet", "VGE_Comet");
            Mark(s, home, "wreck", 30, "ShipChunkDrop", "ShuttleCrashed", "VEE_ShuttleCrash", "Council_Evt_LostCargo", "Council_Evt_CrashedDrone");
            Mark(s, home, "refugees", 20, "RefugeePodCrash", "Council_Evt_WoundedStranger", "VEE_WhiteoutRefugees");
            Mark(s, home, "raidedUs", 15, "RaidEnemy");
            if (!CameWithin(home, 40, "TraderCaravanArrival", "OrbitalTraderArrival")) s.Add("noTrade");
        }

        private static void Mark(HashSet<string> s, Map map, string signal, int days, params string[] defNames)
        {
            if (CameWithin(map, days, defNames)) s.Add(signal);
        }

        /// <summary>One of these events came at the map within the days.</summary>
        public static bool CameWithin(Map map, int days, params string[] defNames)
        {
            var last = map?.StoryState?.lastFireTicks;
            if (last == null) return false;
            int since = Now - days * GenDate.TicksPerDay;
            foreach (var n in defNames)
            {
                var def = DefDatabase<IncidentDef>.GetNamedSilentFail(n);
                if (def != null && last.TryGetValue(def, out int at) && at >= since) return true;
            }
            return false;
        }

        /// <summary>A maddened or sick animal on the colony's land now, a great wild beast there now.</summary>
        private static void Beasts(HashSet<string> s, Map home)
        {
            if (home?.mapPawns == null) return;
            foreach (var p in home.mapPawns.AllPawnsSpawned)
            {
                if (p == null || p.Dead || p.RaceProps == null || !p.RaceProps.Animal || p.Faction != null) continue;
                if (p.MentalStateDef != null && p.MentalStateDef.IsAggro) s.Add("madAnimal");
                if (p.RaceProps.baseBodySize >= 3.5f) s.Add("greatBeast");
            }
        }

        /// <summary>What the time's people did to the colony and it to them lately, how near they are, who leads them.</summary>
        private static void Peoples(HashSet<string> s, Map home, Faction people)
        {
            var mem = FactionMemory.Instance;
            int since = Now - 30 * GenDate.TicksPerDay;
            if (mem?.deeds != null && people != null)
                foreach (var d in mem.deeds)
                {
                    if (d == null || d.faction != people || d.tick < since) continue;
                    if (d.kind == "fell" || d.kind == "slain" || d.kind == "killed") s.Add("theirDead");
                    if (d.kind == "raided" || d.kind == "killedOurs") s.Add("raidedUs");
                }
            if (people != null && home != null)
            {
                var town = NearestTown(people, home, out float tiles);
                if (town != null && tiles <= 12f) s.Add("near");
            }
        }

        /// <summary>The region's world events near the colony, and its towns rising or falling.</summary>
        private static void World(HashSet<string> s)
        {
            var ws = WorldSituations.Instance;
            if (ws != null)
                foreach (var x in ws.Running)
                {
                    switch (x.def?.kind)
                    {
                        case "son": case "head": case "claims": s.Add("newLeader"); break;
                        case "war": case "townraid": case "levy": case "sellswords": s.Add("warAbroad"); break;
                        case "hunger": case "scarcity": case "drought": case "winterkill": s.Add("hunger"); break;
                        case "sickness": case "dancing": case "healer": s.Add("sickRoads"); break;
                        case "wells": case "lowwater": s.Add("wells"); break;
                        case "exile": case "trek": s.Add("refugees"); break;
                        case "comet": case "stars": s.Add("comet"); break;
                        case "wreck": case "orbit": s.Add("wreck"); break;
                        case "ruins": case "dead": case "burial": s.Add("ruins"); break;
                        case "embargo": case "coin": s.Add("noTrade"); break;
                        case "peace": case "moot": case "court": s.Add("envoys"); break;
                        case "fire": s.Add("fire"); break;
                        case "water": s.Add("flood"); break;
                        case "herds": case "drove": s.Add("herdsMoving"); break;
                        case "beast": s.Add("greatBeast"); break;
                    }
                }
            int n = 0, low = 0, high = 0;
            foreach (int id in RegionTowns.InDetail())
            {
                var f = RegionFortunes.Of(id);
                if (f == null) continue;
                n++;
                if (f.Value <= Fortune.Poor) low++;
                if (f.Value >= Fortune.Thriving) high++;
            }
            if (n >= 3 && low / (float)n >= 0.3f) s.Add("townsFalling");
            if (n >= 3 && high / (float)n >= 0.3f) s.Add("townsRising");
        }

        /// <summary>The times before: a war just ended, a hard time that ended well, a long run of hard ones.</summary>
        private static void Before(HashSet<string> s, TimesTracker t)
        {
            if (t == null) return;
            if (t.lastKey == TimesMath.War) s.Add("afterWar");
            if (TimesStoryMath.Hard(t.lastKey) && TimesStoryMath.GoodEnding(t.lastOutcome)) s.Add("afterHard");
            if (t.badRun >= TimesStoryMath.MendingRun) s.Add("badRun");
        }

        // ================= What the cause names =================

        /// <summary>
        /// The name a cause gives, for its words ({CAUSE}): the people, the people who traded with the colony lately, the town
        /// a sickness or a war is in, the great beast's kind, the town rising or falling. May set the time's people where it
        /// had none (the trader's people a sickness came with). Null for none (the words then say it plainly).
        /// </summary>
        public static string Name(string kind, Map home, ref Faction people)
        {
            if (kind.NullOrEmpty()) return null;
            try
            {
                switch (kind)
                {
                    case "people":
                        return people?.Name;
                    case "trader":
                        var trader = LastTrader();
                        if (people == null && trader != null) people = trader;
                        return trader?.Name;
                    case "sickTown":
                        var sick = WorldSituations.Instance?.Running.FirstOrDefault(x => x.def?.kind == "sickness" || x.def?.kind == "dancing")?.ctx?.faction ?? people ?? LastTrader();
                        if (people == null && sick != null) people = sick;
                        return sick != null ? NearestTown(sick, home, out _)?.LabelCap ?? sick.Name : null;
                    case "neighbourTown":
                        var near = NearestTown(null, home, out _);
                        return near?.LabelCap;
                    case "greatBeast":
                        return GreatBeast(home)?.label;
                    case "risingTown":
                    case "fallingTown":
                        var town = Fortuned(kind == "risingTown", out var whose);
                        if (people == null && whose != null) people = whose;
                        return town?.LabelCap;
                    default:
                        return null;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: naming a cause", e);
                return null;
            }
        }

        /// <summary>The people who traded with the colony last (FactionMemory's "traded"), else none.</summary>
        private static Faction LastTrader()
        {
            var mem = FactionMemory.Instance;
            if (mem?.deeds == null) return null;
            FactionDeed best = null;
            foreach (var d in mem.deeds)
                if (d?.faction != null && d.kind == "traded" && !d.faction.defeated && !d.faction.IsPlayer && (best == null || d.tick > best.tick))
                    best = d;
            return best?.faction;
        }

        /// <summary>The nearest town of a people (of anyone but the colony, for none) to the home.</summary>
        public static Settlement NearestTown(Faction people, Map home, out float tiles)
        {
            tiles = float.MaxValue;
            if (people != null && people.defeated) return null;
            Settlement best = null;
            foreach (var s in Find.WorldObjects.Settlements)
            {
                if (s?.Faction == null || s.Faction.IsPlayer || people != null && s.Faction != people) continue;
                float d = home != null ? Find.WorldGrid.ApproxDistanceInTiles(home.Tile, s.Tile) : 0f;
                if (d < tiles)
                {
                    best = s;
                    tiles = d;
                }
            }
            return best;
        }

        /// <summary>The great beast: the largest wild animal on the colony's land now, else the largest the land knows.</summary>
        public static ThingDef GreatBeast(Map home)
        {
            if (home?.mapPawns == null) return null;
            Pawn big = null;
            foreach (var p in home.mapPawns.AllPawnsSpawned)
                if (p != null && !p.Dead && p.RaceProps != null && p.RaceProps.Animal && p.Faction == null && (big == null || p.RaceProps.baseBodySize > big.RaceProps.baseBodySize))
                    big = p;
            if (big != null && big.RaceProps.baseBodySize >= 2.5f) return big.def;
            var biome = home.Biome;
            var kind = biome == null ? null : BiomeAnimals.Of(biome).Where(k => k?.RaceProps != null && k.RaceProps.Animal && !k.RaceProps.Dryad).OrderByDescending(k => k.RaceProps.baseBodySize).FirstOrDefault();
            return kind?.race ?? DefDatabase<ThingDef>.GetNamedSilentFail("Thrumbo");
        }

        /// <summary>
        /// The region's town doing best (or worst), and its people; only a town really rising (thriving or better) or falling
        /// (poor or worse), so the words never name as rising a town the region shows struggling: none else, and the words
        /// say "a town nearby".
        /// </summary>
        private static Settlement Fortuned(bool rising, out Faction whose)
        {
            whose = null;
            Settlement best = null;
            Fortune bestF = rising ? Fortune.Struggling : Fortune.Flourishing;
            foreach (int id in RegionTowns.InDetail())
            {
                var f = RegionFortunes.Of(id);
                if (f == null || !TimesStoryMath.FortuneFits(rising, f.Value) || !(RiseFall.WorldObjectOf(id) is Settlement s) || s.Faction == null || s.Faction.IsPlayer) continue;
                if (best == null || (rising ? f.Value > bestF : f.Value < bestF))
                {
                    best = s;
                    bestF = f.Value;
                }
            }
            whose = best?.Faction;
            return best;
        }
    }
}
