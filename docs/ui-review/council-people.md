# The People pages and This week: a review of their looks

The player, 3 December 2026: "that's such an awesome UI!! please review all the current uis you have created for improvements
like these. however, you don't only have to change for the sake of changing something, it should be an improvement and where
things are already looking good and up to the standard, you can keep as is." and "ideally always use existing game images
when possible".

This part of the review covers the council window's This week page and the People pages (Table, Moods, Bonds, Faiths,
Renown). Each page was looked at against the looks rule in CLAUDE.md: the game's own icons beside what they name, people by
their portraits, peoples by their icon and colour, and what is compared or tracked as bars, marks, chips or charts. The gods
stay unseen: nothing here shows a god's favour, wants or rules.

Preview: `docs/ui-review-council-people-preview.png` (made by `python3 Tools/ui_review_council_people_preview.py`), each part
as it was above as it is now.

## Verdicts

| Page | Verdict | What and why |
|---|---|---|
| This week | Improve (small) | Rows already show portraits, peoples' banners, steps and pins. Only a mood was a bare "mood 31%" (How people are, and the people followed): it now has a small bar with the minor and major break lines beside it. |
| People → Table | Improve | Four cells were words with numbers in brackets. Trust, strain, a wish's time and a story's stage are things to compare down the column, so they are now bars and marks; the numbers stay in the tooltips. |
| People → Moods | Improve (small) | The mood bars and the week's line were already visual; where the moods come from was one long sentence. It is now a chip per source with a little bar against the largest. |
| People → Bonds | Improve (small) | The web, the list of ties (faces, accents, strength bars) and the legend were kept. A vendetta named its people only in words and its debt as "(1 of 3 paid)"; a nemesis had the same mark for everyone. |
| Bonds' side column (SocialColumn) | Keep | Faces, the ties' colours and strength bars are already there. |
| People → Faiths | Improve | A bug: in Rimfolk's own look each faith's card box was drawn after its contents, filled, so it covered them. Memes were plain pills although the game has a picture for each, and the colony's split among its faiths was a percentage in a tooltip. |
| People → Renown | Improve | Only names and lines: no portraits, nothing showing how far a name carries or which people know it. |
| The window's frame and header | Keep | Not part of this group's changes. |

## What changed

**This week** (`UI/WeekPanel.cs`, `UI/WeekModel.cs`, `UI/InboxProviders.cs`, `UI/FollowWords.cs`). A row can carry a mood
bar (`meter`, its minor and major break lines and colour). How people are and the people followed fill it in, and the row
draws it before its note when the line has room for its words (`UiKitCouncilPeople.MoodBar`, 56 px). `WeekModel.BreakLines`
reads the game's break lines once for the colour and the bar. The break lines have a dark edge so they still show over a fill of the
same colour.

**People → Table** (`UI/PeopleTable.cs`).
- Trust: the level word in its colour, and under it a bar from the middle (bitter to the left, devoted to the right). The
  week's move is an arrow and a number beside it. Someone leaving still says so in words. The bare trust number left the
  cell; the tooltip still has it.
- Strain: a bar to a hundred in its band's colour (faint below strained, as the Mood tab's meter), with ticks where strained,
  worn and near breaking begin. Under it are the band word and the feeling on top. The number in brackets left the cell.
- Wish: what they want, and under it the patience left as a bar in the colour of how near it runs out, with the promise's
  mark for a promised one. "3 days left · promised" moved to the tooltip.
- Story: its name, then a mark for each stage (passed in done's colour, the current one gold, the rest as rings) and the
  stage's name. "(2 of 4)" left the cell.
- The cells' words are measured when the rows are built, not each frame.

**People → Moods** (`Moods/MoodsPanel.cs`). Where the moods come from is a line of chips, one per source (the base game,
Rimfolk, each mod). Each chip has its number and a little bar from the middle, as long as its share of the largest source.
The sentence is still the chips' tooltip and is shown on its own where there are no chips. The sums are worked out with the
page's report, once a second.

**People → Bonds** (`UI/SocialPanel.cs`). A vendetta shows the people it is sworn against by their own icon in their colour
(faint once settled), named on hover. An open one's debt is three marks, one filled for each paid (the count on hover), and
its line no longer repeats the count. A nemesis is shown by their face, a beast by its kind's own picture, and the nemesis
mark only where neither can be drawn.

**People → Faiths** (`UI/FaithsPanel.cs`).
- Bug fix: a faith's card box is drawn first, as tall as it was drawn the pass before, so it lies under its contents in
  either look. It has the faith's colour down its edge.
- Each meme shows its own picture in its own colours, as the game's ideoligion window shows it, or a plain pill where it has
  none.
- With two faiths or more, a bar above the cards shows how many hold each faith, in its colour with its icon, its name and
  believers on hover. The split's tooltip is on the line above it. The widths are worked out again only when the width
  changes.

**People → Renown** (`UI/RenownPage.cs`). Each person known by name has their portrait (a link to their card) and their
name. Three marks show how far the name carries (the town, the region, the peoples), gold, or in the bad colour for an
infamous name, with the words on hover. The people of their best-known deed are shown by their icon and colour. Those not
yet known by name are small portraits with their names, not a list of names.

**Shared pieces.**
- `UI/UiKitCouncilPeople.cs`: the small forms in UiKit's tokens (a bar from the middle, a bar with ticks, a mood bar with
  break lines, marks, stage marks, a bar of shares, a mood source chip, faces).
- `UI/CouncilPeopleLooksMath.cs`: their arithmetic, linked into the tests.
- `Languages/English/Keyed/Rimfolk_UiReview_CouncilPeople.xml`: the new words.

**Checks.** `Tools/Tests/UiReviewCouncilPeopleTests.cs` holds the arithmetic and each change so a later change can't quietly
undo it.

## Seen but left

- The table's other cells (Rimfolk, Weighing, Health) are already short words in colour with their detail in tooltips.
- The other rows of This week belong to their own features and already have their portraits, banners and steps.
- The Faiths page's lists of what a faith asks and who could sway whom are lines of names as links, which is what they need.
- The Renown tab keeps the People icon: renown has no icon of its own.
- `CC_Table_Stage` and `CC_RenownPage_Unnamed` are no longer used by these pages. They were left in their files so other
  languages and old notes keep their keys.
