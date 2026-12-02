# Content round 12: the council's questions in every age (2 December 2026)

The player's rule since 4 November 2026 (CLAUDE.md, "Every age"): "nothing is switched off for not being medieval; each
feature takes the form of the age, by the colony's own tech level (its means) and the other people's ways". On 2 December
2026: "do another large content expansion & review & improvement", then "you can just keep going until i have no tokens".

The second review of the council's questions (`docs/review-events-council-2.md`, `Tools/event_coverage.py`) counted an
opening of its own for each age: tribal 192, medieval 190, industrial 78, spacer 79 of 370 questions (369: the two abstract
parents of the paths and the new ages were read as one question; the tool now leaves them out). The older questions
had a low-tech form (`[lowtech]`) beside their general openings, and an electric colony fell back to the general ones. This
round writes the missing industrial and spacer openings.

## The frame, as it was

A question's openings are its `texts`; a line's leading tags pick when it fits (`Flavor.PickFresh`, `LineTags`). The colony's
era tags are its age (`tribal`, `medieval`, `industrial` or `spacer`, by its tech level: `Ages.Ours`) and `lowtech` before
electricity (`Flavor.AddEraTags`). An `[industrial]` line fits only an industrial colony, `[spacer]` only a spacer one,
`[!lowtech]` both. Era tags are standing tags: they don't add weight, so an age's opening is drawn as often as a general one,
and a line for the moment (`[winter]`, `[again]`, `[seat]`) weighs more, as before. Round 11's questions already had all four
forms as `[tribal]`, `[medieval]`, `[industrial]`, `[spacer]` lines; the new forms follow them, one `[industrial]` and one
`[spacer]` line added at the end of each question's own `texts`, nothing else in the defs changed.

## What was written

233 new openings on 115 questions in 31 def files: an industrial and a spacer form for 111 of them, and

- the rite in a hard season (`Rimfolk_Ties_HardSeasonRite`): every one of its openings speaks to the drought or the cold, so
  its new forms do too: `[industrial,drought]`, `[industrial,winter]`, `[spacer,drought]`, `[spacer,winter]` (4 lines);
- the rain welcome and the tree-singing (`Council_Dilemma_RainWelcome`, `Council_Dilemma_TreeSinging`) had only a tribal
  form, so they have a medieval one too (3 lines each);
- the sleeper's casket (`Rimfolk_DlmR8_Casket`) had its spacer form already, so only the industrial one (an industrial colony
  can hold a casket it didn't make; the opening says nobody is sure how it works).

| File | Questions | Lines |
|---|---|---|
| `DilemmaDefs/Council_Dilemmas.xml` | 1 | 2 |
| `DilemmaDefs/Council_Dilemmas2.xml` | 4 | 8 |
| `DilemmaDefs/Council_Dilemmas3.xml` | 1 | 2 |
| `DilemmaDefs/Council_Dilemmas_ComingOfAge.xml` | 1 | 2 |
| `DilemmaDefs/Council_Dilemmas_Customs.xml` | 3 | 6 |
| `DilemmaDefs/Council_Dilemmas_Customs2.xml` | 8 | 18 |
| `DilemmaDefs/Council_Dilemmas_Health.xml` | 3 | 6 |
| `DilemmaDefs/Council_Dilemmas_Life.xml` | 6 | 12 |
| `DilemmaDefs/Council_Dilemmas_Seasons.xml` | 3 | 6 |
| `DilemmaDefs/Council_Dilemmas_Secrets.xml` | 2 | 4 |
| `DilemmaDefs/Council_Dilemmas_Social.xml` | 2 | 4 |
| `DilemmaDefs/Rimfolk_Dilemmas_ComingOfAge_More.xml` | 3 | 6 |
| `DilemmaDefs/Rimfolk_Dilemmas_CouncilLife.xml` | 2 | 4 |
| `DilemmaDefs/Rimfolk_Dilemmas_Customs_LifeVariety.xml` | 1 | 2 |
| `DilemmaDefs/Rimfolk_Dilemmas_Everyday.xml` | 15 | 30 |
| `DilemmaDefs/Rimfolk_Dilemmas_Faith.xml` | 2 | 4 |
| `DilemmaDefs/Rimfolk_Dilemmas_HerdCount.xml` | 1 | 2 |
| `DilemmaDefs/Rimfolk_Dilemmas_Lives.xml` | 4 | 8 |
| `DilemmaDefs/Rimfolk_Dilemmas_Lives_Customs.xml` | 4 | 8 |
| `DilemmaDefs/Rimfolk_Dilemmas_WorldHome.xml` | 1 | 2 |
| `DilemmaDefs/Rimfolk_Round2_Council.xml` | 3 | 6 |
| `DilemmaDefs/Rimfolk_Round3_Council.xml` | 11 | 22 |
| `DilemmaDefs/Rimfolk_Round4_Council.xml` | 8 | 16 |
| `DilemmaDefs/Rimfolk_Round8_Council.xml` | 4 | 7 |
| `DilemmaDefs/Rimfolk_Round9_Council_World.xml` | 2 | 4 |
| `DilemmaDefs/Rimfolk_StrangeTree_Dilemmas.xml` | 1 | 2 |
| `DilemmaDefs/Rimfolk_Ties_Dilemmas.xml` | 8 | 18 |
| `GodDefs/Rimfolk_GodsAmong.xml` | 1 | 2 |
| `GodDefs/Rimfolk_Worship_Dilemmas.xml` | 4 | 8 |
| `GodDefs/Rimfolk_Worship_Dilemmas_More.xml` | 4 | 8 |
| `GodDefs/Rimfolk_Worship_Places.xml` | 2 | 4 |
| **31 files** | **115** | **233** |

Counted by `python3 Tools/event_coverage.py` (an opening of its own for the age, of 369 questions):

| | tribal | medieval | industrial | spacer | all four |
|---|---|---|---|---|---|
| Before | 192 | 190 | 78 | 79 | 77 |
| After | 192 | 192 | 193 | 193 | 192 |

The other 176 questions have no age form at all: their general openings fit every colony, as they always did, and were left
as they are (writing four forms for each of them is a round of its own, if the player wants it).

## How they were written

Each new opening is the question's own situation, with the same people in the same parts and the same things filled in
(`{A_nameDef}`, `{THING}`, `{COUNT}`, `{GOD}`...; the test checks every placeholder against the question's other lines and
answers), said as an industrial colony (radios, the comms console, generators and fuel drums, the workshop, a thermometer by
the door, the infirmary, ration lists and work shifts) or a spacer one (the colony's records and files, logs and readings,
the archive, the fabrication bench, the old worlds) would meet it. They keep the council questions' flavour style
(CLAUDE.md, "Plain, neutral text": the council's questions keep the style of before the plain-words pass), with no medieval
words, no exclamation marks, no countdowns and no sentence begun with a pronoun. Read against the answers: an opening never
asks for something no answer does (the stash still goes to sharing, trading or destroying; the duel still in the yard; the
child's tree still has a stone beside it, as the answers say), and never names what the colony can't have in that age (no
fabrication bench or cryptosleep in an industrial line, no hut or shaman in an electric one). Where the answers or the moment
lead, so does the opening: the herd's count still sets the yearlings for the traders against the oldest for meat, the rite in
a hard season still sets the rite against cutting the dry grass or the winter's wood.

The answers' outcome lines were left as they are: most are general, and the few with `[lowtech]`, `[tribal]` or `[medieval]`
variants (the planting day's birds, the shrine's novice) fall back to their general outcome in an electric colony, as they did.

Samples, one question in its four forms (`Council_Dilemma_TreeSinging`, the medieval, industrial and spacer forms new):

- tribal: "Every spring, a song for the trees." {A_nameDef}'s grandmother said it, and her people before her, so the forest
  would go on feeding them. {A_nameDef} would like the colony to sing too.
- medieval: In {A_nameDef}'s home village the oldest tree on the common was sung to once a year, so it would go on giving shade
  and wood. {A_nameDef} has picked out the oldest tree near the walls and would like the colony to sing to it one afternoon.
- industrial: The trees are in full leaf, and the woodcutters have taken a good many of their neighbours this year.
  {A_nameDef} wants the colony out at the oldest tree near the walls one afternoon to sing to it, as the faith teaches, and
  thank it for the shade and the wood.
- spacer: {A_nameDef} found a song for the trees in the colony's archive, written on a world that had none left. {A_nameDef}
  wants to sing it to the oldest tree near the walls one afternoon, everyone together, as thanks for the shade and the wood.

And an older question with one low-tech form for both early ages (`Council_Dilemma_Duel`):

- low-tech: {A_nameDef} and {B_nameDef} have drawn a ring in the dirt behind the barn and agreed to fight in it at sunrise,
  bare hands, until one of them yields. They want the council's blessing so the result stands.
- industrial: {A_nameDef} and {B_nameDef} have marked out a ring in the yard with a coil of cable and agreed to box in it at
  dawn, bare-knuckle, until one of them stays down. They want the council's blessing so the result stands.
- spacer: {A_nameDef} and {B_nameDef} want to settle their quarrel the old-fashioned way: fists, in the yard, at dawn, with a
  medic standing by and anyone who likes watching. They want the council's blessing, mostly so the loser can't appeal.

## What couldn't take a form, and why

- **`Rimfolk_DlmR8_PowerShort`** (short of power at night) has its industrial and spacer forms and no tribal or medieval one:
  it comes only when the batteries run low (`R8GCouncil.Power`), and only an electric colony has batteries. It is named in
  `Tools/event_coverage.py`'s `AGES_EXEMPT` and in the test, with that reason.
- Nothing else: every question that had an age form of its own now has all four.

## The rule kept

- `Tools/event_coverage.py --check` now also fails on a council question with an opening of its own for some ages but not
  for all four (`partial_ages`, the exempt few in `AGES_EXEMPT`), and its summary line counts them (0). A `[lowtech]` line
  beside a `[!lowtech]` one counts as all four, as the game reads them; a new question written with only a low-tech form
  fails the check. The tool also leaves out abstract parents now (`Abstract="True"`, the paths' and the new ages' bases),
  which it had read as one question with no words of its own.
- `Tools/Tests/Round12AgesTests.cs`: every question with an age form has all four, by the game's own rule (`LineTags.EraFits`
  with the colony's era tags); the industrial and spacer ages as well kept as the tribal and medieval ones; no old words and
  nothing of another age in the industrial and spacer forms, nothing electric in the low-tech ones (short lists); every
  industrial and spacer form names only what its question fills in, in plain words; the rite in a hard season in each age for
  each moment; the tool's check; the exempt question and why.
- The measured part of `docs/review-events-council-2.md` was not rewritten here (it is written by `event_coverage.py --write`,
  and other work of the round changes the same counts): run `python3 Tools/event_coverage.py --write` once everything is
  merged.

## Not tried in the game

The openings were read against their questions' workers and answers, and checked by the tools and tests above; none was
seen in a running game. Worth a look in play: an industrial or a spacer colony getting one of the older questions (the
everyday ones of `Rimfolk_Dilemmas_Everyday.xml` come most often) and reading as its own age, and the rite in a hard season
in an electric colony picking the drought or the winter form for its moment.
