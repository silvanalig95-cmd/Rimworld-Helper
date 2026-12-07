# Quiet Wonders on the land and in the weather

The player, 29 November 2026: "the Quiet Wonders mod should really also provide you with a ton of visual effects for gods
and all other rimfolk occurences". Their picks for the land and the weather: "Birds leave in autumn and return in spring
with the wild animals' migration; fish leap and frogs come out at the water events; steam at new springs; rock chips at
landslides and sinkholes; embers and ash at a waking mountain; seeds drifting where the land grows back; mist at fog
events", and for its sounds: "Its 8 sounds where they fit: rock crumbling at landslides, fish splashing, surf at coast
events, marsh bubbles, dripping in a new cave."

The code is `Source/ColonyCouncil/Nature/QWLand.cs` (the moments) and `QWLandMath.cs` (which effects and sounds, how
many, and the sums for a bird's flight, a frog's hop, a fish's leap and a wave's turn, each as Quiet Wonders' own code
works them out). Every effect goes through the shared helper (`Integrations/QuietWondersFx.cs`) by name, so it shows
only with Quiet Wonders loaded and the setting "Quiet Wonders' effects in Rimfolk's moments" on, only on the map being
looked at, and a few at a time. Each moment answers whether it showed anything; where the game showed its own effect
before, it still does whenever Quiet Wonders' didn't. Where nothing showed before, nothing shows without Quiet Wonders.
No god is shown (none of the gods' domains), and no words are added. Tested in `Tools/Tests/QWLandTests.cs`.

## Each place

| Where | With Quiet Wonders | Without it (as before) | Sound |
|---|---|---|---|
| `Nature/GroundMarks.cs`, a cave opened by a quake | chips of the rock thrown out of each carved cell with its dust, and a drop of water falling from the new roof | the game's dust | rock crumbling, cave drip |
| `GroundMarks.cs`, a scree slope | chips of the face's rock and its dust at every other cell | the game's dust | rock crumbling |
| `GroundMarks.cs`, a fissure | chips of the land's rock and its dust along the crack | the game's dust | rock crumbling |
| `GroundMarks.cs`, a spring | water welling up at each cell (a splash, a ring, bubbles), and over a warm spring steam rising and a haze | the game's splash | marsh bubbles |
| `GroundMarks.cs`, a landslide | chips of the face's rock and its dust at each cell, sixty chips at most for the whole slide | the game's dust | rock crumbling |
| `GroundMarks.cs`, a sinkhole's sign | crumbs of earth dropping where the ground cracks | the game's dust | wall crumbs |
| `GroundMarks.cs`, a sinkhole opening | earth falling in at each cell, and where water now stands, its splash and a ring | the game's dust and splash | rock crumbling |
| `Nature/GroundWaking.cs`, a tremor | chips of the face's rock and its dust at the rock faces near the mountain | the game's dust | rock crumbling, once a tremor |
| `GroundWaking.cs`, a stone striking someone | a few chips and dust where they stand | the game's dust | |
| `GroundWaking.cs`, the new warm vents | steam rising from each and a haze over it | the game's smoke | |
| `GroundWaking.cs`, the ash | embers thrown up over the mountain each look (ten as the ash begins), and grey flakes falling over the land in view (not while Odyssey's own ash is in the air, as for the ash on the ground); the game's smoke over the mountain as before | the game's smoke and the ash on the ground | |
| `Nature/LandRegrowth.cs`, the land growing back | seeds drifting over a patch as each stage is told, and over the first two plants set on each growing day | nothing | |
| `Nature/LandWater.cs`, a pond risen over its banks | frogs out on the new marsh, each sitting a moment and hopping into the water, and bubbles coming up | nothing | marsh bubbles |
| `Nature/WildMigrations.cs`, the birds leaving for a cold winter | a flock rising from among each kind leaving and flying off toward the nearest edge | nothing (the birds walk off, as before) | |
| `WildMigrations.cs`, the birds back in spring | a flock flying in from the edge and coming down where they arrived | nothing | |
| `Beasts/GreatHerds.cs`, a herd crossing in spring or fall (the great herds and the game's own migrations) | now and then (one look in ten) a flock flying over it high up, the way the herd is going | nothing | |
| `Happenings/Workers_Round2.cs`, the fish running | a fish leaping out of the water and back in, with its splash | the game's splash | fish splashing |
| `Workers_Round2.cs`, an animal stuck in the bog | bubbles coming up out of the mud round it | the game's dust puff | marsh bubbles |
| `Workers_Round2.cs`, pulling it out | mud splashing and bubbles while they work | the game's dust puff | wading in mud (puddle step) |
| `Workers_Round2.cs`, someone not in by dark in the fog | banks of mist round them as they are lost, and now and then one drifting by while they still are (in fog only, not in snow) | nothing | |
| `Happenings/Workers_Round3.cs`, the way to the field across the marsh | bubbles coming up out of the wet ground on the way | nothing | marsh bubbles |
| `Workers_Round3.cs`, seals or otters hauled out by the fishing ground | a splash and a ring on the water each came up out of | the game's splash | surf, at the sea |
| `Happenings/Workers_Round4.cs`, the storm's leavings on the shore | a wave washing up over each heap from the sea, its foam along the shore | the game's splash | surf |
| `Workers_Round4.cs`, the sea taking them back at night | a wave washing up over each as it goes | the game's splash | surf |
| `Happenings/Workers_Storyteller_Land.cs`, the rockslide | chips of the hill's rock and its dust over the heap | nothing (the rubble on the ground, as before) | rock crumbling |
| `Workers_Storyteller_Land.cs`, the warm vent | steam rising from the new vent and a haze over it | nothing (the geyser's own steam, as before) | |
| `Defs/IncidentDefs/Council_Events_Land.xml`, the birds come back | two flocks flying in from an edge over the colony and coming down there, as the letter comes | nothing (the flock the wild brought back is on the ground at the edge, and the words say it was heard there) | |
| `Defs/IncidentDefs/Rimfolk_Round8_Events.xml`, the pond drawn back | a few fish leaping in the water beside the mud the dry weather left, as the letter comes | nothing | fish splashing |

Added in the review of the living land (2 December 2026, `docs/review-living-land.md`), where the land showed something
without Quiet Wonders' effects:

| Where | With Quiet Wonders | Without it (as before) | Sound |
|---|---|---|---|
| `Nature/WildMigrations.cs`, wild animals running from a big fire | dust kicked up as each breaks into a run | nothing | |
| `Nature/WildWeather.cs`, grazers coming down to the fields in deep snow | snow (or dust) kicked up as each sets off | nothing | |
| `WildWeather.cs`, the small game of a mild winter's spring | dust where they come onto the land | nothing | |
| `WildWeather.cs`, a brown land's plants withering | dry leaves off each tree going bare, straw-coloured motes off grass and brush | nothing (the plant's bare look) | |
| `Nature/WildHunt.cs`, hunters coming in on a herd's trail | dust where they come in | nothing | |
| `Nature/NewcomerArrivals.cs`, newcomers from other lands | seeds drifting over a plant newcomer's first patch; dust where animals come onto the land | nothing | |
| `Nature/LandSickness.cs`, a wild plant falling sick | brown leaves off a wilting tree, orange spores off rusting grass, grey mould off a rotting bush | nothing (the blighted look) | |
| `LandSickness.cs`, the torch put to the sick plants | embers rising and a thread of smoke at the torch | the game's fire glow and smoke | |
| `Nature/StrangeTreeCouncil.cs`, the tree from far away tended | water dropping and splashing at its foot | the game's dust puff | |
| `Nature/StrangeTree.cs`, its young planted from its seed | seed scattered round each young tree | nothing | |
| `Nature/TiesCouncil.cs`, the worn pasture sown again | seed blowing over the pasture | nothing | |

Added in the review of the weather (2 December 2026, `docs/review-weather.md`), where the weather showed something without
Quiet Wonders' effects (the hail was left to the weather by the sweep):

| Where | With Quiet Wonders | Without it (as before) | Sound |
|---|---|---|---|
| `Touches/VisualTouches.cs`, the hail falling on open ground in view | a hailstone bouncing up and lying a moment (its rock chip, in the ice's colour) | the game's pings of ice | |
| `VisualTouches.cs`, the hail knocking a crop back | three hailstones and a burst of white (its snow puff) | the game's bigger ping | |
| `Immersion/WeatherTouches.cs`, breath on a bitter morning | a small puff of its steam at the mouth | the game's air puff | |
| `WeatherTouches.cs`, steam off an outdoor fire's pot in the cold | its steam rising | the game's air puff | |
| `WeatherTouches.cs`, the sauna's door on a freezing day | its steam, and a cloud of its vapour while the door stands open | the game's air puffs | |

The two events told from data carry a new effect, `DilemmaEffect_LandSight` (`birdsBack`, `strandedFish`), in their
event's own effects; it does nothing without Quiet Wonders. The birds' event comes only with the flock the wild brings back
in spring (`Nature/WildMigrations.cs`), and only its texts tagged `[birdsFly]` (Quiet Wonders on) say the birds were seen in
the air; the others say they were heard and found at the edge of the land (docs/content-B3-proposals.md, R2).

Seven of its eight sounds are used. The dripping eaves (`QW_EaveDrip`) are left to Quiet Wonders itself, which plays them
after rain: no moment of the land's or the weather's here has water dripping from eaves.

## How they are made

Each effect is made as Quiet Wonders' own code makes it: the rock chips and their dust as its mining does (`QWMining`:
thrown out, falling and lying a moment, in the rock's colour), the fish's leap and splash and the frog's hop into the
water as its ponds do (`QWPond`), the birds as its flocks leaving a tree (`QWWild`: setting off one after another, at its
pace), the wave's foam as its surf (`QWPlaces`), the bubbles as its marshes, the steam and haze as its warm springs, the
ash as its snowflakes, grey. The shared helper picks an effect's turn at random and gives it no wait; the frog (which
must face its hop), the birds (which set off one after another or come down to a height), the chips (thrown up and lying
a moment) and the wave's foam (along the shore) need those, so `QWLand` makes them through Quiet Wonders' own spawn with
everything given, by the same name lookup, the same setting and the same check for the map in view.

## Not tried in the game

None of this has been seen in the game: the code builds against the 1.6 assemblies and the checks pass, but no effect
has been watched on a map. To look at with Quiet Wonders on, in dev mode: each of the ground's marks and the mountain's
stages (Rimfolk's dev actions for the ground), the land's stages and the water's spells (its dev actions for the land),
the birds leaving and coming back (the wild's dev actions), a great herd, and the events by their names. Worth looking
at in particular: whether the frogs face their hop and land in the water, whether the birds over a herd fly the herd's
way, how the grey snowflakes read as ash, and whether a landslide's chips and dust are too many or too few.
