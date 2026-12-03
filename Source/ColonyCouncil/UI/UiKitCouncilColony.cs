using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The council window's Council and Colony views' drawing helpers from their review for looks (the player's rule since 3
    /// December 2026, "Looks matter": the game's own pictures beside what they name; docs/ui-review/council-colony.md). A
    /// mark is what a day or a line is about as the player would know it: a person by their face (grey for the dead; a couple
    /// by both), else a picture of the game's (UiKitRegion.Picture: a thing's own icon, a people's icon in its colour, a
    /// faith's icon in its colour, the game's hunt, harvest, growing and caravan marks). A chronicle line's mark is found once
    /// for the line and kept; a day's with the calendar's rows, once a second. Rimfolk's own glyphs stay for Rimfolk's own
    /// ideas (the council, its customs, the gods, an ambition) and wherever the game has no picture.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class UiKitCouncilColony
    {
        // ================= The game's own marks =================

        /// <summary>The game's hunt, growing zone, harvest, tame and form-caravan marks (null where a version lacks one).</summary>
        public static readonly Texture2D HuntTex = Tex("UI/Designators/Hunt"), SowTex = Tex("UI/Designators/ZoneCreate_Growing"),
            HarvestTex = Tex("UI/Designators/Harvest"), TameTex = Tex("UI/Designators/Tame"), CaravanTex = Tex("UI/Commands/FormCaravan");

        private static Texture2D Tex(string path)
        {
            var t = ContentFinder<Texture2D>.Get(path, false);
            return t == BaseContent.BadTex ? null : t;
        }

        /// <summary>A mark of the game's, drawn in its own colours.</summary>
        public static UiKitRegion.Picture Of(Texture2D tex) => tex == null ? UiKitRegion.None : new UiKitRegion.Picture(tex, Color.white);

        private static ThingDef campfire, horseshoes;
        private static bool namedLooked;

        /// <summary>The campfire and the horseshoes pin, looked up once (a mod may take either away).</summary>
        private static void LookNamed()
        {
            if (namedLooked) return;
            namedLooked = true;
            campfire = DefDatabase<ThingDef>.GetNamedSilentFail("Campfire");
            horseshoes = DefDatabase<ThingDef>.GetNamedSilentFail("HorseshoesPin");
        }

        // ================= A mark =================

        /// <summary>What a day or a line is about: a person by their face (two for a couple), else a picture of the game's.</summary>
        public readonly struct Mark
        {
            public readonly Pawn pawn, second;
            public readonly UiKitRegion.Picture pic;
            /// <summary>What the picture names, on hover (a person's mark names them itself).</summary>
            public readonly string tip;

            public Mark(Pawn pawn, Pawn second = null)
            {
                this.pawn = pawn ?? second;
                this.second = pawn != null ? second : null;
                pic = UiKitRegion.None;
                tip = null;
            }

            public Mark(UiKitRegion.Picture pic, string tip = null)
            {
                pawn = second = null;
                this.pic = pic;
                this.tip = tip;
            }

            public bool Has => pawn != null && !pawn.Discarded || pic.Has;
        }

        public static readonly Mark None = default;

        /// <summary>
        /// Draws a mark in a square: a face ringed in <paramref name="ring"/> (the dead grey, as every portrait), a couple as two
        /// faces, one over the other's shoulder; else the game's picture in its own colours.
        /// </summary>
        public static void Draw(Rect r, Mark m, Color ring)
        {
            if (m.pawn != null && !m.pawn.Discarded)
            {
                if (m.pawn.RaceProps?.Humanlike != true)
                {
                    // An animal (the herd's leader, a companion, the watched beast): the game's own drawing of it, faded when dead.
                    if (Event.current.type == EventType.Repaint) Widgets.ThingIcon(r, m.pawn, m.pawn.Dead ? 0.5f : 1f);
                    return;
                }
                if (m.second != null && !m.second.Discarded)
                {
                    float s = Mathf.Round(r.width * 0.74f);
                    UiKit.Portrait(new Rect(r.xMax - s, r.yMax - s, s, s), m.second, ring, 1f, FaceTurn.Left);
                    UiKit.Portrait(new Rect(r.x, r.y, s, s), m.pawn, ring, 1f, FaceTurn.Right);
                    return;
                }
                UiKit.Portrait(r, m.pawn, ring);
                return;
            }
            UiKitRegion.Draw(r, m.pic);
        }

        /// <summary>
        /// A mark the player can point at: a person's shows their preview after a pause and opens their card on a click (a
        /// couple's, the first of them), anything else names what it is in its tooltip. Draws it, too.
        /// </summary>
        public static void DrawLinked(Rect r, Mark m, Color ring)
        {
            Draw(r, m, ring);
            if (m.pawn != null && !m.pawn.Discarded && m.pawn.RaceProps?.Humanlike != true)
            {
                // An animal names itself; the people's cards are for people.
                var a = m.pawn;
                TooltipHandler.TipRegion(r, () => a.LabelShortCap, a.thingIDNumber ^ 0x3C52);
                return;
            }
            if (m.pawn != null && !m.pawn.Discarded)
            {
                var who = ThingRefs.Of(m.pawn);
                if (who.IsNone) return;
                if (Mouse.IsOver(r)) Previews.Hover(who, r);
                if (Previews.Shown != who)
                {
                    var p = m.pawn;
                    var q = m.second;
                    TooltipHandler.TipRegion(r, () => q != null && !q.Discarded ? p.LabelShortCap + ", " + q.LabelShortCap : p.LabelShortCap, p.thingIDNumber ^ 0x3C51);
                }
                if (Widgets.ButtonInvisible(r, false))
                {
                    Cards.Click();
                    Cards.Open(who);
                }
                return;
            }
            // A thing names itself, as the game's own icons do.
            string tip = m.tip ?? m.pic.def?.LabelCap.ToString();
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        // ================= A line of the chronicle =================

        private static readonly Dictionary<ChronicleLine, Mark> lineMarks = new Dictionary<ChronicleLine, Mark>();
        private static readonly List<int> partyKinds = new List<int>();
        private static readonly List<Ref> parties = new List<Ref>();

        /// <summary>
        /// Who a line of the chronicle is about, found once for the line and kept: the colonist it is about by their face (one of
        /// the colony's now, else as the world's ledger keeps them), else the people it names by their icon in its colour; none
        /// for a season's summary, the colony's own people, a hidden people, or a line about no one.
        /// </summary>
        public static Mark MarkOf(ChronicleLine e, Dictionary<Ref, Pawn> colonists)
        {
            if (e == null || e.Summary) return None;
            if (lineMarks.TryGetValue(e, out var m)) return m;
            if (lineMarks.Count >= 3000) lineMarks.Clear();
            m = None;
            try
            {
                if (!e.about.IsNone)
                {
                    Pawn p = colonists != null && colonists.TryGetValue(e.about, out var c) ? c : WorldLedger.PawnOf(e.about);
                    if (p != null && !p.Discarded) m = new Mark(p);
                }
                if (!m.Has && e.entry != null)
                {
                    var f = PeopleOf(e.entry);
                    if (f != null) m = new Mark(UiKitRegion.Of(f), f.Name);
                }
            }
            catch (Exception ex)
            {
                CouncilLog.ErrorOnce("council window: a line's mark", ex);
                m = None;
            }
            lineMarks[e] = m;
            return m;
        }

        /// <summary>The people a history entry names (the first people among its place and parties, else a town's), never the colony's own or a hidden one.</summary>
        public static Faction PeopleOf(HistoryEntry e)
        {
            if (e == null) return null;
            partyKinds.Clear();
            parties.Clear();
            var player = Faction.OfPlayerSilentFail;
            var us = player != null ? Refs.Of(player) : Ref.None;
            void Add(Ref r)
            {
                if (r.IsNone) return;
                parties.Add(r);
                partyKinds.Add(r == us ? -1 : (int)r.kind);
            }
            Add(e.place);
            if (e.actors != null)
                foreach (var a in e.actors)
                    Add(a.who);
            int i = UiKitRegionMath.LeadParty(partyKinds, (int)RefKind.People, (int)RefKind.Town);
            if (i < 0) return null;
            var at = parties[i];
            var f = at.kind == RefKind.People ? Refs.Faction(at) : Refs.Town(at)?.Faction;
            return f == null || f.IsPlayer || f.Hidden ? null : f;
        }

        /// <summary>
        /// A line's face before its words, ringed in the line's colour, linked to the person's card; returns how far the words
        /// move (none without a mark).
        /// </summary>
        public static float LineMark(float x, float y, Mark m, Color ring)
        {
            if (!m.Has) return 0f;
            DrawLinked(new Rect(x, y, UiKitCouncilColonyMath.LineMark, UiKitCouncilColonyMath.LineMark), m, ring);
            return UiKitCouncilColonyMath.LineShift(true);
        }

        // ================= A day on the calendar =================

        /// <summary>
        /// A day's mark (UiKitCouncilColonyMath.DayPicture, then DayFallback): the person by their face (from
        /// <paramref name="people"/>, the colony's people and its dead by ThingID; a companion animal by its own), a couple by
        /// both, a battle by the enemy people's icon, a new crop or a camp's gift by its own icon, a foal or a great hunt's game
        /// by its kind, a faith's day by the faith, the harvest and a homecoming by the game's own marks, the first trade by the
        /// silver, the walls by a wall. None where the day is Rimfolk's own or nothing can be found: the page keeps its glyph.
        /// </summary>
        public static Mark DayMark(CalendarDay d, Dictionary<string, Pawn> people)
        {
            if (d == null) return None;
            try
            {
                string kind = d.kind.ToString();
                var m = DayMark(d, people, UiKitCouncilColonyMath.DayPicture(kind, d.way.ToString(), d.id));
                return m.Has ? m : DayMark(d, people, UiKitCouncilColonyMath.DayFallback(kind));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar: a day's picture", e);
                return None;
            }
        }

        private static Mark DayMark(CalendarDay d, Dictionary<string, Pawn> people, UiKitCouncilColonyMath.DaySource source)
        {
            switch (source)
            {
                case UiKitCouncilColonyMath.DaySource.Person:
                    return new Mark(PawnIn(people, d.pawnId));
                case UiKitCouncilColonyMath.DaySource.Couple:
                    return new Mark(PawnIn(people, d.pawnId), PawnIn(people, d.otherId));
                case UiKitCouncilColonyMath.DaySource.People:
                {
                    var f = FactionNamed(d.enemy);
                    return f == null ? None : new Mark(UiKitRegion.Of(f), f.Name);
                }
                case UiKitCouncilColonyMath.DaySource.Thing:
                {
                    var def = UiKitRegion.ThingByLabel(d.subject) ?? (d.subject.NullOrEmpty() ? null : UiKitRegion.ThingByLabel("raw " + d.subject));
                    return def == null ? None : new Mark(UiKitRegion.Of(def), def.LabelCap);
                }
                case UiKitCouncilColonyMath.DaySource.Race:
                {
                    var race = RaceNamed(d.subject);
                    return race == null ? None : new Mark(UiKitRegion.Of(race), race.LabelCap);
                }
                case UiKitCouncilColonyMath.DaySource.Faith:
                    return new Mark(FaithPicture(d.subject), d.subject);
                case UiKitCouncilColonyMath.DaySource.Harvest:
                    return new Mark(Of(HarvestTex));
                case UiKitCouncilColonyMath.DaySource.Hunt:
                    return new Mark(Of(HuntTex));
                case UiKitCouncilColonyMath.DaySource.Caravan:
                    return new Mark(Of(CaravanTex));
                case UiKitCouncilColonyMath.DaySource.Silver:
                    return new Mark(UiKitRegion.Of(ThingDefOf.Silver), ThingDefOf.Silver?.LabelCap);
                case UiKitCouncilColonyMath.DaySource.Wall:
                    return new Mark(UiKitRegion.Of(ThingDefOf.Wall), ThingDefOf.Wall?.LabelCap);
                default:
                    return None;
            }
        }

        private static Pawn PawnIn(Dictionary<string, Pawn> people, string id) =>
            id != null && people != null && people.TryGetValue(id, out var p) && p != null && !p.Discarded ? p : null;

        private static readonly Dictionary<string, Pawn> gone = new Dictionary<string, Pawn>();
        private static float goneAt = -999f;
        /// <summary>The game the dead were found in: ids come again in another game, so a new one looks afresh.</summary>
        private static Game goneGame;

        /// <summary>How long the dead and the departed found for the calendar are kept before they are looked for again, in seconds.</summary>
        private const float GoneFor = 30f;

        /// <summary>
        /// The people the days are about, by ThingID: the colony's own, wherever they are; for an id not among them (a death's
        /// day, a companion's, someone who left), the world's dead and living and the colony's graves, looked through at most
        /// twice a minute and only while a day needs it.
        /// </summary>
        public static Dictionary<string, Pawn> PeopleById(List<CalendarDay> days, Map map)
        {
            var found = new Dictionary<string, Pawn>();
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
                if (p != null) found[p.ThingID] = p;
            if (days == null) return found;
            bool missing = false;
            foreach (var d in days)
                if (d != null && (Missing(d.pawnId, found) || Missing(d.otherId, found)))
                {
                    missing = true;
                    break;
                }
            if (!missing) return found;
            try
            {
                if (Time.realtimeSinceStartup - goneAt > GoneFor || goneGame != Current.Game)
                {
                    goneAt = Time.realtimeSinceStartup;
                    goneGame = Current.Game;
                    gone.Clear();
                    foreach (var p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
                        if (p != null && !p.Discarded) gone[p.ThingID] = p;
                    if (map != null)
                        foreach (var g in map.listerBuildings.AllBuildingsColonistOfClass<Building_Grave>())
                            if (g?.Corpse?.InnerPawn is Pawn dead && !dead.Discarded) gone[dead.ThingID] = dead;
                }
                foreach (var d in days)
                {
                    if (d == null) continue;
                    if (Missing(d.pawnId, found) && gone.TryGetValue(d.pawnId, out var a)) found[d.pawnId] = a;
                    if (Missing(d.otherId, found) && gone.TryGetValue(d.otherId, out var b)) found[d.otherId] = b;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar: the days' people", e);
            }
            return found;
        }

        private static bool Missing(string id, Dictionary<string, Pawn> found) => !id.NullOrEmpty() && !found.ContainsKey(id);

        /// <summary>Whether two pictures are the same (a faith's day and its evening of faith): the second is left off.</summary>
        public static bool Same(UiKitRegion.Picture a, UiKitRegion.Picture b) => a.Has && b.Has && a.tex == b.tex && a.def == b.def;

        /// <summary>
        /// How a day is kept, as the game's picture (UiKitCouncilColonyMath.WayPicture): a feast by a fine meal, a remembrance by
        /// a grave, games by the horseshoes, a bonfire by the campfire, a hunt and a planting by the game's own marks, an evening
        /// of faith by its faith. None for the rest (the pill keeps its dot).
        /// </summary>
        public static UiKitRegion.Picture WayPicture(DayWay way, string faith)
        {
            try
            {
                LookNamed();
                switch (UiKitCouncilColonyMath.WayPicture(way.ToString()))
                {
                    case UiKitCouncilColonyMath.WaySource.Meal: return UiKitRegion.Of(ThingDefOf.MealFine);
                    case UiKitCouncilColonyMath.WaySource.Grave: return UiKitRegion.Of(ThingDefOf.Grave);
                    case UiKitCouncilColonyMath.WaySource.Games: return UiKitRegion.Of(horseshoes);
                    case UiKitCouncilColonyMath.WaySource.Fire: return UiKitRegion.Of(campfire);
                    case UiKitCouncilColonyMath.WaySource.Hunt: return Of(HuntTex);
                    case UiKitCouncilColonyMath.WaySource.Sow: return Of(SowTex);
                    case UiKitCouncilColonyMath.WaySource.Faith: return FaithPicture(faith);
                    default: return UiKitRegion.None;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("calendar: a way's picture", e);
                return UiKitRegion.None;
            }
        }

        /// <summary>
        /// A people by its name as the calendar keeps a battle's enemy: a people of the world by its name, else a hidden one by
        /// what its people are called (mechanoids, insects); null for beasts or a people gone.
        /// </summary>
        public static Faction FactionNamed(string name)
        {
            if (name.NullOrEmpty()) return null;
            var all = Find.FactionManager?.AllFactionsListForReading;
            if (all == null) return null;
            foreach (var f in all)
                if (f != null && !f.IsPlayer && f.Name == name)
                    return f;
            foreach (var f in all)
                if (f != null && !f.IsPlayer && f.Hidden && f.def?.pawnsPlural == name)
                    return f;
            return null;
        }

        /// <summary>A faith by its name, as its icon in its colour (none without Ideology or once the faith is gone).</summary>
        public static UiKitRegion.Picture FaithPicture(string name)
        {
            if (name.NullOrEmpty() || !ModsConfig.IdeologyActive) return UiKitRegion.None;
            var ideos = Find.IdeoManager?.IdeosListForReading;
            if (ideos == null) return UiKitRegion.None;
            foreach (var i in ideos)
                if (i != null && i.name == name)
                    return new UiKitRegion.Picture(i.Icon, i.Color);
            return UiKitRegion.None;
        }

        private static Dictionary<string, ThingDef> races;

        /// <summary>An animal's kind by its name ("muffalo"), as a foal's or a companion's day keeps it: its race, any mod's alike. Made once.</summary>
        public static ThingDef RaceNamed(string label)
        {
            if (label.NullOrEmpty()) return null;
            if (races == null)
            {
                races = new Dictionary<string, ThingDef>(StringComparer.OrdinalIgnoreCase);
                foreach (var k in DefDatabase<PawnKindDef>.AllDefsListForReading)
                    if (k?.race?.race != null && !k.label.NullOrEmpty() && !races.ContainsKey(k.label))
                        races[k.label] = k.race;
                foreach (var t in DefDatabase<ThingDef>.AllDefsListForReading)
                    if (t?.race != null && !t.label.NullOrEmpty() && !races.ContainsKey(t.label))
                        races[t.label] = t;
            }
            return races.TryGetValue(label.Trim(), out var r) ? r : null;
        }

        // ================= An ambition's goal =================

        /// <summary>
        /// What an ambition's goal is about, by the game's own picture (AmbitionGoal.Pictured: what was built for it, else what
        /// the colony would build or keep, any mod's thing alike); taming by the game's tame mark. None for a goal about no one
        /// thing (a mood, a skill, goodwill, a streak): the row keeps its checkbox and words.
        /// </summary>
        public static UiKitRegion.Picture GoalPicture(AmbitionGoal g, Map map)
        {
            if (g == null || map == null) return UiKitRegion.None;
            try
            {
                if (g is Goal_Animals) return Of(TameTex);
                return UiKitRegion.Of(g.Pictured(map));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ambition: a goal's picture", e);
                return UiKitRegion.None;
            }
        }

        // ================= A row of faces =================

        /// <summary>
        /// People as small portraits in a row, each ringed in its colour and named on hover, a click opening their card; as many
        /// as fit in <paramref name="width"/>, then how many more. Returns the width used.
        /// </summary>
        public static float Faces(float x, float y, float width, List<Pawn> pawns, List<Color> rings, float size = UiKitCouncilColonyMath.MeetingFace)
        {
            if (pawns == null || pawns.Count == 0) return 0f;
            const float gap = UiKitCouncilColonyMath.MeetingGap;
            float moreW = UiKit.KeptWidth("+99", GameFont.Tiny) + 6f;
            int fit = UiKitRegionMath.BandFits(pawns.Count, width, size, gap, moreW, out int more);
            float cx = x;
            for (int i = 0; i < fit; i++)
            {
                var p = pawns[i];
                if (p == null) continue;
                DrawLinked(new Rect(cx, y, size, size), new Mark(p), rings != null && i < rings.Count ? rings[i] : UiKit.Neutral);
                cx += size + gap;
            }
            if (more > 0)
            {
                UiKit.LabelFit(new Rect(cx, y, moreW, size), More(more), UiKit.Faint, GameFont.Tiny);
                cx += moreW;
            }
            return cx - x;
        }

        private static readonly string[] mores = new string[100];

        /// <summary>"+3": how many more than the row shows, made once for each count.</summary>
        private static string More(int n) => n >= 99 ? "+99" : mores[n] ??= "+" + n;

        /// <summary>The width a row of faces takes for <paramref name="count"/> people, up to <paramref name="width"/>.</summary>
        public static float FacesWidth(int count, float width, float size = UiKitCouncilColonyMath.MeetingFace)
        {
            if (count <= 0) return 0f;
            const float gap = UiKitCouncilColonyMath.MeetingGap;
            float moreW = UiKit.KeptWidth("+99", GameFont.Tiny) + 6f;
            int fit = UiKitRegionMath.BandFits(count, width, size, gap, moreW, out int more);
            return fit * (size + gap) + (more > 0 ? moreW : 0f);
        }
    }
}
