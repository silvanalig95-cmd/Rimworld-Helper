using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The colony's own people hired out (docs/hired-work.md, "The colony's people for hire"; the player, 6 December 2026:
    /// "I get requests or can put up my own colonists as contractors, right, to make some money"): the other side of the
    /// hired services, on the same frame (Services.cs: the request, the word, the offers, the contract). Two ways in:
    /// <list type="bullet">
    /// <item>A people asks (<see cref="AskRoll"/>): now and then, about as often as one of the game's small quests and by the
    /// event sliders, a people at peace within a few days' road asks for one or a few of the colony's people by what they
    /// need (sickness in their town, a lean time, the harvest, a war) and what the colony is known for with them; a letter
    /// names the work, the days, the pay and the danger, and the colony picks who goes or declines (Services/LendLetter.cs,
    /// LendWindow.cs). A camp on the colony's land may ask for its worn gear to be mended (Services/LendHere.cs).</item>
    /// <item>The colony offers (Dialog_LendOut): one to three of its people with their skill, the days and an asking; the
    /// word goes out as for a bounty, and the peoples in reach answer over the hours, nearest first.</item>
    /// </list>
    /// Taken, those who go walk off the map and travel as a caravan of their own to the people's town on the game's own
    /// roads (Peoples/Events2/SeasonAway.cs), work there their days, and come home the same way; each brings home their share
    /// of the pay at their feet, what they learnt, now and then a hurt from the work at the game's odds, and the last of
    /// them a letter of how it went. The colony may call them home early: they come, and the people remember it. How the work
    /// turned out moves the colony's name with that people for that work (Services/LendNames.cs), their goodwill, and their
    /// town's fortune.
    /// </summary>
    public static class Lend
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        public static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        // ================= The work in words =================

        public static SkillDef SkillOf(LendWork k) => DefDatabase<SkillDef>.GetNamedSilentFail(LendMath.Skill(k));

        public static SkillDef OrSkillOf(LendWork k) => LendMath.OrSkill(k) is string s ? DefDatabase<SkillDef>.GetNamedSilentFail(s) : null;

        private static int SkillLevel(Pawn p, SkillDef s)
        {
            var r = s == null ? null : p?.skills?.GetSkill(s);
            return r == null || r.TotallyDisabled ? -1 : r.Level;
        }

        /// <summary>Someone's level at the work, by the better of its skills (-1 when they can't do it at all), and which skill that is.</summary>
        public static int Level(Pawn p, LendWork k, out SkillDef used)
        {
            used = SkillOf(k);
            int best = SkillLevel(p, used);
            var or = OrSkillOf(k);
            if (or != null)
            {
                int l = SkillLevel(p, or);
                if (l > best)
                {
                    best = l;
                    used = or;
                }
            }
            return best;
        }

        public static int Level(Pawn p, LendWork k) => Level(p, k, out _);

        /// <summary>The work for one ("a doctor") or for so many ("3 builders"), by the asker's age where it has words of its own.</summary>
        public static string Who(LendWork k, int count, int age = -1)
        {
            string key = (count <= 1 ? "CC_Lend_Who_" : "CC_Lend_Whos_") + k;
            if (age >= 0 && (key + "_" + Hired.AgeWord(age)).CanTranslate()) key += "_" + Hired.AgeWord(age);
            return W(key, count.Named("COUNT"));
        }

        /// <summary>The kind of work as a plural noun ("doctors", "builders"), for the colony's name.</summary>
        public static string Kinds(LendWork k) => W("CC_Lend_Kinds_" + k);

        /// <summary>The kind as a short title ("Doctor", "Caravan guards"), for the windows.</summary>
        public static string Title(LendWork k) => W("CC_Lend_Title_" + k);

        /// <summary>The work in words for the board, the messages and the letters: "2 hunters for 3 days at Oakham".</summary>
        public static string About(LendTerms t, int count, Faction people)
        {
            if (t == null) return "?";
            int age = Peoples.AgeOf(people);
            if (LendMath.Here(t.work)) return W("CC_Lend_About_Mend", Services.People(people).Named("PEOPLE"));
            if (t.work == LendWork.Fighters && t.enemy != null)
                return W("CC_Lend_About_Fighters", Who(t.work, count, age).Named("WHO"), t.days.Named("DAYS"), Services.People(t.enemy).Named("ENEMY"));
            return t.town >= 0 && !t.townName.NullOrEmpty()
                ? W("CC_Lend_About", Who(t.work, count, age).Named("WHO"), t.days.Named("DAYS"), t.townName.Named("TOWN"))
                : W("CC_Lend_About_Posted", Who(t.work, count, age).Named("WHO"), t.days.Named("DAYS"));
        }

        public static string DangerWord(LendDanger d) => W("CC_Lend_Danger_" + d);

        public static Color DangerColor(LendDanger d) => d == LendDanger.Real ? UiKit.Danger : d == LendDanger.Some ? UiKit.Soon : UiKit.Good;

        /// <summary>How the work turned out in a word: good, fair, poor.</summary>
        public static string OutcomeWord(int outcome) => W(outcome >= 2 ? "CC_Lend_Outcome_Good" : outcome == 1 ? "CC_Lend_Outcome_Fair" : "CC_Lend_Outcome_Poor");

        public static Color OutcomeColor(int outcome) => outcome >= 2 ? UiKit.Good : outcome == 1 ? UiKit.Cool : UiKit.Soon;

        /// <summary>The work's own icon: the game's medicine, a wall, a component, a book, a bow, a caravan, the harvest, a raid, cloth.</summary>
        public static Texture2D Icon(LendWork k)
        {
            switch (k)
            {
                case LendWork.Doctor: return HandsUi.DoctorIcon;
                case LendWork.Builder: return HandsUi.BuildersIcon;
                case LendWork.Smith: return HandsUi.SkillIcon(SkillDefOf.Crafting);
                case LendWork.Teacher: return HandsUi.TeacherIcon;
                case LendWork.Hunters: return HandsUi.SkillIcon(SkillDefOf.Shooting);
                case LendWork.CaravanGuard: return HandsUi.HaulersIcon;
                case LendWork.Harvest: return HandsUi.HarvestIcon;
                case LendWork.Fighters: return HiredUi.BountyIcon;
                case LendWork.Mend: return HiredUi.IconOf(ThingDefOf.Cloth) ?? HiredUi.LendIcon;
                default: return HiredUi.LendIcon;
            }
        }

        // ================= Who may go =================

        private static bool Violent(LendWork k) => k == LendWork.Hunters || k == LendWork.CaravanGuard || k == LendWork.Fighters;

        /// <summary>One of the colony's people hired out now (on the road, there, or mending on the map), or null.</summary>
        public static ServiceContract ContractOf(Pawn p)
        {
            var b = Book;
            if (b == null || p == null) return null;
            foreach (var c in b.contracts)
            {
                if (c == null || !c.Live || c.kind != HiredWork.Lend || c.lend == null) continue;
                int i = c.lend.went.IndexOf(p);
                if (i >= 0 && c.lend.FateOf(i) <= LendTerms.There) return c;
            }
            return null;
        }

        /// <summary>Put forward in an open posting of the colony's (other than this one).</summary>
        public static bool Posted(Pawn p, ServiceRequest except = null) =>
            p != null && (Book?.requests.Any(r => r != null && r != except && r.Live && r.kind == HiredWork.Lend && !r.unasked && r.lend != null && r.lend.who.Contains(p)) ?? false);

        /// <summary>Why this one can't go to this work now, or null.</summary>
        public static string CantGo(Pawn p, Map home, LendWork k, ServiceRequest except = null)
        {
            if (p == null || p.Dead || p.Destroyed) return W("CC_Lend_Why_Gone");
            if (!p.IsFreeNonSlaveColonist || p.IsQuestLodger()) return W("CC_Lend_Why_NotFree", p.Named("PAWN"));
            if (!p.DevelopmentalStage.Adult()) return W("CC_Lend_Why_Young", p.Named("PAWN"));
            if (!p.Spawned || p.Map != home) return W("CC_Lend_Why_NotHome", p.Named("PAWN"));
            if (p.Downed || p.InMentalState || Harm.Sickbed(p)) return W("CC_Lend_Why_Unwell", p.Named("PAWN"));
            if (SeasonAway.AwayNow(p) || ContractOf(p) != null) return W("CC_Lend_Why_Busy", p.Named("PAWN"));
            if (Posted(p, except)) return W("CC_Lend_Why_Posted", p.Named("PAWN"));
            int level = Level(p, k, out var used);
            if (level < 0) return W("CC_Lend_Why_Cannot", p.Named("PAWN"), (used?.label ?? "?").Named("SKILL"));
            if (Violent(k) && p.WorkTagIsDisabled(WorkTags.Violent)) return W("CC_Lend_Why_NoViolence", p.Named("PAWN"));
            if (level < LendMath.LeastSkill) return W("CC_Lend_Why_Unskilled", p.Named("PAWN"), (used?.label ?? "?").Named("SKILL"), LendMath.LeastSkill.Named("LEAST"));
            return null;
        }

        /// <summary>The colony's able grown people at this home, those away or hired out not counted.</summary>
        public static int AbleGrown(Map home)
        {
            if (home?.mapPawns == null) return 0;
            int n = 0;
            foreach (var p in home.mapPawns.FreeColonistsSpawned)
                if (p != null && p.IsFreeNonSlaveColonist && p.DevelopmentalStage.Adult() && !p.Downed && !p.IsQuestLodger() && ContractOf(p) == null)
                    n++;
            return n;
        }

        /// <summary>Those of the colony who could go to this work now, the most skilled first.</summary>
        public static List<Pawn> Able(Map home, LendWork k, ServiceRequest except = null) =>
            home?.mapPawns == null
                ? new List<Pawn>()
                : home.mapPawns.FreeColonistsSpawned.Where(p => CantGo(p, home, k, except) == null).OrderByDescending(p => Level(p, k)).ToList();

        /// <summary>The colony's best at the work among those who could go (-1 for none).</summary>
        public static int Best(Map home, LendWork k)
        {
            int best = -1;
            if (home?.mapPawns == null) return best;
            foreach (var p in home.mapPawns.FreeColonistsSpawned)
                if (CantGo(p, home, k) == null)
                    best = Mathf.Max(best, Level(p, k));
            return best;
        }

        // ================= Who asks, and what for =================

        /// <summary>A people that might ask for the colony's people or answer its offer: their nearest town, its road and their goodwill.</summary>
        public class Asker
        {
            public Faction people;
            public Settlement town;
            public float tiles, road;
            public int goodwill;
        }

        public static bool Usable(Faction f) =>
            f != null && !f.IsPlayer && !f.Hidden && !f.defeated && !f.temporary && f.def != null && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer);

        /// <summary>
        /// The peoples at peace with the colony with a town on the roads within <see cref="LendMath.MaxRoadDays"/>, nearest first;
        /// for an ask of their own, only those who think no worse than nothing of the colony.
        /// </summary>
        public static List<Asker> Askers(Map home, bool asks)
        {
            var list = new List<Asker>();
            if (home == null) return list;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (!Usable(f)) continue;
                int gw = f.HasGoodwill ? f.PlayerGoodwill : 0;
                if (asks && gw < 0) continue;
                var town = WorldSituationWorker.NearestTown(f, home);
                if (town == null || town.Destroyed) continue;
                try
                {
                    if (!Find.WorldReachability.CanReach(home.Tile, town.Tile)) continue;
                }
                catch
                {
                    continue;
                }
                float road = SeasonAway.RoadDays(home, town.Tile);
                if (road > LendMath.MaxRoadDays) continue;
                list.Add(new Asker { people = f, town = town, tiles = WorldSituationWorker.Distance(home, town), road = road, goodwill = gw });
            }
            return list.OrderBy(a => a.tiles).ToList();
        }

        /// <summary>A people at war with this one that is the colony's enemy too: whom a war's fighters would go against, or null.</summary>
        public static Faction WarFoe(Faction f)
        {
            if (f == null) return null;
            foreach (var g in Find.FactionManager.AllFactionsListForReading)
                if (g != null && g != f && !g.IsPlayer && !g.Hidden && !g.defeated && g.def != null && g.def.humanlikeFaction && g.HostileTo(f) && g.HostileTo(Faction.OfPlayer))
                    return g;
            return null;
        }

        private static bool Poor(Settlement town) => town != null && RegionFortunes.Of(town.ID) is Fortune fo && fo <= Fortune.Poor;

        /// <summary>
        /// How much a people needs each kind now: a doctor where sickness is going round their town, builders and hunters for a
        /// poor town (hunters in winter too), a smith for the older ages, a teacher where the colony is ahead of them, guards for
        /// their caravans while they have enemies, hands in autumn, fighters for a war with a people that is the colony's enemy
        /// too (only from friends or the colony's ally).
        /// </summary>
        public static float Need(LendWork k, Faction f, Settlement town, Map home)
        {
            var season = home != null ? GenLocalDate.Season(home) : Season.Spring;
            switch (k)
            {
                case LendWork.Doctor:
                    return town != null && SickHome.TownSickness(town) != SickTown.None ? 3f : 0.6f;
                case LendWork.Builder:
                    return Poor(town) ? 1.6f : 0.8f;
                case LendWork.Smith:
                    return Peoples.AgeOf(f) <= 1 ? 1f : 0.5f;
                case LendWork.Teacher:
                    return (int)Ages.Ours > Peoples.AgeOf(f) ? 1.2f : 0.4f;
                case LendWork.Hunters:
                    return season == Season.Winter || season == Season.PermanentWinter || Poor(town) ? 1.3f : 0.6f;
                case LendWork.CaravanGuard:
                    return WarFoe(f) != null ? 0.9f : 0.4f;
                case LendWork.Harvest:
                    return season == Season.Fall ? 1.6f : season == Season.Summer || season == Season.PermanentSummer ? 0.6f : 0f;
                case LendWork.Fighters:
                    return WarFoe(f) != null && (Allies.IsAlly(f) || f.HasGoodwill && f.PlayerGoodwill >= 40) ? 1f : 0f;
                default:
                    return 0f;
            }
        }

        private static TakerWhy WhyOf(Faction f, float need) => Allies.IsAlly(f) ? TakerWhy.Ally : need >= 1.2f ? TakerWhy.Calling : TakerWhy.Peace;

        // ================= Asks =================

        /// <summary>
        /// The day's look for an ask: not in the first days of a game, not soon after the last one, not while one waits for an
        /// answer, not while the letters are kept back; then the day's chance by the colony's name and the sliders.
        /// </summary>
        public static void AskRoll(ServiceBook b, int now)
        {
            if (b == null || now < LendMath.FirstAskDay * LendMath.DayTicks) return;
            if (!(ColonyCouncilMod.Settings?.lendAsks ?? true)) return;
            if (b.lastLendAsk >= 0 && now - b.lastLendAsk < LendMath.AskGapDays * LendMath.DayTicks) return;
            if (b.requests.Any(r => r != null && r.Live && r.kind == HiredWork.Lend && r.unasked)) return;
            if (!Tell.CanAsk) return;
            float mtb = LendMath.MtbDays(LendNames.Sum(), StoryPace.Events, EventSigns.Good);
            if (!Rand.Chance(LendMath.DailyChance(mtb))) return;
            var homes = Homes.All.Where(m => m != null && m.IsPlayerHome && AbleGrown(m) > LendMath.KeepHome).ToList();
            if (homes.Count == 0) return;
            Ask(homes.RandomElement(), null, null);
        }

        /// <summary>
        /// A people asks for some of the colony's people now: a camp on the land with worn gear now and then, else a people
        /// in reach and the work they want most, by their need, the colony's hand for it and its name with them.
        /// <paramref name="only"/> and <paramref name="kind"/> narrow it (dev mode). Returns the request, or null when nobody would.
        /// </summary>
        public static ServiceRequest Ask(Map home, Faction only, LendWork? kind)
        {
            if (home == null || Book == null) return null;
            if ((kind == null || kind == LendWork.Mend) && (kind == LendWork.Mend || Rand.Chance(0.3f)))
            {
                var camp = LendHere.CampToAsk(home, only);
                if (camp != null) return LendHere.Ask(home, camp);
                if (kind == LendWork.Mend) return null;
            }
            var choices = new List<(Asker a, LendWork k, float w)>();
            foreach (var a in Askers(home, true))
            {
                if (only != null && a.people != only) continue;
                float byAsker = Mathf.Clamp(0.5f + a.goodwill / 100f, 0.3f, 1.5f) * (a.road <= 2f ? 1f : 2f / a.road);
                foreach (var k in LendMath.All)
                {
                    if (LendMath.Here(k) || kind != null && k != kind) continue;
                    float w = LendMath.KindWeight(Need(k, a.people, a.town, home), Best(home, k), LendNames.Known(a.people, k)) * byAsker;
                    if (w > 0f) choices.Add((a, k, w));
                }
            }
            if (choices.Count == 0) return null;
            var pick = choices.RandomElementByWeight(c => c.w);
            return MakeAsk(home, pick.a, pick.k);
        }

        private static ServiceRequest MakeAsk(Map home, Asker a, LendWork k)
        {
            var b = Book;
            var f = a.people;
            int age = Peoples.AgeOf(f);
            int wanted = Mathf.Min(LendMath.Wanted(k, Rand.Value), Mathf.Max(1, AbleGrown(home) - LendMath.KeepHome));
            var t = new LendTerms
            {
                work = k, danger = LendMath.Danger(k), days = LendMath.AskDays(k, Rand.Value), wanted = wanted, hoped = LendMath.Hoped(age), town = a.town.ID,
                townName = a.town.Name, tile = a.town.Tile.ToString(), enemy = k == LendWork.Fighters ? WarFoe(f) : null
            };
            int price = LendMath.Price(age, Enumerable.Repeat(t.hoped, wanted).ToArray(), t.danger, t.days);
            var o = new ServiceOffer
            {
                people = f, why = WhyOf(f, Need(k, f, a.town, home)), at = Now, heard = true, silver = price, tiles = a.tiles, town = a.town.ID, days = t.days, fighters = wanted
            };
            GoodsFor(o, a.town, price);
            var r = new ServiceRequest
            {
                id = b.nextId++, kind = HiredWork.Lend, stage = RequestStage.Open, home = home, to = f, about = About(t, wanted, f), unasked = true, posted = Now, wordOut = Now,
                lend = t, days = t.days, fighters = wanted
            };
            r.offers.Add(o);
            b.requests.Add(r);
            b.lastLendAsk = Now;
            Inbox.Dirty();
            ChoiceLetter_LendAsk.Send(r);
            return r;
        }

        /// <summary>
        /// Goods instead of silver, from what their town has (its trader's stock): a plain good worth a little, not food that
        /// rots, so many of it for the price. Nothing when their town has none to spare.
        /// </summary>
        public static void GoodsFor(ServiceOffer o, Settlement town, int price)
        {
            if (o == null || town == null || price <= 0) return;
            try
            {
                var stock = town.trader?.StockListForReading;
                if (stock == null) return;
                var fits = stock.Where(x => x?.def != null && x.def != ThingDefOf.Silver && x.def.category == ThingCategory.Item && !(x is Pawn) && x.def.stackLimit > 1
                                            && x.def.GetCompProperties<CompProperties_Rottable>() == null && x.def.BaseMarketValue >= 1.5f && x.def.BaseMarketValue <= 80f)
                    .Select(x => x.def).Distinct().ToList();
                if (fits.Count == 0) return;
                var def = fits.RandomElement();
                o.goods = def.defName;
                o.count = LendMath.GoodsCount(price, def.BaseMarketValue);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: their town's goods", e);
            }
        }

        // ================= Postings =================

        /// <summary>The peoples a posting's word would reach, as the services' takers: each by its chance to answer.</summary>
        public static List<Bounties.Taker> Takers(Map home, LendWork k, LendAsking asking)
        {
            var list = new List<Bounties.Taker>();
            foreach (var a in Askers(home, false))
            {
                float need = Need(k, a.people, a.town, home);
                float chance = LendMath.AnswerChance(a.goodwill, a.tiles, LendNames.Known(a.people, k), need, asking);
                if (chance <= 0f) continue;
                list.Add(new Bounties.Taker { people = a.people, why = WhyOf(a.people, need), chance = chance, tiles = a.tiles });
            }
            return list;
        }

        /// <summary>
        /// The word of a posting is out (Services.WordOut, or a hired messenger carrying it further): each people it reaches
        /// decides now whether it answers and what it offers, its answer heard some hours later, nearest first.
        /// </summary>
        public static void Offers(ServiceRequest r)
        {
            var t = r?.lend;
            if (t == null) return;
            var askers = Askers(r.home, false).ToDictionary(a => a.people, a => a);
            var takers = Takers(r.home, t.work, t.asking).Where(x => (r.to == null || x.people == r.to) && Bounties.Reached(x, r)).ToList();
            int before = r.offers.Count;
            foreach (var x in takers)
            {
                if (r.offers.Count >= ServiceMath.MaxOffers) break;
                if (!Rand.Chance(x.chance)) continue;
                r.offers.Add(MakeOffer(r, x, askers.TryGetValue(x.people, out var a) ? a : null));
            }
            if (takers.Count > 0 && ServiceMath.LikeliestAnyway(r.offers.Count > before, takers.Count, r.furtherNow, Rand.Value))
            {
                var x = Bounties.Likeliest(takers);
                r.offers.Add(MakeOffer(r, x, askers.TryGetValue(x.people, out var a) ? a : null));
            }
        }

        private static ServiceOffer MakeOffer(ServiceRequest r, Bounties.Taker x, Asker a)
        {
            var o = new ServiceOffer
            {
                people = x.people, why = x.why, tiles = x.tiles, at = r.wordOut + Mathf.RoundToInt(ServiceMath.AnswerHours(x.tiles, r.way == WordWay.Comms) * GenDate.TicksPerHour),
                silver = LendMath.Offered(r.lend.asked, Rand.Value), town = a?.town?.ID ?? -1, days = r.lend.days, fighters = r.lend.who.Count
            };
            GoodsFor(o, a?.town, o.silver);
            return o;
        }

        /// <summary>A people's answer to the colony's posting heard: a message naming the town and the price.</summary>
        public static void Heard(ServiceRequest r, ServiceOffer o)
        {
            var town = TownOf(o.town);
            string price = Services.Coin(ServicePay.Silver, o.silver, null, 0) + Services.OfferWays(o);
            // apart: their answer comes back by the colony's means (their call, their rider at the gate seen off at once).
            Tell.Message(NewsKind.World, Importance.Important, r.home, W("CC_Lend_OfferCame", Services.People(o.people).Named("PEOPLE"), r.about.Named("ABOUT"),
                (town?.Name ?? "?").Named("TOWN"), price.Named("PRICE")), LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
        }

        public static Settlement TownOf(int id) => id < 0 ? null : Find.WorldObjects?.Settlements?.FirstOrDefault(s => s != null && s.ID == id);

        // ================= Taken =================

        /// <summary>Why the colony can't send these to this offer in this coin now, or null.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o, ServicePay pay, List<Pawn> going)
        {
            if (r == null || !r.Live || o == null || r.lend == null) return Services.W("CC_Svc_Why_Closed");
            if (r.stage != RequestStage.Open || !o.heard) return Services.W("CC_Svc_Why_NotYet");
            if (!Usable(o.people)) return Services.W("CC_Svc_Why_TheyAreGone", Services.People(o.people).Named("PEOPLE"));
            going ??= r.unasked ? null : r.lend.who;
            if (going == null) return W("CC_Lend_Why_PickFirst");
            if (going.Count == 0) return W("CC_Lend_Why_NoneChosen");
            int most = r.unasked ? Mathf.Max(1, r.lend.wanted) : LendMath.MostSent;
            if (going.Count > most) return W("CC_Lend_Why_TooMany", most.Named("COUNT"));
            foreach (var p in going)
            {
                string why = CantGo(p, r.home, r.lend.work, r);
                if (why != null) return why;
            }
            if (!LendMath.KeepsHands(AbleGrown(r.home), going.Count)) return W("CC_Lend_Why_KeepHome", LendMath.KeepHome.Named("COUNT"));
            if (pay == ServicePay.Goods && (o.goods.NullOrEmpty() || o.count <= 0)) return W("CC_Lend_Why_NoGoods");
            if (pay != ServicePay.Silver && pay != ServicePay.Goods) return W("CC_Lend_Why_NoGoods");
            if (LendMath.Here(r.lend.work) && LendHere.CampOf(r.lend) == null) return W("CC_Lend_Why_CampGone");
            if (!LendMath.Here(r.lend.work) && !Tile(r.lend, o).Valid) return Services.W("CC_Svc_Why_TheyAreGone", Services.People(o.people).Named("PEOPLE"));
            return null;
        }

        /// <summary>The town's tile the work is at: the ask's own, or a posting's answer's town.</summary>
        private static PlanetTile Tile(LendTerms t, ServiceOffer o = null)
        {
            if (t != null && !t.tile.NullOrEmpty() && PlanetTile.TryParse(t.tile, out var at)) return at;
            var town = o != null ? TownOf(o.town) : t != null ? TownOf(t.town) : null;
            return town != null && !town.Destroyed ? town.Tile : PlanetTile.Invalid;
        }

        /// <summary>
        /// An offer taken with who goes: the request closed as taken, the contract made (paid when they come home, a share by
        /// how many went of those asked for), and they set out at once.
        /// </summary>
        public static ServiceContract Accept(ServiceRequest r, ServiceOffer o, ServicePay pay, List<Pawn> going)
        {
            var b = Book;
            if (b == null || r?.lend == null || o == null) return null;
            going = (going ?? (r.unasked ? null : r.lend.who))?.Where(p => p != null).Distinct().ToList();
            if (AcceptWhyNot(r, o, pay, going) != null) return null;
            var t = r.lend.Copy();
            if (t.town < 0 && o.town >= 0 && TownOf(o.town) is Settlement town)
            {
                // A posting: the work is at the town of the people who answered.
                t.town = town.ID;
                t.townName = town.Name;
                t.tile = town.Tile.ToString();
            }
            // A posting has no hoped skill of its own: the work is judged against what the people who answered hope for.
            t.hoped = LendMath.HopedFor(t.hoped, Peoples.AgeOf(o.people));
            t.went = going.ToList();
            t.fates = going.Select(_ => LendTerms.Out).ToList();
            t.outcomes = going.Select(_ => -1).ToList();
            t.lines = going.Select(_ => "").ToList();
            float share = r.unasked ? Mathf.Clamp01(going.Count / (float)Mathf.Max(1, t.wanted)) : 1f;
            int now = Now;
            var c = new ServiceContract
            {
                id = b.nextId++, request = r.id, kind = HiredWork.Lend, stage = DealStage.Agreed, home = r.home, people = o.people, why = o.why, pay = pay,
                when = ServicePayWhen.OnDone, silver = Mathf.RoundToInt(o.silver * share), goods = pay == ServicePay.Goods ? o.goods : null,
                count = pay == ServicePay.Goods ? Mathf.Max(1, Mathf.RoundToInt(o.count * share)) : 0, made = now, due = now, about = About(t, going.Count, o.people), tiles = o.tiles,
                days = t.days, lend = t, fighters = going.Count
            };
            b.contracts.Add(c);
            r.contract = c.id;
            Services.CloseAs(r, RequestStage.Taken, null);
            Inbox.Dirty();
            // apart: the colony's answer goes back by its means; those who go set out on the map at once.
            Tell.Message(NewsKind.World, Importance.Important, r.home, W("CC_Lend_Taken", Services.People(o.people).Named("PEOPLE"), c.about.Named("ABOUT"),
                Services.Coin(pay, c.silver, c.goods, c.count).Named("PRICE")), new LookTargets(going.Cast<Thing>()), MessageTypeDefOf.PositiveEvent);
            SetOut(c);
            return c;
        }

        /// <summary>They set out: each walks off the map and travels to the town as a caravan of their own; mending starts at the camp.</summary>
        public static void SetOut(ServiceContract c)
        {
            var t = c?.lend;
            if (t == null) return;
            c.stage = DealStage.Running;
            c.came = Now;
            Inbox.Dirty();
            if (LendMath.Here(t.work))
            {
                LendHere.Start(c);
                return;
            }
            var tile = Tile(t);
            int sent = 0;
            for (int i = 0; i < t.went.Count; i++)
            {
                var p = t.went[i];
                if (p == null || t.FateOf(i) != LendTerms.Out) continue;
                Visit v = null;
                try
                {
                    if (tile.Valid) v = SeasonAway.Send(LendAway.AwayKey, null, p, null, c.people, tile, t.townName, t.days, c.home, c.id + ":" + i);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("lend: setting out", e);
                }
                if (v == null)
                {
                    t.SetFate(i, LendTerms.HomeEarly);
                    SetLine(t, i, W("CC_Lend_Line_NeverWent", p.Named("PAWN")));
                    continue;
                }
                if (sent++ == 0) Speech.Say(p, W("CC_Lend_Say_SetOut", (t.townName ?? "?").Named("TOWN")));
            }
            if (sent == 0)
            {
                // Nobody could set out (no way off the map): nothing is owed either way.
                Services.End(c, DealStage.Ended);
                // apart: told in a message; nobody left the map.
                Tell.Message(NewsKind.World, Importance.Notable, c.home, W("CC_Lend_NoneWent", c.about.Named("ABOUT")), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
            }
        }

        private static void SetLine(LendTerms t, int i, string line)
        {
            while (t.lines.Count <= i) t.lines.Add("");
            t.lines[i] = line ?? "";
        }

        // ================= Away =================

        /// <summary>The contract and the place in it of a visit of the colony's people hired out ("contract:index").</summary>
        private static bool Of(Visit v, out ServiceContract c, out int i)
        {
            c = null;
            i = -1;
            string extra = SeasonAway.ExtraOf(v);
            if (extra == null) return false;
            int colon = extra.IndexOf(':');
            if (colon <= 0 || !int.TryParse(extra.Substring(0, colon), out int id) || !int.TryParse(extra.Substring(colon + 1), out i)) return false;
            c = Book?.Contract(id);
            return c?.lend != null && i >= 0 && i < c.lend.went.Count;
        }

        private static List<Visit> Visits => CouncilGameComponent.Instance?.happenings?.visits;

        /// <summary>The visit that carries one of a contract's people, while it runs.</summary>
        private static Visit VisitOf(ServiceContract c, int i)
        {
            var list = Visits;
            if (list == null) return null;
            string extra = c.id + ":" + i;
            foreach (var v in list)
                if (v != null && v.kind == SeasonAway.Kind && !v.done && SeasonAway.KeyOf(v) == LendAway.AwayKey && SeasonAway.ExtraOf(v) == extra)
                    return v;
            return null;
        }

        /// <summary>One of them reached the town (LendAway.Arrived): at the work, or straight back when called home on the road.</summary>
        public static void Reached(Visit v, Map home, Faction f, string place)
        {
            if (!Of(v, out var c, out int i)) return;
            var t = c.lend;
            t.SetFate(i, LendTerms.There);
            if (t.there < 0) t.there = Now;
            if (t.calledBack)
            {
                v.due = Now;
                return;
            }
            // apart: news from the town, told in a message.
            Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Lend_There_" + t.work, v.x.Named("PAWN"), place.Named("TOWN"), Services.People(f).Named("PEOPLE")),
                LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
            // Lodged at a town where sickness is going round: the illness budget's own roll when they are home (Harm/SickHome.cs).
            var town = TownOf(t.town);
            var kind = town != null ? SickHome.TownSickness(town) : SickTown.None;
            if (kind != SickTown.None) SickHome.Lodged(v.x, town, kind, PeopleEvents10Math.LodgedHours(t.days), Peoples.TendsLodgers(f) || t.work == LendWork.Doctor);
        }

        /// <summary>The days they served at the work: all of them, or those before the colony called them back (none when sent away).</summary>
        private static float ServedDays(LendTerms t, bool early)
        {
            if (!early) return t.days;
            if (!t.calledBack || t.there < 0) return 0f;
            int at = t.calledAt >= 0 ? t.calledAt : Now;
            return Mathf.Clamp((at - t.there) / (float)GenDate.TicksPerDay, 0f, t.days);
        }

        /// <summary>
        /// One of them is home on the map (LendAway.Home): how their work turned out, what they learnt, their share of the pay
        /// set down at their feet in its coin, now and then a hurt or an illness from the work (shown as the game shows one),
        /// a memory of it, the days in their record, a line in their story; the letter once the last of them is home.
        /// </summary>
        public static void HomeOne(Visit v, Map home, Faction f, bool served)
        {
            if (!Of(v, out var c, out int i)) return;
            var t = c.lend;
            var p = v.x;
            if (p == null || p.Dead) return;
            bool early = t.calledBack || !served;
            float days = ServedDays(t, early);
            int skill = Level(p, t.work, out var used);
            int outcome = days >= 1f ? LendMath.Outcome(skill, t.hoped, Rand.Value) : -1;
            t.SetOutcome(i, outcome);
            t.SetFate(i, early ? LendTerms.HomeEarly : LendTerms.HomeDone);
            var parts = new List<string>();
            try
            {
                // What they learnt at it.
                if (used != null && days > 0f) p.skills?.GetSkill(used)?.Learn(LendMath.Xp(days), true);
                // Their share of the pay, carried home and set down at their feet.
                string coin = PayShare(c, i, p, early, days, outcome);
                if (coin != null) parts.Add(coin);
                // A hurt or an illness from the work, at the game's odds (the harm budget's kinds of the work).
                string hurt = Hurt(p, t, days);
                if (hurt != null) parts.Add(hurt);
                if (outcome >= 0) Remember(p, outcome);
                if (days > 0f && DefDatabase<RecordDef>.GetNamedSilentFail("Rimfolk_HiredOutDays") is RecordDef rec) p.records?.AddTo(rec, Mathf.Max(1f, days));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: home again", e);
            }
            string place = t.townName ?? SeasonAway.PlaceOf(v);
            string how = outcome >= 0 ? OutcomeWord(outcome) : W("CC_Lend_Outcome_None");
            string line = W(early ? "CC_Lend_Line_HomeEarly" : "CC_Lend_Line_Home", p.Named("PAWN"), how.Named("HOW"), place.Named("TOWN"), days.ToString("0.#").Named("DAYS"));
            if (parts.Count > 0) line += " " + string.Join(" ", parts);
            SetLine(t, i, line);
            if (outcome >= 0) Speech.Say(p, W("CC_Lend_Say_Home_" + (outcome >= 2 ? "Good" : outcome == 1 ? "Fair" : "Poor"), place.Named("TOWN")));
            // The pawn's own story: one line in the chronicle with them.
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.Life, W(early ? "CC_Lend_Chronicle_Early" : "CC_Lend_Chronicle", p.Named("PAWN"),
                Who(t.work, 1, Peoples.AgeOf(f)).Named("WHO"), place.Named("TOWN"), Services.People(f).Named("PEOPLE"), how.Named("HOW")), p));
            if (Done(t)) Finish(c);
            else
                // apart: one of them home; the rest are still away.
                Tell.Message(NewsKind.World, Importance.Notable, home, line, new LookTargets(p), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>Their share of the pay, at their feet in its coin; a word on it for the letter, or null.</summary>
        private static string PayShare(ServiceContract c, int i, Pawn p, bool early, float days, int outcome)
        {
            var t = c.lend;
            int all = c.pay == ServicePay.Goods ? c.count : c.silver;
            if (all <= 0 || !p.Spawned) return null;
            float factor = early ? LendMath.EarlyShare(days, t.days) : LendMath.PayFor(outcome);
            int n = Mathf.RoundToInt(all / (float)Mathf.Max(1, t.went.Count) * factor);
            if (n <= 0) return early ? W("CC_Lend_Pay_None", p.Named("PAWN")) : null;
            var def = c.pay == ServicePay.Goods ? PlayCarry.DefOf(c.goods, null) : ThingDefOf.Silver;
            if (def == null) return null;
            foreach (var thing in Couriers.Make(def, n)) GenPlace.TryPlaceThing(thing, p.Position, p.Map, ThingPlaceMode.Near);
            c.paid += n;
            return W(early ? "CC_Lend_Pay_Early" : "CC_Lend_Pay", p.Named("PAWN"), Services.Coin(c.pay, n, c.goods, n).Named("PAY"));
        }

        /// <summary>
        /// A hurt or an illness from the work, now and then (LendMath.HarmChance through the harm budget, by the kind of work's
        /// own harm: a doctor catches what they tended, a builder's crushed hand, a smith's burn, a hunt that turned, a cut at the
        /// harvest, a blow on the road or in the war). Given now that they are home, shown as the game shows a hurt. The word, or null.
        /// </summary>
        private static string Hurt(Pawn p, LendTerms t, float days)
        {
            if (!Harm.On || days < 0.5f || p == null || !p.Spawned) return null;
            HarmKind why;
            HurtKind kind = HurtKind.Cut;
            HurtWhere where = HurtWhere.Any;
            bool ill = false;
            switch (t.work)
            {
                case LendWork.Doctor:
                    why = HarmKinds.Physician;
                    ill = true;
                    break;
                case LendWork.Teacher:
                    why = HarmKinds.PilgrimCough;
                    ill = true;
                    break;
                case LendWork.Builder:
                    why = HarmKinds.FailedBuild;
                    kind = HurtKind.Crush;
                    where = Rand.Bool ? HurtWhere.Hand : HurtWhere.Foot;
                    break;
                case LendWork.Smith:
                    why = HarmKinds.HotBench;
                    kind = HurtKind.Burn;
                    where = HurtWhere.Hand;
                    break;
                case LendWork.Hunters:
                    why = HarmKinds.HuntTurn;
                    kind = Rand.Bool ? HurtKind.Scratch : HurtKind.Bite;
                    where = Rand.Bool ? HurtWhere.Leg : HurtWhere.Arm;
                    break;
                case LendWork.Harvest:
                    why = HarmKinds.HurriedHarvest;
                    kind = HurtKind.Cut;
                    where = HurtWhere.Hand;
                    break;
                default:
                    why = HarmKinds.Dangers;
                    kind = Rand.Bool ? HurtKind.Cut : HurtKind.Bruise;
                    where = HurtWhere.Any;
                    break;
            }
            var cls = ill ? HurtClass.Mild : t.danger == LendDanger.Real ? HurtClass.Fight : HurtClass.Injury;
            if (!Harm.Roll(p, why, LendMath.HarmChance(t.danger, days), cls)) return null;
            if (ill)
            {
                var def = HarmFour.Def("Council_Ail_HeadCold");
                if (def == null || !AilmentTracker.On || p.health.hediffSet.HasHediff(def)) return null;
                var info = AilmentTracker.InfoOf(def);
                var h = Harm.Ail(p, def, info?.startSeverity.RandomInRange ?? 0.3f, why, HurtClass.Mild);
                if (h == null) return null;
                AilmentTracker.Instance?.Notify_Caught(p, h);
                return W("CC_Lend_Hurt_Ill_" + t.work, p.Named("PAWN"));
            }
            bool hard = t.danger == LendDanger.Real;
            var wound = Harm.Injure(p, kind, where, hard ? 4f : 2f, hard ? 11f : 6f, why, cls);
            return wound == null ? null : W("CC_Lend_Hurt_" + t.work, p.Named("PAWN"), (wound.Part?.Label ?? "?").Named("PART"));
        }

        /// <summary>A memory of the work: glad of good work, content with fair, put out by poor (the mood setting's).</summary>
        private static void Remember(Pawn p, int outcome)
        {
            if (!(ColonyCouncilMod.Settings?.MoodEffects ?? true)) return;
            var def = DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_LendHome");
            var memories = p?.needs?.mood?.thoughts?.memories;
            if (def == null || memories == null) return;
            int stage = outcome >= 2 ? 0 : outcome == 1 ? 1 : 2;
            memories.TryGainMemory(ThoughtMaker.MakeThought(def, stage));
        }

        /// <summary>Every one of them is home, lost, or never went.</summary>
        private static bool Done(LendTerms t)
        {
            for (int i = 0; i < t.went.Count; i++)
                if (t.FateOf(i) <= LendTerms.There)
                    return false;
            return true;
        }

        /// <summary>
        /// The work is over, the last of them home: the colony's name for the work with that people moved by how it went (an
        /// early call-back counts against it), their goodwill and memory, their town's fortune for good work; now and then a
        /// keepsake from the town for the one who did best; and the letter with each one's line and the news of the town.
        /// </summary>
        public static void Finish(ServiceContract c)
        {
            var t = c?.lend;
            if (t == null || !c.Live) return;
            var f = c.people;
            bool gone = f == null || f.defeated || f.HostileTo(Faction.OfPlayer);
            bool broken = t.calledBack && !gone;
            var outcomes = t.outcomes.Where(o => o >= 0).ToArray();
            int overall = outcomes.Length > 0 ? LendMath.Overall(outcomes) : 1;
            t.outcome = outcomes.Length > 0 || broken ? overall : -1;
            bool counts = outcomes.Length > 0 || broken;
            var map = c.home;
            Thing keepsake = null;
            try
            {
                if (counts && f != null && !gone)
                {
                    LendNames.Note(f, t.work, overall, broken);
                    int gw = LendMath.Goodwill(overall, broken);
                    if (gw != 0 && f.HasGoodwill) WorldSituationWorker.Goodwill(f, gw, gw > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken, false);
                    FactionMemory.Note(f, broken ? "contractBroken" : "contractKept", c.about);
                    float move = LendMath.FortuneMove(overall, broken);
                    if (move > 0f && t.town >= 0) RegionFortunes.Move(f, t.town, move, W("CC_Lend_Cause_" + t.work));
                    if (Rand.Chance(LendMath.KeepsakeChance(overall, broken))) keepsake = Keepsake(c);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: the work's end", e);
            }
            Services.End(c, broken ? DealStage.Broken : counts ? DealStage.Kept : DealStage.Ended);
            if (map == null || !Find.Maps.Contains(map)) return;
            var text = new System.Text.StringBuilder();
            string intro = broken ? "CC_Lend_End_Early" : !counts ? "CC_Lend_End_Nothing" : "CC_Lend_End_" + (overall >= 2 ? "Good" : overall == 1 ? "Fair" : "Poor");
            text.Append(W(intro, Services.People(f).Named("PEOPLE"), c.about.Named("ABOUT"), (t.townName ?? "?").Named("TOWN")));
            foreach (string line in t.lines)
                if (!line.NullOrEmpty())
                    text.Append("\n\n").Append(line);
            if (keepsake != null) text.Append("\n\n").Append(W("CC_Lend_Keepsake", Best(t).Named("PAWN"), keepsake.LabelNoCount.Named("THING"), (t.townName ?? "?").Named("TOWN")));
            string news = News(t);
            if (news != null) text.Append("\n\n").Append(news);
            if (counts && f != null && !gone)
            {
                int band = LendMath.Band(LendNames.Own(f, t.work));
                if (band != 0) text.Append("\n\n").Append(W("CC_Lend_End_Name_" + LendNames.BandKey(band), Services.People(f).Named("PEOPLE"), Kinds(t.work).Named("KINDS")));
            }
            var look = t.went.Where(p => p != null && p.Spawned && p.Map == map).Cast<Thing>().ToList();
            if (keepsake != null && keepsake.Spawned) look.Add(keepsake);
            Tell.Letter(NewsKind.World, Importance.Notable, map, W("CC_Lend_EndLabel", (t.townName ?? Services.People(f)).Named("TOWN")), text.ToString(),
                broken || overall <= 0 && counts ? LetterDefOf.NeutralEvent : LetterDefOf.PositiveEvent, look.Count > 0 ? new LookTargets(look) : LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World,
                W(broken ? "CC_Lend_Chronicle_End_Early" : "CC_Lend_Chronicle_End", Services.People(f).Named("PEOPLE"), c.about.Named("ABOUT"),
                    (t.outcome >= 0 ? OutcomeWord(t.outcome) : W("CC_Lend_Outcome_None")).Named("HOW"))));
        }

        /// <summary>The one of them who did best (the first such), home now.</summary>
        private static Pawn Best(LendTerms t)
        {
            Pawn best = null;
            int top = -1;
            for (int i = 0; i < t.went.Count; i++)
            {
                var p = t.went[i];
                int o = i < t.outcomes.Count ? t.outcomes[i] : -1;
                if (p == null || p.Dead || o <= top) continue;
                best = p;
                top = o;
            }
            return best;
        }

        /// <summary>A carving of their people's, in wood, given to the one who did best and set down at their feet.</summary>
        private static Thing Keepsake(ServiceContract c)
        {
            var p = Best(c.lend);
            if (p == null || !p.Spawned) return null;
            var wood = ThingDefOf.WoodLog;
            var carving = ThingRoles.From(ThingRole.Carving, c.people, p.Map, 0, d => d.Minifiable && wood?.stuffProps != null && wood.stuffProps.CanMake(d));
            if (carving == null) return null;
            var art = ThingMaker.MakeThing(carving, wood);
            art.TryGetComp<CompQuality>()?.SetQuality(Rand.Chance(0.3f) ? QualityCategory.Excellent : QualityCategory.Good, ArtGenerationContext.Outsider);
            var gift = MinifyUtility.MakeMinified(art);
            return GenPlace.TryPlaceThing(gift, p.Position, p.Map, ThingPlaceMode.Near) ? gift : null;
        }

        /// <summary>The news they bring of the town: how it stands now, from the region's fortunes, or null when it is not known.</summary>
        private static string News(LendTerms t)
        {
            if (t.town < 0) return null;
            try
            {
                string line = RegionFortunes.Line(WorldLedger.TownRecord(t.town));
                return line.NullOrEmpty() ? null : W("CC_Lend_End_News", (t.townName ?? "?").Named("TOWN"), line.UncapitalizeFirst().Named("LINE"));
            }
            catch
            {
                return null;
            }
        }

        // ================= Where it stands =================

        /// <summary>The road from the colony to the work's town, in days each way (none for mending on the map).</summary>
        public static float RoadOf(LendTerms t, Map home, ServiceOffer o = null)
        {
            if (t == null || LendMath.Here(t.work)) return 0f;
            var tile = Tile(t, o);
            return tile.Valid ? SeasonAway.RoadDays(home, tile) : 0f;
        }

        /// <summary>
        /// Where a contract stands, for its steps: 0 setting out, 1 on the road there, 2 at the work, 3 on the road home (the
        /// one furthest behind of them); mending is at the work.
        /// </summary>
        public static int StepOf(ServiceContract c)
        {
            var t = c?.lend;
            if (t == null) return 0;
            if (LendMath.Here(t.work)) return 2;
            int step = 3;
            for (int i = 0; i < t.went.Count; i++)
            {
                if (t.FateOf(i) > LendTerms.There) continue;
                var v = VisitOf(c, i);
                int s = v == null ? 3 : v.stake == PeopleEvents2Math.SettingOut ? 0 : v.stake == PeopleEvents2Math.Going ? 1 : v.stake == PeopleEvents2Math.There ? 2 : 3;
                if (s < step) step = s;
            }
            return step;
        }

        /// <summary>How far through the whole trip (road out, the days, road home) the contract is, 0 to 1, for its bar.</summary>
        public static float Progress(ServiceContract c, int now)
        {
            var t = c?.lend;
            if (t == null || c.made < 0) return 0f;
            float road = RoadOf(t, c.home);
            float total = Mathf.Max(0.5f, road * 2f + t.days);
            return Mathf.Clamp01((now - c.made) / (float)GenDate.TicksPerDay / total);
        }

        // ================= The colony's acts =================

        public static string CallHomeWhyNot(ServiceContract c)
        {
            if (c?.lend == null || !c.Live) return Services.W("CC_Svc_Why_Closed");
            if (c.stage != DealStage.Running) return Services.W("CC_Svc_Why_NotYet");
            if (c.lend.calledBack) return W("CC_Lend_Why_Called");
            return null;
        }

        /// <summary>
        /// The colony calls them home before their days are done: those at the town set out for home now, those on the road
        /// there turn round when they reach it, one still walking to the map's edge stays; the people remember it.
        /// </summary>
        public static void CallHome(ServiceContract c)
        {
            if (CallHomeWhyNot(c) != null) return;
            var t = c.lend;
            t.calledBack = true;
            t.calledAt = Now;
            Inbox.Dirty();
            if (LendMath.Here(t.work))
            {
                LendHere.Finish(c);
                return;
            }
            for (int i = 0; i < t.went.Count; i++)
            {
                var v = VisitOf(c, i);
                if (v == null) continue;
                if (v.stake == PeopleEvents2Math.There) v.due = Now;
                else if (v.stake == PeopleEvents2Math.SettingOut && v.x != null && v.x.Spawned && v.x.CurJobDef == SeasonAway.OutJob)
                    v.x.jobs?.EndCurrentJob(JobCondition.InterruptForced);
            }
            // apart: the word goes to them by the colony's means; they set out for home where they are.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, W("CC_Lend_CalledBack", c.about.Named("ABOUT"), Services.People(c.people).Named("PEOPLE")), LookTargets.Invalid,
                MessageTypeDefOf.NeutralEvent);
        }

        // ================= The pass =================

        /// <summary>
        /// Every 250 ticks (ServiceBook): once an hour, each contract of the colony's people away is looked at (one whose visit
        /// ended without a homecoming: they stayed, or were lost), and an ask left unanswered lapses; once a day, the colony's
        /// names fade a little and a people may ask.
        /// </summary>
        public static void Rare(ServiceBook b, int now)
        {
            if (b == null) return;
            if (Sched.Every(now, Sched.HourTicks, Sched.RareServices))
            {
                try
                {
                    foreach (var r in b.requests)
                        if (r != null && r.Live && r.kind == HiredWork.Lend && r.unasked && now - r.wordOut > LendLetterMath.AnswerTicks)
                            Services.CloseAs(r, RequestStage.Lapsed, W("CC_Lend_AskLapsed", Services.People(r.to).Named("PEOPLE"), r.about.Named("ABOUT")));
                    foreach (var c in b.contracts.Where(c => c != null && c.Live && c.stage == DealStage.Running && c.kind == HiredWork.Lend && c.lend != null).ToList())
                    {
                        if (LendMath.Here(c.lend.work)) LendHere.Hour(c, now);
                        else Hour(c);
                    }
                    RefreshAway(b);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("lend: the hour", e);
                }
            }
            if (Sched.Every(now, Sched.DayTicks, Sched.RareServices))
            {
                try
                {
                    LendNames.Daily(b, now);
                    AskRoll(b, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("lend: the day", e);
                }
            }
        }

        /// <summary>A contract's hour: one whose visit is over without a homecoming of theirs is settled by where they are.</summary>
        private static void Hour(ServiceContract c)
        {
            var t = c.lend;
            for (int i = 0; i < t.went.Count; i++)
            {
                int fate = t.FateOf(i);
                if (fate > LendTerms.There) continue;
                var v = VisitOf(c, i);
                if (v != null)
                {
                    if (fate == LendTerms.Out && v.stake == PeopleEvents2Math.There) t.SetFate(i, LendTerms.There);
                    continue;
                }
                var p = t.went[i];
                if (p == null || p.Dead || p.Destroyed)
                {
                    t.SetFate(i, LendTerms.Lost);
                    SetLine(t, i, W("CC_Lend_Line_Lost", (p?.LabelShort ?? "?").Named("PAWN")));
                }
                else if (p.Spawned)
                {
                    // Back on the map without their days there: they stayed (other work given before they left), or turned home.
                    t.SetFate(i, LendTerms.HomeEarly);
                    SetLine(t, i, W("CC_Lend_Line_Stayed", p.Named("PAWN")));
                    if (Usable(c.people) && !t.calledBack)
                    {
                        t.calledBack = true;
                        t.calledAt = Now;
                    }
                }
                else if (p.GetCaravan() is Caravan cv && cv.Faction == Faction.OfPlayer)
                    // On the colony's own roads: settled when they are home.
                    continue;
                else
                {
                    t.SetFate(i, LendTerms.Lost);
                    SetLine(t, i, W("CC_Lend_Line_Lost", p.Named("PAWN")));
                }
            }
            // Not only on a change: a last homecoming that broke off after its fate was set still closes the contract here.
            if (Done(t)) Finish(c);
        }

        // ================= Missed by those at home =================

        private static readonly HashSet<Pawn> away = new HashSet<Pawn>();
        private static Game awayGame;

        /// <summary>Those of the colony away on hired work now (for the mood of those who miss them), worked out hourly.</summary>
        private static void RefreshAway(ServiceBook b)
        {
            awayGame = Current.Game;
            away.Clear();
            foreach (var c in b.contracts)
            {
                if (c?.lend == null || !c.Live || c.kind != HiredWork.Lend || LendMath.Here(c.lend.work)) continue;
                for (int i = 0; i < c.lend.went.Count; i++)
                    if (c.lend.went[i] != null && c.lend.FateOf(i) <= LendTerms.There)
                        away.Add(c.lend.went[i]);
            }
        }

        /// <summary>Away on hired work now.</summary>
        public static bool AwayNow(Pawn p)
        {
            if (p == null) return false;
            if (awayGame != Current.Game)
            {
                var b = Book;
                if (b == null) return false;
                RefreshAway(b);
            }
            return away.Contains(p);
        }

        /// <summary>Anyone of the colony away on hired work now (a cheap look before the mood's).</summary>
        public static bool AnyAway => awayGame == Current.Game ? away.Count > 0 : Book != null && Book.contracts.Any(c => c != null && c.Live && c.kind == HiredWork.Lend);
    }

    /// <summary>The colony's people hired out to another people's town, as the season away runs it (Peoples/Events2/SeasonAway.cs).</summary>
    public class LendAway : AwayKind
    {
        public const string AwayKey = "hiredOut";

        public override string Key => AwayKey;

        public override void Arrived(Visit v, Map home, Faction f, string place) => Lend.Reached(v, home, f, place);

        public override void Home(Visit v, Map home, Faction f, bool served) => Lend.HomeOne(v, home, f, served);
    }

    /// <summary>
    /// A partner or a close friend away on hired work is missed at home (Defs/Misc/Rimfolk_LendOut.xml): stage 0 a partner,
    /// stage 1 a friend; while they are away, with the mood setting on.
    /// </summary>
    public class ThoughtWorker_MissesLentOut : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!(ColonyCouncilMod.Settings?.MoodEffects ?? true) || p == null || !p.Spawned || !p.IsColonist || !Lend.AnyAway) return ThoughtState.Inactive;
            var partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(p, false);
            if (partner != null && Lend.AwayNow(partner)) return ThoughtState.ActiveAtStage(0);
            var b = ServiceBook.Instance;
            if (b == null || p.relations == null) return ThoughtState.Inactive;
            foreach (var c in b.contracts)
            {
                if (c?.lend == null || !c.Live || c.kind != HiredWork.Lend) continue;
                foreach (var o in c.lend.went)
                    if (o != null && o != p && o != partner && Lend.AwayNow(o) && p.relations.OpinionOf(o) >= 40)
                        return ThoughtState.ActiveAtStage(1);
            }
            return ThoughtState.Inactive;
        }
    }

    /// <summary>How long an ask waits for its answer (the letter's timeout, and the ask lapses with it).</summary>
    public static class LendLetterMath
    {
        public const int AnswerTicks = 2 * 60000;
    }
}
