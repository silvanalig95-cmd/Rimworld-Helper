# The region window, reviewed for looks

The player's rule since 3 December 2026, "Looks matter": the game's own icons beside what they name, distinct forms for
what is compared or tracked, Rimfolk's UiKit tokens. This is the review of the region window's pages (Map, Weather,
Peoples, Here and away, World events, the Gods' book, World history). Preview: `docs/ui-review-region-preview.png`
(`python3 Tools/ui_review_region_preview.py`). Tests: `Tools/Tests/UiReviewRegionTests.cs`.

## Verdicts

| Page | Verdict | What and why |
|---|---|---|
| Map, the region map (`UI/Region/RegionMapView.cs`) | keep | Towns, camps and caravans already by the game's world icons in their lens colours, with rings, lines, a legend and the chosen people's towns lit. |
| Map, the lens lists (`UI/Region/MapView.cs`, `LensModel.cs`) | improve | Rows already have the place's icon, a state chip, a trend arrow, the distance and "Show". The Stance and ties list named a town's known people only in words; their faces now come before their names. |
| Peoples, the list (`PeoplesView.cs`, `PeoplesList.cs`) | keep | Each people's row has its icon in its colour, a stance dot, a regard bar, trend arrows and a mail count. |
| Peoples, the web of who stands with whom (`PeoplesList.cs`) | improve | The peoples were plain dots of their colour, hard to tell apart at a glance. Each is now its own icon in its colour, the chosen one larger. |
| A people's page: head, Overview, People, Dealings, History (`PeoplePage.cs`) | keep | Portraits of the people known by name with regard rings, chips, bars and the dealings' timeline are already there. |
| A people's page: Towns (`PeoplePage.cs`) | improve | The head of each town was named only in words, and the row worked out its words and reach lines every frame. The head is now shown by their face, ringed by how they regard the colony, and the lines are made once a second. |
| Peoples, Faces mode (`WorldPages.cs` LettersPage, `WorldPanel.cs`) | keep | Portraits and the things' own icons in cards already. |
| Here and away (`HereAndAwayView.cs`) | improve | People here and away were lines of text, a caravan's people were listed again one line each, and a caravan had a generic glyph. Each person now has their portrait. Each caravan has the game's caravan icon, a pill for moving or resting, and a chip for the town it is heading to with that people's icon. Its people show as a band of faces under it. |
| World events (`WorldEventCards.cs`) | improve | Changes such as "-40 silver" and "+100 wood" had only an up or down arrow. Each change now has the game's picture of what it names: the item, the people in their colour, or the town by its world icon. The signed amount is in the colour for up or down. |
| Weather (`WeatherPage.cs`) | improve (small) | Approved this week, with one gap: the chips about the colony's crop, solar panels and wind turbines used Rimfolk's glyphs. They now show the game's pictures of the colony's own crop, panel and turbine, whichever mod they come from, and keep the coloured dot for what the chip means. The rest of the page is unchanged. |
| The Gods' book (`Gods/GodLorePage.cs`) | keep | It is a holy book, made text-only by the player's wish, with drop caps, ornaments, signs and margins. It shows only what the colony saw, was told or believes, and this review adds nothing to it. |
| World history (`WorldPages.cs` WorldHistoryPage) | improve | Every line had only a kind glyph, so it took reading to see who a line was about. Each line now has the icon of its people in their colour, named on hover. The colony's own lines and hidden peoples' lines have none. |

## What changed

### The kit (`Source/ColonyCouncil/UI/UiKitRegion.cs`, `UiKitRegionMath.cs`)
- `UiKitRegion.Picture`: a picture from the game, drawn in its own colours. `Of(ThingDef)` uses the thing's own icon, through
  the game's icon drawing, for any mod's thing. `Of(Faction)` uses the people's icon in its colour. `Of(WorldObject)` uses
  the world icon of a town, caravan or camp in its colour. Pictures are drawn only on repaint, and the colour is reset
  afterwards.
- `ChangePill` / `ChangePills` / `ChangeWidth`: a world event's change as a chip. It shows the picture, the amount in the
  colour for up or down, and then what changed, in ink. The picture comes from the label: the thing with that name (silver
  and stored goods first), else the people whose name appears whole in the words, else the town. It is worked out once per
  label and kept, with at most `CacheMost` labels. A label with no picture is drawn as the kit's own pill, as before.
- `PicturePill` / `PicturePills`: a pill with the dot of its colour and a picture. Without a picture it is the kit's own pill.
- `Band`: a group's faces in a row, using HiredUi's band (each face ringed by how that person is). It shows as many as fit,
  then "+N".
- The pure rules (`UiKitRegionMath.cs`, linked into the tests) cover:
  - splitting a change into its amount and what changed;
  - finding the longest name that stands whole in the words;
  - how many faces fit in a band;
  - which party of a history line gives the line its people's icon;
  - the sizes.

### The pages
- `UI/Region/WorldEventCards.cs`: a step's and an ending's changes, and the changes in a card's head, use the new chips.
  What holds while an event lasts stays as the kit's pills.
- `UI/Region/HereAndAwayView.cs`:
  - Here from outside and the colony's people away are drawn as face rows: a 28 px portrait ringed in the row's colour,
    with a preview on hover and the person's card on click. The row's words are drawn as before.
  - Each caravan is a card. It shows the game's caravan icon (or the trader glyph as a fallback), its name as a link, a
    pill for on the move or resting, "to" and the town's chip, and its people as a band of faces. "Show" puts it on the
    region map, and a click opens its card.
  - People who travel with a shown caravan are no longer listed again one line each.
  - The lists are sorted only when something changes, and the words are made once.
- `UI/Region/PeoplesList.cs`: the web's marks are each people's icon in its colour, on a small disc of the ground. The rings
  for war with all and for the chosen people are set around the icon. A people with no icon keeps its dot.
- `UI/Region/PeoplePage.cs`: the Towns tab shows the head by a 20 px face with a preview, ringed by their regard. The
  "speaks for it" words and the reach lines are made once a second with the town's news, where before they were made every
  frame.
- `UI/Region/LensModel.cs`, `MapView.cs`: the Stance and ties list keeps the faces of the people known by name that the row
  names (up to four), each ringed by their regard. They are drawn before the line, taking at most 40 per cent of it.
- `UI/WorldPages.cs`: World history's rows show the people the line is about, by their icon in their colour, with the name
  on hover. That is the first people among the line's parties, else the first town's people. The colony and hidden peoples
  get no icon. The text moves 18 px to make room.
- `UI/WeatherPage.cs`: the chips about crops, solar panels and wind turbines carry the game's pictures. These are the
  colony's own crop and the first panel and turbine it has, found by the game's power parts, so any mod's work alike.
- `Languages/English/Keyed/Rimfolk_UiReview_Region.xml`: one word, "to", before the town a caravan is heading for.

Nothing new is saved. No page address, Almanac keyword or behaviour changed. Both of Rimfolk's looks are kept: the chips use
the kit's frame, and the game's own frame when Rimfolk's own look is off.

## Seen but left
- The Gods' book's paragraphs, the diplomacy rows (`DiplomacyPanels.Row`) and World history's filter labels measure or
  translate their text every frame. That is a cost, not a look, and the diplomacy rows are shared with the other diplomacy
  pages.
- The gifts in the Gods' book keep only their label, with no def, so they can't show an icon without changing saved data.
- The raiders' camp "Pay N silver" button keeps the amount in its words. It is the camp's own action button, shared across
  the camps.
- A colonist held by another people is still a line in Here and away. Their row links to the people, not the person, and
  the row comes from the diplomacy model.
- Distances in the Map lists and the Peoples rows stay as words ("2 days"), next to the place's icon and its "Show" button.
  A travel bar would need the routes' days for every row, every second.
