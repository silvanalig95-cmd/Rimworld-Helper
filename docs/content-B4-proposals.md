# Content B4: world events, asked the four questions (proposal, 7 December 2026)

This is part of the content pass "B, the same pass over each kind" (`docs/HANDOFF.md`). It covers the world events
(`Defs/WorldSituationDefs/`, 127 defs in 40 files, and their workers in `Source/ColonyCouncil/World/`), the news that
reaches the colony from the world (the letters, the corner, the travellers' far news, the talk), the World events page
in the region window, the peoples' doings at world level (new heads, towns given up or grown, wars and truces between
peoples, the warlord's son), and how the times (`Defs/TimesDefs/Rimfolk_Times.xml`) touch the world events. It does not
repeat B1 (visitors and camps, the peoples' own events on the map), B2 (the colonists' lives) or B3 (the land and
weather). Nothing here is built, neither the rule fixes nor the proposals.

Each proposal deepens what is already there; none adds a new kind of event. Each one answers the four questions: what it
changes on the map, who reacts, what the player and the colonists can do with it, and what follows from it. The list is
ordered by how often the player would meet the thing, the most common first. The world events are one of the eight
parts kept in the flavour style (`CLAUDE.md`, "Plain, neutral text", the player's words of 20 November 2026), so new
letter text below takes that style; spoken lines stay one plain sentence. The questions for the player are at the end,
ready for the questions page.

## 1. Census

### How often world events come up

The numbers are per colony per year (a 60-day year, the default settings). The rhythm is in `World/WorldSituations.cs`;
the shares were counted from the defs' `weight`, leaving out the follow-ups (`after`), the ones started by code and the
ones the player's mod list switches off.

- **Every day, while one runs.** The next world event comes after `daysBetweenWorldSituations` (45 days) times 0.67 to
  1.33, divided by the storyteller way's factor, and a quarter later while one is running (`WorldSituations.cs:199-200`);
  never more than two at once (`MaxActive`, `:29`), never during a threat, while a question waits, or in the letters' gap
  (`:194`). That is about 1.33 a year, each lasting 10 to 20 days, so one runs about a third of the year. While it runs it
  has a line in the corner (`UI/WorldEventsCorner.cs`), it is the talk's "world's news" (`Social/Talk/TalkScene.cs:231`,
  the newest running event), it leans Rimfolk's and the game's events (`WorldSituations.cs:969-972`), and the region map
  marks its place. The outsiders' book looks at the wars between peoples every day (`Outsiders/OutsiderTalk.cs`,
  `LookWars`, into `OutsiderBook.wars`).
- **Two to four times in each world event.** Its beats: most have two to four. 112 of the 127 defs bring someone of the
  event's people to the gate (`VisitEffect_AtGate`, `Visitors/VisitEffects.cs:94`), 78 have the colony carry goods out
  to them, 34 send a colonist away (`WorldEffect_Away`, `World/FarErrands.cs:36`), 25 give a thought, 20 start a game
  incident. While a world event of their kind runs, 14 encounters of the region's hard times can come
  (`Defs/EncounterDefs/Rimfolk_Encounters_WorldTimes.xml`) and 7 council questions (`Rimfolk_Dilemmas_WorldHome.xml`,
  `Rimfolk_Dilemmas_WorldVariety.xml`, one in `Rimfolk_Round3_Council.xml`).
- **Beside the rhythm, a few times a year.** Started by code, each with its own limit: a new head 3 to 8 days after a
  succession or the claimants' end (`World/Region/NewHeads.cs`); the welcome of a new town nearby, at most once a year
  per home (`RegionWelcome`); a town given up at most once in 60 days within a home's reach, a ruin resettled once in 120,
  a town founded once in 90 (`RiseFall`, `GivenUp`); a grown town; the warlord's son (`WarlordSon`); a raid on a former
  town (`TownRaid`, weight 4, only with a former town). The follow-ups come 60 to 180 days after the event they follow,
  at most six waiting (`FollowUps.Daily`, `FollowUpsMath`). The land's climate starts its own (a year without a summer
  brings the cold year, a drought the drought, floods the flood, an extreme winter the hard winter,
  `Weather/LandClimate.cs:470-500`), and the omens of the Rise and Fall way (`Story/StoryComps.cs:400-470`).
- **After one ends.** 6 aftermath events (`Defs/IncidentDefs/Rimfolk_Events_Aftermath.xml`, base chance 0.8 to 1.2),
  only after the plague, the famine, the flood, the hard winter, the swarm, the drought and the great fire. The year
  letter lists the world events that ended that year and how (`World/YearLetter.cs:110`, `:207-210`). Travellers' far
  news tells at most two pieces a camp (`World/Region/FarNews.cs`).
- **Rarely.** A weight-1 world event is about 1.4% of the draws, so about once in 50 years by the draw alone (more often
  where its worker rules others out). Four never come in the player's game: the lords' progress
  (`Council_WS_LordsProgress`) and the clans gathering (`Council_WS_ClansGather`) need Outland or Medieval Total Rim
  factions, all off in the list; the war between neighbours (`Rimfolk_WS_NeighborsWar`) and the peace talks
  (`Council_WS_PeaceTalks`) are off with Factional War, which is on (`notWithMods`, `Rimfolk_WS_Variety3.xml:25-28`,
  `Council_WS_Powers.xml:475-478`). With the war go its encounter (two sides at one fire, `Rimfolk_EncWH_WarFire`) and
  its council question (`Rimfolk_Dilemmas_WorldHome.xml:98`).

### The groups as the code groups them

The groups are the code's own (`World/WorldEventsMath.cs`, by `kind`). "Drawn" counts the defs the rhythm draws in the
player's game; the year's share is of the drawn weight (69.35, the raid on a former town left out).

| Group | Kinds | Drawn (weight) | A year, roughly | Besides |
|---|---|---|---|---|
| Hardship | sickness, hunger, drought, fire, water, weather, winterkill, wolves, rats, minefall, lowwater, hearths, wells, dancing, scarcity, missing, seedcorn | 23 (14.80, 21%; 17 of them bad) | 0.28 | 3 follow-ups; 6 aftermath events; 5 encounters, 1 question |
| Trade | trade, rafts, fair, frostfair, rush, seam, clip, drove, hiring, embargo, toll, pressing, coin | 17 (11.70, 17%) | 0.22 | 2 encounters, 1 question |
| Affairs | court, head, moot, peace, pardon, law, town, mourning, jubilee, games, songs, claims, build, rebuild, healer | 16 (11.75, 17%) | 0.22 | 3 follow-ups; 4 started by code; 2 off; 2 encounters, 2 questions |
| Land | comet, stars, wreck, springs, fruiting, herbyear, lambing, clearing, whale, beast, herds, harvest, gameyear, ruins, legend, run | 17 (10.45, 15%) | 0.20 | 1 encounter, 1 question |
| Strife | war, son, townraid, feud, rising, levy, sellswords, arms, beacons, roads, ransom | 11 (7.90, 11%) | 0.15 | 4 started by code (the warlord's son); the former town's raid; 2 off, and with them 1 encounter and 1 question |
| Roads | road, bridge, bogroad, dustroad, mud, pass, ice, trek, exile, expedition, giftroad, orbit | 12 (7.00, 10%) | 0.13 | 3 follow-ups; 1 encounter |
| Faith | faith, creed, newway, godaway, dead, sky, burial | 9 (5.75, 8%) | 0.11 | 2 encounters, 1 question |
| The times | 11 times (`Rimfolk_Times.xml`), chosen by a running world event's kind (`situationKinds`) | | about 3 times a year in all | the Peoples time raises world events (1.25), the Quiet time lowers them (0.8) |
| The windows | `UI/Region/WorldEventsView.cs`, `WorldEventCards.cs`, `UI/WorldEventsCorner.cs` | | whenever opened | |

The World events page is already designed: kind glyphs, status pills, the people's chip (`FactionChip`), change pills,
a sketch of the map and a pill for the time it belongs to. Who it concerns is a line of text, with no portraits.

### The four questions, per group

These were counted from the defs' effects and the workers: visitors at the gate, goods carried, colonists sent, play-out
jobs, Quiet Wonders calls, thoughts, memories and follow-ups. "Has" means the group answers the question; "thin" means
it barely does.

| Group | On the map | Who reacts | What you can do | What follows |
|---|---|---|---|---|
| Hardship | partly: refugees and askers at the gate, the smudge fires shown (`PlayOut/OnMapTimed.cs:1414`); the swarm strips the fields unseen and the flood's "own stretch of the river" is not there (R1) | partly (the plague, famine and drought encounters; thoughts) | has (help, shelter, sell, hold back) | has (6 aftermath events; seed corn, winter kill, timber scarce; the town's fortune) |
| Trade | partly: buyers and sellers at the gate, goods carried out; the goods are base-game names in five places (R2) | thin (the colony's people come over to a waiting visitor with no topic, see proposal 1) | has (sell, buy, send a cart, enter a contest) | thin (nothing after the fair closes but the ending letter) |
| Affairs | partly: envoys at the gate | partly (the mourning and songs encounters and questions) | has | partly (new heads, the pardon; 35 of the 535 world answers note a deed in the people's memory, proposal 4) |
| Land | thin: the comet and the fish run are words only (R1); the drovers' animals are three names (R2) | thin (the comet's watchers point at a sky that shows nothing) | has | thin |
| Strife | partly: visitors at the gate; fights only behind `needsBattles` and the battles setting; nothing of the war itself is seen from the colony | thin in the player's game: the war's fire encounter and question never come (Factional War on) | has (supply a side, stay out, ransom, hire) | partly (town fortunes, the rebuilding follow-up, the year letter) |
| Roads | thin: the road is far and nothing passes on the map | thin | has (send, pay, petition, open a lane) | partly (the route reopens, road traffic, the waystation, the crossroads) |
| Faith | partly: pilgrims at the gate | has (pilgrims kneel and pray at the colony's holy places, `World/Home/WorldScenes.cs`) | has | thin |
| The times | the times' signs at the map's edge (`Story/Times/TimesSigns.cs`: a carcass, trampled brush, ash and smoke) | | | one way only: a world event chooses a time, a time never leans the world events (proposal 5) |
| The windows | the page shows text for who it concerns; no portraits, no measure of the colony's part | | | |

Across all groups: the world code calls Quiet Wonders once (`World/Variety/WorldRound11.cs:130`), besides the encounters'
scenes and the times' signs. No world event shows a sign of the far event itself from the colony.

## 2. Rule fixes first, whatever the order

### R1. The words matched to the map: the comet, the swarm, the flood, the run, the lanes (S to M)

- **Deepens**: five world events whose words say something is seen at the colony that the map does not show ("what the
  words say happens is what the player sees").
- **What is wrong now**:
  - The comet (`Council_WS_Comet`, `Defs/WorldSituationDefs/Rimfolk_WS_Beyond.xml:603`): "On a clear night it's bright
    enough to throw shadows" (`:628`), "{NAME} will still be in the sky tomorrow night" (`:666`), and its encounter has a
    visitor point it out "low in the sky with its tail behind it" (`Rimfolk_EncWH_CometWatch`). The sky shows nothing:
    the comet's night tint, the gazers and their lines come only with the colony's own comet condition (`Council_Comet`,
    from `Council_Evt_Comet`, `Defs/IncidentDefs/Council_Events_Nature.xml:45`; `Touches/SkyTint.cs`,
    `Touches/VisualTouches.cs`), and the world comet lowers that event to a tenth (`Rimfolk_WS_Beyond.xml:639`).
  - The swarm (`Council_WS_Locusts`, `World/Workers_Situations.cs:579`): its letter says "The swarm came down on the
    colony's fields like a brown snow" (`Council_WS_Hardship.xml:1011`). The plants are stripped from one tick to the
    next; no swarm is ever on the map.
  - The flood (`Council_WS_Flood`, `Council_WS_Hardship.xml:1023`): "The colony's own stretch of the river is high and
    brown, but holding" (`:1047`). The worker only asks that a river runs by (`Workers_Situations.cs:826-829`); the
    colony's river shows nothing.
  - The fish run (`Rimfolk_WS_Run`, `Rimfolk_WS_Run.xml:31`): "They can be seen from the bank in the shallows, dark backs
    crowding the current." The worker keeps the water's fish stock full (`World/Workers_Run.cs:8-24`); nothing is seen.
  - The orbital lanes (`Council_WS_OrbitalLanes`, `Rimfolk_WS_New.xml:205`): "the night sky has more moving lights in it
    than stars", and at the end "The night sky over the colony is back to its ordinary stars" (`:317`). Nothing moves in
    the sky.
- **The fix**:
  - The comet: while it runs, the homes have the comet's night sky (the tint, the gazers, their lines), by starting the
    colony's own condition quietly for the event's days, with no second letter, or by letting `SkyTint` and the gazers
    read the world comet as the land's comet drift already does (`Weather/LandClimate.cs:864-880`). Question 3.
  - The swarm: when it strikes, the struck fields are covered for an hour or two before the plants are stripped:
    Quiet Wonders' `QW_Hopper` and `QW_HopperL` thick over them (neither used by Rimfolk yet), with the game's dust puffs
    as the fallback; the colonists at work there stop and step back; the letter comes when it has lifted.
  - The flood: for its first two days, debris floats down the colony's own river (`QW_FloatLeaf`, `QW_Ripple`; the
    game's water splash as the fallback), and a colonist passing stops at the bank.
  - The run: while it runs, fish jump in the colony's moving water now and then (`QW_FishJump`, `QW_FishJumpL`, the
    sound `QW_FishSplash`), and a colonist passing stops to watch.
  - The lanes: the two lines are reworded to what the comms console hears, as the event's other texts already are
    ("The comms console has gone quiet in the evenings again; the lanes are back to their ordinary traffic.").
- **On the map**: what the letters name is there.
- **Harm**: none. The swarm hurts nobody, as now.
- **Files**: `Defs/WorldSituationDefs/Rimfolk_WS_Beyond.xml`, `Council_WS_Hardship.xml`, `Rimfolk_WS_New.xml`;
  `World/Workers_Situations.cs` (the swarm, the flood), `World/Workers_Run.cs`, `Touches/SkyTint.cs`,
  `Touches/VisualTouches.cs`, `Integrations/QuietWondersFx.cs`, `Integrations/QuietWondersFxMath.cs` (the new names).

### R2. The goods and animals from the full mod pool (S)

- **Deepens**: six world events that name their goods or animals from the base game only.
- **What is wrong now**, each against the `active` rows of `docs/player-mods/items.tsv` and `races.tsv`:
  - The dry law (`Rimfolk_WS_DryLaw`, `Rimfolk_WS_Variety3_Roads.xml:68`, `:104`): the colony sells `Beer` only. Active:
    `VFEM2_Mead`, `VFEM2_Wine` (Medieval 2), `RB_Mead` (Alpha Bees), `VBE_Cider` (Vanilla Brewing Expanded),
    `AC_BeetKvass` (Alpha Crafts).
  - The fruiting year (`Rimfolk_WS_Fruiting`, `Rimfolk_Round8_World.xml:857`, `:872`): `RawBerries`. Active:
    `VFEM2_RawGrapes`, `RawAgave` (in dry lands), `TM_RawPomanasyrrium` (A RimWorld of Magic), `JewelBerries` (Dragons
    Descent).
  - The bumper harvest (`Council_WS_Bumper`, `Rimfolk_WS_Beyond.xml:840`): `RawCorn`. The hamlets already pick the crop
    by the town's land, the active mods' first (`R10PRegion.HarvestCrop`, `World/Region/R10PRegion.cs:51-60`): `RawRice`,
    `RawPotatoes`, `VCE_RawOats` and others.
  - The drovers (`Council_WS_Drovers`, `Rimfolk_WS_Beyond.xml:1113`): `Cow`, `Yak`, `Muffalo`. Active herd animals that
    fit: the game's `Bison`, `Goat`, `Sheep`, `Alpaca`, Megafauna's `Aurochs`, Vanilla Animals Expanded's `AEXP_Camel`,
    Alpha Animals' `AA_Radyak` and `AA_ChameleonYak` (the gene-made hybrids left out).
  - The feud and the embargo (`Council_WS_Feud`, `Rimfolk_WS_Beyond.xml:509`; `Council_WS_Embargo`,
    `Rimfolk_WS_Wider.xml:647`): `Cloth`. Active: `WoolSheep`, `WoolAlpaca`, [T] MoreFloors' `WoolCloth`.
  - The pass and the game year (`World/Variety/WorldRound9.cs:103-106`, `:149`): `Pemmican`, `Cloth`,
    `MedicineIndustrial`, `ComponentIndustrial` by the people's age. Active: VFE Classical's `VFEC_Jerky` beside the
    pemmican. The pressing beside it already draws from the mods (`:170-177`).
- **The fix**: each picks from what fits, the mods' first and the names of now as the fallback, as the pressing does:
  the drinks the colony has in its stores (the dry law sells what it has; `WorldEffect_Sell` already takes the worker's
  `ctx.thing`, `World/SituationEffects.cs`), the fruit and the crop by the land of {PLACE}, the herd by the drovers'
  land, the cloth by the people's age. Every name is checked by `Tools/poolcheck.py` against the catalogue.
- **On the map**: what is carried to or from the gate is a thing of the player's own game.
- **Harm**: none.
- **Files**: the five def files above, `World/Variety/WorldRound9.cs`, `World/Region/R10PRegion.cs` (shared), a small
  picker beside `World/Variety/VarietyWorkers.cs`, and tests.

### R3. Every age: the toll, the scarce iron and the fallen ship (S)

- **Deepens**: three world events switched off by the colony's tech level (`World/WorldSituationWorker.cs:29-30`),
  though they are the other people's doing or something any age would see.
- **What is wrong now**: the toll (`Council_WS_Toll`, `Rimfolk_WS_Beyond2.xml:344`) and the scarce iron
  (`Council_WS_IronScarce`, `:532`) need a medieval colony (`:352`, `:541`), though both already have words for low-tech
  and high-tech peoples and colonies (`[theirLowtech]`, `[theirHightech]`, `[lowtech]`). The fallen ship
  (`Council_WS_ShipDown`, `Council_WS_Region.xml:1197`) needs an industrial colony (`:1204`), though "a light crossed the
  whole sky" is seen by anyone.
- **The fix**: the toll and the scarce iron lose their `minTech`; the toll is told by the people's age as now, and the
  scarce iron's buying beat already asks for steel in the stores. The fallen ship comes in every age: a `[lowtech]` text
  for the colony that has never seen a ship, in the flavour style ("A light fell across the whole sky three nights ago
  and came down in the hills past {PLACE}. The hunters who went to look say it was no star: it is a great hull of metal,
  broken open, and {FACTION} are already carrying pieces of it away."); the salvagers come with carts where their people
  are low-tech; the computer core's beat stays for a colony of industrial means (a beat-level gate); the survivor comes in
  any age. The orbital lanes keep their gate: they need the comms console, the colony's own means.
- **On the map**: as now, in every age.
- **Harm**: none new. The pirates who may come for the wreck stay as they are.
- **Files**: `Rimfolk_WS_Beyond2.xml`, `Council_WS_Region.xml`, `World/WorldSituationWorker.cs` (a beat's tech gate, if
  there is none), tests.

### Checked and sound

- **The answers.** All 535 world answers were audited (`docs/review-camps-world.md`): 342 bring a real gain, 193 are
  flavour only, 169 of those the refusals. Nothing new was found here.
- **Harm comes only at the game's rate.** Fights come only from beats marked `needsBattles` and with the battles setting
  on; the swarm, the plague and the famine hurt nobody of the colony; a people turns hostile only when the colony chose
  it, and every change of goodwill names its reason (`World/GoodwillWhy.cs`).
- **The gods are unseen.** The falling stars are told as what people believe; the god gone away is the colony's book's
  reading; no world event shows a god's will or favour.
- **The colony is the family.** The warlord's son is one man's grudge, not a house; successions and new heads are the
  other peoples' affairs, with no dynasty of the colony's own.
- **Every age.** The texts carry `[lowtech]`, `[theirLowtech]` and `[theirTribal]` forms, the peoples' own endings
  (`theirs`, `theirEnds`), and the pass and the pressing pick their goods by the people's age (`R9WWorld.AgeOf`). R3's
  three are the exceptions.
- **The old beast** (`SituationWorker_OldBeast`, `World/Workers_Wider.cs:17-35`) is the white thrumbo by name, a legend of
  one animal, and asks whether the season suits it; it stays a thrumbo. The falling stars' plasteel fits its words ("a
  piece of something old from up there").
- **Speech is one sentence**, and the rhythm keeps the world events apart from threats and waiting questions.

## 3. Proposals, the most often met first

### 1. The world event's visitors bring its news (S to M)

- **Deepens**: the visitors at the gate, the most common face of a world event (112 of 127, two to four beats each).
  B1's proposal 3 (built) has the colony's people come over to a visitor held by an open letter and talk "with the event's
  topic", but the topic is read from an incident's subjects (`Visitors/VisitorGate.cs:92`,
  `VisitorGateMath.TopicOf`), and a world event's letter has no incident, so its visitors are talked to with no topic.
  Their looks show the town's fortune only at its two ends (`World/Region/FortuneShows.cs`), not the event they come
  from.
- **On the map**: the world event's visitors carry what the event did to them: from a hard time (the Hardship group, a
  war, a raid, a town given up) their clothes worn thin and one pack beast fewer, as `FortuneShows` does for a struggling
  town; from a fair, a jubilee, games or a good harvest a step better dressed, and now and then a small token carried in
  and set down (a ribbon, a sweet of the fair, from the people's own goods by their age). The one who comes over hears
  the news from them: the visitor says one line of it (a pool per group, one plain sentence: "They've shut the gates at
  {PLACE} for the sickness."), and the colonist answers.
- **Who reacts**: the curious, social colonists and the children, as B1 built; a colonist with kin among the event's
  people (`World/KinNews.cs`) comes first and asks after them; one who dislikes strangers keeps away, as now.
- **What you can do**: answer the letter as now; the talk is the colonists' own.
- **What follows**: the news heard goes into the far town's "Heard lately" (`OutsiderBook.heard`, as `FarNews` does) and
  the colony news with who told it; the colonist who heard it brings it to supper (the talk's world news, with them as
  the teller).
- **Harm**: none.
- **Files**: `Visitors/VisitorGate.cs`, `Visitors/VisitorGateMath.cs` (a topic from the world event's group,
  `World/WorldEventsMath.cs`), `World/Region/FortuneShows.cs`, `FortuneShowsMath.cs`, `Visitors/VisitEffects.cs`,
  `Outsiders/OutsiderTalk.cs`, new pools in `Defs/FlavorPoolDefs`.

### 2. Signs of the far event, seen from the colony (M)

- **Deepens**: the world events whose words say what the region sees: a great fire, the burned farmsteads of a war or a
  raid, a murrain or a winter that kills the herds, the beacons, the drovers, the trek, the pilgrims and the exiles on the
  road. The times already show their causes at the map's edge (`Story/Times/TimesSigns.cs`: a wild animal found dead,
  brush trampled flat in a line, ash and smoke), with Quiet Wonders' effects and the game's own as the fallback; the
  world events show none.
- **On the map**: once as the event begins, at the home nearest {PLACE}, a sign at the map's edge on the side that
  faces the place, with the times' rules (never on fields, the home area, roofs or buildings; never on a home in space):
  - smoke on the horizon for a great fire, a grass fire, a war's or a raid's burnings (`QW_Smoke`, `QW_SmokeThread`,
    `QW_Ember`);
  - a wild animal found dead near the edge for a murrain or a winter kill (`QW_Fly` over it);
  - for the drovers, the trek, a pilgrimage and the exiles, a small group of the event's people crossing the far side of
    the map without stopping, the game's way of passing travellers, footprints behind them (`QW_Footprint`); peaceful,
    from a people at peace with the colony, and only by question 4;
  - for the beacons, a fire burning at the map's edge at night (`QW_Ember`, `QW_Glow`).
- **Who reacts**: the colonist who sees it says one line and points ("There's smoke over toward {PLACE}."), and others
  in view look; a colonist with kin there worries (a small thought until news comes).
- **What you can do**: nothing to answer. A colonist may walk to the edge to look, as for the times' signs.
- **What follows**: the colony news keeps the line ("seen from the colony"), and the event's card on the World events
  page says what was seen from here (proposal 7).
- **Harm**: none. The passing group never stops, trades or fights.
- **Files**: `Story/Times/TimesSigns.cs` (called for a world event, with a side to face), `World/WorldSituations.cs`
  (as it begins), `World/WorldSituationDef.cs` (a `sign` per def), `Integrations/QuietWondersFx.cs`, the defs that get a
  sign, new pools.

### 3. The colony talks it over, and the one sent away comes home and tells it (S to M)

- **Deepens**: the talk's world news (`Social/Talk/TalkScene.cs:231`), the shared times when a world event ends
  (`Social/Talk/SharedTimes.cs`), and the colonist a world event sends away (34 of 127 defs). The one sent away comes home
  with a message and a letter (`World/FarErrands.cs:313-353`) and says nothing on the map.
- **On the map**: the colonist back from {PLACE} is met at the edge of the home area by a friend or their partner
  (`Together`), and at the next supper or evening fire they tell it: one line at the table, others turn to listen. They
  bring back a small thing of that people's own goods, by the people's age and from the full mod pool (as `World/Variety`
  picks its goods), set down in their room. When a world event ends, those who answered its beats remark on how it went at
  supper (one line each).
- **Who reacts**: friends, kin and the children, who ask about the far town.
- **What you can do**: nothing to answer.
- **What follows**: the colonist's own memory keeps the place (`World/ColonistMemory.cs`: "went to {PLACE} in the year of
  the gray cough"), brought up the next time that people visits; the thing brought back stays theirs. The year letter
  already lists the ending.
- **Harm**: none.
- **Files**: `World/FarErrands.cs`, `Social/Talk/TalkScene.cs`, `Social/Talk/SharedTimes.cs`, `World/ColonistMemory.cs`,
  `World/Variety/WorldRound9.cs` (the goods by age), new pools.

### 4. The colony's part, remembered by the people (S, mostly data)

- **Deepens**: the colony's answers to the world events. 303 answers write a deed ("bought a fallen star's plasteel
  from a finder of {FACTION}"), kept in the event's record and told in its ending letter and the chronicle
  (`World/WorldSituations.cs:685`, `:849-856`). Only 35 answers note it in the people's own memory
  (`DilemmaEffect_Remember`, `World/FactionMemory.cs`), so the people's later letters, visitors and "What they remember"
  cards rarely know what the colony did in the plague year. B1 did this for the peoples' own events by a rule
  (`Peoples/After/PeopleAfterMath.Answers`).
- **On the map**: nothing new at the time. Later, the people's visitors and letters read differently, through the
  `their:grateful`, `their:friend` and `their:grudge` variants the texts already have, and the aftermath events'
  `[helped]` and `[ignored]` (`World/Workers_Aftermath.cs`).
- **Who reacts**: the event's people; the second side of a war, where the colony took one.
- **What you can do**: as now; the answers simply count.
- **What follows**: each warm answer notes a deed of the kinds the memory has (`lentHands`, `gaveGift`, `sheltered`,
  `traded`, `mediated`, `nursed`), each refusal `turnedAway`, each naming the colonist who went; no deed is noted twice.
- **Harm**: none.
- **Files**: `World/WorldSituations.cs` (where a deed is kept), `Peoples/After/PeopleAfterMath.cs` (the same rule read
  over the world answers), `World/FactionMemory.cs`, tests.

### 5. The times and the world events as one story (S)

- **Deepens**: the times. A world event of a time's kinds chooses the time (`situationKinds`: the war time's war, feud,
  creed, sellswords, townraid, son, levy, claims and roads, `Rimfolk_Times.xml:136`; the hard years' hunger, scarcity,
  drought, winterkill, seedcorn, wells, lowwater, rats and coin, `:375`), and a time's heart can end with its event. The
  other way does nothing: the world events are weighed by the colony's character, the storyteller's way, the worker and
  how often each ran (`WorldSituations.cs:314-332`), never by the time that runs. So a war time can be followed by a
  fair and a jubilee.
- **On the map**: while a time runs, the world events of its kinds weigh more (half again, below the colony's character's
  double), and one that came in the time says so in its letter and card, in the flavour style ("It is the third such news
  this year, and nobody at the colony is surprised any more."). The rhythm stays as it is: a time leans which comes, not
  how often. The quiet time leans toward Trade, Affairs and the Land.
- **Who reacts**: the colonists' talk of the news names the time ("Another one, in these years.").
- **What you can do**: nothing new.
- **What follows**: the time's History card and its Chronicle lines list the world events that came in it.
- **Harm**: none added. Hard world events lean only within a hard time, and the rhythm and the two-at-once limit hold.
- **Files**: `World/WorldSituations.cs` (`Weight`), `Story/Times/TimesTracker.cs`, `Story/Times/Times.cs`, the letter's
  line (a key), `UI/Region/WorldEventCards.cs`.

### 6. Wars and truces between peoples, told and felt (M)

- **Deepens**: the wars the outsiders' book already sees (`OutsiderBook.wars`: the two peoples, since when, the towns on
  each side, whether they fought), Factional War's battles on the colony's map (written into the history only,
  `Integrations/World/FactionalWarAdapter.cs`), and the war between neighbours and the peace talks, which are off in the
  player's game with Factional War on, and with them the two sides at one fire and the war's council question. A war
  between two peoples is never a world event or a letter in the player's game; travellers may mention it (`FarNews`).
- **On the map**: by question 2. The recommended way: the war between neighbours comes with Factional War too, started
  from a war the game already has (two peoples of the region the outsiders' book saw turn on each other, or the two that
  fought a Factional War battle on the colony's map), and changes no relation itself, as Factional War and the game keep
  those; it ends when the book sees the war end. The peace talks stay off with Factional War (`SituationWorker_PeaceTalks`
  sets the game's relation, `World/Workers_Situations.cs:729-733`). The fire encounter and the question come back with
  the war.
- **Who reacts**: colonists with kin on either side; visitors of either side at the gate (the fire encounter); after a
  Factional War battle on the map, the colonists who watched it say who fought.
- **What you can do**: the war's beats as now (supply one side, stay out, take in the wounded).
- **What follows**: the war on both peoples' cards, the year letter, the chronicle; the fortune of the towns of each side
  (`WorldEffect_Fortune`); the colony's part remembered by both (proposal 4).
- **Looks**: the war's card shows both peoples' chips with a crossed-swords glyph between them and the towns of each side
  as two short bars.
- **Harm**: none added; Factional War's battles stay as they are.
- **Files**: `Defs/WorldSituationDefs/Rimfolk_WS_Variety3.xml`, a worker that reads the book
  (`Outsiders/OutsiderBook.cs`, `Outsiders/OutsiderTalk.cs`), `Integrations/World/FactionalWarAdapter.cs`,
  `UI/Region/WorldEventCards.cs`.

### 7. The World events page: faces and the colony's part (S to M)

- **Deepens**: the World events page (`UI/Region/WorldEventsView.cs`, `WorldEventCards.cs`) and the corner
  (`UI/WorldEventsCorner.cs`). Who it concerns is a line of text; the colonist away is a name; the town's fortune is
  words; the colony's part is a sentence in the ending.
- **On the page**: each card shows portraits: the colonist the event sent away ("away at {PLACE}", no count of days), the
  event's own person where Rimfolk keeps one (the warlord, the new head, the survivor taken in), and the people's head
  by their notable. The town's fortune is a small bar with the event's change on it (`prosperity`, `prosperityOther`);
  the colony's part is a row of chips, one per deed, in the deed's colour; what was seen from the colony (proposal 2) is
  one line with the sign's icon; the goods carried show their own icons beside the count (silver by the silver icon).
- **Who reacts**: no one on the map; a click on a portrait jumps to the pawn.
- **What you can do**: read it at a glance.
- **What follows**: the ended events in the History keep the same card.
- **Looks**: a preview image first, as with the weather tab and the world events' previews.
- **Harm**: none.
- **Files**: `UI/Region/WorldEventCards.cs`, `UI/Region/WorldEventsView.cs`, `World/WorldEventsMath.cs`, UiKit tokens.

### 8. After the war and the fair too: the aftermath for more world events (S to M)

- **Deepens**: the six aftermath events (`Rimfolk_Events_Aftermath.xml`): thanks after a plague, the first harvest after
  a famine, the flood bell, the spring's return, old friends who bring seed, the reckoning. They follow only the
  Hardship group's plague, famine, flood, hard winter, swarm, drought and great fire, while the Trade, Affairs and Strife
  groups, met about as often together, have nothing after their ending letter.
- **On the map**: the same aftermath events follow more world events, by their `after` lists and new lines in their
  own tags: old friends after a war or a feud in which the colony took the people's side or took in their wounded
  (`[war]`, `[helped]`); the reckoning after a war or a warlord's fall; the thanks after a fair or a jubilee the colony
  helped. The visitor comes to the gate as now, asks for the colonist their people remember, and carries the goods in.
- **Who reacts**: the remembered colonist goes to meet them (`Together`).
- **What you can do**: as in each aftermath now.
- **What follows**: a deed in the people's memory, and the year letter.
- **Harm**: none.
- **Files**: `Defs/IncidentDefs/Rimfolk_Events_Aftermath.xml`, `World/Workers_Aftermath.cs` (the tags), new lines in
  the flavour style.

## 4. Mods that would help

These come first from the player's list (`docs/player-mods/mods.tsv`, `active` rows):

- **Quiet Wonders** (`choco.quietwonders`, active; 1.6, 1.7, Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3822357701): `QW_Hopper` and `QW_HopperL` are not used by
  Rimfolk yet and carry R1's swarm; `QW_FishJump`, `QW_FishJumpL` and the sound `QW_FishSplash` the run; `QW_FloatLeaf`
  and `QW_Ripple` the flood; `QW_Smoke`, `QW_SmokeThread`, `QW_Ember`, `QW_Glow`, `QW_Fly` and `QW_Footprint` the signs
  (proposal 2).
- **[SR] Factional War (fork)** (`sr.modrimworld.factionalwarcontinued`, active; Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3423264477): the battles between peoples on the colony's map,
  already read by name. Its catalogue row lists versions up to 1.6 only, so whether it runs on 1.7 should be checked
  before proposal 6 leans on it.
- **Faction Territories and Vassalage** (`jaeger972.factionterritories`, active; 1.6 in the catalogue, Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3626725895): its invasions are another source of the wars told
  in proposal 6.
- **The goods and animal mods already active**, for R2: Vanilla Factions Expanded - Medieval 2 (1.5 to 1.7:
  `VFEM2_Mead`, `VFEM2_Wine`, `VFEM2_RawGrapes`), Vanilla Brewing Expanded (1.5 to 1.7: `VBE_Cider`), Alpha Bees (1.5 to
  1.7: `RB_Mead`), Alpha Crafts (1.5 to 1.7: `AC_BeetKvass`), Vanilla Factions Expanded - Classical (1.5 to 1.7:
  `VFEC_Jerky`), A RimWorld of Magic (Continued) (`TM_RawPomanasyrrium`), Dragons Descent (1.1 to 1.6:
  `JewelBerries`), [T] MoreFloors (to 1.7: `WoolCloth`), Vanilla Plants Expanded - More Plants (1.5 to 1.7:
  `VCE_RawOats`), Megafauna (1.3 to 1.6: `Aurochs`), Vanilla Animals Expanded (1.5 to 1.7: `AEXP_Camel`), Alpha Animals
  (1.6, 1.7: `AA_Radyak`, `AA_ChameleonYak`).
- **RimWorld: Living Waters** (`patrickschwarzer.rivers`, active; 1.6, 1.7, Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3834245888): the colony's moving water, where R1's fish jump
  and the flood's debris floats. Rimfolk does not change its water.

In the list but switched off, each would turn on a world event that never comes now:

- **Outland - Vathun Nobles** (1.4 to 1.7, https://steamcommunity.com/sharedfiles/filedetails/?id=3024247203) or
  **Outland - Eastborn Empire** (1.3 to 1.7, https://steamcommunity.com/sharedfiles/filedetails/?id=2755502128): the
  lords' progress (`Council_WS_LordsProgress`).
- **Outland - Redburn Pact** (1.3 to 1.7, https://steamcommunity.com/sharedfiles/filedetails/?id=2839780900): the clans
  gathering (`Council_WS_ClansGather`).
- **World Tech Level** (`m00nl1ght.worldtechlevel`, 1.5 to 1.7,
  https://steamcommunity.com/sharedfiles/filedetails/?id=3414187030): sets the peoples' ages across the world, which R3
  and the `[theirLowtech]` words would follow. Not needed.

No other new mod is needed for these proposals. There was no web search this round, so upkeep was not checked anew.

## 5. Questions for the player

1. **Which comes first?**
   - The rule fixes with proposals 1 to 3 (the visitors' news, the signs from the colony, the talk and the one who comes
     home): what every world event brings.
   - The rule fixes with proposals 4 to 6 (the colony's part remembered, the times and the world events, the wars).
   - The rule fixes alone first, the rest after.
   - Recommended: the rule fixes with 1 to 3 in one round, as these are met in every world event and the fixes are small.
2. **Wars between peoples, with Factional War on**
   - The war between neighbours comes with Factional War too, started from a war the game already has, changing no
     relation itself; the peace talks stay off.
   - Only a short letter when a war between two known peoples begins or ends, and the fire encounter reads those wars.
   - Leave the wars to Factional War, as now.
   - Recommended: the war between neighbours, started from the game's own wars.
3. **The comet: shown over the colony?**
   - Yes: the comet's night sky over the homes for its days (the tint, the gazers and their lines), told once by the
     world event's letter.
   - No: the words changed to say it is seen far off, with nothing on the map.
   - Recommended: shown over the colony.
4. **Signs of the far event: what may show at the map's edge?**
   - Smoke, a dead animal and footprints, as the times' signs.
   - Those, and a small group of the event's people crossing the far side of the map without stopping (the drovers, the
     trek, the pilgrims, the exiles).
   - None: the words only.
   - Recommended: the signs and the crossing group.
5. **The times leaning the world events**
   - While a time runs, its kinds of world events weigh half again more, and their letters name the time.
   - Their letters name the time, with no lean.
   - As now.
   - Recommended: the lean, with the letters naming the time.
6. **The colonist back from a far town**
   - They are met at the edge, tell it at supper, and bring back a small thing of that people's goods.
   - They are met and tell it, with nothing brought back.
   - As now (a message and a letter).
   - Recommended: met, told and a small thing brought back.
