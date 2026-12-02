// How often a colonist gets an everyday ailment and a setback at the default settings, a colonist-year (60 days), by play
// style, beside the game's own rate of comparable things (food poisoning, its own diseases, hurts at work) and Rimfolk's
// shared harm budget (docs/review-ailments-setbacks.md). Played by the colony-year simulator itself (Sim.cs), six colonists
// on a temperate home; the onsets and setbacks are counted in the measured year. Printed, nothing written:
//   dotnet run -c Release --project Tools/Balance -- --ailments [repo root] [--runs N] [--colonists N]

namespace Balance
{
    public static class AilmentRates
    {
        /// <summary>
        /// The game's own food poisoning, a colonist-year: a cooked meal's chance from its cook (the Almanac's figures: about 5%
        /// at Cooking 0, 0.5% at 6 and 0.1% from 9; a dirty kitchen raises it), two meals a day for 60 days. Well run: a cook
        /// of 9 or more in a clean kitchen; average: a cook of about 6; neglectful: a cook of about 3 (2%) in a dirty one.
        /// </summary>
        public static readonly Dictionary<string, float> GameFoodPoisonPerMeal = new Dictionary<string, float>
        {
            ["well"] = 0.001f, ["avg"] = 0.005f, ["neglect"] = 0.025f
        };

        public const float MealsPerDay = 2f;

        /// <summary>
        /// The game's own human diseases, cases a colonist-year: its storyteller's rate on a temperate home (every 50 days at
        /// Strive to survive), each taking its share of the colony (Rates.GameDiseaseKinds, at least one, at most so many).
        /// </summary>
        public static double GameDiseaseCases(int colonists)
        {
            double perYear = Colony.YearDays / (Rates.GameDiseaseMtbDays * Rates.GameDiseaseInterval);
            double weight = Rates.GameDiseaseKinds.Sum(k => k.weight), cases = 0;
            foreach (var k in Rates.GameDiseaseKinds)
            {
                double share = (k.shareMin + k.shareMax) / 2.0;
                cases += k.weight / weight * Math.Min(k.most, Math.Max(1, Math.Round(colonists * share)));
            }
            return perYear * cases / colonists;
        }

        public static void Run(string[] args)
        {
            string root = ".";
            int runs = 120, n = 6;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--ailments": break;
                    case "--runs": runs = int.Parse(args[++i]); break;
                    case "--colonists": n = int.Parse(args[++i]); break;
                    default: root = args[i]; break;
                }
            }
            var defs = new DefSet(root);
            var src = new SourceConstants(root);
            Code.Read(src);
            var set = new Settings(src.SettingDefaults());
            double years = runs * (double)n * Colony.MeasuredYears;
            float harm = ColonyCouncil.HarmBudgetMath.Budget(ColonyCouncil.HarmKinds.All);
            Console.WriteLine($"Everyday ailments and setbacks a colonist-year ({Colony.YearDays} days), {n} colonists, default settings, {runs} colony-years a case.");
            Console.WriteLine($"The shared harm budget (Rimfolk's hurts from everyday life, the land's and the work's ailments among them): {harm:0.00} a colonist-year.");
            Console.WriteLine();
            Console.WriteLine("| Play | Everyday, with a message | Quiet ones | The land's and the work's (in the harm budget) | After-effects | Serious | Caught (going round) | In all, with a message | Time with one | The game's food poisoning | The game's diseases | The game's in all | Setbacks (memories) |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            var top = new Dictionary<string, Dictionary<string, double>>();
            var setTop = new Dictionary<string, Dictionary<string, double>>();
            foreach (var style in Rates.Styles)
            {
                var colonies = new Colony[runs];
                Parallel.For(0, runs, i =>
                {
                    var c = new Colony(defs, set, style, n, 1000 * n + 17 * i + style.key.Length * 7919);
                    c.Run();
                    colonies[i] = c;
                });
                var onsets = new Dictionary<string, double>();
                foreach (var c in colonies)
                    foreach (var kv in c.onsetsBy)
                        onsets[kv.Key] = onsets.GetValueOrDefault(kv.Key) + kv.Value / years;
                var setbacks = new Dictionary<string, double>();
                foreach (var c in colonies)
                    foreach (var kv in c.setbacksBy)
                        setbacks[kv.Key] = setbacks.GetValueOrDefault(kv.Key) + kv.Value / years;
                double Sum(Func<AilmentInfo, bool> f) => onsets.Where(kv => defs.ailments.TryGetValue(kv.Key, out var a) && f(a)).Sum(kv => kv.Value);
                bool Caught(AilmentInfo a) => defs.catching.Any(x => x.hediff == a.name);
                double loud = Sum(a => !a.serious && !a.lingering && !a.quiet && !a.capped && !Caught(a));
                double quiet = Sum(a => !a.serious && !a.lingering && a.quiet);
                double land = Sum(a => !a.serious && a.capped);
                double after = Sum(a => a.lingering);
                double serious = Sum(a => a.serious);
                double caught = Sum(a => !a.serious && Caught(a));
                double ill = colonies.Sum(c => c.ailmentDays) / years / Colony.YearDays;
                double food = GameFoodPoisonPerMeal[style.key] * MealsPerDay * Colony.YearDays;
                double disease = GameDiseaseCases(n);
                Console.WriteLine($"| {style.name} | {loud:0.00} | {quiet:0.00} | {land:0.00} | {after:0.00} | {serious:0.00} | {caught:0.00} | {loud + land + caught + serious:0.00} | {ill:P0} | {food:0.00} | {disease:0.00} | {food + disease:0.00} | {setbacks.Values.Sum():0.0} |");
                top[style.key] = onsets;
                setTop[style.key] = setbacks;
            }
            Console.WriteLine();
            Console.WriteLine("The commonest ailments, onsets a colonist-year (well run / average / neglectful):");
            Console.WriteLine();
            foreach (var k in top["avg"].Keys.Union(top["well"].Keys).OrderByDescending(x => top["avg"].GetValueOrDefault(x) + top["well"].GetValueOrDefault(x)).Take(20))
            {
                defs.ailments.TryGetValue(k, out var a);
                string kind = a == null ? "" : a.serious ? " (serious)" : a.lingering ? " (after-effect)" : a.quiet ? " (quiet)" : a.capped ? " (harm budget)" : "";
                Console.WriteLine($"- {k}{kind}: {top["well"].GetValueOrDefault(k):0.00} / {top["avg"].GetValueOrDefault(k):0.00} / {top["neglect"].GetValueOrDefault(k):0.00}");
            }
            Console.WriteLine();
            Console.WriteLine("The commonest setbacks, a colonist-year (well run / average / neglectful):");
            Console.WriteLine();
            foreach (var k in setTop["avg"].OrderByDescending(kv => kv.Value).Take(15).Select(kv => kv.Key))
                Console.WriteLine($"- {k}: {setTop["well"].GetValueOrDefault(k):0.00} / {setTop["avg"].GetValueOrDefault(k):0.00} / {setTop["neglect"].GetValueOrDefault(k):0.00}");
        }
    }
}
