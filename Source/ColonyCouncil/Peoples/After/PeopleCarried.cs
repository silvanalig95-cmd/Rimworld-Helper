using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using static ColonyCouncil.PeopleLateMath;

namespace ColonyCouncil
{
    /// <summary>
    /// Their gifts carried through life (docs/content-B1-proposals.md, proposal 13): a people's gift that stays with one of
    /// the colony (the order's limb, the enclave's and the vault's surgery, the Lattice's mechlink and link, the herders'
    /// beast, the Mossborn's tree, the Helix Works' genes) is kept here with who carries it and from whom. Their people's
    /// next visitor, of any event, asks after it when the colonist is on the map (the colonist walks over if need be) and
    /// the colonist answers by their mood; again at most once a year. When it is lost (the beast dead, the part gone, the
    /// tree cut down), their people hear of it at their next visit and say one line, with a message. The colonist's Story
    /// tab shows each gift in the people's colour, with their icon.
    /// </summary>
    public static class PeopleCarried
    {
        private static int Now => Find.TickManager.TicksGame;

        public const string Pool = "Rimfolk_Pool_GiftCarried";

        private static PeopleAfterBook Book => PeopleAfterBook.Instance;

        // ================= Noted when given =================

        /// <summary>A part of the body fitted or put in by a people (the hediff on them now).</summary>
        public static void Body(string kind, Pawn on, Faction f, HediffDef hediff)
        {
            if (hediff == null || on?.health?.hediffSet == null || !on.health.hediffSet.hediffs.Any(h => h.def == hediff)) return;
            Keep(kind, on, f, PeopleLateMath.Body, hediff.label, Find.ActiveLanguageWorker.WithDefiniteArticle(hediff.label),
                Find.ActiveLanguageWorker.WithIndefiniteArticle(hediff.label), -1, hediff.defName);
        }

        /// <summary>A beast a people handed to the colonist, bonded to them.</summary>
        public static void Beast(string kind, Pawn on, Faction f, Pawn beast)
        {
            if (beast == null) return;
            string kindLabel = beast.KindLabel;
            string name = beast.Name?.ToStringShort;
            bool named = !name.NullOrEmpty();
            Keep(kind, on, f, PeopleLateMath.Beast, named ? name : kindLabel, named ? name : Find.ActiveLanguageWorker.WithDefiniteArticle(kindLabel),
                named ? "CC_Carried_BeastNamed".Translate(name.Named("NAME"), kindLabel.Named("BEAST")).Resolve() : Find.ActiveLanguageWorker.WithIndefiniteArticle(kindLabel),
                beast.thingIDNumber, null);
        }

        /// <summary>A tree a people planted with the colonist (connected to them), or a patch of healroot sown (<paramref name="tree"/> null).</summary>
        public static void Tree(string kind, Pawn on, Faction f, Thing tree, ThingDef sown)
        {
            if (tree != null)
            {
                string label = tree.def.label;
                Keep(kind, on, f, PeopleLateMath.Tree, label, Find.ActiveLanguageWorker.WithDefiniteArticle(label), Find.ActiveLanguageWorker.WithIndefiniteArticle(label),
                    tree.thingIDNumber, tree.def.defName);
                return;
            }
            if (sown == null) return;
            string patch = "CC_Carried_Patch".Translate(sown.label.Named("THING")).Resolve();
            Keep(kind, on, f, PeopleLateMath.Tree, patch, Find.ActiveLanguageWorker.WithDefiniteArticle(patch), Find.ActiveLanguageWorker.WithIndefiniteArticle(patch), -1, null);
        }

        /// <summary>A gene a people took out of the colonist.</summary>
        public static void GeneOut(string kind, Pawn on, Faction f, GeneDef gene)
        {
            if (gene == null) return;
            string the = "CC_Carried_Gene".Translate(gene.label.Named("THING")).Resolve();
            Keep(kind, on, f, PeopleLateMath.GeneOut, "CC_Carried_GeneOutTag".Translate(gene.label.Named("THING")).Resolve(), the, the, -1, gene.defName);
        }

        /// <summary>A kind's genes a people wrote into the colonist.</summary>
        public static void Xeno(string kind, Pawn on, Faction f, XenotypeDef xenotype)
        {
            if (xenotype == null) return;
            string a = Find.ActiveLanguageWorker.WithIndefiniteArticle(xenotype.label);
            Keep(kind, on, f, PeopleLateMath.Xeno, "CC_Carried_XenoTag".Translate(xenotype.label.Named("THING")).Resolve(), a, a, -1, xenotype.defName);
        }

        private static void Keep(string kind, Pawn on, Faction f, string group, string label, string said, string story, int thing, string def)
        {
            var book = Book;
            if (book == null || on == null || on.Dead || !on.IsColonist || f == null || f.IsPlayer || kind.NullOrEmpty()) return;
            try
            {
                KeepGift(book.carried, new GiftCarried
                {
                    kind = kind, group = group, colonist = on.thingIDNumber, faction = f.loadID, label = label, said = said, story = story,
                    thing = thing, def = def, since = Now
                });
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a people's gift kept", e);
            }
        }

        // ================= Lost =================

        /// <summary>
        /// Whether the gift is gone, as the game has it now: a part of the body no longer on them; the beast dead, sold, or no
        /// longer the colony's or with it (<paramref name="how"/> says which, PeopleLateMath.BeastLoss); the tree no longer
        /// standing on any of the maps. Genes and a healroot patch are never lost here. Without <paramref name="everyone"/> (the
        /// Story tab, drawn every frame) a beast is looked for only among the colonist's bonds, and one not found there is not
        /// taken as lost until the hour's look, which searches the world.
        /// </summary>
        public static bool LostNow(GiftCarried g, Pawn c, out string how, Func<List<Pawn>> everyone = null)
        {
            how = null;
            if (g == null || c == null || !Losable(g.group, g.thing, g.def)) return false;
            switch (g.group)
            {
                case PeopleLateMath.Body:
                    return c.health?.hediffSet != null && !c.health.hediffSet.hediffs.Any(h => h.def?.defName == g.def);
                case PeopleLateMath.Beast:
                    var beast = c.relations?.DirectRelations.FirstOrDefault(r => r.def == PawnRelationDefOf.Bond && r.otherPawn?.thingIDNumber == g.thing)?.otherPawn;
                    if (beast == null && everyone == null) return false;
                    beast ??= everyone().FirstOrDefault(b => b != null && b.thingIDNumber == g.thing);
                    how = PeopleLateMath.BeastLoss(beast != null, beast?.Dead ?? false, beast?.Faction == Faction.OfPlayer, beast != null && WithColony(beast));
                    return how != null;
                case PeopleLateMath.Tree:
                    var def = DefDatabase<ThingDef>.GetNamedSilentFail(g.def ?? "");
                    if (def == null) return false;
                    foreach (var map in Find.Maps)
                        if (map.listerThings.ThingsOfDef(def).Any(t => t.thingIDNumber == g.thing)) return false;
                    return true;
            }
            return false;
        }

        /// <summary>The colony's beast is with it: on one of its maps (or held there), in a caravan or a transporter, or lent out.</summary>
        private static bool WithColony(Pawn b)
        {
            if (b.MapHeld != null) return true;
            switch (Find.WorldPawns.GetSituation(b))
            {
                case WorldPawnSituation.CaravanMember:
                case WorldPawnSituation.InTravelingTransportPod:
                case WorldPawnSituation.Teleporting:
                case WorldPawnSituation.Borrowed:
                case WorldPawnSituation.ReservedByQuest:
                    return true;
            }
            return false;
        }

        /// <summary>A beast sold to a trader or a town (Pawn.PreTraded): a people's gift among them is lost, as sold.</summary>
        public static void Sold(Pawn beast)
        {
            var book = Book;
            if (book == null || beast == null || book.carried.Count == 0) return;
            for (int i = 0; i < book.carried.Count; i++)
            {
                var g = ParseGift(book.carried[i]);
                if (g == null || g.group != PeopleLateMath.Beast || g.thing != beast.thingIDNumber || g.state != Carried) continue;
                g.state = LostUntold;
                g.lost = PeopleLateMath.LostSold;
                book.carried[i] = GiftEntry(g);
            }
        }

        // ================= Their people ask after it =================

        /// <summary>
        /// The hour (PeopleAfter.Hourly): for a gift whose people have someone at the colony, a loss they hear of now and say
        /// one line about, or a question after it when it is time (the colonist walks over to them if no moment comes).
        /// </summary>
        public static void Hourly(int now)
        {
            var book = Book;
            if (book == null || book.carried.Count == 0) return;
            List<Pawn> alive = null, everyone = null;
            for (int i = book.carried.Count - 1; i >= 0; i--)
            {
                var g = ParseGift(book.carried[i]);
                if (g == null)
                {
                    book.carried.RemoveAt(i);
                    continue;
                }
                if (g.state == LostTold) continue;
                var f = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(q => q.loadID == g.faction);
                if (f == null || f.defeated)
                {
                    book.carried.RemoveAt(i);
                    continue;
                }
                // A loss is noted within the hour it happens, so how it was lost is read while the beast (or its body) is
                // still to be found; their people hear of it at their next visit, not before.
                if (g.state == Carried && Losable(g.group, g.thing, g.def))
                {
                    alive ??= PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToList();
                    var had = alive.FirstOrDefault(p => p.thingIDNumber == g.colonist);
                    if (had != null && LostNow(g, had, out string how, () => everyone ??= PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead))
                    {
                        g.state = LostUntold;
                        g.lost = how;
                        book.carried[i] = GiftEntry(g);
                    }
                }
                var x = PeopleAfter.VisitorOf(f, out var map);
                if (x == null) continue;
                alive ??= PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToList();
                var c = alive.FirstOrDefault(p => p.thingIDNumber == g.colonist);
                // No longer one of the colony's living: nothing to ask after.
                if (c == null)
                {
                    book.carried.RemoveAt(i);
                    continue;
                }
                string key = "gift|" + g.Key;
                if (Together.Waiting(key)) continue;
                try
                {
                    bool here = c.Spawned && c.Map == map;
                    if (g.state == LostUntold)
                    {
                        var gift = g;
                        // together: told to the colonist when the two are together (they walk over if need be), or with them
                        // away, to whoever of the colony is beside the visitor.
                        if (here) Together.When(key, c, x, () => Lost(gift, c, x, true), AskHours, AskSeekHours);
                        else Together.WhenInCompany(key, x, with => Lost(gift, c, x, false, with), AskHours);
                        continue;
                    }
                    if (here && MayAsk(now, g.since, g.asked) && c.needs?.mood != null)
                    {
                        var gift = g;
                        // together: asked when the two are together, the colonist walking over to them if need be (seekAfter).
                        Together.When(key, c, x, () => Ask(gift, c, x), AskHours, AskSeekHours);
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("a people's gift asked after", e);
                }
            }
        }

        /// <summary>Their visitor asks after the gift and the colonist answers by their mood; a warm word between them.</summary>
        private static void Ask(GiftCarried g, Pawn c, Pawn x)
        {
            var book = Book;
            if (book == null || g == null || c == null || x == null) return;
            g.asked = Now;
            if (!PutGift(book.carried, g)) return;
            string ask = Flavor.FromPool(Pool, x, null, null, AskTag(g.group));
            string answer = Flavor.FromPool(Pool, c, null, null, AnswerTag(g.group, c.needs?.mood?.CurLevelPercentage ?? 0.5f));
            if (ask.NullOrEmpty()) return;
            // together: Together.When fired this with the two together; the question and the answer said in turn, the answer
            // once the question has been read (OutsiderTalk's scenes: not saved, dropped when the two part).
            OutsiderTalk.Play(c, x, new List<(bool, string)>
            {
                (false, ask.Formatted(c.Named("FRIEND"), g.said.Named("THING")).Resolve()),
                (true, answer.NullOrEmpty() ? null : answer.Formatted(x.Named("FRIEND"), g.said.Named("THING")).Resolve())
            });
            Outsiders.Remember(c, x, OutsiderAct.Chat, null, PeopleOnlookMath.TalkRegard, PeopleOnlookMath.TalkWarmth, setLast: false);
        }

        /// <summary>Their visitor heard the gift is lost: one line to the colonist, or to whoever is beside them of the colony; told.</summary>
        private static void Lost(GiftCarried g, Pawn c, Pawn x, bool toThem, Pawn with = null)
        {
            var book = Book;
            if (book == null || g == null || c == null || x == null) return;
            g.state = LostTold;
            if (!PutGift(book.carried, g)) return;
            var f = x.Faction;
            string how = HowLost(g);
            string line = Flavor.FromPool(Pool, x, null, null, LostTag(g.group, toThem, how));
            // together: Together.When or WhenInCompany fired this with the two together.
            if (!line.NullOrEmpty()) Speech.Say(x, line.Formatted(c.LabelShort.Named("FRIEND"), g.said.Named("THING")).Resolve(), toThem ? c : with);
            Notify.Message(LostToldKey(g.group, how).Translate((f?.Name ?? "?").Named("FACTION"), c.Named("PAWN"), g.said.Named("THING")).Resolve(),
                new LookTargets(x), MessageTypeDefOf.NeutralEvent, Importance.Notable);
        }

        // ================= The Story tab =================

        /// <summary>A people's gift in the Story tab: its people, the tag, the line, and whether it is lost.</summary>
        public struct StoryGift
        {
            public Faction faction;
            public string tag, line;
            public bool lost;
        }

        /// <summary>The peoples' gifts this colonist carries, or carried, for their Story tab (the newest first).</summary>
        public static List<StoryGift> Of(Pawn p)
        {
            var list = new List<StoryGift>();
            var book = Book;
            if (book == null || p == null || book.carried.Count == 0) return list;
            for (int i = book.carried.Count - 1; i >= 0; i--)
            {
                var g = ParseGift(book.carried[i]);
                if (g == null || g.colonist != p.thingIDNumber) continue;
                var f = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(q => q.loadID == g.faction);
                if (f == null) continue;
                string how = HowLost(g);
                bool lost = g.state != Carried || LostNow(g, p, out how);
                string line = ("CC_Carried_Story_" + g.group).Translate(g.story.Named("THING"), f.Name.Named("FACTION")).Resolve();
                if (lost) line += " " + StoryLostKey(g.group, how ?? HowLost(g)).Translate().Resolve();
                list.Add(new StoryGift { faction = f, tag = g.label.CapitalizeFirst(), line = line, lost = lost });
            }
            return list;
        }

        /// <summary>The people's colour for the Story tab's tag, a little lighter to read on the dark panel.</summary>
        public static Color TagColor(Faction f) => f == null ? Color.white : Color.Lerp(f.Color, Color.white, 0.25f);
    }

    /// <summary>A beast sold to a trader or a town: a people's gift is lost, as sold (PeopleCarried.Sold).</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PreTraded))]
    public static class Patch_PeopleCarriedSold
    {
        public static void Prefix(Pawn __instance, TradeAction action)
        {
            // A gift in the trade window's gift mode is not a sale: the hour finds it given (let go).
            if (action != TradeAction.PlayerSells || TradeSession.Active && TradeSession.giftMode || !RimfolkPatches.On || __instance?.RaceProps == null || !__instance.RaceProps.Animal) return;
            try
            {
                PeopleCarried.Sold(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a people's gift sold", e);
            }
        }
    }
}
