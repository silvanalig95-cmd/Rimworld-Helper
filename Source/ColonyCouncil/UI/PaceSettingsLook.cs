using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How the pace settings look (Options, Rimfolk, How much happens; the player, 3 December 2026: "I really care a lot about
    /// visual representations"): beside each pace slider the game's own icon for what it sets, the letter the game sends
    /// with such an event in the colour of its kind (everyday events, threats, good, bad), the Quests tab's icon for the
    /// quests out on the world map and Odyssey's grav engine for the same with a gravship; and under the sliders a usual year
    /// as two bars, at these settings and as the game has it, good, neither, bad and threats in their colours and of one scale
    /// so they compare by length, with a chip for each kind's count (the game's own in brackets) and one for the quests out on
    /// the world map. The numbers are StoryPace.Year's; the sentence it gives is the tooltip. UiKit's tokens only.
    /// </summary>
    public static class PaceSettingsLook
    {
        private const float TitleH = 16f, BarH = 10f, BarGap = 4f, LabelW = 104f, CountW = 34f, ChipGap = 4f;

        /// <summary>Each kind's colour, by meaning: good green, neither faint, bad amber (the game's bad news), threats red, the world map's pale blue.</summary>
        private static Color GoodInk => UiKit.Good;
        private static Color NeitherInk => UiKit.WithAlpha(UiKit.Faint, 0.6f);
        private static Color BadInk => UiKit.Warn;
        private static Color ThreatInk => UiKit.Danger;
        private static Color AwayInk => UiKit.World;

        private static Texture2D LetterIcon(LetterDef def) => def?.Icon;

        /// <summary>The game's own icon beside a pace slider, and its colour; null for any other row.</summary>
        public static Texture2D Icon(string id, out Color tint)
        {
            tint = UiKit.Ink;
            try
            {
                switch (id)
                {
                    case "eventDensity":
                        return LetterIcon(LetterDefOf.NeutralEvent);
                    case "threatDensity":
                        tint = ThreatInk;
                        return LetterIcon(LetterDefOf.ThreatBig);
                    case "goodEvents":
                        tint = GoodInk;
                        return LetterIcon(LetterDefOf.PositiveEvent);
                    case "badEvents":
                        tint = BadInk;
                        return LetterIcon(LetterDefOf.NegativeEvent);
                    case "awayQuestShare":
                        tint = AwayInk;
                        return QuestsIcon;
                    case "awayQuestShareGravship":
                        // Odyssey's grav engine as the game draws it; the quests' icon without Odyssey (the row isn't drawn then).
                        var engine = ModsConfig.OdysseyActive ? ThingDefOf.GravEngine?.uiIcon : null;
                        if (engine != null && engine != BaseContent.BadTex)
                        {
                            tint = UiKit.Plain;
                            return engine;
                        }
                        tint = AwayInk;
                        return QuestsIcon;
                    default:
                        return null;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the pace settings' icons", e);
                return null;
            }
        }

        /// <summary>The game's Quests tab's icon, else Rimfolk's world.</summary>
        private static Texture2D QuestsIcon => MainButtonDefOf.Quests?.Icon ?? Icons.World;

        // ---------------- A usual year ----------------

        private struct Chip
        {
            public string label;
            public Texture2D icon;
            public Color color;
        }

        private static readonly List<Chip> chips = new List<Chip>();
        private static string chipsFor;
        private static readonly List<Rect> placed = new List<Rect>();
        private static (string words, int width) placedFor;

        /// <summary>The chips for the year in words, made again only when the year's numbers change.</summary>
        private static void Chips(EventPaceMath.Year now, EventPaceMath.Year game, string words)
        {
            if (chipsFor == words) return;
            chipsFor = words;
            chips.Clear();
            int S(float v) => EventPaceMath.Shown(v);
            chips.Add(new Chip { label = "CC_SetYear_Good".Translate(S(now.good).Named("COUNT"), S(game.good).Named("GAME")).Resolve(), icon = LetterIcon(LetterDefOf.PositiveEvent), color = GoodInk });
            chips.Add(new Chip
            {
                label = "CC_SetYear_Neither".Translate(S(EventPaceMath.Neither(now)).Named("COUNT"), S(EventPaceMath.Neither(game)).Named("GAME")).Resolve(),
                icon = LetterIcon(LetterDefOf.NeutralEvent), color = UiKit.Faint
            });
            chips.Add(new Chip { label = "CC_SetYear_Bad".Translate(S(now.bad).Named("COUNT"), S(game.bad).Named("GAME")).Resolve(), icon = LetterIcon(LetterDefOf.NegativeEvent), color = BadInk });
            chips.Add(new Chip
            {
                label = "CC_SetYear_Threats".Translate(S(now.threats).Named("COUNT"), S(game.threats).Named("GAME")).Resolve(), icon = LetterIcon(LetterDefOf.ThreatBig), color = ThreatInk
            });
            chips.Add(new Chip
            {
                label = "CC_SetYear_Away".Translate(S(now.away).Named("COUNT"), S(now.quests).Named("QUESTS"), S(game.away).Named("GAME"), S(game.quests).Named("GAMEQUESTS")).Resolve(),
                icon = QuestsIcon, color = AwayInk
            });
        }

        /// <summary>Where each chip goes in a width, rows as they fill; laid out again only when the words or the width change.</summary>
        private static float Place(string words, float width)
        {
            var key = (words, Mathf.RoundToInt(width));
            if (placedFor == key && placed.Count == chips.Count) return placed.Count == 0 ? 0f : placed[placed.Count - 1].yMax;
            placedFor = key;
            placed.Clear();
            float cx = 0f, cy = 0f, h = UiKit.PillHeight;
            foreach (var c in chips)
            {
                float w = Mathf.Min(UiKit.PillWidth(c.label, c.icon, c.color), width);
                if (cx > 0f && cx + w > width)
                {
                    cx = 0f;
                    cy += h + ChipGap;
                }
                placed.Add(new Rect(cx, cy, w, h));
                cx += w + ChipGap;
            }
            return placed.Count == 0 ? 0f : placed[placed.Count - 1].yMax;
        }

        /// <summary>The height the year takes under its row (none under any other): the title, the two bars and the chips.</summary>
        public static float YearHeight(string id, float width)
        {
            if (id != StoryPace.YearLineUnder || !StoryPace.Year(out var now, out var game, out var words)) return 0f;
            Chips(now, game, words);
            return 4f + TitleH + 2f * (BarH + BarGap) + 2f + Place(words, width) + 2f;
        }

        /// <summary>Draws the year under its row at <paramref name="y"/>, as tall as <see cref="YearHeight"/> said.</summary>
        public static void DrawYear(string id, float x, float y, float width, bool on)
        {
            if (id != StoryPace.YearLineUnder || !StoryPace.Year(out var now, out var game, out var words)) return;
            Chips(now, game, words);
            float top = y;
            y += 4f;
            UiKit.LabelFit(new Rect(x, y, width, TitleH), "CC_SetYear_Title".Translate(), on ? UiKit.Faint : UiKit.Dim, GameFont.Tiny);
            y += TitleH;
            float longest = Mathf.Max(EventPaceMath.Total(now), EventPaceMath.Total(game));
            YearBar(x, y, width, "CC_SetYear_Now".Translate(), now, longest, on);
            y += BarH + BarGap;
            YearBar(x, y, width, "CC_SetYear_Game".Translate(), game, longest, on);
            y += BarH + BarGap + 2f;
            Place(words, width);
            for (int i = 0; i < chips.Count && i < placed.Count; i++)
            {
                var r = placed[i];
                UiKit.Pill(x + r.x, y + r.y, chips[i].label, on ? chips[i].color : UiKit.Dim, chips[i].icon, null, r.width);
            }
            y += Place(words, width);
            TooltipHandler.TipRegion(new Rect(x, top, width, y - top), words);
        }

        /// <summary>One year's bar: its name, the four kinds end to end on a dark track of the longer year's length, and its total.</summary>
        private static void YearBar(float x, float y, float width, string name, EventPaceMath.Year year, float longest, bool on)
        {
            UiKit.LabelFit(new Rect(x, y - 3f, LabelW - 6f, BarH + 6f), name, on ? UiKit.Ink : UiKit.Dim, GameFont.Tiny);
            var track = new Rect(x + LabelW, y, Mathf.Max(20f, width - LabelW - CountW - 6f), BarH);
            Widgets.DrawBoxSolidWithOutline(track, UiKit.MeterBack, UiKit.MeterEdge, 1);
            var parts = EventPaceMath.Bar(year, longest);
            var inks = new[] { GoodInk, NeitherInk, BadInk, ThreatInk };
            float bx = track.x + 1f, inner = track.width - 2f;
            for (int i = 0; i < parts.Length; i++)
            {
                float w = Mathf.Round(inner * parts[i]);
                if (w < 1f) continue;
                Widgets.DrawBoxSolid(new Rect(bx, track.y + 1f, Mathf.Min(w, track.xMax - 1f - bx), track.height - 2f), on ? inks[i] : UiKit.WithAlpha(UiKit.Dim, 0.6f));
                bx += w;
            }
            UiKit.LabelFit(new Rect(track.xMax + 6f, y - 3f, CountW, BarH + 6f), EventPaceMath.Shown(EventPaceMath.Total(year)).ToString(), on ? UiKit.Ink : UiKit.Dim,
                GameFont.Tiny);
        }
    }
}
