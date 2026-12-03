using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Where a bounty shows (docs/design/interface.md, "Where a new thing goes"): a button on an enemy on the land (a hostile
    /// pawn, a dangerous beast, a mech cluster's building) to post one or see its offers; on the Defenses page, the enemies on
    /// the land by group, each with how long they have stayed and its act; in This week, offers waiting for the colony's
    /// choice (Needs you) and a bounty under way in steps, never a time left (Under way).
    /// </summary>
    [StaticConstructorOnStartup]
    public static class BountyPanels
    {
        static BountyPanels()
        {
            Inbox.Register("bounty-offers", InboxSection.Needs, 34f, NeedRows, NeedCount);
            Inbox.Register("bounty-under-way", InboxSection.UnderWay, 53f, UnderWayRows);
        }

        private const int GizmoKey = 0x52466B31;

        // ================= The button on an enemy =================

        /// <summary>The button on an enemy: post a bounty, see the offers of the one posted, or what is under way.</summary>
        public static Gizmo GizmoFor(Thing t)
        {
            if (!Bounties.IsTarget(t) || ServiceBook.Instance == null) return null;
            var contract = Services.ContractOn(t);
            if (contract != null)
                return new Command_Action
                {
                    defaultLabel = Services.W("CC_Svc_Gizmo_Hunted"), defaultDesc = Services.W("CC_Svc_Gizmo_Hunted_Desc", Services.People(contract.people).Named("PEOPLE")),
                    icon = Icons.Raid, groupKey = GizmoKey, action = () => { }, Disabled = true,
                    disabledReason = Services.W("CC_Svc_Gizmo_Hunted_Desc", Services.People(contract.people).Named("PEOPLE"))
                };
            var request = Services.RequestOn(t);
            if (request != null && !request.unasked)
                return new Command_Action
                {
                    defaultLabel = Services.W("CC_Svc_Gizmo_Offers"), defaultDesc = Services.W("CC_Svc_Gizmo_Offers_Desc"), icon = Icons.Raid, groupKey = GizmoKey,
                    action = () => Find.WindowStack.Add(new Dialog_BountyOffers(request))
                };
            var map = t.Map;
            return new Command_Action
            {
                defaultLabel = Services.W("CC_Svc_Gizmo_Post"), defaultDesc = Services.W("CC_Svc_Gizmo_Post_Desc"), icon = Icons.Raid, groupKey = GizmoKey,
                action = () => Find.WindowStack.Add(new Dialog_Bounty(map, Selected(t)))
            };
        }

        /// <summary>The enemies selected with it (several selected at once make one bounty).</summary>
        private static List<Thing> Selected(Thing t)
        {
            var list = Find.Selector.SelectedObjects.OfType<Thing>().Where(x => x.Map == t.Map && Bounties.IsTarget(x)).ToList();
            if (!list.Contains(t)) list.Insert(0, t);
            return list;
        }

        // ================= This week =================

        private static IEnumerable<ServiceRequest> Choosing() =>
            ServiceBook.Instance?.requests.Where(r => r != null && r.Live && !r.unasked && r.stage == RequestStage.Open && r.Heard.Any()) ?? Enumerable.Empty<ServiceRequest>();

        private static int NeedCount() => Choosing().Count();

        private static void NeedRows(List<WeekRow> rows)
        {
            if (rows == null) return;
            try
            {
                foreach (var r in Choosing())
                {
                    var req = r;
                    int n = r.Heard.Count();
                    rows.Add(new WeekRow
                    {
                        icon = Icons.Raid, color = UiKit.Soon, text = WeekModel.AtHome(r.home, Services.W("CC_Svc_Week_Offers", n.Named("COUNT"), r.about.Named("ABOUT"))),
                        act = Services.W("CC_Svc_Week_Choose"), actRun = () => Find.WindowStack.Add(new Dialog_BountyOffers(req)),
                        click = () => Find.WindowStack.Add(new Dialog_BountyOffers(req)), order = r.wordOut, about = r
                    });
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounties: this week's offers", e);
            }
        }

        private static string[] postSteps, huntSteps;

        private static void UnderWayRows(List<WeekRow> rows)
        {
            var b = ServiceBook.Instance;
            if (rows == null || b == null) return;
            try
            {
                postSteps ??= new[] { Services.W("CC_Svc_Step_Sending"), Services.W("CC_Svc_Step_Out"), Services.W("CC_Svc_Step_Offers") };
                huntSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), Services.W("CC_Svc_Step_Road"), Services.W("CC_Svc_Step_Hunting") };
                foreach (var r in b.requests)
                {
                    if (r == null || !r.Live || r.unasked || r.Heard.Any()) continue;
                    var req = r;
                    rows.Add(new WeekRow
                    {
                        icon = Icons.Raid, color = UiKit.Cool, text = WeekModel.AtHome(r.home, Services.W("CC_Svc_Week_Posted", r.about.Named("ABOUT"))),
                        steps = postSteps, step = r.stage == RequestStage.Sending ? 0 : 1, click = () => Find.WindowStack.Add(new Dialog_BountyOffers(req)), order = r.posted
                    });
                }
                foreach (var c in b.contracts)
                {
                    if (c == null || !c.Live) continue;
                    rows.Add(new WeekRow
                    {
                        icon = Icons.Raid, color = UiKit.Warm, faction = c.people,
                        text = WeekModel.AtHome(c.home, Services.W("CC_Svc_Week_Hunt", ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"), c.about.Named("ABOUT"))),
                        steps = huntSteps, step = c.stage == DealStage.Running ? 2 : 1, follow = ThingRefs.Of(c.people), order = c.made
                    });
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounties: this week's under way", e);
            }
        }

        // ================= The Defenses page =================

        private static readonly Folds folds = new Folds();
        private static float modelAt = -1f;
        private static Map modelFor;
        private static readonly List<(string line, List<Thing> group, ServiceRequest request, ServiceContract contract)> groups = new List<(string, List<Thing>, ServiceRequest, ServiceContract)>();

        private static void Model(Map map)
        {
            if (modelFor == map && Time.realtimeSinceStartup - modelAt < 1f) return;
            modelFor = map;
            modelAt = Time.realtimeSinceStartup;
            groups.Clear();
            var book = ServiceBook.Instance;
            foreach (var g in Bounties.AllOnLand(map).GroupBy(Bounties.KeyOf))
            {
                var list = g.ToList();
                var stay = book?.stays.FirstOrDefault(s => s.map == map && s.key == g.Key);
                int days = stay == null ? 0 : stay.stayed / GenDate.TicksPerDay;
                string people = list[0].Faction != null ? Services.People(list[0].Faction) : null;
                string line = Services.W(people != null ? "CC_Svc_Def_Group" : "CC_Svc_Def_GroupWild", Bounties.About(list).Named("ABOUT"), (people ?? "").Named("PEOPLE")).CapitalizeFirst();
                if (days >= 1) line += " " + Services.W("CC_Svc_Def_Days", days.Named("DAYS"));
                if (list.All(t => !Bounties.HuntersCanGetTo(t))) line += " " + Services.W("CC_Svc_Def_Shut");
                var contract = list.Select(Services.ContractOn).FirstOrDefault(c => c != null);
                var request = contract == null ? list.Select(Services.RequestOn).FirstOrDefault(r => r != null) : null;
                groups.Add((line, list, request, contract));
            }
        }

        /// <summary>The Defenses page's section of the enemies on the land: one row a group, how long it has stayed, and its act. Returns the y under it.</summary>
        public static float DefenseSection(float x, float y, float w, Map map)
        {
            try
            {
                Model(map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounties: the Defenses page's enemies", e);
                groups.Clear();
            }
            y += UiKit.SectionHeading(x, y, w, Services.W("CC_Svc_Def_Heading"), groups.Count, folds, "enemies", out bool open);
            if (!open) return y;
            if (groups.Count == 0)
            {
                y += UiKit.Paragraph(x + 12f, y, w - 12f, Services.W("CC_Svc_Def_None"), UiKit.Faint, GameFont.Tiny) + 4f;
                return y;
            }
            foreach (var (line, group, request, contract) in groups)
            {
                const float bw = 112f;
                Text.Font = GameFont.Tiny;
                float lh = Mathf.Max(24f, Text.CalcHeight(line, w - bw - 18f));
                Widgets.DrawBoxSolid(new Rect(x + 3f, y + 6f, 3f, 3f), UiKit.HeaderColor);
                UiKit.Paragraph(x + 12f, y, w - bw - 18f, line, UiKit.Ink, GameFont.Tiny);
                var r = new Rect(x + w - bw, y, bw, 24f);
                if (contract != null)
                    UiKit.LabelFit(r, Services.W("CC_Svc_Def_Hunted"), UiKit.Warm, GameFont.Tiny, TextAnchor.MiddleRight);
                else if (request != null && !request.unasked)
                {
                    if (UiKit.ActButton(r, Services.W("CC_Svc_Def_Offers"), null, Services.W("CC_Svc_Gizmo_Offers_Desc")))
                        Find.WindowStack.Add(new Dialog_BountyOffers(request));
                }
                else if (UiKit.ActButton(r, Services.W("CC_Svc_Def_Post"), Services.OpenAt(map) != null || Services.LiveAt(map).Any() ? Services.W("CC_Svc_Why_OneLive") : null,
                             Services.W("CC_Svc_Gizmo_Post_Desc")))
                    Find.WindowStack.Add(new Dialog_Bounty(map, group));
                y += lh + 4f;
            }
            Text.Font = GameFont.Small;
            return y;
        }
    }

    /// <summary>The bounty's button on an enemy pawn or a dangerous beast (Services/BountyPanels.cs).</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_BountyGizmoPawn
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            if (__result != null)
                foreach (var g in __result)
                    yield return g;
            if (!RimfolkPatches.On || __instance == null || __instance.Faction == Faction.OfPlayer) yield break;
            Gizmo more = null;
            try
            {
                more = BountyPanels.GizmoFor(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounties: the button on an enemy", e);
            }
            if (more != null) yield return more;
        }
    }

    /// <summary>The bounty's button on a mech cluster's building (Services/BountyPanels.cs).</summary>
    [HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetGizmos))]
    public static class Patch_BountyGizmoBuilding
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, ThingWithComps __instance)
        {
            if (__result != null)
                foreach (var g in __result)
                    yield return g;
            if (!RimfolkPatches.On || !(__instance is Building) || __instance.Faction == Faction.OfPlayer) yield break;
            Gizmo more = null;
            try
            {
                more = BountyPanels.GizmoFor(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounties: the button on a building", e);
            }
            if (more != null) yield return more;
        }
    }
}
