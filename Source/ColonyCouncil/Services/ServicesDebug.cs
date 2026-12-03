using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dev mode: the colony's hired work ("Rimfolk", "Bounties: ..."). What the book keeps (requests, offers, contracts, the
    /// enemies' stays); every offer of the open bounty heard now; the band of a taken bounty due now; an offer brought unasked
    /// now for the group of enemies that has stayed longest.
    /// </summary>
    public static class ServicesDebug
    {
        private static void Say(string text) => Messages.Message("Bounties: " + text, MessageTypeDefOf.SilentInput, false);

        [DebugAction("Rimfolk", "Bounties: what the book keeps (log)", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugState()
        {
            var b = ServiceBook.Instance;
            if (b == null)
            {
                Say("no book in this game.");
                return;
            }
            var sb = new StringBuilder("[Rimfolk] Hired work:\n");
            foreach (var r in b.requests)
                sb.AppendLine($"  request {r.id} {r.kind} {r.stage} on {r.about} to {r.to?.Name ?? "anyone"}: {r.silver} silver, way {r.way}, offers "
                              + string.Join("; ", r.offers.Select(o => $"{o.people?.Name} {o.why} {o.silver}{(o.goods != null ? " or " + o.count + " " + o.goods : "")}{(o.spoils ? " or spoils" : "")} {(o.heard ? "heard" : "at " + o.at)}")));
            foreach (var c in b.contracts)
                sb.AppendLine($"  contract {c.id} {c.stage} with {c.people?.Name} on {c.about}: {c.pay} {c.silver}/{c.count} {c.goods}, due {c.due}, came {c.fighters}, fell {c.fell}, end {c.end}, paid {c.paid}");
            foreach (var s in b.stays)
                sb.AppendLine($"  stay {s.key} on {s.map}: {s.stayed / (float)GenDate.TicksPerDay:0.0} days, last roll {s.lastRoll}, last offer {s.lastOffer}");
            Log.Message(sb.ToString());
            Say("written to the log.");
        }

        [DebugAction("Rimfolk", "Bounties: hear every offer now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugHear()
        {
            var r = Services.OpenAny(Find.CurrentMap);
            if (r == null || r.stage != RequestStage.Open)
            {
                Say("no request with its word out here.");
                return;
            }
            foreach (var o in r.offers) o.at = Find.TickManager.TicksGame;
            Say(r.offers.Count + " offer(s) come at the next pass.");
        }

        [DebugAction("Rimfolk", "Bounties: the band of a taken bounty due now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugBand()
        {
            var c = ServiceBook.Instance?.contracts.FirstOrDefault(x => x != null && x.home == Find.CurrentMap && x.stage == DealStage.Agreed);
            if (c == null)
            {
                Say("no contract taken here waiting for its band.");
                return;
            }
            c.due = Find.TickManager.TicksGame;
            Say("their band walks in at the next pass.");
        }

        [DebugAction("Rimfolk", "Hired guards: a day passes for their pay and spirits", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugGuardsDay()
        {
            var c = Guards.At(Find.CurrentMap);
            if (c == null || c.stage != DealStage.Running)
            {
                Say("no hired guards here.");
                return;
            }
            c.settled -= GenDate.TicksPerDay;
            c.nextPay = Find.TickManager.TicksGame;
            c.dayKey = -2;
            Guards.Hour(c, Find.TickManager.TicksGame);
            Say("their wages settled and their spirits weighed (" + HiredMath.MoraleWord(c.morale) + ", " + c.morale.ToString("0") + ").");
        }

        [DebugAction("Rimfolk", "Hired guards: one of them asks to stay, now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugGuardsStay()
        {
            var c = Guards.At(Find.CurrentMap);
            var who = c == null ? null : Hired.Here(c).FirstOrDefault(p => !p.Downed);
            if (who == null)
            {
                Say("no hired guards here.");
                return;
            }
            ChoiceLetter_HiredStay.Send(c, who, null, "DebtOfLife");
            Say("the letter is in.");
        }

        [DebugAction("Rimfolk", "Bounties: an offer for enemies that stay, now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugOffer() => Say(Bounties.OfferNow(Find.CurrentMap));
    }
}
