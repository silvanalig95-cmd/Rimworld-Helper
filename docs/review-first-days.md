# Review: a new player's first days (2 December 2026)

The player wants to share Rimfolk with friends. They will install it fresh, start a colony (or add it to a running save)
and meet in their first hour what the player grew into over months. This review looks from their seat: what a new player
meets in the first three in-game days with the default settings, what happens on the first load of a save that never had
Rimfolk, whether the settings window and the Almanac's "Start here" can be found and read by someone who has never seen
them, and which defaults suit the player's long game but would swamp a newcomer. Loading on a plain mod list without DLCs,
`About/About.xml` and `README.md` were a separate review running at the same time and are not covered here.

The fixes are kept by `Tools/Tests/ReviewFirstDaysTests.cs`.

## How it was checked

- **The first days.** Each system's first-day rule read from the code: its start gate (a check against the game's tick or
  day), its rate, its cap, and how it tells the player (`UI/Tell.cs`: a message, a line in the evening's news, a letter,
  a question). `Tools/Balance` measures only after a 30-day warm-up (`Sim.WarmupDays`), so it gives no numbers for the
  first days; the rates below come from the code's own constants. The gods' yearly pace is from `docs/review-gods-pace.md`.
  Rimfolk's events drawn by the storyteller were counted from the defs (665 incidents, parents' values inherited): every one
  with a chance of its own has an earliest day of 4 or later
  (four full days after the landing).
- **A running save.** All 126 of Rimfolk's game, world and map components scanned for collections declared without a
  value and filled only when a save is read (a component a save never had is made by its constructor and never read, so
  anything filled only on reading stays empty); every hit is an index built on first use, an older save's reader, or a
  temporary list for saving. Then every "first look" a load can start: the council, wishes, life goals, names, the
  calendar's backfill, the heart, renown, elections, meetings, dilemmas, personal stories, camps, world events, the gods.
- **The update letter.** `UI/WhatsNew.cs` and `UI/WhatsNewMath.cs` for every case of the version last seen: the same, older,
  far older, unknown, not a version.
- **The settings and the Almanac.** The 406 rows of the first four pages of the settings window printed with their labels and
  lines and read as a newcomer would, the other mods' page by its headings; "Start here" read in full against the windows, the panels and the settings as they ship.

## The first three days, counted

Default settings, a new colony of three to six, Cassandra or Randy. Day 1 is the landing day; "after three days" means
three full days after the landing (the game's tick 180,000).

**On the screen from the first moment** (no letter; each is a setting under How you're told unless said):

| What | When | How often | Turned off by |
|---|---|---|---|
| Eight on-screen panels: the mood board, the mood trend, the colony's vitals, the council at a glance, the alerts, health, work and idle, the inventory | from the first frame on the map | always there | "Show on-screen panels", or the button with small panels among the play settings |
| The game's alert list and resource list step aside for the Alerts and Inventory panels | from the first frame | while the panels show | "Hide the game's own alert list ...", "Hide the game's own resource list ..." |
| Four buttons on the bottom bar (council with the count of what waits, region, defense, planning) and "more" | always | | "Show the ... button", "A more button ..." |
| Slow speed buttons (½× and ¼×) | always | | "Slow speed buttons" |
| A large portrait above the inspect pane (the game's own drawing: Rimfolk ships no painted pictures) | when someone is selected and no tab is open | | "A large portrait at the inspect pane" |
| The hover card over a colonist (the game's tooltip for them hidden) | after the mouse rests 0.4 seconds | | "Hover card on the map" |
| Badges and a heart line on the colonist bar | when one has something to show | | "Badges on the colonist bar", "Heart line under each portrait" |
| The mood's name beside the game's mood bubble; the temperature readout in colour | as the game shows them | | "Name the mood ...", "The game's temperature in colour" |
| Rimfolk's windows in place of the game's: a weapon's, a piece of apparel's and an item's info, a colonist's card, the trade window, Rimfolk's letters as cards | when opened | | "Open Rimfolk's ... card first", "Rimfolk's colonist card", "Rimfolk's own trade window" (What's on, Trade screen), "Rimfolk's event cards" |
| "Choose another landing site" in the game's menu | the first three days | | none (it is gone after three days) |

**Letters, questions and windows:**

| What | When | How often | Turned off by |
|---|---|---|---|
| The welcome letter | 1,250 ticks after the game first runs: about 20 seconds at normal speed, half an in-game hour | once a colony | none |
| The update letter | never in a new colony (the version is only marked as seen) | | "A letter after each update" |
| The evening's colony news as a letter | an evening with a line that is important or bad news; otherwise the lines go to the History tab | rare in the first days | "Colony news", "Only on days that matter" |
| A question about strangers on the map | after two days, while visitors, traders or a lodger are there (2 in 100 an hour for each kind); with only wild animals about, 2 in 1,000 an hour (five questions are about wild animals) | roughly one visit in four brings one | "Council dilemmas" |
| A god's own happening on the land, or between the colony's people | from the first hour when its reason holds (see proposal 1) | up to about one a day in a typical colony (the gods' pace review: 65 a year) | "Gods" |

No window opens by itself in the first days.

**Messages and lines in the evening's news:**

| What | When | How often | Turned off by |
|---|---|---|---|
| A colonist plans a sleeping spot in a sheltered place after a night on the ground, or takes a short break when recreation is nearly gone | from the first day | each colonist once a day at most, a quarter chance at each look, two open plans at most | "Colonists fix what bothers them", "... and may place plans for small things" |
| A moment with the colony's pet, a wild animal or a visitor | after two days | at most three a day, three hours apart; with a pet and wild animals about, up to about one a day. Flavour ones are not told at the default "How many messages" | "Encounters", the slider "Moments with strangers and animals" |
| Everyday frictions | after two days | now and then | "Everyday frictions" |
| Everyday ailments | from the first long working day; those from food after two days | one with a message waits a season after the last | "Everyday ailments" |

Over all of it the teller holds Rimfolk to 12 messages and 4 letters that only tell a day for each colony, and its
questions 12 hours apart unless tied to a day or a place (`UI/TellMath.cs`, `Lean/LetterGap.cs`).

**Over the colonists' heads.** Without Interaction Bubbles, speech shows as floating text (`SpeechMath.Shows`). A line
about how someone is comes at most once an hour on the map being looked at, and the same colonist at most once a day
(`Immersion/StateSpeech.cs`); habit lines two an hour on the map, each colonist once in six hours (`VoiceMath`); weather
remarks on a change of weather; Rimfolk's moments between colonists through the game's social log. Nobody speaks asleep.

**Not in the first three days** (when each begins in a new colony):

| What | From | Where |
|---|---|---|
| Wishes (a letter each) | after three days, then about one every two days a colony | `CouncilGameComponent.TryGenerateWishIn` |
| Life goals | three days in the colony, then a fifth chance a day | `Aspirations.TryChoose` |
| The council's first meeting | after about four days, called in the morning for the evening | `Ambitions.HourlyTick` (`Mathf.Min(4, days between meetings)`) |
| Rimfolk's events drawn by the storyteller | after four days (one of them), five (five more), six (42 more); most after ten to twenty | the incidents' `earliestDay` |
| Dilemmas | after five days, then about every ten | `Dilemmas.Hourly` |
| Elections | after eight days, with three who can vote | `Offices.Daily` |
| Personal stories | after about a week (eight days with three colonists, six with six) | `ArcMath.MinGapDays` |
| World events | ten days plus a third of the interval: about 20 to 31 days after the landing | `WorldSituations` |
| Camps, a god coming to the gate | after twenty days | `CampTracker.Blocker`, `GodsOnMapMath.EarliestDay` |
| Personal touches | three to six days, and a private room | `PersonalTouchTracker` |

**The busiest moments.** The first minute: the panels, the bottom bar's new buttons and the colonist bar's badges are all
there before any letter, and the game's own alert list and resource list are gone; the welcome letter follows about twenty
seconds in. The first morning after a night on the ground: up to two sleeping spots planned by the colonists themselves,
told in the evening's news. Three to five days in: the first wish letters, the first meeting's letter, and five days in the
first dilemmas and events all start within two days of each other. The one source with no start date is the gods' own
happenings (proposal 1).

## Adding Rimfolk to a running save

What the first day after loading brings: the welcome letter (about 20 seconds in); the panels in place of the game's
alert list and resource list; wishes may begin at once (their three days count from the game's start, long past), about
one every two days a colony; the first morning, an election letter when three or more can vote (the eighth day is long
past); life goals, a fifth chance a day for each colonist, told in the evening's news; the names colonists earned in one
line for the first round (`Epithets.Daily`); the council's first meeting about four days after the load; dilemmas after
their usual interval, or sooner for a question tied to its moment; personal stories within days; camps at their usual
chance from the first day; world events 10 to 21 days after the load; the gods at their full pace.

Looked at and fine:

- **Nothing assumes data exists.** The scan above found no collection of a component left empty on a first load; the
  council's trackers are all made with the component; the calendar's backfill writes the founding day and what the
  chronicle remembers without a word; renown, the heart and the good heart take note at their first look without telling.
- **No flood.** Every first look tells through the teller (life goals, names, ailments, encounters: lines in the evening's
  news), whose caps hold; the year's letter comes only on a year's day; the welcome letter is once a colony.
- **The update letter for a save Rimfolk was just added to**: the version is only marked seen; the welcome letter comes.

## Found and changed

| Where | What a new player met before | Now |
|---|---|---|
| `UI/WhatsNewMath.cs:76` (`OnLoad`), `UI/WhatsNew.cs:209` and `:243` | Someone who has never seen Rimfolk on their computer (no version last seen) loading a save that already had it, such as a save passed on by a friend, got "Rimfolk has been updated to version 0.382.0 since you last played. The newest round:" with that round's points, about changes they never saw. A save Rimfolk was just added to, and a new colony, were already right. | They get the welcome letter instead (what Rimfolk is, where the council button is, "Start here"); the version is marked seen. An update since a known version still brings the update letter, eight rounds named at most. |
| `Lean/LetterGap.cs:28` | The letter after an update counted as one of Rimfolk's questions, so the next real question waited 12 hours after every update. | It asks nothing and holds nothing back, like the welcome letter and the evening's news. |
| `Languages/English/Keyed/Rimfolk_Guide.xml:12`, the welcome letter | Said nothing of the panels, though the game's alert list and resource list are gone from the first frame, nor when anything begins, so the first three quiet days could read as Rimfolk not working. | "In a new colony it starts quietly: the first wishes come after three days, and the council first meets after about four", and a paragraph on the panels standing in for the game's two lists and the button that shows or hides them. |
| `Defs/AlmanacArticleDefs/Almanac_Guide.xml:23-24`, "Start here", Your first days | Started with This week; never said when things begin, that the panels replace the game's lists, or that another landing site is offered for three days. | Two points first: when the first wishes, meeting, dilemmas, events, election, camps and world events come (by the code's own days, kept by the test), the panels and where to hide them, and the menu's "Choose another landing site". |
| `Almanac_Guide.xml:59-61`, "Start here", Portraits | "Where Rimfolk's portrait library has a painted picture" read as if the mod ships one; a deleted picture "the portrait scripts never bring back" named the player's own kit. | Its own point: painted pictures are optional and not part of Rimfolk, from a library folder of your own or a mod; without one, the game's own drawing. A deleted picture "is not offered again". |
| `Rimfolk_Portraits.xml:28-29`, `:63`, `:70` (settings, Portraits) | "Painted portraits from the library: Portraits show a painted picture for each person, chosen once and kept" (on, and doing nothing without a library); the tooltip said the pictures come from "the player's own pack"; the folder's line and tooltip spoke of "the next batches". | "A painted picture for each person, from a library folder of your own; Rimfolk comes without pictures."; the folder "Optional: your own folder of painted portraits (Rimfolk has none) ..."; the tooltip says that until then every portrait is the game's own face, and missing.csv says "which pictures to add". |
| `Rimfolk_Outsiders.xml:22`, `:24` (How much happens, People's lives) | "How often they talk by themselves", under animals' moments: who "they" are was not said. | "How often colonists talk with outsiders by themselves", its line naming visitors, traders and guests. |
| `Rimfolk_HudLook.xml:10` | "Classic on-screen panels: The panels as they were, kept as a backup". | "The panels in their older, plainer look: no cards, the numbers written out." |

## The settings window and "Start here", looked at and fine

- The five pages read as questions a player asks (How much happens, How hard, What's on, How you're told, Your other
  mods); each has a line saying what it is for, every row a line saying what you'll notice and a tooltip with its default,
  and the search box finds any row. Your other mods shows only the mods loaded, and names the others at its foot.
- Rows whose switch is off are greyed with the reason; a mod's rows say which mod they need.
- "Start here" names the four windows and their views as `UI/PagesMath.cs` has them, and the settings' five pages and
  four presets as they are. The settings pages' old names (Advanced, Interface, Building, Council, Heart & health) are left
  only in seven keys the code no longer reads (`CC_Bar_Off`, `CC_Shelf_Off`, `CC_SetPreset_Default_Tip` and the like); the
  keys the code reads (`..._HowTold`, `..._WhatsOn`, `..._TipWhole`) name the pages as they are.
- No setting names the player's own files except the portrait library (now said to be optional); "Write carrying decisions
  to the log (for bug reports)" says what it is for.

## Proposals: defaults that suit the player's long game

Not changed: the player plays with these. For the player to choose.

1. **The gods' own happenings from the first day.** Now: a happening never seen counts as long past
   (`GodPace.DaysSince` gives 99,999 days for never), so the 42 drawn on the land and the 48 between the colony's people
   can come from the first hour when their reason holds, at their full chance, while the comings at the gate wait twenty
   days. A newcomer meets the gods' messages before knowing their own colonists. Suggestion: count "never" from the game's
   start (each waits its own gap from the landing), or nothing of the gods' own before day 10.
2. **Eight panels, and the game's alert list and resource list hidden** (`hudShown`, `hudHideGameAlerts`,
   `hudHideGameResources`: on). A newcomer's familiar alerts and stock vanish on the first frame. Suggestion: a new settings
   file keeps the game's two lists, or starts with three panels (moods, vitals, council) and the rest one right-click away.
3. **Rimfolk's cards and windows in place of the game's** (`weaponCardFirst`, `apparelCardFirst`, `itemCardFirst`,
   `colonistCard`, `tradeWindow`, `hoverHideGameTip`: on). The game's info card, trade screen and tooltip, which every guide
   shows, are replaced. Suggestion: off for a new settings file, Rimfolk's one button away.
4. **The game's own care and work changed without a word** (`harmlessMedicine` none, `medicineByNeed`, `restByNeed`,
   Harvest and Haul built in (`haulOwnWork` and its parts), `frostHarvestAuto`, `weaponKitSelf`, `shelfReserves`,
   `chewOutOfStores`). A doctor skipping medicine on a bruise or a hauler behaving differently reads as a bug. Suggestion: a
   short section on "Start here", "What Rimfolk changes in the game's own rules", each with its setting.
5. **Colonists placing plans by themselves** (`autonomyPlans`: on): a sleeping spot after a night on the ground, a lamp,
   a plant pot or a cooler in their room. Blueprints the player never placed appear on day 2. Suggestion: off at first.
6. **Everyday events at 135%** (`eventDensity` 1.35 since 3 December 2026, 1.25 when this was written): every
   storyteller's everyday events about a third more often than the game. Suggestion: 100% for a new settings file. (The
   player asked for more instead, on 3 December 2026: "we can increase the overall event density a little bit".)
7. **Most of the world map's quests at home** (`awayQuestShare` 0.15 since 3 December 2026, 0.5 when this was written).
   Quest offers differ from what a newcomer knows. Suggestion: 100% for a new settings file. (The player asked for fewer
   instead, the same day: "they should just be rare".)
8. **Every realistic way to die on, everyday hurts at 100%** (`seriousIllnesses`, `crowdedSickness`, `frailty`,
   `dirtyWounds`, `endOfLife`, `everydayHurts`). Deaths the base game doesn't have. Suggestion: keep, but name them in the
   welcome letter, or offer the Light touch preset there for a first colony.
9. **Strain with days off and bad afternoons at Balanced stakes** (`heartEpisodes`, `heartBadDays`): a colonist keeping
   to their room for half a day. Suggestion: the welcome letter names the presets (Light touch for a first colony).
10. **The settings window opens on How much happens**, its first row "Gatherings a week before the colony's own wait",
    with the quick setups on the third page. Suggestion: open first on What's on, or put the quick setups and presets'
    note at the top of the first page.
11. **Portrait rows that need pictures stay active without a library** (backdrop, line round the person, depth,
    expressions, the backdrop alive, creatures). Suggestion: greyed with "No painted pictures yet: set a library folder"
    while the library is empty.
12. **Speech as floating text without Interaction Bubbles** (`speechShows` Bubbles falls back to floating text). Busier
    than bubbles. Suggestion: name Interaction Bubbles as recommended in the mod's description (the other review has the
    README), or show only the first sentence as floating text.
13. **Weather that moves the temperature and a drifting climate** (`dynamicWeather`, `weatherTemperature`, `climateDrift`
    Random). Temperatures differ from the game's forecast and the world's numbers over the years. Suggestion: keep, and name
    them under proposal 4's section.
14. **"Travelers to the remote"** (How much happens): an odd label. Suggestion: "Travelers to a remote home"; left as it is
    because the region's Almanac page and the README (the other review's) quote it by name.
15. **"Start here" is long** (about 3,400 words). Suggestion: a short page "Your first hour" of five lines before it,
    leading to the rest.

## Not tried in the game

The lead can't run the game. Worth trying in a fresh game: a new colony's first three days with the defaults (the welcome
letter about 20 seconds in, the panels, a sleeping spot planned after the first night, nothing from the council before the
fourth day); a save from before Rimfolk loaded with it added (one welcome letter, no update letter, an election letter the
next morning); and a save with Rimfolk loaded after deleting `Mod_..._ColonyCouncilMod.xml` from the game's Config folder,
as a friend would on a new computer (the welcome letter, not "Rimfolk has been updated").
