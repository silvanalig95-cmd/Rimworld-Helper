# Review of content round 11's world and council parts, after their release

Release 0.374.0 added content round 11's world part (`docs/content-round-11-world.md`, prefix R11W): six world events, five
camps, four missions and four encounters. Release 0.375.0 added its council part (`docs/content-round-11-council.md`, prefix
R11C): ten council questions and eight events on the map. Both were built the same day by parallel builders and not looked at
since. The player's standing request (28 November 2026): "regularly reviewing what you have already added to the games ...
testing whether everything works properly as intended, whether it actually has also impacts on the game and it's not just
flavor". The round's third part, the people (R11P), was being built at the same time and is left to its own review.

This review read each piece against its notes and the code, as the review of rounds 8 to 10 did (`docs/review-rounds-8-to-10.md`).
For each piece it asked whether its trigger can be true on a real map, whether every answer does what its words say on the map,
whether it leaves anything behind, whether it can stall, and whether it keeps the later rules. It looked hardest at what the
builders said they had not tried. The game's own API was read from the 1.6 reference assemblies (signatures only) and reasoned
about from the game's known behaviour.

Read: `World/Variety/WorldRound11.cs`, `Round11WorldMath.cs`, `Camps/CampRound11World.cs`, `Dilemmas/DilemmaWorkers_Round11Council.cs`,
`Happenings/Round11Events.cs`, `Round11CouncilMath.cs`; the round's defs (`Rimfolk_Round11_World`, `_Camps_World`, `_Away_Missions`,
`_Away_Encounters`, `_Council`, `_Events`) and words; and the frames' code each piece leans on (`World/FarErrands.cs`,
`World/SituationEffects.cs`, `Camps/CampAsks.cs`, `CampDay.cs`, `CampLife.cs`, `CampKindsLand.cs`, `PlayOut/OnMapTimed.cs`,
`OnMapThings.cs`, `PlayWork.cs`, `PlayOutGroupEffects.cs`, `Harm/SickHome.cs`, `Animals/SacredAnimals.cs`). The player's save
(Eastern Menistan, a hot jungle with a river, day 25 on 1.7) was read with Python, nothing in it run, for the water, the dead
animals, the wild herbs and the stockpiles.

The fixes are kept by `Tools/Tests/ReviewRound11Tests.cs` (the review's rules are in `Happenings/ReviewRound11Math.cs`).

## Fixed

Most serious first.

1. **The clear-out burned any clothes, the good ones in the stores too** (`Happenings/Round11Events.cs`, R11C-E7). The answer
   "a clear-out of the rags" set a bill at the crematorium for as many pieces as lay worn out in the stores, and limited it
   with the bill's `hpRange`. That range only counts what is made for "do until"; it never keeps anything off the fire. The bill
   took any apparel the recipe allows, the colony's sound clothes and armour among them. The bill's own hit points (its
   ingredient filter) now hold it to the worn-out ones, and they are counted as the bill reads them.
2. **The rot in the timbers was never mended** (`Round11Events.cs`, R11C-E4). The event takes a share of a few wooden walls'
   strength by setting their hit points. The game's list of what wants mending is only told of damage, so neither the repair
   party of "mend them now" nor the game's own builders saw the rot. The answer's work party had nothing to do and the walls
   stayed soft for good. The rot is now told to that list as damage is.
3. **The bed of healing herbs went in beside its field, or nowhere** (`Round11Events.cs` and the frame's
   `PlayOut/OnMapThings.cs`, R11C-E3). The answer makes the bed a field of its herb and then has B plant it by hand (the frame's
   planting). The planting refused any cell in a zone, so every cell of the new field was refused. The herbs went into the
   nearest free ground beside it, outside the field, or were not planted at all; with play-outs off, nothing was planted.
   A field set to that very plant is now ground to plant in. The planting's message said "saplings" for herbs and for a patch of
   crops (`DilemmaEffect_SowPatch`); it now names what went in (`CC_RR11_Planted_*`).
4. **The carcass dragged out was carried back in** (`Round11Events.cs`, R11C-E1). It was unforbidden for the drag and set down
   out on the land, where the colony's haulers took it to any store that takes bodies. The player's map has three dumping
   stockpiles, the game's preset for bodies. It now stays forbidden (the game's haul carries on with a thing forbidden from
   its start), so it stays out there for the scavengers, and is never set down in a zone.
5. **The boatmen camped away from the water** (`Camps/CampRound11World.cs`, R11W-K2). They pitched where camps usually go and
   mended their boat only at water within 26 cells of their fire. On the player's own river map, of 701 points sampled where
   camps go (28 to 80 cells out), only 283 lie that near the river, so six camps in ten would never mend the boat, and the
   camp's words ("the boat drawn up on the bank") rarely came true. They now pitch by the nearest bank out past the colony's
   ground.
6. **The charcoal-burners felled as much with the colony's logs as without** (`CampRound11World.cs`, R11W-K5). The ask says the
   sixty logs mean "they need fell less of the land's wood"; their felling went on as before. They now fell none of the land's
   trees that day and the next. The ask is asked once a stay, so its mark carries no day: the day is kept among the camp's own
   marks the first hour after.
7. **A new store could go in a prison, a barn or the hall** (`Round11Events.cs`, R11C-E7). Any roofed room but a bedroom, a
   barracks, a sickroom or a prison cell was taken. That included a prison's barracks (haulers bringing weapons to prisoners),
   an Anomaly containment room, a barn, a dining room, a temple or a throne room. Only a storeroom, a workshop or factory, or a
   room with no other use is taken now; else, as before, the open ground beside the old store.
8. **The field's fence shut the herd in** (`Dilemmas/DilemmaWorkers_Round11Council.cs`, R11C-C9). The question comes when the
   colony's grazers are in a growing field, and the answer rings that field with a closed fence. Beasts still in it when the
   ring closed were shut in with the crops, and even roped they cannot cross a fence. The ring now has a gate on the side
   toward the colony (the game's fence gate) where the colony can build one, and the words say so.
9. **A butcher's spot moved out of the kitchen lost its orders** (`DilemmaWorkers_Round11Council.cs`, R11C-C7). A table moves
   by the game's own reinstalling, which keeps its bills. A spot cannot be reinstalled: a new one was marked as a blueprint and
   the old one taken down, and the butcher's orders went with the old one. A place with no work to build is now marked anew at
   once, as the game marks a spot, with the orders copied over as the game copies them. A table's earlier reinstall order is
   called off first, as the game's own order does.
10. **The carcass could be a Pokémon or a sacred animal** (`Round11Events.cs`, R11C-E1). Any dead animal of the size was taken,
    a PokéWorld creature or a beast a faith of the colony's holds sacred among them, and the butcher's order was offered for it.
    It is now only a beast the wild follows (no insect, dryad or thing of the dark), never a Pokémon or a sacred one, as the
    gods' Hunt chooses its kill.
11. **The faith's relic could be given away** (`DilemmaWorkers_Round11Council.cs`, R11C-C4 and C8). The finest piece in the stores
    (the gift for cool neighbours) and the spare arms (the gift to a people at peace, and the spare taken up in R11C-E8) could
    be a relic lying in a stockpile, and the finest piece a persona weapon. Neither is now.
12. **The spare could be one the colonist may not take up** (`Round11Events.cs`, R11C-E8). The best spare of the same kind was
    picked without asking the game whether that colonist may carry it (a people's, a role's or a body's own arms in the
    player's mods). The equipping job does not ask either. It is now only one `EquipmentUtility.CanEquip` allows.
13. **The rich field's trees** (`DilemmaWorkers_Round11Council.cs`, R11C-C1). The field on the rich ground takes in grown trees
    for the growers to clear, even while someone at home holds felling wrong, and could take in an anima or Gauranlen tree.
    Its trees are now taken in only where felling is not held wrong, as the firebreak and the jungle cut back leave theirs
    (review of rounds 8 to 10). It never takes a plant the game won't cut.
14. **The mowers could cut the anima grass** (`CampRound11World.cs`, R11W-K1). Their wild grass was any plant with nothing to
    harvest, so the anima grass round its tree and a Gauranlen tree's moss could go under their scythes. Never one the game
    won't cut now.

## Improvements

- **The berry-pickers camp by the bushes** (R11W-K4). Like the boatmen, they pitched where camps usually go. Their day's
  gathering reaches 26 cells from their camp, and they could end up picking other plants. They now pitch by the nearest wild
  berry bushes out past the colony's ground.
- **The butcher's order keeps the recipe's own fresh and rotten settings** (R11C-E1). The order for the one carcass narrowed
  its ingredients with the game's "disallow all", which also sets the recipe's special filters (fresh, rotten). It now narrows
  the kinds only, as the pet's grave does (`PlayOut/PlayPetGrave.cs`). Older bills built the same way (round 2's burning,
  round 3's meat, the variety rounds' cooking and crafting) are flagged for the lead, not changed here.

## Looked at and left

- **Stone walls over wooden ones** (R11C-C2, E4). The game's own replacing places a wall blueprint of the colony's blocks over
  a wooden wall, and its builders take the old one down. The answer is greyed unless the game takes the blueprint there
  (`CanPlaceBlueprintAt`), so where the game won't replace, nothing is promised. Left.
- **The cache's goods lie there as the two set out** (R11C-E2). The goods are set down at the named place when the answer is
  given, and A and B walk out to it (25 to 50 cells, under an hour). The letter says the goods lie where the prisoner said.
  Left.
- **The prisoner let go from the cell** (R11C-E2). The game's own release, as the ransoms' fallback uses it; the released walk
  out through the colony's doors. Left.
- **The fence gate lets the herd out only with the game's handlers** (R11C-C9). A beast shut in is led out by a handler to a
  pen. Without a pen the game does not move roaming animals, so a beast inside stays until the player sees to it. Left.
- **The burners' first hour of a new day** (R11W-K5). The camp's hour runs just before its new day is counted, so in the first
  hour of the day after the logs came the burners may still fell one tree. Left.
- **The eggs kept forbidden** (R11C-E6). Kept eggs that spoil (the night's cold) stay forbidden where they lie, as the game
  leaves any forbidden thing. Left.
- **A new weapon made by anyone** (R11C-E8). The order at the bench is not held to B, the colony's best crafter, so another may
  make it; the words say B is to make it. A small thing; left.
- **The far errands' goods** (the round's own fix in `World/FarErrands.cs`). The beat's goods are kept on the event as the
  colonist sets out, saved with it, and the event waits for the colonist (`FarErrandMath.HoldsEnd`), so they come home with
  them. Sound.
- **The fever errand** (R11W-W4). The fever is a bad world event of kind "sickness", so its town counts as sick
  (`SickHome.TownSickness`): the card names the risk and the shared budget rolls it at the homecoming. Sound.

## The triggers on the player's save

Read with Python from `Eastern Menistan.rws` (a hot jungle with a river, day 25). The builders' measures hold. The river comes
within about 40 cells of the colony and runs 6,818 cells of shallow and chest-deep moving water; the boatmen fit and now pitch
by it. Eleven dead animals lie on the map. Within 45 cells of the colony's middle lie a rotting tapir (37 cells), which the
carcass event would find, and a PokéWorld Snom (38), too small and now left out in any case; three Odyssey wasp drones lie
just beyond (46 to 48). Four ripe wild healroot grow, the nearest 80 cells out; the herbs' event needs two within 90, so it
does not come now. The stores are 12 of 37 cells full, with three dumping stockpiles beside them: a dragged carcass now stays
out of those.

## Each piece

Checked for every piece: its trigger against the map and the land, its answers' effects against their words, where it plays
out and who goes (never anyone drafted, in a break, downed or on the player's order), the later rules (the gods unseen, harm
only through the shared budget, the colony is the family, every age, the full mod pool, Quiet Wonders where something shows,
one-sentence spoken lines, no countdowns, small moods), what it leaves on the map, and whether it can stall.

### World events (R11W-W1 to W6)

| Piece | Found | Changed |
|---|---|---|
| W1 the herb year | sound: medicine of their age at the gate, the gardens' herbs home with the grower | - |
| W2 the lambing | sound: young of a fold's kind that can live there now, handed over beside the herder (or the colonist home), the colony's | - |
| W3 the grass fire | sound: hay carried out and paid for, the firebreak a far errand, the fields' ending by the colony's help | - |
| W4 the fever season | sound: the sick town's risk named and rolled by the shared budget | - |
| W5 the low water | sound: a friendly town in reach on its own water ([river], [lake], [coast] from the tile's rivers, coast and mutators) | - |
| W6 the great clearing | sound: logs at the gate, the felling a far errand with a cart of logs after | - |

### Camps (R11W-K1 to K5)

| Piece | Found | Changed |
|---|---|---|
| K1 hay-mowers | could cut the anima grass | never a plant the game won't cut (fix 14) |
| K2 boatmen | camped away from the water | pitched by the bank (fix 5) |
| K3 honey-hunters | sound: a grown wild tree clear of the colony, smoke up its trunk, the mods' honey | - |
| K4 berry-pickers | camped where camps usually go | pitched by the bushes (improvement) |
| K5 charcoal-burners | felled as before with the colony's logs | none felled that day and the next (fix 6) |

### Missions and encounters (R11W-M1 to M4, X1 to X4)

| Piece | Found | Changed |
|---|---|---|
| M1 diggers for the silted well, M2 hands for the haymaking | sound: the frame's hands by caravan | - |
| M3 their wool kept, M4 drink for their harvest-home | sound: the frames' keeping and delivery | - |
| X1 meat kept in the heat, X3 stone that rings true, X4 dry tinder in the wet | sound: a lesson in what is shown | - |
| X2 tracks in the grass | sound: the walk out along the trails | - |

### Council's questions (R11C-C1 to C10)

| Piece | Found | Changed |
|---|---|---|
| C1 the rich ground | trees taken in where felling is held wrong; a special tree could be | trees only where felling is allowed (fix 13) |
| C2 wood or stone | sound: the game's replacing, greyed where it won't | - |
| C3 the growers' winter | sound | - |
| C4 a gift for cool neighbours | the finest piece could be a relic or a persona weapon | neither (fix 11) |
| C5 the path to the fields, C6 the rough stone | sound: floor blueprints, smoothing marked | - |
| C7 the butcher's block | a spot lost its orders | moved at once with its orders (fix 9) |
| C8 the spare arms | could give away a relic | never (fix 11) |
| C9 the herd in the crops | the fence shut the herd in | a gate toward the colony (fix 8) |
| C10 sent for it | sound: their courier brings it, paid or as a favour | - |

### Events on the map (R11C-E1 to E8)

| Piece | Found | Changed |
|---|---|---|
| E1 a carcass near the colony | carried back in once dragged out; could be a Pokémon or a sacred animal | left forbidden out there (fix 4), only the wild's beasts (fix 10), the order's special filters kept |
| E2 a prisoner's bargain | sound (the goods laid as they set out; left, above) | - |
| E3 wild healing herbs | the bed planted beside its field or not at all; "saplings" | planted in its field, its own words (fix 3) |
| E4 rot in the timbers | never mended | told as damage (fix 2) |
| E5 a mild day in winter | sound: a work party out, or the game's own hunting through the shared budget | - |
| E6 eggs that could hatch | sound: kept forbidden where they lie, or sold from the stores by courier | - |
| E7 the stores are full | the clear-out burned any clothes; a new store anywhere | worn-out only (fix 1), storerooms and workshops (fix 7) |
| E8 a weapon worn thin | a spare the colonist may not take up | the game asked (fix 12) |

## Not tried in the game

All of this was read, built and checked by the build, the def validator, the tests and the audits, not in a running game.
Worth a look:

- The clear-out's bill at the crematorium: only the worn-out clothes go on the fire.
- The rot's walls showing in the repair work.
- The bed of healroot going into its own field, and the message naming it.
- A dragged carcass staying out on the land.
- The boatmen's camp by the river, and their mending at the bank.
- The charcoal-burners not felling after the logs come.
- The fence gate on the side toward the colony.
- A butcher spot moved out of the kitchen with its orders.

## Mods that would help

None of the fixes needs a mod. From `docs/player-mods`, subscribed and not enabled: **Gerrymon's Misc Props: Fences**
(https://steamcommunity.com/sharedfiles/filedetails/?id=3797400517; 1.6 and 1.7) has more fences and gates. The field's fence
and gate are the game's own by name, so Rimfolk would need a line to pick its pieces.
