using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// A colony-year of the gods' happenings at one home, played day by day over the mod's own pure rules (the player, 6 December
/// 2026: "it really feels like a god ... that has intentions and also character ... not ... constant god events popping up
/// all the time"; docs/gods-intentions.md). Before: every happening at its own pace times its god's will (as the code was).
/// After: the same, through the gods' intentions (GodIntentionsMath: an arc a god at a time, its signs, its act, a rest).
/// The reasons each happening waits for come at the shares Tools/Balance/gods_pace.py estimates (a drawn happening's reason
/// on one day in ten and a strong one in fifty, a moment one follows once in twenty days, and so on); the colony's own causes
/// for the gods (a devotee, prayers, an offence, a death) at shares named below. Counts are per home and 60-day year.
/// </summary>
public static class GodIntentionsSim
{
    public enum Colony
    {
        /// <summary>Minds no god: every god has heard of only, nobody believes, nothing calls them but now and then a stir.</summary>
        Indifferent,
        /// <summary>Its faith holds three gods (a devoted and a leaner, a prayer now and then, a little favour), it has heard of the rest; a god's stir on a fifth of days.</summary>
        Typical,
        /// <summary>Five gods held strongly, places of theirs, prayers and gifts often, two of them favoured.</summary>
        Devout
    }

    public sealed class Happened
    {
        public int run, day;
        public string god, kind, what;
        public GodBeat beat;
    }

    public sealed class Result
    {
        public int years;
        public readonly List<Happened> all = new List<Happened>();
        public int arcs, arcsActed, arcsFaded, arcsNeedingAct, arcsNeedingActActed;
        public readonly Dictionary<GodIntent, int> intents = new Dictionary<GodIntent, int>();
        public double PerYear(Func<Happened, bool> which) => all.Count(which) / (double)years;
        public double Acts => PerYear(h => h.beat == GodBeat.Act || h.beat == GodBeat.Herald);
        public double Signs => PerYear(h => h.beat == GodBeat.Sign);
        public double Between => PerYear(h => h.beat == GodBeat.Between);
        public double Total => all.Count / (double)years;
    }

    private static readonly string[] Keys = OwnHappeningsMath.Gods;

    private static GodNature NatureOf(string k) => k switch
    {
        "Hollin" => GodNature.Patient, "Smoulder" => GodNature.Proud, "Bellwether" => GodNature.Grieving, "Morel" => GodNature.Generous, "Ennu" => GodNature.Generous,
        "Pip" => GodNature.Playful, "Cirrus" => GodNature.Capricious, "Hush" => GodNature.Cold, "Undertow" => GodNature.Jealous, "Helios" => GodNature.Patient,
        "Selene" => GodNature.Cold, "Mog" => GodNature.Proud, "Murmur" => GodNature.Wrathful, "Ducat" => GodNature.Generous, _ => GodNature.Capricious
    };

    private static (GodDomain, GodDomain) DomainsOf(string k) => k switch
    {
        "Hollin" => (GodDomain.Wild, GodDomain.Harvest), "Smoulder" => (GodDomain.Craft, GodDomain.Hearth), "Bellwether" => (GodDomain.Hunt, GodDomain.Wild),
        "Morel" => (GodDomain.Dead, GodDomain.Harvest), "Ennu" => (GodDomain.Way, GodDomain.Hearth), "Pip" => (GodDomain.Machine, GodDomain.Craft),
        "Cirrus" => (GodDomain.Storm, GodDomain.Night), "Hush" => (GodDomain.Night, GodDomain.Dead), "Undertow" => (GodDomain.Void, GodDomain.None),
        "Helios" => (GodDomain.Hearth, GodDomain.Harvest), "Selene" => (GodDomain.Night, GodDomain.Healing), "Mog" => (GodDomain.Dead, GodDomain.Hearth),
        "Murmur" => (GodDomain.Waters, GodDomain.Harvest), "Ducat" => (GodDomain.Way, GodDomain.Craft), _ => (GodDomain.Hearth, GodDomain.Night)
    };

    /// <summary>The gods that can come as the stranger, a sacred animal or rising from the land (Defs/GodDefs/Rimfolk_GodsOnMap_Shapes.xml, their sacred animals).</summary>
    private static readonly HashSet<string> Comes = new HashSet<string> { "Hollin", "Ennu", "Bellwether", "Mog", "Murmur", "Cirrus", "Hush", "Smoulder", "Morel" };

    public static bool CanCome(string key) => Comes.Contains(key);

    // The reasons, as Tools/Balance/gods_pace.py estimates them.
    private const double Moment = 0.05, FavourAct = 0.5, DeepHours = 4, DreamNight = 0.3;
    // A drawn happening's reason begins on this share of the days it has none and lasts 3 to 10 days (a tenth of days in all,
    // as gods_pace.py's 10% ordinary and 2% strong), one in six strong.
    private const double ReasonStarts = 0.02, StrongShare = 1.0 / 6.0;
    private const int ReasonDaysMin = 2, ReasonDaysMax = 9;
    private const double DeathsAYear = 2, DebtsAYear = 1, StirShare = 0.2;
    private const int Year = 60;

    private sealed class G
    {
        public string key;
        public GodNature nature;
        public GodDomain d1, d2;
        public bool held, comes;
        public float will, called;
        public float standing;
        public GodIntent arcIntent = GodIntent.None;
        public GodArcStage stage = GodArcStage.None;
        public int stageAt, signs, restUntil = -9999, lastEndAt = -9999;
        public bool acted;
        public GodIntent lastIntent = GodIntent.None;
        public GodArcEnd lastEnd = GodArcEnd.None;
    }

    public static Result Run(Colony colony, bool intentions, int runs = 40, int years = 10, int seed = 11)
    {
        var res = new Result { years = runs * years };
        var rng = new Random(seed + (int)colony * 1000 + (intentions ? 7 : 0));
        var own = OwnHappeningsMath.All.Where(h => GodIntentionsMath.Of(h).beat != GodBeat.Follow).ToList();
        for (int run = 0; run < runs; run++)
        {
            var gods = Keys.Select(k => new G { key = k, nature = NatureOf(k), d1 = DomainsOf(k).Item1, d2 = DomainsOf(k).Item2, comes = Comes.Contains(k) }).ToList();
            var held = colony == Colony.Indifferent ? new string[0] : colony == Colony.Typical ? new[] { "Hollin", "Morel", "Helios" } : new[] { "Hollin", "Morel", "Helios", "Selene", "Smoulder" };
            foreach (var g in gods)
            {
                g.held = held.Contains(g.key);
                // The wills, as GodWillMath reads them in Tools/Balance/gods_pace.py's columns.
                float heard = GodWillMath.Will(0f, GodWillMath.Interest(0f, 0, 0, 0, true, false), 0f);
                if (colony == Colony.Indifferent)
                {
                    g.will = GodWillMath.Will(0f, 0f, 0f);
                    g.called = GodWillMath.Will(0.6f, 0f, 0f);
                    g.standing = 0f;
                }
                else if (g.held && colony == Colony.Typical)
                {
                    g.will = GodWillMath.Will(0f, GodWillMath.Interest(1.5f, 0, 0, 1, true, true), GodWillMath.Temper(20f));
                    g.called = GodWillMath.Will(0.8f, GodWillMath.Interest(1.5f, 1, 1, 1, true, true), GodWillMath.Temper(30f));
                    g.standing = 30f;
                }
                else if (g.held)
                {
                    g.will = GodWillMath.Will(0.2f, GodWillMath.Interest(3f, 1, 2, 2, true, true), GodWillMath.Temper(50f));
                    g.called = GodWillMath.Will(0.8f, GodWillMath.Interest(3f, 1, 2, 2, true, true), GodWillMath.Temper(60f));
                    g.standing = g.key == "Hollin" || g.key == "Selene" ? 60f : 35f;
                }
                else
                {
                    g.will = heard;
                    g.called = GodWillMath.Will(0.6f, GodWillMath.Interest(0f, 0, 0, 0, true, false), 0f);
                    g.standing = 0f;
                }
            }
            var last = new Dictionary<OwnHappening, int>();
            var reasonUntil = new Dictionary<OwnHappening, (int until, bool strong)>();
            var lastSrc = new Dictionary<string, int>();
            int lastActAt = -9999, lastFormedAt = -9999;
            string lastActGod = null;
            int lastAny = -99999, lastStranger = -99999, lastAnimal = -99999;
            int days = years * Year;
            // The colony's own causes, held over a few days each.
            int deathUntil = -1, dyingUntil = -1, despairUntil = -1, hungerUntil = -1, hardUntil = -1, birthUntil = -1, newcomerUntil = -1;
            var offenceUntil = new Dictionary<string, int>();
            var deedUntil = new Dictionary<string, int>();
            for (int day = 0; day < days; day++)
            {
                // ---- the day's causes ----
                if (rng.NextDouble() < DeathsAYear / Year) deathUntil = day + 3;
                if (rng.NextDouble() < 3.0 / Year) dyingUntil = day + 2;
                if (rng.NextDouble() < 3.0 / Year) despairUntil = day + 2;
                if (rng.NextDouble() < 2.0 / Year) hungerUntil = day + 4;
                if (rng.NextDouble() < 1.0 / Year) hardUntil = day + 8;
                if (rng.NextDouble() < 0.5 / Year) birthUntil = day + 3;
                if (rng.NextDouble() < 1.5 / Year) newcomerUntil = day + 5;
                var stirs = new HashSet<string>();
                foreach (var g in gods)
                {
                    if (rng.NextDouble() < (colony == Colony.Indifferent ? StirShare / 2 : StirShare)) stirs.Add(g.key);
                    if (g.held && rng.NextDouble() < (colony == Colony.Devout ? 0.012 : 0.02)) offenceUntil[g.key] = day + 4;
                    if (g.held && rng.NextDouble() < 0.04) deedUntil[g.key] = day + 4;
                }
                // The reasons the drawn happenings wait for: a state on the land that lasts a few days (trees felled, a death,
                // a dry spell), on about a tenth of days, one in six strong (Tools/Balance/gods_pace.py's shares).
                var why = new Dictionary<OwnHappening, GodPaceMath.Trigger>();
                foreach (var h in own)
                {
                    if (OwnHappeningsMath.PaceOf(h).mean <= 0f) continue;
                    if (!reasonUntil.TryGetValue(h, out var r) || day > r.until)
                    {
                        if (rng.NextDouble() < ReasonStarts) reasonUntil[h] = r = (day + 1 + rng.Next(ReasonDaysMin, ReasonDaysMax + 1), rng.NextDouble() < StrongShare);
                        else continue;
                    }
                    why[h] = r.strong ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;
                }
                float WillOf(G g) => stirs.Contains(g.key) ? g.called : g.will;
                bool quiet(G g) => lastActGod != null && lastActGod != g.key && day - lastActAt < GodIntentionsMath.QuietDays;
                float Scale(G g, GodBeat beat, GodIntent fits)
                {
                    float w = WillOf(g);
                    if (!intentions || beat == GodBeat.Follow) return w;
                    bool f = g.stage != GodArcStage.None && (fits & g.arcIntent) != 0;
                    return GodIntentionsMath.Scale(beat, g.stage, g.arcIntent, f, g.stage == GodArcStage.None && day < g.restUntil, quiet(g), w);
                }
                void Note(G g, GodBeat beat, GodIntent fits, string kind, string what)
                {
                    res.all.Add(new Happened { run = run, day = day, god = g.key, beat = beat, kind = kind, what = what });
                    if (!intentions) return;
                    if (beat == GodBeat.Act || beat == GodBeat.Herald)
                    {
                        if (g.stage != GodArcStage.None && (fits & g.arcIntent) != 0)
                        {
                            g.acted = true;
                            g.stage = GodArcStage.After;
                            g.stageAt = day;
                        }
                        lastActAt = day;
                        lastActGod = g.key;
                    }
                    else if (g.stage != GodArcStage.None && (fits & g.arcIntent) != 0) g.signs++;
                }

                // ---- the arcs step ----
                if (intentions)
                    foreach (var g in gods)
                    {
                        if (g.stage == GodArcStage.None) continue;
                        var next = GodIntentionsMath.Step(g.arcIntent, g.stage, day - g.stageAt, g.signs, g.acted, out var end);
                        if (end != GodArcEnd.None)
                        {
                            float moved = g.arcIntent == GodIntent.Punish ? (rng.NextDouble() < 0.5 ? 4f : -4f) : g.arcIntent == GodIntent.Test ? (rng.NextDouble() < 0.6 ? 4f : -4f) : 0f;
                            g.lastEnd = GodIntentionsMath.Outcome(end, moved);
                            g.lastIntent = g.arcIntent;
                            g.lastEndAt = day;
                            g.restUntil = day + (int)GodIntentionsMath.RestAfter(g.nature, g.acted);
                            if (g.acted) res.arcsActed++;
                            if (GodIntentionsMath.NeedsAct(g.arcIntent))
                            {
                                res.arcsNeedingAct++;
                                if (g.acted) res.arcsNeedingActActed++;
                            }
                            if (end == GodArcEnd.Faded) res.arcsFaded++;
                            g.stage = GodArcStage.None;
                            g.arcIntent = GodIntent.None;
                            continue;
                        }
                        if (next != g.stage)
                        {
                            g.stage = next;
                            g.stageAt = day;
                        }
                    }

                // ---- an intention taken up ----
                if (intentions && gods.Count(x => x.stage != GodArcStage.None) < GodIntentionsMath.MaxActive && day - lastFormedAt >= GodIntentionsMath.FormGapDays)
                    foreach (var g in gods.OrderBy(_ => rng.Next()))
                    {
                        if (g.stage != GodArcStage.None || day < g.restUntil) continue;
                        var causes = new List<(IntentCause, float)> { (IntentCause.Whim, GodIntentionsMath.WhimStrength) };
                        if (stirs.Contains(g.key)) causes.Add((IntentCause.Stir, 0.6f));
                        if (g.held)
                        {
                            causes.Add((IntentCause.Believers, 0.4f * GodWillMath.People(colony == Colony.Devout ? 3f : 1.5f)));
                            if (colony == Colony.Devout || g.key == "Hollin") causes.Add((IntentCause.Devotee, GodIntentionsMath.DevoteeStrength));
                            causes.Add((IntentCause.Prayers, GodIntentionsMath.Counted(colony == Colony.Devout ? 3 : 1, GodIntentionsMath.PrayerStrength)));
                            if (colony == Colony.Devout) causes.Add((IntentCause.Gifts, GodIntentionsMath.Counted(2, GodIntentionsMath.GiftStrength)));
                            if (offenceUntil.TryGetValue(g.key, out int o) && day <= o) causes.Add((IntentCause.Offence, GodIntentionsMath.OffenceStrength));
                            if (deedUntil.TryGetValue(g.key, out int d) && day <= d) causes.Add((IntentCause.Deed, GodIntentionsMath.DeedStrength));
                        }
                        void Add(IntentCause c, int until, float s)
                        {
                            float cares = GodIntentionsMath.Cares(c, g.d1, g.d2);
                            if (day <= until && cares > 0f) causes.Add((c, s * cares));
                        }
                        Add(IntentCause.Death, deathUntil, GodIntentionsMath.DeathStrength);
                        Add(IntentCause.Dying, dyingUntil, GodIntentionsMath.DyingStrength);
                        Add(IntentCause.Despair, despairUntil, GodIntentionsMath.DespairStrength);
                        Add(IntentCause.Hunger, hungerUntil, GodIntentionsMath.HungerStrength);
                        Add(IntentCause.Birth, birthUntil, GodIntentionsMath.BirthStrength);
                        Add(IntentCause.Newcomer, newcomerUntil, GodIntentionsMath.NewcomerStrength);
                        if (day <= hardUntil) causes.Add((IntentCause.HardSeason, 0.5f));
                        if (gods.Any(x => x != g && x.stage != GodArcStage.None && x.held != g.held && g.held)) causes.Add((IntentCause.RivalActing, GodIntentionsMath.RivalActingStrength * 0.5f));
                        var chain = GodIntentionsMath.Chain(g.lastIntent, g.lastEnd);
                        if (chain != null && day - g.lastEndAt <= GodIntentionsMath.ChainDays) causes.Add((chain.Value, GodIntentionsMath.ChainStrength));
                        // Its acts whose reason is on the land now (the game notes them as the happenings look: GodIntentions.Ready).
                        var ready = why.Where(kv => OwnHappeningsMath.GodOf(kv.Key) == g.key && GodIntentionsMath.Of(kv.Key).beat == GodBeat.Act)
                            .Select(kv => (GodIntentionsMath.Of(kv.Key).fits, GodIntentionsMath.ReadyStrength(kv.Value))).ToList();
                        // What it could act on today (GodIntentions.Ways in the game).
                        GodIntent ways = GodIntent.None;
                        foreach (var h in own)
                        {
                            if (OwnHappeningsMath.GodOf(h) != g.key) continue;
                            var (beat, fits) = GodIntentionsMath.Of(h);
                            if (beat != GodBeat.Act) continue;
                            var p = OwnHappeningsMath.PaceOf(h);
                            float since = last.TryGetValue(h, out int l) ? day - l : 99999f;
                            if (since < p.gap) continue;
                            if (why.ContainsKey(h) || p.mean <= 0f) ways |= fits;
                        }
                        if (g.comes && day >= GodsOnMapMath.EarliestDay && day - lastAny >= GodsOnMapMath.AnyGapDays
                            && (day - lastStranger >= GodsOnMapMath.StrangerGapDays || day - lastAnimal >= GodsOnMapMath.AnimalGapDays)) ways |= GodIntentionsMath.ComingFits;
                        if (g.held && GodsMath.Word(g.standing) >= FavourWord.Pleased && Gap("kind:" + g.key, (int)GodWorldMath.BlessingGap)) ways |= GodIntent.Reward;
                        if (Gap("quarrel", (int)GodWorldMath.QuarrelGap) || Gap("ask", (int)GodWorldMath.AskGap)) ways |= GodIntent.Oppose;
                        if (g.key == "Selene" && Gap("moon", GodsOnMapMath.ReturnGapDays)) ways |= GodIntent.Reward | GodIntent.Punish;
                        var scores = GodIntentionsMath.Scores(causes, g.key, g.nature, i => GodIntentionsMath.Can(g.key, i, g.comes) && GodIntentionsMath.Open(i, ways), ready);
                        var (intent, score) = GodIntentionsMath.Choose(scores, (float)rng.NextDouble());
                        if (intent == GodIntent.None) continue;
                        if (rng.NextDouble() >= GodIntentionsMath.FormChance(score, WillOf(g))) continue;
                        g.arcIntent = intent;
                        g.stage = GodArcStage.Signs;
                        g.stageAt = day;
                        g.signs = 0;
                        g.acted = false;
                        lastFormedAt = day;
                        res.arcs++;
                        res.intents[intent] = (res.intents.TryGetValue(intent, out int n) ? n : 0) + 1;
                        break;
                    }

                // ---- the gods' own happenings ----
                foreach (var h in own)
                {
                    var (beat, fits) = GodIntentionsMath.Of(h);
                    string key = OwnHappeningsMath.GodOf(h);
                    var g = key != null ? gods.First(x => x.key == key) : gods.Where(x => x.held).OrderBy(_ => rng.Next()).FirstOrDefault();
                    if (g == null) continue;
                    var p = OwnHappeningsMath.PaceOf(h);
                    float since = last.TryGetValue(h, out int l) ? day - l : 99999f;
                    float chance;
                    if (p.mean > 0f) chance = why.TryGetValue(h, out var t) ? OwnHappeningsMath.DayChance(h, since, t, 0f) : 0f;
                    else chance = rng.NextDouble() < Moment && since >= p.gap ? 0.35f : 0f;
                    if (chance <= 0f) continue;
                    if (rng.NextDouble() >= Math.Min(1f, chance * Scale(g, beat, fits))) continue;
                    last[h] = day;
                    Note(g, beat, fits, beat == GodBeat.Between ? "between" : beat == GodBeat.Act ? "land act" : "land sign", h.ToString());
                }

                // ---- the other sources, as gods_pace.py plays them ----
                bool Gap(string k, int gap) => !lastSrc.TryGetValue(k, out int at) || day - at >= gap;
                // A coming (the stranger, a sacred animal; a herald with its omens): the most willing god that could come.
                if (day >= GodsOnMapMath.EarliestDay && day - lastAny >= GodsOnMapMath.AnyGapDays)
                {
                    var can = gods.Where(x => x.comes).ToList();
                    var best = can.Select(x => (x, s: Scale(x, GodBeat.Herald, GodIntentionsMath.ComingFits))).OrderByDescending(t => t.s).First();
                    bool s = day - lastStranger >= GodsOnMapMath.StrangerGapDays, a = day - lastAnimal >= GodsOnMapMath.AnimalGapDays;
                    if ((s || a) && best.s > 0f && rng.NextDouble() < GodWillMath.Chance(GodsOnMapMath.DailyChance, best.s))
                    {
                        lastAny = day;
                        if (s && (!a || rng.NextDouble() < 0.5)) lastStranger = day;
                        else lastAnimal = day;
                        Note(best.x, GodBeat.Herald, GodIntentionsMath.ComingFits, "coming", "coming");
                    }
                }
                // A god answering in the weather after a favour moved (a sign), the god whose favour moved: one of the held.
                if (rng.NextDouble() < FavourAct)
                {
                    var g = gods.Where(x => x.held || colony == Colony.Indifferent).OrderBy(_ => rng.Next()).FirstOrDefault();
                    if (g != null && Gap("weather", (int)GodsOnMapMath.WeatherGap(true))
                        && rng.NextDouble() < Math.Min(1f, GodsOnMapMath.VoiceChance(0.5f, 5f, true) * GodPaceMath.Ramp(day - (lastSrc.TryGetValue("weather", out int lw) ? lw : -9999), GodsOnMapMath.WeatherGap(true), GodsOnMapMath.WeatherRampDays) * Scale(g, GodBeat.Sign, GodIntent.Reward | GodIntent.Punish | GodIntent.Known)))
                    {
                        lastSrc["weather"] = day;
                        Note(g, GodBeat.Sign, GodIntent.Reward | GodIntent.Punish | GodIntent.Known, "weather", "weather");
                    }
                }
                // The moon returning a deed (an act of Selene's) around the full moon.
                {
                    var g = gods.First(x => x.key == "Selene");
                    int face = day % 15;
                    float night = face <= 1 ? 0.2f : face <= 3 || face >= 13 ? 0.05f : 0f;
                    double r = rng.NextDouble();
                    float w = r < 0.06 ? GodPaceMath.StrongFactor : r < 0.26 ? 1f : 0f;
                    if (night > 0f && w > 0f && rng.NextDouble() < Math.Min(1f, night * w * GodPaceMath.Ramp(day - (lastSrc.TryGetValue("moon", out int lm) ? lm : -9999), GodsOnMapMath.ReturnGapDays, GodsOnMapMath.ReturnRampDays) * Scale(g, GodBeat.Act, GodIntent.Reward | GodIntent.Punish)))
                    {
                        lastSrc["moon"] = day;
                        Note(g, GodBeat.Act, GodIntent.Reward | GodIntent.Punish, "moon", "moon");
                    }
                }
                // The rock rumbling over deep mining (a sign of the god under the mountain's).
                {
                    var g = gods.First(x => x.key == "Smoulder");
                    int ld = lastSrc.TryGetValue("deep", out int x) ? x : -9999;
                    if (day - ld >= GodsOnMapMath.DeepGapDays)
                        for (int hr = 0; hr < DeepHours; hr++)
                            if (rng.NextDouble() < Math.Min(1f, GodsOnMapMath.DeepNow(day - ld) * Scale(g, GodBeat.Sign, GodIntent.Warn | GodIntent.Known)))
                            {
                                lastSrc["deep"] = day;
                                Note(g, GodBeat.Sign, GodIntent.Warn | GodIntent.Known, "deep", "deep");
                                break;
                            }
                }
                // A god's share of the priest's dreams (a sign): the priest's god.
                {
                    var g = gods.Where(x => x.held).OrderBy(_ => rng.Next()).FirstOrDefault() ?? gods[rng.Next(gods.Count)];
                    if (Gap("dream", (int)WorshipMath.GodDreamGapDays) && rng.NextDouble() < DreamNight && rng.NextDouble() < Math.Min(1f, 0.31f * Scale(g, GodBeat.Sign, GodIntent.Any)))
                    {
                        lastSrc["dream"] = day;
                        Note(g, GodBeat.Sign, GodIntent.Any, "dream", "dream");
                    }
                }
                // The keeper of the dead keeping a new grave (a sign of a claim), after a death.
                if (day == deathUntil - 3)
                {
                    var g = gods.First(x => x.key == "Mog");
                    if (rng.NextDouble() < Math.Min(1f, 0.45f * Scale(g, GodBeat.Sign, GodIntent.Claim))) Note(g, GodBeat.Sign, GodIntent.Claim, "grave", "grave");
                }
                // The god of silver answering a debt paid or let lapse (an act).
                if (rng.NextDouble() < DebtsAYear / Year)
                {
                    var g = gods.First(x => x.key == "Ducat");
                    if (rng.NextDouble() < Math.Min(1f, GodsAmongMath.PaidChance * Scale(g, GodBeat.Act, GodIntent.Reward | GodIntent.Punish))) Note(g, GodBeat.Act, GodIntent.Reward | GodIntent.Punish, "debts", "debts");
                }
                // A quarrel between two gods, and one hunted for their quarrel at the gate (acts, to oppose a rival).
                foreach (var (k, mean, gap) in new[] { ("quarrel", GodWorldMath.QuarrelDays, GodWorldMath.QuarrelGap), ("ask", GodWorldMath.AskDays, GodWorldMath.AskGap) })
                {
                    if (!Gap(k, (int)gap)) continue;
                    var best = gods.Select(x => (x, s: Scale(x, GodBeat.Act, GodIntent.Oppose))).OrderByDescending(t => t.s).First();
                    if (best.s > 0f && rng.NextDouble() < GodWorldMath.DayChance(mean, best.s))
                    {
                        lastSrc[k] = day;
                        Note(best.x, GodBeat.Act, GodIntent.Oppose, k, k);
                    }
                }
                // A pleased god's kindness, a favoured god's lasting gift (acts, to reward).
                foreach (var g in gods.Where(x => x.held))
                {
                    var word = GodsMath.Word(g.standing);
                    string kk = "kind:" + g.key, kg = "gift:" + g.key;
                    float bd = GodWorldMath.BlessingDays(word);
                    if (bd > 0f && Gap(kk, (int)GodWorldMath.BlessingGap) && rng.NextDouble() < GodWorldMath.DayChance(bd, Scale(g, GodBeat.Act, GodIntent.Reward)))
                    {
                        lastSrc[kk] = day;
                        Note(g, GodBeat.Act, GodIntent.Reward, "kindness", "kindness");
                    }
                    if (word >= FavourWord.Favoured && Gap(kg, (int)GodWorldMath.GiftGap) && rng.NextDouble() < GodWorldMath.DayChance(GodWorldMath.GiftDays, Scale(g, GodBeat.Act, GodIntent.Reward)))
                    {
                        lastSrc[kg] = day;
                        Note(g, GodBeat.Act, GodIntent.Reward, "gift", "gift");
                    }
                }
            }
        }
        return res;
    }

    /// <summary>The table for the notes: per kind, before and after, for each colony.</summary>
    public static string Table(int runs = 40, int years = 10)
    {
        var lines = new List<string> { "| Kind | " + string.Join(" | ", Enum.GetValues(typeof(Colony)).Cast<Colony>().SelectMany(c => new[] { c + " before", c + " after" })) + " |" };
        lines.Add("|---|" + string.Concat(Enumerable.Repeat("---|", 6)));
        var results = new Dictionary<(Colony, bool), Result>();
        foreach (Colony c in Enum.GetValues(typeof(Colony)))
        {
            results[(c, false)] = Run(c, false, runs, years);
            results[(c, true)] = Run(c, true, runs, years);
        }
        string Row(string name, Func<Result, double> f) => "| " + name + " | " + string.Join(" | ", results.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2).Select(k => f(k.Value).ToString("0.0"))) + " |";
        foreach (var kind in new[] { "land act", "coming", "moon", "debts", "quarrel", "ask", "kindness", "gift", "land sign", "weather", "deep", "dream", "grave", "between" })
            lines.Add(Row(kind, r => r.PerYear(h => h.kind == kind)));
        lines.Add(Row("**real acts**", r => r.Acts));
        lines.Add(Row("**signs**", r => r.Signs));
        lines.Add(Row("**between the colony's people**", r => r.Between));
        lines.Add(Row("**all**", r => r.Total));
        lines.Add(Row("intentions taken up", r => r.arcs / (double)r.years));
        lines.Add(Row("needing an act", r => r.arcsNeedingAct / (double)r.years));
        lines.Add(Row("of them finding it", r => r.arcsNeedingActActed / (double)r.years));
        lines.Add(Row("days with two or more", r => DaysWithTwo(r)));
        lines.Add(Row("acts within 6 days of another god's act (%)", r => 100.0 * CloseActs(r)));
        lines.Add(Row("the same happening again within 10 days (a year)", r => Repeats(r) / (double)r.years));
        lines.Add(Row("acts of a god nobody here holds (%)", r => 100.0 * r.all.Count(h => (h.beat == GodBeat.Act || h.beat == GodBeat.Herald) && !new[] { "Hollin", "Morel", "Helios", "Selene", "Smoulder" }.Contains(h.god)) / Math.Max(1, r.all.Count(h => h.beat == GodBeat.Act || h.beat == GodBeat.Herald))));
        return string.Join("\n", lines);
    }

    public static double DaysWithTwo(Result r) => r.all.GroupBy(h => (h.run, h.day)).Count(g => g.Count() >= 2) / (double)r.years;

    /// <summary>The share of acts that came within the quiet stretch of another god's act (runs are apart: a day count goes up within a run only).</summary>
    public static double CloseActs(Result r)
    {
        var acts = r.all.Where(h => h.beat == GodBeat.Act || h.beat == GodBeat.Herald).ToList();
        int close = 0;
        for (int i = 1; i < acts.Count; i++)
        {
            var a = acts[i - 1];
            var b = acts[i];
            if (b.run == a.run && b.day - a.day < GodIntentionsMath.QuietDays && a.god != b.god) close++;
        }
        return acts.Count == 0 ? 0 : close / (double)acts.Count;
    }

    public static int Repeats(Result r)
    {
        int n = 0;
        var lastOf = new Dictionary<string, int>();
        foreach (var h in r.all)
        {
            string k = h.run + ":" + h.what;
            if (lastOf.TryGetValue(k, out int d) && h.day - d < 10) n++;
            lastOf[k] = h.day;
        }
        return n;
    }
}

/// <summary>
/// The gods' intentions (the player, 6 December 2026; Gods/GodIntentionsMath.cs, Gods/GodIntentions.cs, docs/gods-intentions.md):
/// one intention a god at a time, chosen by its character from what happened on the map; pursued through an arc of the
/// happenings already there (a sign, the act, what follows); few gods at work at once, a quiet stretch after a great act,
/// a rest after; the yearly rate held within the numbers chosen; what the colonists make of it their own guess, never told
/// as fact; every happening placed in an arc; the seams wired.
/// </summary>
public static class GodIntentionsTests
{
    public static int Run(Action<bool, string> check) => Run(check, Environment.GetEnvironmentVariable("RIMFOLK_GODS_INTENT_PRINT") == "1");

    /// <summary><paramref name="print"/>: the yearly table on the console (RIMFOLK_GODS_INTENT_PRINT=1).</summary>
    public static int Run(Action<bool, string> check, bool print)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the gods' intentions: " + what);
        }

        // ================= Every happening has its place in an arc =================
        var unlisted = OwnHappeningsMath.All.Where(h => !GodIntentionsMath.Listed(h)).ToList();
        C(unlisted.Count == 0, "every one of the gods' own happenings is a sign, an act, a moment between people or a step that follows another" + (unlisted.Count > 0 ? " (not: " + string.Join(", ", unlisted) + ")" : ""));
        C(OwnHappeningsMath.All.All(h => GodIntentionsMath.Of(h).fits != GodIntent.None && (GodIntentionsMath.Of(h).fits & GodIntent.Alone) == 0 || h == OwnHappening.HushNoise),
            "each serves at least one intention, and only the call for quiet serves a god that wants to be left alone");
        foreach (var key in OwnHappeningsMath.Gods)
        {
            var acts = OwnHappeningsMath.Of(key).Where(h => GodIntentionsMath.Of(h).beat == GodBeat.Act).ToList();
            var signs = OwnHappeningsMath.Of(key).Where(h => GodIntentionsMath.Of(h).beat == GodBeat.Sign || GodIntentionsMath.Of(h).beat == GodBeat.Between).ToList();
            C((acts.Count >= 1 || GodIntentionsSim.CanCome(key) || key == "Selene") && signs.Count >= 1, key + " has an act of its own (its coming, or the moon's return for Selene) and signs to lead up to it");
        }

        // ================= The gate =================
        float will = 0.69f;
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.None, GodIntent.None, false, false, false, will) == 0f,
            "a real act never comes from a god with no intention toward the colony");
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.Signs, GodIntent.Reward, true, false, false, will) == 0f
          && GodIntentionsMath.Scale(GodBeat.Herald, GodArcStage.Signs, GodIntent.Reward, true, false, false, will) > 0f,
            "the act waits for its signs, unless it brings its own omens (a coming, an anger forewarned)");
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.Act, GodIntent.Reward, true, false, false, will) > will
          && GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.Act, GodIntent.Reward, false, false, false, will) == 0f,
            "in its act an act that serves the intention is likelier than before, and one that doesn't never comes");
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.Act, GodIntent.Reward, true, false, true, will) == 0f,
            "no god acts in the quiet stretch after another god's act");
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.After, GodIntent.Reward, true, false, false, will) == 0f, "one act an intention");
        C(GodIntentionsMath.Scale(GodBeat.Sign, GodArcStage.Signs, GodIntent.Warn, true, false, false, will) > GodIntentionsMath.Scale(GodBeat.Sign, GodArcStage.None, GodIntent.None, false, false, false, will) * 5f,
            "signs come mostly in an arc, many times likelier there than at random");
        C(GodIntentionsMath.Scale(GodBeat.Sign, GodArcStage.None, GodIntent.None, false, false, false, will) > 0f
          && GodIntentionsMath.Scale(GodBeat.Sign, GodArcStage.None, GodIntent.None, false, true, false, will) < GodIntentionsMath.Scale(GodBeat.Sign, GodArcStage.None, GodIntent.None, false, false, false, will),
            "the land's small signs still come now and then with no intention (never nothing), fewer while a god rests after its act");
        C(GodIntentionsMath.Scale(GodBeat.Between, GodArcStage.Act, GodIntent.Test, true, false, false, will) > GodIntentionsMath.Scale(GodBeat.Between, GodArcStage.None, GodIntent.None, false, false, false, will)
          && GodIntentionsMath.Scale(GodBeat.Between, GodArcStage.None, GodIntent.None, false, false, false, will) > 0f,
            "a moment between the colony's people with a god's colour comes more where its god is at work, and still now and then from their own belief");
        C(GodIntentionsMath.Scale(GodBeat.Follow, GodArcStage.None, GodIntent.None, false, true, true, will) == will, "a step that follows another doing keeps its pace (what it follows was paced)");
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.Act, GodIntent.Alone, true, false, false, will) == 0f
          && GodIntentionsMath.Scale(GodBeat.Sign, GodArcStage.Signs, GodIntent.Alone, true, false, false, will) < will * 0.2f,
            "a god that wants to be left alone falls quiet");
        C(GodIntentionsMath.Scale(GodBeat.Act, GodArcStage.Act, GodIntent.Test, true, false, false, 0.19f) >= GodIntentionsMath.ArcWill * GodIntentionsMath.ActBoost - 0.001f,
            "a god that has taken up an intention acts on it with at least a held god's will (it has decided)");
        C(GodIntentionsMath.HeldBack(true, GodIntent.None) && GodIntentionsMath.HeldBack(false, GodIntent.Alone) && !GodIntentionsMath.HeldBack(false, GodIntent.None)
          && !GodIntentionsMath.HeldBack(false, GodIntent.Punish) && (GodIntentionsMath.WalkAngerFits & GodIntent.Punish) != 0 && (GodIntentionsMath.WalkAngerFits & GodIntent.Reward) == 0,
            "a shown god's own act no chance paces (the walking god's anger) waits out another god's quiet and a wish to be left alone, and serves only to punish");

        // ================= The arc =================
        GodArcStage s = GodIntentionsMath.Step(GodIntent.Reward, GodArcStage.Signs, 0.5f, 1, false, out var e);
        C(s == GodArcStage.Signs && e == GodArcEnd.None, "a day after its first sign at the soonest, the act");
        C(GodIntentionsMath.Step(GodIntent.Reward, GodArcStage.Signs, 1f, 1, false, out _) == GodArcStage.Act
          && GodIntentionsMath.Step(GodIntent.Reward, GodArcStage.Signs, GodIntentionsMath.SignDaysMax, 0, false, out _) == GodArcStage.Act,
            "after a sign, or after the signs' days with none, the act may come");
        C(GodIntentionsMath.Step(GodIntent.Warn, GodArcStage.Signs, 0.5f, GodIntentionsMath.SignsEnough, false, out _) == GodArcStage.After,
            "a warning is done by its signs");
        GodIntentionsMath.Step(GodIntent.Punish, GodArcStage.Act, GodIntentionsMath.ActDays, 1, false, out e);
        C(e == GodArcEnd.Faded, "an act that never finds its moment fades");
        GodIntentionsMath.Step(GodIntent.Punish, GodArcStage.After, GodIntentionsMath.AfterDays, 1, true, out e);
        C(e == GodArcEnd.Passed && GodIntentionsMath.Outcome(e, 5f) == GodArcEnd.Answered && GodIntentionsMath.Outcome(e, -5f) == GodArcEnd.Spurned && GodIntentionsMath.Outcome(GodArcEnd.Faded, 9f) == GodArcEnd.Faded,
            "what follows the act runs a few days, then the arc ends answered, spurned or neither by how the colony's standing moved");
        C(GodIntentionsMath.Step(GodIntent.Alone, GodArcStage.Signs, GodIntentionsMath.AloneDays, 0, false, out e) == GodArcStage.None && e == GodArcEnd.Passed, "a god left alone comes back after a while");
        C(GodIntentionsMath.RestDays(GodNature.Patient) > GodIntentionsMath.RestDays(GodNature.Playful) && GodIntentionsMath.RestAfter(GodNature.Cold, false) < GodIntentionsMath.RestAfter(GodNature.Cold, true),
            "a god rests after its act, the patient longer than the playful, and only a short while after an intention that faded");
        C(GodIntentionsMath.Chain(GodIntent.Test, GodArcEnd.Answered) == IntentCause.Answered && GodIntentionsMath.Chain(GodIntent.Test, GodArcEnd.Spurned) == IntentCause.Spurned
          && GodIntentionsMath.Chain(GodIntent.Reward, GodArcEnd.Answered) == null,
            "the next intention remembers the last: a test passed calls for a reward, one failed for a punishment");

        // ================= Choosing =================
        var deathScores = GodIntentionsMath.Scores(new[] { (IntentCause.Death, 0.8f) }, "Mog", GodNature.Proud);
        C(GodIntentionsMath.Choose(deathScores, 0.1f).intent == GodIntent.Claim || GodIntentionsMath.Choose(deathScores, 0.99f).intent == GodIntent.Claim,
            "a death calls the keeper of the dead to claim");
        C(GodIntentionsMath.Cares(IntentCause.Death, GodDomain.Dead, GodDomain.None) == 1f && GodIntentionsMath.Cares(IntentCause.Death, GodDomain.Machine, GodDomain.Craft) == 0f
          && GodIntentionsMath.Cares(IntentCause.Death, GodDomain.Night, GodDomain.Dead) == GodIntentionsMath.SecondShare,
            "a cause calls the gods whose domain it is, a god whose second domain it is less, the others not at all");
        var helios = GodIntentionsMath.Scores(new[] { (IntentCause.Offence, 1f), (IntentCause.Deed, 1f) }, "Helios", GodNature.Patient);
        var murmur = GodIntentionsMath.Scores(new[] { (IntentCause.Offence, 1f), (IntentCause.Deed, 1f) }, "Murmur", GodNature.Wrathful);
        C(helios[GodIntent.Reward] > helios[GodIntent.Punish] * 3f && murmur[GodIntent.Punish] > helios[GodIntent.Punish] * 3f,
            "by character: the sun gives without looking and hardly punishes, the toad of the wells punishes hard");
        C(GodIntentionsMath.Lean("NewGod", GodNature.Wrathful, GodIntent.Punish) > GodIntentionsMath.Lean("NewGod", GodNature.Wrathful, GodIntent.Reward),
            "a god not in the table leans by its nature");
        C(GodIntentionsMath.Scores(new[] { (IntentCause.Death, 1f) }, "Mog", GodNature.Proud, i => i != GodIntent.Claim).ContainsKey(GodIntent.Claim) == false,
            "an intention a god has no way to pursue is never taken up");
        C(!GodIntentionsMath.Can("Pip", GodIntent.Claim, false) && GodIntentionsMath.Can("Mog", GodIntent.Claim, false) && GodIntentionsMath.Can("Pip", GodIntent.Reward, false)
          && GodIntentionsMath.Can("Ennu", GodIntent.Test, true), "a god pursues only what it has a way to: its own acts, the world's kindness and anger, its coming");
        C(GodIntentionsMath.FormChance(0.5f, GodWillMath.Base) * 4f < GodIntentionsMath.FormChance(0.5f, 1f) && GodIntentionsMath.FormChance(0.5f, 1f, 2f) > GodIntentionsMath.FormChance(0.5f, 1f),
            "a devout colony draws more attention than one that minds no god, and the way to play still leans it");
        C(GodIntentionsMath.FormChance(0f, 1f) == 0f && GodIntentionsMath.FormChance(1f, 9f, 9f, 9f) <= 1f, "nothing calls, nothing is taken up; never past certain");
        // The times (0.442.0) lean on the gods only through this seam.
        C(GodIntentionsMath.TimeLean(TimesMath.Signs, "heart", 1) > GodIntentionsMath.TimeLean(TimesMath.Signs, "early", 1)
          && GodIntentionsMath.TimeLean(TimesMath.Signs, "early", 1) > GodIntentionsMath.TimeLean(TimesMath.Signs, "after", 1)
          && GodIntentionsMath.TimeLean(TimesMath.Signs, "after", 1) > 1f, "a time of signs draws the gods, most at its height");
        C(GodIntentionsMath.TimeLean(TimesMath.Sickness, "heart", 1) > 1f && GodIntentionsMath.TimeLean(TimesMath.Quiet, "heart", 1) < 1f
          && GodIntentionsMath.TimeLean(TimesMath.Plenty, "heart", 3) == 1f, "a hard time draws them a little, a quiet one lets them be, the rest not at all");
        C(GodIntentionsMath.TimeLean(TimesMath.Signs, "heart", 0) == 1f && GodIntentionsMath.TimeLean(null, null, 3) == 1f
          && GodIntentionsMath.TimeLean(TimesMath.Signs, "heart", 3) > GodIntentionsMath.TimeLean(TimesMath.Signs, "heart", 1)
          && GodIntentionsMath.TimeLean(TimesMath.Quiet, "heart", 3) >= 0.5f, "off leans nothing; stronger with the setting; never below half");

        // ================= What the colonists make of it =================
        int right = 0, rightDevout = 0;
        var rng = new Random(3);
        for (int i = 0; i < 4000; i++)
        {
            if (GodIntentionsMath.Guess(GodIntent.Warn, 0f, (float)rng.NextDouble(), (float)rng.NextDouble()) == GodIntent.Warn) right++;
            if (GodIntentionsMath.Guess(GodIntent.Warn, 1f, (float)rng.NextDouble(), (float)rng.NextDouble()) == GodIntent.Warn) rightDevout++;
        }
        C(right > 2000 && right < 2600 && rightDevout > right && rightDevout < 3600,
            "what someone makes of a god's signs is right more often than not, never always; one who believes readily more often");
        C(GodIntentionsMath.Intents.Where(i => i != GodIntent.Alone).All(i => GodIntentionsMath.Mistaken(i).All(m => m != i)), "a wrong guess is another intention");

        // ================= The yearly rate (a colony-year of 60 days at one home) =================
        var typical = GodIntentionsSim.Run(GodIntentionsSim.Colony.Typical, true);
        var typicalBefore = GodIntentionsSim.Run(GodIntentionsSim.Colony.Typical, false);
        var indifferent = GodIntentionsSim.Run(GodIntentionsSim.Colony.Indifferent, true);
        var devout = GodIntentionsSim.Run(GodIntentionsSim.Colony.Devout, true);
        if (print) Console.WriteLine(GodIntentionsSim.Table());
        C(typical.Acts >= TypicalActs.lo && typical.Acts <= TypicalActs.hi, $"a typical colony meets a god's real act {TypicalActs.lo} to {TypicalActs.hi} times a year ({typical.Acts:0.0})");
        C(typical.Signs >= TypicalSigns.lo && typical.Signs <= TypicalSigns.hi, $"and {TypicalSigns.lo} to {TypicalSigns.hi} small signs ({typical.Signs:0.0})");
        C(typical.Between >= TypicalBetween.lo && typical.Between <= TypicalBetween.hi, $"and {TypicalBetween.lo} to {TypicalBetween.hi} moments between its people with a god's colour ({typical.Between:0.0})");
        C(typical.Total <= TypicalAll && typical.Total < typicalBefore.Total * 0.5, $"all the gods' happenings together {TypicalAll} at most, under half of before ({typical.Total:0.0} against {typicalBefore.Total:0.0})");
        C(indifferent.Acts <= IndifferentActs && indifferent.Acts < typical.Acts && devout.Acts > typical.Acts && devout.Acts <= DevoutActs,
            $"a colony that minds no god meets {IndifferentActs} acts a year at most ({indifferent.Acts:0.0}), a devout one more than a typical one and {DevoutActs} at most ({devout.Acts:0.0})");
        C(GodIntentionsSim.CloseActs(typical) < 0.02 && GodIntentionsSim.CloseActs(devout) < 0.02,
            "no god acts in the quiet stretch after another's act (the comings' omens and follow-on steps aside)");
        C(GodIntentionsSim.CloseActs(typicalBefore) > GodIntentionsSim.CloseActs(typical), "acts come further apart than before");
        C(typical.arcs / (double)typical.years >= TypicalArcs.lo && typical.arcs / (double)typical.years <= TypicalArcs.hi,
            $"a typical colony draws {TypicalArcs.lo} to {TypicalArcs.hi} gods' intentions a year ({typical.arcs / (double)typical.years:0.0})");
        C(typical.arcsNeedingActActed >= typical.arcsNeedingAct * MostFindAct, $"most intentions that need an act find it ({typical.arcsNeedingActActed} of {typical.arcsNeedingAct})");
        C(GodIntentionsSim.Repeats(typical) < GodIntentionsSim.Repeats(typicalBefore) / 2, "the same happening comes again soon far less often than before");

        // ================= The seams in the game =================
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string path) => File.Exists(path) ? File.ReadAllText(path) : "";
        string Code(string rel) => Read(Path.Combine(src, rel));
        var gi = Code("Gods/GodIntentions.cs");
        C(gi.Contains("public static float TimeLean(Map map)"), "the times can lean how often the gods take something up (one seam, nothing yet)");
        C(gi.Contains("GodIntentionPlaces."), "the gods' places are read through one adapter");
        C(Regex.IsMatch(gi, @"public static void Happened\(God g, Map map, GodBeat beat, GodIntent fits\)[\s\S]*?if \(arc != null && map != null && arc\.home != Gods\.HomeKey\(map\)\) arc = null;"),
            "a god's doing at another home leaves its arc here as it is, as the gate reads it");
        C(Regex.IsMatch(gi, @"private static void Close\([\s\S]*?if \(arc\.target != null && \(arc\.target\.Dead \|\| arc\.target\.Discarded\)\) arc\.target = null;")
          && gi.Contains("Add(chain.Value, GodIntentionsMath.ChainStrength, last.target)"),
            "the one an ended intention was meant for stays on it while they live, so the next it calls is for them too");
        C(!Regex.IsMatch(gi, @"Messages\.Message|Tell\.(Minor|Major|Letter)|Find\.LetterStack"), "the gods are unseen: an intention is never told; only what colonists say and write");
        C(gi.Contains("Speech.Say(") && gi.Contains("GodLore.Believes("), "what colonists make of it is said aloud and written in the book as theirs");
        var dbg = Code("Gods/GodIntentionsDebug.cs");
        C(dbg.Contains("Log.Message") && !dbg.Contains("Messages.Message") && !dbg.Contains("Speech."), "the dev action writes each god's intention to the log only");
        C(Code("Gods/GodBook.cs").Contains("GodIntentions.Daily(now)"), "the gods' intentions step in the gods' day");
        C(Code("Gods/GodWill.cs").Contains("GodIntentions.Scale(") && Code("Gods/OnMap/OwnHappenings.cs").Contains("GodWill.Of(g, map, h)")
          && Code("Gods/OnMap/OwnHappenings.cs").Contains("GodIntentions.Happened(") && Code("Gods/OnMap/OwnHappenings.cs").Contains("GodIntentions.Ready("),
            "the gods' own happenings are scaled by their god's intention and tell it when they come");
        C(Code("Gods/OnMap/Between/Between.cs").Contains("GodWill.Chance(g, map, ") && Code("Gods/OnMap/Between/Between.cs").Contains("GodIntentions.Happened("),
            "so are those between the colony's people");
        C(Code("Gods/OnMap/GodsOnMapBook.cs").Contains("GodBeat.Herald") && Code("Gods/OnMap/GodsOnMapBook.cs").Contains("GodIntentions.Happened("),
            "a god comes (the stranger, a sacred animal, a rising) when its intention calls for it, and its coming is its act");
        var health = Code("Gods/World/GodHealth.cs");
        C(health.Contains("GodBeat.Act, GodIntent.Punish") && health.Contains("GodBeat.Act, GodIntent.Reward") && health.Contains("GodIntentions.Happened("),
            "a god's anger comes only to punish and its kindness only to reward");
        var keyed = Read(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_GodIntentions.xml"));
        var said = Regex.Matches(keyed, @"<(CC_GodIntent_Say_\w+)>([^<]*)</").Cast<System.Text.RegularExpressions.Match>().ToList();
        C(said.Count >= 16, "the colonists' words for what they make of a god's signs");
        foreach (var m in said)
        {
            string body = Regex.Replace(m.Groups[2].Value, @"\{\w+\}", "Hollin");
            C(body.Length <= 90 && Regex.Matches(body, @"[.!?](\s|$)").Count == 1 && !body.StartsWith("\""), m.Groups[1].Value + " is one short sentence");
        }
        C(!Regex.IsMatch(keyed, @"favou?r|\d+%|\bwill\b \d"), "nothing in their words is favour or a number");
        return n;
    }

    /// <summary>The yearly numbers chosen (docs/gods-intentions.md), per home and 60-day year at default settings.</summary>
    public static readonly (double lo, double hi) TypicalActs = (3.0, 6.0), TypicalSigns = (5.0, 12.0), TypicalBetween = (6.0, 13.0), TypicalArcs = (6.0, 12.0);

    public const double TypicalAll = 28.0, IndifferentActs = 3.0, DevoutActs = 8.0, MostFindAct = 0.6;
}
