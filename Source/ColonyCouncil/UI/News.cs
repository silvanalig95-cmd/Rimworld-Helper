using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>What a piece of news is about: the heading it goes under in the evening's colony news.</summary>
    public enum NewsKind
    {
        /// <summary>The colonists' own lives: bonds, quirks, personal stories, dreams, names, birthdays.</summary>
        People,
        /// <summary>Everyday ailments, recoveries, convalescence, doctors' and midwives' good names.</summary>
        Health,
        /// <summary>The council and the home: wishes, decrees, ambitions, offices, the calendar and its traditions.</summary>
        Colony,
        /// <summary>Strangers, camps, missions, world events and the factions.</summary>
        World,
        /// <summary>The seasons, the weather and the animals.</summary>
        Land
    }

    /// <summary>Where Rimfolk's minor news goes (the "Colony news" setting).</summary>
    public enum NewsMode
    {
        /// <summary>A message for each, the moment it happens (how Rimfolk always did it).</summary>
        AsItHappens,
        /// <summary>Gathered into one "Colony news" letter in the evening (the default).</summary>
        Digest,
        /// <summary>No message: only a line in the message log of the History tab.</summary>
        Off
    }

    /// <summary>One piece of news: waiting for the evening, or kept in the letter that told it.</summary>
    public class NewsItem : IExposable
    {
        public string text;
        public NewsKind kind;
        /// <summary>Where it happened, or null.</summary>
        public LookTargets look;
        /// <summary>How it would have come as a message (its sound and colour).</summary>
        public MessageTypeDef type;
        /// <summary>
        /// A message or letter past the day's cap for its kind (UI/Tell.cs): it waits for the evening's letter whatever the
        /// "Colony news" setting, rather than coming at once or only to the History tab.
        /// </summary>
        public bool held;
        /// <summary>How much it matters (<see cref="TellWeight"/>), for the evening's letter to carry the weightiest first; older saves' lines are worth knowing.</summary>
        public int weight = TellWeight.Notable;
        /// <summary>One of the colony's letters written out in full that the message opens when clicked (Letters/LetterClick.cs), or -1. Not saved: only a message on screen has it.</summary>
        public int read = -1;

        public void ExposeData()
        {
            // A place on a map that's gone (a quest site left behind) can't be saved or gone to.
            if (Scribe.mode == LoadSaveMode.Saving && look?.targets != null)
                look.targets.RemoveAll(t => t.Map != null && !Find.Maps.Contains(t.Map));
            Scribe_Values.Look(ref text, "text");
            Scribe_Values.Look(ref kind, "kind", NewsKind.People);
            Scribe_Deep.Look(ref look, "look");
            Scribe_Defs.Look(ref type, "type");
            Scribe_Values.Look(ref held, "held");
            Scribe_Values.Look(ref weight, "weight", TellWeight.Notable);
        }
    }

    /// <summary>
    /// Where the smaller news of Rimfolk's many systems goes (quirks, personal stories, birthdays, health records,
    /// traditions, dreams, camps, moments, encounters, names...): a message the moment it happens, a line in the
    /// evening's "Colony news" letter (the default), or only the History tab's message log, by the "Colony news"
    /// setting. Decisions (dilemmas, petitions, wishes) and serious news (deaths, raids, serious illness, a camp
    /// arriving) don't come through here: they keep their own letters and messages. <see cref="Post"/> goes through
    /// <see cref="Tell.Minor"/>, Rimfolk's one voice to the player; the evening's letter also carries what Tell held back
    /// past a day's cap.
    /// </summary>
    public static class News
    {
        /// <summary>The most news kept waiting for the evening; past it, the oldest goes to the History tab's message log.</summary>
        public const int MaxWaiting = 40;

        /// <summary>The local hour the day's news comes in.</summary>
        public const int EveningHour = 18;

        public static readonly NewsKind[] Kinds = (NewsKind[])Enum.GetValues(typeof(NewsKind));

        public static NewsMode Mode => ColonyCouncilMod.Settings?.colonyNews ?? NewsMode.Digest;

        /// <summary>
        /// One piece of minor news. With an importance, the "How many messages" setting first decides whether it's told
        /// at all (as Notify.Message always did); without one it always is, as the plain messages always were. Through
        /// <see cref="Tell.Minor"/>, which also names the settlement once there's more than one colony.
        /// </summary>
        public static void Post(string text, LookTargets look, NewsKind kind, MessageTypeDef type = null, Importance? importance = null) =>
            Tell.Minor(kind, importance, null, text, look, type);

        /// <summary>
        /// A message on screen. Rimfolk's messages as they happen were never kept in the History tab. One about a letter of the
        /// colony's written out in full ends with how to read it, and while it is on screen a click opens it (Letters/LetterClick.cs).
        /// </summary>
        internal static void Show(NewsItem item, bool historical = false)
        {
            if (item.read >= 0)
            {
                Message letter = null;
                bool clickable = false;
                try
                {
                    letter = LetterClick.Make(item.text, item.read, item.type, item.look, out clickable);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("news: a letter's message", e);
                }
                if (letter != null)
                {
                    // "Click to read it" is the message's on screen: the History tab's log keeps the line without it (its log opens no letter).
                    Messages.Message(letter, historical && !clickable);
                    if (!clickable || !Messages.IsLive(letter)) return;
                    LetterClick.Shown(letter, item.read);
                    if (historical) Archive(item);
                    return;
                }
            }
            Messages.Message(item.text, item.look ?? LookTargets.Invalid, item.type ?? MessageTypeDefOf.NeutralEvent, historical);
        }

        /// <summary>Straight into the History tab's message log, as the game keeps its own messages, without showing it.</summary>
        internal static void Archive(NewsItem item) =>
            Find.Archive.Add(new Message(item.text, item.type ?? MessageTypeDefOf.NeutralEvent, item.look ?? LookTargets.Invalid));

        /// <summary>Bad news: a line that would have come with the game's negative or threat sound.</summary>
        public static bool BadNews(NewsItem item)
        {
            var t = item?.type;
            return t != null && (t == MessageTypeDefOf.NegativeEvent || t == MessageTypeDefOf.NegativeHealthEvent
                                 || t == MessageTypeDefOf.ThreatBig || t == MessageTypeDefOf.ThreatSmall || t == MessageTypeDefOf.PawnDeath);
        }

        public static string KindLabel(NewsKind k) => ("CC_News_Kind_" + k).Translate();

        public static Texture2D KindIcon(NewsKind k)
        {
            switch (k)
            {
                case NewsKind.People: return Icons.People;
                case NewsKind.Health: return Icons.CatHealth;
                case NewsKind.Colony: return Icons.Colony;
                case NewsKind.World: return Icons.World;
                default: return Icons.CatFood;
            }
        }

        /// <summary>The letter's text: the news under its headings, a line each (what the letter stack and History show).</summary>
        public static string LetterText(List<NewsItem> items)
        {
            var sb = new StringBuilder();
            foreach (var k in Kinds)
            {
                bool any = false;
                foreach (var i in items)
                {
                    if (i.kind != k) continue;
                    if (!any)
                    {
                        if (sb.Length > 0) sb.Append("\n\n");
                        sb.Append(KindLabel(k).CapitalizeFirst().Colorize(ColoredText.TipSectionTitleColor));
                        any = true;
                    }
                    sb.Append("\n  - ").Append(i.text);
                }
            }
            return sb.ToString();
        }

        /// <summary>The evening's letter; a single piece of news comes as a message instead.</summary>
        public static void Send(List<NewsItem> items)
        {
            if (items.NullOrEmpty()) return;
            if (items.Count == 1)
            {
                Show(items[0], true);
                return;
            }
            string label = "CC_News_Label".Translate();
            string text = LetterText(items);
            var def = DefDatabase<LetterDef>.GetNamedSilentFail("Council_NewsLetter");
            if (def != null && typeof(ChoiceLetter_News).IsAssignableFrom(def.letterClass))
            {
                var letter = (ChoiceLetter_News)LetterMaker.MakeLetter(label, text, def);
                letter.items = items;
                Find.LetterStack.ReceiveLetter(letter);
                return;
            }
            Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.NeutralEvent);
        }

        /// <summary>How many colony news letters are still on the letter stack.</summary>
        public static int Unread()
        {
            int n = 0;
            var stack = Find.LetterStack?.LettersListForReading;
            if (stack == null) return 0;
            foreach (var l in stack)
                if (l is ChoiceLetter_News)
                    n++;
            return n;
        }

        /// <summary>"Mark all read": every colony news letter off the letter stack (they stay in the History tab). Returns how many.</summary>
        public static int PutAllAway()
        {
            var stack = Find.LetterStack?.LettersListForReading;
            if (stack == null) return 0;
            var letters = new List<ChoiceLetter_News>();
            foreach (var l in stack)
                if (l is ChoiceLetter_News n && !n.ArchivedOnly)
                    letters.Add(n);
            foreach (var l in letters)
            {
                try
                {
                    l.PutAway();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("putting colony news away", e);
                }
            }
            return letters.Count;
        }

        /// <summary>A piece of news whose place can still be gone to: not gone from the world, not on a map that's gone.</summary>
        public static bool CanGo(NewsItem item)
        {
            if (item?.look == null || !item.look.IsValid) return false;
            var t = item.look.TryGetPrimaryTarget();
            if (!t.IsValid || t.HasThing && t.Thing.Destroyed) return false;
            if (t.Map != null && !Find.Maps.Contains(t.Map)) return false;
            return CameraJumper.CanJump(t);
        }

        [DebugAction("Rimfolk", "Colony news: send today's news now", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugSendNow()
        {
            var comp = NewsComponent.Instance;
            if (comp == null || comp.Waiting == 0)
            {
                Messages.Message("Colony news: nothing is waiting for the evening.", MessageTypeDefOf.SilentInput, false);
                return;
            }
            comp.SendNow();
        }
    }

    /// <summary>
    /// Keeps the day's minor news until the evening (saved with the game, so a save and load mid-day loses nothing) and
    /// sends it around six as one "Colony news" letter.
    /// If the setting moves away from the digest, what was waiting goes out at once the new way; what Tell held back past a
    /// day's cap (UI/Tell.cs) still comes in the evening, whatever the setting.
    /// </summary>
    public class NewsComponent : GameComponent
    {
        private List<NewsItem> waiting = new List<NewsItem>();

        /// <summary>The last local day (year * 60 + day of the year) whose evening has passed, so each day's news comes once.</summary>
        private int lastEvening = -1;

        public NewsComponent(Game game)
        {
        }

        public static NewsComponent Instance => Current.Game?.GetComponent<NewsComponent>();

        public int Waiting => waiting.Count;

        public void Add(NewsItem item)
        {
            if (item == null || item.text.NullOrEmpty()) return;
            // The same line twice in a day says nothing new.
            for (int i = 0; i < waiting.Count; i++)
                if (waiting[i].text == item.text)
                {
                    waiting[i].held |= item.held;
                    return;
                }
            waiting.Add(item);
            // Past the most kept, the oldest goes to the History tab's message log rather than nowhere.
            while (waiting.Count > News.MaxWaiting)
            {
                var oldest = waiting[0];
                waiting.RemoveAt(0);
                try
                {
                    if (Find.Archive != null) News.Archive(oldest);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("colony news: the oldest to the History tab", e);
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref waiting, "waiting", LookMode.Deep);
            Scribe_Values.Look(ref lastEvening, "lastEvening", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                waiting ??= new List<NewsItem>();
                waiting.RemoveAll(i => i == null || i.text.NullOrEmpty());
            }
        }

        public override void GameComponentTick()
        {
            // A few times an hour is plenty for "around six".
            if (!Sched.Every(Find.TickManager.TicksGame, Sched.RareTicks, Sched.RareNews)) return;
            using var clock = PassClock.Time(Pass.RareNews);
            try
            {
                Check();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("colony news evening", e);
                waiting.Clear();
            }
        }

        private void Check()
        {
            var mode = News.Mode;
            // Without the digest the smaller news goes out the setting's way; what Tell held past a day's cap still waits.
            if (mode != NewsMode.Digest && waiting.Count > 0) Flush(mode);
            if (mode != NewsMode.Digest && waiting.Count == 0) return;
            Clock(out int hour, out int day);
            if (hour < News.EveningHour || day == lastEvening) return;
            lastEvening = day;
            if (waiting.Count > 0) SendNow();
        }

        public void SendNow()
        {
            var day = waiting.ToList();
            waiting.Clear();
            // A busy colonist's lines come together as their day (Interplay/NewsDays.cs).
            var lines = NewsDays.Group(day);
            // The teller's evening (UI/TellMath.cs): less room the busier the day was, and the lines that matter most in it;
            // the lightest go to the History tab.
            var keep = TellMath.EveningKeep(lines.Select(i => TellMath.EveningScore(i.weight, i.held, (int)i.kind)).ToList(), Tell.EveningRoom);
            var letter = new List<NewsItem>();
            int quiet = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (keep[i])
                {
                    letter.Add(lines[i]);
                    continue;
                }
                try
                {
                    if (Find.Archive != null) News.Archive(lines[i]);
                    quiet++;
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("colony news: a light line to the History tab", e);
                }
            }
            // Only a day with something important or bad comes as a letter; a quiet day's lines go to the History tab.
            if (!TellMath.EveningLetter(ColonyCouncilMod.Settings?.newsOnlyWhenItMatters ?? true, letter.Select(i => (i.weight, News.BadNews(i)))))
            {
                foreach (var item in letter)
                {
                    try
                    {
                        if (Find.Archive != null) News.Archive(item);
                        quiet++;
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("colony news: a quiet day's line to the History tab", e);
                    }
                }
                Tell.NoteHistory(quiet);
                return;
            }
            Tell.NoteHistory(quiet);
            News.Send(letter);
        }

        /// <summary>The setting changed: what was waiting goes out the new way, except what Tell held past a day's cap.</summary>
        private void Flush(NewsMode mode)
        {
            var items = waiting.Where(i => !i.held).ToList();
            if (items.Count == 0) return;
            waiting.RemoveAll(i => !i.held);
            foreach (var i in items)
            {
                if (mode == NewsMode.Off && Find.Archive != null) News.Archive(i);
                else News.Show(i);
            }
        }

        /// <summary>The hour and day where the colony lives (else at the world's prime meridian).</summary>
        private static void Clock(out int hour, out int day)
        {
            var map = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
            if (map != null)
            {
                hour = GenLocalDate.HourOfDay(map);
                day = GenLocalDate.Year(map) * GenDate.DaysPerYear + GenLocalDate.DayOfYear(map);
                return;
            }
            long abs = Find.TickManager.TicksAbs;
            hour = GenDate.HourOfDay(abs, 0f);
            day = GenDate.Year(abs, 0f) * GenDate.DaysPerYear + GenDate.DayOfYear(abs, 0f);
        }
    }

    /// <summary>The evening's colony news. Opened, it shows the news under its headings, each line with a way to go there.</summary>
    public class ChoiceLetter_News : RimfolkLetter
    {
        public List<NewsItem> items = new List<NewsItem>();

        public override IEnumerable<DiaOption> Choices
        {
            get { yield return Option_Close; }
        }

        public override void OpenLetter()
        {
            if (items.NullOrEmpty())
            {
                base.OpenLetter();
                return;
            }
            Find.WindowStack.Add(new Dialog_News(this));
        }

        /// <summary>Read and put away: off the letter stack (it stays in the History tab), as the game's own Close does.</summary>
        public void PutAway()
        {
            if (!ArchivedOnly) Find.LetterStack.RemoveLetter(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref items, "newsItems", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                items ??= new List<NewsItem>();
                items.RemoveAll(i => i == null || i.text.NullOrEmpty());
            }
        }
    }

    /// <summary>
    /// The colony news, read: a heading for each kind of news and a line for each piece, with "Go there" where it has a
    /// place. In Rimfolk's frame (key "News"), the letter's title in the title bar (the letter itself stays the game's).
    /// </summary>
    public class Dialog_News : FramedWindow
    {
        private const float GoWidth = 84f;

        private readonly ChoiceLetter_News letter;
        private Vector2 scroll;
        private float viewHeight;
        private int unread;
        private float unreadAt = -1f;
        private string unreadLabel;
        // The dialog's fixed words, translated once when it opens rather than on every frame.
        private readonly string intro, closeLabel, goLabel, goTip, markTip;

        protected override string FrameTitle => letter.Label.CapitalizeFirst();

        protected override Texture2D FrameIcon => Icons.Chronicle;

        public Dialog_News(ChoiceLetter_News letter) : base("News")
        {
            this.letter = letter;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            doCloseX = true;
            intro = "CC_News_Intro".Translate();
            closeLabel = "CloseButton".Translate();
            goLabel = "CC_News_Go".Translate();
            goTip = "CC_News_GoTip".Translate();
            markTip = "CC_Week_MarkRead_Tip".Translate();
        }

        public override Vector2 InitialSize => new Vector2(640f, Mathf.Min(660f, UI.screenHeight - 40f));

        protected override void DoFramedContents(Rect inRect)
        {
            float y = TitleTop(inRect, FrameTitle, 30f, 38f, 36f);
            y += UiKit.Paragraph(inRect.x, y, inRect.width, intro, UiKit.Faint, GameFont.Tiny) + 6f;

            var outer = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - CloseButSize.y - 12f);
            var view = new Rect(0f, 0f, outer.width - 16f, Mathf.Max(viewHeight, outer.height - 1f));
            Widgets.BeginScrollView(outer, ref scroll, view);
            float cy = 0f;
            bool first = true;
            foreach (var k in News.Kinds)
            {
                bool any = false;
                foreach (var item in letter.items)
                {
                    if (item.kind != k) continue;
                    if (!any)
                    {
                        if (!first) cy += 8f;
                        cy += UiKit.SectionTitle(0f, cy, view.width, News.KindLabel(k).CapitalizeFirst(), News.KindIcon(k));
                        any = true;
                        first = false;
                    }
                    cy += Line(item, view.width, cy);
                }
            }
            viewHeight = cy;
            Widgets.EndScrollView();

            var close = new Rect(inRect.x + (inRect.width - CloseButSize.x) / 2f, inRect.yMax - CloseButSize.y, CloseButSize.x, CloseButSize.y);
            if (UiKit.Button(close, closeLabel))
            {
                letter.PutAway();
                Close();
            }
            // "Mark all read": when other evenings' news is still waiting on the stack too.
            if (unreadAt < 0f || Time.realtimeSinceStartup - unreadAt > 1f)
            {
                int n = News.Unread();
                if (n != unread || unreadLabel == null) unreadLabel = "CC_News_PutAllAway".Translate(n).Resolve();
                unread = n;
                unreadAt = Time.realtimeSinceStartup;
            }
            if (unread > 1)
            {
                var all = new Rect(inRect.x, inRect.yMax - CloseButSize.y, Mathf.Min(220f, close.x - inRect.x - 10f), CloseButSize.y);
                if (all.width >= 120f && UiKit.Button(all, unreadLabel))
                {
                    News.PutAllAway();
                    WeekPanel.Dirty();
                    Close();
                }
                TooltipHandler.TipRegion(all, markTip);
            }
        }

        /// <summary>Who or what each piece is about (a person, a thing, a place on the world), found once a piece.</summary>
        private readonly Dictionary<NewsItem, object> about = new Dictionary<NewsItem, object>();

        private object About(NewsItem item)
        {
            if (about.TryGetValue(item, out var o)) return o;
            o = null;
            try
            {
                var t = item.look?.TryGetPrimaryTarget() ?? GlobalTargetInfo.Invalid;
                if (t.HasThing && t.Thing != null) o = t.Thing;
                else if (t.HasWorldObject && t.WorldObject != null)
                {
                    var pic = UiKitRegion.Of(t.WorldObject);
                    if (pic.Has) o = pic;
                }
            }
            catch (Exception)
            {
                o = null;
            }
            about[item] = o;
            return o;
        }

        private const float PicSize = 24f;

        /// <summary>The picture of who or what a piece is about: a person's face, a thing as the game draws it, a place by its world icon.</summary>
        private static void Picture(Rect r, object o)
        {
            if (o is Pawn p) DialogsUi.Face(r, p);
            else if (o is Thing t) DialogsUi.ThingPicture(r, t);
            else if (o is UiKitRegion.Picture pic) UiKitRegion.Draw(r, pic);
        }

        /// <summary>One piece of news: who or what it is about by their picture, its line, and "Go there" when its place can still be gone to. Returns the height.</summary>
        private float Line(NewsItem item, float width, float y)
        {
            bool go = News.CanGo(item);
            var pic = About(item);
            float textX = pic != null ? 12f + PicSize + 6f : 12f;
            float textW = width - textX - (go ? GoWidth + 8f : 0f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(28f, Text.CalcHeight(item.text, textW) + 6f);
            var row = new Rect(0f, y, width, h);
            if (go && Mouse.IsOver(row))
            {
                Widgets.DrawHighlight(row);
                item.look.TryHighlight();
            }
            Widgets.DrawBoxSolid(new Rect(2f, y + 6f, 3f, h - 12f), Tint(item));
            if (pic != null) Picture(new Rect(12f, y + 3f, PicSize, PicSize), pic);
            Widgets.Label(new Rect(textX, y + 3f, textW, h - 3f), item.text);
            if (go)
            {
                var b = new Rect(width - GoWidth, y + (h - 24f) / 2f, GoWidth, 24f);
                if (UiKit.Button(b, goLabel))
                {
                    var target = item.look.TryGetPrimaryTarget();
                    Close();
                    CameraJumper.TryJumpAndSelect(target);
                }
                TooltipHandler.TipRegion(b, goTip);
            }
            return h + 2f;
        }

        /// <summary>A faint mark in the colour the message would have had: good news green, bad news red, the rest grey.</summary>
        private static Color Tint(NewsItem item)
        {
            if (item.type == MessageTypeDefOf.PositiveEvent) return UiKit.WithAlpha(UiKit.Good, 0.7f);
            if (item.type == MessageTypeDefOf.NegativeEvent || item.type == MessageTypeDefOf.NegativeHealthEvent) return UiKit.WithAlpha(UiKit.Bad, 0.7f);
            return UiKit.DividerColor;
        }
    }
}
