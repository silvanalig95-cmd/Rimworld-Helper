using System;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A raid for the brave, among Rimfolk's visitors too (the player's answer of 6 December 2026: "Yes, brave armed visitors
    /// too"): raiders on the land who would send a visit off at a jog, a brave one among them who is armed may stand with the
    /// colony instead, by the camps' own rule (NpcGiveTakeMath.BraveChance: a brave one armed, not while cowards are half of
    /// them or their stay has turned sour, more for a second brave one and a content stay), decided once a raid, and only
    /// against raiders who are their enemies too. Their group takes up arms against the raiders (LordJob_RimfolkVisit's
    /// stand, the game's own hunting of enemies) and goes back to their spot when the raid is over: thanks told, the colony
    /// owing them (their people's memory), and the colony's people glad of it.
    /// </summary>
    public static class VisitorBrave
    {
        /// <summary>The visit stands with the colony against this raid: decided now, or already standing.</summary>
        internal static bool Stands(VisitorTrip t)
        {
            if (t == null) return false;
            if (t.braveStand) return true;
            if (t.state != VisitState.Here || t.lord == null || t.faction == null || t.map == null || !(t.lord.CurLordToil is LordToil_VisitHere)) return false;
            // A raid, not beasts or the tail of one already beaten (as a camp's stand).
            if (!CampHarm.RealThreatOn(t.map, t.faction)) return false;
            try
            {
                var up = t.Standing.Where(p => p.RaceProps.Humanlike && !p.DevelopmentalStage.Juvenile() && !p.InMentalState).ToList();
                if (up.Count == 0) return false;
                int brave = up.Count(p => NpcGiveTake.Brave(p) && LordToil_VisitStand.Fights(p));
                int armed = up.Count(LordToil_VisitStand.Fights);
                int cowards = up.Count(NpcGiveTake.Coward);
                // Their stay's mood stands in for a camp's temper with the colony: a sour stay never, a content one more likely.
                var mood = NpcMind.On ? NpcMind.MoodOf(up[0]) : NpcMood.Fine;
                float tension = mood == NpcMood.Low ? 50f : 0f;
                int warm = mood == NpcMood.Content ? 2 : 0;
                if (!Rand.Chance(NpcGiveTakeMath.BraveChance(brave, cowards, armed, up.Count, tension, warm))) return false;
                // Only raiders who are their enemies too: none of their own people's friends.
                if (!t.map.mapPawns.AllPawnsSpawned.Any(p => !p.Downed && p.Faction != null && p.Faction != t.faction && p.Faction.HostileTo(Faction.OfPlayer) && p.Faction.HostileTo(t.faction)))
                    return false;
                t.braveStand = true;
                t.lord.ReceiveMemo(LordJob_RimfolkVisit.MemoStand);
                var hero = up.Where(p => NpcGiveTake.Brave(p) && LordToil_VisitStand.Fights(p)).RandomElementWithFallback();
                NpcGiveTake.Say(hero, "brave", 1f);
                // together: the visitors take up arms beside the colony against the raiders on the map.
                Notify.Message("CC_GiveTake_VisitBraveStand".Translate((t.faction.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                    new LookTargets(up.Where(LordToil_VisitStand.Fights)), MessageTypeDefOf.NeutralEvent, Importance.Notable);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' brave stand", e);
                return false;
            }
        }

        /// <summary>The raid they stood against is over: back to their spot, thanks told, the colony in their debt.</summary>
        internal static void Over(VisitorTrip t)
        {
            if (t == null || !t.braveStand) return;
            t.braveStand = false;
            try
            {
                if (t.lord != null && t.MapThere && t.map.lordManager.lords.Contains(t.lord)) t.lord.ReceiveMemo(LordJob_RimfolkVisit.MemoStandDown);
                var by = t.Standing.FirstOrDefault(NpcGiveTake.Brave) ?? t.Standing.FirstOrDefault(p => p.RaceProps.Humanlike);
                if (by == null) return;
                // apart: told to the colony; the visitors walk back to their spot.
                Notify.Message("CC_GiveTake_VisitBraveOver".Translate(by.Named("X"), (t.faction?.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                    new LookTargets(by), MessageTypeDefOf.PositiveEvent, Importance.Notable);
                FactionMemory.Note(t.faction, "aid", null, 10);
                foreach (var c in t.map.mapPawns.FreeColonistsSpawned.Where(c => !c.Dead).Take(6))
                    CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_StoodWithUs);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' brave stand over", e);
            }
        }
    }
}
