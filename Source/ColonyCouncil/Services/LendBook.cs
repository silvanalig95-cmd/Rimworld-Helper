using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The terms of a piece of work the colony's own people do for another people (Services/Lend.cs), kept with the request
    /// (an ask that came to the colony, or the colony's posting on the board) and copied into the contract taken from it: the
    /// work and its danger, the days there, how many are wanted and how good a hand the asker hopes for, their town (or the
    /// camp on the map for mending), the enemy a war's fighters go against; in a posting the colony's people put forward and
    /// what they ask; in a contract how each of them stands (on the road, there, home, lost), how their work turned out, the
    /// lines each brought home for the last letter, and whether the colony called them back before their days were done.
    /// </summary>
    public class LendTerms : IExposable
    {
        public LendWork work;
        public LendDanger danger;
        /// <summary>The days at the work (there; the road comes on top).</summary>
        public int days;
        public int wanted = 1;
        public int hoped;
        /// <summary>The asker's town (its world object's id), its name and its tile in the game's own words (PlanetTile's).</summary>
        public int town = -1;
        public string townName;
        public string tile;
        /// <summary>A war's fighters: the people they go against.</summary>
        public Faction enemy;
        /// <summary>Mending: the camp on the map whose gear is mended (Camp.id).</summary>
        public int campId = -1;
        /// <summary>A posting: the colony's people put forward, and what they ask against the fair price.</summary>
        public List<Pawn> who = new List<Pawn>();
        public LendAsking asking = LendAsking.Fair;
        /// <summary>A posting: the price asked in silver for all of them, by the asking.</summary>
        public int asked;

        /// <summary>A contract: those of the colony who went, in order (a place kept for one lost, so the lists below stay in step).</summary>
        public List<Pawn> went = new List<Pawn>();

        /// <summary>
        /// A contract: each one's state, by their place in <see cref="went"/>: 0 setting out or on the road there,
        /// 1 there at the work, 2 home with their days done, 3 home early or never got there, 4 lost.
        /// </summary>
        public List<int> fates = new List<int>();
        /// <summary>How each one's work turned out (LendMath.Outcome: 2 good, 1 fair, 0 poor; -1 not yet).</summary>
        public List<int> outcomes = new List<int>();
        /// <summary>The line each brought home (pay, a hurt, a keepsake), for the last letter.</summary>
        public List<string> lines = new List<string>();
        public bool calledBack;
        /// <summary>When the colony called them back (-1: it didn't), for the days they served.</summary>
        public int calledAt = -1;
        /// <summary>When the first of them got there (-1: not yet), for the days served when called back.</summary>
        public int there = -1;
        /// <summary>Mending: the pieces mended so far.</summary>
        public int mended;
        /// <summary>The overall outcome once the work is over (-1 while it runs).</summary>
        public int outcome = -1;

        public const int Out = 0, There = 1, HomeDone = 2, HomeEarly = 3, Lost = 4;

        public LendTerms Copy() => new LendTerms
        {
            work = work, danger = danger, days = days, wanted = wanted, hoped = hoped, town = town, townName = townName, tile = tile, enemy = enemy, campId = campId,
            who = new List<Pawn>(who), asking = asking, asked = asked
        };

        public int FateOf(int i) => i >= 0 && i < fates.Count ? fates[i] : Out;

        public void SetFate(int i, int fate)
        {
            while (fates.Count <= i) fates.Add(Out);
            fates[i] = fate;
        }

        public void SetOutcome(int i, int o)
        {
            while (outcomes.Count <= i) outcomes.Add(-1);
            outcomes[i] = o;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref work, "work");
            Scribe_Values.Look(ref danger, "danger");
            Scribe_Values.Look(ref days, "days");
            Scribe_Values.Look(ref wanted, "wanted", 1);
            Scribe_Values.Look(ref hoped, "hoped");
            Scribe_Values.Look(ref town, "town", -1);
            Scribe_Values.Look(ref townName, "townName");
            Scribe_Values.Look(ref tile, "tile");
            Scribe_References.Look(ref enemy, "enemy");
            Scribe_Values.Look(ref campId, "campId", -1);
            if (Scribe.mode == LoadSaveMode.Saving) who?.RemoveAll(p => p == null || p.Discarded);
            Scribe_Collections.Look(ref who, "who", LookMode.Reference);
            Scribe_Values.Look(ref asking, "asking", LendAsking.Fair);
            Scribe_Values.Look(ref asked, "asked");
            // One lost and discarded keeps their place as an empty one, so the lists below stay in step.
            if (Scribe.mode == LoadSaveMode.Saving && went != null)
                for (int i = 0; i < went.Count; i++)
                    if (went[i] != null && went[i].Discarded)
                        went[i] = null;
            Scribe_Collections.Look(ref went, "went", LookMode.Reference);
            Scribe_Collections.Look(ref fates, "fates", LookMode.Value);
            Scribe_Collections.Look(ref outcomes, "outcomes", LookMode.Value);
            Scribe_Collections.Look(ref lines, "lines", LookMode.Value);
            Scribe_Values.Look(ref calledBack, "calledBack");
            Scribe_Values.Look(ref calledAt, "calledAt", -1);
            Scribe_Values.Look(ref there, "there", -1);
            Scribe_Values.Look(ref mended, "mended");
            Scribe_Values.Look(ref outcome, "outcome", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                who ??= new List<Pawn>();
                who.RemoveAll(p => p == null);
                went ??= new List<Pawn>();
                fates ??= new List<int>();
                outcomes ??= new List<int>();
                lines ??= new List<string>();
            }
        }
    }

    /// <summary>
    /// What one people says of one kind of the colony's work (Services/LendNames.cs): a score that good work raises and poor
    /// work or a broken word lowers, fading with time; how many pieces of work it rests on and when the last was. Shown only
    /// in words, never as a number.
    /// </summary>
    public class WorkName : IExposable
    {
        public Faction people;
        public LendWork kind;
        public float score;
        public int jobs;
        public int last = -1;

        public void ExposeData()
        {
            Scribe_References.Look(ref people, "people");
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref score, "score");
            Scribe_Values.Look(ref jobs, "jobs");
            Scribe_Values.Look(ref last, "last", -1);
        }
    }
}
