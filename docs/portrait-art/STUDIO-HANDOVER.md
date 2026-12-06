# Rimfolk Portrait Studio: the handover

Written 23 November 2026 for a new project: one program that runs and watches the whole portrait workflow. Everything a
new session needs to start is here or linked from here. The workflow as it is today, step by step, is in `GUIDE.md`
(same folder); the ComfyUI setup in `SETUP-ComfyUI.md`. When a file format or a step below changes in this repository,
this document changes with it.

## 0. Keeping the two in step (read this first on every sync)

The player, 24 November 2026: "how do I keep everything synced up and not update one aspect and then the other one
doesn't work anymore". The two projects and who owns what:

- **This repository** (silvanalig95-cmd/rimworld-helper, default branch `claude/charming-pasteur-9qbjle`) owns the game
  mod and everything the game reads or writes: the file formats (section 4) and the portrait code the Studio copies; and
  the catalogue of everything a picture can show (`docs/portrait-art/catalogue`: `kinds.csv`, `looks.csv`, `marks.csv`,
  `roles.csv`, `creatures.csv`, `factions.csv`, the looks tables `hairs.csv` to `kindLooks.csv`, its `README.md`), with
  its tools (`Tools/PortraitArt/catalogue_check.py`, `catalogue_words.py`, `creature_census.py`, `faction_census.py`,
  `looks_census.py`, `save_census.py`, `looks_to_defs.py`, their tests) and `docs/player-mods`. The Studio plans from a
  copy of the catalogue, `factions.csv` and the looks tables with it.
  A format or a catalogue column changes here first. `catalogue_words.py` (the catalogue's words for the pictures, which
  the kept tools here and the Studio's planners both read) stays here, and the Studio keeps a copy (the player, 25
  November 2026: "keep it here and with a copy in the studio ... as long as all data that's required by both is always
  synced"): every change to it, or to the data it reads, gets a line in the list below and one for the Studio's chat.
- **Rimfolk Studio** (silvanalig95-cmd/rimfolk-studio, private) owns the program and, since 24 November 2026 (taken over
  at this repository's commit e10103f), the kit's scripts (`*.ps1` and `.cmd`, its folder `kit`), the batch lists and
  the styles (`*.csv`, `style-*.json`, its folder `lists`; its Lists page puts them into the kit's `batches\`), and the
  list planners (`plan_batches.py`, `plan_creatures.py`, `plan_gods.py`, `character_words.py`, with their tests, its
  folder `planning`), which plan from its copy of the catalogue. Those files are no longer kept here (a line in their
  place says where they are): nothing here plans a list or changes a script. A kit zip takes the scripts from the
  Studio.
- **The routine.** Every change here that touches the portraits (a format, a copied file, `CreaturePortraitMath.cs` and
  the other `*Math.cs` under `UI/Faces`, the catalogue) adds a line to the list below with the version or the commit,
  and the reply to the player ends with one line for the Studio. The player pastes it into the Studio's chat, which
  syncs (`python3 tools/sync_mod_code.py --from <checkout of this repository>`), reads the list below from its last
  synced commit (`src/Mod/MOD-SOURCE.json`), and adapts. A change the Studio needs from here goes the other way: its chat
  writes the wish, the player pastes it here, it goes on the to-do list in `docs/HANDOFF.md`.
- **The catalogue's contract.** The Studio plans from its copy of the catalogue: a new column is fine; renaming or
  removing a column needs a line to the Studio first. When the catalogue changes (a new mod's kinds or creatures, a
  look, `humanLooking`), the reply to the player gives a line for the Studio's chat naming the commit and what changed.
- **A list asked for here is not built here** (the player, 24 November 2026): the reply gives a ready text for the
  Studio's chat with what is known (which kinds or creatures, from which mod, how many pictures, what for).
- Nothing here depends on the Studio for the game: the mod reads the library as before.
- **Where a request belongs** (the player, 24 November 2026: "whenever I post something here or ask you for something
  that should actually be posted in the chat with the studio, you should always recognize that and then instead give
  me a prompt to provide the studio chat, and also the other way around"). Each chat builds only its own part; for the
  other part it tells the player so and gives a ready prompt to paste into the other chat:

  | Belongs in the Rimfolk chat (this repository) | Belongs in the Studio chat |
  |---|---|
  | the game: which picture a pawn, creature or place gets, how pictures are shown, corrections and deletions in the game, what the game writes (missing.csv, variants-wanted.csv, people.csv, deleted.csv, adjusted.csv) | the program: its pages, tasks, scans, sync, storage, clean-up |
  | the file formats (section 4), and a new kind of picture or record field | painting, copying, checking, reviewing, sorting and organising pictures |
  | the catalogue: kinds, creatures, looks, marks, roles, `humanLooking` and the other columns, from the player's mods (`docs/player-mods`) | what to paint: a new list, more rows, a planner's rule, a style's wording (from the catalogue's copy) |
  | the content the pictures are for (gods, peoples, events) | ComfyUI and its workflows as the program runs them |
  | | the kit's scripts (`*.ps1`, `.cmd`) |

  A request with parts on both sides: each chat does its own part and hands the rest over as a prompt.

### Changes since the handover (newest first)

- **The heads worded from their pictures (6 December 2026).** All 185 rows of `heads.csv` have `looks` worded from
  their own picture on the census's sheets (`head-01.png` to `head-04.png`), `wordedFrom` `picture` (a rebuild keeps
  them, as for the hairstyles; `test_portrait_catalogue.py` checks it). The words say how the head looks from the front,
  as a painter needs it: the outline, the jaw and chin, the crown, and what is not human (fur, bark, scales, plates, a
  snout or muzzle, a third eye, no eyes, eye stalks, seams), as phrases without the sex (`gender` says it). The game's
  plain human shapes read the same wherever a mod reuses them ("an oval head of average width with a rounded chin",
  "... tapering to a pointed chin", "a head of average width with a broad, squarish jaw", "a narrow head ..."), then
  what the mod's head adds after a semicolon (Alpha Genes' eyeless, silver, golden and deep black heads). None was
  left: every picture was clear. Six heads on the sheets are not in `heads.csv` (newer than the player's collected
  mods: VRE_Elongated_Male_Scaly, VRE_Elongated_Female_Scaly, VRE_BarkElongated, VRE_BarkElongated_Female,
  VRE_Leatherskin_ElongatedHead, VRE_LeatherskinFemale_ElongatedHead) and are worded when they come in. No column
  changed; `word` is as it was.
- **The looks census draws whole bodies and creatures (6 December 2026).** The player: "Running bodies on sheets. So
  yeah, please go ahead and set it up so that I can export any kind of image that you need that would enhance the
  image generation process, please." After counting the people the census now draws, for the painting's prompts,
  `looks-sheets\body-NN.png` (four people of each kind and sex drawn whole by the game, clothed and bare, facing south
  and east, with their face) and `looks-sheets\creature-NN.png` (every creature of the loaded game at each life stage
  that looks different, male and female apart where they differ, facing south and east); section 4 has their layout.
  `index.csv` gains ten columns after `texture`: `sex,stage,skin,skinColour,build,bodyType,head,hair,hairColour,scale`,
  and `what` gains `body` and `creature` (a creature line per life stage; `texture` `nokind` for a race without a
  kind, `sheet` empty). The first nine columns are unchanged and in their order; a reader that picks lines by `what`
  needs no change. `looks_census.py` folds only the style items as before and names the creatures of `creatures.csv`
  without a picture.
- **`kinds.csv`'s lists from the census, and 21 hairstyles worded by their pictures (6 December 2026; the Studio's
  points 1 and 2).** `kinds.csv`'s `skins`, `hairColours`, `hair`, `beards` and `builds` are now written from what the
  census saw (`looks_census.py --write-kinds`; catalogue README, "The looks census"), in exactly the forms the planner
  reads: `human`, `none`, `hair`, a `HUMAN_SKINS` or `HAIR_COLOURS` slug or `slug=hex=words`; `word=share` for hair,
  beards and builds (`bald=1` where it was `bald`; beards may end `;+women`). `HUMAN_SKINS` and `HAIR_COLOURS` are
  unchanged. 80 of 82 kinds changed: the shares are the census's; vivid `red` left the natural kinds' hair colours (the
  game's reddish genes are dark and read brown or black) and `grey` and `white` joined them (the census read them on
  the old people; the planner should keep the greys for the older ages, as it does for the baseliners'); two hand
  colours went (AG_Mycormorph's `fungal` skin, VRESaurids_Saurid's `teal` hair); the kinds whose genes have no colour in
  the catalogue kept their lists (Sanguophage and the three DevDesigner elves' skins, the VREA androids' skins and hair
  colours). Every other column is as it was. And `catalogue_words.py` has `HAIR_BY_PICTURE` (21 hairstyles: Anne,
  Cute, Jane, Victoria `bun`; Frozen, VHE_Dreadlock `short`; Cleopatra, Curly, FemShort, Flowy, Layered, Long, Mary,
  Penguin, Rockstar, Savage, SideCut, StraightShort, VHE_Aslaug, VHE_LongAfro, Wavyshort `medium`), which
  `hair_style_of` reads first; `hairs.csv` gives them `wordFrom` `picture`. The game reads the same list
  (`PortraitLibraryMath.HairByPicture`). The other 11 where the measure disagrees keep their word (the measure reads a
  balding crown, a crest or spikes longer than they are). The Studio's copy of `catalogue_words.py` needs the new
  table.
- **`kindLooks.csv`'s may takes in what the census saw, and the heads genes force (6 December 2026; the Studio's
  point 4).** A head for either sex says `gender` None in its def, and the rules took that as a third sex, so every
  head a gene forces for both sexes was missed (Gaunt for wasters, boglegs, venators, fungoids and ekkimians, the
  furskin heads of yttakin and lycans, the dwarves', saurids', insectors', helixiens', avaloi's and the Pokémon kinds'
  heads): now the forced heads. And the may takes in what the census saw that the rules don't give, at its seen share,
  written out in full where it was `*`; where 95% or more had such looks, the may is what the census saw (the genie's
  elongated head, which a patch gives; the highmates' own hair; the stoneborn women's beards). Tattoos a gene hides
  (yttakin, malachai, mind devourers, taukai and the others) are given but not drawn, so those rows stay
  `NoTattoo_...`. Looks the catalogue has no row for are named in `rule` (Viviana, DevDesigner_WhiteSkin, the androids'
  VREA_Skin_Melanin1 to 9) until the player's next mod collection. `*` for skinColour means all nine melanin genes. No
  column changed. The forms of `kinds.csv`'s lists stay as the Studio reads them (point 1); `HUMAN_SKINS` and
  `HAIR_COLOURS` are unchanged.
- **The looks census's columns, and the style items worded from their pictures (6 December 2026).** The player's
  census (16,000 people, 200 of each kind, RimWorld 1.7) is in the tables: `seen`, `seenKinds`, `sheet` and the hairs'
  `measured` in `hairs.csv`, `beards.csv`, `tattoos.csv`, `heads.csv`, `bodies.csv`, `hairColours.csv`,
  `skinColours.csv`, `eyeColours.csv`; `seen`, `seenWords` and `pawns` in `kindLooks.csv`. Every hairstyle (294),
  beard (52) and tattoo (37) has `looks` worded from its own picture on the census's sheets, `wordedFrom` `picture`
  (a new value of that column; a rebuild keeps it). Not reached: the creepjoiners (the game makes them its own way)
  and the magic mod's spirit (no pawn kind). What the census says: the game gives all nine melanin skins, Skin_Melanin5,
  6 and 7 among them (5%, 12% and 8% of everyone), so a kind with the common skin list spans the whole range, not only
  very fair, brown and dark. No column was renamed or removed.
- **The looks census: `texture` `error` (6 December 2026, Rimfolk 0.433.2).** `looks-sheets\index.csv`'s `texture`
  may also be `error`: the picture could not be drawn and its cell is left empty (the census goes on past it). A sheet
  that could not be written is missing from `looks-sheets` while its rows stay in `index.csv`. No column changed.
- **Skins `hair` for the furskinned kinds (6 December 2026).** `kinds.csv`: Yttakin and VRE_Lycan have `skins` `hair`
  (was `human`): Furskin (`skinIsHairColor`) makes their skin the colour of their hair, so a picture's skin and hair
  are one colour. A new value of the `skins` column, described in the catalogue's README; no column changed.
- **Fixed: green and orange hair (5 December 2026, Rimfolk 0.433.1).** `catalogue_words.hair_word` (and the game's
  `PortraitFolderMath.HairWord`, line for line): green (70 to 150 degrees) is a dyed hue from a saturation of 0.3, and a
  strong, bright orange (25 to 45 degrees, saturation above 0.7, value above 0.6) is `orange`. In `hairColours.csv` and
  `lookGenes.csv` five words moved: Hair_LightGreen, Hair_PaleGreen and AG_Hair_PaleGreen from `blond` or `light brown`
  to `green`; Hair_LightOrange and AG_Hair_DeepOrange from `light brown` or `blond` to `orange`. Sandy, pale orange and
  golden blonds stay. No column or file format changed.
- **Fixed: how the game reads some hairstyles, beards and one hair colour (5 December 2026, Rimfolk 0.433.0, commit
  8b768add).** Found by the looks catalogue (docs/HANDOFF.md, "Fixed (5 December 2026"). No column or file format
  changed.
  - `catalogue_words.py` changed (the Studio's copy needs the sync): `hair_word` reads `red` also for a true red hue
    (under 10 or over 340 degrees) above a saturation of 0.5; a reddish hue from 10 to 25 degrees (auburn, ginger brown)
    still needs 0.6. So the game's own bright red gene, Hair_BrightRed (#bf5656, 0.55), is `red`, no longer `light
    brown`; its reddish brown (#84532f, 25 degrees) stays `brown`. Of the 57 colours of `hairColours.csv` only
    Hair_BrightRed's word moved (and its line in `lookGenes.csv`'s `forces`, "hair colour #bf5656 (red)"). `beard_of` no
    longer lets the word "beard" stop a moustache (BeardFurskinMoustache is `moustache`), and `hair_style_of` reads
    "balding" as `short`. Copied files changed the same way, line for line: `PortraitFolderMath.cs` (`HairWord`) and
    `PortraitLibraryMath.cs` (`HairFromWords`, `BeardFromWords`, and the new `HairFromDef` and `BeardFromDef`, a hair's
    and a beard's word from the whole def).
  - The tables' words: `hairs.csv`, 50 hairs no longer `bald` (a tag never makes a hair bald; only Bald, Shaved,
    PatchyShave and RoughShave are): Vanilla Races Expanded's 47 gene hairs tagged Shaved (46 now `wordFrom` `texture`,
    `word` empty until the census measures them; the phytokins' Pixie `short` by its name), Vanilla Hair Expanded's
    Frida (`texture`), the game's Elder and Scatman (`short`: hair left at the sides). `beards.csv`, Moustache, Machete,
    FurskinCurlyMoustache and BeardFurskinMoustache ("long stache") `moustache`, no longer `full` (BeardFurskinMoustache's
    first wording "a moustache, grown from fur").
  - What reads differently: the game reads a person's hair and beard the same way (`PortraitReader`), so a person with
    one of those 50 hairstyles is no longer matched as `bald`, a man with one of the four moustaches is `moustache`, and
    the bright red gene's hair is `red` in `missing.csv`. The adjuster, for a picture's `hair` `bald`, now chooses only
    among the four hairless styles, and for `beard` `moustache` among the four moustaches. A plan or a check that took
    `bald` from `hairs.csv` for the highmates', phytokins', fungoids', sanguophages' and archons' gene hairs, or `full`
    for those moustaches, should take the new words.
- **The merren's tail and the Goodra's feelers (5 December 2026, Rimfolk 0.432.0; the Studio's two questions).**
  `kinds.csv`: Stagz_Merfolk_Coastal and Stagz_Merfolk_Abyssal have `features` `tail` (Stagz_Fishtail replaces the
  legs with a fish tail; the game now reads the one-word `fishtail` as a tail in `PortraitLibraryMath.FeaturesOf`). No
  `scales`: the genes put the scales on the ear fins only, and the looks now say so (coastal "wide, webbed, scaly fins in
  place of ears", abyssal "the fins partly covered in colourful scales"). PoI_Goodra keeps `features` `tail` and its look
  no longer says horns: "two short, stubby feelers and two long, drooping ones on the top of the head" (its genes are
  antennae, none horns). No column changed.
- **The looks catalogue and the looks census (5 December 2026).** The player: "And looks catalog, yes, please. Go
  ahead." (docs/HANDOFF.md, "the looks catalogue").
  - New in the catalogue (section 4, "The looks catalogue"): `hairs.csv` (294), `beards.csv` (52), `tattoos.csv` (37),
    `heads.csv` (185), `bodies.csv` (7), `hairColours.csv` (57), `skinColours.csv` (102), `eyeColours.csv` (21),
    `lookGenes.csv` (495), `faceParts.csv` (36), and `kindLooks.csv` (1395: for each kind of `kinds.csv` and each sex,
    which hair, beard, tattoos, head, body and hair, skin and eye colours a grown-up may have by the game's rules). From
    the player's own copy of their mods' defs, the enabled mods only; kept by `Tools/PortraitArt/looks_census.py`;
    every def name checked against `docs/player-mods` (`catalogue_check.py`). No existing column changed.
  - One vocabulary: each item's `word` is the record's word as the game reads it (hair `bald short medium long braids
    bun tied`, beard `none stubble moustache short full`, build `slim average heavy broad`, head `average narrow wide
    gaunt` `heavy jaw` `unusual`, colours by `catalogue_words.hair_word` and `skin_word`); `looks` a first wording,
    `wordedFrom` `name`, `label` or `description` until it is worded from the census's sheet (`picture`) or by `hand`.
  - New in the game: Rimfolk's settings, Portraits, "Count the looks" (and the debug action "Portraits: count the
    looks"). It writes `looks-census.csv` and `looks-sheets\` (contact sheets `hair-NN.png`, `beard-NN.png`,
    `head-NN.png`, `tattoo-NN.png` and `index.csv`) into the library folder (section 4, "Written by the game"). The
    player runs it; then `looks_census.py --census` here fills the tables' `seen`, `seenKinds`, `sheet`, `measured` and
    kindLooks's `seen`, `seenWords`, `pawns`. Until then those columns are empty.
  - `catalogue_words.py` is unchanged. `catalogue_check.py` now checks the looks tables too (each def an active one of
    its type, kindLooks's kinds in `kinds.csv`, what a kind may have in its table, the shares summing to 1; a table not
    there is skipped), so a copy of it in the Studio can take that part. `LooksCensusMath.cs` (new, under `UI/Faces`)
    holds the census's file and the sheets' grid.
- **Game (5 December 2026): new people adjusted towards their picture, and a new file `library\adjusted.csv`.** With the
  setting "Adjust new people to their picture" on (off by default), a new person of a kind that looks human (the six
  `humanLooking=yes` kinds of `kinds.csv`) is brought closer to their picture in looks only when they first come onto a
  map: skin shade, hair colour, hairstyle, a grown man's beard, a grown-up's build, only as the game could have made them,
  and only while a balance count keeps every look as common as the game made it. Every other kind keeps what the game gave
  it in every look (the player, from the Studio's chat: "we rather kind of exempt these ... and just change pawns for the
  ones where it's more consistently and accurately possible to match"); another kind is let in only look by look and only
  when the player says so (`PortraitAdjustMath.LetInLater`). The new file is described in section 4; nothing the Studio
  reads changed. The records' `hair`, `hairColour`, `beard`, `build` and `skin` now change people in the game, so on these
  six kinds they matter more than before: the Studio's check of them (0.31.0) is what keeps the adjusting right. Copied
  file added: `PortraitAdjustMath.cs` (section 7), optional for the Studio.
- **Catalogue (5 December 2026, second pass): every kind checked against the player's own copy of their mods' files.**
  Asked from the Studio's chat (its points per kind); the player's copy, not the mods' public repositories, decides.
  - `skins` and `hairColours`: the hex values are now the colours the genes set in the player's game, the slugs kept.
    `Skin_BlueGray` is Rimsenal's #536878 for both the venators and the Uredd: the player's game loads Rimsenal after
    the venators' mod, so its definition wins.
  - Paws of Interest, the five apes, Korg and Rimsenal's two kinds are read from the player's copy too. Paws of
    Interest: each kind's skin genes (its fur or skin colours) in `skins` and `genes`; only the Vaporeon, Goodra and
    Marshmallow are bald and beardless and the Netskie beardless, so the others have `hair`, `hairColours` and `beards`
    as a person's (`hairNoun` hair): they grow ordinary hair over the animal head, as the game draws them. The Åskbarn
    and Uredd had each other's parts: the Åskbarn has pointy ear appendages, a bladed tail and white or pale mint-teal
    hair; the Uredd blade ear appendages, a spiked tail and sky-blue or white hair.
  - `guessed` no for all 82 kinds (22 before). `farFromHuman` no for the abyssal merren (built as the coastal ones)
    and the spirit (an ordinary person drawn see-through); both keep their `body`. 50 kinds have `farFromHuman` yes,
    66 a `body`.
  - `builds` from the body genes: heavy for the stoneborn, bogleg and orangutan; average for the chimpanzee, bonobo,
    elves and fairies; average or slim for the venator, Åskbarn, lowmate and Marshmallow; average, slim or broad for
    the forsaken; an ordinary mix for the lapis and wolfman (no body gene).
  - `alwaysLooks`: batWings for the efreet and malachai, insectWings for the hiveling, glidewings for the uhlan. In
    `looks.csv` glidewings is now "a small pair of bat-like wings growing from the shoulder blades".
  - `ageingGenes` and `ageless`: the monarch fairy (FG_Fairy) is ageless through FG_Venenum (the mod does it in its
    own code, so Rimfolk's age reader does not count it); AG_ExtraordinaryLifespan for the forsaken; GS_Fleeting with
    GS_RapidAge for the korg.
  - Hair and beards: the nereid bald and beardless; the taukai and fungoid with a person's beards; the lycan's men
    always bearded (Furskin); the efreet's hair as a person's; the fungoid's and mycomorph's crest in the seven fungal
    colours; the lapis's rocky ridges in the hair colour. The phytokins' bark takes the skin's own colour (no skin
    gene). The highmate keeps to the base game's genes (sheer white, blue or purple skin, long snow-white hair); its
    Vanilla Races Expanded cat ears and tail are an option of that mod's patch, which is not in the player's copy,
    noted in the row.
  No tool and no column changed. Copied file changed: `PortraitLibraryMath.cs` (`FeaturesOf` reads bat, canine and
  feline ears as long ears, demon ears as pointed, a bat or canine nose, the fox face and the drakonori head as a snout,
  the drakonori and nereid scales; a reptilian word beside a horn word is horns only; a kind's name counts only next
  to "head" or "body"). The Studio: sync `kinds.csv`, `looks.csv` and its code copies, and replan the kinds whose look changed;
  `body` is the column for everything below the head, `look` for the face and head.
- **Rimfolk (5 December 2026): which painted versions are used, two settings.** No format changed. The game's
  settings "Painted expressions used" (blink, smile, frown, pain; by default blink, frown and pain) and "Painted
  conditions used" (every condition; by default none) decide which painted versions it shows and asks for:
  `variants-wanted.csv` now lists only the words switched on, so by default no smile and no conditions. Copied files
  changed: `PortraitLifeMath.cs` (`FacesOffByDefault`, `ConditionsOnByDefault`, `FacesUsed`, `ConditionsUsed`,
  `LetGo`, and `Want`, `ConditionWanted` and `ConditionStep` with the words in use) and `PortraitVariantsMath.cs`
  (`ExpressionsWanted` and `ConditionsWanted` with the words in use). The old calls work as before. The Studio syncs
  its copies; nothing else changes on its side.
- **Catalogue (5 December 2026): every kind's look from its genes, and a new last column `body` in `kinds.csv`.**
  Asked from the Studio's chat: no human body under an animal head, and every kind checked against its real genes.
  - `body` (after `notes`): the whole body below the head in plain, lowercase, comma-separated phrases, without the
    kind's name in front (what covers the neck, shoulders, chest and arms; the hands; the build and stance; a tail
    or wings). Filled for all 52 kinds with `farFromHuman` yes and for 14 others whose body differs visibly (the
    genie, neanderthal, pigskin, yttakin, starjack, the four fairies, the avaloi, stoneborn, the coastal merren, the
    uhlan and the wolfman); empty for the rest. `look` never contradicts it. The planner can say it after the look
    wherever the picture shows more than the face, in place of `shape`'s "on a slim body" wording.
  - `look`, `shape`, `sign`, `features`, `skins`, `hairColours`, `hair`, `beards` and `genes` rewritten for 59
    kinds (58 new looks) from their genes: Alpha Genes, the Vanilla Races Expanded mods and Det's Xenotypes from
    their files; Awakened Apes and Rimsenal from the gene lists on their Workshop pages; Paws of Interest from its
    gene names and pictures. No look names a human body or face for a kind that has none.
  - `farFromHuman` now yes for the animusen (a fox's face), fleetkind, helixan and lycan, no for the wolfman (the
    lycan is the furred night form, the wolfman the day form with chest fur). `humanLooking` unchanged.
  - `sexes` now `female` for the gauranlenkin, animakin, poluxkin and ocularkin (their genes make them women)
    and for Paws of Interest's Marshmallow.
  - `guessed` yes for 22 kinds (49 before); no xenotype was missing.
  No tool changed (`catalogue_words.py` does not read the column; `save_census.py` keeps it).
  The Studio: sync `kinds.csv` and use `body` in the planner.
- **Catalogue (3 December 2026): `factions.csv`, the faction catalogue.** New file in `docs/portrait-art/catalogue`,
  kept here by `Tools/PortraitArt/faction_census.py` (tests `test_factions.py`): every humanlike faction of the player's
  enabled mods, Rimfolk's peoples among them, 91 rows (the game 24, other mods 40, Rimfolk 27), with the columns
  `faction,family,label,mod,age,ages,hostile,kinds,wear,carry,colours,prompt,howCommon,notes` (section 4). The player
  asked for faction pictures and chose the list first ("Only the list for now (A)"): nothing in the records, the lists
  or the game reads it yet, no record field or list column is added, and a `raider` look is not in `looks.csv`; a
  faction word in the lists (B) and raiders' pictures (C) wait for the player. No other catalogue file changed.
  The same day two rows changed: the medieval hand-over people (`Rimfolk_People_Medieval`) now takes the groups of VFE
  Medieval 2's civil clan (family `clan`), not the dark elves' (a fault in the game, fixed: a town the colony was takes
  another people's groups only when they are humans, mostly baseliners, with no animals or mechanoids among its fighters),
  and the spacer one (`Rimfolk_People_Spacer`) keeps the game's outlander groups (family `outlander`), as Rimsenal's
  spacers bring mechanoids.

- **Rimfolk, the review of the portraits in the game (2 December 2026, `docs/review-portraits-game.md`).** No file
  format changed: records.xml, missing.csv, people.csv, variants-wanted.csv, deleted.csv, corrections.csv, training.csv
  and the save's `PortraitKeeper` (its `creaturePicks` now saved earliest chosen first, the same dictionary) are as they
  were. Copied files changed: `PortraitLibraryMath.cs` (`PinFit` is 0 for a person of the other sex than the pinned
  picture's, so a namesake of the other sex in another save never gets a pin; `PinFor`, `StillFits` and `Choices` follow
  from it; new `NotablesToLetGo`, the notables whose held faces are let go) and `CreaturePortraitMath.cs` (new `KeepPick`,
  `OrderOf`, `InOrder`: a creature's picture chosen by hand kept in the order chosen, the earliest let go past the cap).
  In the game, not copied: the starting pawns' page reads its pawns' names for the pins; a creature with no picture is
  a "creature" line in missing.csv even while the library has no creature pictures at all (never a Pokémon); the game
  brings in its written lists' results every frame, so `people.csv`, `variants-wanted.csv` and `missing.csv` are written
  at every save even when no portrait was on the screen since the last one.

- **Catalogue (28 November 2026): looks for creature waves 3 and 4.** The player chose to have them written now.
  `creatures.csv` has a `look` for 354 of the 360 wave 3 creatures (the other mods' animals) and 263 of the 270 in wave
  4 (genetic hybrids, magic summons, other mods' mechanoids and drones): 835 creatures with a look in all, against 218
  before. Written from each creature's own def and texture where the mod's source is public, else from its Workshop
  page or the real animal, said in `notes`; the 13 without one say why in `notes` (ReGrowth's hemolope, neutrolope,
  rimclaw, owlbeast, toxbeaver, toxirrel; the Rimsenal spacers' bombito, borer, krambon, omniservant, psiloid,
  skutaton, tagmaton). Seven rows now have `sexes` `male;female` with `maleLook` and `femaleLook` (AEXP_Lion,
  VAEWaste_Toxlion, VAEWaste_Wastedeer, VAERoy_Crane, VAERoy_Pheasant, AA_SpinedGow, DevDesigner_AncientDeer). Wave 5
  (PokeWorld) has none. No column added, renamed or removed; waves, groups and every other row as they were.

- **Rimfolk 0.306.1 (27 November 2026): no Pokémon in missing.csv.** The player: "it doesn't really make sense to
  generate images for Pokemon because it just will not look like the actual Pokemon". The game writes no "creature"
  line for a PokéWorld creature any more; old lines of the file stay until it is written again. The player also holds
  the painted variants for now ("these variations, are unfortunately not really similar enough to the pawns that it
  makes sense"): nothing new for them in the game, no `talking`.

- **Rimfolk 0.306.0 (26 November 2026): a picture reaches its person by itself.** With no name in `pawn` (Rimfolk Studio
  0.20.0 writes none for "a picture of this person as they are"), a picture made for someone is an ordinary picture in
  every save. When the library has changed since one of the colony's own people was last looked at, and a picture whose
  face no one else keeps fits them nearly exactly (the matcher's distance 1 or less: one described from their own words)
  and clearly better than the one the matcher gave them (nearer by 1.5 or more), it becomes theirs, with a message. Never
  one they chose by hand or one pinned to them, never a face someone else keeps. Two pictures made for one person are two
  faces and may go to two people. In the copied `PortraitLibraryMath.cs`: `Better`, `NearlyExact`, `ClearlyBetter`.
  Nothing changes in the formats.

- **Rimfolk 0.305.0 (25 November 2026): a variant dismissed in the game, and pictures made for a name free in other
  saves.**
  - The large portrait's right-click menu has "Dismiss this variant: <name>..." for each variant shown now: the
    painted condition shown in place of the picture, else the expression held on the face (a blink only while held in
    sleep), and the mark variant shown. It goes the way "Delete this variant for good" in "About this picture" goes: a
    line in deleted.csv with its file and record, its record out of records.xml, its file (and a mark variant's own
    expressions and conditions) to the bin or deleted as the setting says; the picture and its other variants stay.
    While someone still needs it, variants-wanted.csv lists it again at the next save under the next free name
    (`<name>_v-<word>-2.png`). Nothing changes in the formats.
  - A picture with a name in `pawn` is pinned only in a save where one of the colony's people has that name (as the
    pins always matched: nickname, the name on the colonist bar, first, last or full name). In a save where no one has
    it, it is an ordinary picture of the library: free for whoever fits it best, its face (`character`) free too, counted
    in the missing list like any other. A newcomer with that name gets it as theirs. Made with `PortraitRecord.pinFree`
    (not in records.xml) and `PortraitLibraryMath.FreePins`, both in the copied `PortraitLibraryMath.cs`.

- **Rimfolk 0.304.0 (25 November 2026): painted conditions and the people list.**
  - The game knows Rimfolk Studio 0.13.0's eleven condition words, a list of their own after the expressions and the
    marks in `PortraitVariantsMath.Words` (`PortraitLifeMath.Conditions`): `asleep tired hurt wounded ill freezing`, then
    `overheated starving drunk breaking unconscious`. `variants-wanted.csv` lists them for the colony's own people
    (priority 1, after their expressions and marks) with an empty instruction (the Studio's script words them), for the
    version shown for them (a mark variant's too: `X_v-lostEyeLeft_v-asleep.png`). The game shows one in place of the
    picture while it holds, the most serious first (unconscious, breaking, wounded, ill, freezing, overheated, starving,
    asleep, hurt, drunk, tired), on the portraits the setting "What they go through, on their portraits" covers, with no
    blink or expression over it and the drawn effect for it faint. Its record: `variant` the word, `variantOf` the
    picture's defName, as the Studio writes it. A new word (such as `talking`) is agreed with the Studio first.
  - New file written by the game at every save: `library\people.csv` (section 4), one line for each of the colony's
    people and each notable: what the game sees in them, what their picture does not show, what changed and since when.
    The rules are in a new copied file, `PortraitPeopleMath.cs`.
  - `catalogue_words.py` stays here, the Studio keeps a copy (section 0).
- **The lists, styles, planners and scripts are the Studio's (24 November 2026, taken over at commit e10103f).** Removed
  here with a line in their place (`docs/portrait-art/batches/README.md`, `Tools/PortraitArt/README.md`), and the
  planners' report `catalogue/COVERAGE.md`. Two changes to them were made here after e10103f and are in Rimfolk Studio
  0.13.0 since (its catalogue copy at a79f21d): commit 7c3fd068 (`plan_creatures.py --variety`, the lists `creatures-05` to `08`, 542 rows) and commit 0db5c947
  (`plan_batches.py --phases characters4`, `round4_list`, `round4_wants`, `ROUND4_*`, `round3_list` ending at
  `characters-16`, the lists `characters-17` to `20`, 800 rows, and its test). The catalogue kept here; its tests too.
- **The characters' fourth round (24 November 2026):** new lists `characters-17` to `20` (800 rows, the people columns
  as before) from `plan_batches.py --phases characters4` (`round4_list`, `round4_wants`, `ROUND4_*`; `round3_list` now
  ends at `characters-16`). The likeliest colonists, mostly broad. Nothing to change in the Studio.
- **The creatures' variety round (24 November 2026):** new lists `creatures-05` to `08` (542 rows, the same columns and
  style as `creatures-01` to `04`): more pictures of the same 208 creatures in new poses. `plan_creatures.py --variety N`
  makes such a round. Nothing to change in the Studio: the lists are like the others.
- **Rimfolk 0.303.2 (24 November 2026):** `kinds.csv` `humanLooking` now yes for only 6 kinds (Baseliner, Dirtmole,
  Highmate, Hussar, AG_RandomCustom, MultiMind_ConjoinedHuman); the player moved Genie, Neanderthal, Sanguophage,
  Waster, AG_Helixien, both VREA androids, VREH_Uhlan, VRE_Bruxa and CreepJoiner to the fantasy races. The game's list
  is the same (`PortraitLibraryMath.HumanLookingKinds`, a copied file).
- **Rimfolk 0.303.1 (24 November 2026): pointed ears are fine for the fantasy races.** The player: "for all the fantasy
  races, it's totally fine. They anyways look unusual ... But for humans, of course, or anything that's really close to
  humans, they should not have pointy ears ... unless the pawn for some reason has its xenotype on pointy ears."
  - `catalogue/kinds.csv` has a new column `humanLooking` (yes or no; after `farFromHuman`): 16 kinds look human, the
    other 66 are fantasy races.
  - The game: a picture with the feature `pointedEars` never stands for someone who looks human and hasn't got pointed
    ears from their genes (a new hard rule, `PortraitLibraryMath.EarsAgree`, also in `Shows`); for a fantasy race it
    costs nothing (`Parts`). Copied file changed: `PortraitLibraryMath.cs` (`HumanLookingKinds`, `HumanLooking`,
    `EarsAgree`, `HardRules.ears`, `PortraitLook.ownXenotype`).
  - For the Studio's check and review: pointed ears on a picture of a fantasy race are no reason to leave it out (keep
    it, with `features add:pointedEars`); on a human-looking kind they still are, unless the row's kind has pointed ears.
- **The Pokémon out of the creature lists (24 November 2026):** `creatures-01` lost 24 rows and `creatures-02` 6, all
  of the catalogue's group `pokemon` (PokeWorld); every other row is unchanged, names included. `plan_creatures.py` has
  `--without` (default `pokemon`): those groups get no rows and are taken out of the lists. The catalogue keeps them.
  Nothing for the Studio to change (the player): it reads the lists as they are.
- **Rimfolk 0.303.0 (24 November 2026): the gods' pictures.**
  - records.xml: `ColonyCouncil.BackdropDef` has a new, optional field `god`: the domain of the god whose place it shows
    (`harvest storm hunt healing war craft way dead night hearth wild waters machine void`). The game shows such a
    backdrop only behind someone praying at a god's place of that domain or standing in its temple, and never elsewhere
    (`BackdropMath.GodDomains`, `BackdropMath.Choose`; `BackdropRecord.god`, `BackdropWhere.god`). An unknown word is a
    problem line of the record.
  - A creature record's `race` may now name a god's own pictures: `god:<Key>:<age>`, `god:<Key>`, `god:<domain>:<age>`,
    `god:<domain>` (a god walking the map, shown as itself) and `godbeast:<Key>` (the beasts that walk with it); the
    game tries them in that order (`CreaturePortraitMath.GodKeys`, `BeastKeys`, `FirstCandidates`). Ages are
    `tribal medieval industrial spacer`. The Studio should not check these against the creature catalogue.
  - New lists from the new `Tools/PortraitArt/plan_gods.py` (with `test_gods.py`): `backdrops-gods` (56 rows, the
    backdrop columns plus `god`; paint in `style-rimworld-backdrops`), `gods-01` (92 rows, the creature columns,
    `creature` holding the keys above; painted in the creatures' style by itself), `priests-01` (64 rows, the people
    columns, role `priest`, every age's dress; a people's style).
  - Update-PortraitLibrary writes a backdrop's `god` from its row. Copied files changed: `BackdropMath.cs`,
    `CreaturePortraitMath.cs`.
  - The game reads the colony's own priest (the council's seat) as role `priest` for the matcher.
- **Rimfolk 0.302.1 (23 November 2026):** nothing for the kit or the Studio (the peoples' leaders and log errors).
- **Rimfolk 0.302.0 (23 November 2026): animals and creatures.**
  - records.xml has a third element, `ColonyCouncil.CreaturePortraitDef` (`defName`, `texPath`, `race`, `sex` any, male
    or female, `age` baby, juvenile or adult, `character`). `PortraitFolderMath.Parse` takes a fifth, optional list for
    them; without it they are passed over quietly (no problem line). `PortraitDeleteMath.WithoutRecords` takes them out
    too. New pure file `Source/ColonyCouncil/UI/Faces/CreaturePortraitMath.cs` (the record, the matching): add it to
    the Studio's `FILES`.
  - New lists `creatures-01` to `04` (columns `name,subject,pose,count,seed,creature,sex,age,mod`), from
    `catalogue/creatures.csv` by `Tools/PortraitArt/plan_creatures.py` (`creature_census.py` keeps the catalogue).
  - New style `style-rimworld-creatures.json` (1024 x 1024, no face fix) with a new field `"for": "creatures"`.
    Run-PortraitBatch swaps a people's style for it on a list with a `creature` column, and notes a creatures style
    chosen for people.
  - Update-PortraitLibrary writes a creature record for a row with `creature` (`Creature_<list>_<row>_<run>_<NN>`;
    corrections apply, only `out`, `sex` and `age` mean anything; no variants or depth maps).
  - Check-Pictures leaves creatures out (a creature record, or a folder `creatures-NN`) and says how many.
  - missing.csv: `what` can be `creature` (kind = the race's def name, with its age and sex).
  - The game's save keeps the pictures chosen by hand for creatures (`PortraitKeeper.creaturePicks`).
- **Characters lists, third round (23 November 2026):** `characters-08` to `16`, 1,632 rows, the same columns as
  before; one picture a row.

## 1. What the player asked for

The player, 23 November 2026:
- "at this point, I would really love to have like one UI for the whole software. So I don't know if it's best if we
  transport this into a separate GitHub, but then I have a UI to manage and coordinate all of these scripts and
  decisions. So like one unified UI with like especially visual buttons and representations of kind of what we're
  doing, all the steps required, because then I can much more effectively handle it. And you know, if I have like all
  these tables, table views or something similar for all the files and whether they're in sync or not and whether what
  attributes they have, like a database. So really combine all this workflow and that I don't have to run and update
  individual scripts at the same time."
- "a kind of this unified program that really monitors and does like quality check and lets me know if things are
  missing or if I deleted stuff or what do I need to copy where and where is it missing still"
- "I can say where all my folders are. It scans for folders all the time. It allows me to sync between the different
  locations, give tasks, monitor the progress of tasks, perhaps clean up, see my storage, all these things."
- On the guide: "keeps the whole step-by-step procedure on track and documented with what it does ... when it changes,
  please update it."
- Earlier the same day, things that went wrong and that the program should prevent or show: the batch lists the
  pictures were made from were deleted while tidying up ("I've deleted all the older batches lists inbetween to celan up
  the folders... didn't know that I would still need them"), so the library lost most of its records; "i don't fully
  remember which of the batches i've already imported with the new style ... some were partial, some perhaps complete,
  some twice etc. it's a bit of a mess"; a save loaded during that time gave every colonist a worse picture; the
  picture check's misreadings left about a quarter of the library out of the game, found only by reading the update's
  console output.

## 2. The player's set-up

- Windows, two computers: a PC with the graphics card (ComfyUI runs there) and a laptop; RimWorld 1.7 on both.
- The kit folder `Rimfolk-portraits` lives on the PC (`H:\Comfy AI Images\Rimfolk-portraits`) and is synced by Proton
  Drive, which shows it on the laptop under "Other computers"; Proton Drive fetches files on demand, so a scan must not
  read every file's content.
- ComfyUI Desktop on the PC; its output folder `ComfyUI-Shared\output\Rimfolk` (the exact path is in
  `copy-settings.json` next to `Copy-ToLibrary.ps1`). ComfyUI's API at `http://127.0.0.1:8000` (Desktop) or `:8188`.
- Models the player installed: FLUX.1 Dev with their own style LoRA `rmwstyle.safetensors` and `SameFace_Fix.safetensors`;
  a background remover; Qwen3.5 4B for the check; Depth Anything 3 (optional); FLUX.1 Kontext Dev (optional).
- In RimWorld, Rimfolk's setting "Portrait library folder" points at `Rimfolk-portraits\library`.

## 3. The steps today

See `GUIDE.md`, "Each round, step by step". In one line each:

| Step | Script (in the Studio's folder `kit` since 24 November 2026; first written in `Tools/PortraitArt` here) | Reads | Writes |
|---|---|---|---|
| Paint | `Run-PortraitBatch.ps1` | `batches\<list>.csv`, `batches\style-*.json`, `rimfolk-workflow-api.json` | ComfyUI queue; `output\Rimfolk\<list>\*.png`; `logs\` |
| Copy in | `Copy-ToLibrary.ps1` (in ComfyUI's `output\Rimfolk`) | the output folder, `library\deleted.csv` | `library\<list>\*.png`; runs Update |
| Records | `Update-PortraitLibrary.ps1` | `batches\*.csv`, the library's pictures, `corrections.csv`, `deleted.csv` | `library\records.xml` |
| Check | `Check-Pictures.ps1` | the library, `checked.csv`, `rimfolk-check-workflow-api.json` | `checked.csv`, `check-report.csv`, `corrections.csv`, an example zip; offers Update |
| Review | `Review-Pictures.ps1` (a page on localhost) | `corrections.csv`, `check-report.csv` | `corrections.csv`; offers Update |
| Depth maps | `Make-DepthMaps.ps1` | backdrops, `rimfolk-depth-workflow-api.json` | `<backdrop>_depth.png`; runs Update |
| Variants | `Make-Variants.ps1` | `variants-wanted.csv`, `rimfolk-variant-workflow-api.json` | `<picture>_v-<word>.png`; runs Update |
| Training set | `Make-TrainingSet.ps1` | `training\`, `logs\` | `training\set\` |

Animals and creatures (the lists `creatures-NN`, since 23 November 2026) go the same way: painted in
`style-rimworld-creatures` (picked by itself for such a list), copied in as cut-outs, recorded as
`ColonyCouncil.CreaturePortraitDef`; the check and the variants leave them out. The gods' pictures (24 November 2026)
too: `gods-01` as creatures (the gods walking the map and their beasts), `backdrops-gods` as backdrops (the gods'
places), `priests-01` as people.

Each `.ps1` has a `.cmd` to double-click (Run-PortraitBatch is run with right-click, Run with PowerShell). They are
Windows PowerShell 5.1 scripts; they also run under PowerShell 7 (tested here on Linux, except what needs Windows: the
side check's pixel reading).

## 4. The files and their formats (the contracts)

All CSV files are UTF-8 with a byte-order mark, CRLF, comma-separated, quoted where needed; a file saved again by Excel
may use semicolons (every reader here accepts both). Paths inside files use backslashes.

**Batch lists** `batches\<list>.csv` (people): `name,subject,pose,count,seed,kind,race,sex,age,skin,hairColour,hair,beard,
build,era,dress,features,marks,looks,role,facing,pawn`. `name` is the row's key (`p_baseliner_f_adult_char_veryfair_auburn_01`);
`subject` (+ `pose`) is the prompt; the rest is the picture's description (kind = xenotype def name, `Baseliner` for
none; race = race def names, empty for human; sex `male`/`female`; age `baby toddler child teen young adult middle old
elder`; skin and hairColour `#rrggbb`; hair `bald short medium long braids bun tied`; beard `none stubble short full
moustache`; build `average slim heavy broad`; era `tribal medieval industrial spacer`; dress `rags work fine robes
armour`; features, marks and looks `;`-separated words; role one word; pawn = a colonist's name for a picture made for
them: theirs alone in a save where one of the colony's people has that name, and in a save where no one has it an
ordinary picture, free for whoever fits it best, its face too (since 0.305.0; before, it was kept for that name in
every save and given to no one else)). Backdrops: `name,subject,count,seed,place,rooms,outdoors,era,contents`, and for the gods' places (`backdrops-gods`)
`god` (the god's domain). Animals and creatures (`creatures-NN`, and the gods' `gods-NN` whose `creature` holds a god's
key, `god:<Key>:<age>` ... `godbeast:<Key>`):
`name,subject,pose,count,seed,creature,sex,age,mod` (creature = the race's def name; sex `male`/`female`/`any`; age
`baby`/`adult`, a juvenile taking an adult's picture; the row's name `c_<creature>_<age>_<m, f or a>_<NN>`). Planned in
Rimfolk Studio since 24 November 2026 (its `plan_batches.py` for people, `plan_creatures.py` for creatures,
`plan_gods.py` for the gods), from its copy of `docs/portrait-art/catalogue/` (`creatures.csv` kept here by
`creature_census.py`); a list must be kept as long as pictures made from it exist.

**The kinds catalogue** `docs/portrait-art/catalogue/kinds.csv` (kept here; UTF-8 without a byte-order mark, LF,
comma-separated, quoted where needed, lists inside a cell `;`-separated):
`kind,slug,race,mod,label,saveCount,spawn,weight,wave,sexes,ages,lifeExpectancy,ageingGenes,ageless,farFromHuman,
humanLooking,skins,hairColours,hairNoun,hair,beards,builds,eras,roles,genes,alwaysLooks,look,shape,sign,features,
guessed,notes,body`, one row for each xenotype of the player's enabled mods and each humanlike race besides the
human. `look` starts "a <label>:" and says the face and head; `shape` the head or body's shape in a few words;
`sign` what makes the kind recognisable; `features` record words (`pointedEars longEars horns tusks fur scales
gills glowingEyes markings tail snout`); `body` (since 5 December 2026) the whole body below the head in
plain phrases with no kind name in front, filled for every `farFromHuman` kind and for others whose body differs,
else empty; `guessed` `yes` while the genes are not seen in a save or the mod's own files. The columns before
`humanLooking` hold no commas or quotes (Tools/Tests `PortraitEarsTests` reads them plainly).

**The faction catalogue** `docs/portrait-art/catalogue/factions.csv` (since 3 December 2026; kept here by
`faction_census.py`, read by nothing yet; like the catalogue's other files UTF-8 without a byte-order mark, LF,
comma-separated, quoted where needed, lists inside a cell `;`-separated):
`faction,family,label,mod,age,ages,hostile,kinds,wear,carry,colours,prompt,howCommon,notes`, one row for each humanlike
faction of the player's enabled mods that isn't the player's own. `faction` the FactionDef's name (the key); `family` a word shared by factions whose people dress
alike, or empty; `age` `tribal medieval industrial spacer` (its own); `ages` the ages a people can reach in play, or
empty; `hostile` `permanent enemy`, `usually hostile` or `friendly at start`; `kinds` its humanlike PawnKindDef names,
the commonest first; `wear` up to five apparel labels or plain words (`armor`, `shirt`), the outer layer first, body and
head only; `carry` up to three weapon labels or plain words (`rifle`); `colours` `#rrggbb=word`; `prompt` a plain wording of how
one of its people looks, starting "a" or "an"; `howCommon` one of `in every world`, `in a new world by default` (with
`; more can arise in play`), `only when chosen at world creation`, `never at world creation: made in play`, `in every
world, hidden: met only through events`, `only through events`; `notes` free text. `family`, `prompt` and `notes` are
kept by hand once written; the rest is written again by the census.

**The looks catalogue** `docs/portrait-art/catalogue/hairs.csv` ... `kindLooks.csv` (since 5 December 2026; kept here
by `looks_census.py`; UTF-8 without a byte-order mark, LF, comma-separated, quoted where needed, lists inside a cell
`;`-separated; the catalogue's `README.md`, "The looks catalogue", says more). One row a def of the player's enabled mods,
`defName` the key:
- `hairs.csv` `defName,mod,label,word,wordFrom,measured,looks,wordedFrom,styleGender,styleTags,category,requiredGene,
  requiredMutant,texPath,sheet,seen,seenKinds,notes`; `beards.csv` `defName,mod,label,word,wordFrom,looks,wordedFrom,
  styleGender,styleTags,category,requiredGene,noGraphic,texPath,sheet,seen,seenKinds,notes`; `tattoos.csv` `defName,mod,
  label,place,looks,wordedFrom,styleTags,category,requiredGene,noGraphic,texPath,sheet,seen,seenKinds,notes` (`place`
  `face`/`body`); `heads.csv` `defName,mod,word,looks,wordedFrom,gender,randomChosen,weight,narrow,requiredGenes,forcedBy,
  graphicPath,sheet,seen,seenKinds,notes`; `bodies.csv` `defName,mod,word,looks,wordedFrom,forcedBy,texPath,seen,
  seenKinds,notes`.
- `hairColours.csv` `defName,mod,label,source,colour,word,weight,darkSkinFactor,kinds,seen,seenKinds,notes` (`source`
  `gene`, `dye`, `preset`); `skinColours.csv` `defName,mod,label,source,colour,word,weight,minMelanin,kinds,seen,seenKinds,
  notes` (`source` `melanin`, `override`, `hair colour`); `eyeColours.csv` `defName,mod,label,source,colour,word,gene,
  kinds,texPath,seen,seenKinds,notes` (`source` `gene`, `Facial Animation`); `lookGenes.csv` `defName,mod,label,part,
  category,forces,forbids,looks,wordedFrom,kinds,notes`; `faceParts.csv` `defName,mod,part,looks,wordedFrom,gender,chance,
  texPath,notes`.
- `kindLooks.csv` `kind,sex,what,may,mayCount,rule,seen,seenWords,pawns,notes`, the key `kind,sex,what`: `what` one of
  `hair beard head body faceTattoo bodyTattoo hairColour skinColour eyes`; `may` `def=share;...` (the commonest first,
  shares summing to 1; `natural` for eyes no gene draws), or `*` for the common list (hair: every hair with no
  `requiredGene` or `requiredMutant`, weighted by style gender, for a man Male 70, MaleUsually 30, Any 60, FemaleUsually
  5, Female 1, a woman's mirrored; beard: every beard with no `requiredGene`, weighted the same; tattoos: every tattoo of
  that `place` with no `requiredGene`; head: every `randomChosen` head of this sex or none with no `requiredGenes`, by
  `weight`; hairColour: the `hairColours.csv` genes with a `weight` above 0, by weight; skinColour: the `melanin` rows
  with a weight above 0); `mayCount` how many it allows; `rule` in words.
- The words: `word` the record's word (hair `bald short medium long braids bun tied`, beard `none stubble moustache
  short full`, build `slim average heavy broad`, head `average narrow wide gaunt`, `heavy jaw`, `unusual`, colours by
  `catalogue_words`); `wordFrom` (hairs, beards) `words`, `tags` or `texture` (the game measures the hair's texture;
  `word` empty until the census fills it from `measured`; a tag never makes a hair `bald`); `looks` a phrase, `wordedFrom` `name`, `label`, `description`
  (written again on every build) or `picture`, `hand` (kept); `notes` by hand.
- Filled by the census (empty until the player runs it): `seen` how many of its people had it, `seenKinds`
  `kind=count;...` (the five commonest), `sheet` `<sheet file>#<cell>`, `measured` the hair's length by its texture;
  kindLooks's `seen` `def=share;...` (twelve at most, then `others=`), `seenWords` the colour words' shares, `pawns` how
  many of that kind and sex were made.

**Styles** `batches\style-*.json`: `label, style, frame, style_end, negative, width, height, count, guidance, steps,
sampler_name, scheduler, loras[{name, strength}]`, optional `cut` (false for backdrops) and `for` (`creatures` for the
creatures' style; Run-PortraitBatch swaps a people's style for `style-rimworld-creatures` on a list with a `creature`
column). The prompt is style + subject +
pose + frame + style_end; the LoRA boxes of the workflow are filled in their node-id order, spare boxes get strength 0.

**Picture files**: `<row name>_<style name>_<yyMMdd-HHmmss>_<NN>[_cut]_<counter>_.png` (ComfyUI's naming:
`^(?<name>.+?)_(?<style>style[^_]*)_(?:(?<run>\d{6}-\d{4,6})_)?(?<n>\d+)(?<cut>_cut)?(_\d+_?)?$`). A Windows copy name
(` (2)`, ` - Copy`) still counts as its picture. Variants: `<picture stem>_v-<word>[-N].png` (words: `blink smile frown
pain lostEyeLeft lostEyeRight eyePatchLeft eyePatchRight bionicEyeLeft bionicEyeRight scar burn missingEarLeft
missingEarRight artificialArmLeft artificialArmRight`, the conditions `asleep tired hurt wounded ill freezing overheated
starving drunk breaking unconscious` (since 0.304.0; made by Rimfolk Studio 0.13.0), `-2`, `-3` for one made again after a deleted one), nested
for a mark variant's expressions and conditions (`X_v-lostEyeLeft_v-blink.png`, `X_v-lostEyeLeft_v-asleep.png`); depth
maps `<backdrop stem>_depth.png`. Any word that is neither an expression (`blink smile frown pain`) nor a mark is a
condition.

**records.xml** (`library\`, written by Update-PortraitLibrary, read by the game): `<Defs>` of
`<ColonyCouncil.PortraitDef>` with `defName` (`Portrait_<list>_<row>_<run digits>_<NN>`), `texPath` (`<list>/<stem>`),
`variant`, `variantOf`, `pawn`, `xenotypes`, `races`, `sex`, `age`, `skinColor`, `hairColor`, `hair`, `beard`, `build`,
`era`, `dress`, `features`, `marks`, `side`, `looks`, `role`, `headwear`, `facing`, `character`, and
`<ColonyCouncil.BackdropDef>` with `defName`, `texPath`, `depthPath`, `place`, `rooms`, `outdoors`, `era`, `contents`, `god`
(a god's place: its domain; optional), and
`<ColonyCouncil.CreaturePortraitDef>` (an animal or creature) with `defName` (`Creature_<list>_<row>_<run digits>_<NN>`),
`texPath`, `race`, `sex` (`male`/`female`/`any`), `age` (`baby`/`juvenile`/`adult`), `character`. The game's parser:
`PortraitFolderMath.Parse`, `PortraitLibraryMath.Record`, `CreaturePortraitMath.Record`. The picture check leaves
creatures out (its form is about a person).

**corrections.csv**: `picture,field,value,apply,why`. `picture` = `<list>\<file>.png` (or the file alone). Fields: `out`
(the picture left out), `race`, `xenotype` (alias `kind`), `sex`, `age`, `skin`, `hairColour`, `hair`, `beard`, `build`,
`era`, `dress`, `headwear` (`true`/`false`), `role` (`clear`), `side` (`left`/`right`/`clear`), and `looks`, `marks`,
`features` with `add:word`/`remove:word`. `apply`: `yes` and `ask` are applied (ask = the check was less sure), `hold` is
applied as out until the player keeps it, `no` is never applied. `why` = the reason; `set in the game` marks the
player's own corrections from the game, which win over every other line for the same picture and field (for list fields
the same word); `kept as the model saw it (Review-Pictures)` marks features the player accepted on the review page
(these pictures go first if the library is ever cleaned up). Logic in C#: `PortraitCorrectMath` (Apply, Fixes, Append,
WithRecords, ApplyGameLines); in PowerShell: Update-PortraitLibrary's Apply-Corrections and Game-Last.

**checked.csv**: `picture,size,versions,checked,model,<form keys>,answer`; form keys `people sex age skin hair beard
ears horns tail wings eyes body eyemarks arms limbs hands weapons armour magic headwear tools unusual`; `versions` like
`people=3 sex=3 ... limbs=1` (a line is asked again when its version rises); `answer` the model's raw text.
**check-report.csv**: `picture,row,check,what is wrong,what the model saw,its row says,suggested fix,in corrections.csv`
(`check` = `1 wrong`, `2 shows more`, `3 shows less`, `4 not compared`, `5 set in the game`). What the check can change:
`GUIDE.md`, "What the check checks".

**Written by the game** (Rimfolk, into `library\`): `deleted.csv` `file,batch,row,record,date,how,sha256` (deleted for
good: never copied or recorded again); `variants-wanted.csv` `picture,word,instruction,who,priority,first` (on save; the
words: the expressions, the marks and, for the colony's own people, the conditions, whose instruction is empty; only
the expressions and conditions switched on in the game's settings "Painted expressions used" and "Painted conditions
used", by default blink, frown and pain and no conditions);
`people.csv` (on save, since 0.304.0; `PortraitPeopleMath`), one line for each of the colony's people (colonists,
slaves, prisoners) and each notable, in that order, then by name, with the columns
`id,name,fullName,standing,picture,record,shown,distance,words,lacks,changed,age,looks,marks,role,title,first`:
`id` the pawn's number (as the save's `PortraitKeeper` keeps it, `id`); `name` their short name (as a picture's `pawn`
column names them) and `fullName`; `standing` `colonist`, `slave`, `prisoner` or `notable`; `picture` the picture they
hold, its file from `library\` with forward slashes (empty for a mod's picture or none), `record` its record's name,
`shown` the version shown now where another (a mark variant's file); `distance` how far the picture is from them (the
matcher's distance, two decimals; empty without a picture); `words` the game's words for them (`PortraitLook.Words`,
as kept in the save); `lacks` what the picture does not show of them, `; `-separated: `age:<band>` (another age band),
`look:<word>` (a look of theirs it hasn't, the special ones first), `role:<work>`, `mark:<mark>` (with its side where it
has one: `mark:lostEye-left`); everything where they have no picture; `changed` what changed since a save before,
`; `-separated `<kind>:<value>@<yyyy-MM-dd>` (kinds `age`, `look`, `mark`, `role`, `title`; the date first seen), kept
while it still holds and the picture does not show it (a title while it is held), empty the first time someone is
listed; `age`, `looks`, `marks`, `role`, `title` what the next save compares against (their age band; their looks,
marks and titles `; `-separated; a title is the Empire's in its own words or the council office they hold, in small
letters); `first` the date they were first listed;
`missing.csv` `what,kind,look,role,mod,sex,age,skin,hair,era,why,used instead,how many,last seen` (on save; `what` is
`person`, `look`, `creature` (kind = its race), `room` or `outdoors`);
`adjusted.csv` (since 5 December 2026, only with the setting "Adjust new people to their picture" on; `PortraitAdjustMath`),
added to at every save and every 60 lines, never rewritten: two `# ` lines saying what it is, then the columns
`date,pawn,name,kind,sex,age,field,from,to,picture,result`, one line for each look the game changed or held back when a
new person of a kind that looks human first came onto a map: `date` the real date and time (`yyyy-MM-dd HH:mm`), `pawn`
their number in the save, `name` their full name, `kind` as `PortraitLook.Kind` (`baseliner_male`, `human/hussar_female`),
`sex`, `age` their age band, `field` one of `haircolour`, `hair`, `beard`, `build`, `skin`; `from` and `to` what the game
gave them and what the picture asked for (a gene, a hairstyle, a beard or a body type by its def name; where none was
chosen, the picture's word or its colour as `#rrggbb`); `picture` the record's name; `result` `changed`, `held by the
balance` (the game's own spread of that look would tilt), `not allowed by the genes`, `not one the game gives them` (their
style, faith, age or clothes) or `put back` (undone in About this picture, `from` and `to` the other way round). The
Studio may read it to check those records' hair, hair colour, beard, build and skin against what the game did;
`looks-census.csv` (since 5 December 2026, when the player runs Rimfolk's settings, Portraits, "Count the looks";
`LooksCensusMath`) `kind,race,sex,what,value,count,of`: a run line first (`kind` `*`, `what` `run`, `value` the date,
the game's version, the people a kind and whether it was stopped early, `count` the people made, `of` those tried);
then each kind in turn (`kind` a xenotype's def name, `Baseliner` without Biotech, or a humanlike race's def name;
`race` its race) and sex (`male`, `female`): a `pawns` line (`count` = `of` = how many were made), then one line for
each value of each `what`, the commonest first, `count` how many had it, `of` how many were made: `hair`, `beard`,
`head`, `body`, `faceTattoo`, `bodyTattoo` (def names, `none` for none), `hairGene`, `skinGene`, `skinOverride`,
`eyeGene` (the active gene that set it, or `none`), `hairColour`, `skinColour` (the record's colour words); a kind that
could not always be made ends with a `failed` line (`sex` empty, `count` the failures). 200 grown-ups a kind, men and
women in turn, made in memory and discarded;
`looks-sheets\hair-NN.png`, `beard-NN.png`, `head-NN.png`, `tattoo-NN.png` (`NN` from `01`; 1280 by 1092 pixels, 8 by 6
cells of 160 by 182, each a 144-pixel picture of the def's own texture, south-facing, on a plain head or body, pale masks
tinted, a crossed frame where the texture is missing, the def name in small letters under it and the record's word or
measure); since 6 December 2026 also `looks-sheets\body-NN.png` (one a kind of person, in the census's order of kinds;
1280 pixels wide, 480 a sex: each sex's four people two to a row in cells of 640 by 240, the kind's men above its
women; a cell holds the person's face as the portraits frame it, 196 pixels square, then four figures in boxes of 98
by 196 drawn by the game as on the map, full length, without headgear: clothed facing south, clothed facing east,
bare facing south, bare facing east, all four at one scale, at most a person's textures' own pixels (about 85 a map
cell) and smaller where a tall race needs it, standing on the boxes' foot; under them three lines: the kind and its
label, the sex with the skin word and colour and the build and body type, the head and the hair with its colour. The
four of a kind and sex are chosen as they come so their skin words and builds differ where the kind has several) and
`looks-sheets\creature-NN.png` (every non-humanlike race of the loaded game, in the mods' load order then by def
name, 30 a sheet: 1280 by 996, 5 by 6 cells of 256 by 166; a cell holds the creature drawn by the game as on the map,
facing south and east in boxes of 118, both at one scale that fills the boxes, and three lines: its def name (two
lines where it is long), its label, its ages and sex. One cell for the life stages the game draws alike, so a baby
drawn as a small adult is not drawn again, and male and female in cells of their own where the game draws them
differently; each made at an age in its stage). A crossed frame wherever something could not be made or drawn.
`looks-sheets\index.csv` `sheet,cell,what,defName,mod,label,word,measured,texture,sex,stage,skin,skinColour,build,bodyType,head,hair,hairColour,scale`
(the first nine as before, in their order; `cell` from 1, by rows; `what` `hair`, `beard`, `head`, `tattoo`, `body` or
`creature`; `word` as the game reads it, a tattoo's place, a head's empty; `measured` the hair's length by its texture's
shape, `texture` `found`, `missing`, `none`, or `error` where the picture could not be drawn and its cell is empty;
for a `body` line, one a person: `defName` the kind (as in `looks-census.csv`), `texture` `drawn`, `empty` or `error`,
`sex` `male`, `female` (or `none` for a kind without sexes), `skin` the record's skin word and `skinColour` its
`#rrggbb`, `build` the record's build word and `bodyType` the body type def, `head` the head type def, `hair` the hair
def and `hairColour` its record word, `scale` the pixels a map cell the figures were drawn at; for a `creature` line,
one a life stage the cell stands for (several lines may share a cell): `defName` the race's def name (as
`creatures.csv`'s `creature`), `stage` `baby`, `juvenile` or `adult`, `sex` `male`, `female` or `any`, `scale` as
for a body, `texture` `drawn`, `empty`, `error`, or `nokind` on a line with an empty `sheet` and `cell` 0 for a race
the game has no kind to make it from; the other columns empty where they don't apply); the old sheets are removed
before a new census writes its own;
corrections
lines `set in the game` and records.xml fields (the About window); the kept-for-training copies in `training\` with
`training.csv` `file,batch,record,date`. The game's picks per pawn live in the save (`ColonyCouncil.PortraitKeeper`:
`id, picture, character, kind, words, stage, pinned, byHand, reserved, since, distance, library, seen`; for animals and
creatures only the pictures chosen by hand, `creaturePicks` id to picture: the others get theirs by their id each time).

**Settings** next to the scripts: `check-settings.json` `{ "server": "<ComfyUI url>" }`; `copy-settings.json` (the kit
folder). Workflows exported in ComfyUI's API format: `rimfolk-workflow-api.json` (prompt box `%PROMPT%`, negative
`%NEGATIVE%`), `rimfolk-backgrounds-workflow-api.json`, `rimfolk-check-workflow-api.json` (`%QUESTION%`),
`rimfolk-depth-workflow-api.json`, `rimfolk-variant-workflow-api.json` (`%INSTRUCTION%`).

## 5. ComfyUI, as the scripts use it

`GET /system_stats` (alive), `POST /upload/image` (multipart; the check and the variants upload into
`input\rimfolk-check` and `input\rimfolk-variant` under names of their own), `POST /prompt` (`{prompt, client_id}`),
`GET /queue` (running and pending), `GET /history/<id>` (outputs: images, or the text of a Preview as Text box),
`POST /queue {delete: [ids]}` (only their own jobs, on Ctrl+C or an error). Every job of a run is queued at once, so a
batch queued meanwhile waits behind them; jobs ahead are waited for however long; 15 minutes running on one job is the
limit. The cut-out: a Save Image box fed by the background remover (or titled "cut"). A program can follow progress
over ComfyUI's websocket (`/ws?clientId=`).

## 6. What the program should do (the player's wishes, made concrete)

- **Folders:** the player names their locations once (kit folder on the PC, the same through Proton Drive on the
  laptop, ComfyUI's output, RimWorld's saves and Player.log); it finds the rest and watches them (a scan on start and on
  change, by names, sizes and dates, never reading on-demand files whole).
- **Overview:** the steps as a visual pipeline with counts and a state per step (to do, running, done, needs you): new
  pictures in the output not yet copied, pictures not checked, held back, left out, records out of date, variants
  wanted, depth maps missing.
- **Tables like a database:** lists and rows (with how many pictures each row has, by style and run), pictures (file,
  row, description, corrections, check state, in the records or not and why), records, corrections, checked answers,
  deleted, variants wanted, missing; filters, search, the picture beside its row.
- **Problems, said plainly:** a picture whose row is missing (and the list it came from), a list deleted that pictures
  still need, rows never painted, pictures twice, a picture in the records but not on disk, records older than the
  corrections, a correction that leaves out many pictures, a location out of sync, ComfyUI not reachable, a workflow not
  exported.
- **Tasks:** each step from a button, queued and shown with live progress (ComfyUI's queue and the step's own log), one
  after another without the player starting scripts; a history of what ran.
- **Sync and copy:** what is where, what to copy where, done on a click and shown first.
- **Review and corrections:** the review page's choices (Keep, Leave out, Keep as the model saw it, and for many at
  once), and editing a picture's description with the same rules as the game's About window.
- **Clean-up and storage:** sizes per folder and kind; suggestions to free space (ComfyUI's output already copied,
  `Rimfolk-extras`, old example zips; the pictures kept as the model saw them first when pictures must go), to the bin.
- **Later:** "which picture would this pawn get" for a save's pawns, with the game's own matcher.

## 7. What can be reused

- **The game's own rules, in C#, without the game:** `Source/ColonyCouncil/UI/Faces/` `PortraitLibraryMath.cs` (records,
  the matcher, hard rules, distances), `PortraitFolderMath.cs` (records.xml, missing.csv, file keys), `PortraitCorrectMath.cs`
  (corrections), `PortraitDeleteMath.cs` (deleted.csv, names), `PortraitVariantsMath.cs` (variants-wanted.csv), `PortraitPeopleMath.cs` (people.csv),
  `PortraitAdjustMath.cs` (adjusted.csv, the kinds let in, the balance count),
  `PortraitTrainingMath.cs`, `PortraitPictureMath.cs` (scaling, the head measured), `PortraitLookMath.cs` (looks and roles),
  `PortraitLifeMath.cs`, `PortraitViewMath.cs`, `PortraitComposeMath.cs`, `BackdropMath.cs`, `FaceMath.cs`, `FacePoseMath.cs`,
  `PortraitEffectsMath.cs`. They build without RimWorld (see how `Tools/Tests/Tests.csproj` links them); `Tools/Tests`
  exercises them. Using them, the program judges pictures exactly as the game does.
- **The scripts** (`Tools/PortraitArt/*.ps1`): run as tasks at first, ported step by step. The check's readers of the
  model's answers live in Check-Pictures.ps1 ("The comparison" and the readers above it); its tests in this session's
  harnesses were stand-in ComfyUI servers (a small Python HTTP server returning canned answers).
- **The catalogue** `docs/portrait-art/catalogue/` (kinds, looks, marks, roles of the player's mods) and the planner
  `Tools/PortraitArt/plan_batches.py` (taken over by the Studio on 24 November 2026; the catalogue stays here).
- **The analysis of the player's check answers**: `docs/portrait-art/CHECK-ANSWERS-2026-11-23.md` (the check's known
  misreadings, waiting for the player's go to fix in the kit).

## 8. A suggested start (the new project decides with the player)

- A Windows program the player starts with a double-click: .NET 8, a local web interface (ASP.NET Core on localhost,
  opened in the browser or a WebView2 window), published as one self-contained `.exe`; SQLite as its index of files and
  rows; the pure C# above linked from this repository (a git submodule or a copy kept in step by a script); a task runner
  for the steps; a ComfyUI client. Testable without Windows for everything but the Windows-only parts.
- Phases: (1) set up the folders, scan, the overview, the tables and the problems, read only; (2) the steps as tasks with
  progress, the scripts wrapped; (3) sync, copy and clean-up; (4) the steps and the review page native, corrections
  editing, the pawn matcher.
- The kit's scripts keep working throughout; the program never needs to be running for the game.

## 9. How to work with the player

- Plain, neutral text in the interface and messages: say what happens, who does it and why, in ordinary words; no
  poetic turns (see this repository's CLAUDE.md, "Plain, neutral text").
- New wishes go on a to-do list first with the player's own words, and are built when the player says so; the player's
  own explicit requests can go ahead.
- The player's corrections always win over anything automatic.
- Name tools or mods that would help, with links, when they would.
- Keep a step-by-step guide for the program up to date with every change, as `GUIDE.md` is for the kit.
- No model names in commits or code; keep the user's personal details out of anything sent to outside services.

## 10. The prompt for the new project

```
I want to build "Rimfolk Portrait Studio": one Windows program with a visual interface that runs, watches and checks
my whole portrait workflow for my RimWorld mod Rimfolk, so I no longer run and update separate scripts by hand.

Please add the repository silvanalig95-cmd/rimworld-helper to this session (read only, for reference) and read
docs/portrait-art/STUDIO-HANDOVER.md first: it describes what I want in my own words, my set-up (two Windows computers,
the kit folder synced by Proton Drive, ComfyUI on the PC), every step and script, every file format, ComfyUI's API as
the scripts use it, and the C# code from the mod that can be reused so the program judges pictures exactly as the game
does. docs/portrait-art/GUIDE.md is the workflow step by step as it is today; the scripts were in Tools/PortraitArt (in the Studio since 24 November 2026).

What I want, in short: I name my folders once and the program scans them all the time; a visual overview of all the
steps with buttons; table views like a database of every file (lists and rows, pictures, records, corrections, checked
answers, deleted pictures, wanted variants, missing pictures) and whether they are in sync; plain warnings when things
are missing, deleted or out of date, and what to copy where; tasks I start with a button and whose progress I can
follow (ComfyUI's queue too); syncing between my locations; clean-up and a view of my storage; the review of held-back
and left-out pictures built in.

Please: first propose the architecture and a phased plan with the decisions I need to make (the handover suggests
.NET 8 with a local web interface, one .exe, SQLite and the mod's pure C# linked in) and wait for my go. Then build
phase by phase with tests, keeping my existing scripts working the whole time, and keep a step-by-step guide for the
program up to date with every change. Write all text in the program plainly and neutrally. When you need my folder
paths or a decision, ask.
```
