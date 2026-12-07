using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The colony's request board (docs/hired-work.md; docs/design/interface.md): the council window's fifth view, Hired help
    /// (first the Defense window's second view; the player, 3 December 2026: "the hired help doesn't make sense under the
    /// defense menu, since it doesn't just include defensive options"), as the council hires, pays and keeps the contracts;
    /// the Defenses page keeps a card, "Guards, escorts and bounties", that opens it. One place for everything hired: what can be
    /// asked for (guards, an escort, a bounty), each with its price from; the contracts under way as cards (their people,
    /// where it stands, the band's portraits, the pay and what was paid, the term, their spirits, and the colony's acts:
    /// renew, send a doctor, end it); the requests out with their steps and offers; and what ended lately. In This week:
    /// offers to choose, a wage the stores can't pay, a guard asking for a doctor (Needs you); contracts in steps (Under way).
    /// </summary>
    [StaticConstructorOnStartup]
    public static class HiredBoard
    {
        static HiredBoard()
        {
            Inbox.Register("hired-needs", InboxSection.Needs, 35f, NeedRows, NeedCount);
            Inbox.Register("hired-under-way", InboxSection.UnderWay, 54f, UnderWayRows);
        }

        private static ServiceBook Book => ServiceBook.Instance;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => Hired.W(key, args);

        private static Vector2 scroll;
        private static float viewH = 800f;
        private static readonly Folds folds = new Folds("lately");

        // ================= The page =================

        public static void Draw(Rect rect, Map map)
        {
            var b = Book;
            if (b == null || map == null || !map.IsPlayerHome)
            {
                float t = UiKit.PageHeader(rect, HiredUi.BoardIcon, W("CC_Hire_Board_Title"), W("CC_Hire_Board_Sub"));
                UiKit.EmptyState(new Rect(rect.x, rect.y + t, rect.width, rect.height - t), HiredUi.BoardIcon, W("CC_Hire_Board_NoHome"));
                return;
            }
            int now = Now;
            // The colony's own people hired out have their own section, For hire (Services/LendBoard.cs).
            var live = b.contracts.Where(c => c != null && c.Live && c.home == map && c.kind != HiredWork.Lend).OrderBy(c => c.made).ToList();
            var open = b.requests.Where(r => r != null && r.Live && r.home == map && !r.unasked && r.kind != HiredWork.Lend).OrderBy(r => r.posted).ToList();
            var lately = b.contracts.Where(c => c != null && !c.Live && c.home == map && c.kind != HiredWork.Lend).OrderByDescending(c => c.closed).Take(6).ToList();
            string stat = W("CC_Hire_Board_Stat", live.Count.Named("LIVE"), open.Count.Named("OPEN"));
            float top = UiKit.PageHeader(rect, HiredUi.BoardIcon, W("CC_Hire_Board_Title"), W("CC_Hire_Board_Sub"), stat);
            var outRect = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            var view = new Rect(0f, 0f, outRect.width - 16f, viewH);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float w = view.width, y = 0f;
            try
            {
                y = Asks(0f, y, w, map) + 14f;
                // The other way round: the colony's own people offered out, the asks for them and their work away.
                y = LendBoard.Section(0f, y, w, map, now, folds) + 14f;
                y += UiKit.SectionHeading(0f, y, w, W("CC_Hire_Board_UnderWay"), live.Count, folds, "live", out bool liveOpen);
                if (liveOpen)
                {
                    if (live.Count == 0) y += UiKit.Paragraph(12f, y, w - 12f, W("CC_Hire_Board_NoneLive"), UiKit.Faint, GameFont.Tiny) + 8f;
                    foreach (var c in live) y = ContractCard(c, 0f, y, w, now) + 10f;
                }
                y += 6f;
                y += UiKit.SectionHeading(0f, y, w, W("CC_Hire_Board_Asked"), open.Count, folds, "open", out bool openOpen);
                if (openOpen)
                {
                    if (open.Count == 0) y += UiKit.Paragraph(12f, y, w - 12f, W("CC_Hire_Board_NoneAsked"), UiKit.Faint, GameFont.Tiny) + 8f;
                    foreach (var r in open) y = RequestCard(r, 0f, y, w) + 10f;
                }
                y += 6f;
                y += UiKit.SectionHeading(0f, y, w, W("CC_Hire_Board_Lately"), lately.Count, folds, "lately", out bool latelyOpen);
                if (latelyOpen)
                    foreach (var c in lately) y = ClosedRow(c, 0f, y, w) + 4f;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the board", e);
            }
            finally
            {
                viewH = Mathf.Max(y + 12f, 200f);
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        // ================= What can be asked for =================

        /// <summary>Three tiles side by side (stacked when narrow): guards, an escort, a bounty; each with what it is, its price from, and its act greyed with why not.</summary>
        private static int leastAge = -1;
        private static float leastAt = -10f;

        /// <summary>The lowest age among the peoples at peace with the colony who can send fighters (their wage is the least), looked at every few seconds.</summary>
        private static int LeastAge()
        {
            if (Time.realtimeSinceStartup - leastAt < 3f && leastAge >= 0) return leastAge;
            leastAt = Time.realtimeSinceStartup;
            int least = 3;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
                if (f != null && !f.IsPlayer && !f.Hidden && !f.defeated && f.def != null && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer))
                    least = Mathf.Min(least, Peoples.AgeOf(f));
            return leastAge = least;
        }

        private static List<(Texture2D icon, string title, string line, string from, string per, string act, string why, Action go, bool gameIcon)> tiles, workTiles, worldTiles;
        private static float tilesAt = -10f;
        private static Map tilesFor;

        /// <summary>
        /// The tiles' words, prices and why-nots, worked out once a second (the enemies on the land, the stores): the defence
        /// three (guards, an escort, a bounty) and work and skills (builders, harvest hands, carriers, a doctor, a master, a
        /// tamer), each by its own icon, its price from by the cheapest people at peace, and its act greyed with why not.
        /// </summary>
        private static void Tiles(Map map)
        {
            if (tiles != null && tilesFor == map && Time.realtimeSinceStartup - tilesAt < 1f && Time.realtimeSinceStartup >= tilesAt) return;
            tilesFor = map;
            tilesAt = Time.realtimeSinceStartup;
            int age = LeastAge();
            int least = HiredMath.GuardDayWage(ServiceMath.GuardsLeast, age, GuardLiving.Beds, false);
            int escort = HiredMath.EscortDayWage(ServiceMath.GuardsLeast, age, false);
            var enemies = Bounties.AllOnLand(map, true);
            tiles = new List<(Texture2D icon, string title, string line, string from, string per, string act, string why, Action go, bool gameIcon)>
            {
                (HiredUi.GuardsIcon, W("CC_Hire_Ask_Guards"), W("CC_Hire_Ask_Guards_Line"), least.ToString(), Hired.Per(HiredWork.Guards, ServicePayWhen.PerDay), W("CC_Hire_Ask_Guards_Act"),
                    Services.PostWhyNot(map, 0, HiredWork.Guards), () => Find.WindowStack.Add(new Dialog_Hire(map, HiredWork.Guards)), false),
                (HiredUi.EscortIcon, W("CC_Hire_Ask_Escort"), W("CC_Hire_Ask_Escort_Line"), escort.ToString(), Hired.Per(HiredWork.Escort, ServicePayWhen.PerDay), W("CC_Hire_Ask_Escort_Act"),
                    !RimfolkPatches.On ? W("CC_Hire_Why_Hooks") : Services.PostWhyNot(map, 0, HiredWork.Escort), () => Find.WindowStack.Add(new Dialog_Hire(map, HiredWork.Escort)), false),
                (HiredUi.BountyIcon, W("CC_Hire_Ask_Bounty"), enemies.Count == 0 ? W("CC_Hire_Ask_Bounty_None") : W("CC_Hire_Ask_Bounty_Line", Bounties.About(enemies).Named("ABOUT")),
                    ServiceMath.MinPrice.ToString(), null, W("CC_Hire_Ask_Bounty_Act"), enemies.Count == 0 ? Services.W("CC_Svc_Why_NoEnemies") : Services.PostWhyNot(map, 0),
                    () => Find.WindowStack.Add(new Dialog_Bounty(map, Bounties.AllOnLand(map, true).Take(1).ToList(), 2)), false)
            };
            (Texture2D, string, string, string, string, string, string, Action, bool) Work(HiredWork k, string from, string per, string extraWhy)
            {
                var kind = k;
                return (HandsUi.KindIcon(k), Hands.W("CC_Work_Ask_" + k), Hands.W("CC_Work_Ask_" + k + "_Line"), from, per, Hands.W("CC_Work_Ask_" + k + "_Act"),
                    extraWhy ?? Services.PostWhyNot(map, 0, k), () => Find.WindowStack.Add(new Dialog_HireHands(map, kind)), true);
            }
            bool anyBlueprint = map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Any(t => t.Faction == Faction.OfPlayer)
                                || map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame).Any(t => t.Faction == Faction.OfPlayer);
            workTiles = new List<(Texture2D icon, string title, string line, string from, string per, string act, string why, Action go, bool gameIcon)>
            {
                Work(HiredWork.Builders, Hands.Rate(HandsMath.BuildRate(age, 10)), Hands.W("CC_Work_Per_ThousandWork"), anyBlueprint ? null : Hands.W("CC_Work_Why_LayOutFirst")),
                Work(HiredWork.Harvest, HandsMath.HandsDayWage(1, age).ToString(), Hands.W("CC_Work_Per_DayEach"), null),
                Work(HiredWork.Haulers, Hands.Share(ServiceMath.HaulCut), Hands.W("CC_Work_Per_Sale"), Haulers.Towns(map).Count == 0 ? Hands.W("CC_Work_Why_NoTown") : null),
                Work(HiredWork.Doctor, HandsMath.DoctorDayWage(age, ServiceMath.DoctorSkillLeast).ToString(), Hired.W("CC_Hire_Per_Day"), null),
                Work(HiredWork.Teacher, HandsMath.MasterDayWage(age, ServiceMath.MasterSkillLeast).ToString(), Hired.W("CC_Hire_Per_Day"), null),
                Work(HiredWork.Tamer, HandsMath.TrainFee(age).ToString(), Hands.W("CC_Work_Per_Trained"), null)
            };
            // The world and goods (Services/WorldHire.cs): scouts, a guide, a messenger, an order for goods, a commissioned piece.
            (Texture2D, string, string, string, string, string, string, Action, bool) Far(HiredWork k, string from, string per, string extraWhy)
            {
                var kind = k;
                return (WorldBoard.KindIcon(k), WorldHire.W("CC_Far_Ask_" + k), WorldHire.W("CC_Far_Ask_" + k + "_Line"), from, per, WorldHire.W("CC_Far_Ask_" + k + "_Act"),
                    extraWhy ?? Services.PostWhyNot(map, 0, k), () => Find.WindowStack.Add(new Dialog_HireWorld(map, kind)), false);
            }
            var cheapest = Commissions.All(PieceKind.Weapon).FirstOrDefault();
            bool towns = Haulers.Towns(map).Count > 0;
            worldTiles = new List<(Texture2D icon, string title, string line, string from, string per, string act, string why, Action go, bool gameIcon)>
            {
                Far(HiredWork.Scouts, HiredWorldMath.ScoutWages(1, age, 1).ToString(), WorldHire.W("CC_Far_Per_ScoutDay"), null),
                Far(HiredWork.Guide, HiredWorldMath.GuideDayWage(age).ToString(), Hired.W("CC_Hire_Per_DayAway"), RimfolkPatches.On ? null : WorldHire.W("CC_Far_Why_Hooks")),
                Far(HiredWork.Messenger, HiredWorldMath.MessengerPrice(age, 1f, 1).ToString(), WorldHire.W("CC_Far_Per_Trip"), null),
                Far(HiredWork.Order, HiredWorldMath.OrderRoadFee(10f, false, age, 20f).ToString(), WorldHire.W("CC_Far_Per_RoadFee"), towns ? null : Hands.W("CC_Work_Why_NoTown")),
                Far(HiredWork.Commission, (cheapest == null ? 0 : HiredWorldMath.CommissionPrice(Commissions.Worth(cheapest, Commissions.DefaultStuff(cheapest)), 2, ServiceMath.CraftSkillLeast)).ToString(),
                    WorldHire.W("CC_Far_Per_Piece"), cheapest == null ? WorldHire.W("CC_Far_Why_NoPiece") : null)
            };
        }

        private static float Asks(float x, float y, float w, Map map)
        {
            Tiles(map);
            y += UiKit.SectionTitle(x, y, w, W("CC_Hire_Board_Defence"), HiredUi.GuardsIcon);
            y = TileRows(tiles, x, y, w, 150f) + 12f;
            y += UiKit.SectionTitle(x, y, w, Hands.W("CC_Work_Board_Title"), HandsUi.BuildersIcon);
            y = TileRows(workTiles, x, y, w, 140f) + 12f;
            y += UiKit.SectionTitle(x, y, w, WorldHire.W("CC_Far_Board_Title"), WorldBoard.KindIcon(HiredWork.Scouts));
            return TileRows(worldTiles, x, y, w, 140f);
        }

        /// <summary>Tiles three to a row (stacked when narrow): each with its icon, what it is, its price from as a silver chip, and its act.</summary>
        private static float TileRows(List<(Texture2D icon, string title, string line, string from, string per, string act, string why, Action go, bool gameIcon)> list, float x, float y,
            float w, float th)
        {
            bool row = w >= 600f;
            float tw = row ? (w - 20f) / 3f : w;
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                var r = row ? new Rect(x + i % 3 * (tw + 10f), y + i / 3 * (th + 10f), tw, th) : new Rect(x, y + i * (th + 8f), tw, th);
                UiKit.Card(r, null, false, false);
                // The game's own icon for the work in its own colours; Rimfolk's in the heading's.
                UiKit.Icon(new Rect(r.x + 10f, r.y + 10f, 28f, 28f), t.icon, t.gameIcon ? Color.white : UiKit.Heading);
                UiKit.LabelFit(new Rect(r.x + 46f, r.y + 8f, r.width - 54f, 24f), t.title, UiKit.Ink, GameFont.Small);
                UiKit.Paragraph(r.x + 46f, r.y + 30f, r.width - 54f, t.line, UiKit.Faint, GameFont.Tiny);
                float cy = r.yMax - 62f;
                UiKit.LabelFit(new Rect(r.x + 10f, cy, 40f, 22f), W("CC_Hire_Ask_From"), UiKit.Faint, GameFont.Tiny);
                HiredUi.Chip(r.x + 46f, cy, HiredUi.IconOf(ThingDefOf.Silver), Color.white, t.from, t.per, W("CC_Hire_Ask_From_Tip"), r.width - 56f);
                if (UiKit.ActButton(new Rect(r.x + 10f, r.yMax - 36f, r.width - 20f, 28f), t.act, t.why, t.line)) t.go();
            }
            return row ? y + (list.Count + 2) / 3 * (th + 10f) - 10f : y + list.Count * (th + 8f);
        }

        // ================= A contract =================

        private static string StatusWord(ServiceContract c, out Color color)
        {
            color = UiKit.Cool;
            if (c.stage == DealStage.Agreed)
            {
                color = UiKit.Soon;
                return W("CC_Hire_Status_Road");
            }
            switch (c.kind)
            {
                case HiredWork.Guards:
                    if (c.missedAt >= 0)
                    {
                        color = UiKit.Danger;
                        return W("CC_Hire_Status_Unpaid");
                    }
                    if (c.holding)
                    {
                        color = UiKit.Soon;
                        return W("CC_Hire_Status_Holding");
                    }
                    if (c.fightSeen)
                    {
                        color = UiKit.Danger;
                        return W("CC_Hire_Status_Fighting");
                    }
                    color = UiKit.Good;
                    return W("CC_Hire_Status_Watch");
                case HiredWork.Escort:
                    if (c.away < 0)
                    {
                        color = UiKit.Cool;
                        return W("CC_Hire_Status_Waiting");
                    }
                    color = UiKit.Good;
                    return W("CC_Hire_Status_Away");
                default:
                    color = UiKit.Warm;
                    return W("CC_Hire_Status_Hunting");
            }
        }

        /// <summary>The band of a contract: guards and escorts their own; a bounty's hunters their war band's.</summary>
        private static List<Pawn> BandOf(ServiceContract c)
        {
            if (c.kind != HiredWork.Bounty) return c.pawns;
            var band = CampTracker.WarBandAt(c.home);
            return band != null && band.contract == c.id ? band.pawns : new List<Pawn>();
        }

        private static float ContractCard(ServiceContract c, float x, float y, float w, int now)
        {
            // Work and skills have cards of their own (Services/HandsBoard.cs), the same acts along the foot.
            if (HandsMath.IsHands(c.kind))
            {
                float right = x + w - 12f, foot = y + HandsBoard.Height(c, w >= 620f) - 34f;
                return HandsBoard.Card(c, x, y, w, now, (label, why, tip, go) => Act(ref right, foot, label, why, tip, go));
            }
            // The world and goods: cards of their own too (Services/WorldBoard.cs).
            if (HiredWorldMath.IsWorld(c.kind))
            {
                float right = x + w - 12f, foot = y + WorldBoard.Height(c, w >= 620f) - 34f;
                return WorldBoard.Card(c, x, y, w, now, (label, why, tip, go) => Act(ref right, foot, label, why, tip, go));
            }
            bool wide = w >= 620f;
            // A bounty's card as tall as a guard's when wide (its pay used to sit under its foot); narrow, its steps and the
            // hunted go under the rest.
            float h = c.kind == HiredWork.Bounty ? (wide ? 132f : 204f) : wide ? 132f : 232f;
            var r = new Rect(x, y, w, h);
            UiKit.Card(r, c.people != null ? c.people.Color : (Color?)null, false, false);
            float lx = r.x + 12f, ly = r.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), HiredUi.KindIcon(c.kind), HiredUi.KindTint(c.kind));
            float fx = lx + 26f;
            fx += HiredUi.People(fx, ly, c.people, 260f) + 8f;
            string status = StatusWord(c, out var sc);
            HiredUi.Status(fx, ly + 2f, status, sc);
            UiKit.LabelFit(new Rect(lx, ly + 26f, (wide ? w * 0.55f : w - 24f), 22f), c.about.CapitalizeFirst(), UiKit.Ink, GameFont.Small);
            // The band, and how guards live (their own camp and where, or the colony's beds and how many).
            float by = ly + 52f;
            float bandW = HiredUi.Band(lx, by, BandOf(c), 26f);
            if (c.kind == HiredWork.Guards)
                HiredUi.Chip(lx + bandW + 10f, by + 2f, IconOfLiving(c), Color.white, W(c.living == GuardLiving.Camp ? "CC_Hire_Living_Camp" : "CC_Hire_Living_Beds"), LivingNote(c), null,
                    (wide ? w * 0.56f : w - 24f) - bandW - 10f);
            // The pay: the price a day or a season, what was paid so far, what is earned and not yet paid.
            float py = by + 34f;
            float px = lx, pmax = wide ? r.x + w * 0.56f : r.xMax - 12f;
            if (c.kind == HiredWork.Bounty) HiredUi.Coin(px, py, c.pay, c.silver, c.goods, c.count, W("CC_Hire_WhenDone"));
            else
            {
                px += HiredUi.Coin(px, py, c.pay, c.silver, c.goods, c.count, Hired.Per(c.kind, c.when), null, pmax - px) + 8f;
                if (c.paid > 0 && px < pmax - 60f) px += HiredUi.Coin(px, py, c.pay, c.paid, c.goods, c.paid, W("CC_Hire_PaidSoFar"), null, pmax - px) + 8f;
                int owing = Hired.Owing(c, now);
                if (owing > 0 && px < pmax - 60f) HiredUi.Coin(px, py, c.pay, owing, c.goods, owing, W("CC_Hire_Owing"), null, pmax - px);
            }
            // On the right when wide, else under the rest: the trip's steps (as work and world cards show theirs), then the term
            // and their spirits, an escort's days away, a bounty's hunted.
            float mx = wide ? r.x + w * 0.58f : lx, mw = wide ? w * 0.42f - 24f : w - 24f, my = wide ? ly + 2f : py + 32f;
            if (c.kind == HiredWork.Bounty)
            {
                // The hunt's steps, and the enemies it is on by their faces (those dealt with ticked off) with how many are left.
                huntSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), Services.W("CC_Svc_Step_Road"), Services.W("CC_Svc_Step_Hunting") };
                UiKit.Steps(mx, my, mw, huntSteps, DefenseLooksMath.HuntStep(c.stage == DealStage.Running));
                DefenseUi.Hunted(mx, my + 36f, mw, c.targets, c.home);
                return y + h;
            }
            guardSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), Services.W("CC_Svc_Step_Road"), W("CC_Hire_Step_Watch") };
            escortSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Hire_Step_Gate"), W("CC_Hire_Step_Away") };
            if (c.stage == DealStage.Running)
            {
                if (c.kind == HiredWork.Guards)
                {
                    HiredUi.Term(new Rect(mx, my, mw, UiKit.MeterHeight), c, now);
                    HiredUi.Morale(new Rect(mx, my + 32f, mw, UiKit.MeterHeight), c.morale);
                }
                else if (c.away >= 0)
                    UiKit.Meter(new Rect(mx, my, mw, UiKit.MeterHeight), 1f, UiKit.Cool, W("CC_Hire_Away_Label"), W("CC_Hire_Away_Days", HiredMath.DaysOwed(c.away, now).Named("DAYS")));
                else
                {
                    // Waiting at the gate: the escort's steps, the words under them.
                    UiKit.Steps(mx, my, mw, escortSteps, 1);
                    UiKit.Paragraph(mx, my + 34f, mw, W("CC_Hire_Escort_WaitingLine"), UiKit.Faint, GameFont.Tiny);
                }
            }
            // On the road: the steps, the one they are at lit.
            else UiKit.Steps(mx, my, mw, c.kind == HiredWork.Guards ? guardSteps : escortSteps, 1);
            // The colony's acts, right to left: wide, in the right column under the bars; narrow, along the card's foot.
            float ay = wide ? py : r.yMax - 34f, ax = r.xMax - 12f;
            Act(ref ax, ay, W("CC_Hire_Act_End"), c.stage != DealStage.Running ? W("CC_Hire_Why_NotYet") : c.kind == HiredWork.Escort && c.away >= 0 ? W("CC_Hire_Why_Away") : null,
                W(c.kind == HiredWork.Escort ? "CC_Hire_Act_EndEscort_Tip" : "CC_Hire_Act_End_Tip"), () =>
                {
                    if (c.kind == HiredWork.Escort) Escorts.Dismiss(c);
                    else Guards.Dismiss(c);
                });
            if (c.kind == HiredWork.Guards && c.stage == DealStage.Running)
            {
                Act(ref ax, ay, W("CC_Hire_Act_Doctor"), Guards.DoctorWhyNot(c), W("CC_Hire_Act_Doctor_Tip"), () => Guards.SendDoctor(c));
                if (c.days > 0) Act(ref ax, ay, W("CC_Hire_Act_Renew"), Guards.RenewWhyNot(c), W("CC_Hire_Act_Renew_Tip"), () => Guards.Renew(c));
            }
            return y + h;
        }

        private static Texture2D IconOfLiving(ServiceContract c) => HiredUi.IconOf(c.living == GuardLiving.Camp ? ThingDefOf.Campfire : ThingDefOf.Bed) ?? HiredUi.GuardsIcon;

        private static readonly Dictionary<int, (float at, string note)> notes = new Dictionary<int, (float, string)>();

        /// <summary>Where their camp is, or so many beds for so many of them; the beds counted once a second.</summary>
        private static string LivingNote(ServiceContract c)
        {
            if (c.living == GuardLiving.Camp) return Guards.CampOf(c)?.place;
            float t = Time.realtimeSinceStartup;
            if (notes.TryGetValue(c.id, out var kept) && t - kept.at < 1f && t >= kept.at) return kept.note;
            int beds = Guards.BedsFor(c).Sum(b => b.SleepingSlotsCount);
            string note = W("CC_Hire_Living_BedsNote", beds.Named("COUNT"), Hired.Alive(c).Count.Named("NEED"));
            if (notes.Count > 32) notes.Clear();
            notes[c.id] = (t, note);
            return note;
        }

        /// <summary>A button right to left along the card's foot; <paramref name="right"/> moves to the next one's right edge.</summary>
        private static void Act(ref float right, float y, string label, string why, string tip, Action go)
        {
            float bw = UiKit.ActButtonWidth(label);
            var br = new Rect(right - bw, y, bw, 26f);
            if (UiKit.ActButton(br, label, why, tip))
                try
                {
                    go();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hired: an act on the board", e);
                }
            right = br.x - 8f;
        }

        // ================= A request =================

        private static string[] steps, huntSteps;

        private static float RequestCard(ServiceRequest r, float x, float y, float w)
        {
            float h = 104f;
            var rect = new Rect(x, y, w, h);
            UiKit.Card(rect, null, false, false);
            float lx = rect.x + 12f, ly = rect.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), HiredUi.KindIcon(r.kind), HiredUi.KindTint(r.kind));
            UiKit.LabelFit(new Rect(lx + 26f, ly, w * 0.5f, 24f), (r.kind == HiredWork.Bounty ? W("CC_Hire_Req_Bounty", r.about.Named("ABOUT")) : r.about).CapitalizeFirst(), UiKit.Ink);
            var heard = r.Heard.Count();
            float px = lx + 26f + Mathf.Min(w * 0.5f, Text.CalcSize(r.about ?? "").x + 120f) + 8f;
            if (heard > 0) HiredUi.Status(Mathf.Min(px, rect.xMax - 140f), ly + 3f, W("CC_Hire_Req_Offers", heard.Named("COUNT")), UiKit.Good);
            steps ??= new[] { Services.W("CC_Svc_Step_Sending"), Services.W("CC_Svc_Step_Out"), Services.W("CC_Svc_Step_Offers") };
            float stepsW = Mathf.Min(360f, w * 0.5f);
            UiKit.Steps(lx, ly + 30f, stepsW, steps, r.stage == RequestStage.Sending ? 0 : heard == 0 ? 1 : 2);
            // A bounty asked for: the enemies it is on by their faces, beside the steps where the card has room for them.
            if (r.kind == HiredWork.Bounty && r.targets.Count > 0)
            {
                float hx = lx + stepsW + 16f;
                DefenseUi.Hunted(hx, ly + 28f, rect.xMax - 12f - hx, r.targets, r.home);
            }
            float cy = ly + 58f, cx = lx;
            cx += HiredUi.People(cx, cy, r.to, 200f) + 8f;
            if (HandsMath.IsHands(r.kind))
            {
                // Work and skills: what the colony offered, and what is held from the stores for it while it is open.
                if (r.silver > 0) cx += HiredUi.Silver(cx, cy, r.silver, Hands.W("CC_Work_Req_Held"), Hands.W("CC_Work_Win_Held")) + 8f;
                if (r.kind == HiredWork.Haulers && Haulers.LoadDef(r.work) is ThingDef load) HandsUi.CountChip(cx, cy, load, r.work.loadCount);
            }
            else if (HiredWorldMath.IsWorld(r.kind))
            {
                // The world and goods: what is held for it, and what it is about by its own icon (the goods, the piece, the seek).
                if (r.silver > 0) cx += HiredUi.Silver(cx, cy, r.silver, Hands.W("CC_Work_Req_Held"), Hands.W("CC_Work_Win_Held")) + 8f;
                var rw = r.work;
                if (r.kind == HiredWork.Order && Haulers.LoadDef(rw) is ThingDef goods) HandsUi.CountChip(cx, cy, goods, rw.loadCount);
                else if (r.kind == HiredWork.Commission && Commissions.PieceDef(rw) is ThingDef piece)
                {
                    var ir = new Rect(cx, cy - 3f, 26f, 26f);
                    Widgets.ThingIcon(ir, piece, Commissions.StuffDef(rw, piece));
                    UiKit.Pill(cx + 30f, cy + 2f, WorldBoard.QualityWord(rw.quality), WorldBoard.QualityColor(rw.quality));
                }
                else if (r.kind == HiredWork.Scouts && rw != null) HiredUi.Chip(cx, cy, WorldBoard.SeekIcon(rw.seek), UiKit.Heading, Scouts.SeekWords(rw), null, null, rect.xMax - cx - 240f);
            }
            else cx += r.kind == HiredWork.Bounty ? HiredUi.Silver(cx, cy, r.silver, W("CC_Hire_WhenDone")) : HiredUi.Silver(cx, cy, r.silver, Hired.Per(r.kind, r.payWhen));
            float ax = rect.xMax - 12f, ay = rect.yMax - 34f;
            Act(ref ax, ay, W("CC_Hire_Act_TakeBack"), null, Services.W("CC_Svc_Withdraw_Tip"), () => Services.Withdraw(r));
            Act(ref ax, ay, W("CC_Hire_Act_Offers"), r.stage == RequestStage.Sending ? Services.W("CC_Svc_Why_NotYet") : null, Services.W("CC_Svc_Gizmo_Offers_Desc"),
                () => Find.WindowStack.Add(new Dialog_BountyOffers(r)));
            return y + h;
        }

        // ================= Lately =================

        private static float ClosedRow(ServiceContract c, float x, float y, float w)
        {
            const float h = 28f;
            var r = new Rect(x, y, w, h);
            Widgets.DrawBoxSolid(r, UiKit.ZebraFill);
            UiKit.Icon(new Rect(x + 6f, y + 5f, 18f, 18f), HiredUi.KindIcon(c.kind), HiredUi.KindTint(c.kind, 0.6f));
            float cx = x + 30f;
            cx += HiredUi.People(cx, y + 3f, c.people, 200f) + 8f;
            bool kept = c.stage == DealStage.Kept;
            bool broken = c.stage == DealStage.Broken;
            cx += HiredUi.Status(cx, y + 5f, W(kept ? "CC_Hire_Closed_Kept" : broken ? "CC_Hire_Closed_Broken" : "CC_Hire_Closed_Ended"), kept ? UiKit.Good : broken ? UiKit.Danger : UiKit.Faint) + 8f;
            if (c.paid > 0) cx += HiredUi.Coin(cx, y + 3f, c.pay, c.paid, c.goods, c.paid, W("CC_Hire_PaidInAll")) + 8f;
            float end = r.xMax - 6f;
            if (WorldBoard.CanShowFound(c))
            {
                // Scouts who found a place: the world map shows it.
                string label = WorldHire.W("CC_Far_Act_ShowFound");
                float bw = UiKit.ActButtonWidth(label);
                if (UiKit.ActButton(new Rect(end - bw, y + 1f, bw, h - 2f), label, null, WorldHire.W("CC_Far_Act_ShowFound_Tip", (c.work.foundName ?? "?").Named("PLACE")))) WorldBoard.ShowFound(c);
                end -= bw + 6f;
            }
            UiKit.LabelFit(new Rect(cx, y, end - cx, h), c.about, UiKit.Faint, GameFont.Tiny);
            return y + h;
        }

        // ================= This week =================

        private static IEnumerable<ServiceRequest> Choosing() =>
            Book?.requests.Where(r => r != null && r.Live && !r.unasked && r.kind != HiredWork.Bounty && r.kind != HiredWork.Lend && r.stage == RequestStage.Open && r.Heard.Any())
            ?? Enumerable.Empty<ServiceRequest>();

        /// <summary>Guards and hired hands who stay (they are paid while here, and can be hurt here).</summary>
        private static bool Staying(HiredWork k) => k == HiredWork.Guards || HandsMath.Stays(k);

        private static IEnumerable<ServiceContract> Unpaid() =>
            Book?.contracts.Where(c => c != null && c.Live && Staying(c.kind) && c.missedAt >= 0) ?? Enumerable.Empty<ServiceContract>();

        private static IEnumerable<ServiceContract> Hurt() =>
            Book?.contracts.Where(c => c != null && c.Live && Staying(c.kind) && c.stage == DealStage.Running && c.doctorAsked >= 0 && Now - c.doctorAsked < GenDate.TicksPerDay
                                       && Guards.DoctorWhyNot(c) == null) ?? Enumerable.Empty<ServiceContract>();

        private static int NeedCount() => Choosing().Count() + Unpaid().Count() + Hurt().Count();

        private static void Open() => Pages.Open("Hired");

        private static void NeedRows(List<WeekRow> rows)
        {
            if (rows == null) return;
            try
            {
                foreach (var r in Choosing())
                {
                    var req = r;
                    rows.Add(new WeekRow
                    {
                        icon = HiredUi.KindIcon(r.kind), color = UiKit.Soon, text = WeekModel.AtHome(r.home, W("CC_Hire_Week_Offers", r.Heard.Count().Named("COUNT"), r.about.Named("ABOUT"))),
                        act = Services.W("CC_Svc_Week_Choose"), actRun = () => Find.WindowStack.Add(new Dialog_BountyOffers(req)), click = Open, order = r.wordOut, about = r
                    });
                }
                foreach (var c in Unpaid())
                    rows.Add(new WeekRow
                    {
                        icon = Icons.Warning, color = UiKit.Danger, faction = c.people,
                        text = WeekModel.AtHome(c.home, W(HandsMath.IsHands(c.kind) ? "CC_Work_Week_Unpaid" : "CC_Hire_Week_Unpaid",
                            ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"))),
                        act = W("CC_Hire_Week_Look"), actRun = Open, click = Open, order = c.missedAt, about = c
                    });
                foreach (var c in Hurt())
                {
                    var con = c;
                    rows.Add(new WeekRow
                    {
                        icon = Icons.Heart, color = UiKit.Soon, faction = c.people,
                        text = WeekModel.AtHome(c.home, W(HandsMath.IsHands(c.kind) ? "CC_Work_Week_Doctor" : "CC_Hire_Week_Doctor",
                            ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"))),
                        act = W("CC_Hire_Act_Doctor"), actRun = () => Guards.SendDoctor(con), click = Open, order = c.doctorAsked, about = c
                    });
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: this week's needs", e);
            }
        }

        private static string[] guardSteps, escortSteps;

        private static void UnderWayRows(List<WeekRow> rows)
        {
            var b = Book;
            if (rows == null || b == null) return;
            try
            {
                guardSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), Services.W("CC_Svc_Step_Road"), W("CC_Hire_Step_Watch") };
                escortSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Hire_Step_Gate"), W("CC_Hire_Step_Away") };
                foreach (var c in b.contracts)
                {
                    if (c == null || !c.Live || c.kind == HiredWork.Bounty || c.kind == HiredWork.Lend) continue;
                    if (HandsMath.IsHands(c.kind))
                    {
                        // Work and skills: a crew's steps (taken, on the road, at work); carriers' trip (taken, the gate, there, the town, back).
                        bool haul = c.kind == HiredWork.Haulers;
                        int now = Now;
                        rows.Add(new WeekRow
                        {
                            icon = HiredUi.KindIcon(c.kind), color = UiKit.Warm, faction = c.people,
                            text = WeekModel.AtHome(c.home, Hands.W("CC_Work_Week_UnderWay", ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"),
                                c.about.Named("ABOUT"))),
                            steps = haul ? HandsBoard.HaulSteps : HandsBoard.HandSteps, step = haul ? HandsBoard.HaulStepIndex(c, now) : c.stage == DealStage.Agreed ? 1 : 2,
                            follow = ThingRefs.Of(c.people), click = Open, order = c.made
                        });
                        continue;
                    }
                    if (HiredWorldMath.IsWorld(c.kind))
                    {
                        // The world and goods: the trip's steps (Services/WorldBoard.cs).
                        rows.Add(new WeekRow
                        {
                            icon = HiredUi.KindIcon(c.kind), color = UiKit.Warm, faction = c.people,
                            text = WeekModel.AtHome(c.home, WorldHire.W("CC_Far_Week_UnderWay", ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"),
                                c.about.Named("ABOUT"))),
                            steps = WorldBoard.Steps(c.kind), step = WorldBoard.StepIndex(c, Now), follow = ThingRefs.Of(c.people), click = Open, order = c.made
                        });
                        continue;
                    }
                    bool guards = c.kind == HiredWork.Guards;
                    int step = c.stage == DealStage.Agreed ? 1 : guards ? 2 : c.away < 0 ? 1 : 2;
                    rows.Add(new WeekRow
                    {
                        icon = HiredUi.KindIcon(c.kind), color = UiKit.Warm, faction = c.people,
                        text = WeekModel.AtHome(c.home, W(guards ? "CC_Hire_Week_Guards" : "CC_Hire_Week_Escort", ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"),
                            c.fighters.Named("COUNT"))),
                        steps = guards ? guardSteps : escortSteps, step = step, follow = ThingRefs.Of(c.people), click = Open, order = c.made
                    });
                }
                foreach (var r in b.requests)
                {
                    if (r == null || !r.Live || r.unasked || r.kind == HiredWork.Bounty || r.kind == HiredWork.Lend || r.Heard.Any()) continue;
                    var req = r;
                    rows.Add(new WeekRow
                    {
                        icon = HiredUi.KindIcon(r.kind), color = UiKit.Cool, text = WeekModel.AtHome(r.home, W("CC_Hire_Week_Posted", r.about.Named("ABOUT"))),
                        steps = new[] { Services.W("CC_Svc_Step_Sending"), Services.W("CC_Svc_Step_Out"), Services.W("CC_Svc_Step_Offers") }, step = r.stage == RequestStage.Sending ? 0 : 1,
                        click = Open, order = r.posted
                    });
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: this week's under way", e);
            }
        }
    }
}
