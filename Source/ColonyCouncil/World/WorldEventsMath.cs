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

    /// <summary>
    /// The World events page's rules (UI/Region/WorldEventsView.cs, World/WorldSituationsPanel.cs), free of game types so
    /// Tools/Tests can check them: how a place can be shown, how long an event may last in words, its days, the steps it
    /// keeps (what came of it while it ran), the words of its start letter, which of its endings the colony can know of,
    /// and where on the map's edge an arrow points to a place beyond the drawn map.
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
    }
}
