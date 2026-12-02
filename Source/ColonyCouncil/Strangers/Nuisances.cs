using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>What on the map a nuisance needs, checked for the colonist it would happen to.</summary>
    public enum NuisanceCheck
    {
        /// <summary>A door of ours near them, worn below 70% of its hit points.</summary>
        StuckDoor,
        /// <summary>Rain or snow, and their bedroom or the room they're in has a gap in its roof.</summary>
        LeakyRoof,
        /// <summary>The room they're in, if it isn't cold, holds food close to spoiling or an animal carcass that's rotting.</summary>
        SpoilingFood,
        /// <summary>Their bedroom is tiny for the beds in it.</summary>
        CrampedBedroom,
        /// <summary>A running generator that makes noise, a few steps from their bed.</summary>
        NoisyGenerator,
        /// <summary>A wood fire (a campfire, a brazier) burning in the small closed room they're in.</summary>
        SmokyRoom,
        /// <summary>Their bed is a long way from the nearest table to eat at (not for those who barely eat).</summary>
        LongWalk,
        /// <summary>A swamp or jungle, warm out, and they're outside.</summary>
        Insects,
        /// <summary>Animal filth right where they're standing.</summary>
        AnimalFilth,
        /// <summary>Things lying around all over the map, waiting to be hauled ({THING} is the one lying nearest them: "wood", "steel").</summary>
        Clutter,
        /// <summary>They're wearing something of awful or poor quality.</summary>
        ShoddyClothes,
        /// <summary>They sleep on a bedroll, a sleeping spot or a bed with little comfort.</summary>
        HardBed,
        /// <summary>The closed room they're in is filthy ({THING} is what the room is: "dining room", "barracks", or "room").</summary>
        DirtyRoom,
        /// <summary>The closed room they're in is below 12 °C (not a freezer) while it's cold outside: for an ordinary body (Health/BodyMath.cs).</summary>
        ChillyRoom,
        /// <summary>The closed room they're in is above 29 °C: for an ordinary body (Health/BodyMath.cs).</summary>
        StuffyRoom,
        /// <summary>One of the colony's animals is in their bedroom with them ({THING} is the animal: "the husky", or its name).</summary>
        PetInBed,
        /// <summary>Something of ours is being built a few steps from their bed ({THING} is what).</summary>
        BuildingWork,
        /// <summary>A small wild animal is in the room with them ({THING} is its kind).</summary>
        Vermin,
        /// <summary>Their bed stands on bare earth.</summary>
        BareFloor
    }

    /// <summary>
    /// A small irritation that comes from the colony itself rather than from another colonist: a door that sticks, a
    /// leaking roof, smoke in a small room, a generator droning by a bed. The encounter system's solo category (one
    /// colonist, no stranger). Each check reads the real map, so a well-kept, roomy colony rarely has them and a messy
    /// or cramped one has them often. Texts: {A_...} the colonist, {THING} the thing in question (a door, a shirt, a
    /// generator, the room); a line may carry flavor tags ([winter], [night]) and is preferred when they fit. More texts
    /// can join from a file of their own (<see cref="LetterVariantsDef.nuisance"/>).
    /// </summary>
    public class NuisanceDef : Def
    {
        public NuisanceCheck check;
        /// <summary>A check of its own (a <see cref="NuisanceCheckWorker"/>), used instead of <see cref="check"/>.</summary>
        public Type checkClass;
        /// <summary>Who it can happen to, and when, as flavor tags: "morning|evening", "!trait:Ascetic".</summary>
        public string who;
        public bool children;
        public float weight = 1f;
        /// <summary>The same colonist won't have this one again for this long.</summary>
        public float cooldownDays = 4f;
        public ThoughtDef thought;
        /// <summary>
        /// A bad night, as every one of its lines tells it (a generator droning by the bed, a draught across it, the hearth
        /// gone out): this share of their rest bar is gone (the review of the visitors and strangers).
        /// </summary>
        public float rest;
        /// <summary>
        /// The thing it is about wears, as its lines tell (a seam split again, a sole worn through): the worn piece of
        /// clothing called {THING} loses this share of its hit points, never the last one.
        /// </summary>
        public float wear;
        [MustTranslate] public List<string> texts = new List<string>();

        [Unsaved] private string whoExpr;
        [Unsaved] private NuisanceCheckWorker worker;

        public string WhoExpr => whoExpr ??= "[" + who + "]";

        public NuisanceCheckWorker Worker
        {
            get
            {
                if (worker == null && checkClass != null) worker = (NuisanceCheckWorker)Activator.CreateInstance(checkClass);
                return worker;
            }
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (thought == null) yield return "nuisance has no thought";
            if (checkClass != null && !typeof(NuisanceCheckWorker).IsAssignableFrom(checkClass)) yield return "checkClass must be a NuisanceCheckWorker";
            if (rest < 0f || rest > 0.3f) yield return "rest is a small share of the rest bar (0 to 0.3)";
            if (wear < 0f || wear > 0.2f) yield return "wear is a small share of the thing's hit points (0 to 0.2)";
            if (texts.NullOrEmpty()) yield return "nuisance has no texts";
            else if (texts.All(t => Flavor.Strip(t, out var tags) != null && tags != null && tags.Length > 0)) yield return "nuisance needs at least one untagged text";
        }
    }

    /// <summary>
    /// Runs the nuisances, from the encounter tracker's hourly turn: now and then one colonist at home has the one that
    /// fits the map right now. At most one every half day per colonist, and the same one not again for some days.
    /// </summary>
    public class NuisanceTracker : IExposable
    {
        // "ThingID|defName": when they last had that one; "ThingID|any": when they last had any.
        private Dictionary<string, int> last = new Dictionary<string, int>();
        private const int GapTicks = GenDate.TicksPerHour * 12;
        private const int MaxThingsLooked = 400;

        public void Hourly()
        {
            var s = ColonyCouncilMod.Settings;
            if (!s.frictions) return;
            int now = Find.TickManager.TicksGame;
            if (now < GenDate.TicksPerDay * 2) return;
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome || MapFacts.ThreatOn(map)) continue;
                // The colony's people at home (MapFacts.PeopleOf: never one walking out to set off; the review of casting, second part).
                var colonists = MapFacts.PeopleOf(map)
                    .Where(p => !p.Downed && !p.InMentalState && !p.Drafted && p.Awake() && !p.DevelopmentalStage.Baby())
                    .ToList();
                if (colonists.Count == 0) continue;
                // About one try a day per colonist; whether anything comes of it depends on the state of the place.
                float chance = Mathf.Min(0.5f, 0.04f * colonists.Count) * Mathf.Clamp(s.momentFrequency, 0.1f, 4f);
                if (!Rand.Chance(chance)) continue;
                var p = colonists.RandomElement();
                if (last.TryGetValue(p.ThingID + "|any", out int any) && any <= now && now - any < GapTicks) continue;
                TryOne(p, map, now);
            }
        }

        /// <summary>The first nuisance that fits this colonist now (by weight, with some luck), if any.</summary>
        public bool TryOne(Pawn p, Map map, int now, Func<NuisanceDef, bool> only = null)
        {
            var tags = Flavor.TagsFor(p);
            bool child = p.DevelopmentalStage.Juvenile();
            foreach (var def in DefDatabase<NuisanceDef>.AllDefsListForReading.InRandomOrder().OrderByDescending(d => d.weight * Rand.Value))
            {
                if ((child && !def.children) || (only != null && !only(def))) continue;
                if (last.TryGetValue(p.ThingID + "|" + def.defName, out int t) && t <= now && now - t < def.cooldownDays * GenDate.TicksPerDay) continue;
                if (!def.who.NullOrEmpty() && Flavor.Match(def.WhoExpr, tags) < 0) continue;
                // A mood silenced for them (a trait, a gene, a precept: the game's own nullifiers, Moods/LikeThought.cs) is no nuisance to them.
                if (BodyFit.Nullified(p, def.thought)) continue;
                string thing;
                try
                {
                    thing = def.checkClass != null ? def.Worker.Check(p, map) : Check(def.check, p, map);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("nuisance " + def.defName, e);
                    continue;
                }
                if (thing == null) continue;
                Fire(def, p, thing, tags);
                last[p.ThingID + "|" + def.defName] = now;
                last[p.ThingID + "|any"] = now;
                return true;
            }
            return false;
        }

        private static void Fire(NuisanceDef def, Pawn p, string thing, HashSet<string> tags)
        {
            string raw = Flavor.PickFresh(def.texts, tags, def.texts) ?? Flavor.PickText(def.texts);
            if (raw.NullOrEmpty()) return;
            string text = raw.Formatted(p.Named("A"), thing.Named("THING")).Resolve();
            CouncilGameComponent.GiveThought(p, def.thought, null, 1f, text);
            News.Post(text, new LookTargets(p), NewsKind.Colony, MessageTypeDefOf.SilentInput, Importance.Flavor);
            Effect(def, p, thing);
        }

        /// <summary>What the lines tell beyond the mood: the rest a bad night cost, the wear on the piece of clothing they name.</summary>
        private static void Effect(NuisanceDef def, Pawn p, string thing)
        {
            try
            {
                var rest = p.needs?.rest;
                if (def.rest > 0f && rest != null) rest.CurLevel = VisitorReviewMath.RestAfter(rest.CurLevel, def.rest);
                if (def.wear <= 0f || thing.NullOrEmpty() || p.apparel?.WornApparel == null) return;
                // The piece the check named: the worst-kept of that kind they wear.
                var worn = p.apparel.WornApparel.Where(a => a.def.label == thing && a.def.useHitPoints).OrderBy(a => a.HitPoints).FirstOrDefault();
                if (worn == null) return;
                int loss = VisitorReviewMath.WearLoss(worn.HitPoints, worn.MaxHitPoints, def.wear);
                if (loss > 0) worn.HitPoints -= loss;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("nuisance effect " + def.defName, e);
            }
        }

        /// <summary>
        /// The thing it's about (its label), "" when it's about no one thing, or null when it doesn't fit. Smoke, insects and
        /// a hard bed are no nuisance to someone already carrying the ailment they bring (a smoke cough, insect bites, a stiff
        /// neck): that ailment's own mood says it, once.
        /// </summary>
        private static string Check(NuisanceCheck check, Pawn p, Map map)
        {
            switch (check)
            {
                case NuisanceCheck.StuckDoor: return StuckDoor(p, map);
                case NuisanceCheck.LeakyRoof: return LeakyRoof(p, map);
                case NuisanceCheck.SpoilingFood: return SpoilingFood(p);
                case NuisanceCheck.CrampedBedroom: return CrampedBedroom(p);
                case NuisanceCheck.NoisyGenerator: return NoisyGenerator(p, map);
                case NuisanceCheck.SmokyRoom: return AilmentTracker.CarriesFrom(p, AilmentTrigger.SmokyRoom) ? null : SmokyRoom(p);
                case NuisanceCheck.LongWalk: return LongWalk(p, map);
                case NuisanceCheck.Insects: return AilmentTracker.CarriesFrom(p, AilmentTrigger.Insects) ? null : Insects(p, map);
                case NuisanceCheck.AnimalFilth: return AnimalFilth(p, map);
                case NuisanceCheck.Clutter: return Clutter(p, map);
                case NuisanceCheck.ShoddyClothes: return ShoddyClothes(p);
                case NuisanceCheck.HardBed: return AilmentTracker.CarriesFrom(p, AilmentTrigger.HardBed) ? null : HardBed(p);
                case NuisanceCheck.DirtyRoom: return DirtyRoom(p);
                case NuisanceCheck.ChillyRoom: return ChillyRoom(p, map);
                case NuisanceCheck.StuffyRoom: return StuffyRoom(p);
                case NuisanceCheck.PetInBed: return PetInBed(p);
                case NuisanceCheck.BuildingWork: return BuildingWork(p, map);
                case NuisanceCheck.Vermin: return Vermin(p, map);
                case NuisanceCheck.BareFloor: return BareFloor(p, map);
            }
            return null;
        }

        /// <summary>The closed room they're in, or null outdoors.</summary>
        private static Room IndoorRoom(Pawn p)
        {
            var room = p.GetRoom();
            return room != null && room.ProperRoom && !room.PsychologicallyOutdoors ? room : null;
        }

        private static Building_Bed Bed(Pawn p, Map map)
        {
            var bed = p.ownership?.OwnedBed;
            return bed != null && bed.Spawned && bed.Map == map ? bed : null;
        }

        private static string StuckDoor(Pawn p, Map map)
        {
            foreach (var t in GenRadial.RadialDistinctThingsAround(p.Position, map, 6f, true))
                if (t is Building_Door door && door.def.useHitPoints && door.Faction == Faction.OfPlayer && door.HitPoints < door.MaxHitPoints * 0.7f)
                    return door.def.label;
            return null;
        }

        private static string LeakyRoof(Pawn p, Map map)
        {
            var weather = map.weatherManager?.curWeather;
            if (weather == null || (weather.rainRate <= 0.01f && weather.snowRate <= 0.01f)) return null;
            foreach (var room in new[] { RoomUtil.BedRoom(p), IndoorRoom(p) })
                if (room != null && room.ProperRoom && !room.PsychologicallyOutdoors && room.OpenRoofCount > 0) return "";
            return null;
        }

        private static string SpoilingFood(Pawn p)
        {
            var room = IndoorRoom(p);
            if (room == null || room.Temperature < 4f) return null;
            var things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count && i < MaxThingsLooked; i++)
            {
                var t = things[i];
                if (t is Corpse corpse)
                {
                    // The game already minds people's corpses; this is the butcher's backlog.
                    if (corpse.InnerPawn != null && !corpse.InnerPawn.RaceProps.Humanlike && corpse.GetRoom() == room
                        && corpse.TryGetComp<CompRottable>()?.Stage == RotStage.Rotting) return corpse.LabelNoCount;
                    continue;
                }
                if (t.def.category != ThingCategory.Item || !t.def.IsIngestible || t.GetRoom() != room) continue;
                var rot = t.TryGetComp<CompRottable>();
                if (rot != null && rot.PropsRot.TicksToRotStart > 0 && rot.RotProgressPct > 0.8f) return t.def.label;
            }
            return null;
        }

        private static string CrampedBedroom(Pawn p)
        {
            var room = RoomUtil.BedRoom(p);
            if (room == null || !room.ProperRoom || room.PsychologicallyOutdoors) return null;
            int slots = room.ContainedBeds.Sum(b => b.SleepingSlotsCount);
            if (slots <= 0) return null;
            return room.GetStat(RoomStatDefOf.Space) / slots < 10f ? "" : null;
        }

        private static string NoisyGenerator(Pawn p, Map map)
        {
            var bed = Bed(p, map);
            if (bed == null) return null;
            foreach (var t in GenRadial.RadialDistinctThingsAround(bed.Position, map, 5.9f, true))
            {
                if (t.def.category != ThingCategory.Building || t.def.GetCompProperties<CompProperties_Power>()?.soundAmbientProducingPower == null) continue;
                var power = t.TryGetComp<CompPowerTrader>();
                if (power != null && power.PowerOutput > 0f) return t.def.label;
            }
            return null;
        }

        private static string SmokyRoom(Pawn p)
        {
            var room = IndoorRoom(p);
            if (room == null || room.CellCount > 60) return null;
            foreach (var t in room.ContainedAndAdjacentThings)
            {
                if (t.def.category != ThingCategory.Building || t.GetRoom() != room) continue;
                var heat = t.def.GetCompProperties<CompProperties_HeatPusher>();
                if (heat == null || heat.heatPerSecond < 10f || t.def.GetCompProperties<CompProperties_Glower>() == null) continue;
                var fuel = t.TryGetComp<CompRefuelable>();
                if (fuel != null && fuel.HasFuel) return t.def.label;
            }
            return null;
        }

        private static string LongWalk(Pawn p, Map map)
        {
            // Those who barely eat seldom go to the table at all (Health/BodyFit.cs), and those who don't mind eating
            // without one (the game's own "ate without a table" silenced for them) don't mind the walk.
            if (!BodyFit.Eats(p) || BodyFit.Nullified(p, ThoughtDefOf.AteWithoutTable)) return null;
            var bed = Bed(p, map);
            if (bed == null) return null;
            int best = int.MaxValue;
            foreach (var b in map.listerBuildings.allBuildingsColonist)
            {
                if (b.def.surfaceType != SurfaceType.Eat) continue;
                int d = (b.Position - bed.Position).LengthHorizontalSquared;
                if (d < best) best = d;
            }
            // No table at all is the game's own "ate without a table".
            return best != int.MaxValue && best > 50 * 50 ? "" : null;
        }

        private static readonly string[] WetBiomes = { "swamp", "jungle", "rainforest", "bog", "marsh", "wetland", "mangrove" };

        private static string Insects(Pawn p, Map map)
        {
            string biome = map.Biome?.defName?.ToLowerInvariant();
            if (biome == null || !WetBiomes.Any(biome.Contains) || map.mapTemperature.OutdoorTemp < 18f) return null;
            var room = p.GetRoom();
            return room == null || room.PsychologicallyOutdoors ? "" : null;
        }

        private static string AnimalFilth(Pawn p, Map map)
        {
            foreach (var t in GenRadial.RadialDistinctThingsAround(p.Position, map, 1.5f, true))
                if (t.def.category == ThingCategory.Filth && t.def.defName.IndexOf("Animal", StringComparison.OrdinalIgnoreCase) >= 0) return "";
            return null;
        }

        /// <summary>
        /// Fifty things or more waiting to be hauled: the label of the one lying nearest them outside any stockpile (never a
        /// body), so the text names something the player can find there. Null when all of them are in stockpiles already.
        /// </summary>
        private static string Clutter(Pawn p, Map map)
        {
            var haulables = map.listerHaulables?.ThingsPotentiallyNeedingHauling();
            if (haulables == null || haulables.Count < 50) return null;
            Thing nearest = null;
            int best = int.MaxValue;
            foreach (var t in haulables)
            {
                if (t == null || !t.Spawned || t.def.category != ThingCategory.Item || t is Corpse || t is MinifiedThing || StoreUtility.IsInAnyStorage(t)) continue;
                int d = (t.Position - p.Position).LengthHorizontalSquared;
                if (d < best)
                {
                    best = d;
                    nearest = t;
                }
            }
            string label = nearest?.def.label;
            return label.NullOrEmpty() ? null : label;
        }

        private static string ShoddyClothes(Pawn p)
        {
            var worn = p.apparel?.WornApparel;
            if (worn == null) return null;
            foreach (var ap in worn)
                if (ap.TryGetQuality(out var q) && q <= QualityCategory.Poor) return ap.def.label;
            return null;
        }

        private static string HardBed(Pawn p)
        {
            var bed = p.ownership?.OwnedBed;
            if (bed == null || !bed.Spawned) return null;
            string n = bed.def.defName;
            bool hard = bed.GetStatValue(StatDefOf.Comfort) < 0.6f || n.IndexOf("Bedroll", StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("SleepingSpot", StringComparison.OrdinalIgnoreCase) >= 0;
            return hard ? bed.def.label : null;
        }

        /// <summary>The filthy room they're in, by what it is ("dining room", "barracks"), or just "room" when it is nothing in particular.</summary>
        private static string DirtyRoom(Pawn p)
        {
            var room = IndoorRoom(p);
            if (room == null || room.GetStat(RoomStatDefOf.Cleanliness) >= -1f) return null;
            var role = room.Role;
            return role != null && role != RoomRoleDefOf.None && !role.label.NullOrEmpty() ? role.label : "CC_Nuisance_Room".Translate().ToString();
        }

        private static string ChillyRoom(Pawn p, Map map)
        {
            var room = IndoorRoom(p);
            if (room == null) return null;
            // From 0 to 12 °C while it's 5 °C or less outside, moved by their own comfortable range (genes, traits:
            // Health/BodyMath.cs). Below that is a freezer or a lost cause, not a draft.
            BodyFit.TempShift(p, out float cold, out _);
            return BodyMath.ChillyRoom(room.Temperature, map.mapTemperature.OutdoorTemp, cold) ? "" : null;
        }

        private static string StuffyRoom(Pawn p)
        {
            var room = IndoorRoom(p);
            if (room == null) return null;
            // Over 29 °C, moved by their own comfortable range (Health/BodyMath.cs).
            BodyFit.TempShift(p, out _, out float heat);
            return BodyMath.StuffyRoom(room.Temperature, heat) ? "" : null;
        }

        /// <summary>A colony animal in their own bedroom (not a barracks), while they're in it.</summary>
        private static string PetInBed(Pawn p)
        {
            var room = RoomUtil.BedRoom(p);
            if (room == null || !room.ProperRoom || room.PsychologicallyOutdoors || p.GetRoom() != room) return null;
            if (room.ContainedBeds.Sum(b => b.SleepingSlotsCount) > 2) return null;
            var things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count && i < MaxThingsLooked; i++)
                if (things[i] is Pawn animal && animal != p && animal.RaceProps.Animal && animal.Faction == Faction.OfPlayer && !animal.Dead && animal.GetRoom() == room)
                    // Definite: "the husky", or its name.
                    return Find.ActiveLanguageWorker.WithDefiniteArticle(animal.LabelShort, animal.gender, false, animal.Name != null && !animal.Name.Numerical);
            return null;
        }

        /// <summary>
        /// Building work of ours going on in their bedroom or on its walls while they're in it: a frame a few steps from
        /// their bed, inside the room or touching it, that someone is working on right now. A frame left standing, or work
        /// in another room or on the far side of the base, is no noise by their bed.
        /// </summary>
        private static string BuildingWork(Pawn p, Map map)
        {
            var bed = Bed(p, map);
            if (bed == null) return null;
            var room = bed.GetRoom();
            if (room == null || !room.ProperRoom || room.PsychologicallyOutdoors || p.GetRoom() != room) return null;
            foreach (var t in GenRadial.RadialDistinctThingsAround(bed.Position, map, 6f, true))
                if (t is Frame frame && frame.Faction == Faction.OfPlayer && frame.def.entityDefToBuild != null
                    && InOrBy(frame, room, map) && BeingBuilt(frame, map))
                    return frame.def.entityDefToBuild.label;
            return null;
        }

        /// <summary>The thing stands in the room or right against it (a wall or door of the room itself being put up).</summary>
        private static bool InOrBy(Thing t, Room room, Map map)
        {
            foreach (var c in t.OccupiedRect().ExpandedBy(1))
                if (c.InBounds(map) && c.GetRoom(map) == room)
                    return true;
            return false;
        }

        /// <summary>Someone of ours is working on the frame right now.</summary>
        private static bool BeingBuilt(Frame frame, Map map)
        {
            var pawns = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            for (int i = 0; i < pawns.Count; i++)
            {
                var job = pawns[i].CurJob;
                if (job != null && job.def == JobDefOf.FinishFrame && job.targetA.Thing == frame) return true;
            }
            return false;
        }

        /// <summary>A small wild animal (a rat, a squirrel) in the closed room they're in.</summary>
        private static string Vermin(Pawn p, Map map)
        {
            var room = IndoorRoom(p);
            if (room == null || !map.IsPlayerHome) return null;
            foreach (var t in GenRadial.RadialDistinctThingsAround(p.Position, map, 9f, true))
            {
                if (!(t is Pawn animal) || animal.Dead || animal.Faction != null || animal.RaceProps == null || !animal.RaceProps.Animal) continue;
                if (animal.BodySize > 0.4f || animal.RaceProps.FleshType == FleshTypeDefOf.Insectoid || animal.GetRoom() != room) continue;
                return animal.KindLabel;
            }
            return null;
        }

        /// <summary>Their bed stands on bare earth (ground plants could grow in): no floor laid.</summary>
        private static string BareFloor(Pawn p, Map map)
        {
            var bed = Bed(p, map);
            if (bed == null) return null;
            var room = bed.GetRoom();
            if (room == null || !room.ProperRoom || room.PsychologicallyOutdoors) return null;
            var terrain = bed.Position.GetTerrain(map);
            return terrain != null && terrain.fertility > 0f ? "" : null;
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                int now = Find.TickManager.TicksGame;
                last.RemoveAll(kv => now - kv.Value > GenDate.TicksPerDay * 10);
                CouncilGameComponent.PruneByPawn(last);
            }
            Scribe_Collections.Look(ref last, "last", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && last == null) last = new Dictionary<string, int>();
        }
    }
}
