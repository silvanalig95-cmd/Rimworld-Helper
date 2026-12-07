using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A commissioned piece (docs/hired-work.md, "The world and goods"): the colony names a weapon, apparel, a piece of art or
    /// furniture by its kind, the material and the quality hoped for. The pieces are every one the player's mods and the game
    /// make with a quality (a recipe for weapons and apparel; art and furniture that can be carried), within the maker's age:
    /// a tribe's carver makes what a tribe can, a spacer people's fabricator anything. Each people whose age can make it
    /// answers with a craftsman of some skill (better when their ways fit) and a price: the piece's worth at the quality
    /// hoped for, made to order (the same markup the colony's neighbours pay when they commission from it, CallerMath), by
    /// the craftsman's skill. Half is paid up front; the piece takes its work's days and the road, and comes by their courier,
    /// who takes the second half: the rest, less when it came out worse than hoped. Its quality is the game's own roll by the
    /// craftsman's skill (QualityUtility), never set by the price.
    /// </summary>
    public static class Commissions
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        private static Dictionary<PieceKind, List<ThingDef>> pieces;

        /// <summary>Every piece of a kind in the player's mods and the game, the cheapest first (read once).</summary>
        public static List<ThingDef> All(PieceKind kind)
        {
            if (pieces == null)
            {
                pieces = new Dictionary<PieceKind, List<ThingDef>>();
                foreach (PieceKind k in Enum.GetValues(typeof(PieceKind))) pieces[k] = new List<ThingDef>();
                foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    try
                    {
                        var k = KindOf(d);
                        if (k.HasValue) pieces[k.Value].Add(d);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("commissions: a piece", e);
                    }
                }
                foreach (var list in pieces.Values) list.SortBy(d => Worth(d, DefaultStuff(d)), d => d.label ?? d.defName);
            }
            return pieces[kind];
        }

        /// <summary>The kind of piece a thing is, or null when it is not one a craftsman makes to order (no quality, made by no recipe, not to be carried, too dear).</summary>
        public static PieceKind? KindOf(ThingDef d)
        {
            if (d == null || d.IsBlueprint || d.IsFrame || d.IsCorpse || d.destroyOnDrop || !d.HasComp(typeof(CompQuality))) return null;
            if (d.tradeability == Tradeability.None) return null;
            PieceKind? k = null;
            if (d.IsWeapon && d.category == ThingCategory.Item && d.recipeMaker != null && !d.IsStuff) k = PieceKind.Weapon;
            else if (d.IsApparel && d.recipeMaker != null) k = PieceKind.Apparel;
            else if (d.Minifiable && d.HasComp(typeof(CompArt)) && (d.designationCategory == null || d.designationCategory.defName == "Art")) k = PieceKind.Art;
            else if (d.Minifiable && d.designationCategory != null && d.designationCategory.defName == "Furniture") k = PieceKind.Furniture;
            if (!k.HasValue) return null;
            float worth = Worth(d, DefaultStuff(d));
            return worth > 0f && worth <= ServiceMath.PieceWorthMost ? k : null;
        }

        /// <summary>The pieces of a kind a people of this tech can make, or the colony's own neighbours could (Undefined: any).</summary>
        public static IEnumerable<ThingDef> Within(PieceKind kind, TechLevel most) => All(kind).Where(d => most == TechLevel.Undefined || d.techLevel <= most);

        public static ThingDef DefaultStuff(ThingDef d) => d != null && d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null;

        /// <summary>The materials a piece may be made of (the game's own list), the cheapest first.</summary>
        public static List<ThingDef> Stuffs(ThingDef d)
        {
            if (d == null || !d.MadeFromStuff) return new List<ThingDef>();
            try
            {
                return GenStuff.AllowedStuffsFor(d).Where(s => s != null && Worth(d, s) <= ServiceMath.PieceWorthMost).OrderBy(s => s.BaseMarketValue).ToList();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("commissions: a piece's materials", e);
                return new List<ThingDef>();
            }
        }

        /// <summary>A piece's worth at normal quality, of the material.</summary>
        public static float Worth(ThingDef d, ThingDef stuff)
        {
            if (d == null) return 0f;
            try
            {
                return d.GetStatValueAbstract(StatDefOf.MarketValue, d.MadeFromStuff ? stuff ?? GenStuff.DefaultStuffFor(d) : null);
            }
            catch
            {
                return d.BaseMarketValue;
            }
        }

        /// <summary>The work a piece takes to make (its recipe's, or to build for furniture).</summary>
        public static float Work(ThingDef d, ThingDef stuff)
        {
            if (d == null) return 0f;
            var s = d.MadeFromStuff ? stuff ?? GenStuff.DefaultStuffFor(d) : null;
            try
            {
                return Mathf.Max(d.GetStatValueAbstract(StatDefOf.WorkToMake, s), d.GetStatValueAbstract(StatDefOf.WorkToBuild, s));
            }
            catch
            {
                return 3000f;
            }
        }

        /// <summary>The skill a piece is made with: art by the artist's, the rest by the crafter's.</summary>
        public static SkillDef SkillOf(PieceKind kind) => kind == PieceKind.Art ? SkillDefOf.Artistic : SkillDefOf.Crafting;

        /// <summary>The piece a commission names, or null when that mod is gone.</summary>
        public static ThingDef PieceDef(WorkOrder w) => w == null || w.thing.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(w.thing);

        /// <summary>The material a commission names (or the piece's usual one), null for a piece made of no material.</summary>
        public static ThingDef StuffDef(WorkOrder w, ThingDef piece)
        {
            if (piece == null || !piece.MadeFromStuff) return null;
            var s = w == null || w.stuff.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(w.stuff);
            return s != null && s.stuffProps != null && s.stuffProps.CanMake(piece) ? s : GenStuff.DefaultStuffFor(piece);
        }

        /// <summary>Whether a people's age can make the piece of the material: neither beyond what they know.</summary>
        public static bool CanMake(Faction f, ThingDef piece, ThingDef stuff = null)
        {
            if (f == null || piece == null) return false;
            var tech = Peoples.TechOf(f);
            if (tech == TechLevel.Undefined) return true;
            return piece.techLevel <= tech && (stuff == null || stuff.techLevel <= tech);
        }

        // ================= Their offer =================

        /// <summary>A people's answer (WorldHire.MakeOffer): their craftsman's skill, the price by the piece's worth and the skill, the days of work and road.</summary>
        public static bool Offer(ServiceRequest r, ServiceOffer o, Bounties.Taker t, bool fits, float ask)
        {
            var w = r.work;
            var piece = PieceDef(w);
            var stuff = StuffDef(w, piece);
            if (piece == null || !CanMake(t.people, piece, stuff)) return false;
            o.skill = HandsMath.SkillRoll(ServiceMath.CraftSkillLeast, ServiceMath.CraftSkillMost, fits, Rand.Value);
            o.silver = Mathf.Max(10, Mathf.RoundToInt(HiredWorldMath.CommissionPrice(Worth(piece, stuff), w.quality, o.skill) * ask));
            o.days = HiredWorldMath.CommissionDays(Work(piece, stuff), w.quality) + Mathf.Max(1f, t.tiles) / ServiceMath.HaulTilesPerDay;
            return true;
        }

        // ================= Made =================

        /// <summary>The colony's word reaches them: the first half is collected (their courier comes for it), and the craftsman starts.</summary>
        public static void Arrive(ServiceContract c)
        {
            var w = c.work;
            var piece = PieceDef(w);
            int now = Now;
            if (piece == null)
            {
                WorldHire.End(c, HireEnd.Gone, W("CC_Far_Commission_NoPiece", Services.People(c.people).Named("PEOPLE")));
                return;
            }
            var stuff = StuffDef(w, piece);
            if (c.paid <= 0) Services.Pay(c, HiredWorldMath.Half(c.silver), out _);
            float days = HiredWorldMath.CommissionDays(Work(piece, stuff), w.quality) + Mathf.Max(1f, c.tiles) / ServiceMath.HaulTilesPerDay;
            w.away = now;
            w.back = Mathf.Max(now + GenDate.TicksPerHour, c.made + Mathf.RoundToInt(days * GenDate.TicksPerDay));
            c.stage = DealStage.Running;
            c.came = now;
            Inbox.Dirty();
            // apart: their word; the piece comes to the gate later, seen on the map.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, W("CC_Far_Commission_Begun", WorldHire.Who(HiredWork.Commission, w.age, 1).Named("WHO"), Services.People(c.people).Named("PEOPLE"),
                PieceWords(w, piece, stuff).Named("PIECE"), c.paid.Named("PAID")), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>The piece in words with the quality hoped for: "a steel longsword of good quality", "an armchair of normal quality".</summary>
        public static string PieceWords(WorkOrder w, ThingDef piece, ThingDef stuff) =>
            W("CC_Far_Piece", HopedWord(w).Named("QUALITY"), PieceName(piece, stuff).Named("THING"));

        /// <summary>The piece in words without a quality: "a steel longsword" (the quality it came out at is said apart).</summary>
        public static string PieceName(ThingDef piece, ThingDef stuff) =>
            Find.ActiveLanguageWorker.WithIndefiniteArticle(stuff != null ? GenLabel.ThingLabel(piece, stuff) : piece?.label ?? "?");

        /// <summary>The quality hoped for in words: "good".</summary>
        public static string HopedWord(WorkOrder w) => ((QualityCategory)Mathf.Clamp(w?.quality ?? 2, 0, 6)).GetLabel();

        /// <summary>
        /// The piece is made: of the material named, its quality the game's own roll by the craftsman's skill; carried to the
        /// gate by their courier, who takes the second half (less for a piece worse than hoped). Art is made by an outsider's hand.
        /// </summary>
        public static void Back(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var f = c.people;
            var piece = PieceDef(w);
            if (piece == null || home == null || !Find.Maps.Contains(home))
            {
                WorldHire.End(c, HireEnd.Gone);
                return;
            }
            var stuff = StuffDef(w, piece);
            Thing thing;
            QualityCategory q;
            try
            {
                thing = ThingMaker.MakeThing(piece, stuff);
                q = QualityUtility.GenerateQualityCreatedByPawn(Mathf.Clamp(w.skillOf, 0, 20), false);
                thing.TryGetComp<CompQuality>()?.SetQuality(q, ArtGenerationContext.Outsider);
                if (piece.Minifiable) thing = thing.MakeMinified();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("commissions: the piece made", e);
                WorldHire.End(c, HireEnd.Gone);
                return;
            }
            w.qualityGot = (int)q;
            int owed = HiredWorldMath.SecondHalf(c.silver, c.paid, w.quality, w.qualityGot);
            var gate = WorldHire.Gate(home);
            var things = new List<Thing> { thing };
            bool paidInFull = true;
            if (owed > 0 && Couriers.Exchange(home, "silver", ThingDefOf.Silver, owed, things, f)) c.paid += owed;
            else
            {
                Couriers.Loot(things, home, gate, f);
                if (owed > 0)
                {
                    int paid = Services.Pay(c, owed, out bool shortOf);
                    paidInFull = !shortOf && paid >= owed;
                }
            }
            bool worse = w.qualityGot < w.quality, better = w.qualityGot > w.quality;
            string text = W(worse ? "CC_Far_Commission_Done_Worse" : better ? "CC_Far_Commission_Done_Better" : "CC_Far_Commission_Done",
                // The piece by its name alone: the quality hoped for and the one it came out at are said apart.
                WorldHire.Who(HiredWork.Commission, w.age, 1).Named("WHO"), Services.People(f).Named("PEOPLE"), PieceName(piece, stuff).Named("PIECE"),
                q.GetLabel().Named("GOT"), HopedWord(w).Named("HOPED"), c.paid.Named("PAID"));
            WorldHire.End(c, HireEnd.Done, text, paidInFull, LookTargets.Invalid, worse ? LetterDefOf.NeutralEvent : LetterDefOf.PositiveEvent);
        }
    }
}
