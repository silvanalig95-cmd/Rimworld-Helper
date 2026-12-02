# Review of the things and buildings (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", and their standing request for
reviews: "testing whether everything works properly as intended, whether it actually has also impacts on the game ...
whether ... existing content ... can be just further enhanced". This part read, for the first time as a whole, every thing
Rimfolk adds to the game: its buildings, items, meals, the god's light, its flecks and effecter, its recipes, work givers
and jobs, with their textures, the code that makes and places them, their comps, and their words.

The fixed rules are kept by `Tools/Tests/ReviewThingsBuildingsTests.cs`.

## What Rimfolk adds

Twelve buildings, fifteen items, three meals, one ethereal thing (the light that moves with a shown god), three flecks and
one effecter, seven recipes, four work givers and 483 jobs. Rimfolk adds no apparel, weapon, plant, terrain or research
project of its own, and none of its items gives a hediff when used or eaten (the relics and keepsakes work through their
comps and the places they lie). Only one building is built by hand, the mailbag at the gate, a spot with no work, cost or
research, the same in every age. Every other building is set on the map by the code of the event or storyline it belongs
to: a people's mast, tower, rod, bell-post, shrine or boat's hull, the founder's grave marker. Those that stay with the
colony are the colony's from the moment they are set; those of a visiting crew go with the crew.

## How it was measured

`Tools/things_audit.py` reads every def of these kinds with its parents (Rimfolk's own, and what the game's `BuildingBase`,
`MealCooked` and `CookMealBase` give) and checks that each can be used: every texture path is a file under `Textures/`
(Graphic_Multi's sides, a folder for the random and stacked graphics); a building is a building to the game and can be
selected, comes onto the map (a designation menu the game has, or Rimfolk's code naming it), has research or none on
purpose, materials and hit points, beauty and flammability in the range of the game's own; anything that can be packed up
or stored names a thing category of the base game; an item has a value, a mass and a stack limit and is made by some code;
a recipe's bench (or race), ingredients, products, research and skill are there; a work giver's and a job's class is in
the code, its work type the game's, every job started somewhere (or kept on purpose for older saves, `Rimfolk_Retired.xml`);
every fleck and effecter used. "There" means Rimfolk's own defs, the base game (the catalogue's `ludeon.rimworld` rows in
`docs/player-mods/defs.tsv.gz`) or a DLC behind its MayRequire; none of these things needs another mod's def.

    python3 Tools/things_audit.py                    # the counts and every problem; exits 1 on a problem
    python3 Tools/things_audit.py --print things     # or recipes, givers, jobs, effects
    python3 Tools/things_audit.py --warnings LOG     # the DefValidator's output sorted
    python3 Tools/things_audit.py --write            # the table below

The comps and classes were read by hand (`TrustCrate`, `Building_Mailbag`, `GodLight`, `CompRelayMast`, `CompSaintRelic`,
`CompGodKeepsake`), with every place the code makes, places, moves, keeps and takes away each thing, and
`Tools/perf_audit.py` for what they cost: the dearest of them, the relay mast's line on its card, is 112th on the list at
about 0.1 million a game hour (the top of the list is in the billions), the mailbag's buttons 133rd. None ticks more often
than every 250 ticks (the mast's weather and the god's light, both rare; the god's light is moved by its god every 15 ticks
while it walks). Every reference the code keeps to one of these things is a saved reference to a thing the map saves, or
not saved at all (the god's light); a destroyed one is saved as nothing, and every reader checks for that.

## The DefValidator's warnings, sorted

The validator warns at every reference it can't place in Rimfolk's own defs or the game's DefOf classes. Sorted against
the catalogue with the MayRequire over each (`--warnings`):

| Warnings | What they are |
|---|---|
| 2,047 | a def of the base game |
| 493 | not a reference: a value type the validator doesn't read (ranges, curve points, vectors), or another mod's def type behind its MayRequire |
| 309 | a DLC's def behind its MayRequire |
| 306 | Rimfolk's own def, in a list the game reads with its own loader (a faction's pawn kinds, a recipe's products) that the validator can't follow |
| 289 | another mod's def behind its MayRequire |
| 4 | **a real problem**: another mod's def with no MayRequire |

The four were one fault: the relay mast, the flag tower, the bell-post and the stormglass rod were stored under
`BuildingsMisc`, which is not the base game's but Minify Everything's. The player has that mod, so it worked for them;
without it the game would have said it couldn't find the category for each. They are now under the base game's
`BuildingsSpecial`. No reference to a DLC's def lacks its MayRequire, and no name is unknown to the catalogue. After the
fix the validator gives 3,444 warnings, none of them a problem.

## What was found and changed

- **The Signal Line's tower and the Stormglass Conclave's glass mast weren't buildings to the game.** Both were written
  without the game's `BuildingBase`, so they had no category and couldn't be selected: a crew's tower or mast stood on the
  map, the news pointed at it, and clicking it did nothing. Both are now buildings like the rest (`ParentName="BuildingBase"`):
  selected and their card read, as the Line's relay mast always was.
- **A people's mast, tower or rod could be claimed and carried off.** The relay mast and the flag tower, the crews' tower
  and glass mast and the Conclave's rod were claimable, as every building is by default. The Signal Line's towns have a
  relay mast, and a crew's masts and rods are their people's: a mast in a Line town the colony attacked, or a crew's after
  it turned on the colony, could be claimed, packed up and set at home, giving the colony the Line's letters and warnings
  without the Line ever raising one ("Only the Line raises one"). None of the five can be claimed now. The colony's own are
  set as the colony's when they are raised, and a crew's mast the colony keeps is handed over at the crew's leave, so
  neither needs a claim.
- **Four buildings were stored under another mod's category** (above).
- **The appendix operation was offered on the baseliner only.** Rimfolk's appendicitis comes to any colonist, and its
  letter says any doctor can take the appendix out; the operation named only `Human`, so a creepjoiner of Anomaly's or a
  colonist of another mod's people could only be tended through it. At startup it is now offered on every humanlike race
  the game removes body parts from, read from the race's own list and the operation's (never through the race's cached
  list of all its operations, which another mod may still be adding to).
- **Quiet Wonders at three buildings' moments.** The old shrine's blessing ("set the last stone and lit the lamp") showed the
  game's lightning glow only: now Quiet Wonders' dust round the stones and the lamp's light on the capstone, with the game's
  glow where it is off. The Conclave's rod taking a strike showed the game's bolt only: now the glass at its foot clouds
  with Quiet Wonders' spark and the vial's pale glow at every strike, not only the one told in the news.
  A wooden flag tower raised by the Line or its crew threw sparks like the steel mast; it raises dust round its foot now
  (the game's dust puff where Quiet Wonders is off), and only the steel mast throws sparks. The sweep's notes
  (`docs/quiet-wonders-sweep.md`) and its test count the three places.
- **Words.** The old shrine's card ("Out in the weather it wears; let fall to ruin, the fellowship mourns it") and its
  Almanac line say it plainly now; the saint's relic's card named "a worn token, whatever the colony keeps such things in"
  and now names what its card shows in every age: a lock of hair or a small bone in a box or under glass, or a recording of
  their voice.

Left as they are, on purpose:
- The boat-builders' hull is drawn across about three cells but stands on one: the bank's cell picker checks one cell, and
  a hull three cells long set by `GenSpawn` would clear whatever stood in the other two.
- The relay mast, the flag tower, the bell-post and the stormglass rod can be packed up and moved, as their cards say. A
  rod or mast packed away isn't counted as standing, so its people may come to set another; the second does no harm.
- The founder's grave marker takes almost no work to take down: taking it down is the slight its storyline answers.
- The god's light is the game's own glower moved with its god; nothing of it is saved.
- The jobs are many (483) because each people's and each event's work has its own report on the pawn's card; every one has
  its driver and its report and is started by the code.

## Every age

The one building every colony has, the mailbag, is a post and a bag, the same in every age, at no cost and with no research.
The Signal Line's mast is a steel lattice mast from a Line of the industrial age on, and a wooden flag tower from a Line of
the tribal or medieval age (its crew's tower the same). The vegetarian, carnivore and fungus simple meals are cooked at
every stove or fire that cooks the game's simple meal, the tribal campfire among them. The appendix operation takes herbal
medicine as well as any other. The quest items come in the asking people's age (a message stick, a sealed letter, a
dispatch case; a painted hide, a family book, a photo album), and the saint's relic in the colony's.

## Not tried in the game

The tower and the glass mast as selected buildings (their card, the news's pointer); claiming a crew's or a Line town's
mast refused; the appendix operation on a creepjoiner; the shrine's lamp, the rod's glass and the flag tower's dust with
Quiet Wonders on and off.

## Mods that would help

Rimfolk's buildings have their own pictures (`Tools/make_*.py`); among the mods the player has subscribed to but not enabled
(`docs/player-mods/mods.tsv`), these have pictures that would suit them:
- Outland - Furniture & Decor (https://steamcommunity.com/sharedfiles/filedetails/?id=2897435739; 1.4 to 1.7, kept up): a
  gravestone and oil lanterns that would read well as the founder's grave marker and the old shrine's lamp.
- Sense Of Depth For Tall Buildings (https://steamcommunity.com/sharedfiles/filedetails/?id=3246956515; 1.5 and 1.6, not
  yet 1.7): draws tall buildings with depth, which would suit the relay mast and the flag and signal towers.
- Medieval Overhaul (https://steamcommunity.com/sharedfiles/filedetails/?id=3219596926; 1.4 to 1.6, not yet 1.7): a
  reliquary, posts and lamp posts for the saint's relic and the mailbag's post. Off in the player's list now.

## Shared files touched

- `Tools/Tests/Program.cs`: one line before the last.
- `Tools/Tests/QWSweepTests.cs`: the counts of four of the sweep's files and their totals, and the shrine's glow taken off
  its kept list; `docs/quiet-wonders-sweep.md`: three rows, the shrine's kept note taken out.
- The defs: values and paths only (a parent, a thing category, `claimable`, two descriptions and the Almanac's line).

<!-- things_audit: begin -->

Measured by `python3 Tools/things_audit.py --write`; the jobs are counted, not listed (`--print jobs`).

Rimfolk's things: 12 buildings, 1 effecter, 1 ethereal, 3 flecks, 15 items, 483 jobs, 3 meals, 7 recipes, 4 work givers.
Of the game's other kinds Rimfolk adds no apparel, weapon, plant, terrain or research project of its own.
Hediffs its items give when used or eaten: none.
With a problem: none.

| Def | Kind | Status | Changed in this review |
|---|---|---|---|
| `Rimfolk_BellPost` | building | works: set by Rimfolk's code | stored under the base game's special buildings (BuildingsMisc is Minify Everything's) |
| `Rimfolk_BoatHull_1` | building | works: set by Rimfolk's code |  |
| `Rimfolk_BoatHull_2` | building | works: set by Rimfolk's code |  |
| `Rimfolk_BoatHull_3` | building | works: set by Rimfolk's code |  |
| `Rimfolk_FounderGrave` | building | works: set by Rimfolk's code |  |
| `Rimfolk_Mailbag` | building | works: built (Misc, no research) |  |
| `Rimfolk_OldShrine` | building | works: set by Rimfolk's code |  |
| `Rimfolk_PplR8_LineTower` | building | works: set by Rimfolk's code | stored under the base game's special buildings (BuildingsMisc is Minify Everything's); not claimable |
| `Rimfolk_RelayMast` | building | works: set by Rimfolk's code | stored under the base game's special buildings (BuildingsMisc is Minify Everything's); not claimable |
| `Rimfolk_SignalTower` | building | works: set by Rimfolk's code | now a building to the game (BuildingBase): selectable, so its card can be read; not claimable |
| `Rimfolk_StormglassMast` | building | works: set by Rimfolk's code | now a building to the game (BuildingBase): selectable, so its card can be read; not claimable |
| `Rimfolk_StormglassRod` | building | works: set by Rimfolk's code | stored under the base game's special buildings (BuildingsMisc is Minify Everything's); not claimable |
| `Rimfolk_Whittle` | effecter | works |  |
| `Rimfolk_GodLight` | ethereal | works |  |
| `Rimfolk_GodMote` | fleck | works |  |
| `Rimfolk_GodRays` | fleck | works |  |
| `Rimfolk_GodSpark` | fleck | works |  |
| `Rimfolk_GodKeepsake` | item | works |  |
| `Rimfolk_KeepsakeBook` | item | works |  |
| `Rimfolk_KeepsakeHide` | item | works |  |
| `Rimfolk_KeepsakePhotos` | item | works |  |
| `Rimfolk_PilgrimRelic` | item | works |  |
| `Rimfolk_PilgrimShell` | item | works |  |
| `Rimfolk_PilgrimToken` | item | works |  |
| `Rimfolk_QuestCache` | item | works |  |
| `Rimfolk_QuestDispatch` | item | works |  |
| `Rimfolk_QuestLetter` | item | works |  |
| `Rimfolk_QuestMessageStick` | item | works |  |
| `Rimfolk_SaintRelic` | item | works |  |
| `Rimfolk_StormVial` | item | works |  |
| `Rimfolk_TrustCrate` | item | works |  |
| `Rimfolk_VaultCase` | item | works |  |
| `Rimfolk_MealFungus` | meal | works |  |
| `Rimfolk_MealSimple_Meat` | meal | works |  |
| `Rimfolk_MealSimple_Veg` | meal | works |  |
| `Council_Surgery_RemoveAppendix` | recipe | works: an operation on the baseliner's body; other humanlike races are added in the code | offered on every humanlike race that has the game's own operations, not only the baseliner |
| `Rimfolk_CookFungusMeal` | recipe | works: at ElectricStove, FueledStove and every bench that cooks the simple meal (in the code) |  |
| `Rimfolk_CookFungusMealBulk` | recipe | works: at ElectricStove, FueledStove and every bench that cooks the simple meal (in the code) |  |
| `Rimfolk_CookMealSimpleBulk_Meat` | recipe | works: at ElectricStove, FueledStove and every bench that cooks the simple meal (in the code) |  |
| `Rimfolk_CookMealSimpleBulk_Veg` | recipe | works: at ElectricStove, FueledStove and every bench that cooks the simple meal (in the code) |  |
| `Rimfolk_CookMealSimple_Meat` | recipe | works: at ElectricStove, FueledStove and every bench that cooks the simple meal (in the code) |  |
| `Rimfolk_CookMealSimple_Veg` | recipe | works: at ElectricStove, FueledStove and every bench that cooks the simple meal (in the code) |  |
| `Rimfolk_HomeQ_CopyBook` | work giver | works: Research work, copy a visiting scholar's book |  |
| `Rimfolk_R10Q_CookDish` | work giver | works: Cooking work, cook a neighbour's dish |  |
| `Rimfolk_R10Q_MendWeapon` | work giver | works: Smithing work, mend a neighbour's weapon |  |
| `Rimfolk_R10Q_WatchMaster` | work giver | works: Art work, work beside a master carver |  |

Jobs: 483, driven by 184 classes of Rimfolk's; with a problem: 0.

<!-- things_audit: end -->
