using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The looks census's whole bodies and creatures, drawn after the people are counted (the player, 6 December 2026,
    /// docs/HANDOFF.md, "the kinds' whole bodies drawn on sheets": "Running bodies on sheets. So yeah, please go ahead and
    /// set it up so that I can export any kind of image that you need that would enhance the image generation process,
    /// please."):
    /// <list type="bullet">
    /// <item>Four people of every kind and sex the census counted, made as it made them and chosen as they come so their
    /// skins and builds spread (<see cref="LooksCensusMath.Takes"/>). Each is drawn by the game as it draws them on the map,
    /// full length, facing south and east, without headgear: once in their clothes and once bare (the game's plain body), so
    /// the build, the skin, tails, horns, wings, ears, fur and scales show; and their face as the portraits frame it, larger.
    /// One sheet a kind (body-01.png ...), its men's row pair above its women's.</item>
    /// <item>Every creature race of the loaded game (the catalogue's creatures.csv lists those of the player's mods; one of
    /// a mod that is off is simply not in the game), drawn by the game as on the map, facing south and east: one picture for
    /// the life stages it draws alike, male and female apart where it draws them differently
    /// (<see cref="LooksCensusMath.CreatureLooks"/>), each made at an age in its stage (creature-01.png ...). A race the game
    /// has no kind to make it from is named in index.csv without a picture.</item>
    /// </list>
    /// Each one is made in memory with the game's generator, drawn, and discarded at once (relations cleared, never placed on
    /// a map or in the world), as the people counted are; the cells and index.csv's lines follow the sheets' rules in
    /// <see cref="LooksCensusMath"/>.
    /// </summary>
    public partial class Dialog_LooksCensus
    {
        /// <summary>The sheets that may wait to be written before more are drawn, so their pictures don't pile up in memory.</summary>
        private const int MostWaiting = 3;

        /// <summary>One kind and sex to draw: the people chosen so far by their skin and build words, and the tries.</summary>
        private sealed class Group
        {
            public Kind kind;
            public string sex;
            public Gender? gender;
            public int sheet, index, sexes, tries, inARow, skins, builds;
            public readonly List<(string skin, string build)> chosen = new List<(string skin, string build)>();
        }

        /// <summary>One creature picture: the race, the kind it is made from, the stages and sex it stands for, and the race's stages' first ages.</summary>
        private sealed class CreatureCell
        {
            public ThingDef race;
            public PawnKindDef kind;
            public LooksCensusMath.CreatureLook look;
            public List<float> minAges;
        }

        /// <summary>The game's drawing of a figure read back: its pixels (rows from the foot), the drawn part, and the pixels a map cell.</summary>
        private sealed class Shot
        {
            public byte[] px;
            public int w, h, x0, y0, x1, y1;
            public float ppu;
            public bool any;
            public int W => x1 - x0 + 1;
            public int H => y1 - y0 + 1;
        }

        private Phase reached = Phase.Sheets;
        private readonly List<Group> groups = new List<Group>();
        private readonly List<CreatureCell> creatureCells = new List<CreatureCell>();
        private readonly List<ThingDef> noKindRaces = new List<ThingDef>();
        private readonly HashSet<string> creaturesDrawn = new HashSet<string>();
        private int groupAt, creatureAt, bodiesAll, bodiesDone, bodiesDrawn, noKind;
        private static string[] stepWords;

        // The last cell drawn, shown in the window.
        private byte[] previewPx;
        private int previewW, previewH;
        private bool previewDirty;
        private float previewAt;
        private Texture2D previewTex;

        // ---------------- What it draws ----------------

        /// <summary>Every creature race of the game and its pictures, in the mods' load order, by def name within each.</summary>
        private void GatherCreatures()
        {
            var kindsOf = new Dictionary<ThingDef, List<PawnKindDef>>();
            foreach (var k in DefDatabase<PawnKindDef>.AllDefsListForReading)
            {
                if (k?.race?.race == null || k.race.race.Humanlike) continue;
                if (!kindsOf.TryGetValue(k.race, out var list)) kindsOf[k.race] = list = new List<PawnKindDef>();
                list.Add(k);
            }
            var races = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d?.race != null && !d.race.Humanlike)
                .OrderBy(d => d.modContentPack?.loadOrder ?? int.MaxValue).ThenBy(d => d.defName, StringComparer.Ordinal).ToList();
            foreach (var r in races)
            {
                kindsOf.TryGetValue(r, out var ks);
                var kind = KindFor(r, ks);
                if (kind == null)
                {
                    noKindRaces.Add(r);
                    continue;
                }
                int stages = Math.Max(1, r.race.lifeStageAges?.Count ?? 1);
                var male = new List<string>();
                var female = new List<string>();
                for (int i = 0; i < stages; i++)
                {
                    var ls = kind.lifeStages != null && i < kind.lifeStages.Count ? kind.lifeStages[i] : null;
                    male.Add(Key(ls?.bodyGraphicData));
                    female.Add(Key(ls?.femaleGraphicData));
                }
                var minAges = r.race.lifeStageAges?.Select(a => a?.minAge ?? 0f).ToList() ?? new List<float>();
                foreach (var look in LooksCensusMath.CreatureLooks(male, female, r.race.hasGenders))
                    creatureCells.Add(new CreatureCell { race = r, kind = kind, look = look, minAges = minAges });
            }
        }

        /// <summary>The kind a race is made from: the one named as the race, else one with a drawing for each of its stages, else the first.</summary>
        private static PawnKindDef KindFor(ThingDef race, List<PawnKindDef> kinds)
        {
            if (kinds == null || kinds.Count == 0) return null;
            int stages = race.race.lifeStageAges?.Count ?? 1;
            return kinds.FirstOrDefault(k => k.defName == race.defName)
                   ?? kinds.FirstOrDefault(k => k.lifeStages != null && k.lifeStages.Count == stages)
                   ?? kinds[0];
        }

        /// <summary>What the game draws a creature with at a stage: its texture, colours and kind of graphic (its size left out: a baby drawn smaller is the same picture).</summary>
        private static string Key(GraphicData g) =>
            g == null || g.texPath.NullOrEmpty() ? "" : g.texPath + "|" + g.color + "|" + g.colorTwo + "|" + g.graphicClass?.Name + "|" + g.shaderType?.defName;

        // ---------------- The whole bodies ----------------

        /// <summary>The people counted: each kind and sex the census made to be drawn, a sheet a kind.</summary>
        private void StartBodies()
        {
            FlushSheet();
            phase = Phase.Bodies;
            reached = Phase.Bodies;
            int kindSheet = 0;
            foreach (var k in kinds)
            {
                var sexes = new List<string>();
                if (tally.Made(k.name, "male") > 0) sexes.Add("male");
                if (tally.Made(k.name, "female") > 0) sexes.Add("female");
                if (sexes.Count == 0 && tally.Made(k.name, "none") > 0) sexes.Add("none");
                if (sexes.Count == 0) continue;
                for (int i = 0; i < sexes.Count; i++)
                    groups.Add(new Group
                    {
                        kind = k, sex = sexes[i], gender = sexes[i] == "male" ? Gender.Male : sexes[i] == "female" ? Gender.Female : (Gender?)null,
                        sheet = kindSheet, index = i, sexes = sexes.Count,
                        skins = tally.Distinct(k.name, sexes[i], "skinColour"), builds = tally.Distinct(k.name, sexes[i], "body")
                    });
                kindSheet++;
            }
            bodiesAll = groups.Count * LooksCensusMath.FiguresPer;
        }

        /// <summary>
        /// One person made for the kind and sex being drawn: drawn whole if they spread its skins and builds, discarded
        /// either way. A kind and sex with four drawn, or tried often enough, gives way to the next.
        /// </summary>
        private void NextBody()
        {
            if (stopped || groupAt >= groups.Count)
            {
                FlushSheet();
                if (stopped) Finish();
                else StartCreatures();
                return;
            }
            var g = groups[groupAt];
            if (g.chosen.Count >= LooksCensusMath.FiguresPer || g.tries >= LooksCensusMath.MostTries || g.inARow >= LooksCensusMath.FailsInARow)
            {
                bodiesDone += LooksCensusMath.FiguresPer - g.chosen.Count;
                groupAt++;
                return;
            }
            step = "body " + g.kind.name + " " + g.sex;
            if (sheetWhat != LooksCensusMath.BodyWhat || sheetNo != g.sheet)
                NewSheet(LooksCensusMath.BodyWhat, g.sheet, LooksCensusMath.BodySheetW, LooksCensusMath.BodySheetH(g.sexes));
            g.tries++;
            Pawn p = null;
            LooksCensusMath.Figure f;
            try
            {
                p = Make(g.kind, g.gender, g.tries + g.index);
                if (p == null) throw new InvalidOperationException("no pawn made");
                f = FigureOf(p, g.sex);
            }
            catch (Exception e)
            {
                g.inARow++;
                CouncilLog.WarnOnce("Looks census: a " + g.kind.name + " to draw could not be made (" + e.GetType().Name + ": " + e.Message + ").");
                Discard(p);
                return;
            }
            try
            {
                g.inARow = 0;
                if (g.gender.HasValue && p.gender != g.gender.Value) return;
                if (!LooksCensusMath.Takes(g.chosen, f.skin, f.bodyType, g.tries, g.skins, g.builds)) return;
                g.chosen.Add((f.skin, f.bodyType));
                LooksCensusMath.BodyPlace(g.index, g.chosen.Count - 1, out int cell, out int x, out int yTop);
                string texture;
                try
                {
                    texture = DrawPerson(p, x, yTop, out float perCell);
                    f.scale = LooksCensusMath.Scale(perCell);
                    bodiesDrawn++;
                }
                catch (Exception e)
                {
                    // A person the game can't draw leaves crossed boxes; the rest are drawn.
                    itemsFailed++;
                    texture = "error";
                    itemError ??= step + ": " + LooksCensusMath.Why(e.GetType().Name, e.Message);
                    CouncilLog.ErrorOnce("looks census: drawing " + step, e);
                    for (int v = 0; v < 4; v++) Crossed(x + LooksCensusMath.FigX(v), yTop + LooksCensusMath.Pad, LooksCensusMath.FigW, LooksCensusMath.FigH);
                }
                Words(LooksCensusMath.PersonLines(g.kind.name, g.kind.label, f, (LooksCensusMath.BodyCellW - 2 * LooksCensusMath.Pad) / LooksCensusMath.Advance),
                    x + LooksCensusMath.Pad, yTop + LooksCensusMath.Pad + LooksCensusMath.FigH + 6, 2);
                index.Append(LooksCensusMath.IndexLine(LooksCensusMath.SheetName(LooksCensusMath.BodyWhat, g.sheet), cell, LooksCensusMath.BodyWhat, g.kind.name, g.kind.mod,
                    g.kind.label, "", "", texture, f)).Append("\r\n");
                bodiesDone++;
                Preview(x, yTop, LooksCensusMath.BodyCellW, LooksCensusMath.BodyCellH);
            }
            finally
            {
                Discard(p);
            }
        }

        /// <summary>The words the index and the cell give a person: sex, skin, build, head and hair, as the census counts them.</summary>
        private static LooksCensusMath.Figure FigureOf(Pawn p, string sex)
        {
            var f = new LooksCensusMath.Figure { sex = sex };
            var st = p.story;
            if (st == null) return f;
            var sc = st.SkinColor;
            var skin = new PortraitColour(sc.r, sc.g, sc.b);
            f.skin = PortraitFolderMath.SkinWord(skin);
            f.skinColour = "#" + PortraitLibraryMath.Hex(skin);
            var b = st.bodyType;
            if (b != null)
            {
                f.bodyType = b.defName;
                f.build = PortraitLibraryMath.BuildFromWords(PortraitLibraryMath.Tokens(b.defName, b.label)).ToString().ToLowerInvariant();
            }
            f.head = st.headType?.defName ?? "";
            f.hair = st.hairDef?.defName ?? "";
            if (st.hairDef != null)
            {
                var hc = st.HairColor;
                f.hairColour = PortraitFolderMath.HairWord(new PortraitColour(hc.r, hc.g, hc.b));
            }
            return f;
        }

        /// <summary>
        /// A person's cell: their face as the portraits frame it at the left, then four figures as the game draws them on the
        /// map, all at one scale (the textures' own pixels where they fit): clothed and bare, facing south and east, standing
        /// on their boxes' foot. Returns the index's <c>texture</c> and the pixels a map cell the figures were drawn at.
        /// </summary>
        private string DrawPerson(Pawn p, int x, int yTop, out float perCell)
        {
            int top = yTop + LooksCensusMath.Pad;
            float ppu = LooksCensusMath.FigPerUnit * LooksCensusMath.Supersample;
            var shots = new Shot[4];
            for (int v = 0; v < 4; v++)
                shots[v] = Fitted(p, v % 2 == 0 ? Rot4.South : Rot4.East, v < 2, ppu, LooksCensusMath.FigViewW, LooksCensusMath.FigViewH, LooksCensusMath.FigCamZ);
            float scale = 1f;
            foreach (var s in shots)
                if (s.any)
                    scale = Mathf.Min(scale, LooksCensusMath.Fit(s.W * LooksCensusMath.FigPerUnit / s.ppu, s.H * LooksCensusMath.FigPerUnit / s.ppu,
                        LooksCensusMath.FigW - 4, LooksCensusMath.FigH - 4, 1f));
            for (int v = 0; v < 4; v++)
            {
                int bx = x + LooksCensusMath.FigX(v);
                Box(bx, top, LooksCensusMath.FigW, LooksCensusMath.FigH);
                Place(shots[v], LooksCensusMath.FigPerUnit / shots[v].ppu * scale, bx, top, LooksCensusMath.FigW, LooksCensusMath.FigH, true);
                Edge(bx, top, LooksCensusMath.FigW, LooksCensusMath.FigH);
            }
            perCell = LooksCensusMath.FigPerUnit * scale;
            DrawFace(p, x + LooksCensusMath.Pad, top);
            return shots.Any(s => s.any) ? "drawn" : "empty";
        }

        /// <summary>The face as the portraits frame it (clothed, no headgear, facing south), drawn twice as large and shrunk; left empty where it can't be drawn.</summary>
        private void DrawFace(Pawn p, int fx, int top)
        {
            int fs = LooksCensusMath.FaceBox, big = fs * LooksCensusMath.Supersample;
            Box(fx, top, fs, fs);
            try
            {
                var cam = FaceEngine.Camera(p, FaceFrame.Face, big, big, FaceTurn.Front);
                var face = Shoot(p, Rot4.South, true, true, big, big, cam.x, cam.z, cam.zoom);
                LooksCensusMath.Flatten(face, big, big, LooksCensusMath.BoxR, LooksCensusMath.BoxG, LooksCensusMath.BoxB);
                LooksCensusMath.Paste(sheet, sheetW, sheetH, fx, top, PortraitPictureMath.Downscale(face, big, big, fs, fs), fs, fs);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("looks census: a face (" + step + ")", e);
            }
            Edge(fx, top, fs, fs);
        }

        // ---------------- The creatures ----------------

        private void StartCreatures()
        {
            FlushSheet();
            phase = Phase.Creatures;
            reached = Phase.Creatures;
            // The races the game has no kind to make from: named, without a picture.
            foreach (var r in noKindRaces)
                index.Append(LooksCensusMath.IndexLine("", 0, LooksCensusMath.CreatureWhat, r.defName, ModOf(r), r.label ?? "", "", "", "nokind")).Append("\r\n");
            noKind = noKindRaces.Count;
        }

        /// <summary>One creature picture: made at an age in its stage and of its sex, drawn facing south and east, discarded.</summary>
        private void NextCreature()
        {
            if (stopped || creatureAt >= creatureCells.Count)
            {
                FlushSheet();
                Finish();
                return;
            }
            var c = creatureCells[creatureAt];
            int stage = c.look.stages[c.look.stages.Count - 1];
            step = "creature " + c.race.defName + " " + StageWord(c, stage) + (c.look.sex == "any" ? "" : " " + c.look.sex);
            LooksCensusMath.CreaturePlace(creatureAt, out int sheetIndex, out int cell, out int x, out int yTop);
            if (sheetWhat != LooksCensusMath.CreatureWhat || sheetNo != sheetIndex)
                NewSheet(LooksCensusMath.CreatureWhat, sheetIndex, LooksCensusMath.CreatureSheetW, LooksCensusMath.CreatureSheetH);
            string texture = "error", scale = "";
            Pawn p = null;
            try
            {
                p = MakeCreature(c, stage);
                if (p == null) throw new InvalidOperationException("no pawn made");
                texture = DrawCreature(p, x, yTop, out scale);
                creaturesDrawn.Add(c.race.defName);
            }
            catch (Exception e)
            {
                // A creature its mod can't make or the game can't draw leaves crossed boxes; the rest are drawn.
                itemsFailed++;
                itemError ??= step + ": " + LooksCensusMath.Why(e.GetType().Name, e.Message);
                CouncilLog.WarnOnce("Looks census: " + step + " could not be drawn (" + e.GetType().Name + ": " + e.Message + ").");
                for (int v = 0; v < 2; v++) Crossed(x + LooksCensusMath.CreatureX(v), yTop + LooksCensusMath.Pad, LooksCensusMath.CreatureBox, LooksCensusMath.CreatureBox);
            }
            finally
            {
                Discard(p);
            }
            var words = c.look.stages.Select(s => StageWord(c, s)).ToList();
            Words(LooksCensusMath.CreatureLines(c.race.defName, c.race.label, words, c.look.sex, (LooksCensusMath.CreatureCellW - 6) / LooksCensusMath.Advance),
                x + 3, yTop + LooksCensusMath.Pad + LooksCensusMath.CreatureBox + 5, LooksCensusMath.LabelLines(c.race.defName, (LooksCensusMath.CreatureCellW - 6) / LooksCensusMath.Advance).Count);
            foreach (int s in c.look.stages)
                index.Append(LooksCensusMath.IndexLine(LooksCensusMath.SheetName(LooksCensusMath.CreatureWhat, sheetIndex), cell, LooksCensusMath.CreatureWhat, c.race.defName,
                    ModOf(c.race), c.race.label ?? "", "", "", texture, new LooksCensusMath.Figure { sex = c.look.sex, stage = StageWord(c, s), scale = scale })).Append("\r\n");
            Preview(x, yTop, LooksCensusMath.CreatureCellW, LooksCensusMath.CreatureCellH);
            creatureAt++;
        }

        /// <summary>A stage's word as the catalogue and the creature records write it: baby, juvenile or adult.</summary>
        private static string StageWord(CreatureCell c, int stage) =>
            CreaturePortraitMath.Word(CreaturePortraitMath.StageOf(stage, Math.Max(1, c.minAges.Count)));

        /// <summary>
        /// A creature made new for its picture: at an age in the stage, of the sex the picture is of (any where the sexes
        /// look alike), without relations, food or a pregnancy; its age set again where the generator put it in another stage.
        /// </summary>
        private static Pawn MakeCreature(CreatureCell c, int stage)
        {
            float age = LooksCensusMath.StageAge(c.minAges, stage);
            Gender? sex = c.look.sex == "male" ? Gender.Male : c.look.sex == "female" ? Gender.Female : (Gender?)null;
            var req = new PawnGenerationRequest(c.kind, null, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true, canGeneratePawnRelations: false,
                colonistRelationChanceFactor: 0f, allowPregnant: false, allowFood: false, allowAddictions: false, fixedBiologicalAge: age, fixedChronologicalAge: age,
                fixedGender: sex, developmentalStages: DevelopmentalStage.Baby | DevelopmentalStage.Child | DevelopmentalStage.Adult, dontGiveWeapon: true);
            var p = PawnGenerator.GeneratePawn(req);
            if (p?.ageTracker != null && c.minAges.Count > 1 && p.ageTracker.CurLifeStageIndex != stage)
            {
                p.ageTracker.AgeBiologicalTicks = (long)(age * GenDate.TicksPerYear);
                p.Drawer?.renderer?.SetAllGraphicsDirty();
            }
            return p;
        }

        /// <summary>
        /// A creature's cell: the game's drawing facing south and east side by side, both at one scale that fills the boxes
        /// (never past the pixels drawn). Returns the index's <c>texture</c> and the pixels a map cell it was drawn at.
        /// </summary>
        private string DrawCreature(Pawn p, int x, int yTop, out string scale)
        {
            int top = yTop + LooksCensusMath.Pad, box = LooksCensusMath.CreatureBox;
            var ls = p.ageTracker?.CurKindLifeStage;
            var gd = (p.gender == Gender.Female ? ls?.femaleGraphicData : null) ?? ls?.bodyGraphicData;
            var size = gd?.drawSize ?? new Vector2(1.5f, 1.5f);
            float view = LooksCensusMath.CreatureView(size.x, size.y);
            float ppu = LooksCensusMath.Supersample * box / view;
            var shots = new[] { Fitted(p, Rot4.South, true, ppu, view, view, 0f), Fitted(p, Rot4.East, true, ppu, view, view, 0f) };
            // Pixels a map cell on the sheet: what fills the boxes, at most the pixels each was drawn with.
            float perCell = float.MaxValue;
            foreach (var s in shots)
                if (s.any)
                    perCell = Mathf.Min(perCell, s.ppu, (box - 4) * s.ppu / s.W, (box - 4) * s.ppu / s.H);
            if (perCell == float.MaxValue) perCell = ppu / LooksCensusMath.Supersample;
            for (int v = 0; v < 2; v++)
            {
                int bx = x + LooksCensusMath.CreatureX(v);
                Box(bx, top, box, box);
                Place(shots[v], perCell / shots[v].ppu, bx, top, box, box, false);
                Edge(bx, top, box, box);
            }
            scale = LooksCensusMath.Scale(perCell);
            return shots.Any(s => s.any) ? "drawn" : "empty";
        }

        // ---------------- The game's drawing, read back ----------------

        /// <summary>
        /// The game's own drawing of the pawn, facing <paramref name="rot"/>, without headgear, with or without clothes, as
        /// on the map (or as the portraits draw it with <paramref name="portrait"/>), into a picture <paramref name="w"/> by
        /// <paramref name="h"/> whose middle is (<paramref name="camX"/>, <paramref name="camZ"/>) map cells from the pawn's
        /// at the portrait camera's <paramref name="zoom"/>, on the boxes' colour. Read back as RGBA bytes, rows from the foot.
        /// </summary>
        private static byte[] Shoot(Pawn p, Rot4 rot, bool clothes, bool portrait, int w, int h, float camX, float camZ, float zoom)
        {
            RenderTexture rt = null;
            Texture2D read = null;
            var active = RenderTexture.active;
            var camera = Find.PawnCacheCamera;
            Color was = camera != null ? camera.backgroundColor : Color.clear;
            var ground = new Color32(LooksCensusMath.BoxR, LooksCensusMath.BoxG, LooksCensusMath.BoxB, 0);
            try
            {
                rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
                RenderTexture.active = rt;
                GL.Clear(true, true, ground);
                // The camera clears to the boxes' colour, seen through, so the drawing's soft edges blend into the box.
                if (camera != null) camera.backgroundColor = ground;
                Find.PawnCacheRenderer.RenderPawn(p, rt, new Vector3(camX, 0f, camZ), zoom, 0f, rot, true, false, clothes, portrait);
                RenderTexture.active = rt;
                read = new Texture2D(w, h, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0f, 0f, w, h), 0, 0, false);
                read.Apply(false);
                return read.GetRawTextureData();
            }
            finally
            {
                if (camera != null) camera.backgroundColor = was;
                RenderTexture.active = active;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (read != null) UnityEngine.Object.Destroy(read);
            }
        }

        /// <summary>
        /// A figure drawn as on the map at <paramref name="ppu"/> pixels a map cell, in a room <paramref name="viewW"/> by
        /// <paramref name="viewH"/> cells: the room grows while the drawing reaches its edge (a tall race, wide wings, a long
        /// tail), with fewer pixels a cell past <see cref="LooksCensusMath.MostCanvas"/>. Its ground made the boxes' colour.
        /// </summary>
        private static Shot Fitted(Pawn p, Rot4 rot, bool clothes, float ppu, float viewW, float viewH, float camZ)
        {
            Shot s = null;
            for (int grow = 0; grow < 4; grow++)
            {
                float k = ppu, most = Mathf.Max(viewW, viewH) * ppu;
                if (most > LooksCensusMath.MostCanvas) k *= LooksCensusMath.MostCanvas / most;
                int w = Mathf.Max(8, Mathf.RoundToInt(viewW * k)), h = Mathf.Max(8, Mathf.RoundToInt(viewH * k));
                var px = Shoot(p, rot, clothes, false, w, h, 0f, camZ, 2f * k / h);
                s = new Shot { px = px, w = w, h = h, ppu = k };
                s.any = LooksCensusMath.Bounds(px, w, h, out s.x0, out s.y0, out s.x1, out s.y1);
                if (!s.any || !LooksCensusMath.TouchesEdge(s.x0, s.y0, s.x1, s.y1, w, h)) break;
                viewW *= 1.6f;
                viewH *= 1.6f;
            }
            LooksCensusMath.Flatten(s.px, s.w, s.h, LooksCensusMath.BoxR, LooksCensusMath.BoxG, LooksCensusMath.BoxB);
            return s;
        }

        /// <summary>
        /// A drawing's drawn part shrunk by <paramref name="k"/> (never enlarged past its own pixels) into a box: standing on
        /// the box's foot (<paramref name="stand"/>), else in its middle.
        /// </summary>
        private void Place(Shot s, float k, int bx, int by, int bw, int bh, bool stand)
        {
            if (s == null || !s.any) return;
            int tw = Mathf.Clamp(Mathf.RoundToInt(s.W * k), 1, Mathf.Min(s.W, bw)), th = Mathf.Clamp(Mathf.RoundToInt(s.H * k), 1, Mathf.Min(s.H, bh));
            var part = LooksCensusMath.Cut(s.px, s.w, s.h, s.x0, s.y0, s.W, s.H);
            var small = tw == s.W && th == s.H ? part : PortraitPictureMath.Downscale(part, s.W, s.H, tw, th);
            int px = bx + (bw - tw) / 2, py = stand ? by + bh - th - 2 : by + (bh - th) / 2;
            LooksCensusMath.Paste(sheet, sheetW, sheetH, px, Mathf.Max(by, py), small, tw, th);
        }

        private void Box(int x, int y, int w, int h) =>
            LooksCensusMath.Fill(sheet, sheetW, sheetH, x, y, w, h, LooksCensusMath.BoxR, LooksCensusMath.BoxG, LooksCensusMath.BoxB);

        private void Edge(int x, int y, int w, int h) =>
            LooksCensusMath.Frame(sheet, sheetW, sheetH, x - 1, y - 1, w + 2, h + 2, LooksCensusMath.EdgeR, LooksCensusMath.EdgeG, LooksCensusMath.EdgeB);

        /// <summary>A box nothing could be drawn in: a crossed frame.</summary>
        private void Crossed(int x, int y, int w, int h)
        {
            Box(x, y, w, h);
            int m = Math.Min(w, h) / 6, s = Math.Min(w, h) - 2 * m, ox = x + (w - s) / 2, oy = y + (h - s) / 2;
            LooksCensusMath.Frame(sheet, sheetW, sheetH, ox, oy, s, s, LooksCensusMath.CrossR, LooksCensusMath.CrossG, LooksCensusMath.CrossB);
            for (int i = 0; i < s; i++) LooksCensusMath.Fill(sheet, sheetW, sheetH, ox + i, oy + i, 2, 2, LooksCensusMath.CrossR, LooksCensusMath.CrossG, LooksCensusMath.CrossB);
            Edge(x, y, w, h);
        }

        /// <summary>A cell's lines of words, the first <paramref name="bright"/> in the names' ink, the rest quieter.</summary>
        private void Words(List<string> lines, int x, int y, int bright)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (i < bright) LooksCensusMath.Letters(sheet, sheetW, sheetH, x, y, lines[i], 1, LooksCensusMath.InkR, LooksCensusMath.InkG, LooksCensusMath.InkB);
                else LooksCensusMath.Letters(sheet, sheetW, sheetH, x, y, lines[i], 1, LooksCensusMath.QuietR, LooksCensusMath.QuietG, LooksCensusMath.QuietB);
                y += LooksCensusMath.GlyphH + 2;
            }
        }

        // ---------------- In the window ----------------

        /// <summary>The cell just drawn kept to show (a copy: the sheet is written and let go when it is full).</summary>
        private void Preview(int x, int yTop, int w, int h)
        {
            if (sheet == null) return;
            previewPx = LooksCensusMath.Cut(sheet, sheetW, sheetH, x, yTop, w, h);
            previewW = w;
            previewH = h;
            previewDirty = true;
        }

        /// <summary>The last cell as a picture, made again at most four times a second.</summary>
        private Texture2D PreviewTexture()
        {
            if (previewDirty && previewPx != null && Event.current.type == EventType.Repaint && Time.realtimeSinceStartup - previewAt >= 0.25f)
            {
                if (previewTex == null || previewTex.width != previewW || previewTex.height != previewH)
                {
                    if (previewTex != null) UnityEngine.Object.Destroy(previewTex);
                    previewTex = new Texture2D(previewW, previewH, TextureFormat.RGBA32, false)
                        { name = "RimfolkLooksCensusLast", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                }
                previewTex.LoadRawTextureData(previewPx);
                previewTex.Apply(false, false);
                previewDirty = false;
                previewAt = Time.realtimeSinceStartup;
            }
            return previewTex;
        }

        private void ForgetPreview()
        {
            if (previewTex != null) UnityEngine.Object.Destroy(previewTex);
            previewTex = null;
            previewPx = null;
        }

        /// <summary>The last cell drawn as it is on its sheet, under a heading, on a card; returns the height used.</summary>
        private float DrawPreview(Rect r, Texture2D tex)
        {
            float head = UiKit.SectionTitle(r.x, r.y, r.width, "CC_LooksCensus_Last".Translate().Resolve());
            float room = r.height - head - 8f;
            if (room < 40f) return head;
            float scale = Mathf.Min(r.width / tex.width, room / tex.height, 2f);
            float w = tex.width * scale, h = tex.height * scale;
            var pic = new Rect(r.x + (r.width - w) / 2f, r.y + head + 4f, w, h);
            UiKit.Card(pic.ExpandedBy(4f), null, false, false);
            GUI.DrawTexture(pic, tex, ScaleMode.ScaleToFit);
            return head + h + 8f;
        }

        /// <summary>The four steps' words: the style items, the people, the whole bodies, the creatures.</summary>
        private static string[] StepWords() => stepWords ??= new[]
        {
            "CC_LooksCensus_StepItems".Translate().Resolve(), "CC_LooksCensus_StepPeople".Translate().Resolve(),
            "CC_LooksCensus_StepBodies".Translate().Resolve(), "CC_LooksCensus_StepCreatures".Translate().Resolve()
        };

        /// <summary>The step under way; at the end all four done, or the one it stopped at.</summary>
        private int StepAt() => phase == Phase.Writing || phase == Phase.Done ? stopped || error != null ? (int)reached : 4 : (int)reached;

        /// <summary>The pictures of the step drawing now (or drawn last) as a meter with its count.</summary>
        private void PictureMeter(Rect r)
        {
            int done, all;
            string label;
            var icon = Icons.CatBiotech;
            if (reached >= Phase.Creatures)
            {
                done = Math.Min(creatureAt, creatureCells.Count);
                all = creatureCells.Count;
                label = "CC_LooksCensus_Creatures".Translate().Resolve();
            }
            else if (reached == Phase.Bodies)
            {
                done = Math.Min(bodiesDone, bodiesAll);
                all = bodiesAll;
                label = "CC_LooksCensus_Bodies".Translate().Resolve();
                icon = Icons.People;
            }
            else
            {
                done = Math.Min(itemAt, items.Count);
                all = items.Count;
                label = "CC_LooksCensus_Pictures".Translate().Resolve();
            }
            UiKit.Meter(r, all > 0 ? Mathf.Clamp01(done / (float)all) : 1f, UiKit.Gold, label,
                "CC_LooksCensus_OfCount".Translate(done.Named("DONE"), all.Named("ALL")).Resolve(), icon);
        }

        /// <summary>
        /// What is being drawn now, as the people's card: the kind's icon, label and name with how many of each sex are
        /// drawn; or the creature's own icon, label and name with its age and sex.
        /// </summary>
        private float NowCard(float x, float y, float w)
        {
            Texture2D icon;
            string label, name;
            var pills = new List<(string text, Color colour)>();
            if (phase == Phase.Bodies && groupAt < groups.Count)
            {
                var k = groups[groupAt].kind;
                icon = k.icon;
                label = k.label;
                name = k.name;
                foreach (var o in groups.Where(o => o.kind == k))
                {
                    string key = o.sex == "male" ? "CC_LooksCensus_Men" : o.sex == "female" ? "CC_LooksCensus_Women" : "CC_LooksCensus_Drawn";
                    pills.Add((key.Translate(o.chosen.Count.Named("COUNT")).Resolve(), o.sex == "male" ? UiKit.Cool : o.sex == "female" ? UiKit.Warm : UiKit.Gold));
                }
            }
            else if (phase == Phase.Creatures && creatureAt < creatureCells.Count)
            {
                var c = creatureCells[creatureAt];
                icon = c.race.uiIcon;
                label = c.race.LabelCap.Resolve();
                name = c.race.defName;
                var ages = c.race.race.lifeStageAges;
                pills.Add((string.Join(", ", c.look.stages.Select(s => ages != null && s < ages.Count && ages[s]?.def != null ? ages[s].def.label : StageWord(c, s))), UiKit.Gold));
                if (c.look.sex == "male") pills.Add((Gender.Male.GetLabel(true), UiKit.Cool));
                else if (c.look.sex == "female") pills.Add((Gender.Female.GetLabel(true), UiKit.Warm));
            }
            else return 0f;
            UiKit.Card(new Rect(x - 4f, y - 4f, w + 8f, 44f), null, false, false);
            if (icon != null) GUI.DrawTexture(new Rect(x, y, 36f, 36f), icon, ScaleMode.ScaleToFit);
            UiKit.LabelFit(new Rect(x + 44f, y, w * 0.5f, 20f), label ?? "", UiKit.Ink);
            UiKit.LabelFit(new Rect(x + 44f, y + 18f, w * 0.5f, 18f), name ?? "", UiKit.Faint, GameFont.Tiny);
            float px = x + w;
            for (int i = pills.Count - 1; i >= 0; i--)
            {
                px -= UiKit.PillWidth(pills[i].text, null, pills[i].colour);
                UiKit.Pill(px, y + 8f, pills[i].text, pills[i].colour);
                px -= 6f;
            }
            return 52f;
        }
    }
}
