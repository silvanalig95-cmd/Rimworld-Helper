# Interface review: Planning

The player, 3 December 2026: "please review all the current uis you have created for improvements like these. however, you
don't only have to change for the sake of changing something, it should be an improvement and where things are already
looking good and up to the standard, you can keep as is", and "ideally always use existing game images when possible".

This group covers the planning window (Plan, Priorities, Base, Making, Build, Rooms) and the building windows (the room
planner, the floor picker, the ground plan, the rearrange window, the shelf reserve and its picker, naming a room). The
preview is `docs/ui-review-planning-preview.png` (`python3 Tools/ui_review_planning_preview.py`). The checks are in
`Tools/Tests/UiReviewPlanningTests.cs`.

## Verdicts

| Page or window | Verdict | What and why |
|---|---|---|
| Plan: next steps (`UI/NextStepsPanel.cs`) | improve | The step's thing was drawn 30 px from the end of its title and lay over the words. Each step now shows its thing, or the first thing its research unlocks, as a 32 px plate beside the text, with room kept for it. |
| Plan: building ahead (`UI/BuildAheadPanel.cs`) | improve | The rooms the colony needs were a table of bare numbers. Each kind now has the game's icon (bed, cooler, chair, hospital bed, bench, shelf), one bar of built and planned against the need, and its state as a pill. Rooms being built were one long line. They now show the room's icon, the stages as steps with the current one lit, what is left, and the materials the stage still needs as chips (have / need). |
| Plan: making ahead (`UI/AheadPanel.cs`) | improve | The stock rows were text only. Each now has the good's icon (a material by itself, food and the rest by what the colony holds most of), a bar of what there is against what to keep, and its state as a pill. The steps done lately show a coloured pill for each outcome (worked, failed, undone, waiting) instead of a word in the text. |
| Plan: manager and shopping (`UI/AheadMorePanel.cs`) | improve | The Colony Manager's jobs now show the game's designator icons (hunt, cut plants, mine, harvest, tame) and their state as a pill. The shopping rows show each good by its icon, the worth with the silver icon, and the trader as a pill. |
| Priorities (`UI/PrioritiesPanel.cs`) | keep | It already uses the page header, level colours and a level pill with the warning icon on each card. Nothing in it names a thing that has an icon of its own. |
| Base (`UI/BasePanel.cs`, `UI/BaseMiniMap.cs`) | keep | Level pills on each finding and a drawn mini map of the base with a legend and click-to-go. Up to the standard already. |
| Making (`UI/MakingPanel.cs`) | improve | Bench headings had no picture, the parts were one "from ..." line, idle benches were a sentence, and stock links were numbers. Now: the bench's own icon in its material, the parts as chips with have / need (short in red), idle benches as chips by their icons (up to eight, then "more"), a stock bar on each link, and each automation's on/off state as a pill. |
| Build (`UI/BuildPanel.cs`) | improve | A room's contents were one comma line. They are now chips with each piece's own icon and count (×n), in its material, with the description as the tooltip. The line stays as the fallback. |
| Rooms (`UI/RoomsPanel.cs`) | keep | It is laid out like the architect menu, with each room's own icon, the suggested rooms in gold and the unavailable ones faint. |
| Room planner (`Building/Window_RoomPlanner.cs`) | improve | The costs were a text line, and walls, door, floor and furniture were text buttons. Costs are now chips: the thing's icon, the need, and have / need, with an orange edge when cover is thin and red when short. Each pick row shows the thing's icon in the chosen material, and the caption column is kept on every row so the captions line up. The upgrade view shows impressiveness, beauty, space and cleanliness as meters coloured by the game's own stages. The colours are UiKit tokens. The window keeps the game's own buttons, as a game-owned window. |
| Floor picker (`Building/Window_FloorPicker.cs`) | improve | Bug: in the own look `UiKit.Button` overwrote `GUI.color`, so the chosen, short and locked states could not be seen. Floor families and materials are now chips with each floor's `uiIcon`: lit when chosen, a red foot when short, dim when locked. The quick buttons are chips too, and a single family shows as a flag pill. |
| Ground plan (`Building/GroundPlan.cs`) | improve | Each spot's reasons were one text line. They are now up to four Good or Sour pills. The spot's plate has the spot's colour as its edge and a count badge. The text line is kept as the fallback. |
| Rearrange (`Building/Designator_RearrangeRoom.cs`, the window) | improve | The walk lines were sentences that hid the before and after. They are now a now / after table (narrowest, squeezes, in the way, slowed, dead ends, lost, open, steps, unlit) with zebra rows and the better side coloured. Unpowered pieces show as chips with an orange foot. The warning when doors are joined is kept. |
| Shelf reserve (`Building/ShelfReserveWindow.cs`) | improve | "Slots used" was a number only. It now has a row of slot cells (reserved, free). Each kind shows its own icon, with the category icon as fallback, and a status dot with a tooltip. |
| Shelf reserve picker (`Building/ShelfReservePick.cs`) | keep | It is a searchable list with each item's and category's own icon, zebra rows, and "not on the map" in dim. Already up to the standard. |
| Naming a room (`Dialog_NameRoom` in `Building/CustomRooms.cs`) | keep | It is one text field and two buttons in Rimfolk's framed window. There is nothing to show with an icon or a form. |

## What changed

- `Source/ColonyCouncil/UI/UiKitPlanning.cs` (new, `PlanningUi`): the shared drawing for this group.
  - Icons: a def's own icon with a fallback (`DefIcon`, `Plate`), the icons of room kinds, stock and manager jobs (the game's designators).
  - Chips: a chip with icon, main number and have / need (lit, short, dim, coloured foot), clickable chips, and rows of chips.
  - Bars and meters: the built-and-planned stock bar, the cover colour, and a room-stat meter coloured by the stat's own stages.
  - Comparison and slots: the now / after rows, and the shelf slot cells.
- `Source/ColonyCouncil/UI/PlanningLooksMath.cs` (new, pure, linked into the tests): the chip row layout, the stock bar shares, which side is better, slot cells, cover, fill, and the stage fill and tone.
- `UI/NextStepsPanel.cs`: a picture plate beside the text (thing, or research's first unlocked thing), the old overlapping icon removed, and the pictures cached.
- `UI/BuildAheadPanel.cs`: room-kind icons, a stock bar column, state pills, project steps, the left line, and material chips (cached 1 s).
- `UI/AheadPanel.cs`: row icons, a fill bar, status pills, and pills for the steps done lately. The status column is widened so its pill fits.
- `UI/AheadMorePanel.cs`: the manager job icons and state pills; the shop rows with the good's icon, the silver icon beside the worth, and the trader pill.
- `UI/MakingPanel.cs`: the bench icon in its material, part chips (cached per result), idle bench chips, a stock bar on links, and automation pills.
- `UI/BuildPanel.cs`: the room's pieces as chips grouped by def.
- `Building/Window_RoomPlanner.cs`: cost chips (cached 0.5 s per plan), icons on the pick rows, room-stat meters, and colours from tokens.
- `Building/Window_FloorPicker.cs`: family, material and quick chips, the flag pill, and colours from tokens. This fixes the states that were invisible in the own look.
- `Building/GroundPlan.cs`: reason pills (cached), the edged plate with a count badge, and the title in `UiKit.Ink`.
- `Building/Designator_RearrangeRoom.cs`: the now / after walk table (cached), unpowered chips, and `Color.white` replaced with `UiKit.Ink`.
- `Building/ShelfReserveWindow.cs`: slot cells, kind icons with the category fallback, and the status dot.
- `Languages/English/Keyed/Rimfolk_UiReview_Planning.xml` (new): the words used above (`CC_UiPlan_*`).
- `Tools/Tests/UiReviewPlanningTests.cs` (new, registered in `Program.cs`, the math linked in `Tests.csproj`).
- `Tools/ui_review_planning_preview.py` (new) writes the preview. `Tools/preview_icons.py` has the game's pictures for the buildings, furniture, floors and designators it shows.

## Left as it was

- `MaterialPicker.CoverageColor` in `Building/Materials.cs` still builds its own colours. The defense planner also uses it, and that planner is outside this group. The room planner now uses `PlanningUi.CoverColor` instead.
- `CC_Making_IdleLine`, `CC_Floor_MaterialChip` and `CC_Rearr_Unpowered` are no longer drawn. They are left in their shared language files so the groups' changes don't conflict; a later cleanup can remove them.
