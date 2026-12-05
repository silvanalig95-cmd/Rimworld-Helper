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
    /// Asking for hired work or a skill (Services/Hands.cs, Haulers.cs; docs/hired-work.md): the work itself, drawn with the
    /// game's own icons (which blueprints and the materials they need against the stores; how many harvest hands, for how
    /// long, the crops ripe and ripening; the town, the goods and their worth there; the sick and wounded and the operations
    /// waiting; the skill and the students with what they would learn a day; the wild animals and the colony's own to
    /// train); how they live (their own camp, or the colony's beds and meals); what the colony offers (its price as a chip
    /// and what it is made of, half again for more answers, goods allowed); who hears it (anyone, or one people, each with
    /// why, whether its ways fit and how likely as dots); how the word goes out. "Post the request" greyed with why not. In
    /// Rimfolk's frame (key "Hire"). Opened from the board's tiles.
    /// </summary>
    public class Dialog_HireHands : FramedWindow
    {
        /// <summary>The choices, kept while the colony picks a spot on the map for their camp.</summary>
        public class Draft
        {
            public int hands = 3, days = 5;
            public GuardLiving living = GuardLiving.Beds;
            public IntVec3 spot = IntVec3.Invalid;
            public Faction to;
            public bool generous, goodsOk = true;
            public BuildScope scope = BuildScope.All;
            public Area area;
            public HaulErrand errand = HaulErrand.Sell;
            public int town = -1;
            public ThingDef load;
            public int count;
            public SkillDef skill;
            public List<Pawn> students = new List<Pawn>();
            public bool ownMedicine = true;
            public List<Pawn> animals = new List<Pawn>();
        }

        private static Map markingMap;
        private static float markingAt = -10f;

        /// <summary>The window is open on builders for the blueprints the colony marks: the blueprints show their button meanwhile.</summary>
        public static bool MarkingFor(Map map) => map != null && markingMap == map && Time.realtimeSinceStartup - markingAt < 2f;

        private readonly Map map;
        private readonly HiredWork kind;
        private readonly Draft d;
        private Vector2 scroll;
        private float viewH = 900f;

        private bool dirty = true;
        private float workedAt = -1f;
        private List<Bounties.Taker> takers = new List<Bounties.Taker>();
        private int price, free, beds, age = 1;
        private WordWay way;
        private string wayWhy, postWhy;
        private Pawn by;
        private Faction basis;
        private WorkOrder order;

        // What the work is on, worked out with the rest.
        private int pieces, allPieces, markedPieces;
        private float work;
        private List<(ThingDef def, int need, int have)> materials = new List<(ThingDef, int, int)>();
        private List<(ThingDef crop, int ripe, int all)> crops = new List<(ThingDef, int, int)>();
        private List<Settlement> towns = new List<Settlement>();
        private List<(ThingDef def, int count)> goods = new List<(ThingDef, int)>();
        private List<Pawn> patients = new List<Pawn>();
        private List<(Pawn patient, Bill bill)> operations = new List<(Pawn, Bill)>();
        private List<Pawn> colonists = new List<Pawn>();
        private List<Pawn> wild = new List<Pawn>();
        private List<Pawn> trainees = new List<Pawn>();
        private int masterLevel;
        private readonly Dictionary<SkillDef, int> bestAt = new Dictionary<SkillDef, int>();

        private static string W(string key, params NamedArgument[] args) => Hands.W(key, args);

        protected override string FrameTitle => W("CC_Work_Win_Title_" + kind);

        protected override Texture2D FrameIcon => HandsUi.KindIcon(kind);

        public Dialog_HireHands(Map map, HiredWork kind, Draft draft = null) : base("Hire")
        {
            this.map = map;
            this.kind = kind;
            d = draft ?? new Draft { hands = kind == HiredWork.Builders ? 3 : kind == HiredWork.Harvest ? 3 : 1, days = kind == HiredWork.Harvest ? ServiceMath.HarvestDays[1] : ServiceMath.VisitDays[1] };
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = kind != HiredWork.Builders;
            forcePause = kind != HiredWork.Builders;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(660f, UI.screenWidth - 40f), Mathf.Min(820f, UI.screenHeight - 40f));

        // ================= Working it out =================

        /// <summary>What the request would be for, from the draft.</summary>
        private WorkOrder Order()
        {
            var t = Town();
            var w = new WorkOrder
            {
                scope = d.scope, area = d.area, areaName = d.area?.Label, errand = d.errand, town = t?.ID ?? -1, townName = t?.LabelCap, townPeople = t?.Faction,
                load = d.load?.defName, loadCount = d.count, skill = d.skill, level = masterLevel, students = d.students.ToList(), ownMedicine = d.ownMedicine,
                train = d.animals.Any(a => a.Faction == Faction.OfPlayer)
            };
            w.learnt = w.students.Select(_ => 0f).ToList();
            if (kind == HiredWork.Haulers) w.loadWorth = Haulers.Worth(d.errand, d.load, d.count, t);
            if (kind == HiredWork.Builders) w.workTotal = HandsWork.SetWork(map, w);
            return w;
        }

        private Settlement Town() => d.town < 0 ? null : Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == d.town);

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            if (d.living == GuardLiving.Camp && !CampTracker.Enabled) d.living = GuardLiving.Beds;
            switch (kind)
            {
                case HiredWork.Builders:
                    d.hands = Mathf.Clamp(d.hands, 1, ServiceMath.BuildersMost);
                    allPieces = HandsWork.Set(map, new WorkOrder { scope = BuildScope.All }).Count(t => t.Spawned);
                    markedPieces = HandsWork.Set(map, new WorkOrder { scope = BuildScope.Marked }).Count(t => t.Spawned);
                    break;
                case HiredWork.Harvest:
                    d.hands = Mathf.Clamp(d.hands, 1, ServiceMath.HarvestMost);
                    crops = CampLand.Crops(map).Where(p => p?.def?.plant?.harvestedThingDef != null).GroupBy(p => p.def.plant.harvestedThingDef)
                        .Select(g => (g.Key, g.Count(p => p.HarvestableNow), g.Count())).OrderByDescending(x => x.Item3).Take(8).ToList();
                    break;
                case HiredWork.Haulers:
                    towns = Haulers.Towns(map);
                    if (Town() == null) d.town = towns.FirstOrDefault()?.ID ?? -1;
                    goods = d.errand == HaulErrand.Buy ? Haulers.TownGoods(Town()) : Haulers.StoreGoods(map);
                    if (d.load == null || !goods.Any(g => g.def == d.load)) d.load = goods.FirstOrDefault().def;
                    int most = goods.FirstOrDefault(g => g.def == d.load).count;
                    if (d.count <= 0 || d.count > most) d.count = Mathf.Max(0, Mathf.Min(most, d.count <= 0 ? Mathf.Max(1, most / 2) : most));
                    break;
                case HiredWork.Doctor:
                    patients = HandsWork.Patients(map).Where(p => !p.Dead && HealthAIUtility.ShouldBeTendedNowByPlayer(p)).Take(12).ToList();
                    operations = HandsWork.Patients(map).Where(p => p.health?.surgeryBills != null && p.health.surgeryBills.Count > 0)
                        .SelectMany(p => p.health.surgeryBills.Bills.Where(b => b != null && !b.suspended).Select(b => (p, b))).Take(8).ToList();
                    break;
                case HiredWork.Teacher:
                    colonists = IncidentWorker_Happening.Colonists(map).Where(p => p.skills != null && !p.DevelopmentalStage.Baby()).ToList();
                    d.skill ??= SkillDefOf.Construction;
                    d.students.RemoveAll(p => p == null || p.Dead || !colonists.Contains(p) || p.skills.GetSkill(d.skill).TotallyDisabled);
                    masterLevel = HandsMath.MasterLevelFor(d.students.Count == 0 ? 0 : d.students.Max(p => p.skills.GetSkill(d.skill).Level));
                    bestAt.Clear();
                    foreach (var s in DefDatabase<SkillDef>.AllDefsListForReading) bestAt[s] = colonists.Count == 0 ? 0 : colonists.Max(p => p.skills.GetSkill(s)?.Level ?? 0);
                    break;
                case HiredWork.Tamer:
                    wild = map.mapPawns.AllPawnsSpawned.Where(a => a.RaceProps.Animal && a.Faction == null && !a.Dead && !a.Downed && !a.InMentalState && TameUtility.CanTame(a)
                                                                   && Hands.Wildness(a) < 1f && !a.Position.Fogged(map))
                        .OrderByDescending(a => a.MarketValue).Take(12).ToList();
                    trainees = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(a => a.RaceProps.Animal && a.training?.NextTrainableToTrain() != null).Take(10).ToList();
                    d.animals.RemoveAll(a => a == null || a.Dead || !(wild.Contains(a) || trainees.Contains(a)));
                    break;
            }
            order = Order();
            if (kind == HiredWork.Builders)
            {
                pieces = HandsWork.Set(map, order).Count(t => t.Spawned);
                work = order.workTotal;
                materials = HandsWork.Materials(map, order);
            }
            takers = Hands.Takers(map, kind, d.generous, order);
            if (d.to != null && !takers.Any(t => t.people == d.to)) d.to = null;
            basis = d.to ?? takers.FirstOrDefault()?.people;
            age = basis != null ? Peoples.AgeOf(basis) : (int)Ages.Ours;
            price = Fair();
            free = PlayCarry.Have(map, "silver", ThingDefOf.Silver);
            var draft = new ServiceContract { home = map, pawns = new List<Pawn>(), beds = Guards.MarkedBeds(map) };
            beds = Guards.BedsFor(draft).Sum(b => b.SleepingSlotsCount);
            way = Services.Means(map, d.to, takers, out wayWhy, out by);
            postWhy = takers.Count == 0 ? Services.W("CC_Svc_Why_NobodyAtAll")
                : HandsMath.Stays(kind) && d.living == GuardLiving.Camp && !CampTracker.Enabled ? W("CC_Work_Why_CampsOff")
                : WorkWhyNot() ?? Services.PostWhyNot(map, Held(), kind) ?? wayWhy;
        }

        /// <summary>Why the work as asked can't be posted (nothing to build, no crops, no goods, no student, no animal), or null.</summary>
        private string WorkWhyNot()
        {
            switch (kind)
            {
                case HiredWork.Builders: return pieces > 0 ? null : W("CC_Work_Why_NothingToBuild");
                case HiredWork.Harvest: return crops.Count > 0 ? null : W("CC_Work_Why_NoCrops");
                case HiredWork.Haulers:
                    if (Town() == null) return W("CC_Work_Why_NoTown");
                    return d.load != null && d.count > 0 ? null : W("CC_Work_Why_NoLoad");
                case HiredWork.Teacher:
                    if (d.skill == null) return W("CC_Work_Why_NoSkill");
                    return d.students.Count > 0 ? null : W("CC_Work_Why_NoStudents");
                case HiredWork.Tamer: return d.animals.Count > 0 ? null : W("CC_Work_Why_NoAnimals");
                default: return null;
            }
        }

        /// <summary>The colony's fair price by the likeliest people's age (or the one asked): what the price chip shows, before their own asking.</summary>
        private int Fair()
        {
            float gen = d.generous ? 1.5f : 1f;
            float camp = HandsMath.Stays(kind) && d.living == GuardLiving.Camp ? ServiceMath.CampExtra : 1f;
            switch (kind)
            {
                case HiredWork.Builders:
                    return Mathf.Max(1, Mathf.RoundToInt(HandsMath.ForWork(work, HandsMath.BuildRate(age, 10) * gen * camp)) + Hands.RoadPay(d.hands, age, 10f));
                case HiredWork.Harvest:
                    return Mathf.RoundToInt(HandsMath.HandsDayWage(d.hands, age) * gen * camp);
                case HiredWork.Haulers:
                    if (d.errand == HaulErrand.Sell) return HandsMath.Cut(order.loadWorth, ServiceMath.HaulCut * gen);
                    return ServiceMath.Round10(HandsMath.HaulFee(HandsMath.Carriers(Haulers.Mass(d.load, d.count), false), age, Haulers.Tiles(map, order)) * gen);
                case HiredWork.Doctor:
                    return Mathf.RoundToInt(HandsMath.DoctorDayWage(age, 11) * gen * camp);
                case HiredWork.Teacher:
                    return Mathf.RoundToInt(HandsMath.MasterDayWage(age, masterLevel) * gen * camp);
                case HiredWork.Tamer:
                    var tame = d.animals.Where(a => a.Faction == null).ToList();
                    return tame.Count == 0 ? Mathf.RoundToInt(HandsMath.TrainFee(age) * gen * camp)
                        : Mathf.RoundToInt((float)tame.Average(a => HandsMath.TameFee(age, Hands.Wildness(a))) * gen * camp);
                default: return 0;
            }
        }

        /// <summary>The silver held from the stores while the request is open: a payment's worth (a purchase, its cost and the fee; a sale, nothing).</summary>
        private int Held()
        {
            if (kind != HiredWork.Haulers) return price;
            if (d.errand == HaulErrand.Sell) return 0;
            return d.errand == HaulErrand.Buy ? order.loadWorth + price : price;
        }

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
                if (kind == HiredWork.Builders && d.scope == BuildScope.Marked)
                {
                    markingMap = map;
                    markingAt = Time.realtimeSinceStartup;
                }
                Contents(inRect);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hands: the request window", e);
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
                y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_Intro_" + kind), UiKit.Faint, GameFont.Tiny) + 10f;
                switch (kind)
                {
                    case HiredWork.Builders: y = Builders(y, w); break;
                    case HiredWork.Harvest: y = Harvest(y, w); break;
                    case HiredWork.Haulers: y = HaulersPart(y, w); break;
                    case HiredWork.Doctor: y = Doctor(y, w); break;
                    case HiredWork.Teacher: y = Teacher(y, w); break;
                    case HiredWork.Tamer: y = Tamer(y, w); break;
                }
                if (HandsMath.Stays(kind)) y = Living(y, w);
                y = Offer(y, w);
                y = Who(y, w);
                y = Word(y, w);
                y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_After"), UiKit.Faint, GameFont.Tiny) + 6f;
            }
            finally
            {
                viewH = Mathf.Max(y + 4f, 100f);
                Widgets.EndScrollView();
            }
            var post = new Rect(foot.xMax - 220f, foot.y, 220f, 30f);
            if (UiKit.ActButton(post, W("CC_Work_Win_Post"), postWhy, W("CC_Work_Win_Post_Tip"))) Post();
            if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CancelButton".Translate(), null)) Close();
        }

        private void Post()
        {
            var w = Order();
            var r = new ServiceRequest
            {
                kind = kind, home = map, to = d.to, about = About(w), silver = Held(), goodsOk = d.goodsOk && kind != HiredWork.Haulers, generous = d.generous,
                fighters = kind == HiredWork.Builders || kind == HiredWork.Harvest ? d.hands : 1,
                days = kind == HiredWork.Harvest || kind == HiredWork.Doctor || kind == HiredWork.Teacher ? d.days : 0,
                living = d.living, spot = d.living == GuardLiving.Camp ? d.spot : IntVec3.Invalid,
                payWhen = kind == HiredWork.Builders ? ServicePayWhen.ByWork : kind == HiredWork.Tamer ? ServicePayWhen.PerPiece : kind == HiredWork.Haulers ? ServicePayWhen.OnDone : ServicePayWhen.PerDay,
                work = w, targets = kind == HiredWork.Tamer ? d.animals.Cast<Thing>().ToList() : new List<Thing>()
            };
            if (Services.Post(r, takers)) Close();
            else dirty = true;
        }

        /// <summary>The work in words for the board, the messages and the letters: "3 builders for 14 blueprints", "a master of shooting for five days".</summary>
        private string About(WorkOrder w)
        {
            switch (kind)
            {
                case HiredWork.Builders: return W("CC_Work_About_Builders", d.hands.Named("COUNT"), pieces.Named("PIECES"));
                case HiredWork.Harvest: return W("CC_Work_About_Harvest", d.hands.Named("COUNT"), d.days.Named("DAYS"));
                case HiredWork.Haulers:
                    return W("CC_Work_About_Haul_" + d.errand, Couriers.Amount(d.count, d.load?.defName, d.load).Named("LOAD"), (w.townName ?? "?").Named("TOWN"));
                case HiredWork.Doctor: return W("CC_Work_About_Doctor", d.days.Named("DAYS"));
                case HiredWork.Teacher: return W("CC_Work_About_Teacher", (d.skill?.label ?? "?").Named("SKILL"), d.days.Named("DAYS"));
                case HiredWork.Tamer: return W("CC_Work_About_Tamer", d.animals.Count.Named("COUNT"));
                default: return "";
            }
        }

        // ================= The work, by kind =================

        private float Builders(float y, float w)
        {
            y = Heading(y, w, W("CC_Work_Win_Which"));
            y = Choice(y, w, HandsUi.BuildersIcon, W("CC_Work_Win_All"), W("CC_Work_Win_All_Line", allPieces.Named("COUNT")), d.scope == BuildScope.All, () => d.scope = BuildScope.All, null);
            string areaLine = W("CC_Work_Win_Area_Line", (d.area?.Label ?? W("CC_Work_Win_NoAreaChosen")).Named("AREA"));
            float areaTop = y;
            y = Choice(y, w, Icons.LensLand ?? HandsUi.BuildersIcon, W("CC_Work_Win_Area"), areaLine, d.scope == BuildScope.Area, () => d.scope = BuildScope.Area, null);
            if (UiKit.ActButton(new Rect(w - 170f, areaTop + 10f, 160f, 26f), W("CC_Work_Win_ChooseArea"), null, W("CC_Work_Win_ChooseArea_Tip"))) ChooseArea();
            // The blueprint's button is one of Rimfolk's deeper game hooks: without them nothing can be marked.
            y = Choice(y, w, Icons.Pin ?? HandsUi.BuildersIcon, W("CC_Work_Win_Marked"), W("CC_Work_Win_Marked_Line", markedPieces.Named("COUNT")), d.scope == BuildScope.Marked,
                () => d.scope = BuildScope.Marked, RimfolkPatches.On ? null : W("CC_Work_Why_HooksMark")) + 6f;
            y = Count(y, w, W("CC_Work_Win_HowManyBuilders"), 1, ServiceMath.BuildersMost);
            // The set: how much work, and the materials it needs against the stores, each by its own icon.
            y = Heading(y, w, W("CC_Work_Win_TheWork"));
            UiKit.Meter(new Rect(0f, y, w, UiKit.MeterHeight), pieces > 0 ? 1f : 0f, UiKit.Cool, W("CC_Work_Win_Pieces", pieces.Named("COUNT")),
                W("CC_Work_Win_WorkTotal", Mathf.RoundToInt(work).Named("WORK")), HandsUi.BuildersIcon);
            y += UiKit.MeterHeight + 8f;
            if (materials.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_NoMaterials"), UiKit.Faint, GameFont.Tiny) + 6f;
            else
            {
                float cx = 0f;
                foreach (var m in materials.Take(10))
                {
                    if (cx > w - 160f)
                    {
                        cx = 0f;
                        y += HiredUi.ChipHeight + 4f;
                    }
                    cx += HandsUi.CountChip(cx, y, m.def, m.have, m.need, W("CC_Work_Win_Material_Tip", m.def.label.Named("THING"), m.need.Named("NEED"), m.have.Named("HAVE"))) + 6f;
                }
                y += HiredUi.ChipHeight + 6f;
                y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_Materials"), UiKit.Faint, GameFont.Tiny) + 8f;
            }
            return y;
        }

        private void ChooseArea()
        {
            var options = new List<FloatMenuOption>();
            foreach (var a in map.areaManager.AllAreas)
            {
                var area = a;
                if (area == null || !area.Mutable && area != map.areaManager.Home) continue;
                options.Add(new FloatMenuOption(area.Label, () =>
                {
                    d.area = area;
                    d.scope = BuildScope.Area;
                    dirty = true;
                }));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption(W("CC_Work_Win_NoAreas"), null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private float Harvest(float y, float w)
        {
            y = Count(y, w, W("CC_Work_Win_HowManyHands"), 1, ServiceMath.HarvestMost);
            y = Heading(y, w, W("CC_Hire_Win_HowLong"));
            y = Days(y, ServiceMath.HarvestDays) + 8f;
            y = Heading(y, w, W("CC_Work_Win_Crops"));
            if (crops.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Why_NoCrops"), UiKit.Soon, GameFont.Tiny) + 6f;
            else
            {
                float cx = 0f;
                foreach (var c in crops)
                {
                    if (cx > w - 170f)
                    {
                        cx = 0f;
                        y += HiredUi.ChipHeight + 4f;
                    }
                    cx += HiredUi.Chip(cx, y, HiredUi.IconOf(c.crop), Color.white, W("CC_Work_Win_Ripe", c.ripe.Named("RIPE"), c.all.Named("ALL")), c.crop.label,
                        W("CC_Work_Win_Ripe_Tip", c.crop.label.Named("CROP"))) + 6f;
                }
                y += HiredUi.ChipHeight + 8f;
            }
            y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_HarvestPay", Mathf.RoundToInt(ServiceMath.HarvestShare * 100f).Named("SHARE")), UiKit.Faint, GameFont.Tiny) + 8f;
            return y;
        }

        private float HaulersPart(float y, float w)
        {
            y = Heading(y, w, W("CC_Work_Win_Errand"));
            foreach (HaulErrand e in Enum.GetValues(typeof(HaulErrand)))
            {
                var errand = e;
                var icon = e == HaulErrand.Sell ? HiredUi.IconOf(ThingDefOf.Silver) : e == HaulErrand.Deliver ? Icons.Heart : HandsUi.HaulersIcon;
                y = Choice(y, w, icon, W("CC_Work_Win_Errand_" + e), W("CC_Work_Win_Errand_" + e + "_Line"), d.errand == e, () =>
                {
                    d.errand = errand;
                    d.load = null;
                    d.count = 0;
                }, null);
            }
            y += 4f;
            y = Heading(y, w, W("CC_Work_Win_Town"));
            if (towns.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Why_NoTown"), UiKit.Soon, GameFont.Tiny) + 6f;
            foreach (var t in towns.Take(8))
            {
                var r = new Rect(0f, y, w, 28f);
                bool on = d.town == t.ID;
                if (on) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                if (Widgets.RadioButtonLabeled(new Rect(0f, y + 2f, 24f, 24f), "", on) || Widgets.ButtonInvisible(r))
                {
                    d.town = t.ID;
                    if (d.errand == HaulErrand.Buy) d.load = null;
                    dirty = true;
                }
                float x = 28f;
                x += HiredUi.People(x, y + 3f, t.Faction, 220f) + 8f;
                UiKit.LabelFit(new Rect(x, y + 3f, 160f, 22f), t.LabelCap, UiKit.Ink, GameFont.Small);
                float days = HandsMath.TripDays(WorldSituationWorker.Distance(map, t));
                UiKit.LabelFit(new Rect(x + 164f, y + 3f, w - x - 164f, 22f), W("CC_Work_Win_TownDays", days.ToString("0.#").Named("DAYS")), UiKit.Faint, GameFont.Tiny);
                y += 30f;
            }
            y += 4f;
            y = Heading(y, w, W(d.errand == HaulErrand.Buy ? "CC_Work_Win_TownGoods" : "CC_Work_Win_Goods"));
            if (goods.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Why_NoLoad"), UiKit.Soon, GameFont.Tiny) + 6f;
            float cx = 0f;
            foreach (var g in goods)
            {
                if (cx > w - 170f)
                {
                    cx = 0f;
                    y += HiredUi.ChipHeight + 6f;
                }
                var def = g.def;
                float cw = HiredUi.Chip(cx, y, HiredUi.IconOf(def), Color.white, g.count.ToString(), def.label, null, 200f);
                var cr = new Rect(cx, y, cw, HiredUi.ChipHeight);
                if (d.load == def) Widgets.DrawBox(cr, 2);
                if (Widgets.ButtonInvisible(cr))
                {
                    d.load = def;
                    d.count = Mathf.Max(1, g.count / 2);
                    dirty = true;
                }
                cx += cw + 6f;
            }
            y += HiredUi.ChipHeight + 10f;
            int most = goods.FirstOrDefault(x => x.def == d.load).count;
            if (d.load != null && most > 0)
            {
                UiKit.LabelFit(new Rect(0f, y, 140f, 22f), W("CC_Work_Win_HowMuch"), UiKit.Ink, GameFont.Small);
                float v = Widgets.HorizontalSlider(new Rect(140f, y + 4f, w - 240f, 16f), d.count, 1f, most, false, null, null, null, 1f);
                int n = Mathf.Clamp(Mathf.RoundToInt(v), 1, most);
                if (n != d.count)
                {
                    d.count = n;
                    dirty = true;
                }
                HandsUi.CountChip(w - 92f, y, d.load, d.count);
                y += 30f;
                var t = Town();
                float kg = Haulers.Mass(d.load, d.count);
                int carriers = HandsMath.Carriers(kg, false);
                float x = 0f;
                x += HiredUi.Chip(x, y, Icons.People, Color.white, carriers.ToString(), W("CC_Work_Win_Carriers"), W("CC_Work_Win_Carriers_Tip", Mathf.RoundToInt(kg).Named("KG"))) + 8f;
                x += HiredUi.Silver(x, y, order.loadWorth, W(d.errand == HaulErrand.Sell ? "CC_Work_Win_TownPays" : d.errand == HaulErrand.Buy ? "CC_Work_Win_TownAsks" : "CC_Work_Win_GiftWorth"),
                    W("CC_Work_Win_Worth_Tip", (t?.LabelCap ?? "?").Named("TOWN"))) + 8f;
                y += HiredUi.ChipHeight + 8f;
            }
            return y;
        }

        private float Doctor(float y, float w)
        {
            y = Heading(y, w, W("CC_Hire_Win_HowLong"));
            y = Days(y, ServiceMath.VisitDays) + 8f;
            y = Heading(y, w, W("CC_Work_Win_Medicine"));
            var ownDef = Hands.MedicineOf(age);
            y = Choice(y, w, HiredUi.IconOf(ownDef), W("CC_Work_Win_OwnMedicine"), W("CC_Work_Win_OwnMedicine_Line", ownDef.label.Named("MEDICINE"),
                HandsMath.MedicineDose(ownDef.BaseMarketValue).Named("DOSE")), d.ownMedicine, () => d.ownMedicine = true, null);
            y = Choice(y, w, HiredUi.IconOf(ThingDefOf.MedicineHerbal), W("CC_Work_Win_OurMedicine"), W("CC_Work_Win_OurMedicine_Line"), !d.ownMedicine, () => d.ownMedicine = false, null) + 6f;
            y = Heading(y, w, W("CC_Work_Win_Patients"));
            if (patients.Count == 0 && operations.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_NoPatients"), UiKit.Faint, GameFont.Tiny) + 6f;
            if (patients.Count > 0)
            {
                float px = 0f;
                foreach (var p in patients)
                {
                    if (px > w - 30f) break;
                    bool urgent = HealthAIUtility.ShouldBeTendedNowByPlayerUrgent(p);
                    var pr = new Rect(px, y, 28f, 28f);
                    UiKit.Portrait(pr, p, urgent ? UiKit.Danger : UiKit.Soon);
                    TooltipHandler.TipRegion(pr, p.LabelShortCap + ": " + W(urgent ? "CC_Work_Win_Urgent" : "CC_Work_Win_ToTend"));
                    px += 32f;
                }
                y += 34f;
            }
            foreach (var (p, bill) in operations)
            {
                UiKit.Portrait(new Rect(0f, y, 22f, 22f), p, UiKit.Cool);
                UiKit.LabelFit(new Rect(28f, y, w - 28f, 22f), W("CC_Work_Win_Operation", p.LabelShort.Named("PAWN"), bill.LabelCap.ToString().Named("BILL")), UiKit.Ink, GameFont.Tiny);
                y += 24f;
            }
            y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_DoctorRisk"), UiKit.Faint, GameFont.Tiny) + 8f;
            return y;
        }

        private float Teacher(float y, float w)
        {
            y = Heading(y, w, W("CC_Work_Win_Skill"));
            var skills = DefDatabase<SkillDef>.AllDefsListForReading.OrderBy(s => s.listOrder).ToList();
            int cols = w >= 560f ? 4 : 3;
            float cw = (w - (cols - 1) * 6f) / cols;
            for (int i = 0; i < skills.Count; i++)
            {
                var s = skills[i];
                var r = new Rect(i % cols * (cw + 6f), y + i / cols * 34f, cw, 30f);
                bool on = d.skill == s;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.Icon(new Rect(r.x + 6f, r.y + 5f, 20f, 20f), HandsUi.SkillIcon(s), Color.white);
                bestAt.TryGetValue(s, out int best);
                UiKit.LabelFit(new Rect(r.x + 30f, r.y, r.width - 56f, 30f), s.LabelCap, on ? UiKit.Gold : UiKit.Ink, GameFont.Tiny);
                UiKit.LabelFit(new Rect(r.xMax - 26f, r.y, 22f, 30f), best.ToString(), UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(r, W("CC_Work_Win_Skill_Tip", s.LabelCap.ToString().Named("SKILL"), best.Named("BEST")));
                if (!on && Widgets.ButtonInvisible(r))
                {
                    d.skill = s;
                    dirty = true;
                }
            }
            y += (skills.Count + cols - 1) / cols * 34f + 8f;
            y = Heading(y, w, W("CC_Work_Win_Students", ServiceMath.StudentsMost.Named("COUNT")));
            foreach (var p in colonists.OrderByDescending(p => d.students.Contains(p)).ThenBy(p => p.skills.GetSkill(d.skill)?.Level ?? 0).Take(10))
            {
                var rec = p.skills.GetSkill(d.skill);
                bool can = rec != null && !rec.TotallyDisabled;
                bool on = d.students.Contains(p);
                var r = new Rect(0f, y, w, 30f);
                if (on) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                bool tick = on;
                if (can) Widgets.Checkbox(new Vector2(2f, y + 3f), ref tick, 24f);
                if (can && tick == on && Widgets.ButtonInvisible(new Rect(30f, y, 180f, 30f))) tick = !on;
                if (tick != on)
                {
                    if (tick && d.students.Count < ServiceMath.StudentsMost) d.students.Add(p);
                    if (!tick) d.students.Remove(p);
                    dirty = true;
                }
                UiKit.Portrait(new Rect(30f, y + 2f, 26f, 26f), p, can ? UiKit.Cool : UiKit.Dim);
                UiKit.LabelFit(new Rect(62f, y + 4f, 150f, 22f), p.LabelShortCap, can ? UiKit.Ink : UiKit.Dim, GameFont.Small);
                if (can)
                {
                    float xp = HandsMath.LessonDayXp(masterLevel, rec.Level) * rec.LearnRateFactor();
                    string line = xp > 0f ? W("CC_Work_Win_LearnsADay", rec.Level.Named("LEVEL"), Mathf.RoundToInt(xp).Named("XP")) : W("CC_Work_Win_TooClose", rec.Level.Named("LEVEL"));
                    UiKit.Meter(new Rect(216f, y + 6f, w - 220f, UiKit.MeterHeight), rec.XpProgressPercent, xp > 0f ? UiKit.Good : UiKit.Faint, line);
                }
                else UiKit.LabelFit(new Rect(216f, y + 4f, w - 220f, 22f), W("CC_Work_Win_CantLearn"), UiKit.Dim, GameFont.Tiny);
                y += 32f;
            }
            y += 4f;
            HandsUi.SkillChip(0f, y, d.skill, masterLevel, W("CC_Work_Win_Master_Tip"));
            UiKit.LabelFit(new Rect(210f, y, w - 210f, 22f), W("CC_Work_Win_Master", masterLevel.Named("LEVEL")), UiKit.Faint, GameFont.Tiny);
            y += 30f;
            y = Heading(y, w, W("CC_Hire_Win_HowLong"));
            y = Days(y, ServiceMath.VisitDays) + 8f;
            return y;
        }

        private float Tamer(float y, float w)
        {
            y = Heading(y, w, W("CC_Work_Win_Wild"));
            if (wild.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_NoWild"), UiKit.Faint, GameFont.Tiny) + 6f;
            foreach (var a in wild) y = AnimalRow(a, y, w, true);
            y += 6f;
            y = Heading(y, w, W("CC_Work_Win_Train"));
            if (trainees.Count == 0) y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_NoTrainees"), UiKit.Faint, GameFont.Tiny) + 6f;
            foreach (var a in trainees) y = AnimalRow(a, y, w, false);
            y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_TamerRisk", ServiceMath.TameTries.Named("TRIES"), ServiceMath.TamerMostDays.Named("DAYS")), UiKit.Faint, GameFont.Tiny) + 8f;
            return y;
        }

        private float AnimalRow(Pawn a, float y, float w, bool wildOne)
        {
            bool on = d.animals.Contains(a);
            var r = new Rect(0f, y, w, 30f);
            if (on) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
            bool tick = on;
            Widgets.Checkbox(new Vector2(2f, y + 3f), ref tick, 24f);
            if (tick != on)
            {
                int most = wildOne ? 3 : ServiceMath.StudentsMost;
                if (tick && d.animals.Count(x => (x.Faction == null) == wildOne) < most) d.animals.Add(a);
                if (!tick) d.animals.Remove(a);
                dirty = true;
            }
            UiKit.Portrait(new Rect(30f, y + 2f, 26f, 26f), a, wildOne ? UiKit.Warm : UiKit.Good);
            UiKit.LabelFit(new Rect(62f, y + 4f, 150f, 22f), a.LabelShortCap, UiKit.Ink, GameFont.Small);
            float x = 216f;
            if (wildOne)
            {
                float wildness = Hands.Wildness(a);
                x += UiKit.Pill(x, y + 6f, W("CC_Work_Animal_Wild", Mathf.RoundToInt(wildness * 100f).Named("WILD")), wildness >= 0.75f ? UiKit.Danger : wildness >= 0.5f ? UiKit.Soon : UiKit.Good) + 8f;
                HiredUi.Silver(x, y + 4f, HandsMath.TameFee(age, wildness), W("CC_Work_Per_Tamed"), null, w - x);
                if (a.RaceProps.manhunterOnTameFailChance > 0.05f) TooltipHandler.TipRegion(r, W("CC_Work_Win_Dangerous", a.LabelShort.Named("ANIMAL")));
            }
            else
            {
                var next = a.training?.NextTrainableToTrain();
                x += UiKit.Pill(x, y + 6f, W("CC_Work_Animal_Training", (next?.label ?? "").Named("SKILL")), UiKit.Cool) + 8f;
                HiredUi.Silver(x, y + 4f, HandsMath.TrainFee(age), W("CC_Work_Per_Trained"), null, w - x);
            }
            return y + 32f;
        }

        // ================= Shared parts =================

        private float Count(float y, float w, string heading, int least, int most)
        {
            y = Heading(y, w, heading);
            for (int n = least; n <= most; n++)
            {
                var r = new Rect((n - least) * 46f, y, 40f, 32f);
                bool on = d.hands == n;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.LabelFit(r, n.ToString(), on ? UiKit.Gold : UiKit.Ink, GameFont.Medium, TextAnchor.MiddleCenter);
                if (Widgets.ButtonInvisible(r))
                {
                    d.hands = n;
                    dirty = true;
                }
            }
            y += 38f;
            y += UiKit.Paragraph(0f, y, w, W("CC_Work_Win_Fewer"), UiKit.Faint, GameFont.Tiny) + 10f;
            return y;
        }

        private float Days(float y, int[] options)
        {
            float x = 0f;
            foreach (int n in options)
            {
                string label = W("CC_Work_Win_Days", n.Named("DAYS"));
                float bw = Mathf.Max(90f, UiKit.ActButtonWidth(label));
                var r = new Rect(x, y, bw, 30f);
                bool on = d.days == n;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.LabelFit(r, label, on ? UiKit.Gold : UiKit.Ink, GameFont.Small, TextAnchor.MiddleCenter);
                if (Widgets.ButtonInvisible(r))
                {
                    d.days = n;
                    dirty = true;
                }
                x += bw + 6f;
            }
            return y + 34f;
        }

        private float Living(float y, float w)
        {
            y = Heading(y, w, W("CC_Hire_Win_Living"));
            string campNote = d.spot.IsValid ? (Guards.SpotOk(map, d.spot) ? W("CC_Hire_Win_SpotPicked") : W("CC_Hire_Win_SpotBad")) : W("CC_Hire_Win_SpotTheirs");
            y = Choice(y, w, HiredUi.IconOf(ThingDefOf.Campfire), W("CC_Hire_Win_Camp"), W("CC_Work_Win_Camp_Line") + " " + campNote, d.living == GuardLiving.Camp,
                () => d.living = GuardLiving.Camp, CampTracker.Enabled ? null : W("CC_Work_Why_CampsOff"));
            if (d.living == GuardLiving.Camp && UiKit.ActButton(new Rect(w - 170f, y - 38f, 160f, 26f), W("CC_Hire_Win_PickSpot"), null, W("CC_Hire_Win_PickSpot_Tip"))) PickSpot();
            int need = kind == HiredWork.Builders || kind == HiredWork.Harvest ? d.hands : 1;
            string bedNote = W(beds >= need ? "CC_Hire_Win_BedsEnough" : "CC_Hire_Win_BedsShort", beds.Named("COUNT"), need.Named("NEED"));
            y = Choice(y, w, HiredUi.IconOf(ThingDefOf.Bed), W("CC_Hire_Win_Beds"), W("CC_Hire_Win_Beds_Line") + " " + bedNote, d.living == GuardLiving.Beds, () => d.living = GuardLiving.Beds,
                null) + 6f;
            return y;
        }

        private float Offer(float y, float w)
        {
            y = Heading(y, w, Services.W("CC_Svc_Window_Offer"));
            string per = kind == HiredWork.Builders ? W("CC_Work_Per_Whole") : kind == HiredWork.Haulers ? Hands.Per(kind, order) : kind == HiredWork.Tamer ? W("CC_Work_Per_Tamed")
                : W("CC_Hire_Per_Day");
            float x = HiredUi.Silver(0f, y, price, per, W("CC_Work_Win_Price_Tip")) + 8f;
            if (kind == HiredWork.Builders)
                UiKit.LabelFit(new Rect(x, y, w - x, 22f), W("CC_Work_Win_Rate", Hands.Rate(HandsMath.BuildRate(age, 10)).Named("RATE")), UiKit.Faint, GameFont.Tiny);
            else if (kind == HiredWork.Doctor)
                HiredUi.Silver(x, y, HandsMath.SurgeryFee(age), W("CC_Work_Per_Operation"), null, w - x);
            else if (kind == HiredWork.Tamer)
                HiredUi.Silver(x, y, HandsMath.TrainFee(age), W("CC_Work_Per_Trained"), null, w - x);
            else if (kind == HiredWork.Haulers && d.errand == HaulErrand.Sell)
                HiredUi.Silver(x, y, Mathf.Max(0, order.loadWorth - price), W("CC_Work_Win_ComesBack"), null, w - x);
            if (basis != null) UiKit.LabelFit(new Rect(0f, y + 24f, w, 18f), W("CC_Work_Win_PriceBasis", Services.People(basis).Named("PEOPLE")), UiKit.Faint, GameFont.Tiny);
            y += 46f;
            var parts = Parts();
            if (parts.Count > 0) y += HiredUi.PriceBar(0f, y, w, parts) + 6f;
            bool g = d.generous;
            UiKit.Toggle(new Rect(0f, y, w, 24f), Services.W("CC_Svc_Offer_Generous"), ref g, Services.W("CC_Svc_Offer_Generous_Tip"));
            if (g != d.generous)
            {
                d.generous = g;
                dirty = true;
            }
            y += 28f;
            if (kind != HiredWork.Haulers)
            {
                bool k = d.goodsOk;
                UiKit.Toggle(new Rect(0f, y, w, 24f), W("CC_Hire_Win_Goods"), ref k, W("CC_Work_Win_Goods_Tip"));
                d.goodsOk = k;
                y += 28f;
            }
            HiredUi.Silver(0f, y, free, W("CC_Hire_Win_Free"), W("CC_Work_Win_Held"));
            return y + 30f;
        }

        /// <summary>The price's parts as a small stacked bar: the work or the wages, their own camp, the road, half again; a sale's part that comes back and their cut.</summary>
        private List<(string, float, Color)> Parts()
        {
            var list = new List<(string, float, Color)>();
            float gen = d.generous ? 1.5f : 1f;
            float camp = HandsMath.Stays(kind) && d.living == GuardLiving.Camp ? ServiceMath.CampExtra : 1f;
            if (kind == HiredWork.Haulers)
            {
                if (d.errand == HaulErrand.Sell)
                {
                    list.Add((W("CC_Work_Win_ComesBack"), Mathf.Max(0, order.loadWorth - price), UiKit.Good));
                    list.Add((W("CC_Work_Part_Cut"), price, UiKit.Warm));
                }
                else if (d.errand == HaulErrand.Buy)
                {
                    list.Add((W("CC_Work_Part_Goods"), order.loadWorth, UiKit.Cool));
                    list.Add((W("CC_Work_Part_Fee"), price, UiKit.Warm));
                }
                return list;
            }
            float baseValue = price / Mathf.Max(0.01f, gen * camp);
            float road = kind == HiredWork.Builders ? Hands.RoadPay(d.hands, age, 10f) : 0f;
            list.Add((W(kind == HiredWork.Builders ? "CC_Work_Part_Work" : "CC_Hire_Part_Wages"), Mathf.Max(0f, baseValue - road), UiKit.Cool));
            if (road > 0f) list.Add((W("CC_Work_Part_Road"), road, UiKit.Faint));
            list.Add((W("CC_Hire_Part_Camp"), baseValue * (camp - 1f), UiKit.Warm));
            list.Add((W("CC_Hire_Part_Generous"), baseValue * camp * (gen - 1f), UiKit.Gold));
            return list;
        }

        private float Who(float y, float w)
        {
            y = Heading(y, w, Services.W("CC_Svc_Window_Who"));
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Window_WhoHow"), UiKit.Faint, GameFont.Tiny) + 6f;
            if (takers.Count == 0) return y + UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Why_NobodyAtAll"), UiKit.Faint) + 6f;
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
                string why = t.why == TakerWhy.Calling ? W("CC_Work_Reason_Fits") : Services.W("CC_Svc_Reason_" + t.why);
                UiKit.LabelFit(new Rect(x, y + 4f, 170f, 22f), why, t.why == TakerWhy.Calling ? UiKit.Good : UiKit.Faint, GameFont.Tiny);
                x += 174f;
                HiredUi.Likely(x, y + 6f, t.chance);
                x += 40f;
                if (x < w - 80f)
                    UiKit.LabelFit(new Rect(x, y + 4f, w - x, 22f), Hands.Who(kind, Peoples.AgeOf(t.people), kind == HiredWork.Builders || kind == HiredWork.Harvest ? d.hands : 1), UiKit.Faint,
                        GameFont.Tiny);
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

        /// <summary>A choice as a card: its icon, its name and what it means, lit when chosen, greyed with why not.</summary>
        private float Choice(float y, float w, Texture2D icon, string title, string line, bool on, Action pick, string why)
        {
            Text.Font = GameFont.Tiny;
            float lh = Text.CalcHeight(line, w - 240f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(48f, 28f + lh + 6f);
            var r = new Rect(0f, y, w, h);
            UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, why == null);
            if (icon != null) UiKit.Icon(new Rect(10f, y + 10f, 26f, 26f), icon, why == null ? Color.white : UiKit.Dim);
            UiKit.LabelFit(new Rect(46f, y + 4f, w - 56f, 24f), title, why == null ? (on ? UiKit.Gold : UiKit.Ink) : UiKit.Dim);
            UiKit.Paragraph(46f, y + 26f, w - 230f, line, UiKit.Faint, GameFont.Tiny);
            if (why != null) TooltipHandler.TipRegion(r, why);
            else if (!on && Widgets.ButtonInvisible(new Rect(r.x, r.y, r.width - 180f, r.height)))
            {
                pick();
                dirty = true;
            }
            return y + h + 6f;
        }

        /// <summary>The colony picks the spot for their camp on the map: the window closes and opens again once it is picked.</summary>
        private void PickSpot()
        {
            var draft = d;
            var home = map;
            var k = kind;
            Close();
            Pages.LeaveForMap();
            var parms = new TargetingParameters { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false, canTargetItems = false };
            Find.Targeter.BeginTargeting(parms, t =>
            {
                if (t.IsValid) draft.spot = t.Cell;
                Find.WindowStack.Add(new Dialog_HireHands(home, k, draft));
            }, null, null, null, false);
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
