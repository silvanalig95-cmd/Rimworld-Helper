# Content round 10: the peoples and the region (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens"; earlier, more content in the existing categories, "except maybe decrees, since too many makes it confusing".
This is the round's part for the peoples and the region (prefix `R10P`): ten peoples' events, the hamlet's harvest by its land,
three new fortunes of the region and two new feast contests. Everything sits in a frame that exists: the peoples' events'
visitors at the gate and their answers made of the frame's own effects, the hamlet's harvest carter, the world events that move
the region's fortunes and prices, and the feasts' contests. No new system, window, setting, saved collection or `Sched` offset,
and no decree.

## What there was, counted

The peoples' events per people, from `python3 Tools/peoples_impact_audit.py --print peoples` on 2 December 2026, before the
round (the shared events between two peoples counted for both):

| People | Events before | After |
|---|---|---|
| the road league (traders), the herding folk (herders), the pilgrim fellowship (pilgrims), the Choir of the Spire (listeners) | 7 each | 8 each |
| the hospitaller order (healers), the learned society (scholars), the Stormglass Conclave (seers), the Kiln Guild (artisans), the Signal Line (linesmen), the Hollow Fleet (crew) | 8 each | 9 each |
| the other thirteen | 9 or 10 | unchanged |

So the ten events go one each to the ten peoples with the fewest. All peoples' events: 170 before, 180 after; answers 510 before,
540 after, every one with a game effect or a play-out but the one empty answer of before (none of the round's thin or empty).

## The rules on every item

- **On the map, with a real effect.** Every answer but the refusal sets something going that the player sees: someone of the
  colony walking out to the visitor, working at the gate or at a bench, a lesson at the visitor's side, goods carried out and
  handed over, the visitor's own work among the colony's beasts, a work party, a vigil, an evening of music with the guests.
  An answer that sends someone for their skill trains it. `python3 Tools/peoples_impact_audit.py`: the ten each with three
  answers, all with a game effect, none thin or empty; `Tools/impact_audit.py --filter R10P`: no answer flavour-only, thin or
  empty (the only ones the balance measure marks dominated are two plain refusals); `Tools/world_impact_audit.py`: the three
  world events' only flavour answers are their refusals; `Tools/playout_audit.py`: no candidates.
- **Never one held.** Whom an event asks for is the colony's best at the work among those up and free, never one drafted, in a
  break, down or on the player's own order (`PeoplesReview.Held`); the feast contests the same (`R10PFeasts.Free`).
- **Their own age and ways.** Every peoples' event is told in its people's own age, a text for each of `[age0]` to `[age3]`
  (`PeopleEvents.AgeTags`), and takes the form of it: a cart's axle or a truck's half-shaft, herbs or a vet's bag, a hide bundle
  or a sealed case, knotted cords or a data slate, a runner from fire to fire or a message on the wire. The world events in their
  people's age's form (`[theirTribal]` to `[theirSpacer]`).
- **The full mod pool.** The hamlet's crops from Vanilla Plants Expanded and its More, Vanilla Cooking Expanded's sushi, Vanilla
  Exploration's dates and Medieval 2's grapes, the game's own last; the clip's wool from the shearable beasts that live on their
  land (a Megafauna mammoth, Vanilla Animals Expanded's camel, the game's alpaca or bison); the wolves' pelts the leather of the
  land's own predator; the Fleet's rations Vanilla Cooking Expanded's canned meat or the game's survival packs and pemmican.
  The land's beasts are read through Rimfolk's own `BiomeAnimals`, as every other reading of them is.
  Everything by name and softly, checked against `docs/player-mods` active rows; `poolcheck` OK.
- **No hurt.** Nobody is hurt by the round's own doing: no harm roll, no fight. The feast contests are the game's own cutting,
  shearing and milking. The far errand of the wolves at the folds carries the frame's own road (the frame's words say so).
- **Quiet Wonders.** Where a tree comes down in the felling, Quiet Wonders' leaves and earth torn up at its foot
  (`QWSweep.Felled`), the game's dust without it. The rest is the frame's own play-outs and their effects, and the feasts' own
  sparkles round the winner (`QWDiplomacy.Won`).
- **Words.** Event cards, the contests' words and messages plain; the world events in their flavour style; the visitors' and the
  winners' lines one sentence each; no countdown, no em dash, no exclamation mark. No god named or meant; nothing read by kin.

## The ten peoples' events

`Defs/IncidentDefs/Rimfolk_Round10_Peoples.xml`, workers in `Source/ColonyCouncil/Peoples/Round10/R10PPeoples.cs` (one base,
`HappeningWorker_R10P`). Each comes from a people of its calling at peace with the colony, its visitor waiting at the gate for the
answer, and gives three answers, the last sending them on.

- **The broken axle** (the road league; `Rimfolk_Evt_R10P_BrokenAxle`; when the colony has a crafter and 25 wood, or 20 steel for
  an industrial league): the colony's crafter carries the wood or steel out to the gate and makes the new part there (Crafting),
  and the carter pays 60 to 110 silver; or the colony sells them the material at a share of the fee; or sends them on.
- **The herders' beast-doctor** (the herding folk; `Rimfolk_Evt_R10P_BeastDoctor`; when the colony's animals are hurt or sick):
  the herder goes round the colony's hurt and sick animals with their own medicine (the callers' vet rounds), eats a meal at
  the gate and leaves two herbs or medicines; or the colony's handler goes round at their side and learns (Animals).
- **The relic at rest** (the pilgrim fellowship; `Rimfolk_Evt_R10P_RelicRest`): the keeper and two bearers sleep by the colony's
  wall with a meal each, and a few of the colony sit the vigil by the relic with them after dark; or bread for the bearers and on
  before dark; or the gate stays shut.
- **An evening of the colony's music** (the Choir of the Spire; `Rimfolk_Evt_R10P_ChoirMusic`; when the colony has an artist):
  the colony gathers for its artist's music in the evening with the Choir as its guests, who pay 80 to 150 silver (Artistic);
  or the artist sits down with the cantor at the gate and sings for them, for half.
- **The clean ward** (the hospitaller order; `Rimfolk_Evt_R10P_CleanWard`; when a room with a medical bed is dirty): a work party
  cleans up the filth about the colony and its doctor learns at the hospitaller's side how the order keeps a ward (Medicine);
  or thirty cloth is carried out for the order's wards and the hospitaller leaves two medicines.
- **An afternoon at the bench** (the learned society; `Rimfolk_Evt_R10P_BenchNotes`; when the colony has a research bench and a
  project): the researcher works through the fellow's notes at the colony's bench and the project moves on (Intellectual); or
  copies out the colony's own notes at the bench, paid 50 to 90 silver.
- **The storm vial** (the Stormglass Conclave; `Rimfolk_Evt_R10P_StormVial`; while it rains or snows): the colony's best mind
  learns the glass at the storm-walker's side while the vial is filled at the gate (Intellectual); or sits down with them and
  writes out the colony's weather for the towers, paid 40 to 80 silver.
- **Work said plainly** (the Kiln Guild; `Rimfolk_Evt_R10P_PlainWord`; when three or more of the colony's buildings are below four
  fifths of their hit points): a work party mends the damaged buildings and the builder learns at the journeyman's side
  (Construction); or the journeyman is paid 40 to 70 silver for an afternoon teaching the guild's way with tools (Crafting).
- **A letter on the line** (the Signal Line; `Rimfolk_Evt_R10P_LineLetter`; when a people at peace isn't on good terms with the
  colony, goodwill below 25): the colony's best talker sits down with the operator and sends that people a short message at once,
  40 to 80 silver (their goodwill +6); or writes a long letter that goes with the rest for half (+4, more Social).
- **Ship's rations for fresh food** (the Hollow Fleet; `Rimfolk_Evt_R10P_ShipRations`; when the colony has sixty raw food): sixty
  raw food is carried out and weighed, and the quartermaster sets down the ship's rations of their age at a third over its worth;
  or the food is given (goodwill +7).

## The region

### The hamlet's harvest by its land

`Source/ColonyCouncil/World/Region/R10PRegion.cs` (`R10PRegion.HarvestCrop`), called from `HamletLife.Harvest`; rules in
`R10PMath` (`LandOf`, `Crops`, `CropIndex`). The hamlet's carter brings a crop that grows on the hamlet's own land: cold land
(below 6 °C) beets, cabbages, oats, buckwheat, radishes, carrots, brussels sprouts, else potatoes; hot and dry land (14 °C or
more, under 600 mm) dates, chickpeas, olives, peanuts, okra, peppers, eggplants, else corn; hot and wet land (20 °C or more,
1,400 mm or more) cassava, taro, sweet potatoes, soybeans, water chestnuts, lotus seeds, watercress, else rice; the rest peas,
onions, garlic, pumpkins, lettuce, green beans, tomatoes, grapes, sunflower seeds, else corn. A crop counts only when a plant the
colony could sow yields it (read in the game); the same crop all year, turning round the land's crops from year to year; the
game's old three as the last fallback. The carter's message and the hamlet's history name the crop as before.

### Three new fortunes of the region

`Defs/WorldSituationDefs/Rimfolk_Round10_Region.xml`, workers in `R10PRegion.cs` (on `SituationWorker_Variety`); each moves
its people's towns' fortunes (the def's prosperity, `RegionFortunes`) and their traders' prices (`RegionPricesMath`: wolves in
`Lacks`, the two good years in a new `Plenty` beside the bumper harvest), and shows at the gate.

- **Wolves at the folds** (`Rimfolk_WS_R10P_Wolves`; fall and winter; fortune -3; wool and leather dear at their towns; a hamlet
  it reaches needs food): the land's own predator (the biggest likely hunter of their town's land, a mod's too) is taking a
  friendly town's folds. A herder at the gate asks for the colony's best shot to sit up over the folds for three nights (the far
  errand: Shooting, goodwill); later their hunters bring that predator's own leather to sell at the gate.
- **A good clip** (`Rimfolk_WS_R10P_GoodClip`; spring and summer; fortune +3; cloth and leather cheap at their towns): their
  flocks gave more wool than in years. Carters sell that beast's wool at the gate under its worth; a spinner shows the colony's
  crafter their way with it (Crafting).
- **A new seam** (`Rimfolk_WS_R10P_NewSeam`; fortune +4; steel cheap at their towns): their miners struck a new seam. Their
  smiths sell its steel (plasteel for a spacer people) at the gate under its worth; their foreman shows the colony's miner how
  they work it (Mining).

## The feasts' two new contests

`ContestKind.Felling` and `ContestKind.Shearing` (appended after the singing, so a save's list keeps its order), played in the
feast's contests' frame (`FeastContests.cs`: who, why not, the start, the look, the end, letting go), their own part in
`Source/ColonyCouncil/Diplomacy/R10PFeasts.cs`. Each contest's winner is written as the frame's are (renown, history, Quiet
Wonders' sparkles) and counts toward the feast's champion, who takes the feast's prize.

- **The felling** (out of doors): up to three woodcutters a side each go to a grown tree near the gate (ordinary timber nobody
  has marked, outside the home area and any zone) and fell it with the game's own cutting, then the next; the most trees felled
  wins, the first to fell one of equal counts. The logs are the colony's (those a guest cut are let go to it). Never one whose
  faith forbids cutting trees.
- **The shearing and milking** (wherever the beasts are): up to two a side shear or milk the colony's beasts that are ready, one
  after another, with the game's own work; the most beasts done wins. The wool and the milk are the colony's. Never one whose
  faith forbids animal products.

## Files

- New: `Defs/IncidentDefs/Rimfolk_Round10_Peoples.xml`, `Defs/WorldSituationDefs/Rimfolk_Round10_Region.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round10_Feasts_Lines.xml`, `Languages/English/Keyed/Rimfolk_Round10_Peoples.xml` (the contests'
  words, built from their names by the feasts' frame, and the hamlet's line), `Source/ColonyCouncil/Peoples/Round10/R10PPeoples.cs`,
  `Source/ColonyCouncil/Peoples/Round10/R10PMath.cs` (linked in the tests), `Source/ColonyCouncil/World/Region/R10PRegion.cs`,
  `Source/ColonyCouncil/Diplomacy/R10PFeasts.cs`, `Tools/Tests/Round10PeoplesTests.cs`, this page.
- Shared files touched: `Source/ColonyCouncil/Diplomacy/FeastMath.cs` (the two contests, their hours, the shearing indoors),
  `Source/ColonyCouncil/Diplomacy/FeastContests.cs` (the two contests' cases), `Source/ColonyCouncil/World/Region/HamletLife.cs`
  (the crop by its land), `HamletMath.cs` (the wolves' need), `RegionPricesMath.cs` (the wolves, and the good years' `Plenty`),
  `Tools/peoples_impact_audit.py` (reads the content rounds' peoples' files too), `Tools/Tests/FeastTests.cs`, `RenownTests.cs`
  and `RegionYearsTests.cs` (their lists raised, the round's words read too), `Tools/Tests/FarErrandTests.cs` (the wolves' shot
  among the world events' answers that send a colonist away), `Tools/Tests/Program.cs` (one line),
  `Tools/Tests/Tests.csproj` (one link). No `Sched` offset, no saved collection, no Almanac keyword changed.

## Not tried in the game

None of it has run in the game; every static check and test passed. Worth watching in play:
- The ten events' casting on a real map: the dirty ward read from the room's cleanliness, the storm read from the weather, the
  worn buildings below four fifths, the people the colony isn't on good terms with; the visitors' kinds of each people.
- The herder's vet rounds and the handler's lesson following them round; the vigil by the relic with the bearers sleeping by the
  wall; the Choir as guests at the evening's music; the lessons at a visitor's side at the gate.
- The hamlet's crop: that the mods' crops are found as sown plants (Vanilla Plants Expanded and More, Vanilla Cooking Expanded's
  soybeans, Vanilla Exploration's dates, Medieval 2's grapes) and the carter's message naming them.
- The wolves' predator and the clip's wool read from their town's land, and the pelts' leather.
- The felling: guests cutting with the game's plain cutting job, the logs a guest cut let go to the colony; the shearing and
  milking by guests on the colony's beasts (the game's own gathering job for someone not of the colony), and their wool and milk.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

Nothing here needs a mod the player hasn't enabled; the round draws on what is on (Vanilla Plants Expanded and More, Vanilla
Cooking Expanded, Vanilla Exploration, Medieval 2, Megafauna, Vanilla Animals Expanded, Quiet Wonders). Of the subscribed mods that
are off, **Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6
and 1.7, kept up) has sheep and other farm beasts of its own, which would give the colony more beasts to shear and milk at the
feast; the clip reads only beasts that live wild on the land, so it would not change the clip.
