using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// People → Bonds: who is close to whom. Two views: a web (portraits in a circle, a line for each bond, colored
    /// by kind and thicker the stronger it is, each group a band of its own colour through its people) and a list (the
    /// groups as cards, or the circles with groups off, then every bond by kind with its strength, history and shared
    /// memories, then vendettas, nemeses and secrets).
    /// </summary>
    public static class SocialPanel
    {
        private enum Mode
        {
            Web,
            List
        }

        private static Mode? modeMemo;

        /// <summary>Web or list, remembered between sessions (UI/PageMemory.cs).</summary>
        private static Mode mode
        {
            get => modeMemo ??= PageMemory.GetEnum("bonds.view", Mode.Web);
            set
            {
                modeMemo = value;
                PageMemory.SetEnum("bonds.view", value);
            }
        }
        private static Vector2 scroll;
        private static float height = 600f;
        private static Pawn focus;

        private const float RowH = 28f;

        /// <summary>The colony's own circles: gold, the colony's colour (UI/UiKit.cs's tokens).</summary>
        private static Color CliqueColor => UiKit.Gold;

        private static bool Shown(Pawn p) => p != null && !p.Dead && p.IsColonist;

        /// <summary>Who and what the page shows, refreshed twice a second.</summary>
        private class Model
        {
            public List<Pawn> colonists;
            public List<SocialTie> ties;
            public List<Clique> cliques;
            /// <summary>With groups on (Social/Groups/): the colony's groups, which take the circles' place.</summary>
            public List<SocialGroup> groups = new List<SocialGroup>();
            public bool grouped;
            /// <summary>Each bond's two names as links to their cards, and the lists' lines with their names as links, made with the model.</summary>
            public readonly Dictionary<SocialTie, string> tieNames = new Dictionary<SocialTie, string>();
            public readonly List<(Vendetta v, string line)> vendettas = new List<(Vendetta, string)>();
            public readonly List<(Nemesis n, string line)> nemeses = new List<(Nemesis, string)>();
            public readonly List<(Secret s, string line)> secrets = new List<(Secret, string)>();
        }

        private static Model model;
        private static float modelAt = -1f;
        private static Pawn modelFocus;
        private static int modelView = -1;

        private static Model Build(CouncilGameComponent comp)
        {
            var m = new Model();
            // The colony in view's own people with more than one colony, everyone a click away (UI/ColonyView.cs).
            var colonists = PawnsFinder.AllMaps_FreeColonists.Where(p => !p.IsQuestLodger() && p.RaceProps.Humanlike && ColonyView.Shows(p)).ToList();
            bool on = ColonyCouncilMod.Settings.socialWeb;
            m.grouped = on && GroupLife.Active;
            m.cliques = on && !m.grouped ? comp.social.Cliques.Where(c => c.members.Count(Shown) >= 2).ToList() : new List<Clique>();
            if (m.grouped) m.groups = Groups.All.Where(g => g.members.Count(x => Shown(x.pawn)) >= 2).OrderBy(g => g.formed).ToList();
            // Circle (or group) members next to each other, so the web can mark each with one band.
            m.colonists = m.grouped
                ? colonists.OrderBy(p => GroupIndex(m.groups, p)).ThenBy(p => p.LabelShort).ToList()
                : colonists.OrderBy(p => CliqueIndex(m.cliques, p)).ThenBy(p => p.LabelShort).ToList();
            m.ties = on ? comp.social.ties.Where(t => Shown(t.a) && Shown(t.b) && t.announced && colonists.Contains(t.a) && colonists.Contains(t.b)).ToList()
                : new List<SocialTie>();
            foreach (var t in m.ties)
            {
                string a = ThingRefs.Link(t.a.LabelShort, ThingRefs.Of(t.a)), b = ThingRefs.Link(t.b.LabelShort, ThingRefs.Of(t.b));
                m.tieNames[t] = t.kind == TieKind.Mentor && t.skill != null ? a + " → " + b + " (" + t.skill.label + ")" : a + " & " + b;
            }
            if (ColonyCouncilMod.Settings.vendettas)
                foreach (var v in comp.vendettas.vendettas.Where(v => v.avenger != null && !v.avenger.Dead && v.avenger.IsColonist && v.faction != null && (focus == null || v.avenger == focus))
                             .OrderBy(v => v.settled).ThenByDescending(v => v.tick).Take(10))
                {
                    // An open one's debt is drawn as marks beside the line (DrawVendettas), so its words leave out the count.
                    string key = v.settled ? v.LineKey : v.kidnapped ? "CC_UiRevCP_VendettaTaken" : "CC_UiRevCP_Vendetta";
                    string line = key.Translate(v.avenger.LabelShort, v.faction.Name, v.victim, v.kills, Vendetta.KillsToSettle).Resolve();
                    m.vendettas.Add((v, PaneLinks.Mark(PaneLinks.Mark(line, v.avenger), v.faction)));
                }
            if (ColonyCouncilMod.Settings.nemeses)
                foreach (var n in comp.nemeses.all.Where(n => n.announced && (focus == null || n.victim == focus)).OrderBy(n => n.ended).ThenByDescending(n => n.tick).Take(10))
                    m.nemeses.Add((n, PaneLinks.Mark(n.Line, n.victim)));
            if (ColonyCouncilMod.Settings.secrets)
                foreach (var s in comp.secrets.secrets.Where(s => s.owner != null && !s.owner.Dead && s.owner.IsColonist && (focus == null || s.owner == focus)
                                                                  && (s.revealed || s.knowers.Count > 0 || Prefs.DevMode)).OrderBy(s => s.revealed))
                {
                    string line;
                    if (s.revealed) line = "CC_Social_SecretOut".Translate(s.owner.LabelShort, s.def.label).Resolve();
                    else if (s.knowers.Count > 0) line = "CC_Social_SecretKnown".Translate(s.owner.LabelShort, TextUtil.JoinAnd(s.knowers.Select(k => k.LabelShort).ToList())).Resolve();
                    else line = "(dev) " + s.owner.LabelShort + ": " + s.def.label;
                    var named = new List<Pawn> { s.owner };
                    named.AddRange(s.knowers);
                    m.secrets.Add((s, PaneLinks.Mark(line, named)));
                }
            return m;
        }

        /// <summary>Where someone sits on the web: with their first group.</summary>
        private static int GroupIndex(List<SocialGroup> groups, Pawn p)
        {
            var first = Groups.Primary(p);
            int i = first != null ? groups.IndexOf(first) : -1;
            return i >= 0 ? i : groups.Count;
        }

        private static int CliqueIndex(List<Clique> cliques, Pawn p)
        {
            for (int i = 0; i < cliques.Count; i++)
                if (cliques[i].members.Contains(p)) return i;
            return cliques.Count;
        }

        public static void Draw(Rect rect, CouncilGameComponent comp)
        {
            if (model == null || Time.realtimeSinceStartup - modelAt > 0.5f || modelFocus != focus || modelView != ColonyView.Version)
            {
                model = Build(comp);
                modelAt = Time.realtimeSinceStartup;
                modelView = ColonyView.Version;
                modelFocus = focus;
            }
            var m = model;
            if (focus != null && !m.colonists.Contains(focus)) focus = null;

            // Header, with the view switch and the filter on the right.
            viewLabels ??= new List<string> { "CC_UI_View_List".Translate(), "CC_UI_View_Web".Translate() };
            float modesW = UiKit.ModesWidth(viewLabels);
            float reserve = 220f + 8f + modesW + (Prefs.DevMode ? 306f : 0f);
            float top = UiKit.PageHeader(rect, Icons.Bonds, "CC_Tab_Bonds".Translate(), "CC_UI_Sub_Bonds".Translate(),
                "CC_UI_Stat_Bonds".Translate(m.ties.Count).Resolve(), null, reserve, "CC_Social_Intro".Translate());
            float bx = rect.xMax - 220f;
            var filterRect = new Rect(bx, rect.y + 6f, 220f, 30f);
            if (UiKit.ActButton(filterRect, UiKit.Fit("CC_Social_Filter".Translate() + ": " + (focus?.LabelShort ?? "CC_Social_Everyone".Translate().ToString()), 200f), null))
            {
                var options = new List<FloatMenuOption> { new FloatMenuOption("CC_Social_Everyone".Translate(), () => focus = null) };
                options.AddRange(m.colonists.OrderBy(p => p.LabelShort).Select(p => new FloatMenuOption(p.LabelShort, () => focus = p)));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            // The same bonds shown two ways: the design's modes switch, as on the region's Map or List.
            bx -= 8f + modesW;
            int picked = UiKit.Modes(new Rect(bx, rect.y + 8f, modesW, UiKit.ModesHeight), viewLabels, mode == Mode.List ? 0 : 1);
            if (picked >= 0) mode = picked == 0 ? Mode.List : Mode.Web;
            if (Prefs.DevMode) DevButtons(new Rect(bx - 306f, rect.y + 6f, 300f, 30f), comp);

            var body = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            if (!ColonyCouncilMod.Settings.socialWeb)
            {
                DrawList(body, comp, m);
                return;
            }
            if (mode == Mode.Web) DrawWeb(body, m);
            else DrawList(body, comp, m);
        }

        private static void DevButtons(Rect r, CouncilGameComponent comp)
        {
            if (Find.CurrentMap == null) return;
            if (UiKit.ActButton(new Rect(r.x, r.y, 120f, r.height), "Dev: dream", null))
            {
                var dreamer = focus ?? Find.CurrentMap.mapPawns.FreeColonistsSpawned.Where(p => !p.DevelopmentalStage.Baby()).RandomElementWithFallback();
                if (dreamer == null || !comp.dreams.TryDream(comp, dreamer, false)) Messages.Message("No dream fits right now.", MessageTypeDefOf.RejectInput, false);
            }
            if (UiKit.ActButton(new Rect(r.x + 126f, r.y, 170f, r.height), "Dev: social event", null))
            {
                var pawns = Find.CurrentMap.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && !p.DevelopmentalStage.Baby()).ToList();
                if (!SocialEvents.TryOne(comp, Find.CurrentMap, pawns)) Messages.Message("No social event fits right now.", MessageTypeDefOf.RejectInput, false);
            }
        }

        // ---------------- The web ----------------

        private static readonly List<Vector2> nodes = new List<Vector2>();
        private static readonly HashSet<Pawn> litNeighbors = new HashSet<Pawn>();
        private static readonly Dictionary<Pawn, int> index = new Dictionary<Pawn, int>();
        private static readonly Dictionary<long, int> pairSeen = new Dictionary<long, int>();
        private static readonly Dictionary<long, int> pairCount = new Dictionary<long, int>();

        private static void DrawWeb(Rect rect, Model m)
        {
            const float legendH = 26f;
            var area = new Rect(rect.x, rect.y, rect.width, rect.height - legendH - 4f);
            UiKit.Section(area);
            int n = m.colonists.Count;
            if (n == 0)
            {
                UiKit.EmptyState(area, Icons.Bonds, "CC_People_None".Translate());
                return;
            }

            // Place everyone on a circle; portraits shrink as the colony grows.
            var center = area.center;
            float half = Mathf.Min(area.width, area.height) / 2f;
            float d = 52f;
            float radius = half - d / 2f - 22f;
            for (int i = 0; i < 2; i++)
            {
                d = n == 1 ? 56f : Mathf.Clamp(2f * Mathf.PI * radius / n * 0.55f, 24f, 56f);
                radius = Mathf.Max(10f, half - d / 2f - 22f);
            }
            nodes.Clear();
            index.Clear();
            for (int i = 0; i < n; i++)
            {
                float a = -Mathf.PI / 2f + 2f * Mathf.PI * i / n;
                nodes.Add(n == 1 ? center : center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                index[m.colonists[i]] = i;
            }

            // Who's under the mouse (or picked in the filter): their bonds stand out, the rest fade.
            Pawn hovered = null;
            var mouse = Event.current.mousePosition;
            for (int i = 0; i < n; i++)
                if ((mouse - nodes[i]).sqrMagnitude <= (d / 2f + 2f) * (d / 2f + 2f) && Mouse.IsOver(area))
                    hovered = m.colonists[i];
            var lit = hovered ?? focus;
            litNeighbors.Clear();
            if (lit != null)
                foreach (var t in m.ties)
                    if (t.Involves(lit)) litNeighbors.Add(t.Other(lit));

            // Circles: a soft gold band through their members, like beads on a string. Groups: a band of each one's
            // colour through its people, its name inside the ring.
            if (n > 2)
            {
                foreach (var c in m.cliques)
                    DrawCliqueArc(c, m, center, radius, n, d * 0.45f);
                for (int g = 0; g < m.groups.Count; g++)
                    DrawGroupArc(m.groups[g], m, center, radius, n, d, lit);
            }

            // The bonds: dim ones first, lit ones on top.
            pairSeen.Clear();
            pairCount.Clear();
            foreach (var t in m.ties)
            {
                long key = PairKey(t);
                pairCount[key] = pairCount.TryGetValue(key, out int c) ? c + 1 : 1;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var t in m.ties)
                {
                    bool on = lit != null && t.Involves(lit);
                    if (pass == 0 ? on : !on) continue;
                    if (!index.TryGetValue(t.a, out int ia) || !index.TryGetValue(t.b, out int ib)) continue;
                    long key = PairKey(t);
                    int k = pairSeen.TryGetValue(key, out int s) ? s : 0;
                    pairSeen[key] = k + 1;
                    DrawTieLine(nodes[ia], nodes[ib], t, d, lit == null ? 1 : on ? 2 : 0, k - (pairCount[key] - 1) / 2f);
                }
            }

            // The people.
            Text.Font = GameFont.Tiny;
            float labelW = n == 1 ? 160f : Mathf.Clamp(2f * Mathf.PI * radius / n - 6f, 40f, 140f);
            for (int i = 0; i < n; i++)
            {
                var p = m.colonists[i];
                bool near = lit == null || p == lit || litNeighbors.Contains(p);
                float alpha = near ? 1f : 0.35f;
                var nr = new Rect(nodes[i].x - d / 2f, nodes[i].y - d / 2f, d, d);
                if (p == lit) UiKit.DiscFill(nr.ExpandedBy(5f), UiKit.WithAlpha(UiKit.Gold, 0.3f));
                var comp = CouncilGameComponent.Instance;
                UiKit.Portrait(nr, p, comp != null ? UiKit.TrustColor(comp.standings.TrustOf(p)) : UiKit.Neutral, alpha);
                // The name under the portrait, kept inside the panel.
                float lx = Mathf.Clamp(nodes[i].x - labelW / 2f, area.x + 2f, Mathf.Max(area.x + 2f, area.xMax - 2f - labelW));
                var lr = new Rect(lx, nr.yMax + 1f, Mathf.Min(labelW, area.width - 4f), 18f);
                UiKit.LabelFit(lr, p.LabelShort, UiKit.WithAlpha(UiKit.Ink, p == lit ? 1f : near ? 0.85f : 0.35f), GameFont.Tiny, TextAnchor.UpperCenter);
                var pawn = p;
                TooltipHandler.TipRegion(nr, () => NodeTip(pawn, m), p.thingIDNumber ^ 0x0B0D);
                if (Widgets.ButtonInvisible(nr)) focus = focus == p ? null : p;
            }
            Text.Font = GameFont.Small;
            if (m.ties.Count == 0) UiKit.LabelFit(new Rect(area.x + 10f, area.y + 8f, area.width - 20f, 22f), "CC_Social_None".Translate(), UiKit.Faint);

            DrawLegend(new Rect(rect.x, rect.yMax - legendH, rect.width, legendH), m.cliques.Count > 0 || m.groups.Count > 0, m.grouped);
        }

        private static long PairKey(SocialTie t)
        {
            int x = t.a.thingIDNumber, y = t.b.thingIDNumber;
            return x < y ? ((long)x << 32) | (uint)y : ((long)y << 32) | (uint)x;
        }

        /// <summary>A line between two portraits, meeting their rings; mode 0 faded, 1 normal, 2 lit.</summary>
        private static void DrawTieLine(Vector2 a, Vector2 b, SocialTie t, float d, int mode, float offsetIndex)
        {
            var dir = b - a;
            float len = dir.magnitude;
            if (len < d) return;
            dir /= len;
            var normal = new Vector2(-dir.y, dir.x) * (offsetIndex * 5f);
            var from = a + dir * (d / 2f + 1f) + normal;
            var to = b - dir * (d / 2f + 1f) + normal;
            float strength = Mathf.Clamp01(t.strength / 100f);
            float width = 1.5f + 3f * strength + (mode == 2 ? 1f : 0f);
            float alpha = mode == 0 ? 0.1f : mode == 2 ? 1f : 0.45f + 0.45f * strength;
            Widgets.DrawLine(from, to, UiKit.WithAlpha(UiKit.TieColor(t.kind), alpha), width);
            // A mentor's line (drawn from teacher to student) ends in a dot at the student.
            if (t.kind == TieKind.Mentor && mode != 0) UiKit.DiscFill(new Rect(to.x - 4f, to.y - 4f, 8f, 8f), UiKit.WithAlpha(UiKit.TieColor(t.kind), alpha));
        }

        private static void DrawCliqueArc(Clique c, Model m, Vector2 center, float r, int n, float width)
        {
            int first = -1, last = -1;
            for (int i = 0; i < m.colonists.Count; i++)
            {
                if (!c.members.Contains(m.colonists[i])) continue;
                if (first < 0) first = i;
                last = i;
            }
            if (first < 0 || last <= first) return;
            float step = 2f * Mathf.PI / n;
            float a0 = -Mathf.PI / 2f + first * step - step * 0.35f;
            float a1 = -Mathf.PI / 2f + last * step + step * 0.35f;
            var color = UiKit.WithAlpha(CliqueColor, 0.18f);
            int segs = Mathf.Max(2, Mathf.CeilToInt((a1 - a0) / 0.06f));
            var prev = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
            for (int s = 1; s <= segs; s++)
            {
                float a = Mathf.Lerp(a0, a1, s / (float)segs);
                var p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                Widgets.DrawLine(prev, p, color, width);
                prev = p;
            }
        }

        /// <summary>
        /// A group's band on the web: an arc of its colour through its people where they sit together (with their first
        /// group), a dot of its colour on anyone else in it, and its name inside the ring.
        /// </summary>
        private static void DrawGroupArc(SocialGroup g, Model m, Vector2 center, float r, int n, float d, Pawn lit)
        {
            var color = GroupText.ColorOf(g);
            bool on = lit == null || g.Has(lit);
            float alpha = on ? 1f : 0.35f;
            float step = 2f * Mathf.PI / n;
            int first = -1, last = -1;
            var loose = new List<int>();
            for (int i = 0; i < m.colonists.Count; i++)
            {
                var p = m.colonists[i];
                if (!g.Has(p)) continue;
                if (Groups.Primary(p) == g)
                {
                    if (first < 0) first = i;
                    last = i;
                }
                else loose.Add(i);
            }
            if (first >= 0)
            {
                float a0 = -Mathf.PI / 2f + first * step - step * 0.35f;
                float a1 = -Mathf.PI / 2f + last * step + step * 0.35f;
                var band = UiKit.WithAlpha(color, 0.24f * alpha);
                int segs = Mathf.Max(2, Mathf.CeilToInt((a1 - a0) / 0.06f));
                var prev = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                for (int s = 1; s <= segs; s++)
                {
                    float a = Mathf.Lerp(a0, a1, s / (float)segs);
                    var pt = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    Widgets.DrawLine(prev, pt, band, d * 0.45f);
                    prev = pt;
                }
                // Its name, inside the ring at the middle of its band.
                float mid = (a0 + a1) / 2f;
                var at = center + new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * (r - d / 2f - 20f);
                Text.Font = GameFont.Tiny;
                string name = g.Name;
                float w = Mathf.Min(140f, Text.CalcSize(name).x + 6f);
                var lr = new Rect(at.x - w / 2f, at.y - 9f, w, 18f);
                Widgets.DrawBoxSolid(lr, UiKit.WithAlpha(UiKit.Shade, 0.45f * alpha));
                UiKit.LabelFit(lr, name, UiKit.WithAlpha(color, alpha), GameFont.Tiny, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(lr, () => GroupTip(g), g.id ^ 0x3E11);
            }
            // Someone in it whose first group is another: a dot of its colour by their portrait.
            foreach (int i in loose)
            {
                float a = -Mathf.PI / 2f + i * step;
                var pt = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r + d / 2f + 2f) + new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (d * 0.3f);
                UiKit.DiscFill(new Rect(pt.x - 4f, pt.y - 4f, 8f, 8f), UiKit.WithAlpha(color, 0.9f * alpha));
            }
        }

        private static string GroupTip(SocialGroup g)
        {
            var lines = new List<string> { g.Name.CapitalizeFirst(), g.why ?? "" };
            lines.Add("CC_Group_Card_Cohesion".Translate(GroupText.Cohesion(g.cohesion), g.cohesion.ToString("0")).Resolve());
            if (g.norms.Count > 0) lines.Add("CC_Group_Card_Ways".Translate(GroupText.NormWords(g)).Resolve());
            foreach (var mem in g.members.Where(x => x.pawn != null))
                lines.Add("  " + mem.pawn.LabelShort + (mem.role != GroupRole.None ? ": " + GroupText.Role(mem.role) : ""));
            return string.Join("\n", lines);
        }

        private static string NodeTip(Pawn p, Model m)
        {
            var lines = new List<string> { p.LabelShortCap };
            var clique = m.cliques.FirstOrDefault(c => c.members.Contains(p));
            if (clique != null) lines.Add(clique.name.Colorize(CliqueColor));
            foreach (var g in m.groups.Where(g => g.Has(p)))
                lines.Add((g.Name.CapitalizeFirst() + ": " + GroupText.Role(g.RoleOf(p))).Colorize(GroupText.ColorOf(g)));
            foreach (var t in m.ties.Where(t => t.Involves(p)).OrderByDescending(t => t.strength))
                lines.Add(t.Other(p).LabelShort + ": " + t.Label + " (" + t.strength.ToString("0") + ")");
            lines.Add("");
            lines.Add("CC_UI_Web_Click".Translate(p.LabelShort));
            return string.Join("\n", lines);
        }

        private static void DrawLegend(Rect r, bool circles, bool grouped)
        {
            float x = r.x + 4f;
            Text.Font = GameFont.Tiny;
            foreach (var kind in new[] { TieKind.Friends, TieKind.Rivals, TieKind.Comrades, TieKind.Mentor })
            {
                string label = ("CC_Tie_" + kind).Translate().CapitalizeFirst();
                float w = Text.CalcSize(label).x;
                if (x + 26f + w > r.xMax) break;
                Widgets.DrawLine(new Vector2(x, r.center.y), new Vector2(x + 18f, r.center.y), UiKit.TieColor(kind), 3f);
                UiKit.LabelFit(new Rect(x + 22f, r.y, w + 4f, r.height), label, UiKit.Faint, GameFont.Tiny);
                x += 22f + w + 14f;
            }
            if (circles)
            {
                string label = (grouped ? "CC_Social_Groups" : "CC_Social_Cliques").Translate();
                float w = Text.CalcSize(label).x;
                if (x + 26f + w <= r.xMax)
                {
                    Widgets.DrawLine(new Vector2(x, r.center.y), new Vector2(x + 18f, r.center.y), UiKit.WithAlpha(CliqueColor, 0.45f), 5f);
                    UiKit.LabelFit(new Rect(x + 22f, r.y, w + 4f, r.height), label, UiKit.Faint, GameFont.Tiny);
                    x += 22f + w + 14f;
                }
            }
            string hint = "CC_UI_Web_Legend".Translate();
            if (r.xMax - x > 60f) UiKit.LabelFit(new Rect(x, r.y, r.xMax - x - 4f, r.height), hint, UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleRight);
            Text.Font = GameFont.Small;
        }

        // ---------------- The list ----------------

        private static void DrawList(Rect rect, CouncilGameComponent comp, Model m)
        {
            var ties = focus == null ? m.ties : m.ties.Where(t => t.Involves(focus)).ToList();
            var view = new Rect(0f, 0f, rect.width - 16f, height);
            Widgets.BeginScrollView(rect, ref scroll, view);
            float cy = 0f;
            float w = view.width;
            cy += UiKit.Paragraph(0f, cy, w, "CC_Social_Intro".Translate(), UiKit.Faint) + 10f;
            if (ties.Count == 0 && ColonyCouncilMod.Settings.socialWeb) cy += UiKit.EmptyState(0f, cy, w, Icons.Bonds, "CC_Social_None".Translate(), 90f);

            if (m.grouped) cy += DrawGroups(comp, m, w, cy);
            var cliques = focus == null ? m.cliques : m.cliques.Where(c => c.members.Contains(focus)).ToList();
            if (cliques.Count > 0)
            {
                cy += UiKit.SectionTitle(0f, cy, w, "CC_Social_Cliques".Translate(), cliques.Count, Icons.Bonds, CliqueColor);
                for (int i = 0; i < cliques.Count; i++)
                {
                    var c = cliques[i];
                    float h = CliqueRow(c, 0f, cy, w, i);
                    cy += h + 2f;
                }
                cy += 12f;
            }

            foreach (var kind in new[] { TieKind.Friends, TieKind.Rivals, TieKind.Comrades, TieKind.Mentor })
            {
                var list = ties.Where(t => t.kind == kind).OrderByDescending(t => t.strength).ToList();
                if (list.Count == 0) continue;
                cy += UiKit.SectionTitle(0f, cy, w, ("CC_TieKind_" + kind).Translate(), list.Count, Icons.For(kind), UiKit.TieColor(kind));
                for (int i = 0; i < list.Count; i++)
                {
                    DrawTie(new Rect(0f, cy, w, RowH), list[i], i, m.tieNames.TryGetValue(list[i], out var names) ? names : null);
                    cy += RowH;
                }
                cy += 12f;
            }
            if (ColonyCouncilMod.Settings.vendettas) cy += DrawVendettas(m, w, cy);
            if (ColonyCouncilMod.Settings.nemeses) cy += DrawNemeses(m, w, cy);
            if (ColonyCouncilMod.Settings.secrets) cy += DrawSecrets(m, w, cy);
            height = Mathf.Max(cy, 100f);
            Widgets.EndScrollView();
        }

        /// <summary>A circle's name, then its members as chips, wrapping. Returns the row's height.</summary>
        private static float CliqueRow(Clique c, float x, float y, float w, int i)
        {
            const float nameW = 200f;
            float chipsW = Mathf.Max(100f, w - nameW - 10f);
            // Lay the chips out first, to know the height.
            float cx = 0f, rows = 1f;
            var members = c.members.Where(Shown).ToList();
            Text.Font = GameFont.Small;
            foreach (var p in members)
            {
                float cw = Mathf.Min(150f, 22f + 5f + Text.CalcSize(p.LabelShort).x) + 8f;
                if (cx > 0f && cx + cw > chipsW)
                {
                    cx = 0f;
                    rows++;
                }
                cx += cw;
            }
            float h = Mathf.Max(RowH, rows * 26f + 2f);
            var r = new Rect(x, y, w, h);
            UiKit.Zebra(r, i);
            UiKit.Icon(new Rect(x + 6f, y + 6f, 16f, 16f), Icons.Bonds, CliqueColor);
            UiKit.LabelFit(new Rect(x + 28f, y + 2f, nameW - 30f, 24f), c.name, CliqueColor);
            TooltipHandler.TipRegion(new Rect(x, y, nameW, h), "CC_Social_CliqueTip".Translate());
            cx = 0f;
            float cy = y + 2f;
            foreach (var p in members)
            {
                float cw = Mathf.Min(150f, 22f + 5f + Text.CalcSize(p.LabelShort).x) + 8f;
                if (cx > 0f && cx + cw > chipsW)
                {
                    cx = 0f;
                    cy += 26f;
                }
                UiKit.PawnChip(x + nameW + cx, cy + 2f, p, 22f, true, 150f, link: true);
                cx += cw;
            }
            return h;
        }

        /// <summary>
        /// The groups as cards (the filter shows the colonist's own, and the one they're finding their way into), then
        /// newcomers no group has yet, then the groups that are no more.
        /// </summary>
        private static float DrawGroups(CouncilGameComponent comp, Model m, float width, float y)
        {
            var t = GroupTracker.Instance;
            if (t == null) return 0f;
            float start = y;
            var shown = focus == null
                ? m.groups
                : m.groups.Where(g => g.Has(focus) || t.NewcomerOf(focus)?.groupId == g.id).ToList();
            y += UiKit.SectionTitle(0f, y, width, "CC_Social_Groups".Translate(), shown.Count, Icons.Bonds, UiKit.Gold);
            if (shown.Count == 0)
            {
                UiKit.EmptyLine(new Rect(0f, y, width, UiKit.RowDense + 4f), (focus == null ? "CC_Social_GroupsNone" : "CC_Social_GroupsNoneFor").Translate(focus?.LabelShort ?? "").Resolve());
                y += UiKit.RowDense + 10f;
            }
            foreach (var g in shown)
            {
                float h = GroupView.Card(0f, y, width, g, t, false);
                GroupView.Card(0f, y, width, g, t, true);
                y += h + 8f;
            }
            // Newcomers with no group to find their way into yet.
            var alone = t.newcomers.Where(n => n.pawn != null && !n.pawn.Dead && n.pawn.IsColonist && t.Get(n.groupId) == null && (focus == null || n.pawn == focus)).ToList();
            if (alone.Count > 0)
            {
                UiKit.LabelFit(new Rect(0f, y, width, 22f), "CC_Social_Outsiders".Translate(TextUtil.JoinAnd(alone.Select(n => n.pawn.LabelShort).ToList())).Resolve(), UiKit.Cool);
                TooltipHandler.TipRegion(new Rect(0f, y, width, 22f), "CC_Group_OutsiderTip".Translate());
                y += 24f;
            }
            // Everyone else outside every group, and why (decision 13 of the review): Barr, at odds with half the colony,
            // belonged nowhere visible.
            if (shown.Count > 0)
            {
                var newOnes = new HashSet<Pawn>(alone.Select(n => n.pawn));
                var outside = m.colonists.Where(p => !newOnes.Contains(p) && (focus == null || p == focus) && Groups.Of(p).Count == 0)
                    .Select(p => (p, why: GroupText.OutsideWhy(p))).Where(x => x.why != null).ToList();
                if (outside.Count > 0)
                {
                    string names = TextUtil.JoinAnd(outside.Select(x => "CC_Social_OutsideOne".Translate(x.p.Named("PAWN"), x.why.Named("WHY")).Resolve()).ToList());
                    float h = UiKit.Paragraph(0f, y, width, "CC_Social_OutsideAll".Translate(names.Named("NAMES")).Resolve(), UiKit.Cool);
                    TooltipHandler.TipRegion(new Rect(0f, y, width, h), "CC_Group_OutsideTip".Translate());
                    y += h + 4f;
                }
            }
            var past = t.past.Where(pg => focus == null || pg.members.Contains(focus.thingIDNumber)).Reverse().Take(5).ToList();
            if (past.Count > 0)
            {
                UiKit.LabelFit(new Rect(0f, y, width, 20f), "CC_Social_PastGroups".Translate(), UiKit.Dim, GameFont.Tiny);
                y += 20f;
                foreach (var pg in past)
                {
                    string line = "CC_Social_PastGroup".Translate(pg.name.CapitalizeFirst(), GroupText.Day(pg.formed), GroupText.Day(pg.ended), pg.how ?? "").Resolve();
                    UiKit.LabelFit(new Rect(10f, y, width - 10f, 20f), line, UiKit.Faint, GameFont.Tiny);
                    y += 20f;
                }
            }
            return y - start + 12f;
        }

        private static float DrawVendettas(Model m, float width, float y)
        {
            var list = m.vendettas;
            if (list.Count == 0) return 0f;
            float start = y;
            y += UiKit.SectionTitle(0f, y, width, "CC_Social_Vendettas".Translate(), list.Count, Icons.Vendetta, UiKit.Sour);
            for (int i = 0; i < list.Count; i++)
            {
                var (v, line) = list[i];
                var r = new Rect(0f, y, width, RowH);
                UiKit.Zebra(r, i);
                UiKit.Portrait(new Rect(4f, y + 3f, 22f, 22f), v.avenger, v.settled ? UiKit.Faint : UiKit.Sour);
                // On the right: the people it is sworn against by their own icon in their colour, and an open one's debt as
                // marks, one filled for each paid of the three that settle it.
                float right = width - 4f;
                right -= VendettaPeople(new Rect(right - 20f, y + 4f, 20f, 20f), v);
                if (!v.settled)
                {
                    int paid = CouncilPeopleLooksMath.Paid(v.kills, Vendetta.KillsToSettle);
                    float mw = (Vendetta.KillsToSettle - 1) * 11f + 7f;
                    var marks = new Rect(right - mw - 6f, y, mw + 6f, RowH);
                    UiKitCouncilPeople.Marks(marks.x + 3f, y + RowH / 2f, Vendetta.KillsToSettle, paid, UiKit.Sour);
                    TooltipHandler.TipRegion(marks, "CC_UiRevCP_VendettaPaid".Translate(paid.Named("PAID"), Vendetta.KillsToSettle.Named("OF")).Resolve());
                    right = marks.x - 4f;
                }
                LinkText.Line(new Rect(32f, y, Mathf.Max(0f, right - 32f), RowH), line, v.settled ? UiKit.Faint : UiKit.Ink);
                y += RowH;
            }
            return y - start + UiKit.SectionGap;
        }

        /// <summary>The people of a vendetta by their own icon in their colour (faint once settled), its name on hover. Returns the width used.</summary>
        private static float VendettaPeople(Rect r, Vendetta v)
        {
            Texture2D icon = null;
            var color = UiKit.Faint;
            try
            {
                icon = v.faction?.def?.FactionIcon;
                if (icon == BaseContent.BadTex) icon = null;
                if (v.faction != null) color = v.faction.Color;
            }
            catch (System.Exception)
            {
                icon = null;
            }
            if (icon == null) return 0f;
            UiKit.Icon(r, icon, v.settled ? UiKit.WithAlpha(color, 0.45f) : color);
            if (v.faction != null) TooltipHandler.TipRegion(r, v.faction.Name);
            return r.width + 6f;
        }

        private static float DrawNemeses(Model m, float width, float y)
        {
            var list = m.nemeses;
            if (list.Count == 0) return 0f;
            float start = y;
            y += UiKit.SectionTitle(0f, y, width, "CC_Social_Nemeses".Translate(), list.Count, Icons.Nemesis, UiKit.Sour);
            for (int i = 0; i < list.Count; i++)
            {
                var (n, line) = list[i];
                var r = new Rect(0f, y, width, RowH);
                UiKit.Zebra(r, i);
                NemesisPicture(new Rect(4f, y + 3f, 22f, 22f), n);
                LinkText.Line(new Rect(32f, y, width - 36f, RowH), line, n.ended ? UiKit.Faint : UiKit.Ink);
                if (n.endText != null) TooltipHandler.TipRegion(r, n.endText);
                y += RowH;
            }
            return y - start + UiKit.SectionGap;
        }

        /// <summary>
        /// Who a nemesis is: a person by their face in a ring of the colony's grudge (faint once it ended), a beast by its own
        /// kind's picture, and the nemesis mark when neither can be drawn.
        /// </summary>
        private static void NemesisPicture(Rect r, Nemesis n)
        {
            var ring = n.ended ? UiKit.Faint : UiKit.Sour;
            var who = n.pawn;
            try
            {
                if (who != null && !who.Discarded && who.RaceProps != null && who.RaceProps.Humanlike)
                {
                    UiKit.Portrait(r, who, ring, n.ended ? 0.6f : 1f);
                    return;
                }
                var kind = who?.def;
                if (kind != null && Widgets.CanDrawIconFor(kind))
                {
                    UiKit.DiscFill(r, UiKit.PortraitBack);
                    UiKit.RingDraw(r, ring);
                    GUI.color = n.ended ? UiKit.WithAlpha(Color.white, 0.6f) : Color.white;
                    Widgets.DefIcon(r.ContractedBy(3f), kind);
                    GUI.color = Color.white;
                    return;
                }
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("bonds page: a nemesis's picture", e);
            }
            UiKit.Icon(new Rect(r.x + 2f, r.y + 2f, UiKit.IconRow, UiKit.IconRow), Icons.Nemesis, ring);
        }

        /// <summary>Only what the colony could know: who has confided in whom (not what), and secrets that are out.</summary>
        private static float DrawSecrets(Model m, float width, float y)
        {
            var list = m.secrets;
            if (list.Count == 0) return 0f;
            float start = y;
            y += UiKit.SectionTitle(0f, y, width, "CC_Social_Secrets".Translate(), list.Count, Icons.Secret);
            for (int i = 0; i < list.Count; i++)
            {
                var (s, line) = list[i];
                var r = new Rect(0f, y, width, RowH);
                UiKit.Zebra(r, i);
                UiKit.RowHover(r);
                var color = s.revealed ? (s.def.good ? UiKit.Warm : UiKit.Sour) : UiKit.Faint;
                UiKit.Portrait(new Rect(4f, y + 3f, 22f, 22f), s.owner, color);
                LinkText.Line(new Rect(32f, y, width - 36f, RowH), line, s.revealed ? UiKit.Ink : UiKit.Faint);
                var secret = s;
                if (s.revealed) TooltipHandler.TipRegion(r, () => secret.Truth, s.GetHashCode());
                else if (Prefs.DevMode) TooltipHandler.TipRegion(r, () => "(dev) " + secret.Truth, s.GetHashCode());
                y += RowH;
            }
            return y - start + UiKit.SectionGap;
        }

        private static List<string> viewLabels;

        private static void DrawTie(Rect r, SocialTie t, int i, string linked)
        {
            UiKit.Zebra(r, i);
            UiKit.RowHover(r);
            var color = UiKit.TieColor(t.kind);
            // The two of them: overlapping portraits facing each other, then their names.
            UiKit.Portrait(new Rect(r.x + 4f, r.y + 3f, 22f, 22f), t.a, color, 1f, FaceTurn.Right);
            UiKit.Portrait(new Rect(r.x + 20f, r.y + 3f, 22f, 22f), t.b, color, 1f, FaceTurn.Left);
            // The two names lead to their cards; the rest of the row shows the first of them on the map.
            float nameW = Mathf.Min(280f, r.width * 0.42f);
            var nameRect = new Rect(r.x + 48f, r.y, nameW - 50f, r.height);
            LinkText.Line(nameRect, linked ?? t.a.LabelShort + " & " + t.b.LabelShort, UiKit.Ink);
            float bx = r.x + nameW + 4f;
            float barW = Mathf.Min(150f, Mathf.Max(60f, r.width * 0.2f));
            UiKit.Bar(new Rect(bx, r.y + 10f, barW, 8f), t.strength / 100f, color);
            string stage = (t.strength >= 70f ? "CC_Social_Deep" : t.strength >= 45f ? "CC_Social_Solid" : "CC_Social_Weak").Translate();
            UiKit.LabelFit(new Rect(bx + barW + 8f, r.y, 64f, r.height), stage, UiKit.Faint, GameFont.Tiny);
            string last = t.history.Count > 0 ? t.history[t.history.Count - 1] : "";
            float noteX = bx + barW + 76f;
            if (r.xMax - noteX > 40f) UiKit.LabelFit(new Rect(noteX, r.y, r.xMax - noteX - 4f, r.height), last, UiKit.Faint, GameFont.Tiny);
            var rest = new Rect(nameRect.xMax, r.y, Mathf.Max(0f, r.xMax - nameRect.xMax), r.height);
            if (Previews.Shown.IsNone) TooltipHandler.TipRegion(r, () => Tip(t), t.GetHashCode());
            if (Widgets.ButtonInvisible(rest) && t.a.Spawned) CameraJumper.TryJumpAndSelect(t.a);
        }

        /// <summary>A bond's tooltip: who, how strong, since when, what happened between them, what they went through together.</summary>
        public static string Tip(SocialTie t)
        {
            var lines = new List<string>
            {
                t.a.LabelShort + " & " + t.b.LabelShort + ": " + t.Label,
                "CC_Social_Strength".Translate(t.strength.ToString("0")),
                "CC_Social_Since".Translate("CC_DayN".Translate(t.formedTick / GenDate.TicksPerDay + 1))
            };
            if (t.kind == TieKind.Mentor && t.skill != null)
                lines.Add("CC_Social_Lessons".Translate(t.skill.label, t.b.LabelShort, t.b.skills?.GetSkill(t.skill)?.Level ?? 0));
            // What a rivalry is about, and the fights two comrades fought near each other (Social/Bonds.cs).
            if (t.kind == TieKind.Rivals && !t.cause.NullOrEmpty()) lines.Add("CC_Bonds_TipCause".Translate(t.cause).Resolve());
            if (t.kind == TieKind.Comrades && Bonds.Danger)
            {
                int fights = Bonds.BattlesTogether(t.a, t.b);
                if (fights > 0) lines.Add("CC_Bonds_TipFights".Translate(fights).Resolve());
            }
            string pair = Bonds.PairLines(t.a, t.b);
            if (!pair.NullOrEmpty()) lines.Add(pair);
            if (t.history.Count > 0) lines.Add("\n" + string.Join("\n", t.history));
            // What the two went through together (Persona/SharedMemories), while social life is on.
            var memories = Persona.On ? SharedMemories.Of(t.a, t.b) : new List<SharedMemory>();
            if (memories.Count > 0)
            {
                lines.Add("\n" + "CC_Social_Memories".Translate());
                foreach (var mem in memories.Take(5)) lines.Add("  " + SharedMemories.Text(mem).CapitalizeFirst());
            }
            var shared = Groups.Shared(t.a, t.b);
            if (shared != null) lines.Add("\n" + "CC_Social_TieGroup".Translate(shared.Name).Resolve());
            lines.Add("\n" + "CC_Social_TieTip_Trust".Translate());
            return string.Join("\n", lines);
        }
    }
}
