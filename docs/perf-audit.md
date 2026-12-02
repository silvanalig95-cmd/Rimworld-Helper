# Performance audit (static)

<!-- kept: written by hand, kept as it is by each run -->
## The review of 2 December 2026 (RPF)

The player runs about 300 mods and long games; Rimfolk has grown a lot since the last audit of 15 November (the living land,
Quiet Wonders' effects everywhere, the gods' will, PokéWorld's picks, Dynamic Atmosphere's indoor sky, content rounds 8 and 9).
This review re-ran the audit, taught it what it missed, read the top entry points and every patch on a hot game method, and
fixed the waste it could prove. This part is kept as it is by every run; everything after it (from "Written by") is written
by `Tools/perf_audit.py` each time. A profiler in a real save has the last word.

### The numbers

| Run | Entry points | Units an hour |
|---|---|---|
| 15 November: the old script on the code of then (this page's old top 40) | 309 | 7,736,072,553 |
| 2 December: the old script on today's code, before it was taught | 1,495 | 366,892,808,038 |
| 2 December: the taught script, today's code before the fixes ("Before" below) | 1,546 | 1,709,997,879 |
| 2 December: the taught script, after the fixes | 1,545 | 1,699,346,250 |

The old script read 367 billion units mostly from gates it didn't know, not from new waste: `if (slice < 0 || !Harm.On) return;`
counted as no gate (so the harm book's hourly part ran 2,500 times an hour), a one-time migration (`if (versesFrom >= 1)
return; versesFrom = 1;`) as every call, a version stamp (`if (loadedVersion == Folder.Version) return;`) as every frame, a
queue drained on a tick (`if (sweeps.Count > 0) { ...; sweeps.Clear(); }`) as every tick, a calculation redone only when a
knob was turned as every frame, and calls resolved by name to an unrelated method of the same name (a weapon's
`Special(...)` read as the climate's). Its top 10 then: FramedWindow.DoWindowContents 253,548,779,025; Window_DefensePlanner
84,685,455,412; RimfolkTabWindow 19,566,136,982; ITab_Pawn_Story 2,082,402,607; Window_Search 1,909,984,267; the harm book
into HarmFour.Hourly 1,821,419,102; ITab_Pawn_Culture 964,537,174; DefenseOverlay.MapComponentUpdate 655,222,541; the region
book's hour 375,163,531; the haul book's sweep 126,762,358.

The 15 November top 10, for the record: AilmentTracker.Slice 4,234,608,766; MainTabWindow_Council 3,413,509,400;
PlayOutTracker.Step 57,189,755; Dialog_Camp 12,199,607; Window_FloorPicker 3,900,612; Window_DefensePlanner 3,310,463;
Window_RoomPlanner 1,577,385; Patch_AilmentDiet 1,527,066; MainTabWindow_Rooms 1,331,270; DefenseOverlay.MapComponentOnGUI
1,040,084.

Before and after the fixes, with the taught script (top 10; per-frame entries cost only while their window is open):

| # | Before | Units an hour | After | Units an hour |
|---|---|---|---|---|
| 1 | FramedWindow.DoWindowContents | 283,686,100 | FramedWindow.DoWindowContents | 274,372,203 |
| 2 | Window_DefensePlanner.DoWindowContents | 257,546,536 | Window_DefensePlanner.DoWindowContents | 257,546,536 |
| 3 | Patch_DeepStorageContentsRating.Postfix | 116,888,582 | Patch_DeepStorageContentsRating.Postfix | 116,888,582 |
| 4 | RimfolkTabWindow.DoWindowContents | 113,985,712 | RimfolkTabWindow.DoWindowContents | 113,985,712 |
| 5 | Patch_ShelfReserveFetch.Postfix | 108,886,924 | Patch_ShelfReserveFetch.Postfix | 108,886,924 |
| 6 | Patch_ApparelGearRow.Postfix | 86,852,997 | Patch_ApparelGearRow.Postfix | 86,803,017 |
| 7 | Patch_ApparelNiceInventoryRow.Postfix | 57,871,454 | Patch_ApparelNiceInventoryRow.Postfix | 57,871,454 |
| 8 | Patch_ApparelNiceInventoryCell.Postfix | 57,871,454 | Patch_ApparelNiceInventoryCell.Postfix | 57,871,454 |
| 9 | Patch_ApparelNiceInventorySlot.Postfix | 57,871,454 | Patch_ApparelNiceInventorySlot.Postfix | 57,871,454 |
| 10 | PlayOutTracker.GameComponentTick → PlayOutTracker.Step | 54,592,931 | PlayOutTracker.GameComponentTick → PlayOutTracker.Step | 54,592,921 |

What the fixes changed, one run of each (the audit's units; the work an entry point does each time it is called):

| What | Before | After |
|---|---|---|
| Dialog_Camp.DoFramedContents (each GUI event while a camp is talked to) | 125,623 | 2,720 |
| DefenseOverlay.MapComponentOnGUI (each GUI event with the defense overlay on) | 624 | 3.8 |
| QuietWondersFx.Scatter (a few effects round a point) | 36.8 | 8.0 |
| QuietWondersFx.ShowWith (one effect) | 3.0 | 0.6 |
| QWLand.Raw (one of the land's effects) | 4.0 | 2.6 |
| QWSweep.Dust (a puff where something is worked) | 9.8 | 4.0 |
| GuestCheck.Size (Hospitality's guest tab, each GUI event) | 2.0 | 0 |
| BaseOverlay.Draw (each frame with the base overlay on) | 185 | 174, and no new highlights, lists or keys each frame |

### What the audit was taught (Tools/perf_audit.py)

- Gates it now reads: `||` with a gate kept in a variable (`if (slice < 0 || !On) return;`); `Sched.Mod(now, P) != K` and
  `Sched.Mod(now, P) >= R` (the first stretch of each period); a one-time pass or a version stamp set after its test (`if
  (seen == Version) return; ...; seen = Version;`); a request flag cleared (`if (!refreshSoon) return; refreshSoon = false;`);
  a queue drained where it is tested; a test of what was drawn last against what is there now whose code keeps the new one
  (`if (s != drawn || stamp != labelsStamp) Prepare(s);`, looked up into `Prepare`); a control just changed (`before !=
  x || turned`) and a `clicked` flag; a keyed memo kept to a size (`if (kept.Count > 48) kept.Clear();`: once per key); a
  kept entry handed on in a loop (`if (kept.TryGetValue(k, out h) && fresh) { Use(h); continue; }`); an age test either way
  (`now - x.tick < K`, `now - adviceTick >= TicksPerHour`) and `Fresh.Holds`; `% Period()` with a period of its own; the
  camera's view (`OnScreen`, `InView`, `CurrentViewRect`) as a fifth; arcs advancing or fizzling as events.
- Calls resolved by name alone now need the same number of arguments (and overloads and a subclass's method of the same
  name are narrowed the same way).
- Two new kinds of work: effects made on the map (Quiet Wonders' calls, `FleckMaker`, `MoteMaker`, sounds, effecters) and
  reflection (a lookup by name, a reflected call such as `getter.Invoke(obj, null)` or `method.Invoke(null, new object[] {...})`,
  a field read through it).
- New entry points: rare and long ticks, the AI's conditions (`Satisfied`) and work givers (`HasJobOnThing`, `JobOnThing`,
  `HasJobOnCell`, `ShouldSkip`, `GetPriority`), a selected thing's gizmos and inspect string, a stat's explanation.
- Harmony: patches found through `TargetMethod()` (the first lookup that isn't a helper kept in a field; a mod's type found
  by name reads as `*`), and how often the game calls about 150 hot methods the mod patches (per pawn per tick: the health
  tick, the job driver's tick, the rotation, footprints; per pawn drawn per frame: `PawnRenderer.GetDrawParms`, the render
  tree; the gear tab's rows, the trade rows, the main buttons, every GUI pass; job searches, work givers, hauling, reach and
  doors; power, glowers, plant growth); before, each counted as a game event, twice an hour.
- The page keeps this part between its markers, and the top 80 entry points and methods are kept in `docs/perf-audit.json`
  for the next run's "Before" column (by default; `--compare` names another).

### What was changed (behaviour kept; nothing of the game's rules or saves)

1. Quiet Wonders' brief effects are not made out of the camera's view (`QuietWondersFx.ShowWith` and `QWLand.Raw`, through
   `QuietWondersFx.OnScreen`: the map looked at, the view widened by six cells, the world map shown counts as out of view).
   Brief: over within three seconds, its rise, life and rest together (`QuietWondersFxMath.Brief`; 18 of its 42 effects:
   the work's dust, sparks, embers, glints, splashes, steam and glows); a lasting one (the mist lies twelve to twenty
   seconds, smoke, a vapour, wisps, memory lights, birds, butterflies) is made wherever it is, as before, so whoever jumps
   to an event sees what its words say. A brief effect out of view answers true, as if shown, so the caller's own effect
   (the game's dust puff, sparks) isn't made there either; without Quiet Wonders, with its setting off or on another map
   it answers false as before and the caller's own effect shows as it always did. The edits to the shared files:
   `QuietWondersFx.cs` (the check after the existing map check; the direct call below) and `QuietWondersFxMath.cs` (lines
   appended only: `ViewMargin`, the pure `InView`, `BriefSeconds` and `Brief`).
2. Quiet Wonders' spawn is called directly (a delegate made once) when it returns nothing, instead of a reflected call with
   an array of twelve boxed arguments for every effect; the reflected call stays for a version whose spawn returns
   something. The same in `QWLand.Raw`.
3. The sweep's helpers (`QWSweep`, `QWSweepCreatures`) answer `Unseen(map)` for a point out of view: true with Quiet Wonders
   on and the map the one looked at (nothing made, by them or by the caller), false otherwise as before. Before, an
   unseen point answered false and every caller then made the game's own effect off screen. The smoke and the burning
   keep answering false out of view: the game's smoke in their place lingers long enough to be seen, and is still made.
4. The gear tab's colonist for each row (`ITab_Pawn_Gear.SelPawnForGear`), Hospitality's guest tab's pawn (`ITab.SelPawn`)
   and the inspect pane's top (`PaneTopY`) are read through direct calls made once (`Lean/GameGetters.cs`), not a reflected
   call per row per frame (the weapon and apparel ratings and suggestions on the gear tab, the guest checklist).
5. The camp's dialog works out its asks' rows (their words, tooltip and why one can't be asked) and the silver at hand once
   a real second and at once after a click in it, not on every GUI event; the game is paused while a camp is talked to, and
   an ask clicked is checked again as it is made (`Camp.DoAsk`).
6. The defense overlay works out the selected line's name over its gate when the line, the lines or the survey change, not
   on every GUI event (it went through every line's name to number those with the same one).
7. The base overlay hands on the highlight it made for each finding while the review's list is the same and the finding is
   drawn the same way, instead of a new highlight with its cells copied and its key joined each frame; they are let go when
   the overlay is hidden, the list is worked out again or the map changes. The map's highlights come back in a kept list (no
   iterator made three times a frame).

### What the top entries are (read, not changed)

- FramedWindow.DoWindowContents is the mean over Rimfolk's 44 framed windows. Its largest part, the room-rearranging
  window, works its arrangement out only when a knob or the "move stocked" switch changes (the audit now reads it so); the
  rest is the camp's dialog (fixed above) and the pages drawn in a window.
- Window_DefensePlanner.DoWindowContents: the planner's layouts are built once for each choice of numbers and kept (48 at
  most), so the cost the audit spreads over every frame is a click's; its own frame is about 70 fixed lines translated
  (dictionary lookups), which the game's own windows also do.
- Patch_DeepStorageContentsRating, Patch_ApparelGearRow, the Nice Inventory rows: one badge a row while the tab is open;
  the rating is kept for each weapon and piece of apparel (by kind, or by the thing for an hour of game time), so the audit's
  figure is mostly the first rating spread over frames.
- Patch_ShelfReserveFetch, Patch_ShelfReserveCell, Patch_ShelfReserveAccepts: they return at once unless the colony has a
  shelf with reserved slots; with one, each shelf's state is kept for 120 ticks.
- PlayOutTracker.Step, the region book's hour, the camps' raids, the arcs' hour, the peoples' magic, the journeys: their
  heavy parts (the herd walked home, a keepsake carried, the dropped cell beside a shrine, the exit of a journey) run when
  something happens, which the audit can only guess at; no waste was found in them.

### Noted for the other reviews (not changed here)

- RAS (ailments and setbacks): the old top entry, AilmentTracker.Slice (4,234,608,766 units an hour on 15 November), now
  reads 4,111,028 (a tenth of the colony each 250 ticks, each colonist once an hour). What is left in it is
  AilmentTracker.Hour (Ailments/AilmentTracker.cs:271): for each counted cause with enough hours it builds a string key
  (`def.defName + "|" + (int)c.trigger`) to see whether it rolled today; an int key (the def's index and the trigger) would
  do without the strings. StatPart_Frailty.TransformValue translates nothing (its words are only built for the explanation);
  the audit's figure for it is the explanation's. SetbackTracker.Refresh (every 60 ticks, 6,181 units a run by the audit's
  reckoning) translates a caravan's trouble (Setbacks/SetbackTracker.cs:427) on every refresh while it lasts, for each
  colonist in the caravan; only in a caravan in trouble, so nothing to change unless a profile says otherwise.
- RSB (saints, old powers, beasts): Patch_SaintGizmo.Postfix (Gods/Saints/SaintsPatches.cs:198, every frame while a statue
  is selected) has `SaintsPlaces.GizmoFor` ask `Choices()` (Gods/Saints/SaintsPlaces.cs:206: the saints that can be raised,
  each with its words, 3,700 units) only to see whether there are none, before it looks whether the statue is raised
  already (`if (Choices().Count == 0 && r == null)`): asking `r == null` first skips it for a raised statue, and keeping the
  count for a second would do for the rest. OldPowers.Step and BeastBook.Rare showed nothing to change at their real pace
  (their words are built when something ends or is found).

### Not tried in the game

Nothing here was seen in a game: the effects out of view (whether six cells and three seconds are enough for the gods'
largest brief effects when the camera moves; Quiet Wonders' own spawn as a direct call), the camp's dialog after a click,
the gear tab with Nice Inventory Tab and Hospitality's guest tab
through the direct getters (if a game version changes those getters, they now answer nobody instead of failing on the
first call), the base overlay left on. A profiler in a real save (Dubs Performance Analyzer) has the last word on all of
the audit's estimates.

## The second review of 2 December 2026, after content rounds 11 and 12

Its notes are `docs/review-performance-2.md`. In short: what the rounds added sits behind the clocks that were already
there (the council's ask, the storyteller's draw, the hourly and daily passes of the colonists' lives), so the hour's total
barely moved (1,706,504,651 units by this script's old self on the first review's release, 1,729,641,010 on today's code);
what grew is how much those passes do on the one tick they run. The audit was taught the size of each list of the mod's
defs, the workers a loop over them calls (`def.Worker.TryCast(...)` was out of its sight before), a work giver's
`ShouldSkip`, the storyteller's draw over all the events, the game's quest-lodger check, and a table of the longest single
runs. The fixes: the colony's people at home worked out once a moment and shared by the council's questions and the events
(`MapFacts.ResidentsOf`, `PeopleOf`, `QuestLodger`), the rich ground looked for within reach of the fields, the dark doors
only in winter, a round 10 quest's ground drawn only for the stage it was marked for. The "Before" column below is today's
code before those fixes, read by the taught script.
<!-- /kept -->

Written by `Tools/perf_audit.py` (run `python3 Tools/perf_audit.py` from the repository root; `--json` saves the
numbers, `--compare` adds an earlier run's). It reads the mod's C# without the game: it finds every entry point the
game calls on a clock or often, follows the calls into Rimfolk's own code, and weighs what runs inside loops. The
cost of an entry point is how often it runs in an in-game hour times the weighted work of one run. These are
estimates for ranking where to look, not measurements; a profiler in a real save has the last word.

**Assumptions.** A large colony: 20 colonists, 120 pawns on the map, a few thousand things; speed 3 at 60 frames a
second (an in-game hour is about 833 frames; GUI code runs at least twice a frame). Vanilla asks situational moods
every 100 ticks per colonist, checks alerts every 24 frames and works out moods every 150 ticks. A loop multiplies
what is in it by what it goes over (colonists 20, all pawns 120, things 400, cells 200, rooms 60, a list of Rimfolk's
defs as many as its Defs folder holds of the kind (IncidentDef 665, DilemmaDef 379, DreamDef 315, EncounterDef 303, WishDef 164, ArcDef 73), the game's big def
lists 500 to 3,000, other lists 12). A pass gated by the tick of the hour runs once an hour, by
the first hour of the day once a day, by `Rand.Chance(p)` p of the time. Weights (rough units, a LINQ iterator with its
delegate is 1): LINQ; def by name; def scan; string; Translate; pawn scan; room query; lister scan; reach or path; new collection; stat; effect; reflection; quest scan — see `PATTERNS` in the script.

Per-frame code (windows, tabs, overlays) only costs while it is on screen; it is ranked by its cost while open.

Entry points found: 1581. Estimated total: 1,746,884,115 units an hour (before: 1,747,403,172).

"Before" is today's code before this review's fixes, read by the taught script, read by this same script. An entry point that is gone or new shows "–".

| Kind | Units an hour | Share | Before |
|---|---|---|---|
| frame | 739,080,406 | 42% | 739,080,521 |
| patch | 663,786,318 | 38% | 663,786,445 |
| tick | 320,511,914 | 18% | 321,025,567 |
| job | 22,248,740 | 1% | 22,248,748 |
| event | 346,770 | 0% | 351,924 |
| job tick | 309,500 | 0% | 309,500 |
| mood | 291,143 | 0% | 291,143 |
| stat | 171,728 | 0% | 171,728 |
| alert | 134,672 | 0% | 134,672 |
| talk | 2,925 | 0% | 2,925 |

## The longest single runs (top 15)

The passes on the game's clock (and the events' checks) by the work of one run: everything in a run happens on one
tick, so a large one is felt as a stutter however seldom it comes. Most of each figure is what the audit cannot tell
is rare inside the pass (something found, a letter sent), so these are where to look first with a profiler.

| # | Pass | Where | Runs an hour | Work a run | Before |
|---|---|---|---|---|---|
| 1 | RegionBook.GameComponentTick → RegionBook.Daily | `Source/ColonyCouncil/World/Region/RegionBook.cs:208` | 1/24 | 249,150,900 | 249,220,535 |
| 2 | CampTracker.GameComponentTick → Camp.Hourly | `Source/ColonyCouncil/Camps/CampLife.cs:134` | 1/250 | 168,859,545 | 168,952,461 |
| 3 | RegionBook.GameComponentTick → RegionBook.Hourly | `Source/ColonyCouncil/World/Region/RegionBook.cs:181` | 1 | 46,956,573 | 46,971,049 |
| 4 | CalendarTracker.GameComponentTick → ColonyCalendar.Hourly | `Source/ColonyCouncil/Calendar/ColonyCalendar.cs:254` | 1 | 10,609,368 | 10,776,188 |
| 5 | CampTimer.GameComponentTick → CampTimer.HourAt | `Source/ColonyCouncil/Camps/CampTimer.cs:62` | 1 | 10,409,484 | 10,409,560 |
| 6 | CouncilGameComponent.GameComponentTick → CouncilGameComponent.HourlyPeople | `Source/ColonyCouncil/CouncilGameComponent.cs:627` | 1 | 7,032,428 | 7,188,686 |
| 7 | CouncilGameComponent.GameComponentTick → CouncilGameComponent.DailySecond | `Source/ColonyCouncil/CouncilDynamics.cs:799` | 1/24 | 5,549,426 | 5,666,001 |
| 8 | CampTracker.GameComponentTick → CampRaids.Watch | `Source/ColonyCouncil/Camps/CampRaid.cs:642` | 10 | 3,863,804 | 3,863,804 |
| 9 | JourneyBook.GameComponentTick → JourneyRun.Rare | `Source/ColonyCouncil/Journeys/JourneyRun.cs:63` | 10 | 3,283,476 | 3,283,476 |
| 10 | PeoplesMagicBook.GameComponentTick → PeoplesMagicWatch.Pass | `Source/ColonyCouncil/Peoples/Magic/PeoplesMagicWatch.cs:150` | 10 | 3,002,064 | 3,002,064 |
| 11 | CouncilGameComponent.GameComponentTick → CouncilGameComponent.HourlyEvents | `Source/ColonyCouncil/CouncilGameComponent.cs:671` | 1 | 2,736,204 | 2,736,253 |
| 12 | ArcTracker.GameComponentTick → ArcTracker.Hourly | `Source/ColonyCouncil/Arcs/ArcTracker.cs:165` | 1 | 2,415,829 | 2,415,875 |
| 13 | NotableBook.GameComponentTick → Diplomacy.Hourly | `Source/ColonyCouncil/Diplomacy/Diplomacy.cs:33` | 1 | 2,223,456 | 2,254,955 |
| 14 | CouncilGameComponent.GameComponentTick → CouncilGameComponent.DailyFirst | `Source/ColonyCouncil/CouncilDynamics.cs:774` | 1/24 | 1,618,154 | 1,618,167 |
| 15 | PlayOutTracker.GameComponentTick → PlayOutTracker.Step | `Source/ColonyCouncil/PlayOut/PlayOutTracker.cs:184` | 10 | 1,557,476 | 1,557,476 |

## Entry points, by estimated cost (top 40)

Runs an hour × work a run = units an hour. "Work" lists the biggest kinds of work inside (inclusive of what it calls).

| # | Entry point | Where | Runs an hour | Work a run | Units an hour | Work | Before |
|---|---|---|---|---|---|---|---|
| 1 | FramedWindow.DoWindowContents | `Source/ColonyCouncil/UI/WindowFrame.cs:569` | 1,666 | 165,164 | 275,162,480 | string 35%, new collection 31%, Translate 16%, LINQ 8% | 275,162,595 |
| 2 | Window_DefensePlanner.DoWindowContents | `Source/ColonyCouncil/Defense/Window_DefensePlanner.cs:90` | 1,666 | 154,590 | 257,546,486 | Translate 85%, string 9%, LINQ 6%, lister scan 1% | 257,546,486 |
| 3 | Patch_DeepStorageContentsRating.Postfix | `Source/ColonyCouncil/Weapons/StorageContentsRatings.cs:63` | 24,990 | 4,678 | 116,909,773 | new collection 67%, string 27%, LINQ 5%, Translate 1% | 116,909,773 |
| 4 | RimfolkTabWindow.DoWindowContents | `Source/ColonyCouncil/UI/WindowTabs.cs:380` | 1,666 | 67,407 | 112,299,382 | string 78%, LINQ 18%, Translate 3%, new collection 2% | 112,299,382 |
| 5 | Patch_ShelfReserveFetch.Postfix | `Source/ColonyCouncil/Building/ShelfReserves.cs:1300` | 20,000 | 5,444 | 108,886,924 | LINQ 53%, lister scan 29%, new collection 16%, room query 2% | 108,886,924 |
| 6 | Patch_ApparelGearRow.Postfix | `Source/ColonyCouncil/Apparel/ApparelGearTab.cs:109` | 24,990 | 3,474 | 86,803,017 | new collection 81%, string 18%, LINQ 1%, room query 1% | 86,803,017 |
| 7 | Patch_ApparelNiceInventoryRow.Postfix | `Source/ColonyCouncil/Apparel/ApparelGearTab.cs:152` | 16,660 | 3,474 | 57,871,454 | new collection 81%, string 18%, LINQ 1%, room query 1% | 57,871,454 |
| 8 | Patch_ApparelNiceInventoryCell.Postfix | `Source/ColonyCouncil/Apparel/ApparelGearTab.cs:191` | 16,660 | 3,474 | 57,871,454 | new collection 81%, string 18%, LINQ 1%, room query 1% | 57,871,454 |
| 9 | Patch_ApparelNiceInventorySlot.Postfix | `Source/ColonyCouncil/Apparel/ApparelGearTab.cs:232` | 16,660 | 3,474 | 57,871,454 | new collection 81%, string 18%, LINQ 1%, room query 1% | 57,871,454 |
| 10 | RegionBook.GameComponentTick → RegionBook.Hourly (hourly) | `Source/ColonyCouncil/World/Region/RegionBook.cs:181` | 1 | 46,956,573 | 46,956,573 | reach or path 77%, LINQ 13%, quest scan 3%, new collection 3% | 46,971,049 |
| 11 | CampTracker.GameComponentTick → CampRaids.Watch (every 250 ticks) | `Source/ColonyCouncil/Camps/CampRaid.cs:642` | 10 | 3,863,804 | 38,638,040 | reach or path 54%, LINQ 25%, Translate 8%, string 5% | 38,638,040 |
| 12 | GodPresenceComponent.GameComponentUpdate | `Source/ColonyCouncil/Gods/Presence/GodPresence.cs:354` | 833 | 40,694 | 33,898,087 | LINQ 45%, effect 30%, string 7%, Translate 5% | 33,898,087 |
| 13 | JourneyBook.GameComponentTick → JourneyRun.Rare (every 250 ticks) | `Source/ColonyCouncil/Journeys/JourneyRun.cs:63` | 10 | 3,283,476 | 32,834,756 | reach or path 97%, LINQ 2%, string 1%, effect 0% | 32,834,756 |
| 14 | Patch_WeaponGearRow.Postfix | `Source/ColonyCouncil/Weapons/WeaponGearTab.cs:113` | 24,990 | 1,205 | 30,106,762 | string 73%, LINQ 24%, Translate 2%, new collection 1% | 30,106,762 |
| 15 | ITab_Pawn_Mood.FillTab | `Source/ColonyCouncil/Moods/ITab_Pawn_Mood.cs:76` | 1,666 | 18,071 | 30,105,831 | LINQ 76%, Translate 13%, string 9%, new collection 2% | 30,105,832 |
| 16 | PeoplesMagicBook.GameComponentTick → PeoplesMagicWatch.Pass (every 250 ticks) | `Source/ColonyCouncil/Peoples/Magic/PeoplesMagicWatch.cs:150` | 10 | 3,002,064 | 30,020,639 | reach or path 96%, LINQ 2%, reflection 1%, string 0% | 30,020,639 |
| 17 | Patch_ShelfReserveCell.Postfix | `Source/ColonyCouncil/Building/ShelfReserves.cs:1230` | 20,000 | 1,251 | 25,019,619 | LINQ 52%, lister scan 30%, new collection 16%, room query 2% | 25,019,619 |
| 18 | Patch_ShelfReserveAccepts.Postfix | `Source/ColonyCouncil/Building/ShelfReserves.cs:1273` | 20,000 | 1,237 | 24,742,995 | LINQ 53%, lister scan 29%, new collection 16%, room query 2% | 24,742,995 |
| 19 | Patch_WeaponNiceInventoryRow.Postfix | `Source/ColonyCouncil/Weapons/WeaponGearTab.cs:156` | 16,660 | 1,205 | 20,076,728 | string 72%, LINQ 24%, Translate 2%, new collection 1% | 20,076,728 |
| 20 | Patch_WeaponNiceInventoryCell.Postfix | `Source/ColonyCouncil/Weapons/WeaponGearTab.cs:195` | 16,660 | 1,205 | 20,076,728 | string 72%, LINQ 24%, Translate 2%, new collection 1% | 20,076,728 |
| 21 | OwnHappeningsBook.GameComponentTick → OwnHappenings.Step (when due) | `Source/ColonyCouncil/Gods/OnMap/OwnHappenings.cs:482` | 125 | 156,429 | 19,553,629 | reach or path 95%, LINQ 2%, string 1%, Translate 1% | 19,553,629 |
| 22 | Patch_HudPaint.Postfix | `Source/ColonyCouncil/Hud/HudPaint.cs:89` | 1,666 | 10,426 | 17,369,681 | string 77%, Translate 19%, new collection 2%, LINQ 2% | 17,369,681 |
| 23 | JobGiver_CampLife.TryGiveJob | `Source/ColonyCouncil/Camps/CampWork.cs:45` | 120 | 131,895 | 15,827,348 | reach or path 90%, LINQ 9%, lister scan 0%, Translate 0% | 15,827,356 |
| 24 | PlayOutTracker.GameComponentTick → PlayOutTracker.Step (every 250 ticks) | `Source/ColonyCouncil/PlayOut/PlayOutTracker.cs:184` | 10 | 1,557,476 | 15,574,758 | reach or path 78%, room query 15%, Translate 3%, LINQ 3% | 15,574,758 |
| 25 | ITab_Pawn_Story.FillTab | `Source/ColonyCouncil/UI/ITab_Pawn_Story.cs:51` | 1,666 | 7,348 | 12,241,060 | string 71%, LINQ 17%, Translate 9%, new collection 2% | 12,241,060 |
| 26 | AilmentTracker.GameComponentTick → AilmentTracker.Slice (a gate kept in a variable) | `Source/ColonyCouncil/Ailments/AilmentTracker.cs:207` | 10 | 1,220,259 | 12,202,594 | LINQ 35%, Translate 25%, string 19%, new collection 11% | 12,202,594 |
| 27 | CalendarTracker.GameComponentTick → ColonyCalendar.Hourly (hourly) | `Source/ColonyCouncil/Calendar/ColonyCalendar.cs:254` | 1 | 10,609,368 | 10,609,368 | reach or path 46%, LINQ 35%, quest scan 10%, new collection 3% | 10,776,188 |
| 28 | StoriesComponent.GameComponentTick → Missions.Tick (every 250 ticks) | `Source/ColonyCouncil/Missions/Missions.cs:525` | 10 | 1,054,632 | 10,546,320 | reach or path 87%, LINQ 4%, Translate 3%, string 2% | 10,547,256 |
| 29 | CampTimer.GameComponentTick → CampTimer.HourAt (hourly) | `Source/ColonyCouncil/Camps/CampTimer.cs:62` | 1 | 10,409,484 | 10,409,484 | new collection 50%, reach or path 35%, LINQ 15%, def by name 0% | 10,409,560 |
| 30 | RegionBook.GameComponentTick → RegionBook.Daily (every 60000 ticks) | `Source/ColonyCouncil/World/Region/RegionBook.cs:208` | 1/24 | 249,150,900 | 10,381,287 | new collection 53%, reach or path 29%, LINQ 17%, def by name 0% | 10,384,189 |
| 31 | OutsiderBook.GameComponentTick → OutsiderAuto.Rare (every 250 ticks) | `Source/ColonyCouncil/Outsiders/OutsiderAuto.cs:53` | 10 | 883,083 | 8,830,833 | reach or path 70%, Translate 13%, LINQ 9%, string 6% | 8,830,833 |
| 32 | CampTracker.GameComponentTick → Camp.Tick250 (every 250 ticks) | `Source/ColonyCouncil/Camps/CampLife.cs:18` | 10 | 837,957 | 8,379,574 | reach or path 87%, LINQ 9%, quest scan 2%, def by name 1% | 8,379,575 |
| 33 | HarmBook.GameComponentTick → HarmFour.Hourly (a gate kept in a variable) | `Source/ColonyCouncil/Harm/HarmFour.cs:103` | 10 | 728,555 | 7,285,546 | reach or path 91%, room query 8%, LINQ 0%, quest scan 0% | 7,285,546 |
| 34 | CouncilGameComponent.GameComponentTick → CouncilGameComponent.HourlyPeople (hourly) | `Source/ColonyCouncil/CouncilGameComponent.cs:627` | 1 | 7,032,428 | 7,032,428 | LINQ 67%, quest scan 9%, room query 4%, new collection 4% | 7,188,686 |
| 35 | Patch_TradeFoot.Postfix | `Source/ColonyCouncil/Trade/TradeScreen.cs:493` | 1,666 | 4,145 | 6,905,509 | new collection 33%, Translate 27%, lister scan 23%, LINQ 12% | 6,905,509 |
| 36 | Patch_ApparelInfoCardButton.Postfix | `Source/ColonyCouncil/Apparel/ApparelInfoCard.cs:232` | 1,666 | 3,579 | 5,962,689 | new collection 80%, string 18%, Translate 1%, LINQ 1% | 5,962,689 |
| 37 | Patch_SocialTabColumn.Postfix | `Source/ColonyCouncil/Patches/Patch_SocialTab.cs:133` | 1,666 | 3,573 | 5,952,073 | string 70%, LINQ 22%, Translate 6%, new collection 2% | 5,952,073 |
| 38 | ITab_Pawn_Culture.FillTab | `Source/ColonyCouncil/UI/ITab_Pawn_Culture.cs:52` | 1,666 | 3,547 | 5,908,484 | string 72%, LINQ 22%, Translate 4%, new collection 2% | 5,908,484 |
| 39 | Window_Search.DoWindowContents | `Source/ColonyCouncil/UI/Search.cs:377` | 1,666 | 3,426 | 5,706,940 | string 65%, LINQ 20%, Translate 13%, new collection 1% | 5,706,940 |
| 40 | Patch_ArrivalDress.Prefix | `Source/ColonyCouncil/Visitors/WeatherDress.cs:503` | 1,000 | 4,656 | 4,656,377 | LINQ 97%, stat 2%, new collection 2%, string 0% | 4,656,377 |

## Where the cost lands: methods by their own work (top 40)

Each method's own work (not what it calls), times how often the entry points above reach it.

| # | Method | Where | Units an hour | Work | Before |
|---|---|---|---|---|---|
| 1 | DefenseSight.LineOfSight | `Source/ColonyCouncil/Defense/DefenseSight.cs:90` | 215,681,992 |  | 215,681,992 |
| 2 | Grid.IsDoorInside | `Source/ColonyCouncil/Building/RoomArrangeMath.cs:209` | 156,512,938 |  | 156,512,938 |
| 3 | ApparelRateMath.AfterLayers | `Source/ColonyCouncil/Apparel/ApparelRateMath.cs:363` | 140,371,510 | new collection 100% | 140,371,510 |
| 4 | WeaponRateMath.CellsInRadius | `Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377` | 100,980,968 |  | 100,980,968 |
| 5 | ShelfReserves.FetchableFrom | `Source/ColonyCouncil/Building/ShelfReserves.cs:913` | 78,868,536 | lister scan 100% | 78,868,536 |
| 6 | ApparelZone.CoveredBy | `Source/ColonyCouncil/Apparel/ApparelRateMath.cs:28` | 68,321,186 |  | 68,321,186 |
| 7 | ShelfReserves.OnMapDef | `Source/ColonyCouncil/Building/ShelfReserves.cs:876` | 64,027,682 | lister scan 100% | 64,027,682 |
| 8 | LinkText.Pieces | `Source/ColonyCouncil/UI/Cards/LinkText.cs:194` | 43,274,887 |  | 43,274,887 |
| 9 | RoomArrangeMath.InPlace | `Source/ColonyCouncil/Building/RoomArrangeMath.cs:893` | 34,372,202 |  | 34,372,202 |
| 10 | WeaponRateMath.FalloffShare | `Source/ColonyCouncil/Weapons/WeaponRateMath.cs:657` | 32,750,585 |  | 32,750,585 |
| 11 | WeaponRateMath.AfterArmour | `Source/ColonyCouncil/Weapons/WeaponRateMath.cs:356` | 28,194,081 |  | 28,194,081 |
| 12 | LineTags.Match | `Source/ColonyCouncil/Lean/LineTags.cs:130` | 27,518,803 |  | 27,518,803 |
| 13 | JourneyPack.Exit | `Source/ColonyCouncil/Journeys/JourneyPack.cs:657` | 26,858,398 | reach or path 99%, LINQ 1%, new collection 0% | 26,858,398 |
| 14 | PeoplesMagicWatch.Near | `Source/ColonyCouncil/Peoples/Magic/PeoplesMagicWatch.cs:280` | 25,920,000 | reach or path 100% | 25,920,000 |
| 15 | PortraitLibraryMath.LibraryProblems | `Source/ColonyCouncil/UI/Faces/PortraitLibraryMath.cs:765` | 20,842,481 | string 78%, LINQ 22%, new collection 0% | 20,842,481 |
| 16 | Offerings.DropCell | `Source/ColonyCouncil/Gods/Worship/Offerings.cs:484` | 18,455,040 | reach or path 100% | 18,455,040 |
| 17 | Beliefs.Bad | `Source/ColonyCouncil/Wishes/Beliefs.cs:175` | 16,231,419 |  | 16,608,296 |
| 18 | ApparelRateMath.LayersOn | `Source/ColonyCouncil/Apparel/ApparelRateMath.cs:389` | 16,015,541 | new collection 100% | 16,015,541 |
| 19 | Camp.SeatAtTable | `Source/ColonyCouncil/Camps/CampDay.cs:354` | 15,801,199 | reach or path 90%, LINQ 10% | 15,801,199 |
| 20 | DefenseSight.CanHit | `Source/ColonyCouncil/Defense/DefenseSight.cs:144` | 15,752,944 | new collection 100% | 15,752,944 |
| 21 | UiKit.DrawInCircle | `Source/ColonyCouncil/UI/UiKit.cs:957` | 15,455,716 |  | 2,207,959 |
| 22 | OwnHappenings.Beside | `Source/ColonyCouncil/Gods/OnMap/OwnSeven.cs:291` | 13,825,174 | reach or path 100%, LINQ 0% | 13,825,174 |
| 23 | RoomArrangeMath.Score | `Source/ColonyCouncil/Building/RoomArrangeMath.cs:519` | 13,605,035 | LINQ 100% | 13,605,035 |
| 24 | LineTags.EraFits | `Source/ColonyCouncil/Lean/LineTags.cs:154` | 13,231,155 |  | 13,231,155 |
| 25 | Item.UseCells | `Source/ColonyCouncil/Building/RoomArrangeMath.cs:156` | 12,370,537 | new collection 100% | 12,370,537 |
| 26 | DefenseSight.CanHitTurret | `Source/ColonyCouncil/Defense/DefenseSight.cs:189` | 12,304,536 | new collection 100% | 12,304,536 |
| 27 | LinkTextMath.Plain | `Source/ColonyCouncil/UI/Cards/LinkTextMath.cs:81` | 11,473,510 | string 100% | 11,473,510 |
| 28 | DefenseSight.TurretCanHit | `Source/ColonyCouncil/Defense/DefenseSight.cs:158` | 11,286,250 | new collection 100% | 11,286,250 |
| 29 | OfferingGifts.Rebuild | `Source/ColonyCouncil/Gods/Worship/OfferingGifts.cs:114` | 11,202,691 | LINQ 54%, new collection 44%, lister scan 2%, pawn scan 0% | 11,202,691 |
| 30 | RoomArrangeMath.Valid | `Source/ColonyCouncil/Building/RoomArrangeMath.cs:423` | 10,514,600 |  | 10,514,600 |
| 31 | UiKit.RadiusIndex | `Source/ColonyCouncil/UI/UiKitSkin.cs:147` | 10,257,765 |  | 10,257,765 |
| 32 | Camp.NextToDoor | `Source/ColonyCouncil/Camps/CampLook.cs:1037` | 10,151,727 |  | 10,151,727 |
| 33 | ApparelRateMath.Specials | `Source/ColonyCouncil/Apparel/ApparelRateMath.cs:1423` | 10,092,546 | string 100%, new collection 0% | 10,092,546 |
| 34 | RoomArrangeMath.BesideReached | `Source/ColonyCouncil/Building/RoomArrangeMath.cs:460` | 9,845,723 |  | 9,845,723 |
| 35 | ShelfReserves.Look | `Source/ColonyCouncil/Building/ShelfReserves.cs:617` | 9,426,028 | LINQ 75%, new collection 25%, room query 0% | 9,426,028 |
| 36 | WeaponRateMath.StunValuePerSecond | `Source/ColonyCouncil/Weapons/WeaponRateMath.cs:706` | 9,160,404 |  | 9,160,404 |
| 37 | WeaponRead.AddExtra | `Source/ColonyCouncil/Weapons/WeaponReadMath.cs:600` | 8,961,624 | string 100% | 8,961,624 |
| 38 | WeaponRateMath.Curve | `Source/ColonyCouncil/Weapons/WeaponRateMath.cs:1324` | 7,906,529 |  | 7,906,529 |
| 39 | Visitors.IndoorsCell | `Source/ColonyCouncil/Visitors/Visitors.cs:443` | 7,853,840 | reach or path 100%, LINQ 0%, room query 0%, new collection 0% | 7,853,840 |
| 40 | UiKit.Draw9 | `Source/ColonyCouncil/UI/UiKitSkin.cs:157` | 7,740,209 |  | 7,740,209 |

## What runs inside loops, by kind (the top entry points)

For each of the top 15 entry points, the costly calls inside loops in the methods it reaches most, with the line.

- **FramedWindow.DoWindowContents**
  - Grid.IsDoorInside (`Source/ColonyCouncil/Building/RoomArrangeMath.cs:209`): 93,945 a run; nothing costly in loops
  - RoomArrangeMath.InPlace (`Source/ColonyCouncil/Building/RoomArrangeMath.cs:893`): 20,632 a run; nothing costly in loops
  - RoomArrangeMath.Score (`Source/ColonyCouncil/Building/RoomArrangeMath.cs:519`): 8,166 a run; nothing costly in loops
  - Item.UseCells (`Source/ColonyCouncil/Building/RoomArrangeMath.cs:156`): 7,425 a run; nothing costly in loops
- **Window_DefensePlanner.DoWindowContents**
  - DefenseSight.LineOfSight (`Source/ColonyCouncil/Defense/DefenseSight.cs:90`): 128,569 a run; nothing costly in loops
  - DefenseSight.CanHit (`Source/ColonyCouncil/Defense/DefenseSight.cs:144`): 9,390 a run; nothing costly in loops
  - DefenseSight.CanHitTurret (`Source/ColonyCouncil/Defense/DefenseSight.cs:189`): 7,335 a run; nothing costly in loops
  - DefenseSight.TurretCanHit (`Source/ColonyCouncil/Defense/DefenseSight.cs:158`): 6,728 a run; nothing costly in loops
- **Patch_DeepStorageContentsRating.Postfix**
  - ApparelRateMath.AfterLayers (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:363`): 1,379 a run; in loops: new collection ×1 (lines 369)
  - WeaponRateMath.CellsInRadius (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377`): 1,079 a run; nothing costly in loops
  - ApparelZone.CoveredBy (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:28`): 671 a run; nothing costly in loops
  - WeaponRateMath.FalloffShare (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:657`): 350 a run; nothing costly in loops
- **RimfolkTabWindow.DoWindowContents**
  - LinkText.Pieces (`Source/ColonyCouncil/UI/Cards/LinkText.cs:194`): 19,704 a run; nothing costly in loops
  - PortraitLibraryMath.LibraryProblems (`Source/ColonyCouncil/UI/Faces/PortraitLibraryMath.cs:765`): 8,357 a run; in loops: LINQ ×8 (lines 769, 770, 772); string ×8 (lines 771, 772, 773)
  - UiKit.DrawInCircle (`Source/ColonyCouncil/UI/UiKit.cs:957`): 6,203 a run; nothing costly in loops
  - LinkTextMath.Plain (`Source/ColonyCouncil/UI/Cards/LinkTextMath.cs:81`): 5,709 a run; nothing costly in loops
- **Patch_ShelfReserveFetch.Postfix**
  - ShelfReserves.FetchableFrom (`Source/ColonyCouncil/Building/ShelfReserves.cs:913`): 2,684 a run; nothing costly in loops
  - ShelfReserves.OnMapDef (`Source/ColonyCouncil/Building/ShelfReserves.cs:876`): 2,179 a run; nothing costly in loops
  - ShelfReserves.Look (`Source/ColonyCouncil/Building/ShelfReserves.cs:617`): 321 a run; in loops: LINQ ×10 (lines 690, 722, 725, 734, 737, 786); new collection ×4 (lines 664, 672, 675, 697)
  - State.Barred (`Source/ColonyCouncil/Building/ShelfReserves.cs:556`): 117 a run; nothing costly in loops
- **Patch_ApparelGearRow.Postfix**
  - ApparelRateMath.AfterLayers (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:363`): 1,379 a run; in loops: new collection ×1 (lines 369)
  - ApparelZone.CoveredBy (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:28`): 671 a run; nothing costly in loops
  - WeaponRateMath.CellsInRadius (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377`): 488 a run; nothing costly in loops
  - WeaponRateMath.AfterArmour (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:356`): 170 a run; nothing costly in loops
- **Patch_ApparelNiceInventoryRow.Postfix**
  - ApparelRateMath.AfterLayers (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:363`): 1,379 a run; in loops: new collection ×1 (lines 369)
  - ApparelZone.CoveredBy (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:28`): 671 a run; nothing costly in loops
  - WeaponRateMath.CellsInRadius (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377`): 488 a run; nothing costly in loops
  - WeaponRateMath.AfterArmour (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:356`): 170 a run; nothing costly in loops
- **Patch_ApparelNiceInventoryCell.Postfix**
  - ApparelRateMath.AfterLayers (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:363`): 1,379 a run; in loops: new collection ×1 (lines 369)
  - ApparelZone.CoveredBy (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:28`): 671 a run; nothing costly in loops
  - WeaponRateMath.CellsInRadius (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377`): 488 a run; nothing costly in loops
  - WeaponRateMath.AfterArmour (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:356`): 170 a run; nothing costly in loops
- **Patch_ApparelNiceInventorySlot.Postfix**
  - ApparelRateMath.AfterLayers (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:363`): 1,379 a run; in loops: new collection ×1 (lines 369)
  - ApparelZone.CoveredBy (`Source/ColonyCouncil/Apparel/ApparelRateMath.cs:28`): 671 a run; nothing costly in loops
  - WeaponRateMath.CellsInRadius (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377`): 488 a run; nothing costly in loops
  - WeaponRateMath.AfterArmour (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:356`): 170 a run; nothing costly in loops
- **RegionBook.GameComponentTick → RegionBook.Hourly**
  - Offerings.DropCell (`Source/ColonyCouncil/Gods/Worship/Offerings.cs:484`): 18,455,040 a run; in loops: reach or path ×2 (lines 492)
  - OfferingGifts.Rebuild (`Source/ColonyCouncil/Gods/Worship/OfferingGifts.cs:114`): 11,154,319 a run; in loops: LINQ ×1 (lines 133); lister scan ×1 (lines 147); new collection ×1 (lines 125)
  - GodLore.PageOf (`Source/ColonyCouncil/Gods/GodLore.cs:296`): 1,581,928 a run; nothing costly in loops
  - LineTags.EraFits (`Source/ColonyCouncil/Lean/LineTags.cs:154`): 1,581,631 a run; nothing costly in loops
- **CampTracker.GameComponentTick → CampRaids.Watch**
  - Camp.NextToDoor (`Source/ColonyCouncil/Camps/CampLook.cs:1037`): 84,259 a run; nothing costly in loops
  - Camp.PlantGift (`Source/ColonyCouncil/Camps/CampLook.cs:1008`): 56,383 a run; nothing costly in loops
  - Camp.BuildingCellNear (`Source/ColonyCouncil/Camps/CampLook.cs:984`): 37,295 a run; in loops: LINQ ×1 (lines 988)
  - Camp.Aftermath (`Source/ColonyCouncil/Camps/CampRaid.cs:202`): 21,043 a run; in loops: LINQ ×7 (lines 208, 209, 225, 228, 229); reach or path ×4 (lines 208, 228)
- **GodPresenceComponent.GameComponentUpdate**
  - LineTags.Match (`Source/ColonyCouncil/Lean/LineTags.cs:130`): 15,626 a run; nothing costly in loops
  - HediffComp_GodAvatar.Wear (`Source/ColonyCouncil/Gods/Presence/GodAvatar.cs:414`): 6,062 a run; in loops: LINQ ×5 (lines 421, 422, 436)
  - LineTags.EraFits (`Source/ColonyCouncil/Lean/LineTags.cs:154`): 5,724 a run; nothing costly in loops
  - GodFx.Throw (`Source/ColonyCouncil/Gods/Presence/GodFx.cs:59`): 3,128 a run; nothing costly in loops
- **JourneyBook.GameComponentTick → JourneyRun.Rare**
  - JourneyPack.Exit (`Source/ColonyCouncil/Journeys/JourneyPack.cs:657`): 223,820 a run; in loops: LINQ ×9 (lines 677, 678, 683, 684, 690); reach or path ×3 (lines 689, 690); new collection ×1 (lines 680)
  - JourneyPack.Gate (`Source/ColonyCouncil/Journeys/JourneyPack.cs:702`): 24,479 a run; in loops: room query ×2 (lines 712); reach or path ×2 (lines 706, 713)
  - LineTags.Match (`Source/ColonyCouncil/Lean/LineTags.cs:130`): 4,232 a run; nothing costly in loops
  - JourneyPack.Home (`Source/ColonyCouncil/Journeys/JourneyPack.cs:644`): 4,142 a run; nothing costly in loops
- **Patch_WeaponGearRow.Postfix**
  - WeaponRateMath.CellsInRadius (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:377`): 590 a run; nothing costly in loops
  - WeaponRateMath.FalloffShare (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:657`): 192 a run; nothing costly in loops
  - WeaponRateMath.AfterArmour (`Source/ColonyCouncil/Weapons/WeaponRateMath.cs:356`): 125 a run; nothing costly in loops
  - WeaponRead.AddExtra (`Source/ColonyCouncil/Weapons/WeaponReadMath.cs:600`): 103 a run; in loops: string ×3 (lines 634)
- **ITab_Pawn_Mood.FillTab**
  - RoleClothesMath.Open (`Source/ColonyCouncil/Faith/RoleClothesMath.cs:160`): 4,397 a run; nothing costly in loops
  - RoleClothesMath.Blocked (`Source/ColonyCouncil/Faith/RoleClothesMath.cs:157`): 4,378 a run; nothing costly in loops
  - RoleClothesMath.Left (`Source/ColonyCouncil/Faith/RoleClothesMath.cs:163`): 4,032 a run; nothing costly in loops
  - RoleClothesMath.Of (`Source/ColonyCouncil/Faith/RoleClothesMath.cs:167`): 1,037 a run; nothing costly in loops

