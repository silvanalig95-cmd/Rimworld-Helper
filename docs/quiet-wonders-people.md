# Quiet Wonders at people's moments, the camps and the visitors

The player, 29 November 2026: "the Quiet Wonders mod should really also provide you with a ton of visual effects for gods
and all other rimfolk occurences, please keep that in mind and review where it could be applied now". Of the proposals,
this part is the people's moments ("A sparkle at an inspiration or a granted wish, a wisp over the bed of a dream that
comes true, petals at a wedding, memory lights at a farewell") and the camps and visitors ("Smoke threads and embers over
camp fires; the snow crew's snow puffs, the beach-seiners' splashes, the well-diggers' dust and rock chips; dust as a
caravan comes in"). The gods and the land, weather and sounds are the other two parts.

Code: `Source/ColonyCouncil/Integrations/QWPMath.cs` (which effect each moment shows, how many, the few made otherwise
than Quiet Wonders' table has them, the small rules), `QWPeople.cs` (the moments) and `QWPCamps.cs` (the camps and
caravans), all through the shared `QuietWondersFx` helper. Tests: `Tools/Tests/QWPeopleTests.cs`.

## How it behaves

- Every effect is one of Quiet Wonders' own, by name, checked against the player's catalogue (`docs/player-mods`, rows
  of `choco.quietwonders`). Only with Quiet Wonders loaded and the setting *Quiet Wonders' effects in Rimfolk's moments*
  on; only where the camera can see it (the map being looked at, the cell in view); a handful at a time, once for a
  moment, or on the touches' look (twice a second at most) for what goes on.
- Where Rimfolk showed one of the game's effects before, the Quiet Wonders call answers whether it showed anything and
  the game's effect is shown when it didn't. Where Rimfolk showed nothing before, nothing changes without Quiet Wonders.
- The moments (inspirations, a wish, a dream, a wedding, the farewells) follow the Quiet Wonders setting alone. What
  runs on the touches' look (fires, dust, the camps' work) also needs *Visual and sound touches* on, as before.
- No text, no harm, nothing saved, nothing of the gods.

## Each place

| Place (file) | With Quiet Wonders | Without (or setting off) |
|---|---|---|
| An inspiration Rimfolk gives: a dream or a moment that inspires (`Moods/RewardInstead.cs`), awe (`Heart/HeartLogic.cs`), a good heart (`Heart/GoodRelease.cs`), a goal reached (`Aspirations/GoalRewards.cs`), the doodler's quirk (`Quirks/QuirkMoments.cs`), an ambition achieved (`Ambitions/Ambitions.cs`), an answer that inspires (`Dilemmas/Dilemmas.cs`) | 4 warm sparkles round their head, rising | nothing (as before) |
| A wish granted (`CouncilDynamics.cs`) | 6 sparkles round them, 9 when it inspired them too | nothing |
| A dream come true, its omen fired (`Dreams/Dreams.cs`) | 2 wisps over the pillow end of the dreamer's bed (over them if they have no bed there), pale blue for a good omen, greyer for a bad one, for about ten seconds | nothing |
| A wedding (`Patches/Patch_WorldEvents.cs`, every marriage) | the hearts as before, and petals coming down round each of the two, pink and white | the hearts |
| Leaving for good (`Happenings/HappeningEffects_Leave.cs`: moving on, a partner's people, the walk to the gate) | 5 memory lights rising where they set off | nothing |
| A hand-over's farewells, face to face (`Colonies/HandOvers.cs`) | 3 memory lights between the two | nothing |
| The end of a long life, dying in their sleep (`Health/LastSeason.cs`) | 6 memory lights over the bed, in a grave's colour | nothing |
| Someone remembering at a grave: a remembrance, a visit, a vigil, a habit (`Immersion/Glows.cs`) | now and then a memory light over the grave, day or night (never at a sickbed's vigil); the candle after dark is its soft glow | the game's candle glow after dark |
| A toast's cups (`Immersion/Glows.cs`) | its glint over each head | the game's glint |
| A torch walking the bounds (`Immersion/Glows.cs`) | its soft glow after dark and its thread of smoke | the game's glow and smoke |
| A camp's fire and a gathering's fire (`Touches/VisualTouches.cs`, FireSmoke) | a thread of smoke from the top, and an ember or two going up (more often after dark) | the game's smoke, sparks at night |
| A camp walking in (`Immersion/EventTouches.cs`) and a warlord's band (`Touches/VisualTouches.cs`) | a low cloud of dust behind them on a dry road (sandier on sand, bigger behind a big beast), now and then a runner's puff | the game's dust puff |
| Caravans coming in (`QWPCamps.Caravans`): a camp's beasts, visitors with a pack animal, a herd or three people or more, couriers with a pack animal or on their beasts | the same dust behind them, three puffs a look at most | nothing (as before) |
| The snow crew's shovels (round 8 camp) | snow puffs thrown up off the cell they clear, away from the shoveller | the game's snow clearing effect only |
| The beach-seiners wading with the net | splashes round them and a ring on the water now and then | the game's fishing effect only (Odyssey) |
| The seiners' evening haul (`Camps/CampRound8.cs`) | 6 splashes and 2 rings over the net, and its fish-splash sound | the game's water splash |
| The well-diggers' spades, at the colony's well or a trial pit | dust off the hole and rock chips thrown up and away | the game's dirt effect only |
| The well's water reached | 4 splashes and 2 rings | the game's water splash |
| The snow carvers' figure (`Camps/CampRound4.cs`) | snow puffs round it | the game's white puff |
| The stone carvers' stone set up (`Camps/CampRound2.cs`) | dust round its foot and a chip or two | the game's dust puff |

## Fixed on the way

- The round 8 camps' splash named Quiet Wonders' splash directly, without the setting or the camera: it showed with the
  setting off. It now goes through the helper.
- A well-digger's trial pit by their fire was dug standing on the pit, facing the fire, so the game's dirt effect showed
  at the fire. They now dig it from beside it (the old way if there is no room), and the dirt and the new dust show at
  the pit.

## Choices

- Quiet Wonders' own petal floats only on water (its kind ends it at once on dry ground), so the wedding's petals are its
  falling leaf in the petal's colours, smaller and from higher up. The shared table's `QW_Petal` (the gods' Wild domain)
  shows nothing on land for the same reason; that is the gods' part to choose.
- Its rock chips hop as its mining's do (their throw upward is the effect's orbit) and are gone as they land: the shared
  helper always passes no rest time.
- Its candle and torch glow lasts two or three times the game's, so it is made fainter to come to about the same light.

## Not tried in the game

None of it has been seen in a running game: the build, the defs, the tests and the checks pass, but how each effect
looks (sizes, colours, how long, how the petals fall, how high the chips hop, how bright the overlapping glows are) is
judged from Quiet Wonders' code and defs only. Worth looking at first: the wedding's petals, the dream's wisps over a bed,
the candle at a grave after dark, the dust behind a caravan, and the well-diggers' chips.
