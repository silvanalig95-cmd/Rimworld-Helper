using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Planning a feast with guests (Feasts.Plan): whom to invite (up to three notables, each greyed with why not), which
    /// contests (by what the colony has, each greyed with why not and its risk named before the choice), a prize from the
    /// stores, the meals the stores hold against those wanted, and who writes the invitations. Sending sets it going. In
    /// Rimfolk's frame (key "Feast"), its title in the title bar.
    /// </summary>
    public class Dialog_Feast : FramedWindow
    {
        private readonly Map home;
        private readonly HashSet<int> picked = new HashSet<int>();
        private readonly List<ContestKind> contests = new List<ContestKind>();
        private Thing prize;
        private Pawn writer;
        private Vector2 scroll;
        private float height = 600f;
        private List<Notable> candidates;
        private float builtAt = -1f;

        protected override string FrameTitle => FeastWords.P("CC_Feast_Dlg_Title", FeastWords.Name(home).Named("FEAST")).CapitalizeFirst();

        protected override Texture2D FrameIcon => Icons.Wedding ?? Icons.Visitor;

        public Dialog_Feast(Map home, Faction people = null, Notable notable = null) : base("Feast")
        {
            this.home = home ?? Homes.Seat;
            forcePause = true;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = false;
            writer = Feasts.Writer(this.home);
            Build();
            if (notable != null && Feasts.InviteWhyNot(notable, this.home) == null) picked.Add(notable.id);
            if (people != null)
                foreach (var n in candidates.Where(n => n.faction == people && Feasts.InviteWhyNot(n, this.home) == null).Take(FeastMath.MaxGuests - picked.Count))
                    picked.Add(n.id);
            // A new head the colony asked to its next feast at the gate (World/Region/NewHeads.cs) is on the list already.
            foreach (var n in candidates.Where(n => !picked.Contains(n.id) && NewHeads.Promised(n) && Feasts.InviteWhyNot(n, this.home) == null).ToList())
                if (picked.Count < FeastMath.MaxGuests) picked.Add(n.id);
            // What each invited people hopes for, offered first when the colony can hold it.
            foreach (var n in candidates.Where(n => picked.Contains(n.id)))
                foreach (ContestKind k in System.Enum.GetValues(typeof(ContestKind)))
                    if (contests.Count < FeastMath.MaxContests && !contests.Contains(k) && FeastMath.Answers(Feasts.HopeOf(n.faction), k) && Feasts.ContestWhyNot(k, this.home) == null)
                        contests.Add(k);
        }

        public override Vector2 InitialSize => new Vector2(760f, Mathf.Min(760f, UI.screenHeight - 60f));

        /// <summary>Why each candidate or contest can't be picked, worked out with the list (every two seconds), not every frame.</summary>
        private readonly Dictionary<int, string> guestWhy = new Dictionary<int, string>();
        private readonly Dictionary<ContestKind, string> contestWhy = new Dictionary<ContestKind, string>();

        /// <summary>Each candidate's face where the world ledger keeps their pawn (else their people's icon), with the list.</summary>
        private readonly Dictionary<int, Pawn> faces = new Dictionary<int, Pawn>();

        /// <summary>The cooked meals in the stores by kind, each by its own icon and its count, with the list.</summary>
        private readonly List<DialogsUi.Item> mealChips = new List<DialogsUi.Item>();

        private void Build()
        {
            candidates = Feasts.Candidates(home);
            guestWhy.Clear();
            faces.Clear();
            foreach (var n in candidates)
            {
                guestWhy[n.id] = Feasts.InviteWhyNot(n, home);
                faces[n.id] = WorldLedger.PawnOf(n.person);
            }
            contestWhy.Clear();
            foreach (ContestKind k in System.Enum.GetValues(typeof(ContestKind))) contestWhy[k] = Feasts.ContestWhyNot(k, home);
            Meals();
            builtAt = Time.realtimeSinceStartup;
        }

        /// <summary>The meals the feast would serve, by kind: the kinds the stores hold most of first, each with how many pieces.</summary>
        private void Meals()
        {
            mealChips.Clear();
            if (home == null) return;
            var count = new Dictionary<ThingDef, int>();
            foreach (var t in PlaySpots.Meals(home))
            {
                if (t?.def == null) continue;
                count.TryGetValue(t.def, out int c);
                count[t.def] = c + t.stackCount;
            }
            foreach (var kv in count.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.label))
                mealChips.Add(new DialogsUi.Item(kv.Key, kv.Value.ToStringCached(), kv.Key.label, kv.Key.LabelCap));
        }

        private string GuestWhy(Notable n) => n != null && guestWhy.TryGetValue(n.id, out var w) ? w : Feasts.InviteWhyNot(n, home);

        private string ContestWhy(ContestKind k) => contestWhy.TryGetValue(k, out var w) ? w : Feasts.ContestWhyNot(k, home);

        private List<Notable> Picked => candidates.Where(n => picked.Contains(n.id)).ToList();

        private string SendWhyNot()
        {
            string why = Feasts.PlanWhyNot(home);
            if (why != null) return why;
            if (picked.Count == 0) return FeastWords.P("CC_Feast_Why_NoGuests");
            if (writer == null || writer.Dead || writer.MapHeld != home) return FeastWords.P("CC_Feast_Why_NoWriter");
            // One letter or call to each guest, and only so many under way at once.
            if (NeighbourLetters.UnderWay + picked.Count > NotableMath.MaxOpen)
                return FeastWords.P("CC_Feast_Why_Letters", (NotableMath.MaxOpen - NeighbourLetters.UnderWay).Named("COUNT"));
            return Picked.Select(GuestWhy).FirstOrDefault(w => w != null);
        }

        protected override void DoFramedContents(Rect inRect)
        {
            if (Time.realtimeSinceStartup - builtAt > 2f) Build();
            float top = TitleTop(inRect, FrameTitle);
            var outRect = new Rect(0f, top, inRect.width, inRect.height - top - 48f);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float y = 0f;
            float w = view.width;
            y += UiKit.Paragraph(0f, y, w, FeastWords.P("CC_Feast_Dlg_Intro", FeastMath.MaxGuests.Named("GUESTS"), FeastMath.MaxContests.Named("CONTESTS")), UiKit.Faint) + 8f;

            // Guests.
            y += UiKit.SectionTitle(0f, y, w, FeastWords.P("CC_Feast_Dlg_Guests"), picked.Count, Icons.Visitor);
            if (candidates.Count == 0)
            {
                UiKit.EmptyLine(new Rect(0f, y, w, UiKit.RowDense + 4f), FeastWords.P("CC_Feast_Dlg_NoCandidates"));
                y += UiKit.RowDense + 8f;
            }
            int index = 0;
            foreach (var n in candidates)
                y += GuestRow(n, 0f, y, w, index++);
            y += UiKit.SectionGap;

            // Contests.
            y += UiKit.SectionTitle(0f, y, w, FeastWords.P("CC_Feast_Dlg_Contests"), contests.Count, Icons.Trust);
            index = 0;
            foreach (ContestKind k in System.Enum.GetValues(typeof(ContestKind)))
                y += ContestRow(k, 0f, y, w, index++);
            y += UiKit.SectionGap;

            // The prize.
            y += UiKit.SectionTitle(0f, y, w, FeastWords.P("CC_Feast_Dlg_Prize"), Icons.Promise);
            if (prize != null && (prize.Destroyed || !prize.Spawned)) prize = null;
            string prizeLabel = prize != null ? PlayGive.Label(prize).CapitalizeFirst() : FeastWords.P("CC_Feast_Dlg_NoPrize");
            float px = 0f;
            if (prize != null)
            {
                UiKit.ItemPortrait(new Rect(0f, y - 2f, 32f, 32f), prize, null, null, false, null, () => prize?.LabelCap ?? "");
                px = 38f;
            }
            int prizeWorth = prize != null ? Mathf.RoundToInt(prize.MarketValue * prize.stackCount) : 0;
            string worthWord = prize != null ? FeastWords.P("CC_UiDlg_Worth") : null;
            float worthW = prize != null ? DialogsUi.SilverWidth(prizeWorth, worthWord) + 8f : 0f;
            float prizeW = Mathf.Max(80f, Mathf.Min(w - px - worthW, 380f));
            if (prize != null) DialogsUi.Silver(px + prizeW + 8f, y + 3f, prizeWorth, worthWord);
            if (UiKit.Button(new Rect(px, y, prizeW, 28f), prizeLabel.Truncate(prizeW - 20f)))
            {
                var opts = new List<FloatMenuOption> { new FloatMenuOption(FeastWords.P("CC_Feast_Dlg_NoPrize"), () => prize = null) };
                foreach (var t in Feasts.Prizes(home))
                {
                    var thing = t;
                    opts.Add(new FloatMenuOption(FeastWords.P("CC_Feast_Dlg_PrizeIs", PlayGive.Label(thing).Named("PRIZE"), Mathf.RoundToInt(thing.MarketValue * thing.stackCount).Named("VALUE")),
                        () => prize = thing));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            y += 32f;
            y += UiKit.Paragraph(0f, y, w, FeastWords.P("CC_Feast_Dlg_PrizeNote"), UiKit.Faint, GameFont.Tiny) + 8f;

            // The feast: meals, and what the Empire expects.
            y += UiKit.SectionTitle(0f, y, w, FeastWords.P("CC_Feast_Dlg_Feast"), Icons.Wedding ?? Icons.Visitor);
            int colonists = home?.mapPawns.FreeColonistsSpawnedCount ?? 0;
            int guests = picked.Count;
            int wanted = FeastMath.MealsWanted(colonists, guests, guests * FeastMath.MaxRetinue);
            int meals = Feasts.MealsInStores(home);
            string mealsLine = FeastWords.P("CC_Feast_Dlg_Meals", meals.Named("MEALS"), wanted.Named("WANTED"), colonists.Named("COLONISTS"), guests.Named("GUESTS"));
            UiKit.Meter(new Rect(0f, y, Mathf.Min(w, 420f), UiKit.MeterHeight), PlanningLooksMath.Fill(meals, wanted), meals >= wanted ? UiKit.Good : UiKit.Soon,
                FeastWords.P("CC_UiDlg_MealsLabel"), FeastWords.P("CC_UiDlg_OfWanted", meals.Named("HAVE"), wanted.Named("WANTED")), null, mealsLine);
            y += UiKit.MeterHeight + 4f;
            if (mealChips.Count > 0) y += DialogsUi.Items(0f, y, w, mealChips) + 6f;
            else y += UiKit.Paragraph(0f, y, w, mealsLine, UiKit.Soon, GameFont.Tiny) + 4f;
            if (meals < wanted) y += UiKit.Paragraph(0f, y, w, FeastWords.P("CC_Feast_Dlg_MealsShort"), UiKit.Soon, GameFont.Tiny) + 4f;
            if (Picked.Any(n => Ages.IsEmpire(n.faction)))
                y += UiKit.Paragraph(0f, y, w, FeastWords.P(Feasts.HasInstrument(home) ? "CC_Feast_Dlg_Empire" : "CC_Feast_Dlg_EmpireNoMusic"), UiKit.Faint, GameFont.Tiny) + 4f;
            y += UiKit.Paragraph(0f, y, w, FeastWords.P("CC_Feast_Dlg_Night"), UiKit.Faint, GameFont.Tiny) + 8f;

            // Who writes.
            string writerLabel = FeastWords.P("CC_Feast_Dlg_Writer", (writer?.LabelShort ?? "?").Named("PAWN"));
            float wx = 0f;
            if (writer != null)
            {
                DialogsUi.Face(new Rect(0f, y - 1f, 30f, 30f), writer);
                wx = 36f;
            }
            if (UiKit.Button(new Rect(wx, y, Mathf.Min(w - wx, 420f), 28f), writerLabel.Truncate(400f)))
            {
                var opts = NeighbourLetters.ByWords(NeighbourLetters.Writers(home)).Select(p =>
                {
                    var pawn = p;
                    return new FloatMenuOption(pawn.LabelShort + " (" + (pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0) + ")", () => writer = pawn);
                }).ToList();
                if (opts.Count == 0) opts.Add(new FloatMenuOption(FeastWords.P("CC_Feast_Why_NoWriter"), null));
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            y += 34f;
            height = Mathf.Max(y + 10f, 100f);
            Widgets.EndScrollView();

            string why = SendWhyNot();
            if (UiKit.ActButton(new Rect(inRect.width - 220f, inRect.height - 38f, 220f, 34f), FeastWords.P("CC_Feast_Dlg_Send"), why, FeastWords.P("CC_Feast_Dlg_SendTip")))
                Send();
            if (UiKit.Button(new Rect(0f, inRect.height - 38f, 140f, 34f), "CancelButton".Translate())) Close();
        }

        private float GuestRow(Notable n, float x, float y, float w, int index)
        {
            const float h = 44f;
            var r = new Rect(x, y, w, h);
            UiKit.Zebra(r, index);
            string why = GuestWhy(n);
            bool on = picked.Contains(n.id);
            if (why == null && !on && Feasts.FeudWith(n.faction, Picked.Select(o => o.faction)) is Faction feud)
                why = FeastWords.P("CC_Feast_Why_Feud", FeastWords.People(n.faction).Named("PEOPLE"), FeastWords.People(feud).Named("OTHER"));
            bool can = why == null && (on || picked.Count < FeastMath.MaxGuests);
            bool now = on;
            Widgets.Checkbox(new Vector2(x + 4f, y + 10f), ref now, 24f, !can && !on);
            if (now != on)
            {
                if (now && can) picked.Add(n.id);
                else picked.Remove(n.id);
            }
            int regard = NotableBook.Opinion(n);
            float days = Feasts.TravelDays(n, home);
            var hope = Feasts.HopeOf(n.faction);
            var face = new Rect(x + 34f, y + 6f, 32f, 32f);
            faces.TryGetValue(n.id, out var pawn);
            UiKit.Picture(face, pawn, n.faction, Icons.Visitor, UiKit.Faint, why == null ? NotableBook.RegardColor(regard) : UiKit.Dim);
            float tx = x + 72f;
            float chipMax = Mathf.Min(200f, w * 0.34f);
            float chipW = n.faction != null ? UiKit.FactionChipWidth(n.faction, 20f, chipMax) : 0f;
            if (chipW > 0f) UiKit.FactionChip(x + w - chipW - 4f, y + 3f, n.faction, 20f, chipMax);
            UiKit.LabelFit(new Rect(tx, y + 2f, w - (tx - x) - chipW - 10f, 22f), NotableBook.Called(n), why == null ? UiKit.Ink : UiKit.Faint);
            string note = why ?? FeastWords.P("CC_Feast_Dlg_GuestNote", NotableBook.RegardWords(regard).Named("REGARD"), days.ToString("0.#").Named("DAYS"),
                FeastWords.Hope(hope).Named("HOPE"));
            UiKit.LabelFit(new Rect(tx, y + 22f, w - (tx - x) - 4f, 20f), note, why == null ? NotableBook.RegardColor(regard) : UiKit.Faint, GameFont.Tiny);
            TooltipHandler.TipRegion(r, why == null ? FeastWords.P("CC_Feast_Dlg_GuestTip", n.Name.Named("NAME"), FeastWords.Hope(hope).Named("HOPE")) : why);
            return h;
        }

        private float ContestRow(ContestKind k, float x, float y, float w, int index)
        {
            const float h = 44f;
            var r = new Rect(x, y, w, h);
            UiKit.Zebra(r, index);
            string why = ContestWhy(k);
            bool on = contests.Contains(k);
            bool can = why == null && (on || contests.Count < FeastMath.MaxContests);
            bool now = on;
            Widgets.Checkbox(new Vector2(x + 4f, y + 10f), ref now, 24f, !can && !on);
            if (now != on)
            {
                if (now && can) contests.Add(k);
                else contests.Remove(k);
            }
            bool hoped = Picked.Any(n => FeastMath.Answers(Feasts.HopeOf(n.faction), k));
            string label = FeastWords.ContestThe(k) + (hoped ? " " + FeastWords.P("CC_Feast_Dlg_Hoped") : "");
            UiKit.LabelFit(new Rect(x + 36f, y + 2f, w - 40f, 22f), label, why == null ? (hoped ? UiKit.Gold : UiKit.Ink) : UiKit.Faint);
            string note = why ?? FeastWords.P("CC_Feast_Dlg_Contest_" + k);
            UiKit.LabelFit(new Rect(x + 36f, y + 22f, w - 40f, 20f), note, UiKit.Faint, GameFont.Tiny);
            TooltipHandler.TipRegion(r, why ?? FeastWords.P("CC_Feast_Dlg_ContestTip_" + k));
            return h;
        }

        private void Send()
        {
            var plan = Feasts.Plan(home, Picked, contests, prize, writer, out string why);
            if (plan == null)
            {
                // apart: the answer to the player's own click, saying why it couldn't be sent.
                Tell.Message(NewsKind.World, Importance.Important, home, why ?? FeastWords.P("CC_Feast_Why_NoGuests"), LookTargets.Invalid, MessageTypeDefOf.RejectInput);
                return;
            }
            if (plan.prize != null) plan.prize.SetForbidden(true, false);
            // apart: the dialog's own confirmation of the invitations the player just sent; the writer sits down to them on the map.
            Tell.Message(NewsKind.World, Importance.Notable, home, FeastWords.P("CC_Feast_Msg_Sent", FeastWords.Guests(plan).Named("GUESTS"), (writer?.LabelShort ?? "?").Named("PAWN")),
                writer != null ? new LookTargets(writer) : LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
            Close();
        }
    }
}
