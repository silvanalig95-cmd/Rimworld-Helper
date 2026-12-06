# The portrait catalogue

The player, 22 November 2026: "create a catalog or a library of how all the possible combinations ... starting out with
the likeliest ones, and then over time growing, and including even more, also, I guess, rarer combinations ... keep
track of what we added ... all the races and how old they are, how old they look, gender". And: "I'm going to be
running the same scripts over and over again ... script everything in a way that doesn't even create name duplicates".

This folder is the list of everything a person in your game can look like, and the record of which pictures exist. It
is built from your own mod list (`docs/player-mods`, the mods you have enabled) and your save, League of Toba (day 138,
405 people: 346 alive, 59 dead). A script reads it and writes the next batch lists for ComfyUI, so you never write a
prompt by hand and no two pictures ever get the same name.

**Since 24 November 2026 the lists, the styles and the planners are kept in Rimfolk Studio** (taken over at commit
e10103f; `docs/portrait-art/STUDIO-HANDOVER.md`, section 0). This folder, the catalogue, stays here with its tools
(`Tools/PortraitArt/catalogue_check.py`, `catalogue_words.py`, `save_census.py`, `creature_census.py`,
`faction_census.py`, `looks_census.py`, `looks_to_defs.py`); the Studio plans from a copy of it. A new column is fine; a renamed or removed one needs a line to
the Studio first, and every change to the catalogue gives the player a line for the Studio's chat naming the commit and
what changed. What the sections below say about the lists and the planners is how they were made here until then.

## What is in it

| File | What it holds |
|---|---|
| `kinds.csv` | Every kind of person your game can have: the 79 xenotypes of your enabled mods and the 3 humanlike races besides the human (Anomaly's creepjoiners, Conjoined Twins' conjoined pair, A RimWorld of Magic's spirit). For each: how common it is (how many your save holds, and a weight from 0 to 1 that also counts the factions that bring it), its wave (1 to 5), the sexes it comes in, its ages, how it ages (ageless or not), the skins and hair colours it can have, a look in plain words for the prompt, and for kinds whose genes change the head or body (a heavy brow, a gorilla's size, a gaunt skull, an animal head) that shape in plain words (`shape`, used by the characters lists). `humanLooking` (yes or no, 24 November 2026): a kind that looks like ordinary humans (6 of them: baseliners, dirtmoles, highmates, hussars, random custom xenotypes and the conjoined pair; the player moved the genies, neanderthals, sanguophages, wasters, helixans, androids, uhlans, bruxas and creepjoiners to the fantasy side: "they still have usually look very distinct, and I'm more flexible there"); every other is a fantasy race, whose pictures may show pointed ears whatever the person has (the player: "for all the fantasy races, it's totally fine ... But for humans ... they should not have pointy ears ... unless the pawn ... has its xenotype on pointy ears"). The game holds the same list (`PortraitLibraryMath.HumanLookingKinds`; Tools/Tests `PortraitEarsTests` checks they agree). `body` (the last column, 5 December 2026): the whole body below the head in plain words (what covers the neck, shoulders, chest and arms, the hands, the build and stance, a tail or wings), filled for every kind whose face is far from human (`farFromHuman` yes) and for the others whose body differs visibly, empty otherwise; phrases only, without the kind's name in front, and never a human body under an animal head; `look` never contradicts it. All 82 are checked against the player's own copy of their mods' files (5 December 2026): their looks, skin and hair colours (the hex values the genes set) come from their real genes, seen in the save or in the mod's own files (the creepjoiner and conjoined races, the random custom kind and the androids have none that change the face), so none is marked `guessed` now. The Paws of Interest heads are described from the mod's pictures, and the genes Vanilla Races Expanded patches into the base game's genie, hussar, pigskin, starjack and highmate are kept on the mod's word (its patches are not in that copy), each with a note. |
| `looks.csv` | Everything else a waist-up picture can show, 146 looks: faces and bearing from traits (a drinker, a pyromaniac, a psychopath, a beauty, a brawler ...), A RimWorld of Magic's classes (a fire mage with a flame in hand, an ice mage, a necromancer ...), psycasters, implants and conditions (a bionic arm, a clouded eye, a blindfold ...), genes that show (antennae, a third eye, mandibles ...), and 23 special looks that only their own pictures fit (conjoined twins, wings, extra limbs, ghouls, the undead, warcaskets). Each says what the game finds it by (traits, genes, conditions or a body) and how common it is in your save. |
| `marks.csv` | The marks of the body the game reads by itself: a lost eye, an eye patch, a bionic eye, a missing ear, a scar or a burn on the head. Two more are proposed (a missing arm, a face tattoo) and wait for the game to read them. |
| `roles.csv` | The 18 roles a person can have (scholar, doctor, soldier, warrior, hunter, scout, builder, miner, crafter, smith, farmer, herder, cook, artist, trader, leader, priest, labourer), how common each is in your save, and what shows it in each of the four ages of dress (a medieval scholar's book, an industrial one's lab coat, a spacer one's data slate). The game reads a person's role from their adult backstory, else their best skill with a passion; children have none. |
| `creatures.csv` | Every animal, insect, mechanoid, entity and other creature of your enabled mods, with a look for the prompt (below, "The creature catalogue and lists"). |
| `factions.csv` | Every humanlike faction of your enabled mods, Rimfolk's peoples among them (3 December 2026): what its people wear and carry, its colours, how hostile and how common it is, and a prompt's wording for how its people look (below, "The faction catalogue"). |
| `hairs.csv`, `beards.csv`, `tattoos.csv`, `heads.csv`, `bodies.csv` | The looks catalogue (5 December 2026, below): every hairstyle (294), beard (52), tattoo (37), head type (185) and body type (7) of your enabled mods, with its mod, style gender, tags, the gene it needs, the record's word for it and how it looks in plain words (the hairstyles, beards, tattoos and heads worded from their own pictures on the census's contact sheets). |
| `hairColours.csv`, `skinColours.csv`, `eyeColours.csv` | The colours the genes give (and the game's dyes and Vanilla Hair Expanded's colours for hair, Facial Animation's eye colours): 57 hair, 102 skin and 21 eye colours, each with its record word. |
| `lookGenes.csv`, `faceParts.csv` | Every gene that changes how a person looks (495), with what it forces and forbids; Facial Animation's eye shapes, brows, lids, mouth and face marks (36). |
| `kindLooks.csv` | For each kind and sex, which hair, beard, tattoos, head, body and colours a grown-up may have by the game's rules (1395 rows), and after the looks census what the game gave. |
| `COVERAGE.md` | No longer here: the planner's report of what the library and the lists hold against the catalogue is written in Rimfolk Studio. |

## How a picture finds its person

- **Kind, sex and age first.** A picture only ever goes to its own kind (a dark elf picture never to a human), its own
  sex, and someone who looks that age. How old someone looks follows their kind: an elf of 300 can still look 25.
- **Plain pictures are the defaults.** A picture with no role and no look fits anyone of its kind, sex and age.
- **A role or a look goes only to people who have it.** A picture of a fire mage holding a flame goes only to fire
  mages; a soldier's picture only to soldiers. So nobody casts a spell they can't, or holds a rifle they never use.
- **Special looks go both ways.** A conjoined pair, someone with wings or with a crab claw for an arm only gets a picture
  made for that look, and those pictures go to no one else. With none yet, the game shows its own drawing and notes it
  in `missing.csv`.

## Character, and only what they have

Every picture gets a face of its own (two or three face words), an expression and a bearing, and these vary widely:
eccentric, funny, intense, shy, proud, weathered, wild-haired. The rarer kinds and the later rounds get the widest range.
But a picture never shows a prop, a power or gear that its role and looks don't stand for: a plain picture holds nothing
a skill would need, a fire is only in a fire mage's hand, a rifle only in a soldier's. Anything a prompt adds that the
game should check is written into the row's `looks` or `role`.

## The loop

1. **Make the next list.** Run `Run-PortraitBatch.ps1`, choose the list (start with `people-01`) and the style
   `style`. Each row makes two pictures.
2. **Keep the good ones.** In ComfyUI's `output\Rimfolk\<list>` folder, throw out the misses (wrong age, wrong kind,
   broken hands, something held or shown that the row doesn't stand for), then double-click `Copy-ToLibrary.cmd`: it
   copies the rest into `library\<list>\` (for example `library\people-01\`) with the names ComfyUI gave them.
3. **Update the library.** `Copy-ToLibrary` writes the records itself (by hand: `Update-PortraitLibrary.ps1`), then
   "Reload the library" in Rimfolk's settings.
4. **Play.** Rimfolk writes `library\missing.csv` with what it needed and had no picture for.
5. **Send** your save, `library\missing.csv` and `library\records.xml` when you send a save anyway.
6. **The next lists**: the census here reads the save into the catalogue; Rimfolk Studio plans the next lists from its
   copy (what `missing.csv` asked for first) and shows what is still missing.

To try again for a row whose pictures you all threw out, run the same list again and answer yes to "make only the rows
that have none yet". Lists are never rewritten: new rows always go into new lists, so the pictures already in
`library\<list>\` keep their rows.

## The order of the lists

- `needs-people-NN`: what the game asked for in `missing.csv`. Run these first.
- `characters-NN`: the characters lists (below), every kind with a face and a mood of its own. Run them beside the
  `people` lists, in any order.
- `people-NN`: everything else, mixed (the player, 22 November 2026: not "first white boy, white man, white old man
  ... Not that for the first few hours I only have like white humans"). The kinds take turns, each as often as the
  square root of its count in your world, so baseliners come up most (about a third of the first hundred pictures),
  dark elves next, and every kind the waves plan shows up within the first dozen. Inside a kind its sexes and age bands
  take turns, plain pictures before roles and looks. The waves still decide which kinds get planned: wave 1 is
  baseliners and dark elves; wave 2 hussars, neanderthals, impids, pigskins, wasters and saurids; wave 3 genies,
  starjacks, yttakin, sanguophages and the high and wood elves; wave 4 the kinds your save holds a few times (lesser
  fairies, avaloi, stoneborn, the apes, drakonori and others); wave 5 the rest, seen once or not yet.

The first lists (22 November 2026, mixed the same day): `people-01` to `04`, 728 rows (382 plain, 66 roles, 280 looks),
about 1,450 pictures with two each.

## The characters lists

The player, 22 November 2026: "i have to say many of the characters looks rather generic, please create me a new list of
characters to import with all kinds of variety that could appear in the game", and on the faces: "I just don't want this
traditional AI face ... everyone should have something individual about them. It doesn't have to be many things ...
Especially on women, this is much more noticeable", "Someone could have one, someone could have three ... no basic faces
... never a caricature ... especially for other races ... they don't have to be essentially a human in shape".

`characters-01` to `03` (599 rows, about 1,200 pictures) are a second set beside the `people` lists, made with
`plan_batches.py --phases characters`. They hold every kind `kinds.csv` plans, all five waves: 156 baseliners and 73
dark elves, 10 of each wave 2 kind, 6 of each wave 3 kind, 4 of each wave 4 kind, 3 of each wave 5 kind (2 for the
rarest), in every sex the kind comes in and its common ages; babies, toddlers and children for baseliners and dark
elves, children and teens for wave 2, teens for wave 3. Each row is a distinct person:
- **The face**: its shape and an ordinary, real skin, and one to three features of its own (a hawk nose, a lantern jaw,
  a gap between the teeth, heavy brows, laugh lines, freckles across the nose ...), now and then a little stronger than
  life (an especially big chin, huge ears), now and then a little uneven; the same pools for women and men, so a woman
  gets a big nose or a heavy jaw as often as a man. No two rows have the same face, and no row has a beauty word
  (beautiful, pretty, flawless, smooth, delicate ...): kinds whose look sheet has them are said without them here.
- **Hair, beard and build with shape**: a mohawk, an undercut, cornrows, a wild mane, a single long braid, a topknot;
  a braided beard, mutton chops, a handlebar moustache; wiry, barrel-chested, big-bellied, lanky. Each phrase says what
  the record's word says (a mohawk is short hair, dreadlocks long, a topknot a bun).
- **Clothes with character**, in the row's age of dress and wealth: a patched coat with mismatched buttons, a scarf
  wound high, a fur-lined cloak, a quilted flight jacket covered in patches, and now and then a trinket (a ring in one
  ear, a string of beads).
- **A mood and a pose to match**: sly, gleeful, sullen, haughty, shy, intense, weary, odd, gruff, friendly, proud,
  anxious, stoic, droll or wary, the rarer kinds more often odd or intense; and a short line that sums them up ("In
  short, a sly, wiry, hawk-nosed old man").
- **Other kinds in their own shape**: the kind's look sheet and its `shape` (a neanderthal's big head and low
  forehead, a gorilla's massive body and long arms, an animal head on a slim body), and features that fit it (a muzzle,
  a coat of fur, scales or bark instead of a human nose and skin).

Most rows are plain in the game's sense (named `..._char_...`): no role, no look and no mark but what the row records,
so anyone of the kind, sex and age can get them, and they hold nothing a skill or a power would need. Baseliners, dark
elves and the wave 2 kinds also have rows with a role or a look (76), written the same way and recorded in their
`role` or `looks` column so the game gives them only to those who have it. A few plain rows carry a mark (an eye patch,
a scar), recorded in `marks`. The rows' `kind`, `race` and `features` columns are their kind's, so the picture check
expects the horns, tails and wings their kind has. The lists are mixed the same way as the `people` lists (`mix`): the
rarer kinds come up early, so the third list is mostly baseliners and dark elves. A row may move to another list when lists are mixed again: the library finds a
picture's row in any list, so pictures already made keep their records.

`characters-04` to `07` are the second round (the player, 23 November 2026: "there should again be a lot of variety,
but it should also cover more of the general combinations"): a few pictures for each common kind, sex, age band and
skin tone, counted with the rows already there, most of them broad (fewer, milder features).

`characters-08` to `16` are the third round (1,632 rows, one picture each; the player, 23 November 2026: "Rather have
overall more variety with different kinds of characters", and "Please also really review my game and also mod list for
all the xenotypes that are available, not just from the saves I gave you ... I want variety from all of them available
if I now start a new save"). Every kind of the player's enabled mods (the 78 xenotypes that show, all but alpha genes'
random one, and the creepjoiner, conjoined-twin and spirit races; `docs/player-mods`, active rows) is topped up by the
same rule, whatever its count in the save: to one picture for each sex, grown band from young to old and up to three of
its skins (at least 12, at most 20, `round3_floor`), and at least 4 new ones however many it has (`ROUND3_*` in
`plan_batches.py`). Baseliners as many as all the other kinds together, so each list is about half baseliners with 66 to
76 kinds. Each row goes to the sex and age band where its kind has the fewest pictures against how common the band is,
then to the skin with the fewest there; clothes lean to tribal and medieval dress without leaving the others out, about
half are broad, and a few of the common kinds' rows have a role. All nine lists mix every kind evenly, so painting only
some of them still gives every kind its share. Not in them: the Forgotten Realms and Profaned xenotypes, whose mods are
subscribed but not enabled.

`characters-17` to `20` are the fourth round (800 rows, one picture each; `--phases characters4`; the player, 24 November
2026: "another batch of colonists ... covering all the likeliest scenarios, you know, baseliners mostly, and just images
that are not super specific ... in the sense that they limit to how many pawns can use them ... while still having some
special cases ... But they should still have some characteristic and things that make them individual"). The likeliest
colonists: 60% baseliners, the rest the 23 kinds a colony is likeliest to have (weight 0.25 or more), by their weight
squared (`round4_wants`). Each row goes to the sex and age band where its kind has the fewest pictures against how common
the band truly is (so nearly all young, adult and middle-aged), then to the skin with the fewest there. About 86% are
broad in the game's sense: no role, look or mark, so anyone of the kind, sex, age and skin can get them, and each face
still has one to three details of its own (a crooked nose, freckles, jug ears, a heavy brow) written in the row, which
the game never holds a person to; most of them the milder kind. The rest are special cases: a role (7%), one of the
commonest ordinary looks (3%) or a mark such as a scar or a lost eye (4%), recorded so the game gives them only to
people who have them. Clothes lean to tribal and medieval dress (`ROUND4_*` in `plan_batches.py`).

## The creature catalogue and lists

`creatures.csv` (the player, 23 November 2026: "also please create lists for animals and creatures and implement image
display for them too", and "also include insects of course"): every animal, insect, mechanoid, entity, dryad, drone,
hybrid and Pokemon the player's enabled mods add (`docs/player-mods/races.tsv`, the active rows that aren't humanlike,
1,736), one row each: `creature` (the race's def name), `label`, `mod`, `group`, `size`, `saveCount` (how many the save
holds), `wave`, and by hand `stages` (`baby;adult`, or `adult` for those never seen young), `sexes` (`any`, or
`male;female` with `maleLook` and `femaleLook` where the sexes look different), `look` (what the picture shows, the
prompt's words) and `notes`. `creature_census.py [--save <save.rws>]` keeps it: new creatures added, gone ones left
out, the counts and waves written again, the hand columns kept.

Waves: 1 the creatures in the save (62), 2 the base game's and the DLCs' and the insects of Vanilla Factions Expanded -
Insectoids 2 (156), 3 the other animal and creature mods (360), 4 genetic hybrids, magic summons and other mods'
mechanoids and drones (270), 5 PokeWorld's Pokemon (888). Waves 1 and 2 have their looks (218 creatures), and since
28 November 2026 (the player chose to have them written) waves 3 and 4 too: 354 of the 360 in wave 3 and 263 of the 270
in wave 4, 835 creatures in all. Each was written from the creature's own def and texture where the mod's source is
public, else from its Workshop page (the Rimsenal packs' own guides, Dinosauria's picture of its dinosaurs) or the real
animal (Megafauna), and the row's `notes` say so when it isn't the mod's own files. The 13 left without one say why in
`notes`: ReGrowth's hemolope, neutrolope, rimclaw, owlbeast, toxbeaver and toxirrel and the Rimsenal spacers' seven
mechanoids, whose files aren't public. Seven of waves 3 and 4 look different by sex (lion, toxlion, wastedeer, crane,
pheasant, spined gow, ancient deer) and have `male;female` with both looks. Wave 5 has none (the player, 27 November
2026: "it doesn't really make sense to generate images for Pokemon"). A creature without a look is not planned.

`plan_creatures.py` writes `creatures-NN` (one picture a row, the whole creature, square, cut out; painted in
`style-rimworld-creatures`): three adults of each creature of wave 1, two of wave 2, one later; that many of each sex
where they look different; a baby for each animal and hybrid of waves 1 and 2; each a little different (its condition
and stance, by its name). Rows already listed are counted, so running again adds only what is missing; the save's
creatures come first, and every list holds many kinds. Groups left out (`--without`, by default `pokemon`: the player,
24 November 2026, "Please take the Pokémon out of the creature lists") get no rows, and rows of theirs already listed are
taken out, every other row kept as it was; the catalogue keeps them. `creatures-01` to `04`: 594 rows for 208 kinds.
`--variety N` (24 November 2026) adds a variety round: N more adults of each creature planned (half of each sex, rounded
up, where they look different) and a baby more, each in a pose (`VARIETY_STANCE`, `VARIETY_BABY`) and a condition its
pictures don't have yet, named on from the last. `creatures-05` to `08`: the round with `--variety 2`, 542 rows.

## The faction catalogue

`factions.csv` (the player, 3 December 2026: "what I think would also be cool would perhaps some image generation
rounds that have images that are a bit more faction specific, better representing of different factions that appear in
the game. Here we can also draw on Rimfolk's custom faction library as well and include that"; they chose the list
first, "Only the list for now (A)"): every humanlike faction of the player's enabled mods (`docs/player-mods/factions.tsv`,
the active rows), Rimfolk's own peoples among them, one row each. 91 in all: the game and its DLCs 24, other mods 40,
Rimfolk 27 (its 23 peoples and the 4 hand-over peoples a colony can become). Left out (34, `LEFT_OUT` in the census with
the reason): the player's own factions (25, one for each kind of start, the Maal Gravcamp convoys and the elves' player
factions among them) and the factions that aren't people (the insects 2, the mechanoids, Anomaly's entities, and 5
of monsters, summoned beings and Pokemon). Nothing reads it yet: a faction word in the records and the lists, and
pictures of raiders, wait for the player.

The columns:
- `faction`: the FactionDef's name; `label` and `mod` as `factions.tsv` has them.
- `family`: factions whose people dress alike share a word (`tribe`, `outlander`, `pirate`, `ancients`, `wanderers`,
  `darkelves`, `highelves`, `woodelves`, `kingdom`, `clan`, `republic`, `settlers`, `rimsenalspacer`, `traders guild`;
  49 rows), so one set of pictures can serve them all; empty where a faction looks like no other.
- `age`: its own age of dress, `tribal`, `medieval`, `industrial` or `spacer` (its tech level, as
  `catalogue_words.ERA_BY_TECH` reads it). `ages`: for a people whose age can change in play (Rimfolk's peoples, and the
  dark elves through Rimfolk's foreign profile), every age it can reach, as the game works it out
  (`PeopleAgesMath.Reachable`), `;` between; empty for the rest.
- `hostile`: `permanent enemy`, `usually hostile` (a natural enemy at the start) or `friendly at start`.
- `kinds`: its humanlike pawn kinds (`pawnkinds.tsv`), the commonest first by its pawn groups, a fighting group counting
  twice (raids are how most of a faction's people are seen); animals and mechanoids in its groups are named in `notes`.
- `wear`: what its people most often wear where a waist-up picture shows it (the body and the head), up to five, the
  outer layer first; `carry`: their commonest weapons, up to three. Both from the kinds' apparel and weapon tags and
  their required pieces, matched to `apparel.tsv` and `weapons.tsv` by how often the game picks each; the pieces of one
  sort are taken together (every rifle a rifle) unless one piece is half of them or more; children's kinds and clothes
  are left out.
- `colours`: its colours as the game gives them, `#rrggbb=word` (a plain colour word), `;` between.
- `prompt`: how one of its people looks, in plain words for a prompt: who they are, what they wear and what they carry.
  The census writes a first wording; the misleading ones are written by hand (the Empire, the Horax cult, beggars,
  pilgrims, refugees, the junkers in their warcaskets, wild people, the ape republic, the dark coven), and Rimfolk's 23
  peoples from each people's "How alike they look" in `Defs/PeopleDefs` (their signature pieces are dyed in the
  people's colour in play, so `wear`, from the tags, doesn't show them).
- `howCommon`: `in every world`; `in a new world by default` (with `more can arise in play` for Rimfolk's peoples);
  `only when chosen at world creation`; `never at world creation: made in play` (the hand-over peoples); `in every world,
  hidden: met only through events` or `only through events` (hidden factions, no towns on the map).
- `notes`: the xenotype most of its people have and its share, the kinds in its groups that aren't people, Rimfolk's
  lending and the arms and kit of its peoples' other ages, and anything else a picture should know.

`faction_census.py [--collection <the collected mod defs>]` keeps it (run with `python3 -I`; the collection is other
modders' data): the enabled factions written again from `docs/player-mods` and Rimfolk's Defs, new ones added, gone ones
left out and named. The tables have no pawn groups, so the game's and the other mods' factions' kinds, colours, enmity,
numbers and their kinds' required pieces and xenotypes come from the player's collected defs (`Tools/Collect-ModDefs.ps1`,
as `Tools/mod_pool.py` reads them): run it with the collection whenever `docs/player-mods` is built again from a new
one; without it those columns are kept as they are. `family`, `prompt` and `notes` are written only where empty and then
kept, so they can be changed by hand. Rimfolk's medieval hand-over people takes the pawn groups of the dark elves while
their mod is on (`HandOverPeoples.Lend`), so its row shows dark elves; that looks unintended and is said in its notes.

## The looks catalogue

The player, 5 December 2026 (docs/HANDOFF.md, "the looks catalogue"): "And looks catalog, yes, please. Go ahead." Eleven
tables of everything the game can draw on a person, built from the player's own copy of their mods' defs (the enabled
mods only, the game and its DLCs among them; `ParentName` inheritance and load order resolved as `Tools/mod_pool.py`
does, the last def of a name winning), and what each kind of `kinds.csv` may have of it. Every def name is checked
against the active rows of `docs/player-mods` (`catalogue_check.py`).

| File | Rows | Columns |
|---|---|---|
| `hairs.csv` | 294 | `defName`, `mod`, `label`, `word`, `wordFrom`, `measured`, `looks`, `wordedFrom`, `styleGender`, `styleTags`, `category`, `requiredGene`, `requiredMutant`, `texPath`, `sheet`, `seen`, `seenKinds`, `notes` |
| `beards.csv` | 52 | `defName`, `mod`, `label`, `word`, `wordFrom`, `looks`, `wordedFrom`, `styleGender`, `styleTags`, `category`, `requiredGene`, `noGraphic`, `texPath`, `sheet`, `seen`, `seenKinds`, `notes` |
| `tattoos.csv` | 37 | `defName`, `mod`, `label`, `place` (face or body), `looks`, `wordedFrom`, `styleTags`, `category`, `requiredGene`, `noGraphic`, `texPath`, `sheet`, `seen`, `seenKinds`, `notes` |
| `heads.csv` | 185 | `defName`, `mod`, `word`, `looks`, `wordedFrom`, `gender`, `randomChosen` (yes: the game may give it to anyone of that sex), `weight`, `narrow`, `requiredGenes`, `forcedBy` (the genes that give it), `graphicPath`, `sheet`, `seen`, `seenKinds`, `notes`. The game's own head types only; Facial Animation's 8 are its own kind of def and drawn over them. |
| `bodies.csv` | 7 | `defName`, `mod`, `word`, `looks`, `wordedFrom`, `forcedBy`, `texPath`, `seen`, `seenKinds`, `notes` |
| `hairColours.csv` | 57 | `defName`, `mod`, `label`, `source` (`gene` 40, `dye` 8, `preset` 9: Vanilla Hair Expanded's), `colour` (#rrggbb), `word`, `weight` (a hair colour gene's chance), `darkSkinFactor`, `kinds`, `seen`, `seenKinds`, `notes` |
| `skinColours.csv` | 102 | `defName`, `mod`, `label`, `source` (`melanin` 9, `override` 92: a colour over the skin, `hair colour` 1), `colour`, `word`, `weight`, `minMelanin`, `kinds`, `seen`, `seenKinds`, `notes` |
| `eyeColours.csv` | 21 | `defName`, `mod`, `label`, `source` (`gene` 18: a gene that draws the eyes; `Facial Animation` 3: its eye colour for a gene), `colour`, `word`, `gene`, `kinds`, `texPath`, `seen`, `seenKinds`, `notes` |
| `lookGenes.csv` | 495 | `defName`, `mod`, `label`, `part` (skin, head, ears, tail, wings, eyes, hair colour ...), `category`, `forces` (a colour with its word, a head, a body, the parts it draws, beards for women, one sex only), `forbids` (the hair or beards its tag filter rules out, tattoos), `looks` (the first sentence of its description), `wordedFrom`, `kinds`, `notes` |
| `faceParts.csv` | 36 | `defName`, `mod`, `part` (eyes, brows, lids, mouth, face mark), `looks`, `wordedFrom`, `gender`, `chance`, `texPath`, `notes` |
| `kindLooks.csv` | 1395 | `kind`, `sex`, `what` (hair, beard, head, body, faceTattoo, bodyTattoo, hairColour, skinColour, eyes), `may`, `mayCount`, `rule`, `seen`, `seenWords`, `pawns`, `notes`: 82 kinds, both sexes but for the kinds of one sex |

### One vocabulary

The same words in every table, the words the game's portrait records use, so a picture's record, the census and the
tables say the same thing:
- `word`: the record's word, as the game reads it (`PortraitLibraryMath`). A hairstyle's length or form: `bald`,
  `short`, `medium`, `long`, `braids`, `bun`, `tied`. A beard: `none`, `stubble`, `moustache`, `short`, `full`. A build:
  `slim`, `average`, `heavy`, `broad`. A head: `average`, `narrow`, `wide`, `gaunt`, `heavy jaw`, or `unusual` (a head a
  mod's gene gives: an animal's, a fox's, a synthetic one; and the game's skull, ghouls' and entities' heads). A hair
  colour (`black`, `brown`, `light brown`, `blond`, `red`, `grey`, `white`, or a dyed hue) and a skin (`very fair` to
  `dark`, or a hue) by `catalogue_words.hair_word` and `skin_word`, which give what the game's `PortraitFolderMath` gives.
  An eye colour by its gene's label (`red`, `grey`, `gold` ... or `unusual`).
- `wordFrom` (hairs and beards): where the game's word comes from. `picture` (21 hairs, 6 December 2026): the hair's
  own picture on the census's contact sheets, where its name or tags said otherwise or the measure and the word
  disagreed (the Studio's question that day): to the jaw is `medium` (Cute's neighbours Layered and Wavyshort, the
  game's Long and Flowy), past the shoulders `long`, an updo or a high bun `bun` (Cute, Anne, Jane, Victoria), Frozen
  and VHE_Dreadlock `short`; `catalogue_words.HAIR_BY_PICTURE`, and the game reads the same list
  (`PortraitLibraryMath.HairByPicture`; Tools/Tests checks they agree). `words`: the def's name, label and texture;
  `tags`: only its style tags say it (25 hairs, such as the game's Elder and Scatman, short by their `Balding` tag:
  hair left at the sides; one beard, the game's Machete, a moustache by its `MoustacheOnly` tag); `texture`: the words
  don't say (196 hairs), the game measures the hair's front texture, and the census fills `measured` and `word` from
  it. Where the measure and the word still disagree after that (Elder, Fringe, Scatman, Spikes, Warden, RoughShave,
  ShavedMohawk, SideSpikes, Neat, VHE_FlatAfro, VRE_FoliageHairPixie), the word is right: the measure takes the shape
  of the whole texture, so a balding crown with hair at the sides, a crest or spikes reads longer than it is. A tag never makes a hair `bald`: a `Shaved` or `Bald` tag on a hair whose own words
  don't say so is there for the cultures that may wear it (Vanilla Races Expanded's 47 gene hairs, the flower crowns and
  fungoid caps among them, carry the game's whole `Shaved` tag list; Vanilla Hair Expanded's Frida), so only its own
  words count and else its texture. Only the hairless styles read `bald` (Bald, Shaved, PatchyShave, RoughShave). The
  word "beard" says nothing of a beard's shape (every beard's texture is in a folder `Beards/`), so the moustaches read
  `moustache` (Moustache, Machete, FurskinCurlyMoustache, BeardFurskinMoustache "long stache").
- `looks`: a first wording of how it looks, for a prompt or a picture's description, marked by `wordedFrom`: `name`,
  `label` or `description` (written from the def; written again each time the tables are built), `picture` (worded from
  the census's contact sheet) or `hand` (both kept from then on). The hairstyles' first wordings are only that: their
  length comes from the record's word, their shape from the name (an afro, braided, a mohawk, flowers), and a hair whose
  words don't say its length reads "hair (its length from its picture)" until its sheet is seen. Since 6 December 2026
  every hairstyle (294), beard (52), tattoo (37) and head (185) is worded from its picture on the census's contact
  sheets (`wordedFrom` `picture`). A head's words say how it looks from the front, as a painter needs it: the outline,
  jaw and chin, the crown, and what is not human (fur, bark, scales, plates, a snout or muzzle, a third eye, no eyes,
  stalks, seams), without the sex (`gender` says it). The game's plain human shapes read the same wherever a mod reuses
  them ("an oval head of average width with a rounded chin", "... tapering to a pointed chin", "a head of average
  width with a broad, squarish jaw", and "a narrow head ..." for the Narrow ones), followed by what the mod's head adds
  (Alpha Genes' eyeless, silver, golden and deep black heads). Six heads on the sheets are newer than the player's
  collected mods (Vanilla Races Expanded's scaly, bark and leatherskin elongated heads) and come into `heads.csv` with
  the next collection, to be worded then.
- `notes`: by hand, never written by the script.

### What a kind may have

`kindLooks.csv`'s `may` is `def=share;...`, the commonest first, by the game's rules for a grown-up of that kind and sex:
- hair: the genes' forced hair, else every hair the kind's genes allow (their hair tag filters, a hair's required gene
  or mutant), weighted by its style gender (for a man: Male 70, MaleUsually 30, Any 60, FemaleUsually 5, Female 1; a
  woman's mirrored); the culture's style weights come on top in play, so the census shows what comes of it.
- beard: `NoBeard` for women unless a gene lets women have beards; else the beards the genes allow, weighted the same.
- faceTattoo, bodyTattoo: every tattoo of that place with no required gene (the culture picks, none most often);
  `NoTattoo_Face` / `NoTattoo_Body` where a gene hides tattoos.
- head: the genes' forced heads of this sex (or for either sex, `gender` None) by their weights, else every head the
  game picks at random for this sex.
- body: the genes' body type (the sex's own for Standard), else the spread over the adult backstories.
- hairColour: the xenotype's hair colour gene, else a random hair colour gene by its weight (dark skins by the
  dark-skin factor). skinColour: a gene's colour over the skin, else the xenotype's melanin gene, else a random
  melanin gene by weight. eyes: the gene that draws the eyes, else `natural`.

`*` stands for the common list, so 1395 rows don't repeat it: for hair every hair with no required gene or mutant
(`mayCount` of them), for beards every beard with no required gene, for tattoos every tattoo of that place with no
required gene, for heads every `randomChosen` head of this sex (or none) with no required genes, for hairColour the hair
colour genes with a weight above 0 (25), for skinColour the melanin genes with a weight above 0 (6; the census shows the
game gives Skin_Melanin5 to 7 as well, so read it as all nine). `rule` says which rule gave the row.

After the census the may also takes in what the census saw that the rules don't give (hair, beards, tattoos, heads and
skin; `looks_census.py`'s `take_in_seen`): a mod's own pawn kinds or races hand out looks the genes alone don't (the
elves' tattoos, a highmate's own hair, the stoneborn women's beards), and a patch can give a kind a gene the collected
defs don't carry (the genie's elongated head). Each such look comes in at its seen share, the row written out in full
where it was `*`, and `rule` ends "and what the census saw besides (...)". Where 95% or more of the census's people had
looks the rules don't give, the may is what the census saw ("the census saw only these"). Tattoos a gene hides are
given but never drawn, so those rows stay `NoTattoo_...`. A look the catalogue has no row for (a def newer than the
player's collected mods, as Rimsenal's Viviana and the androids' VREA_Skin_Melanin genes) is named in `rule` ("seen but
not in the catalogue") until the next collection.

### The looks census

The game counts what it really gives (Rimfolk's settings, Portraits, "Count the looks", or the debug action "Portraits:
count the looks"; a game must be loaded and the library folder set). It makes 200 grown-ups of each kind in memory
(half men, half women; never placed on a map or in the world, no relations, discarded at once), counts their hair,
beard, head, body, tattoos and the genes and words of their hair, skin and eye colours, and draws every hairstyle's,
beard's, head's and tattoo's own texture onto contact sheets labelled with its def name. Into the library folder:
- `looks-census.csv`: `kind`, `race`, `sex`, `what`, `value`, `count`, `of`. A run line first (`what` = `run`: the date,
  the game's version and how many were made); then for each kind and sex a `pawns` line (how many were made) and one
  line for each value of each `what` (`hair`, `beard`, `head`, `body`, `faceTattoo`, `bodyTattoo`: def names; `hairGene`,
  `skinGene`, `skinOverride`, `eyeGene`: the gene that set it, or `none`; `hairColour`, `skinColour`: the record's
  words), the commonest first; a `failed` line where the game couldn't make someone of the kind.
- `looks-sheets/hair-01.png` ... `beard-NN.png`, `head-NN.png`, `tattoo-NN.png`: 48 pictures a sheet (8 by 6, each
  144 pixels with its def name under it and the record's word or measure), pale masks tinted as the game tints them
  (a fair skin under hair, beards and tattoos, a mid brown for hair), a crossed frame where the texture is missing.
- `looks-sheets/index.csv`: `sheet`, `cell` (from 1, by rows), `what`, `defName`, `mod`, `label`, `word`, `measured`
  (the hair's length by its texture's shape), `texture` (`found`, `missing`, `none`; `error` where the picture could
  not be drawn and its cell is empty).

`looks_census.py --census <library folder>/looks-census.csv` folds it into the tables: `seen` (how many of the census's
people had it), `seenKinds` (the kinds that had it most, `kind=count`), `sheet` (`hair-01.png#12`), the hairs' `measured`
words, and kindLooks's `seen` (the shares the game gave, `def=share`, `others` for the rest), `seenWords` (the colour
words' shares) and `pawns`.

`looks_census.py ... --write-kinds` also writes `kinds.csv`'s `skins`, `hairColours`, `hair`, `beards` and `builds`
from what the census saw (6 December 2026, so `kinds.csv` and `kindLooks.csv` can't disagree), in the forms the
Studio's planner reads: `hair`, `beards` and `builds` `word=share` over both sexes, the commonest first, looks under 2%
left out (beards the men's, `+women` where half the women or more have one; builds by the body: Male and Female
`average`, Thin `slim`, Hulk `broad`, Fat `heavy`); `skins` `human` for a kind whose genes give a random melanin skin,
`hair` kept where the skin is the hair's colour, else each skin seen as a `HUMAN_SKINS` slug (a melanin gene) or
`slug=hex=words` (a colour over the skin; the kind's own entry where one is within 14 of it, so its own words stay);
`hairColours` each colour seen as its nearest `HAIR_COLOURS` slug and its own word's slug (the game's dark blacks are
nearest dark brown, and read black), the kind's own entry where it is nearer than any painting colour (the impid's
sandy blond, the dark elves' ink black), `slug=hex=words` for the dyed and unnatural colours, and the greys of age
(`grey`, `white`, `saltpepper`) where the census read them on the kind's people or the kind had them. A bald kind keeps
its hair colours (`none`, or its fur's), and a kind the census didn't reach, or whose genes the catalogue has no colour
for (the sanguophage's Furskin, the dev designer's elves' DevDesigner_WhiteSkin, the androids' VREA_ colours), keeps its
lists. `notes`, `look` and every other column stay as they were.

`looks_census.py --collection <the collected mod defs>` writes the def columns again (run with `python3 -I`; the
collection and the census are other people's data), keeping the census's columns, the hand-worded `looks` and `notes`,
and naming the rows no longer in the enabled mods. It also names the genes `kinds.csv` lists that the collection doesn't
hold (the aptitude, addiction and chemical dependency genes, made from templates; two of the dev designer's; the
Vanilla Races Expanded morphs): those come from patches or templates the collection doesn't carry.

## Names

A row's name says what it shows: `p_<kind>_<m or f>_<age>_<role, look, plain or char>_<skin>_<hair>_<number>`, for
example `p_baseliner_f_adult_plain_fair_brown_01`, `p_darkelf_m_young_hunter_white_black_01` or a characters row
`p_korg_m_adult_char_green_bald_01` (`char` a plain row of the characters lists). A name is written once and
never changes or comes back for anything else, so the scripts can run as often as you like without a clash; every
picture's own file name adds the style and the run's date and time.

## For the lead: the tools

All in `Tools/PortraitArt`, Python 3, nothing to install (the planners, `plan_batches.py`, `plan_creatures.py`,
`plan_gods.py` and `character_words.py`, are in Rimfolk Studio since 24 November 2026; their options are described here
as they were):
- `save_census.py <save.rws> --update` (run with `python3 -I`; a save is someone else's data): counts the save's people
  in the catalogue's words and writes the counts into the tables (save count, weight, wave, ages, roles and dress ages
  for kinds seen 8 times or more, how common each look, mark and role is), and lists the kinds the save holds that
  `kinds.csv` has no row for.
- `plan_batches.py [--waves 1,2] [--phases defaults,roles,looks,variety] [--records records.xml] [--missing
  missing.csv] [--dry-run]`: the next lists and `COVERAGE.md`. Running it again with the same inputs adds nothing.
  `--phases characters` writes the characters lists instead (all five waves unless `--waves` says otherwise); their
  words (faces, hair, beards, builds, clothes, moods, poses) are in `character_words.py`.
- `looks_to_defs.py`: writes `Defs/PortraitLookDefs/PortraitLooks.xml` from `looks.csv` (one look def per row).
- `catalogue_check.py`: every name in the catalogue against the active rows of `docs/player-mods` ("OK").
- `test_portrait_catalogue.py`: the catalogue's and the look defs' tests ("OK").
- `creature_census.py`: the creature catalogue (above); `test_creatures.py` its tests.
- `faction_census.py [--collection <the collected mod defs>]`: the faction catalogue (above); `test_factions.py` its
  tests.
- `looks_census.py [--collection <the collected mod defs>] [--census <library folder>/looks-census.csv]`: the looks
  catalogue (above); its tests are in `test_portrait_catalogue.py`.

## Adding a new mod's kinds

1. Rebuild `docs/player-mods` from the player's new collection (`Tools/mod_pool.py`, see its README).
2. Run the census on a save with the mod (`save_census.py ... --update`): it names the kinds it found without a row.
3. Add a row to `kinds.csv` for each: a short `slug` (small letters, never changed), the kind and race, the look in
   plain words starting with the kind ("a lapis: rocky ridges along the brow ..."), the whole body below the head
   in `body` when the face is far from human or the body differs, the skins and hair colours (a human skin word, or
   `slug=#colour=words`; skins `hair` where a gene makes the skin the hair's own colour, as Furskin does for the yttakin
   and the lycan, so a picture's skin and hair are one colour), how it ages, its features, and `guessed` yes until its genes are seen in a save or in the
   mod's own files. New looks the mod brings go into `looks.csv` the same way (a new word, never a changed one).
4. `catalogue_check.py` must say "OK"; run the census again to fill the counts. Then give the player a line for the
   Studio's chat naming the commit and the new kinds, so its planner plans their pictures.
