# Review of the quests at home and the storylines

The player asked, on 28 November 2026: "regularly reviewing what you have already added to the games ... testing whether
everything works properly as intended, whether it actually has also impacts on the game and it's not just flavor, whether
... existing content ... can be just further enhanced", and on 2 December 2026: "do another large content expansion & review
& improvement". This part of the round reviewed what had never been reviewed: Rimfolk's single quests at home (three
rounds, 0.261.0, 0.263.0 and 0.267.0) and its twelve storylines (`Source/ColonyCouncil/Storylines/`, their flows in
`Flows/`, their defs in `Defs/MissionDefs/Rimfolk_Storyline_*.xml` and `Defs/StorylineDefs/`), with the quest code Rimfolk
keeps in `Story/` (`QuestPlaces*`, `QuestGuard*`). `docs/quests-proposals.md` says what each was meant to do. The missions
were reviewed in `docs/review-camps-world.md` and were left alone here.

The fixes are kept by `Tools/Tests/ReviewQuestsStorylinesTests.cs`.

## How it was checked

- **The frame**, read whole: `Storylines.cs` (the book, the hourly step, starting, a part's end, endings, waits),
  `StorylineParts.cs` (the part workers, the cards), `StorylineHost.cs`, `StorylineRound3.cs`, `StorylineMath.cs` and the
  flows. Each path a storyline can take was followed to its end: a part offered, taken on, turned down, failed; its people
  gone or at war; an ending that has to wait for a fight to pass; a save made and loaded in between.
- **Every part's `Check`**, read for an end on every path: each stage either moves on, ends the part, or has a time after
  which it does. A part that never ends holds the Quests tab and, since one mission runs at a time and a storyline's next
  part waits for none to be open, every other mission and storyline with it.
- **Harm**: every place a storyline or a quest at home brings a fight, an illness or a hurt, against the shared budget
  (`Harm.Roll`, and `HarmBook.Came` so the kind rests after it, as the budget's other kinds do).
- **The gods**: every place a storyline makes a god act, against `GodWill` (0.351.0: a god's doing comes as much as the god
  has a reason to).
- **Real effects**: each storyline's endings and card answers against what their words say: the factor's fee, share and debt
  paid and carried; the strayed herd's young, real animals of the herd's kind; the children joining or fetched; the relic's
  offerings and its keeper coming for it; the lent hand's wage and skill; the vault's favour (the missions' own deed); the
  founder's grave's yearly visits; the dreamer's moods and the colony's book; the raiders' price carried out. Nothing there
  promised more than it did.
- **The single quests at home** (Q1 to Q14: `Missions/Workers_MissionHome*.cs`, `HomeQuests*.cs`), read for stalls, harm and
  pay. They hold up but for fix 6: each stage has a time or a fallback, the outlaw and the night at the camp roll the shared
  budget and rest it after, and every pay is set down or carried in.
- **The player's newest save** (`Eastern Menistan.rws`, read as data): no storyline running or ended in it (the book is
  empty), no Rimfolk mission open; one game quest, the "ERR" one (below).

## Fixed

Most serious first.

1. **A storyline whose ending had to wait for a fight could fade into itself without end** (`Storylines.cs`,
   `StorylineFactor.cs`). An ending that brings people in waits while a fight is on (`End` puts it off three hours at a time,
   through `Wait`). Past twenty days of waiting, `Wait` fades the storyline; and the factor's fading itself waits for the
   fight to pass (she comes for her crates). So with a fight that wouldn't end (a long siege, a hostile that keeps near) the
   fading waited, was past twenty days at once, faded again, waited again, inside itself, until the game ran out of stack and
   closed. Now a fading that is itself waiting past those days closes without its scene (`StorylineMath.CloseWithoutScene`,
   `Storylines.Close`), and the factor's fading waits out a fight only so long: past it, what is left of hers stays with the
   colony and her record of the crates is closed, so the league's own crates in trust and a later factor can come again.
2. **A part could stay under way for good, holding every other mission back** (`Storylines.cs`, `StorylineBeast.cs`,
   `StorylineVault.cs`). The beast that turned and fled, or went off on its own, was waited on until it left the map; walled
   in (the beast's own first part asks the colony for walls), it couldn't, and its part never ended (and the next season a
   second beast would have been made beside it). The vault's sealed case waited on its card's answer with nothing to fall
   back on if the card were lost. The beast now ends its part a day past its time and stays on the land, calm, a wild animal
   of it, and the next season it turns on the colony again where it is, never a second one made (killed or tamed there in
   between, the storyline ends as a kill, the hunters honouring the colony); the vault's card falls to its default (kept
   sealed) after two hours without one, as every other part's card does. And the frame now ends any part still under way ten days past its own time (`StorylineMath.Overdue`), its own
   cleanup running (a colonist lent away comes home), so whatever a part waits on, it can never stall the Quests tab.
3. **Storyline fights outside the shared harm budget** (`StorylineBeast.cs`, `StorylineQuarrel.cs`, `StorylineRaiders.cs`,
   `StorylineVault.cs`). The beast coming down the valley, the biggest fight the storylines bring, never asked the budget; nor
   did the quarrel's fighters forcing their way in at the gate (a chance of their own). Round 3's raids and the machine in the
   case rolled the budget but never told it they came, so its storyline fights never rested after one. Now the beast's coming
   is one roll of `HarmKinds.StoryFight` (held back, it turns aside before it reaches the land and may come next season; the
   storyline doesn't start with the storylines' fights off), the gate is forced at the chance the budget gives (none with those
   fights off; the card's warning reads the same chance), and every one of them, the beast, the gate's fight, the raiders'
   raids and the machine, rests the kind after (`HarmBook.Came`).
4. **The dream's light came every time** (`StorylineDream.cs`, `Flows/DreamFlow.cs`). The watch at the dreamer's new place
   always ended in the god's sign. That is a god acting, and since 0.351.0 a god's doing comes as much as it wants to: now
   one roll with the god's will on it, at the moment the light would come (`GodWill.Roll`, `DreamFlow.SignChance`). Nothing
   coming, the watch is kept to its end, quiet (a new outcome with its letter, title, spoken line and World page words), and
   the dream comes back all the same, as after a watch nobody kept. The dreamer's own words ("says something will happen
   there") were already the dreamer's, so they stay.
5. **The town's sick still in bed when the part ended had nobody to send them home** (`StorylineSickness.cs`). Those still ill
   after nine days stayed the colony's guests, as the words say, but the part's end let go of them and nothing sent them home
   once well. They are now handed to the colony's beds for other peoples' sick and hurt (`World/Region/TakenIn.cs`): kept in a
   bed, carried there if they can't stand, home when well or after twenty days on their feet, their people remembering who
   tended them.
6. **Three quests at home could wait on a pack for good** (`Missions/Workers_MissionHome.cs`, `Workers_MissionHome2.cs`,
   `Workers_MissionHome5.cs`). The wounded messenger's letter (Q5), a keepsake found (Q9) and the cache from the old ruins
   (Q14) were collected only once set down; held in someone's pack (a hauling mod's inventory, an unload never finished),
   the quest waited without end, and with it every other mission. Now a day past the time their people came for it
   (`HomeQuestsMath.HeldTooLong`), it is taken from the pack and paid for at once, as each already did when nobody came.
7. **The quest guard read a shouted name as the grammar's mark** (`Story/QuestGuardMath.cs`). Any quest whose name began with
   the capitals "ERR" was withdrawn ("ERRANT KNIGHT", a mod's title in capitals). Now only "ERR" on its own at the start:
   alone, or followed by a colon, a space or a bracket, as the game's grammar writes it.

## The "ERR: Shelter for [lodgerIndef]" quest, and the guard

The player's save holds the quest the guard of 0.344.2 was made for: the game's own `Hospitality_Joiners`, offered for two
of A RimWorld of Magic's seers (the arcane fold, `Faction_55`, "Eaealium Nation"), named "ERR: Shelter for [lodgerIndef]"
with its texts "ERR: [Lodgers0_nameDef]". Read from the save and the game's own scripts (Royalty's
`Script_Hospitality_Root_Joiners.xml`):

- The quest's name rules give `lodgerIndef` only for an asker who is nobody, the asking people's leader, or one holding a
  royal title in it. Its asker (`QuestPart_AllowDecreesForLodger`'s `Thing_Human231505`) is none of these: a pawn of the
  arcane fold who is not its leader (`Thing_Human538` leads it) and holds no title. With no rule for `lodgerIndef`, the
  grammar gave up on the name, and on the description the same way.
- That asker is of Rimfolk's pawn kind `Rimfolk_Herders_Archer` (the herding folk's archer), yet in the arcane fold, and
  was made while the quest was (its id comes just before the two lodgers'). The game's `Util_DecideRandomAsker` makes a new
  asker only in its royal branch, for a people with royal titles; the arcane fold has none in its def, and a herders' archer
  is none of its kinds. So something gave that people a royal branch or changed the kind or faction of the pawn the game made.
- Rimfolk's quest code has no hand in it: nothing of Rimfolk patches the quest nodes, the asker's choice, the grammar or
  the pawn generator's request. Its patches near quests are the quest slot's weights and the site distance
  (`QuestPlacePatches.cs`); the two postfixes on the pawn generator (`Patch_ForeignPeoples`, `Patch_PeopleGifts`) only dress
  a pawn already made, each in its own try. Rimfolk's own missions in the Quests tab are named directly
  (`Missions.TryOfferAsQuest`), never through the grammar, so they can't come out "ERR". How an archer of the herding folk
  came to be in the arcane fold, and taken for its asker, is not settled from one save; the guard's log line names the
  quest's people's kinds, so if it comes back the cause can be followed from there.
- **The guard is right**: it runs on every quest added (`QuestManager.Add`), so a quest from any storyteller, Rimfolk's
  ways or another mod is looked at once its words are made and before the game's letter offers it; one not yet accepted is
  hidden (no letter) and ended without a letter, so the game lets its people go as it does any offer that ran out; one
  already under way is only noted. Its log line names the quest's root, its factions and its people's kinds, which is what
  showed the herders' archer here. Changed only as fix 6 says.

## Changed, beyond the fixes

- **Quiet Wonders where the storylines show something new on the map**: dust kicked up at the beast's feet as it comes onto
  the land (`QWSweep.Kick`, the game's own thick dust puff as the fallback), and the keeper's lamp lit where the pilgrims'
  relic is laid at the colony's shrine (`QWSweep.LanternLight`, the game's own small fire glow as the fallback: the pilgrims'
  own light, nothing that could be taken for a god's sign). The founder's grave already had its memory lights.
- **The beast's words follow what happened**: turned aside before it reached the land, stayed on the land after the fight,
  or left it; its next coming told as it is (after turning aside, or turning on the colony again from where it stayed).
- `DESIGN.md` notes the beast, the gate and the dream's watch as they now are; the harm budget's note on `StoryFight` names
  its users.

## Left, and why

- **The World page reads a storyline's present flags for every past part's words**: a beast that was tamed later can colour
  an earlier part's line. A small thing of the page's, not of what happens.
- **A beast that stays on the land at its last coming** gets the "it has moved on" ending letter while it is still there,
  calm. Rare (walled in, and the third time), and it is then only a wild animal of the land.
- **A first part that fails after its storyline is registered** (the strayed herd when none of its animals can be set down)
  leaves an offer without a letter; the missions' own rule ends it after four days, and the storyline with it.
- **A prisoner kept for a neighbour (Q1) taken along on one of the colony's caravans** keeps the quest waiting until the
  caravan is home: the player's own doing, and it resolves then.
- **The missions themselves** (`Missions/Missions.cs`, the delivery and hosting missions): reviewed before, and another part
  of this round adds to them now.

## What wasn't tried in the game

Everything here was read, built and checked by the tests; none of it was played. Worth a look in the game: the beast
storyline with the colony walled in (it should stop a day after it should have gone, stay calm, and come back from where it
is), the beast and the gate's fight with the everyday hurts turned down (they should come less, and not at all with them
off), a dream's watch (sometimes nothing comes), and the sickness's sick still in bed after its part (they should go home
when well).

## Mods that would help

From `docs/player-mods/mods.tsv`, subscribed but not enabled:

- **Dark Ages: Beasts and Monsters** (https://steamcommunity.com/sharedfiles/filedetails/?id=3472275628; lists 1.5, 1.6 and
  1.7): great beasts with their own graphics. The beast coming down the valley picks from the region's legends, the biggest
  animals loaded that could live here, so with it enabled its beasts would be among them, with nothing to change.
- **Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; 1.6 and 1.7): farm
  animals of the old ages; the strayed herd draws from every herd animal loaded that fits, so its kinds would join.
- **Dark Ages: Crypts and Tombs** (https://steamcommunity.com/sharedfiles/filedetails/?id=2963826335; up to 1.6 only, not
  1.7): tombs and grave pieces with their own graphics, for the founder's grave; it would need a soft reference to be used,
  and it isn't on the player's game version, so it can wait.
