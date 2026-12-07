using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// Offerings (docs/design/gods.md, "Worship": shrines and offerings; brainstorm 11). Now and then (WorshipMath.OfferingChance,
    /// once a day a place) someone carries something of the god's liking from the stores to a place dedicated to it: food
    /// for the harvest and the hearth, a hunt's best pelt for the hunter, a weapon for war, silver for the road, components
    /// for the machine, anything for the Hunger (WorshipMath.Likes, from every mod's things by what they are). It is set down
    /// beside the place, forbidden, with a word to the god. Then it is gone in the small hours and nobody saw it go, as the
    /// gods are felt; or, when the god is drawn near enough to show itself (GodNear), before everyone's eyes in a breath of
    /// light. An animal or someone passing may get to it first. The favour comes then, by its worth, how well it suits the
    /// god and its nature (WorshipMath.OfferingFavour).
    /// Archotechs take none: they judge deeds.
    /// <para>
    /// Only what the colony has plenty of and can make or gather again is carried unasked: anything precious to it (components,
    /// medicine past herbal, glitterworld goods, what it can't make yet; OfferingGifts.Precious) goes only when someone asks the
    /// colony first and it says yes (Gods/Worship/OfferingGifts.cs), for a stronger favour. Every gift's fate, once the colony
    /// knows it, goes into its book with what it was and where (GodLore.Gave), and its worth goes with what follows its taking
    /// (GodTouch.Taken, GodTouch.Coming: leaned by it, and now and then answered in kind, Gods/Touch/GodTouchReturn.cs).
    /// </para>
    /// </summary>
    public static class Offerings
    {
        /// <summary>A planned offering waits this many hours for someone free to carry it.</summary>
        public const int PlanHours = 18;

        /// <summary>At most this many offerings carried a day at a home.</summary>
        public const int ADay = 2;

        // ================= What a thing is, as a god sees it =================

        public static OfferingKind Kind(ThingDef d)
        {
            if (d == null) return OfferingKind.Other;
            try
            {
                if (d.IsWeapon) return OfferingKind.Weapon;
                if (d.IsApparel) return OfferingKind.Apparel;
                if (d.IsMedicine) return OfferingKind.Medicine;
                if (d == ThingDefOf.Silver || d == ThingDefOf.Gold) return OfferingKind.Silver;
                if (d == ThingDefOf.ComponentIndustrial || d == ThingDefOf.ComponentSpacer) return OfferingKind.Component;
                if (d == ThingDefOf.WoodLog) return OfferingKind.Wood;
                if (d.IsLeather) return OfferingKind.Pelt;
                if (ThingCategoryDefOf.Fish != null && d.IsWithinCategory(ThingCategoryDefOf.Fish)) return OfferingKind.Fish;
                if (d.IsMeat) return d.defName.IndexOf("Fish", StringComparison.OrdinalIgnoreCase) >= 0 ? OfferingKind.Fish : OfferingKind.Meat;
                if (d.ingestible != null)
                {
                    if ((d.ingestible.foodType & FoodTypeFlags.Liquor) != 0) return OfferingKind.Drink;
                    if (d.IsDrug) return OfferingKind.Drug;
                    if (d.ingestible.IsMeal) return OfferingKind.Meal;
                    if (d.IsWithinCategory(ThingCategoryDefOf.PlantFoodRaw)) return OfferingKind.Plant;
                }
                if (d.IsArt || d.HasComp(typeof(CompArt))) return OfferingKind.Art;
                if (d.IsWithinCategory(ThingCategoryDefOf.Textiles)) return OfferingKind.Textile;
                if (d.IsStuff && d.stuffProps.categories != null && d.stuffProps.categories.Contains(StuffCategoryDefOf.Metallic)) return OfferingKind.Metal;
                if (d.HasComp(typeof(CompQuality)) || d.IsWithinCategory(ThingCategoryDefOf.Manufactured)) return OfferingKind.Craft;
            }
            catch
            {
            }
            return OfferingKind.Other;
        }

        /// <summary>Never offered: the dead, the flesh of people or insects, chunks, what's rotting, poisoned or a building's.</summary>
        private static bool NeverOffered(Thing t)
        {
            var d = t.def;
            if (d.IsCorpse || d.category != ThingCategory.Item || d.IsWithinCategory(ThingCategoryDefOf.Chunks)) return true;
            var src = d.ingestible?.sourceDef?.race;
            if (src != null && (src.Humanlike || src.FleshType == FleshTypeDefOf.Insectoid)) return true;
            if (FoodUtility.IsHumanlikeCorpseOrHumanlikeMeatOrIngredient(t)) return true;
            var rot = t.TryGetComp<CompRottable>();
            if (rot != null && rot.Stage != RotStage.Fresh) return true;
            if (t is Apparel a && a.WornByCorpse) return true;
            if (t is MinifiedThing) return true;
            return false;
        }

        /// <summary>A work of art: a sculpture, a statue, anything the game counts as art or that carries an artwork.</summary>
        private static bool IsArt(Thing t) => t != null && (t.def.IsArt || t.TryGetComp<CompArt>() != null);

        /// <summary>
        /// What a god would be given from a stack in the stores: the thing itself; for a work of art packed away (minified), the
        /// art inside it; null for anything never offered. Of what is packed away only art is ever given, and never a place
        /// dedicated to a god: a packed table, a bed or a machine stays the colony's.
        /// </summary>
        public static Thing Offered(Thing t)
        {
            if (t == null) return null;
            if (t is MinifiedThing m)
            {
                var inner = m.InnerThing;
                if (!IsArt(inner) || Worship.Book?.ShrineOf(inner) != null) return null;
                return inner;
            }
            return NeverOffered(t) ? null : t;
        }

        /// <summary>The works of art the colony keeps packed away in its stores on this map.</summary>
        private static int ArtStored(Map map)
        {
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing))
                if (t is MinifiedThing m && t.Spawned && IsArt(m.InnerThing) && t.IsInAnyStorage()) n++;
            return n;
        }

        /// <summary>What an offering is called in the colony's words: the stack as the game labels it; a work of art by its own name and title.</summary>
        private static string LabelOf(Thing t, Thing given, int count)
        {
            if (given == null || given == t) return GenLabel.ThingLabel(t.def, t.Stuff, count);
            string title = given.TryGetComp<CompArt>() is CompArt art && art.Active ? art.Title : null;
            string label = given.LabelNoCount;
            return title.NullOrEmpty() ? label : "CC_Wsh_ArtTitled".Translate(label.Named("THING"), title.Named("TITLE")).Resolve();
        }

        /// <summary>The colony keeps enough of it that a gift doesn't hurt: three times what is given, and for medicine, meals, silver and components a store besides.</summary>
        private static bool Spare(Map map, ThingDef d, int count, int colonists)
        {
            int have = 0;
            var list = map.listerThings.ThingsOfDef(d);
            for (int i = 0; i < list.Count; i++) have += list[i].stackCount;
            int keep = count * 3;
            var k = Kind(d);
            if (k == OfferingKind.Medicine) keep = Math.Max(keep, 4 * colonists);
            else if (k == OfferingKind.Meal) keep = Math.Max(keep, 2 * colonists);
            else if (k == OfferingKind.Silver) keep = Math.Max(keep, 300);
            else if (k == OfferingKind.Component) keep = Math.Max(keep, 12);
            return have >= keep;
        }

        /// <summary>How many of a stack make a fair gift (WorshipMath.OfferingValueTarget), at least one, and never past the cap.</summary>
        private static int CountFor(Thing t, int colonists)
        {
            float unit = Mathf.Max(0.01f, t.MarketValue);
            float target = WorshipMath.OfferingValueTarget(colonists);
            int n = Mathf.Clamp(Mathf.RoundToInt(target / unit), 1, t.stackCount);
            while (n > 1 && unit * n > WorshipMath.OfferingValueCap(colonists)) n--;
            return n;
        }

        /// <summary>
        /// The best thing in the stores to offer this god now (and how many), for this carrier to reach: of the god's liking
        /// first (or of the demanded kind), spare, fresh, worth a gift and not a fortune.
        /// </summary>
        public static Thing Pick(Map map, God g, Pawn carrier, OfferingKind? only, out int count, out float fit)
        {
            count = 0;
            fit = 0f;
            if (map == null || g == null || carrier == null) return null;
            int colonists = Math.Max(1, map.mapPawns.FreeColonistsSpawnedCount);
            float cap = WorshipMath.OfferingValueCap(colonists);
            int art = -1;
            Thing best = null;
            float bestScore = 0f;
            foreach (var group in map.haulDestinationManager.AllGroupsListForReading)
            {
                foreach (var t in group.HeldThings)
                {
                    if (t == null || !t.Spawned || t.IsForbidden(Faction.OfPlayer)) continue;
                    var given = Offered(t);
                    if (given == null) continue;
                    var k = Kind(given.def);
                    if (only.HasValue && k != only.Value) continue;
                    float f = GodWorshipDef.Believed(g, k);
                    if (f <= 0f || f < 0.9f && g.kind != GodKind.Hunger && !only.HasValue) continue;
                    // Never anything precious to the colony unasked (OfferingGifts: components, medicine past herbal, what it can't make again).
                    if (OfferingGifts.Precious(given.def, map)) continue;
                    int n;
                    if (given != t)
                    {
                        // A work of art packed away: one piece, of the quality and worth a gift of art may be, while another stays.
                        if (art < 0) art = ArtStored(map);
                        int quality = given.TryGetQuality(out var q) ? (int)q : -1;
                        if (!WorshipMath.ArtGiven(quality, given.MarketValue, art, colonists)) continue;
                        n = 1;
                    }
                    else
                    {
                        if (t.MarketValue > cap || t.MarketValue * t.stackCount < WorshipMath.OfferingValueMin) continue;
                        n = CountFor(t, colonists);
                        if (!Spare(map, t.def, n, colonists)) continue;
                    }
                    float score = f * (0.8f + Rand.Value * 0.4f);
                    if (score <= bestScore) continue;
                    if (!carrier.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some, 1, n)) continue;
                    best = t;
                    bestScore = score;
                    count = n;
                    fit = f;
                }
            }
            return best;
        }

        /// <summary>
        /// The founding gift for a place being given to a god (the player, 6 December 2026: "the god's own kind of offering ...
        /// of real value"): the best thing in the stores of a kind its believers say it loves (GodPlacesMath.FoundingFit), as
        /// many as come to the founding worth (GodPlacesMath.FoundingWorth, by the colony's means and age) and at least half of
        /// it, spare, never anything precious to the colony; for this carrier to reach. Null when there is none.
        /// </summary>
        public static Thing PickFounding(Map map, God g, Pawn carrier, out int count, out float fit, out float worth)
        {
            count = 0;
            fit = 0f;
            worth = 0f;
            if (map == null || g == null) return null;
            int colonists = Math.Max(1, map.mapPawns.FreeColonistsSpawnedCount);
            float target = GodPlacesMath.FoundingWorth(colonists, map.wealthWatcher?.WealthTotal ?? 0f, (int)Ages.Ours);
            Thing best = null;
            float bestScore = 0f;
            foreach (var group in map.haulDestinationManager.AllGroupsListForReading)
            {
                foreach (var t in group.HeldThings)
                {
                    if (t == null || !t.Spawned || t.IsForbidden(Faction.OfPlayer)) continue;
                    var given = Offered(t);
                    if (given == null || given != t) continue;
                    var k = Kind(given.def);
                    float f = GodWorshipDef.Believed(g, k);
                    if (f < GodPlacesMath.FoundingFit && !(g.kind == GodKind.Hunger && f > 0f)) continue;
                    if (OfferingGifts.Precious(given.def, map)) continue;
                    float unit = Mathf.Max(0.01f, t.MarketValue);
                    int n = Mathf.Clamp(Mathf.RoundToInt(target / unit), 1, t.stackCount);
                    float value = unit * n;
                    if (!GodPlacesMath.FoundingEnough(value, target) || !Spare(map, t.def, n, colonists)) continue;
                    float score = f * Mathf.Min(1f, value / target) * (0.85f + Rand.Value * 0.3f);
                    if (score <= bestScore) continue;
                    if (carrier != null && !carrier.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some, 1, n)) continue;
                    best = t;
                    bestScore = score;
                    count = n;
                    fit = f;
                    worth = value;
                }
            }
            return best;
        }

        /// <summary>The founding gift carried by the place's keeper (else the one who asked, else whoever holds the god most), and what it is worth to the god when taken.</summary>
        private static void SendFounding(WorshipBook b, OfferingRecord o, Map map, God g)
        {
            var r = b.ShrineOf(o.shrine);
            var who = new List<Pawn>();
            if (r?.keeper != null) who.Add(r.keeper);
            if (o.asked != null) who.Add(o.asked);
            who.AddRange(GodPlaces.Holders(map, g).OrderByDescending(p => PawnGods.HoldOf(p, g)));
            foreach (var p in who.Distinct())
            {
                if (p == null || p.Map != map || !Worship.Ours(p) || p.DevelopmentalStage.Juvenile() || !WorshipJobs.Free(p, false)) continue;
                if (!p.CanReach(o.shrine, PathEndMode.Touch, Danger.Some)) continue;
                var t = PickFounding(map, g, p, out int count, out float fit, out float worth);
                if (t == null) continue;
                var def = WorshipJobs.Def(WorshipJobs.OfferJob);
                if (def == null) return;
                var job = JobMaker.MakeJob(def, t, o.shrine);
                job.count = count;
                if (!WorshipJobs.Start(p, job)) continue;
                o.carrier = p;
                o.thing = t;
                o.kind = Kind(t.def);
                o.label = LabelOf(t, t, count);
                o.plain = t.def.label;
                int quality = t.TryGetQuality(out var q) ? (int)q : -1;
                o.favour = WorshipMath.OfferingFavour(worth, fit, WorshipMath.NatureFit(g.nature, o.kind, quality, Rand.Value), Worship.IsHonoured(g, map), Worship.IsPriest(p));
                o.worth = worth;
                o.fit = fit;
                return;
            }
        }

        // ================= The day: who brings what =================

        /// <summary>The region's day: each place dedicated to a god that takes offerings may have one carried to it today (a demand always).</summary>
        public static void Daily(WorshipBook b, Map map, int now)
        {
            int planned = 0;
            int colonists = map.mapPawns.FreeColonistsSpawnedCount;
            if (colonists == 0) return;
            var priest = Worship.Priest(map);
            int devout = map.mapPawns.FreeColonistsSpawned.Count(p => Worship.Ours(p) && Worship.Devout(p));
            // The places that count (Shrines.Of): none is carried to a defiled place before it is cleansed.
            foreach (var s in Shrines.Of(map, null))
            {
                if (planned >= ADay) break;
                var g = Gods.ById(s.god);
                if (g == null || !GodWorshipDef.GiftsLeft(g)) continue;
                // One at a time at a place.
                if (b.offerings.Any(o => o != null && o.shrine == s.thing && o.fate == OfferingFate.Waiting)) continue;
                bool demanded = b.demands.Any(d => d != null && !d.done && !d.met && d.god == g.id && d.home == Gods.HomeKey(map));
                if (!demanded && !Rand.Chance(WorshipMath.OfferingChance(devout, priest != null, Worship.IsHonoured(g, map)))) continue;
                b.offerings.Add(new OfferingRecord { shrine = s.thing, god = g.id, home = Gods.HomeKey(map), chosen = now, demand = demanded });
                planned++;
            }
        }

        // ================= The hour: carrying, and the taking =================

        public static void Hourly(WorshipBook b, Map map, int now)
        {
            int key = Gods.HomeKey(map);
            foreach (var o in b.offerings.Where(x => x != null && x.home == key && x.fate == OfferingFate.Taken && !x.noticed).ToList())
                Notice(o, map, now);
            foreach (var o in b.offerings.Where(x => x != null && x.home == key && x.fate == OfferingFate.Waiting).ToList())
            {
                if (o.shrine == null || o.shrine.Destroyed || !o.shrine.Spawned)
                {
                    Forget(b, o, map);
                    continue;
                }
                if (!o.set)
                {
                    if (now - o.chosen > (o.precious ? OfferingGiftMath.PreciousPlanHours : PlanHours) * GenDate.TicksPerHour)
                    {
                        Forget(b, o, map);
                        continue;
                    }
                    if (o.carrier == null) Send(b, o, map);
                    continue;
                }
                if ((o.thing == null || o.thing.Destroyed) && OfferingWays.Eaten(o, Gods.ById(o.god)))
                {
                    // Tamiu's cat came at dawn and ate it: her taking, seen.
                    var at = o.cat != null && o.cat.Spawned ? o.cat.Position : o.shrine.Position;
                    o.thing = null;
                    Settle(b, o, map, OfferingFate.Taken, at, false, "Seen", "", "");
                    continue;
                }
                if (o.thing == null || o.thing.Destroyed)
                {
                    // Gone from the place before the god took it: eaten where it lay, or carried off.
                    Settle(b, o, map, o.kind == OfferingKind.Meal || o.kind == OfferingKind.Plant || o.kind == OfferingKind.Meat || o.kind == OfferingKind.Fish ? OfferingFate.Animal : OfferingFate.Passerby);
                    continue;
                }
                if (!o.thing.Spawned)
                {
                    // In the mouth of Tamiu's cat, sent to eat it: told once she has.
                    if (OfferingWays.Eaten(o, Gods.ById(o.god)) && o.thing.ParentHolder is Pawn_CarryTracker carry && carry.pawn == o.cat) continue;
                    // In someone's pack: a passer-by took it with them.
                    Settle(b, o, map, OfferingFate.Passerby);
                    continue;
                }
                Look(b, o, map, now);
            }
        }

        // ================= Noticed by day =================

        /// <summary>
        /// An offering gone in the night is noticed by day (WorshipMath.Notices): by the first of the colony's people who passes
        /// near the place and can see it, else, from mid-morning, by its carrier or one who holds the god, who walks over to look
        /// (WorshipJobs.LookJob). Let go once the days for it are past.
        /// </summary>
        private static void Notice(OfferingRecord o, Map map, int now)
        {
            var shrine = o.shrine;
            float days = (now - Math.Max(0, o.placed)) / (float)GenDate.TicksPerDay;
            if (shrine == null || !shrine.Spawned || shrine.Map != map || Gods.ById(o.god) == null || days > WorshipMath.NoticeDays + 1)
            {
                o.noticed = true;
                // Nobody saw it go nor found the place empty: the book has it gone, and nobody saw.
                var lg = Gods.ById(o.god);
                if (lg != null) Gift(o, lg, map, "Unseen", null);
                return;
            }
            int hour = GenLocalDate.HourOfDay(map);
            if (!WorshipMath.Notices(hour, days)) return;
            foreach (var p in map.mapPawns.FreeColonistsSpawned)
            {
                if (!Worship.Ours(p) || !HeartActs.Safe(p, null) || p.Drafted) continue;
                if (!p.Position.InHorDistOf(shrine.Position, WorshipMath.NoticeRange) || !GenSight.LineOfSight(p.Position, shrine.Position, map, true)) continue;
                Noticed(p, shrine);
                return;
            }
            if (hour < 9) return;
            // Nobody passed: someone goes to look, once at a time.
            if (map.mapPawns.FreeColonistsSpawned.Any(p => p.CurJobDef?.defName == WorshipJobs.LookJob && p.CurJob.targetA.Thing == shrine)) return;
            var g = Gods.ById(o.god);
            var who = new List<Pawn>();
            if (o.carrier != null) who.Add(o.carrier);
            who.AddRange(map.mapPawns.FreeColonistsSpawned.Where(p => Worship.GodOf(p) == g).OrderByDescending(Worship.Devout));
            foreach (var p in who.Distinct())
            {
                if (p == null || p.Map != map || !Worship.Ours(p) || p.DevelopmentalStage.Baby() || Worship.Scoffer(p) && p != o.asked || !WorshipJobs.Free(p)) continue;
                if (!p.CanReach(shrine, PathEndMode.Touch, Danger.Some)) continue;
                if (WorshipJobs.Start(p, WorshipJobs.At(WorshipJobs.LookJob, shrine, Rand.Range(180, 300)))) return;
            }
        }

        /// <summary>
        /// Someone sees the place empty where an offering lay: they stop and look, a small light settles on it (none for a
        /// scoffer), and they say in one sentence whose doing they take it for: the god they hold, the place's god as some say,
        /// or, for a scoffer, a fox. Theirs to say, never the god's.
        /// </summary>
        public static void Noticed(Pawn p, Thing shrine)
        {
            var b = Worship.Book;
            var o = b?.offerings.LastOrDefault(x => x != null && x.shrine == shrine && x.fate == OfferingFate.Taken && !x.noticed);
            if (o == null || p == null) return;
            o.noticed = true;
            var g = Gods.ById(o.god);
            if (g == null) return;
            bool scoffer = Worship.Scoffer(p);
            p.rotationTracker?.FaceTarget(shrine);
            bool mine = Worship.GodOf(p) == g;
            // What they see where it lay, in the god's own way's words (a sapling, black soil, a warm floor), else the shared ones.
            string line = OfferingWays.NoticedLine(p, g, mine) ?? Worship.Line("Rimfolk_Pool_Worship_Noticed", p, g, null, mine ? "mine" : "theirs");
            if (!line.NullOrEmpty()) Speech.Say(p, line);
            if (!scoffer) Worship.Glow(shrine.Map, shrine.Position, g);
            // What they found where it lay, for their own belief in the god of the place (Gods/Belief/PawnGods.cs).
            if (!scoffer) PawnGods.SawTaken(p, g);
            // The colony's book: the place found empty, and by whom; then what it does to whoever found it, and what follows on
            // the map with the gift's worth (Gods/Touch/GodTouch.cs).
            var gift = Gift(o, g, shrine.Map, "Found", new List<Pawn> { p });
            GodTouch.Taken(g, shrine.Map, shrine.Position, new[] { p }, gift);
        }

        private static void Forget(WorshipBook b, OfferingRecord o, Map map)
        {
            if (o.thing != null && o.thing.Spawned && o.set) o.thing.SetForbidden(false, false);
            b.offerings.Remove(o);
            // A gift the colony said yes to that nobody could carry stays in the stores, and the one who asked is told so.
            var g = Gods.ById(o.god);
            if (o.precious && !o.set && g != null && map != null && o.want != null)
                Tell.Minor(NewsKind.Colony, Importance.Flavor, map, "CC_GodGift_NotCarried".Translate((o.asker?.LabelShort ?? "CC_GodLore_Someone".Translate().ToString()).Named("PAWN"),
                    o.want.label.Named("THING"), Worship.ShrineOf(g).Named("PLACE")).Resolve(), null);
        }

        /// <summary>A gift the colony said yes to (OfferingGifts): carried at once by whoever is free for it, the one who asked first.</summary>
        internal static void Carry(WorshipBook b, OfferingRecord o, Map map)
        {
            if (b == null || o == null || map == null || o.set || o.carrier != null) return;
            Send(b, o, map);
        }

        /// <summary>
        /// A gift's fate as the colony knows it: set down in its book (GodLore.Gave: what, by whom, where, what became of it and
        /// who found or saw it), and what follows its taking needs (its worth, its fit, precious or not, its line in the book).
        /// </summary>
        private static TakenGift Gift(OfferingRecord o, God g, Map map, string fate, List<Pawn> saw)
        {
            string who = saw == null ? null : TextUtil.JoinAnd(saw.Where(x => x != null).Select(x => x.LabelShort).Distinct().Take(4).ToList());
            var lore = GodLore.Gave(g, map, o.label, o.plain, o.carrier?.LabelShort, fate, who.NullOrEmpty() ? null : who, o.precious);
            return new TakenGift { worth = o.worth, fit = o.fit, precious = o.precious, label = o.label, lore = lore };
        }

        /// <summary>Someone free carries the planned offering: the priest first, else whoever holds the god (the dreamer of a demand first), else the devout.</summary>
        private static void Send(WorshipBook b, OfferingRecord o, Map map)
        {
            var g = Gods.ById(o.god);
            if (g == null) return;
            if (o.precious)
            {
                SendPrecious(o, map, g);
                return;
            }
            if (o.founding)
            {
                SendFounding(b, o, map, g);
                return;
            }
            var demand = o.demand ? b.demands.FirstOrDefault(d => d != null && !d.done && !d.met && d.god == g.id && d.home == o.home) : null;
            var who = new List<Pawn>();
            // The one the council asked (a scoffer set to carry it), first; else the dreamer of a demand, the priest, the devout.
            if (o.asked != null) who.Add(o.asked);
            if (demand?.dreamer != null) who.Add(demand.dreamer);
            var priest = Worship.Priest(map);
            if (priest != null) who.Add(priest);
            who.AddRange(map.mapPawns.FreeColonistsSpawned.Where(p => Worship.GodOf(p) == g).OrderByDescending(Worship.Devout));
            foreach (var p in who.Distinct())
            {
                if (p == null || p.Map != map || !Worship.Ours(p) || p.DevelopmentalStage.Baby() || Worship.Scoffer(p) && p != o.asked || !WorshipJobs.Free(p)) continue;
                if (!p.CanReach(o.shrine, PathEndMode.Touch, Danger.Some)) continue;
                var t = Pick(map, g, p, demand != null ? demand.kind : (OfferingKind?)null, out int count, out float fit);
                if (t == null) continue;
                var def = WorshipJobs.Def(WorshipJobs.OfferJob);
                if (def == null) return;
                var job = JobMaker.MakeJob(def, t, o.shrine);
                job.count = count;
                if (!WorshipJobs.Start(p, job)) continue;
                var given = Offered(t) ?? t;
                o.carrier = p;
                o.thing = t;
                o.kind = Kind(given.def);
                o.label = LabelOf(t, given, count);
                int quality = given.TryGetQuality(out var q) ? (int)q : -1;
                float worth = given.MarketValue * count;
                o.favour = WorshipMath.OfferingFavour(worth, fit, WorshipMath.NatureFit(g.nature, o.kind, quality, Rand.Value), Worship.IsHonoured(g, map),
                    Worship.IsPriest(p));
                o.worth = worth;
                o.fit = fit;
                o.plain = given.def.label;
                return;
            }
            // The god asked in a dream for a kind of thing, and only something precious of that kind is left: its dreamer asks the colony.
            var asker = demand?.dreamer ?? who.FirstOrDefault();
            if (demand != null && asker != null && Pick(map, g, asker, demand.kind, out _, out _) == null)
                OfferingGifts.AskForDemand(b, map, g, demand);
        }

        /// <summary>
        /// A precious gift the colony said yes to: carried by the one who asked (else the priest, else one who holds the god),
        /// from the largest stack of it they can reach, for half again the favour of an everyday gift of its worth.
        /// </summary>
        private static void SendPrecious(OfferingRecord o, Map map, God g)
        {
            var who = new List<Pawn>();
            if (o.asker != null) who.Add(o.asker);
            var priest = Worship.Priest(map);
            if (priest != null) who.Add(priest);
            who.AddRange(map.mapPawns.FreeColonistsSpawned.Where(p => Worship.GodOf(p) == g).OrderByDescending(Worship.Devout));
            foreach (var p in who.Distinct())
            {
                if (p == null || p.Map != map || !Worship.Ours(p) || p.DevelopmentalStage.Baby() || Worship.Scoffer(p) || !WorshipJobs.Free(p, false)) continue;
                if (!p.CanReach(o.shrine, PathEndMode.Touch, Danger.Some)) continue;
                var t = OfferingGifts.Stack(map, o.want, p, o.wantCount, out int count);
                if (t == null) continue;
                var def = WorshipJobs.Def(WorshipJobs.OfferJob);
                if (def == null) return;
                var job = JobMaker.MakeJob(def, t, o.shrine);
                job.count = count;
                if (!WorshipJobs.Start(p, job)) continue;
                o.carrier = p;
                o.thing = t;
                o.kind = Kind(t.def);
                o.label = LabelOf(t, t, count);
                o.plain = t.def.label;
                float fit = GodWorshipDef.Believed(g, o.kind);
                int quality = t.TryGetQuality(out var q) ? (int)q : -1;
                float worth = t.MarketValue * count;
                o.favour = WorshipMath.OfferingFavour(worth, fit, WorshipMath.NatureFit(g.nature, o.kind, quality, Rand.Value), Worship.IsHonoured(g, map), Worship.IsPriest(p))
                           * OfferingGiftMath.PreciousFavour;
                o.worth = worth;
                o.fit = fit;
                return;
            }
        }

        /// <summary>The god of an offering being carried (for the job's report).</summary>
        public static God GodOf(Thing t, Thing shrine)
        {
            var b = Worship.Book;
            var o = b?.offerings.FirstOrDefault(x => x != null && x.fate == OfferingFate.Waiting && (x.thing == t && t != null || x.shrine == shrine && !x.set));
            return o != null ? Gods.ById(o.god) : Shrines.GodAt(shrine);
        }

        /// <summary>The carrier gave up on the way (danger, a need): the offering waits for another.</summary>
        public static void Dropped(Pawn p, Thing t)
        {
            var b = Worship.Book;
            var o = b?.offerings.FirstOrDefault(x => x != null && !x.set && x.carrier == p);
            if (o == null) return;
            o.carrier = null;
            o.thing = null;
        }

        /// <summary>A free cell beside the place to set an offering on: standable, empty, not a stockpile's, reachable; the one in front first.</summary>
        public static IntVec3 DropCell(Thing shrine, Pawn p)
        {
            var map = shrine.Map;
            IntVec3 best = IntVec3.Invalid;
            float bestD = float.MaxValue;
            foreach (var c in GenAdj.CellsAdjacent8Way(shrine))
            {
                if (!c.InBounds(map) || !c.Standable(map) || c.GetFirstItem(map) != null || c.GetSlotGroup(map) != null) continue;
                if (c.GetEdifice(map) != null && !(c.GetEdifice(map) is Building_Door) && c.GetEdifice(map).def.passability != Traversability.Standable) continue;
                if (!p.CanReach(c, PathEndMode.OnCell, Danger.Some)) continue;
                float d = c.DistanceToSquared(p.Position) - (shrine.def.hasInteractionCell && c == shrine.InteractionCell ? 1000f : 0f);
                if (d >= bestD) continue;
                best = c;
                bestD = d;
            }
            return best;
        }

        /// <summary>The offering is set down at the place: left forbidden, a word to the god, and the carrier's small moment.</summary>
        public static void Placed(Pawn p, Thing lying, Thing shrine)
        {
            var b = Worship.Book;
            var o = b?.offerings.FirstOrDefault(x => x != null && !x.set && x.carrier == p && x.shrine == shrine);
            if (o == null || lying == null) return;
            o.thing = lying;
            o.set = true;
            o.placed = Worship.Now;
            lying.SetForbidden(true, false);
            // Something left there tends the place (GodPlaces: its upkeep).
            GodPlaces.Tend(shrine);
            var g = Gods.ById(o.god);
            // Why they bring this, in one sentence: every kind of thing has its words, and each god's own for what its people give it.
            string words = Worship.Line("Rimfolk_Pool_Worship_Offer", p, g, null, "offer:" + o.kind.ToString().ToLowerInvariant(), o.demand ? "demand" : null,
                o.precious ? "precious" : null);
            if (!words.NullOrEmpty()) Speech.Say(p, words);
            Worship.PriestLight(p, shrine.Position);
            // With Quiet Wonders: glints off silver or gold as it is set down, embers rising where it is laid on a lit fire (Gods/QWGodFx.cs).
            QWGodFx.Laid(lying, shrine, o.kind == OfferingKind.Silver);
            CouncilGameComponent.GiveThought(p, o.precious ? OfferingGiftsDefOf.Rimfolk_Worship_OfferedPrecious : WorshipDefOf.Rimfolk_Worship_Offered);
            // The carrier's own belief in the god it was for (Gods/Belief/PawnGods.cs).
            PawnGods.Offered(p, g);
            // The place keeps what was left last, by whom and with what words, for its inspect line.
            var s = b.ShrineOf(shrine);
            if (s != null)
            {
                s.lastWhat = o.label;
                s.lastBy = p.LabelShort;
                s.lastWords = words;
                s.lastAt = o.placed;
                s.lastFate = OfferingFate.Waiting;
            }
            // The colony's book: what was left, and by whom.
            if (g != null)
                Worship.Witness(g, shrine.Map, GodActKind.Favour, "CC_Wsh_Book_Offered".Translate(p.LabelShort.Named("PAWN"), (o.label ?? "?").Named("WHAT"),
                    Worship.ShrineOf(g).Named("SHRINE")).Resolve(), shrine.Position);
        }

        // ================= The taking =================

        private static void Look(WorshipBook b, OfferingRecord o, Map map, int now)
        {
            var g = Gods.ById(o.god);
            if (g == null)
            {
                Forget(b, o, map);
                return;
            }
            float hours = (now - o.placed) / (float)GenDate.TicksPerHour;
            int hour = GenLocalDate.HourOfDay(map);
            var way = OfferingWays.Of(g);
            // Its own way's signs while it waits (Hush's frost forming, Helios's noon light), and a cat sent at dawn that never came.
            OfferingWays.Before(o, map, g, way, hour, hours);
            if (o.stage == 1 && way == OfferingWay.Cat)
            {
                if (hour > 7) Take(b, o, map, false, way, true);
                return;
            }
            // Let go back to the colony: Helios's still there at dusk, Ducat's with nobody to give it to, Selene's after a dark week.
            if (OfferingWayMath.LetGo(way, hour, hours))
            {
                Settle(b, o, map, OfferingFate.Returned, o.thing.Position, false, "Returned");
                return;
            }
            // Gone by morning, as the gods are felt (each god in its own way and hour); before everyone's eyes in a breath of
            // light when the god is drawn near enough to show itself (the same for this offering at every look) and someone of
            // the colony is there to see it.
            bool plain = GodWorshipDef.TakesOfferings(g) && GodNearMath.Plain(GodNear.Of(g, map), Rand.ValueSeeded(o.chosen ^ (o.god * 7919)))
                         && GodWorld.Witnessed(map, o.thing.Position) && GodTouch.PlainTakingAllowed(g, map);
            if (OfferingWayMath.TakesNow(way, plain, hour, hours, GodsOnMapMath.MoonLight(GodOmens.MoonTonight), OfferingWays.BearerHere(way, map)))
                Take(b, o, map, plain, way, false);
        }

        /// <summary>Dev mode: the god takes it now in its own way, whatever the hour (Helios's let go, as at dusk).</summary>
        internal static void TakeNow(WorshipBook b, OfferingRecord o, Map map)
        {
            var g = Gods.ById(o.god);
            var way = OfferingWays.Of(g);
            if (way == OfferingWay.Never) Settle(b, o, map, OfferingFate.Returned, o.thing.Position, false, "Returned");
            else Take(b, o, map, false, way, false);
        }

        /// <summary>
        /// The god takes it in its own way (OfferingWays.Take: a sapling where it lay, a crack, black soil, given to a visitor...),
        /// with its sign as plainly as it acted, and the favour; or, for Tamiu's cat sent to eat it, once she has.
        /// </summary>
        private static void Take(WorshipBook b, OfferingRecord o, Map map, bool plain, OfferingWay way, bool late)
        {
            var cell = o.thing.Position;
            var g = Gods.ById(o.god);
            if (late) o.stage = 2;
            string variant = OfferingWays.Take(o, map, g, way, cell, plain, out string extra, out string extra2);
            if (variant == null) return;
            o.thing = null;
            Settle(b, o, map, OfferingFate.Taken, cell, plain, variant, extra, extra2);
        }

        private static void Settle(WorshipBook b, OfferingRecord o, Map map, OfferingFate fate, IntVec3 cell = default, bool plain = false, string variant = null, string extra = "",
            string extra2 = "")
        {
            var g = Gods.ById(o.god);
            var way = OfferingWays.Of(g);
            o.fate = fate;
            // Seen going (plainly, or a cat eating it, a visitor given it), or the kind of way nobody notices gone: nobody needs to notice it later.
            o.noticed = fate != OfferingFate.Taken || plain || OfferingWayMath.SeenGoing(variant) || !OfferingWayMath.NoticedByDay(way);
            var s = b.ShrineOf(o.shrine);
            if (s != null && s.lastAt == o.placed) s.lastFate = fate;
            if (g == null) return;
            if (!cell.IsValid || cell == default) cell = o.shrine?.Position ?? IntVec3.Invalid;
            if ((fate == OfferingFate.Spoiled || fate == OfferingFate.Returned) && o.thing != null && o.thing.Spawned) o.thing.SetForbidden(false, false);
            // What rots at the Soft Mother's place is hers in full (her worship def: spoiledIsTaken); what goes back to the
            // stores is nothing to a god whose gifts must go on (givenAway: Ducat).
            var own = GodWorshipDef.For(g);
            bool rotIsTaking = own?.spoiledIsTaken ?? false;
            float share = fate == OfferingFate.Spoiled ? (rotIsTaking ? 1f : 0.5f)
                : fate == OfferingFate.Returned ? (own?.givenAway == true ? 0f : OfferingWayMath.ReturnedShare(way)) : 1f;
            string place = Worship.ShrineOf(g);
            string what = o.label ?? "?";
            string why = "CC_Wsh_Why_Offering".Translate(what.Named("WHAT"), place.Named("SHRINE")).Resolve();
            Worship.Favour(g, map, o.favour * share, why, FavourSource.Offering);
            // The god's own way's words where it has them (OfferingWays.Key: CC_Wsh_Taken_Way_Sapling_Felt...), else the shared ones.
            string key = (fate == OfferingFate.Taken || fate == OfferingFate.Returned) && variant != null ? OfferingWays.Key(way, variant) : null;
            bool ownWords = key != null;
            key ??= "CC_Wsh_Taken_" + fate + (fate == OfferingFate.Taken ? "_" + Worship.Step(plain) : "");
            string text = key.Translate(what.Named("WHAT"), place.Named("SHRINE"), Worship.Called(g).Named("GOD"), (o.carrier?.LabelShort ?? "?").Named("PAWN"),
                (extra ?? "").Named("EXTRA"), (extra2 ?? "").Named("FACTION")).Resolve();
            if (fate == OfferingFate.Taken && plain)
            {
                // Before everyone's eyes: the god's moment, a month apart at most at a home (GodTouch.PlainTakingAllowed), and what
                // follows it, with the gift's worth (and the colony's book, taken before whose eyes).
                GodTouch.Coming(g, map, Gift(o, g, map, "Plain", Gods.Witnesses(map, cell)));
                Worship.Sign(g, map, cell, PresenceKind.Act, "CC_Wsh_Taken_Title".Translate(place.Named("SHRINE")).Resolve(), text, new LookTargets(cell, map), false, GodActKind.Act, true,
                    "taken");
                GodTouch.PlainTaken(g, map);
                // A tale of the game's, for the colony's art (Things/ArtTales.cs): the gift taken, by one who saw it.
                ArtTales.Record(ArtTales.OfferingTaken, Gods.Witnesses(map, cell).FirstOrDefault() ?? o.carrier, null, ArtTales.GodWords(g, map), what);
            }
            else
            {
                // The shared way leaves a small light where it lay; a god's own way leaves its own sign (made as it took it).
                if (fate == OfferingFate.Taken && !ownWords) Worship.Glow(map, cell, g);
                Tell.FromGod(NewsKind.Colony, map, text, o.shrine != null && o.shrine.Spawned ? new LookTargets(o.shrine) : null);
                Worship.Witness(g, map, GodActKind.Favour, text, cell);
                // Seen going (a cat eating it, given to a visitor), or its own way noticed at once: the book has it, and what
                // follows comes now with the gift's worth; else once someone finds the place empty by day (Noticed). Gone some
                // other way (eaten, carried off, back to the stores): the book has that.
                if (fate == OfferingFate.Taken && o.noticed)
                    GodTouch.Taken(g, map, cell, null, Gift(o, g, map, way == OfferingWay.Given ? "Given" : "Seen", Gods.Witnesses(map, cell)));
                else if (fate != OfferingFate.Taken) Gift(o, g, map, fate.ToString(), null);
            }
            // A demand in a dream met.
            if (o.demand) GodDreams.Met(b, g, map, o);
            // A scoffer near a believer has something to say about it.
            if (fate == OfferingFate.Taken) FaithHeart.Witnessed(map, g, cell);
        }
    }
}
