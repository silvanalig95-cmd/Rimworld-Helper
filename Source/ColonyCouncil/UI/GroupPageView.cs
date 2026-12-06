using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>One of the people on a group's page: their portrait, what they're doing and want, their mood, their friends and grudges among the colonists.</summary>
    public sealed class GroupPerson
    {
        public Pawn pawn;
        public string doing;
        /// <summary>Their wants for the stay (NPC mind 2): which, whether had, and the words for the tooltip.</summary>
        public readonly List<(NpcWant want, bool met, string tip)> wants = new List<(NpcWant, bool, string)>();
        public bool moodKnown;
        public NpcMood mood;
        /// <summary>What they are in the group (their leader, their trader, a guard, on watch tonight), as words, or null.</summary>
        public string role;
        public Texture2D roleIcon;
        public readonly List<Pawn> likes = new List<Pawn>(), avoids = new List<Pawn>();
        public string likesTip, avoidsTip, tip;
        public bool child;
    }

    /// <summary>A bed of the group's night (NPC mind 3): their own laid out, or the colony's guest bed rented.</summary>
    public sealed class GroupBed
    {
        public ThingDef def, stuff;
        public Pawn sleeper, partner;
        public bool rented, paid;
        public int fee;
    }

    /// <summary>A moment of the stay on the page's timeline: its words, its tone, and when, in words.</summary>
    public sealed class GroupMomentRow
    {
        public string text, tip, when;
        public MomentTone tone;
        public bool arrival;
        public float measuredWidth = -1f, height;
    }

    /// <summary>One kind of their goods on the page: a thing of that kind (for its icon and name) and how many they have of it in all.</summary>
    public sealed class GroupGood
    {
        public Thing thing;
        public int count;
    }

    /// <summary>What a group's page shows, built at most a few times a second while the page is open (UI/ITab_Pawn_Group.cs draws it).</summary>
    public sealed class GroupPage
    {
        public int key;
        public Camp camp;
        public Lord lord;
        public IdleGroup idle;
        public Faction faction;
        public Map map;
        public string title, count;
        public bool warmthKnown;
        public GroupWarmth warmth;
        public bool moodKnown;
        public NpcMood mood;
        public string since, until;
        public StayUntil untilLevel;
        public float stayFill = -1f;
        public CampStock stock;
        public List<CampNeedRow> needs = new List<CampNeedRow>();
        public CampMark mark;
        public readonly List<GroupPerson> people = new List<GroupPerson>();
        public readonly List<GroupBed> beds = new List<GroupBed>();
        public Thing fire;
        public Pawn fireWatch;
        public readonly List<GroupGood> goods = new List<GroupGood>();
        public bool moreGoods;
        public readonly List<GroupMomentRow> moments = new List<GroupMomentRow>();
    }

    /// <summary>
    /// A group's page (NPC mind 7): which group a person on the map is with, and what its page shows, built from what the
    /// colony can see of it: its people, their stay, their stocks and needs (a camp's), their night and goods, the moments of
    /// the stay the colony was told. Built at most twice a second while the page is open; nothing per tick.
    /// </summary>
    public static class GroupPageView
    {
        /// <summary>A camp's key (NpcMind.GroupKey): its id below zero.</summary>
        public static int CampKey(Camp c) => -1 - c.id;

        /// <summary>
        /// A group staying on the colony's land whose people's minds Rimfolk keeps (NpcMind): of a people at peace with the
        /// colony, its people persons, at its stay in one of the ways IdleHours knows (the game's visitors and caravans,
        /// Rimfolk's visits, envoys, feast guests, parties at the gate, Hospitality's guests, hired hands, a war band).
        /// </summary>
        public static bool Visiting(Lord lord)
        {
            var f = lord?.faction;
            if (f == null || f.IsPlayer || f.HostileTo(Faction.OfPlayer)) return false;
            var first = lord.ownedPawns.FirstOrDefault(p => p != null && p.RaceProps != null && p.RaceProps.Humanlike && !p.Dead);
            return first != null && IdleHours.GroupOf(first, lord) != IdleGroup.None;
        }

        /// <summary>The camp or group a person is with, cheaply (the tab asks every frame); false for anyone else.</summary>
        public static bool GroupOf(Pawn p, out Camp camp, out Lord lord)
        {
            camp = null;
            lord = null;
            if (p == null || p.Dead || !p.Spawned || p.Map == null || !p.Map.IsPlayerHome || p.RaceProps == null || !p.RaceProps.Humanlike) return false;
            if (p.Faction == null || p.Faction.IsPlayer || p.IsPrisoner || p.IsSlave || p.HostileTo(Faction.OfPlayer)) return false;
            lord = p.GetLord();
            if (lord == null) return false;
            camp = CampTracker.CampOf(p);
            if (camp != null) return camp.Active && !camp.Hostile && camp.map == p.Map;
            return Visiting(lord);
        }

        // ---------------- The page, kept a moment ----------------

        private static int cachedKey = int.MinValue;
        private static float cachedAt = -1f;
        private static GroupPage cached;
        private static Game cachedGame;

        public static void Reset()
        {
            cached = null;
            cachedKey = int.MinValue;
        }

        /// <summary>The page of the group this person is with, rebuilt at most twice a second; null when they're with none.</summary>
        public static GroupPage PageOf(Pawn p)
        {
            if (!GroupOf(p, out var camp, out var lord)) return null;
            int key = camp != null ? CampKey(camp) : lord.loadID;
            float now = Time.realtimeSinceStartup;
            if (cached != null && cachedKey == key && cachedGame == Current.Game && now - cachedAt < 0.5f && now >= cachedAt) return cached;
            try
            {
                cached = Build(camp, lord, p.Map, key);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a group's page", e);
                cached = null;
            }
            cachedKey = key;
            cachedAt = now;
            cachedGame = Current.Game;
            return cached;
        }

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static GroupPage Build(Camp camp, Lord lord, Map map, int key)
        {
            var g = new GroupPage { key = key, camp = camp, lord = lord, map = map, faction = camp?.faction ?? lord?.faction };
            var people = camp != null ? camp.Here : lord.ownedPawns.Where(x => x != null && !x.Dead && x.Spawned && x.RaceProps.Humanlike).ToList();
            var first = people.FirstOrDefault();
            g.idle = camp == null && first != null ? IdleHours.GroupOf(first, lord) : IdleGroup.None;
            g.title = camp != null ? (camp.holding ? camp.HoldingName : camp.Label).CapitalizeFirst() : ("CC_GroupPage_Kind_" + g.idle).Translate().Resolve();
            int children = people.Count(x => x.DevelopmentalStage.Juvenile());
            g.count = children == 1 && people.Count > 1 ? "CC_GroupPage_CountOneChild".Translate(people.Count.Named("N")).Resolve()
                : children > 1 ? "CC_GroupPage_CountChildren".Translate(people.Count.Named("N"), children.Named("CHILDREN")).Resolve()
                : people.Count == 1 ? "CC_GroupPage_CountOne".Translate().Resolve() : "CC_GroupPage_Count".Translate(people.Count.Named("N")).Resolve();
            if (g.faction != null && !g.faction.IsPlayer)
            {
                g.warmthKnown = true;
                g.warmth = GroupPageMath.Warmth(g.faction.PlayerGoodwill, camp != null ? camp.tension : -1f);
            }
            var stays = people.Select(NpcMind.StayOf).Where(s => s != null).ToList();
            float mood = GroupPageMath.GroupMood(stays.Select(s => s.mood));
            if (mood >= 0f)
            {
                g.moodKnown = true;
                g.mood = NpcMindMath.MoodOf(mood);
            }
            Stay(g, camp, lord, people, stays);
            if (camp != null)
            {
                g.stock = camp.PageStock();
                g.needs = camp.PageNeeds(g.stock);
                g.mark = camp.PageMark();
                Goods(g, camp.PageGoods());
            }
            else
            {
                var trader = people.FirstOrDefault(x => x.trader?.traderKind != null) ?? people.FirstOrDefault(x => x.GetTraderCaravanRole() == TraderCaravanRole.Trader && x.trader != null);
                if (trader?.trader != null) Goods(g, trader.trader.Goods.Where(t => !(t is Pawn)).ToList());
                Night(g, first);
            }
            int hour = map != null ? GenLocalDate.HourOfDay(map) : 12;
            var colonists = map?.mapPawns.FreeColonistsSpawned.Where(c => c != null && !c.Dead).ToList() ?? new List<Pawn>();
            foreach (var p in people.OrderBy(x => x.DevelopmentalStage.Juvenile() ? 1 : 0).ThenBy(x => Rank(camp, x)).ThenBy(x => x.thingIDNumber))
                g.people.Add(Person(camp, lord, g.idle, p, hour, colonists, g));
            StayMoments.Retry();
            Moments(g, camp, stays);
            return g;
        }

        /// <summary>Their leader and their trader first.</summary>
        private static int Rank(Camp camp, Pawn p) => camp != null && p == camp.leader ? 0 : p.trader?.traderKind != null || camp != null && p == camp.trader ? 1 : 2;

        // ---------------- Their stay ----------------

        private static void Stay(GroupPage g, Camp camp, Lord lord, List<Pawn> people, List<NpcStay> stays)
        {
            int now = Now;
            int came = -1;
            if (camp != null) came = camp.arrivedTick >= 0 ? camp.arrivedTick : camp.startTick;
            else if (stays.Count > 0) came = stays.Min(s => s.arrived);
            if (came > 0 || came == 0 && camp != null)
            {
                var since = GroupPageMath.Since((int)GroupPageMath.DayOf(Local(g.map, now)), (int)GroupPageMath.DayOf(Local(g.map, came)));
                g.since = ("CC_GroupPage_Since_" + since).Translate().Resolve();
            }
            bool leaving;
            int left;
            bool forGood = false;
            if (camp != null)
            {
                leaving = camp.phase == CampPhase.Leaving || camp.packingFor != null;
                forGood = camp.holding;
                left = camp.untilTick == int.MaxValue ? -1 : camp.untilTick - now;
            }
            else
            {
                var toil = lord?.CurLordToil;
                leaving = toil is LordToil_ExitMap || toil is LordToil_ExitMapAndEscortCarriers || stays.Count > 0 && stays.All(s => s.leaving);
                left = leaving ? -1 : NpcMind.StayLeft(lord, people, now);
            }
            g.untilLevel = GroupPageMath.Until(left, left >= 0, forGood, leaving);
            if (g.untilLevel != StayUntil.Unknown) g.until = ("CC_GroupPage_Until_" + g.untilLevel).Translate().Resolve();
            if (came >= 0 && !forGood) g.stayFill = GroupPageMath.StayFill(now - came, left, leaving);
        }

        /// <summary>A tick in the map's local time (the hours of its own day), from the world's first tick.</summary>
        private static long Local(Map map, int tick)
        {
            float lon = 0f;
            try
            {
                if (map != null) lon = Find.WorldGrid.LongLatOf(map.Tile).x;
            }
            catch
            {
                lon = 0f;
            }
            return tick + (long)(Find.TickManager?.gameStartAbsTick ?? 0) + GenDate.LocalTicksOffsetFromLongitude(lon);
        }

        // ---------------- Their people ----------------

        private static GroupPerson Person(Camp camp, Lord lord, IdleGroup idle, Pawn p, int hour, List<Pawn> colonists, GroupPage g)
        {
            var r = new GroupPerson { pawn = p, child = p.DevelopmentalStage.Juvenile() };
            string doing = NpcDoing.LineFor(p);
            if (doing.NullOrEmpty()) doing = p.jobs?.curDriver?.GetReport();
            r.doing = doing.NullOrEmpty() ? null : doing.StripTags().CapitalizeFirst();
            var s = NpcMind.StayOf(p);
            if (s != null)
            {
                if (s.mood >= 0f)
                {
                    r.moodKnown = true;
                    r.mood = NpcMindMath.MoodOf(s.mood);
                }
                Want(r, s.want1, s.met1, s, colonists);
                Want(r, s.want2, s.met2, s, colonists);
            }
            Role(r, camp, lord, idle, p, hour);
            // Their friends and grudges among the colonists here: the one they liked best this stay first.
            var fond = new List<(Pawn c, float f)>();
            foreach (var c in colonists) fond.Add((c, NpcMind.Fondness(p, c)));
            var best = s != null && s.liked >= 0 ? colonists.FirstOrDefault(c => c.thingIDNumber == s.liked) : null;
            if (best != null) r.likes.Add(best);
            foreach (var x in fond.Where(x => NpcMindMath.Likes(x.f)).OrderByDescending(x => x.f))
                if (r.likes.Count < GroupPageMath.TiesShown && !r.likes.Contains(x.c)) r.likes.Add(x.c);
            foreach (var x in fond.Where(x => NpcMindMath.KeepsAway(x.f)).OrderBy(x => x.f))
                if (r.avoids.Count < GroupPageMath.TiesShown && !r.likes.Contains(x.c)) r.avoids.Add(x.c);
            if (r.likes.Count > 0) r.likesTip = "CC_GroupPage_Likes".Translate(p.LabelShort.Named("NAME"), TextUtil.JoinAnd(r.likes.Select(c => c.LabelShort).ToList()).Named("NAMES")).Resolve();
            if (r.avoids.Count > 0) r.avoidsTip = "CC_GroupPage_Avoids".Translate(p.LabelShort.Named("NAME"), TextUtil.JoinAnd(r.avoids.Select(c => c.LabelShort).ToList()).Named("NAMES")).Resolve();
            var tip = new List<string> { p.LabelCap };
            if (r.moodKnown) tip.Add(("CC_GroupPage_MoodTip_" + r.mood).Translate().Resolve());
            if (s != null && s.back != 0) tip.Add((s.back > 0 ? "CC_GroupPage_BackContent" : "CC_GroupPage_BackLetDown").Translate().Resolve());
            if (s != null && s.greet >= 0)
            {
                var old = colonists.FirstOrDefault(c => c.thingIDNumber == s.greet);
                if (old != null) tip.Add("CC_GroupPage_Knows".Translate(old.LabelShort.Named("COLONIST")).Resolve());
            }
            tip.Add("CC_GroupPage_ClickPerson".Translate().Resolve());
            r.tip = string.Join("\n", tip);
            return r;
        }

        private static void Want(GroupPerson r, NpcWant w, bool met, NpcStay s, List<Pawn> colonists)
        {
            if (w == NpcWant.None) return;
            string why = NpcMindMath.WhyKey(w);
            var with = s.with >= 0 ? colonists.FirstOrDefault(c => c.thingIDNumber == s.with) : null;
            string words = why != null && why.CanTranslate() ? why.Translate((with?.LabelShort ?? "").Named("COLONIST")).Resolve().CapitalizeFirst() : null;
            string state = (met ? "CC_GroupPage_WantMet" : "CC_GroupPage_WantOpen").Translate().Resolve();
            r.wants.Add((w, met, words.NullOrEmpty() ? state : words + ".\n" + state));
        }

        private static void Role(GroupPerson r, Camp camp, Lord lord, IdleGroup idle, Pawn p, int hour)
        {
            string key = null;
            Texture2D icon = null;
            if (camp != null)
            {
                if (p == camp.leader) (key, icon) = ("Leader", Icons.Council);
                else if (p == camp.trader) (key, icon) = ("Trader", Icons.Trader);
                if (camp.OnWatchNow(p, hour)) (key, icon) = ("Watch", Icons.Defenses);
            }
            else
            {
                bool trader = p.trader?.traderKind != null || p.kindDef != null && p.kindDef.trader || idle == IdleGroup.Caravan && p.GetTraderCaravanRole() == TraderCaravanRole.Trader;
                if (trader) (key, icon) = ("Trader", Icons.Trader);
                else if (idle == IdleGroup.Caravan && p.GetTraderCaravanRole() == TraderCaravanRole.Guard)
                    (key, icon) = (NpcNights.GuardOnDuty(p, lord) ? "GuardOnWatch" : "Guard", Icons.Defenses);
                if (NpcNights.OnFireWatch(p)) (key, icon) = ("FireWatch", Icons.Defenses);
            }
            if (key == null) return;
            r.role = ("CC_GroupPage_Role_" + key).Translate().Resolve();
            r.roleIcon = icon;
        }

        // ---------------- Their goods and their night ----------------

        private static void Goods(GroupPage g, List<Thing> things)
        {
            // As the trade window counts them: each kind (and its material) once, with how many they have of it in all.
            var kinds = things.Where(t => t != null && !t.Destroyed && t.def != ThingDefOf.Silver)
                .GroupBy(t => (t.def, t.Stuff))
                .Select(k => new { first = k.OrderByDescending(t => t.MarketValue).First(), count = k.Sum(t => t.stackCount), worth = k.Sum(t => t.MarketValue * t.stackCount) })
                .OrderByDescending(k => k.worth);
            foreach (var k in kinds)
            {
                if (g.goods.Count >= GroupPageMath.GoodsShown)
                {
                    g.moreGoods = true;
                    break;
                }
                g.goods.Add(new GroupGood { thing = k.first, count = k.count });
            }
        }

        private static void Night(GroupPage g, Pawn first)
        {
            if (first == null || !NpcNights.On) return;
            var n = NpcNights.NightOf(first);
            if (n == null || n.packing) return;
            foreach (var b in n.beds)
            {
                if (b?.sleeper == null || b.sleeper.Dead) continue;
                bool rented = b.form == NightForm.GuestBed;
                var thing = rented ? b.guestBed : b.thing;
                if (thing == null || !thing.Spawned) continue;
                g.beds.Add(new GroupBed { def = thing.def, stuff = thing.Stuff, sleeper = b.sleeper, partner = b.partner, rented = rented, paid = b.paid, fee = b.fee });
            }
            if (n.fire != null && n.fire.Spawned)
            {
                g.fire = n.fire;
                g.fireWatch = n.watch.FirstOrDefault(p => p != null && p.Spawned && NpcNights.OnFireWatch(p));
            }
        }

        // ---------------- The stay's moments ----------------

        private static void Moments(GroupPage g, Camp camp, List<NpcStay> stays)
        {
            int now = Now;
            int came = camp != null ? camp.arrivedTick >= 0 ? camp.arrivedTick : camp.startTick : stays.Count > 0 ? stays.Min(s => s.arrived) : -1;
            var book = StayMomentBook.Instance;
            long today = GroupPageMath.DayOf(Local(g.map, now));
            if (book != null)
            {
                // The game's letter of their coming can be an hour or two older than the stay Rimfolk saw begin.
                foreach (var m in book.Of(g.key, came >= 0 ? came - GroupPageMath.LetterBeforeStayTicks : 0))
                {
                    if (g.moments.Count >= GroupPageMath.MomentsShown) break;
                    g.moments.Add(new GroupMomentRow { text = m.text, tip = m.tip, tone = m.tone, when = When(g.map, m.tick, today) });
                    if (came >= 0 && m.tick < came) came = m.tick;
                }
            }
            if (came >= 0)
                g.moments.Add(new GroupMomentRow
                {
                    text = (camp != null ? "CC_GroupPage_CameCamp" : "CC_GroupPage_Came").Translate().Resolve(), tone = MomentTone.Neutral, arrival = true,
                    when = When(g.map, came, today)
                });
        }

        /// <summary>When a moment was, in words: today or how many days ago, and the part of the day.</summary>
        private static string When(Map map, int tick, long today)
        {
            long local = Local(map, tick);
            int ago = GroupPageMath.DaysAgo(today, GroupPageMath.DayOf(local));
            string part = ("CC_GroupPage_Part_" + GroupPageMath.PartOf(GroupPageMath.HourOf(local))).Translate().Resolve();
            string day = ago == 0 ? "CC_GroupPage_Today".Translate().Resolve() : ago == 1 ? "CC_GroupPage_Yesterday".Translate().Resolve()
                : "CC_GroupPage_DaysAgo".Translate(ago.Named("DAYS")).Resolve();
            return "CC_GroupPage_When".Translate(day.Named("DAY"), part.Named("PART")).Resolve();
        }
    }
}
