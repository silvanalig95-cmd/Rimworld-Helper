using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>How a world event's place can be shown (the World events page's "Show on the map", the region map).</summary>
    public enum EventPlaceShow
    {
        /// <summary>No place of its own: it happens among its people, wherever they are. Said in words only.</summary>
        None,
        /// <summary>Its place is gone from the world (a town abandoned or taken). Said in words only.</summary>
        Gone,
        /// <summary>On the region map as drawn: the map centres on it and marks it.</summary>
        OnMap,
        /// <summary>On the same ground but past the drawn map: an arrow at the map's edge points to it, and words say where.</summary>
        Beyond,
        /// <summary>On another layer of the world (in orbit, under the ground). Said in words only.</summary>
        Elsewhere
    }

    /// <summary>How long a running world event may still last, in words without numbers (no countdowns in text).</summary>
    public enum EventLasting
    {
        /// <summary>It is drawing to its end (an answer brought the end near, or little of its time is left).</summary>
        NearEnd,
        /// <summary>It may last some days more.</summary>
        SomeDays,
        /// <summary>It may go on a while yet.</summary>
        AWhile,
        /// <summary>Its time is up, but it ends only once the colonist it sent to a far town is home.</summary>
        WaitsForErrand
    }

    /// <summary>A running world event at a glance, as the pill on its card's head says it (never a time left).</summary>
    public enum EventStatus
    {
        /// <summary>A question of it waits on the letter stack for the colony's answer.</summary>
        Waiting,
        /// <summary>It runs, and nothing waits on the colony.</summary>
        UnderWay,
        /// <summary>It is drawing to its end.</summary>
        NearEnd,
        /// <summary>Its time is up, but it ends only once the colonist it sent to a far town is home.</summary>
        Away
    }

    /// <summary>
    /// What kind of world event it is, for the glyph on its card (Tools/make_icons.py, "Wev..."): read from the def's own
    /// kind, the word that keeps two of a kind from running together.
    /// </summary>
    public enum EventGroup
    {
        Other,
        /// <summary>Wars, raids, feuds, risings, levies and sellswords.</summary>
        Strife,
        /// <summary>Sickness, hunger, drought, fire, flood, hard winters and want.</summary>
        Hardship,
        /// <summary>Trade, fairs, rushes, goods on the move.</summary>
        Trade,
        /// <summary>Roads, bridges and passes, and people on them.</summary>
        Roads,
        /// <summary>The peoples' own affairs: courts, heads, towns, gatherings, games, mourning.</summary>
        Affairs,
        /// <summary>Faiths, new ways, rites, the dead.</summary>
        Faith,
        /// <summary>The land and the sky: comets, wrecks, herds, harvests, wonders.</summary>
        Land
    }

    /// <summary>The colony's part in a world event that is over, for the glyph at the head of its row.</summary>
    public enum EndedPart
    {
        /// <summary>The colony helped, and its people remember it.</summary>
        Helped,
        /// <summary>The colony took part.</summary>
        TookPart,
        /// <summary>The colony kept out of it.</summary>
        KeptOut
    }

    /// <summary>
    /// The World events page's rules (UI/Region/WorldEventsView.cs, World/WorldSituationsPanel.cs), free of game types so
    /// Tools/Tests can check them: how a place can be shown, how long an event may last in words, its days, the steps it
    /// keeps (what came of it while it ran), the words of its start letter, which of its endings the colony can know of,
    /// and where on the map's edge an arrow points to a place beyond the drawn map. For the page's pictures: a running
    /// event's status and how far along it is in words, its kind, what each step and ending changed as chips, the colony's
    /// goods and silver an answer moved, the line of what happened (an answer under its question, the newest shown), the
    /// small sketch of where it lies, and the ended ones grouped by season with the colony's part.
    /// </summary>
    public static class WorldEventsMath
    {
        /// <summary>The steps a running world event keeps (its letters, messages and the colony's answers), the newest kept.</summary>
        public const int MaxSteps = 16;

        /// <summary>A step's words kept whole up to this many letters; a longer text keeps its first sentence.</summary>
        public const int StepChars = 320;

        public const int DayTicks = 60000;

        /// <summary>Under this many days left it is near its end; under <see cref="AWhileDays"/> it may last some days more.</summary>
        public const float NearDays = 1.5f, AWhileDays = 7f;

        /// <summary>The day of the game a tick falls on, as the History page numbers days ("Day 34").</summary>
        public static int DayOf(int tick) => Math.Max(0, tick) / DayTicks + 1;

        /// <summary>Whole days from a tick to now (never below none).</summary>
        public static int DaysSince(int now, int tick) => Math.Max(0, now - tick) / DayTicks;

        /// <summary>
        /// How a place can be shown: none when the event has no place; gone when it no longer exists; on another layer of the
        /// world when it isn't on the ground the region map is drawn for; on the map when the drawn map holds it, else beyond it.
        /// </summary>
        public static EventPlaceShow PlaceShow(bool hasPlace, bool exists, bool sameLayer, bool onDrawnMap)
        {
            if (!hasPlace) return EventPlaceShow.None;
            if (!exists) return EventPlaceShow.Gone;
            if (!sameLayer) return EventPlaceShow.Elsewhere;
            return onDrawnMap ? EventPlaceShow.OnMap : EventPlaceShow.Beyond;
        }

        /// <summary>"Show on the map" is offered for a place the region map can show: on it, or beyond it with an arrow at its edge.</summary>
        public static bool CanShow(EventPlaceShow s) => s == EventPlaceShow.OnMap || s == EventPlaceShow.Beyond;

        /// <summary>
        /// How long it may still last, in words: waiting for the colonist it sent when its time is up and they are away; near
        /// its end when an answer set its end or little time is left; some days more; or a while yet.
        /// </summary>
        public static EventLasting Lasting(int ticksLeft, bool endSet, bool errandOut)
        {
            if (ticksLeft <= 0 && errandOut) return EventLasting.WaitsForErrand;
            float days = Math.Max(0, ticksLeft) / (float)DayTicks;
            if (endSet || days < NearDays) return EventLasting.NearEnd;
            return days < AWhileDays ? EventLasting.SomeDays : EventLasting.AWhile;
        }

        /// <summary>Adds a step at the end, dropping the oldest past <paramref name="max"/>.</summary>
        public static void Keep<T>(List<T> steps, T step, int max = MaxSteps)
        {
            if (steps == null || step == null) return;
            steps.Add(step);
            while (steps.Count > Math.Max(1, max)) steps.RemoveAt(0);
        }

        /// <summary>
        /// A step's words: the text whole when it is short, else its first sentence (cut at a word past
        /// <paramref name="max"/> with "..." when even that is long). Paragraphs run together.
        /// </summary>
        public static string Short(string text, int max = StepChars)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string t = text.Replace("\r", "").Replace("\n\n", " ").Replace('\n', ' ').Trim();
            if (t.Length <= max) return t;
            int cut = -1;
            for (int i = 0; i < t.Length - 1; i++)
                if ((t[i] == '.' || t[i] == '?' || t[i] == '!') && t[i + 1] == ' ')
                {
                    cut = i;
                    break;
                }
            if (cut > 0 && cut < max) return t.Substring(0, cut + 1);
            int space = t.LastIndexOf(' ', Math.Min(max, t.Length - 1));
            return (space > 0 ? t.Substring(0, space) : t.Substring(0, max)).TrimEnd(',', ';', ':') + "...";
        }

        /// <summary>
        /// What a world event is about, from its start letter as the game keeps it: the letter's words without the closing
        /// paragraph that begins with <paramref name="forColony"/> ("For the colony:"), which the page shows on its own.
        /// </summary>
        public static string AboutFromLetter(string letterText, string forColony)
        {
            if (string.IsNullOrEmpty(letterText)) return null;
            string t = letterText.Replace("\r", "");
            if (!string.IsNullOrEmpty(forColony))
            {
                int at = t.LastIndexOf("\n\n" + forColony, StringComparison.Ordinal);
                if (at >= 0) t = t.Substring(0, at);
                else if (t.StartsWith(forColony, StringComparison.Ordinal)) return null;
            }
            t = t.Trim();
            return t.Length == 0 ? null : t;
        }

        /// <summary>
        /// One of a world event's endings the colony can know of: every flag it needs is one its answers set
        /// (<paramref name="answerFlags"/>) and set now; and no flag of the answers it forbids is set now. Flags the event
        /// keeps to itself (whether a raft will break) are never read, so the page tells no more than the colony knows.
        /// </summary>
        public static bool EndingKnown(IList<string> requires, IList<string> forbids, ICollection<string> answerFlags, ICollection<string> flagsNow)
        {
            if (requires != null)
                foreach (var f in requires)
                    if (answerFlags == null || !answerFlags.Contains(f) || flagsNow == null || !flagsNow.Contains(f))
                        return false;
            if (forbids != null)
                foreach (var f in forbids)
                    if (answerFlags != null && answerFlags.Contains(f) && flagsNow != null && flagsNow.Contains(f))
                        return false;
            return true;
        }

        /// <summary>A tick within a running or ended event's days (an answer of the History's that is this event's).</summary>
        public static bool Within(int tick, int start, int end) => tick >= start && (end < 0 || tick <= end);

        /// <summary>
        /// Where an arrow sits at the edge of a view <paramref name="w"/> by <paramref name="h"/>, kept
        /// <paramref name="inset"/> in from it, pointing from the view's middle toward a point (<paramref name="dx"/>,
        /// <paramref name="dy"/> from the middle, y down): on the ray from the middle, where it meets the inset edge. With no
        /// direction it is the middle.
        /// </summary>
        public static void EdgePoint(double w, double h, double dx, double dy, double inset, out double x, out double y)
        {
            double hw = Math.Max(0, w / 2 - inset), hh = Math.Max(0, h / 2 - inset);
            double ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax < 1e-9 && ay < 1e-9)
            {
                x = w / 2;
                y = h / 2;
                return;
            }
            double t = Math.Min(ax < 1e-9 ? double.MaxValue : hw / ax, ay < 1e-9 ? double.MaxValue : hh / ay);
            x = w / 2 + dx * t;
            y = h / 2 + dy * t;
        }

        /// <summary>
        /// The reach (in steps of <paramref name="step"/>, within <paramref name="least"/> and <paramref name="most"/>) at which
        /// the region map shows a place <paramref name="tiles"/> from home, or -1 when even the most can't.
        /// </summary>
        public static int ReachFor(double tiles, int least, int most, int step)
        {
            if (double.IsNaN(tiles) || tiles < 0) return -1;
            int s = Math.Max(1, step);
            int need = (int)Math.Ceiling(tiles / s) * s;
            if (need < least) need = least;
            return need <= most ? need : -1;
        }

        /// <summary>How the colony's part reads: none yet, once, or more (its help counted).</summary>
        public static string PartKey(int help) => help <= 0 ? "None" : help == 1 ? "Once" : "More";

        /// <summary>The eight ways round, as the world events' words name them (CC_WS_Dir_...), north first and clockwise.</summary>
        public static readonly string[] Dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        /// <summary>Which way a point lies from home on the flat map (x east, y north): one of <see cref="Dirs"/>; north for home itself.</summary>
        public static string Dir8(double x, double y)
        {
            if (Math.Abs(x) < 1e-9 && Math.Abs(y) < 1e-9) return Dirs[0];
            double deg = Math.Atan2(x, y) * 180.0 / Math.PI;
            if (deg < 0) deg += 360.0;
            return Dirs[(int)Math.Floor((deg + 22.5) / 45.0) % 8];
        }

        /// <summary>
        /// Whether an ending fits the colony's part: -1 never now (the part is past its most), 1 only with (more of) the
        /// colony's help (the part is under its least), 0 as things stand.
        /// </summary>
        public static int EndingHelp(int minHelp, int maxHelp, int help)
        {
            if (help > maxHelp) return -1;
            return help < minHelp ? 1 : 0;
        }

        /// <summary>The most endings a card lists under "How it may end".</summary>
        public const int MaxEndings = 4;

        /// <summary>
        /// The endings to list for a running world event, in their order, as its time running out would pick: each one the
        /// colony can know of (<paramref name="known"/>) that its part allows (<paramref name="help"/>: -1, 0 or 1, as
        /// <see cref="EndingHelp"/>), up to and with the first that fits as things stand and always comes
        /// (<paramref name="sure"/>, no chance against it): the ones after it can't come unless something changes.
        /// </summary>
        public static List<int> EndingsToShow(int count, Func<int, bool> known, Func<int, int> help, Func<int, bool> sure, int max = MaxEndings)
        {
            var list = new List<int>();
            for (int i = 0; i < count && list.Count < max; i++)
            {
                if (known != null && !known(i)) continue;
                int h = help == null ? 0 : help(i);
                if (h < 0) continue;
                list.Add(i);
                if (h == 0 && (sure == null || sure(i))) break;
            }
            return list;
        }

        /// <summary>
        /// An ending's line for an event that ended before its words were kept: its name, place and people put in, or null
        /// when it needs anything else ({X_nameDef}, {COUNT}) the record no longer has.
        /// </summary>
        public static string FillBasic(string line, string name, string place, string people)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string t = line;
            if (!string.IsNullOrEmpty(name)) t = t.Replace("{NAME}", name);
            if (!string.IsNullOrEmpty(place)) t = t.Replace("{PLACE}", place);
            if (!string.IsNullOrEmpty(people)) t = t.Replace("{FACTION}", people);
            return t.IndexOf('{') >= 0 ? null : t;
        }

        // ---------------- At a glance ----------------

        /// <summary>The pill on a running event's head: waiting on the colony first, then the colonist away, near its end, under way.</summary>
        public static EventStatus Status(bool waiting, EventLasting lasting)
        {
            if (waiting) return EventStatus.Waiting;
            if (lasting == EventLasting.WaitsForErrand) return EventStatus.Away;
            return lasting == EventLasting.NearEnd ? EventStatus.NearEnd : EventStatus.UnderWay;
        }

        /// <summary>The words of how far along it is (CC_WEv_Phase_...), in order: begun, a while yet, some days more, near its end. No numbers.</summary>
        public static readonly string[] Phases = { "Began", "AWhile", "SomeDays", "NearEnd" };

        /// <summary>Which of <see cref="Phases"/> it is at: a while yet, some days more, or near its end (waiting for the one away counts as near).</summary>
        public static int Phase(EventLasting lasting) => lasting == EventLasting.AWhile ? 1 : lasting == EventLasting.SomeDays ? 2 : 3;

        private static readonly Dictionary<string, EventGroup> groups = Groups(
            (EventGroup.Strife, "war son townraid feud rising levy sellswords arms beacons roads ransom"),
            (EventGroup.Hardship, "sickness hunger drought fire water weather winterkill wolves rats minefall lowwater hearths wells dancing scarcity missing seedcorn"),
            (EventGroup.Trade, "trade rafts fair frostfair rush seam clip drove hiring embargo toll pressing coin"),
            (EventGroup.Roads, "road bridge bogroad dustroad mud pass ice trek exile expedition giftroad orbit"),
            (EventGroup.Affairs, "court head moot peace pardon law town mourning jubilee games songs claims build rebuild healer"),
            (EventGroup.Faith, "faith creed newway godaway dead sky burial"),
            (EventGroup.Land, "comet stars wreck springs fruiting herbyear lambing clearing whale beast herds harvest gameyear ruins legend run"));

        private static Dictionary<string, EventGroup> Groups(params (EventGroup group, string kinds)[] list)
        {
            var d = new Dictionary<string, EventGroup>(StringComparer.Ordinal);
            foreach (var (group, kinds) in list)
                foreach (var k in kinds.Split(' '))
                    d[k] = group;
            return d;
        }

        /// <summary>The kind of world event a def's kind is (its glyph); Other for a kind not listed (a newer def, another mod's).</summary>
        public static EventGroup GroupOf(string kind) => kind != null && groups.TryGetValue(kind, out var g) ? g : EventGroup.Other;

        /// <summary>Whether a def's kind is one of the listed ones (the tests check every def's).</summary>
        public static bool Grouped(string kind) => kind != null && groups.ContainsKey(kind);

        /// <summary>The colony's part in one that is over: helped (its people remember it), took part, or kept out.</summary>
        public static EndedPart PartOf(bool helped, bool hasPeople, int help) =>
            helped && hasPeople ? EndedPart.Helped : help > 0 ? EndedPart.TookPart : EndedPart.KeptOut;

        // ---------------- What it changed, as chips ----------------

        /// <summary>
        /// The things a step or an ending changed, one each, from the words they were joined in ("+1 goodwill with the
        /// Lanterns and +2 prosperity at Itla Lodge"; "a, b and c"): each one begins with its signed amount, so it is cut only
        /// before a sign and a digit, and a name with "and" in it stays whole.
        /// </summary>
        public static List<string> SplitMoved(string moved, string and = "and")
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(moved)) return list;
            string[] separators = string.IsNullOrEmpty(and) ? new[] { ", " } : new[] { ", " + and + " ", ", ", " " + and + " " };
            int start = 0;
            for (int i = 0; i < moved.Length; i++)
            {
                int cut = SeparatorAt(moved, i, separators);
                if (cut <= 0 || i + cut + 1 >= moved.Length || !IsSign(moved[i + cut]) || !char.IsDigit(moved[i + cut + 1])) continue;
                Add(list, moved.Substring(start, i - start));
                start = i + cut;
                i += cut - 1;
            }
            Add(list, moved.Substring(start));
            return list;
        }

        /// <summary>How long the joining words at <paramref name="i"/> are (", and ", ", ", " and "), or 0.</summary>
        private static int SeparatorAt(string s, int i, string[] separators)
        {
            foreach (var sep in separators)
                if (string.CompareOrdinal(s, i, sep, 0, sep.Length) == 0)
                    return sep.Length;
            return 0;
        }

        private static bool IsSign(char c) => c == '+' || c == '-' || c == '−';

        private static void Add(List<string> list, string item)
        {
            item = item?.Trim().TrimEnd('.');
            if (!string.IsNullOrEmpty(item)) list.Add(item);
        }

        /// <summary>Up (+1), down (-1) or neither (0), by the sign a chip's words begin with.</summary>
        public static int SignOf(string item)
        {
            if (string.IsNullOrEmpty(item)) return 0;
            char c = item.TrimStart()[0];
            return c == '+' ? 1 : IsSign(c) ? -1 : 0;
        }

        /// <summary>One of the colony's goods an answer moved, as kept: "+100 wood", "-40 silver".</summary>
        public static string GaveItem(int amount, string label) => amount == 0 || string.IsNullOrEmpty(label) ? null : (amount > 0 ? "+" : "-") + Math.Abs(amount) + " " + label.Trim();

        /// <summary>A kept item read back: its signed amount and what it is. False for words that aren't one.</summary>
        public static bool ParseItem(string item, out int amount, out string label)
        {
            amount = 0;
            label = null;
            if (string.IsNullOrEmpty(item)) return false;
            string t = item.Trim();
            int space = t.IndexOf(' ');
            if (space < 2 || !IsSign(t[0])) return false;
            if (!int.TryParse(t.Substring(1, space - 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int n)) return false;
            amount = t[0] == '+' ? n : -n;
            label = t.Substring(space + 1).Trim();
            return label.Length > 0;
        }

        /// <summary>Items kept one to a line (a step's or an ended event's <c>gave</c>); null for none.</summary>
        public static string JoinItems(IEnumerable<string> items)
        {
            if (items == null) return null;
            var kept = new List<string>();
            foreach (var i in items)
                if (!string.IsNullOrEmpty(i))
                    kept.Add(i.Trim());
            return kept.Count == 0 ? null : string.Join("\n", kept);
        }

        /// <summary>The items of a kept line, in order.</summary>
        public static List<string> SplitItems(string joined)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(joined)) return list;
            foreach (var part in joined.Split('\n'))
                Add(list, part);
            return list;
        }

        /// <summary>
        /// Goods and silver over a whole world event, added up by what they are (in the order first met), those that came
        /// to nothing left out: what the colony gave and got, for its row once it is over.
        /// </summary>
        public static List<string> Merge(IEnumerable<string> items)
        {
            var order = new List<string>();
            var sums = new Dictionary<string, int>(StringComparer.Ordinal);
            if (items != null)
                foreach (var i in items)
                {
                    if (!ParseItem(i, out int n, out string label)) continue;
                    if (!sums.ContainsKey(label))
                    {
                        sums[label] = 0;
                        order.Add(label);
                    }
                    sums[label] += n;
                }
            var list = new List<string>();
            foreach (var label in order)
            {
                string item = GaveItem(sums[label], label);
                if (item != null) list.Add(item);
            }
            return list;
        }

        // ---------------- What has happened, as a line ----------------

        /// <summary>The steps a card's line shows before "earlier" folds the rest away.</summary>
        public const int LineShown = 6;

        /// <summary>
        /// The colony's answer right after the question it answers: drawn under it on the line, its question not said twice.
        /// </summary>
        public static bool UnderQuestion(string prevBeat, bool prevAsked, bool prevAnswer, string beat, bool answer) =>
            answer && prevAsked && !prevAnswer && prevBeat != null && prevBeat == beat;

        /// <summary>
        /// The first step the line shows: all of them, or the newest <see cref="LineShown"/>; an answer is never shown without
        /// the question it hangs under (<paramref name="underQuestion"/>, by index).
        /// </summary>
        public static int FirstShown(int count, bool all, Func<int, bool> underQuestion, int shown = LineShown)
        {
            if (all || count <= shown) return 0;
            int first = Math.Max(0, count - Math.Max(1, shown));
            if (first > 0 && underQuestion != null && underQuestion(first)) first--;
            return first;
        }

        /// <summary>
        /// The question still waiting on the line: the newest step that asked, of the waiting letter's beat, with no answer
        /// of that beat after it; -1 for none.
        /// </summary>
        public static int OpenQuestion(IList<string> beats, IList<bool> asked, IList<bool> answers, string waitingBeat)
        {
            if (beats == null || asked == null || answers == null || string.IsNullOrEmpty(waitingBeat)) return -1;
            int n = Math.Min(beats.Count, Math.Min(asked.Count, answers.Count));
            for (int i = n - 1; i >= 0; i--)
            {
                if (beats[i] != waitingBeat) continue;
                if (answers[i]) return -1;
                if (asked[i]) return i;
            }
            return -1;
        }

        // ---------------- The sketch of where it lies ----------------

        /// <summary>
        /// Where a place sits in the small sketch on its card of the region map's square (<paramref name="size"/> wide, the
        /// map's edge <paramref name="inset"/> in), home in the middle and north up: (<paramref name="x"/> east,
        /// <paramref name="y"/> north) tiles from home, the map reaching <paramref name="half"/> tiles each way. On the map it
        /// is where the map has it; past the map, on its edge toward the place, as the map's own arrow. Returns whether it is on the map.
        /// </summary>
        public static bool SketchPoint(double x, double y, double half, double size, double inset, out double sx, out double sy)
        {
            double r = Math.Max(0, size / 2 - inset);
            if (half > 0 && Math.Abs(x) <= half && Math.Abs(y) <= half)
            {
                sx = size / 2 + x / half * r;
                sy = size / 2 - y / half * r;
                return true;
            }
            EdgePoint(size, size, x, -y, inset, out sx, out sy);
            return false;
        }

        // ---------------- The ended ones ----------------

        /// <summary>Over "lately": ended within a season of the game (fifteen days).</summary>
        public const int LatelyDays = 15;

        public static bool Lately(int now, int endTick) => endTick <= now && now - endTick <= LatelyDays * DayTicks;

        /// <summary>A season of a year, as one number for grouping (the year's four seasons in order).</summary>
        public static int SeasonKey(int year, int quadrum) => year * 4 + Math.Max(0, Math.Min(3, quadrum));

        /// <summary>Where each group of the ended ones begins, newest first as listed: a new group wherever the season changes.</summary>
        public static List<int> GroupStarts(IList<int> seasonKeys)
        {
            var starts = new List<int>();
            if (seasonKeys == null) return starts;
            for (int i = 0; i < seasonKeys.Count; i++)
                if (i == 0 || seasonKeys[i] != seasonKeys[i - 1])
                    starts.Add(i);
            return starts;
        }

        // ---------------- What it is about, folded ----------------

        /// <summary>What a folded card shows of what it is about, at most about this many letters.</summary>
        public const int LeadChars = 240;

        /// <summary>
        /// The start of what it is about for a folded card, or null when the whole is short enough to show: its first
        /// paragraph when that fits, else its sentences up to <paramref name="max"/>, else its words up to there with "...".
        /// </summary>
        public static string Lead(string text, int max = LeadChars)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string t = text.Replace("\r", "").Trim();
            if (t.Length <= max) return null;
            int para = t.IndexOf("\n\n", StringComparison.Ordinal);
            if (para > 0 && para <= max) return t.Substring(0, para).TrimEnd();
            int cut = -1;
            for (int i = 0; i < Math.Min(t.Length - 1, max); i++)
                if ((t[i] == '.' || t[i] == '?' || t[i] == '!') && (t[i + 1] == ' ' || t[i + 1] == '\n'))
                    cut = i;
            if (cut > 0) return t.Substring(0, cut + 1);
            int space = t.LastIndexOf(' ', Math.Min(max, t.Length - 1));
            return (space > 0 ? t.Substring(0, space) : t.Substring(0, max)).TrimEnd(',', ';', ':') + "...";
        }
    }
}
