# Interface review: Dialogs

The player, 3 December 2026: "please review all the current uis you have created for improvements like these. however, you
don't only have to change for the sake of changing something, it should be an improvement and where things are already
looking good and up to the standard, you can keep as is", and "ideally always use existing game images when possible".

This group covers Rimfolk's dialogs: a camp's talk and the camp card, a feast, a gift to an outsider, a new colony, handing
a colony over, landing elsewhere, the newcomers, Rimfolk's trade window and the market, the sales table, a journey's plan
and pick, a rider's pack, a role's clothes, the news, the search, a journal, the guest check, a scenario start, and the
small windows (the clock, the self check, arranging the bar, naming a defense line, the floating windows). The preview is
`docs/ui-review-dialogs-preview.png` (`python3 Tools/ui_review_dialogs_preview.py`). The checks are in
`Tools/Tests/UiReviewDialogsTests.cs`.

## Verdicts

| Window | Verdict | What and why |
|---|---|---|
| A camp's talk (`Dialog_Camp` in `Camps/CampUI.cs`) | improve | Who was at the camp was only in the words, and the prices were only in the button labels. Who is there now shows as faces under the camp's state. The colony's silver at hand shows as a silver chip over the gifts, and the gift, each hire and the paid ask to move on each have their price as a silver chip beside the button, with a red foot when the colony is short. The camp's own flavour text is unchanged. |
| The camp card (`CampPanel` in `Camps/CampUI.cs`) | improve | The card now shows who is there as faces between its name and its words, looked at once a second. |
| A feast (`Dialog_Feast` in `Diplomacy/FeastDialog.cs`) | improve | A guest was a name with their people in brackets. Each guest now has their face where the world ledger keeps their pawn, else their people's icon in its colour, ringed in their regard, with their people as a chip on the right. The prize shows its own picture and its worth as a silver chip; the prize button keeps its label. The meals were a long sentence. They are now a meter of the meals against those wanted (the sentence on its hover) and the cooked meals in the stores as chips by their own icons and counts. Who writes the invitations has their face beside the button. |
| A gift to an outsider (`Dialog_OutsiderGift` in `Outsiders/OutsiderMenu.cs`) | improve | The giver and the receiver show as pawn chips with an arrow. Each good's fit (suits them, fine work, against their beliefs) is a pill in its colour, and its worth a silver chip at the row's end. No goods is an empty state. |
| A new colony (`Dialog_Founding` in `Colonies/FoundingWindow.cs`) | improve | A founder's wish was a coloured word. It is now a pill (wants to go, wants to stay, torn; amber when the choice goes against it). A new section, the party, shows who goes as faces and the party's best in each skill as bars (two columns where there is room, any mod's skills, a skill nobody can do shown as nothing; who has it on hover). The newcomers' passage shows "at least so much each" as a silver chip over the sentence. |
| Handing over (`Dialog_HandOver` in `Colonies/HandOverWindow.cs`) | improve | Goes or stays and the wish were one line of words. They are two pills now. The head and the second have their faces beside their buttons. What stays was a sentence. It is now chips by the game's own pictures: a wall in its default material for the buildings, the growing zone's designator for the fields, silver for the goods' worth and one of the colony's animals, each with its count and the sentence on its hover (counted once a second). The checks are the game's own tick boxes with the "Yes" or "Not yet" sentence on their hover. |
| Landing elsewhere (`Dialog_Landing` in `Colonies/LandingWindow.cs`) | improve | Who comes was a sentence per side with the names. Each side now shows its label and its people as faces (an animal or a mech by the game's picture of it), the sentence on the row's hover. The starting kit was one comma line. It is now chips, each kind by its own icon in its material with how many, the whole line on the head's hover. Read with the plan once a second. |
| The newcomers (`Dialog_Newcomers` in `Colonies/NewcomersWindow.cs`) | improve | While the passage is paid, the sentence under the list becomes its home, the silver as a silver chip and the food as a chip with a meal's icon (a mod's meal or the base game's), the sentence on their hover, a scenario's need above it. A free or unpaid passage keeps its sentence. The game's own pawn editor is not changed. |
| Rimfolk's trade window (`Window_RimfolkTrade` in `Trade/Window_RimfolkTrade.cs`) | improve | The purse's numbers had no silver beside them. The silver's own icon now stands before them (none in a trade for the Empire's favour). The deal's summary said "You sell 36" and "You buy 4" with no goods shown. Under each, the goods now show as chips by their own pictures (as the game draws the thing, in its material) with their counts, the most worth first, at most six, then "and N more", made when the counts change. The net silver line stays as it was: the purse already shows it large. |
| The market (`Window_TradeMarket` in `Trade/Window_TradeMarket.cs`) | improve (small) | It already shows each good by its own icon, its price over the days as a small line chart, the changes signed and coloured, zebra rows and sortable heads. The price columns (last and best sold and bought) now have the silver's own icon before their heads, so the money columns read as silver at a glance without a coin in every cell. |
| The sales table (`Window_StallCounter` in `UI/Window_StallCounter.cs`) | improve | Prices were words ("120%, 99 each", "about 396 silver for all", "about 1,240 silver if it all goes"). A line's total is a silver chip at the end of its second line, the price is the percent and a silver chip of one, and the foot is a silver chip of the whole and the count of articles and lines. The old sentences are the chips' hovers. |
| A journey's plan (`Dialog_JourneyPlan` in `UI/JourneyDialog.cs`) | improve | The route was dates and days in words. Under them it now shows as steps: setting off, the place with its days when there is one, and home again with the trip's days when they come back. Made again only when the plan's length, place or way back changes. The people and the supplies were already drawn by their portraits and icons. |
| Choosing a journey (`Dialog_JourneyPick` in `UI/JourneyPick.cs`) | keep | Each kind already has its own icon and pills for its state. |
| A rider's pack (`Dialog_RiderPack` in `Post/RiderPackWindow.cs`) | keep | Each line already has its thing's own icon on zebra rows, the sections have their counts, and the road food has its icon in the header. |
| A role's clothes (`Dialog_RoleClothes` in `Faith/RoleClothesWindow.cs`) | improve | Each apparel already had its own icon. The words on the right ("the colony has 1 · the ideoligion's own") are pills now: whether the colony has one (warm when it does), and out of reach (sour) or the ideoligion's own (gold). |
| The news (`Dialog_News` in `UI/News.cs`) | improve | Each piece was a tinted line of words. It now shows who or what it is about: a person's face, a thing as the game draws it, a town or a site by its own world icon, found once a piece; a piece about nothing in particular keeps its line alone. |
| The search (`Window_Search` in `UI/Search.cs`) | improve | Colonists, people and peoples had their portraits and icons; places were all the world glyph. A place now shows by its own world icon in its colour (a town's people's banner, a camp's, a site's) on the portraits' disc, found once per search, the world glyph when it has none. |
| A journal (`Dialog_Journal` in `Journal.cs`) | improve | It was dates and paragraphs. Its writer now shows by their face, name and how many entries, the days run down a timeline with a dot for each (the newest gold), and an empty journal is an empty state with the journal's glyph. The parchment ink of the game's look is kept. |
| The guest check (`Window_GuestCheck` in `Integrations/GuestCheck.cs`) | keep | It is a checklist with the game's own tick boxes, indented by how the checks hang together, under its verdict. |
| A scenario start (`Dialog_ScenarioStart` in `Colonies/ScenarioStartWindow.cs`) | keep | A list of the loaded scenarios, grouped by where they come from, and the chosen one's parts under section heads with their glyphs (carried, not carried, never). The parts are the game's own words for a scenario's parts; drawing them as pictures would mean reading every kind of part, for a window used once a game. |
| The clock (`Dialog_Clock` in `UI/ClockWindow.cs`) | keep | A table of how long each of Rimfolk's passes takes, by the hour and the day: numbers for the player to read out, nothing that names a thing. |
| The self check (`Dialog_SelfCheck` in `UI/SelfCheck.cs`) | keep | A diagnostic report the player copies for a bug report; it is meant to be plain text. |
| Arranging the bar (`Dialog_ArrangeBar` in `UI/BarMore.cs`) | keep | It already lists each button by its own icon on zebra rows with an "on the bar" toggle each. |
| Naming a line (`Dialog_NameLine` in `UI/DefenseLinesPanel.cs`) | keep | One text field and two buttons. |
| The floating windows (`UI/FloatingWindows.cs`) | keep | Only the frame and position of other windows; nothing drawn of its own. |

## What changed

- `Source/ColonyCouncil/UI/UiKitDialogs.cs` (new, `DialogsUi`), on the planning kit's chips:
  - Money: a silver chip with the silver's own icon (`Silver`, `SilverWidth`), a red foot when short.
  - Things: a chip of a thing as the game draws it, a def by its own icon in its material, or a texture (`Item`, `DrawItem`, `Items` with "and N more").
  - People: a face (a person's portrait in their trust ring, an animal or a mech by the game's picture of it) and rows of faces.
  - Skills: a party's best in each skill (`Best`, worked out with the rows) and its bars (`Skills`).
  - A founder's wish as a pill, a check as the game's own tick box, and the game's growing zone designator for fields.
- `Source/ColonyCouncil/UI/DialogsLooksMath.cs` (new, pure, linked into the tests): a skill's tone and fill, the top goods and how many more, faces per row and their height, a route's steps.
- `Camps/CampUI.cs`: faces on the card (cached 1 s) and in the talk (with its rows), the silver at hand and each price as a silver chip.
- `Diplomacy/FeastDialog.cs`: guests' faces or people's icons with a regard ring and their people's chip; the prize's picture and worth; the meals' meter and chips (built with the list); the writer's face.
- `Outsiders/OutsiderMenu.cs`: giver and receiver as pawn chips, the fit as a pill, the worth as a silver chip, the empty state.
- `Colonies/FoundingWindow.cs`: wish pills, the party's faces and skills (worked out in `Refresh`), the passage's silver chip.
- `Colonies/HandOverWindow.cs`: goes or stays and wish pills, the head's and second's faces, what stays as chips (cached 1 s), the checks as tick boxes.
- `Colonies/Landing.cs`: `KitWords` became `KitCounts`, the kit as (thing, material, count) for the chips; `Colonies/LandingWindow.cs`: the sides as faces and the kit as chips, both read with the plan, the kit's sentence kept as its head's hover.
- `Colonies/NewcomersWindow.cs`: the paid passage as its home, a silver chip and a meal chip.
- `Trade/Window_RimfolkTrade.cs`: the silver's icon in the purse, the deal's goods as chips (made when the counts change).
- `Trade/Window_TradeMarket.cs`: the silver's icon before the price columns' heads.
- `UI/Window_StallCounter.cs`: a line's total, the price of one and the whole as silver chips, their words looked up once.
- `UI/JourneyDialog.cs`: the route as steps, its words cached by the plan.
- `Faith/RoleClothesWindow.cs`: the has, out of reach and kept words as pills.
- `UI/News.cs`: a picture beside each piece (cached per piece).
- `UI/Search.cs`: places by their own world icon (cached per index).
- `Journal.cs`: the writer's face (found once when the window opens), the timeline and the empty state.
- `Languages/English/Keyed/Rimfolk_UiReview_Dialogs.xml` (new): the words used above (`CC_UiDlg_*`). The longer sentences they replace stay as the hovers.
- `Tools/Tests/UiReviewDialogsTests.cs` (new, registered in `Program.cs`, the math linked in `Tests.csproj`).
- `Tools/ui_review_dialogs_preview.py` (new) writes the preview. `Tools/preview_icons.py` has the game's pictures for the growing zone, two animals and the clothes it shows.

Nothing saved changed, no page address or Almanac keyword changed, and nothing a window does changed: only how it shows it.

## Left as it was

- A camp's own asks (what it asks of the colony, `askRows`) keep their words: some cost the colony silver, some pay it, some
  are goods or help, and a chip would hide which way it goes.
- A rider's pack could show its load as a meter against what the rider can carry; the window already says it in words and
  draws each thing by its icon, so it stays until the pack itself is looked at again.
- The trade window's foot keeps its net silver line in words: the purse above it shows the same numbers large, with the
  silver's icon now.
- The newcomers' own pawn list is the game's pawn editor (`StartingPawnUtility`), so its look is the game's.
