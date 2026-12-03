using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The people, places and words of one world situation. It extends the world events' context, so every dilemma and
    /// event effect works in a situation's answers too; it adds {OTHER}, {NAME}, {TITLE}, {ITEM} and {DAYS}.
    /// </summary>
    public class SituationContext : HappeningContext
    {
        /// <summary>The situation it belongs to (letters keep a copy of the context and find their situation by it).</summary>
        public int situationId;
        /// <summary>A second person ({OTHER}): a rival claimant, a hunter, a captain.</summary>
        public Pawn other;
        /// <summary>The situation's name ({NAME}).</summary>
        public string name;
        public string item;
        public string days;

        public SituationContext Copy() => (SituationContext)MemberwiseClone();

        /// <summary>A name with placeholders of its own ({PLACE}, {FACTION}) filled in from the context; as it is when it has none or can't be filled.</summary>
        public static string Filled(SituationContext ctx, string name)
        {
            if (ctx == null || name.NullOrEmpty() || name.IndexOf('{') < 0) return name;
            try
            {
                string filled = ctx.Format(name);
                return filled.NullOrEmpty() ? name : filled;
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("world situation name", e);
                return name;
            }
        }

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            args.Add((other != null ? other.Named("OTHER") : "?".Named("OTHER")));
            // A name still holding placeholders (one saved before they were filled in at the start) is filled here too.
            string n = name ?? "";
            if (n.IndexOf('{') >= 0)
            {
                try
                {
                    n = n.Formatted(args.ToArray()).Resolve();
                }
                catch
                {
                    // as it is
                }
            }
            args.Add(n.Named("NAME"));
            args.Add((faction?.LeaderTitle ?? "").Named("TITLE"));
            args.Add((item ?? "").Named("ITEM"));
            args.Add((days ?? "").Named("DAYS"));
        }

        public override void ExposeData()
        {
            // A map that's gone isn't saved as a reference that can't be found again.
            if (Scribe.mode == LoadSaveMode.Saving && map != null && !Find.Maps.Contains(map)) map = null;
            base.ExposeData();
            Scribe_Values.Look(ref situationId, "situationId");
            // A dead body on a map counts as destroyed to the game's saving, which would save its person as nobody: the
            // warlord killed just before a save is still told as slain (a discarded pawn still saves as nobody).
            Scribe_References.Look(ref other, "other", true);
            var x = stranger;
            Scribe_References.Look(ref x, "strangerDead", true);
            if (Scribe.mode == LoadSaveMode.ResolvingCrossRefs && stranger == null && x != null) stranger = x;
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref item, "item");
            Scribe_Values.Look(ref days, "days");
            // A world event saved with its place left unfilled in its name: mended once its people and place are read back.
            if (Scribe.mode == LoadSaveMode.PostLoadInit) name = Filled(this, name);
        }
    }

    /// <summary>A beat waiting for its day.</summary>
    public class BeatState : IExposable
    {
        public string key;
        public int due;
        public int times;
        public int postponed;

        public void ExposeData()
        {
            Scribe_Values.Look(ref key, "key");
            Scribe_Values.Look(ref due, "due");
            Scribe_Values.Look(ref times, "times");
            Scribe_Values.Look(ref postponed, "postponed");
        }
    }

    /// <summary>
    /// Something that came of a world event while it ran, for its card on the World events page (UI/Region/WorldEventsView.cs):
    /// one of its letters or messages (a beat), or the colony's answer to one of its questions with what that changed.
    /// </summary>
    public class SituationStep : IExposable
    {
        public int tick;
        /// <summary>The beat it was, by its key.</summary>
        public string beat;
        /// <summary>A letter's title (null for a message).</summary>
        public string title;
        /// <summary>Its words in the world event's own: a beat's text (its first sentence when long), an answer's outcome as told.</summary>
        public string text;
        /// <summary>The answer given, in the letter's words; null for a beat.</summary>
        public string answer;
        /// <summary>A beat that put a question to the colony.</summary>
        public bool asked;
        /// <summary>An answer nobody gave in time: the default happened.</summary>
        public bool byDefault;
        /// <summary>An answer whose gamble went wrong.</summary>
        public bool risk;
        /// <summary>What it changed as it happened (goodwill, a town's fortunes), joined; null for nothing.</summary>
        public string moved;
        /// <summary>
        /// The colony's goods and silver an answer moved, one to a line ("-40 silver", "+100 wood"), as the answer's own
        /// sheet under it in the letter had them (WorldEventsMath.GaveItem); null for none, and in older saves.
        /// </summary>
        public string gave;

        public bool IsAnswer => answer != null;

        public void ExposeData()
        {
            Scribe_Values.Look(ref tick, "tick");
            Scribe_Values.Look(ref beat, "beat");
            Scribe_Values.Look(ref title, "title");
            Scribe_Values.Look(ref text, "text");
            Scribe_Values.Look(ref answer, "answer");
            Scribe_Values.Look(ref asked, "asked");
            Scribe_Values.Look(ref byDefault, "byDefault");
            Scribe_Values.Look(ref risk, "risk");
            Scribe_Values.Look(ref moved, "moved");
            Scribe_Values.Look(ref gave, "gave");
        }
    }

    /// <summary>One world situation as it runs: who it's about, how long it lasts, what the colony has done.</summary>
    public class WorldSituation : IExposable
    {
        public int id;
        public WorldSituationDef def;
        public int startTick;
        public int endTick;
        public SituationContext ctx = new SituationContext();
        public List<string> flags = new List<string>();
        /// <summary>How much the colony has taken part (each answer adds its help).</summary>
        public int help;
        /// <summary>The colony's part, told when it ends ("sent medicine to Kettleford").</summary>
        public List<string> deeds = new List<string>();
        public List<BeatState> beats = new List<BeatState>();
        /// <summary>An answer brought the end nearer: this ending, at this tick.</summary>
        public string pendingEnding;
        public int pendingTick = -1;
        public bool ended;
        public string endingKey;
        /// <summary>Colonists it hurt (the warlord's raids): they feel how it ends.</summary>
        public List<Pawn> sufferers = new List<Pawn>();
        /// <summary>People the situation made and keeps in the world until it ends (claimants, a healer).</summary>
        public List<Pawn> held = new List<Pawn>();
        /// <summary>Numbers a worker keeps (raids beaten off, the day the last one came).</summary>
        public Dictionary<string, int> numbers = new Dictionary<string, int>();
        /// <summary>
        /// Where it happens, as the world ledger names places: the town ({PLACE}) when it is at one, else the tile when it
        /// has one, else none (a people with no town in reach). Set with the place's name (<see cref="At"/>); none in older saves.
        /// </summary>
        public Ref place;
        /// <summary>What it is about, as its start letter told it (its own words, the colony's part apart); none in older saves.</summary>
        public string about;
        /// <summary>
        /// What came of it while it ran: its letters and messages and the colony's answers, oldest first, the newest
        /// <see cref="WorldEventsMath.MaxSteps"/> kept (<see cref="Step"/>). Kept since the World events page came
        /// (<see cref="stepsKept"/>): one that began before reads its answers from the history instead.
        /// </summary>
        public List<SituationStep> steps = new List<SituationStep>();
        public bool stepsKept;

        public WorldSituationWorker Worker => def?.Worker;

        /// <summary>Notes something that came of it (World events page).</summary>
        public void Step(SituationStep step)
        {
            if (step == null) return;
            if (step.tick <= 0) step.tick = Now;
            WorldEventsMath.Keep(steps, step);
        }

        private static int Now => Find.TickManager.TicksGame;

        public bool Has(string flag) => !flag.NullOrEmpty() && flags.Contains(flag);

        public void Set(string flag)
        {
            if (!flag.NullOrEmpty() && !flags.Contains(flag)) flags.Add(flag);
            WorldSituations.Changed();
        }

        public void Clear(string flag)
        {
            if (flags.Remove(flag)) WorldSituations.Changed();
        }

        public bool HasAll(List<string> list) => list.NullOrEmpty() || list.All(Has);

        public bool HasNone(List<string> list) => list.NullOrEmpty() || !list.Any(Has);

        public int Num(string key) => numbers.TryGetValue(key, out int v) ? v : 0;

        public void SetNum(string key, int v) => numbers[key] = v;

        public void AddNum(string key, int v = 1) => numbers[key] = Num(key) + v;

        public float DaysIn => (Now - startTick) / (float)GenDate.TicksPerDay;

        public int TicksLeft => Mathf.Max(0, (pendingTick > 0 ? Mathf.Min(pendingTick, endTick) : endTick) - Now);

        public int Duration => Mathf.Max(1, endTick - startTick);

        public string Label => (def?.LabelCap.ToString() ?? "?") + (ctx.name.NullOrEmpty() ? "" : ": " + ctx.name);

        /// <summary>It happens at this town ({PLACE} its name), or, with none, at a place only named (a people's own name).</summary>
        public void At(Settlement town, string orName = null)
        {
            ctx.placeName = town?.Name ?? orName;
            place = Refs.Place(town);
        }

        /// <summary>It happens on this tile of the planet, with no town on it: {PLACE} is the name the texts give it.</summary>
        public void At(PlanetTile tile, string name)
        {
            ctx.placeName = name;
            place = Refs.Of(tile);
        }

        /// <summary>Keeps someone in the world while the situation needs them.</summary>
        public void Hold(Pawn p)
        {
            if (p == null || p.Dead || p.Spawned) return;
            if (!held.Contains(p)) held.Add(p);
            // The ledger's reason; the game told as always (into the world for good, or kept there).
            WorldLedger.Keep(p, KeepFor.Situation(id), false);
            if (!Find.WorldPawns.Contains(p)) Find.WorldPawns.PassToWorld(p, PawnDiscardDecideMode.KeepForever);
            else Find.WorldPawns.ForcefullyKeptPawns.Add(p);
        }

        /// <summary>Lets go of everyone it kept (anyone something else of Rimfolk still keeps stays: WorldLedger.Release).</summary>
        public void ReleaseAll()
        {
            foreach (var p in held.Where(p => p != null))
            {
                if (!WorldLedger.Release(p, KeepFor.Situation(id))) continue;
                Find.WorldPawns.ForcefullyKeptPawns.Remove(p);
            }
            held.Clear();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            // A situation Rimfolk no longer has loads as nothing (and is dropped) instead of an error.
            CouncilScribe.LookDef(ref def, "def");
            Scribe_Values.Look(ref startTick, "startTick");
            Scribe_Values.Look(ref endTick, "endTick");
            Scribe_Deep.Look(ref ctx, "ctx");
            Scribe_Collections.Look(ref flags, "flags", LookMode.Value);
            Scribe_Values.Look(ref help, "help");
            Scribe_Collections.Look(ref deeds, "deeds", LookMode.Value);
            Scribe_Collections.Look(ref beats, "beats", LookMode.Deep);
            Scribe_Values.Look(ref pendingEnding, "pendingEnding");
            Scribe_Values.Look(ref pendingTick, "pendingTick", -1);
            Scribe_Values.Look(ref ended, "ended");
            Scribe_Values.Look(ref endingKey, "endingKey");
            Scribe_Collections.Look(ref sufferers, "sufferers", LookMode.Reference);
            Scribe_Collections.Look(ref held, "held", LookMode.Reference);
            Scribe_Collections.Look(ref numbers, "numbers", LookMode.Value, LookMode.Value);
            Refs.Look(ref place, "place");
            Scribe_Values.Look(ref about, "about");
            Scribe_Collections.Look(ref steps, "steps", LookMode.Deep);
            Scribe_Values.Look(ref stepsKept, "stepsKept");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (ctx == null) ctx = new SituationContext();
                ctx.situationId = id;
                if (flags == null) flags = new List<string>();
                if (deeds == null) deeds = new List<string>();
                // A deed saved with its event's name still holding its place ("bought timber from the timber rafts of {PLACE}"):
                // mended once its people and place are read back, as the name is.
                for (int i = 0; i < deeds.Count; i++) deeds[i] = SituationContext.Filled(ctx, deeds[i]);
                if (steps == null) steps = new List<SituationStep>();
                steps.RemoveAll(st => st == null);
                if (beats == null) beats = new List<BeatState>();
                beats.RemoveAll(b => b == null || b.key.NullOrEmpty());
                if (sufferers == null) sufferers = new List<Pawn>();
                sufferers.RemoveAll(p => p == null);
                if (held == null) held = new List<Pawn>();
                held.RemoveAll(p => p == null);
                if (numbers == null) numbers = new Dictionary<string, int>();
            }
        }
    }

    /// <summary>What's left of a world situation once it's over: who it was about, how it ended, whether the colony helped.</summary>
    public class SituationRecord : IExposable
    {
        public string defName;
        public string label;
        public Faction faction;
        public string ending;
        public bool helped;
        public int help;
        public int startTick;
        public int endTick;
        /// <summary>Its own name ("the gray cough", "the Ashen Banner"), or null (older saves, or it had none).</summary>
        public string name;
        /// <summary>The flags it ended with (the swarm struck, the colony sold food dear), for what follows from it.</summary>
        public List<string> flags = new List<string>();
        /// <summary>What has followed from it already (world events and Rimfolk events, by defName): each only once.</summary>
        public List<string> followUps = new List<string>();
        /// <summary>Where it happened (<see cref="WorldSituation.place"/>): a town, a tile, or none (and none in older saves).</summary>
        public Ref place;
        /// <summary>The colony's part, as its ending's letter told it (none in older saves).</summary>
        public List<string> deeds = new List<string>();
        /// <summary>How it ended: its ending letter's title and line (the chronicle's), in the world event's own words; null when it faded quietly or in older saves.</summary>
        public string endTitle, endText;
        /// <summary>What its ending changed (goodwill, fortunes), joined; null for nothing.</summary>
        public string moved;
        /// <summary>The place's name when it ended ({PLACE}), for a place that may since be gone.</summary>
        public string placeName;
        /// <summary>
        /// The colony's goods and silver it moved over its days, added up (its answers', and silver it was owed when it
        /// ended), one to a line ("-40 silver", "+100 wood"); null for none, and in older saves.
        /// </summary>
        public string gave;

        public bool Followed(string defName) => followUps != null && followUps.Contains(defName);

        public void Follow(string defName)
        {
            if (followUps == null) followUps = new List<string>();
            if (!followUps.Contains(defName)) followUps.Add(defName);
        }

        public bool Has(string flag) => flags != null && flags.Contains(flag);

        /// <summary>What the texts call it: its own name, or what it was.</summary>
        public string Called => !name.NullOrEmpty() ? name : DefDatabase<WorldSituationDef>.GetNamedSilentFail(defName ?? "")?.label ?? label ?? "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName");
            Scribe_Values.Look(ref label, "label");
            Scribe_References.Look(ref faction, "faction");
            Scribe_Values.Look(ref ending, "ending");
            Scribe_Values.Look(ref helped, "helped");
            Scribe_Values.Look(ref help, "help");
            Scribe_Values.Look(ref startTick, "startTick");
            Scribe_Values.Look(ref endTick, "endTick");
            Scribe_Values.Look(ref name, "name");
            Scribe_Collections.Look(ref flags, "flags", LookMode.Value);
            Scribe_Collections.Look(ref followUps, "followUps", LookMode.Value);
            Refs.Look(ref place, "place");
            Scribe_Collections.Look(ref deeds, "deeds", LookMode.Value);
            Scribe_Values.Look(ref endTitle, "endTitle");
            Scribe_Values.Look(ref endText, "endText");
            Scribe_Values.Look(ref moved, "moved");
            Scribe_Values.Look(ref placeName, "placeName");
            Scribe_Values.Look(ref gave, "gave");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (flags == null) flags = new List<string>();
                if (followUps == null) followUps = new List<string>();
                if (deeds == null) deeds = new List<string>();
            }
        }
    }

    /// <summary>A world situation's question for the colony.</summary>
    public class ChoiceLetter_Situation : RimfolkLetter
    {
        public SituationContext ctx;
        public string beatKey;
        public bool resolved;

        public WorldSituation Situation => WorldSituations.Instance?.Get(ctx?.situationId ?? -1);

        public SituationBeat Beat => Situation?.def?.Beat(beatKey);

        public override bool CanDismissWithRightClick => false;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                var s = Situation;
                var beat = Beat;
                if (ArchivedOnly || resolved || s == null || s.ended || beat == null || beat.options.NullOrEmpty())
                {
                    yield return Option_Close;
                    yield break;
                }
                for (int i = 0; i < beat.options.Count; i++)
                {
                    int index = i;
                    var o = beat.options[i];
                    if (!s.Worker.Offered(s, beat, i)) continue;
                    // The default answer is always possible, so the letter can never trap the player.
                    string why = i == beat.defaultOption ? null : s.Worker.Unavailable(s, ctx, beat, i) ?? o.effects?.Select(e => e.Unavailable(ctx)).FirstOrDefault(r => r != null);
                    // What the answer does, under it and on hover (Dilemmas/DilemmaImpact.cs).
                    yield return DilemmaImpact.Option(ctx, s, o, index, ctx.Format(o.label), why, () =>
                    {
                        WorldSituations.Instance?.Resolve(this, index, false);
                        Find.LetterStack.RemoveLetter(this);
                    });
                }
                yield return Option_Postpone;
            }
        }

        /// <summary>Unanswered when the time runs out: the default happens.</summary>
        public override void Removed()
        {
            base.Removed();
            if (!resolved) WorldSituations.Instance?.Resolve(this, Beat?.defaultOption ?? 0, true);
        }

        /// <summary>The event card: who and what the situation's question is about.</summary>
        public override void Describe(EventCardFacts facts) => facts.Context(ctx);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref ctx, "ctx");
            Scribe_Values.Look(ref beatKey, "beatKey");
            Scribe_Values.Look(ref resolved, "resolved");
        }
    }
}
