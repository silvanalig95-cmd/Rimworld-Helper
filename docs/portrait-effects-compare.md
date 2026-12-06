# The large portrait's effects against the preview page

The player, 5 December 2026: "I also want you to really, really have the visual effects on the pawn's portrait as much
as possible, if not one-on-one exactly the same, on the level in as in the artifact that you created to show me the
preview ... on the level of animation and impact and how it looks like and the options."

This page compares, effect by effect, what the preview page draws with what the game drew before this change and what it
draws now. The side-by-side sheet is `docs/portrait-effects-preview.png` (the page on the left of each pair, the game on
the right).

## Since 6 December 2026 (0.434.0): drawn to the page's numbers

The player, 6 December 2026: "Please ensure all the effects are really shown exactly the way as in the preview as much
as you can ... the lighting, how it's only part of the body that's then kind of highlighted and everything, and the whole
atmosphere, it's much more realistic in this preview." The tables further down describe the pass of 5 December; this
section says what changed after it. The numbers are the page's own (its script), each version centred on them.

| Effect | Page | Game now |
|---|---|---|
| Light on the person (hearth, dawn, dusk, night) | added ('lighter') across the person's side, full at 5% of the picture, gone at 40%; (255,160,80) 0.6 x flicker, (255,200,150) 0.45, (255,140,70) 0.5, (140,170,255) 0.45 then (20,30,70) 0.35 over the person | the same: a lit copy of the picture baked per light (`PortraitPersonMath.Lit`, `Across` full at 3% of the person's width, gone at 40%) drawn at the light's strength, which adds it; the night's blue laid over after |
| Wet | five diagonal bands (190,215,255) at 0.22, moving at T x 0.08 | five slanted bands at 0.22 at the page's pace (`Slant`) |
| Snow cap | thicker with what settles | layered by how much has settled |
| Frost | (225,245,255) at 0.95, inner glow | top, rims and sides at 0.95 |
| Sick | the head (150,185,120) at 0.32 | the head at 0.32 (new head mask), the body 0.08 |
| Bleeding | a cut, blood running, a stain (90,0,0) at 0.5 | the same (`Wound`), the pulsing edges weaker |
| Asleep | the whole picture (10,15,40) at 0.35, the figure breathing 1.2% either way over 5.7 s | the whole picture at 0.35 once; the breath 2.2% from out to in over 5.7 s |
| Window light | in front, 0.28 to 0.04 | in front too, only in a room open to the sky somewhere |
| Rain | the page's line drops, its count at every lean | line drops in a frame turned by the slant (`RainDrops`, `RainSeen`), four depths |
| Psychic and healing rain | the rain plus (160,110,255) 0.08 + 0.05 sin, (120,255,160) 0.06 + 0.04 sin | the same; levels at least 0.6 |
| Ash, dust | (110,95,80) 0.22, (200,170,110) 0.18 | the same |
| Snow | the page's flake counts, sizes and fall | `SnowFlakes`, new flake tiles, a near soft layer, whiteout to 0.78 |
| Cloud shadows | three soft blobs (20,25,35) at 0.3 drifting | the same; a cloudy day no longer darkened twice |
| Moonlight, eclipse, toxic, heat | (20,35,90) 0.3, (10,8,8) 0.35, (130,170,40) 0.22, (255,200,120) 0.1 | 0.3 x the moon's light, 0.39, 0.26, 0.12 with 0.06 at the foot |
| Darkness | dark around the person to 0.93 | the same texture at 0.93 |
| Corners | always darkened, radial 0.35 W to 0.85 W, black 0.45 | always at 0.45 while the backdrop is alive, drawn last |

Not matched: the hurricane keeps its own angle (55 to 74 degrees) and a back layer; falling pieces are about 88% on
screen (they enter and leave at the edges); the corners' texture is 4:5 and stretches a little on other shapes; the
effects on the person show on painted pictures only; splashes (2) and breath (10) are not built.

## How it was compared

- The page was opened in a headless browser at 400 px across and stepped frame by frame; each scene was shot after a
  few seconds of play.
- The game's own effect code (`FaceEngineFx.cs`, `FaceEngineFxNear.cs`, `PortraitFxMath.cs`, `PortraitFxSprites.cs`,
  `PortraitPersonMath.cs`) was compiled against a small software stand-in for Unity's interface drawing (alpha blending
  only, as the game draws) and run on the page's own backdrop and figure for the same number of frames. Only the game's
  scene reading (the map, the weather, the pawn) is replaced by the scene's numbers.
- Sizes below are shares of the picture's width (W) or height (H), alphas from 0 to 1. "Before" is the game at commit
  2d748b37, "now" is this change.
- The large portrait is 192 px across by default (96 to 360); the page drew at about 400. Anything under 2 px at 192
  was lost, so pixel floors were added where the page relied on its size.

## Where the game was weaker, and what changed

### Rain (drizzle, rain, downpour)

| | Page | Before | Now |
|---|---|---|---|
| Drops | 20 + 220 x strength in front, 0.6 of that behind | 22 near, 46 middle, 70 far at full, but the refill rate kept pools under half full and the spawn frame was 1.9 W wide, so about half fell outside | 56 near, 60 middle, 90 far at full; pools refill at their number over the drop's life; drops placed only in the frame the slant needs (`RainFrame`) |
| Mass behind the drops | none (the count is the mass) | none | two repeating sheets of fine streaks per layer, the second from about two thirds strength (`SheetShares`), two draws a layer |
| Streak | solid line, 1 to 1.3 px, length 0.073 H in front | fading sprite, length 0.13 H near | solid line sprite (`Line`), at least 1 px wide and 3 px long, 0.115 H near |
| Strength | 0.62 in front, 0.34 behind | 0.5 near, 0.4 middle, 0.28 far | 0.62 near, 0.44 middle, 0.32 far |
| Speed | about 3.4 H a second in front | 1.7 H near | 2.8 H near |

Visible drops at full rain went from about a fifth of the page's to about the same. A drizzle stays a few drops (no
sheet below 0.35).

### Lightning

- Page: a white fill over the whole picture, 0.75 for 0.16 s, 0.15 for 0.09 s, 0.55 for 0.09 s, then fading over
  about 0.3 s, every 3 to 7 s. No bolt.
- Before: a fill of 0.24 in front and 0.4 behind, following the map's own flash, no strobe.
- Now: 0.66 in front and 0.45 behind, as bright as the strongest of the map's own flash and a strike pattern by version
  (`PortraitFxMath.Strike`): once; hard and quick flickers; soft flickers; a distant glow; the page's own pattern
  (bright, a short dark gap, bright again, fading); soft and lingering. The game's bolt is kept.

### Snow and blizzard

- Page: 30 + 330 x strength flakes, radius 0.25% to 0.65% W, alpha 0.88, falling about 0.17 H a second, drifting with
  the wind; soft near bokeh; a whiteout fill above three quarters strength.
- Before: about a third of the page's visible flakes, many under 2 px and at 0.5 to 0.8 alpha.
- Now: far 75, near 36, nearest 8 at full (by version), flakes at least 2 px (2.6 near), alpha 0.65 to 1; the soft
  near flakes 0.3 to 0.45 (were 0.18 to 0.3); two drifting flake sheets behind them for the mass; the whiteout fill in
  front kept.

### The mods' weathers

| | Page | Before | Now |
|---|---|---|---|
| Psychic rain | violet rain in two layers and a violet tint 0.08 to 0.13 | 70 far, 22 near, few showing on its darker sky, its glints, no tint | 90 far, 40 near, drops 1.35 x stronger, its sheet, its glints, a tint 0.1 in front, 0.05 behind, slowly pulsing |
| Healing rain | green rain and a tint 0.06 to 0.1 | drops and motes, no tint | drops, motes and a tint 0.08 in front |
| Ash rain | 120 ash flakes, tint 0.22 | ash, no tint | 60 far, 24 near, at least 2 px, tint 0.14 in front |
| Toxic fallout | tint 0.22, 60 motes | 24 motes, a tint 0.08 in front | 40 motes, a tint 0.16 in front |
| Dust in the wind | tint 0.18, 120 grains | 44 grains | 70 grains (at least 1.6 px), a tint 0.11 in front |
| Hurricane, hail, petal storm | as rain, hail 90 pellets, 40 petals | kept | kept, with the rain's frame and refill; hail at least 2.2 px |

### The air

- Fireflies. Page: 16, each a glow 8% W across at 0.9, blinking. Before: glows 2.5% to 7% W at 0.7, 3 in front. Now: far
  glows 7% to 10% W, near 11% to 15% W at full strength, 8 in front (10 for the swarm), a bright body of at least 2 px.
- Leaves and petals: about as many as the page's (near leaves 7, the petals' glints 14); their own leaf and petal
  shapes kept.
- Moths at a light. Page: a light glow 0.55 with a bright dot. Before: glow 0.32, no lamp. Now: glow 0.5 and the lamp's
  bright point 0.95.
- Spring pollen: motes now 3% to 6% W (were 0.8% to 1.6%).

### The sky's light

| | Page | Before | Now |
|---|---|---|---|
| Low sun | a warm gradient 0.32 from the sun's side over all; on the person a broad warm light from that side | 0.16 over all; on the person the edge only | 0.32 over all; on the person a broad light across the sun's side (new side masks) at 0.34 and the edge at 0.5 |
| Moonlight | a blue tint 0.3, the person darkened and lit from the side | a cool wash 0.11, the person's edges 0.26 | left as the night fix of 5 December 2026 has it (wash 0.07, edges 0.18, top 0.2, the person in the dark up to 0.6 darker): the player asked for night to look like night, so here the page does not win |
| Aurora | three wavy bands at 0.25 to 0.37 | 40 columns of curtain, 0.5 and 0.3 | the same curtains at 0.68 and 0.42, a little taller |
| Heat wave | rows of the backdrop swaying about 0.45% W, a warm tint 0.1 | the sway in shares of the portrait's width, under a pixel at 192 | the sway at least as far as on a 420 px picture (`ShimmerPixels`), in rows of about 4 px (`ShimmerRows`, 24 to 90), a warm fill 0.06 and a warm foot 0.12 |
| Clouds, eclipse, darkness | | kept | kept |

### Indoors

- At the hearth. Page: a warm radial light from the fire's corner 1.15 W wide at 0.35, flickering; about 40 embers
  rising in front of the person, sparks, a smoke thread; on the person a warm light from the fire's side. Before: a side
  glow 0.09 and a radial glow 0.2; embers mostly behind the person (5 in front); on the person the edge only, body 0.05.
  Now: the radial glow 0.3 and 2.3 W across from where the fire is, the side glow 0.07; 26 embers in front (at least
  2.4 px, a soft glow round each), more behind; on the person a broad light across the fire's side at 0.4, the edge 0.55,
  the body 0.08, all flickering.
- Window light. Page: a shaft 0.28 at its top fading to 0.04, 40 motes. Before: the game's shafts about 0.12 at their
  brightest. Now: 1.65 x stronger, about 0.2.

### On the person

- Wet. Page: five thin diagonal sheen bands 0.22 moving down, 18 drops running down (a line 0.02 H and a bead) while
  soaked, faint as they dry. Before: darker, a sheen on top and the windward edge, drips at the edges, splashes. Now, in
  addition: four soft sheen bands moving down at the version's pace (three thin layers each, about 0.08 at the middle,
  fainter as they dry) and up to 14 drops running down them (a bead of at least 2 px at 0.75 to 0.95 with a wet trail).
  The bands are level, not diagonal: the masks are drawn upright.
- Snow on head and shoulders. Page: a white band 2.8% H thick on the crown and shoulders at 0.95 with a blue-grey shade.
  Before: a soft glow along the top edges at 0.85. Now: a solid band (`PortraitPersonMath` cap firmed, lying a little
  over the edge), 0.95 to 1, with a blue-grey shade 0.45 just under it.
- Freezing. Page: a frosted band 0.95 inside the outline. Before: edges 0.45, top 0.5. Now: edges 0.68, top 0.75 (0.95
  for the heavy rime), a little rime on the cap for that version.
- Asleep. Page: the whole picture darkened 0.35 after the person. Before: the person tinted 0.2. Now: also a dark fill
  over all at 0.24 (0.3 for a deep sleep) and the corners shaded, breathing slowly by version.
- Sick, too hot, bleeding: about the page's strength already; kept. The page's dark rings under the eyes and the cut
  with blood running are drawn on a figure whose face it knows; a painted picture has only a guess at its head, so these
  stay out.

### Shaded corners (new)

The page darkens its corners always, 0 inside 0.35 W of the middle to 0.45 at 0.85 W. The game had none. Now the corners
are shaded only with weather or dim light (`PortraitFxMath.Vignette`, up to 0.42 by the strongest effect), none under a
clear quiet sky. Whether it should be always, with effects, or never is a question for the player.

## Where the game is richer, and kept

- Every weather and light has five or six versions, each with its own way of moving, angle, rhythm and pattern
  (`PortraitFxMath.Motion`), chosen by the weather's spell or the day; the page has one each.
- Effects come in and go as the map changes (rain and snow eased as the game eases them, levels eased, a new version
  blended over the old), the rain's version follows its strength (`RainVersion`), and they show only where the backdrop
  shows open sky (`SkyCut`) and by the light where the person stands (`SkyLight`).
- Whiteout, hail, petal storm, darkness, eclipse, cloud shadows, the lightning's bolt, Quiet Wonders' own leaves,
  petals, fireflies, moths and snow where it is on, and the mods' weathers read by name.
- On the person, every effect is masked to the shape of their own painted picture; the page draws onto one figure it
  knows.

## What it costs

- Draw calls per frame on one large portrait (counted in the offline renderer): drizzle 65 before, 110 now; rain 120 to
  218; a heavy downpour version 163 to 315; snow about 60 to 67; blizzard 117 to 137; heat wave 38 to 79 (the shimmer's
  rows); hearth 65 to 120; aurora 86 to 87. Only one large portrait is drawn at a time.
- Memory: two more masks per painted picture shown (the side light, 192 by about 240 each), four small sheet textures
  (128 by 128) and a corner texture made once.
- No allocation per frame or per piece: every table is kept as a static field (the rain's depth tables, which were made
  at each call, too).

## Not tried in the game

Everything here was checked in the offline renderer and by the tests, not in RimWorld itself. Unity's texture filtering
of the thin streaks and flakes, the look of the side light and snow band on real painted pictures, and the frame time
with a downpour on a 360 px portrait are still to be seen in the game.
