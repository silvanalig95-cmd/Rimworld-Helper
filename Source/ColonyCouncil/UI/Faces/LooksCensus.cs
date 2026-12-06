using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The looks census (the player, 5 December 2026, docs/HANDOFF.md, "the looks catalogue": "And looks catalog, yes,
    /// please. Go ahead."): Rimfolk's settings, Portraits, "Count the looks". In a loaded game, with the library folder set:
    /// <list type="bullet">
    /// <item>Contact sheets first: every hairstyle's, beard's, head's and tattoo's own texture, each in a cell of its own
    /// over a plain head or body, labelled with its def name, written to the library folder's looks-sheets (hair-01.png ...)
    /// with index.csv naming each cell, its mod, label and the record's word for it (a hair's length also measured from
    /// its texture, as the portraits do).</item>
    /// <item>Then <see cref="LooksCensusMath.PerKind"/> grown-ups of every kind (each xenotype as a human, and each other
    /// humanlike race) made in memory with the game's own generator, among the world's factions that bring the kind (else
    /// all of them, in turn, so their cultures' styles count), never placed on a map or in the world: what each has is
    /// counted (<see cref="LooksCensusMath.Whats"/>), then their relations are cleared and they are discarded. Written to
    /// looks-census.csv.</item>
    /// <item>Then, drawn by the game itself, four people of every kind and sex whole and every creature
    /// (<c>LooksCensusFigures.cs</c>: body-01.png ..., creature-01.png ..., in the same index.csv).</item>
    /// </list>
    /// The game is paused while it runs; each frame spends at most <see cref="LooksCensusMath.FrameBudgetMs"/> on it, and
    /// Stop writes what was counted so far. Tools/PortraitArt/looks_census.py reads both files into the catalogue.
    /// </summary>
    public static class LooksCensus
    {
        /// <summary>Whether it can run now, and if not, why (shown on the greyed button).</summary>
        public static bool CanRun(out string why)
        {
            why = null;
            if (Current.ProgramState != ProgramState.Playing || Find.FactionManager == null) why = "CC_LooksCensus_NoGame".Translate().Resolve();
            else if (PortraitFolder.Folder.Length == 0) why = "CC_LooksCensus_NoFolder".Translate().Resolve();
            else if (Find.WindowStack.IsOpen<Dialog_LooksCensus>()) why = "CC_LooksCensus_Open".Translate().Resolve();
            return why == null;
        }

        public static void Open()
        {
            if (CanRun(out string why)) Find.WindowStack.Add(new Dialog_LooksCensus());
            else Messages.Message(why, MessageTypeDefOf.RejectInput, false);
        }

        [DebugAction("Rimfolk", "Portraits: count the looks", allowedGameStates = AllowedGameStates.Playing)]
        private static void DebugOpen() => Open();
    }

    /// <summary>The census's window: what it is doing, two meters, the kind being made, the kinds done, and Stop.</summary>
    public partial class Dialog_LooksCensus : FramedWindow
    {
        private enum Phase
        {
            Sheets,
            People,
            Bodies,
            Creatures,
            Writing,
            Done
        }

        private sealed class Kind
        {
            public string name, race, label, mod;
            public XenotypeDef xenotype;
            public List<PawnKindDef> raceKinds;
            public Texture2D icon;
            public List<Faction> factions;
            public int made, failed, inARow;
        }

        private sealed class Item
        {
            public string what, defName, mod, label, path, word = "", measured = "", texture = "";
            public bool face = true;
            // A hairstyle's word from its def (PortraitLibraryMath.HairFromDef), null where only its texture tells.
            public PortraitHairStyle? fromWords;
        }

        private Phase phase = Phase.Sheets;
        private readonly string folder;
        private readonly List<Kind> kinds = new List<Kind>();
        private readonly List<Item> items = new List<Item>();
        private readonly LooksCensusMath.Tally tally = new LooksCensusMath.Tally();
        private readonly StringBuilder index = new StringBuilder();
        private readonly List<Kind> done = new List<Kind>();
        private readonly HashSet<int> worldBefore = new HashSet<int>();
        private int itemAt, kindAt, sheetsWritten, sheetsAll, sheetsFailed, itemsFailed, leftover, writesPending;
        private bool stopped;
        private string error, writeError, title, sub, finished, sheetError, itemError, step;
        private byte[] sheet;
        private string sheetWhat;
        private int sheetNo = -1, sheetW, sheetH;
        private readonly Dictionary<string, int> ofWhat = new Dictionary<string, int>();   // the pictures of each kind drawn so far
        private Texture2D headTex, bodyTex;

        protected override string FrameTitle => title ?? "";

        protected override Texture2D FrameIcon => Icons.CatBiotech;

        public override Vector2 InitialSize => new Vector2(Mathf.Min(620f, UI.screenWidth - 40f), Mathf.Min(680f, UI.screenHeight - 40f));

        public Dialog_LooksCensus() : base("LooksCensus")
        {
            forcePause = true;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = false;
            closeOnCancel = false;
            folder = PortraitFolder.Folder;
            title = "CC_LooksCensus_Title".Translate().Resolve();
            try
            {
                Gather();
            }
            catch (Exception e)
            {
                error = e.Message;
                CouncilLog.ErrorOnce("looks census: gathering the kinds and pictures", e);
                phase = Phase.Done;
                finished = "CC_LooksCensus_NotStarted".Translate(error.Named("WHY")).Resolve();
            }
            sub = "CC_LooksCensus_Sub".Translate(LooksCensusMath.PerKind.Named("COUNT"), kinds.Count.Named("KINDS"), creatureCells.Count.Named("CREATURES")).Resolve();
        }

        // ---------------- What it makes and draws ----------------

        private void Gather()
        {
            foreach (var p in Find.WorldPawns.AllPawnsAliveOrDead)
                if (p != null)
                    worldBefore.Add(p.thingIDNumber);
            var humanFactions = Find.FactionManager.AllFactionsListForReading
                .Where(f => f != null && !f.IsPlayer && f.def.humanlikeFaction && f.def.basicMemberKind?.race == ThingDefOf.Human).ToList();
            if (ModsConfig.BiotechActive)
                foreach (var x in DefDatabase<XenotypeDef>.AllDefsListForReading)
                {
                    var own = humanFactions.Where(f => Brings(f, x)).ToList();
                    kinds.Add(new Kind
                    {
                        name = x.defName, race = ThingDefOf.Human.defName, label = x.LabelCap.Resolve(), mod = ModOf(x), xenotype = x, icon = x.Icon,
                        factions = own.Count > 0 ? own : humanFactions
                    });
                }
            else
                kinds.Add(new Kind
                    { name = "Baseliner", race = ThingDefOf.Human.defName, label = ThingDefOf.Human.LabelCap.Resolve(), mod = ModOf(ThingDefOf.Human), factions = humanFactions });
            foreach (var r in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (r?.race == null || !r.race.Humanlike || r == ThingDefOf.Human) continue;
                var pk = DefDatabase<PawnKindDef>.AllDefsListForReading.Where(k => k.race == r).ToList();
                if (pk.Count == 0) continue;
                kinds.Add(new Kind { name = r.defName, race = r.defName, label = r.LabelCap.Resolve(), mod = ModOf(r), raceKinds = pk, icon = r.uiIcon });
            }
            foreach (var d in DefDatabase<HairDef>.AllDefsListForReading)
                items.Add(new Item
                {
                    what = "hair", defName = d.defName, mod = ModOf(d), label = d.label, path = d.noGraphic ? null : d.texPath,
                    fromWords = PortraitLibraryMath.HairFromDef(d.defName, d.label, d.texPath, d.styleTags)
                });
            foreach (var d in DefDatabase<BeardDef>.AllDefsListForReading)
                items.Add(new Item
                {
                    what = "beard", defName = d.defName, mod = ModOf(d), label = d.label, path = d.noGraphic ? null : d.texPath,
                    word = PortraitLibraryMath.BeardFromDef(d.defName, d.label, d.texPath, d.styleTags, d.noGraphic).ToString().ToLowerInvariant()
                });
            foreach (var d in DefDatabase<HeadTypeDef>.AllDefsListForReading)
                items.Add(new Item { what = "head", defName = d.defName, mod = ModOf(d), label = d.label ?? "", path = d.graphicPath });
            foreach (var d in DefDatabase<TattooDef>.AllDefsListForReading)
                items.Add(new Item
                {
                    what = "tattoo", defName = d.defName, mod = ModOf(d), label = d.label, path = d.noGraphic ? null : d.texPath,
                    face = d.tattooType == TattooType.Face, word = d.tattooType == TattooType.Face ? "face" : "body"
                });
            headTex = Tex("Things/Pawn/Humanlike/Heads/Male/Male_Average_Normal");
            bodyTex = Tex("Things/Pawn/Humanlike/Bodies/Naked_Male");
            foreach (var what in LooksCensusMath.SheetWhats) sheetsAll += LooksCensusMath.SheetsFor(items.Count(i => i.what == what));
            GatherCreatures();
            index.Append(string.Join(",", LooksCensusMath.IndexColumns)).Append("\r\n");
            ClearOldSheets();
        }

        /// <summary>The faction's people can be of this xenotype: its own set, its usual member's, or a kind of its groups'.</summary>
        private static bool Brings(Faction f, XenotypeDef x)
        {
            var d = f?.def;
            if (d == null) return false;
            try
            {
                if (d.xenotypeSet != null && d.xenotypeSet.Contains(x)) return true;
                if (d.basicMemberKind?.xenotypeSet != null && d.basicMemberKind.xenotypeSet.Contains(x)) return true;
                return d.pawnGroupMakers != null && d.pawnGroupMakers.Any(m => m.options != null && m.options.Any(o => o.kind?.xenotypeSet != null && o.kind.xenotypeSet.Contains(x)));
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string ModOf(Def d) => d?.modContentPack?.PackageIdPlayerFacing?.ToLowerInvariant() ?? "";

        private static Texture2D Tex(string path)
        {
            if (path.NullOrEmpty()) return null;
            return ContentFinder<Texture2D>.Get(path + "_south", false) ?? ContentFinder<Texture2D>.Get(path, false);
        }

        /// <summary>The sheets of an earlier census removed (only the names it writes), so a shorter run leaves none of its own behind.</summary>
        private void ClearOldSheets()
        {
            string dir = Path.Combine(folder, LooksCensusMath.SheetsFolder);
            writesPending++;
            PortraitStore.Run(() =>
            {
                Directory.CreateDirectory(dir);
                foreach (var f in Directory.GetFiles(dir))
                    if (LooksCensusMath.IsSheetFile(Path.GetFileName(f)))
                        File.Delete(f);
                return 0;
            }, (r, ex) =>
            {
                writesPending--;
                if (ex != null) writeError ??= LooksCensusMath.Why(ex.GetType().Name, ex.Message);
            }, false);
        }

        // ---------------- Each frame ----------------

        public override void WindowUpdate()
        {
            base.WindowUpdate();
            PortraitStore.Pump();
            if (phase == Phase.Done) return;
            var clock = Stopwatch.StartNew();
            try
            {
                if (phase == Phase.Sheets)
                {
                    if (writesPending > 0 && sheetNo < 0) return;   // the old sheets cleared first
                    while (clock.Elapsed.TotalMilliseconds < LooksCensusMath.FrameBudgetMs && phase == Phase.Sheets)
                        NextItem();
                }
                else if (phase == Phase.People)
                {
                    int n = 0;
                    while ((n++ == 0 || clock.Elapsed.TotalMilliseconds < LooksCensusMath.FrameBudgetMs) && phase == Phase.People)
                        NextPerson();
                }
                else if (phase == Phase.Bodies || phase == Phase.Creatures)
                {
                    // Drawn while few sheets wait to be written, so their pictures don't pile up in memory.
                    int n = 0;
                    var now = phase;
                    while ((n++ == 0 || clock.Elapsed.TotalMilliseconds < LooksCensusMath.FrameBudgetMs) && phase == now && writesPending <= MostWaiting)
                    {
                        if (now == Phase.Bodies) NextBody();
                        else NextCreature();
                    }
                }
                else if (phase == Phase.Writing && writesPending == 0)
                {
                    phase = Phase.Done;
                    var said = new List<string>();
                    if (error != null) said.Add("CC_LooksCensus_Stopped".Translate(error.Named("WHY")).Resolve());
                    if (writeError != null) said.Add("CC_LooksCensus_Failed".Translate(writeError.Named("WHY")).Resolve());
                    if (error == null && writeError == null)
                        said.Add("CC_LooksCensus_Written".Translate(tally.People.Named("PEOPLE"), bodiesDrawn.Named("BODIES"), creaturesDrawn.Count.Named("CREATURES"),
                            sheetsWritten.Named("SHEETS")).Resolve());
                    if (sheetsFailed > 0) said.Add("CC_LooksCensus_SheetsFailed".Translate(sheetsFailed.Named("COUNT"), sheetError.Named("WHY")).Resolve());
                    if (itemsFailed > 0) said.Add("CC_LooksCensus_ItemsFailed".Translate(itemsFailed.Named("COUNT"), itemError.Named("WHY")).Resolve());
                    if (noKind > 0 && reached >= Phase.Creatures) said.Add("CC_LooksCensus_NoKind".Translate(noKind.Named("COUNT")).Resolve());
                    finished = string.Join(" ", said);
                    error ??= writeError;
                    Messages.Message(finished, error == null ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.RejectInput, false);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("looks census: a frame of its work (" + step + ")", e);
                error = LooksCensusMath.Why(e.GetType().Name, e.Message) + (step.NullOrEmpty() ? "" : "; at " + step);
                FlushSheet();
                Finish();
            }
        }

        // ---------------- The contact sheets ----------------

        private void NextItem()
        {
            if (stopped || itemAt >= items.Count)
            {
                FlushSheet();
                phase = stopped ? Phase.Writing : Phase.People;
                if (!stopped) reached = Phase.People;
                if (stopped) Finish();
                return;
            }
            var it = items[itemAt];
            step = it.what + " " + it.defName;
            ofWhat.TryGetValue(it.what, out int nth);
            ofWhat[it.what] = nth + 1;
            LooksCensusMath.Place(nth, out int sheetIndex, out int cell, out int x, out int yTop);
            if (sheetWhat != it.what || sheetNo != sheetIndex) NewSheet(it.what, sheetIndex, LooksCensusMath.SheetW, LooksCensusMath.SheetH);
            try
            {
                Draw(it, x, yTop);
            }
            catch (Exception e)
            {
                // One picture that can't be drawn leaves its cell as it is; the rest of the census goes on.
                itemsFailed++;
                it.texture = "error";
                itemError ??= step + ": " + LooksCensusMath.Why(e.GetType().Name, e.Message);
                CouncilLog.ErrorOnce("looks census: drawing " + step, e);
            }
            index.Append(LooksCensusMath.IndexLine(LooksCensusMath.SheetName(it.what, sheetIndex), cell, it.what, it.defName, it.mod, it.label, it.word, it.measured, it.texture))
                .Append("\r\n");
            itemAt++;
        }

        private void Draw(Item it, int x, int yTop)
        {
            int w = LooksCensusMath.SheetW, h = LooksCensusMath.SheetH, s = LooksCensusMath.Picture;
            int px = x + LooksCensusMath.Pad, py = yTop + LooksCensusMath.Pad;
            LooksCensusMath.Fill(sheet, w, h, px, py, s, s, LooksCensusMath.BoxR, LooksCensusMath.BoxG, LooksCensusMath.BoxB);
            var tex = Tex(it.path);
            byte[] own = tex != null ? PortraitGpu.Read(tex, s, s, Vector2.one, Vector2.zero) : null;
            it.texture = it.path == null ? "none" : own == null ? "missing" : "found";
            if (it.what == "hair")
            {
                var shape = own != null ? PortraitLibraryMath.HairFromShape(LooksCensusMath.RowsFromTop(own, s, s), s) : null;
                it.measured = shape?.ToString().ToLowerInvariant() ?? "";
                // As the portraits read it (PortraitReader.HairOf): no graphic is bald, else its words, else its texture's shape.
                it.word = it.path == null ? "bald" : (it.fromWords ?? shape)?.ToString().ToLowerInvariant() ?? "";
            }
            // What it is drawn on: a plain head under hair, beards and face tattoos, a body under body tattoos.
            if (it.what == "hair" || it.what == "beard" || it.what == "tattoo" && it.face) Layer(headTex, px, py, LooksCensusMath.SkinTint);
            else if (it.what == "tattoo") Layer(bodyTex, px, py, LooksCensusMath.SkinTint);
            if (own != null)
            {
                bool grey = LooksCensusMath.IsGrey(own);
                var tint = !grey ? LooksCensusMath.NoTint : it.what == "head" ? LooksCensusMath.SkinTint : it.what == "tattoo" ? LooksCensusMath.InkTint : LooksCensusMath.HairTint;
                LooksCensusMath.Over(sheet, w, h, px, py, own, s, s, tint[0], tint[1], tint[2]);
            }
            else if (it.path != null)
            {
                // No texture found: a crossed frame.
                LooksCensusMath.Frame(sheet, w, h, px + 20, py + 20, s - 40, s - 40, 150, 70, 60);
                for (int i = 0; i < s - 40; i++) LooksCensusMath.Fill(sheet, w, h, px + 20 + i, py + 20 + i, 2, 2, 150, 70, 60);
            }
            LooksCensusMath.Frame(sheet, w, h, px - 1, py - 1, s + 2, s + 2, LooksCensusMath.EdgeR, LooksCensusMath.EdgeG, LooksCensusMath.EdgeB);
            // The label: the def name on up to two lines, the record's word or the measure in a quieter ink.
            int perLine = (LooksCensusMath.CellW - 6) / LooksCensusMath.Advance;
            var lines = LooksCensusMath.LabelLines(it.defName, perLine);
            int ly = py + s + 4;
            foreach (var line in lines)
            {
                LooksCensusMath.Letters(sheet, w, h, x + 3, ly, line, 1, 236, 232, 222);
                ly += LooksCensusMath.GlyphH + 2;
            }
            string note = it.what == "hair" ? it.word + (it.measured.Length > 0 && it.measured != it.word ? " (" + it.measured + ")" : "") : it.word;
            if (!note.NullOrEmpty() && lines.Count < 2) LooksCensusMath.Letters(sheet, w, h, x + 3, ly, note, 1, 160, 168, 150);
            else if (!note.NullOrEmpty())
                LooksCensusMath.Letters(sheet, w, h, x + LooksCensusMath.CellW - 3 - LooksCensusMath.TextWidth(note, 1), py + 3, note, 1, 160, 168, 150);
        }

        private void Layer(Texture2D tex, int px, int py, float[] tint)
        {
            if (tex == null) return;
            int s = LooksCensusMath.Picture;
            var bytes = PortraitGpu.Read(tex, s, s, Vector2.one, Vector2.zero);
            if (bytes == null) return;
            var t = LooksCensusMath.IsGrey(bytes) ? tint : LooksCensusMath.NoTint;
            LooksCensusMath.Over(sheet, LooksCensusMath.SheetW, LooksCensusMath.SheetH, px, py, bytes, s, s, t[0], t[1], t[2]);
        }

        /// <summary>
        /// The sheet drawn so far encoded and written on a worker thread. A sheet that can't be encoded or written is
        /// noted (<see cref="sheetsFailed"/>) and the census goes on: the people's count matters most.
        /// </summary>
        private void FlushSheet()
        {
            if (sheet == null || sheetNo < 0) return;
            string name = LooksCensusMath.SheetName(sheetWhat, sheetNo);
            byte[] png;
            try
            {
                png = PortraitGpu.Png(sheet, sheetW, sheetH);
                if (png == null || png.Length == 0) throw new InvalidOperationException("the picture could not be encoded");
            }
            catch (Exception e)
            {
                sheet = null;
                SheetFailed(name, e);
                return;
            }
            sheet = null;
            string path = Path.Combine(folder, LooksCensusMath.SheetsFolder, name);
            writesPending++;
            PortraitStore.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if (!PortraitDeleteMath.Attempt(() => PortraitDeleteMath.WriteSafely(path, png), PortraitDeleteMath.Tries, ms => Thread.Sleep(ms), out var err))
                    throw err ?? new IOException("not writable");
                return 0;
            }, (r, ex) =>
            {
                writesPending--;
                if (ex != null) SheetFailed(name, ex);
                else sheetsWritten++;
            }, false);
        }

        /// <summary>The sheet drawn so far written, and a new one begun: <paramref name="w"/> by <paramref name="h"/>, all its ground.</summary>
        private void NewSheet(string what, int no, int w, int h)
        {
            FlushSheet();
            sheetWhat = what;
            sheetNo = no;
            sheetW = w;
            sheetH = h;
            sheet = new byte[w * h * 4];
            LooksCensusMath.Fill(sheet, w, h, 0, 0, w, h, LooksCensusMath.GroundR, LooksCensusMath.GroundG, LooksCensusMath.GroundB);
        }

        private void SheetFailed(string name, Exception e)
        {
            sheetsFailed++;
            sheetError ??= name + ": " + LooksCensusMath.Why(e.GetType().Name, e.Message);
            CouncilLog.ErrorOnce("looks census: a contact sheet (" + name + ")", e);
        }

        // ---------------- The people ----------------

        private void NextPerson()
        {
            if (stopped || kindAt >= kinds.Count)
            {
                if (stopped) Finish();
                else StartBodies();
                return;
            }
            var k = kinds[kindAt];
            step = k.name;
            if (k.made >= LooksCensusMath.PerKind || k.inARow >= LooksCensusMath.FailsInARow)
            {
                done.Add(k);
                kindAt++;
                return;
            }
            int turn = k.made + k.failed;
            // Men and women in turn (a kind whose genes make it one sex is made so whatever is asked).
            Gender sex = LooksCensusMath.MaleNext(turn) ? Gender.Male : Gender.Female;
            Pawn p = null;
            try
            {
                p = Make(k, sex, turn);
                if (p == null) throw new InvalidOperationException("no pawn made");
                Count(k, p);
                k.made++;
                k.inARow = 0;
            }
            catch (Exception e)
            {
                k.failed++;
                k.inARow++;
                tally.Failed(k.name, k.race);
                CouncilLog.WarnOnce("Looks census: a " + k.name + " could not be made (" + e.GetType().Name + ": " + e.Message + "); counted as failed.");
            }
            finally
            {
                Discard(p);
            }
        }

        private static Pawn Make(Kind k, Gender? sex, int turn)
        {
            PawnKindDef kind;
            Faction faction = null;
            if (k.raceKinds != null)
            {
                kind = k.raceKinds[turn % k.raceKinds.Count];
                if (kind.defaultFactionDef != null) faction = Find.FactionManager.FirstFactionOfDef(kind.defaultFactionDef);
            }
            else
            {
                faction = k.factions.Count > 0 ? k.factions[turn % k.factions.Count] : null;
                kind = faction?.def.basicMemberKind ?? PawnKindDefOf.Villager;
            }
            var req = new PawnGenerationRequest(kind, faction, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true, canGeneratePawnRelations: false,
                colonistRelationChanceFactor: 0f, allowAddictions: false, allowPregnant: false, fixedGender: sex, developmentalStages: DevelopmentalStage.Adult,
                forbidAnyTitle: true, dontGiveWeapon: true, forcedXenotype: k.xenotype);
            return PawnGenerator.GeneratePawn(req);
        }

        private void Count(Kind k, Pawn p)
        {
            string sex = p.gender == Gender.Male ? "male" : p.gender == Gender.Female ? "female" : "none";
            tally.Person(k.name, k.race, sex);
            void Add(string what, string value) => tally.Add(k.name, sex, what, value);
            Add("hair", p.story?.hairDef?.defName);
            Add("beard", p.style?.beardDef?.defName);
            Add("head", p.story?.headType?.defName);
            Add("body", p.story?.bodyType?.defName);
            Add("faceTattoo", p.style?.FaceTattoo?.defName);
            Add("bodyTattoo", p.style?.BodyTattoo?.defName);
            string hairGene = null, skinGene = null, skinOver = null, eyeGene = null;
            var genes = p.genes?.GenesListForReading;
            if (genes != null)
                foreach (var g in genes)
                {
                    var d = g?.def;
                    if (d == null || !g.Active) continue;
                    if (d.hairColorOverride.HasValue) hairGene = d.defName;
                    if (d.skinColorBase.HasValue) skinGene = d.defName;
                    if (d.skinColorOverride.HasValue || d.skinIsHairColor) skinOver = d.defName;
                    if (eyeGene == null && d.renderNodeProperties != null && d.renderNodeProperties.Any(EyeNode)) eyeGene = d.defName;
                }
            Add("hairGene", hairGene);
            Add("skinGene", skinGene);
            Add("skinOverride", skinOver);
            Add("eyeGene", eyeGene);
            if (p.story != null)
            {
                var hc = p.story.HairColor;
                Add("hairColour", PortraitFolderMath.HairWord(new PortraitColour(hc.r, hc.g, hc.b)));
                var sc = p.story.SkinColor;
                Add("skinColour", PortraitFolderMath.SkinWord(new PortraitColour(sc.r, sc.g, sc.b)));
            }
        }

        /// <summary>A gene's drawing on the eyes (the game's eye node, or a texture named for eyes, not brows).</summary>
        private static bool EyeNode(PawnRenderNodeProperties n)
        {
            if (n == null) return false;
            if (n is PawnRenderNodeProperties_Eye) return true;
            string path = n.texPath ?? "";
            return path.IndexOf("eye", StringComparison.OrdinalIgnoreCase) >= 0 && path.IndexOf("brow", StringComparison.OrdinalIgnoreCase) < 0;
        }

        /// <summary>Gone without a trace: their relations cleared, then discarded (never placed in the world).</summary>
        private static void Discard(Pawn p)
        {
            if (p == null) return;
            try
            {
                p.relations?.ClearAllRelations();
                Arrivals.Discard(p);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("looks census: discarding a person made for counting", e);
            }
        }

        // ---------------- The end ----------------

        /// <summary>Anyone the generator left among the world's pawns since the census began discarded, then both files written.</summary>
        private void Finish()
        {
            if (phase == Phase.Writing || phase == Phase.Done) return;
            phase = Phase.Writing;
            try
            {
                var extra = Find.WorldPawns.AllPawnsAliveOrDead.Where(p => p != null && !worldBefore.Contains(p.thingIDNumber) && !p.Spawned).ToList();
                foreach (var p in extra)
                    if (!Find.FactionManager.AllFactionsListForReading.Any(f => f.leader == p))
                    {
                        Discard(p);
                        leftover++;
                    }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("looks census: the world's pawns after it", e);
            }
            string run = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "; RimWorld " + VersionControl.CurrentVersionStringWithRev + "; "
                         + LooksCensusMath.PerKind + " a kind" + (stopped ? "; stopped early" : "") + (leftover > 0 ? "; " + leftover + " left in the world discarded" : "");
            string census = tally.Csv(run), idx = index.ToString(), dir = folder;
            writesPending++;
            PortraitStore.Run(() =>
            {
                Directory.CreateDirectory(Path.Combine(dir, LooksCensusMath.SheetsFolder));
                Write(Path.Combine(dir, LooksCensusMath.CensusFile), census);
                Write(Path.Combine(dir, LooksCensusMath.SheetsFolder, LooksCensusMath.IndexFile), idx);
                return 0;
            }, (r, ex) =>
            {
                writesPending--;
                if (ex != null) writeError ??= LooksCensusMath.Why(ex.GetType().Name, ex.Message);
            }, false);
        }

        private static void Write(string path, string text)
        {
            if (!PortraitDeleteMath.Attempt(() => PortraitDeleteMath.WriteSafely(path, text, true), PortraitDeleteMath.Tries, ms => Thread.Sleep(ms), out var err))
                throw err ?? new IOException("not writable");
        }

        public override void PreClose()
        {
            base.PreClose();
            if (phase != Phase.Writing && phase != Phase.Done)
            {
                stopped = true;
                FlushSheet();
                Finish();
            }
        }

        public override void PostClose()
        {
            base.PostClose();
            ForgetPreview();
        }

        // ---------------- The window ----------------

        protected override void DoFramedContents(Rect inRect)
        {
            float y = TitleTop(inRect, title);
            float x = inRect.x + 12f, w = inRect.width - 24f;
            y += UiKit.Paragraph(x, y, w, sub, UiKit.Faint) + 8f;
            // Where it is: its four steps, those done in done's colour, the one under way gold.
            y += UiKit.Steps(x, y, w, StepWords(), StepAt()) + 6f;
            // The pictures of the step drawing now (or drawn last) and the people, each as a meter with its count.
            PictureMeter(new Rect(x, y, w, UiKit.MeterHeight));
            y += UiKit.MeterHeight + 8f;
            int wanted = kinds.Count * LooksCensusMath.PerKind;
            UiKit.Meter(new Rect(x, y, w, UiKit.MeterHeight), wanted > 0 ? Mathf.Clamp01((tally.People + tally.Failures) / (float)wanted) : 1f, UiKit.Cool,
                "CC_LooksCensus_People".Translate().Resolve(), "CC_LooksCensus_OfCount".Translate(tally.People.Named("DONE"), wanted.Named("ALL")).Resolve(), Icons.People);
            y += UiKit.MeterHeight + 12f;
            // The kind being made now: its icon, its name, and how many men and women so far.
            if (phase == Phase.People && kindAt < kinds.Count)
            {
                var k = kinds[kindAt];
                var iconRect = new Rect(x, y, 36f, 36f);
                UiKit.Card(new Rect(x - 4f, y - 4f, w + 8f, 44f), null, false, false);
                if (k.icon != null) GUI.DrawTexture(iconRect, k.icon, ScaleMode.ScaleToFit);
                UiKit.LabelFit(new Rect(x + 44f, y, w * 0.5f, 20f), k.label, UiKit.Ink);
                UiKit.LabelFit(new Rect(x + 44f, y + 18f, w * 0.5f, 18f), k.name, UiKit.Faint, GameFont.Tiny);
                float px = x + w;
                px -= UiKit.PillWidth("CC_LooksCensus_Women".Translate(tally.Made(k.name, "female").Named("COUNT")).Resolve(), null, UiKit.Warm);
                UiKit.Pill(px, y + 8f, "CC_LooksCensus_Women".Translate(tally.Made(k.name, "female").Named("COUNT")).Resolve(), UiKit.Warm);
                string men = "CC_LooksCensus_Men".Translate(tally.Made(k.name, "male").Named("COUNT")).Resolve();
                px -= UiKit.PillWidth(men, null, UiKit.Cool) + 6f;
                UiKit.Pill(px, y + 8f, men, UiKit.Cool);
                y += 52f;
            }
            else if (phase == Phase.Bodies || phase == Phase.Creatures) y += NowCard(x, y, w);
            // The last cell drawn of the bodies or the creatures, as it is on its sheet; before them, the kinds done.
            var last = reached >= Phase.Bodies ? PreviewTexture() : null;
            float foot = inRect.yMax - 110f;
            if (last != null && foot - y > 60f) y += DrawPreview(new Rect(x, y, w, foot - y), last);
            // The kinds done, newest first, each as a chip with its icon.
            else if (done.Count > 0)
            {
                y += UiKit.SectionTitle(x, y, w, "CC_LooksCensus_Done".Translate().Resolve(), done.Count);
                float cx = x;
                foreach (var k in Enumerable.Reverse(done).Take(24))
                {
                    string label = k.label + " " + k.made;
                    float pw = UiKit.PillWidth(label, k.icon ?? Icons.CatBiotech);
                    if (cx + pw > x + w)
                    {
                        cx = x;
                        y += UiKit.PillHeight + 4f;
                        if (y > inRect.yMax - 110f) break;
                    }
                    UiKit.Pill(cx, y, label, k.failed > 0 ? UiKit.Sour : UiKit.Done, k.icon ?? Icons.CatBiotech,
                        k.failed > 0 ? "CC_LooksCensus_FailedTip".Translate(k.failed.Named("COUNT")).Resolve() : null);
                    cx += pw + 4f;
                }
                y += UiKit.PillHeight + 10f;
            }
            if (tally.Failures > 0)
                UiKit.Pill(x, Mathf.Min(y, inRect.yMax - 76f), "CC_LooksCensus_Failures".Translate(tally.Failures.Named("COUNT")).Resolve(), UiKit.Danger);
            // The end, or Stop.
            var bottom = new Rect(x, inRect.yMax - 44f, w, 34f);
            if (phase == Phase.Done)
            {
                UiKit.LabelFit(new Rect(x, bottom.y - 26f, w, 22f), finished ?? "", error == null ? UiKit.Done : UiKit.Danger, GameFont.Tiny);
                if (UiKit.Button(new Rect(bottom.x, bottom.y, 200f, bottom.height), "CC_LooksCensus_OpenFolder".Translate().Resolve(), ButtonKind.Primary))
                    Application.OpenURL("file://" + folder.Replace('\\', '/'));
                if (UiKit.Button(new Rect(bottom.xMax - 140f, bottom.y, 140f, bottom.height), "CloseButton".Translate().Resolve())) Close();
            }
            else if (phase == Phase.Writing)
                UiKit.LabelFit(bottom, "CC_LooksCensus_Writing".Translate().Resolve(), UiKit.Faint);
            else
            {
                UiKit.LabelFit(new Rect(x, bottom.y, w - 160f, bottom.height), "CC_LooksCensus_StopNote".Translate().Resolve(), UiKit.Faint, GameFont.Tiny);
                if (UiKit.Button(new Rect(bottom.xMax - 140f, bottom.y, 140f, bottom.height), "CC_LooksCensus_Stop".Translate().Resolve()))
                {
                    stopped = true;
                    FlushSheet();
                    Finish();
                }
            }
        }
    }
}
