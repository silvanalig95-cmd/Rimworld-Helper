using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A slave's ask at the end of the talks (Slaves/SlaveTalks.cs), as a card with the slave's and the warden's
    /// portraits, the people they were taken from by its emblem and colour, and how the talks ended as a pill. Won over,
    /// they ask to stay as a free colonist: let them (a free colonist of the colony from now on), or keep them as they are
    /// (taken hard; the talks end). Failed, they ask to go home: let them (the game's own release, and they leave on
    /// foot), or refuse (taken hard; suppression back as before). With no people to go back to, or theirs at war with
    /// the colony, they can't be let go home, and the card says why.
    /// </summary>
    public class ChoiceLetter_SlaveTalks : RimfolkLetter
    {
        public Pawn slave;
        public Pawn warden;
        public Faction home;
        /// <summary>Won over (asks to stay free), else failed (asks to go home).</summary>
        public bool won;
        public int talks;

        private bool Valid => slave != null && !slave.Dead && slave.IsSlaveOfColony && SlaveTalks.Record(slave)?.asked == (won ? 1 : 2);

        /// <summary>The slave's ask is waiting in the letter stack.</summary>
        public static bool Waiting(Pawn slave)
        {
            if (slave == null || Find.LetterStack == null) return false;
            foreach (var l in Find.LetterStack.LettersListForReading)
                if (l is ChoiceLetter_SlaveTalks s && s.slave == slave)
                    return true;
            return false;
        }

        public static void Send(SlaveTalkRecord r, bool won)
        {
            var def = SlaveTalksDefOf.Rimfolk_SlaveTalksLetter;
            var x = r?.slave;
            if (def == null || x == null) return;
            var home = SlaveTalks.Home(x);
            string people = home?.Name ?? "";
            string label = (won ? "CC_SlvT_Letter_WonLabel" : "CC_SlvT_Letter_FailLabel").Translate(x.Named("SLAVE")).Resolve();
            string wardenName = r.warden?.LabelShort ?? "CC_SlvT_TheWarden".Translate().Resolve();
            string body, choice;
            if (won)
            {
                body = "CC_SlvT_Letter_Won".Translate(x.Named("SLAVE"), wardenName.Named("WARDEN")).Resolve();
                choice = "CC_SlvT_Letter_WonChoice";
            }
            else
            {
                string why = home == null || home.defeated ? "CC_SlvT_Letter_FailNoHome" : home.HostileTo(Faction.OfPlayer) ? "CC_SlvT_Letter_FailHostile" : "CC_SlvT_Letter_Fail";
                body = why.Translate(x.Named("SLAVE"), wardenName.Named("WARDEN"), people.Named("PEOPLE")).Resolve();
                choice = SlaveTalks.HomeOpen(home) ? "CC_SlvT_Letter_FailChoice" : "CC_SlvT_Letter_FailStuck";
            }
            body += "\n\n" + choice.Translate(x.Named("SLAVE")).Resolve();
            // An older ask of theirs still in the stack goes: this one answers for it.
            foreach (var old in Find.LetterStack.LettersListForReading.OfType<ChoiceLetter_SlaveTalks>().Where(l => l.slave == x).ToList())
                Find.LetterStack.RemoveLetter(old);
            var letter = (ChoiceLetter_SlaveTalks)LetterMaker.MakeLetter(label, body, def, new LookTargets(x), home != null && !home.Hidden ? home : null);
            letter.slave = x;
            letter.warden = r.warden;
            letter.home = home;
            letter.won = won;
            letter.talks = r.talks;
            Tell.Ask(letter, x.MapHeld);
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly || !Valid)
                {
                    yield return Option_Close;
                    yield break;
                }
                var x = slave;
                // apart: each answer is the colony's word on the slave's ask, given from the card; the slave says what they
                // make of it where they are.
                if (won)
                {
                    yield return Answers.Recorded(new DiaOption("CC_SlvT_Option_Stay".Translate(x.Named("SLAVE")).Resolve())
                    {
                        action = () =>
                        {
                            Find.LetterStack.RemoveLetter(this);
                            if (Valid) SlaveTalks.LetStay(x);
                        },
                        resolveTree = true
                    }, this, "slaves", home, x, () => x.MapHeld);
                    yield return Answers.Recorded(new DiaOption("CC_SlvT_Option_Keep".Translate(x.Named("SLAVE")).Resolve())
                    {
                        action = () =>
                        {
                            Find.LetterStack.RemoveLetter(this);
                            if (Valid) SlaveTalks.Keep(x);
                        },
                        resolveTree = true
                    }, this, "slaves", home, x, () => x.MapHeld);
                }
                else
                {
                    var go = new DiaOption("CC_SlvT_Option_GoHome".Translate(x.Named("SLAVE")).Resolve())
                    {
                        action = () =>
                        {
                            Find.LetterStack.RemoveLetter(this);
                            if (Valid) SlaveTalks.LetGo(x);
                        },
                        resolveTree = true
                    };
                    string why = NoGoing(x);
                    if (why != null) go.Disable(why);
                    yield return Answers.Recorded(go, this, "slaves", home, x, () => x.MapHeld);
                    yield return Answers.Recorded(new DiaOption((why == null ? "CC_SlvT_Option_Refuse" : "CC_SlvT_Option_Stays").Translate(x.Named("SLAVE")).Resolve())
                    {
                        action = () =>
                        {
                            Find.LetterStack.RemoveLetter(this);
                            if (Valid) SlaveTalks.Refuse(x);
                        },
                        resolveTree = true
                    }, this, "slaves", home, x, () => x.MapHeld);
                }
                yield return Option_Postpone;
            }
        }

        /// <summary>Why they can't be let go home now, or null: no people to go back to, or theirs at war with the colony.</summary>
        private static string NoGoing(Pawn x)
        {
            var f = SlaveTalks.Home(x);
            if (f == null || f.defeated) return "CC_DlmV_NoHome".Translate(x.LabelShort).Resolve();
            if (f.HostileTo(Faction.OfPlayer)) return "CC_DlmV_HomeHostile".Translate(x.LabelShort, f.Name).Resolve();
            return null;
        }

        /// <summary>The card: the slave first, the warden beside them, their people, and how the talks ended as a pill.</summary>
        public override void Describe(EventCardFacts facts)
        {
            if (slave == null) return;
            facts.Person(slave);
            facts.Person(warden);
            if (home != null && !home.IsPlayer && !home.Hidden) facts.faction ??= home;
            var state = won ? SlaveTalkState.AsksToStay : SlaveTalkState.AsksToGoHome;
            facts.status = SlaveTalks.StateWord(state);
            facts.statusColour = SlaveTalks.StateColour(state);
            facts.statusIcon = Icons.Trust;
            facts.statusTip = "CC_SlvT_Card_StatusTip".Translate(slave.Named("SLAVE"), talks.Named("COUNT")).Resolve();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref slave, "slave");
            Scribe_References.Look(ref warden, "warden");
            Scribe_References.Look(ref home, "home");
            Scribe_Values.Look(ref won, "won");
            Scribe_Values.Look(ref talks, "talks");
        }
    }
}
