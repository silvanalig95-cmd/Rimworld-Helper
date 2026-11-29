# Quiet Wonders' effects for the gods

The player, 29 November 2026: "the Quiet Wonders mod should really also provide you with a ton of visual effects for gods
and all other rimfolk occurences, please keep that in mind and review where it could be applied now". This is the gods'
part (the land, weather and sounds, and people's moments, camps and visitors are done beside it). The player's picks:

1. Each god's own: "Each god's signs, happenings and appearances get effects from its domain: butterflies, bees and petals
   (Wild), moths, fireflies and wisps (Night), memory lights and mist (Dead), bubbles, ripples and leaping fish (Waters),
   embers and sparks (Hearth, Craft), lit rain and swirls (Storm), seeds and pollen (Harvest), soft glows (Healing).
   Replaces today's generic dust puffs and sparks."
2. Shrines and offerings: "A soft ring of light and drifting lights at a shrine while people pray, embers rising from a
   burnt offering, glints when silver is given."
3. The dead and remembrance: "Memory lights over a grave at a funeral, a visit to a grave or a death remembered; low mist
   over the graves on the dead gods' nights."
4. The gods' festivals: "Each festival its own: petals and pollen at the Greening, glints at the Deep Silver, fireflies and
   moths on lamp nights, snow sparkle on Hush's."

## How it is built

- `Source/ColonyCouncil/Gods/QWGodsMath.cs` (pure, linked into the tests): each domain's effects (the shared table's,
  `QuietWondersFxMath.Domain`, with the Waters' splash for dry ground and the Storm's rain as falling drops), four gods' own
  where the domain would show the wrong thing (Hush is winter: snow and a cold light, never moths; Helios the sun: a warm
  glow; Ducat gold: glints; Revel drink and smoke), each domain's wrath (no butterflies or fireflies in an anger), where each
  may show (living things and weather under the open sky only, bubbles, ripples and a leaping fish on water only, fireflies
  after dark, the large ones once in a scatter), which take a god's colour (the lights; butterflies, embers, snow and fish
  keep their own), the shrine's ring and lights, the burnt offering's embers, silver's glints, the memory lights and the low
  mist, each festival's own, and three presets of its own (the shrine's ring held a while, the memory light as Quiet Wonders
  lights it at a grave, a lower mist).
- `Source/ColonyCouncil/Gods/QWGodFx.cs`: the calls, all through the shared helper (`QuietWondersFx.Show`, `ShowWith`), so
  each shows only where the camera looks, through Quiet Wonders' own spawn, with the setting. Every call answers how many it
  showed; where the game showed something before, it shows it still when the answer is none (without Quiet Wonders, or with
  the setting off). Nothing names a god: no words were added.

## Each place changed

With Quiet Wonders on / without it (as before).

### Each god's own (signs, happenings, appearances)

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Gods/Touch/GodTouchFx.cs`, Signature (every god's coming, GodFx.Flash, and every effect of its touch, GodTouchFx.Show, and the between-people happenings) | its own effects first (3, 5 or 9 by strength; its wrath's when dark), the look's plain dust and sparks left out and the rest of its look at half; Murmur's water as bubbles, ripples and a leaping fish on water, drips and a splash on land | the look as before; Murmur's splashes |
| `Gods/Presence/GodFx.cs`, Flash (an omen's glimmer) | two of its look's domain's effects | Rimfolk's five sparks |
| `Gods/Presence/GodFx.cs`, Rise (a shown god) | now and then one of its domain's effects about it in place of Rimfolk's small light (butterflies about the Wild's, moths about the Night's) | Rimfolk's small light |
| `Gods/Presence/GodFx.cs`, Prayer (someone praying on seeing a god) | a drifting light in the god's colour | A RimWorld of Magic's holy light, or Rimfolk's |
| `Gods/OnMap/OwnSeven.cs`, OwnHappenings.Glow (the soft light of the gods' own happenings, about 50 places) | sparkles rising and a glow on the ground in the colour; with a god given, that god's own (Helios over the sick, Ducat's coins, Pip's machines, Hush's cold, the gods' beasts, Hush's frost on a grave, Morel's mushrooms there) | Rimfolk's motes |
| `Gods/OnMap/OwnSeven.cs` and `GodOmensOwn.cs`, Rime (frost forming) | a puff of snow | the game's puff of air |
| `GodOmensOwn.cs`, the drift (Hollin) | leaves and seeds drifting toward the place | Rimfolk's green lights |
| `GodOmensOwn.cs`, the anima tree's hum | wisps and sparkles, pale blue | Rimfolk's lights |
| `GodOmensOwn.cs`, Smoulder's breath | steam and a thread of smoke | the game's air puffs and smoke |
| `GodOmensOwn.cs`, the static (Pip) | sparks and a glint | the game's sparks |
| `GodOmensOwn.cs`, the croak (Murmur) | ripples and bubbles on the water | a pale haze |
| `GodOmensOwn.cs`, the bowed grass (Bellwether) | seeds lifting along the wave (the dust as before) | Rimfolk's pale light |
| `GodOmensOwn.cs`, the glint and the coin (Ducat) | glints of gold | Rimfolk's light; the game's glow |
| `GodOmensReview.cs`, the moths (Selene) | Quiet Wonders' moths round the light | Rimfolk's pale specks |
| `GodOmensReview.cs`, the water risen (Murmur) | ripples and bubbles | the game's splashes |
| `Gods/Presence/GodPresenceShows.cs`, a god's presence over the land | leaves and seeds drifting (Hollin), steam at the rock and glints at the ore (Smoulder), a sparkle over the calm beasts (Bellwether), pale spores by day and wisps by night (Morel), embers off the hearths (Ennu), sparks at the machines (Pip), soft snow (Hush), sparkles over the sleepers and a glint on the water (Selene), ripples (Murmur), glints off the coins (Ducat), a thread of sweet smoke (Revel); each now and then, a few at a time | Rimfolk's motes and the game's puffs, sparks and ripples |
| `GodPresenceShows.cs`, at a presence's start and turns | steam at the vents, ripples at the croak, glints along the coin trail, a cold vapour by the walls | the game's puffs, ripples and glows |
| `Gods/Presence/GodTrails.cs`, behind a walking god | sparks, water, a puff of snow, petals and seeds, a soft light; water where a spring is made | the game's and A RimWorld of Magic's |
| `Gods/OnMap/OwnPip.cs` (the machine that won't stop, the console in the night, the turret, the mended machine) | sparks and a glint | the game's sparks |
| `Gods/OnMap/OwnSmoulder.cs` (silver down the shaft; the heat under the rock) | glints and steam; steam | the game's warm air |
| `Gods/OnMap/OwnHollin.cs` (healroot round the old tree) | her own at each plant | a puff of earth |
| `Gods/OnMap/OwnDucat.cs` (the coins laid, the purse given, the beetle's coin) | glints | the game's glow |
| `Gods/OnMap/OwnHush.cs` (the cold breaking after a vigil) | vapour off the thawing snow | a pale haze |
| `Gods/OnMap/OwnMurmur.cs` (the frogs coming) | drips and a splash | a puff of earth |
| `Gods/OnMap/OwnRound3.cs` (the foxfire; the work done in the night; the tide) | green wisps; sparks; water | Rimfolk's light; the game's sparks and splashes |
| `Gods/OnMap/OwnRound8.cs` (the fish in the rain; the snow banked) | splashes; puffs of snow | the game's splashes and air |
| `Gods/OnMap/Between/` (Smoulder's praise, Murmur's splash, Pip's mending, Hollin's saplings, and the soft lights of Helios, Ducat, Pip and Hush) | the god's own, water on the splashed, sparks | the game's sparks, splashes and dust; Rimfolk's lights |
| `Gods/OnMap/GodGifts.cs` (a gift left, a gift felt) | the god's own | the game's glow |
| `Gods/World/GodHealth.cs` (a sickness eased in the night; silver sunk) | soft glows; glints beside the warm patch | the game's healing sign; the warm patch alone |
| `Gods/World/GodVoid.cs`, `GodWorldGifts.cs` (the Hunger paid and taking; a god's gift and its undoing) | the god's own (the Hunger's: mist and wisps) | the game's psychic sign |
| `Gods/Among/MurmurFishers.cs`, `Gods/Touch/GodTouchEffects.cs` (fish given back; water come up) | water's own | the game's splashes |
| `Gods/Belief/PawnGodsActs.cs` (a believer's own rite) | sparks at the machine, a splash for the cup, a light over them | the game's sparks, splash and sign |

### Shrines and offerings

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Gods/Worship/WorshipJobs.cs`, someone praying at a god's place (and a rite, a service, a pilgrim) | every other time a soft ring of light on the ground at the shrine, and a light or two drifting up, in its god's colour; with no shrine, a light over them | the game's meditation sign |
| `Gods/Worship/Worship.cs`, Glow (the light where a god acted: signs, offerings found, rites, vows, festivals at a shrine) | a soft ring of light in the god's colour and a few of its own (its wrath's, with no ring, when dark), A RimWorld of Magic's holy light beside them | A RimWorld of Magic's light, else the game's sign |
| `Gods/Worship/Offerings.cs`, an offering set down | glints off silver or gold; embers rising off the place when it is a lit fire (a brazier, a campfire, a hearth given to the god) | nothing (as before) |
| `Gods/Worship/OfferingWays.cs`, each god's way of taking it | Smoulder's crack: embers rising; Hollin's sapling: her own; Morel's rot: pale spores; Pip's mending: sparks; Cirrus's taking up: sparkles flying straight up; Hush's frost: snow sparkle; Selene's and Helios's light: soft lights; Murmur's well: water's own; Ducat's gift given on: glints in the visitor's hands | Rimfolk's motes and the game's puffs, sparks and ripples |
| `Gods/Saints/SaintsPlaces.cs`, `Gods/World/GodPeoples.cs` (praying at a saint's place; a people's pilgrim kneeling) | the shrine's ring and lights; a light over them | the game's meditation sign |

### The dead and remembrance

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Gods/GodDeeds.cs`, a eulogy over one of the colony's dead in a grave | memory lights rising off the grave | nothing (as before) |
| `Gods/Worship/GodRites.cs`, a funeral of the game's own ended at a grave | memory lights rising off it | nothing (as before) |
| `Touches/VisualTouches.cs`, Candle (someone remembering at a grave: a visit, a day of remembrance, the mourners after a burial, a vigil) | now and then a memory light off the grave, every few seconds at most, only over a grave that holds someone | the candle glow alone (as before) |
| `Gods/OnMap/OwnHush.cs`, Hush's frost on the newest grave | memory lights | nothing (as before) |
| `Gods/Presence/GodPresenceShows.cs`, the dead gods' nights (Morel's spore-fall, Tamiu's watch) | now and then a low mist over a grave in view and a memory light | nothing (as before) |
| `Gods/OnMap/MogsWays.cs` (Tamiu's keeper sitting the night by a grave; the wrapped dead lying down as dust) | a low mist and a memory light; a memory light where they lay | nothing; the dust alone (as before) |

Quiet Wonders lights the game's own grave visits (its JobDriver_VisitGrave) and a death's anniversary at the grave itself
(QWLife); Rimfolk doesn't do those again. Its own visits and remembrances are other jobs, which Quiet Wonders doesn't see.

### The festivals

| Place | With Quiet Wonders | Without |
|---|---|---|
| `Gods/OnMap/OwnFeasts.cs`, the Greening (Hollin) | petals and pollen at each sapling set and round the meal under the oldest tree | Rimfolk's green light; nothing at the meal |
| the Deep Silver (Smoulder) | glints as the silver goes down | the game's warm air |
| the Letting Pass (Bellwether) | seeds, pollen and a butterfly over the long grass while the herd grazes | nothing |
| the Turning Under (Morel) | steam off the pot of stew, and at the stove while it cooks | the game's sparks |
| the First Spark (Pip) and the Shuttered Night (Undertow) | sparks at the machines; moths and fireflies at the lamps lit for the night | the game's sparks; nothing at the lamps |
| Hush's silent supper | snow sparkle round the supper (snow under the open sky, white sparkles under a roof) | nothing |
| Selene's watch | nothing (nothing on the map but the watch) | nothing |

Petals, seeds, butterflies, moths and fireflies show at a festival only while it is warmer than 5 °C out of doors.

## Shared files touched

- `Source/ColonyCouncil/Touches/VisualTouches.cs` (Candle): one line, the memory light at a grave.
- `Tools/Tests/Tests.csproj` (QWGodsMath.cs linked) and `Tools/Tests/Program.cs` (QWGodsTests after QuietWondersFxTests).
- Not touched: `QuietWondersFx.cs`, `QuietWondersFxMath.cs`. Two things in them the gods worked round: the shared table's
  Storm effects use `QW_LitFlake`, which is Quiet Wonders' snowflake in lamplight (its rain is `QW_LitRain`), and
  `ShowWith` always turns an effect at random, so `QW_LitRain` (a slanted streak) can't be shown the right way through it;
  the gods' Storm shows falling drops (`QW_Drip`), swirls and a glint instead.

## Not tried in the game

Nothing here was seen in a running game; it is built against the 1.6 reference assemblies and checked by the tests (every
name in the player's catalogue, every place keeping the game's own). Worth a look in play:

- how large and how bright each effect is at the sizes and tints given (the shrine's ring, the memory lights, the low mist,
  the god's colours on the lights), and whether the scatters read well at a god's great moment (nine effects);
- the falling drops for the Storm, and Quiet Wonders' moths at a lamp indoors;
- whether the presence's effects (every 40 to 60 ticks, now and then) are too many or too few on a busy map;
- an Ideology funeral ending at a grave, a eulogy with the body in a grave, a visit to a grave, a day of remembrance;
- the lamp nights' moths and fireflies, and the Greening's petals round the meal.
