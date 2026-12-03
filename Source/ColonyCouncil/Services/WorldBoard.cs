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
    /// The world and goods on the request board (Services/HiredBoard.cs; docs/hired-work.md, "The world and goods"): each
    /// contract as a card in its people's colour with the work's own icon and a status pill; a small sketch of the region
    /// (home a gold dot, the scouts' reach as a ring, the place a dot in the world's colour or an arrow past the edge, as the
    /// world events' place sketch); the trip as steps; what it is about by its own icons (the seek, the caravan and what the
    /// guide spared it, the letters, the goods by their icon and count, the piece by its icon in its material with the
    /// quality hoped for and got as pills); the pay as silver chips (the find fee beside the scouts' wages, half up front and
    /// on delivery). Acts: call them off before they set out.
    /// </summary>
    public static class WorldBoard
    {
        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        // ================= Icons =================

        private static Texture2D roads;

        /// <summary>The work's own icon: a search for scouts, the roads for a guide, the game's letter for a messenger, trade for an order, making for a piece.</summary>
        public static Texture2D KindIcon(HiredWork k)
        {
            switch (k)
            {
                case HiredWork.Scouts: return Icons.Search ?? Icons.LensLand;
                case HiredWork.Guide: return (roads ??= ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/WevRoads", false)) ?? Icons.Ways;
                case HiredWork.Messenger: return LetterDefOf.NeutralEvent?.Icon ?? Icons.Journal;
                case HiredWork.Order: return Icons.Trader ?? Icons.LensTrade;
                case HiredWork.Commission: return Icons.Making;
                default: return null;
            }
        }

        /// <summary>What scouts look for, by an icon of its own.</summary>
        public static Texture2D SeekIcon(ScoutSeek s)
        {
            switch (s)
            {
                case ScoutSeek.Ruins: return Icons.History;
                case ScoutSeek.EnemyCamp: return Icons.Raid;
                case ScoutSeek.Herd: return HandsUi.TamerIcon;
                case ScoutSeek.Market: return Icons.Trader;
                default: return Icons.Pin;
            }
        }

        /// <summary>A messenger's errand by an icon of its own.</summary>
        public static Texture2D ErrandIcon(MessageErrand e) => e == MessageErrand.Letters ? KindIcon(HiredWork.Messenger) : e == MessageErrand.Word ? Icons.Promise : Icons.Warning;

        /// <summary>A piece's kind by the game's icon of a piece of that kind (a longsword, a parka, a small sculpture, an armchair).</summary>
        public static Texture2D PieceIcon(PieceKind k)
        {
            string[] names = k == PieceKind.Weapon ? new[] { "MeleeWeapon_LongSword", "Bow_Short" } : k == PieceKind.Apparel ? new[] { "Apparel_Parka", "Apparel_Duster" }
                : k == PieceKind.Art ? new[] { "SculptureSmall" } : new[] { "Armchair", "DiningChair" };
            foreach (var n in names)
            {
                var t = HiredUi.IconOf(DefDatabase<ThingDef>.GetNamedSilentFail(n));
                if (t != null) return t;
            }
            return Icons.Making;
        }

        /// <summary>The colour each quality is shown in, awful to legendary.</summary>
        public static Color QualityColor(int q)
        {
            switch (q)
            {
                case 0: return UiKit.Danger;
                case 1: return UiKit.Soon;
                case 2: return UiKit.Faint;
                case 3: return UiKit.Good;
                case 4: return UiKit.Cool;
                case 5: return UiKit.Gold;
                default: return UiKit.Warm;
            }
        }

        public static string QualityWord(int q) => ((QualityCategory)Mathf.Clamp(q, 0, 6)).GetLabel().CapitalizeFirst();

        /// <summary>
        /// The odds of each quality a maker of this skill makes, as a stacked bar in the qualities' colours, the one hoped for
        /// and better marked, with the chance of at least the hope in words under it. Returns the height used.
        /// </summary>
        public static float Odds(float x, float y, float w, int skill, int hoped)
        {
            var odds = HiredWorldMath.QualityOdds(skill);
            var bar = new Rect(x, y, w, 12f);
            Widgets.DrawBoxSolidWithOutline(bar, UiKit.MeterBack, UiKit.MeterEdge, 1);
            float bx = x + 1f;
            for (int q = 0; q < odds.Length; q++)
            {
                float pw = (w - 2f) * odds[q];
                if (pw <= 0.5f) continue;
                var part = new Rect(bx, y + 1f, pw, 10f);
                Widgets.DrawBoxSolid(part, UiKit.WithAlpha(QualityColor(q), q >= hoped ? 0.95f : 0.45f));
                TooltipHandler.TipRegion(part, W("CC_Far_Odds_Tip", QualityWord(q).Named("QUALITY"), Mathf.RoundToInt(odds[q] * 100f).Named("PCT")));
                bx += pw;
            }
            float lx = x;
            for (int q = 0; q < 6; q++)
            {
                if (odds[q] < 0.005f) continue;
                string s = QualityWord(q) + " " + Mathf.RoundToInt(odds[q] * 100f) + "%";
                Text.Font = GameFont.Tiny;
                float sw = Text.CalcSize(s).x + 14f;
                Text.Font = GameFont.Small;
                if (lx + sw > x + w) break;
                Widgets.DrawBoxSolid(new Rect(lx, y + 20f, 8f, 8f), QualityColor(q));
                UiKit.LabelFit(new Rect(lx + 11f, y + 15f, sw - 11f, 18f), s, q >= hoped ? UiKit.Ink : UiKit.Faint, GameFont.Tiny);
                lx += sw + 6f;
            }
            return 36f;
        }

        // ================= The sketch =================

        public const float SketchSize = 84f, SketchInset = 8f;

        /// <summary>
        /// A small sketch of the region around home, as the world events' place sketch: its edge, the cross through home and
        /// north marked; home a gold dot; a ring for a reach in tiles; the place a dot in the world's colour, or past the
        /// sketch's edge an arrow toward it with a dotted line from home. <paramref name="half"/> is the tiles from home to the edge.
        /// </summary>
        public static void Sketch(Rect r, PlanetTile home, PlanetTile place, float reach, float half, string tip)
        {
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Ground, UiKit.Edge, SkinMath.RadiusMedium);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.Ground, UiKit.CardBorder, 1);
            var mid = r.center;
            var faint = UiKit.WithAlpha(UiKit.Ink, 0.08f);
            Widgets.DrawBoxSolid(new Rect(r.x + SketchInset, mid.y, r.width - 2f * SketchInset, 1f), faint);
            Widgets.DrawBoxSolid(new Rect(mid.x, r.y + SketchInset, 1f, r.height - 2f * SketchInset), faint);
            UiKit.LabelFit(new Rect(mid.x - 6f, r.y - 1f, 12f, 12f), "N", UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleCenter);
            float inner = r.width / 2f - SketchInset;
            half = Mathf.Max(1f, half);
            if (reach > 0f)
            {
                float rr = Mathf.Min(inner, inner * reach / half);
                UiKit.RingDraw(new Rect(mid.x - rr, mid.y - rr, rr * 2f, rr * 2f), UiKit.WithAlpha(UiKit.World, 0.6f));
            }
            if (place.Valid && home.Valid && RegionMap.Where(home.Layer, home, place, out double px, out double py))
            {
                bool inside = WorldEventsMath.SketchPoint(px, py, half, r.width, SketchInset, out double sx, out double sy);
                var at = new Vector2(r.x + (float)sx, r.y + (float)sy);
                if (!inside)
                {
                    var d = at - mid;
                    float len = d.magnitude;
                    if (len > 1f)
                    {
                        var dir = d / len;
                        for (float s = 8f; s < len - 10f; s += 6f)
                        {
                            var p = mid + dir * s;
                            Widgets.DrawBoxSolid(new Rect(p.x - 1f, p.y - 1f, 2f, 2f), UiKit.WithAlpha(UiKit.World, 0.7f));
                        }
                    }
                    var disc = new Rect(at.x - 9f, at.y - 9f, 18f, 18f);
                    UiKit.DiscFill(disc, UiKit.Ground);
                    UiKit.RingDraw(disc, UiKit.World);
                    if (Event.current.type == EventType.Repaint && Icons.Forward != null)
                    {
                        var old = GUI.matrix;
                        UI.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, at);
                        UiKit.Icon(disc.ContractedBy(4f), Icons.Forward, UiKit.World);
                        GUI.matrix = old;
                    }
                }
                else
                {
                    var dot = new Rect(at.x - 5f, at.y - 5f, 10f, 10f);
                    UiKit.DiscFill(dot.ExpandedBy(2f), UiKit.Ground);
                    UiKit.DiscFill(dot, UiKit.World);
                }
            }
            var h = new Rect(mid.x - 4f, mid.y - 4f, 8f, 8f);
            UiKit.DiscFill(h.ExpandedBy(2f), UiKit.Ground);
            UiKit.DiscFill(h, UiKit.Gold);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        /// <summary>The caravan a guide is with, or null.</summary>
        public static Caravan CaravanOf(ServiceContract c) =>
            c?.pawns == null || c.pawns.Count == 0 ? null : Find.WorldObjects.Caravans.FirstOrDefault(v => v != null && v.PawnsListForReading.Any(p => c.pawns.Contains(p)));

        /// <summary>The place a contract is about on the sketch: the guide's caravan, the order's town, a letter's or the warned people's town, the craftsman's people's nearest town.</summary>
        private static PlanetTile PlaceOf(ServiceContract c)
        {
            var w = c.work;
            try
            {
                switch (c.kind)
                {
                    case HiredWork.Guide: return CaravanOf(c)?.Tile ?? PlanetTile.Invalid;
                    case HiredWork.Order: return Orders.Town(w)?.Tile ?? PlanetTile.Invalid;
                    case HiredWork.Messenger:
                        if (w?.message == MessageErrand.Warning) return WorldSituationWorker.NearestTown(w.townPeople, c.home)?.Tile ?? PlanetTile.Invalid;
                        if (w?.message == MessageErrand.Letters && w.letters.Count > 0) return Outbox.TownOf(NeighbourLetters.Get(w.letters[0]), out _)?.Tile ?? PlanetTile.Invalid;
                        return PlanetTile.Invalid;
                    case HiredWork.Commission: return WorldSituationWorker.NearestTown(c.people, c.home)?.Tile ?? PlanetTile.Invalid;
                    default: return PlanetTile.Invalid;
                }
            }
            catch
            {
                return PlanetTile.Invalid;
            }
        }

        // ================= Where it stands =================

        private static string[] scoutSteps, guideSteps, messengerSteps, goodsSteps, pieceSteps;

        /// <summary>The trip's steps by kind.</summary>
        public static string[] Steps(HiredWork k)
        {
            switch (k)
            {
                case HiredWork.Scouts: return scoutSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Far_Step_Gate"), W("CC_Far_Step_Searching"), W("CC_Far_Step_Back") };
                case HiredWork.Guide: return guideSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Far_Step_Waiting"), W("CC_Far_Step_Journey") };
                case HiredWork.Messenger: return messengerSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Far_Step_Gate"), W("CC_Far_Step_Carrying"), W("CC_Far_Step_Delivered") };
                case HiredWork.Order: return goodsSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Far_Step_Gathering"), W("CC_Far_Step_Road"), W("CC_Far_Step_Gate") };
                default: return pieceSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Far_Step_Making"), W("CC_Far_Step_Road"), W("CC_Far_Step_Gate") };
            }
        }

        /// <summary>Which step a contract is at.</summary>
        public static int StepIndex(ServiceContract c, int now)
        {
            if (c.stage == DealStage.Agreed) return 0;
            var w = c.work;
            float f = w == null || w.away < 0 || w.back <= w.away ? 0f : Mathf.Clamp01((now - w.away) / (float)(w.back - w.away));
            switch (c.kind)
            {
                case HiredWork.Guide: return c.away < 0 ? 1 : 2;
                case HiredWork.Scouts:
                case HiredWork.Messenger: return f < 0.05f ? 1 : 2;
                default:
                    // Goods and a piece: most of the time is the making or the gathering; the last part is the road.
                    float road = c.tiles / ServiceMath.HaulTilesPerDay * GenDate.TicksPerDay / Mathf.Max(1f, w == null ? 1f : w.back - w.away);
                    return f < 1f - Mathf.Clamp01(road) ? 1 : 2;
            }
        }

        public static string Status(ServiceContract c, int now, out Color color)
        {
            color = UiKit.Cool;
            if (c.stage == DealStage.Agreed)
            {
                color = UiKit.Soon;
                return W("CC_Far_Status_Word");
            }
            int step = StepIndex(c, now);
            color = UiKit.Good;
            return Steps(c.kind)[Mathf.Clamp(step, 0, Steps(c.kind).Length - 1)];
        }

        // ================= The card =================

        public static float Height(ServiceContract c, bool wide) => wide ? 164f : 300f;

        public static float Card(ServiceContract c, float x, float y, float w, int now, Action<string, string, string, Action> act)
        {
            bool wide = w >= 620f;
            float h = Height(c, wide);
            var r = new Rect(x, y, w, h);
            var work = c.work ?? new WorkOrder();
            UiKit.Card(r, c.people != null ? c.people.Color : (Color?)null, false, false);
            float lx = r.x + 12f, ly = r.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), KindIcon(c.kind), UiKit.Heading);
            float fx = lx + 26f;
            fx += HiredUi.People(fx, ly, c.people, 260f) + 8f;
            HiredUi.Status(fx, ly + 2f, Status(c, now, out var sc), sc);
            float leftW = wide ? w * 0.56f - SketchSize - 12f : w - 24f;
            UiKit.LabelFit(new Rect(lx, ly + 26f, leftW, 22f), c.about.CapitalizeFirst(), UiKit.Ink, GameFont.Small);
            // What it is about, by its own icons.
            float by = ly + 54f;
            What(c, work, lx, by, leftW);
            // The pay: the price and what it is for, the find fee, what was paid, what is still owed.
            float py = by + 32f;
            float px = lx, pmax = lx + leftW;
            px += HiredUi.Coin(px, py, c.pay, c.silver, c.goods, c.count, WorldHire.Per(c.kind, work), null, pmax - px) + 8f;
            if (c.kind == HiredWork.Scouts && work.fee > 0 && px < pmax - 60f)
                px += HiredUi.Silver(px, py, Hands.ToCoin(c, work.fee), W("CC_Far_Card_FindFee"), W("CC_Far_Card_FindFee_Tip"), pmax - px) + 8f;
            if (c.paid > 0 && px < pmax - 60f) px += HiredUi.Coin(px, py, c.pay, c.paid, c.goods, c.paid, Hired.W("CC_Hire_PaidSoFar"), null, pmax - px) + 8f;
            int owing = Hired.Owing(c, now);
            if (owing > 0 && px < pmax - 60f) HiredUi.Coin(px, py, c.pay, owing, c.goods, owing, Hired.W("CC_Hire_Owing"), null, pmax - px);
            // The sketch beside the left part; the steps and how far along on the right (under the rest when narrow).
            var sketch = wide ? new Rect(lx + leftW + 12f, ly + 26f, SketchSize, SketchSize) : new Rect(r.xMax - 12f - SketchSize, ly + 26f, SketchSize, SketchSize);
            if (!wide) leftW -= SketchSize + 12f;
            float reach = c.kind == HiredWork.Scouts ? HiredWorldMath.ScoutRange(c.days) : 0f;
            float half = Mathf.Max(20f, reach * 1.2f);
            WorldBoard.Sketch(sketch, c.home?.Tile ?? PlanetTile.Invalid, PlaceOf(c), reach, half, W("CC_Far_Card_Sketch_" + c.kind));
            float mx = wide ? r.x + w * 0.58f : lx, mw = wide ? w * 0.42f - 24f : w - 24f, my = wide ? ly + 26f : py + 40f;
            UiKit.Steps(mx, my, mw, Steps(c.kind), StepIndex(c, now));
            my += 30f;
            Along(c, work, new Rect(mx, my, mw, UiKit.MeterHeight), now);
            // The colony's act along the card's foot: call them off before they set out.
            act(Hired.W("CC_Hire_Act_End"), WorldHire.EndWhyNot(c), W("CC_Far_Act_CallOff_Tip"), () => WorldHire.CallOff(c));
            return y + h;
        }

        /// <summary>What a contract is about, as chips by their icons.</summary>
        private static void What(ServiceContract c, WorkOrder w, float x, float y, float maxW)
        {
            float cx = x, end = x + maxW;
            switch (c.kind)
            {
                case HiredWork.Scouts:
                    cx += HiredUi.Chip(cx, y, Icons.People, Color.white, WorldHire.Who(HiredWork.Scouts, w.age, c.fighters), null, null, end - cx) + 6f;
                    if (cx < end - 60f) HiredUi.Chip(cx, y, SeekIcon(w.seek), UiKit.Heading, Scouts.SeekWords(w), W("CC_Far_Card_Reach", Mathf.RoundToInt(HiredWorldMath.ScoutRange(c.days)).Named("TILES")),
                        null, end - cx);
                    break;
                case HiredWork.Guide:
                    cx += HiredUi.Band(cx, y - 2f, c.pawns, 26f) + 8f;
                    var cv = CaravanOf(c);
                    if (cv != null && cx < end - 60f) cx += HiredUi.Chip(cx, y, HandsUi.HaulersIcon, Color.white, cv.LabelCap, null, null, end - cx) + 6f;
                    if (cx < end - 60f) cx += UiKit.Pill(cx, y + 2f, W("CC_Far_Card_Avoided", w.avoided.Named("COUNT")), w.avoided > 0 ? UiKit.Good : UiKit.Faint, Icons.Raid) + 6f;
                    if (cx < end - 60f) UiKit.Pill(cx, y + 2f, W("CC_Far_Card_Warned", w.warned.Named("COUNT")), w.warned > 0 ? UiKit.Soon : UiKit.Faint, Icons.Warning);
                    break;
                case HiredWork.Messenger:
                    cx += HiredUi.Chip(cx, y, ErrandIcon(w.message), UiKit.Heading, W("CC_Far_Errand_" + w.message), w.message == MessageErrand.Letters ? w.letters.Count.ToString() : null, null,
                        end - cx) + 6f;
                    if (w.message == MessageErrand.Warning)
                    {
                        if (w.townPeople != null && cx < end - 60f) cx += UiKit.FactionChip(cx, y, w.townPeople, HiredUi.ChipHeight, (end - cx) / 2f) + 6f;
                        if (w.enemy != null && cx < end - 60f) UiKit.FactionChip(cx, y, w.enemy, HiredUi.ChipHeight, end - cx);
                    }
                    if (w.delayed && c.stage == DealStage.Running && cx < end - 60f) UiKit.Pill(cx, y + 2f, W("CC_Far_Card_Delayed"), UiKit.Soon);
                    break;
                case HiredWork.Order:
                {
                    var def = Haulers.LoadDef(w);
                    cx += HandsUi.CountChip(cx, y, def, Mathf.Max(0, w.loadCount - w.lost), -1, W("CC_Far_Card_Goods_Tip")) + 6f;
                    if (cx < end - 60f) cx += HiredUi.Chip(cx, y, HandsUi.HaulersIcon, Color.white, w.townName ?? "?", null, null, end - cx) + 6f;
                    if (w.rare && cx < end - 60f) UiKit.Pill(cx, y + 2f, W("CC_Far_Card_Rare"), UiKit.Warm, null, W("CC_Far_Card_Rare_Tip"));
                    break;
                }
                case HiredWork.Commission:
                {
                    var piece = Commissions.PieceDef(w);
                    var stuff = Commissions.StuffDef(w, piece);
                    if (piece != null)
                    {
                        var ir = new Rect(cx, y - 3f, 28f, 28f);
                        Widgets.ThingIcon(ir, piece, stuff);
                        TooltipHandler.TipRegion(ir, piece.LabelCap);
                        cx += 32f;
                        string name = stuff != null ? GenLabel.ThingLabel(piece, stuff).CapitalizeFirst() : piece.LabelCap.ToString();
                        Text.Font = GameFont.Small;
                        float nw = Mathf.Min(Text.CalcSize(name).x + 4f, end - cx - 120f);
                        UiKit.LabelFit(new Rect(cx, y, nw, 22f), name, UiKit.Ink);
                        cx += nw + 6f;
                    }
                    cx += UiKit.Pill(cx, y + 2f, W("CC_Far_Card_Hoped", QualityWord(w.quality).Named("QUALITY")), QualityColor(w.quality)) + 6f;
                    if (cx < end - 60f) HandsUi.SkillChip(cx, y, Commissions.SkillOf(w.piece), w.skillOf, Hands.W("CC_Work_Offer_Skill_Tip"), end - cx);
                    break;
                }
            }
        }

        /// <summary>How far along, as a bar without a countdown: the days out so far, the days of work so far, the days away with the caravan.</summary>
        private static void Along(ServiceContract c, WorkOrder w, Rect r, int now)
        {
            if (c.stage != DealStage.Running)
            {
                UiKit.Paragraph(r.x, r.y, r.width, W("CC_Far_Card_OnTheirWay_" + c.kind), UiKit.Faint, GameFont.Tiny);
                return;
            }
            if (c.kind == HiredWork.Guide)
            {
                if (c.away >= 0) UiKit.Meter(r, 1f, UiKit.Cool, Hired.W("CC_Hire_Away_Label"), Hired.W("CC_Hire_Away_Days", HiredMath.DaysOwed(c.away, now).Named("DAYS")), KindIcon(c.kind));
                else UiKit.Paragraph(r.x, r.y, r.width, W("CC_Far_Card_GuideWaiting"), UiKit.Faint, GameFont.Tiny);
                return;
            }
            if (w.away < 0 || w.back <= w.away) return;
            float f = Mathf.Clamp01((now - w.away) / (float)(w.back - w.away));
            int days = Mathf.Max(0, (now - w.away) / GenDate.TicksPerDay);
            UiKit.Meter(r, f, c.kind == HiredWork.Scouts ? UiKit.World : UiKit.Warm, W("CC_Far_Along_" + c.kind), W("CC_Far_Along_Days", days.Named("DAYS")), KindIcon(c.kind));
        }

        // ================= Lately =================

        /// <summary>Scouts who found something: the world map shows the place they marked.</summary>
        public static bool CanShowFound(ServiceContract c) => c != null && c.kind == HiredWork.Scouts && c.work != null && c.work.foundTile >= 0 && FoundObject(c) != null;

        private static WorldObject FoundObject(ServiceContract c) => Find.WorldObjects.AllWorldObjects.FirstOrDefault(o => o != null && o.ID == c.work.foundId);

        public static void ShowFound(ServiceContract c)
        {
            var o = FoundObject(c);
            if (o == null) return;
            CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(o));
        }
    }
}
