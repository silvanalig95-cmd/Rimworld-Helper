using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The rain on the fire (OwnHappening.CirrusFireRain, R9W-G4): two of the colony are beating out a fire at the edge of its
    /// home ground, and rain comes down out of a sky that held none (snow in a frost), the game's own fires going out in it. The
    /// two straighten up in the rain and say a word each, and come away closer. The sky's believers say it answers those who
    /// stand their ground. Comes only where someone of the colony holds the sky (OwnHappeningsMath.FireRainTrigger).
    /// </summary>
    public class CirrusFireRain : BetweenKind
    {
        public override OwnHappening H => OwnHappening.CirrusFireRain;

        private static readonly Color Grey = new Color(0.82f, 0.86f, 0.92f);

        /// <summary>Two of the colony beating out fires now, near each other: the nearer to the colony's middle first.</summary>
        public static (Pawn a, Pawn b) Pair(Map map)
        {
            var mid = OwnHappenings.Middle(map);
            var fighting = OwnBetween.People(map).Where(p => OwnBetween.Grown(p) && p.CurJobDef == JobDefOf.BeatFire).OrderBy(p => p.Position.DistanceToSquared(mid)).ToList();
            foreach (var a in fighting)
            {
                var b = fighting.FirstOrDefault(x => x != a && x.Position.InHorDistOf(a.Position, OwnHappeningsMath.FightersNear));
                if (b != null) return (a, b);
            }
            return (null, null);
        }

        public override void Hourly(OwnHappeningsBook b, God g, Map map, int now)
        {
            if (OwnHappenings.Raining(map)) return;
            var (x, y) = Pair(map);
            if (x == null) return;
            int fires = R9GGods.FiresNear(map, out var nearest);
            var t = OwnHappeningsMath.FireRainTrigger(fires, true, false, R9GGods.Holders(map, g), OwnBetween.Holds(x, g) || OwnBetween.Holds(y, g));
            if (!R9GGods.Calls(b, H, t, g, map, now)) return;
            Rain(b, g, map, x, y, nearest);
        }

        /// <summary>The rain comes; the two straighten up in it and say a word each; they come away closer.</summary>
        public static bool Rain(OwnHappeningsBook b, God g, Map map, Pawn x, Pawn y, Thing fire)
        {
            var w = DefDatabase<WeatherDef>.GetNamedSilentFail(map.mapTemperature.OutdoorTemp > 0f ? "Rain" : "SnowGentle");
            if (w == null || x == null || y == null) return false;
            try
            {
                map.weatherManager.TransitionTo(w);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("between: the rain on the fire", e);
                return false;
            }
            var at = fire != null && fire.Spawned ? fire.Position : x.Position;
            if (QWGodFx.Domain(map, "Storm", at.ToVector3Shifted(), 8, 3f, Grey) == 0)
                for (int i = 0; i < 6; i++) FleckMaker.ThrowSmoke(at.ToVector3Shifted() + new Vector3(Rand.Range(-2f, 2f), 0f, Rand.Range(-2f, 2f)), map, 1.5f);
            OwnHappenings.Came(b, OwnHappening.CirrusFireRain, OwnBetween.Now, null, x.LabelShort);
            OwnBetween.Say(x, OwnHappening.CirrusFireRain, "rain", g, y);
            OwnBetween.Say(y, OwnHappening.CirrusFireRain, "answer", g, x);
            // together: they were beating out the same fire, a few steps apart, when the rain came.
            if (Together.Can(x, y)) OwnBetween.End(OwnHappening.CirrusFireRain, BetweenOutcome.Closer, x, y);
            OwnBetween.Card(OwnHappening.CirrusFireRain, g, map, at, true, null, x.Named("A"), y.Named("B"));
            OwnBetween.Book(OwnHappening.CirrusFireRain, g, map, at, GodActKind.Blessing, x, y.LabelShort.Named("OTHER"));
            return true;
        }

        public override string Fire(OwnHappeningsBook b, God g, Map map)
        {
            var (x, y) = Pair(map);
            if (x == null)
            {
                var two = OwnBetween.People(map).Where(OwnBetween.Grown).Take(2).ToList();
                if (two.Count < 2) return "two grown of the colony are needed.";
                x = two[0];
                y = two[1];
            }
            R9GGods.FiresNear(map, out var fire);
            return Rain(b, g, map, x, y, fire) ? "rain comes down on " + x.LabelShort + " and " + y.LabelShort + "." : "no rain weather loaded.";
        }
    }

    /// <summary>
    /// The newborn named (OwnHappening.BellwetherNaming, R9W-G5): a young one has been born to the colony's own herd today, and
    /// the two who look after the animals most walk over to it, stand over it a while, and give it a name between them. Each
    /// learns a little more of animals by it, and they come away closer. The Old Horn's believers say a beast born under his eye
    /// should have a name before its first night. Comes only where someone of the colony holds him (OwnHappeningsMath.NamingTrigger).
    /// </summary>
    public class BellwetherNaming : BetweenKind
    {
        public override OwnHappening H => OwnHappening.BellwetherNaming;

        /// <summary>The youngest newborn of the colony's own animals born within the last hours, up and about; null with none.</summary>
        public static Pawn Newborn(Map map) =>
            map?.mapPawns.SpawnedColonyAnimals.Where(a => a != null && !a.Dead && !a.Downed && a.RaceProps.Animal && a.ageTracker != null
                                                          && a.ageTracker.AgeBiologicalTicks < OwnHappeningsMath.NamingNewbornHours * GenDate.TicksPerHour && !a.Position.Fogged(map))
                .OrderBy(a => a.ageTracker.AgeBiologicalTicks).FirstOrDefault();

        /// <summary>The two who look after the animals most, free now: the best with animals, and the next best.</summary>
        public static (Pawn a, Pawn b) Pair(Map map)
        {
            var people = OwnBetween.People(map).Where(p => OwnBetween.Grown(p) && OwnBetween.FreeNow(p) && !(p.skills?.GetSkill(SkillDefOf.Animals)?.TotallyDisabled ?? true))
                .OrderByDescending(p => p.skills.GetSkill(SkillDefOf.Animals).Level).ToList();
            return people.Count < 2 ? (null, null) : (people[0], people[1]);
        }

        public override void Hourly(OwnHappeningsBook b, God g, Map map, int now)
        {
            int hour = OwnHappenings.Hour(map);
            if (hour < 7 || hour > 19) return;
            var young = Newborn(map);
            if (young == null) return;
            var (x, y) = Pair(map);
            var t = OwnHappeningsMath.NamingTrigger(true, x != null && y != null, R9GGods.Holders(map, g), OwnBetween.Holds(x, g) || OwnBetween.Holds(y, g));
            if (!R9GGods.Calls(b, H, t, g, map, now)) return;
            Begin(b, g, map, young, x, y);
        }

        private static bool Begin(OwnHappeningsBook b, God g, Map map, Pawn young, Pawn x, Pawn y)
        {
            if (young == null || x == null || y == null) return false;
            if (!OwnBetween.Send(x, map, young.Position, 2f, 2)) return false;
            OwnBetween.Send(y, map, young.Position, 2f, 2);
            var s = OwnBetween.Begin(b, OwnHappening.BellwetherNaming, g, map, young.Position, x, y, 3f);
            s.thing = young;
            s.stage = 1;
            OwnBetween.Wait(s, 250);
            return true;
        }

        public override void Step(OwnHappeningsBook b, BetweenScene s, int now)
        {
            var map = s.map;
            var g = s.God;
            var young = s.thing as Pawn;
            if (!OwnBetween.Still(s.a, map) || !OwnBetween.Still(s.b, map) || young == null || young.Dead || !young.Spawned || young.Map != map)
            {
                s.stage = -1;
                return;
            }
            bool here = OwnBetween.There(s.a, young.Position) && OwnBetween.There(s.b, young.Position);
            if (!here)
            {
                if (!OwnBetween.There(s.a, young.Position) && s.a.CurJobDef != JobDefOf.Goto) OwnBetween.Send(s.a, map, young.Position, 1f, 2);
                if (!OwnBetween.There(s.b, young.Position) && s.b.CurJobDef != JobDefOf.Goto) OwnBetween.Send(s.b, map, young.Position, 1f, 2);
                if (now > s.until) s.stage = -1;
                OwnBetween.Wait(s, 200);
                return;
            }
            if (!Together.Can(s.a, s.b))
            {
                if (now > s.until) s.stage = -1;
                OwnBetween.Wait(s, 200);
                return;
            }
            // Both there: they stand over it, and it is given a name (unless it has one already).
            OwnHappenings.Stand(s.a, young.Position, 600);
            OwnHappenings.Stand(s.b, young.Position, 600);
            if (young.Name == null || young.Name.Numerical)
            {
                try
                {
                    young.Name = PawnBioAndNameGenerator.GeneratePawnName(young, NameStyle.Full);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("between: the newborn named", e);
                }
            }
            string name = young.Name?.ToStringShort ?? young.LabelShort;
            OwnBetween.Say(s.a, H, "name", g, s.b, name.Named("NAME"), young.KindLabel.Named("BEAST"));
            OwnBetween.Say(s.b, H, "agree", g, s.a, name.Named("NAME"), young.KindLabel.Named("BEAST"));
            s.a.skills?.Learn(SkillDefOf.Animals, OwnHappeningsMath.NamingXp);
            s.b.skills?.Learn(SkillDefOf.Animals, OwnHappeningsMath.NamingXp);
            OwnBetween.Show(g, map, young.Position);
            OwnBetween.End(H, BetweenOutcome.Closer, s.a, s.b, null, null, name.Named("NAME"), young.KindLabel.Named("BEAST"));
            OwnBetween.Card(H, g, map, young.Position, false, null, s.a.Named("A"), s.b.Named("B"), name.Named("NAME"), young.KindLabel.Named("BEAST"));
            OwnBetween.Book(H, g, map, young.Position, GodActKind.Blessing, s.a, s.b.LabelShort.Named("OTHER"), name.Named("NAME"), young.KindLabel.Named("BEAST"));
            s.stage = -1;
        }

        public override string Fire(OwnHappeningsBook b, God g, Map map)
        {
            var young = Newborn(map) ?? map.mapPawns.SpawnedColonyAnimals.Where(a => !a.Dead && !a.Downed && a.RaceProps.Animal).OrderBy(a => a.ageTracker.AgeBiologicalTicks).FirstOrDefault();
            if (young == null) return "an animal of the colony's is needed.";
            var (x, y) = Pair(map);
            if (x == null) return "two of the colony free and able to handle animals are needed.";
            return Begin(b, g, map, young, x, y) ? x.LabelShort + " and " + y.LabelShort + " go to look at " + young.LabelShort + "." : "they can't get to it.";
        }
    }

    /// <summary>
    /// The forge at night (OwnHappening.SmoulderForgeNight, R9W-G6): someone of the colony is at the forge late at night, and
    /// another, awake, comes over and stays a while to watch the work, the sparks flying. The one watching learns crafting by it
    /// and they come away closer. Smoulder's believers say the forge burns best after dark. Comes only where someone of the
    /// colony holds him (OwnHappeningsMath.ForgeTrigger).
    /// </summary>
    public class SmoulderForgeNight : BetweenKind
    {
        public override OwnHappening H => OwnHappening.SmoulderForgeNight;

        /// <summary>A forge or smithy of any mod (by its name), the game's fueled and electric smithies among them.</summary>
        public static bool Forge(Thing t) =>
            t?.def?.building != null && (t.def.defName.IndexOf("Smith", StringComparison.OrdinalIgnoreCase) >= 0 || t.def.defName.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Someone of the colony working a bill at a forge now, and the forge.</summary>
        public static Pawn Smith(Map map, out Thing forge)
        {
            forge = null;
            foreach (var p in OwnBetween.People(map).Where(OwnBetween.Grown))
            {
                var j = p.CurJob;
                if (j == null || j.def != JobDefOf.DoBill || !Forge(j.targetA.Thing)) continue;
                forge = j.targetA.Thing;
                return p;
            }
            return null;
        }

        /// <summary>Another grown one, free and awake, near enough to come over, who knows less of crafting than the smith.</summary>
        public static Pawn Watcher(Map map, Pawn smith, Thing forge)
        {
            if (smith == null || forge == null) return null;
            int lvl = smith.skills?.GetSkill(SkillDefOf.Crafting)?.Level ?? 0;
            return OwnBetween.People(map).Where(p => p != smith && OwnBetween.Grown(p) && OwnBetween.FreeNow(p) && p.Position.InHorDistOf(forge.Position, OwnHappeningsMath.ForgeNear)
                                                     && !(p.skills?.GetSkill(SkillDefOf.Crafting)?.TotallyDisabled ?? true) && p.skills.GetSkill(SkillDefOf.Crafting).Level < lvl)
                .OrderByDescending(p => OwnBetween.Opinion(p, smith)).FirstOrDefault();
        }

        public override void Hourly(OwnHappeningsBook b, God g, Map map, int now)
        {
            if (!OwnHappeningsMath.ForgeHour(OwnHappenings.Hour(map))) return;
            var smith = Smith(map, out var forge);
            var watcher = Watcher(map, smith, forge);
            var t = OwnHappeningsMath.ForgeTrigger(smith != null, true, watcher != null, R9GGods.Holders(map, g), OwnBetween.Holds(smith, g));
            if (!R9GGods.Calls(b, H, t, g, map, now)) return;
            Begin(b, g, map, smith, watcher, forge);
        }

        private static bool Begin(OwnHappeningsBook b, God g, Map map, Pawn smith, Pawn watcher, Thing forge)
        {
            if (smith == null || watcher == null || forge == null) return false;
            if (!OwnBetween.Send(watcher, map, forge.Position, 1.5f, 2)) return false;
            var s = OwnBetween.Begin(b, OwnHappening.SmoulderForgeNight, g, map, forge.Position, watcher, smith, 2f);
            s.thing = forge;
            s.stage = 1;
            OwnBetween.Wait(s, 250);
            return true;
        }

        public override void Step(OwnHappeningsBook b, BetweenScene s, int now)
        {
            var map = s.map;
            var g = s.God;
            var watcher = s.a;
            var smith = s.b;
            var forge = s.thing;
            if (!OwnBetween.Still(watcher, map) || !OwnBetween.Still(smith, map) || forge == null || !forge.Spawned || smith.CurJob?.targetA.Thing != forge)
            {
                s.stage = -1;
                return;
            }
            if (!OwnBetween.There(watcher, forge.Position, 3f))
            {
                if (watcher.CurJobDef != JobDefOf.Goto) OwnBetween.Send(watcher, map, forge.Position, 1f, 2);
                if (now > s.until) s.stage = -1;
                OwnBetween.Wait(s, 200);
                return;
            }
            if (!Together.Can(watcher, smith))
            {
                if (now > s.until) s.stage = -1;
                OwnBetween.Wait(s, 200);
                return;
            }
            // There: they stand and watch the work a while, the sparks flying, and say a word each.
            OwnHappenings.Stand(watcher, forge.Position, 1500);
            if (QWGodFx.Sparks(map, forge.TrueCenter(), 8) == 0) FleckMaker.ThrowMicroSparks(forge.TrueCenter(), map);
            OwnBetween.Say(watcher, H, "watch", g, smith);
            OwnBetween.Say(smith, H, "show", g, watcher);
            watcher.skills?.Learn(SkillDefOf.Crafting, OwnHappeningsMath.ForgeXp);
            OwnBetween.Show(g, map, forge.Position);
            string what = forge.def.label;
            OwnBetween.End(H, BetweenOutcome.Closer, watcher, smith, null, null, what.Named("FORGE"));
            OwnBetween.Card(H, g, map, forge.Position, false, null, watcher.Named("A"), smith.Named("B"), what.Named("FORGE"));
            OwnBetween.Book(H, g, map, forge.Position, GodActKind.Blessing, watcher, smith.LabelShort.Named("OTHER"), what.Named("FORGE"));
            s.stage = -1;
        }

        public override string Fire(OwnHappeningsBook b, God g, Map map)
        {
            var smith = Smith(map, out var forge);
            if (smith == null) return "someone of the colony working at a forge or smithy now is needed.";
            var watcher = Watcher(map, smith, forge);
            if (watcher == null) return "another of the colony, free and less handy at crafting, is needed near the forge.";
            return Begin(b, g, map, smith, watcher, forge) ? watcher.LabelShort + " goes over to watch " + smith.LabelShort + " at the " + forge.def.label + "." : "they can't get there.";
        }
    }
}
