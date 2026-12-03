using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How hired work and skills look on the board and in their windows (the player's rule since 3 December 2026, "Looks
    /// matter"): each kind by the game's own icon for its work (a wall for builders, the harvest and tame designators, the
    /// form-caravan command for carriers, medicine for a doctor, a textbook for a master), each skill by the icon of the thing
    /// that stands for it, crops and goods and materials by their own icons as chips with counts, the work done as a bar,
    /// what each student learnt as a bar against their next level, each animal by its portrait and how it stands as a pill.
    /// The game's icons are read softly: a texture the game no longer has falls back to Rimfolk's own.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class HandsUi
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

        private static readonly Texture2D HarvestTex = Tex("UI/Designators/Harvest");
        private static readonly Texture2D TameTex = Tex("UI/Designators/Tame");
        private static readonly Texture2D MineTex = Tex("UI/Designators/Mine");
        private static readonly Texture2D CaravanTex = Tex("UI/Commands/FormCaravan");

        private static Texture2D IconOf(string defName) => HiredUi.IconOf(DefDatabase<ThingDef>.GetNamedSilentFail(defName));

        public static Texture2D BuildersIcon => HiredUi.IconOf(ThingDefOf.Wall) ?? Icons.Making;

        public static Texture2D HarvestIcon => HarvestTex ?? Icons.CatFood;

        public static Texture2D HaulersIcon => CaravanTex ?? Icons.Trader;

        public static Texture2D DoctorIcon => HiredUi.IconOf(ThingDefOf.MedicineIndustrial) ?? Icons.CatHealth;

        public static Texture2D TeacherIcon => IconOf("TextBook") ?? Icons.Almanac;

        public static Texture2D TamerIcon => TameTex ?? Icons.Visitor;

        public static Texture2D KindIcon(HiredWork k)
        {
            switch (k)
            {
                case HiredWork.Builders: return BuildersIcon;
                case HiredWork.Harvest: return HarvestIcon;
                case HiredWork.Haulers: return HaulersIcon;
                case HiredWork.Doctor: return DoctorIcon;
                case HiredWork.Teacher: return TeacherIcon;
                case HiredWork.Tamer: return TamerIcon;
                default: return null;
            }
        }

        /// <summary>A skill by the icon of the thing that stands for it (the game's skills have none of their own).</summary>
        public static Texture2D SkillIcon(SkillDef s)
        {
            if (s == null) return Icons.Making;
            switch (s.defName)
            {
                case "Shooting": return IconOf("Bow_Short") ?? IconOf("Gun_Revolver") ?? Icons.Raid;
                case "Melee": return IconOf("MeleeWeapon_LongSword") ?? IconOf("MeleeWeapon_Knife") ?? Icons.Raid;
                case "Construction": return BuildersIcon;
                case "Mining": return MineTex ?? Icons.Making;
                case "Cooking": return IconOf("MealSimple") ?? Icons.CatFood;
                case "Plants": return HarvestIcon;
                case "Animals": return TamerIcon;
                case "Crafting": return IconOf("ComponentIndustrial") ?? Icons.Making;
                case "Artistic": return IconOf("SculptureSmall") ?? Icons.Making;
                case "Medicine": return HiredUi.IconOf(ThingDefOf.MedicineHerbal) ?? Icons.CatHealth;
                case "Social": return Icons.People;
                case "Intellectual": return TeacherIcon;
                default: return Icons.Making;
            }
        }

        /// <summary>A skill as a chip: its icon, its name, and a level after it in faint ink ("Construction 12"). Returns the width used.</summary>
        public static float SkillChip(float x, float y, SkillDef s, int level, string tip = null, float maxWidth = 200f) =>
            HiredUi.Chip(x, y, SkillIcon(s), Color.white, (s?.LabelCap.ToString() ?? "?"), level > 0 ? level.ToString() : null, tip, maxWidth);

        /// <summary>A thing counted, as a chip: its own icon and "120" or "120 / 300" (red when short). Returns the width used.</summary>
        public static float CountChip(float x, float y, ThingDef def, int have, int need = -1, string tip = null, float maxWidth = 200f)
        {
            string main = need >= 0 ? have + " / " + need : have.ToString();
            float w = HiredUi.Chip(x, y, HiredUi.IconOf(def), Color.white, main, def?.label, tip, maxWidth);
            if (need >= 0 && have < need) Widgets.DrawBoxSolid(new Rect(x, y + HiredUi.ChipHeight - 2f, w, 2f), UiKit.Danger);
            return w;
        }

        /// <summary>A bar of how far the work has gone, with its label and its words (never a countdown).</summary>
        public static void Progress(Rect r, float done, Color color, string label, string words, Texture2D icon = null, string tip = null) =>
            UiKit.Meter(r, Mathf.Clamp01(done), color, label, words, icon, tip);

        /// <summary>What a student learnt at the master's side: their portrait, their level, and a bar of their way to the next level.</summary>
        public static void StudentRow(Rect r, Pawn s, SkillDef skill, float learnt)
        {
            if (s == null) return;
            UiKit.Portrait(new Rect(r.x, r.y, r.height, r.height), s, UiKit.Cool);
            var rec = skill != null ? s.skills?.GetSkill(skill) : null;
            float bx = r.x + r.height + 6f;
            string words = rec == null ? "" : Hands.W("CC_Work_Student_Line", s.LabelShort.Named("PAWN"), rec.Level.Named("LEVEL"), Mathf.RoundToInt(learnt).Named("XP"));
            UiKit.Meter(new Rect(bx, r.y + (r.height - UiKit.MeterHeight) / 2f, r.width - bx + r.x, UiKit.MeterHeight), rec?.XpProgressPercent ?? 0f, UiKit.Good, words, null, null,
                Hands.W("CC_Work_Student_Tip"));
        }

        /// <summary>An animal named for the tamer: its portrait, its name, and a pill for how it stands (tamed, trying, given up, to train, trained).</summary>
        public static float AnimalChip(float x, float y, Pawn a, WorkOrder w, int index, float maxWidth = 240f)
        {
            if (a == null) return 0f;
            UiKit.Portrait(new Rect(x, y, 22f, 22f), a, a.Faction == Faction.OfPlayer ? UiKit.Good : UiKit.Faint);
            string name = a.LabelShortCap;
            UiKit.LabelFit(new Rect(x + 26f, y, 110f, 22f), name, UiKit.Ink, GameFont.Tiny);
            string word;
            Color color;
            // A wild one to tame keeps its tries (0 and up); one of the colony's own to train has none (-1).
            int tries = w != null && index >= 0 && index < w.tries.Count ? w.tries[index] : a.Faction == null ? 0 : -1;
            if (a.Dead)
            {
                word = Hands.W("CC_Work_Animal_Dead");
                color = UiKit.Dim;
            }
            else if (tries >= 0 && a.Faction == Faction.OfPlayer)
            {
                word = Hands.W("CC_Work_Animal_Tamed");
                color = UiKit.Good;
            }
            else if (tries >= ServiceMath.TameTries)
            {
                word = Hands.W("CC_Work_Animal_GivenUp");
                color = UiKit.Soon;
            }
            else if (tries >= 0)
            {
                word = Hands.W("CC_Work_Animal_Wild", Mathf.RoundToInt(Hands.Wildness(a) * 100f).Named("WILD"));
                color = UiKit.Warm;
            }
            else if (a.training?.NextTrainableToTrain() is TrainableDef next)
            {
                word = Hands.W("CC_Work_Animal_Training", next.label.Named("SKILL"));
                color = UiKit.Cool;
            }
            else
            {
                word = Hands.W("CC_Work_Animal_Trained");
                color = UiKit.Good;
            }
            float pw = UiKit.Pill(x + 140f, y + 2f, word, color);
            return Mathf.Min(maxWidth, 140f + pw);
        }
    }
}
