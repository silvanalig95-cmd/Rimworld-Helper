using ColonyCouncil;

/// <summary>
/// Rimfolk's clock (Sched) and its caps (Caps): every hourly pass has a tick of the hour to itself, well apart from the
/// others and from the short 250-tick passes; the council's hour keeps its old order; the heart's slices come round once
/// an hour each; and the caps keep the newest and the most meaningful entries.
/// </summary>
public static class LeanTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "lean: " + what);
        }

        // ---------------- The hour's layout ----------------

        var hourly = Sched.HourlyOffsets;
        C(hourly.Distinct().Count() == hourly.Length, "every hourly pass has a tick of the hour of its own");
        foreach (int o in hourly) C(o >= 0 && o < Sched.HourTicks, $"hourly offset {o} is inside the hour");
        int minGap = int.MaxValue;
        for (int i = 0; i < hourly.Length; i++)
        for (int j = 0; j < hourly.Length; j++)
        {
            if (i == j) continue;
            int d = Sched.Mod(hourly[j] - hourly[i], Sched.HourTicks);
            minGap = Math.Min(minGap, Math.Min(d, Sched.HourTicks - d));
        }
        C(minGap >= 90, $"hourly passes are at least 90 ticks apart (closest: {minGap})");
        foreach (int o in hourly)
        {
            if (Sched.HourlyInsideRare.Contains(o)) continue;
            C(!Sched.RareOffsets.Contains(o % Sched.RareTicks), $"hourly offset {o} misses every 250-tick pass");
        }
        C(Sched.RareOffsets.Distinct().Count() == Sched.RareOffsets.Length, "every 250-tick pass has a tick of its own");
        C(!Sched.RareOffsets.Contains(Sched.RareRearrange), "the room moves' pass has a tick of its own");
        var waiting = new[] { Sched.RareNews, Sched.RarePlayOut, Sched.RareWeekMemory, Sched.RareCouriers, Sched.RareVisitors, Sched.RareTimed, Sched.RareRearrange, Sched.RareNeighbours, Sched.RareTriage, Sched.RareHauling, Sched.RareGuestHelp };
        C(!Sched.RareOffsets.Contains(Sched.RareJourneys) && !waiting.Contains(Sched.RareJourneys), "the journeys' pass has a tick of its own");
        C(!Sched.RareOffsets.Contains(Sched.RareOutsiderTalk) && !waiting.Contains(Sched.RareOutsiderTalk) && Sched.RareOutsiderTalk != Sched.RareOutsiders
          && Sched.RareOutsiderTalk != Sched.RareJourneys, "the outsiders' talking pass has a tick of its own");
        var othersRare = Sched.RareOffsets.Concat(new[] { Sched.RareNews, Sched.RarePlayOut, Sched.RareWeekMemory, Sched.RareCouriers, Sched.RareVisitors, Sched.RareTimed,
            Sched.RareRearrange, Sched.RareNeighbours, Sched.RareOutsiders, Sched.RareJourneys, Sched.RareOutsiderTalk, Sched.RareHauling, Sched.RareGuestHelp }).Concat(Sched.HourlyOnCycle).ToList();
        C(!othersRare.Contains(Sched.RareTriage) && hourly.All(h => h % Sched.RareTicks != Sched.RareTriage) && Sched.RareTriage < Sched.RareTicks,
            "medical triage's pass has a tick of the cycle of its own");
        C(othersRare.Count(o => o == Sched.RareHauling) == 1 && Sched.RareHauling != Sched.RareTriage
          && hourly.All(h => h % Sched.RareTicks != Sched.RareHauling) && Sched.RareHauling < Sched.RareTicks, "carrying and hauling's pass has a tick of the cycle of its own");
        C(othersRare.Count(o => o == Sched.RareGuestHelp) == 1 && Sched.RareGuestHelp != Sched.RareTriage
          && hourly.All(h => h % Sched.RareTicks != Sched.RareGuestHelp) && Sched.RareGuestHelp < Sched.RareTicks, "guests helping out's pass has a tick of the cycle of its own");
        foreach (int o in Sched.RareOffsets) C(o >= 0 && o < Sched.RareTicks, $"250-tick offset {o} is inside the cycle");

        // Every slot read from Sched itself, not from the lists above (which a new slot can miss, as the god's presence's
        // did): each 250-tick slot inside the cycle, on a tick of its own but for the one share Sched documents (the welcome
        // letter and the answers playing out, both a check that does nothing most of the time; DESIGN.md's tick 113), and
        // off every hourly pass's tick of the cycle but the hourly passes that ride inside their own system's slot.
        var constants = typeof(Sched).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(int)).ToDictionary(f => f.Name, f => (int)f.GetRawConstantValue()!);
        var rareSlots = constants.Where(kv => kv.Key.StartsWith("Rare") && kv.Key != nameof(Sched.RareTicks)).ToList();
        C(rareSlots.Count >= Sched.RareOffsets.Length + 15, $"every 250-tick slot read from Sched ({rareSlots.Count})");
        var mayShare = new HashSet<string> { nameof(Sched.RareWelcome), nameof(Sched.RarePlayOut) };
        foreach (var g in rareSlots.GroupBy(kv => kv.Value).Where(g => g.Count() > 1))
            C(g.All(kv => mayShare.Contains(kv.Key)), $"the 250-tick slots {string.Join(", ", g.Select(kv => kv.Key))} share tick {g.Key} only as Sched documents");
        foreach (var (name, o) in rareSlots.Select(kv => (kv.Key, kv.Value)))
        {
            C(o >= 0 && o < Sched.RareTicks, $"Sched.{name} ({o}) is inside the cycle");
            C(hourly.All(h => h % Sched.RareTicks != o || Sched.HourlyInsideRare.Contains(h)), $"Sched.{name} ({o}) misses every hourly pass's tick of the cycle");
            C(!Sched.HourlyOnCycle.Contains(o), $"Sched.{name} ({o}) misses the hourly passes on the hour's first stretch");
        }
        foreach (int h in Sched.HourlyInsideRare)
            C(rareSlots.Count(kv => kv.Value == h % Sched.RareTicks) == 1, $"the hourly pass at {h} rides inside one 250-tick slot only");
        // Every other slot is an hourly one, listed with the hour's passes; the rhythms and the daily ticks apart.
        var rhythms = new HashSet<string> { nameof(Sched.HourTicks), nameof(Sched.DayTicks), nameof(Sched.RareTicks), nameof(Sched.Slices), nameof(Sched.PeopleLogPeriod), nameof(Sched.PeopleLog) };
        foreach (var kv in constants.Where(kv => !kv.Key.StartsWith("Rare") && !kv.Key.StartsWith("Daily") && !rhythms.Contains(kv.Key)))
            C(hourly.Contains(kv.Value) || Sched.HourlyOnCycle.Contains(kv.Value), $"Sched.{kv.Key} is listed with the hourly passes");
        // The people log every 1000 ticks lands on five different ticks of the hour over five hours.
        for (int h = 0; h < 5; h++)
        for (int tick = h * Sched.HourTicks; tick < (h + 1) * Sched.HourTicks; tick++)
            if (Sched.Every(tick, Sched.PeopleLogPeriod, Sched.PeopleLog))
                C(!hourly.Contains(tick % Sched.HourTicks), $"the people log at tick {tick % Sched.HourTicks} of the hour misses every hourly pass");

        // The council's hour runs in its old order: fights and wishes, the day (two halves), life, people, events.
        int[] council = { Sched.CouncilWishes, Sched.CouncilDayFirst, Sched.CouncilDaySecond, Sched.CouncilLife, Sched.CouncilPeople, Sched.CouncilEvents };
        for (int i = 1; i < council.Length; i++) C(council[i - 1] < council[i], $"council part {i} runs after part {i - 1} within the hour");

        // Over two days: each hourly pass once an hour, never two on one tick, the day's halves once a day each.
        var fired = new Dictionary<int, int>();
        int dayFirst = 0, daySecond = 0, crowded = 0;
        for (int tick = 0; tick < Sched.DayTicks * 2; tick++)
        {
            int here = 0;
            foreach (int o in hourly)
            {
                if (!Sched.Hourly(tick, o)) continue;
                fired[o] = (fired.TryGetValue(o, out int k) ? k : 0) + 1;
                here++;
            }
            if (here > 1) crowded++;
            if (Sched.Hourly(tick, Sched.CouncilDayFirst) && Sched.FirstHourOfDay(tick)) dayFirst++;
            if (Sched.Hourly(tick, Sched.CouncilDaySecond) && Sched.FirstHourOfDay(tick)) daySecond++;
        }
        C(crowded == 0, $"no tick carries two hourly passes ({crowded} did)");
        C(hourly.All(o => fired.TryGetValue(o, out int k) && k == 48), "each hourly pass runs 24 times a day");
        C(dayFirst == 2 && daySecond == 2, $"the council's day halves run once a day each ({dayFirst}, {daySecond})");
        C(Sched.DailyWealth < Sched.HourTicks && Sched.DailyBestFriends < Sched.HourTicks && Sched.DailyMagicNeeds < Sched.HourTicks, "the daily samples run in the first hour of the day");
        C(Sched.DailyMagicNeeds != Sched.DailyWealth && Sched.DailyMagicNeeds != Sched.DailyBestFriends, "the daily passes are on different ticks");

        // ---------------- Arithmetic ----------------

        C(Sched.Mod(-1, 250) == 249 && Sched.Mod(250, 250) == 0 && Sched.Mod(7, 250) == 7, "mod never goes negative");
        C(Sched.SliceOf(-3, 10) == 7 && Sched.SliceOf(23, 10) == 3, "slice of an id");
        C(Sched.SliceTurn(0, 2500, 0, 0) == -1, "no slices, no turns");

        // The heart: ten slices an hour at tick 71 of each 250, the same turns as before the clock had a name.
        var seen = new int[10];
        for (int tick = 0; tick < Sched.HourTicks * 3; tick++)
        {
            int slice = Sched.SliceTurn(tick, Sched.HourTicks, 10, Sched.RareHeart);
            int old = tick % 250 != 71 ? -1 : tick / 250 % 10;
            if (slice != old)
            {
                C(false, $"heart slice at tick {tick}: {slice}, was {old}");
                break;
            }
            if (slice >= 0) seen[slice]++;
        }
        C(seen.All(k => k == 3), "each heart slice comes round once an hour");

        // Ailments and health stories: a tenth of the colony every 250 ticks, each slice once an hour; the ailments' colony
        // part keeps its old tick of the hour, which is one of its slices' turns; no slice lands on another hourly pass.
        foreach (var (name, offset) in new[] { ("ailments", Sched.RareAilments), ("health", Sched.RareHealth) })
        {
            var turns = new int[Sched.Slices];
            var landed = new List<int>();
            for (int tick = 0; tick < Sched.HourTicks * 2; tick++)
            {
                int slice = Sched.SliceTurn(tick, Sched.HourTicks, Sched.Slices, offset);
                if (slice < 0) continue;
                turns[slice]++;
                if (tick < Sched.HourTicks) landed.Add(tick);
            }
            C(turns.All(k => k == 2), $"each {name} slice comes round once an hour ({string.Join(",", turns)})");
            C(landed.Count == Sched.Slices, $"{name}: {Sched.Slices} turns an hour");
            foreach (int t in landed)
            {
                if (name == "ailments" && t == Sched.Ailments) continue;
                C(!hourly.Contains(t), $"{name} slice at tick {t} misses every hourly pass");
            }
        }
        C(Sched.SliceTurn(Sched.Ailments, Sched.HourTicks, Sched.Slices, Sched.RareAilments) >= 0, "the ailments' colony part rides on one of its slices");
        C(Sched.SliceTurn(Sched.Health, Sched.HourTicks, Sched.Slices, Sched.RareHealth) < 0, "the health stories' colony part has a tick of its own");
        // The passes that only run while something waits keep off the hourly passes too.
        foreach (int o in new[] { Sched.RareNews, Sched.RarePlayOut, Sched.RareWeekMemory, Sched.RareCouriers, Sched.RareVisitors, Sched.RareTimed, Sched.RareRearrange, Sched.RareNeighbours, Sched.RareOutsiders, Sched.RareJourneys, Sched.RareOutsiderTalk, Sched.RareTriage, Sched.RareHauling, Sched.RareGuestHelp })
        for (int tick = o; tick < Sched.HourTicks; tick += Sched.RareTicks)
            C(!hourly.Contains(tick), $"the 250-tick pass at {o} misses every hourly pass (tick {tick})");

        // ---------------- Rimfolk's clock: every slot in Sched has a pass, every pass a slot ----------------

        var notSlots = new HashSet<string> { nameof(Sched.HourTicks), nameof(Sched.DayTicks), nameof(Sched.RareTicks), nameof(Sched.Slices), nameof(Sched.PeopleLogPeriod) };
        var slots = typeof(Sched).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(int) && !notSlots.Contains(f.Name))
            .ToDictionary(f => f.Name, f => (int)f.GetRawConstantValue()!);
        C(slots.Count >= 40, $"Sched's slots read ({slots.Count})");
        foreach (var slot in slots.Keys) C(PassTable.All.Any(p => p.slot == slot), $"the clock has a pass for Sched.{slot}");
        foreach (var p in PassTable.All)
        {
            C(slots.TryGetValue(p.slot ?? "", out int value) && value == p.offset, $"the pass {p.pass} runs at Sched.{p.slot}");
            C(p.offset >= 0 && p.offset < p.period, $"the pass {p.pass} has a tick inside its period");
            // An hourly pass has an hourly slot of its own, rides inside a 250-tick pass of its own system on that tick, or
            // has a tick of the hour's first 250-tick stretch to itself (the hour's own ticks are all taken).
            if (p.period == Sched.HourTicks)
                C(hourly.Contains(p.offset) || PassTable.All.Any(q => q.period == Sched.RareTicks && q.offset == p.offset % Sched.RareTicks && q.slot == p.slot)
                  || Sched.HourlyOnCycle.Contains(p.offset),
                    $"the hourly pass {p.pass} has a tick of the hour");
        }
        foreach (int o in hourly) C(PassTable.All.Any(p => p.period == Sched.HourTicks && p.offset == o), $"the hourly slot {o} is timed");
        // An hourly pass on the hour's first stretch keeps off every other pass's tick.
        var everyRare = Sched.RareOffsets.Concat(new[] { Sched.RareNews, Sched.RarePlayOut, Sched.RareWeekMemory, Sched.RareCouriers, Sched.RareVisitors, Sched.RareTimed,
            Sched.RareRearrange, Sched.RareNeighbours, Sched.RareOutsiders, Sched.RareJourneys, Sched.RareOutsiderTalk, Sched.RareTriage, Sched.RareHauling, Sched.RareGuestHelp }).ToList();
        foreach (int o in Sched.HourlyOnCycle)
        {
            C(o >= 0 && o < Sched.RareTicks && !hourly.Contains(o), $"the hourly pass at {o} is on the hour's first stretch, off the hour's own ticks");
            C(!everyRare.Contains(o) && hourly.All(h => h % Sched.RareTicks != o), $"the hourly pass at {o} is on no other pass's tick of the cycle");
            C(PassTable.All.Any(p => p.period == Sched.HourTicks && p.offset == o), $"the hourly pass at {o} is timed");
        }
        C(Sched.HourlyOnCycle.Distinct().Count() == Sched.HourlyOnCycle.Length, "each of them has a tick of its own");
        foreach (int o in Sched.RareOffsets) C(PassTable.All.Any(p => p.period == Sched.RareTicks && p.offset == o && !p.waiting), $"the 250-tick slot {o} is timed");

        // ---------------- Caps ----------------

        // Over the cap, the oldest go first.
        var list = Enumerable.Range(0, 10).ToList();
        C(Caps.TrimOldest(list, 6) == 4 && list.SequenceEqual(new[] { 4, 5, 6, 7, 8, 9 }), "trim oldest keeps the newest six");
        C(Caps.TrimOldest(list, 6) == 0 && list.Count == 6, "nothing to trim at the cap");
        C(Caps.TrimOldest(list, -1) == 6 && list.Count == 0, "a cap below zero empties the list");

        // Keeping the meaningful: the newest few always stay; among the older ones the ordinary go first, oldest first.
        var entries = Enumerable.Range(0, 12).ToList();
        bool Big(int x) => x % 4 == 0;
        int dropped = Caps.TrimKeeping(entries, 8, Big, 4);
        C(dropped == 4, $"trim keeping drops four ({dropped})");
        C(entries.SequenceEqual(new[] { 0, 4, 6, 7, 8, 9, 10, 11 }), "the oldest ordinary entries go, milestones and the newest four stay: " + string.Join(",", entries));
        // Only milestones and the newest left: then the oldest milestones go.
        var big = new List<int> { 0, 4, 8, 12, 13, 14 };
        Caps.TrimKeeping(big, 4, Big, 2);
        C(big.SequenceEqual(new[] { 8, 12, 13, 14 }), "then the oldest milestones: " + string.Join(",", big));
        // The newest are kept even when they're all ordinary and the milestones are older.
        var mixed = new List<int> { 0, 4, 1, 2, 3, 5 };
        Caps.TrimKeeping(mixed, 4, Big, 4);
        C(mixed.SequenceEqual(new[] { 1, 2, 3, 5 }), "the newest four stay over older milestones: " + string.Join(",", mixed));
        C(Caps.TrimKeeping(new List<int> { 1, 2 }, 5, Big, 1) == 0, "nothing to trim under the cap");

        // Keeping the newest by a time of their own (journals by their last line).
        var journals = new List<(string who, int last)> { ("a", 50), ("b", 10), ("c", 70), ("d", 30), ("e", 60) };
        int gone = Caps.TrimByAge(journals, 3, j => j.last, j => j.who != "e");
        C(gone == 2 && journals.Select(j => j.who).SequenceEqual(new[] { "a", "c", "e" }), "trim by age drops the two oldest that may go: " + string.Join(",", journals.Select(j => j.who)));
        var keepAll = new List<(string who, int last)> { ("a", 1), ("b", 2) };
        C(Caps.TrimByAge(keepAll, 0, j => j.last, j => false) == 0 && keepAll.Count == 2, "nothing goes that may not go");

        // Dictionaries of times: what's older than the window goes, and anything from the future (an older save).
        var times = new Dictionary<string, int> { ["a"] = 100, ["b"] = 900, ["c"] = 500, ["d"] = 1000, ["e"] = 2000 };
        C(Caps.DropOlderThan(times, 1000, 600) == 2 && !times.ContainsKey("a") && !times.ContainsKey("e"), "drop older than the window, and the future");
        C(times.Count == 3 && times.ContainsKey("c"), "what is within the window stays");
        C(Caps.DropOlderThan(times, 1000, 600) == 0, "nothing more to drop");
        C(Caps.DropOlderThan(new Dictionary<int, int>(), 5, 1) == 0, "an empty dictionary");

        return n;
    }
}
