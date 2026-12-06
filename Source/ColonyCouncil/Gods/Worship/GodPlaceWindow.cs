using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A god's place (the player, 6 December 2026: "they should be selective, and it should make sense"): opened from the
    /// place's button. This place: its god, how it is kept (a pill: new, kept, long kept, gone cold, defiled; holy or
    /// unlucky), its keeper by portrait (another may be named), its story in the book's words, and the way to take it
    /// from its god. The gods the colony knows, each by its colours as a disc and its name in its colour, with
    /// a pill (can be given, not now, its god now) and why not in a line (GodPlaces.WhyNot). For the god chosen: its keeper
    /// (portraits; those who won't greyed, with why), the founding gift from the stores (the thing by its own icon and a
    /// silver chip of its worth), its rite (when and what is done), what the place does nearby, and whether the spot suits
    /// it. "Give it" greyed with why not. In Rimfolk's frame (key "GodPlace"). Never a favour, a want or a number of the god's.
    /// </summary>
    public class Dialog_GodPlace : FramedWindow
    {
        private class Row
        {
            public God g;
            public PlaceGate gate;
            public string why;
        }

        private readonly Thing place;
        private God chosen;
        private Pawn keeper;
        private Vector2 scroll;
        private float viewH = 700f;

        private bool dirty = true;
        private float workedAt = -1f;
        private readonly List<Row> rows = new List<Row>();
        private List<(Pawn p, string why)> keepers = new List<(Pawn, string)>();
        private List<(Pawn p, string why)> ownKeepers = new List<(Pawn, string)>();
        private Thing gift;
        private int giftCount;
        private float giftWorth;
        private string giveWhy;

        private static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        protected override string FrameTitle => W("CC_GP_Win_Title", (place?.LabelShortCap ?? "").Named("PLACE"));

        protected override Texture2D FrameIcon => place?.def?.uiIcon;

        public Dialog_GodPlace(Thing place) : base("GodPlace")
        {
            this.place = place;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = false;
            forcePause = false;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(560f, UI.screenWidth - 40f), Mathf.Min(720f, UI.screenHeight - 40f));

        private ShrineRecord Record => Worship.Book?.ShrineOf(place);

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            var map = place.Map;
            var r = Record;
            var now = r != null ? Gods.ById(r.god) : null;
            rows.Clear();
            foreach (var g in Shrines.Choices(map))
            {
                if (g == null || r != null && !r.pending && g == now) continue;
                var gate = GodPlaces.GateOf(place, g);
                rows.Add(new Row { g = g, gate = gate, why = GodPlaces.GateWords(gate, place, g) });
            }
            // Those it may be given to first, then the others, each in the order the colony prays to them.
            var open = rows.Where(x => x.gate == PlaceGate.Open).ToList();
            var rest = rows.Where(x => x.gate != PlaceGate.Open).ToList();
            rows.Clear();
            rows.AddRange(open);
            rows.AddRange(rest);
            if (chosen != null && rows.All(x => x.g != chosen)) chosen = null;
            if (chosen == null) chosen = open.FirstOrDefault()?.g;
            ownKeepers = now != null && r != null ? GodPlaces.KeeperChoices(map, now, place) : new List<(Pawn, string)>();
            keepers = chosen != null ? GodPlaces.KeeperChoices(map, chosen, place) : new List<(Pawn, string)>();
            if (keeper != null && !keepers.Any(k => k.p == keeper && k.why == null)) keeper = null;
            if (chosen != null) keeper ??= GodPlaces.BestKeeper(map, chosen, place, GodPlacesCouncil.AskedFor(map, chosen));
            gift = null;
            giftCount = 0;
            giftWorth = 0f;
            if (chosen != null && GodWorshipDef.TakesOfferings(chosen)) gift = Offerings.PickFounding(map, chosen, keeper, out giftCount, out _, out giftWorth);
            var row = rows.FirstOrDefault(x => x.g == chosen);
            giveWhy = chosen == null ? W("CC_GP_Win_PickGod") : row?.why ?? (keeper == null ? GodPlaces.GateWords(PlaceGate.NoKeeper, place, chosen) : null);
        }

        protected override void DoFramedContents(Rect inRect)
        {
            try
            {
                if (place == null || place.Destroyed || !place.Spawned || !Worship.On)
                {
                    Close();
                    return;
                }
                if (dirty || Time.realtimeSinceStartup - workedAt > 2.5f) Work();
                Contents(inRect);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("worship: a god's place window", e);
                Close();
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        private void Contents(Rect inRect)
        {
            float top = TitleTop(inRect, FrameTitle, 0f, 36f);
            var foot = new Rect(inRect.x, inRect.yMax - 32f, inRect.width, 32f);
            var outer = new Rect(inRect.x, top, inRect.width, foot.y - top - 8f);
            var view = new Rect(0f, 0f, outer.width - 16f, viewH);
            Widgets.BeginScrollView(outer, ref scroll, view);
            float w = view.width, y = 0f;
            y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_Intro", place.LabelShort.Named("PLACE")), UiKit.Faint, GameFont.Tiny) + 10f;

            var r = Record;
            var now = r != null ? Gods.ById(r.god) : null;
            if (r != null && now != null) y = ThisPlace(r, now, y, w) + 8f;

            // The gods the colony knows.
            y = Heading(y, w, W(r != null && !r.pending ? "CC_GP_Win_GodsOther" : "CC_GP_Win_Gods"));
            y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_GodsLine"), UiKit.Faint, GameFont.Tiny) + 6f;
            if (rows.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Wsh_Gizmo_NoGods"), UiKit.Soon) + 6f;
            foreach (var row in rows) y = GodRow(row, y, w);
            y += 4f;

            if (chosen != null) y = Chosen(chosen, y, w);
            viewH = Mathf.Max(y + 4f, 100f);
            Widgets.EndScrollView();

            string give = chosen == null ? W("CC_GP_Win_GiveNone") : W("CC_GP_Win_Give", Worship.Called(chosen).Named("GOD"));
            var post = new Rect(foot.xMax - 240f, foot.y, 240f, 30f);
            string tip = chosen == null || keeper == null ? null
                : W("CC_GP_Win_Give_Tip", keeper.LabelShort.Named("PAWN"), place.LabelShort.Named("PLACE"), GodPlacesKeep.WayHourWords(chosen).Named("HOUR"));
            if (UiKit.ActButton(post, give, giveWhy, tip))
            {
                Shrines.Ask(place, chosen, keeper);
                Close();
            }
            if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CloseButton".Translate(), null)) Close();
        }

        // ================= This place =================

        /// <summary>The place as it is: its god, how it is kept, its keeper (another may be named), its story, and the way to take it from its god.</summary>
        private float ThisPlace(ShrineRecord r, God g, float y, float w)
        {
            y = Heading(y, w, W("CC_GP_Win_Now"));
            float x = Disc(g, 0f, y + 2f, 24f) + 8f;
            UiKit.LabelFit(new Rect(x, y, w - x - 200f, 28f), Worship.Called(g).CapitalizeFirst(), Color.Lerp(g.colour, Color.white, 0.25f), GameFont.Medium);
            // How it is kept, and holy or unlucky: pills at the right.
            float px = w;
            foreach (var (label, colour) in Pills(r))
            {
                Text.Font = GameFont.Tiny;
                float pw = Text.CalcSize(label).x + 24f;
                px -= pw + 4f;
                UiKit.Pill(px, y + 5f, label, colour);
            }
            y += 34f;
            if (r.pending)
            {
                string line = Shrines.InspectLine(place) ?? "";
                y += UiKit.Paragraph(0f, y, w, line, UiKit.Ink) + 6f;
            }
            else
            {
                foreach (var s in GodPlacesKeep.Story(r, g)) y += UiKit.Paragraph(0f, y, w, s, UiKit.Ink, GameFont.Tiny) + 2f;
                y += 4f;
            }
            // Its keeper: the one now, and who else would.
            if (ownKeepers.Count > 0)
            {
                UiKit.LabelFit(new Rect(0f, y, w, 20f), W("CC_GP_Win_KeeperNow"), UiKit.Faint, GameFont.Tiny);
                y += 20f;
                y = Portraits(ownKeepers, r.keeper, p =>
                {
                    r.keeper = p;
                    r.keeperName = p.LabelShort;
                    dirty = true;
                }, g, y, w, true);
            }
            else y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_NoKeepers", Worship.Called(g).Named("GOD")), UiKit.Soon, GameFont.Tiny) + 6f;
            string undo = W(r.pending ? "CC_GP_Win_Cancel" : "CC_GP_Win_Undedicate", Worship.Called(g).Named("GOD"));
            string undoTip = W(r.pending ? "CC_GP_Win_Cancel_Tip" : "CC_GP_Win_Undedicate_Tip", place.LabelShort.Named("PLACE"), Worship.Called(g).Named("GOD"));
            if (UiKit.ActButton(new Rect(w - 220f, y, 220f, 28f), undo, null, undoTip))
            {
                Shrines.Undedicate(place);
                dirty = true;
            }
            return y + 34f;
        }

        /// <summary>The place's pills: how it is kept, and holy or unlucky, each in its colour.</summary>
        private static List<(string, Color)> Pills(ShrineRecord r)
        {
            var list = new List<(string, Color)>();
            if (r.pending)
            {
                list.Add((W("CC_GP_Care_Pending"), UiKit.Soon));
                return list;
            }
            var care = GodPlaces.CareOf(r);
            Color c = care == PlaceCare.Defiled ? UiKit.Danger : care == PlaceCare.Cold ? UiKit.Soon : care == PlaceCare.LongKept ? UiKit.Gold : care == PlaceCare.Kept ? UiKit.Done : UiKit.Cool;
            list.Add((W("CC_GP_Care_" + care), c));
            if (r.holy >= 0) list.Add((W("CC_GP_Care_Holy"), UiKit.Gold));
            else if (r.unlucky >= 0) list.Add((W("CC_GP_Care_Unlucky"), UiKit.Sour));
            return list;
        }

        // ================= The gods =================

        /// <summary>A god as a card: its sign, its name in its colour, a pill, and what its place would be or why not.</summary>
        private float GodRow(Row row, float y, float w)
        {
            var g = row.g;
            bool open = row.gate == PlaceGate.Open;
            bool on = chosen == g;
            string line = open ? W("CC_GP_Win_RowOpen", GodPlacesKeep.WayHourWords(g).Named("HOUR")) : (row.why ?? "").CapitalizeFirst() + ".";
            Text.Font = GameFont.Tiny;
            float lh = Text.CalcHeight(line, w - 160f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(46f, 26f + lh + 6f);
            var rect = new Rect(0f, y, w, h);
            UiKit.Card(rect, on ? UiKit.Gold : (Color?)null, on, true);
            Disc(g, 10f, y + 10f, 26f, open ? 1f : 0.5f);
            var name = Color.Lerp(g.colour, Color.white, 0.25f);
            UiKit.LabelFit(new Rect(46f, y + 4f, w - 170f, 22f), Worship.Called(g).CapitalizeFirst(), open ? name : UiKit.WithAlpha(name, 0.6f));
            UiKit.Paragraph(46f, y + 24f, w - 160f, line, open ? UiKit.Faint : UiKit.Dim, GameFont.Tiny);
            string pill = W(open ? "CC_GP_Win_Pill_Open" : "CC_GP_Win_Pill_Not");
            Text.Font = GameFont.Tiny;
            float pw = Text.CalcSize(pill).x + 24f;
            UiKit.Pill(w - pw - 8f, y + 6f, pill, open ? UiKit.Done : UiKit.Soon, null, open ? null : row.why);
            if (!on && Widgets.ButtonInvisible(rect))
            {
                chosen = g;
                keeper = null;
                dirty = true;
            }
            return y + h + 6f;
        }

        /// <summary>The chosen god's place as it would be: its keeper, the founding gift, its rite, what it does nearby, and the spot.</summary>
        private float Chosen(God g, float y, float w)
        {
            string god = Worship.Called(g);
            y = Heading(y, w, W("CC_GP_Win_Chosen", god.Named("GOD")));

            // Its keeper.
            UiKit.LabelFit(new Rect(0f, y, w, 20f), W("CC_GP_Win_Keeper"), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            if (keepers.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_NoKeepers", god.Named("GOD")), UiKit.Soon, GameFont.Tiny) + 6f;
            else
                y = Portraits(keepers, keeper, p =>
                {
                    keeper = p;
                    dirty = true;
                }, g, y, w, false);

            // The founding gift: the thing by its own icon, how much, and its worth as silver.
            UiKit.LabelFit(new Rect(0f, y, w, 20f), W("CC_GP_Win_Gift"), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            if (!GodWorshipDef.TakesOfferings(g)) y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_NoOfferings", god.Named("GOD")), UiKit.Ink, GameFont.Tiny) + 6f;
            else if (gift == null)
                y += UiKit.Paragraph(0f, y, w, GodPlaces.GateWords(PlaceGate.NoGift, place, g).CapitalizeFirst() + ".", UiKit.Soon, GameFont.Tiny) + 6f;
            else
            {
                float x = UiKit.ThingChip(0f, y, gift.def, GenLabel.ThingLabel(gift.def, gift.Stuff, giftCount).CapitalizeFirst(), 28f, w * 0.55f) + 12f;
                DialogsUi.Silver(x, y + 2f, Mathf.RoundToInt(giftWorth), W("CC_GP_Win_GiftWorth"), W("CC_GP_Win_GiftWorth_Tip"));
                y += 32f;
                y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_GiftLine", (keeper?.LabelShort ?? "?").Named("PAWN"), god.Named("GOD"), GodPlaces.LovesWords(g).Named("KINDS")),
                    UiKit.Faint, GameFont.Tiny) + 6f;
            }

            // Its rite: when, and what is done.
            UiKit.LabelFit(new Rect(0f, y, w, 20f), W("CC_GP_Win_Rite"), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            float hx = UiKit.Pill(0f, y + 1f, GodPlacesKeep.WayHourWords(g), UiKit.Cool, Icons.Week) + 8f;
            y += UiKit.Paragraph(hx, y, w - hx, W("CC_GP_WayDo_" + GodPlacesKeep.WayOf(g)).CapitalizeFirst() + ".", UiKit.Ink, GameFont.Tiny) + 8f;

            // What the place does nearby, as its believers say.
            var effect = GodPlacesKeep.EffectOf(g);
            UiKit.LabelFit(new Rect(0f, y, w, 20f), W("CC_GP_Win_Near"), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            y += UiKit.Paragraph(0f, y, w, effect == PlaceEffect.None ? W("CC_GP_Win_NearNone") : W("CC_GP_Card_Near_" + effect, god.Named("GOD")), UiKit.Ink, GameFont.Tiny) + 6f;

            // The spot.
            var fits = GodPlaces.Fits(place, g);
            string where = GodPlaces.FitWords(g);
            string spot = fits == true && where != null ? W("CC_Wsh_Inspect_Fits", where.Named("WHERE"))
                : fits == false && where != null ? W("CC_GP_Win_SpotBad", where.Named("WHERE"))
                : W("CC_GP_Win_SpotAny");
            UiKit.LabelFit(new Rect(0f, y, w, 20f), W("CC_GP_Win_Spot"), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            y += UiKit.Paragraph(0f, y, w, spot, fits == true ? UiKit.Done : fits == false ? UiKit.Soon : UiKit.Ink, GameFont.Tiny) + 6f;
            if (Shrines.IsTemple(place)) y += UiKit.Paragraph(0f, y, w, W("CC_GP_Win_Temple", god.Named("GOD")), UiKit.Faint, GameFont.Tiny) + 6f;
            return y;
        }

        /// <summary>Portraits to pick a keeper from: the one picked ringed in gold, those who won't greyed with why.</summary>
        private static float Portraits(List<(Pawn p, string why)> list, Pawn picked, Action<Pawn> pick, God g, float y, float w, bool keeping)
        {
            const float size = 40f, gap = 8f;
            float x = 0f;
            foreach (var (p, why) in list.Take(12))
            {
                if (x + size > w)
                {
                    x = 0f;
                    y += size + 22f;
                }
                var rect = new Rect(x, y, size, size);
                bool on = p == picked;
                UiKit.Portrait(rect, p, on ? UiKit.Gold : why == null ? UiKit.Faint : UiKit.Dim, why == null ? 1f : 0.4f);
                UiKit.LabelFit(new Rect(x - 4f, y + size, size + 8f, 18f), p.LabelShort, on ? UiKit.Gold : why == null ? UiKit.Ink : UiKit.Dim, GameFont.Tiny, TextAnchor.UpperCenter);
                string tip = why ?? W(keeping ? (on ? "CC_GP_Win_KeeperIs" : "CC_GP_Win_KeeperMake") : "CC_GP_Win_KeeperTip", p.LabelShort.Named("PAWN"), Worship.Called(g).Named("GOD"));
                TooltipHandler.TipRegion(rect, tip);
                UiKit.RowHover(rect);
                if (why == null && !on && Widgets.ButtonInvisible(rect)) pick(p);
                x += size + gap + 8f;
            }
            return y + size + 24f;
        }

        /// <summary>
        /// The god's colour as a disc in a ring, the colour its believers paint it in (no god's sign by a shrine: the player's
        /// pick). Returns its width.
        /// </summary>
        private static float Disc(God g, float x, float y, float size, float alpha = 1f)
        {
            UiKit.DiscFill(new Rect(x, y, size, size), UiKit.WithAlpha(UiKit.Edge, alpha));
            UiKit.DiscFill(new Rect(x + 3f, y + 3f, size - 6f, size - 6f), UiKit.WithAlpha(g.colour, alpha));
            UiKit.DiscFill(new Rect(x + size * 0.36f, y + size * 0.36f, size * 0.28f, size * 0.28f), UiKit.WithAlpha(g.colour2, alpha * 0.9f));
            return size;
        }

        private static float Heading(float y, float w, string text)
        {
            Text.Font = GameFont.Small;
            GUI.color = UiKit.HeaderColor;
            Widgets.Label(new Rect(0f, y, w, 24f), text);
            GUI.color = Color.white;
            Widgets.DrawBoxSolid(new Rect(0f, y + 23f, w, 1f), UiKit.DividerColor);
            return y + 28f;
        }
    }
}
