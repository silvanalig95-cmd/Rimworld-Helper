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
    /// Asking for help with the world and goods (docs/hired-work.md, "The world and goods"): scouts (what to look for, each
    /// with its icon and how likely they find it; the kind of goods for a market by the game's own category icons; how many
    /// and how long; their reach as a ring on a small sketch of the region), a guide (what they do for a journey, each part
    /// by its icon), a messenger (the errand: the letters in the mailbag, an open request's word, a warning to a people of an
    /// enemy near, by their icons and colours), an order for goods (what the region's towns have in stock by each good's
    /// icon, how much, rare goods marked, half up front), a commissioned piece (its kind, the piece by its icon from every
    /// one the player's mods and the game make, its material by the material's icon, the quality hoped for as pills over a
    /// bar of the odds a craftsman's skill gives). Then what the colony offers (its price as a chip and its parts as a bar),
    /// who hears it (each people with why and how likely), and how the word goes out. In Rimfolk's frame (key "Hire").
    /// </summary>
    public class Dialog_HireWorld : FramedWindow
    {
        public class Draft
        {
            public Faction to;
            public bool generous, goodsOk = true;
            public ScoutSeek seek = ScoutSeek.Ruins;
            public string seekGoods;
            public int scouts = 2, days = 7;
            public MessageErrand message = MessageErrand.Letters;
            public List<int> letters = new List<int>();
            public int requestOf = -1;
            public Faction warned, enemy;
            public ThingDef goods;
            public int count;
            public bool halfAhead;
            public PieceKind piece = PieceKind.Weapon;
            public ThingDef thing, stuff;
            public int quality = 3;
            public string filter = "";
            public int page;
        }

        private readonly Map map;
        private readonly HiredWork kind;
        private readonly Draft d;
        private Vector2 scroll;
        private float viewH = 900f;

        private bool dirty = true;
        private float workedAt = -1f;
        private List<Bounties.Taker> takers = new List<Bounties.Taker>();
        private int price, free, age = 1;
        private bool fits;
        private WordWay way;
        private string wayWhy, postWhy;
        private Pawn by;
        private Faction basis;
        private WorkOrder order;

        // What the work is on, worked out with the rest.
        private List<NeighbourLetter> takeable = new List<NeighbourLetter>();
        private List<ServiceRequest> requests = new List<ServiceRequest>();
        private List<Faction> friends = new List<Faction>();
        private List<Faction> enemies = new List<Faction>();
        private List<(ThingDef def, int stock, int towns)> regionGoods = new List<(ThingDef, int, int)>();
        private int regionStock, regionTowns, mostCount;
        private bool rare;
        private Settlement goodsTown;
        private TechLevel mostTech = TechLevel.Undefined;
        private List<ThingDef> pieces = new List<ThingDef>();
        private List<ThingDef> stuffs = new List<ThingDef>();

        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        protected override string FrameTitle => W("CC_Far_Win_Title_" + kind);

        protected override Texture2D FrameIcon => WorldBoard.KindIcon(kind);

        public Dialog_HireWorld(Map map, HiredWork kind, Draft draft = null) : base("Hire")
        {
            this.map = map;
            this.kind = kind;
            d = draft ?? new Draft { days = ServiceMath.ScoutDays[1] };
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(660f, UI.screenWidth - 40f), Mathf.Min(840f, UI.screenHeight - 40f));

        // ================= Working it out =================

        /// <summary>What the request would be for, from the draft.</summary>
        private WorkOrder Order() => new WorkOrder
        {
            seek = d.seek, seekGoods = d.seek == ScoutSeek.Market ? d.seekGoods : null, message = d.message, letters = d.letters.ToList(), requestOf = d.requestOf,
            townPeople = d.message == MessageErrand.Warning ? d.warned : null, enemy = d.message == MessageErrand.Warning ? d.enemy : null, load = d.goods?.defName, loadCount = d.count,
            halfAhead = d.halfAhead, rare = rare, piece = d.piece, thing = d.thing?.defName, stuff = d.stuff?.defName, quality = d.quality
        };

        private static bool AtPeace(Faction f) =>
            f != null && !f.IsPlayer && !f.Hidden && !f.defeated && !f.temporary && f.def != null && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer);

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            switch (kind)
            {
                case HiredWork.Scouts:
                    d.scouts = Mathf.Clamp(d.scouts, 1, ServiceMath.ScoutsMost);
                    if (!ServiceMath.ScoutDays.Contains(d.days)) d.days = ServiceMath.ScoutDays[1];
                    break;
                case HiredWork.Messenger:
                    takeable = Messengers.Takeable(map);
                    d.letters.RemoveAll(id => !takeable.Any(l => l.id == id));
                    if (d.message == MessageErrand.Letters && d.letters.Count == 0) d.letters.AddRange(takeable.Take(ServiceMath.MessengerLettersMost).Select(l => l.id));
                    requests = Messengers.Requests(map);
                    if (!requests.Any(r => r.id == d.requestOf)) d.requestOf = requests.FirstOrDefault()?.id ?? -1;
                    friends = Find.FactionManager.AllFactionsListForReading.Where(f => AtPeace(f) && Messengers.Enemies(map, f).Count > 0).Take(8).ToList();
                    if (d.warned == null || !friends.Contains(d.warned)) d.warned = friends.FirstOrDefault();
                    enemies = Messengers.Enemies(map, d.warned);
                    if (d.enemy == null || !enemies.Contains(d.enemy)) d.enemy = enemies.FirstOrDefault();
                    break;
                case HiredWork.Order:
                    regionGoods = Orders.RegionGoods(map);
                    if (d.goods == null || !regionGoods.Any(g => g.def == d.goods)) d.goods = regionGoods.FirstOrDefault().def;
                    regionStock = d.goods == null ? 0 : Orders.Region(map, d.goods, out regionTowns);
                    mostCount = d.goods == null ? 0 : Mathf.Min(regionStock, HiredWorldMath.OrderMostCount(d.goods.BaseMarketValue * ServiceMath.TownSells));
                    if (d.count <= 0 || d.count > mostCount) d.count = Mathf.Max(0, Mathf.Min(mostCount, d.count <= 0 ? Mathf.Max(1, mostCount / 2) : mostCount));
                    rare = d.goods != null && HiredWorldMath.Rare(regionStock, d.count, regionTowns);
                    break;
                case HiredWork.Commission:
                    mostTech = TechLevel.Undefined;
                    foreach (var f in Find.FactionManager.AllFactionsListForReading.Where(AtPeace))
                    {
                        var t = Peoples.TechOf(f);
                        if (t > mostTech) mostTech = t;
                    }
                    string filter = (d.filter ?? "").Trim().ToLowerInvariant();
                    pieces = Commissions.Within(d.piece, mostTech == TechLevel.Undefined ? TechLevel.Neolithic : mostTech)
                        .Where(p => filter.Length == 0 || (p.label ?? p.defName).ToLowerInvariant().Contains(filter)).ToList();
                    if (d.thing == null || !pieces.Contains(d.thing)) d.thing = pieces.FirstOrDefault();
                    stuffs = Commissions.Stuffs(d.thing).Where(s => mostTech == TechLevel.Undefined || s.techLevel <= mostTech).ToList();
                    if (d.thing == null || !d.thing.MadeFromStuff) d.stuff = null;
                    else if (d.stuff == null || !stuffs.Contains(d.stuff))
                    {
                        var usual = Commissions.DefaultStuff(d.thing);
                        d.stuff = stuffs.Contains(usual) ? usual : stuffs.FirstOrDefault();
                    }
                    d.quality = Mathf.Clamp(d.quality, 1, 5);
                    break;
            }
            order = Order();
            takers = WorldHire.Takers(map, kind, d.generous, order);
            if (d.to != null && !takers.Any(t => t.people == d.to)) d.to = null;
            basis = d.to ?? takers.FirstOrDefault()?.people;
            age = basis != null ? Peoples.AgeOf(basis) : (int)Ages.Ours;
            fits = basis != null && HiredWorldMath.Fits(kind, Peoples.CallingOf(basis), basis.def.defName);
            if (kind == HiredWork.Order && d.goods != null)
            {
                goodsTown = basis != null ? Orders.TownOf(basis, map, d.goods, out _) : null;
                goodsTown ??= Haulers.Towns(map).FirstOrDefault(s => Orders.StockOf(s, d.goods) > 0);
            }
            price = Fair();
            free = PlayCarry.Have(map, "silver", ThingDefOf.Silver);
            way = Services.Means(map, d.to, takers, out wayWhy, out by);
            postWhy = takers.Count == 0 ? Services.W("CC_Svc_Why_NobodyAtAll") : WorkWhyNot() ?? Services.PostWhyNot(map, Held(), kind) ?? wayWhy;
        }

        /// <summary>Why the work as asked can't be posted, or null.</summary>
        private string WorkWhyNot()
        {
            switch (kind)
            {
                case HiredWork.Guide: return RimfolkPatches.On ? null : W("CC_Far_Why_Hooks");
                case HiredWork.Messenger:
                    if (d.message == MessageErrand.Warning && d.warned != null && d.enemy == null) return W("CC_Far_Why_NoEnemyNear");
                    return Messengers.WhyNot(map, order);
                case HiredWork.Order: return d.goods != null && d.count > 0 ? null : W("CC_Far_Why_NoGoods");
                case HiredWork.Commission: return d.thing != null ? null : W("CC_Far_Why_NoPiece");
                default: return null;
            }
        }

        private int MidSkill => (ServiceMath.CraftSkillLeast + ServiceMath.CraftSkillMost) / 2 + (fits ? ServiceMath.CallingSkill : 0);

        /// <summary>The colony's fair price by the likeliest people's age (or the one asked): what the price chip shows, before their own asking.</summary>
        private int Fair()
        {
            float gen = d.generous ? 1.5f : 1f;
            switch (kind)
            {
                case HiredWork.Scouts: return Mathf.RoundToInt(HiredWorldMath.ScoutWages(d.scouts, age, d.days) * gen);
                case HiredWork.Guide: return Mathf.RoundToInt(HiredWorldMath.GuideDayWage(age) * gen);
                case HiredWork.Messenger:
                    return Mathf.RoundToInt(HiredWorldMath.MessengerPrice(age, Messengers.TripDays(map, order, basis), Mathf.Max(1, d.letters.Count)) * gen);
                case HiredWork.Order:
                    if (d.goods == null || d.count <= 0) return 0;
                    float tiles = goodsTown != null ? WorldSituationWorker.Distance(map, goodsTown) : 20f;
                    return HiredWorldMath.OrderGoodsPrice(d.goods.BaseMarketValue * d.count, goodsTown != null ? Haulers.FortuneOf(goodsTown) : 1, rare, d.halfAhead)
                           + HiredWorldMath.OrderRoadFee(Haulers.Mass(d.goods, d.count), false, age, tiles);
                case HiredWork.Commission:
                    return d.thing == null ? 0 : HiredWorldMath.CommissionPrice(Commissions.Worth(d.thing, d.stuff), d.quality, MidSkill);
                default: return 0;
            }
        }

        /// <summary>The silver held from the stores while the request is open: a payment's worth (the scouts' find fee too).</summary>
        private int Held() => price + (kind == HiredWork.Scouts ? HiredWorldMath.ScoutFindFee(age) : 0);

        // ================= Drawing =================

        protected override void DoFramedContents(Rect inRect)
        {
            try
            {
                if (map == null || !Find.Maps.Contains(map))
                {
                    Close();
                    return;
                }
                if (dirty || Time.realtimeSinceStartup - workedAt > 2f) Work();
                Contents(inRect);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world hire: the request window", e);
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
            try
            {
                y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_Intro_" + kind), UiKit.Faint, GameFont.Tiny) + 10f;
                switch (kind)
                {
                    case HiredWork.Scouts: y = ScoutsPart(y, w); break;
                    case HiredWork.Guide: y = GuidePart(y, w); break;
                    case HiredWork.Messenger: y = MessengerPart(y, w); break;
                    case HiredWork.Order: y = OrderPart(y, w); break;
                    case HiredWork.Commission: y = CommissionPart(y, w); break;
                }
                y = Offer(y, w);
                y = Who(y, w);
                y = Word(y, w);
                y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_After_" + kind), UiKit.Faint, GameFont.Tiny) + 6f;
            }
            finally
            {
                viewH = Mathf.Max(y + 4f, 100f);
                Widgets.EndScrollView();
            }
            var post = new Rect(foot.xMax - 220f, foot.y, 220f, 30f);
            if (UiKit.ActButton(post, Hands.W("CC_Work_Win_Post"), postWhy, W("CC_Far_Win_Post_Tip"))) Post();
            if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CancelButton".Translate(), null)) Close();
        }

        private void Post()
        {
            var w = Order();
            var r = new ServiceRequest
            {
                kind = kind, home = map, to = d.to, about = About(), silver = Held(), goodsOk = d.goodsOk && !HiredWorldMath.Goods(kind), generous = d.generous,
                fighters = kind == HiredWork.Scouts ? d.scouts : 1, days = kind == HiredWork.Scouts ? d.days : 0, living = GuardLiving.Camp,
                payWhen = kind == HiredWork.Guide ? ServicePayWhen.PerDay : kind == HiredWork.Commission || kind == HiredWork.Order && d.halfAhead ? ServicePayWhen.UpFront : ServicePayWhen.OnDone,
                work = w, targets = new List<Thing>()
            };
            if (Services.Post(r, takers)) Close();
            else dirty = true;
        }

        /// <summary>The work in words for the board, the messages and the letters: "2 scouts to find ruins worth searching", "an order of 200 cloth".</summary>
        private string About()
        {
            switch (kind)
            {
                case HiredWork.Scouts: return W("CC_Far_About_Scouts", d.scouts.Named("COUNT"), Scouts.SeekWords(order).Named("SEEK"), d.days.Named("DAYS"));
                case HiredWork.Guide: return W("CC_Far_About_Guide");
                case HiredWork.Messenger:
                    switch (d.message)
                    {
                        case MessageErrand.Word:
                            return W("CC_Far_About_Messenger_Word", (requests.FirstOrDefault(r => r.id == d.requestOf)?.about ?? "?").Named("ABOUT"));
                        case MessageErrand.Warning:
                            return W("CC_Far_About_Messenger_Warning", Services.People(d.warned).Named("PEOPLE"), Services.People(d.enemy).Named("ENEMY"));
                        default: return W("CC_Far_About_Messenger_Letters", d.letters.Count.Named("COUNT"));
                    }
                case HiredWork.Order: return W("CC_Far_About_Order", Couriers.Amount(d.count, d.goods?.defName, d.goods).Named("LOAD"));
                case HiredWork.Commission: return W("CC_Far_About_Commission", Commissions.PieceWords(order, d.thing, d.stuff).Named("PIECE"));
                default: return "";
            }
        }

        // ================= The work, by kind =================

        private float ScoutsPart(float y, float w)
        {
            y = Heading(y, w, W("CC_Far_Win_Seek"));
            foreach (ScoutSeek s in Enum.GetValues(typeof(ScoutSeek)))
            {
                var seek = s;
                float chance = HiredWorldMath.ScoutFindChance(s, d.scouts, d.days, fits);
                y = Choice(y, w, WorldBoard.SeekIcon(s), W("CC_Far_Win_Seek_" + s), W("CC_Far_Win_Seek_" + s + "_Line"), d.seek == s, () => d.seek = seek, null,
                    r => UiKit.Pill(r.xMax - 150f, r.y + 14f, W("CC_Far_Win_FindChance", Mathf.RoundToInt(chance * 100f).Named("PCT")), chance >= 0.7f ? UiKit.Good : UiKit.Soon, Icons.Search,
                        W("CC_Far_Win_FindChance_Tip")));
            }
            if (d.seek == ScoutSeek.Market)
            {
                // The kind of goods the town should trade in, by the game's own category icons.
                y += 2f;
                float cx = 0f;
                foreach (var name in new string[] { null }.Concat(Scouts.Markets))
                {
                    var cat = Scouts.MarketDef(name);
                    if (name != null && cat == null) continue;
                    string label = cat?.LabelCap.ToString() ?? W("CC_Far_Seek_AnyGoods").CapitalizeFirst();
                    float cw = HiredUi.Chip(cx, y, cat?.icon ?? Icons.Trader, cat?.icon != null ? Color.white : UiKit.Heading, label, null, null, 180f);
                    if (cx + cw > w)
                    {
                        cx = 0f;
                        y += HiredUi.ChipHeight + 6f;
                        cw = HiredUi.Chip(cx, y, cat?.icon ?? Icons.Trader, cat?.icon != null ? Color.white : UiKit.Heading, label, null, null, 180f);
                    }
                    var cr = new Rect(cx, y, cw, HiredUi.ChipHeight);
                    if (d.seekGoods == name) Widgets.DrawBox(cr, 2);
                    if (Widgets.ButtonInvisible(cr))
                    {
                        d.seekGoods = name;
                        dirty = true;
                    }
                    cx += cw + 6f;
                }
                y += HiredUi.ChipHeight + 10f;
            }
            y = Counter(y, w, W("CC_Far_Win_HowManyScouts"), 1, ServiceMath.ScoutsMost, d.scouts, n => d.scouts = n);
            y = Heading(y, w, W("CC_Far_Win_HowLong"));
            y = DayChips(y, ServiceMath.ScoutDays, d.days, n => d.days = n) + 8f;
            // Their reach on a small sketch of the region, and how likely they find it.
            float reach = HiredWorldMath.ScoutRange(d.days);
            WorldBoard.Sketch(new Rect(0f, y, WorldBoard.SketchSize, WorldBoard.SketchSize), map.Tile, PlanetTile.Invalid, reach, Mathf.Max(20f, reach * 1.2f), W("CC_Far_Card_Sketch_Scouts"));
            float tx = WorldBoard.SketchSize + 12f;
            float chanceNow = HiredWorldMath.ScoutFindChance(d.seek, d.scouts, d.days, fits);
            UiKit.Meter(new Rect(tx, y, w - tx, UiKit.MeterHeight), chanceNow, chanceNow >= 0.7f ? UiKit.Good : UiKit.Soon, W("CC_Far_Win_FindLabel"),
                Mathf.RoundToInt(chanceNow * 100f) + "%", Icons.Search);
            float py = y + UiKit.MeterHeight + 6f;
            py += UiKit.Paragraph(tx, py, w - tx, W("CC_Far_Win_Reach", Mathf.RoundToInt(reach).Named("TILES"), d.days.Named("DAYS")), UiKit.Faint, GameFont.Tiny) + 4f;
            if (fits) py += UiKit.Paragraph(tx, py, w - tx, W("CC_Far_Win_FitsMore", Services.People(basis).Named("PEOPLE")), UiKit.Good, GameFont.Tiny) + 4f;
            return Mathf.Max(y + WorldBoard.SketchSize, py) + 10f;
        }

        private float GuidePart(float y, float w)
        {
            y = Heading(y, w, W("CC_Far_Win_GuideDoes"));
            int faster = Mathf.RoundToInt((1f / ServiceMath.GuideSpeed - 1f) * 100f);
            int forage = Mathf.RoundToInt((ServiceMath.GuideForage - 1f) * 100f);
            int avoid = Mathf.RoundToInt(ServiceMath.GuideAvoid * 100f);
            int smaller = Mathf.RoundToInt((1f - ServiceMath.GuideWarnedPoints) * 100f);
            y = Fact(y, w, Icons.Forward, W("CC_Far_Win_Guide_Speed", faster.Named("PCT")), W("CC_Far_Win_Guide_Speed_Line"));
            y = Fact(y, w, Icons.Raid, W("CC_Far_Win_Guide_Ambush", avoid.Named("PCT")), W("CC_Far_Win_Guide_Ambush_Line", smaller.Named("PCT")));
            y = Fact(y, w, HandsUi.HarvestIcon, W("CC_Far_Win_Guide_Forage", forage.Named("PCT")), W("CC_Far_Win_Guide_Forage_Line"));
            y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_Guide_Wait", Mathf.RoundToInt(ServiceMath.EscortWaitDays).Named("DAYS")), UiKit.Faint, GameFont.Tiny) + 8f;
            return y;
        }

        private float MessengerPart(float y, float w)
        {
            y = Heading(y, w, W("CC_Far_Win_Errand"));
            foreach (MessageErrand e in Enum.GetValues(typeof(MessageErrand)))
            {
                var errand = e;
                string why = e == MessageErrand.Letters && takeable.Count == 0 ? W("CC_Far_Why_NoLetters")
                    : e == MessageErrand.Word && requests.Count == 0 ? W("CC_Far_Why_NoRequest")
                    : e == MessageErrand.Warning && friends.Count == 0 ? W("CC_Far_Why_NoEnemyNear") : null;
                y = Choice(y, w, WorldBoard.ErrandIcon(e), W("CC_Far_Errand_" + e), W("CC_Far_Win_Errand_" + e + "_Line"), d.message == e, () => d.message = errand, why, null);
            }
            y += 4f;
            switch (d.message)
            {
                case MessageErrand.Letters:
                    y = Heading(y, w, W("CC_Far_Win_Letters", ServiceMath.MessengerLettersMost.Named("MOST")));
                    foreach (var l in takeable.Take(10))
                    {
                        var r = new Rect(0f, y, w, 28f);
                        bool on = d.letters.Contains(l.id);
                        if (on) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                        bool now = on;
                        Widgets.Checkbox(new Vector2(0f, y + 2f), ref now, 24f, !on && d.letters.Count >= ServiceMath.MessengerLettersMost);
                        if (now != on)
                        {
                            if (now) d.letters.Add(l.id);
                            else d.letters.Remove(l.id);
                            dirty = true;
                        }
                        float x = 30f;
                        UiKit.Icon(new Rect(x, y + 4f, 20f, 20f), WorldBoard.ErrandIcon(MessageErrand.Letters), UiKit.Heading);
                        x += 26f;
                        var town = Outbox.TownOf(l, out _);
                        UiKit.LabelFit(new Rect(x, y + 3f, w * 0.5f, 22f), W("CC_Far_Win_Letter", l.WriterName.Named("PAWN"), (l.toName ?? "?").Named("TO")), UiKit.Ink, GameFont.Small);
                        if (town != null)
                        {
                            float tx = x + w * 0.5f + 6f;
                            tx += UiKit.FactionChip(tx, y + 3f, town.Faction, HiredUi.ChipHeight, 160f) + 6f;
                            UiKit.LabelFit(new Rect(tx, y + 3f, w - tx, 22f), town.LabelCap, UiKit.Faint, GameFont.Tiny);
                        }
                        y += 30f;
                    }
                    break;
                case MessageErrand.Word:
                    y = Heading(y, w, W("CC_Far_Win_WhichRequest"));
                    foreach (var q in requests.Take(6))
                    {
                        var req = q;
                        var r = new Rect(0f, y, w, 28f);
                        bool on = d.requestOf == q.id;
                        if (on) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                        if (Widgets.RadioButtonLabeled(new Rect(0f, y + 2f, 24f, 24f), "", on) || Widgets.ButtonInvisible(r))
                        {
                            d.requestOf = req.id;
                            dirty = true;
                        }
                        UiKit.Icon(new Rect(30f, y + 4f, 20f, 20f), HiredUi.KindIcon(q.kind), UiKit.Heading);
                        UiKit.LabelFit(new Rect(56f, y + 3f, w - 180f, 22f), q.about.CapitalizeFirst(), UiKit.Ink);
                        HiredUi.Status(w - 120f, y + 5f, Hired.W("CC_Hire_Req_Offers", q.Heard.Count().Named("COUNT")), q.Heard.Any() ? UiKit.Good : UiKit.Faint);
                        y += 30f;
                    }
                    y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_WordReach", Mathf.RoundToInt(ServiceMath.MessengerWordTiles).Named("TILES")), UiKit.Faint, GameFont.Tiny) + 6f;
                    break;
                case MessageErrand.Warning:
                    y = Heading(y, w, W("CC_Far_Win_Warn"));
                    foreach (var f in friends)
                    {
                        var who = f;
                        var r = new Rect(0f, y, w, 28f);
                        bool on = d.warned == f;
                        if (on) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                        if (Widgets.RadioButtonLabeled(new Rect(0f, y + 2f, 24f, 24f), "", on) || Widgets.ButtonInvisible(r))
                        {
                            d.warned = who;
                            d.enemy = null;
                            dirty = true;
                        }
                        float x = 30f;
                        x += UiKit.FactionChip(x, y + 3f, f, HiredUi.ChipHeight, 220f) + 8f;
                        if (Allies.IsAlly(f)) x += UiKit.Pill(x, y + 5f, W("CC_Far_Win_Ally"), UiKit.Good) + 6f;
                        if (!HiredWorldMath.MayWarn(Messengers.LastWarned(f), Find.TickManager.TicksGame)) UiKit.Pill(x, y + 5f, W("CC_Far_Win_WarnedLately"), UiKit.Soon);
                        y += 30f;
                    }
                    if (d.warned != null)
                    {
                        y += 2f;
                        UiKit.LabelFit(new Rect(0f, y, 150f, 22f), W("CC_Far_Win_OfWhom"), UiKit.Ink, GameFont.Small);
                        float ex = 150f;
                        foreach (var e in enemies.Take(5))
                        {
                            var foe = e;
                            float cw = UiKit.FactionChipWidth(e, HiredUi.ChipHeight, 180f);
                            if (ex + cw > w) break;
                            UiKit.FactionChip(ex, y, e, HiredUi.ChipHeight, 180f);
                            var cr = new Rect(ex, y, cw, HiredUi.ChipHeight);
                            if (d.enemy == e) Widgets.DrawBox(cr.ExpandedBy(2f), 2);
                            if (Widgets.ButtonInvisible(cr))
                            {
                                d.enemy = foe;
                                dirty = true;
                            }
                            ex += cw + 8f;
                        }
                        y += HiredUi.ChipHeight + 8f;
                        y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_WarnGain", HiredWorldMath.WarnGoodwill(Allies.IsAlly(d.warned)).Named("GOODWILL"), Services.People(d.warned).Named("PEOPLE")),
                            UiKit.Faint, GameFont.Tiny) + 6f;
                    }
                    break;
            }
            float days = Messengers.TripDays(map, order, basis);
            float risk = HiredWorldMath.MessengerDelayChance(days, WorldHire.Winter(map));
            float lx = 0f;
            lx += HiredUi.Chip(lx, y, Icons.Forward, UiKit.Heading, W("CC_Far_Win_TripDays", days.ToString("0.#").Named("DAYS")), null, W("CC_Far_Win_TripDays_Tip")) + 8f;
            UiKit.Pill(lx, y + 2f, W("CC_Far_Win_Delay", Mathf.RoundToInt(risk * 100f).Named("PCT")), UiKit.Soon, Icons.Warning, W("CC_Far_Win_Delay_Tip"));
            return y + HiredUi.ChipHeight + 12f;
        }

        private float OrderPart(float y, float w)
        {
            y = Heading(y, w, W("CC_Far_Win_RegionGoods"));
            if (regionGoods.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Far_Why_NoGoods"), UiKit.Soon, GameFont.Tiny) + 6f;
            float cx = 0f;
            foreach (var g in regionGoods)
            {
                if (cx > w - 170f)
                {
                    cx = 0f;
                    y += HiredUi.ChipHeight + 6f;
                }
                var def = g.def;
                float cw = HiredUi.Chip(cx, y, HiredUi.IconOf(def), Color.white, g.stock.ToString(), def.label, W("CC_Far_Win_Good_Tip", def.LabelCap.Named("THING"), g.towns.Named("TOWNS")), 200f);
                var cr = new Rect(cx, y, cw, HiredUi.ChipHeight);
                if (d.goods == def) Widgets.DrawBox(cr, 2);
                if (Widgets.ButtonInvisible(cr))
                {
                    d.goods = def;
                    d.count = 0;
                    dirty = true;
                }
                cx += cw + 6f;
            }
            y += HiredUi.ChipHeight + 10f;
            if (d.goods != null && mostCount > 0)
            {
                UiKit.LabelFit(new Rect(0f, y, 140f, 22f), W("CC_Far_Win_HowMuch"), UiKit.Ink, GameFont.Small);
                float v = Widgets.HorizontalSlider(new Rect(140f, y + 4f, w - 240f, 16f), d.count, 1f, mostCount, false, null, null, null, 1f);
                int n = Mathf.Clamp(Mathf.RoundToInt(v), 1, mostCount);
                if (n != d.count)
                {
                    d.count = n;
                    dirty = true;
                }
                HandsUi.CountChip(w - 92f, y, d.goods, d.count);
                y += 30f;
                float x = 0f;
                x += HiredUi.Chip(x, y, Icons.LensTrade ?? Icons.Trader, UiKit.Heading, W("CC_Far_Win_InTowns", regionStock.Named("STOCK"), regionTowns.Named("TOWNS")), null,
                    W("CC_Far_Win_InTowns_Tip")) + 8f;
                if (rare) x += UiKit.Pill(x, y + 2f, W("CC_Far_Card_Rare"), UiKit.Warm, null, W("CC_Far_Card_Rare_Tip")) + 8f;
                if (goodsTown != null) HiredUi.Chip(x, y, HandsUi.HaulersIcon, Color.white, goodsTown.LabelCap,
                    W("CC_Far_Win_TownDays", HiredWorldMath.OrderDays(WorldSituationWorker.Distance(map, goodsTown)).ToString("0.#").Named("DAYS")), null, w - x);
                y += HiredUi.ChipHeight + 8f;
            }
            bool half = d.halfAhead;
            UiKit.Toggle(new Rect(0f, y, w, 24f), W("CC_Far_Win_HalfAhead"), ref half, W("CC_Far_Win_HalfAhead_Tip", Mathf.RoundToInt((1f - ServiceMath.OrderAhead) * 100f).Named("PCT")));
            if (half != d.halfAhead)
            {
                d.halfAhead = half;
                dirty = true;
            }
            return y + 32f;
        }

        private float CommissionPart(float y, float w)
        {
            y = Heading(y, w, W("CC_Far_Win_PieceKind"));
            float kx = 0f, kw = (w - 18f) / 4f;
            foreach (PieceKind k in Enum.GetValues(typeof(PieceKind)))
            {
                var r = new Rect(kx, y, kw, 40f);
                bool on = d.piece == k;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.Icon(new Rect(r.x + 8f, r.y + 7f, 26f, 26f), WorldBoard.PieceIcon(k), Color.white);
                UiKit.LabelFit(new Rect(r.x + 40f, r.y, r.width - 44f, 40f), W("CC_Far_Piece_" + k), on ? UiKit.Gold : UiKit.Ink);
                if (!on && Widgets.ButtonInvisible(r))
                {
                    d.piece = k;
                    d.thing = null;
                    d.stuff = null;
                    d.page = 0;
                    dirty = true;
                }
                kx += kw + 6f;
            }
            y += 48f;
            // Which piece: every one the player's mods and the game make of the kind, by its own icon.
            y = Heading(y, w, W("CC_Far_Win_Piece", pieces.Count.Named("COUNT")));
            string f = UiKit.TextField(new Rect(0f, y, 200f, 24f), d.filter ?? "", "RimfolkHireWorldFilter", W("CC_Far_Win_Filter"), 40);
            if (f != d.filter)
            {
                d.filter = f;
                d.page = 0;
                dirty = true;
            }
            UiKit.Icon(new Rect(206f, y + 3f, 18f, 18f), Icons.Search, UiKit.Faint);
            const float cell = 44f;
            int cols = Mathf.Max(1, Mathf.FloorToInt(w / cell)), rows = 3, per = cols * rows;
            int pages = Mathf.Max(1, (pieces.Count + per - 1) / per);
            d.page = Mathf.Clamp(d.page, 0, pages - 1);
            if (pages > 1)
            {
                UiKit.LabelFit(new Rect(w - 150f, y, 60f, 24f), (d.page + 1) + " / " + pages, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleCenter);
                if (UiKit.Button(new Rect(w - 88f, y, 40f, 24f), "<", ButtonKind.Normal, d.page > 0)) d.page--;
                if (UiKit.Button(new Rect(w - 44f, y, 40f, 24f), ">", ButtonKind.Normal, d.page < pages - 1)) d.page++;
            }
            y += 30f;
            var shown = pieces.Skip(d.page * per).Take(per).ToList();
            for (int i = 0; i < shown.Count; i++)
            {
                var p = shown[i];
                var r = new Rect(i % cols * cell, y + i / cols * cell, cell - 4f, cell - 4f);
                bool on = d.thing == p;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                Widgets.ThingIcon(r.ContractedBy(5f), p, Commissions.DefaultStuff(p));
                TooltipHandler.TipRegion(r, p.LabelCap + "\n" + W("CC_Far_Win_Piece_Tip", Mathf.RoundToInt(Commissions.Worth(p, Commissions.DefaultStuff(p))).Named("WORTH"),
                    (p.modContentPack?.Name ?? "?").Named("MOD")));
                if (!on && Widgets.ButtonInvisible(r))
                {
                    d.thing = p;
                    d.stuff = null;
                    dirty = true;
                }
            }
            y += Mathf.Max(1, (shown.Count + cols - 1) / cols) * cell + 6f;
            if (d.thing != null)
            {
                // The piece as it would be: its icon in the material, its name and its worth.
                var big = new Rect(0f, y, 56f, 56f);
                UiKit.Card(big, null, false, false);
                Widgets.ThingIcon(big.ContractedBy(6f), d.thing, d.stuff);
                string name = d.stuff != null ? GenLabel.ThingLabel(d.thing, d.stuff).CapitalizeFirst() : d.thing.LabelCap.ToString();
                UiKit.LabelFit(new Rect(66f, y + 2f, w - 66f, 24f), name, UiKit.Ink, GameFont.Small);
                float x = 66f;
                x += HiredUi.Silver(x, y + 28f, Mathf.RoundToInt(HiredWorldMath.PieceWorth(Commissions.Worth(d.thing, d.stuff), d.quality)), W("CC_Far_Win_PieceWorth")) + 8f;
                HandsUi.SkillChip(x, y + 28f, Commissions.SkillOf(d.piece), MidSkill, W("CC_Far_Win_Skill_Tip"));
                y += 64f;
                if (stuffs.Count > 0)
                {
                    y = Heading(y, w, W("CC_Far_Win_Stuff"));
                    float sx = 0f;
                    foreach (var s in stuffs.Take(16))
                    {
                        if (sx > w - 150f)
                        {
                            sx = 0f;
                            y += HiredUi.ChipHeight + 6f;
                        }
                        var stuff = s;
                        float cw = HiredUi.Chip(sx, y, HiredUi.IconOf(s), Color.white, s.LabelCap, null,
                            W("CC_Far_Win_Stuff_Tip", Mathf.RoundToInt(Commissions.Worth(d.thing, s)).Named("WORTH")), 160f);
                        var cr = new Rect(sx, y, cw, HiredUi.ChipHeight);
                        if (d.stuff == s) Widgets.DrawBox(cr, 2);
                        if (Widgets.ButtonInvisible(cr))
                        {
                            d.stuff = stuff;
                            dirty = true;
                        }
                        sx += cw + 6f;
                    }
                    y += HiredUi.ChipHeight + 10f;
                }
            }
            // The quality hoped for, and the odds the game's own roll gives a craftsman of their skill.
            y = Heading(y, w, W("CC_Far_Win_Quality"));
            float qx = 0f;
            for (int q = 1; q <= 5; q++)
            {
                int qq = q;
                bool on = d.quality == q;
                string label = WorldBoard.QualityWord(q);
                float pw = UiKit.PillWidth(label);
                var pr = new Rect(qx, y, pw, UiKit.PillHeight);
                UiKit.Pill(qx, y, label, on ? WorldBoard.QualityColor(q) : UiKit.Faint);
                if (on) Widgets.DrawBox(pr.ExpandedBy(2f), 1);
                if (!on && Widgets.ButtonInvisible(pr))
                {
                    d.quality = qq;
                    dirty = true;
                }
                qx += pw + 8f;
            }
            y += UiKit.PillHeight + 10f;
            y += WorldBoard.Odds(0f, y, w, MidSkill, d.quality) + 2f;
            float at = HiredWorldMath.AtLeast(MidSkill, d.quality);
            y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_Odds", MidSkill.Named("SKILL"), Mathf.RoundToInt(at * 100f).Named("PCT"), WorldBoard.QualityWord(d.quality).Named("QUALITY")),
                UiKit.Faint, GameFont.Tiny) + 8f;
            return y;
        }

        // ================= What the colony offers, who hears it, how =================

        private float Offer(float y, float w)
        {
            y = Heading(y, w, Services.W("CC_Svc_Window_Offer"));
            float x = HiredUi.Silver(0f, y, price, WorldHire.Per(kind, order), W("CC_Far_Win_Price_Tip")) + 8f;
            if (kind == HiredWork.Scouts) HiredUi.Silver(x, y, HiredWorldMath.ScoutFindFee(age), W("CC_Far_Card_FindFee"), W("CC_Far_Card_FindFee_Tip"), w - x);
            else if (HiredWorldMath.Goods(kind) && price > 0)
                HiredUi.Silver(x, y, HiredWorldMath.Half(price), W(kind == HiredWork.Commission || d.halfAhead ? "CC_Far_Win_UpFront" : "CC_Far_Win_OnDelivery"), null, w - x);
            if (basis != null) UiKit.LabelFit(new Rect(0f, y + 24f, w, 18f), Hands.W("CC_Work_Win_PriceBasis", Services.People(basis).Named("PEOPLE")), UiKit.Faint, GameFont.Tiny);
            y += 46f;
            var parts = Parts();
            if (parts.Count > 0) y += HiredUi.PriceBar(0f, y, w, parts) + 6f;
            if (!HiredWorldMath.Goods(kind))
            {
                bool g = d.generous;
                UiKit.Toggle(new Rect(0f, y, w, 24f), Services.W("CC_Svc_Offer_Generous"), ref g, Services.W("CC_Svc_Offer_Generous_Tip"));
                if (g != d.generous)
                {
                    d.generous = g;
                    dirty = true;
                }
                y += 28f;
                bool k = d.goodsOk;
                UiKit.Toggle(new Rect(0f, y, w, 24f), Hired.W("CC_Hire_Win_Goods"), ref k, Hands.W("CC_Work_Win_Goods_Tip"));
                d.goodsOk = k;
                y += 28f;
            }
            HiredUi.Silver(0f, y, free, Hired.W("CC_Hire_Win_Free"), Hands.W("CC_Work_Win_Held"));
            return y + 30f;
        }

        /// <summary>The price's parts as a small stacked bar: the wages and half again for more answers; the goods, what rarity adds and the road; the piece's worth and the making.</summary>
        private List<(string, float, Color)> Parts()
        {
            var list = new List<(string, float, Color)>();
            float gen = d.generous ? 1.5f : 1f;
            switch (kind)
            {
                case HiredWork.Order:
                {
                    if (d.goods == null || d.count <= 0) return list;
                    float tiles = goodsTown != null ? WorldSituationWorker.Distance(map, goodsTown) : 20f;
                    int road = HiredWorldMath.OrderRoadFee(Haulers.Mass(d.goods, d.count), false, age, tiles);
                    int plain = HiredWorldMath.OrderGoodsPrice(d.goods.BaseMarketValue * d.count, goodsTown != null ? Haulers.FortuneOf(goodsTown) : 1, false, d.halfAhead);
                    list.Add((W("CC_Far_Part_Goods"), plain, UiKit.Cool));
                    if (rare) list.Add((W("CC_Far_Part_Rare"), Mathf.Max(0, price - road - plain), UiKit.Warm));
                    list.Add((W("CC_Far_Part_Road"), road, UiKit.Faint));
                    return list;
                }
                case HiredWork.Commission:
                {
                    if (d.thing == null) return list;
                    float worth = HiredWorldMath.PieceWorth(Commissions.Worth(d.thing, d.stuff), d.quality);
                    list.Add((W("CC_Far_Part_Worth"), worth, UiKit.Cool));
                    list.Add((W("CC_Far_Part_Making"), Mathf.Max(0f, price - worth), UiKit.Warm));
                    return list;
                }
                default:
                    float baseValue = price / gen;
                    list.Add((Hired.W("CC_Hire_Part_Wages"), baseValue, UiKit.Cool));
                    list.Add((Hired.W("CC_Hire_Part_Generous"), baseValue * (gen - 1f), UiKit.Gold));
                    if (kind == HiredWork.Scouts) list.Add((W("CC_Far_Card_FindFee"), HiredWorldMath.ScoutFindFee(age), UiKit.World));
                    return list;
            }
        }

        private float Who(float y, float w)
        {
            y = Heading(y, w, Services.W("CC_Svc_Window_Who"));
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Window_WhoHow"), UiKit.Faint, GameFont.Tiny) + 6f;
            if (takers.Count == 0) return y + UiKit.Paragraph(0f, y, w, W("CC_Far_Win_Nobody_" + kind), UiKit.Faint) + 6f;
            if (Widgets.RadioButtonLabeled(new Rect(0f, y, w, 26f), Services.W("CC_Svc_To_Anyone"), d.to == null))
            {
                d.to = null;
                dirty = true;
            }
            y += 30f;
            foreach (var t in takers.Take(8))
            {
                var r = new Rect(0f, y, w, 30f);
                if (Widgets.RadioButtonLabeled(new Rect(0f, y + 2f, 24f, 24f), "", d.to == t.people) || Widgets.ButtonInvisible(r))
                {
                    d.to = t.people;
                    dirty = true;
                }
                if (d.to == t.people) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                float x = 28f;
                x += HiredUi.People(x, y + 4f, t.people, 220f) + 8f;
                string why = t.why == TakerWhy.Calling ? W("CC_Far_Reason_Fits") : Services.W("CC_Svc_Reason_" + t.why);
                UiKit.LabelFit(new Rect(x, y + 4f, 170f, 22f), why, t.why == TakerWhy.Calling ? UiKit.Good : UiKit.Faint, GameFont.Tiny);
                x += 174f;
                HiredUi.Likely(x, y + 6f, t.chance);
                x += 40f;
                if (x < w - 80f)
                    UiKit.LabelFit(new Rect(x, y + 4f, w - x, 22f), WorldHire.Who(kind, Peoples.AgeOf(t.people), kind == HiredWork.Scouts ? d.scouts : 1), UiKit.Faint, GameFont.Tiny);
                y += 32f;
            }
            return y + 4f;
        }

        private float Word(float y, float w)
        {
            y = Heading(y, w, Services.W("CC_Svc_Window_Word"));
            string word = way == WordWay.None ? wayWhy : Services.W(way == WordWay.Comms ? "CC_Svc_Word_Comms" : "CC_Svc_Word_Fire", (by?.LabelShort ?? "?").Named("PAWN"),
                Services.WayWords(way, map).Named("MEANS"), PlayFire.Cost.Named("COUNT"));
            if (by != null) UiKit.PawnChip(0f, y, by, 24f, false);
            return y + UiKit.Paragraph(by != null ? 30f : 0f, y + 2f, w - 30f, word, way == WordWay.None ? UiKit.Soon : UiKit.Ink) + 6f;
        }

        // ================= Shared parts =================

        /// <summary>A choice as a card: its icon, its name and what it means, lit when chosen, greyed with why not; something of its own on the right.</summary>
        private float Choice(float y, float w, Texture2D icon, string title, string line, bool on, Action pick, string why, Action<Rect> right)
        {
            Text.Font = GameFont.Tiny;
            float lh = Text.CalcHeight(line, w - 240f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(48f, 28f + lh + 6f);
            var r = new Rect(0f, y, w, h);
            UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, why == null);
            if (icon != null) UiKit.Icon(new Rect(10f, y + 10f, 26f, 26f), icon, why == null ? UiKit.Heading : UiKit.Dim);
            UiKit.LabelFit(new Rect(46f, y + 4f, w - 220f, 24f), title, why == null ? (on ? UiKit.Gold : UiKit.Ink) : UiKit.Dim);
            UiKit.Paragraph(46f, y + 26f, w - 230f, line, UiKit.Faint, GameFont.Tiny);
            right?.Invoke(r);
            if (why != null) TooltipHandler.TipRegion(r, why);
            else if (!on && Widgets.ButtonInvisible(new Rect(r.x, r.y, r.width - 160f, r.height)))
            {
                pick();
                dirty = true;
            }
            return y + h + 6f;
        }

        /// <summary>A fact as a row: its icon, what it is in the ink, and a line under it.</summary>
        private static float Fact(float y, float w, Texture2D icon, string title, string line)
        {
            UiKit.Icon(new Rect(4f, y + 4f, 24f, 24f), icon, UiKit.Heading);
            UiKit.LabelFit(new Rect(36f, y, w - 36f, 22f), title, UiKit.Ink);
            return y + 22f + UiKit.Paragraph(36f, y + 22f, w - 36f, line, UiKit.Faint, GameFont.Tiny) + 8f;
        }

        private float Counter(float y, float w, string heading, int least, int most, int now, Action<int> set)
        {
            y = Heading(y, w, heading);
            for (int n = least; n <= most; n++)
            {
                var r = new Rect((n - least) * 46f, y, 40f, 32f);
                bool on = now == n;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.LabelFit(r, n.ToString(), on ? UiKit.Gold : UiKit.Ink, GameFont.Medium, TextAnchor.MiddleCenter);
                if (Widgets.ButtonInvisible(r))
                {
                    set(n);
                    dirty = true;
                }
            }
            y += 38f;
            y += UiKit.Paragraph(0f, y, w, W("CC_Far_Win_MoreScouts", Mathf.RoundToInt(ServiceMath.ScoutMoreEach * 100f).Named("PCT")), UiKit.Faint, GameFont.Tiny) + 10f;
            return y;
        }

        private float DayChips(float y, int[] options, int now, Action<int> set)
        {
            float x = 0f;
            foreach (int n in options)
            {
                string label = Hands.W("CC_Work_Win_Days", n.Named("DAYS"));
                float bw = Mathf.Max(90f, UiKit.ActButtonWidth(label));
                var r = new Rect(x, y, bw, 30f);
                bool on = now == n;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.LabelFit(r, label, on ? UiKit.Gold : UiKit.Ink, GameFont.Small, TextAnchor.MiddleCenter);
                if (Widgets.ButtonInvisible(r))
                {
                    set(n);
                    dirty = true;
                }
                x += bw + 6f;
            }
            return y + 34f;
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
