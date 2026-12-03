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
            ServiceBook.Instance?.requests.Where(r => r != null && r.Live && !r.unasked && r.kind == HiredWork.Bounty && r.stage == RequestStage.Open && r.Heard.Any())
            ?? Enumerable.Empty<ServiceRequest>();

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
                    if (r == null || !r.Live || r.unasked || r.kind != HiredWork.Bounty || r.Heard.Any()) continue;
                    var req = r;
                    rows.Add(new WeekRow
                    {
                        icon = Icons.Raid, color = UiKit.Cool, text = WeekModel.AtHome(r.home, Services.W("CC_Svc_Week_Posted", r.about.Named("ABOUT"))),
                        steps = postSteps, step = r.stage == RequestStage.Sending ? 0 : 1, click = () => Find.WindowStack.Add(new Dialog_BountyOffers(req)), order = r.posted
                    });
                }
                foreach (var c in b.contracts)
                {
                    if (c == null || !c.Live || c.kind != HiredWork.Bounty) continue;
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

        /// <summary>A group of enemies on the land as the page shows it: who, their people, how long they stayed, walled in, and its bounty.</summary>
        private sealed class Group
        {
            public string about;
            public List<Thing> things;
            public Faction people;
            public int days;
            public bool shut;
            public ServiceRequest request;
            public ServiceContract contract;
        }

        private static readonly List<Group> groups = new List<Group>();

        private static void Model(Map map)
        {
            if (modelFor == map && Time.realtimeSinceStartup - modelAt < 1f) return;
            modelFor = map;
            modelAt = Time.realtimeSinceStartup;
            groups.Clear();
            var book = ServiceBook.Instance;
            foreach (var g in Bounties.AllOnLand(map, true).GroupBy(Bounties.KeyOf))
            {
                var list = g.ToList();
                var stay = book?.stays.FirstOrDefault(s => s.map == map && s.key == g.Key);
                var contract = list.Select(Services.ContractOn).FirstOrDefault(c => c != null);
                groups.Add(new Group
                {
                    about = Bounties.About(list).CapitalizeFirst(), things = list, people = list[0].Faction, days = stay == null ? 0 : stay.stayed / GenDate.TicksPerDay,
                    shut = list.All(t => !Bounties.HuntersCanGetTo(t)), contract = contract, request = contract == null ? list.Select(Services.RequestOn).FirstOrDefault(r => r != null) : null
                });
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
            foreach (var g in groups)
            {
                // A card: the enemies by their portraits or icons, what they are, their people by its icon, pills for how long
                // they have stayed and whether they are walled in, and the bounty's act.
                // Row one: the enemies and what they are; row two: their people and pills on the left, the act on the right.
                const float bw = 104f, h = 64f;
                var card = new Rect(x, y, w, h);
                UiKit.Card(card, g.people?.Color, false, false);
                float ex = x + 8f + Dialog_Bounty.Enemies(x + 8f, y + 4f, g.things, w < 400f ? 3 : 6);
                UiKit.LabelFit(new Rect(ex + 6f, y + 4f, card.xMax - ex - 14f, 26f), g.about, UiKit.Ink, GameFont.Tiny);
                float px = x + 8f, py = y + 38f, pmax = card.xMax - bw - 14f;
                if (g.people != null) px += UiKit.FactionChip(px, py - 2f, g.people, 22f, Mathf.Min(140f, pmax - px), true) + 6f;
                string days = g.days >= 1 ? Services.W("CC_Svc_Def_DaysPill", g.days.Named("DAYS")) : null;
                if (days != null && px + UiKit.PillWidth(days) <= pmax) px += UiKit.Pill(px, py, days, g.days >= BountyMath.StayDays ? UiKit.Soon : UiKit.Faint) + 4f;
                string shutWord = Services.W("CC_Svc_Def_ShutPill");
                if (g.shut && px + UiKit.PillWidth(shutWord) <= pmax) UiKit.Pill(px, py, shutWord, UiKit.Soon, null, Services.W("CC_Svc_Def_Shut"));
                var r = new Rect(card.xMax - bw - 8f, y + 34f, bw, 26f);
                if (g.contract != null)
                    UiKit.Pill(r.x + 4f, r.y + 4f, Services.W("CC_Svc_Def_Hunted"), UiKit.Warm, null, Services.W("CC_Svc_Gizmo_Hunted_Desc", Services.People(g.contract.people).Named("PEOPLE")));
                else if (g.request != null && !g.request.unasked)
                {
                    if (UiKit.ActButton(r, Services.W("CC_Svc_Def_Offers"), null, Services.W("CC_Svc_Gizmo_Offers_Desc")))
                        Find.WindowStack.Add(new Dialog_BountyOffers(g.request));
                }
                else if (UiKit.ActButton(r, Services.W("CC_Svc_Def_Post"), Services.OpenAt(map) != null || Services.LiveAt(map).Any() ? Services.W("CC_Svc_Why_OneLive") : null,
                             Services.W("CC_Svc_Gizmo_Post_Desc")))
                    Find.WindowStack.Add(new Dialog_Bounty(map, g.things));
                y += h + 6f;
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
