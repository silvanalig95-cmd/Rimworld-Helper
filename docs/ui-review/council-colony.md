# The council window's Council and Colony views, reviewed for looks

The player's rule since 3 December 2026, "Looks matter": the game's own icons beside what they name, distinct forms for
what is compared or tracked, Rimfolk's UiKit tokens. This is the review of the council window's Council view (Decrees,
Ambition, Ways, Wishes, Dilemmas) and its Colony view (Overview, Calendar with the window for naming a day, Chronicle with
its Dreams and Journals). Preview: `docs/ui-review-council-colony-preview.png`
(`python3 Tools/ui_review_council_colony_preview.py`). Tests: `Tools/Tests/UiReviewCouncilColonyTests.cs`.

The window's own tabs (`MainTabWindow_Council.cs`, `PageButtons.cs`) and the People and Week views belong to another review
and were left alone here.

## Verdicts

| Page | Verdict | What and why |
|---|---|---|
| Decrees: the decree cards (`UI/DecreePanel.cs`) | keep | 0.326.0 made them clear: the reaction faces in four groups, the support bar, pills for in force, forced and asked, the buttons with why not. Only the support bar's tooltip was joined again every frame; it is now joined with the card. |
| Decrees: the offices (`UI/DecreePanel.cs`) | improve | The holder is already a face chip, but competence was a small word ("skill 12"), and the appoint menu listed names only. Competence now has a small bar on the skills' scale beside its number, and each candidate in the menu has the game's own picture of them, as the game's menus of people do. |
| Ambition: the goals (`UI/AmbitionPanel.cs`) | improve | Each goal was a checkbox, a sentence and a bar, with nothing to see what it was about. A goal about one thing now shows that thing by the game's own icon: the beds, the meals, the wall, the research bench, the cooler, the chairs, the colony's medicine or drink (any mod's thing alike, what was built for it first). Taming shows the game's tame mark. A goal about no one thing (a mood, a skill, goodwill) keeps its words. |
| Ambition: the meeting card (`UI/AmbitionPanel.cs`) | improve | Who came and who was still coming were only in the sentence. Their faces now sit under it, those who came ringed as done, those coming faint. The words still say who stays away and why. |
| Ambition: the history (`UI/AmbitionPanel.cs`) | improve | The lines had only a kind glyph. Each now shows who put the idea forward or saw it through, by their face, as on the Chronicle. |
| Ways (`UI/WaysPanel.cs`) | keep (small fix) | The ways' bars with their known zones, the traits' progress and the proud and chafing colonists by their face chips are already clear. The traits' bars were drawn by hand and now use the kit's bar (rounded in Rimfolk's own look, like every other bar of the window); the history's lines were made every frame and are now made once a second. |
| Wishes (`UI/WishesPanel.cs`) | keep (small fix) | The cards already have the wisher's portrait, the beneficiary's, the wished thing by its own icon with a build button, meters for progress and time. The history below had only a kind glyph and now shows whose wish it was by their face. |
| Dilemmas (`UI/DilemmasPanel.cs`, `DilemmaLog.cs`) | improve | The waiting questions used the decree glyph, though each is a letter in the letter stack; they now show the letter's own look (its envelope in its colour). "How it went" was a coloured word; it is now a status chip with what came of it beneath. "About" named the person only in words; their face, or a people's icon, now comes before the name. The traditions' pills, the filter chips and the coloured edge of each row stay. |
| Overview (`UI/OverviewPanel.cs`) | improve | The wealth tile and graph used the trader glyph, though the colony's wealth is counted in silver; both now show the silver. The cards of lines (what the colony needs, what is coming, the land, lately) had a dot before every line; each line now shows what it is about where the game has a picture: the thing that answers a need, the people of a coming fight, the herd's leader and the watched beast as themselves, the rumoured animal, the chronicle's lines by who they are about. Lines with nothing to show keep their dot. The other tiles, graphs and the events record stay. |
| Story glance (`UI/StoryGlance.cs`) | keep | Used on the Story tab and the colonist card, not in this window. It already shows the person's portrait, chips and the wish's colour. |
| Calendar (`Calendar/CalendarPanel.cs`) | improve | Every day had one of Rimfolk's glyphs, often a loose fit (a birth glyph for a foal, a death glyph for a companion, the world-event glyph for a homecoming). Each day now shows what it is about: a person by their face (grey for the dead, gold-ringed when the day is near), a wedding by both faces, a battle by the enemy people's icon in its colour, a new crop or a camp's gift by the thing, a foal or a great hunt's game by the animal, a companion by the animal itself, a faith's day by the faith's icon, the harvest, a great hunt and a homecoming by the game's harvest, hunt and form-caravan marks, the first trade by the silver, the walls by a wall. How a day is kept now has its picture on its pill: a fine meal for a feast, a grave for a remembrance, the horseshoes for games, the campfire for a bonfire, the hunt and growing marks, the faith. Rimfolk's own days (the founding, the first snow, customs, a god's festival, an ambition's day, a parting) keep their glyphs. |
| Calendar: naming a day (`Dialog_CalendarDay`) | improve | The ways were a list of words. Each way now has its picture beside its choice (none for a rest day, gifts or a walk, which the game has no picture for). |
| Chronicle (`UI/ChroniclePanel.cs`) | improve | Each line had only its kind's badge on the rail, so it took reading to see who a line was about. Each line now shows the colonist it is about by their face (as the world's ledger keeps them once they are gone), else the people it names by their icon in its colour. A season's summary, the colony's own people and hidden peoples get none. |
| Chronicle: Dreams and Journals (`UI/HistoryPanels.cs`) | keep | The dreamers and the journals' owners are already shown by their portraits, the kinds and "came true" as pills, the journals as a reading pane. |

## What changed

### The kit (`Source/ColonyCouncil/UI/UiKitCouncilColony.cs`, `UiKitCouncilColonyMath.cs`)
- `Mark`: what a day or a line is about as the player would know it. A person is drawn by their face (`UiKit.Portrait`, grey
  for the dead), a couple by two faces turned to each other, an animal by the game's own drawing of it (faded when dead),
  anything else by a picture of the game's (`UiKitRegion.Picture`: a thing's own icon, a people's or a faith's icon in its
  colour, the game's hunt, harvest, growing, tame and form-caravan marks, loaded softly). `DrawLinked` gives a face its
  preview and card, an animal and a thing their name on hover.
- `MarkOf(ChronicleLine)`: a chronicle line's mark, found once for the line and kept (at most 3000 lines). The people
  comes from the region's rule (`UiKitRegionMath.LeadParty`), never the colony's own or a hidden one.
- `DayMark(CalendarDay)` and `WayPicture(DayWay)`: a day's picture and its way's. `PeopleById` finds the days' people by
  their ids: the colony's own, then (only while a day needs it, at most twice a minute, afresh in a new game) the world's
  dead and living and the colony's graves. `Same` leaves off a way's picture when it is the day's own (a faith's day kept as
  an evening of faith).
- `GoalPicture`: an ambition goal's picture, from the goal's own `Pictured`.
- `Faces` / `FacesWidth`: people as small portraits in a row, as many as fit, then "+N".
- The pure rules (`UiKitCouncilColonyMath.cs`, linked into the tests): which picture a day takes by its kind and way (with a
  second choice for a companion and a great hunt), which picture a way takes, the sizes, a meeting's order of faces, and
  competence as a share of its bar.

### The pages
- `Calendar/CalendarPanel.cs`: each row keeps its day's mark and its way's picture, made with the rows once a second. The
  mark replaces the kind's glyph where there is one (22 px, in the glyph's place); the way's pill is the region kit's
  picture pill. Naming a day: each way's picture (made once for the window) before its radio choice.
- `UI/ChroniclePanel.cs`: the line's face (18 px) after the rail, ringed in the line's colour, the words moved to make room;
  the line's height measured for the room left. `Colonists` is shared with the other histories.
- `UI/WishesPanel.cs`, `UI/AmbitionPanel.cs`: the histories' lines with their faces, the same way.
- `Ambitions/AmbitionGoals.cs`, `AmbitionGoals2.cs`, `AmbitionGoals3.cs`: `AmbitionGoal.Pictured`, read only, for the page:
  null by default; `BuiltOr` gives what was built for the goal, else the colony's own building of the kind, else the best it
  could build (`Avail.BestBuildable`). Twenty kinds of goal name their thing (the woodpile through the stock's);
  `Goal_Stock.PictureOf` gives a stock's picture by what the colony keeps most of (its medicine, its drink, its firewood).
- `UI/AmbitionPanel.cs`: a goal's picture (found a few times a minute) between its checkbox and its words; the meeting card's
  faces under its words (made once a second), the card measured for them.
- `UI/DilemmasPanel.cs`: the waiting rows with the letter's own icon in its colour; "How it went" as `UiKit.StateChip` with
  its line beneath; "About" with a face (by the colonist's name the record keeps, or the history entry's first party),
  found with the table's model once a second.
- `UI/OverviewPanel.cs`: the wealth tile and graph with the silver; each card of lines keeps a picture for each line, made
  with the model once a second, drawn at 14 px in the dot's place.
- `UI/DecreePanel.cs`: the office holder's competence bar (where the row has room); the appoint menu's options with each
  candidate's picture (`FloatMenuOption` with the pawn); the support tooltip joined with the card; the office's tooltip
  built only on hover.
- `UI/WaysPanel.cs`: the history's lines made once a second; the traits' bars as `UiKit.Bar`; the tooltips built only on
  hover.
- `Tools/preview_icons.py`: names for the grave, the horseshoes pin, the dining chair, the research bench, the cooler, the
  heater, the standing lamp, and the game's hunt, tame, harvest, growing-zone and form-caravan commands.

Nothing new is saved and no new words were needed (the pictures name what the words already say). No page address,
Almanac keyword or behaviour changed. The gods stay unseen: a god's festival keeps Rimfolk's own glyph, and nothing of the
gods is drawn. Both of Rimfolk's looks are kept: every new form is the kit's own (portrait, chip, bar, pill).

## Seen but left
- The Overview's cards of lines measure their words every frame (`LinkText.Height` per line), as before. It is a small cost
  and the card's layout is shared by its five cards; left as it was.
- The calendar's election row and the feast row (`FeastPanels.CalendarRow`) keep their glyphs: the council's own ideas.
- A camp's gift named by the camp ("the carved bench") finds no thing by its name and keeps its glyph; the day keeps its
  things only by ids, and finding them on the map each second is more than the picture is worth.
- The Ways page's trait rows translate their status word every frame. A handful of rows; left.
- The People and Week views, the window's tabs and page buttons: another group's review.
