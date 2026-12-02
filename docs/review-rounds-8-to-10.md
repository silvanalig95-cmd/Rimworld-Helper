# Review of content rounds 8 to 10, after their release

Releases 0.344.0 (round 8), 0.352.0 and 0.353.0 (round 9) and 0.361.0 (round 10's quests at home and storylines) added
about 170 pieces: events on the map, callers at the gate, small troubles of visitors, encounters, missions, camps, world
events, happenings of the gods, council questions, the colonists' own lives (stories, wishes, life goals, ambitions,
moments, shared memories, quirks, dreams), six quests at home and two storylines. They were built quickly by parallel
builders and never reviewed after release; since then the gods' will (0.351.0), Quiet Wonders' out-of-view rule (0.360.0),
`Speech.Say` refusing sleepers (0.362.0), the harm budget's `HarmBook.Came`, the storylines' `Overdue`, closeness instead
of blood (0.358.0, 0.362.0, 0.365.0) and the danger that keeps away (0.343.0) changed under them. This review read each
piece against its notes and the code, as the reviews of rounds 2 to 5 did (`docs/review-rounds-2-to-4.md`,
`docs/review-round-5.md`): whether it fires (its trigger can be true on a real map; the player's save read for the land's
state), whether every answer does what its words say and plays out on the map, whether it keeps the later rules, whether it
leaves anything behind, and whether it can stall. The player's rule: bug fixes come before features. Content round 10's
peoples and region part, built at the same time, is left to its own review.

Read: `Happenings/Round8Events.cs` and its math; `Camps/CampRound8.cs`, `World/Variety/WorldRound8.cs` and their math;
`Gods/OnMap/OwnRound8.cs`, `Between/BetweenRound8.cs`, `Round8GodsCouncilMath.cs`; `Dilemmas/DilemmaWorkers_Round8.cs`;
`Arcs/Round8Lives.cs`; `Arcs/Round9People.cs`; `Happenings/Round9World.cs`, `Dilemmas/DilemmaWorkers_Round9World.cs`,
`Gods/OnMap/OwnRound9.cs`, `Between/BetweenRound9.cs`, `World/Variety/WorldRound9.cs`, `Camps/CampRound9World.cs` and their
math; `Missions/R10QQuests.cs`, `Workers_MissionR10Q.cs`, `Workers_MissionR10Q2.cs`, `R10QMath.cs`;
`Storylines/StorylineMaster.cs`, `StorylineDeserter.cs` and their flows; the rounds' defs and words; and where they lean on
them, the frames' own code (`Strangers/Nuisances.cs`, `PlayOut/OnMapTimed.cs`, `Missions/Missions.cs`, `Visitors/Callers.cs`,
`Gods/OnMap/OwnSeven.cs`, `Gods/GodWill.cs`, `Harm/Harm.cs`, `Integrations/QuietWondersFx.cs`). The player's save
(Eastern Menistan, a hot jungle on 1.7) was read for the land's state the rounds read (`LandBook`, `WildBook`,
`NewcomerBook`, `WeatherBook`, `ClimateDrift`).

The fixes are kept by `Tools/Tests/ReviewRounds8To10Tests.cs`.

## Fixed

Most serious first.

1. **The prospector logged an error on every look on high ground** (`Happenings/Round8Events.cs`, `R8E.Seam`, R8E-C3). The
   caller looked for a seam of ore within 60 cells of the colony's middle through the game's radial pattern, which only
   reaches about 56: the game writes an error to the log every time it is asked for more. The look ran whenever the
   storyteller weighed the prospector, so on every map with hills or mountains the log filled with red lines. The reach is
   50 now and held inside the pattern whatever the number; the test reads every radial look of the three rounds.
2. **The cat in the stores could go after a boomrat** (`Gods/OnMap/Between/BetweenRound8.cs`, `MogMouser.Vermin`, R8G-8).
   Any wild beast of 0.4 or less counted as vermin, so the cat's hunt could be on a boomrat (its death a blast, a fire in
   the stockpile, the cat burned: a hurt outside the shared budget) or on a beast the game's own hunters leave be. The
   vermin are now only beasts the game lets a predator take (its own prey flag) and never one whose death is a blast.
3. **A visitor who taught one of the colony's animals became its master** (`Camps/CampRound8.cs`, the horse-breakers,
   R8C-C5; and the same in `Visitors/Callers.cs`, the visiting trainer). The game makes whoever finishes an animal's
   obedience its master when it has none, so a breaker of another people, finishing the lesson, became the master of the
   colony's horse, and stayed so after walking off the land. The lesson now leaves the animal the master it had
   (`R8CCamps.TrainKeepingMaster`). The breakers' fee given back for an animal that would not stay at their camp now says
   so, not that it was never brought.
4. **The old fighter's weapon could keep its quest open for good** (`Missions/Workers_MissionR10Q.cs`, the weapon mended).
   The quest set the weapon down from a hauler's hands or a pack, but not from someone who had taken it up as their own
   weapon; and with the weapon anywhere it could not be set down from (a transport pod, a mod's container) the quest waited
   for it to lie on the ground again, past its days, for ever. Taken up as a weapon, it is now dropped at their feet and kept
   aside once they are no longer drafted (never out of the hands of one the player leads); out of reach a whole day past the
   days, their people take it as it is.
5. **The seam's share was taken from the colony's own stock** (`Workers_MissionR10Q.cs`, the seam in the rock). At the end
   their carts counted everything of that metal in the colony's stores: a colony that dug nothing but kept steel paid its own
   steel and was told "the colony dug out the seam", with the full goodwill. Their share is now what came out of the seam
   (the share of its cells dug out), from the stores; an undug seam is told as undug.
6. **A cellar or a seam could be dug through a wall of the colony's home** (`Dilemmas/DilemmaWorkers_Round9World.cs`, the
   cellar in the hill, R9W-C3; `Missions/R10QQuests.cs`, the seam). Both marked natural rock for the colony's miners near its
   middle; in a mountain home that rock is the walls of its rooms, and two layers of a wall (one seen from the room, one
   from outside) could both be taken, opening the room to the outside (its warmth out, a way in for raiders) or into a cave.
   A cellar is now dug from one side only, and neither takes rock that also borders another room or the outside
   (`R9WCouncil.OpensOnto`).
7. **The lights switched off for a short night stayed off** (`Dilemmas/DilemmaWorkers_Round8.cs`, short of power at night,
   R8G-C8). Both answers that put lights out marked them to be switched off and left them so: the workshops and the halls
   stayed dark in the days after, until the player switched each on again. They are now kept till first light (a timed thing
   of the frame, `TimedKind.R8GLights`) and marked to be switched on again then; one switched on already is left as it is.
   The answer's words say it is for the night.
8. **The snow road stayed in the snow-clearing area** (`Workers_MissionR10Q2.cs`, their road cleared of snow). The terms said
   so, but it meant the colony's cleaners walked out to the edge of the land after every snowfall for good. When the quest
   ends the road's cells leave the snow-clearing area again (a cell in the home area is left as it is), and the terms say so.
9. **The master's last visit told of the master's evening when only their people came** (`Storylines/StorylineMaster.cs`,
   S13). With the pupil's piece a fine one, the visit ended as the heir's even when the master could no longer travel: the
   letter said the master had gone home after an evening at the colony, and the mourner said the master's words. The heir's
   ending is now only with the master there (`MasterFlow.Heir`); else it is the evening of remembering. The flow's own notes
   said the master had died; they now say what the part does.
10. **The jungle cut back took the yard's grass** (`Round8Events.cs`, `R8E.Overgrowth`, R8E-E6). The letter tells of vines on
    the walls, bushes in the paths and young trees between the buildings; the thirty plants marked nearest the middle were
    mostly the grass of the yard. Grass is now left (the living land's own sorting of grass, brush and trees).
11. **The well-diggers kept the fee with no well dug** (`Camps/CampRound8.cs`, R8C-C2). Leaving with the well begun but less
    than half dug, or with nowhere left to finish it, they kept the silver and left nothing. The fee is now carried back to
    the gate, with words of its own.
12. **The travellers' fire took ten logs more than it burns** (`DilemmaWorkers_Round8.cs`, travellers in the cold, R8G-C2).
    Thirty logs were taken from the stores for a campfire that holds twenty; ten vanished. It takes what the fire holds
    (`R8GCouncilMath.FireLogs`), and its words name that number.
13. **Guests or a camp kept someone awake who came that morning** (`Round8Events.cs`, R8E-N1 and N2). The morning's look read
    only how near they were, so a trader come at first light, or a camp pitched at dawn, had kept the colonist up all night.
    Both now count only those on the colony's land since the night began (`R8EMath.HereOvernight`).

## Improvements

- **Any house cat of the player's mods for the gods' strays** (`Gods/OnMap/OwnSeven.cs`, `OwnHappenings.StrayCatKind`;
  `OwnRound8.cs`, `OwnRound9.cs`). The stray that walks in to sit on the graves (R8G-2, and the older happenings that use the
  same stray) and the cat on the doorstep (R9W-G3) were always the game's cat; the player's list has nine more breeds
  (Vanilla Animals Expanded's Abyssinian, Bengal, British shorthair, munchkin, Norwegian forest, Persian, Siamese, Somali and
  sphynx). Any of them comes now, the game's cat where none is loaded; never a great hunting cat (Odyssey's scimitar cat) or
  an undead one (the full mod pool).
- **Quiet Wonders at round 8's own happenings of the gods** (`OwnRound8.cs`). The five on the land showed the soft lights
  only; each now shows its god's own look where Quiet Wonders is on, as round 9's do (Murmur's water, Tamiu's at the cat on
  the graves, Hush's snow, Hollin's petals and pollen, Ducat's glints), and the sand blowing off the lost caravan's packs is Quiet Wonders'
  dust (sandier on sand), the game's own puffs as the fallback.
- **The firebreak leaves its trees while someone at home holds felling wrong** (`Workers_MissionR10Q2.cs`), as the jungle
  cut back at the walls already did (R8E-E6): grass and brush are cut, the trees in the strip left.

## Fires rarely: the numbers

Measured with the land's own climate (`Weather/ClimateMath.cs`, the usual strength, 400 tiles over 50 years each):

| Piece | What it waits for | How often it is there |
|---|---|---|
| R8E-E8 an early spring | the climate's warm spring, empty field cells, a spring of 6 °C | 10% of springs (one year in ten) |
| R8E-E5 a winter without snow | the climate's snowless winter on land where snow lies | 14% of snowy winters |
| R9W-E5 the cold came early | the climate's cold fall, or the fall of a year without a summer, crops standing | 12% of falls |
| R8C-C2 well-diggers (off the desert) | a dry season or a drought year of the climate | 6% (boreal) to 15% (warm land) of seasons; always in a desert |

Each event is then one of several hundred the storyteller draws from during those fifteen days, at an ordinary share
(0.7 to 0.8, the most round 8's own test allows), so a player may see each only once in many years. Left as built (raising
their share is the storyteller's pace, under review at the same time); flagged here for the lead.

On the player's own save (a hot jungle, day 25 of 5500): the land's record keeps no still water (the pond drawn back, R8E-E3,
cannot come there), every wild kind at its usual number (no boom: R8E-E4, R9W-W2, the naturalists' boom), no newcomers yet
(R9W-E1 the plant from another land, R8L's look at the newcomers, R9W-K4's newcomers) and no snow (the snowy ones are for other
lands). What fits it: the harvest by night (a hot land), the jungle at the walls, the fish in the rain (Murmur, a warm
downpour on wet land), the mahouts (the jungle, elephants on the land), the forest in fruit, the herb-doctor (a wet warm
tile), an afternoon at the water, and the old ruins (the map has ancient fences, crates, lockers and Real Ruins' pieces).
Nothing found fires too often: the troubles of visitors rest four or five days for each colonist, the gods' happenings keep
the gods' pace (a gap of 12 to 40 days) and their will (`GodWill`, every one through `OwnHappenings.Calls`).

## Looked at and left

- **The child's light appears at once** (R8G-C9, "a light set up in a corner"): the light is spawned,
  the colony's own, not built by anyone. The older rounds' fires in a cold room do the same (`OnMapTimed`'s fire); the
  words say it is set up, not built. Left.
- **The eel-trappers' splash comes when the work is given** (R9W-K2), before the trapper reaches the water; the work itself
  shows the game's fishing look at the water. A small thing; left.
- **The searchers' finding is a roll** (S14, "nobody is here"): the deserter is found by the chance the card names
  (`DeserterFlow.FoundChance`, one in six to a little over half), not by where the searchers walked. As the card says; left.
- **The R9W council questions' refusals that the audit reads as promises** ("the shore can wait for a day off", "children
  learn the water as children do", "eat what we can"): flavour-style lines of the plain refusals, promising nothing. Left.
- **A timed fire ended early stays** (`OnMapTimed.End` has no case for the fire): only when more than twelve things are kept
  at once; the frame's, not the round's. Left.
- **The snow crew counts the cells it was given**, not those it cleared (R8C-C3): a shovel called away still counts. The work
  ends when no snow lies on the colony's paths in any case. Left.
- **The rain on the fire** (R9W-G4) changes the game's weather and lets the game end it; a rain that gives way sooner than a
  natural one (as the round's notes said). Left.

## Each piece

Checked for every piece: its trigger against the map and the living land's record, its answers' effects against their
words, where it plays out and who goes (never anyone drafted, in a break, downed or on the player's order), the later rules
(the gods unseen and their will, harm only through the shared budget, the colony is the family, every age, the full mod pool,
Quiet Wonders where something shows, one-sentence spoken lines, no countdowns), what it leaves on the map, and whether it can
stall.

### Round 8: events on the map, callers, troubles, encounters, missions (R8E)

| Piece | Found | Changed |
|---|---|---|
| E1 the harvest by night | sound: a hot land or summer, ten ripe crops; a work party after sundown or at first light | - |
| E2 eggs by the water | sound: the land's own commonest egg layer, never a hunter; the search brings the eggs home | - |
| E3 the pond drawn back | sound; waits for the land's still water, none on the player's map | - |
| E4 a year of plenty | sound: small game or grazers at 1.6 times their usual, three seen | - |
| E5 a winter without snow | sound; rare (above) | - |
| E6 the jungle at the walls | the yard's grass marked | grass left (fix 10) |
| E7 hungry in the deep snow | sound: hay set down in front of the nearest starving grazer, or it marked for the hunters | - |
| E8 an early spring | sound; rare (above) | - |
| C1 a musher, C2 a fisher from the coast | sound | - |
| C3 a prospector | an error logged on every look | reach inside the radial pattern (fix 1) |
| N1 guests up late, N2 the camp up late | counted those come that morning | only those there all night (fix 13) |
| X1 dew at first light, X2 a net against the night, X3 the stars they steer by | sound | - |
| M1 hands for the ice harvest, M2 fuel for their winter | sound: the frames' hands and delivery | - |

### Round 8: camps and world events (R8C)

| Piece | Found | Changed |
|---|---|---|
| C1 mahouts | sound: fits the player's jungle; the felling is the frame's own | - |
| C2 well-diggers | the fee kept with no well | the fee back (fix 11) |
| C3 snow crew | sound: the colony's paths cleared by doors first, never under a roof or in a field | - |
| C4 beach-seiners | sound: the haul waits for the colony's hands till the last hour | - |
| C5 horse-breakers | the breaker became the animal's master; the strayed refund's words | the master kept, its own words (fix 3) |
| W1 a whale, W2 the dust road, W3 seed corn, W4 the herds lost, W5 the cold hearths, W6 the forest in fruit | sound: the frames' effects, the stock sold only animals that walk free, the forest's beasts the land's own where it can live | - |

### Round 8: the gods and the council (R8G)

| Piece | Found | Changed |
|---|---|---|
| G1 the fish in the rain (Murmur) | sound | the god's own Quiet Wonders look |
| G2 the cat on the graves (Tamiu) | sound; the stray only the game's cat | any house cat; the god's look |
| G3 the snow banked up (Hush) | sound; rare by nature (hypothermia past its minor stage at -8 °C) | the god's look |
| G4 the clean ground (Hollin) | sound | the god's look |
| G5 the lost caravan (Ducat) | the game's dust only | Quiet Wonders' dust; the god's look |
| G6 a good turn repaid, G7 fed in the night | sound: both free and awake, the meal carried and eaten (the Hunger never named) | - |
| G8 the cat in the stores | could hunt a boomrat | never a beast that bursts (fix 2) |
| C1 the water too rough, C3 made for the cold, C4 the damp floors, C5 their fire at the edge, C6 the winter remembered, C10 the newcomer's ways | sound | - |
| C2 travellers in the cold | ten logs vanished | the logs the fire holds (fix 12) |
| C7 the sleeper's casket | sound: walks in or is carried, never by one drafted or on the player's order | - |
| C8 short of power at night | the lights stayed off | on again at first light (fix 7) |
| C9 afraid of the dark | the light appears at once (left, above) | - |

### Round 8: the colonists' own lives (R8L)

| Piece | Found | Changed |
|---|---|---|
| S1 the first hunt, S2 the seam, S3 a dish from home, S4 sparring partners | sound: the seam's marks after the days at the rock face only; the bout through the shared budget, a practice gate where bouts can't be called | - |
| W1 the water, W2 the newcomers, W3 meat put up, W4 mended before the cold, W5 wild herbs | sound: each promise sets something going on the map | - |
| G1 to G3 life goals, A1 to A3 ambitions | sound | - |
| M1 to M4 moments, R1 to R3 memories, Q1 to Q3 quirks, D1 to D6 dreams | sound: one-sentence bubbles, plain words | - |

### Round 9: the people (R9P)

| Piece | Found | Changed |
|---|---|---|
| S1 a coat for the winter, S2 nursed through, S3 a piece for the hall, S4 the year in a book | sound: the coat never armour, the piece's install blueprint along a wall away from doors | - |
| W1 a bout, W2 first aid, W3 the herd in, W4 a hot meal out, W5 the old ruins | sound: the ruins fit the player's map | - |
| G1 to G3, A1 to A3, M1 to M4, R1 to R3, Q1 to Q3, D1 to D5 | sound | - |
| C1 a herb-doctor, C2 a camel driver, C3 a weaver | sound: the herb-doctor fits the player's land | - |
| X1 to X3 encounters, M1 hands for the orchard, M2 cloth for their winter | sound | - |

### Round 9: the land and the world (R9W)

| Piece | Found | Changed |
|---|---|---|
| E1 to E4, E6 to E8 | sound: Quiet Wonders' looks with the game's own after; the call-in walks only those free | - |
| E5 the cold came early | sound; rare (above) | - |
| C1, C2, C4 to C8 | sound | - |
| C3 a cellar in the hill | could dig through a mountain home's wall | from one side only (fix 6) |
| G1 the saplings (Helios), G2 the spring (Murmur), G4 the rain on the fire (Cirrus), G5 the newborn named (Bellwether), G6 the forge at night (Smoulder) | sound: each through the one door to the gods' will | - |
| G3 the stray cat on the doorstep (Tamiu) | only the game's cat | any house cat |
| W1 to W5 world events, K1 to K4 camps | sound | - |

### Round 10: quests at home and storylines (R10Q)

| Piece | Found | Changed |
|---|---|---|
| The weapon mended | could stay open for good | dropped from anyone's hands, ended when out of reach (fix 4) |
| A shelter on their road | sound: the surveyor waits a few hours at most, the plot's overlay gone at the end | - |
| A seam in the rock | the share taken from the colony's own stock; could open a wall | the share by what was dug (fix 5), one side only (fix 6) |
| A dish their old one remembers | sound: kept aside, eaten at the colony or taken home within the day and a half | - |
| A firebreak | sound: unmarked at the end | trees left where felling is held wrong |
| Their road cleared of snow | left in the snow-clearing area for good | taken out at the end (fix 8) |
| S13 the master's last work | the heir's ending without the master | only with the master there (fix 9) |
| S14 the deserter | sound: every path ends (handed over, found, refused, the fine, the oath), nobody fights | - |

## Not tried in the game

All of this was read, built and checked by the build, the def validator, the tests and the audits, not in a running game.
Worth a look: the lights going back on at first light (the colony's people walking round to switch them); a stray cat of
Vanilla Animals Expanded's breeds at the door; a cellar dug from a room in a mountain home (it should stop short of the
outside); the seam's carts taking a share of a half-dug seam; the horse-breakers' lesson leaving the animal's master as it
was; the prospector on a map with hills (no red lines in the log).

## Mods that would help

None of the fixes needs a mod. From `docs/player-mods`, subscribed and not enabled: **Medieval Total Rim: Animals**
(https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6 and 1.7, needs Medieval Total Rim:
Core) would give the horse-breakers, the shepherds and the herders their own breeds. No mod off in the list adds a house cat
(its one other cat is an undead one, which the strays never are).
