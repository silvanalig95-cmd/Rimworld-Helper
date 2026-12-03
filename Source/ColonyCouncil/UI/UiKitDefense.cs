using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How the Defense window looks (docs/ui-review/defense.md; the player's rule since 3 December 2026, "Looks matter"):
    /// the game's own pictures beside what the page names (the colony's own walls, doors, turrets, cover and traps in
    /// their material, any mod's; the threats by the game's letter, pod, mortar, designator and faction icons; weapons by
    /// their own icons), a gap as a row with ten marks and its state as a pill, the fighters by their faces ringed by how
    /// they fight, a line's strength as the parts it is made of, the hunted of a bounty by their faces. Each with a
    /// fallback; textures loaded once and softly. The numbers in DefenseLooksMath.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class DefenseUi
    {
        private static Texture2D Tex(string path)
        {
            try
            {
                return ContentFinder<Texture2D>.Get(path, false);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The game's mine designator: sappers and breachers dig through.</summary>
        private static readonly Texture2D MineTex = Tex("UI/Designators/Mine");

        // ================= The colony's own buildings =================

        /// <summary>The base game's building for a kind of standing defence, for a colony that has none of it yet.</summary>
        public static ThingDef Fallback(string kind)
        {
            switch (kind)
            {
                case DefenseLooksMath.Door: return PlanningUi.FirstNamed("Door");
                case DefenseLooksMath.Turret: return PlanningUi.FirstNamed("Turret_MiniTurret", "Turret_Autocannon");
                case DefenseLooksMath.Cover: return PlanningUi.FirstNamed("Sandbags", "Barricade");
                case DefenseLooksMath.Trap: return PlanningUi.FirstNamed("TrapSpike");
                case DefenseLooksMath.Mortar: return PlanningUi.FirstNamed("Turret_Mortar");
                default: return PlanningUi.FirstNamed("Wall");
            }
        }

        /// <summary>The colony's commonest building of a kind and its material (any mod's), or the base game's when none stands.</summary>
        public static (ThingDef def, ThingDef stuff) Standing(DefenseSurvey s, string kind)
        {
            if (s != null && s.commonest.TryGetValue(kind, out var v) && PlanningUi.CanDraw(v.def)) return v;
            return (Fallback(kind), null);
        }

        /// <summary>
        /// A line's aim by a picture of what it means to become: the colony's own door for a gate, its cover for a killbox,
        /// its turret for a turret line, and for an archers' wall the best shot's own weapon (a bow, a rifle: the age's own),
        /// a great bow when nobody holds one.
        /// </summary>
        public static (ThingDef def, ThingDef stuff) AimPicture(string aim, DefenseSurvey s)
        {
            switch (aim)
            {
                case "killbox": return Standing(s, DefenseLooksMath.Cover);
                case "turrets": return Standing(s, DefenseLooksMath.Turret);
                case "archers":
                    var gun = s?.bestShooter?.equipment?.Primary;
                    if (gun != null && PlanningUi.CanDraw(gun.def)) return (gun.def, gun.Stuff);
                    return (PlanningUi.FirstNamed("Bow_Great", "Bow_Recurve", "Bow_Short"), null);
                default: return Standing(s, DefenseLooksMath.Door);
            }
        }

        // ================= The threats =================

        /// <summary>
        /// A threat by the game's own picture: the raids' size by the big threat letter in its colour, drop pods by the
        /// transport pod, a siege by the mortar, sappers by the mine designator, mechanoids, insects and entities by their
        /// own faction icons in their colours, toxic waste by the wastepack. None when the game has nothing for it.
        /// </summary>
        public static UiKitRegion.Picture Threat(string kind)
        {
            try
            {
                switch (kind)
                {
                    case "points":
                        var letter = LetterDefOf.ThreatBig;
                        return letter?.Icon != null ? new UiKitRegion.Picture(letter.Icon, letter.color) : UiKitRegion.None;
                    case "pods": return UiKitRegion.Of(PlanningUi.FirstNamed("TransportPod", "DropPodIncoming"));
                    case "siege": return UiKitRegion.Of(PlanningUi.FirstNamed("Turret_Mortar"));
                    case "breach": return MineTex != null ? new UiKitRegion.Picture(MineTex, Color.white) : UiKitRegion.None;
                    case "mechs": return People(Find.FactionManager?.OfMechanoids, "Mechanoid");
                    case "insects": return People(Find.FactionManager?.OfInsects, "Insect");
                    case "anomaly": return People(null, "Entities");
                    case "waste": return UiKitRegion.Of(PlanningUi.FirstNamed("Wastepack"));
                }
            }
            catch (Exception)
            {
                // A threat the game can't picture: its dot.
            }
            return UiKitRegion.None;
        }

        /// <summary>A people by its icon in its colour; by its def's icon when the game has none of that people yet.</summary>
        private static UiKitRegion.Picture People(Faction f, string defName)
        {
            if (f != null) return UiKitRegion.Of(f);
            var def = DefDatabase<FactionDef>.GetNamedSilentFail(defName);
            if (def == null) return UiKitRegion.None;
            var found = Find.FactionManager?.FirstFactionOfDef(def);
            return found != null ? UiKitRegion.Of(found) : new UiKitRegion.Picture(def.FactionIcon, Color.white);
        }

        // ================= Where they come from =================

        public const float GapRowH = 40f;

        /// <summary>A gap's pill colour: held by a line whose gate stands in good's, a line not yet closed in gold, a gate in cool, open in soon's.</summary>
        public static Color GapColor(int state, bool held) =>
            state == DefenseLooksMath.GapLine ? (held ? UiKit.Good : UiKit.Gold) : state == DefenseLooksMath.GapGate ? UiKit.Cool : UiKit.Soon;

        /// <summary>
        /// A narrow place as a row: where it is and how wide on top, its state as a pill at the right, and under them ten
        /// marks for how many of ten raids pass it with the words. The whole sentence as its tooltip. Returns its height.
        /// </summary>
        public static float GapRow(float x, float y, float w, string head, int marks, string raids, string word, Color color, string tip)
        {
            var r = new Rect(x, y, w, GapRowH);
            Widgets.DrawBoxSolid(r, UiKit.ZebraFill);
            float pw = Mathf.Min(UiKit.PillWidth(word, null, color), w * 0.45f);
            UiKit.Pill(r.xMax - pw - 6f, y + 4f, word, color, null, null, pw);
            UiKit.LabelFit(new Rect(x + 8f, y + 2f, Mathf.Max(0f, w - pw - 20f), 20f), head, UiKit.Ink, GameFont.Tiny);
            float mw = UiKitCouncilPeople.Marks(x + 9f, y + 29f, 10, marks, UiKit.Danger, 7f, 10f);
            UiKit.LabelFit(new Rect(x + 9f + mw + 8f, y + 20f, Mathf.Max(0f, w - mw - 27f), 18f), raids, UiKit.Faint, GameFont.Tiny);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return GapRowH;
        }

        // ================= Who fights =================

        /// <summary>
        /// How a colonist fights as a colour: ranged in cool, melee in warm, no weapon in soon's (something to see to; in
        /// Rimfolk's own look a dim ring would read as the ranged one's).
        /// </summary>
        public static Color FightColor(int kind) => kind == DefenseLooksMath.Ranged ? UiKit.Cool : kind == DefenseLooksMath.Melee ? UiKit.Warm : UiKit.Soon;

        /// <summary>The game's own icon for a way of fighting: a bow (or a revolver) for ranged, a sword (or a knife) for melee, none for no weapon.</summary>
        public static Texture2D FightIcon(int kind) =>
            kind == DefenseLooksMath.Ranged ? HandsUi.SkillIcon(SkillDefOf.Shooting) : kind == DefenseLooksMath.Melee ? HandsUi.SkillIcon(SkillDefOf.Melee) : null;

        /// <summary>
        /// The fighters as small portraits ringed by how they fight, wrapping in the width: each named with their weapon in
        /// the tooltip, a click opens their card. Returns the height used (nothing for none).
        /// </summary>
        public static float FighterFaces(float x, float y, float w, IList<Pawn> pawns, IList<int> kinds, IList<string> tips, float size = 22f)
        {
            if (pawns == null || pawns.Count == 0) return 0f;
            const float gap = 3f;
            float cx = x, cy = y;
            for (int i = 0; i < pawns.Count; i++)
            {
                var p = pawns[i];
                if (p == null) continue;
                if (cx > x && cx + size > x + w)
                {
                    cx = x;
                    cy += size + gap;
                }
                var r = new Rect(cx, cy, size, size);
                UiKit.Portrait(r, p, FightColor(i < kinds.Count ? kinds[i] : DefenseLooksMath.Unarmed));
                if (i < tips.Count) TooltipHandler.TipRegion(r, tips[i]);
                if (Widgets.ButtonInvisible(r))
                {
                    Cards.Click();
                    Cards.Open(p);
                }
                cx += size + gap;
            }
            return cy - y + size;
        }

        // ================= A defense line =================

        /// <summary>A line's verdict as a colour: holds well in good's, holds in done's, close in gold, would break in bad's.</summary>
        public static Color VerdictColor(int verdict) =>
            verdict >= 2 ? UiKit.Good : verdict == 1 ? UiKit.Done : verdict == 0 ? UiKit.Gold : UiKit.Bad;

        private static readonly string[] verdictWords = new string[4];

        /// <summary>The verdict's word for its pill, made once.</summary>
        public static string VerdictWord(int verdict)
        {
            int i = Mathf.Clamp(verdict + 1, 0, 3);
            return verdictWords[i] ??= DefenseLooksMath.VerdictKey(verdict).Translate().ToString();
        }

        public static float VerdictPillWidth(int verdict) => UiKit.PillWidth(VerdictWord(verdict), null, VerdictColor(verdict));

        /// <summary>The parts' colours on the strength bar: the people, the turrets, the traps.</summary>
        public static Color PeopleColor => UiKit.Cool;
        public static Color TurretColor => UiKit.Gold;
        public static Color TrapColor => UiKit.Warm;

        /// <summary>
        /// A line's strength as one bar of its parts side by side (people, turrets, traps, as shares of the bar), with the
        /// raids' size as a mark across it (DefenseLooksMath.StrengthShares).
        /// </summary>
        public static void PartsBar(Rect r, float people, float turrets, float traps, float raid)
        {
            UiKit.Bar(r, 0f, PeopleColor);
            float inner = r.width - 2f, x = r.x + 1f, h = Mathf.Max(1f, r.height - 2f);
            x = Part(x, r.y + 1f, inner * Mathf.Clamp01(people), h, PeopleColor, false);
            x = Part(x, r.y + 1f, inner * Mathf.Clamp01(turrets), h, TurretColor, true);
            Part(x, r.y + 1f, inner * Mathf.Clamp01(traps), h, TrapColor, true);
            if (raid > 0f && raid < 1f)
            {
                float mx = r.x + 1f + inner * raid;
                Widgets.DrawBoxSolid(new Rect(mx - 1.5f, r.y - 3f, 3f, r.height + 6f), UiKit.WithAlpha(UiKit.Ground, 0.85f));
                Widgets.DrawBoxSolid(new Rect(mx - 0.5f, r.y - 3f, 1f, r.height + 6f), UiKit.Ink);
            }
        }

        private static float Part(float x, float y, float w, float h, Color color, bool seam)
        {
            if (w < 0.5f) return x;
            Widgets.DrawBoxSolid(new Rect(x, y, w, h), UiKit.WithAlpha(color, 0.85f));
            if (seam) Widgets.DrawBoxSolid(new Rect(x, y, 1f, h), UiKit.WithAlpha(UiKit.Ground, 0.8f));
            return x + w;
        }

        // ================= A bounty's hunted =================

        private static readonly Dictionary<(int, int), string> lefts = new Dictionary<(int, int), string>();

        private static string LeftWord(int left, int all)
        {
            if (lefts.TryGetValue((left, all), out var s)) return s;
            s = "CC_UiDef_Hunted_Left".Translate(left.Named("LEFT"), all.Named("ALL")).Resolve();
            if (lefts.Count > 64) lefts.Clear();
            lefts[(left, all)] = s;
            return s;
        }

        /// <summary>
        /// The enemies a bounty is on, by their faces (people) or the game's icon (beasts, a mech), as many as fit: those
        /// dealt with faded and ticked off, then how many are left. Returns the width used.
        /// </summary>
        public static float Hunted(float x, float y, float w, List<Thing> things, Map home, float size = 26f)
        {
            if (things == null || things.Count == 0) return 0f;
            int done = 0;
            for (int i = 0; i < things.Count; i++)
                if (Bounties.Done(things[i], home)) done++;
            string word = LeftWord(DefenseLooksMath.Left(things.Count, done), things.Count);
            float wordW = UiKit.KeptWidth(word, GameFont.Tiny) + 8f;
            int fit = DefenseLooksMath.FacesFit(things.Count, w, size, size + 2f, wordW);
            float cx = x;
            for (int i = 0; i < fit; i++)
            {
                var t = things[i];
                if (t == null) continue;
                var r = new Rect(cx, y, size, size);
                bool gone = Bounties.Done(t, home);
                float alpha = gone ? 0.4f : 1f;
                try
                {
                    if (t is Pawn p && p.RaceProps != null && p.RaceProps.Humanlike) UiKit.Portrait(r, p, gone ? UiKit.Dim : UiKit.Danger, alpha);
                    else Widgets.ThingIcon(r, t, alpha, null, false, 1f, false);
                }
                catch (Exception)
                {
                    UiKit.Icon(r, Icons.Raid, UiKit.WithAlpha(UiKit.Danger, alpha));
                }
                if (gone)
                {
                    var tick = new Rect(r.xMax - 12f, r.yMax - 12f, 12f, 12f);
                    UiKit.DiscFill(tick, UiKit.Done);
                    GUI.DrawTexture(tick.ContractedBy(1.5f), Widgets.CheckboxOnTex);
                }
                var label = t.LabelCap;
                TooltipHandler.TipRegion(r, label);
                cx += size + 2f;
            }
            if (fit > 0) cx += 4f;
            UiKit.LabelFit(new Rect(cx, y, Mathf.Max(0f, x + w - cx), size), word, done >= things.Count ? UiKit.Done : UiKit.Faint, GameFont.Tiny);
            return cx - x + wordW;
        }
    }
}
