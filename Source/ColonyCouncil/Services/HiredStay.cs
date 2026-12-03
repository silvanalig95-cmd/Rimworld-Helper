using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// One of the colony's hired guards asks to stay with it (Services/Guards.cs AskToStay; the player, 3 December 2026:
    /// "some of these contractors might also join my colony under special circumstances ... occasionally, but not the
    /// default"): after long service, by a circumstance worth a story (a bond with one of the colony, their own people gone,
    /// a life its doctor saved). Never offered for pay. Taken in, they leave the band and join; turned down, they serve on.
    /// </summary>
    public class ChoiceLetter_HiredStay : RimfolkLetter
    {
        public int contract = -1;
        public Pawn who;
        public Pawn friend;

        private ServiceContract Contract => ServiceBook.Instance?.Contract(contract);

        private bool Valid => who != null && !who.Dead && who.Spawned && Contract != null && Contract.Live && Contract.pawns.Contains(who);

        public bool Waiting => !ArchivedOnly && Valid;

        public static void Send(ServiceContract c, Pawn who, Pawn friend, string why)
        {
            var def = GuardsDefOf.Rimfolk_HiredStayLetter;
            if (def == null || c == null || who == null) return;
            // Hired hands (work and skills) are told as the work they came for, not as guards.
            string key = (HandsMath.IsHands(c.kind) ? "CC_Work_Stay_" : "CC_Hire_Stay_") + why;
            string body = Hired.W(key, who.Named("PAWN"), (friend != null ? friend.LabelShort : "").Named("FRIEND"), Services.People(c.people).Named("PEOPLE"),
                              (HandsMath.IsHands(c.kind) ? Hands.Who(c.kind, c.work?.age ?? 1, c.fighters) : "").Named("WHO"))
                          + "\n\n" + Hired.W("CC_Hire_Stay_Never");
            var letter = (ChoiceLetter_HiredStay)LetterMaker.MakeLetter(Hired.W("CC_Hire_Stay_Label", who.Named("PAWN")), body, def, new LookTargets(who), c.people);
            letter.contract = c.id;
            letter.who = who;
            letter.friend = friend;
            letter.StartTimeout(GenDate.TicksPerDay * 3);
            Tell.Ask(letter, c.home);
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
                // Each answer is written in the history's answers' log.
                yield return Answers.Recorded(new DiaOption(Hired.W("CC_Hire_Stay_Yes", who.Named("PAWN")))
                {
                    action = () =>
                    {
                        Find.LetterStack.RemoveLetter(this);
                        if (!Valid) return;
                        var c = Contract;
                        Guards.TakeIn(c, who);
                        Speech.Say(who, Hired.W("CC_Hire_Line_Stays"));
                        // apart: the answer is given at once; they put down their band's colours and take up the colony's.
                        Tell.Message(NewsKind.World, Importance.Important, c.home, Hired.W("CC_Hire_Stay_Joined", who.Named("PAWN"), Services.People(c.people).Named("PEOPLE")),
                            new LookTargets(who), MessageTypeDefOf.PositiveEvent);
                    },
                    resolveTree = true
                }, this, "hired", Contract?.people, who, () => Contract?.home);
                yield return Answers.Recorded(new DiaOption(Hired.W("CC_Hire_Stay_No"))
                {
                    action = () =>
                    {
                        Find.LetterStack.RemoveLetter(this);
                        if (Valid) Speech.Say(who, Hired.W("CC_Hire_Line_StayNo"));
                    },
                    resolveTree = true
                }, this, "hired", Contract?.people, who, () => Contract?.home);
                yield return Option_Postpone;
            }
        }

        /// <summary>The event card: who asks, and the friend they would stay for.</summary>
        public override void Describe(EventCardFacts facts)
        {
            facts.Person(who);
            facts.Person(friend);
            facts.faction ??= Contract?.people;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref contract, "contract", -1);
            Scribe_References.Look(ref who, "who");
            Scribe_References.Look(ref friend, "friend");
        }
    }
}
