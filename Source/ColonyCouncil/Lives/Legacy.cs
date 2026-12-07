using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>Something a dead colonist carried, kept by the person who loved them most.</summary>
    public class Heirloom : IExposable
    {
        public Thing thing;
        public string ofName;
        public Pawn heir;
        public int tick;
        public bool lostNoticed;
        /// <summary>
        /// The thing was already gone when the game was saved (its loss not grieved yet). Any other heirloom that
        /// comes back without its thing belonged to a mod that has since been removed, and is let go without grief.
        /// </summary>
        public bool goneAtSave;

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) goneAtSave = thing == null || thing.Destroyed;
            Scribe_References.Look(ref thing, "thing");
            Scribe_Values.Look(ref ofName, "ofName");
            Scribe_References.Look(ref heir, "heir");
            Scribe_Values.Look(ref tick, "tick");
            Scribe_Values.Look(ref lostNoticed, "lostNoticed");
            Scribe_Values.Look(ref goneAtSave, "goneAtSave");
        }
    }

    /// <summary>
    /// What outlives people, and what marks the stages of a life: heirlooms passed on at death, and children
    /// coming of age, when the council helps choose their path.
    /// </summary>
    public class LegacyTracker : IExposable
    {
        public List<Heirloom> heirlooms = new List<Heirloom>();
        private HashSet<string> children = new HashSet<string>();
        /// <summary>Who came of age recently (for the dilemma about their path).</summary>
        public List<Pawn> cameOfAge = new List<Pawn>();
        private Dictionary<Pawn, int> cameOfAgeTick = new Dictionary<Pawn, int>();
        private List<Pawn> k1;
        private List<int> v1;

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        private static bool Eligible(Pawn p) => People.HasInnerLife(p) && p.IsColonist && !p.IsQuestLodger() && p.RaceProps.Humanlike;

        public Heirloom HeirloomCarriedBy(Pawn p)
        {
            if (p == null) return null;
            foreach (var h in heirlooms)
            {
                if (h.thing == null || h.thing.Destroyed) continue;
                if ((p.equipment?.AllEquipmentListForReading.Contains(h.thing as ThingWithComps) ?? false) || (p.apparel?.WornApparel.Contains(h.thing as Apparel) ?? false)) return h;
                // Carried as a sidearm (Simple Sidearms keeps those in the inventory).
                if (h.thing.def.IsWeapon && (p.inventory?.innerContainer?.Contains(h.thing) ?? false)) return h;
            }
            return null;
        }

        /// <summary>Lets go of an heirloom without grief (sold, given away on purpose).</summary>
        public void Forget(Heirloom h) => heirlooms.Remove(h);

        // ---------------- Heirlooms ----------------

        /// <summary>
        /// Called when a colonist has died: their weapon or hat goes to whoever was closest to them, a partner, a friend or a
        /// relative, by how close they really were, never blood first (FamilyLifeMath.Closeness, Social/FamilyInheritance.cs).
        /// </summary>
        public void Notify_Death(CouncilGameComponent comp, Pawn dead)
        {
            if (!S.heirlooms || dead == null) return;
            Thing thing = dead.equipment?.Primary;
            if (thing == null)
                thing = dead.apparel?.WornApparel.FirstOrDefault(a => a.def.apparel?.layers?.Contains(ApparelLayerDefOf.Overhead) ?? false);
            if (thing == null || thing.Destroyed) return;
            var could = PawnsFinder.AllMaps_FreeColonists.Where(Eligible).Where(p => p != dead && p.relations != null && !p.DevelopmentalStage.Baby()).ToList();
            int i = FamilyLifeMath.Heir(could.Select(p => Inheritance.Closeness(comp, p, dead)).ToList(), FamilyLifeMath.KeepsakeAtLeast);
            if (i < 0) return;
            var heir = could[i];
            heirlooms.Add(new Heirloom { thing = thing, ofName = dead.LabelShort, heir = heir, tick = Find.TickManager.TicksGame });
            string text = "CC_Heirloom_Passed".Translate(heir.Named("PAWN"), dead.Named("OTHER"), thing.def.label.Named("ITEM")).Resolve();
            Notify.Message(text, new LookTargets(heir, thing), MessageTypeDefOf.NeutralEvent, Importance.Notable);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Loss, text, heir));
            comp.journals.Write(heir, "Council_Journal_Heirloom", null, dead.Named("OTHER"), thing.def.label.Named("ITEM"));
        }

        private void CheckHeirlooms(CouncilGameComponent comp)
        {
            foreach (var h in heirlooms.ToList())
            {
                if (h.heir == null || h.heir.Dead || h.heir.Discarded)
                {
                    heirlooms.Remove(h);
                    continue;
                }
                if (h.thing != null && !h.thing.Destroyed) continue;
                // Gone: destroyed, burnt, broken, sold off the map.
                if (!h.lostNoticed && h.heir.IsColonist)
                {
                    h.lostNoticed = true;
                    CouncilGameComponent.GiveThought(h.heir, CouncilDefOf.Council_HeirloomLost, null, -1f, "CC_Cause_HeirloomLost".Translate(h.ofName).Resolve());
                    comp.journals.Write(h.heir, "Council_Journal_HeirloomLost", null, h.ofName.Named("LOST"));
                }
                heirlooms.Remove(h);
            }
        }

        // ---------------- Coming of age ----------------

        private void CheckChildren(CouncilGameComponent comp)
        {
            foreach (var p in PawnsFinder.AllMaps_FreeColonists.ToList().Where(Eligible))
            {
                if (p.DevelopmentalStage.Juvenile())
                {
                    // A newborn: something for the adults to think about.
                    if (children.Add(p.ThingID) && (p.ageTracker?.AgeBiologicalTicks ?? long.MaxValue) < GenDate.TicksPerDay * 3)
                        foreach (var o in PawnsFinder.AllMaps_FreeColonists.ToList().Where(o => o != p && Eligible(o) && !o.DevelopmentalStage.Juvenile()))
                            comp.aspirations.Notify_Event(o, "birth");
                    continue;
                }
                if (!children.Remove(p.ThingID)) continue;
                ComingOfAge(comp, p);
            }
            foreach (var p in cameOfAge.Where(p => p == null || p.Dead || !cameOfAgeTick.TryGetValue(p, out int t) || Find.TickManager.TicksGame - t > GenDate.TicksPerDay * 6).ToList())
            {
                cameOfAge.Remove(p);
                if (p != null) cameOfAgeTick.Remove(p);
            }
        }

        private void ComingOfAge(CouncilGameComponent comp, Pawn p)
        {
            using var _cause = Causes.Push("CC_Cause_ComingOfAge".Translate(p.LabelShort).Resolve());
            // apart: news of someone grown up; family and friends are proud.
            if (!S.comingOfAge) return;
            string text = "CC_ComingOfAge_Text".Translate(p.Named("PAWN")).Resolve();
            Tell.Letter(NewsKind.People, Importance.Notable, null, "CC_ComingOfAge_Label".Translate(p.LabelShort), text, LetterDefOf.PositiveEvent, p);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Life, text, p));
            comp.journals.Write(p, "Council_Journal_ComingOfAge");
            foreach (var o in PawnsFinder.AllMaps_FreeColonists.ToList().Where(o => o != p && Eligible(o) && o.relations != null && !o.DevelopmentalStage.Juvenile()))
            {
                // Their parents (p is their child), by blood or by adoption (Social/FamilyLife.cs), who get on with them
                // (ClosenessMath.KinOpinion): a parent's pride is not by blood alone; one who doesn't is glad as anyone is.
                if (ClosenessMath.OwnKin(true, o.relations.OpinionOf(p)) && o.GetRelations(p).Any(r => r == PawnRelationDefOf.Child || FamilyMath.AdoptedChild(r.defName)))
                {
                    CouncilGameComponent.GiveThought(o, CouncilDefOf.Council_ChildGrown, p);
                    // The memory may have marked them, and they wrote of it in their own words (Persona/Marks.cs): one line.
                    if (!comp.journals.WroteWithin(o)) comp.journals.Write(o, "Council_Journal_ChildGrown", null, p.Named("OTHER"));
                }
                else if (o.relations.OpinionOf(p) >= 20) CouncilGameComponent.GiveThought(o, CouncilDefOf.Council_SawThemGrow, p);
            }
            cameOfAge.Add(p);
            cameOfAgeTick[p] = Find.TickManager.TicksGame;
            // The council is asked what path they should take.
            // The council of their own colony.
            if (S.enableDilemmas) (DilemmaTracker.Of(p) ?? comp.dilemmas).TryFire(true, d => d.Worker is DilemmaWorker_ComingOfAge);
        }

        public void Daily(CouncilGameComponent comp)
        {
            try
            {
                CheckHeirlooms(comp);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("heirlooms", e);
            }
            CheckChildren(comp);
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref heirlooms, "heirlooms", LookMode.Deep);
            // The colony's children (by ThingID) waiting to come of age: those the game has forgotten never will.
            if (Scribe.mode == LoadSaveMode.Saving && children != null && children.Count > 0)
            {
                var known = CouncilGameComponent.KnownPawnIds();
                children.RemoveWhere(id => !known.Contains(id));
            }
            Scribe_Collections.Look(ref children, "children", LookMode.Value);
            Scribe_Collections.Look(ref cameOfAge, "cameOfAge", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.Saving)
                foreach (var k in cameOfAgeTick.Keys.Where(k => k == null || k.Dead || k.Destroyed).ToList()) cameOfAgeTick.Remove(k);
            Scribe_Collections.Look(ref cameOfAgeTick, "cameOfAgeTick", LookMode.Reference, LookMode.Value, ref k1, ref v1, false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (heirlooms == null) heirlooms = new List<Heirloom>();
                // Missing its thing though it was there at saving: the thing's mod was removed. Not a loss to grieve.
                heirlooms.RemoveAll(h => h == null || h.heir == null || (h.thing == null && !h.goneAtSave));
                if (children == null) children = new HashSet<string>();
                if (cameOfAge == null) cameOfAge = new List<Pawn>();
                cameOfAge.RemoveAll(p => p == null);
                if (cameOfAgeTick == null) cameOfAgeTick = new Dictionary<Pawn, int>();
            }
        }
    }

    /// <summary>"Carrying their sword": comfort for whoever carries an heirloom, more for the heir.</summary>
    public class ThoughtWorker_Heirloom : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            var comp = CouncilGameComponent.Instance;
            if (comp?.legacy == null || !ColonyCouncilMod.Settings.heirlooms) return ThoughtState.Inactive;
            var h = comp.legacy.HeirloomCarriedBy(p);
            if (h == null) return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(h.heir == p ? 0 : 1);
        }
    }

    public class Thought_Heirloom : Thought_Situational
    {
        public override string LabelCap
        {
            get
            {
                var h = CouncilGameComponent.Instance?.legacy.HeirloomCarriedBy(pawn);
                string label = base.LabelCap;
                return h?.thing != null ? label.Formatted(h.ofName.Named("LOST"), h.thing.def.label.Named("ITEM")).Resolve().CapitalizeFirst() : label;
            }
        }
    }

    /// <summary>A dilemma about someone who has just come of age: A is them, B (if any) a possible teacher.</summary>
    public class DilemmaWorker_ComingOfAge : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            var comp = CouncilGameComponent.Instance;
            if (comp == null || !ColonyCouncilMod.Settings.comingOfAge || !CanHappenNow(map)) return false;
            foreach (var a in comp.legacy.cameOfAge.Where(p => p != null && p.Spawned && p.Map == map).InRandomOrder())
            {
                if (!def.roleA.Allows(a, null)) continue;
                Pawn b = null;
                if (def.roleB != null)
                {
                    var options = map.mapPawns.FreeColonistsSpawned.Where(p => def.roleB.Allows(p, a)).ToList();
                    // A path that is a seat's work (the fields the reeve's, the animals the herdmaster's: content update A8): its
                    // holder at home teaches, when they could; else the colony's best at it.
                    var holder = def.seat != null ? options.FirstOrDefault(p => Interplay.Holds(p, def.seat.defName)) : null;
                    if (holder != null) options = new List<Pawn> { holder };
                    else if (def.roleB.bestAt != null) options = options.OrderByDescending(p => p.skills?.GetSkill(def.roleB.bestAt)?.Level ?? 0).Take(1).ToList();
                    b = options.RandomElementWithFallback();
                    if (b == null) continue;
                }
                ctx = new DilemmaContext { def = def, map = map, a = a, b = b, count = def.thingCount };
                if (!Extra(ctx)) continue;
                comp.legacy.cameOfAge.Remove(a);
                return true;
            }
            return false;
        }
    }

    /// <summary>B takes A on as a student in a skill (a real mentorship in the social web).</summary>
    public class DilemmaEffect_Mentorship : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (CouncilGameComponent.Instance?.social == null || ctx?.a == null || ctx.b == null || skill == null) return;
            sheet.Add(ImpactKind.Skill, 1, "CC_Impact_Mentor".Translate(ctx.b.LabelShort, ctx.a.LabelShort, skill.label).Resolve(), "CC_Impact_MentorBrief".Translate(ctx.a.LabelShort).Resolve());
        }

        public SkillDef skill;

        public override void Apply(DilemmaContext ctx)
        {
            var social = CouncilGameComponent.Instance?.social;
            if (social == null || ctx.a == null || ctx.b == null || skill == null) return;
            social.StartMentorship(ctx.b, ctx.a, skill);
        }
    }
}
