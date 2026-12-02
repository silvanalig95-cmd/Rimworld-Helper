# Review: the interface, the Almanac and the advisor (2 December 2026)

Round 10's review of what the player reads and clicks: the settings window (`CouncilSettings.cs`, `UI/Settings*.cs`),
the Almanac (`Almanac/`, `Defs/AlmanacArticleDefs/`, 497 pages), the advisor (`Advisor/`, 72 kinds of advice), the
windows and dialogs (`UI/`), the on-screen panels (`Hud/`), the colonist bar (`ColonistBar/`), and what the player sees
first (the welcome letter, "Start here", the letter after an update). The player's standing request: "testing whether
everything works properly as intended ... whether ... existing content ... can be just further enhanced"; and, of the
decrees before 0.326.0, that they were getting confusing: the same problem was looked for elsewhere (options without
explanation, settings that do nothing, pages out of date). The fixes are kept by `Tools/Tests/ReviewInterfaceAlmanacTests.cs`.

## How it was checked

- **Settings.** Every public field of `CouncilSettings` (464) against every place in the mod that reads it by name
  (outside the settings, their window and their catalogue), each row of the window (453 on five pages: How much happens
  28, How hard 39, What's on 210, How you're told 127, Your other mods 49) for its tooltip, each quick setup and preset
  for what it reaches, and how each row is drawn (indented or not) against where its switch is.
- **The Almanac.** Every page name used in the code, the defs and the patches (2,700 mentions) against the pages; every
  sentence that names a setting or a settings page against the settings as they are now; every mention of a window's
  page against `UI/PagesMath.cs`; "Start here" read in full against the windows.
- **The advisor.** Each kind of advice's "read more" page against when the advice comes (a page shown only with a mod or
  DLC is hidden in a game without it).
- **Windows.** Every window's own size against a 1280 by 720 screen at interface scale 1, with Rimfolk's moving windows
  on and off; the existing layout tests (`SettingsTests`, `AlmanacLayoutTests`, `TabFitTests`, the frame's math) cover
  the rest at every screen from 768 to 2160 pixels high.
- **What the player sees first.** The welcome letter and its "Start here" page, the letter after an update and its
  setting.

## Found and changed

| Where | What was wrong | Now |
|---|---|---|
| Settings, quick setups | "Council only" and "Advisor only" said every other part goes off, but the living land (5 switches), the wild (4) and the personal touches stayed on: their sections came after the setups were written. Nine more switches that need only the deeper game hooks (the medicine and rest by need, a bleeding animal's body, the comms console's reach, small towns' maps, visitors' idle hours, plant sicknesses, newcomers from other lands, the wild's numbers) were never set by them either, because the hooks counted as their "parent". | The land, the wild and the personal touches are parts the setups reach (`SettingsCatalog.SystemSections`); a switch whose only switch above is one the setups don't set (the hooks) is set itself (`SettingsCatalog.TopLevel`); one under another part's switch keeps its value as before. The two tooltips name the gods, neighbours and letters, the personal touches, the land and the wild. |
| Settings, how rows are drawn | 42 rows were drawn indented, with a line beside them, under a switch anywhere on the same page: in The land, "Sicknesses of the wild plants" looked as if it hung under "The land comes back"; the rows of "Bonds with other peoples" were indented from the heading down, under no switch of theirs; "Crowding spreads illness" stood indented at the top of "Realistic ways to die", its switch ("Serious illnesses") being under the heading above. | A row is indented only under a switch under the same heading (`SettingEntry.Indented`); one whose switch is elsewhere stands alone, greyed with the reason while that switch is off. |
| Settings, labels | "... and notes in the game's letters" needs only the hooks, so standing alone it read "Deeper game hooks › notes in the game's letters". | "Notes in the game's own letters". |
| Settings, tooltips | 16 sliders had no tooltip of their own, only "Default: ..." (days between wishes, dilemmas, meetings and personal touches, open wishes, the strength of downsides and rewards, how long wishes and ambitions last, the preview's pause, the food line's colours, the hover card's wait, lines, size and background). "Whom the card shows for" said nothing. | Each says what it does and which way to move it, in plain words. |
| Settings, readers | None: every field is read by the mod, but six old keys kept so older settings files load (each read into its new setting once). | Kept by the test, with the six named. |
| Almanac, settings named | Eight pages named settings pages that went with the five pages of 6 November or rows by an old name: the calendar "(People, under Memory)", "Systems talk to each other" "on the first settings page", Ransom and Envoys "in the section Diplomacy", planning ahead "(Building, ...)", "Pets as companions" "(People)", "Council dilemmas" "on the settings page", Move the Patient's row "on the Heart and health page", "the how often moments come up setting". | Each names the page and heading it is on now, and the setting by its label. Every setting the Almanac quotes with its page (29) is checked against the labels. |
| Almanac, windows | "Start here" said the region window has four views (the Gods' book is the fifth); the camps page put a camp's card "on the World page", the storylines "on the region window's Neighbours page"; the world memory page listed the region's views without the Gods' book. | Five views, the Gods' book among them; Here and away for both cards. |
| Almanac, "Start here" | 3,234 words, the description 455 of them (the windows' colours, sizes and dragging before the reader had seen a window) and one point of 700 words (the colonist's tabs, then everything about portraits). | The same text in sections: the opening is 206 words, the windows' look and movement under "The windows themselves", the large portrait in four points under "Portraits"; no point over 220 words. Every number kept (almanaccheck). |
| Advisor | The advice for deep snow ("Deep snow, and nowhere set to clear") came in every snowy colony but its "read more" was Seasonal Weather's page, hidden without that mod. | Rimfolk's weather page, with a section "Deep snow at home" that says when the advice comes (three tenths of the open ground, 5 °C or colder, 20 cells or fewer set to clear) and what its button does. Every other advice leading to a mod's or DLC's page comes only with it (Seasonal Weather's fire, Dubs Bad Hygiene's three, Royalty's noble bedroom, Ideology's two). |
| The letter after an update | Only the newest round was shown; the player updates often (14 rounds on 2 December alone), so a player back after several saw one round and nothing of the rest. | The newest round with its points as before, then "The other updates since you last played with version X:" with each round's title and version (eight at most, the rest counted) (`UI/WhatsNewMath.cs`; the version seen before is read before it is marked seen). Once per update, as before; the setting's tooltip says so. |
| Windows | The newcomers' window (1020 by 790), the letter to a neighbour (600 by 860) and the camp's dialog (640 by 720) were as tall as a 1280 by 720 screen or taller, with Rimfolk's moving windows off (the frame holds them on the screen when on). | Held to the screen, as every other window of Rimfolk's is. |
| Colony news | The news dialog translated its five fixed words on every frame (and the "Go there" label and tooltip once per line per frame). | Translated once when it opens. |

Also, outside this review's parts: one check of the saints review's test (`ReviewSaintsPowersBeastsTests`) still read the
grit's out-of-view answer as it was before the performance review (`return false`); the performance review made it
`return Unseen(map)` (nothing made out of view either way), so the full suite failed on the merged 0.360.0. The check
now reads the new line.

## Looked at and fine

- Every page name in the code and the defs resolves (two names only in tests, which check the pages are gone: the gods'
  world and worship pages, removed under "the gods are unseen").
- The welcome letter's four "where the button is" lines exist for every button position; its "Start here" link and the
  What's new letter's page resolve; the update letter comes once per version (marked seen before it is sent; a new
  colony and a save Rimfolk was just added to only mark it seen).
- Every view's "?" leads to an existing page (`PagesMath.Articles`, kept by an older test).
- The gods have one Almanac page, "the gods", which explains nothing of their workings, as the rule asks.
- No page describes the dropped council tasks, the keeper of secrets or houses and dynasties.
- The Mood and Story tabs already keep their text with their model (no per-frame translation).
- Every setting field is shown on exactly one page or listed as not a setting (older `SettingsTests`); the presets set
  only fields the window shows, to values its sliders allow.
- The advisor's alert shows only advice at High or above, and "Not this" sets any advice aside.

## Noted, not changed

- **The What's new page's own description** (`Almanac_WhatsNew.xml`, left to the lead) says the letter "lists the newest
  round once" and calls its setting's place the "Interface page": now "How you're told", and the letter also names the
  updates missed. Suggested wording: "When you load a save after an update, a letter lists the newest round's highlights
  and names the other updates since you last played. The setting "A letter after each update" (How you're told) turns
  it off."
- **37 Almanac pages no other page links to** (among them the beasts, the hauling, the colonist bar, the panels, the
  trade screen, the storytellers, the room plans from the library to the council chamber). They are in the list and the
  search; `almanaccheck` keeps every page's "see also" as it is, so adding links is a decision for the lead.
- **Unused keys**: the settings' seven old page names and their descriptions (`CC_SetPage_Council` and so on, 14 keys)
  and six old notes and headings (`CC_SetNote_GoodTimes`, `CC_SetNote_SmallJoys`, `CC_SetNote_StandardsComforts`,
  `CC_SetSec_Calendar`, `CC_SetSec_Moments`, `CC_SetSec_Recovery`); the presets' old `_Tip` lines (the window shows
  `_TipWhole`). Harmless; left for a cleaning pass.
- **Five buttons in the settings** (the slow buttons' and the windows' places put back, the panels' two option buttons and
  their reset) have a note under them but no tooltip.
- **"Start here" is still long** (3,268 words), now in seven sections; a shorter page would mean deciding what moves to
  other pages, which `almanaccheck` asks to keep numbers for.
- **The Council category holds 84 pages** in one list; splitting it is a new category, not a fix.
- The wish alert counts only wishers on the map but lists every open wish when hovered.

## Not tried in the game

All of it: the settings window with the rows no longer indented, the quick setups' confirmation lists, the new tooltips,
the update letter after several updates (load a save last played with an older version), "Start here" and the other
pages in the Almanac window, the deep snow advice's "read more", the three windows on a 1280 by 720 screen with
"Rimfolk's windows move and resize" off.
