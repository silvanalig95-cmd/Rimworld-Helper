# The on-screen panels, the inspect tabs and the settings, reviewed for looks

The player's rule since 3 December 2026, "Looks matter": the game's own icons beside what they name, distinct forms for
what is compared or tracked, Rimfolk's UiKit tokens; and from the same day, "ideally always use existing game images when
possible". This is the review of the on-screen panels (`Hud/`, both looks: the classic one and Rimfolk's own in
`Hud/Look/`), Rimfolk's inspect tabs (Mood, Culture, Story), the council button and the bottom bar's More, the large
portrait at the inspect pane, and Rimfolk's settings window. Preview: `docs/ui-review-hud-tabs-preview.png`
(`python3 Tools/ui_review_hud_tabs_preview.py`). Tests: `Tools/Tests/UiReviewHudTabsTests.cs`.

The bottom bar's arranging window (`Dialog_ArrangeBar`), the services and the other windows belong to other reviews and
were left alone here.

## Verdicts

| Page | Verdict | What and why |
|---|---|---|
| The panels' frame and timing (`HudPanel.cs`, `HudKit.cs`, `HudLook.cs`, `HudPaint.cs`, `HudIcons.cs`, `Look/HudPanelLook.cs`) | keep | The card, its title row with the panel's icon, the stripe and the wash by level, the two looks and the half-second gather are already designed and cheap. Nothing to add. |
| Colony vitals (`HudVitals.cs`) | improve | Food and medicine had Rimfolk's food and health glyphs, though the game has a picture of each. Food now shows the meal the colony holds most of, medicine the medicine it holds most of (any mod's alike, as the game's resource list counts them; a simple meal or industrial medicine when it holds none), in their own colours, looked at again every ten seconds. Power, the temperature (its thermometer), the days since the last raid and the research keep Rimfolk's glyphs: the game has no picture of them as such. |
| Work and idle (`HudWork.cs`, `Look/HudWorkLook.cs`) | improve | A row's mark was a word on a chip ("idle 2 h", "drafted", "break", "down"). It is now led by the game's own picture of it: the colonist bar's idle mark, its two mental break marks (the red one for a break that hurts), its medical rest mark for one in a hospital bed, and the draft command. Down outside a medical bed, a day off and a bad afternoon keep the word alone. The classic look's tooltip was made by a closure each frame; it now uses the tooltip made with the row. The unmanned-work line stays words, to keep the panel compact. |
| Following (`HudFollowing.cs`) | improve | Every line had a pin, a people glyph or the world glyph. A followed colonist or person now shows their face, a people (or a person the game no longer has) its icon in its colour, a town or other place its icon on the world map in its colour. A promise, a world event, a letter, a pinned wish and anything gone keep Rimfolk's glyphs. |
| Mood board (`HudMoodBoard.cs`, `Look/HudMoodBoardLook.cs`) | improve | A break was marked by the warning triangle. It now shows the colonist bar's own mark for a mental break (the red one for a break that hurts), in its own colours. The portraits, the bars with their break lines and the heart's line stay. |
| Hover card (`HudHoverCard.cs`, `Look/HudHoverCardLook.cs`, `HudConcerns.cs`) | improve | Bleeding had the health glyph and a break the warning triangle; bleeding now shows the Health tab's drop of blood and a break the colonist bar's mark, both in their own colours. The rest of what matters keeps Rimfolk's glyphs. |
| Alerts (`HudAlerts.cs`, `Look/HudAlertsLook.cs`) | keep | The game's alerts have no pictures of their own; the priority colours, the counts and the flash already read clearly. |
| Health (`HudHealth.cs`, `Look/HudHealthLook.cs`) | keep | Already in the Health tab's picture language (its drop of blood, its bars for immunity and severity). |
| Inventory (`HudInventory.cs`, `Look/HudInventoryLook.cs`) | keep | Already the game's item icons, with the weapons' ratings and the four styles. |
| Mood trend (`HudMoodTrend.cs`, `Look/HudMoodTrendLook.cs`) | keep | Already a small chart with the break line. |
| Council at a glance (`HudCouncil.cs`) | keep | Its lines are Rimfolk's own ideas (the plan, the inbox, decrees, the calendar, trust) and keep their glyphs. |
| Messages (`HudMessages.cs`) | keep | A box behind the game's messages over a panel; nothing to picture. |
| A panel's options (`Dialog_HudPanel.cs`) | improve | Every panel's options window had a pin in its title bar. It now shows the panel's own icon, the one on its card, so the window says which panel it is for. |
| The edit bar (`HudManager.cs`, `HudEditBar`) | improve | The switches were names and boxes only. Each now has the panel's own icon before its name, gold when the panel is on, faint when off. |
| The panels' buttons in the settings (`HudSettingsRows.cs`) | keep | Five narrow buttons to a row; an icon would crowd the names. |
| Mood tab (`Moods/ITab_Pawn_Mood.cs`) | improve | The tab was headed by the moods glyph. It is now headed by the person's face, ringed in the colour of their mood, as the Story and Culture tabs head their pages. |
| Culture tab (`UI/ITab_Pawn_Culture.cs`) | keep | Already the face at its head, the faith's, the role's, the xenotype's and the people's own icons and the meters. |
| Story tab (`UI/ITab_Pawn_Story.cs`, the glance in `UI/StoryGlance.cs`) | keep | Already the face at its head, friends, rivals and family by their portraits, the glance's chips. |
| The tabs' frame and rows (`UI/RimfolkTab.cs`, `UI/PawnPane.cs`) | keep | Already the kit's folding headings and rows with a face or icon in front. |
| What others are doing (`UI/NpcDoing.cs`) | keep | The "Doing" line matches RimHUD's Activity line (0.402.0) and stays exactly as it is. |
| The council button (`UI/CouncilButton.cs`) | keep | The game's own button with the count on its corner. |
| The bottom bar's More (`UI/BarMore.cs`, the bar) | keep | The menu lists each button by its own icon already. |
| The large portrait (`UI/Faces/InspectPortrait.cs`) | keep | The bust, the name and the people's mark are already designed. |
| Settings: the pages and the presets (`UI/SettingsWindow.cs`, left column; `SettingsPresets.cs`, `SettingsLayoutMath.cs`, `SettingsCatalog.cs`) | keep | The page list already has each page's icon, the presets their own, the rows their grey notes and their reasons. |
| Settings: the sections (`UI/SettingsWindow.cs`, a page) | improve | A page's section headings were words and a line. Each now has its picture: the game's own where the section is about a game thing (weapons by the game's crossed swords, apparel by a duster, items by a component, the trade screen by its silver, the build menu by a wall, the stores by a shelf, hauling and journeys by the game's haul and form-caravan commands, the wild by a muffalo, illness by herbal medicine, hurts by the drop of blood, the colonist bar by its button, the peoples by the factions tab's icon, the neighbours by the game's letter), else Rimfolk's glyph for its own idea (the one its pages use: the week for the pace, the colony's book for the gods, the weather page's own). The game's pictures are drawn at a row icon's size so they can be read, the glyphs at the headings' size in the same place, so every heading's words start in one line. |
| Settings: the pace page (`UI/PaceSettingsLook.cs`) | keep | Already the game's icons, the letters in their colours and a usual year as a chart. |

## What changed

### The kit (`Source/ColonyCouncil/UI/UiKitHudTabs.cs`, `UiKitHudTabsMath.cs`)
- `Mark(MarkPicture)` / `BreakMark(aggro)`: the colonist bar's own idle, break (non-aggro and aggro) and medical rest marks
  (`UI/Icons/ColonistBar/...`) and the game's draft command (`UI/Commands/Draft`), loaded once and softly; one break mark
  stands in for the other where a version lacks it. `Bleeding` is the Health tab's drop of blood (`HudIcons.Bleeding`).
- `Stock`: the meal or the medicine the colony holds most of, from the game's resource counter over a category's kinds
  (every mod's alike, found once), with a fallback; looked at again every ten seconds or on another map. `Picture(ThingDef)`
  gives a thing's own icon in its colour, drawn directly (cheap enough for a panel on screen all the time).
- `Lead(icon, rowH, face, picture, ring)`: a panel line's lead in its icon's square: a face a little larger than the glyph,
  else the game's picture, else false so the line's glyph is drawn as before.
- `SectionTitle(x, y, width, text, key, right)` and `SectionIcon(key, ...)`: a settings section's heading with its picture,
  found once per section; a game picture the version lacks falls back to Rimfolk's glyph.
- The pure rules (`UiKitHudTabsMath.cs`, linked into the tests): a work row's mark picture (`MarkOf`, in the order the mark
  itself is chosen), a followed thing's picture (`FollowOf`), the kind held most of (`MostHeld`, the first of equals so the
  picture doesn't flicker), every settings section's picture (`SectionOf`), and the sizes.

### The panels
- `Hud/HudLines.cs`: a line carries a `face` and a `picture`; the classic look leads with them (`UiKitHudTabs.Lead`) in the
  glyph's place. The compact cell's tooltip is now made when the panel gathers in either look (it was joined every frame in
  the classic one).
- `Hud/Look/HudLinesLook.cs`: the same lead in Rimfolk's own look.
- `Hud/HudVitals.cs`: food by the meal and medicine by the medicine held most of (`UiKitHudTabs.Stock`).
- `Hud/HudFollowing.cs`: each followed thing's picture picked when the panel gathers (`Picture`), a failure leaving the
  glyph and one line in the log.
- `Hud/HudWork.cs`: a row's `markPic` picked with the row (a medical bed known by the bed itself); the classic look draws
  it before the mark's word, and its tooltip is the one made with the row.
- `Hud/Look/HudWorkLook.cs`: the mark's picture at the chip's start, the word in ink after it; time off under way without
  one.
- `Hud/HudMood.cs`: whether a break hurts (`aggro`), found when the board gathers.
- `Hud/HudMoodBoard.cs`, `Hud/Look/HudMoodBoardLook.cs`: the break by the colonist bar's mark, the warning glyph without it.
- `Hud/HudConcerns.cs`: `HudConcern.Pictured` and `own`: a concern with one of the game's pictures is drawn in its own
  colours (`IconColor`); bleeding and a break use them.
- `Hud/HudHoverCard.cs`, `Hud/Look/HudHoverCardLook.cs`: the concerns' icons through `IconColor`.
- `Hud/Dialog_HudPanel.cs`: the options window's title icon is the panel's own (`HudIcons.For`).
- `Hud/HudManager.cs` (`HudEditBar`): each panel's switch with its icon, its width made room for it.

### The tabs and the settings
- `Moods/ITab_Pawn_Mood.cs`: the head's face (28 px) in the colour of the mood, the title after it.
- `UI/SettingsWindow.cs`: a page's section headings through `UiKitHudTabs.SectionTitle`; the search's headings keep their
  page's glyph as before.
- `Tools/preview_icons.py`: names for the colonist bar's idle, break and medical rest marks, the draft command, the haul
  command and the drop of blood.

Nothing new is saved and no new words were needed (the pictures name what the words already say). No page address,
Almanac keyword or behaviour changed. Nothing is looked for while drawing: the pictures are picked when a panel gathers
(twice a second), the stock every ten seconds, a section's picture once. Both looks are kept, each with the same pictures.
The gods stay unseen: their section in the settings has the colony's own book of the gods.

## Seen but left
- The Story glance's tags (a heirloom, a vendetta, a nemesis) are Rimfolk's own ideas with their glyphs; a picture pill
  that is also a link would be a new form for the kit, and the council review kept the glance as it is.
- The work panel's unmanned-work line stays words, to keep the panel compact.
- Power, a raid's days and the research keep their glyphs on the vitals: the game has no picture of them as such.
- The classic mood board still makes its marks' tooltips through closures each frame; it is the backup look, and the
  tooltips themselves are built only on hover.
- The panels' buttons in the settings (`HudSettingsRows.cs`) are narrow, five to a row; left as they are.
- Weapons in the settings use the game's crossed swords rather than a weapon's own icon: a sword's icon is long and thin
  and reads as a line at a heading's size.
