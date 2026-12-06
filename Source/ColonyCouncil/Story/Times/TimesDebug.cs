using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the times ("Rimfolk", "The times: ..."). The time now, its stage, what ends it, what the world and the
    /// colony give each time as a reason, the times before, and what leans now, in the log; a time started now (from a list);
    /// the stage moved on; the time ended; a day of the times looked at now.
    /// </summary>
    public static class TimesDebug
    {
        private static void Say(string text) => Messages.Message("The times: " + text, MessageTypeDefOf.SilentInput, false);

        [DebugAction("Rimfolk", "The times: show the time now (log)", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugShow()
        {
            Log.Message(Times.Describe());
            Say("the time now, its stage and history are in the log.");
        }

        [DebugAction("Rimfolk", "The times: start a time", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugStart()
        {
            var t = TimesTracker.Instance;
            if (t == null) return;
            var opts = new List<DebugMenuOption>();
            foreach (var d in DefDatabase<TimesDef>.AllDefsListForReading)
            {
                var def = d;
                opts.Add(new DebugMenuOption(d.key + (TimesTracker.ModsFit(d) ? "" : " (its mods are off)"), DebugMenuOptionMode.Action, () =>
                {
                    t.Start(def.key, Find.TickManager.TicksGame);
                    Say(def.key + " began, " + TimesMath.StageName(t.stage) + (t.people != null ? ", about " + t.people.Name : "") + ".");
                }));
            }
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(opts));
        }

        [DebugAction("Rimfolk", "The times: next stage now", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugNext()
        {
            var t = TimesTracker.Instance;
            var d = t?.Def;
            if (d == null)
            {
                Say("no time now.");
                return;
            }
            int now = Find.TickManager.TicksGame;
            int next = TimesMath.NextStage(t.stage, d.StageSpecs);
            if (next < 0) t.End("dev", now);
            else t.SetStage(next, now);
            Say(next < 0 ? d.key + " is over." : d.key + " is in its " + TimesMath.StageName(next) + ".");
        }

        [DebugAction("Rimfolk", "The times: end the time now", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugEnd()
        {
            var t = TimesTracker.Instance;
            if (t?.current == null)
            {
                Say("no time now.");
                return;
            }
            string key = t.current;
            t.End("dev", Find.TickManager.TicksGame);
            t.nextTick = Find.TickManager.TicksGame;
            Say(key + " is over; the next may come with the next day.");
        }

        [DebugAction("Rimfolk", "The times: look at the day now", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugDay()
        {
            TimesTracker.Daily(Find.TickManager.TicksGame);
            Log.Message(Times.Describe());
            Say("the day was looked at; the time now is in the log.");
        }
    }
}
