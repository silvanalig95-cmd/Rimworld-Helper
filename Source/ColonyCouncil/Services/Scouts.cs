using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Scouts (docs/hired-work.md, "The world and goods"): a people's scouts come to the gate, set out for the days asked and
    /// look for a place of the kind asked within their range (half the ground they cover, there and back): ruins worth
    /// searching, a camp or town of a people at war with the colony, the grounds of a herd, a town that trades in a kind of
    /// goods, or a site of the game's own quests. Back, they walk in to the gate to tell it, and the place is marked: one
    /// already on the world map (a town, a camp, a quest's site) named in their letter and shown on the world map; ruins,
    /// a herd's grounds or a camp that is not yet on it put there by the game's own site-making, for some days. Now and then
    /// they find nothing. Paid their days out, and their fee for a find. They never make a quest: the places they mark are
    /// the land's own, and a quest's site is only shown.
    /// </summary>
    public static class Scouts
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        /// <summary>The kinds of goods a market may be looked for by (ThingCategoryDefs, each with the game's own icon).</summary>
        public static readonly string[] Markets = { "Foods", "Medicine", "Drugs", "Textiles", "ResourcesRaw", "Manufactured", "Weapons", "Apparel" };

        public static ThingCategoryDef MarketDef(string name) => name.NullOrEmpty() ? null : DefDatabase<ThingCategoryDef>.GetNamedSilentFail(name);

        /// <summary>What they look for, in words for the letters and the board: "ruins worth searching", "a town that trades in medicine".</summary>
        public static string SeekWords(WorkOrder w) =>
            W("CC_Far_Seek_" + (w?.seek ?? ScoutSeek.Ruins), (MarketDef(w?.seekGoods)?.label ?? W("CC_Far_Seek_AnyGoods")).Named("GOODS"));

        // ================= They set out =================

        /// <summary>Their scouts come to the gate (seen on the map, a short stop) and set out for the days asked.</summary>
        public static void Arrive(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            int now = Now;
            var pawns = WorldHire.AtTheGate(c, c.fighters, 1.5f, null, true);
            if (pawns.Count > 0) Speech.Say(pawns[0], W("CC_Far_Line_Scouts_Out"));
            w.away = now;
            w.back = now + Mathf.Max(1, c.days) * GenDate.TicksPerDay;
            c.stage = DealStage.Running;
            c.came = now;
            Inbox.Dirty();
            // apart: told as they set out; they walk in to the gate first, seen on the map.
            Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Far_Scouts_SetOut", WorldHire.Who(HiredWork.Scouts, w.age, c.fighters).Named("WHO"),
                Services.People(c.people).Named("PEOPLE"), SeekWords(w).Named("SEEK"), c.days.Named("DAYS"), Mathf.RoundToInt(HiredWorldMath.ScoutRange(c.days)).Named("TILES")),
                pawns.Count > 0 ? new LookTargets(pawns[0]) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        // ================= Back =================

        /// <summary>
        /// Back from their days out: by the chance for what they looked for (more scouts, more days, a people whose ways fit),
        /// a place within their range found and marked, or nothing; they walk in to the gate to tell it, and are paid their
        /// days and, for a find, their fee.
        /// </summary>
        public static void Back(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var f = c.people;
            if (home == null || !Find.Maps.Contains(home))
            {
                WorldHire.End(c, HireEnd.Gone);
                return;
            }
            float range = HiredWorldMath.ScoutRange(c.days);
            float chance = HiredWorldMath.ScoutFindChance(w.seek, c.fighters, c.days, w.skillOf > 0);
            WorldObject found = null;
            try
            {
                if (Rand.Chance(chance)) found = Place(c, range);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("scouts: a place found", e);
            }
            if (found != null)
            {
                w.foundId = found.ID;
                w.foundTile = found.Tile.tileId;
                w.foundName = found.LabelCap;
            }
            var pawns = WorldHire.AtTheGate(c, c.fighters, 2f, null, true);
            if (pawns.Count > 0) Speech.Say(pawns[0], W(found != null ? "CC_Far_Line_Scouts_Found" : "CC_Far_Line_Scouts_None"));
            int owed = Mathf.Max(0, Hired.Payment(c) + (found != null ? Hands.ToCoin(c, w.fee) : 0) - c.paid);
            int paid = owed > 0 ? Services.Pay(c, owed, out bool shortOf) : 0;
            bool inFull = paid >= owed;
            string coin = Services.Coin(c.pay, paid, c.goods, paid);
            string text = found != null
                ? W("CC_Far_Scouts_Found_" + w.seek, Services.People(f).Named("PEOPLE"), (w.foundName ?? "?").Named("PLACE"), (w.foundNote ?? "").Named("NOTE"),
                    Mathf.RoundToInt(LivingEvents.Distance(home.Tile, found.Tile)).Named("TILES"), coin.Named("PAID"))
                  + (w.foundMade ? " " + W("CC_Far_Scouts_Made", ServiceMath.ScoutSiteDays.Named("DAYS")) : "")
                : W("CC_Far_Scouts_NoneFound", Services.People(f).Named("PEOPLE"), SeekWords(w).Named("SEEK"), Mathf.RoundToInt(range).Named("TILES"), coin.Named("PAID"));
            if (paid > 0) text += " " + Hired.W(Couriers.On ? "CC_Hire_PaidCourier" : "CC_Hire_PaidNow", coin.Named("PAID"));
            var look = found != null ? new LookTargets(found) : pawns.Count > 0 ? new LookTargets(pawns.Cast<Thing>()) : LookTargets.Invalid;
            WorldHire.End(c, found != null ? HireEnd.Done : HireEnd.Idle, text, inFull, look);
        }

        // ================= Finding the place =================

        /// <summary>The place they come back with, within their range, or null: found on the world map, or put there.</summary>
        private static WorldObject Place(ServiceContract c, float range)
        {
            var home = c.home;
            var w = c.work;
            switch (w.seek)
            {
                case ScoutSeek.EnemyCamp:
                {
                    var camp = Near(home, range, o => (o is Settlement || o is Site) && o.Faction != null && !o.Faction.IsPlayer && o.Faction.HostileTo(Faction.OfPlayer));
                    if (camp != null)
                    {
                        w.foundNote = W("CC_Far_Note_Enemy", Services.People(camp.Faction).Named("PEOPLE"));
                        return camp;
                    }
                    var enemy = Find.FactionManager.AllFactionsListForReading.Where(EnemyCampOk).RandomElementWithFallback();
                    if (enemy == null || SitePartDefOf.BanditCamp == null) return null;
                    var site = MakeSite(home, range, SitePartDefOf.BanditCamp, enemy, StorytellerUtility.DefaultSiteThreatPointsNow(), null);
                    if (site == null) return null;
                    w.foundMade = true;
                    w.foundNote = W("CC_Far_Note_Enemy", Services.People(enemy).Named("PEOPLE"));
                    return site;
                }
                case ScoutSeek.Herd:
                {
                    var def = ScoutsDefOf.Rimfolk_ScoutedHerd;
                    if (def == null) return null;
                    var site = MakeSite(home, range, def, null, 0f, W("CC_Far_Site_Herd"));
                    if (site == null) return null;
                    var kind = HerdKind(site.Tile);
                    if (kind == null)
                    {
                        site.Destroy();
                        return null;
                    }
                    foreach (var part in site.parts)
                        if (part?.def == def && part.parms != null)
                            part.parms.animalKind = kind;
                    site.customLabel = W("CC_Far_Site_HerdOf", kind.GetLabelPlural().Named("ANIMALS"));
                    w.foundMade = true;
                    w.foundNote = kind.GetLabelPlural();
                    return site;
                }
                case ScoutSeek.Market:
                {
                    var cat = MarketDef(w.seekGoods);
                    Settlement best = null;
                    float most = 0f;
                    foreach (var s in Find.WorldObjects.Settlements)
                    {
                        if (s?.Faction == null || s.Faction.IsPlayer || s.Faction.HostileTo(Faction.OfPlayer) || s.trader == null) continue;
                        if (LivingEvents.Distance(home.Tile, s.Tile) > range) continue;
                        float worth = MarketWorth(s, cat);
                        if (worth > most)
                        {
                            most = worth;
                            best = s;
                        }
                    }
                    if (best == null) return null;
                    w.foundNote = W("CC_Far_Note_Market", Mathf.RoundToInt(most).Named("WORTH"), (cat?.label ?? W("CC_Far_Seek_AnyGoods")).Named("GOODS"));
                    return best;
                }
                case ScoutSeek.QuestSite:
                {
                    var site = Near(home, range, o => o is Site && !o.questTags.NullOrEmpty());
                    if (site != null) w.foundNote = W("CC_Far_Note_Quest");
                    return site;
                }
                default:
                {
                    var def = ScoutsDefOf.Rimfolk_ScoutedRuins;
                    if (def == null) return null;
                    var site = MakeSite(home, range, def, null, 0f, W("CC_Far_Site_Ruins"));
                    if (site == null) return null;
                    float loot = Rand.Range(ServiceMath.ScoutRuinsLootLeast, ServiceMath.ScoutRuinsLootMost);
                    foreach (var part in site.parts)
                        if (part?.def == def && part.parms != null)
                            part.parms.lootMarketValue = loot;
                    w.foundMade = true;
                    w.foundNote = W("CC_Far_Note_Ruins");
                    return site;
                }
            }
        }

        /// <summary>The nearest world object within the range that fits, not the colony's own.</summary>
        private static WorldObject Near(Map home, float range, Func<WorldObject, bool> fits) =>
            Find.WorldObjects.AllWorldObjects.Where(o => o != null && !o.Destroyed && o.Faction != Faction.OfPlayer && fits(o) && LivingEvents.Distance(home.Tile, o.Tile) <= range)
                .OrderBy(o => LivingEvents.Distance(home.Tile, o.Tile)).FirstOrDefault();

        /// <summary>A people at war with the colony whose camp the game can make: humanlike, with people to hold a camp.</summary>
        private static bool EnemyCampOk(Faction f) =>
            f != null && !f.IsPlayer && !f.Hidden && !f.defeated && !f.temporary && f.def != null && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer)
            && f.def.pawnGroupMakers != null && f.def.pawnGroupMakers.Any(m => m.kindDef == PawnGroupKindDefOf.Settlement);

        /// <summary>What a town has in stock of a kind of goods, by its worth (all its goods when no kind).</summary>
        public static float MarketWorth(Settlement s, ThingCategoryDef cat)
        {
            try
            {
                var stock = s?.trader?.StockListForReading;
                if (stock == null) return 0f;
                float sum = 0f;
                foreach (var t in stock)
                    if (t?.def != null && t.def != ThingDefOf.Silver && (cat == null || t.def.thingCategories != null && t.def.IsWithinCategory(cat)))
                        sum += t.MarketValue * t.stackCount;
                return sum;
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        /// <summary>A herd animal of the land at the tile (the player's mods' animals with the game's), by how common it is there.</summary>
        public static PawnKindDef HerdKind(PlanetTile tile)
        {
            var biome = Find.WorldGrid[tile]?.PrimaryBiome;
            if (biome == null) return null;
            return BiomeAnimals.Of(biome).Where(k => k?.RaceProps != null && k.RaceProps.Animal && k.RaceProps.herdAnimal && !k.RaceProps.predator)
                .RandomElementByWeightWithFallback(k => BiomeAnimals.Commonality(biome, k));
        }

        /// <summary>
        /// A site of the scouts' finding, put on the world map by the game's own site-making within their range, named, and kept
        /// some days unless visited (the game's own timeout). Null when there is no free tile within the range.
        /// </summary>
        private static Site MakeSite(Map home, float range, SitePartDef def, Faction faction, float points, string label)
        {
            if (home == null || def == null) return null;
            if (!TileFinder.TryFindNewSiteTile(out var tile, home.Tile, 2, Mathf.Max(3, Mathf.RoundToInt(range)), false, null, 0f) || !tile.Valid) return null;
            if (Find.WorldObjects.AnyMapParentAt(tile)) return null;
            var site = SiteMaker.MakeSite(def, tile, faction, faction != null, points);
            if (site == null) return null;
            if (!label.NullOrEmpty()) site.customLabel = label;
            Find.WorldObjects.Add(site);
            site.GetComponent<TimeoutComp>()?.StartTimeout(ServiceMath.ScoutSiteDays * GenDate.TicksPerDay);
            return site;
        }
    }

    [DefOf]
    public static class ScoutsDefOf
    {
        public static SitePartDef Rimfolk_ScoutedRuins;
        public static SitePartDef Rimfolk_ScoutedHerd;

        static ScoutsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ScoutsDefOf));
    }

    /// <summary>A place the scouts found (ruins, a herd's grounds): its name, and on arrival what is there.</summary>
    public class SitePartWorker_Scouted : SitePartWorker
    {
        public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
        {
            preferredLetterDef = LetterDefOf.NeutralEvent;
            lookTargets = new LookTargets(map?.Parent);
            var site = map?.Parent as Site;
            var part = site?.parts?.FirstOrDefault(p => p?.def?.Worker is SitePartWorker_Scouted);
            if (part == null) return null;
            return part.def == ScoutsDefOf.Rimfolk_ScoutedHerd
                ? "CC_Far_Site_HerdArrived".Translate((part.parms?.animalKind?.GetLabelPlural() ?? "?").Named("ANIMALS")).Resolve()
                : "CC_Far_Site_RuinsArrived".Translate().Resolve();
        }
    }

    /// <summary>
    /// What the scouts found, on its map when a caravan comes: in ruins, what was left there (the game's own stockpile of
    /// things, worth what the scouts' find was set at) near the middle; on a herd's grounds, the herd grazing in the open.
    /// </summary>
    public class GenStep_Scouted : GenStep
    {
        public override int SeedPart => 734120577;

        public override void Generate(Map map, GenStepParams parms)
        {
            var part = parms.sitePart;
            if (map == null || part?.def == null) return;
            try
            {
                if (part.def == ScoutsDefOf.Rimfolk_ScoutedHerd) Herd(map, part.parms?.animalKind);
                else Ruins(map, part.parms?.lootMarketValue ?? 0f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("scouts: their find's map", e);
            }
        }

        private static bool Open(Map map, out IntVec3 cell) =>
            CellFinder.TryFindRandomCellNear(map.Center, map, Mathf.Min(map.Size.x, map.Size.z) / 4, c => c.Standable(map) && !c.Roofed(map) && c.GetFirstPawn(map) == null, out cell)
            || CellFinderLoose.TryGetRandomCellWith(c => c.Standable(map) && !c.Roofed(map), map, 1000, out cell);

        private static void Herd(Map map, PawnKindDef kind)
        {
            if (kind?.RaceProps == null || !Open(map, out var at)) return;
            int n = Mathf.Clamp(kind.wildGroupSize.RandomInRange, 3, 12);
            for (int i = 0; i < n; i++)
            {
                var a = PawnGenerator.GeneratePawn(kind, null);
                var cell = CellFinder.RandomClosewalkCellNear(at, map, 8);
                GenSpawn.Spawn(a, cell, map);
            }
            MapGenerator.rootsToUnfog.Add(at);
        }

        private static void Ruins(Map map, float worth)
        {
            if (worth <= 0f || !Open(map, out var at)) return;
            var maker = ThingSetMakerDefOf.MapGen_DefaultStockpile;
            if (maker?.root == null) return;
            var things = maker.root.Generate(new ThingSetMakerParams { totalMarketValueRange = new FloatRange(worth * 0.8f, worth * 1.2f) });
            foreach (var t in things)
            {
                var cell = CellFinder.RandomClosewalkCellNear(at, map, 5);
                GenPlace.TryPlaceThing(t, cell, map, ThingPlaceMode.Near);
            }
        }
    }
}
