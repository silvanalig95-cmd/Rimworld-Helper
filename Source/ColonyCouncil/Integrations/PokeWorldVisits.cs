using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Rare legendary visits (the player's pick, 28 November 2026: "Very rarely (about once in a few in-game years) a
    /// legendary of the land's kind wanders onto the map for a few days, can be caught or tamed with difficulty, and leaves
    /// if not"). Once a day, a year at least after the game's start and the last visit, one in 120: one of PokéWorld's
    /// legendaries walks onto a home map from its edge, wild and at its own level, one that can stand the season and the
    /// day's warmth there, of a generation switched on, not one the colony keeps, picked by how its types fit the land
    /// (<see cref="PokeWorldWildMath.VisitWeight"/>: ice in the cold, fire in the heat...). It wanders like any wild animal
    /// and leaves the map after two to four days; caught with PokéWorld's balls or tamed (Integrations/PokeWorldTaming.cs)
    /// it stays. A letter says it has come, a message that it has gone. Only while PokéWorld lets wild Pokémon in at all
    /// (its own slider above none), with the setting pokemonLegendVisits.
    /// </summary>
    public static class PokeWorldVisits
    {
        public static bool On => PokeWorldLink.Active && (ColonyCouncilMod.Settings?.pokemonLegendVisits ?? true) && PokeWorldLink.PokemonShare() != 0f;

        private static Dictionary<ThingDef, PawnKindDef> kinds;

        private static PawnKindDef KindOf(ThingDef race)
        {
            if (kinds == null)
            {
                kinds = new Dictionary<ThingDef, PawnKindDef>();
                foreach (var k in DefDatabase<PawnKindDef>.AllDefsListForReading)
                    if (k?.race != null && !kinds.ContainsKey(k.race) && PokeWorldLink.IsPokemon(k.race)) kinds[k.race] = k;
            }
            return race != null && kinds.TryGetValue(race, out var kind) ? kind : null;
        }

        /// <summary>The land as the legendaries' types read it: from the map's tile and its land.</summary>
        public static PokeWorldWildMath.Land LandOf(Map map)
        {
            var l = new PokeWorldWildMath.Land();
            try
            {
                var t = map.TileInfo;
                if (t != null)
                {
                    l.cold = t.temperature < 0f;
                    l.hot = t.temperature > 24f;
                    l.dry = t.rainfall < 600f;
                    l.wet = t.rainfall > 1600f;
                    l.swamp = t.swampiness > 0.5f;
                    l.hills = t.hilliness >= Hilliness.LargeHills;
                    l.coast = t.IsCoastal;
                }
                l.forest = (map.Biome?.TreeDensity ?? 0f) >= 0.3f;
            }
            catch
            {
                // what was read stands
            }
            return l;
        }

        /// <summary>The legendaries that may visit this map now, with how likely each is.</summary>
        public static List<(PawnKindDef kind, float weight)> Candidates(Map map)
        {
            var list = new List<(PawnKindDef, float)>();
            if (map == null || !PokeWorldLink.Active) return list;
            var owned = PokeWorldLink.OwnedSpecies(map);
            var land = LandOf(map);
            foreach (var race in PokeWorldLink.AllSpecies)
            {
                if (!PokeWorldLink.LegendaryRace(race) || owned.Contains(race) || !PokeWorldLink.GenerationOnNow(race)) continue;
                var kind = KindOf(race);
                if (kind == null) continue;
                bool fits;
                try
                {
                    fits = map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(race);
                }
                catch
                {
                    fits = false;
                }
                if (!fits || map.mapPawns.AllPawnsSpawned.Any(p => p.def == race)) continue;
                list.Add((kind, PokeWorldWildMath.VisitWeight(PokeWorldLink.TypesOf(race), land)));
            }
            return list;
        }

        /// <summary>A legendary walks onto the map now. Null when none can.</summary>
        public static Pawn Visit(Map map, int now)
        {
            var pick = Candidates(map);
            if (pick.Count == 0 || !pick.TryRandomElementByWeight(c => c.weight, out var chosen)) return null;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out var cell, map, CellFinder.EdgeRoadChance_Animal)) return null;
            Pawn p;
            try
            {
                p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(chosen.kind, null, PawnGenerationContext.NonPlayer, map.Tile));
                GenSpawn.Spawn(p, cell, map, Rot4.Random);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("PokéWorld: a legendary's visit", e);
                return null;
            }
            if (p.mindState != null) p.mindState.exitMapAfterTick = now + Rand.Range(PokeWorldWildMath.StayMinTicks, PokeWorldWildMath.StayMaxTicks);
            // Its type's own about it as it comes onto the land, where it is in view (Quiet Wonders'; Integrations/QWSweepCreatures.cs).
            QWSweepCreatures.Legendary(p, true);
            Tell.Letter(NewsKind.Land, Importance.Important, map, "CC_PW_Visit_Label".Translate(p.KindLabel.Named("KIND")).Resolve(),
                "CC_PW_Visit_Text".Translate(p.KindLabel.Named("KIND")).Resolve(), LetterDefOf.PositiveEvent, new LookTargets(p));
            return p;
        }

        /// <summary>Every 250 ticks: the visitor followed until it goes; once a day, the chance of a visit.</summary>
        public static void Pass(PokeWorldVisitBook book, int now)
        {
            var v = book.visitor;
            if (v != null)
            {
                if (v.Dead || v.Destroyed && !v.Spawned || v.Faction == Faction.OfPlayer)
                    book.visitor = null;
                else if (!v.Spawned)
                {
                    // Walked off the map, wild: told.
                    var map = book.visitorMap;
                    if (map != null && Find.Maps.Contains(map))
                        Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_PW_Visit_Left".Translate(v.KindLabel.Named("KIND")).Resolve(), null, MessageTypeDefOf.NeutralEvent);
                    book.visitor = null;
                }
                else
                {
                    book.visitorMap = v.Map;
                    // Now and then its type's own at its feet while it stays (Quiet Wonders'; Integrations/QWSweepCreatures.cs).
                    QWSweepCreatures.Legendary(v, false);
                }
                return;
            }
            if (!Sched.Every(now, Sched.DayTicks, Sched.RarePokeVisits) || !On || !PokeWorldWildMath.VisitDue(now, book.lastVisit)) return;
            if (!Rand.Chance(PokeWorldWildMath.DailyChance)) return;
            var home = Find.Maps.Where(m => m.IsPlayerHome && !MapFacts.InVacuum(m) && m.mapPawns.FreeColonistsSpawnedCount > 0).ToList();
            if (home.Count == 0) return;
            var target = home.RandomElement();
            var came = Visit(target, now);
            if (came == null) return;
            book.visitor = came;
            book.visitorMap = target;
            book.lastVisit = now;
        }

        // ---------------- Dev mode ----------------

        [DebugAction("Rimfolk", "PokéWorld: a legendary visits now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugVisit()
        {
            var map = Find.CurrentMap;
            var book = PokeWorldVisitBook.Instance;
            if (!PokeWorldLink.Active || book == null)
            {
                Messages.Message("PokéWorld isn't loaded.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            int now = Find.TickManager.TicksGame;
            var came = Visit(map, now);
            if (came == null)
            {
                Messages.Message("No legendary can come here now (" + Candidates(map).Count + " could).", MessageTypeDefOf.RejectInput, false);
                return;
            }
            book.visitor = came;
            book.visitorMap = map;
            book.lastVisit = now;
        }

        [DebugAction("Rimfolk", "PokéWorld: legendaries, stages and quests (log)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugLog()
        {
            var map = Find.CurrentMap;
            var book = PokeWorldVisitBook.Instance;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[Rimfolk] PokéWorld here: later stages weighed up: " + PokeWorldWild.Raised + " records" + (PokeWorldWild.LaterStages ? "" : " (setting off: PokéWorld's own)")
                          + "; easier quests " + (PokeWorldWild.EasierQuests ? "on" : "off") + "; taming " + (PokeWorldWild.Taming ? "on" : "off") + ".");
            sb.AppendLine("Visits " + (On ? "on" : "off (setting, or PokéWorld's slider at none)") + "; last " + (book?.lastVisit ?? -1) + ", due " + PokeWorldWildMath.VisitDue(Find.TickManager.TicksGame, book?.lastVisit ?? -1)
                          + "; visitor " + (book?.visitor?.LabelShort ?? "none") + ".");
            foreach (var c in Candidates(map).OrderByDescending(c => c.weight)) sb.AppendLine("  " + c.kind.defName + " " + c.weight.ToString("0"));
            Log.Message(sb.ToString());
            Messages.Message("PokéWorld: written to the log.", MessageTypeDefOf.SilentInput, false);
        }
    }

    /// <summary>The legendary visits' record: when the last came, and the one on a map now (<see cref="PokeWorldVisits"/>).</summary>
    public class PokeWorldVisitBook : GameComponent
    {
        /// <summary>The tick the last legendary came; -1 for none yet.</summary>
        public int lastVisit = -1;
        public Pawn visitor;
        /// <summary>The map it came to (not saved: read again from the visitor).</summary>
        public Map visitorMap;

        private static PokeWorldVisitBook cached;
        private static Game cachedGame;

        public PokeWorldVisitBook(Game game)
        {
        }

        public static PokeWorldVisitBook Instance
        {
            get
            {
                if (Current.Game == null) return null;
                if (cachedGame != Current.Game || cached == null)
                {
                    cached = Current.Game.GetComponent<PokeWorldVisitBook>();
                    cachedGame = Current.Game;
                }
                return cached;
            }
        }

        public override void GameComponentTick()
        {
            if (!PokeWorldLink.Active) return;
            int now = Find.TickManager.TicksGame;
            if (!Sched.Every(now, Sched.RareTicks, Sched.RarePokeVisits)) return;
            using var clock = PassClock.Time(Pass.RarePokeVisits);
            try
            {
                PokeWorldVisits.Pass(this, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("PokéWorld: the legendary visits' pass", e);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastVisit, "lastVisit", -1);
            Scribe_References.Look(ref visitor, "visitor");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) visitorMap = visitor?.MapHeld;
        }
    }
}
