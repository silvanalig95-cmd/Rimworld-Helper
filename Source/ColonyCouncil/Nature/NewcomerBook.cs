using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The land's newcomers on one home map (docs/design/living-land-newcomers.md): plants and animals from the lands next to this
    /// one in climate, after the climate drifted or a year had its own extreme (B4, Nature/NewcomerArrivals.cs), and now and then a
    /// tree from far away that takes root on the land (B2, Nature/StrangeTree.cs). On its own 250-tick slot (Sched.RareNewcomers)
    /// it runs once a day (each map on its own cycle: the climate watched, a newcomer come, the plants spreading, each kind
    /// judged, the tree's chance) and about once an hour (the tree found, the council's work on it given to a free hand). Nothing
    /// on the other cycles.
    ///
    /// What it keeps is small and capped: the waves waiting (NewcomerMath.MaxWaves), the kinds watched (MaxKinds), the record's
    /// lines for the annals (MaxNotes), the drift's steps told, the extreme last seen, and the one tree. Saved as short lines.
    /// </summary>
    public class NewcomerBook : MapComponent
    {
        private List<string> waves = new List<string>();
        private List<string> kinds = new List<string>();
        private List<string> notes = new List<string>();

        [Unsaved] internal List<NewcomerWave> Waves = new List<NewcomerWave>();
        [Unsaved] internal List<NewcomerKind> Kinds = new List<NewcomerKind>();
        [Unsaved] internal List<NewcomerNote> Notes = new List<NewcomerNote>();

        /// <summary>The drift's steps told each way (warm, cold, wet, dry), and whether the count has begun.</summary>
        internal int[] told = new int[4];
        internal bool driftBegun;
        /// <summary>The land day the last wave began, and the tree's chance raised until this day.</summary>
        internal int lastWave = -1, boostUntil = -1;
        /// <summary>The once in a lifetime going on when last looked ("year:quadrum:kind"), and a year whose own extreme showed.</summary>
        internal string rareSeen;
        internal int extremeYear = -1;
        internal YearKind extremeYearKind;

        // The tree not of this land: the tree, its kind and the land it grows wild in, when it took root and was found, the
        // council asked and its answer, the work waiting for a free hand.
        internal Plant tree;
        internal string treeDef, treeFrom, treeAnswer, work;
        internal int treeDay = -1, treeFound = -1, treeLast = -99999, workSince = -1;
        internal bool treeAsked;
        internal Pawn worker;

        public NewcomerBook(Map map) : base(map)
        {
        }

        public static NewcomerBook Of(Map map) => map?.GetComponent<NewcomerBook>();

        private static Game lastGame;

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (lastGame == Current.Game) return;
            lastGame = Current.Game;
            NewcomerLands.Forget();
        }

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        /// <summary>Newcomers come on a turn of the climate (setting "Newcomers from other lands").</summary>
        public static bool NewcomersOn => S?.landNewcomers ?? true;

        /// <summary>A tree from far away takes root now and then (setting "A tree not of this land").</summary>
        public static bool TreesOn => S?.strangeTrees ?? true;

        /// <summary>The land's day: the local year's days counted on (as the weather record counts them).</summary>
        public int Today => GenLocalDate.Year(map) * WeatherMath.YearDays + GenLocalDate.DayOfYear(map);

        /// <summary>The cycle of the day (0 to 239) this map's daily part runs on, and its hourly parts every ten cycles from it.</summary>
        internal int DayCycle => 40 + Sched.Mod(map.uniqueID * 13, 180);

        public override void MapComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (!Sched.Every(tick, Sched.RareTicks, Sched.RareNewcomers)) return;
            if (!NewcomersOn && !TreesOn && work == null) return;
            int cycle = Sched.Mod(tick, Sched.DayTicks) / Sched.RareTicks;
            int day = DayCycle;
            if (Sched.Mod(cycle - day, 10) != 0) return;
            if (!map.IsPlayerHome || MapFacts.InVacuum(map)) return;
            using var clock = PassClock.Time(Pass.RareNewcomers);
            if (cycle == day) Day();
            Safe("the tree's hour", () => StrangeTree.Hour(map, this));
        }

        /// <summary>The day's part: the climate watched and the newcomers (when on), the tree.</summary>
        internal void Day()
        {
            if (NewcomersOn) Safe("the newcomers", () => NewcomerArrivals.Day(map, this));
            Safe("the tree's day", () => StrangeTree.Day(map, this));
        }

        private static void Safe(string what, Action a)
        {
            try
            {
                a();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: " + what, e);
            }
        }

        // ---------------- The record ----------------

        internal void Note(NewcomerNoteKind what, string def, NewcomerDir dir, bool animal)
        {
            Notes.Add(new NewcomerNote { year = GenLocalDate.Year(map), what = what, def = def, dir = dir, animal = animal });
            NewcomerMath.Trim(Notes, NewcomerMath.MaxNotes);
        }

        /// <summary>Every kind that came or was looked for here, and the trees that took root, so none comes twice.</summary>
        internal HashSet<string> Known()
        {
            var set = new HashSet<string>(Kinds.Select(k => k.def));
            foreach (var n in Notes) set.Add(n.def);
            if (treeDef != null) set.Add(treeDef);
            return set;
        }

        /// <summary>The plants that came from other lands and took hold here, for the land's regrowth (LandPlants): they are the land's own now.</summary>
        public static List<ThingDef> Settled(Map map)
        {
            var b = Of(map);
            if (b == null) return new List<ThingDef>();
            return b.Kinds.Where(k => !k.animal && k.state == NewcomerState.Settled).Select(k => DefDatabase<ThingDef>.GetNamedSilentFail(k.def)).Where(d => d?.plant != null).ToList();
        }

        private static string LabelOf(NewcomerNote n, bool plural)
        {
            if (n.animal)
            {
                var k = DefDatabase<PawnKindDef>.GetNamedSilentFail(n.def);
                return k == null ? null : plural ? k.GetLabelPlural() : k.label;
            }
            var d = DefDatabase<ThingDef>.GetNamedSilentFail(n.def);
            return d == null ? null : plural && d.plant?.IsTree == true ? Find.ActiveLanguageWorker.Pluralize(d.label) : d.label;
        }

        /// <summary>
        /// The year's newcomers for the annals: what came onto the land, what took hold, what died out, and the tree not of this
        /// land with what the colony did with it. Null when nothing happened.
        /// </summary>
        public string AnnalsLine(int year)
        {
            var mine = Notes.Where(n => n.year == year).ToList();
            if (mine.Count == 0) return null;
            var parts = new List<string>();
            List<string> Labels(NewcomerNoteKind k) => mine.Where(n => n.what == k).Select(n => LabelOf(n, true)).Where(l => l != null).Distinct().ToList();
            var came = Labels(NewcomerNoteKind.Arrived);
            if (came.Count > 0) parts.Add("CC_Newc_Annals_Came".Translate(TextUtil.JoinAnd(came)).Resolve());
            var held = Labels(NewcomerNoteKind.Settled);
            if (held.Count > 0) parts.Add("CC_Newc_Annals_Held".Translate(TextUtil.JoinAnd(held)).Resolve().CapitalizeFirst());
            var gone = Labels(NewcomerNoteKind.Gone);
            if (gone.Count > 0) parts.Add("CC_Newc_Annals_Gone".Translate(TextUtil.JoinAnd(gone)).Resolve());
            foreach (var n in mine.Where(n => n.what >= NewcomerNoteKind.TreeRooted))
            {
                string label = LabelOf(n, false);
                if (label == null) continue;
                parts.Add(("CC_Newc_Annals_" + n.what).Translate(label.Named("TREE")).Resolve());
            }
            return parts.Count == 0 ? null : string.Join(" ", parts);
        }

        /// <summary>A line for the dev actions: what the record holds now.</summary>
        internal string Describe()
        {
            var lines = new List<string>
            {
                "waves: " + (Waves.Count == 0 ? "none" : string.Join("; ", Waves.Select(w => w.dir + " (" + w.cause + ") from day " + w.day + ", next " + w.next + ", " + w.plants + " plant(s) and " + w.animals + " animal(s) to come" + (w.started ? "" : ", waiting")))),
                "kinds: " + (Kinds.Count == 0 ? "none" : string.Join("; ", Kinds.Select(k => k.def + (k.animal ? " (animal)" : k.tree ? " (tree)" : "") + " from " + k.dir + ", came day " + k.day + " (" + k.count + "), " + k.state))),
                "drift steps told: warm " + told[0] + ", cold " + told[1] + ", wet " + told[2] + ", dry " + told[3] + (driftBegun ? "" : " (not begun)") + "; last wave day " + lastWave
                + "; once in a lifetime seen " + (rareSeen ?? "none") + "; a year's extreme " + (extremeYear >= 0 ? extremeYear + " " + extremeYearKind : "none"),
                "tree: " + (tree != null && tree.Spawned ? treeDef + " at " + tree.Position + " (" + tree.Growth.ToStringPercent() + "), from " + (treeFrom ?? "nowhere") + ", took root day " + treeDay
                                                         + (treeFound >= 0 ? ", found day " + treeFound : ", not found") + (treeAsked ? ", asked" : "") + (treeAnswer != null ? ", " + treeAnswer : "") + (work != null ? ", work waiting: " + work : "")
                    : "none (the last ended day " + treeLast + ")") + "; the tree's chance raised until day " + boostUntil,
                "notes: " + string.Join("; ", Notes.Select(n => n.year + " " + n.what + " " + n.def))
            };
            return string.Join("\n", lines);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                waves = Waves.Select(NewcomerMath.Pack).ToList();
                kinds = Kinds.Select(NewcomerMath.Pack).ToList();
                notes = Notes.Select(NewcomerMath.Pack).ToList();
            }
            Scribe_Collections.Look(ref waves, "waves", LookMode.Value);
            Scribe_Collections.Look(ref kinds, "kinds", LookMode.Value);
            Scribe_Collections.Look(ref notes, "notes", LookMode.Value);
            int warm = told[0], cold = told[1], wet = told[2], dry = told[3];
            Scribe_Values.Look(ref warm, "toldWarm");
            Scribe_Values.Look(ref cold, "toldCold");
            Scribe_Values.Look(ref wet, "toldWet");
            Scribe_Values.Look(ref dry, "toldDry");
            told = new[] { warm, cold, wet, dry };
            Scribe_Values.Look(ref driftBegun, "driftBegun");
            Scribe_Values.Look(ref lastWave, "lastWave", -1);
            Scribe_Values.Look(ref boostUntil, "boostUntil", -1);
            Scribe_Values.Look(ref rareSeen, "rareSeen");
            Scribe_Values.Look(ref extremeYear, "extremeYear", -1);
            Scribe_Values.Look(ref extremeYearKind, "extremeYearKind");
            Scribe_References.Look(ref tree, "tree");
            Scribe_Values.Look(ref treeDef, "treeDef");
            Scribe_Values.Look(ref treeFrom, "treeFrom");
            Scribe_Values.Look(ref treeAnswer, "treeAnswer");
            Scribe_Values.Look(ref work, "work");
            Scribe_Values.Look(ref treeDay, "treeDay", -1);
            Scribe_Values.Look(ref treeFound, "treeFound", -1);
            Scribe_Values.Look(ref treeLast, "treeLast", -99999);
            Scribe_Values.Look(ref workSince, "workSince", -1);
            Scribe_Values.Look(ref treeAsked, "treeAsked");
            Scribe_References.Look(ref worker, "worker");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Waves = (waves ?? new List<string>()).Select(NewcomerMath.UnpackWave).Where(w => w != null).ToList();
                NewcomerMath.Trim(Waves, NewcomerMath.MaxWaves);
                Kinds = (kinds ?? new List<string>()).Select(NewcomerMath.UnpackKind).Where(k => k != null).ToList();
                NewcomerMath.Trim(Kinds, NewcomerMath.MaxKinds);
                Notes = (notes ?? new List<string>()).Select(NewcomerMath.UnpackNote).Where(n => n != null).ToList();
                NewcomerMath.Trim(Notes, NewcomerMath.MaxNotes);
            }
            if (Scribe.mode == LoadSaveMode.Saving || Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Only the lists in memory are kept between saves.
                waves = new List<string>();
                kinds = new List<string>();
                notes = new List<string>();
            }
        }
    }
}
