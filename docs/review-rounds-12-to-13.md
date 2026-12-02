# Review of content rounds 12 and 13, after their release

Content rounds 12 and 13 were built on 2 December 2026 and released (0.381.0 to 0.389.0) without being played: the council's
questions in every age (`docs/content-round-12-ages.md`, 233 openings), the gaps (`docs/content-round-12-gaps.md`, prefix R12G: ten
council questions and eight events), the colonists' own lives (`docs/content-round-12-lives.md`, R12L: five stories, six wishes,
three life goals, three ambitions, three moments, two shared memories, two quirks) and the lands (`docs/content-round-13-lands.md`,
R13L: eight events, two wishes, two life goals, two ambitions, one council question). This review read each piece against its notes
and the game's own ways, as the review of round 11 did (`docs/review-round-11.md`). For each it asked whether every answer does on
the map what its words say, by the game's own mechanics, and whether the game will take it (the job, the bill, the blueprint, the
zone, the reinstall, the courier, the work handed over and given back); whether the trigger reads the game rightly and can come in
a normal game without being true all the time; what happens when someone dies, leaves, is downed or drafted in between, or a mod's
def is missing; and whether the later rules hold (harm only through the shared budget, no mood beyond the notes, the gods unseen,
words and map agreeing, one-sentence speech). The game's API was read from the 1.6 reference assemblies (signatures only) and
reasoned about from the game's known behaviour.

Read: `Dilemmas/DilemmaWorkers_Round12Gaps.cs`, `Happenings/Round12GapsEvents.cs`, `Round12GapsMath.cs`, `Arcs/Round12Lives.cs`,
`Round12LivesMath.cs`, `Happenings/Round13LandsEvents.cs`, `Round13LandsMath.cs`, `Dilemmas/DilemmaWorkers_Round13Lands.cs`,
`Arcs/Round13Lives.cs`; the rounds' defs and words; and the frames each leans on (`Couriers/Couriers.cs`, `Dilemmas/AnswerShifts.cs`,
`LifeVariety/LifeHands.cs`, `PlayOut/OnMapPlays.cs`, `PlayOut/PlayOutEffects.cs`, `Integrations/ToastDrinks.cs`, the wish upkeep in
`CouncilGameComponent.cs`, the arc tracker, round 11's store and field helpers). The age openings were sampled against their answers;
the round's own test holds their form.

The fixes are kept by `Tools/Tests/ReviewRounds12To13Tests.cs`; the review's rules are in `Happenings/ReviewRounds12To13Math.cs`
(`RR12Math`).

## Fixed

Most serious first.

1. **The bed brought in under a roof lost its wish on the way** (`Arcs/Round13Lives.cs`, R13L-W1). The wish is granted once the bed
   stands indoors, and was checked every hour for still being valid by the bed standing on the map or the owner having one. The
   game takes the owner off a bed while it is packed for moving and gives it back when it is set up again, and a packed bed is no
   building. So for the hours between the builders taking it up and setting it down, neither held, and the hourly check let the wish
   fall away: the bed went indoors as promised and the wish was never granted. It now holds while the bed is packed on the map, in
   someone's hands, or still marked for its reinstall.
2. **The bed could go into someone else's bedroom or the dining room** (`Arcs/Round13Lives.cs`, R13L-W1). Its new place was any room
   but a kitchen, a cell or a sickroom, a bedroom or barracks first. A bedroom with one bed is someone's own room: a second bed made
   it a shared barracks, a worse sleep for both. Any other room, a dining or rec room, a throne room, a temple, became a bedroom once
   a bed stood in it, and lost what it was. It now goes to a barracks, then a bedroom whose bed nobody else has, then a storeroom, a
   workshop or a room of no other use; never another room.
3. **The blade handed over was rarely seen as handed over** (`Arcs/Round12Lives.cs`, R12L-S3). After the two bouts the fighter
   carries the best spare blade from the stores and sets it at the pupil's feet; the story moved on only while, at its hourly look
   and no sooner than two hours into the stage, the blade still lay within four cells of the pupil. By then the pupil had usually
   walked on to their work, or the haulers had carried the blade back to the stores, so the story waited out its eight days and
   ended with "The evenings went by and the bouts never happened", the bouts done and the blade handed over. The blade now counts as
   handed over once it is set down for them (the hand-over keeps it forbidden until then); at their feet they take it up there, and
   if it has been carried off since, they walk over and take it up by the game's own work when they are free (nothing in hand, not
   drafted, in a break or on the player's order).
4. **A cooled workshop that was still hot hid every other** (`Happenings/Round13LandsEvents.cs`, R13L-E5). The event reads the
   colony's workshops hottest first and stopped at the first one that wasn't hot or already had a cooler. A hot workshop whose cooler
   couldn't keep up (the player's jungle has a passive cooler) ended the search, and a hot workshop with nothing cooling it was never
   found. A cooled one is now passed over for the next.
5. **New fields cut young trees where felling is held wrong** (`Round13LandsEvents.cs`, R13L-E2, E4, E8). The felled ground growing
   back, the field this side of the water and the grove took in cells with young trees and marked them for cutting, even with someone
   at home whose faith holds felling wrong. The review of round 11 put the rich field right for the same rule, and round 8's jungle
   cut back keeps it. Those cells are now left out of the field while someone holds felling wrong.
6. **The second door could be cut into a prison cell or a freezer** (`Dilemmas/DilemmaWorkers_Round13Lands.cs`, R13L-C1). The door
   goes in the wall farthest from the colony's one door, between one of its rooms and the open, and that room could be the prison
   (a way out for the prisoners) or the freezer (the cold let out). Never either now.
7. **A warm room for the barrels could be hot enough to spoil the beer** (`Happenings/Round12GapsEvents.cs`, R12G-E2). The barrels
   moved in from the cold went to a storeroom, workshop or kitchen at 7 C or more, with no upper bound; the game's barrel spoils its
   wort above its own safe range (32 C). The room must now be below the barrel's own top too.

## Looked at and left (sound)

- **The barrels keep their beer** (R12G-E2). The game's reinstalling packs the very barrel and sets it up again, so its wort and its
  progress go with it, as they do when the player moves one. The reinstall is the game's own, its old marks cancelled first.
- **The drink rule** (R12G-E1). It turns off "for pleasure" on the alcohol entries of the policies the colony's grown people drink by;
  a habit is still fed, a schedule stays, and the policy stays as set, as the card says. The toast pours only within each one's
  policy (`ToastDrinks`), so after the rule the toasts pour soft drinks or nothing.
- **The prisoner's orders** (R12G-C1, E3, E6). The warden's own modes; Ideology's conversion is set as the game marks it (alone or
  beside the recruit order), with the colony's faith; every answer checks the prisoner is still the colony's.
- **Couriers** (R12G-C2, C4, C5, C9, E8; R13L-E1, E6). Goods sold, given or traded go through the courier frame: their people come some
  hours later and take them from the stores, the price or the trade set down by the gate; the pair of animals is fetched one by one by
  the same people. Each answer is greyed out when nobody can be sent.
- **Work handed over and given back** (R13L-E5, E7). `AnswerShifts.HandOver` is saved with the game; each side is put back when the
  days are up only where nobody changed it since, and a death in between ends that side's shift without touching the other.
- **The cooler's facing** (R13L-E5). The game's cooler cools the cell before it and blows its heat behind (south and north, turned);
  the cold side is in the workshop and the hot side out in the open, placed over the colony's own wall as the game allows.
- **The door's room** (R13L-C1). Inside a proper room, outside open standable ground, no door within a step, the wall's own stuff where
  a door takes it.
- **The policies meant to stay** (R12G-C6, C7, E1, E4). The prisoner's care, the children's allowed area (the home area), the drink
  rule and the paused fine meals stay until the player changes them, as their cards say.
- **Bills** (R12G-C2, R12L stories and wishes, R13L-E1, E3, E7). Each at a bench whose own recipes include it and which can take bills,
  first in line; one stuff where it is narrowed, with the recipe's fresh and rotten settings kept.
- **The harm** (R12L-S3, W1, W5; R13L-E3). The bouts and the hunts' turning animals go through the shared budget; the bites' fever is the
  existing rule's (`Harm/Untended.cs`), the event comes only where it can act.
- **No mood beyond the notes.** R12G's sixteen memories are one point for a day or two; R12L's and R13L's thoughts carry none.
- **The gods unseen, speech in one sentence, plain words.** No god named; the coverage tools, labelcheck and the rounds' tests hold
  the words.

## To watch in the game

These can't be settled without the game.

- **The school desk in the dining room** (R12G-C3). Biotech counts school desks toward a classroom; one desk in a dining room with one
  table might make it a classroom by the game's own count, and its dining room's mood would go. Worth a look in a colony with one or
  two tables.
- **The heater and the cooler need power run to them** (R12G-E2, R13L-E5). They are marked where they warm or cool, and the game
  connects them only to a conduit in reach; the player may need to run one.
- **The store out in the frost** (R13L-W2). Out under the sky the frost keeps the meat from rotting, but things lying unroofed may still
  wear down by the game's own weather; the wish's words say the player clears it in the thaw.
- **Which meat the courier and the cook take** (R13L-E1). The courier takes from the stores and the cook's bill from any meat the recipe
  allows, so the meat about to turn may not be the meat that goes.
- **The drugs' shelf across two rooms** (R12G-E8, round 11's helper). Its cells are the free ones nearest the old store in storerooms and
  workshops, which can lie in two rooms.
- **The blade taken up when carried off** (R12L-S3, fixed above). The walk to the stores and the game's own equip.
- **The bed's new room** (R13L-W1, fixed above). A barracks or a spare bedroom first; in a colony with only private bedrooms and halls,
  a storeroom or a workshop.
- The rounds' own lists of what is worth watching stand as written (each round's notes, "Not tried in the game").

## Each piece

### Round 12, the ages

The 233 openings were sampled against their questions' answers (the everyday ones, the most often asked): each says the question's own
situation in the age's means and asks for nothing no answer does. The round's test holds every form to its placeholders, its age and
the coverage tool's rule. Sound.

### Round 12, the gaps: council's questions (R12G-C1 to C10)

| Piece | Found | Changed |
|---|---|---|
| C1 a prisoner through a lean winter | sound: the game's release, or the warden's resistance and recruit order and a visit | - |
| C2 the brewer's crop | sound: the bench's own brewing recipe, batches by the crop in store; or sold by courier | - |
| C3 the children's winter lessons | sound: a lesson at the teacher's side, or Biotech's desk with its interaction spot clear | to watch: the dining room's role |
| C4 firewood for the neighbours | sound: given or traded for grain by courier | - |
| C5 beer for the long nights | sound: the toast within each one's policy, or a cask by courier | - |
| C6 the prisoner in the cell | sound: the game's care settings | - |
| C7 the children out in the wild | sound: the home area as their allowed area, or a lesson out on the land | - |
| C8 the youngest's first hunt | sound: the hunting party of the frame, or a lesson at home | - |
| C9 the neighbours ask for a pair | sound: a pair fetched by their people, the price with the first | - |
| C10 beer or bread | sound: a growing zone beside the fields and a sowing party | - |

### Round 12, the gaps: events (R12G-E1 to E8)

| Piece | Found | Changed |
|---|---|---|
| E1 a rule on drink | sound: the policies' pleasure turned off, meant to stay | - |
| E2 beer in the cold | a warm room could be too hot for the beer | below the barrel's own top (fix 7); the reinstall sound |
| E3 prayers behind the bars | sound: the conversion with the colony's faith, the guide's visit | - |
| E4 the council's winter rule | sound: fine meals' bills paused, or a hunt | - |
| E5 a priest on the winter road | sound: the visitor's sermon, or a meal carried out | - |
| E6 the warden's word | sound: the recruit order, or the game's release | - |
| E7 a dark door in the long nights | sound: lamps a step out from the doorway, or a dusk watch | - |
| E8 beer and drugs in the stores | sound: sold by courier, or a drugs-only store first in line | to watch: two rooms |

### Round 12, the lives (R12L)

| Piece | Found | Changed |
|---|---|---|
| S1 the old hand at the rock face | sound: a compact face (no wall of a home, no roof left unheld), the miners' own work, a lesson | - |
| S2 meat for the lean months | sound: safe game marked, the food that keeps billed for the cook, the stage's own timeouts | - |
| S3 a blade of their own | the hand-over rarely seen, the story timing out with the wrong words | counted once set down, taken up where it lies (fix 3) |
| S4 handing over the kitchen | sound: the supper's bill for the younger, counted by their own meals cooked | - |
| S5 the winter carving | sound: the small piece in one stuff for the artist, found by their name on it | - |
| W1 taught to fight, W2 out on the hunt | sound: round 9's bout; a lesson at the hunter's side (the student follows them out) | - |
| W3 stone worth carving, W4 a seat by the water | sound: the vein marked for mining; the seat on the bank facing the water | - |
| W5 out after game once more, W6 blades for those with none | sound: the frame's hunting party; the cheapest blade billed in one stuff | - |
| Life goals, ambitions, moments, memories, quirks | sound: the skill worker, the goals' counts, the knacks' stats | - |

### Round 13, the lands: events (R13L-E1 to E8)

| Piece | Found | Changed |
|---|---|---|
| E1 meat turning in the heat | sound: two batches of food that keeps, or given by courier | to watch: which meat |
| E2 the cleared ground grows back | young trees cut where felling is held wrong | left out then (fix 5) |
| E3 bites that carry fever | sound: rest in bed where the doctor tends the bites (they are tendable), or sleeved shirts | - |
| E4 wading to the fields | sound: the game's bridge on the ford's water cells; the near field had the trees of fix 5 | fix 5 |
| E5 the workshop in the heat | a cooled hot workshop hid the others | passed over (fix 4); the cooler's facing sound |
| E6 little wood on the cold land | sound: wood bought by courier, or the nearest trees marked | - |
| E7 out in the deep cold | sound: the warmest clothes in the warmest stuff, or the outdoor work handed over and back | - |
| E8 fruit on the wild trees | sound: the ripe ones marked; the grove had the trees of fix 5 | fix 5 |

### Round 13, the lands: lives and the council (R13L-W1, W2, G1, G2, A1, A2, C1)

| Piece | Found | Changed |
|---|---|---|
| W1 a bed under a roof | the wish fell away while the bed was carried; it could go into another's bedroom or a hall | holds while carried (fix 1), a room it may go to (fix 2) |
| W2 a store out in the frost | sound: a contiguous zone of open ground near the kitchen, raw meat and food first | to watch: wear in the open |
| G1 sow this land the year round, G2 feed the colony from the hunt | sound: the record workers, only on their lands | - |
| A1 a garden for the elders, A2 the elders' craft taught on | sound: flowers sown in the home ground counted; each elder's best craft | - |
| C1 one way out | the door could go into the prison or the freezer | never (fix 6) |

## The checks

Build (only the expected warning), the def validator (0 errors), the tests ("All tests passed", the review's 53 checks among them),
labelcheck, almanaccheck against HEAD, save_estimate `--strict`, interaction_audit `--open`, playout_audit (its two candidates are the
moving-on questions' "Ask them to join", older than these rounds), poolcheck, `plainlist_audit.py --check`, `event_coverage.py
--check`, `lives_coverage.py --check`, and nothing the DLL uses changed in 1.7.

## Mods that would help

None of the fixes needs a mod. For the cooler and the heater with no conduit in reach, the player's list already has the game's own
conduits; nothing to add.
