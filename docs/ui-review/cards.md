# The cards, reviewed for looks

The player's rule since 3 December 2026, "Looks matter": the game's own icons beside what they name, distinct forms for
what is compared or tracked, Rimfolk's UiKit tokens. This is the review of the card windows (a thing's, a person's, a
place's and a people's card, the colonist, item and weapon cards), the event card, the letters (read again, and written to
a neighbour), the gods' card, the Almanac and a portrait's About window. Preview: `docs/ui-review-cards-preview.png`
(`python3 Tools/ui_review_cards_preview.py`). Tests: `Tools/Tests/UiReviewCardsTests.cs`.

## Verdicts

| Window | Verdict | What and why |
|---|---|---|
| The card window and its way back (`UI/Cards/Window_Card.cs`, `Nav.cs`) | keep | A large picture or portrait at the head, the title and line, chips, then sections and acts, with back and forward. The frame is already designed. |
| A card's head chips (`UI/Cards/CardModel.cs`, `CardView.cs`) | improve | A chip that leads to a town, a camp, a person known only by name, or a people without a given icon had an empty square where its picture goes. Each now shows the picture of what it leads to. |
| A card's sections (`UI/Cards/CardSections.cs`) | keep | Bars, chips, small timelines and the things' own icons are already there. |
| A card's preview on hover (`UI/Cards/Previews.cs`) | keep | The look stays. The hint at its foot was translated every frame; it is now made once. |
| The colonist card (`UI/ColonistCard/*`) | keep | The portrait, the needs and skills as bars, passion icons and the gear by its own pictures. |
| The item card and the apparel card (`UI/ItemCardWindow.cs`) | improve (small) | "For Mara" was a heading in words only, and the menu to choose a colonist was a list of names. The colonist now has their face before the heading, and the menu shows each colonist's portrait. |
| The weapon card (`Weapons/WeaponCardWindow.cs`) | improve (small) | The same as the item card: the colonist's face before "For Mara", and portraits in the menu. |
| The event card (`UI/EventCards/*`) | improve | Each line of what an answer costs or risks was a coloured dot and words. A line about silver now shows the game's silver, goods show the thing's own icon, goodwill shows the people's icon in their colour, and a line about one of the people the letter is about shows their face. "See also" had the same info mark on every link. Each link now shows the picture of what it opens: the thing, the people, the place, the faith, or any def the game draws an icon for. |
| Letters read again (`Letters/LetterReadWindow.cs`) | improve | Only the title said who the letters are with, and each sheet was headed in words. The window now opens with the correspondent's face, ringed by their regard, with a preview on hover and their card on a click. Beside it are their name, their people by icon and colour, and their regard as a chip. Each sheet's head shows its writer's face. |
| The letter window (`World/NeighboursPanel.cs`, `Dialog_NeighbourLetter`) | improve | The window had the recipient's face already. Now their people show by icon and colour beside their regard. "Ask for" shows the game's medicine and food of their age. The writer and the rider have their faces before their buttons, and every menu of people (the town's others, the writers, the riders) shows portraits. |
| The gods' card (`Gods/Presence/GodCard.cs`) | keep | Dark paper and gold, the god's name in its colour or veiled, the colony's sign, the words and the way to the place. The look is the gods' own, and the gods are unseen, so it shows nothing more. Its words were resolved every frame; they are now made once. |
| The Almanac (`Almanac/Window_Almanac.cs`, `AlmanacPanel.cs`) | improve (small) | The parts about the game's expansions (Royalty, Ideology, Biotech, Anomaly, Odyssey) had Rimfolk's glyphs. They now use the game's own expansion icons, in their own colours, slightly faded while the part isn't chosen. This applies in the list of parts, the folded strip, the list of pages and a page's head. Rimfolk's own parts keep their glyphs. |
| A portrait's About window (`UI/Faces/PortraitAboutWindow.cs`) | improve | "met" and "not met" were coloured words at the far right. They are now pills in their colours. How far a picture is from the pawn's looks was a column of ten numbers. Each part now has a bar beside its number, measured against the largest part, so what weighs most shows at a glance. The sum keeps only its number. |

## What changed

### The kit (`Source/ColonyCouncil/UI/UiKitCards2.cs`, `UiKitCards2Math.cs`)
- `PictureOf`: an answer line's picture by its kind. Silver uses the game's silver; goods use the thing with that label; a
  people uses the faction with that whole name (never a hidden one or the colony's own). All are drawn through
  `UiKitRegion.Picture`, the region review's kit.
- `LinePicture`: a line's face, ringed in the line's colour, or else its picture. Both are faded where the answer can't be
  chosen.
- `LinkPicture` and `DefHasIcon`: a "See also" link's picture. It is the thing's own, the people's, the world object's or
  the faith's icon in its colour; for any other def, the game's own icon drawing.
- `ChipPicture` and `PictureChip`: a card chip's picture. For a person it is their face; when only their name is known, it
  is their people's icon. A town or camp uses its world icon, and a people its icon. The chip keeps the kit's frame, link,
  preview and card. Where no picture is found, it keeps its old picture.
- `FaceHeading`: a section heading with the colonist's 20 px face before it, ringed as the kit rings colonists, named on
  hover. Without a colonist it is the plain heading.
- `PawnOption`: a menu option with the colonist's portrait, as the game's own menus show people.
- `ExpansionIcon` and `AlmanacIcon`: the game's expansion icon for an Almanac part. It is loaded softly through its
  `ExpansionDef` and found once. Where the game has none, the part keeps Rimfolk's glyph.
- The pure rules (`UiKitCards2Math.cs`, linked into the tests):
  - which picture a line takes (silver, goods, goodwill, else the face of exactly one of the letter's people by their whole
    name; two of the same name show neither face);
  - where a card's lines start their words, so they all start together;
  - which Almanac part is an expansion;
  - a part's share of a portrait's distance;
  - the sizes.

### The windows
- `UI/EventCards/EventCardModel.cs`, `EventCardWindow.cs`:
  - Each cost or risk line takes its picture or face when the card is built. The gamble's own line keeps its dot alone.
  - Lines are measured as they are drawn, each at least its picture's height.
  - "See also" links show their pictures, else the info mark as before.
  - Nothing is looked up while drawing.
- `UI/Cards/CardModel.cs`, `CardView.cs`: chips find their picture when the card is built, unless one was given, and are
  drawn with `PictureChip`. State chips are unchanged.
- `UI/Cards/Previews.cs`: the hint at the foot is translated once.
- `UI/ItemCardWindow.cs` (and the apparel card through it), `Weapons/WeaponCardWindow.cs`: the colonist heading uses
  `FaceHeading`, and the menu of colonists uses `PawnOption`.
- `Letters/LetterReadWindow.cs`:
  - A head under the title, made once when the window opens: a 44 px portrait ringed by regard, their name, their people's
    chip, and their regard as a chip in its colour. The portrait previews on hover and opens their card on a click.
  - Each sheet's head has a 20 px face: the colony's writer (the letter's own, else the colonist of that name) or the
    correspondent. Their sheets stay set in as before.
- `World/NeighboursPanel.cs`:
  - The recipient's people show as a chip before their regard.
  - The help radios have the game's pictures, worked out with the window's other lines twice a second.
  - The writer's and the rider's faces sit before their buttons, and the menus of people use portraits.
- `World/NeighbourLetters.cs` (additive): `HelpLook` gives the picture of the help a letter can ask for. Medicine is of the
  age they would send it in, by the same rule as what they send, and food is food that keeps on the road in their age. The
  help actually sent still picks from every mod's things of that age.
- `Almanac/AlmanacPanel.cs`: every place a part's icon shows uses `AlmanacIcon`. "Everything" keeps the Almanac's glyph.
- `UI/Faces/PortraitAboutWindow.cs`:
  - The rules' met or not met is a pill.
  - The distance's column is wider (560 at most, so the longest part names fit). Each part has its name, a bar against the
    largest part, and its exact number. The sum has its number only.
- `Gods/Presence/GodCard.cs`: the card's words are resolved once. Nothing else changed, so it reveals nothing new.
- `Tools/preview_icons.py`: the five expansions' icons were added to its names.

Nothing new is saved. No page address, Almanac keyword, word or behaviour changed, and no new words were needed. Both of
Rimfolk's looks are kept: the chips use the kit's frame, and the game's own frame when Rimfolk's own look is off.

## Seen but left
- The card window's "Back" and "Open in its window", the gods' card's buttons and the Almanac's part names are translated
  every frame. That is a small cost, not a look. The card window and the Almanac's frame are shared with the other pages.
- The letter window's ways of sending ("A letter by hand", "By our own rider", "A call on the console") are radios without
  pictures. The game has no fitting icon for a letter or a call, and Rimfolk's glyphs would be pictures of its own.
- The expansions' icons are the game's own `ExpansionDef` icons, but they could not be seen in the game here. The preview
  shows them as the RimWorld wiki keeps them. If one looks wrong at 16 px, the part falls back to Rimfolk's glyph by
  dropping its name from `UiKitCards2Math.ExpansionOf`.
- An event card line about several people, or about everyone, keeps its dot alone. A band of faces would crowd a line
  that is one row of tiny words.
- The colonist card was already up to the standard and is kept as it is.
