using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A people asks for some of the colony's people (Services/Lend.cs Ask; a camp on the land for its worn gear,
    /// Services/LendHere.cs): the letter names the work, the days, the pay and the danger, in the neighbours' letters' own
    /// voice by the asker's age, with what they have heard of the colony's work. "Choose who goes" opens the picker with
    /// each one's portrait and skill (Dialog_LendPick); "Decline" lets it go. Unanswered, it lapses after two days (Lend.Rare).
    /// </summary>
    public class ChoiceLetter_LendAsk : RimfolkLetter
    {
        public int request = -1;

        public ServiceRequest Request => ServiceBook.Instance?.Request(request);

        private bool Valid => Request is ServiceRequest r && r.Live && r.lend != null && r.offers.Count > 0;

        public static void Send(ServiceRequest r)
        {
            var def = LendDefOf.Rimfolk_LendAskLetter;
            var o = r?.offers.FirstOrDefault();
            if (def == null || r?.lend == null || o == null) return;
            var t = r.lend;
            var f = r.to;
            string age = Hired.AgeWord(Peoples.AgeOf(f));
            string opening = Opening(t.work == LendWork.Mend ? "Mend" : "Away", age, f, t);
            string body = opening + "\n\n" + Lend.W(t.work == LendWork.Mend ? "CC_Lend_Ask_Facts_Mend" : "CC_Lend_Ask_Facts", Lend.Who(t.work, t.wanted, Peoples.AgeOf(f)).Named("WHO"),
                t.days.Named("DAYS"), (t.townName ?? "?").Named("TOWN"), Services.Coin(ServicePay.Silver, o.silver, null, 0).Named("PRICE"),
                Lend.DangerWord(t.danger).Named("DANGER"), (Lend.SkillOf(t.work)?.label ?? "?").Named("SKILL"), SeasonAway.RoadDays(r.home, Tile(t)).ToString("0.#").Named("ROAD"));
            if (!o.goods.NullOrEmpty() && o.count > 0) body += " " + Lend.W("CC_Lend_Ask_OrGoods", Services.Coin(ServicePay.Goods, 0, o.goods, o.count).Named("GOODS"));
            if (t.work == LendWork.Fighters && t.enemy != null) body += " " + Lend.W("CC_Lend_Ask_Enemy", Services.People(t.enemy).Named("ENEMY"));
            int band = LendMath.Band(LendNames.Known(f, t.work));
            if (band != 0) body += "\n\n" + Lend.W("CC_Lend_Ask_Name_" + LendNames.BandKey(band), Lend.Kinds(t.work).Named("KINDS"));
            body += "\n\n" + Lend.W("CC_Lend_Ask_Foot");
            var letter = (ChoiceLetter_LendAsk)LetterMaker.MakeLetter(Lend.W("CC_Lend_Ask_Label", Services.People(f).Named("PEOPLE"), Lend.Title(t.work).Named("WORK")), body, def,
                LookTargets.Invalid, f);
            letter.request = r.id;
            letter.StartTimeout(LendLetterMath.AnswerTicks);
            Tell.Ask(letter, r.home);
        }

        private static RimWorld.Planet.PlanetTile Tile(LendTerms t) =>
            !t.tile.NullOrEmpty() && RimWorld.Planet.PlanetTile.TryParse(t.tile, out var at) ? at : RimWorld.Planet.PlanetTile.Invalid;

        /// <summary>The letter's opening in its people's age's voice ("CC_Lend_Ask_Open_Away_medieval"), the plain one where an age has none.</summary>
        private static string Opening(string way, string age, Faction f, LendTerms t)
        {
            string key = "CC_Lend_Ask_Open_" + way + "_" + age;
            if (!key.CanTranslate()) key = "CC_Lend_Ask_Open_" + way;
            return Lend.W(key, Services.People(f).Named("PEOPLE"), (t.townName ?? "?").Named("TOWN"), Lend.Kinds(t.work).Named("KINDS"),
                Lend.W("CC_Lend_Why_" + t.work + "_Need").Named("NEED"));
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
                var r = Request;
                var choose = new DiaOption(Lend.W("CC_Lend_Ask_Choose"))
                {
                    action = () =>
                    {
                        var req = Request;
                        if (req != null && req.Live) Find.WindowStack.Add(new Dialog_LendPick(req, this));
                    },
                    resolveTree = true
                };
                if (Lend.Able(r.home, r.lend.work).Count == 0) choose.Disable(Lend.W("CC_Lend_Why_NobodyAble"));
                yield return choose;
                // Each answer is written in the history's answers' log (sending them is written when the picker sends them).
                yield return Answers.Recorded(new DiaOption(Lend.W("CC_Lend_Ask_Decline"))
                {
                    action = () =>
                    {
                        Find.LetterStack.RemoveLetter(this);
                        Decline(Request);
                    },
                    resolveTree = true
                }, this, "lend", r.to, null, () => Request?.home);
                yield return Option_Postpone;
            }
        }

        /// <summary>The colony declines: the request is let go and their messenger goes home with the answer.</summary>
        public static void Decline(ServiceRequest r)
        {
            if (r == null || !r.Live) return;
            Services.CloseAs(r, RequestStage.Withdrawn, Lend.W("CC_Lend_Declined", Services.People(r.to).Named("PEOPLE"), r.about.Named("ABOUT")));
        }

        /// <summary>The answer the picker gave, written in the answers' log under this letter's question.</summary>
        public void Answered(string answer, Pawn about)
        {
            var r = Request;
            Answers.Record("lend", Label.Resolve(), answer, null, about, r?.to, r?.home);
        }

        /// <summary>The event card: the people who ask.</summary>
        public override void Describe(EventCardFacts facts)
        {
            facts.faction ??= Request?.to;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref request, "request", -1);
        }
    }
}
