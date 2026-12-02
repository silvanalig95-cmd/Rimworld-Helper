using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of the portraits in the game (docs/review-portraits-game.md; 2 December 2026): the faults found in the game's
/// side of the portrait kit, each kept fixed, and what was checked to hold. The starting pawns' page reads its pawns' names
/// for the pins and whose each face is in the game being made (never the last game's); a pin goes only to someone of its
/// sex; the creatures' hand-picks past their cap let the earliest go, not the newest; a notable gone from the world lets
/// their face go; the library's work is brought in every frame of the game, not only while a portrait is drawn;
/// "Choose another picture" is offered only where there is another; a creature is noted as missing before any creature
/// picture exists; the last game's effects are let go. Held: the library read only on its triggers, the small portraits'
/// pictures without smaller levels (the second face), Pokémon never in missing.csv.
/// </summary>
public static class ReviewPortraitsGameTests
{
    private static PortraitColour Hex(string h) => PortraitLibraryMath.TryColour(h, out var c) ? c : throw new Exception("bad colour " + h);

    private static PortraitLook Look(PortraitSex sex, PortraitAge age = PortraitAge.Adult) =>
        new PortraitLook { sex = sex, age = age, skin = Hex("#c9a27e"), hairColour = Hex("#2a2a2a"), xenotype = "baseliner", race = "human", baseliner = true };

    private static PortraitRecord Rec(string name, PortraitSex sex, PortraitAge age = PortraitAge.Adult, string pawn = "") =>
        new PortraitRecord { name = name, sex = sex, age = age, skin = Hex("#c9a27e"), skinSet = true, hairColour = Hex("#2a2a2a"), hairColourSet = true, pawn = pawn };

    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the portraits in the game: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        string lib = Code("UI/Faces/PortraitLibrary.cs");
        string keeper = Code("UI/Faces/PortraitKeeper.cs");
        string creatures = Code("UI/Faces/CreatureLibrary.cs");
        string sources = Code("UI/Faces/PortraitSources.cs");
        string start = Code("UI/Faces/StartingPortraits.cs");
        string inspect = Code("UI/Faces/InspectPortrait.cs");
        string store = Code("UI/Faces/PortraitStore.cs");
        string folder = Code("UI/Faces/PortraitFolder.cs");
        string engine = Code("UI/Faces/FaceEngine.cs");
        string effects = Code("UI/Faces/PortraitEffects.cs");
        string settings = Code("UI/SettingsWindow.cs");
        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Portraits.xml"));

        // ================= 1. The starting pawns' page: its pawns' names, and whose each face is in the game being made =================

        string readNames = Between(lib, "private void ReadNames()", "private static PortraitLibraryMath.PinNames NamesOf(");
        C(readNames.Contains("Current.Game?.InitData?.startingAndOptionalPawns") && readNames.Contains("if (Current.ProgramState != ProgramState.Playing)")
          && readNames.Contains("!ids.Add(c.thingIDNumber)"),
            "before the game starts the pins are read against the starting pawns' page (the game's lists of the colony's people are empty there), each pawn once");
        C(readNames.Contains("bool moved = was.Count != pinOwners.Count") && readNames.Contains("| moved)") && readNames.Contains("ownersVersion = int.MinValue;"),
            "a pin that comes to name someone else has whose each face is read again, not only a pin that becomes free");
        string trial = Between(lib, "private int DecideTrial(Pawn p)", "private string ChooseTrial(");
        C(trial.Contains("ReadOwners(PortraitKeeper.Instance);") && trial.IndexOf("ReadOwners(PortraitKeeper.Instance);", StringComparison.Ordinal) < trial.IndexOf("PortraitLibraryMath.Pick(", StringComparison.Ordinal),
            "a trial pick on the page reads whose each face is in the game being made first: the faces the last game's colonists held are offered, a face pinned to another pawn on the page is not");
        C(trial.Contains("!Taken(records[root].Character, id)") && trial.Contains("RootOf(pin.index) == root || StartingPortraits.ChosenByHand(id)")
          && start.Contains("public static bool ChosenByHand(int id) => picks.TryGetValue(id, out var t) && t.byHand;"),
            "a trial pick held on the page gives way to a picture pinned to them (as it would the moment the game starts) and to a face pinned to another, never a picture chosen by hand");
        C(trial.Contains("StartingPortraits.TakenByOther(c, id)") && !trial.Contains("keeper.Set(") && !trial.Contains("keeper.Reserve("),
            "the page's trial picks are still never kept or reserved, and never a face another pawn on the page holds");

        // ================= 2. A pin goes only to someone of its sex =================

        var pin = Rec("Portrait_colonists_Mara_01", PortraitSex.Female, PortraitAge.Young, "Mara");
        var any = Rec("Portrait_colonists_Sam_01", PortraitSex.Any, PortraitAge.Young, "Sam");
        C(PortraitLibraryMath.PinFit(pin, Look(PortraitSex.Female)) == 2 && PortraitLibraryMath.PinFit(pin, Look(PortraitSex.Male)) == 0,
            "a picture pinned to Mara fits a woman of her stage, and never a man who shares her name (a namesake in another save is someone else)");
        C(!PortraitLibraryMath.PinFor(Look(PortraitSex.Male), new List<PortraitRecord> { pin }, _ => true).Any
          && PortraitLibraryMath.PinFor(Look(PortraitSex.Female), new List<PortraitRecord> { pin }, _ => true).Any,
            "the namesake of the other sex gets no pin, the woman it was made for does");
        C(PortraitLibraryMath.PinFit(any, Look(PortraitSex.Male)) == 2 && PortraitLibraryMath.PinFit(any, Look(PortraitSex.Female)) == 2,
            "a pinned picture that names no sex fits either");
        C(!PortraitLibraryMath.StillFits(pin, Look(PortraitSex.Male)) && PortraitLibraryMath.StillFits(pin, Look(PortraitSex.Female)),
            "a pinned picture corrected to the other sex no longer fits its holder (they are picked again)");
        C(!PortraitLibraryMath.PickAgain(true, PortraitStage.Grown, PortraitStage.Grown, pin.name, true, PortraitLibraryMath.PinFit(pin, Look(PortraitSex.Male)), false, 1, 1, "w", "w",
              PortraitLibraryMath.PinFit(pin, Look(PortraitSex.Male))),
            "a picture already kept is not taken away by it (kept for good, as before)");

        // ================= 3. The creatures' hand-picks past their cap =================

        // The old way, shown on a dictionary: the first entry let go, where a dictionary lays a new entry where one was taken out.
        var old = new Dictionary<int, string>();
        void OldSet(int id, string pic, int most)
        {
            old.Remove(id);
            old[id] = pic;
            while (old.Count > most) old.Remove(old.Keys.First());
        }
        for (int i = 0; i < 10; i++) OldSet(i, "p" + i, 10);
        OldSet(100, "new1", 10);
        OldSet(101, "new2", 10);
        C(old.ContainsKey(100) && !old.ContainsKey(101),
            "(the fault) the old way let the newest choice go at once once the cap was reached, after the first one past it");

        var picks = new Dictionary<int, string>();
        var order = new List<int>();
        for (int i = 0; i < 10; i++) CreaturePortraitMath.KeepPick(picks, order, i, "p" + i, 10);
        CreaturePortraitMath.KeepPick(picks, order, 100, "new1", 10);
        CreaturePortraitMath.KeepPick(picks, order, 101, "new2", 10);
        CreaturePortraitMath.KeepPick(picks, order, 102, "new3", 10);
        C(picks.Count == 10 && picks.ContainsKey(100) && picks.ContainsKey(101) && picks.ContainsKey(102) && !picks.ContainsKey(0) && !picks.ContainsKey(1) && !picks.ContainsKey(2),
            "now every new choice is kept and the earliest chosen are let go");
        CreaturePortraitMath.KeepPick(picks, order, 3, "p3again", 10);
        CreaturePortraitMath.KeepPick(picks, order, 103, "new4", 10);
        C(picks.ContainsKey(3) && picks[3] == "p3again" && !picks.ContainsKey(4) && order.Last() == 103,
            "a creature chosen for again counts from its new choice, so the next one past the cap lets the next earliest go");
        CreaturePortraitMath.KeepPick(picks, order, 5, "", 10);
        C(!picks.ContainsKey(5) && !order.Contains(5) && picks.Count == order.Count, "a choice let go (its picture deleted) leaves both");
        var saved = CreaturePortraitMath.InOrder(picks, order);
        C(saved.Keys.SequenceEqual(order) && CreaturePortraitMath.OrderOf(saved).SequenceEqual(order),
            "saved earliest first and read back in that order (the save's format as before: the same dictionary of ids and pictures)");
        C(keeper.Contains("CreaturePortraitMath.KeepPick(creaturePicks, creatureOrder, id, picture, MaxCreaturePicks)")
          && keeper.Contains("creaturePicks = CreaturePortraitMath.InOrder(creaturePicks, creatureOrder);") && keeper.Contains("creatureOrder = CreaturePortraitMath.OrderOf(creaturePicks);")
          && !keeper.Contains("creaturePicks.Keys.First()"),
            "the keeper keeps its creatures' choices that way, saved in their order and read back in it");

        // ================= 4. A notable gone from the world =================

        var notables = new List<(int id, bool reserved)> { (1, false), (2, false), (3, true), (4, false) };
        var known = new List<int> { 1, 2, 3 };
        Func<int, bool> still = id => id == 1;
        var everyMinute = PortraitLibraryMath.NotablesToLetGo(notables, known, null, still);
        C(everyMinute.SetEquals(new[] { 2, 3 }), "every minute: one found who no longer matters, or is one of the colony's own now, lets the notable's hold go; one not found keeps it");
        var onceAGame = PortraitLibraryMath.NotablesToLetGo(notables, known, new List<int>(), still);
        C(onceAGame.SetEquals(new[] { 2, 3, 4 }), "once a game, after every notable was looked for in the world: one not found anywhere (the game let them go) lets it go too");
        string sweep = Between(lib, "private void SweepNotables(PortraitKeeper keeper)", "private bool GivesWay(");
        C(sweep.Contains("if (!notablesLookedUp && notables.Any(k => !known.ContainsKey(k.id)))") && sweep.Contains("PawnsFinder.All_AliveOrDead") && sweep.Contains("notablesLookedUp = true;")
          && Between(lib, "public void NewGame()", "// ----").Contains("notablesLookedUp = false;"),
            "the game looks every other notable up in the world once a game (a new game or a loaded one looks again)");

        // ================= 5. The library's work brought in every frame of the game =================

        string update = Between(keeper, "public override void GameComponentUpdate()", "public override void StartedNewGame()");
        C(update.Contains("PortraitStore.Pump();") && update.Contains("CouncilLog.ErrorOnce("),
            "every frame of the game the store's pump runs (the folder read, the pictures loaded, the lists written at a save, the day's look at the colony), not only while a portrait is drawn");
        C(store.Contains("if (pumped == Time.frameCount) return;"), "at most once a frame, whoever calls it");
        C(Between(settings, "case \"portraitFolderRow\":", "return;").Contains("PortraitStore.Pump();"),
            "the folder's row in the settings brings its reading in too, so \"Reload the library\" answers on the main menu");
        foreach (var (name, file) in new[] { ("people.csv", Code("UI/Faces/PortraitPeople.cs")), ("variants-wanted.csv", Code("UI/Faces/PortraitVariants.cs")) })
            C(file.Contains("if (writing || PortraitFolder.Folder.Length == 0) return;") && file.Contains("writing = false;"),
                name + ": a second write waits for the first to come back (which the pump now brings every frame)");

        // ================= 6. "Choose another picture" only where there is another =================

        string canChoose = Between(lib, "public bool CanChoose(Pawn p, out bool onlyTheirs)", "public string ChooseAnother(");
        C(canChoose.Contains("PortraitLibraryMath.NextChoice(choices, records, now) >= 0") && canChoose.Contains("onlyTheirs = choices.Count > 0;"),
            "offered only where a picture other than the one they have may stand for them");
        var recs = new List<PortraitRecord> { Rec("a", PortraitSex.Male), Rec("b", PortraitSex.Male) };
        C(PortraitLibraryMath.NextChoice(new List<int> { 0 }, recs, "a") < 0 && PortraitLibraryMath.NextChoice(new List<int> { 0 }, recs, "") == 0
          && PortraitLibraryMath.NextChoice(new List<int> { 0, 1 }, recs, "a") == 1,
            "their own the only choice: nothing to choose; none kept yet or another there: one to choose");
        string choicesFor = Between(lib, "private List<int> ChoicesFor(", "public bool CanChoose(Pawn p) =>");
        C(choicesFor.Contains("ReadOwners(PortraitKeeper.Instance);") && choicesFor.Contains("trial && StartingPortraits.TakenByOther(c, id)")
          && lib.Contains("var choices = ChoicesFor(p, look, out string had);") && lib.Contains("var choices = ChoicesFor(p, look, out string now);"),
            "the menu, the game and the starting pawns' page step through the same choices, with whose each face is read first");
        C(inspect.Contains("!lib.CanChoose(p, out bool onlyTheirs)") && start.Contains("!lib.CanChoose(p, out bool onlyTheirs)")
          && Regex.IsMatch(keyed, "<CC_Portrait_ChooseOnlyOne>[^<]+</CC_Portrait_ChooseOnlyOne>"),
            "greyed out with the reason: their picture is the only one that fits them, or none fits");

        // ================= 7. A creature noted as missing before any creature picture exists =================

        string noteWithout = Between(creatures, "public void NoteWithout(Pawn p)", "public CreatureRecord ShownFor(");
        C(noteWithout.Contains("records.Count > 0 || !notedWithout.Add(p.thingIDNumber)") && noteWithout.Contains("Note(p);")
          && noteWithout.Contains("portraitCreatures"),
            "a creature shown while the library has no creature pictures at all is noted all the same, once each, with the setting on");
        C(sources.Contains("s.NoteWithout(p);"), "asked where the creature's picture is asked for");
        string note = Between(creatures, "private void Note(Pawn p)", "public void NoteWithout(");
        C(note.IndexOf("if (PokeWorldLink.IsPokemon(p)) return;", StringComparison.Ordinal) >= 0
          && note.IndexOf("if (PokeWorldLink.IsPokemon(p)) return;", StringComparison.Ordinal) < note.IndexOf("PortraitNeeds.NoteCreature(", StringComparison.Ordinal),
            "(held) never a Pokémon in missing.csv, by either way (0.306.1)");

        // ================= 8. The last game's effects =================

        C(effects.Contains("public static void NewGame() => entries.Clear();") && Between(engine, "private static void NewGameCheck()", "private static void DrainForgotten()").Contains("PortraitEffects.NewGame();"),
            "a new game or a loaded one lets go of what was read of the last game's people for their effects (the ids start again)");

        // ================= What was checked to hold =================

        string load = Between(lib, "private bool Load()", "public IReadOnlyDictionary<string, PictureFile> ExpressionsOf(");
        C(load.Contains("if (loadedVersion == PortraitFolder.Version) return true;") && load.Contains("PortraitLibraryMath.LibraryProblems(records)")
          && creatures.Contains("if (loadedVersion == PortraitFolder.Version) return true;"),
            "(held) the library is built again only when the folder's records change, its problems looked for then (not each frame: the audit's guess)");
        var startCalls = Regex.Matches(string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText)), @"PortraitFolder\.Start\(").Count;
        C(folder.Contains("public static void GameStarted()") && folder.Contains("if (reading || Time.realtimeSinceStartup - readAt < FreshFor) return;") && startCalls == 1
          && settings.Contains("PortraitFolder.Start(true);"),
            "(held) the folder is read when the game starts, when a game starts or loads, and on \"Reload the library\" (and a failed reading tried again), never while playing");
        var faces = Directory.GetFiles(Path.Combine(src, "UI", "Faces"), "*.cs");
        var made = faces.SelectMany(f => Regex.Matches(File.ReadAllText(f), @"new Texture2D\([^)]*\)").Cast<Match>().Select(m => (Path.GetFileName(f), m.Value))).ToList();
        var withLevels = made.Where(m => Regex.IsMatch(m.Value, @",\s*true\s*\)$")).ToList();
        C(made.Count > 5 && withLevels.Count == 1 && withLevels[0].Item1 == "FaceEngine.cs",
            "(held) no picture of a person is made with smaller levels of its own (1.7 draws them shifted: the second face in the small portraits); only the soft light behind the head has them");
        C(Between(Code("UI/Faces/FaceEnginePictures.cs"), "private static void DrawPicture(", "private static Texture GreyPicture(").Split(new[] { "PortraitStore.Sized(pic.texture" }, StringSplitOptions.None).Length == 3,
            "(held) the small and round portraits draw the copy of the picture that fits their size");
        C(store.Contains("UnityEngine.Object.Destroy(f.texture);") && store.Contains("if (c != null) UnityEngine.Object.Destroy(c);") && store.Contains("if (f.gone)")
          && store.Contains("Forgotten(f);"),
            "(held) a picture let go has its textures destroyed, and one deleted while it was read is never made");
        C(keeper.Contains("Scribe_Values.Look(ref id, \"id\");") && !Regex.IsMatch(keeper, @"Scribe_References|LookMode\.Reference"),
            "(held) the keeper saves ids, never a reference to a pawn");
        return n;
    }
}
