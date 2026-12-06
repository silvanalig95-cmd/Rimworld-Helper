using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>One moment of a group's stay as the colony was told it: when, the groups it was about, its words and its tone. Values only.</summary>
    public class StayMoment : IExposable
    {
        public const int NoGroup = int.MinValue;

        public int tick;
        /// <summary>The groups it was about (NpcMind.GroupKey: a camp by its id, any other group by its lord), up to three.</summary>
        public int a = NoGroup, b = NoGroup, c = NoGroup;
        public MomentTone tone;
        /// <summary>The line on the page (a message's words, a letter's title), and the letter's text for its tooltip (or null).</summary>
        public string text, tip;

        public bool About(int key) => key != NoGroup && (a == key || b == key || c == key);

        public void ExposeData()
        {
            Scribe_Values.Look(ref tick, "tick");
            Scribe_Values.Look(ref a, "a", NoGroup);
            Scribe_Values.Look(ref b, "b", NoGroup);
            Scribe_Values.Look(ref c, "c", NoGroup);
            Scribe_Values.Look(ref tone, "tone");
            Scribe_Values.Look(ref text, "text");
            Scribe_Values.Look(ref tip, "tip");
        }
    }

    /// <summary>
    /// What the colony was told of each group staying on its land (NPC mind 7, a group's page: "what happened between them
    /// and the colony or other groups this stay"): every message, line of the colony news, letter and question Rimfolk
    /// tells (UI/Tell.cs) that is about a group on a home map, by what it points at (one of them, their camp's ground), the
    /// names in it (one of them, their camp, their people) or the people a letter is from. Kept twenty days, the newest
    /// eighty (GroupPageMath.MaxMoments); shown on the group's page (UI/GroupPageView.cs) as the stay's timeline.
    /// </summary>
    public class StayMomentBook : GameComponent
    {
        public List<StayMoment> moments = new List<StayMoment>();

        private static Game cachedGame;
        private static StayMomentBook cached;

        public StayMomentBook(Game game)
        {
            StayMoments.Clear();
        }

        public static StayMomentBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<StayMomentBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        /// <summary>A moment kept: not the same words for the same group again within the hour; the old let go, the newest kept.</summary>
        public void Add(StayMoment m)
        {
            if (m == null || m.text.NullOrEmpty() || m.a == StayMoment.NoGroup) return;
            moments.RemoveAll(x => x == null || GroupPageMath.Stale(x.tick, m.tick));
            foreach (var x in moments)
                if (x.text == m.text && Math.Abs(m.tick - x.tick) < GroupPageMath.SameWithinTicks && x.About(m.a))
                    return;
            moments.Add(m);
            while (moments.Count > GroupPageMath.MaxMoments) moments.RemoveAt(0);
        }

        /// <summary>The moments about this group since a tick, the newest first.</summary>
        public List<StayMoment> Of(int key, int since)
        {
            var list = new List<StayMoment>();
            for (int i = moments.Count - 1; i >= 0; i--)
            {
                var m = moments[i];
                if (m != null && m.tick >= since && m.About(key)) list.Add(m);
            }
            // A letter that waited for its group comes in later than what followed it.
            list.Sort((x, y) => y.tick.CompareTo(x.tick));
            return list;
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) moments.RemoveAll(m => m == null || m.text.NullOrEmpty());
            Scribe_Collections.Look(ref moments, "moments", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                moments ??= new List<StayMoment>();
                moments.RemoveAll(m => m == null || m.text.NullOrEmpty());
            }
        }
    }

    /// <summary>
    /// Finds which groups on the colony's land a thing told is about (StayMomentBook), called by Tell for each message,
    /// line of news, letter and question. Rare (a few an hour), so it looks at every group on the map each time; nothing per tick.
    /// </summary>
    public static class StayMoments
    {
        /// <summary>A group staying on a home map, as the moments know it.</summary>
        private sealed class Here
        {
            public int key;
            public Faction faction;
            public Camp camp;
            public Map map;
            public readonly List<Pawn> people = new List<Pawn>();
        }

        /// <summary>One of the game's letters pointing at people who have no group yet (the game makes their group just after it).</summary>
        private sealed class Waiting
        {
            public int tick;
            public Map map;
            public string line, tip, all;
            public LookTargets look;
            public Faction faction;
            public MomentTone tone;
        }

        private static readonly List<Waiting> waiting = new List<Waiting>();

        /// <summary>Above zero while Rimfolk's own Tell hands a letter to the game: it is on the timeline already.</summary>
        internal static int telling;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>
        /// One of the game's own letters (a caravan or visitors come, a trade, a quest, a goodwill change): on the timeline of
        /// the group it is about, as Rimfolk's own letters are (the player, 6 December 2026: "Timeline can include the letter as
        /// well"). A letter pointing at people of another people who have no group yet waits a little for them.
        /// </summary>
        public static void GameLetter(Letter let)
        {
            if (let == null || telling > 0 || Current.ProgramState != ProgramState.Playing || Find.TickManager == null) return;
            string label = let.Label.Resolve();
            string text = (let as ChoiceLetter)?.Text.Resolve();
            if (label.NullOrEmpty() && text.NullOrEmpty()) return;
            string line = !label.NullOrEmpty() ? label : text;
            string tip = !label.NullOrEmpty() && !text.NullOrEmpty() ? GroupPageMath.Cut(text.StripTags(), GroupPageMath.TipMost) : null;
            string all = (label ?? "") + "\n" + (text ?? "");
            var look = let.lookTargets;
            var tone = GroupPageMath.ToneOfLetter(let.def?.defName, let is ChoiceLetter && !(let is StandardLetter));
            if (Note(null, line, tip, all, look, let.relatedFaction, tone, Now)) return;
            if (!PointsAtStrangers(look)) return;
            Retry();
            while (waiting.Count >= GroupPageMath.LettersWaiting) waiting.RemoveAt(0);
            waiting.Add(new Waiting { tick = Now, map = look.PrimaryTarget.Map, line = line, tip = tip, all = all, look = look, faction = let.relatedFaction, tone = tone });
        }

        /// <summary>The waiting letters put on the timeline of the group their people now belong to; those waited too long let go. Called on the hour and when a page is opened.</summary>
        public static void Retry()
        {
            if (waiting.Count == 0) return;
            int now = Now;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var w = waiting[i];
                if (w == null || now - w.tick > GroupPageMath.LetterWaitTicks || w.map == null || !Find.Maps.Contains(w.map))
                {
                    waiting.RemoveAt(i);
                    continue;
                }
                if (Note(w.map, w.line, w.tip, w.all, w.look, w.faction, w.tone, w.tick)) waiting.RemoveAt(i);
            }
        }

        /// <summary>A new game or a loaded one: nothing waits from the last.</summary>
        internal static void Clear() => waiting.Clear();

        /// <summary>It points at a person of another people (not at war with the colony) on a home map.</summary>
        private static bool PointsAtStrangers(LookTargets look)
        {
            if (look == null || !look.IsValid) return false;
            foreach (var t in look.targets)
                if (t.HasThing && t.Thing is Pawn p && p.Spawned && p.Map != null && p.Map.IsPlayerHome && p.RaceProps != null && p.RaceProps.Humanlike
                    && p.Faction != null && !p.Faction.IsPlayer && !p.Faction.HostileTo(Faction.OfPlayer))
                    return true;
            return false;
        }

        /// <summary>A message or a line of the colony news (UI/Tell.cs: Message, Minor).</summary>
        public static void Told(Map map, string text, LookTargets look, MessageTypeDef type)
        {
            if (text.NullOrEmpty()) return;
            Note(map, text, null, text, look, null, GroupPageMath.ToneOfMessage(type?.defName), Now);
        }

        /// <summary>A letter or a question (UI/Tell.cs: Letter, Ask): its title is the line, its text the tooltip.</summary>
        public static void Lettered(Map map, string label, string text, LookTargets look, Faction faction, LetterDef def, bool choice)
        {
            if (label.NullOrEmpty() && text.NullOrEmpty()) return;
            string line = !label.NullOrEmpty() ? label : text;
            string tip = !label.NullOrEmpty() && !text.NullOrEmpty() ? GroupPageMath.Cut(text.StripTags(), GroupPageMath.TipMost) : null;
            Note(map, line, tip, (label ?? "") + "\n" + (text ?? ""), look, faction, GroupPageMath.ToneOfLetter(def?.defName, choice), Now);
        }

        /// <summary>The moment kept for the groups it is about; false when it is about none of them (yet).</summary>
        private static bool Note(Map map, string line, string tip, string all, LookTargets look, Faction faction, MomentTone tone, int tick)
        {
            if (Current.ProgramState != ProgramState.Playing || Find.TickManager == null) return false;
            var book = StayMomentBook.Instance;
            if (book == null) return false;
            try
            {
                var keys = KeysFor(map, all, look, faction);
                if (keys.Count == 0) return false;
                var m = new StayMoment { tick = tick, tone = tone, text = GroupPageMath.Cut(line.StripTags().Trim(), GroupPageMath.LineMost), tip = tip };
                m.a = keys[0];
                if (keys.Count > 1) m.b = keys[1];
                if (keys.Count > 2) m.c = keys[2];
                book.Add(m);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a group's moments", e);
                return false;
            }
        }

        /// <summary>The groups the words, what they point at and the people they're from are about.</summary>
        private static List<int> KeysFor(Map map, string all, LookTargets look, Faction faction)
        {
            var keys = new List<int>();
            var maps = new List<Map>();
            var lookMap = look != null && look.IsValid ? look.PrimaryTarget.Map : null;
            if (map != null) maps.Add(map);
            else if (lookMap != null) maps.Add(lookMap);
            else maps.AddRange(Find.Maps.Where(m => m != null && m.IsPlayerHome));
            var groups = new List<Here>();
            foreach (var m in maps) groups.AddRange(GroupsOn(m));
            if (groups.Count == 0) return keys;
            void Add(int k)
            {
                if (!keys.Contains(k) && keys.Count < GroupPageMath.KeysMost) keys.Add(k);
            }
            // What it points at: one of them, or a place on a camp's ground.
            if (look != null && look.IsValid)
                foreach (var t in look.targets)
                {
                    if (t.HasThing && t.Thing is Pawn p)
                    {
                        var g = groups.FirstOrDefault(x => x.people.Contains(p));
                        if (g != null) Add(g.key);
                        continue;
                    }
                    var where = t.HasThing ? t.Thing.PositionHeld : t.Cell;
                    var on = t.HasThing ? t.Thing.MapHeld : t.Map;
                    if (!where.IsValid) continue;
                    foreach (var g in groups)
                        if (g.camp != null && g.map == on && g.camp.center.IsValid && where.InHorDistOf(g.camp.center, CampSite.CoreRadius + 6))
                            Add(g.key);
                }
            if (all.NullOrEmpty()) return keys;
            // Who it names: one of them (a name no colonist shares), their camp.
            var colonists = new HashSet<string>();
            foreach (var m in maps)
                foreach (var c in m.mapPawns.FreeColonists)
                    if (c?.LabelShort != null) colonists.Add(c.LabelShort);
            foreach (var g in groups)
            {
                foreach (var p in g.people)
                {
                    string name = p.LabelShort;
                    if (name.NullOrEmpty() || colonists.Contains(name) || !GroupPageMath.Mentions(all, name)) continue;
                    Add(g.key);
                    break;
                }
                if (g.camp != null && GroupPageMath.Mentions(all, g.camp.Label) && groups.Count(x => x.camp != null && x.camp.Label == g.camp.Label) == 1) Add(g.key);
            }
            // Their people, named or the letter's own: when only one group of that people is on the land.
            foreach (var f in groups.Select(g => g.faction).Where(f => f != null).Distinct())
            {
                if (f != faction && !GroupPageMath.Mentions(all, f.Name)) continue;
                var of = groups.Where(g => g.faction == f).ToList();
                if (of.Count == 1) Add(of[0].key);
            }
            return keys;
        }

        /// <summary>The groups staying on a home map: its camps at peace, and the other peoples' groups whose stay Rimfolk keeps (NpcMind).</summary>
        private static List<Here> GroupsOn(Map map)
        {
            var list = new List<Here>();
            if (map == null || !map.IsPlayerHome) return list;
            var campLords = new HashSet<Lord>();
            var tracker = CampTracker.Instance;
            if (tracker != null)
                foreach (var c in tracker.All)
                {
                    if (c == null || c.map != map || !c.Active || c.Hostile) continue;
                    var h = new Here { key = GroupPageView.CampKey(c), faction = c.faction, camp = c, map = map };
                    h.people.AddRange(c.members.Where(p => p != null && !p.Destroyed));
                    list.Add(h);
                    if (c.lord != null) campLords.Add(c.lord);
                }
            foreach (var lord in map.lordManager.lords)
            {
                if (lord == null || campLords.Contains(lord) || !GroupPageView.Visiting(lord)) continue;
                var h = new Here { key = lord.loadID, faction = lord.faction, map = map };
                h.people.AddRange(lord.ownedPawns.Where(p => p != null && p.RaceProps != null && p.RaceProps.Humanlike));
                if (h.people.Count > 0) list.Add(h);
            }
            return list;
        }
    }

    /// <summary>The game's own letters on the timeline of the group they are about (StayMoments.GameLetter).</summary>
    [HarmonyPatch(typeof(LetterStack), nameof(LetterStack.ReceiveLetter), new[] { typeof(Letter), typeof(string), typeof(int), typeof(bool) })]
    public static class Patch_StayMomentsLetter
    {
        public static void Postfix(Letter let)
        {
            try
            {
                StayMoments.GameLetter(let);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a group's moments: a letter", e);
            }
        }
    }
}
