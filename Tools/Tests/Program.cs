using ColonyCouncil;

int failures = 0;
var reported = new HashSet<string>();
void Check(bool ok, string what)
{
    if (ok) return;
    failures++;
    // The same problem in several turns, styles or furnishings is reported once.
    string key = System.Text.RegularExpressions.Regex.Replace(what, @" turn \d( mirrored)?|\((best|fallback) furniture, style \d\)|\(-?\d+,-?\d+\)|facing \d|faces \d|needs \d", "");
    if (reported.Add(key) && reported.Count <= 300) Console.WriteLine("FAIL " + what);
}

// Four quarter turns are the identity; every rotated point stays inside the rotated rect.
for (int w = 1; w <= 9; w++)
for (int h = 1; h <= 9; h++)
for (int x = 0; x < w; x++)
for (int z = 0; z < h; z++)
{
    TemplateMath.RotatePoint(x, z, w, h, 4, out int rx, out int rz);
    Check(rx == x && rz == z, $"4 turns identity ({x},{z}) in {w}x{h}");
    for (int r = 0; r < 4; r++)
    {
        TemplateMath.RotatedSize(w, h, r, out int rw, out int rh);
        TemplateMath.RotatePoint(x, z, w, h, r, out rx, out rz);
        Check(rx >= 0 && rz >= 0 && rx < rw && rz < rh, $"in bounds r={r} ({x},{z}) {w}x{h} -> ({rx},{rz}) in {rw}x{rh}");
    }
}

// Rotation is a bijection: no two cells land on the same spot.
for (int r = 0; r < 4; r++)
{
    var seen = new HashSet<(int, int)>();
    for (int x = 0; x < 7; x++)
    for (int z = 0; z < 5; z++)
    {
        TemplateMath.RotatePoint(x, z, 7, 5, r, out int rx, out int rz);
        Check(seen.Add((rx, rz)), $"bijection r={r}");
    }
}

// One clockwise turn (viewed from above, +z north): the south wall becomes the west wall,
// and the north-east corner becomes the south-east corner.
TemplateMath.RotatePoint(3, 0, 7, 5, 1, out int dx, out int dz);
Check(dx == 0, $"south wall -> west wall, got ({dx},{dz})");
TemplateMath.RotatePoint(6, 4, 7, 5, 1, out int cx, out int cz);
Check(cx == 4 && cz == 0, $"NE corner -> SE corner, got ({cx},{cz})");

// Facings rotate the same way: North -> East -> South -> West.
Check(TemplateMath.RotateFacing(0, 1) == 1 && TemplateMath.RotateFacing(1, 1) == 2 && TemplateMath.RotateFacing(3, 1) == 0, "facing rotation");
Check(TemplateMath.RotateFacing(0, -1) == 3, "counter-clockwise facing");

// Direction vectors agree with facing rotation: a vector pointing north (+z) turns east (+x).
TemplateMath.RotatePoint(2, 2, 5, 5, 1, out int ax, out int az);
TemplateMath.RotatePoint(2, 3, 5, 5, 1, out int bx, out int bz);
Check(bx - ax == 1 && bz - az == 0, $"north vector -> east vector, got ({bx - ax},{bz - az})");

// Rect rotation matches rotating every cell.
for (int r = 0; r < 4; r++)
{
    TemplateMath.RotateRect(1, 2, 3, 2, 7, 6, r, out int mx, out int mz, out int sx, out int sz);
    var cells = new HashSet<(int, int)>();
    for (int x = 1; x < 4; x++)
    for (int z = 2; z < 4; z++)
    {
        TemplateMath.RotatePoint(x, z, 7, 6, r, out int rx, out int rz);
        cells.Add((rx, rz));
    }
    Check(cells.Count == sx * sz && cells.All(c => c.Item1 >= mx && c.Item1 < mx + sx && c.Item2 >= mz && c.Item2 < mz + sz), $"rect r={r}");
}

// Mirroring flips west and east, keeps the rect inside, and mirroring twice is the identity.
for (int x = 0; x < 7; x++)
for (int z = 0; z < 5; z++)
{
    TemplateMath.Transform(x, z, 7, 5, true, 0, out int mx, out int mz);
    Check(mx == 6 - x && mz == z, $"mirror ({x},{z})");
    TemplateMath.Transform(mx, mz, 7, 5, true, 0, out int bx2, out int bz2);
    Check(bx2 == x && bz2 == z, $"mirror twice ({x},{z})");
}
Check(TemplateMath.MirrorFacing(1) == 3 && TemplateMath.MirrorFacing(3) == 1 && TemplateMath.MirrorFacing(0) == 0 && TemplateMath.MirrorFacing(2) == 2, "mirror facing");

// Transformed rects match transforming every cell, for every rotation, mirrored or not.
foreach (bool mirror in new[] { false, true })
for (int r = 0; r < 4; r++)
{
    TemplateMath.TransformRect(1, 2, 3, 2, 7, 6, mirror, r, out int mx, out int mz, out int sx, out int sz);
    var cells = new HashSet<(int, int)>();
    for (int x = 1; x < 4; x++)
    for (int z = 2; z < 4; z++)
    {
        TemplateMath.Transform(x, z, 7, 6, mirror, r, out int rx, out int rz);
        cells.Add((rx, rz));
    }
    Check(cells.Count == sx * sz && cells.All(c => c.Item1 >= mx && c.Item1 < mx + sx && c.Item2 >= mz && c.Item2 < mz + sz), $"transform rect m={mirror} r={r}");
}

// A facing vector transforms like the cells do: an east-pointing vector, mirrored, points west.
{
    TemplateMath.Transform(2, 2, 5, 5, true, 0, out int ax2, out int az2);
    TemplateMath.Transform(3, 2, 5, 5, true, 0, out int bx3, out int bz3);
    Check(bx3 - ax2 == -1 && bz3 - az2 == 0 && TemplateMath.TransformFacing(1, true, 0) == 3, "mirrored east vector points west");
}

// ---------------- Strain (Heart/HeartMath.cs) ----------------

// Bands: steady 0-29, strained 30-54, worn 55-74, breaking 75-100.
Check(HeartMath.BandFor(0f) == StrainBand.Steady && HeartMath.BandFor(29.9f) == StrainBand.Steady, "steady band");
Check(HeartMath.BandFor(30f) == StrainBand.Strained && HeartMath.BandFor(54.9f) == StrainBand.Strained, "strained band");
Check(HeartMath.BandFor(55f) == StrainBand.Worn && HeartMath.BandFor(74.9f) == StrainBand.Worn, "worn band");
Check(HeartMath.BandFor(75f) == StrainBand.Breaking && HeartMath.BandFor(100f) == StrainBand.Breaking, "breaking band");
foreach (StrainBand b in Enum.GetValues(typeof(StrainBand)))
    Check(HeartMath.BandFor(HeartMath.BandStart(b)) == b, $"band start {b}");
Check(HeartMath.MoodOffset(StrainBand.Steady) == 0f && HeartMath.MoodOffset(StrainBand.Strained) == -4f
      && HeartMath.MoodOffset(StrainBand.Worn) == -8f && HeartMath.MoodOffset(StrainBand.Breaking) == -14f, "strain mood by band (the heart made to count)");
Check(Math.Abs(HeartMath.WorkFactor(StrainBand.Strained) - 0.97f) < 1e-5f && Math.Abs(HeartMath.WorkFactor(StrainBand.Worn) - 0.93f) < 1e-5f
      && Math.Abs(HeartMath.WorkFactor(StrainBand.Breaking) - 0.88f) < 1e-5f, "work speed by band, from strained");
Check(HeartCountMath.Work(StrainBand.Strained, false) == 1f && Math.Abs(HeartCountMath.Work(StrainBand.Worn, false) - 0.95f) < 1e-5f
      && Math.Abs(HeartCountMath.Work(StrainBand.Breaking, false) - 0.9f) < 1e-5f, "work speed by band without the effects beyond mood, as before");
Check(HeartMath.Clamp(-5f) == 0f && HeartMath.Clamp(130f) == 100f, "strain stays within 0 to 100");

// Caps: one source can't pass its daily cap, and everything together can't pass 25 a day.
{
    float combat = 0f, total = 0f, added = 0f;
    for (int h = 0; h < 10; h++) added += HeartMath.Add(4f, 1f, 1f, ref combat, HeartMath.SourceCap(StrainSource.Combat), ref total, HeartMath.DailyCap);
    Check(Math.Abs(added - 12f) < 1e-4f && Math.Abs(combat - 12f) < 1e-4f, $"combat capped at 12 a day, got {added}");
    float loss = 0f;
    for (int i = 0; i < 10; i++) HeartMath.Add(8f, 1f, 1f, ref loss, HeartMath.SourceCap(StrainSource.Loss), ref total, HeartMath.DailyCap);
    Check(Math.Abs(total - HeartMath.DailyCap) < 1e-4f, $"daily cap of 25 across sources, got {total}");
    float pain = 0f;
    Check(HeartMath.Add(3f, 1f, 1f, ref pain, HeartMath.SourceCap(StrainSource.Pain), ref total, HeartMath.DailyCap) == 0f, "nothing more once the day is full");
    float slow = 0f, slowTotal = 0f;
    float half = 0f;
    for (int h = 0; h < 10; h++) half += HeartMath.Add(4f, 0.5f, 1f, ref slow, HeartMath.SourceCap(StrainSource.Combat), ref slowTotal, HeartMath.DailyCap);
    Check(Math.Abs(half - 6f) < 1e-4f, $"at 50% strength the cap halves too, got {half}");
    float none = 0f, noneTotal = 0f;
    Check(HeartMath.Add(-3f, 1f, 1f, ref none, 5f, ref noneTotal, 25f) == 0f, "nothing negative goes through Add");
}

// Traits: iron will < steadfast < none < nervous < volatile; psychopaths take nothing from deaths, the bloodthirsty
// little from fighting, masochists nothing from pain, undergrounders nothing from the dark.
{
    float iron = HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.IronWilled);
    float steady = HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.Steadfast);
    float plain = HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.None);
    float nervous = HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.Nervous);
    float vol = HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.Volatile);
    Check(iron < steady && steady < plain && plain < nervous && nervous < vol, $"nerves order {iron} {steady} {plain} {nervous} {vol}");
    Check(plain == 1f, "no traits, no change");
    Check(HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.Psychopath) == 0f && HeartMath.TraitFactor(StrainSource.Grief, StrainTraits.Psychopath) == 0f, "psychopaths don't feel losses");
    Check(HeartMath.TraitFactor(StrainSource.Combat, StrainTraits.Psychopath) == 1f, "psychopaths still feel fighting");
    Check(HeartMath.TraitFactor(StrainSource.Combat, StrainTraits.Bloodlust) <= 0.35f, "bloodlust takes little from combat");
    Check(HeartMath.TraitFactor(StrainSource.Pain, StrainTraits.Masochist) == 0f, "masochists take nothing from pain");
    Check(HeartMath.TraitFactor(StrainSource.Dark, StrainTraits.Undergrounder) == 0f, "undergrounders take nothing from the dark");
    Check(HeartMath.TraitFactor(StrainSource.Pain, StrainTraits.Wimp) > 1f && HeartMath.TraitFactor(StrainSource.BadSleep, StrainTraits.Ascetic) < 1f, "wimps and ascetics");
    Check(HeartMath.ReliefTraitFactor(StrainTraits.Sanguine) > 1f && HeartMath.ReliefTraitFactor(StrainTraits.Depressive) < 1f, "relief by natural mood");
    float zero = 0f, zeroTotal = 0f;
    Check(HeartMath.Add(5f, 1f, HeartMath.TraitFactor(StrainSource.Loss, StrainTraits.Psychopath), ref zero, 14f, ref zeroTotal, 25f) == 0f, "a psychopath adds nothing from a death");
}

// Episodes: none below 85, roughly one within a day or two at that level, a little likelier at 100.
Check(HeartMath.EpisodeChancePerHour(84.9f) == 0f, "no episode below 85");
{
    float at85 = HeartMath.EpisodeChancePerHour(85f), at100 = HeartMath.EpisodeChancePerHour(100f);
    Check(at85 > 0f && at100 > at85 && 1f / at85 <= 48f && 1f / at100 >= 12f, $"episode odds {1f / at85}h to {1f / at100}h");
}

// Feelings: share and nudges.
Check(HeartMath.Share(0f) == 0f && HeartMath.Share(HeartMath.FullIntensity) == 1f && HeartMath.Share(100f) == 1f, "feeling share");
Check(HeartMath.Nudge(1.5f, 0f) == 1f && Math.Abs(HeartMath.Nudge(1.5f, 1f) - 1.5f) < 1e-5f && Math.Abs(HeartMath.Nudge(1.5f, 0.5f) - 1.25f) < 1e-5f, "feeling nudge");

// Council meetings: quorum, the evening slot, walking time, late and too late.
Check(MeetingMath.Quorum(1) == 2 && MeetingMath.Quorum(2) == 2 && MeetingMath.Quorum(3) == 2 && MeetingMath.Quorum(4) == 2
      && MeetingMath.Quorum(5) == 3 && MeetingMath.Quorum(10) == 5 && MeetingMath.Quorum(11) == 6, "quorum is half, at least two");
Check(MeetingMath.Thin(2, 5) && !MeetingMath.Thin(3, 5) && !MeetingMath.Thin(2, 4) && MeetingMath.Thin(1, 2), "thin meetings");
Check(Math.Abs(MeetingMath.HoursToEvening(8f, 2f) - 10f) < 1e-4f, "morning call: six this evening");
Check(Math.Abs(MeetingMath.HoursToEvening(16f, 2f) - 2f) < 1e-4f, "16:00 call: six this evening");
Check(Math.Abs(MeetingMath.HoursToEvening(17.5f, 2f) - 2.5f) < 1e-4f, "17:30 call: eight this evening");
Check(Math.Abs(MeetingMath.HoursToEvening(18.5f, 2f) - 23.5f) < 1e-4f, "18:30 call: six tomorrow evening");
Check(Math.Abs(MeetingMath.HoursToEvening(18.5f, 8f) - 23.5f) < 1e-4f, "put off from an evening: the next evening");
Check(Math.Abs(MeetingMath.HoursToEvening(2f, 8f) - 16f) < 1e-4f, "put off after midnight: that evening");
for (float h = 0f; h < 24f; h += 0.25f)
{
    float until = MeetingMath.HoursToEvening(h, 2f), at = (h + until) % 24f;
    Check(until >= 2f - 1e-4f && until <= 26f && at >= 18f - 1e-4f && at <= 20f + 1e-4f, $"slot from {h}: {until}h later at {at}");
}
Check(MeetingMath.IsNight(22f) && MeetingMath.IsNight(23.5f) && MeetingMath.IsNight(0f) && MeetingMath.IsNight(5.99f)
      && !MeetingMath.IsNight(6f) && !MeetingMath.IsNight(12f) && !MeetingMath.IsNight(21.99f), "night is 22:00 to 6:00");
Check(MeetingMath.IsNight(-1f) && MeetingMath.IsNight(25f) && !MeetingMath.IsNight(30f) && !MeetingMath.IsNight(-6f), "night round the clock");
Check(Math.Abs(MeetingMath.HoursToCalledMeeting(10f, 1.5f) - 1.5f) < 1e-4f, "called in the day: as asked");
Check(Math.Abs(MeetingMath.HoursToCalledMeeting(21f, 1.5f) - 21f) < 1e-4f, "called at 21:00 for 22:30: six tomorrow evening");
Check(Math.Abs(MeetingMath.HoursToCalledMeeting(3f, 1f) - 15f) < 1e-4f, "called at 3:00: six this evening");
for (float h = 0f; h < 24f; h += 0.25f)
{
    for (float lead = 1f; lead <= 2f; lead += 0.25f)
    {
        float until = MeetingMath.HoursToCalledMeeting(h, lead);
        Check(until >= 1f - 1e-4f && until <= 26f && !MeetingMath.IsNight(h + until), $"called at {h} for {lead}h later: {until}h, not at night");
    }
}
Check(MeetingMath.EtaTicks(0f, 13f) == MeetingMath.GetGoingTicks, "no walk when already there");
Check(MeetingMath.EtaTicks(40f, 13f) < MeetingMath.EtaTicks(80f, 13f) && MeetingMath.EtaTicks(40f, 13f) < MeetingMath.EtaTicks(40f, 20f), "farther or slower takes longer");
// A normal walker (13 ticks a cell) from 60 cells off is on time, from 120 late, from 200 too late to be called.
Check(!MeetingMath.Late(MeetingMath.EtaTicks(60f, 13f)) && !MeetingMath.TooFar(MeetingMath.EtaTicks(60f, 13f)), "60 cells: on time");
Check(MeetingMath.Late(MeetingMath.EtaTicks(120f, 13f)) && !MeetingMath.TooFar(MeetingMath.EtaTicks(120f, 13f)), "120 cells: late");
Check(MeetingMath.TooFar(MeetingMath.EtaTicks(200f, 13f)), "200 cells: too far");
Check(!MeetingMath.Late(1500) && MeetingMath.Late(1501) && !MeetingMath.TooFar(3150) && MeetingMath.TooFar(3151), "late after a third, too far after 70%");

// Everyday pressures: the setting, meals, work, missing someone, crowding, half-built work and earned rewards.
Check(PressureMath.Factor(LifePressure.Gentle) == 0.5f && PressureMath.Factor(LifePressure.Normal) == 0.85f && PressureMath.Factor(LifePressure.Demanding) == 1.5f, "life factor");
Check(PressureMath.LetdownFactor(LifePressure.Gentle) < PressureMath.LetdownFactor(LifePressure.Normal) && PressureMath.LetdownFactor(LifePressure.Normal) < PressureMath.LetdownFactor(LifePressure.Demanding) && PressureMath.LetdownFactor(LifePressure.Demanding) == 1f, "letdowns soften with the setting");
Check(PressureMath.HardTimes(0.6f, 0.35f) == 0f && PressureMath.HardTimes(0.35f, 0.35f) == 1f && PressureMath.HardTimes(0.1f, 0.35f) == 1f
      && Math.Abs(PressureMath.HardTimes(0.425f, 0.35f) - 0.5f) < 0.001f, "hard times: none 15 points above the break line, full at it");
Check(PressureMath.HardTimesLetdown(0f) == 1f && PressureMath.HardTimesLetdown(1f) == 0.5f && PressureMath.HardTimesPressure(1f) == 0.75f,
      "hard times halve small letdowns and take a quarter off pressures");
Check(PressureMath.Scale(-1f, 0.5f) == -1f && PressureMath.Scale(-3f, 0.5f) == -1.5f && PressureMath.Scale(-2f, 1.5f) == -3f, "pressure scale, a whole point at least");
Check(PressureMath.Scale(2f, 0.5f) == 2f && PressureMath.Scale(-2f, 0f) == 0f, "scale leaves good moods, and off is off");
List<string> Meals(params string[] k) => new List<string>(k);
var simple6 = Meals("S", "S", "S", "S", "S", "S");
Check(PressureMath.FoodStage(Meals("S", "S", "S", "S", "S"), 3) == 0, "five meals: too soon to tell");
Check(PressureMath.FoodStage(simple6, 3) == 1, "six simple meals in a row: the same meal again");
Check(PressureMath.FoodStage(Meals("S", "F", "S", "S", "B", "S", "S", "S"), 3) == 1, "six of the last eight");
Check(PressureMath.FoodStage(Meals("S", "F", "S", "B", "S", "F", "S", "S"), 3) == 0, "five of eight is varied enough");
var simple12 = Meals("S", "S", "S", "S", "S", "S", "S", "S", "S", "S", "S", "S");
Check(PressureMath.FoodStage(simple12, 3) == 3 && PressureMath.FoodStage(simple12, 2) == 2, "twelve the same: three steps with three choices, two with two");
Check(PressureMath.FoodStage(simple12, 1) == 1 && PressureMath.FoodStage(simple6, 1) == 0, "one choice only: one step, and later");
Check(PressureMath.FoodStage(Meals("F", "S", "S", "S", "S", "S", "S", "S", "S", "S", "S", "S"), 3) == 2, "eleven of twelve: two steps");
Check(PressureMath.Picky(1, 3) == 2 && PressureMath.Picky(3, 3) == 3 && PressureMath.Picky(2, 2) == 2 && PressureMath.Picky(1, 1) == 1 && PressureMath.Picky(0, 3) == 0, "gourmands take it harder");
Check(PressureMath.VariedTable(Meals("S", "F", "B")) && !PressureMath.VariedTable(Meals("S", "F", "S", "F")) && !PressureMath.VariedTable(Meals("S", "F")), "a varied table needs three foods");
string sRice = PressureMath.MealKey("S", new[] { "Rice", "Meat" }), sCorn = PressureMath.MealKey("S", new[] { "Meat", "Corn" }), sRice2 = PressureMath.MealKey("S", new[] { "Meat", "Rice", "Rice" });
Check(sRice == sRice2 && sRice != sCorn && PressureMath.MealKey("S", null) == "S" && PressureMath.MealKey("S", new string[0]) == "S", "a meal is its kind and what went into it, in any order");
Check(PressureMath.KindOf(sRice) == "S" && PressureMath.KindOf("S") == "S" && PressureMath.KindOf(null) == null, "the kind of a remembered meal, old saves included");
Check(PressureMath.FoodStage(Meals(sRice, sCorn, sRice, sCorn, sRice, sCorn, sRice, sCorn), 3) == 0, "simple meals made of different things aren't the same meal again");
Check(!PressureMath.VariedTable(Meals(sRice, sCorn, PressureMath.MealKey("S", new[] { "Berries" }))), "but simple meals alone never make a varied table");
Check(PressureMath.VariedTable(Meals(sRice, PressureMath.MealKey("F", new[] { "Rice" }), "B")), "three kinds of meal do");
Check(PressureMath.Dominant(Meals("A", "B", "A", "C"), 3) == 1 && PressureMath.Dominant(Meals("A", "B", "A", "C"), 4) == 2 && PressureMath.Dominant(null, 8) == 0, "dominant kind in a window");
Check(PressureMath.SameWorkDay(9, 12) && !PressureMath.SameWorkDay(8, 12) && !PressureMath.SameWorkDay(5, 5), "same work all day needs 70% of six hours or more");
int streak = 0;
foreach (bool same in new[] { true, true, true, true, true })
    streak = PressureMath.NextStreak(streak, true, same && streak > 0);
Check(streak == 5 && PressureMath.WorkStage(streak) == 1, "five days of one kind of work: one step");
Check(PressureMath.NextStreak(5, true, false) == 1 && PressureMath.NextStreak(5, false, false) == 0, "other work starts again, a varied day or a day off clears it");
Check(PressureMath.WorkStage(3) == 0 && PressureMath.WorkStage(4) == 1 && PressureMath.WorkStage(7) == 2 && PressureMath.WorkStage(10) == 3 && PressureMath.WorkStage(30) == 3, "work steps at 4, 7 and 10 days");
Check(PressureMath.WorkStageWithPassion(1, true) == 0 && PressureMath.WorkStageWithPassion(3, true) == 2 && PressureMath.WorkStageWithPassion(2, false) == 2 && PressureMath.WorkStageWithPassion(0, true) == 0, "a passion for the work takes a step off");
Check(PressureMath.MissingStage(1.9f, true) == 0 && PressureMath.MissingStage(2f, true) == 1 && PressureMath.MissingStage(5f, true) == 2 && PressureMath.MissingStage(12f, true) == 3, "a partner is missed after 2, 5 and 10 days");
Check(PressureMath.MissingStage(2.5f, false) == 0 && PressureMath.MissingStage(3f, false) == 1 && PressureMath.MissingStage(30f, false) == 2, "a friend after 3 and 8 days, two steps at most");
Check(PressureMath.CrowdLevel(3, 4, 3, 0) == 0, "three people are never a crowd");
Check(PressureMath.CrowdLevel(6, 30, 6, 6) == 0 && PressureMath.CrowdLevel(6, 30, 6, 4) == 1 && PressureMath.CrowdLevel(6, 30, 6, 2) == 2, "dining: chairs for everyone, two short, half short");
Check(PressureMath.CrowdLevel(8, 30, 0, -1) == 1 && PressureMath.CrowdLevel(8, 18, 0, -1) == 2 && PressureMath.CrowdLevel(8, 40, 0, -1) == 0, "rec room: space per person");
Check(PressureMath.UnfinishedStage(PressureMath.UnfinishedScore(2)) == 0 && PressureMath.UnfinishedStage(PressureMath.UnfinishedScore(3)) == 1, "a few half-built frames: an eyesore from three");
Check(PressureMath.UnfinishedStage(PressureMath.UnfinishedScore(10)) == 2 && PressureMath.UnfinishedStage(PressureMath.UnfinishedScore(25)) == 3, "frames count in full");
Check(PressureMath.EffortFactor(-1f) == 1f && PressureMath.EffortFactor(0f) == 1f && PressureMath.EffortFactor(0.5f) == 1f, "an ambition with half or more to do is earned in full");
Check(Math.Abs(PressureMath.EffortFactor(0.7f) - 0.8f) < 1e-4f && PressureMath.EffortFactor(0.95f) == 0.6f, "one mostly done already counts for less, 60% at least");

// Good things grow ordinary: the one rule's arithmetic is in GoodLifeTests (Moods/GoodLifeMath.cs).

// ---------------- Room layouts (Building/TemplateLayout.cs) ----------------

// The root found for a footprint gives back that footprint, for every size and facing.
for (int sx = 1; sx <= 5; sx++)
for (int sz = 1; sz <= 5; sz++)
for (int r = 0; r < 4; r++)
{
    TemplateLayout.OccupiedRect(10, 10, r, sx, sz, out int mx, out int mz, out int w, out int h);
    bool found = TemplateLayout.RootFor(mx, mz, w, h, r, sx, sz, out int rx, out int rz);
    TemplateLayout.OccupiedRect(rx, rz, r, sx, sz, out int mx2, out int mz2, out int w2, out int h2);
    Check(found && mx2 == mx && mz2 == mz && w2 == w && h2 == h, $"root round trip {sx}x{sz} facing {r}");
}

// Undoing a mirrored, turned point gives the template point back.
foreach (bool mirror in new[] { false, true })
for (int r = 0; r < 4; r++)
for (int x = 0; x < 7; x++)
for (int z = 0; z < 5; z++)
{
    TemplateMath.Transform(x, z, 7, 5, mirror, r, out int tx, out int tz);
    TemplateMath.InverseTransform(tx, tz, 7, 5, mirror, r, out int ux, out int uz);
    Check(ux == x && uz == z, $"inverse transform m={mirror} r={r} ({x},{z})");
}

// A one-cell piece lands where its cell lands, facing the transformed way; one that only faces north stays north.
foreach (bool mirror in new[] { false, true })
for (int r = 0; r < 4; r++)
{
    TemplateLayout.ToWorld(7, 6, mirror, r, 2, 3, 1, 1, 1, true, false, 1, 1, out int mx, out int mz, out _, out _, out int facing, out int rx, out int rz);
    TemplateMath.Transform(2, 3, 7, 6, mirror, r, out int tx, out int tz);
    Check(mx == tx && mz == tz && rx == tx && rz == tz && facing == TemplateMath.TransformFacing(1, mirror, r), $"one-cell piece m={mirror} r={r}");
    TemplateLayout.ToWorld(7, 6, mirror, r, 2, 3, 1, 1, 1, false, false, 1, 1, out _, out _, out _, out _, out int still, out _, out _);
    Check(still == 0, $"a piece that can't turn faces north m={mirror} r={r}");
    TemplateLayout.ToWorld(7, 6, mirror, r, 2, 3, 1, 1, 0, false, true, 1, 1, out _, out _, out _, out _, out int door, out _, out _);
    Check(door == TemplateMath.DoorFacing(r), $"an inner door turns with its wall m={mirror} r={r}");
}

// A bench whose work spot would be in the wall is turned around; one that fits nowhere is left out if it can be.
{
    var bench = new TemplateLayout.Piece { x = 1, z = 0, rot = 0, sizeX = 3, sizeZ = 1, role = "bench" };
    bench.spots.Add((0, -1));
    var notes = TemplateLayout.Arrange(5, 4, 4, new List<TemplateLayout.Piece> { bench });
    Check(!bench.dropped && bench.facing == 2 && bench.turned, $"bench turned to face south, got {bench.facing}, {string.Join("; ", notes)}");
    var blocker = new TemplateLayout.Piece { x = 2, z = 0, sizeX = 1, sizeZ = 1, optional = true, role = "pot" };
    var notes2 = TemplateLayout.Arrange(5, 4, 2, new List<TemplateLayout.Piece> { blocker });
    Check(blocker.dropped, "a piece on the cell inside the door is left out");
}

// The line memory: a pool keeps out a third of its lines (at least one, at most twelve), the oldest dropping out first.
{
    Check(LineMemory.Window(1) == 0 && LineMemory.Window(2) == 1 && LineMemory.Window(9) == 3 && LineMemory.Window(100) == LineMemory.MaxWindow,
        "line memory window sizes");
    var memory = new LineMemory();
    var pool = new object();
    var other = new object();
    memory.Remember(pool, "a", 1);
    Check(memory.Recent(pool) == null, "a pool of one line remembers nothing");
    for (int i = 0; i < 4; i++) memory.Remember(pool, "line " + i, 9);
    Check(!memory.IsRecent(pool, "line 0") && memory.IsRecent(pool, "line 1") && memory.IsRecent(pool, "line 3"), "the oldest pick drops out");
    Check(memory.Recent(other) == null && !memory.IsRecent(other, "line 3"), "pools keep their own memory");
    memory.Remember(pool, "line 3", 9);
    memory.Remember(pool, "line 3", 9);
    Check(memory.Recent(pool).Count == 1 && !memory.IsRecent(pool, "line 2"), "a line picked again pushes out the others");
    memory.Clear();
    Check(memory.Recent(pool) == null, "cleared");

    // Each speaker's own (the player's save, 6 November 2026: 24 of 630 journal lines were the writer's own again).
    for (int i = 0; i < LineMemory.SpeakerWindow + 1; i++) memory.RememberSaid(7, "said " + i);
    Check(memory.SaidBy(7) is { } s7 && !s7.Contains("said 0") && s7.Contains("said 1") && s7.Count == LineMemory.SpeakerWindow, "a speaker keeps out their last twenty lines, from any pool");
    Check(memory.SaidBy(8) == null, "speakers keep their own memory");
    string tinted = "With <color=#D09B61FF>Alo</color> on it, I'll be up in no time!";
    Check(LineMemory.Wrote("With {OTHER_nameDef} on it, I'll be up in no time!", tinted), "a pool's line is found in the journal with its name filled in and coloured");
    Check(LineMemory.Wrote("{OTHER_nameDef} fixed me. Good doctor.", "<color=#D09B61FF>Alo</color> fixed me. Good doctor."), "a line that begins with a name");
    Check(LineMemory.Wrote("It's going to be fine! Grumpy, but fine.", "it's going to be fine! Grumpy, but fine."), "a line with no names, case aside");
    Check(LineMemory.Wrote("I'm the {OFFICE}! Practiced my serious face in the washbasin tonight.", "I'm the speaker! Practiced my serious face in the washbasin tonight."),
        "a line with a word filled in mid-sentence");
    Check(!LineMemory.Wrote("With {OTHER_nameDef} on it, I'll be up in no time!", "With Alo on it, I'll be up in no time! Or so I hoped."), "the line's last words must end what was written");
    Check(!LineMemory.Wrote("It's going to be fine! Grumpy, but fine.", "It's going to be fine! Grumpy, but fine. Mostly."), "a line with no names is the whole entry");
    Check(!LineMemory.Wrote("{PAWN_nameDef} smiled.", "Alo smiled."), "a line with too few words of its own is never matched");
    Check(LineMemory.Plain("<color=#FF0000>Red</color> and <b>bold</b>") == "Red and bold" && LineMemory.Plain("a < b") == "a < b", "rich text is passed over, other angle brackets kept");
    var lits = LineMemory.Literals("[x]{A} met {B} at [place].", out bool openStart, out bool openEnd);
    Check(openStart && !openEnd && lits.SequenceEqual(new[] { " met ", " at ", "." }), "a line's own words between its placeholders");
    var pool2 = new object();
    var journal = new List<string> { tinted, "Something else entirely happened today." };
    int asked = 0;
    IEnumerable<string> PoolLines()
    {
        asked++;
        return new[] { "With {OTHER_nameDef} on it, I'll be up in no time!", "A fresh line that nobody has written yet, surely." };
    }
    var wrote = memory.WrittenBy(pool2, 7, 1, PoolLines, () => journal);
    Check(wrote != null && wrote.Count == 1 && wrote.Contains("With {OTHER_nameDef} on it, I'll be up in no time!"), "the pool's lines still in the speaker's journal are kept out");
    memory.WrittenBy(pool2, 7, 1, PoolLines, () => journal);
    Check(asked == 1, "worked out again only when the journal changes");
    Check(memory.WrittenBy(pool2, 7, 2, PoolLines, () => new List<string>()) == null && asked == 1, "an empty journal keeps nothing out");
    Check(LineMemory.Repeats(journal, tinted) && !LineMemory.Repeats(journal, "A new day.") && !LineMemory.Repeats(null, tinted), "the very same words are never written twice while the journal holds them");
    Check(!LineMemory.ToneDrawsAlone(1) && !LineMemory.ToneDrawsAlone(2) && LineMemory.ToneDrawsAlone(3), "a tone of one or two lines draws together with the plain lines");
    memory.Remember(pool, "line 9", 9);
    memory.ForgetSpeakers();
    Check(memory.SaidBy(7) == null && memory.IsRecent(pool, "line 9"), "another game forgets the speakers, not the pools");
}

// Every room template and size, in every turn, mirrored and not.
{
    string root = Directory.GetCurrentDirectory();
    while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
    Check(root != null, "found the mod's Defs folder");
    if (root != null)
    {
        int layouts = RoomTemplateTests.Run(root, Check);
        Console.WriteLine($"Checked {layouts} room layouts.");
        int ailments = AilmentTests.Run(root, Check);
        Console.WriteLine($"Checked {ailments} ailments and illnesses.");
        Console.WriteLine($"Checked {AilmentLandTests.Run(root, Check)} things about the ailments of the land, the work and the age (their causes, the cap, the storyteller, their names and words).");
        Console.WriteLine($"Checked {LifeRiskTests.Run(root, Check)} things about the realistic ways to die (crowding and sickness, the frail, the end of a long life, wounds left untended).");
        Console.WriteLine($"Checked {IllnessBudgetTests.Run(root, Check)} things about the shared illness budget (which incidents count, the game's own rate, the soft hold, one debt at a time, the pause and the easing, the readiness, two at once, expiry, the years played out, the balance tables against the targets, the hook, the setting, the saved ledgers, the words).");
        int memories = ThoughtClassTests.Run(root, Check);
        Console.WriteLine($"Checked {memories} memories share the budget of good moods.");
        int instead = RewardInsteadTests.Run(root, Check, out int converted, out int small);
        Console.WriteLine($"Checked {instead} things about the {converted} of {small} small good moments that give something other than mood.");
        Console.WriteLine($"Checked {FoundingTests.Run(root, Check)} things about a fresh start in the same world (each one's wish, who goes, the newcomers' price, the seat once a season, the colony limit raised by one, the kit, the colonies' record).");
        Console.WriteLine($"Checked {ArcTests.Run(root, Check)} things about personal stories (their pace, stages and lines).");
        Console.WriteLine($"Checked {VisitorWorkTests.Run(root, Check)} things about visitors doing what their letters say (work, roofs, the wall).");
        Console.WriteLine($"Checked {VisitorActsTests.Run(root, Check)} things about visitors and the colony's things (the instrument, fair game, the dead they carry, guest beds).");
        Console.WriteLine($"Checked {VisitorsMore2Tests.Run(root, Check)} things about visitors for what the colony keeps (the relic, the anima tree, kin, the gravship, books, regulars' lives).");
        Console.WriteLine($"Checked {CampLandTests.Run(root, Check)} things about camps that come for the land (the harvest, the sheaf in ten, the catch, the ruins, the run).");
        Console.WriteLine($"Checked {CampBuildTests.Run(root, Check)} things about camps that build (what is cleared, a bed each, rooms, every kind's layout, the kits, what they take, the day, packing, what they leave).");
        Console.WriteLine($"Checked {CampGrowTests.Run(root, Check)} things about camps that keep their own storage, clean their ground and grow over their stay (their goods onto their shelf, the mess they clean, the refuse left, how much and what each kind adds, where it goes, the kits' pieces from the player's mods).");
        Console.WriteLine($"Checked {CampStoreTests.Run(root, Check)} things about a camp's things kept out of the weather (the store by the stay and the age, the store tent a room, where it goes, what they brought back in their packs, the store taken home).");
        Console.WriteLine($"Checked {CampGatherTests.Run(root, Check)} things about camps that build what they lay out and gather what it needs (their own construction job, the trees they fell, the rock they mine and dress, when a piece is given up, played out hour by hour).");
        Console.WriteLine($"Checked {CampTimerTests.Run(root, Check)} things about the camps' own clock and diary.");
        Console.WriteLine($"Checked {CampCrowdTests.Run(root, Check)} things about camps side by side, bands against a camp and old camps' sites (the levels, the map's room, keeping apart, who attacks whom, how it ends, moving in, contested spots).");
        Console.WriteLine($"Checked {CampHarmTests.Run(root, Check)} things about what makes a camp go when harmed (real attacks only; beasts, insects and stray shots fought off while the camp stays).");
        Console.WriteLine($"Checked {CampWinterTests.Run(root, Check)} things about camps that come in the coldest winter (winter folk and the floor of the cold, the five kinds, their wardrobe by age and the mod pool, the ice fishers' holes, a night under the colony's roof).");
        Console.WriteLine($"Checked {CampWordsSaidTests.Run(root, Check)} things about the camps' words being said (each good turn in the kind's own words, each moment line where the code says it).");
        Console.WriteLine($"Checked {StoryChainTests.Run(root, Check)} things about story chains told from data and event variants (routes, endings, flags, answers).");
        Console.WriteLine($"Checked {HealthTests.Run(root, Check)} claims about convalescence and healers.");
        Console.WriteLine($"Checked {SettingsTests.Run(root, Check)} things about the settings window (every field on one page, presets, keys, sizes).");
        Console.WriteLine($"Checked {ImpactHintTests.Run(root, Check)} things about the hints in words under each answer (sizes, order, length, no numbers).");
        Console.WriteLine($"Checked {ImpactFlavourTests.Run(root, Check)} things about the flavour line under each answer (what it says, which way, no mechanics, length, variety).");
        Console.WriteLine($"Checked {AlmanacLayoutTests.Run(root, Check)} things about the Almanac's layout (columns, tables, text sizes).");
        Console.WriteLine($"Checked {LeaningTests.Run(Check)} things about leanings (how colonists are drawn to other ideoligions, and how fast).");
        Console.WriteLine($"Checked {PracticeTests.Run(Check)} things about practice (habits that grow from what colonists do, kept while lived).");
        Console.WriteLine($"Checked {BuildPriorityTests.Run(Check)} things about build priorities (the button's steps, what waits for what).");
        Console.WriteLine($"Checked {DecreeMathTests.Run(Check)} things about decrees (when many are hurt, needed and wanted decrees sooner, the work order in a clean sweep).");
        Console.WriteLine($"Checked {FamilyTests.Run(Check)} things about family beyond blood (by marriage, the family tree, where they are, reunions).");
        Console.WriteLine($"Checked {FamilyLifeTests.Run(Check)} things about the family's life together (couples, a child on the way, birthdays, names).");
        Console.WriteLine($"Checked {FamilyYearsTests.Run(Check)} things about families across the years (years asleep, generations in the line, ages the wrong way round, remarks).");
        Console.WriteLine($"Checked {StallCounterTests.Run(Check)} things about RimMarket's sales table, Rimfolk's way (prices as RimMarket keeps them, counts, how a price sells, how worn the weapons and apparel are).");
        Console.WriteLine($"Checked {VisitorTradeTests.Run(root, Check)} things about visitors and campers buying at the colony's stalls, and the drovers' milk.");
        Console.WriteLine($"Checked {KeepOutTests.Run(root, Check)} things about visitors keeping out of the colony's bedrooms and cold stores (a cold store by its cold and its food, a sleeping owner's room, who may go in, the way out, the save, the door hook, food brought out).");
        Console.WriteLine($"Checked {IdleHoursTests.Run(root, Check)} things about visitors' idle hours (what fits whom by the age, the hour, the weather and their ways, the colony's joy things free and of their age, the mod pool's games and targets, Hospitality's guests and their area, the spread over the colony, books, walks, pets, letters, training, archery, fishing, gear, games and songs of their own, the quieter night, the stints and the look at once, the reach, the words, the hook after the market's, the jobs, the setting).");
        Console.WriteLine($"Checked {TradeScreenTests.Run(root, Check)} things about the trade screen (the reserve kept of each good, food by days, the worse spares, the price against the usual, the order of the suggestions, the basket within both sides' silver, the sorts' defs, the hooks, Vanilla Trading Expanded and Trade Helper, the words).");
        Console.WriteLine($"Checked {TradeMarketTests.Run(root, Check)} things about the trade screen's market and the colony's trade record (the market value against the usual and its average, its 7 and 30 days' change, its 60 days' high and low, a notable move, what a trade does to the price by Vanilla Trading Expanded's rule, the marks' reasons, the record's caps and best prices, the hooks, the settings, the save, the words).");
        Console.WriteLine($"Checked {TradeWindowTests.Run(root, Check)} things about Rimfolk's own trade window (each side's grade from the usual price, the market and the record, the caps for need, the shares, the sorts and the kinds' groups, what a deal comes to, the best deals, the two lists side by side or as tabs at 1920, 1600, 1280 and the least with their columns, the rows' heights, the one-way counts, the chips, the kinds, the opening and the switch, the game's own prices, count limits and Accept, rows drawn from what was read, the setting, the words).");
        Console.WriteLine($"Checked {CallerTests.Run(root, Check)} things about visitors who come to do something (prices, cuts, their jobs and lines).");
        Console.WriteLine($"Checked {SetbackTests.Run(root, Check)} things about setbacks (when they come, how big, their settings and hints).");
        Console.WriteLine($"Checked {GoodLifeTests.Run(root, Check)} things about good things growing ordinary and the quiet troubles (the take-back, the line, the chance, the defs).");
        Console.WriteLine($"Checked {SmallMomentTests.Run(root, Check)} things about small letdowns and joys (the moment, what moves to the heart, every small mood's pile).");
        Console.WriteLine($"Checked {GoodHeartTests.Run(root, Check)} things about the heart's good side (the bands, filling and spending, the caps, the fade, the release, the setting, old saves, the words).");
        Console.WriteLine($"Checked {HeartFeltTests.Run(root, Check)} things about the heart, felt (the lasting weight, rest under strain, the two sides at once, weeks of play against the targets, the acts, lines, signs, bar line and messages, the settings and the save).");
        Console.WriteLine($"Checked {HeartMeterTests.Run(root, Check)} things about the heart's meters (the ticks and their labels, the layout at the tab's width and narrower, the trend, the day off beside them and its reasons, the colonist's button behind its setting, RimHUD's strain line fitted to its cell).");
        Console.WriteLine($"Checked {StoryGlanceTests.Run(root, Check)} things about the Story tab at a glance (who is a close friend or a rival and in what order, the portraits that fit, the trust meter, the rows from a narrow card to a wide window, what it shows and from what, the sections in their order and remembered, nothing lost, the words).");
        Console.WriteLine($"Checked {RoleClothesTests.Run(root, Check)} things about role clothes the colony can reach (each age's usual cost, off the usual path, dear for its age, a piece in or out of reach and what keeps it, the role's first draw, the dialog's order, the player's Inquisitor, the patches for the colony's ideoligions only, the mood's advice and button, the dialog editing the role as the game's editor does, the setting, the hint, the words).");
        Console.WriteLine($"Checked {YardTests.Run(Check)} things about where the colony gathers out of doors (terraces and seats, not the machinery).");
        Console.WriteLine($"Checked {CustomYearsTests.Run(root, Check)} things about customs kept year after year (their tags, lines that can come true, what's said at them).");
        Console.WriteLine($"Checked {OutcomeTests.Run(root, Check)} things about how answers are told (the risk's words, variants picked by tags, world situations' answers).");
        Console.WriteLine($"Checked {StrayBeastTests.Run(root, Check)} things about the neighbors' stray (really there, where the letter says, led home or kept).");
        Console.WriteLine($"Checked {ImmersionTests.Run(root, Check)} things about what colonists say and their small habits.");
        Console.WriteLine($"Checked {TogetherTests.Run(root, Check)} things about moments that need people together, and how speech shows.");
        Console.WriteLine($"Checked {ElectionTests.Run(root, Check)} things about elections on the map (the poll, the campaign, the hustings, the count, the planks).");
        Console.WriteLine($"Checked {SeatWorkTests.Run(root, Check)} things about the council's seats at their work, in its questions, halfway through a promise and at the meeting (the speaker's hour, the stores' count, the reeve's and the marshal's walks, the seat's voice and record, a promise raised halfway, any other business, the weight of office's hard call, the defs, the seams).");
        Console.WriteLine($"Checked {CouncilLifeTests.Run(root, Check)} things about colony life's variety, part 1 (a seat holder asking to step down, two wishes for one pile, the night watch and the welcome, after the vote, the one sent away, worn thin, the twenty-five everyday questions; the rules, the defs, the lines, the seams).");
        Console.WriteLine($"Checked {PeoplesTiesTests.Run(root, Check)} things about the peoples and their ties (the new head at the gate, a town's fortune on its people, ties bringing a people's own events and camps, kin hearing of their town's hard year, the neighbours for good at the colony's days, a feast's guests and their town's year, camps back with the world's news; the defs, the lines, the seams).");
        Console.WriteLine($"Checked {FairCouncilTests.Run(root, Check)} things about a fairer council (seats named by the age, elections on a record, life goals that last, decrees and groups that mean distinct things).");
        Console.WriteLine($"Checked {LettersPetitionsTests.Run(root, Check)} things about letters that arrive in days and bring something, and shared wants as one petition.");
        Console.WriteLine($"Checked {PeoplesScreenTests.Run(root, Check)} things about the peoples screen (the list's groups, sorts closest first, search and filters; regard, this season's trend, the web; the layout at both screens with the drawer shut and open; letters by occasion; what each act is for and costs; the seams).");
        Console.WriteLine($"Checked {PostTests.Run(root, Check)} things about the post (letters going with whoever is going their way, the regular post by the age and its pace, the mail coming in and the wait before a messenger, the range until radio: the land's cost, the range by age and means, the relay; the reach line, the words, the seams).");
        Console.WriteLine($"Checked {LetterFormTests.Run(root, Check, Environment.GetEnvironmentVariable("RIMFOLK_LETTERS_PRINT") == "1")} things about letters that read like letters (the form's rules: the salutation, closing and P.S. by tone, motive, age and people, the voice, schooling and strange voices; every pool's lines for every purpose, tone and speech; a cool, curt or businesslike letter never warm; each speech only for its writers; medieval English and the plain kept apart; the writers' kinds against the player's mods; outcomes under the letter; calls and words passed on not shaped as letters; whole letters; the seams).");
        Console.WriteLine($"Checked {LetterShapeTests.Run(root, Check, Environment.GetEnvironmentVariable("RIMFOLK_LETTERS_PRINT") == "1")} things about letters of many shapes (each shape only for the writers and situations it fits; the weights, Short and Long and storied, never the same shape twice running; the long pieces remembered across the game; paging and the card's first page; stories about the colony only from true facts, a raid on a town only from its record, else an old tale; medieval and modern never mixed; every shape in medieval, tribal and plain; the pools; whole letters of every shape; the seams).");
        Console.WriteLine($"Checked {LetterThreadTests.Run(root, Check, Environment.GetEnvironmentVariable("RIMFOLK_LETTERS_PRINT") == "1")} things about a correspondence that builds up (its stages by letters, time, regard, good turns and wrongs; cooling after a wrong, a broken word, a war or a fall in regard; names, nicknames and signatures; the threads raised, taken up and followed by what is true now; the running jokes; the pools; whole correspondences; the seams).");
        Console.WriteLine($"Checked {DiplomacyBalanceTests.Run(root, Check)} things about diplomacy's balance and realism (warnings only of a real threat to their town, recent or coming, each worth its own debt once a season; debts called in by their size and the people's means, once a season; the gates of matches, wards, truces they pay, gifts, help, a pen friend's favour and something brought; news heard kept in the history and on the people's page; an older save carried over; the seams).");
        Console.WriteLine($"Checked {DealingTests.Run(root, Check)} things about dealings with a whole people or town (each dealing's terms, what is open and why not, the answer by regard and ways, the road's days), pen friends, the world writing first and the chain of neighbours.");
        Console.WriteLine($"Checked {FellThroughTests.Run(root, Check)} things about answers that fell through in the player's save (the shearing, the sowing, the reasons told).");
        Console.WriteLine($"Checked {SaveWordsTests.Run(root, Check)} things about the words the player's save showed untrue (counts, sparks, wishes, the chronicle, the year's letter, the officers).");
        Console.WriteLine($"Checked {BanishTests.Run(root, Check)} things about banishment by the council (the trouble, a word first, banishment only if it goes on, who dislikes and who stands by, what the colony loses, every age, the player's own case).");
        Console.WriteLine($"Checked {ScribeTests.Run(root, Check)} things about saving and loading (a collection loaded into a local and read after loading comes back empty).");
        Console.WriteLine($"Checked {VarietyTwoTests.Run(root, Check)} things about event variety (the cold snap, blight, the good weapon, the animal left behind, the herd crossing, the region's blight and scarce medicine, woodcutters and herb-gatherers).");
        Console.WriteLine($"Checked {VarietyThreeTests.Run(root, Check)} things about world events and camps for variety (a war between neighbours, a cold year, a great work, a ban on drink, a great caravan, households on the move; stonecutters, shearers, beast-catchers, a teacher, wounded fighters).");
        Console.WriteLine($"Checked {VarietyDangersTests.Run(root, Check)} things about the third round of variety (eight questions, four events, six dangers on the map).");
        Console.WriteLine($"Checked {PeopleFourTests.Run(root, Check)} things about the colony's own people, the fourth round (twelve life goals, seven wishes, eight quirks, eight names, six deeds).");
        Console.WriteLine($"Checked {NeighboursFourTests.Run(root, Check)} things about the fourth round of neighbours (fourteen requests, seven callers at the gate, five callers told more ways, one draw for every mission).");
        Console.WriteLine($"Checked {HomeQuestsTests.Run(root, Check)} things about the six quests at home (their prisoner kept, a dispute judged, a wounded messenger, an outlaw on the colony's land, a lost keepsake, an animal tamed for them: the reward by the people's age, the days, the odds and what counts as done; their share of the one draw; every age's words; the game's own prisoner, insult, wounds, fight and taming; the outlaw in the harm budget; the dev actions).");
        Console.WriteLine($"Checked {HomeQuests2Tests.Run(root, Check)} things about the seven quests at home of round 2 (a young fighter trained, a piece for a wedding, a sick animal tended, a camp guarded for a night, seed kept cold, a book copied, musicians for a night: the reward, the days, the hours and the odds, and what counts as done; their share of the one draw; every age's words, plain; the game's own training, quality, illness, fight, cold, research bench and party; the dev actions).");
        Console.WriteLine($"Checked {QuestPlaceTests.Run(root, Check)} things about fewer quests out on the world map, their sites nearer home, Rimfolk's own timer besides the storyteller's and the events record (the rule on a sample of the player's own quests, the share and the mix it makes, the sites' range, the record's lines, window, cap, counts and held reasons, the middle way's pace, the settings, the words, the seams).");
        Console.WriteLine($"Checked {HomeQuests3Tests.Run(root, Check)} things about a cache in old ruins, the one away quest (only within three tiles and under one quest in ten; the reward by the people's age, the days by the distance, what counts as done; every age's old map; the game's own item stash site; the dev actions).");
        Console.WriteLine($"Checked {TogetherFourTests.Run(root, Check)} things about new moments of life together (between colonists, shared memories, the sick as a topic, group habits, dreams, back to it).");
        Console.WriteLine($"Checked {PokeWorldSoundsTests.Run(root, Check)} things about what PokéWorld's Pokémon sound like (an animal's voice by body, type and size, another mod's where it fits better, never more often, the setting).");
        Console.WriteLine($"Checked {PokeWorldShelvesTests.Run(root, Check)} things about PokéWorld's items on the shelves (each kind beside the game's own, the whole of a category taken or not, fridges, the shelves already built, the setting).");
        Console.WriteLine($"Checked {PokeWorldReviewTests.Run(root, Check)} things about PokéWorld reviewed against PokéWorld Updated (the wild ones, the slider, eight generations, every name read, the log, the shiny shown).");
        Console.WriteLine($"Checked {FreshCarcassTests.Run(root, Check)} things about the alert for fresh carcasses lying out (fresh, seen, unstored, nobody on it, an hour after).");
        Console.WriteLine($"Checked {HuntTests.Run(root, Check)} things about the colony's animals hunting for themselves (who hunts by kind, family, species and type, the food chain and the prey below it, when, the fed hunts, the alert, the seams).");
        Console.WriteLine($"Checked {BodyWhenItDiesTests.Run(root, Check)} things about taking a bleeding animal's body when it dies (the button, the order dropped and why, the outlook by the game's rules, the haul order, the kill's patch, the setting).");
        Console.WriteLine($"Checked {BiomeAnimalsTests.Run(root, Check)} things about a land whose wild animals the game can't read (repeats merged, missing defs left out, the log's line, every reading through one helper).");
        Console.WriteLine($"Checked {MagicRescueTests.Run(root, Check)} things about A RimWorld of Magic's patches under Harmony 3 (applied in HugsLib's place one at a time, the two refused ones run by Rimfolk).");
        Console.WriteLine($"Checked {BallroomTests.Run(root, Check)} things about VFE Empire's ballroom only where the room is for music (a temple and a dining room keep their names, a drum alone makes none, the setting).");
        Console.WriteLine($"Checked {GodWordsTests.Run(root, Check)} things about everything from a god told at once (a message as it happens, the camera first, the mood saying what was seen and whose doing they hold it was, the book's full stops).");
        Console.WriteLine($"Checked {BreweryKitchenTests.Run(root, Check)} things about the brewery at home in the kitchen (cooking benches, the kitchen kept a kitchen, the speed, the setting).");
        Console.WriteLine($"Checked {MadeForWearTests.Run(root, Check)} things about a piece made for someone with Nice Inventory Tab (kept out of the crafter's pocket, put on when back near the base).");
        Console.WriteLine($"Checked {JobGuardTests.Run(root, Check)} things about jobs of no kind (every def list marked, the guard and the mending at load).");
        Console.WriteLine($"Checked {WalkFacingTests.Run(root, Check)} things about pawns turning to the way they walk (no toil of Rimfolk's that handles its facing starts a walk, the five that did, the safety net on the rotation tracker, the facing of a step).");
        Console.WriteLine($"Checked {MaterialChoiceTests.Run(root, Check)} things about choosing the material when ordering a piece from Nice Inventory Tab's gear tab (which materials are offered and in what order, the counts, the bill allowing only the one chosen, the mod's own way kept).");
        Console.WriteLine($"Checked {RoomUseTests.Run(root, Check)} things about rooms judged by what is in them (a room with dining tables is a dining room, one with games a rec room, whatever the game shows; the one it names first; every place that means them).");
        Console.WriteLine($"Checked {HeartDayOffMoodTests.Run(root, Check)} things about a day off's mood (situational, +6, only while it runs).");
        Console.WriteLine($"Checked {GuestGroupBedsTests.Run(root, Check)} things about Hospitality's guest groups fitting the guest beds (about as many guests as free beds, one or two more now and then, the rest walking past, Hospitality's own rule with no bed at all).");
        Console.WriteLine($"Checked {FieldReportTests.Run(root, Check)} things about the player's reports (a downed beast isn't a nemesis yet; food left out for a beast goes to the beast, never to a courier).");
        Console.WriteLine($"Checked {HudTemperatureTests.Run(root, Check)} things about the vitals' outdoor temperature in colour (the bands around the human comfort range, in order and agreeing with the row's orange and red, the scale's colours, the colonists as dressed, the words).");
        Console.WriteLine($"Checked {InvitedGuestsTests.Run(root, Check)} things about invited visitors as Hospitality's guests (who is invited, the stay's length and who ends it, who leads where they keep, when they're handed over, Hospitality's own way by name, each invited arrival with Rimfolk's own group as the fallback, the feast and the envoy on top, what stays Rimfolk's own, the setting).");
        Console.WriteLine($"Checked {TemperatureScaleTests.Run(root, Check)} things about the temperature in colour (deep blue to white to deep red by the colonists' comfort, smooth and readable on every ground, the game's readout and the vitals on the one scale, the setting, the seams).");
        Console.WriteLine($"Checked {DietMealsTests.Run(root, Check)} things about vegetarian and carnivore simple meals (simple meals in every way, their bills, the game's own foods and benches, their tint, older saves).");
        Console.WriteLine($"Checked {MealWorthTests.Run(root, Check)} things about the days of food as the meals the stores would make (a recipe's gain, an ingredient's best, the cap, what counts and what doesn't, the player's foods, Food Alert by name, its own count kept, the tooltip's line, Rimfolk's own days of food).");
        Console.WriteLine($"Checked {SmallAsksTests.Run(root, Check)} things about the small asks (builders leave trees to the cutters, the medics' medicine, ratings on Deep Storage's contents).");
        Console.WriteLine($"Checked {GodsTests.Run(root, Check)} things about the gods (the pure rules of favor, natures, kinds, ties and how real they are; the fifteen as defs with their names, lore, lines, stories and ties; who reveres whom; their hands in the game's events; stories in pieces, who believes and what a believer takes it for; the colony's own book; the unseen rule; the words, swearing by a god, the letters, the seams).");
        Console.WriteLine($"Checked {GodBookTests.Run(root, Check)} things about the Gods' book as a holy book (which verses it keeps and which line a teller tells next; a chapter's parts, numbered verses, disputes side by side, a tale's gaps, silence and torn pages, nothing unearned; every verse said as someone's, names by people and age; the defs' lines; each part fed from something that happened; the page).");
        Console.WriteLine($"Checked {WorshipTests.Run(root, Check)} things about worship of the gods (places and offerings, the fates of an offering at each step, prayer, answers and crises of faith, festivals, vows, the priest and the council, dreams, scoffers, RimWorld of Magic's mana, a god's own worship def, the defs, the words and the seams).");
        Console.WriteLine($"Checked {ColonyLifeTests.Run(root, Check)} things about colony life's integrations, part 2 (a place for the group, the wished-for thing tried out, a wish talked up, an ambition reached seen on the map and kept on the calendar, Vanilla Aspirations Expanded's aims, the year's first supper, the year read aloud: the rules, the defs, the words, the seams).");
        Console.WriteLine($"Checked {LastVarietyTests.Run(root, Check)} things about the content update's last variety items (a day off for a friend: who asks, for whom, when it is met, kept apart from worn thin and the step-down question, the worn one not told of a lapse; the colony's names for its places: what names a place, its size, how many, how a name fades, the gods unseen, the lines said aloud, the letters, the seams; the room plans from the player's mods, each with its mod and every name an active one).");
        Console.WriteLine($"Checked {LifeVarietyTests.Run(root, Check)} things about colony life's variety, part 2 (coming of age's four more paths, a toy for the little one, three ambitions of the colony's people, the other seats' life goals, marks, deeds and names of the colony's own life, the pastimes' group habits, the council's seasons in talk, the giving day, the elders' day, twelve events and six stories: the rules, the defs, the words, the seams).");
        Console.WriteLine($"Checked {GodsUnderstoodTests.Run(root, Check)} things about the gods made understandable (a stored work of art given, words for every gift, a small mood for a prayer and a gift; each god's sign in every age's form, in the book and on a card that names it; each chapter's plain line; shrines made clear).");
        Console.WriteLine($"Checked {GodsOwnTests.Run(root, Check)} things about the gods each their own (each god's own presence: its names, its words, one effect of its own and its sizes, its length, its weather and sky, its show on the map and its hooks; each god's own way of taking an offering, its hour, its words and the next day's notice; Bellwether's and Ennu's own signs; how a god plugs in).");
        Console.WriteLine($"Checked {WorldHomeTests.Run(root, Check)} things about the world brought home (world events in the peoples' own ways, the quests and storylines they make likelier and name, the road's news at the mailbag, the quests and camps the colony's name draws, encounters and council questions of a world event's season, the great events in the colony's book).");
        Console.WriteLine($"Checked {WorldVarietyTests.Run(root, Check)} things about the world's variety (two scarcities, a season of games and its games day, a pardon, six more world events in every age's form and the peoples' own ways, the peoples' own encounters, beekeepers, mushroom pickers and six more camps, a stud visit, feast hopes by people and the singing: the rules, the defs, the words, the seams).");
        Console.WriteLine($"Checked {RegionYearsTests.Run(root, Check)} things about the region's years and the camps (traders' prices in a town's hard and good years, the hamlet's hard seasons by the region's, the raiders' camp's scouts, runaway and smoke, other peoples' hurt in the colony's beds, a call to arms answered from home, the camps' beasts and goods from the player's mods: the rules, the defs, the words, the seams).");
        Console.WriteLine($"Checked {GodsAmongTests.Run(root, Check)} things about the gods among the colony's people and the world (a vowed pilgrimage that walks out, Murmur and the fishers, Ducat and what the colony owes, the keeper at work, the raiders' gods at the wall, the dead's own god at the grave, named seasons taken for a god's doing, a shrine room for each god, midwinter with Vanilla Christmas Expanded).");
        Console.WriteLine($"Checked {PawnGodsTests.Run(root, Check)} things about each colonist's own gods (what draws them and never their kin, how belief grows and fades, dread, being won over, whom they turn to, each god's small rite, rival devotees, the moods, the words on the Culture tab and in the book, the seams, saved and small).");
        Console.WriteLine($"Checked {SaintsTests.Run(root, Check)} things about the saints (a faith's deities read as its saints or its damned and the god each is tied to, a fallen colonist named a saint and never their kin, their places, their day and their relic, the words of every age, the ideoligion only read, the unseen gods, saved and small).");
        Console.WriteLine($"Checked {OwnHappeningsTests.Run(root, Check)} things about each god's own happenings, batch 1 (Hollin's roots, dryads' word, green walk and old tree; Smoulder's bargain at the shaft, proper name, heat from below, stretching dream and burn; Bellwether's road, horn child, wounded thrumbo and last of its kind; Morel's mourner, ring, threads and breath; Ennu's small tests, tales, bowl and kindest; Pip's machine that won't stop, message to the stars, turret and sulk; Cirrus's star for watchers, wrong-way star dream, aurora and dry thunder: the pace, the rules, the cards, the words and the seams).");
        Console.WriteLine($"Checked {MogTests.Run(root, Check)} things about Tamiu, Mog remade as the cat who keeps the dead (her riddle at the threshold and how often an answer is wrong, the cuff of the paw, a new grave kept by her keeper or a cat, the wrapped dead standing guard, her name, plain line, ties and stories, her great cat and her look, her own omens and presence, the card, every age's words, the seams).");
        Console.WriteLine($"Checked {OldPowersTests.Run(root, Check)} things about the old powers' own strange happenings (the seer of the season, everything facing one way, the humming stone, the sealed scroll, the casters lit up, the wandering enchanter, the thing under the ground, the dead on the road, the pilgrims passing, another sky, the animal that spoke, a god going by and its presence after, the pale wolves, the eyes in the dark: their pace and the ways' lever, what calls each and how each plays out, the lines and words, every age, the unseen gods, the harm budget, the seams and the player's mods).");
        Console.WriteLine($"Checked {OwnHappeningsSevenTests.Run(root, Check)} things about each god's own happenings, the second seven (Hush's word in the frost, vigil, walk round the edge and frost on a grave; the dark's beasts keeping away, its drift and the hollow ear; Helios looking back, the first fruit and the sun's return; Selene's morning card, her face in the water, the watch and the dark face; Murmur sung to, the water giving back and the frogs; Ducat's trail, open purse and beetle; Tamiu's cat at the threshold and by the lost dead; their pace, lines, words, seams and mods).");
        Console.WriteLine($"Checked {GodsBetweenTests.Run(root, Check)} things about the gods between the colony's people (two or more happenings of each god's that set its people toward or against each other: their pace, who stands where and how each ends between two, each played out on the map with its card in three wordings, its book line, its spoken lines and its dev action, the unseen gods, no harm, saved small; and every older happening card in three wordings).");
        Console.WriteLine($"Checked {GodsVarietyTests.Run(root, Check)} things about the gods' variety (four more vows kept for a season, the gods' rarest gifts from the player's mods, the rest of the player's xenotypes drawn to a god, more council questions of faith, telling the bees: the rules, the defs, the words, the seams, the player's mods by name).");
        Console.WriteLine($"Checked {LandLifeTests.Run(root, Check)} things about the land and its life (a work party after every disaster and the annals' count, the advisor remembering last winter, the herd's autumn count and its question, the colony's animals at the line, the lines in today's weather, a cup for the sick: the rules, the defs, the words, the player's mods, the seams).");
        Console.WriteLine($"Checked {GodsIntegrationTests.Run(root, Check)} things about the gods' integrations, part 1 (each god's festival kept as its words say, sacred kinds for every god from the player's animals, a god's beast at home, the beast that stays and the legendaries taken for a god's, the gods, the beasts and the land in the colony's art: the rules, the defs, the words, the unseen gods, the seams).");
        Console.WriteLine($"Checked {GodTouchTests.Run(root, Check)} things about the gods' touch (the moods and the heart by belief, each god's own effects small, notable and great and how often each comes, the same occurrence not soon again, the other gods' turn, an offering taken plainly once a month, the looks, the words, the seams, no harm).");
        Console.WriteLine($"Checked {GodMarkTests.Run(root, Check)} things about a god's mark worth having (the marks table, no stone chunk or slag left, the worth of each mark of goods by the colony's age with the game's prices and the player's meals, how many of each, the weapon's age and the kill's size, the wait and the most a year, every name in the player's active mods with the game's own last, the words that say what was left, the seams).");
        Console.WriteLine($"Checked {StorylineTests.Run(root, Check)} things about storylines, the frame and round 1 (the pace, one at a time and a second only after a season; each storyline's rules a class of its own, found by the frame; every storyline's parts and outcomes leading on, a few days to two weeks apart, the long waits quiet; the plain ending when their people are gone; the factor's goods, the beast coming down the valley and the children from the burned village: the numbers, each played out to its ending; the parts' events and words, the cards and their answers, the endings, plain words, the seams).");
        Console.WriteLine($"Checked {StorylineTests2.Run(root, Check)} things about storylines, round 2 (the sickness in the next town, the strayed herd, the pilgrims' relic and two towns' quarrel: their branches and numbers, each played out to its ending; the cards and their answers; the game's own illness caught through the harm and illness budgets; the herd from the player's mods, led out of its pens; the relic, the theft and the camp only within three tiles; the two peoples' relations with a reason; the dev actions and spoken lines).");
        Console.WriteLine($"Checked {StorylineTests3.Run(root, Check)} things about storylines, round 3 (a dream of the gods, raiders settling nearby, the town's well ran dry, the vault's sealed case and the lost founder's grave: their branches and numbers, each played out to its ending; the gods unseen in the dream, the god named only as the colony knows it; the raids and the machine in the case within the harm budget; the one away part only within three tiles; the lent hand kept in the world and brought home; the grave's search and yearly visits; the card, the dev actions and the spoken lines).");
        Console.WriteLine($"Checked {RevelTests.Run(root, Check)} things about Revel, the Open Cup, the fifteenth god (his eight happenings and their pace; the god in a cup followed through the game's own stacks, what it does, good two times in three, and what the one who took it believes; his def, worship, sign, presence, touch, ways, belief, saints and words; the harm only the game's own; every age from the whole of the player's mods).");
        Console.WriteLine($"Checked {OfferingGiftTests.Run(root, Check)} things about gifts worth what they cost (the favour growing with the worth, what is precious and never taken unasked, the ask and its answers, a gift leaning what follows, the return in kind, the book's gifts and the keeper's reading of each god's temper, the words).");
        Console.WriteLine($"Checked {GodWorldTests.Run(root, Check)} things about the gods in the world (how often each thing comes by how real the gods are, what letters tell of gods and the slight, shared gods, holy wars and envoys, holy places, pilgrims and the seer, each god's kindness and anger in its own shape, dreams, gifts and their prices with A RimWorld of Magic and Vanilla Psycasts Expanded, the rival's dream, quarrels in the weather and stories at supper, the Hunger, the nine's ways, the unseen gods in the words, the defs, the lines, the seams).");
        Console.WriteLine($"Checked {YearFourTests.Run(root, Check)} things about the council and the colony's year, fourth round (ten questions, four customs, five decrees, seven advisor checks).");
        Console.WriteLine($"Checked {LandingTests.Run(root, Check)} things about choosing another landing site (when it is offered, who comes, the starting kit followed and never counted larger, the map's size and seed, the same settlement, the words).");
        Console.WriteLine($"Checked {VendettaTests.Run(root, Check)} things about a vendetta passed on at its avenger's death (whoever was closest, by how close they really were, never blood kin first; noted at the death; the words).");
        Console.WriteLine($"Checked {PersonaTests.Run(root, Check)} things about characters (nature, marks, drift, words, likeness).");
        Console.WriteLine($"Checked {FaithTests.Run(root, Check)} things about faith in the colony (devout, wavering, swaying, a split colony).");
        Console.WriteLine($"Checked {FaithPeopleTests.Run(root, Check)} things about faith among the people (talks that sway, crises, views beside certainty).");
        Console.WriteLine($"Checked {FaithCouncilTests.Run(root, Check)} things about faith and the council (evenings of faith, the wish, the decree, faiths at odds).");
        Console.WriteLine($"Checked {TalkTests.Run(root, Check)} things about conversations (topics, how a talk goes, persuasion, the lines in turn).");
        Console.WriteLine($"Checked {ColonyLifeTextTests.Run(root, Check)} things about colony life's text variety (journals of the council's life, teasing and shared memories, the thinnest decrees' voices, the answers to wishes, the social log's council talk and gossip, social events, the seats' first words and the year's last; each pool's count, its people and values, plain words, one sentence aloud).");
        Console.WriteLine($"Checked {MarkTests.Run(root, Check)} things about marks (choosing by nature, the limits, soft factors, the defs).");
        Console.WriteLine($"Checked {GroupTests.Run(root, Check)} things about groups (forming, roles, cohesion, splits and merges, newcomers, rivalries).");
        Console.WriteLine($"Checked {ChemistryTests.Run(root, Check)} things about how two colonists get on (not everyone ends up friends).");
        Console.WriteLine($"Checked {BondsTests.Run(root, Check)} things about how bonds come about (knowing each other, limits, comrades, grudges, seats).");
        Console.WriteLine($"Checked {ReputationTests.Run(root, Check)} things about gossip and reputation (slants, belief, fading, caps, the deeds).");
        Console.WriteLine($"Checked {TraitChangeTests.Run(root, Check)} things about traits that change (steps, limits, absorbing, conflicts, the rules).");
        Console.WriteLine($"Checked {TraitGainTests.Run(root, Check)} things about traits that fit a life (which gains are looked at, who gave them, the setting, how someone fights by the past year, the brawler's reading, the words).");
        Console.WriteLine($"Checked {CouncilUiTests.Run(root, Check)} things about the council window (This week, the tables, page links, shortcuts).");
        Console.WriteLine($"Checked {PagesTests.Run(root, Check)} things about Rimfolk's four windows (which page is where, views and modes, old addresses, each view's \"?\", the view header, the table beside the drawer, the buttons, the world's history list, the world events above the letters).");
        Console.WriteLine($"Checked {CardsTests.Run(root, Check)} things about names that lead somewhere (things, links and their layout, no marker in the game's text, the way back, cards' slots, the drawer's place).");
        Console.WriteLine($"Checked {RegionViewsTests.Run(root, Check)} things about the region in four views (six lenses, their marks, lines and lists, the views' parts).");
Console.WriteLine($"Checked {LayoutTests.Run(Check)} things about Rimfolk's windows across screens (standard and large, the tabs and the corner, the drawer, the region map).");
Console.WriteLine($"Checked {OneLookTests.Run(root, Check)} things about one look (two levels of previews and where they go, the defense window, names in the inspect tabs, the window size).");
Console.WriteLine($"Checked {LookTests.Run(root, Check)} things about one look across every window (the tokens and no colour of a page's own, the grid, the components, names as links in the panels and the council's pages).");
Console.WriteLine($"Checked {RimfolkLookTests.Run(root, Check)} things about Rimfolk's own look (the frame on every screen, the remembered places, text contrast, the kit's shapes, the layouts from the least window to a large one, the seams).");
Console.WriteLine($"Checked {RimfolkLookStageTwoTests.Run(root, Check)} things about Rimfolk's own look, stage 2 (one floating window of the four at a time, every window's key and least size, the layouts as windows grow, every window framed, the kit's controls, the seams).");
Console.WriteLine($"Checked {EventCardTests.Run(root, Check)} things about Rimfolk's event cards (the kind of every letter Rimfolk sends, what each option becomes on the card, closing without an answer, what the council leans to, the layout from the least to 4K made large, the plain letters kept, the seams).");
Console.WriteLine($"Checked {HudLookTests.Run(root, Check)} things about the on-screen panels in Rimfolk's look (text at 4.5:1 on the card over the map, the cards starting clear of one another, a colonist's row at every scale, the bars, the clock, the classic kept, nothing made while drawing, the seams).");
Console.WriteLine($"Checked {ColonistCardTests.Run(root, Check)} things about the colonist card (its columns from the least to 4K, which part goes where, built rarely, the arrows past cards already open, a second card beside the first, the skills' bars and best, the worn pieces' slots, dressed for the season, the foot, every colonist's card opening it, several at once, the ways in that leave the game's clicks alone, nothing made while drawn, the settings and words).");
Console.WriteLine($"Checked {FaceEngineTests.Run(root, Check)} things about the portraits (framed by the head: a child, a grown-up and a big race alike, the round portraits as before for a grown-up; their colour behind them and the name band's words; the size and its drag; the bust bigger and centred; where the large one stands at the inspect pane and the gizmos on every screen, hidden while a tab is open; the seams).");
Console.WriteLine($"Checked {FacePoseTests.Run(root, Check)} things about the portraits, phase 2 (the pose by who they are and how they are, the strongest first and kept steady; where the head sits for each, small, mirrored in the side views; two facing each other; the breath and the sway, the large portraits front-on; the test of a head drawn apart; the dead's grey; the seams).");
Console.WriteLine($"Checked {PortraitLibraryTests.Run(root, Check)} things about the portrait library (a def per picture, its words, colours and errors; a pawn's looks from the game's words, babies and toddlers among them; the matcher: the kind first, sex and age, the distance, marks at the first pick, two alike people apart, a picture kept for good and a child's next stage; the views of a whole picture for each place, posed and always as painted (never mirrored), the tall tile showing as much as fits; the seams: a source the face engine asks first, nothing shipped; the matcher's table).");
Console.WriteLine($"Checked {PortraitStageTests.Run(root, Check)} things about the painted library in the game (the head measured from a cut-out, the large portrait at the picture's shape showing all of it, the body solid to its foot, the pictures scaled and edged, day and night; pins to colonists, the closest, the little ones' pictures, choosing another; the backdrop by the room's kind, the age, what is in it, the land, the fallbacks, a stable pick; softening, the line round the person, the light's tint; loaded on demand and cached; the settings; the cost timed).");
Console.WriteLine($"Checked {PortraitLookTests.Run(root, Check)} things about the portraits, phase 5 (a pawn's looks from traits with and without degrees, genes, hediffs and body; a picture's looks and work only for those who have them, a special look only its own picture; work from backstories and skills; who may share a face (the player's own, notables, strangers never seen together, special looks); what the library lacks merged, kept in the save and capped; what the large portrait draws; the starter list against the player's mods; the seams).");
Console.WriteLine($"Checked {PortraitLifeTests.Run(root, Check)} things about the portraits, phase 6 (the layers moved by the mouse and eased, never an edge, the body on the bottom edge; a backdrop cut into slices by its depth; which expression shows when, held and faded, and the blinks; the news from the memories; the weather and the fire's flicker; a picture's expressions and a backdrop's depth map in the records; the settings and seams; the slicing timed).");
Console.WriteLine($"Checked {PortraitDeleteTests.Run(root, Check)} things about deleting a painted picture for good (its records taken out of records.xml and the rest kept as it was; its files, its expressions and a backdrop's depth map, never another record's; the bin's names; deleted.csv written and read, Excel's too; trying again; the whole deletion on a library of its own, nothing changed where a file can't be written; the setting, the words and the seams in the mod and the scripts).");
Console.WriteLine($"Checked {PortraitMatchTests.Run(root, Check)} things about the portraits' hard rules and keeping a picture for training (their own age band only, a kept picture through its stage; the skin's eight tones by lightness, the game's nine melanin skins against the painter's palette, a skin no human grows by its colour; a bionic arm as a mark, read from any added part on an arm, a shoulder or a hand; training.csv written and read, the copy on a library of its own, nothing changed where a file can't be written; the words and the seams).");
Console.WriteLine($"Checked {PortraitAboutTests.Run(root, Check)} things about \"About this picture\" and the variants the game wants (the distance in its parts summing to the matcher's, the hard rules one by one; a mark variant's record with its side, joined to its picture's face and shown for whoever has the mark on that side; the variants wanted, done once made, their instructions and files; the list written and read; the corrections' lines, corrections.csv and records.xml written on a library of its own, the game's own lines replaced rather than added and taken again when the library is read; a variant deleted with its own; the words and the seams).");
Console.WriteLine($"Checked {PortraitEffectsTests.Run(root, Check)} things about what a person goes through on their portraits (each condition's strength, the dead none; coming and going softly, the pulse, the shake; the textures' shapes; the setting, read from the game twice a second at most, where they are laid; the library read again when a game starts, the shortcuts to the settings; the painted portrait on the starting pawns' page, a trial kept when the game starts).");
Console.WriteLine($"Checked {PortraitConditionTests.Run(root, Check)} things about the painted conditions and the people list (the eleven conditions as Rimfolk Studio names them, a list of their own, when each holds, the most serious shown and held a few seconds, the drawn effect toned down over it, wanted for the colony's own with the wording left to the Studio; people.csv: what a picture does not show, what changed and since when, the list written and read, its columns in the handover).");
Console.WriteLine($"Checked {Round2Tests.Run(root, Check)} things about the content update's second round, its storyteller events and council questions (dusk, the night's cold at its own rate, the den opening in spring, a day's growth for a watered field, the bad air by the budget's scale, the truthful at the ordeal; each event a Rimfolk event whose answers play out, its age forms, no god named and no countdown on the card; what each keeps on the map one of OnMapTimed's, the walled den and the late feast things on their way, no new saved collection; every hurt through the budget and named before the answer; the council questions' workers, the new age once for each age; the keyed words; the mods' defs by name from the player's active mods).");
Console.WriteLine($"Checked {Round3CouncilTests.Run(root, Check)} things about the content round's third set of council questions (the light sleeper, a grave for an animal, what the insects left, the picking day, the hungry gap, a friend among the visitors, a verse of our own, the forgetting, the crying in the night, after the tantrum, the scoffer's grave, the table without meat: their rules, workers, answers played out on the map, age forms, no countdowns, plain words on the messages, the defs read by name from the player's active mods, no saved collection).");
Console.WriteLine($"Checked {Round4LivesTests.Run(root, Check)} things about the content round's fourth part, the colonists' own lives (a trade of their own, the wager, the old one's tales, the first winter, work friends, friends over the hills, a promise in the dark, at the healer's side; something new at the bench, an old friend, read to, the harvest before the frost, a snow day, a word at the grave, the visitors, an hour at the shrine; four life goals and four ambitions: their rules, workers, play-outs on the map, age forms, no countdowns, the gods as the colonist holds them, the defs read by name from the player's active mods, nothing saved and nobody hurt).");
Console.WriteLine($"Checked {Round5TogetherTests.Run(root, Check)} things about the content round's fifth part, the colony's people together (the spring sowing, a summer evening, two old hands in winter, the newcomer's way, a game that got heated, made up over a meal, a child's question about the dead, old and small hands; six shared memories and their talk; six quirks with their journal lines, dreams and words over the head: their rules, the four scenes read from the map, every age, plain words and no countdowns, no god, the defs read by name from the player's active mods, nothing saved and nobody hurt).");
Console.WriteLine($"Checked {PortraitEarsTests.Run(root, Check)} things about pointed ears in the pictures (the catalogue's human-looking kinds, never on someone who looks human without them, free for a fantasy race).");
Console.WriteLine($"Checked {GodPlacesTests.Run(root, Check)} things about the gods' places and their rites (who may have one and how many, what suits, upkeep, how a rite goes and what each outcome brings, the week's service, pilgrims, oaths, keepsakes, and the hooks).");
Console.WriteLine($"Checked {GodsBetweenFaithTests.Run(root, Check)} things about the gods between the colony's people, round 7 (fourteen more, most of whichever god their people hold: their rules, how each plays out on the map, the unseen gods, every age, and their words).");
Console.WriteLine($"Checked {Round3EventsGodsTests.Run(root, Check)} things about the content round 3 (eight map events: the mast year, a snake in the woodpile, snow on the roof, the way across the marsh, the cold room under the rock, seals at the fishing ground, dinner in the field, clothes worn through; each a Rimfolk event whose answers play out, its age forms, no god named and no countdown on the card, every hurt through the budget and named before the answer; six happenings of the gods on the land after every older one, each its own god's, on the gods' pace, named only where the colony is sure, a dev action each, saved and small; the mods' defs by name from the player's active mods).");
Console.WriteLine($"Checked {Round4CampsEventsTests.Run(root, Check)} things about the content round 4, its camps and map events (woodcarvers and a carving of a colonist, fire-watchers who beat out fires and cut a firebreak, wildfowlers and their flock, snow-carvers' figures, cheesemakers, instrument-makers who play theirs and sell one; crows on the new field, meltwater in the deep rooms, midges at dusk, what the storm threw up, ice on the paths, the old tree by the house, stones in the field, washing day: their rules, workers, answers played out on the map, age forms, no god named and no countdown, every hurt through the budget and named, the mods' defs by name from the player's active mods, no saved collection).");
Console.WriteLine($"Checked {ReviewRounds2to4Tests.Run(root, Check)} things found in the review of content rounds 2 to 4 (the ordeal only at its gathering, the clothes from the stores only for those who can walk there, an offering taken only where it lies, the carved stone on clear ground, the one who hid not left on the land, the storm's leavings let go, a beast's madness in the budget, the arrest only by one up to it, the caches of one game).");
Console.WriteLine($"Checked {ReviewRound5Tests.Run(root, Check)} things found in the review of content round 5 (a mission's kind never one of its forms' tags, so the round-up's autumn words stay in autumn and the bell's words with the bell; cloth or leather counting the leathers and wools in the stores; the merchants' order never for mortar shells).");
Console.WriteLine($"Checked {ReviewEventsCouncilTests.Run(root, Check)} things found in the review of the map events and the council's questions (the Bell's grave-garden named; a helper chosen for their skill trained by the work; words that promised a mood, a forgiven debt, a sleepless night, a bowl of stew or a day at the builders' side now kept; two answers added where a question had only weak ones).");
Console.WriteLine($"Checked {CreaturePortraitTests.Run(root, Check)} things about the painted pictures of animals and creatures (their records in records.xml, their own list; which may stand for a creature by its kind, age and sex; the pick kept steady and shared evenly, a new picture taking over little; only the large portrait shows them; chosen by hand kept in the save; deleted for good; noted as missing).");
Console.WriteLine($"Checked {Round2CampsWorldTests.Run(root, Check)} things about the content round's camps and world events (the diggers' share and their night at the graves, a herd kept apart, the stone-raisers' stone by age, smugglers by night, novices' tales, the lord's named beast; a god put away, the dancing sickness, the restless dead, bad coin, a rising, two claims on the valley).");
Console.WriteLine($"Checked {Round3CampsWorldTests.Run(root, Check)} things about the content round's third part, its camps and world events (rain-callers and their fee if it rains, dyers and the colour that stays, witch-finders' questioning, rag-and-bone men, gamblers' evenings, dog-breeders; a mine fallen in, the fouled wells, an expedition, a ransom, the year of the rats, a new way spread).");
Console.WriteLine($"Checked {Round4CouncilWorldTests.Run(root, Check)} things about the content round's fourth part, its council questions and world events (the stone by the walls, the night owl, the seat while its holder is away, too hard on one, the visiting master, the cold cell, a rest for a slave, a bed for the animal, the dry grass by the walls, words before supper; the warm springs, the gift road, the timber rafts, the beacon fires, the arms sold off, the missing caravan: their rules, workers, answers played out on the map, age forms, no countdowns, no god named, the defs read by name from the player's active mods, no saved collection).");
Console.WriteLine($"Checked {Round5AwayTests.Run(root, Check)} things about the content round's fifth part, the colony out in the world (hands for the round-up, carvings for their hall or their house of prayer, an order from their merchants, a cook for their feast day, a captive walked home, a bell for their watch; the trader's scales, a visitor's grace, a wild animal in the weather, a forester's eye, a visitor at the loom, snow glare, sound rock, where the land ends: their rules, frames and workers, every people's age and the Empire's, an ending for every way each can end, the play-outs on the map, the one risk through the harm budget, no countdowns, no god named, the defs read by name from the player's active mods, nothing saved).");
Console.WriteLine($"Checked {ReviewCampsWorldTests.Run(root, Check)} things found in the review of the camps and the world (a camp pays the silver its answer says, with a trader or without; goods the colony bought never lost when the carry is let go, nor a load's price when the road post is given up; charity a camp's people remember worth a little goodwill; offered work done on the map; the run's catch put by; the thin ones' missing choice).");
Console.WriteLine($"Checked {LogFixTests.Run(root, Check)} things about what the player's log showed (each people of Rimfolk's names its leader, an older world mended when it loads; the bed rest, the heart's tooltip and the deeds only in play).");
Console.WriteLine($"Checked {InboxTests.Run(root, Check)} things about one inbox and search (the sections, the one count, the rows' order, steps never a time left, following, the search, the corner).");
        Console.WriteLine($"Checked {ModsTests.Run(root, Check)} things about the player's other mods (their names, people who change).");
        Console.WriteLine($"Checked {PerfTests.Run(root, Check)} things about the caches that keep Rimfolk light (lines, facts, slices).");
        Console.WriteLine($"Checked {PassClockTests.Run(root, Check)} things about Rimfolk's clock (hours and days by game ticks, the worst run, the table, every pass timed).");
        Console.WriteLine($"Checked {TellTests.Run(root, Check)} things about the teller (the colony's day, a busy day, the same thing once, the evening, kinds by folder, what stays direct).");
        Console.WriteLine($"Checked {StageTests.Run(root, Check)} things about the colony's pace (the week's room, the wait, the floor, calendar days together, one custom a season, toasts at the next gathering).");
        Console.WriteLine($"Checked {FestiveYearTests.Run(root, Check)} things about one festive year (customs on the calendar, one tradition rule, an older save's counts, one feast engine).");
        Console.WriteLine($"Checked {HistoryTests.Run(root, Check)} things about the world's history (kinds, indexes, a run in a day, folding by season, bounds, the chronicle as its view, an older save's list taken in once, places of world events).");
        Console.WriteLine($"Checked {OneRecordTests.Run(root, Check)} things about one record (the chronicle as the history's view, every question's answer and what came of it, the year told once, less noise).");
        Console.WriteLine($"Checked {OneNameTests.Run(root, Check)} things about one name (a colonist's one slow \"known as\", never back and forth; the colony's one \"known for\", its card and one sentence when it changes; an older save's names held, nothing told on load).");
        Console.WriteLine($"Checked {WorldMechanicsTests.Run(root, Check)} things about other mods' world mechanics and the ages (the same era tags, every feature's form in every age, what the history keeps, a battle decided, no mod named in the core).");
        Console.WriteLine($"Checked {RegionTests.Run(root, Check)} things about the region (the towns in detail, remoteness, fortunes and what moves them, new towns, the bounds, the two passes).");
        Console.WriteLine($"Checked {TravelTests.Run(root, Check)} things about travelers to the remote (the rates by remoteness, the land's reasons, far news and its bounds, a quarrel's rate, rites and titles in invitations).");
        Console.WriteLine($"Checked {RaidersCampTests.Run(root, Check)} things about raiders' camps (when one is set up, where, found, the raid schedule from the curve, giving up, after an attack, price and word, the endings).");
        Console.WriteLine($"Checked {RiseFallTests.Run(root, Check)} things about towns that rise and fall (the pace, who is given up, ruins and their days, who settles a ruin, new towns and where they stand, caravans, five years of a reach).");
        Console.WriteLine($"Checked {TradingPostTests.Run(root, Check)} things about trading posts (who opens one, when, where it stands and which way, its name and keeper by age, souring day by day, sacks, caravans and the bandit road, the mod's side).");
        Console.WriteLine($"Checked {HamletTests.Run(root, Check)} things about hamlets (who asks and when, where, the escort and the first night, the road's roll, going alone, the harvest and hard seasons, the broken tie, fealty, the second year, small towns' maps, the mod's side).");
        Console.WriteLine($"Checked {DiplomacyTests.Run(root, Check)} things about diplomacy's base and favours owed (debts earned and renewed, honoured by regard, their calls and needs, goods by fortune, the base's frames, the reserved ties, the nature service's acts, the mod's side).");
        Console.WriteLine($"Checked {PactTests.Run(root, Check)} things about pacts and truces (who may offer, their answers, the firebrands, a truce's end, pacts and their calls, the cart, calls to arms, breaches, the terms, the facts, the raid patch, the mod's side, the words).");
        Console.WriteLine($"Checked {WardTests.Run(root, Check)} things about wards and hostages (their offer, the skill and the guardian, lessons, how a ward is, the year's end, the colony's youth abroad, hostages and their terms, the round's three fixes, the facts, the mod's side, the words).");
        Console.WriteLine($"Checked {RansomTests.Run(root, Check)} things about ransom and the envoy (who is wanted back, prices, the haggle, refusals, the game's demand, exchanges, the trap at the game's rate, the stay's score, letters home, ours abroad, the facts, the mod's side).");
        Console.WriteLine($"Checked {FeastTests.Run(root, Check)} things about feasts with guests (one a season, who may come, their answer, the day and the weather, hopes by their ways, each contest's scoring, the real blow and the sour night at the design's rates, the welcome, the steward, the colony's own away, the mod's side, the words and lines).");
        Console.WriteLine($"Checked {HarmTests.Run(root, Check)} things about hurts from everyday life (the setting and the storyteller, the shared cap, a wound that never takes a part off, drills that bruise, tired hands, working through it at the review's rates, the one service, the decrees that name it, the words).");
        Console.WriteLine($"Checked {RenownTests.Run(root, Check)} things about the colony's renown and the round c words' six fixes (where renown comes from, fading, bands and their hold, known-for, each colonist's own name, what it does, the events it draws, the houses gone and an older save, the words and facts, the mod's side, the talk and lines; levies by their outcome, help by what is sent, moot answers under their own tags; the shipped lines asked for more or retired, the fallen band's bubble, the colony's talk, letters and bubbles).");
        Console.WriteLine($"Checked {NatureTests.Run(root, Check)} things about against their nature (the switch, the heart's new kinds, the scaling, one act a day, who each act weighs on, the marks, the words, where each act happens, the heart's page and the council's questions; the round d words: every told line in two wordings or more, the kin had to let them go, a truce by word heard of, a pact's call refused).");
        Console.WriteLine($"Checked {FealtyTests.Run(root, Check)} things about fealty and vassals (who may swear, their answer and offer, who objects, tribute and the owed clock, levies, protection, renouncing, protected towns, tribute by level, dues, a vassal's levies, asks and release, the facts, the mod's side, the words and lines).");
        Console.WriteLine($"Checked {MatchTests.Run(root, Check)} things about marriage alliances (who may marry, the colonist asked first, their answer and their offer, the wedding day, gifts, while it holds, its ends and the bad sides, the codes, the facts, the mod's side, the words and lines).");
        Console.WriteLine($"Checked {FollowUpTests.Run(root, Check)} things about the follow-ups and the memory of single colonists (the warlord's son by his father's end, the town that grew, a camp found another way, marks, fading, friend and foe, a trader's refusal).");
        Console.WriteLine($"Checked {DefenseTests.Run(root, Check)} things about the defense planner (its plans in every turn, reading a map's ways in).");
        Console.WriteLine($"Checked {DefenseLineTests.Run(root, Check)} things about defense lines (the way round, the steps, strength and lessons).");
        Console.WriteLine($"Checked {CoverDragTests.Run(root, Check)} things about taking cover with a drag (cells, order, never off the map).");
        Console.WriteLine($"Checked {WeatherTests.Run(root, Check)} things about the weather record (days, records, seasons and their names, what events ask).");
        Console.WriteLine($"Checked {WeatherDynamicsTests.Run(root, Check)} things about weather that changes like weather (every land and combination, a hundred years on eight lands).");
        Console.WriteLine($"Checked {LivingClimateTests.Run(root, Check)} things about the land's climate (seasons with a character, a year's extremes, once in a lifetime, the weathers no biome has, the drift, the land's record, simulated years, the seams).");
        Console.WriteLine($"Checked {ColonyTraitTests.Run(root, Check)} things about what a colony grows into and the names of its years.");
        Console.WriteLine($"Checked {WhatsNewTests.Run(root, Check)} things about What's new (the page, CHANGELOG.md and the version).");
        Console.WriteLine($"Checked {LogLinesTests.Run(root, Check, out int logLines)} things about the {logLines} log lines added from separate files.");
        Console.WriteLine($"Checked {MoodSortTests.Run(root, Check)} things about the compact Mood tab (its groups, rows and every hint's short action).");
        Console.WriteLine($"Checked {StyleSurroundingsTests.Run(root, Check)} things about which things have the wrong style (grouped by kind and style, in order, the game's threshold, and N more, the fix line, the button, a thing's line, the seams).");
        Console.WriteLine($"Checked {OutsiderTests.Run(root, Check)} things about talking with outsiders (waits, talks, bonds over visits, gifts, favours, faith, bouts, duels, their lines and keys).");
        Console.WriteLine($"Checked {OutsiderTalkTests.Run(root, Check)} things about conversations with outsiders (patience, asking again, talks of their own, pieces, callbacks, the library).");
        Console.WriteLine($"Checked {OutsiderAutoTests.Run(root, Check)} things about the right-click's things done by the colonists themselves (which on which setting, the moment, the pace, the budget, what each brings, who does it, the seams).");
        Console.WriteLine($"Checked {FactsTests.Run(root, Check)} things about the facts service and the one fill (scenes, providers, the same choices over generated talks, the same text as every fill it replaced).");
        Console.WriteLine($"Checked {ShelfReserveTests.Run(root, Check)} things about reserved shelf slots (best first, making room for them, by order and on their own, fetching them, and the seams) and where drinks are had.");
        Console.WriteLine($"Checked {GuestHelpTests.Run(root, Check)} things about guests helping out (work they love, who won't, the colony's troubles and who pitches in, the verdict narrowing only in everyday times, thanks paid in work, the day's limits, the regard both ways, every name in the player's mods, the seams).");
        Console.WriteLine($"Checked {LetterCarryTests.Run(root, Check)} things about the letter carried and read (how it leaves and what its message says, the writer's walk to the mailbag and its fallback, the mailbag's sections, the pop-up's click, the player's save, the seams).");
        Console.WriteLine($"Checked {RiderPackTests.Run(root, Check)} things about the colony's own rider's supplies (the trip, the food, medicine and feed by the journey planner's rules, when the send is greyed or sent short knowingly, the words, gathering, the road and home, the seams).");
        Console.WriteLine($"Checked {RideOutTests.Run(root, Check)} things about riding out to far work and back with Giddy-Up (which trips count, the sums against walking, out to work on any beast near enough, Giddy-Up's old marks, the wait kept, the last decision kept, the player's save, the setting, the seams).");
        Console.WriteLine($"Checked {CarrierTests.Run(root, Check)} things about carriers on the map (the mailbag first, each in their place, the nearest way in, who a people sends and on what beast for every one of Rimfolk's peoples, back in the saddle before leaving, any way in or the goods set down as near as they get, the seams).");
        Console.WriteLine($"Checked {LetterRouteTests.Run(root, Check)} things about whom a letter goes to and the places heard of (every purpose's scope, who answers it for every kind of addressee, passing a town's matter on and the go-between's word, the window's words, an older save's letter, the marks' keep time and fading, Show on map, the seams).");
        Console.WriteLine($"Checked {LordsTests.Run(root, Check)} things about groups left with nobody in them (the game's rule, Rimfolk's own found in a save and ended, the game's and other mods' left, no place without the helper).");
        Console.WriteLine($"Checked {LettersClearTests.Run(root, Check)} things about letters and favours made clear (what the colony waits on for a letter and when another can go, Write back on the very answer, the road from when the carrier leaves the map, silence known only once an answer would have come, goods by who owes, a word with the peoples it would help, the short menu, the player's save, the words, the seams).");
        Console.WriteLine($"Checked {WeatherDressTests.Run(root, Check)} things about people dressed for the weather as they come (who and who not, hard weather against the extremes, what comes off and goes on, the worth, the pick, the varied outfits, why they still go, the player's save and pool, the seams).");
        Console.WriteLine($"Checked {GateVisitorTests.Run(root, Check)} things about the visitor at the gate (the cold no longer keeping them away, the beat waiting for them, an answer without its visitor, every world event's answer of the kind, the great caravan's road and what it changed, the words).");
        Console.WriteLine($"Checked {WorldNamesTests.Run(root, Check)} things about world events' names with a place in them (filled at the start, on load and wherever {{NAME}} is).");
        Console.WriteLine($"Checked {QuestGuardTests.Run(root, Check)} things about the quest guard (a quest whose words the game couldn't resolve is withdrawn before it is offered).");
        Console.WriteLine($"Checked {Round8CampsWorldTests.Run(root, Check)} things about the content round's eighth part, its camps and world events (mahouts and their elephant, well-diggers and the colony's well, a snow crew clearing the colony's paths, beach-seiners and the evening haul, horse-breakers schooling the colony's animals; a whale on the shore, the dust road, seed corn after the drought, the herds lost to the winter, the cold hearths, the forest in fruit: their rules, workers, the lands and times they fill, answers played out on the map, age forms, no countdowns, no god named, nobody hurt, the defs read by name from the player's active mods, no saved collection).");
    }
}

// Rimfolk's inspect tabs fit above the inspect pane on small screens, big interface scales and RimHUD's taller pane.
Console.WriteLine($"Checked {UiTests.Run(Check)} tab sizes.");
Console.WriteLine($"Checked the calendar's dates over {CalendarTests.Run(Check)} days.");
Console.WriteLine($"Checked {LeanTests.Run(Check)} things about the clock's spread and the save caps.");
Console.WriteLine($"Checked {HomesTests.Run(Check)} things about what a colony is (the order of the homes, the seat, whose home, a day to make it theirs, where a memo goes).");
Console.WriteLine($"Checked {ColonyStateTests.Run(Check)} things about a council per colony (an old save's for the seat, a home lost, kept, carried or moved to, each colony's own people and guards).");
Console.WriteLine($"Checked {ManyHomesTests.Run(Check)} things about many homes (memos and letters by colony, a calendar per colony, camps per home, names and suggestions per colony).");
Console.WriteLine($"Checked {LedgerTests.Run(Check)} things about the world ledger (refs and their text form, ties' states and ends, bounds, ages).");
Console.WriteLine($"Checked {LedgerMovesTests.Run(Check)} things about the stores moved into the world ledger (persons, towns, grudges, favours, words, claims, debts, fealty, regard, keeping someone in the world).");
Console.WriteLine($"Checked {MemoryTests.Run(Check)} things about what the peoples remember (fading, adding up, making way, tone).");
Console.WriteLine($"Checked {PlayOutTests.Run(Check)} things about answers playing out on the map.");
Console.WriteLine($"Checked {PlayOutGroupTests.Run(Check)} things about work parties, walks, vigils, searches, errands and hunts.");
Console.WriteLine($"Checked {CourierTests.Run(Check)} things about goods and people that come and go on the map (who comes, how many, when, what's left).");
Console.WriteLine($"Checked {NotableTests.Run(Check)} things about the neighbours by name and letters to them (who is in reach, regard, answers, calls, the road, old age).");
Console.WriteLine($"Checked {OnMapTests.Run(Check)} things about what answers make real (felled wood, saplings, the era's things, a visitor's dog, an animal in decline).");
Console.WriteLine($"Checked {VisitorTests.Run(Check)} things about people from outside who are really there (how many, when, a night's stay, the wait at the gate, the way on).");
Console.WriteLine($"Checked {CampLookTests.Run(Check)} things about camps that look lived-in (a handful of animals, fed by the camp, porters, the last walk, the smith's mending, a ring of saplings).");
Console.WriteLine($"Checked {CampWeatherTests.Run(Check)} things about the weather camps come in and stay through.");
Console.WriteLine($"Checked {CampStoryTests.Run(Check)} things about camps that come back, the shape of a stay and war parties.");
Console.WriteLine($"Checked {RegularTests.Run(Check)} things about visitors who come back.");
Console.WriteLine($"Checked {RivalTests.Run(Check)} things about the other settlers' year.");
Console.WriteLine($"Checked {RegionMapTests.Run(Check)} things about the region map (the land laid flat at its true distance and bearing, tiles without gaps, zoom and pan, colours, standings).");
Console.WriteLine($"Checked {JourneyTests.Run(Check)} things about journeys planned ahead (the default dawn, the night before shifted, the last hours, the packing list, travel food, how long the food and feed last, the list's groups and counts, clothes for the road, the way out).");
Console.WriteLine($"Checked {JourneyAdviceTests.Run(Check)} things about who to bring on a journey and what to pack (the danger, the party's size, each colonist's place and reason, the home left behind, pack animals and mounts, medicine, silver and trade goods, the stores or the stall).");
Console.WriteLine($"Checked {RoadPostTests.Run(Check)} things about the wardens' post as a trading stop.");
Console.WriteLine($"Checked {HerdStoryTests.Run(Check)} things about the herd's year and the beast that stays.");
Console.WriteLine($"Checked {MovingOnTests.Run(Check)} things about the price of keeping someone who asked to move on.");
Console.WriteLine($"Checked {GoalRewardTests.Run(Check)} things about what a reached life goal leaves behind.");
Console.WriteLine($"Checked {BarMoreTests.Run(Check)} things about the bottom bar's buttons put away under More.");
Console.WriteLine($"Checked {GuestCheckTests.Run(Check)} things about whether a guest can be recruited, and how.");
Console.WriteLine($"Checked {NextStepsTests.Run(Check)} things about the colony's next steps.");
Console.WriteLine($"Checked {SpotTests.Run(Check)} things about where a room plan should go.");
Console.WriteLine($"Checked {RoomArrangeTests.Run(Check)} things about tidying a built room.");
Console.WriteLine($"Checked {BaseReviewTests.Run(Check)} things about the base looked over.");
Console.WriteLine($"Checked {GroundPlanTests.Run(Check)} things about the ground plan.");
Console.WriteLine($"Checked {StorageReviewTests.Run(Check)} things about the stores looked over.");
Console.WriteLine($"Checked {MakingTests.Run(Check)} things about what the colony could make.");
Console.WriteLine($"Checked {AutomationTests.Run(Check)} things about the council's automations.");
Console.WriteLine($"Checked {ChainTests.Run(Check)} things about production chains followed to the end.");
Console.WriteLine($"Checked {AheadTests.Run(Check, Environment.GetEnvironmentVariable("RIMFOLK_AHEAD_PRINT") == "1")} things about planning ahead (stocks, bills, fields) and the shared suggestions.");
Console.WriteLine($"Checked {GrowthTests.Run(Check, Environment.GetEnvironmentVariable("RIMFOLK_GROWTH_PRINT") == "1")} things about building ahead (rooms the colony will be short of, the builders' days, stages, room to grow).");
Console.WriteLine($"Checked {AheadMoreTests.Run(Check)} things about planning ahead further (Colony Manager's targets, the shopping list, rock to mine, spare clothes, hay, quest joiners).");
Console.WriteLine($"Checked {LifeNewTests.Run(Check)} things about the newer wishes and life moments (a crop from home, the morning cup, books read, the way to the table).");
Console.WriteLine($"Checked {ImpactTests.Run(Check)} things about what each answer does (chances, merging, the short line).");
Console.WriteLine($"Checked {AnswerShiftTests.Run(Check)} things about what answers change for a while (hours, work, a new limb).");
Console.WriteLine($"Checked {ConduitTests.Run(Check)} things about laying a conduit to a piece off the power.");
Console.WriteLine($"Checked {LineRouteTests.Run(Check)} things about lines laid again under the walls.");
Console.WriteLine($"Checked {GuestWillTests.Run(Check)} things about guests who'd stay (ties at home, what they want, the cost, family asking them back).");
Console.WriteLine($"Checked {KeptTests.Run(Check)} things about granted wishes taken back (grace, timing, making it right).");
Console.WriteLine($"Checked {SeasonWishTests.Run(Check)} things about the wishes of the land's year (clothes for the season, a sauna, hot country, the fields opening).");
Console.WriteLine($"Checked {HeartNeedTests.Run(Check)} things about the heart's needs (what follows from them, and a lack that lasts).");
Console.WriteLine($"Checked {BeliefTests.Run(Check)} things about beliefs and diets (precepts, a shared bed, what may be served).");
Console.WriteLine($"Checked {AdvisorTests.Run(Check)} things about the advisor's newer checks (missions, decrees, winter stores, rooms outgrown, light).");
Console.WriteLine($"Checked {AnimalTests.Run(Check)} things about the colony's animals (age, the herd, a cull, the calendar, PokéWorld's levels and Pokédex).");
Console.WriteLine($"Checked {BarBadgeTests.Run(Check)} things about the colonist bar's badges (break risk, what wins, where they sit).");
Console.WriteLine($"Checked {HudTests.Run(Check)} things about the on-screen panels (what matters most first, places on any screen, snapping, rows kept).");
Console.WriteLine($"Checked {HudPanelTests.Run(Check)} things about the alerts, health, and work and idle panels (the health filter, the race, orders, starting places).");
Console.WriteLine($"Checked {HudLayerTests.Run(Check)} things about the panels beneath the game's interface, health details and the inventory (tab row, places, healing, recovery, stock order and change, grid).");
Console.WriteLine($"Checked {BodyTests.Run(Check)} things about what a colonist's own body changes (the cold and the heat, barely eating, armour in the skin, the water a thalassophobe minds).");
Console.WriteLine($"Checked {DrinkBeforeWorkTests.Run(Check)} things about a drink before work for Alpha Skills' drunken passion (how often, how near, which work, tolerance).");
Console.WriteLine($"Checked {SmokeBeforeWorkTests.Run(Check)} things about a smoke before work for Alpha Skills' stoned passion (tolerance, a mild high, the rules both rows share).");
Console.WriteLine($"Checked {MedicalTriageTests.Run(Check)} things about medical triage with Move the Patient (the best bed, the surgery bed, who outranks whom, who may be moved, the cooldown).");
Console.WriteLine($"Checked {MedicineChoiceTests.Run(Check)} things about medicine by what is treated (harmless, minor and serious on clear cases, never above the medical care, the tendings and their medicine, the order, the job's end, Smart Medicine, the seams).");
Console.WriteLine($"Checked {BedRestTests.Run(Check)} things about bed rest only when it makes sense (the thresholds, wounds, the game's and mods' illnesses, the urgent cases, orders and the decree, sleeping a little more, what is tended first, Rimfolk's ailments stage by stage, the seams).");
Console.WriteLine($"Checked {FieldWeatherTests.Run(Check)} things about fields by the weather (growth by the hour, the plants' own cold limits, the 60% rule, sowing again, the frost harvest).");
Console.WriteLine($"Checked {HandOverTests.Run(Check)} things about handing a colony over (the checks, the head and the second, the vote, the people and its relations, the town's fortune, the bond, the peoples' defs, the words, the seams).");
Console.WriteLine($"Checked {TownAfterTests.Run(Check)} things about the town a colony was, after the hand-over (the kept layout and its size, the head's letters, its days, homecomings and moving there, taking it back both ways, the seams).");
Console.WriteLine($"Checked {ScenarioStartTests.Run(Check)} things about a scenario's start for a new colony (which parts come, Bad Blood's families never, the arrival and the gravship, the people and what is required of them, the passage with the kit, Rimfolk's own parts, the seventeen scenarios, the seams).");
Console.WriteLine($"Checked {TownLifeTests.Run(Check)} things about the town's own life (a raid on it, its hard times and its people at the gate, its goodwill cooling, the region's hardships, growth at Faction Territories' pace, the seams).");
Console.WriteLine($"Checked {ManyColoniesTests.Run(Check)} things about many colonies in play (two councils become one, each colony its own character, neighbours and world events near every home, the pages following the colony in view, the small ones, the seams).");
Console.WriteLine($"Checked {HarmTwoTests.Run(Check)} things about harm, parts 2 and 3 (a camp's brawl, sickness brought home, the champion's bout, hunts that can turn, a rival's sabotage, the hustings' blows, frayed tempers, the one service, the words).");
Console.WriteLine($"Checked {HarmBudgetTests.Run(Check)} things about the shared budget of hurts from everyday life (the variety, every kind registered once, the passes sharing the budget, a later kind plugging in, the setting and the storyteller as before, every roll naming its kind, the memory saved).");
Console.WriteLine($"Checked {HarmSevenTests.Run(Check)} things about harm, part 7 (the sit-down, the speaker, what went to someone else, the meeting, friends stand by, to their face, the wronged one, the wrong friend, rivals in love, the altar, the feast's fists, the second round, the soldier's nightmare, the open gate, the gambler, the barber, the guest of rank, the crowd, first blood, the letter's challenge, the heir, the hated people, zeal at the gate, hungry hands, the creek, the nemesis, the worst night, first steps, the working, the lost child, the courier, the one service, the words).");
Console.WriteLine($"Checked {HarmSixTests.Run(Check)} things about harm, part 6 (hot and heavy answers, back too soon, the last push, clumsy when worn, the makeshift spot, taking down, hurried hands, a strong back, sharp habits, the second drink, the hands home, the drovers' bull, too close, the dawn walk, the bold wolf, a catch, the visitor at the stores, the spark, the muster, the spar, the dare, a coward's name, the fury, the one service, the words).");
Console.WriteLine($"Checked {HarmFiveTests.Run(Check)} things about harm, part 5 (the sick work on, the gate, the camp's fire, a courier, the patient, the bad batch, small things, dirty water, the gate's cold, the night watch, weather lovers, sleepwalking, the restless walk, cold water, the forecast, the one service, the words).");
Console.WriteLine($"Checked {HarmFourTests.Run(Check)} things about harm, part 4 (the physician, the guest's cough, the hail, a cold night, felling, a failed build, the hot bench, the rut, the herdmaster's lesson, the saddle, the groups, the sore loser, a guest's night, the rematch, the games, the one service, the words).");
Console.WriteLine($"Checked {StageThreeWordsTests.Run(Check)} things about stage 3's words (the town the colony was, its raid's letters, the founders and the newcomers, the letters' fellows, the shipped lines narrowed, no draw added).");
Console.WriteLine($"Checked {SchemesTests.Run(Check)} things about schemes against the colony (who schemes, how often, the acts by every age, who catches them, unknown until found out, the words).");
Console.WriteLine($"Checked {Round6Tests.Run(Check)} things about the content round's sixth part (fifteen dreams that change something, seven decrees, five callers at the gate and three happenings of the weather on the land: each item's defs, an effect the game keeps, each frame's own rules, every age's form, plain words, no countdown and no god, the game's and the player's mods' defs from the catalogue's active rows, no code of its own).");
Console.WriteLine($"Checked {PeoplesTests.Run(Check)} things about Rimfolk's own peoples (the callings and their tags, the weights, the titles, the towns' plans by the game's footprint rule, the seven defs and their softness, the asks, callers and camp, the patch, the words, the emblems, the seams).");
Console.WriteLine($"Checked {AnimalPowersTests.Run(Check)} things about the colony's animals with powers (the Pokémon types at home and their bounds, familiars, omens and their signs, sacred animals, the clock's slot, the settings, the defs, the saved book, the dev actions).");
Console.WriteLine($"Checked {AnimalNatureTests.Run(Check)} things about the animals' natures (the nine temperaments and their leans, the fixed pick, how often, friends and rivals, grief, an old animal knowing its handler, who speaks, no pop-ups, the pools, the hooks, the book).");
Console.WriteLine($"Checked {AnimalDaysTests.Run(Check)} things about the animals' days, made seen (whom an animal is fond of and its stability, how often, who begs, sleeps at the foot of the bed or plays with a child, the foot of a bed, home again, friends across kinds, the huddle; the hooks, no pop-ups, nobody hurt, the jobs, the pools, the encounters and stories that play out, the card, the dev actions, the settings).");
Console.WriteLine($"Checked {ArisingTests.Run(Check)} things about peoples that arise during play (the four causes and when each is due, the pace and its setting, the league's towns, the template in every age, their goodwill, colour and name, the words, the region's day, the one book saved, the leader after the faith, the dev actions).");
Console.WriteLine($"Checked {PeoplesCTests.Run(Check)} things about release C's peoples (the pilgrims, the scholars, the enclave and the river folk: the ages they arise in, the pilgrims' night, the lander, the docks, their defs, plans, callers and asks, the patch, release B's arising with them, their page, the seams).");
Console.WriteLine($"Checked {PeoplesETests.Run(Check)} things about release E's peoples (the Stormglass Conclave, the Mossborn, the Ashen Banner and the Kiln Guild: the watch on the sky, the rod and the glass, the ledger of the colony's trees, the saplings and the grave's tree, the squad's wages and contract, the guild's pay by quality and its bids, their defs, the Banner's one kit, arms for another age, plans, callers and asks, the squad's camp, the patch, release B's arising with them, their page, the seams).");
Console.WriteLine($"Checked {PeoplesFTests.Run(Check)} things about release F's peoples (the Signal Line, the Deepwell Union, the Last Republic and the Hollow Fleet: the relay mast, its letters and its warning, the wire-trader, the union's drill and its share, the assayer's crate, the strike, the census, the papers, the conscript's season, the radio, the shuttle, the salvage, the sleeper woken too late, their defs, one kit where they have soldiers, arms for another age, plans, callers and asks, the patch, release B's arising with them, their one harm, their page, the seams).");
Console.WriteLine($"Checked {PeoplesGTests.Run(Check)} things about release G's peoples (the Helix Works, the Lattice, the Choir of the Spire and the Sunken Vault: the sample and its little draw, gene work, the vat-keeper's case, the batch gone wrong, the mechs mended, the lost mech, the part-trader, the turret, the listening's calm and unease, art for the Spire's goods, the listener's stay, the vault's decline unless supplied, its barter, its lost craft, the child who never saw a sky, their defs, their looks, arms for another age, plans, callers and asks, the patch, release B's arising with them, no harm rolled, their page, the seams).");
Console.WriteLine($"Checked {PeopleEventsTests.Run(Check)} things about the peoples' own events, round 1 (the herders' beast, the order's limb, storm-sense, the mechlink, the Mossborn's seed and its promise, the league's crates in trust and the book's verdict, the scholars' reading of an old place, the pilgrims' hostel, the Wardens' lantern post, the hunt or the taming; gifts once a colonist and spaced out, their defs and words, the player's mods, the shared shapes and the seams).");
Console.WriteLine($"Checked {PeopleEvents2Tests.Run(Check)} things about the peoples' own events, round 2 (the season away, the pilgrimage, the league's guard, the enclave's bionic on terms, the river folk's crossing and knot night, the guild's mark, the herders by the water in the dry year, the enclave's pad, the archive kept from the fire, the beast's leg or the stables, news for sale; their defs and words, the player's mods, the seams with round 1's shapes).");
Console.WriteLine($"Checked {PeopleEvents3Tests.Run(Check)} things about the peoples' own events, round 3 (the league's red ink and its road gang, the order's litters, sick room and field sickhouse, the herders' drove, the thieves' trail and the spring calving, the pilgrims' old shrine and two faiths at one table; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeopleEvents4Tests.Run(Check)} things about the peoples' own events, round 4 (the society's examination and summer school, the enclave's contract and its broker's pod, the river folk's fouled water, lanterns, flooded families and boat-builders, the Wardens' page, their run to a manhunt and the hive burned; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeopleEvents5Tests.Run(Check)} things about the peoples' own events, round 5 (the Bell's gravewardens when the dead rise, the mourners from the other side, the grave-garden and the field of the fallen, the Circuit's bond freely given, the egg from the crater and the ring, the Wheel's mending by night, a piece made better, a wagon of the colony's own and the yard that stops by; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeopleEvents6Tests.Run(Check)} things about the peoples' own events, round 6 (the Conclave's rain in a dry spell, the tide read on a watch and the storm tower, the Mossborn at a fire in the canopy, the seeds of the old wood and their camp after the fire, the Banner's contract on the colony's enemy, the old soldier who settles, the other side's contract and the company on the march; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeoplesAgesTests.Run(Check)} things about the peoples' older events in their own age (content round 7: the 96 events of rounds 1 to 3 and releases C to G each told in its people's age or checked and left, no text of the old ages naming a later one, what they bring by their age: the Line's flag tower and cloth, the union's steel, the Works' herbal case, the Lattice's turret, the guild's mark, the Wheel's mended piece, the copyist's book, the enclave's salvage).");
Console.WriteLine($"Checked {PeopleEvents7Tests.Run(Check)} things about the peoples' own events, round 7 (the guild's master at a fine piece, the journeyman back a master and the work that stays, the Line's call a season, its mast at a friend's town and its line crew, the union's cave-in, the oil or the seam, the organizer's evening and the picket; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeopleEvents8Tests.Run(Check)} things about the peoples' own events, round 8 (the Republic's observer at the vote, its medal, the deserter at the gate and its ration post, the Fleet's officers on the colony's gravship, its sleeper in an old casket, the order to disembark and its landing party, the Works' gene taken out, its whole xenogerm, its hybrid beast and its field lab; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeopleEvents9Tests.Run(Check)} things about the peoples' own events, round 9 (the Lattice's link for a mechanitor, its mech gone feral and its mech yard, the Choir's hum deepened, the void that listens back, the mind that shouts and its listening ring, the Vault's broken seal, its last part, its console that talks to nobody and its surface scouts; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeopleEvents10Tests.Run(Check)} things about the peoples' own events, round 10 (the moot over the old wood and the season's prices, the league's toll and the Wheel's carts, the lamp and the bell in a plague year, learning traded at the colony's table, every people's art handed on; their defs and words, the player's mods, the seams).");
Console.WriteLine($"Checked {PeoplesDTests.Run(Check)} things about release D's peoples (the Lantern Wardens, the Quiet Bell, the Circuit of Tamers and the Wheel: the age a people lives in, the hunt and the pelts, the bell and its funerals, the bout, the eggs and the strays, the scrap, the wreck and the towns that move, their defs, arms for another age, plans, callers and asks, the patch, release B's arising with them, the bout's harm, their page, the seams).");
Console.WriteLine($"Checked {PeoplesLoreTests.Run(Check)} things about the seven peoples brought to the level of the new ones (their founding stories, sayings, honour and fear on their card, their voices in every pool, their new touchpoints wired, their faiths soft and sound, their names for peoples that arise, their pages, the seams).");
Console.WriteLine($"Checked {PeoplesMagicTests.Run(Check)} things about magic among the peoples, seen (the peoples built on magic and the shares' caps, a caster's piece by the age, the helpful spells in peace and who may cast them, what a people is known for, the spells kept out and why; every name in the player's active mods; each kind's shares against its people's lore; the words, the pools and the letters; the seams).");
Console.WriteLine($"Checked {StoryWaysTests.Run(Check)} things about the ways to play and the story direction (the levers' floor and harm never above 1, the seasons', deeds' and arc's shapes and their means, the arc's phases, troubles and omen, raids with a reason, the hurts' tilt within the same budget; the fourteen storytellers: their comps, every kind of event with a route and nothing shut out, their threats at the classic pace or less, their plates, their descriptions, their levers as storytellers and as the direction, the six after the first eight at the game's own rate or more with their picks and quests; Rimfolk's events by their kinds; the setting; the seams).");
Console.WriteLine($"Checked {PeoplesGearTests.Run(Check)} things about the peoples' gear, kinds of people and gifts (no fixed colour, one signature each, variety and the soldiers' kits, every mod's name soft, real and in the player's active mods by their catalogue, the signature not taken by a mod's piece, nothing of another calling, the base game's fallback, what traders carry, the mix of kinds of people, the gifts' rules, the seams).");
Console.WriteLine($"Checked {ForeignPeoplesTests.Run(Check)} things about the Stormriders' gear, looks and magic (another mod's people by role and look, a role for every dark elf kind, pieces that never take the place of the kind's own kit or more armour, styles by gender, the sidearm, the gifts' shares and the casters, every name in the player's active mods under its own mod, the lines, the seams).");
Console.WriteLine($"Checked {ForeignAgesTests.Run(Check)} things about the comms console by radio and the foreign peoples' ages (the radio rule, one for the console and every call of Rimfolk's, greyed with its reason; the foreign peoples' records and their seasons: {ForeignAgesTests.Summary}; the arming cap, every armed role of the dark elves armed for the industrial age from the player's mods; the setting, the words, the seams).");
Console.WriteLine($"Checked {PeopleAgesTests.Run(Check)} things about peoples whose age changes (the one rule: its pace, limits and floor, the colony's trade, gifts, teaching and alliance, being cut off, the Sunken Vault's way, the traders' caps, what counts as a gift of learning; each people's pace and limit; the years played out: {PeopleAgesTests.Summary}; every age a people can reach dressed and armed from the player's mods; the seams).");

Console.WriteLine($"Checked {HaulTests.Run(Check)} things about carrying and hauling (what fits, worth a trip, the long material run and its build area, the others' cover, things on the way, what is kept, what bills, production buildings and other work make and the meals left in reach, the standalone Harvest and Haul's settings and loads, the hooks that stand down, the job, the words).");
Console.WriteLine($"Checked {PactCartTests.Run(Check)} things about the pact's cart and the schemes' thefts (valuable and plain goods on clear cases and on the player's own catalogue, the cart's order by the partner's age, the colony's reserve and the count, the player's colony's new cart, the season's question, the cart changed by letter, an old valuable cart made plain, the thief's goods, \"8 components\", the seams, the words).");
Console.WriteLine($"Checked {ThingRolesTests.Run(Check)} things about things by what they are for (a drink for a toast, a feast's dish, provisions, produce, medicine, precious things, carvings, gifts and blades: the rules, the ages and the giver's ways, the pick and the count by worth, several of each for every age in the player's own mods, what the colony would find wrong left out, the seams).");
Console.WriteLine($"Checked {WeaponRateTests.Run(Check)} things about the weapon rating and its tags (the game's rules for hitting, armour, explosions and the melee choice, the reference fighter and enemies, the roles, the scale, the base game's weapons in the order players know them, specials, passives, abilities, the mods' own rules read from their code, the tag vocabulary, its colours and its rules).");
Console.WriteLine($"Checked {WeaponLiveTests.Run(Check)} things about the weapon card and the weapon in hand (the game's reading giving the review's ratings for the base game's weapons, quality and stuff, unique and persona traits, biocoding, the game's curves read backwards, the rating for a colonist and why it differs, Simple Sidearms' pair, Dual Wield's off hand, RunAndGun on the move, the chart and the colours, the seams).");
Console.WriteLine($"Checked {WeaponPickTests.Run(Check)} things about the best weapon for each colonist and colonists who ask (the threshold, one assignment for the whole colony near its best total, what stops a suggestion, trades better for both or worth more to the colony by how much each fights, a lucky weapon or an heirloom said and counted a little, sidearms and off hands, the colony's fights from its raids, a hunter, passions and faith, the reasons, when a colonist asks or proposes a trade, who should carry a weapon, the pools' lines in every age, Rimfolk's card first, the seams).");
Console.WriteLine($"Checked {WeaponKitTests.Run(Check)} things about a full kit for every colonist (one ranged and one melee weapon with Simple Sidearms, the off hand with Dual Wield: the kit as it stands, the restrictions that decide it, an empty slot filled under the usual threshold but never with something nearly useless, by its part in the kit, from storage, their own pack or another's spare, the kit before anyone's upgrade, forbidden weapons only asked for, what was looked at and why, the lines in every age, the seams).");
Console.WriteLine($"Checked {WeaponShowTests.Run(Check)} things about the weapon you can see (the item's picture and its quality's colours, the suggestions in Nice Inventory Tab's equipment box at every width it allows, the room it makes and where the row goes, the seams).");
Console.WriteLine($"Checked {ApparelLiveTests.Run(Check)} things about the apparel card and the piece in hand (the game's reading giving the review's ratings for the base game's armour, helmets, belts, packs, weather gear, hats and clothes, quality, wear and the moods it gives, a dead wearer, biocoding, the rating for a colonist and why it differs by how they fight, their body, their weather and the moods it adds, protection by region, the seams).");
Console.WriteLine($"Checked {ApparelPickTests.Run(Check)} things about better armour and clothes for each colonist (the thresholds, the cold and heat that count, the raids met, work, pieces that fit together, Bautista at -25 °C in a ratty shirt, the outfit never passed and said with a way to allow it, the rules of title, role and faith, locked pieces, lucky items and heirlooms warned of, armour and helmets for the fighters of a raid-heavy colony, the coldest and the fighters first, the threshold and worn-out pieces, a piece judged in each replaced one's role, never leaving them short of warmth, trades of armour, pack and spares, random colonies, the asks, who should wear a piece, the base game's pieces in another role, the lines in every age, the seams).");
Console.WriteLine($"Checked {ItemCardTests.Run(Check)} things about Rimfolk's item card for food, drink, drugs and medicine (the kind of a thing, its tags in the shared six categories with why, the line in plain words, colonist-days, suppers and a meal's worth, tending with and without medicine, the colony short or with spare, who won't have it, the seams: the window hook and its pass-through, the button on the game's card, the setting, the frame, the keys, the model refreshed rarely).");
Console.WriteLine($"Checked {ItemCardStepTwoTests.Run(Check)} things about Rimfolk's item card for materials and art (the kinds, a stuff against steel and wood or the colony's most held of its kind, the worth of what is made of it, repairs, fuel, short and spare, the tags and the line for the base game's metals, wood, stone, cloth, leather, chunks, components and chemfuel, the game's room sums and a grand sculpture at several qualities with it and without it, placed, outdoors and in storage, a noble's room, the seams).");
Console.WriteLine($"Checked {ItemCardStepThreeTests.Run(Check)} things about Rimfolk's item card for everything else (the kinds and their order, the game's experience curve and a neurotrainer's levels, a book's experience an hour, hunger by metabolism, a surgery's chance, who at home gains most, the tags and the line for a novel, a textbook, a schematic, a tome, a bionic arm, a natural kidney, a peg leg, a techprint, a shooting neurotrainer, a psytrainer, a genepack, a xenogerm, a psychic shock lance, a psychic animal pulser, a healer mech serum, a high-explosive shell, a minified armchair and bed, an unfinished thing and a plain item, the seams).");
Console.WriteLine($"Checked {ApparelRateTests.Run(Check)} things about the apparel rating and its tags (the game's armour roll layer by layer, the human body's zones, the reference enemies, shields and powers, the roles and their scales, the base game's armour, helmets, utility, weather gear and clothes in the order players know them, stuff, a shooter and a melee fighter, the tag vocabulary, its colours and its rules).");
Console.WriteLine($"Checked {LivingGroundTests.Run(Check)} things about the ground that stays and the mountain that wakes (which quakes leave a mark and how often, the sizes of a cave, a spring, a fissure, a scree slope, a landslide and a sinkhole, never on or near the colony's things, the rain and the wet season, which lands may wake and how its stages run, the harm through the budget, the hook, the settings, the clock, the save, the words, every name in the player's active mods).");
Console.WriteLine($"Checked {MagicAutoCastTests.Run(Check)} things about casting on their own (A RimWorld of Magic's damage spells used and how each lands, Shadow Bolt and the area spells left out, the reserve by the player's mage, safe prey for Shadow Strike, the hunt's and the fight's rules, the choice, the pause, one opening per prey, the strike's draft let go, the list kept, every name in the player's active mods, the words, the seams).");
Console.WriteLine($"Checked {SkyIndoorsTests.Run(Check)} things about Dynamic Atmosphere's sky kept out of roofed rooms (its sky layers, the open cells as runs, the plane's coordinates kept, found by name and soft, the setting).");
Console.WriteLine($"Checked {QuietWondersLightsTests.Run(Check)} things about Quiet Wonders' sleeping rooms switched like a lamp (found by name and soft, dark and light at once, the setting).");
Console.WriteLine($"Checked {PokeWorldPicksTests.Run(Check)} things about PokéWorld's four picks (later stages in the lands, taming by rarity, the quests halved, rare legendary visits, the seams).");
Console.WriteLine($"Checked {DangerAndPaceTests.Run(Check)} things about danger that keeps away and the storytellers' pace (the quiet rule, the danger rating, the pace's factors and settings).");
Console.WriteLine($"Checked {QuietWondersFxTests.Run(Check)} things about Quiet Wonders' effects lent to Rimfolk (each one its own in the player's mods, the gods' domains, the presets, the seams).");
Console.WriteLine($"Checked {QWPeopleTests.Run(Check)} things about Quiet Wonders' effects at people's moments, the camps and the visitors (a sparkle at an inspiration or a granted wish, a wisp over the bed of a dream come true, petals at a wedding, memory lights at a farewell; a fire's smoke threads and embers, the snow crew's snow puffs, the seiners' splashes, the well-diggers' dust and rock chips, dust as a caravan comes in; each one its own in the player's mods, the game's own kept as the fallback, the seams).");
Console.WriteLine($"Checked {QWLandTests.Run(Check)} things about Quiet Wonders on the land (every effect and sound its own in the player's mods, the presets, a flight, a hop, a leap and a wave as it works them out, the game's own effect kept wherever it is off, nothing new without it, no god, no words, the map in view and small numbers, the two events told from data, the notes).");
Console.WriteLine($"Checked {QWGodsTests.Run(Check)} things about Quiet Wonders' effects for the gods (each god's own from its domain, every name in the player's mods and the shared table, what shows where, the shrines, offerings, graves and festivals, the game's own kept for when it is off).");
Console.WriteLine($"Checked {BeastsTests.Run(Check)} things about the wild's alphas and bosses (the settings' rates, a pack's alpha, a beast nemesis that flees and comes back and who swears against it, legends of the region, great herds and their stampedes, the defs and words, the downed rule, the land's animals, the clock, the dev actions).");
Console.WriteLine($"Checked {LivingWildTests.Run(Check)} things about the wild life of the land (each wild kind's number by the seasons, its hunters and the colony's hunting over a century of seasons in several lands, a boom and the hunters following, a kind hunted scarce and coming back, the land greened, browned and under deep snow, the birds, the fire and the drought, hunters on a herd's trail, scavengers, the hungry hunter and the harm budget, RimKeeper beside it with no births of its own, the spawners steered, the clock, the save, the settings, the words, the Almanac, every name in the player's active mods).");
Console.WriteLine($"Checked {ReviewVisitorsTests.Run(Check)} things found in the review of the visitors and strangers (a pet's farewell told as it died; the fallen raider's plea asked a few steps away and done there; nobody in a break or away sent to capture or kill; an animal given to a visitor never left wandering; food carried out never taking anyone from what matters; the dog let be when wanted; the trainer sent on; a bad night's rest and a shoddy garment's wear; two more nuisances, more words for the pets, three more offers at the gate).");
Console.WriteLine($"Checked {GodPresenceTests.Run(Check)} things about a god's presence (the fourteen domains and their looks in every age, the aura by day and night, the growth at a reveal, the moment's timings, the sounds and the track, who answers a god and how, the tells of one in disguise, the trail and the mark, every name in the player's mods, the hediff, jobs, sky and card, the lines said aloud, the words, the settings, the textures, the seams).");
Console.WriteLine($"Checked {ReviewLivesTests.Run(Check)} things found in the review of the colonists' own lives (the year's aim can end well; a seat's story practises a skill they can use; a wish's errand never takes anyone held or busy; mended things, deals, masterworks and the seats mark the skill a reached goal was about; the newcomer's friend and the friends over the hills; three more wishes; every frame's placeholders filled).");
Console.WriteLine($"Checked {GodsOnMapTests.Run(Check)} things about the gods on the map (how often a god comes and as what, the omens before, the stranger's stay judged, the kindest and their gift, the sacred animal and where it leads, the weather a god answers in, the marks remembered and visited, the shapes, the defs, the lines said aloud, the words, the seams, the player's mods).");
Console.WriteLine($"Checked {LivingLandTests.Run(Check)} things about the living land, its land (burnt and felled ground coming back in stages over the growing days, a pasture grazed bare and rested, the sicknesses of the wild plants: how often, which, how they spread and end, the council asked; still water drawn back and swollen and back to its own edge; the caps on every pass, the clock, the record, the words, settings and Almanac, the seams).");
Console.WriteLine($"Checked {ReviewMagicTests.Run(Check)} things found in the review of the magic integrations (every name of A RimWorld of Magic Rimfolk reads in the player's active mods; the continuation's class progression read as the classes, its vocations in the mage and fighter tags; a spell learned read from its knowledge store first; a visitor's spell in peace let through its 1.7 check; the auto-cast's spells paid from the right pool, Spite only with the hate it spends; the craft counted once; everything read softly, by name).");
Console.WriteLine($"Checked {FarErrandTests.Run(Check)} things about a colonist a world event sends to a far town (the reach, the days away, the event waiting for its colonist, the letters that wait or come from the far town, staying on for a question, the note of which answer sent them; the {FarErrandTests.Answers.Length} answers and their days, the words as set going and the homecoming's letter, the blood feud's talks at the colony's gate, the seams).");
Console.WriteLine($"Checked {LivingTiesTests.Run(Check)} things about the living land's ties (a hard season read as a god's temper: which god, an anger, a gift or a sign, the keeper's reading leaned and eased, the gods drawn near, a rite's answer at first light and who can give it; how wet the season reads with the climate; the field's rest, the lean year's hunt, the water shared, the herd thinned, the crop for a changing land, the old tree; the book's lines and caps, the defs, lines and words, the save, the clock, the Almanac, the seams).");
Console.WriteLine($"Checked {ReviewPeoplesTests.Run(Check)} things found in the review of the peoples' events (their jobs never move one of the colony drafted, in a break, down or on the player's order; the enclave's instalment waits for peace; a Signal Line of the old ages speaks of towers, not radio; the red ink's talker learns by it; the footsore palmer of the pilgrim fellowship).");
Console.WriteLine($"Checked {GoodwillReasonTests.Run(Check)} things about every change in a people's goodwill naming its reason (the rule that keeps a loss short of war, a task's reason by its sign, Rimfolk's own reasons and the memory's hooks leaving them alone, the source with no goodwill message left without a reason, the defs and their labels, the effects' scope, a slight in a letter landing with the answer that says so, the seams).");
Console.WriteLine($"Checked {LivingNewcomersTests.Run(Check)} things about the newcomers from other lands and the tree not of this land (which way a turn of the climate sends them, the lands next to this one in warmth and rain, never snow to a desert, how many come and how they spread, when one takes hold or is gone, how often a tree from far away takes root and which trees may, the record's short lines and their caps, the council's question and its answers on the map, the words, settings, clock, save and Almanac, the seams).");
Console.WriteLine($"Checked {ReviewGodsTests.Run(Check)} things found in the review of the gods (a god's happening never moves one drafted, in a break or on the player's order; the colony's own words name a god as the colony knows it; the wounded beast's tender learns doctoring; three more signs of Selene, Murmur and Helios, each shown, said, kept in the book and followed by an effect of its own).");
Console.WriteLine($"Checked {Round8LivesTests.Run(Check)} things about the content round's eighth part, the colonists' own lives (the first hunt, the seam, a dish from home, sparring partners; an afternoon at the water, a look at the newcomers, meat put up for the winter, mended before the cold, wild herbs gathered; three life goals and three ambitions; four moments, three shared memories and their talk, three quirks with their dreams and words over the head; six dreams that change something: their rules, workers, play-outs on the map, the sparring bout's one hurt through the budget, every age, plain words and no countdowns, no god, the defs read by name from the player's active mods, nothing saved of its own).");
Console.WriteLine($"Checked {Round8GodsCouncilTests.Run(Check)} things about the content round 8's gods and council (eight happenings of the gods after every older one: the fish in the rain, the cat on the graves, the snow banked up, the clean ground, the lost caravan, a good turn repaid, fed in the night, the cat in the stores; each its own god's, on the gods' pace, in the frame's hour and steps, named only where the colony is sure, a dev action each, saved small, nobody hurt; ten council questions: the water too rough, travellers in the cold, made for the cold, the damp floors, their fire at the edge, the winter remembered, the sleeper's casket, short of power at night, afraid of the dark, the newcomer's own ways; their rules, workers, answers on the map, lands, seasons and ages, the mods' defs by name).");


Console.WriteLine($"Checked {Round8EventsTests.Run(Check)} things about the content round's eighth part, its events on the map, visitors, missions and encounters (the harvest by night, eggs by the water, the pond drawn back, a year of plenty, a winter without snow, the jungle at the walls, the hungry in the deep snow, an early spring; a musher, a fisher from the coast, a prospector; guests up late and a camp up late; dew at first light, a net against the night, the stars they steer by; hands for the ice harvest, fuel for their winter: when the land is in the state each speaks of, their frames, an effect the game keeps, two answers on the map, every age's form, plain words, the player's active mods by name, nothing saved).");
Console.WriteLine($"Checked {ReviewDiplomacyRegionTests.Run(Check)} things found in the review of diplomacy and the region (one of the colony's people lent to a town that is gone sets out for home from where its people went, never lost on no tile; no town given up while one of the colony's people stays there; a pact offered with no enemy in common names none; an envoy kept away a season said not to be coming; Quiet Wonders at the signal fire, the race, the match, the winners and the prize, and dust as a friendly band walks in).");
Console.WriteLine($"Checked {ReviewLivingLandTests.Run(Check)} things found in the review of the living land (the wild follows what the land's spawner brings, PokéWorld's slider first, and lets go of what it followed only for being common; a beast new to the land is new to all of the map's lands; a world event at one home is that home's; the water's old bodies let go; a hungry hunter from beyond the land leaves after a load; a winter rite can ease the land's own cold; Quiet Wonders where the wild runs, plants sicken and wither, a torch is put to them, a tree is tended and the ground sown; the player's save read as the code reads it).");
Console.WriteLine($"Checked {ReviewHeartDecreesHarmTests.Run(Check)} things found in the review of the heart, the decrees and harm (a downing weighs once, not on every load; being downed wears for its first day and a bed looked after is calm; time off put back before a heart is let go; a feast never with a fast or short rations, long hours never with easier days, every card naming what it does not run with; a decree's hediff off anyone no longer the colony's free people; the cards' words; Quiet Wonders at the heart's moments; the harm budget's notes).");
Console.WriteLine($"Checked {QWSweepTests.Run(Check)} things about Quiet Wonders' sweep of Rimfolk's other occurrences (the storyteller's events and dangers, the answers' play-outs, the peoples' events and work, the old powers, PokéWorld's Pokémon and legendary visitors, the familiars, the herds crossing, the founder's grave; every name its own in the player's mods, each Pokémon type's own, the game's own kept as the fallback at each place, none of the game's generic effects left unlooked at, in view only, no words, no god, the notes).");
Console.WriteLine($"Checked {GodWillTests.Run(Check)} things about how much a god wants to involve itself (an indifferent god nobody believes in rare, its call, the believers and its temper each raising it, glad and angry alike, the random base never nothing, every one of the gods' own doings through it, the colonists' own acts at their own pace).");
Console.WriteLine($"Checked {Round9PeopleTests.Run(Check)} things about the content round's ninth part, the people (a coat for the winter, nursed through, a piece for the hall, the year in a book; a bout with someone better, shown how to tend a wound, the herd in before dark, a hot meal out to the field, a look round the old ruins; three life goals and three ambitions; four moments, three shared memories and their talk, three quirks with their dreams and words over the head; five dreams that change something; a herb-doctor, a camel driver, a weaver; three encounters; hands for the orchard, cloth for their winter: their rules, workers, play-outs on the map, the bout's one hurt through the budget, Quiet Wonders' effects with the game's own as the fallback, every age, plain words and no countdowns, no god, the defs read by name from the player's active mods, nothing saved of its own).");
Console.WriteLine($"Checked {Round9WorldTests.Run(Check)} things about the content round 9, the land and the world (eight events on the map: a plant from another land, the birds gathering to go, fog down the hills, the wreck at low tide, the cold come early, drifted in, grazers in the crops at night, the lean winter; eight council questions: the long dark, which trees for the winter, a cellar in the hill, the beachcomber, the felled ground, the herd on the hills, the children and the water, more fruit than anyone can eat; six happenings of the gods, each for a reason of its god's own through one door; five world events: the pass closing, a year of game, the pressing, the bog road, the frost fair; four camps: shepherds, eel-trappers, swineherds, naturalists; their rules, frames, answers on the map, every age, the mods by name).");
Console.WriteLine($"Checked {ReviewQuestsStorylinesTests.Run(Check)} things found in the review of the quests at home and the storylines (a storyline whose ending waits on a fight fades once, never into itself; no part stays under way for good; the beast, the gate's fight and every storyline fight within the shared harm budget, resting it after; a beast walled in stays, calm; the dream's light the god's own to give; the sick still in bed go home when well; a vault card lost falls to its default; a quest at home never waits on a pack for good; the quest guard's mark; Quiet Wonders where the beast comes and the relic is laid).");
Console.WriteLine($"Checked {ReviewAilmentsSetbacksTests.Run(Check)} things found in the review of the everyday ailments, setbacks and pressures (an everyday ailment with a message waits a season after the last, a cold going round never; one cause brings one ailment a day; the notes kept for the colony's people anywhere; nothing of the land through a suit in the vacuum; a case caught from a roommate says so; no nuisance on top of its own ailment; the setbacks' records never keep a pawn let go; the words; the rates against the game's own).");
Console.WriteLine($"Checked {ReviewSaintsPowersBeastsTests.Run(Check)} things found in the review of the saints, the old powers and the beasts (nobody brought back to life asked about or kept as a saint; the damned taken to heart once; a relic set aside with the asker away; a god going by takes the god's will; the dead that come rest their kind in the harm budget; a stampede's blow the hurts' own wound, never on the head; a nemesis back for blood as the hurts allow; no reference to a beast let go saved; a legend waits for the caravan on its way; the casters' card true; the sick pray at a healer saint's place; Quiet Wonders where a saint's day comes, a relic is laid, a stone hums and the dead walk; lighter passes).");
Console.WriteLine($"Checked {ReviewDefenceTradeJourneysTests.Run(Check)} things found in the review of the defence, trade, couriers and journeys (a ruin's door of nobody's open ground to raiders, never a shut door to break; the journey's question at the gate never put away unanswered, and asked again should it be gone; a sale paid by the gate for goods the stores no longer held paid back in part; relief, a work's share or the stall's fee found short coming to nothing; a rider lost in loading taking their beast's place with them; a journey's destination gone said; Quiet Wonders where a load is set down and a party is seen off).");
Console.WriteLine(failures == 0 ? "All tests passed (template math, layout, strain, meetings, pressures, ailments, line memory, good times, tab sizes, calendar, personal stories, clock and caps, faction memory, answers on the map, setbacks, promises kept, what colonists say, the heart's needs, beliefs and diets, animals, other mods)." : failures + " failure(s).");
return failures == 0 ? 0 : 1;
