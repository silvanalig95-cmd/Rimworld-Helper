using System.Collections.Generic;
using LudeonTK;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the gods' intentions (Gods/GodIntentions.cs), hidden state like favour and the will, so only in the log:
    /// what each god means by the colony now, its arc's stage, what called it, whom it is meant for and what the colony made
    /// of it; and, to test a god's acts, a god given an intention at this home in its act.
    /// </summary>
    public static class GodIntentionsDebug
    {
        [DebugAction("Rimfolk", "Gods: each god's intention and arc (log)", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugShow()
        {
            Log.Message("[Rimfolk] The gods' intentions (one a god at most; " + GodIntentionsMath.MaxActive + " at a home at once; a quiet stretch of "
                        + GodIntentionsMath.QuietDays + " days after an act):\n" + GodIntentions.Report());
        }

        [DebugAction("Rimfolk", "Gods: give a god an intention here, in its act (log)...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBegin()
        {
            var map = Find.CurrentMap;
            if (!Gods.On || map == null) return;
            var options = new List<FloatMenuOption>();
            foreach (var g in Gods.All)
            {
                if (g == null) continue;
                var god = g;
                options.Add(new FloatMenuOption(Gods.FullName(god), () =>
                {
                    var intents = new List<FloatMenuOption>();
                    foreach (var i in GodIntentionsMath.Intents)
                    {
                        var intent = i;
                        intents.Add(new FloatMenuOption(intent.ToString(), () => Log.Message("[Rimfolk] " + GodIntentions.DevBegin(god, map, intent))));
                    }
                    Find.WindowStack.Add(new FloatMenu(intents));
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
