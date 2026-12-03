using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Hired work and skills on the request board (Services/HiredBoard.cs; docs/hired-work.md): each contract as a card in
    /// its people's colour, with the work's own icon, a status pill, the band's portraits and how they live, the pay as a
    /// silver or goods chip (and a share of the harvest by the crop's icon), what was paid and what is owed, and how far the
    /// work has gone in a form of its own: the work built as a bar with the materials short as chips by their icons; the
    /// harvest's yield; those tended and the operations done; each student's way to their next level; each animal by its
    /// portrait and a pill; a carriers' trip as steps and its load and sale as chips. Their spirits as a bar. Acts: end it,
    /// send the colony's doctor to one of them hurt.
    /// </summary>
    public static class HandsBoard
    {
        private static string W(string key, params NamedArgument[] args) => Hands.W(key, args);

        private static readonly Dictionary<int, (float at, List<(ThingDef def, int need, int have)> short_, int left)> kept =
            new Dictionary<int, (float, List<(ThingDef, int, int)>, int)>();

        /// <summary>A crew's set as it stands, once a second: the materials short and the pieces left.</summary>
        private static (List<(ThingDef def, int need, int have)> short_, int left) SetNow(ServiceContract c)
        {
            float t = Time.realtimeSinceStartup;
            if (kept.TryGetValue(c.id, out var k) && t - k.at < 1f && t >= k.at) return (k.short_, k.left);
            var mats = HandsWork.Materials(c.home, c.work).Where(m => m.have < m.need).Take(4).ToList();
            int left = HandsWork.Set(c.home, c.work).Count(x => x.Spawned);
            if (kept.Count > 32) kept.Clear();
            kept[c.id] = (t, mats, left);
            return (mats, left);
        }

        // ================= Where it stands =================

        public static string Status(ServiceContract c, int now, out Color color)
        {
            color = UiKit.Cool;
            if (c.stage == DealStage.Agreed)
            {
                color = UiKit.Soon;
                return Hired.W("CC_Hire_Status_Road");
            }
            if (c.missedAt >= 0)
            {
                color = UiKit.Danger;
                return Hired.W("CC_Hire_Status_Unpaid");
            }
            var w = c.work;
            if (c.kind == HiredWork.Haulers)
            {
                color = UiKit.Warm;
                return W("CC_Work_Status_Haul_" + HaulStep(c, now));
            }
            if (c.home != null && MapFacts.ThreatOn(c.home))
            {
                color = UiKit.Soon;
                return W("CC_Work_Status_KeepingOut");
            }
            bool busy = w != null && w.lastWorked >= 0 && now - w.lastWorked < GenDate.TicksPerHour * 3;
            switch (c.kind)
            {
                case HiredWork.Builders:
                    if (!busy && SetNow(c).short_.Count > 0)
                    {
                        color = UiKit.Soon;
                        return W("CC_Work_Status_WaitMaterials");
                    }
                    color = UiKit.Good;
                    return W("CC_Work_Status_Building");
                case HiredWork.Harvest:
                    color = busy ? UiKit.Good : UiKit.Cool;
                    return W(busy ? "CC_Work_Status_Harvesting" : "CC_Work_Status_WaitCrops");
                case HiredWork.Doctor:
                    color = busy ? UiKit.Good : UiKit.Cool;
                    return W(busy ? "CC_Work_Status_Tending" : "CC_Work_Status_AtHand");
                case HiredWork.Teacher:
                    color = UiKit.Good;
                    return W("CC_Work_Status_Teaching");
                default:
                    color = UiKit.Good;
                    return W("CC_Work_Status_Taming");
            }
        }

        /// <summary>Where carriers are on their trip, in words for the pill and the steps: at the gate, on the road there, in the town, on the way back.</summary>
        public static string HaulStep(ServiceContract c, int now)
        {
            var w = c.work;
            if (w == null || !w.collected || w.away < 0 || w.back <= w.away) return "Gate";
            float f = (now - w.away) / (float)(w.back - w.away);
            return f < 0.45f ? "There" : f < 0.6f ? "Town" : "Back";
        }

        public static int HaulStepIndex(ServiceContract c, int now)
        {
            if (c.stage == DealStage.Agreed) return 0;
            switch (HaulStep(c, now))
            {
                case "Gate": return 1;
                case "There": return 2;
                case "Town": return 3;
                default: return 4;
            }
        }

        private static string[] haulSteps, handSteps;

        public static string[] HaulSteps => haulSteps ??= new[]
        {
            Services.W("CC_Svc_Step_Taken"), W("CC_Work_Step_Gate"), W("CC_Work_Step_There"), W("CC_Work_Step_Town"), W("CC_Work_Step_Back")
        };

        public static string[] HandSteps => handSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), Services.W("CC_Svc_Step_Road"), W("CC_Work_Step_Work") };

        // ================= The card =================

        /// <summary>The card's height for a contract at a width (students and animals take a row each).</summary>
        public static float Height(ServiceContract c, bool wide)
        {
            float h = wide ? 150f : 262f;
            if (c.kind == HiredWork.Teacher) h += Mathf.Min(ServiceMath.StudentsMost, c.work?.students.Count ?? 0) * 28f + 8f;
            if (c.kind == HiredWork.Tamer) h += Mathf.Min(8, c.targets.Count) * 26f + 8f;
            return h;
        }

        public static float Card(ServiceContract c, float x, float y, float w, int now, Action<string, string, string, Action> act)
        {
            bool wide = w >= 620f;
            float h = Height(c, wide);
            var r = new Rect(x, y, w, h);
            var work = c.work ?? new WorkOrder();
            UiKit.Card(r, c.people != null ? c.people.Color : (Color?)null, false, false);
            float lx = r.x + 12f, ly = r.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), HandsUi.KindIcon(c.kind), Color.white);
            float fx = lx + 26f;
            fx += HiredUi.People(fx, ly, c.people, 260f) + 8f;
            string status = Status(c, now, out var sc);
            HiredUi.Status(fx, ly + 2f, status, sc);
            float leftW = wide ? w * 0.56f : w - 24f;
            UiKit.LabelFit(new Rect(lx, ly + 26f, leftW, 22f), c.about.CapitalizeFirst(), UiKit.Ink, GameFont.Small);
            // The band and how they live; carriers' load and town instead.
            float by = ly + 52f;
            if (c.kind == HiredWork.Haulers)
            {
                var def = Haulers.LoadDef(work);
                float hx = lx;
                hx += HandsUi.CountChip(hx, by + 2f, def, Mathf.Max(0, work.loadCount - work.lost), -1, W("CC_Work_Card_Load_Tip")) + 8f;
                HiredUi.Chip(hx, by + 2f, HandsUi.HaulersIcon, Color.white, work.townName ?? "?", W("CC_Work_Card_Town", HandsMath.TripDays(Haulers.Tiles(c.home, work)).ToString("0.#").Named("DAYS")),
                    null, leftW - (hx - lx));
            }
            else
            {
                float bandW = HiredUi.Band(lx, by, c.pawns, 26f);
                if (c.stage == DealStage.Running)
                    HiredUi.Chip(lx + bandW + 10f, by + 2f, HiredUi.IconOf(c.living == GuardLiving.Camp ? ThingDefOf.Campfire : ThingDefOf.Bed) ?? HiredUi.BoardIcon, Color.white,
                        Hired.W(c.living == GuardLiving.Camp ? "CC_Hire_Living_Camp" : "CC_Hire_Living_Beds"), SkillWord(c), null, leftW - bandW - 10f);
            }
            // The pay: what it is, what was paid, what is earned and not yet paid.
            float py = by + 34f;
            float px = lx, pmax = wide ? r.x + w * 0.56f : r.xMax - 12f;
            px += Price(c, px, py, pmax - px) + 8f;
            if (c.paid > 0 && px < pmax - 60f) px += HiredUi.Coin(px, py, c.pay == ServicePay.Share ? ServicePay.Silver : c.pay, c.paid, c.goods, c.paid,
                Hired.W(c.kind == HiredWork.Haulers && work.errand == HaulErrand.Sell ? "CC_Work_Card_TheirCut" : "CC_Hire_PaidSoFar"), null, pmax - px) + 8f;
            int owing = Hired.Owing(c, now);
            if (owing > 0 && px < pmax - 60f && c.kind != HiredWork.Haulers) HiredUi.Coin(px, py, c.pay, owing, c.goods, owing, Hired.W("CC_Hire_Owing"), null, pmax - px);
            // How far the work has gone: on the right when wide, else under the rest.
            float mx = wide ? r.x + w * 0.58f : lx, mw = wide ? w * 0.42f - 24f : w - 24f, my = wide ? ly + 2f : py + 32f;
            Progress(c, work, new Rect(mx, my, mw, 90f), now);
            // Students and animals, a row each across the card.
            float ry = wide ? py + 28f : my + 96f;
            if (c.kind == HiredWork.Teacher)
                for (int i = 0; i < Mathf.Min(ServiceMath.StudentsMost, work.students.Count); i++)
                {
                    HandsUi.StudentRow(new Rect(lx, ry, w - 24f, 24f), work.students[i], work.skill, i < work.learnt.Count ? work.learnt[i] : 0f);
                    ry += 28f;
                }
            if (c.kind == HiredWork.Tamer)
            {
                float ax = lx;
                for (int i = 0; i < Mathf.Min(8, c.targets.Count); i++)
                {
                    if (!(c.targets[i] is Pawn a)) continue;
                    HandsUi.AnimalChip(ax, ry, a, work, i, w - 24f);
                    ry += 26f;
                }
            }
            // The colony's acts along the card's foot, right to left.
            float ay = r.yMax - 34f;
            string endWhy = c.kind == HiredWork.Haulers ? Haulers.EndWhyNot(c) : c.stage != DealStage.Running ? Hired.W("CC_Hire_Why_NotYet") : null;
            act(W(c.kind == HiredWork.Haulers ? "CC_Work_Act_CallOff" : "CC_Hire_Act_End"), endWhy, W(c.kind == HiredWork.Haulers ? "CC_Work_Act_CallOff_Tip" : "CC_Work_Act_End_Tip"),
                () => Hands.End(c, HireEnd.Dismissed));
            if (HandsMath.Stays(c.kind) && c.kind != HiredWork.Doctor && c.stage == DealStage.Running)
                act(Hired.W("CC_Hire_Act_Doctor"), Guards.DoctorWhyNot(c), Hired.W("CC_Hire_Act_Doctor_Tip"), () => Guards.SendDoctor(c));
            return y + h;
        }

        /// <summary>The skill of who came, on the living chip: "construction 12".</summary>
        private static string SkillWord(ServiceContract c)
        {
            var s = Hands.SkillOf(c);
            return s == null || c.work == null ? null : s.label + " " + c.work.skillOf;
        }

        /// <summary>The price chip(s) by kind: a crew's rate and what the whole comes to, a day's wage, a share, a doctor's fee, a tamer's fees, carriers' cut or fee.</summary>
        private static float Price(ServiceContract c, float x, float y, float maxW)
        {
            var w = c.work ?? new WorkOrder();
            switch (c.kind)
            {
                case HiredWork.Builders:
                    return HiredUi.Chip(x, y, c.pay == ServicePay.Goods ? HiredUi.IconOf(PlayCarry.DefOf(c.goods, null)) : HiredUi.IconOf(ThingDefOf.Silver), Color.white, Hands.Rate(w.rate),
                        W("CC_Work_Per_ThousandWork"), W("CC_Work_Card_Rate_Tip"), maxW);
                case HiredWork.Harvest:
                    return c.pay == ServicePay.Share ? HiredUi.Coin(x, y, ServicePay.Share, 0, null, 0, null, W("CC_Work_Card_Share_Tip"), maxW)
                        : HiredUi.Coin(x, y, c.pay, c.silver, c.goods, Hands.ToCoin(c, c.silver), Hired.W("CC_Hire_Per_Day"), null, maxW);
                case HiredWork.Haulers:
                    return w.errand == HaulErrand.Sell ? HiredUi.Chip(x, y, HiredUi.IconOf(ThingDefOf.Silver), Color.white, Hands.Share(w.rate), W("CC_Work_Per_Sale"), null, maxW)
                        : HiredUi.Silver(x, y, c.silver, W("CC_Work_Per_Trip"), null, maxW);
                case HiredWork.Doctor:
                {
                    float used = HiredUi.Coin(x, y, c.pay, c.silver, c.goods, Hands.ToCoin(c, c.silver), Hired.W("CC_Hire_Per_Day"), null, maxW);
                    if (maxW - used > 90f) used += 6f + HiredUi.Silver(x + used + 6f, y, w.fee, W("CC_Work_Per_Operation"), null, maxW - used - 6f);
                    return used;
                }
                case HiredWork.Tamer:
                {
                    float used = HiredUi.Silver(x, y, c.silver, W("CC_Work_Per_Tamed"), null, maxW);
                    if (w.train && maxW - used > 90f) used += 6f + HiredUi.Silver(x + used + 6f, y, w.fee, W("CC_Work_Per_Trained"), null, maxW - used - 6f);
                    return used;
                }
                default:
                    return HiredUi.Coin(x, y, c.pay, c.silver, c.goods, Hands.ToCoin(c, c.silver), Hired.W("CC_Hire_Per_Day"), null, maxW);
            }
        }

        /// <summary>How far the work has gone, in the form that fits it, and their spirits under it.</summary>
        private static void Progress(ServiceContract c, WorkOrder w, Rect r, int now)
        {
            if (c.stage != DealStage.Running)
            {
                UiKit.Paragraph(r.x, r.y, r.width, W(c.kind == HiredWork.Haulers ? "CC_Work_Card_HaulComing" : "CC_Work_Card_Coming"), UiKit.Faint, GameFont.Tiny);
                return;
            }
            float y = r.y;
            switch (c.kind)
            {
                case HiredWork.Builders:
                {
                    var (short_, left) = SetNow(c);
                    float total = w.built + left;
                    HandsUi.Progress(new Rect(r.x, y, r.width, UiKit.MeterHeight), total <= 0f ? 1f : w.built / total, UiKit.Good, W("CC_Work_Card_Built"),
                        W("CC_Work_Card_BuiltWords", w.built.Named("COUNT"), left.Named("LEFT")), HandsUi.BuildersIcon, W("CC_Work_Card_Built_Tip", Mathf.RoundToInt(w.workDone).Named("WORK")));
                    y += 32f;
                    if (short_.Count == 0) UiKit.LabelFit(new Rect(r.x, y, r.width, 20f), W("CC_Work_Card_MaterialsOk"), UiKit.Faint, GameFont.Tiny);
                    else
                    {
                        float cx = r.x;
                        foreach (var m in short_)
                        {
                            if (cx > r.xMax - 120f) break;
                            cx += HandsUi.CountChip(cx, y, m.def, m.have, m.need, W("CC_Work_Win_Material_Tip", m.def.label.Named("THING"), m.need.Named("NEED"), m.have.Named("HAVE"))) + 6f;
                        }
                    }
                    break;
                }
                case HiredWork.Haulers:
                {
                    UiKit.Steps(r.x, y, r.width, HaulSteps, HaulStepIndex(c, now));
                    y += 30f;
                    float done = w.back > w.away && w.away >= 0 ? Mathf.Clamp01((now - w.away) / (float)(w.back - w.away)) : 0f;
                    UiKit.Meter(new Rect(r.x, y, r.width, UiKit.MeterHeight), done, UiKit.Warm, W("CC_Work_Card_Away"),
                        W("CC_Work_Card_AwayDays", HiredMath.DaysOwed(w.away, now).Named("DAYS")), HandsUi.HaulersIcon);
                    return;
                }
                default:
                {
                    if (c.termEnd >= 0) HiredUi.Term(new Rect(r.x, y, r.width, UiKit.MeterHeight), c, now);
                    else UiKit.Meter(new Rect(r.x, y, r.width, UiKit.MeterHeight), 1f, UiKit.Cool, Hired.W("CC_Hire_Term_Label"), W("CC_Work_Card_UntilDone"));
                    y += 32f;
                    float cx = r.x;
                    switch (c.kind)
                    {
                        case HiredWork.Harvest:
                            cx += HiredUi.Chip(cx, y, HandsUi.HarvestIcon, Color.white, w.units.ToString(), W("CC_Work_Card_Reaped", w.reaped.Named("COUNT")), null, r.width) + 6f;
                            if (w.shareUnits > 0) HiredUi.Chip(cx, y, HandsUi.HarvestIcon, UiKit.Faint, w.shareUnits.ToString(), W("CC_Work_Card_TheirShare"), null, r.xMax - cx);
                            break;
                        case HiredWork.Doctor:
                            cx += HiredUi.Chip(cx, y, HandsUi.DoctorIcon, Color.white, w.tended.ToString(), W("CC_Work_Card_Tended"), null, r.width) + 6f;
                            cx += HiredUi.Chip(cx, y, HiredUi.IconOf(ThingDefOf.MedicineHerbal) ?? HandsUi.DoctorIcon, Color.white, w.ops.ToString(), W("CC_Work_Card_Ops"), null, r.xMax - cx) + 6f;
                            if (w.doses > 0 && cx < r.xMax - 80f)
                                HiredUi.Chip(cx, y, HiredUi.IconOf(Hands.MedicineOf(w.age)), Color.white, w.doses.ToString(), W("CC_Work_Card_Doses"), null, r.xMax - cx);
                            break;
                        case HiredWork.Teacher:
                            HandsUi.SkillChip(cx, y, w.skill, w.skillOf, W("CC_Work_Card_Master_Tip"), r.width);
                            break;
                        case HiredWork.Tamer:
                            cx += HiredUi.Chip(cx, y, HandsUi.TamerIcon, Color.white, w.tamed.ToString(), W("CC_Work_Card_Tamed"), null, r.width) + 6f;
                            if (w.train) HiredUi.Chip(cx, y, HandsUi.TamerIcon, UiKit.Faint, w.trained.ToString(), W("CC_Work_Card_Trained"), null, r.xMax - cx);
                            break;
                    }
                    break;
                }
            }
            y += 30f;
            HiredUi.Morale(new Rect(r.x, y, r.width, UiKit.MeterHeight), c.morale);
        }
    }
}
