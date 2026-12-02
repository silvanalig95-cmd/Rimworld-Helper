# Quiet Wonders in the rest of Rimfolk's occurrences

The player, 2 December 2026: "are quiet wonders also considered for all kinsd of occurences besides gods? perhaps they also
fit elsewhere". Their rule since 29 November (CLAUDE.md): whatever Rimfolk shows on the map uses Quiet Wonders' effects
where they fit, with the game's own as the fallback. The gods (`docs/quiet-wonders-gods.md`), the land and the weather
(`docs/quiet-wonders-land.md`), and people's moments, camps and visitors (`docs/quiet-wonders-people.md`) were done before.
This sweep covers the rest: the storyteller's events and the dangers on the map, the answers' play-outs, the peoples'
events and their work, the old powers, the storylines, PokéWorld's Pokémon and its legendary visitors, A RimWorld of
Magic's familiars, and the great herds on the home map. Diplomacy and the region, the heart, decrees and harm, and the
living land are other parts.

## How it is built

- `Source/ColonyCouncil/Integrations/QWSweepMath.cs` (pure, linked into the tests): the effects' names, how many each
  moment shows, three effects made otherwise than the shared table has them (grit trickling from a height, a leaf off a
  tree's crown, a light passing between a mage and an animal), the herds' dust chances, and each Pokémon type's own effect.
- `Source/ColonyCouncil/Integrations/QWSweep.cs`: the moments by what the words say happens: dust, dust kicked up, earth
  turned, the ground heaving, stone and its chips, grit trickling, pieces flying off something broken, dust round something
  set up, a road's stone laid, burnt wood cut, ash strewn; fire's embers and smoke, a light struck; sparks, the wire's
  copper glint, the glass vials' pale glow, a mending lamp, a lantern's light; splashes and a hull let down; snow thrown off
  a roof; leaves off a falling or shaken tree, a seedling pulled up; memory lights at a grave.
- `Source/ColonyCouncil/Integrations/QWSweepCreatures.cs`: PokéWorld's Pokémon at home by their type, its legendary
  visitors, the familiars, and the herds' dust (on the touches' clock, `Touches/VisualTouches.cs`).
- Everything goes through the shared helper (`QuietWondersFx.Show`, `ShowWith`, `Play`) and reuses the land's ways
  (`QWLand.RockFall`, `Crumbs`, `Steam`, the pond splash) and the camps' (`QWPCamps.Dust`, `QWPeople.Candle`, the spade's chip).
  Each call first checks that Quiet Wonders is loaded and its setting on, that the map is the one being looked at (the
  world not shown) and that the point is in the camera's view; then it makes a handful at most and answers whether it
  showed anything. Where the game showed its own effect before, the caller shows it when the answer is no (without Quiet
  Wonders, with the setting off, out of view), so nothing changes without it. No words, no harm, nothing saved, no god's
  domain.
- Tested in `Tools/Tests/QWSweepTests.cs`: every name in the player's catalogue (`docs/player-mods/defs.tsv.gz`, rows of
  `choco.quietwonders`), each Pokémon type's own, the explicit list of places below with how many keep the game's effect
  (each followed by it) and how many are new, that no generic effect in the swept folders is left unlooked at but the ones
  kept on purpose, that the marks over heads are untouched, in view only, and that these notes name every file.

## The counts before

The game's generic effects in each folder before the sweep (`FleckMaker` calls, and the familiars' and Pokémon's tinted
glow, `AnimalPowers.Glow`):

| Folder | Dust puffs | Thick dust | Sparks | Smoke | Splashes | Lightning glow | Fire glow | Heat glow | Air puff | Tinted glow | Marks over heads |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `Happenings/` | 15 | 3 | 3 | 2 | 7 | | | | 1 | | |
| `PlayOut/` | | | 4 | 5 | | | 2 | 1 | | | 1 |
| `Dilemmas/` | | | | | | | | | | | 1 (claim puffs) |
| `Peoples/` | 39 | | 31 | 1 | 4 | 3 | 4 | | | | 20 |
| `OldPowers/` | | 2 | | | | | | | | | |
| `Storylines/`, `Arcs/`, `Beasts/` | | | | | | | | | | | |
| `Integrations/PokeWorld*.cs` | 1 | | 1 | | 1 | | | 1 | | 6 | |
| `Integrations/Magic*.cs` | | | | | | | | | | 5 | |

Six of the 31 in `Happenings/` were the land part's already (the fish, the bog, the seals coming out, the shore). Of the
rest, all but five now try Quiet Wonders' first: 124 places keep the game's effect as the fallback, and 6 new places show
something with Quiet Wonders only.

## Each place changed

With Quiet Wonders on (and in view) / without it (as before).

### The storyteller's events (`Happenings/`)

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Happenings/Workers_Round4.cs`, crows pulling up seedlings | crumbs of earth and a green leaf where each comes up | the game's dust puff |
| `Workers_Round4.cs`, ash strewn on the ice at the doors | grey flecks dropping on each cell and a little grey dust | the game's dust puffs |
| `Workers_Round4.cs`, stones come up in the field | clods and crumbs of earth thrown and dust round each stone | the game's dust puff |
| `Happenings/Workers_Variety3.cs`, the pen's fence come down | pieces in the colour of its stuff flying and dust | the game's dust puff |
| `Happenings/Workers_Round3.cs`, seals or otters at play by the fishing ground | splashes and a ring on the water | the game's splash |
| `Workers_Round3.cs`, beasts rooting where they keep | crumbs of earth turned up | the game's dust puff |
| `Workers_Round3.cs`, the roof creaking under the snow | plaster crumbs dropping inside and fine dust hanging | the game's dust puffs |
| `Workers_Round3.cs`, snow shovelled off the roof | puffs of snow thrown down | the game's air puff |
| `Happenings/Workers_Round2.cs`, a fisher landing a fish of the run | a splash | the game's splash |
| `Workers_Round2.cs`, a bear's den dug open | chips of the hill's rock thrown and its dust | the game's thick dust |
| `Workers_Round2.cs`, water poured on the field | a splash | the game's splash |
| `Workers_Round2.cs`, the wrong animal snapping as it circles | dust kicked up at its feet | the game's dust puff |
| `Happenings/Dangers.cs`, the creak at the dig (the sign) | grit of the face's rock trickling down and fine dust, and the sound of crumbling | the game's dust puff |
| `Dangers.cs`, grit still dropping at the face | grit trickling | the game's dust puff |
| `Dangers.cs`, the rock coming down on a digger | eight chips of the rock thrown and its dust, and the sound of rock coming down | the game's thick dust |
| `Dangers.cs`, the leaning tree's ground lifting (the sign, and after) | crumbs and clods of earth at its foot | the game's dust puff |
| `Dangers.cs`, the leaning tree in the wind | a leaf or two shaken off its crown (green, or turned in autumn; none off a bare tree) | the game's dust puff |
| `Dangers.cs`, the tree coming down | its leaves coming down, clods and dust at its foot | the game's thick dust |
| `Dangers.cs`, smoke in the dry grass (the sign, and while it smoulders) | smoke rising and now and then an ember | the game's smoke |
| `Dangers.cs`, the twitching scrap (the sign, its sparks, the charge catching someone) | sparks and now and then a glint | the game's sparks |
| `Dangers.cs`, the ground giving underfoot | earth crumbling and clods | the game's dust puff |

### The answers' play-outs (`PlayOut/`)

| Place | With Quiet Wonders | Without |
|---|---|---|
| `PlayOut/OnMapPlays.cs`, something burned where it lies (a gift burned, a stash) | the fire's glow as before, with four embers and threads of smoke | the fire's glow, sparks and smoke |
| `PlayOut/OnMapThings.cs`, the burnt keepsakes' ashes in the yard | embers and threads of smoke | the game's smoke |
| `PlayOut/PlayDead.cs`, lighting the pyre | a spark and an ember now and then | the game's sparks |
| `PlayOut/OnMapTimed.cs`, the pyre burning through the night | the fire's glow and heat as before, with embers in place of sparks and its own smoke | the game's glow, sparks, smoke and heat |
| `PlayOut/PlayFire.cs`, laying a fire for a gathering | a spark and an ember now and then | the game's sparks |
| `PlayFire.cs`, the campfire lit | threads of smoke and two embers | the game's smoke |
| `PlayOut/PlaySmash.cs`, a likeness smashed | new: pieces in its stuff's colour flying and dust (the game's own breaking as before) | the game's own breaking |

### The peoples' events and their work (`Peoples/`)

The work marks of the peoples' jobs (every four seconds or so while they work) and the moments of their events:

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Peoples/Events/PeopleWorkOn.cs`, `Peoples/Events4/PeopleEvents4.cs`, `Peoples/Events5/PeopleEvents5.cs`, `Peoples/Events6/PeopleEvents6.cs`, `Peoples/Events7/PeopleEvents7.cs`, `Peoples/Events8/PeopleEvents8.cs`, `Peoples/Events9/PeopleEvents9.cs`, work marked "sparks" (a mechlink, a frame, a casket opened, a mech mended or relinked) | sparks and now and then a glint | the game's sparks |
| the same, "dust" and the rest (a crate lifted, a hull, a flagstone, rock cut) | a puff of dust (sandier on sand) | the game's dust puff |
| "sow" (a seed, a plot, a sapling) | crumbs of earth | the game's dust puff |
| "dig" (a grave, a rose, the bell-post) and "drill" when it works the ground | earth turned and a little dust | the game's dust puff |
| "train" (a beast put through its paces, an egg looked over) and the Banner's "drill" | dust kicked up at the feet | the game's dust puff |
| "water" (fouled water cleaned, a lantern set on the water) | a splash and a ring on the water | the game's splash |
| "fire" (a torch held to something) | the torch's glow as before, with a thread of smoke and embers | the glow and the game's smoke |
| "glass" (the Conclave's rods and mast) | a spark and the pale glow of the vials | the game's sparks and lightning glow |
| "wire" (the Line on the wire, a climb in the storm) | sparks and a glint of the copper | the game's sparks and lightning glow |
| "lamp" (mending by lamplight) | sparks and the lamp's soft light | the game's sparks and fire glow |
| "chisel" (the guild's carving, a bad day's work torn down) | chips of the stone underfoot and its dust | the game's dust puff |
| "chop" (burnt trees cut) | ash dust and a chip of charred wood | the game's dust puff |
| `Peoples/PeoplesD.cs`, `Peoples/PeoplesE.cs`, `Peoples/PeoplesF.cs`, `Peoples/PeoplesG.cs`, the work of the scrappers, the rod-setters, the drillers, the mech-tenders and the turret-builders | sparks at metal work; dust, or earth turned for a drill | the game's sparks and dust |
| `PeoplesG.cs`, a mech mended, relinked, a turret set down | sparks | the game's sparks |
| `Peoples/Events/LatticeMechlink.cs`, `Peoples/Events9/LatticeLinked.cs`, `Peoples/Events9/FeralMech.cs`, a link put in, a feral mech taken in hand | sparks | the game's sparks |
| `Peoples/Events6/StormTower.cs`, `Peoples/Events6/PeopleEvents6.cs`, `Peoples/Events7/LineCrew.cs`, `Peoples/PeoplesE.cs`, `Peoples/PeoplesF.cs`, a mast, a tower or a rod raised; a mast kept in the storm; the mast throwing sparks as it carries a warning | sparks | the game's sparks |
| `Events6/PeopleEvents6.cs`, `Events7/LineCrew.cs`, a rod or a mast taken down | dust | the game's dust puff |
| `Peoples/Events/MossSeed.cs`, `Peoples/Events6/OldWoodSeeds.cs`, `Peoples/PeoplesE.cs`, a seed planted, a plot sown, a sapling set, a tree tended | crumbs of earth | the game's dust puff |
| `Peoples/Events/HuntOrTame.cs`, `Peoples/PeoplesD2.cs`, a bout with a beast | dust kicked up | the game's dust puff |
| `Peoples/Events3/DroveCrossing.cs`, the drovers' bull kicking someone | dust kicked up | the game's dust puff |
| `Peoples/Events4/FouledWater.cs`, something pulled out of the fouled water | a splash and a ring | the game's splash |
| `Peoples/Events4/KnotLanterns.cs`, a lantern set floating | a splash and a ring | the game's splash |
| `Peoples/Events4/BrokerPod.cs`, a crate lifted aboard the lander | dust | the game's dust puff |
| `Peoples/Events4/BoatBuilders.cs`, the hull's next stage | dust round its foot | the game's dust puff |
| `BoatBuilders.cs`, the hull let down into the water | six splashes round it and rings on the water | the game's four splashes |
| `Peoples/Events3/SpringCalving.cs`, the lantern carried out to find the calving | Quiet Wonders' soft light, as a torch's | the game's fire glow |
| `Peoples/Events3/OldShrine.cs`, the stones of the old shrine set | a chip of stone and its dust | the game's dust puff |
| `Peoples/Events3/OldShrine.cs`, the old shrine blessed, its last stone set and its lamp lit (added by the review of the things and buildings, `docs/review-things-buildings.md`; until then the game's glow was kept, for fear of a god's sign: the lamp's own light is a lamp's, as a lantern carried) | dust round the stones; the lamp's soft light on the capstone | the game's glow (the dust: none) |
| `Peoples/PeoplesE.cs`, the Conclave's rod taking a strike (the same review) | a spark and the vial's pale glow | none (the game's bolt is there) |
| `Peoples/PeoplesF.cs` (`RelayMast.Raised`), `Peoples/Events7/LineCrew.cs`, a wooden flag tower raised by the Line or its crew (the same review: it threw sparks as the steel mast does) | dust round its foot | the game's dust puff |
| `Peoples/Events3/RoadGang.cs`, the road laid | dust and now and then a chip of its stone | the game's dust puff |
| `Peoples/Events2/EnclavePad.cs`, the landing pad laid | sparks | the game's sparks |
| `Peoples/Events2/RiverCrossing.cs`, the crossing laid | dust | the game's dust puff |
| `Peoples/Events7/WorkThatStays.cs`, a bad day's work torn down | chips of stone and dust | the game's dust puff |
| `WorkThatStays.cs`, a bridge laid; the work set up | dust; dust round its foot | the game's dust puffs |
| `Peoples/Events7/OilInGround.cs`, the well set up; the seam marked | dust round its foot; sparks | the game's dust puff; sparks |
| `PeoplesF.cs`, the ore drilled out | chips of stone and dust | the game's dust puff |
| `Peoples/PeoplesF2.cs`, salvage cut | four sparks | the game's sparks |
| `Peoples/Events5/GraveGarden.cs`, the bell-post raised | dust round its foot | the game's dust puff |
| `Peoples/Events5/WagonOfOurOwn.cs`, a turn at the wagon's frame | sparks | the game's sparks |

### The old powers (`OldPowers/`)

| Place | With Quiet Wonders | Without |
|---|---|---|
| `OldPowers/OldPowersFinds.cs`, the knock under the ground (the first night and the second) | clods and crumbs thrown and dust | the game's thick dust |
| `OldPowersFinds.cs`, the thing coming up | the same, more | the game's thick dust |

### PokéWorld (`Integrations/PokeWorld*.cs`)

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Integrations/PokeWorldTypes.cs`, a fire type warming a room | an ember or two going up off it | the game's heat glow |
| `PokeWorldTypes.cs`, an ice type cooling a room | a cold vapour off it | the game's pale glow |
| `PokeWorldTypes.cs`, a grass type helping the crops | pollen drifting up off a crop | the game's green glows |
| `PokeWorldTypes.cs`, an electric type charging a battery | sparks at the battery and a pale glint over it | the game's sparks and glow |
| `PokeWorldTypes.cs`, a psychic type calming someone | a soft light under it and sparkles over the one calmed | the game's lavender glows |
| `PokeWorldTypes.cs`, a water type dousing a fire | splashes and steam going up | the game's splash |
| `PokeWorldTypes.cs`, a spar with a fighting type | dust kicked up | the game's dust puff |
| `Integrations/PokeWorldVisits.cs`, a legendary visitor | new: its type's own at its feet as it comes (three) and now and then while it stays (embers for fire, snow for ice, sparks for electric, drips for water, leaves for grass and bugs, sparkles for psychic and fairy, a wisp for ghost and dark, a gust for flying and dragon, bubbles for poison, chips for rock, a glint for steel, dust for ground, dust kicked up for the rest) | nothing (as before) |

### A RimWorld of Magic's familiars (`Integrations/Magic*.cs`)

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Integrations/MagicFamiliars.cs`, a familiar's faint light | Quiet Wonders' soft light, and now and then a sparkle | the game's tinted glow |
| `MagicFamiliars.cs`, mage and animal sitting together for the binding | a light passing from the animal to the mage, and a soft light at each | the game's glows |
| `MagicFamiliars.cs`, the animal bound | sparkles rising round it and its light | the game's glow |
| `MagicFamiliars.cs`, the familiar dead | memory lights over the mage, in the familiar's colour | the game's glow |

The peoples' casters cast A RimWorld of Magic's own spells with its own effects (`Peoples/Magic/`); nothing there of
Rimfolk's to change.

### The herds and the storylines

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Touches/VisualTouches.cs` (`QWSweepCreatures.Pulse`), a herd crossing the land (the great herds and the game's own migrations, four head or more) | new: dust behind a few of them on dry ground, now and then; thick and kicked up when they stampede; three puffs a look at most, not in the rain | nothing (as before) |
| `Beasts/GreatHerds.cs`, a crop flattened by the stampede | earth and a green leaf where it was | new: the game's dust puff (the words say each is shown where it happens; nothing showed) |
| `Storylines/StorylineGrave.cs`, the founder's grave found and marked | new: three memory lights rising off it | nothing (as before) |
| `StorylineGrave.cs`, the mourners standing at the grave | new: two memory lights | nothing (as before) |

## Left as they were

- The game's marks over someone's head (`ThrowMetaIcon`: the healing cross, the meditating sign, music, the heart) and the
  claim puffs over walls taken (`Dilemmas/DilemmaWorkers_Variety3.cs`): they mark a state in the game's own language.
- A fire's own light and heat (`ThrowFireGlow`, `ThrowHeatGlow` at a stash burned, a torch, the pyre): Quiet Wonders has no
  fire light; its embers and smoke show beside them.
- The old powers' motes: A RimWorld of Magic's own first (runes, mana, ghosts, the spirit wolves), then Rimfolk's small
  light; Quiet Wonders has nothing of that kind.
- The game's work effects (`EffecterDefOf.ConstructMetal`, the smith's), and the hail (the weather's part).
- The region's legend beast: it stays on its own ground's map, never on the home map; the song of its fall is sung round a
  fire at home, whose smoke and embers are the people part's.
- `Arcs/` and the other storylines show nothing of their own on the map.

## Shared files touched

- `Source/ColonyCouncil/Touches/VisualTouches.cs`: one line after `QWPCamps.Pulse`, the herds' dust.
- `Tools/Tests/Tests.csproj` (one link line, `QWSweepMath.cs`) and `Tools/Tests/Program.cs` (one line before the last).
- The edits in the other files are to the effect lines only. Not touched: `QuietWondersFx.cs`, `QuietWondersFxMath.cs`.

## Not tried in the game

None of it has been seen in a running game: the build, the defs, the tests and the checks pass, but how each effect looks
(sizes, colours, how long, how many) is judged from Quiet Wonders' code and defs only. Worth looking at first, in dev mode
with Quiet Wonders on: the leaning tree coming down (its leaves), the rockfall at a dig (its chips and the sound), the
pyre at night (embers in place of sparks), a peoples' work party with sparks, chisels and a hull let down, a stampede's
dust, a legendary visitor of each type, a familiar's binding (the light passing between them), and the founder's grave
when it is found.
