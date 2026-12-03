# Review of Rimfolk's hooks into the game and its clock (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", with the standing request for reviews: "testing whether everything works properly as intended".
Rimfolk's Harmony hooks had been looked at in parts (the integrations' hooks in `docs/review-integrations.md`, the hooks on
hot game methods in the performance review of 0.360.0, `docs/perf-audit.md`) but never as a whole. This review read every
hook class in `Source/ColonyCouncil/`, the way they are applied and listed (`Patches/RimfolkPatches.cs`, the self-check in
`UI/SelfCheck.cs`), the error logging (`CouncilLog` in `ColonyCouncilMod.cs`) and the clock (`Lean/Sched.cs`,
`Lean/PassClock.cs`, `Lean/PassClockMath.cs`, `Tools/Tests/LeanTests.cs`).

The fixes are kept by `Tools/Tests/ReviewHooksSchedulerTests.cs` (and the clock's by `LeanTests`).

## How it was checked

- **Every hook class** was read from the source (attributes on several lines included): 514 classes in 210 files, the same
  514 that `Tools/ApiDiff` reads from the built DLL. For each: its target, its kind (prefix, postfix, transpiler,
  finalizer), whether it reads the deeper game hooks setting (`RimfolkPatches.On`) in its own body or through the helper it
  calls, whether it catches its own failures, and whether it has a `Prepare` and a reason to stand down.
- **Targets on 1.6 and 1.7**: `Tools/ApiDiff` (1.6.4871 to 1.7.4977-alpha.2) checks the 464 hooks that name their target in
  their attribute the way Harmony finds it: every one is there on both. The 50 that find their target at run time
  (`TargetMethod`) each look for it by name and are applied only when it is found: 47 of them have a `Prepare` and a reason
  to stand down; the other three look on the game's own types (`TileFinder`, the main buttons, the portraits cache's
  inner class) and are listed as failed if it isn't there. ApiDiff can't read the code inside a game method, which is
  what a transpiler depends on: those were read one by one (below).
- **What the player sees after loading**: the self-check's list of hooks applied, standing down and failed, against what
  `RimfolkPatches.ApplyAll` records, and what a transpiler that finds nothing leaves behind.
- **The clock**: every tick of the hour and of the 250-tick cycle in `Sched`, read by reflection, against the passes on the
  clock (`PassTable`), and every game and map component's tick in the mod for a tick of its own outside `Sched`.
- **The logs**: every `CouncilLog.ErrorOnce` and `WarnOnce` (3,853 calls) and the game's own once-logs, for a key built
  from something that changes; every empty `catch`.

## What was found and changed

1. **A transpiler that found nothing was listed as applied.** `ApplyAll` counted a class as applied when Harmony patched
   it, but a transpiler that doesn't find the game's code it changes hands the method back as it was: the hook does
   nothing, and the self-check said "applied". Now each transpiler reports every run to `RimfolkPatches.Transpiled` (found
   or not, and what that leaves in plain words); one that found nothing is said once in the log, counted as not applied,
   and listed in the self-check with its reason, or as "working another way" when the work goes on by a fallback. Harmony
   runs a transpiler again whenever another mod patches the same method later, so the record is kept up to date by each run
   and the self-check reads it as it is now, not only as it was at loading.
2. **A transpiler could fail another mod's patch.** None of the six caught its own failure, and two moved the game's labels
   off its own instructions before they knew they would succeed. A failure in a transpiler's later run (another mod
   patching the same method) fails that other mod's patch. Each now catches its own failure, says it once and hands the
   instructions back as they were; the labels are copied, not moved; the trade screen's sort menu, the one written as a
   generator, works on a list so it knows whether it found its call.
3. **Two hooks on A RimWorld of Magic were listed as failed without the mod.** `Patch_PeoplesMagicKeptOut` and
   `Patch_PeoplesMagicKeptOutCheck` had a `Prepare` but no reason, so without the mod the self-check said "didn't apply:
   the game's method isn't the one it expects". They now stand down saying "A RimWorld of Magic isn't loaded".
4. **A guest's tending ignored the settings.** With Hospitality, a guest below a good doctor's Medicine was kept to minor
   conditions even with "guests help out" switched off or the deeper game hooks off. `GuestHelp.MinorDoctor` now asks
   whether guests help out at all (`GuestHelp.Any`, which holds both settings and the deeper game hooks).
5. **Two hooks ran with the deeper game hooks off**: the mood bubbles' words (`Patch_MoodBubbleText`) and the world events
   above the letters (`Patch_WorldEventsCorner`, which also moves the game's letters up). Both now stand down with the
   setting, as the self-check says they all do.
6. **Hooks without a catch where a fault would repeat**: the hand-over's button on a settlement and the food policy's
   button on a caravan (both asked each frame while selected), the two Smart Medicine prefixes (each search for medicine
   and each tending), and a god's presence's hand on the plants (each plant's growth while one lasts). Each now catches,
   says it once and leaves the game's own result.
7. **A silent catch inside a hook**: the hunts' turning chance (`Patch_HuntTurnChance`) caught every failure of Rimfolk's
   own reading with no word. Now said once, the game's own chance standing. Outside the hooks, a wish's room read for the
   ambition it helps (`AmbitionTracker.Notify_WishGranted`) likewise. The four other empty catches inside hooks are
   deliberate and say in a comment what stands instead (a mod's type that can't be read, a roof on a map that can't be
   read, a pawn with no drafter, a word not found); the test keeps every empty catch in a hook commented.
8. **Log keys with a colonist's name.** Nine once-logs put the colonist's name in the key (the colonist bar's badges, the
   work and health panels drawn every frame, harm's four hourly parts and work hurts, autonomy), so the same fault was
   logged again for every colonist and again after a rename. A new overload, `CouncilLog.ErrorOnce(context, e, about)`,
   keeps the name in the first message and out of the key; the nine use it. (The heart, ailments and health stories
   already kept a fixed key.) No other key holds a name, a tick or a place; the test keeps it so.
9. **The links with other mods kept a tick of the hour of their own.** `ModLinksTracker` ran once an hour at tick 917, a
   number written in its own file: not in `Sched`, not on the clock, 65 ticks after the council's second day half, and on
   tick 167 of the 250-tick cycle, the news' pass. It now runs on the health stories' tick of the hour (`Sched.Health`,
   677), the colony's recovery beside the comfort of warm water and healing magic, with a pass of its own on the clock
   (`Pass.ModLinks`). No new offset in `Sched`.
10. **The clock's test missed a slot.** `LeanTests` checked the 250-tick slots from lists kept by hand; the god's presence's
    (`Sched.RareGodPresence`, 91) was in none of them. It now reads every slot from `Sched` by reflection: each inside the
    cycle, on a tick of its own but for the one share `Sched` documents (the welcome letter and the answers playing out at
    113, both a check that does nothing most of the time), off every hourly pass's tick of the cycle but where an hourly
    pass rides inside its own system's slot, and every other constant listed with the hour's passes. Every slot passes.
11. **The camps' every-tick look.** `CampTracker.GameComponentTick` looked over every home's camps (an enumerator each
    time) on every tick before its tick of the cycle; the tick comes first now.
12. **Two hooks on the colonist's next job in an order left to their names.** Riding out (`Patch_RideOutNextJob`) and a
    piece made for someone (`Patch_MadeForWearNextJob`) both change the next job last of all, and ran in the order Harmony
    happened to apply them (by class name). Should riding out come first, the piece's wear job would replace a ride that
    had already sent for a beast. The piece made for someone now runs just before (`Priority.VeryLow`), so a colonist
    rides out for the job they end up with.
13. **A raid could be held twice and come twice.** Seven prefixes on the storyteller's fire (`Storyteller.TryFire`) can
    hold an incident back: each puts it in the game's own queue for later and tells its warning now. Four stood aside when
    an earlier one had held it (they read Harmony's `__runOriginal`); three didn't: the dealings' warning of a raid
    (`Patch_DealingWarns`), the Conclave's glass (`Patch_GlassHold`) and the relay mast and the landing party's watch
    (`Patch_LineMastWarns`). With a pen friend's or a watchtower's word and a landing party camped at the same home, both
    held the same raid: it went into the queue twice, two warnings were told, and the raid came twice. All seven now stand
    aside when another has held it; the test keeps every prefix that holds back a method shared with another of Rimfolk's
    so.

## The transpilers

| Hook | Game method | What it looks for | Not found |
|---|---|---|---|
| `Patch_LandingMenu` | `MainMenuDrawer.DoMainMenuControls` | the call to `OptionListingUtility.DrawOptionListing(Rect, List<ListableOption>)`, sent through `LandingMenu.Draw` | "Choose another landing site" only on the colony's card; not applied |
| `Patch_TradeSortMenu` | `TransferableUIUtility.OpenSorterChangeFloatMenu` | the read of `DefDatabase<TransferableSorterDef>.AllDefsListForReading`, sent through `Menu` | Rimfolk's sorts also in the caravan and pod windows, sorting by value; not applied |
| `Patch_CleanSweepWork` | `JobGiver_Work.TryIssueJobPackage` | the read of `Pawn_WorkSettings.WorkGiversInOrderNormal`, sent through `CleanSweepWork.WorkGivers` with the colonist | a clean sweep doesn't put cleaning first; not applied |
| `Patch_NeedsTabMoodHints` | `NeedsCardUtility.DrawThoughtGroup` | the call to `TooltipHandler.TipRegion` (either form), sent through its own with the mood and the colonist | the lines in a box of their own under the mouse (its postfix); working another way |
| `Patch_TemperatureReadout` | `GlobalControls.GlobalControlsOnGUI` | `Widgets.Label(Rect, string)` within three instructions after `TemperatureString` | the words coloured by `Patch_TemperatureReadoutText`, no thermometer; working another way |
| `Patch_BedRestHealedNotice` | `Pawn_HealthTracker.HealthTickInterval` | the calls to `HealthAIUtility.ShouldSeekMedicalRest(Pawn)`, sent through `BedRest.GameRest` | bed rest only when it makes sense stays off (`BedRest.NoticeKept`); not applied |

## Gates

The deeper game hooks setting switches every hook's effect off at once, without a restart. Of the 514 classes, 454 read it:
309 in their own body, 145 through the helper they call (a feature's `On`, which holds its own setting and the deeper game
hooks). The other 60 change nothing the game decides when the setting is off:

- **Rimfolk's own state** (36): they act only on what a hook behind the setting made, or on Rimfolk's own things: the
  landing a player chose through Rimfolk, a cover drag begun by its gated start, a build level the player set, a piece made
  for someone and held, a god's body and a god's own doings, the build menu's counts and the social card's width set by
  their gated hooks, Rimfolk's own portrait being drawn, the game's own rest answer where the rule replaced it.
- **Notes only** (19): they write down what happened (a plant harvested, a letter received, a raid seen, a trait's deed) for
  the features that read it later, and change nothing.
- **A guard, always on** (5): a job of no kind refused (`Patch_JobGuard`), a book's missing title made (`Patch_BookTitle`),
  and A RimWorld of Magic's own broken patches done right (`Patch_MagicPatchRescue`, `Patch_MagicHealingRain`,
  `Patch_MagicWandererTravel`).

## One game method, several hooks

Where several of Rimfolk's hooks change the same method's result, each was read for whether two change it for the same
reason. One did: the storyteller's fire (8 hooks; fix 13). The rest don't: `Pawn.Kill` (14 hooks) and the other
notes-only methods change nothing; the trade terms on a trader (`Pawn.TradePriceImprovementOffsetForPlayer`, 4) and on a
town (3) add a term each for a different reason (dealings, a god's hard bargain, a citizen's papers, good ink); the caravan
and raid sources (4 and 2) only ever say no; a plant's growth (2: the wild's season and a god's presence) and a solar panel's output (2: a god's long
noon, which lifts it to its daytime output, and a presence's long noon, which adds a quarter) multiply for different
things; the visitors' duty (2) composes on purpose (the market's job replaces wandering at the normal priority, then the
idle hours only replace what is still wandering); the next job (3) was put in a fixed order (fix 12); Smart Medicine's
and Rimfolk's own medicine search (2) never both apply (their `Prepare`s exclude each other).

## The clock

Every periodic pass runs on a tick of `Sched` and is timed on the clock, but for rhythms that aren't passes and are listed
in DESIGN.md's "Other rhythms": the visual touches' pulse (every 30 ticks, at most every 0.4 s of real time), the lines of
a talk under way (every 15 ticks, while one is), wishes after building (every 30 ticks, only after something was built),
the council meeting's upkeep (every 60, only while one is called), the lasting setbacks worked out once after a load, the
gods' books (each waits for its next due tick), and a few queues drained only while something waits. None of them does an
hour's work every tick. DESIGN.md's table of the 250-tick passes lacked the later slots (13, 19, 31, 73, 79, 85, 91, 109,
206); they are added from `Sched`'s own comments, and the links with other mods' row moved to tick 677.

## What wasn't tried in the game

The transpilers' fallbacks were not seen failing in a real game (the code they look for is there on 1.6 and 1.7 as far as
the reference assemblies show; method bodies can't be read from them), nor a transpiler run again by another mod's later
patch. The self-check's new lines, the links' pass on the clock window, the guest's tending with "guests help out" off,
and the mood bubbles and the world events' corner with the deeper game hooks off were not looked at in a game.

## The hooks

Target: the game's method as the attribute names it, or "found at run time" (with the type and method it looks for by
name). Kind: the hook's methods. Gate: what switches it off (the deeper game hooks in its own body, or through the helper
named; for the 60 without, why it needs none). Status: "1.6 and 1.7" when ApiDiff found the target on both; "found at run
time" when it is looked for by name; a `Prepare`'s reason to stand down; a transpiler's soft fallback.

| File | Hook | Target | Kind | Gate | Status |
|---|---|---|---|---|---|
| Ailments/IllnessBudget.cs | `Patch_IllnessBudget` | `Storyteller.TryFire` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Ailments/LifeRisks.cs | `Patch_DirtyWound` | `HediffComp_Infecter.CheckMakeInfection` | postfix | deep hooks (`LifeRisks.DirtyWoundsOn`) | 1.6 and 1.7 |
| Ailments/Patch_AilmentDiet.cs | `Patch_AilmentDiet` | `Thing.Ingested` | postfix | deep hooks | 1.6 and 1.7 |
| Animals/AnimalNatureJobs.cs | `Patch_AnimalNatureInspect` | `Pawn.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Animals/BodyWhenItDiesPatches.cs | `Patch_BodyWhenItDiesKill` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Animals/BodyWhenItDiesPatches.cs | `Patch_BodyWhenItDiesGizmo` | `Pawn.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Animals/PetHuntsPatches.cs | `Patch_PetHuntsHungry` | `JobGiver_GetFood.TryGiveJob` | postfix | deep hooks | 1.6 and 1.7 |
| Animals/PetHuntsPatches.cs | `Patch_PetHuntsKill` | `Pawn.Kill` | postfix | deep hooks | 1.6 and 1.7 |
| Animals/PetHuntsPatches.cs | `Patch_PetHuntsGizmo` | `Pawn.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Apparel/ApparelGearTab.cs | `Patch_ApparelGearRow` | `ITab_Pawn_Gear.DrawThingRow` | prefix, postfix | deep hooks (`ApparelGearTab.On`) | 1.6 and 1.7 |
| Apparel/ApparelGearTab.cs | `Patch_ApparelNiceInventoryRow` | found at run time | prefix, postfix | deep hooks (`ApparelGearTab.On`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Apparel/ApparelGearTab.cs | `Patch_ApparelNiceInventoryCell` | found at run time | prefix, postfix | deep hooks (`ApparelGearTab.On`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Apparel/ApparelGearTab.cs | `Patch_ApparelNiceInventorySlot` | found at run time | prefix, postfix | deep hooks (`ApparelGearTab.On`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Apparel/ApparelInfoCard.cs | `Patch_ApparelInfoCardStats` | `ThingDef.SpecialDisplayStats` | postfix | deep hooks (`ApparelInfoCard.On`) | 1.6 and 1.7 |
| Apparel/ApparelInfoCard.cs | `Patch_ApparelInfoCardButton` | `Dialog_InfoCard.DoWindowContents` | postfix | deep hooks (`ApparelInfoCard.On`) | 1.6 and 1.7 |
| Apparel/ApparelNiceTab.cs | `Patch_ApparelNiceSuggestedPlace` | found at run time on `Pawn` | postfix | deep hooks (`ApparelNiceTab.Place`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Apparel/ApparelNiceTab.cs | `Patch_ApparelNiceSuggestedDraw` | found at run time | postfix | deep hooks (`ApparelNiceTab.Draw`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Apparel/ApparelPickUi.cs | `Patch_ApparelPickGearTab` | `ITab_Pawn_Gear.TryDrawComfyTemperatureRange` | postfix | deep hooks (`ApparelPickGearTab.On`) | 1.6 and 1.7 |
| Arcs/ArcHooks.cs | `Patch_ArcMade` | `QualityUtility.SendCraftNotification` | postfix | deep hooks | 1.6 and 1.7 |
| Aspirations/GoalRewards.cs | `Patch_GoalMarkDecay` | `SkillRecord.Interval` | prefix | deep hooks | 1.6 and 1.7 |
| Aspirations/GoalRewards.cs | `Patch_GoalMarkLearn` | `SkillRecord.LearnRateFactor` | postfix | deep hooks | 1.6 and 1.7 |
| Building/BreweryKitchen.cs | `Patch_BreweryKitchenSpeed` | `StatPart_WorkTableRoomRole.Applies` | postfix | deep hooks (`BreweryKitchen.On`) | 1.6 and 1.7 |
| Building/BreweryKitchen.cs | `Patch_BreweryKitchenPlacing` | `StatPart_WorkTableRoomRole.WouldApplyToBuildingIfPlaced` | postfix | deep hooks (`BreweryKitchen.On`) | 1.6 and 1.7 |
| Building/BreweryKitchen.cs | `Patch_BreweryKitchenRoom` | `RoomRoleWorker_Workshop.GetScore` | postfix | deep hooks (`BreweryKitchen.On`) | 1.6 and 1.7 |
| Building/BreweryKitchen.cs | `Patch_BreweryKitchenRoomPlacing` | `RoomRoleWorker_Workshop.GetScoreDeltaIfBuildingPlaced` | postfix | deep hooks (`BreweryKitchen.On`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_BlueprintsHas` | `WorkGiver_ConstructDeliverResourcesToBlueprints.HasJobOnThing` | postfix | deep hooks (`BuildPriorities.Waits`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_BlueprintsJob` | `WorkGiver_ConstructDeliverResourcesToBlueprints.JobOnThing` | postfix | deep hooks (`BuildPriorities.Waits`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_FramesHas` | `WorkGiver_ConstructDeliverResourcesToFrames.HasJobOnThing` | postfix | deep hooks (`BuildPriorities.Waits`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_FramesJob` | `WorkGiver_ConstructDeliverResourcesToFrames.JobOnThing` | postfix | deep hooks (`BuildPriorities.Waits`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_FinishJob` | `WorkGiver_ConstructFinishFrames.JobOnThing` | postfix | deep hooks (`BuildPriorities.Waits`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_Carry` | `Blueprint.TryReplaceWithSolidThing` | prefix, postfix | Rimfolk's own state | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_BlueprintGizmo` | `Blueprint_Build.GetGizmos` | postfix | deep hooks (`Command_BuildPriority.For`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_FrameGizmo` | `Frame.GetGizmos` | postfix | deep hooks (`Command_BuildPriority.For`) | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_BlueprintInspect` | `Blueprint_Build.GetInspectString` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Building/BuildPriority.cs | `Patch_BuildPriority_FrameInspect` | `Frame.GetInspectString` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Building/BuildersTrees.cs | `Patch_BuildersLeaveTrees` | `GenConstruct.HandleBlockingThingJob` | postfix | deep hooks (`BuildersTrees.On`) | 1.6 and 1.7 |
| Building/GroupMovePatches.cs | `Patch_GroupMoveUninstallBlocker` | `GenConstruct.HandleBlockingThingJob` | postfix | always on (only keeps a thing whole) | 1.6 and 1.7 |
| Building/GroupMovePatches.cs | `Patch_GroupMoveUninstallForBlueprint` | `WorkGiver_DeconstructForBlueprint.JobOnThing` | postfix | always on (only keeps a thing whole) | 1.6 and 1.7 |
| Building/GroupMovePatches.cs | `Patch_GroupMoveGizmo` | `Building.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Building/GroupMovePatches.cs | `Patch_GroupMoveWheel` | `CameraDriver.CameraDriverOnGUI` | prefix | Rimfolk's own state (a group held) | 1.6 and 1.7 |
| Building/GroupMovePatches.cs | `Patch_GroupMoveKeepZoom` | `CameraDriver.Update` | prefix, postfix | Rimfolk's own state (a group held) | 1.6 and 1.7 |
| Building/ChewSpots.cs | `Patch_ChewOutOfStores` | `Toils_Ingest.TryFindChairOrSpot` | postfix | deep hooks (`ChewSpots.On`) | 1.6 and 1.7 |
| Building/ColonyUse.cs | `Patch_UseEaten` | `Thing.Ingested` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Building/ColonyUse.cs | `Patch_UseTended` | `TendUtility.DoTend` | prefix | deep hooks | 1.6 and 1.7 |
| Building/ColonyUse.cs | `Patch_UseBillDone` | `Bill_Production.Notify_IterationCompleted` | postfix | deep hooks | 1.6 and 1.7 |
| Building/ColonyUse.cs | `Patch_UseFuel` | `CompRefuelable.Refuel` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Building/ColonyUse.cs | `Patch_UseWornOut` | `Pawn_ApparelTracker.TakeWearoutDamageForDay` | postfix | deep hooks | 1.6 and 1.7 |
| Building/ShelfMakeRoom.cs | `Patch_ShelfMakeRoomAuto` | `HaulAIUtility.HaulToStorageJob` | postfix | deep hooks (`ShelfMakeRoom.SetDownJob`) | 1.6 and 1.7 |
| Building/ShelfMakeRoom.cs | `Patch_ShelfMakeRoomMenu` | `FloatMenuMakerMap.GetOptions` | postfix | deep hooks (`ShelfReserves.On`) | 1.6 and 1.7 |
| Building/ShelfReserves.cs | `Patch_ShelfReserveCell` | `StoreUtility.NoStorageBlockersIn` | postfix | deep hooks (`ShelfReserves.MayStore`) | 1.6 and 1.7 |
| Building/ShelfReserves.cs | `Patch_ShelfReserveHaulCount` | `HaulAIUtility.HaulToCellStorageJob` | postfix | deep hooks (`ShelfReserves.MostInto`) | 1.6 and 1.7 |
| Building/ShelfReserves.cs | `Patch_ShelfReserveAccepts` | `Building_Storage.Accepts` | postfix | deep hooks (`ShelfReserves.MovingOut`) | 1.6 and 1.7 |
| Building/ShelfReserves.cs | `Patch_ShelfReserveFetch` | `StoreUtility.IsInValidBestStorage` | postfix | deep hooks (`ShelfReserves.On`) | 1.6 and 1.7 |
| Building/ShelfReserves.cs | `Patch_ShelfReserveGizmo` | `Building_Storage.GetGizmos` | postfix | deep hooks (`ShelfReserves.GizmoFor`) | 1.6 and 1.7 |
| Colonies/HandOverPatches.cs | `Patch_HandOverGizmo` | `Settlement.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Colonies/HandOverPatches.cs | `Patch_HandOverLeader` | `Faction.TryGenerateNewLeader` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/HandOverPatches.cs | `Patch_HandOverGravship` | `GravshipUtility.AbandonMap` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/LandingPatches.cs | `Patch_LandingRecord` | `Scenario.GenerateIntoMap` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Colonies/LandingPatches.cs | `Patch_LandingScatter` | `ScenPart_ScatterThings.GenerateIntoMap` | prefix, postfix | Rimfolk's own state | 1.6 and 1.7 |
| Colonies/LandingPatches.cs | `Patch_LandingKitSplit` | `Thing.SplitOff` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Colonies/LandingPatches.cs | `Patch_LandingKitMerge` | `Thing.TryAbsorbStack` | prefix, postfix | Rimfolk's own state | 1.6 and 1.7 |
| Colonies/LandingPatches.cs | `Patch_LandingSeed` | `MapGenerator.GenerateContentsIntoMap` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Colonies/LandingPatches.cs | `Patch_LandingMenu` | `MainMenuDrawer.DoMainMenuControls` | transpiler | Rimfolk's own state | 1.6 and 1.7; soft fallback, reported |
| Colonies/LandingPatches.cs | `Patch_LandingMenuSize` | `MainTabWindow_Menu.RequestedTabSize (getter)` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Colonies/ScenarioStartPatches.cs | `Patch_ScenarioStartShapeNew` | `Scenario.Notify_NewPawnGenerating` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/ScenarioStartPatches.cs | `Patch_ScenarioStartShapeDone` | `Scenario.Notify_PawnGenerated` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/ScenarioStartPatches.cs | `Patch_ScenarioStartShapeAllow` | `Scenario.AllowPlayerStartingPawn` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/TownAfterPatches.cs | `Patch_TownLayoutSettlement` | `GenStep_Scatterer.Generate` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/TownAfterPatches.cs | `Patch_TownTrader` | `PawnGroupKindWorker_Trader.GenerateTrader` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/TownAfterPatches.cs | `Patch_TownLayoutPower` | `GenStep_Power.Generate` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/TownLifePatches.cs | `Patch_TownRaidNotDefeated` | `SettlementDefeatUtility.CheckDefeated` | prefix | deep hooks | 1.6 and 1.7 |
| Colonies/TownLifePatches.cs | `Patch_TownRaidFormers` | `IncidentWorker_RaidEnemy.GetLetterText` | postfix | deep hooks | 1.6 and 1.7 |
| ColonyLife/ModAims.cs | `Patch_ModAimLetter` | `LetterStack.ReceiveLetter` | postfix | notes only | 1.6 and 1.7 |
| Dealings/DealingPatches.cs | `Patch_DealingPawnTerms` | `Pawn.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Dealings/DealingPatches.cs | `Patch_DealingTownTerms` | `Settlement.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Dealings/DealingPatches.cs | `Patch_DealingRaiders` | `IncidentWorker_RaidEnemy.FactionCanBeGroupSource` | postfix | deep hooks | 1.6 and 1.7 |
| Dealings/DealingPatches.cs | `Patch_DealingRaided` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | deep hooks | 1.6 and 1.7 |
| Dealings/DealingPatches.cs | `Patch_DealingWarns` | `Storyteller.TryFire` | prefix | deep hooks | 1.6 and 1.7 |
| Defense/CoverDrag.cs | `Patch_CoverDragStart` | `Selector.SelectorOnGUI` | prefix | deep hooks (`CoverDrag.TryStart`) | 1.6 and 1.7 |
| Defense/CoverDrag.cs | `Patch_CoverDragCells` | `MultiPawnGotoController.RecomputeDestinations` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Defense/CoverDrag.cs | `Patch_CoverDragOrders` | `MultiPawnGotoController.FinalizeInteraction` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Defense/CoverDrag.cs | `Patch_CoverDragEnd` | `MultiPawnGotoController.Deactivate` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Defense/CoverDrag.cs | `Patch_CoverDragLabels` | `MultiPawnGotoController.OnGUI` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Defense/DefenseSurveyHooks.cs | `Patch_DefenseBuilt` | `Frame.CompleteConstruction` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Defense/DefenseSurveyHooks.cs | `Patch_DefenseGone` | `Building.DeSpawn` | prefix | deep hooks | 1.6 and 1.7 |
| Dilemmas/DilemmaImpact.cs | `Patch_DiaOptionImpact` | `DiaOption.OptOnGUI` | postfix | deep hooks | 1.6 and 1.7 |
| Dilemmas/DilemmaWorkers_Variety.cs | `Patch_FoodPoisonCause` | `FoodUtility.AddFoodPoisoningHediff` | postfix | deep hooks | 1.6 and 1.7 |
| Diplomacy/MatchHooks.cs | `Patch_MatchKilled` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Diplomacy/PactsHooks.cs | `Patch_TruceRaids` | `IncidentWorker_RaidEnemy.FactionCanBeGroupSource` | postfix | deep hooks (`Truces.KeepRaidsAway`) | 1.6 and 1.7 |
| Diplomacy/PactsHooks.cs | `Patch_TruceRaided` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | deep hooks | 1.6 and 1.7 |
| Diplomacy/PactsHooks.cs | `Patch_TruceAmbush` | `IncidentWorker_Ambush_EnemyFaction.CreateLordJob` | postfix | deep hooks | 1.6 and 1.7 |
| Diplomacy/RansomHooks.cs | `Patch_RansomByHand_CanFire` | `IncidentWorker_RansomDemand.CanFireNowSub` | postfix | deep hooks | 1.6 and 1.7 |
| Diplomacy/RansomHooks.cs | `Patch_RansomByHand_Execute` | `IncidentWorker_RansomDemand.TryExecuteWorker` | prefix | deep hooks | 1.6 and 1.7 |
| Diplomacy/WardLord.cs | `Patch_WardKilled` | `Pawn.Kill` | prefix | deep hooks | 1.6 and 1.7 |
| Epithets/CouncilRecords.cs | `Patch_Traded` | `TradeDeal.TryExecute` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Epithets/NameRecords.cs | `Patch_RitualKept` | `LordJob_Ritual.ApplyOutcome` | postfix | deep hooks | 1.6 and 1.7 |
| Epithets/NameRecords.cs | `Patch_SpeechKept` | `LordJob_Joinable_Speech.ApplyOutcome` | postfix | deep hooks (`Patch_RitualKept.Kept`) | 1.6 and 1.7 |
| Faith/RoleClothesPatch.cs | `Patch_RoleClothesChoose` | `Precept_Role.GenerateNewApparelRequirements` | prefix, finalizer | deep hooks (`RoleClothes.On`) | 1.6 and 1.7; Prepare checks the game's method: failed when it isn't there |
| Faith/RoleClothesPatch.cs | `Patch_RoleClothesPool` | `Precept_Role.AllPossibleRequirements` | postfix | deep hooks (`RoleClothes.On`) | 1.6 and 1.7; Prepare checks the game's method: failed when it isn't there |
| Fields/FieldWeatherPatches.cs | `Patch_FieldWeatherSow` | `WorkGiver_GrowerSow.JobOnCell` | prefix | deep hooks (`FieldWeather.SowOn`) | 1.6 and 1.7 |
| Fields/FieldWeatherPatches.cs | `Patch_FieldWeatherGizmos` | `Zone_Growing.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Fields/FieldWeatherPatches.cs | `Patch_FieldWeatherInspect` | `Zone_Growing.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Fields/FieldWeatherPatches.cs | `Patch_FieldWeatherCollected` | `Plant.PlantCollected` | prefix | notes only | 1.6 and 1.7 |
| Gods/Among/DucatDebts.cs | `Patch_DucatHardBargain` | `Pawn.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Among/GraveGods.cs | `Patch_GraveGodsDied` | `Pawn.Kill` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Among/MurmurFishers.cs | `Patch_MurmurFisherCatch` | `FishingUtility.GetCatchesFor` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Among/RaidersGods.cs | `Patch_RaidersGodsRaid` | `IncidentWorker.TryExecute` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Among/RaidersGods.cs | `Patch_RaidersGodsPrisonerTalk` | `Pawn_InteractionsTracker.TryInteractWith` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/GodHands.cs | `Patch_GodHands_TryExecute` | `IncidentWorker.TryExecute` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/Between/BetweenRound2Gods.cs | `Patch_BetweenMachineLost` | `Building.Destroy` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/Between/BetweenRound2Gods.cs | `Patch_BetweenMechLost` | `Pawn.Kill` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/Between/BetweenSmoulder.cs | `Patch_BetweenFinePiece` | `QualityUtility.SendCraftNotification` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/GodsOnMapPatches.cs | `Patch_GodStruck` | `Pawn.PostApplyDamage` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/GodsOnMapPatches.cs | `Patch_MogsLuck` | `IncidentWorker_Disease.PotentialVictims` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/GodsOnMapPatches.cs | `Patch_GodTended` | `TendUtility.DoTend` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/GodsOnMapPatches.cs | `Patch_GodGutterGlow` | `CompGlower.ShouldBeLitNow (getter)` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/OnMap/GodsOnMapPatches.cs | `Patch_GodGutterFlame` | `CompFireOverlay.PostDraw` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/OnMap/OwnHappenings.cs | `Patch_OwnTreeFelled` | `Plant.PlantCollected` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/OwnHappenings.cs | `Patch_OwnEventHappened` | `IncidentWorker.TryExecute` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/OwnHappenings.cs | `Patch_OwnArtMade` | `CompArt.JustCreatedBy` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/OwnHappenings.cs | `Patch_OwnFlicked` | `CompFlickable.DoFlick` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/OwnHappenings.cs | `Patch_OwnTurretHeld` | `Building_TurretGun.TryStartShootSomething` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/RevelCup.cs | `Patch_RevelCupSplit` | `Thing.SplitOff` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/RevelCup.cs | `Patch_RevelCupAbsorb` | `Thing.TryAbsorbStack` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Gods/OnMap/RevelCup.cs | `Patch_RevelCupIngested` | `Thing.Ingested` | prefix, postfix, finalizer | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceGrowth` | `Plant.GrowthRate (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceJoy` | `Need_Joy.GainJoy` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceGrowthDesc` | `Plant.GrowthRateCalcDesc (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceRot` | `CompRottable.TickInterval` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceInsult` | `InteractionWorker_Insult.RandomSelectionWeight` | postfix | deep hooks (`Patch_GodPresenceSlight.Factor`) | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceSlight` | `InteractionWorker_Slight.RandomSelectionWeight` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceFights` | `Pawn_InteractionsTracker.SocialFightChance` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceSilence` | `Pawn_InteractionsTracker.TryInteractRandomly` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceNoManhunter` | `MentalStateHandler.TryStartMentalState` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceBatteries` | `CompPowerBattery.DrawPower` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceSolar` | `CompPowerPlantSolar.DesiredPowerOutput (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceLamps` | `CompGlower.GlowRadius (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresencePrankDoor` | `Building_Door.PawnCanOpen` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresencePrankOpened` | `Building_Door.StartManualOpenBy` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceTreeFelled` | `Plant.PlantCollected` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresenceOwnPatches.cs | `Patch_GodPresenceCleanWells` | `Pawn_HealthTracker.AddHediff` | prefix | deep hooks | 1.6 and 1.7; stands down: Dubs Bad Hygiene isn't loaded |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodDrawParms` | `PawnRenderer.GetDrawParms` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotCached` | `PawnRenderer.PawnNeedsHediffMaterial` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNoFootprints` | `PawnFootprintMaker.ProcessPostTickVisuals` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotStripped` | `Pawn.AnythingToStrip` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotTamed` | `TameUtility.CanTame` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotCaptured` | `GenAI.CanBeCaptured` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotArrested` | `GenAI.CanBeArrestedBy` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotRecruited` | `Pawn_GuestTracker.Recruitable (getter)` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotSold` | `TradeUtility.PlayerSellableNow` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodNotEaten` | `Corpse.IngestibleNow (getter)` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Presence/GodPresencePatches.cs | `Patch_GodStillsWind` | `WindManager.WindManagerTick` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Gods/Saints/SaintsPatches.cs | `Patch_SaintDeath` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Gods/Saints/SaintsPatches.cs | `Patch_SaintsWord` | `IdeoFoundation_Deity.DoInfo` | prefix, postfix, finalizer | deep hooks | 1.6 and 1.7; Prepare checks the game's method: failed when it isn't there |
| Gods/Saints/SaintsPatches.cs | `Patch_SaintGizmo` | `ThingWithComps.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Saints/SaintsPatches.cs | `Patch_SaintInspect` | `ThingWithComps.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Touch/GodImpactPatches.cs | `Patch_GodStillAir` | `Fire.TrySpread` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Touch/GodImpactPatches.cs | `Patch_GodLongNoon` | `CompPowerPlantSolar.DesiredPowerOutput (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Touch/GodImpactPatches.cs | `Patch_GodFreeHourPower` | `CompPowerTrader.PowerOutput (getter)` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Touch/GodImpactPatches.cs | `Patch_GodFreeHourOn` | `CompPowerTrader.PowerOn (getter)` | postfix | Rimfolk's own state | 1.6 and 1.7 |
| Gods/Touch/GodImpactPatches.cs | `Patch_GodNightWard` | `Storyteller.TryFire` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/GodPlaces.cs | `Patch_GodPlaceTornDown` | `Building.Destroy` | prefix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/GodRites.cs | `Patch_GameRiteAtGodPlace` | `LordJob_Ritual.ApplyOutcome` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/Shrines.cs | `Patch_ShrineGizmo` | `ThingWithComps.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/Shrines.cs | `Patch_ShrineInspect` | `ThingWithComps.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/Vows.cs | `Patch_VowAte` | `Thing.Ingested` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/Vows.cs | `Patch_VowBeast` | `Pawn.Kill` | postfix | deep hooks | 1.6 and 1.7 |
| Gods/Worship/WorshipMore.cs | `Patch_ManaByFavour` | found at run time: `Need_Mana.GainNeed` | prefix, postfix | deep hooks | found at run time; stands down: A RimWorld of Magic isn't loaded |
| Harm/AnswerHurts.cs | `Patch_TakingDownHurts` | `JobDriver_Deconstruct.FinishedRemoving` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Harm/HuntsBite.cs | `Patch_HuntTurnChance` | `PawnUtility.GetManhunterOnDamageChance` | postfix | deep hooks | 1.6 and 1.7 |
| Harm/HuntsBite.cs | `Patch_HuntTurned` | `Pawn_MindState.Notify_DamageTaken` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Harm/Mishaps.cs | `Patch_FellingMishap` | `Plant.PlantCollected` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Harm/Mishaps.cs | `Patch_FailedBuildHurts` | `Frame.FailConstruction` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Hauling/HaulPatches.cs | `Patch_HaulChoosing` | `Pawn_JobTracker.TryFindAndStartJob` | prefix, finalizer | notes only | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulNextJob` | `Pawn_JobTracker.DetermineNextJob` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulKeepOwed` | `JobGiver_DropUnusedInventory.Drop` | prefix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulPlantCollected` | `Plant.PlantCollected` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulMined` | `Mineable.DestroyMined` | prefix, postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulDeepDrill` | `CompDeepDrill.TryProducePortion` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulGathered` | `CompHasGatherableBodyResource.Gathered` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulDeconstructed` | `JobDriver_Deconstruct.FinishedRemoving` | prefix, postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulFloorRemoved` | `JobDriver_RemoveFloor.DoEffect` | prefix, postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulFish` | `FishingUtility.GetCatchesFor` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/HaulPatches.cs | `Patch_HaulRunPickup` | `Toils_Haul.StartCarryThing` | postfix | deep hooks | 1.6 and 1.7 |
| Hauling/HaulPatches.cs | `Patch_HaulRunDeliver` | `WorkGiver_ConstructDeliverResources.ResourceDeliverJobFor` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Hauling/WorkProductPatches.cs | `Patch_HaulBillFinish` | `Toils_Recipe.FinishRecipeAndStartStoringProduct` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulBillProducts` | `RecordsUtility.Notify_BillDone` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkToil` | `JobDriver.TryActuallyStartNextToil` | prefix, finalizer | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkTick` | `JobDriver.DriverTick` | prefix, finalizer | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkTickInterval` | `JobDriver.DriverTickInterval` | prefix, finalizer | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkMade` | `ThingMaker.MakeThing` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkSplit` | `Thing.SplitOff` | postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkDrop` | `GenDrop.TryDropSpawn` | prefix, postfix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Hauling/WorkProductPatches.cs | `Patch_HaulBillCount` | `RecipeWorkerCounter.CountProducts` | postfix | deep hooks | 1.6 and 1.7 |
| Hauling/WorkProductPatches.cs | `Patch_HaulBillCountBlocks` | `RecipeWorkerCounter_MakeStoneBlocks.CountProducts` | postfix | deep hooks | 1.6 and 1.7 |
| Hauling/WorkProductPatches.cs | `Patch_HaulBillCountMeat` | `RecipeWorkerCounter_ButcherAnimals.CountProducts` | postfix | deep hooks | 1.6 and 1.7 |
| Hauling/WorkProductPatches.cs | `Patch_HaulWorkJobEnd` | `Pawn_JobTracker.CleanupCurrentJob` | prefix | deep hooks | 1.6 and 1.7; stands down: Harvest and Haul is loaded on its own |
| Health/BedRestPatches.cs | `Patch_BedRest` | `HealthAIUtility.ShouldSeekMedicalRest` | postfix | deep hooks (`BedRest.On`) | 1.6 and 1.7 |
| Health/BedRestPatches.cs | `Patch_BedRestHealedNotice` | `Pawn_HealthTracker.HealthTickInterval` | transpiler | Rimfolk's own state | 1.6 and 1.7; soft fallback, reported |
| Health/BedRestPatches.cs | `Patch_BedRestTendFirst` | `WorkGiver_Scanner.Prioritized (getter)` | postfix | deep hooks (`BedRest.On`) | 1.6 and 1.7 |
| Health/BedRestPatches.cs | `Patch_BedRestTendOrder` | `WorkGiver_Scanner.GetPriority` | postfix | deep hooks (`BedRest.On`) | 1.6 and 1.7 |
| Health/BedRestPatches.cs | `Patch_BedRestOrder` | `Building_Bed.GetBedRestFloatMenuOption` | prefix, finalizer | notes only | 1.6 and 1.7 |
| Health/BedRestPatches.cs | `Patch_BedRestTooltip` | `Hediff.GetTooltip` | postfix | deep hooks (`BedRest.On`) | 1.6 and 1.7 |
| Health/BedRestPatches.cs | `Patch_BedRestReport` | `JobDriver_LayDown.GetReport` | postfix | deep hooks (`BedRest.On`) | 1.6 and 1.7 |
| Health/HealthPatches.cs | `Patch_HealthTended` | `TendUtility.DoTend` | postfix | deep hooks | 1.6 and 1.7 |
| Health/HealthPatches.cs | `Patch_HealthSurgery` | `Recipe_Surgery.CheckSurgeryFail` | prefix, postfix, finalizer | deep hooks | 1.6 and 1.7 |
| Health/HealthPatches.cs | `Patch_HealthLost` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Health/HealthPatches.cs | `Patch_HealthVisit` | `JobDriver_VisitSickPawn.MakeNewToils` | postfix | deep hooks | 1.6 and 1.7 |
| Health/HealthPatches.cs | `Patch_HealthMidwife` | `PregnancyUtility.ApplyBirthOutcome` | postfix | deep hooks | 1.6 and 1.7 |
| Health/MedicineChoicePatches.cs | `Patch_MedicineTendOrder` | `Hediff.TendPriority (getter)` | postfix | deep hooks (`MedicineChoice.OwnOn`) | 1.6 and 1.7; stands down: Smart Medicine is loaded: it orders the tendings by its per-injury care, which Rimfolk fills in |
| Health/MedicineChoicePatches.cs | `Patch_MedicineFirstTending` | `HealthAIUtility.FindBestMedicine` | postfix | deep hooks (`MedicineChoice.OwnOn`) | 1.6 and 1.7; stands down: Smart Medicine is loaded: it finds the medicine by its per-injury care, which Rimfolk fills in |
| Health/MedicineChoicePatches.cs | `Patch_MedicineCount` | `Medicine.GetMedicineCountToFullyHeal` | postfix | deep hooks (`MedicineChoice.OwnOn`) | 1.6 and 1.7; stands down: Smart Medicine is loaded: it counts the medicine by its per-injury care, which Rimfolk fills in |
| Health/MedicineChoicePatches.cs | `Patch_MedicineAtTend` | `TendUtility.DoTend` | prefix, postfix | deep hooks (`MedicineChoice.OwnOn`) | 1.6 and 1.7; stands down: Smart Medicine is loaded: it tends by its per-injury care, which Rimfolk fills in |
| Health/MedicineChoicePatches.cs | `Patch_MedicineCaravan` | `CaravanInventoryUtility.TryGetBestMedicine` | postfix | deep hooks (`MedicineChoice.SettingOn`) | 1.6 and 1.7 |
| Health/MedicineChoicePatches.cs | `Patch_MedicineTooltip` | `Hediff.GetTooltip` | postfix | deep hooks (`MedicineChoice.SettingOn`) | 1.6 and 1.7 |
| Health/MedicineChoicePatches.cs | `Patch_SmartMedicineJob` | `WorkGiver_Tend.JobOnThing` | prefix | deep hooks (`MedicineChoice.SettingOn`) | 1.6 and 1.7; stands down: Smart Medicine isn't loaded, or isn't as Rimfolk knows it |
| Health/MedicineChoicePatches.cs | `Patch_SmartMedicineSearch` | `HealthAIUtility.FindBestMedicine` | prefix | deep hooks (`MedicineChoice.SettingOn`) | 1.6 and 1.7; stands down: Smart Medicine isn't loaded, or isn't as Rimfolk knows it |
| Health/MedicineChoicePatches.cs | `Patch_SmartMedicineTend` | `TendUtility.DoTend` | prefix, postfix | deep hooks (`MedicineChoice.SettingOn`) | 1.6 and 1.7; stands down: Smart Medicine isn't loaded, or isn't as Rimfolk knows it |
| Health/MedicineChoicePatches.cs | `Patch_SmartMedicineHealthTab` | `HealthCardUtility.DrawPawnHealthCard` | postfix | deep hooks (`SmartMedicineBridge.Refresh`) | 1.6 and 1.7; stands down: Smart Medicine isn't loaded, or isn't as Rimfolk knows it |
| Heart/HeartTimeOff.cs | `Patch_HeartTimeOffFullJoy` | `JoyUtility.JoyTickCheckEnd` | prefix | deep hooks | 1.6 and 1.7 |
| Heart/HeartTimeOff.cs | `Patch_HeartDayOffGizmo` | `Pawn.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Hud/HudPaint.cs | `Patch_HudPaint` | `MapComponentUtility.MapComponentOnGUI` | postfix | deep hooks (`HudPaint.Paint`) | 1.6 and 1.7 |
| Hud/Patch_HudButton.cs | `Patch_HudButton` | `PlaySettings.DoPlaySettingsGlobalControls` | postfix | deep hooks | 1.6 and 1.7 |
| Hud/Patch_HudGameAlerts.cs | `Patch_HudGameAlerts` | `AlertsReadout.AlertsReadoutOnGUI` | prefix | deep hooks (`HudAlerts.HidesGameList`) | 1.6 and 1.7 |
| Hud/Patch_HudGameResources.cs | `Patch_HudGameResources` | `ResourceReadout.ResourceReadoutOnGUI` | prefix | deep hooks | 1.6 and 1.7 |
| Hud/Patch_HudGameTooltip.cs | `Patch_HudGameTooltip` | `Pawn.GetTooltip` | postfix | deep hooks | 1.6 and 1.7 |
| Hud/Patch_TemperatureReadout.cs | `Patch_TemperatureReadout` | `GlobalControls.GlobalControlsOnGUI` | transpiler | deep hooks | 1.6 and 1.7; soft fallback, reported |
| Hud/Patch_TemperatureReadout.cs | `Patch_TemperatureReadoutText` | `GlobalControls.TemperatureString` | postfix | deep hooks (`Patch_TemperatureReadout.On`) | 1.6 and 1.7 |
| Immersion/MoodBubbleText.cs | `Patch_MoodBubbleText` | `MoteMaker.MakeMoodThoughtBubble` | postfix | deep hooks | 1.6 and 1.7 |
| Immersion/TellingBees.cs | `Patch_TellingBeesDied` | `Pawn.Kill` | postfix | deep hooks | 1.6 and 1.7 |
| Immersion/WeatherTouches.cs | `Patch_LightningFlinch` | `WeatherEventHandler.AddEvent` | postfix | deep hooks | 1.6 and 1.7 |
| Integrations/BallroomByUse.cs | `Patch_BallroomByUse` | found at run time on `Room` | postfix | deep hooks (`BallroomByUse.On`) | found at run time; stands down: Vanilla Factions Expanded - Empire isn't loaded |
| Integrations/BallroomByUse.cs | `Patch_BallroomByUsePlacing` | found at run time on `Room` | postfix | deep hooks (`BallroomByUse.On`) | found at run time; stands down: Vanilla Factions Expanded - Empire isn't loaded |
| Integrations/BeforeWork.cs | `Patch_BeforeWork` | `JobGiver_Work.TryIssueJobPackage` | postfix | deep hooks | 1.6 and 1.7; stands down: Alpha Skills isn't loaded |
| Integrations/BeforeWork.cs | `Patch_BeforeWorkHad` | `Thing.Ingested` | postfix | deep hooks | 1.6 and 1.7; stands down: Alpha Skills isn't loaded |
| Integrations/CoveredLooks.cs | `Patch_CoveredLooks` | found at run time: `HediffComp_ThoughtEffecter.CompPostTickInterval` | prefix | deep hooks (`CoveredLooks.On`) | found at run time; stands down: Alpha Genes isn't loaded |
| Integrations/FoodAlertCount.cs | `Patch_FoodAlertTip` | found at run time | prefix, postfix | deep hooks (`FoodAlertCount.TipBefore`) | found at run time; stands down: Food Alert isn't loaded |
| Integrations/GiddyUpRideOut.cs | `Patch_RideOutNextJob` | `Pawn_JobTracker.DetermineNextJob` | postfix | deep hooks (`GiddyUpRideOut.NextJob`) | 1.6 and 1.7; stands down: Giddy-Up isn't loaded |
| Integrations/GuestCheck.cs | `Patch_GuestCheckTab` | found at run time: `ITab_Pawn_Guest.FillTabGuest` | postfix | deep hooks (`GuestHelpTab.On`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestCheck.cs | `Patch_GuestCheckTabSize` | found at run time: `ITab_Pawn_Guest.FillTab` | prefix | deep hooks (`GuestCheck.Size`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestGroupBeds.cs | `Patch_GuestGroupFitsBeds` | found at run time: `IncidentWorker_VisitorGroup.GetPawnsToSpawn` | postfix | deep hooks (`GuestGroupBeds.On`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestHelp.cs | `Patch_GuestHelpWorkGiver` | `JobGiver_Work.PawnCanUseWorkGiver` | postfix | deep hooks (`GuestHelp.Any`) | 1.6 and 1.7; stands down: Hospitality isn't loaded |
| Integrations/GuestHelp.cs | `Patch_GuestHelpTendFit` | `WorkGiver_Tend.HasJobOnThing` | postfix | deep hooks (`GuestHelp.MinorDoctor`) | 1.6 and 1.7; stands down: Hospitality isn't loaded |
| Integrations/GuestHelp.cs | `Patch_GuestHelpTendDoctor` | `TendUtility.DoTend` | prefix, postfix | deep hooks (`GuestHelp.MinorDoctor`) | 1.6 and 1.7; stands down: Hospitality isn't loaded |
| Integrations/GuestHelp.cs | `Patch_GuestHelpTendMinorOnly` | `TendUtility.GetOptimalHediffsToTendWithSingleTreatment` | prefix | Rimfolk's own state | 1.6 and 1.7; stands down: Hospitality isn't loaded |
| Integrations/GuestHelp.cs | `Patch_GuestHelpJob` | `JobGiver_Work.TryIssueJobPackage` | postfix | deep hooks (`GuestHelp.Any`) | 1.6 and 1.7; stands down: Hospitality isn't loaded |
| Integrations/GuestHelp.cs | `Patch_GuestHelpWantsToHelp` | found at run time: `ThinkNode_ConditionalWantsToHelp.Satisfied` | postfix | deep hooks (`GuestHelp.Any`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestWill.cs | `Patch_GuestWillButton` | found at run time: `DialogUtility.DrawRecruitButton` | prefix | deep hooks (`GuestWill.On`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestWill.cs | `Patch_GuestWillFriends` | found at run time: `ITab_Pawn_Guest.GetRequiredFriends` | postfix | deep hooks (`GuestWill.On`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestWill.cs | `Patch_GuestWillHappy` | found at run time: `IncidentWorker_HappyGuestJoins.IsHappyGuest` | postfix | deep hooks (`GuestWill.WouldStay`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestWill.cs | `Patch_GuestWillRecruit` | found at run time: `GuestUtility.Recruit` | prefix, postfix | deep hooks (`GuestWill.MayRecruit`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/GuestWill.cs | `Patch_GuestWillAdopt` | found at run time: `GuestUtility.Adopt` | prefix, postfix | deep hooks (`GuestKin.Joined`) | found at run time; stands down: Hospitality isn't loaded |
| Integrations/InvitedGuests.cs | `Patch_InvitedGuestHarmed` | `Lord.Notify_PawnDamaged` | postfix | deep hooks | 1.6 and 1.7; stands down: Hospitality isn't loaded |
| Integrations/MadeForWear.cs | `Patch_MadeForWearFinish` | found at run time | prefix, finalizer | Rimfolk's own state | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Integrations/MadeForWear.cs | `Patch_MadeForWearOrder` | `Pawn_JobTracker.TryTakeOrderedJob` | prefix | deep hooks (`MadeForWear.Later`) | 1.6 and 1.7; stands down: Nice Inventory Tab isn't loaded |
| Integrations/MadeForWear.cs | `Patch_MadeForWearKept` | `JobGiver_OptimizeApparel.ApparelScoreGain` | postfix | Rimfolk's own state | 1.6 and 1.7; stands down: Nice Inventory Tab isn't loaded |
| Integrations/MadeForWear.cs | `Patch_MadeForWearMessage` | `Messages.Message` | prefix | Rimfolk's own state | 1.6 and 1.7; stands down: Nice Inventory Tab isn't loaded |
| Integrations/MadeForWear.cs | `Patch_MadeForWearNextJob` | `Pawn_JobTracker.DetermineNextJob` | postfix | deep hooks (`MadeForWear.NextJob`) | 1.6 and 1.7; stands down: Nice Inventory Tab isn't loaded |
| Integrations/MagicAutoCast.cs | `Patch_MagicAutoCastGizmo` | `Pawn.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Integrations/MagicFamiliarsShown.cs | `Patch_FamiliarInspect` | `Pawn.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Integrations/MagicGolems.cs | `Patch_MagicGolemNeeds` | `Pawn_NeedsTracker.ShouldHaveNeed` | postfix | deep hooks (`MagicGolems.On`) | 1.6 and 1.7; stands down: A RimWorld of Magic isn't loaded |
| Integrations/MagicGolems.cs | `Patch_MagicGolemTick` | found at run time: `CompGolem.CompTick` | prefix | deep hooks (`MagicGolems.On`) | found at run time; stands down: A RimWorld of Magic isn't loaded |
| Integrations/MagicNeeds.cs | `Patch_MagicNeedRules` | `Pawn_NeedsTracker.ShouldHaveNeed` | postfix | deep hooks (`MagicNeeds.On`) | 1.6 and 1.7; stands down: A RimWorld of Magic isn't loaded |
| Integrations/MagicPatchRescue.cs | `Patch_MagicPatchRescue` | found at run time: `ModBase.ApplyHarmonyPatches` | prefix, postfix | a guard, always on | found at run time; stands down: A RimWorld of Magic isn't loaded |
| Integrations/MagicPatchRescue.cs | `Patch_MagicHealingRain` | `WeatherWorker.WeatherTick` | postfix | a guard, always on | 1.6 and 1.7; stands down: A RimWorld of Magic isn't loaded |
| Integrations/MagicPatchRescue.cs | `Patch_MagicWandererTravel` | found at run time on `Caravan_PathFollower` | postfix | a guard, always on | found at run time; stands down: A RimWorld of Magic isn't loaded |
| Integrations/MarketGuests.cs | `Patch_MarketGuestsReach` | `Reachability.CanReach` | postfix | deep hooks (`MarketGuests.On`) | 1.6 and 1.7; stands down: RimMarket and Hospitality aren't both loaded |
| Integrations/MaterialChoice.cs | `Patch_MaterialChoiceOrder` | found at run time | prefix | deep hooks (`MaterialChoice.On`) | found at run time; stands down: Nice Inventory Tab is loaded, but its order from the gear tab (CommandUtility.CommandCreate) wasn't found; the material step is off. |
| Integrations/MedicalTriage.cs | `Patch_TriageFindBedFor` | `RestUtility.FindBedFor` | postfix | deep hooks (`MedicalTriage.BestFirst`) | 1.6 and 1.7; stands down: Move the Patient isn't loaded |
| Integrations/MedicalTriage.cs | `Patch_TriageFindPatientBedFor` | `RestUtility.FindPatientBedFor` | postfix | deep hooks (`MedicalTriage.BestFirst`) | 1.6 and 1.7; stands down: Move the Patient isn't loaded |
| Integrations/MedicalTriage.cs | `Patch_TriageBedInspect` | `Building_Bed.GetInspectString` | postfix | deep hooks | 1.6 and 1.7; stands down: Move the Patient isn't loaded |
| Integrations/MedicalTriage.cs | `Patch_TriagePatientInspect` | `Pawn.GetInspectString` | postfix | deep hooks | 1.6 and 1.7; stands down: Move the Patient isn't loaded |
| Integrations/ModMemory.cs | `Patch_ModMemoryGoodwill` | `Faction.TryAffectGoodwillWith` | postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| Integrations/PokeWorldTaming.cs | `Patch_PokemonCanTameBefore` | `TameUtility.CanTame` | postfix | notes only | 1.6 and 1.7; stands down: PokéWorld isn't loaded |
| Integrations/PokeWorldTaming.cs | `Patch_PokemonCanTameAfter` | `TameUtility.CanTame` | postfix | deep hooks (`PokeWorldTaming.On`) | 1.6 and 1.7; stands down: PokéWorld isn't loaded |
| Integrations/PokeWorldTaming.cs | `Patch_PokemonTameBoxBefore` | `PawnColumnWorker_Tame.HasCheckbox` | postfix | notes only | 1.6 and 1.7; stands down: PokéWorld isn't loaded |
| Integrations/PokeWorldTaming.cs | `Patch_PokemonTameBoxAfter` | `PawnColumnWorker_Tame.HasCheckbox` | postfix | deep hooks (`PokeWorldTaming.On`) | 1.6 and 1.7; stands down: PokéWorld isn't loaded |
| Integrations/PokeWorldTaming.cs | `Patch_PokemonTameChance` | `InteractionWorker_RecruitAttempt.Interacted` | prefix, finalizer | deep hooks (`PokeWorldTaming.Hold`) | 1.6 and 1.7; stands down: PokéWorld isn't loaded |
| Integrations/PokeWorldTaming.cs | `Patch_PokemonTamedObeys` | found at run time on `InteractionWorker_RecruitAttempt` | postfix | deep hooks (`PokeWorldTaming.Joined`) | found at run time; stands down: PokéWorld isn't loaded |
| Integrations/QuietWondersLights.cs | `Patch_QuietWondersLights` | found at run time | prefix | deep hooks | found at run time; stands down: Quiet Wonders isn't loaded |
| Integrations/RimMarketStall.cs | `Patch_MarketStallWindow` | `WindowStack.Add` | prefix | deep hooks (`RimMarketStall.On`) | 1.6 and 1.7; stands down: RimMarket isn't loaded |
| Integrations/RimMarketStall.cs | `Patch_StallGoodsForShips` | `TradeUtility.AllLaunchableThingsForTrade` | postfix | deep hooks (`RimMarketStall.ShipsOn`) | 1.6 and 1.7; stands down: RimMarket isn't loaded |
| Integrations/RimMarketStall.cs | `Patch_StallGoodsSellable` | `TradeDeal.InSellablePosition` | postfix | deep hooks (`RimMarketStall.ShipsOn`) | 1.6 and 1.7; stands down: RimMarket isn't loaded |
| Integrations/RimMarketStall.cs | `Patch_StallGoodsSoldToShip` | `TradeShip.GiveSoldThingToTrader` | prefix | deep hooks (`RimMarketStall.ShipsOn`) | 1.6 and 1.7; stands down: RimMarket isn't loaded |
| Integrations/SkyIndoors.cs | `Patch_SkyIndoors` | found at run time | prefix | deep hooks | found at run time; stands down: Dynamic Atmosphere isn't loaded |
| Integrations/SkyIndoors.cs | `Patch_SkyIndoorsRoof` | `RoofGrid.SetRoof` | postfix | notes only | 1.6 and 1.7; stands down: Dynamic Atmosphere isn't loaded |
| Integrations/TerritoryNews.cs | `Patch_TerritoryNewsStart` | found at run time | prefix, finalizer | notes only | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/TerritoryNews.cs | `Patch_TerritoryNewsComplete` | found at run time | prefix, finalizer | notes only | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/TerritoryNews.cs | `Patch_TerritoryNewsMessage` | `Messages.Message` | prefix | deep hooks (`TerritoryNews.Take`) | 1.6 and 1.7; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/TurretFaith.cs | `Patch_TurretFaith` | found at run time on `Pawn` | postfix | deep hooks (`TurretFaith.On`) | found at run time; stands down: no precept in this game minds turrets |
| Integrations/World/FactionalWarAdapter.cs | `Patch_WorldBattle` | found at run time | postfix | deep hooks | found at run time; stands down: [SR]Factional War isn't loaded |
| Integrations/World/FactionalWarAdapter.cs | `Patch_WorldBattleWon` | found at run time | postfix | deep hooks | found at run time; stands down: [SR]Factional War isn't loaded |
| Integrations/World/TerritoriesAdapter.cs | `Patch_WorldFounded` | found at run time | postfix | deep hooks | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/World/TerritoriesAdapter.cs | `Patch_WorldBuilt` | found at run time | postfix | deep hooks | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/World/TerritoriesAdapter.cs | `Patch_WorldRazed` | found at run time | postfix | deep hooks | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/World/TerritoriesAdapter.cs | `Patch_WorldTaken` | found at run time | prefix, postfix | deep hooks | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/World/TerritoriesAdapter.cs | `Patch_WorldVassal` | found at run time | prefix, postfix | deep hooks | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Integrations/World/TerritoriesAdapter.cs | `Patch_WorldVassalAtTile` | found at run time | postfix | deep hooks | found at run time; stands down: Faction Territories and Vassalage isn't loaded |
| Items/ItemCardFirst.cs | `Patch_ItemCardButton` | `Dialog_InfoCard.DoWindowContents` | postfix | deep hooks (`ThingCardWindow.On`) | 1.6 and 1.7 |
| Journeys/JourneyPatches.cs | `Patch_JourneyNoWork` | `JobGiver_Work.TryIssueJobPackage` | prefix | deep hooks | 1.6 and 1.7 |
| Journeys/JourneyPatches.cs | `Patch_JourneyKeepPacks` | `JobGiver_DropUnusedInventory.TryGiveJob` | prefix | deep hooks | 1.6 and 1.7 |
| Journeys/JourneyPatches.cs | `Patch_JourneyKeepClothes` | `JobGiver_OptimizeApparel.TryGiveJob` | prefix | deep hooks | 1.6 and 1.7 |
| Journeys/RoadFood.cs | `Patch_RoadFoodButton` | `Caravan.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Lean/JobGuard.cs | `Patch_JobGuard` | `Pawn_JobTracker.StartJob` | prefix | a guard, always on | 1.6 and 1.7 |
| Lean/LetterGap.cs | `Patch_LetterGap` | `LetterStack.ReceiveLetter` | postfix | notes only | 1.6 and 1.7 |
| Lean/WalkFacing.cs | `Patch_WalkFacesPath` | `Pawn_RotationTracker.UpdateRotation` | postfix | deep hooks (`WalkFacing.TurnToPath`) | 1.6 and 1.7 |
| Letters/LetterClick.cs | `Patch_LetterMessageClick` | `Message.Draw` | prefix | deep hooks | 1.6 and 1.7 |
| Lives/LifeNew.cs | `Patch_MorningCup` | `Thing.Ingested` | postfix | deep hooks | 1.6 and 1.7 |
| Missions/Workers_MissionHome5.cs | `Patch_HomeQuestRuinsCache` | `Site.PostMapGenerate` | postfix | deep hooks | 1.6 and 1.7 |
| Moods/StyleSurroundings.cs | `Patch_StyleSurroundingsTip` | `ThoughtWorker_StyleDominance.PostProcessDescription` | postfix | deep hooks | 1.6 and 1.7 |
| Moods/StyleSurroundings.cs | `Patch_StyleSurroundingsGizmo` | `Pawn.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Moods/StyleSurroundings.cs | `Patch_StyleSurroundingsInspect` | `ThingWithComps.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Nature/GroundMap.cs | `Patch_Ground_TryExecute` | `IncidentWorker.TryExecute` | postfix | deep hooks | 1.6 and 1.7 |
| Nature/LandPatches.cs | `Patch_LandBurnt` | `Plant.Kill` | prefix | deep hooks | 1.6 and 1.7 |
| Nature/LandPatches.cs | `Patch_LandFelled` | `Plant.PlantCollected` | prefix | deep hooks | 1.6 and 1.7 |
| Nature/LandPatches.cs | `Patch_LandWildBlight` | `Blight.TryReproduceNow` | prefix | deep hooks | 1.6 and 1.7 |
| Nature/WildPatches.cs | `Patch_WildRimKeeperMate` | found at run time | prefix | deep hooks | found at run time; stands down: RimKeeper isn't loaded |
| Nature/WildPatches.cs | `Patch_WildDensity` | `WildAnimalSpawner.DesiredAnimalDensity (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Nature/WildPatches.cs | `Patch_WildCommonality` | `WildAnimalSpawner.CommonalityOfAnimalNow` | postfix | deep hooks | 1.6 and 1.7 |
| Nature/WildPatches.cs | `Patch_WildPlantDensity` | `WildPlantSpawner.CurrentPlantDensityFactor (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Nature/WildPatches.cs | `Patch_WildGrowth` | `Plant.GrowthRate (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Nature/WildPatches.cs | `Patch_WildTaken` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Offices/Patch_OfficeHediffLabel.cs | `Patch_OfficeHediffLabel` | `Hediff.LabelBase (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Outsiders/OutsiderPatches.cs | `Patch_OutsiderBoutGoodwill` | `Faction.Notify_MemberTookDamage` | prefix | deep hooks | 1.6 and 1.7 |
| Outsiders/OutsiderPatches.cs | `Patch_OutsiderBoutLord` | `Lord.Notify_PawnDamaged` | prefix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_Ate.cs | `Patch_Ate` | `Thing.Ingested` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_BookTitle.cs | `Patch_BookTitle` | `Book.SpawnSetup` | postfix | a guard, always on | 1.6 and 1.7 |
| Patches/Patch_BuildMenuCounts.cs | `Patch_BuildMenuCounts` | `Designator_Build.ProcessInput` | prefix, finalizer | deep hooks | 1.6 and 1.7 |
| Patches/Patch_BuildMenuCounts.cs | `Patch_BuildMenuCountsLabels` | `FloatMenu.(constructor)` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Patches/Patch_CleanSweepWork.cs | `Patch_CleanSweepWork` | `JobGiver_Work.TryIssueJobPackage` | transpiler | deep hooks (`CleanSweepWork.WorkGivers`) | 1.6 and 1.7; soft fallback, reported |
| Patches/Patch_ColonistBarBadges.cs | `Patch_ColonistBarBadges` | `ColonistBarColonistDrawer.DrawColonist` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_ColonistBarBadges.cs | `Patch_ColonistBarBadgeClicks` | `ColonistBarColonistDrawer.HandleClicks` | prefix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_ConstructionDone.cs | `Patch_ConstructionDone` | `Frame.CompleteConstruction` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_GoodTimes.cs | `Patch_GoodTimesFade` | `MemoryThoughtHandler.TryGainMemory` | prefix, postfix | deep hooks (`SmallMoments.Take`) | 1.6 and 1.7 |
| Patches/Patch_GoodTimes.cs | `Patch_ComfortStandards` | `ThoughtHandler.MoodOffsetOfGroup` | postfix | deep hooks (`GoodLife.ShareOf`) | 1.6 and 1.7 |
| Patches/Patch_Happenings.cs | `Patch_KilledStranger` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_Happenings.cs | `Patch_Banished` | `PawnBanishUtility.Banish` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_Happenings.cs | `Patch_BanishedFromCaravan` | `PawnBanishUtility.Banish` | prefix, postfix | deep hooks (`Patch_Banished.Prefix`) | 1.6 and 1.7 |
| Patches/Patch_HeartInspect.cs | `Patch_HeartInspect` | `Pawn.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_HeartInspectTip.cs | `Patch_HeartInspectTip` | `InspectPaneFiller.DrawInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_KeptDestroyed.cs | `Patch_KeptDestroyed` | `Thing.Destroy` | prefix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_Letters.cs | `Patch_RaidArrives` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_Letters.cs | `Patch_RaidLetter` | `IncidentWorker_RaidEnemy.GetLetterText` | postfix | deep hooks (`LetterNotes.Raid`) | 1.6 and 1.7 |
| Patches/Patch_Letters.cs | `Patch_BreakLetter` | `MentalStateHandler.TryStartMentalState` | prefix | deep hooks (`LetterNotes.Break`) | 1.6 and 1.7 |
| Patches/Patch_Letters.cs | `Patch_DeathLetter` | `Pawn_HealthTracker.NotifyPlayerOfKilled` | prefix, finalizer | deep hooks | 1.6 and 1.7 |
| Patches/Patch_Letters.cs | `Patch_DeathLetterText` | `LetterStack.ReceiveLetter` | prefix | deep hooks (`LetterNotes.Death`) | 1.6 and 1.7 |
| Patches/Patch_LuckyItems.cs | `Patch_LuckyInspect` | `ThingWithComps.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_LuckyItems.cs | `Patch_LuckyDescriptionDetailed` | `Thing.DescriptionDetailed (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_LuckyItems.cs | `Patch_LuckyDescriptionFlavor` | `Thing.DescriptionFlavor (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_LuckyItems.cs | `Patch_LuckyDescriptionFlavorComps` | `ThingWithComps.DescriptionFlavor (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_LuckyItems.cs | `Patch_LuckyDestroyed` | `Thing.Destroy` | postfix | notes only | 1.6 and 1.7 |
| Patches/Patch_MaterialsOnHand.cs | `Patch_MaterialsOnHand` | `ItemAvailability.ThingsAvailableAnywhere` | prefix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_NeedsTabMoodHints.cs | `Patch_NeedsTabMoodHints` | `NeedsCardUtility.DrawThoughtGroup` | postfix, transpiler | deep hooks | 1.6 and 1.7; soft fallback, reported |
| Patches/Patch_NeedsTabMoodSummary.cs | `Patch_NeedsTabMoodSummary` | `NeedsCardUtility.DrawThoughtListing` | prefix | deep hooks | 1.6 and 1.7; Prepare checks the game's method: failed when it isn't there |
| Patches/Patch_SocialTab.cs | `Patch_SocialTabColumn` | `ITab_Pawn_Social.FillTab` | prefix, postfix, finalizer | deep hooks (`SocialColumn.Available`) | 1.6 and 1.7 |
| Patches/Patch_SocialTab.cs | `Patch_SocialCardWidth` | `SocialCardUtility.DrawSocialCard` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Patches/Patch_SocialTab.cs | `Patch_SocialRowTip` | `SocialCardUtility.GetPawnRowTooltip` | postfix | deep hooks (`SocialColumn.TipsWanted`) | 1.6 and 1.7 |
| Patches/Patch_WindGuard.cs | `Patch_WindGuard` | `WindManager.WindManagerTick` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_WorldEvents.cs | `Patch_Downed` | `Pawn_HealthTracker.MakeDowned` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_WorldEvents.cs | `Patch_Killed` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_WorldEvents.cs | `Patch_Married` | `MarriageCeremonyUtility.Married` | postfix | deep hooks (`WorldReactions.Wedding`) | 1.6 and 1.7 |
| Patches/Patch_WorldEvents.cs | `Patch_Birth` | `PregnancyUtility.ApplyBirthOutcome` | postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_WorldEvents.cs | `Patch_CaravanHome` | `CaravanEnterMapUtility.Enter` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Patches/Patch_WorldEvents.cs | `Patch_Breakdown` | `MentalStateHandler.TryStartMentalState` | postfix | deep hooks (`WorldReactions.Breakdown`) | 1.6 and 1.7 |
| Peoples/ConsoleRadio.cs | `Patch_ConsoleRadio` | `Faction.CommFloatMenuOption` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events/PeopleTrust.cs | `Patch_TrustTermsPawn` | `Pawn.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events/PeopleTrust.cs | `Patch_TrustTermsTown` | `Settlement.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events/PeopleTrust.cs | `Patch_TrustRedInk` | `IncidentWorker_TraderCaravanArrival.FactionCanBeGroupSource` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events10/PeopleEvents10.cs | `Patch_SeasonPrices` | `Tradeable.GetPriceFor` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events2/ArchiveTrust.cs | `Patch_ArchiveSold` | `ThingWithComps.PreTraded` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events2/EnclaveBody.cs | `Patch_EnclaveDefaultCaravans` | `IncidentWorker_TraderCaravanArrival.FactionCanBeGroupSource` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events2/GuildMark.cs | `Patch_GuildMarkLabel` | `ThingWithComps.LabelNoCount (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events3/ThiefTrail.cs | `Patch_ThievesCampMapMade` | `Site.PostMapGenerate` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events5/GraveGarden.cs | `Patch_GardenQuiet` | `MutantUtility.CanResurrectAsShambler` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events6/OtherSideContract.cs | `Patch_BannerHired` | `Storyteller.TryFire` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Events6/TideRead.cs | `Patch_TideHold` | `Storyteller.TryFire` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/Events6/TideRead.cs | `Patch_TideTouchesDrone` | `IncidentWorker_PsychicDrone.DoConditionAndLetter` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/Events6/TideRead.cs | `Patch_TideTouchesSoothe` | `IncidentWorker_PsychicSoothe.DoConditionAndLetter` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/Foreign/ForeignPeoples.cs | `Patch_ForeignPeoples` | `PawnGenerator.GenerateNewPawnInternal` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/Magic/PeoplesMagicPatches.cs | `Patch_PeoplesMagicKeptOut` | found at run time: `TM_Calc.HasResourcesForAbility` | prefix | deep hooks | found at run time; stands down: A RimWorld of Magic isn't loaded |
| Peoples/Magic/PeoplesMagicPatches.cs | `Patch_PeoplesMagicKeptOutCheck` | found at run time on `bool` | prefix | deep hooks | found at run time; stands down: A RimWorld of Magic isn't loaded |
| Peoples/Magic/PeoplesMagicPatches.cs | `Patch_PeoplesMagicPeaceCast` | found at run time: `AbilityCastSafety.IsAutomaticCast` | postfix | deep hooks | found at run time; stands down: A RimWorld of Magic (Continued)'s check of its own automatic casts isn't there (the original mod, or 1.6) |
| Peoples/PeopleAgePatches.cs | `Patch_PeopleAgeGiftThing` | `FactionGiftUtility.GiveGiftInternal` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/PeopleAgePatches.cs | `Patch_PeopleAgeGiftTraded` | `FactionGiftUtility.GiveGift` | prefix, finalizer | deep hooks | 1.6 and 1.7 |
| Peoples/PeopleAgePatches.cs | `Patch_PeopleAgeGiftPods` | `FactionGiftUtility.GiveGift` | prefix, finalizer | deep hooks | 1.6 and 1.7 |
| Peoples/PeopleAgePatches.cs | `Patch_PeopleAgeStock` | `ThingSetMaker_TraderStock.Generate` | prefix, finalizer | deep hooks | 1.6 and 1.7 |
| Peoples/PeopleGifts.cs | `Patch_PeopleGifts` | `PawnGenerator.GenerateNewPawnInternal` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesEPatches.cs | `Patch_GlassHold` | `Storyteller.TryFire` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesEPatches.cs | `Patch_GlassRodStrike` | `WeatherEvent_LightningStrike.FireEvent` | prefix, finalizer | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesEPatches.cs | `Patch_GlassRodExplosion` | `GenExplosion.DoExplosion` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| Peoples/PeoplesEPatches.cs | `Patch_MossFelled` | `Plant.PlantCollected` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesFPatches.cs | `Patch_LineMastWarns` | `Storyteller.TryFire` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesFPatches.cs | `Patch_UnionStrikeCaravans` | `IncidentWorker_TraderCaravanArrival.FactionCanBeGroupSource` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesFPatches.cs | `Patch_UnionStrikeVisitors` | `IncidentWorker_VisitorGroup.TryConvertOnePawnToSmallTrader` | prefix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesFPatches.cs | `Patch_UnionStrikeTown` | `Settlement.CanTradeNow (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesFPatches.cs | `Patch_PapersPawnTerms` | `Pawn.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Peoples/PeoplesFPatches.cs | `Patch_PapersTownTerms` | `Settlement.TradePriceImprovementOffsetForPlayer (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Persona/TraitChangePatches.cs | `Patch_TraitChangeDeeds` | `HistoryEventsManager.RecordEvent` | postfix | notes only | 1.6 and 1.7 |
| Persona/TraitGains.cs | `Patch_OtherModsTraitGains` | `TraitSet.GainTrait` | prefix | deep hooks (`TraitGains.Allow`) | 1.6 and 1.7 |
| PlayOut/PlayCook.cs | `Patch_FeastCooked` | `Bill_Production.Notify_IterationCompleted` | postfix | notes only | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackBuilt` | `Frame.CompleteConstruction` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackBuildFailed` | `Frame.FailConstruction` | postfix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackBuildingGone` | `Building.Destroy` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackSown` | `Pawn_RecordsTracker.Increment` | postfix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackBlight` | `Plant.CropBlighted` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackFrost` | `Plant.MakeLeafless` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackMade` | `GenRecipe.PostProcessProduct` | postfix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackBillDone` | `GenRecipe.MakeRecipeProducts` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackSurgery` | `Recipe_Surgery.CheckSurgeryFail` | postfix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackSoldThing` | `ThingWithComps.PreTraded` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackSoldMinified` | `MinifiedThing.PreTraded` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackSoldAnimal` | `Pawn.PreTraded` | prefix | deep hooks | 1.6 and 1.7 |
| Setbacks/SetbackHooks.cs | `Patch_SetbackMeal` | `Thing.Ingested` | postfix | deep hooks | 1.6 and 1.7 |
| Social/BanishPatches.cs | `Patch_BanishFightNoted` | `Pawn_InteractionsTracker.StartSocialFight` | postfix | deep hooks | 1.6 and 1.7 |
| Social/BanishPatches.cs | `Patch_BanishRaidJoin` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | deep hooks | 1.6 and 1.7 |
| Social/BanishPatches.cs | `Patch_BanishRaidLetter` | `IncidentWorker_RaidEnemy.GetLetterText` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Bonds.cs | `Patch_BondsMemory` | `MemoryThoughtHandler.TryGainMemory` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Bonds.cs | `Patch_BondsCouple` | `Pawn_RelationsTracker.AddDirectRelation` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Chemistry.cs | `Patch_Chemistry` | `MemoryThoughtHandler.TryGainMemory` | prefix | deep hooks | 1.6 and 1.7 |
| Social/Family.cs | `Patch_FamilyDied` | `Pawn.Kill` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Social/FamilyLife.cs | `Patch_FamilyCouple` | `Pawn_RelationsTracker.AddDirectRelation` | postfix | deep hooks | 1.6 and 1.7 |
| Social/FamilyLife.cs | `Patch_FamilyProposal` | `InteractionWorker_MarriageProposal.Interacted` | postfix | deep hooks | 1.6 and 1.7 |
| Social/FamilyLife.cs | `Patch_FamilyMiscarried` | `Hediff_Pregnant.Miscarry` | postfix | deep hooks | 1.6 and 1.7 |
| Social/FamilyLife.cs | `Patch_FamilyBabyNames` | `Dialog_NamePawn.(constructor)` | prefix | deep hooks | 1.6 and 1.7 |
| Social/FamilyLife.cs | `Patch_FamilyBirthday` | `Pawn_AgeTracker.BirthdayBiological` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Gossip/DeedPatches.cs | `Patch_DeedMemory` | `MemoryThoughtHandler.TryGainMemory` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Gossip/DeedPatches.cs | `Patch_DeedBreak` | `MentalStateHandler.TryStartMentalState` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Social/Gossip/DeedPatches.cs | `Patch_DeedHistory` | `HistoryEventsManager.RecordEvent` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Gossip/DeedPatches.cs | `Patch_DeedSocialFight` | `Pawn_InteractionsTracker.StartSocialFight` | postfix | deep hooks | 1.6 and 1.7 |
| Social/Talk/TalkPatches.cs | `Patch_TalkBuilt` | `Frame.CompleteConstruction` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| Social/Talk/TalkPatches.cs | `Patch_TalkTended` | `TendUtility.DoTend` | postfix | deep hooks | 1.6 and 1.7 |
| Story/EventRecord.cs | `Patch_EventRecordFired` | `Storyteller.TryFire` | postfix | deep hooks | 1.6 and 1.7 |
| Story/EventRecord.cs | `Patch_EventRecordLetters` | `LetterStack.ReceiveLetter` | postfix | deep hooks | 1.6 and 1.7 |
| Story/QuestGuard.cs | `Patch_QuestGuard` | `QuestManager.Add` | postfix | deep hooks | 1.6 and 1.7 |
| Story/QuestPlacePatches.cs | `Patch_QuestSlotChoosing` | `NaturalRandomQuestChooser.ChooseNaturalRandomQuest` | prefix, finalizer | notes only | 1.6 and 1.7 |
| Story/QuestPlacePatches.cs | `Patch_QuestSlotAwayWeight` | `NaturalRandomQuestChooser.GetNaturalRandomSelectionWeight` | postfix | deep hooks | 1.6 and 1.7 |
| Story/QuestPlacePatches.cs | `Patch_QuestIncidentAway` | `IncidentWorker.BaseChanceThisGame (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| Story/QuestPlacePatches.cs | `Patch_WorkSitesAway` | `StorytellerComp_WorkSite.MakeIntervalIncidents` | postfix | deep hooks | 1.6 and 1.7 |
| Story/QuestPlacePatches.cs | `Patch_QuestSitesNearer` | found at run time on `TileFinder` | prefix, postfix, finalizer | deep hooks | found at run time |
| Story/StoryReasons.cs | `Patch_Story_RaidReasons` | `IncidentWorker_RaidEnemy.TryResolveRaidFaction` | prefix | deep hooks | 1.6 and 1.7 |
| Storylines/StorylineRelic.cs | `Patch_StorylineRelicCamp` | `Site.PostMapGenerate` | postfix | deep hooks | 1.6 and 1.7 |
| Storylines/Storylines.cs | `Patch_StorylineNoTrade` | `IncidentWorker_TraderCaravanArrival.FactionCanBeGroupSource` | postfix | deep hooks | 1.6 and 1.7 |
| Trade/TradeMarket.cs | `Patch_TradeMarketCard` | `TradeUI.DrawTradeableRow` | postfix | deep hooks (`TradeMarket.On`) | 1.6 and 1.7 |
| Trade/TradeScreen.cs | `Patch_TradeSortMenu` | `TransferableUIUtility.OpenSorterChangeFloatMenu` | transpiler | deep hooks | 1.6 and 1.7; soft fallback, reported |
| Trade/TradeScreen.cs | `Patch_TradeRowMark` | `TransferableUIUtility.DoExtraIcons` | postfix | deep hooks (`TradeScreen.MarksOn`) | 1.6 and 1.7 |
| Trade/TradeScreen.cs | `Patch_TradeSilverAfter` | `TradeUI.DrawTradeableRow` | postfix | deep hooks (`TradeScreen.SilverAfterOn`) | 1.6 and 1.7 |
| Trade/TradeScreen.cs | `Patch_TradeFoot` | `Dialog_Trade.FillMainRect` | postfix | deep hooks (`TradeWindow.Takes`) | 1.6 and 1.7 |
| Trade/TradeWindow.cs | `Patch_TradeWindowOpen` | `WindowStack.Add` | prefix | deep hooks (`TradeWindow.Replace`) | 1.6 and 1.7 |
| UI/BarMore.cs | `Patch_BarPutAway` | `MainButtonWorker.Visible (getter)` | postfix | deep hooks (`BarMore.Hide`) | 1.6 and 1.7 |
| UI/BarMore.cs | `Patch_BarPutAwayOwn` | found at run time on `MainButtonWorker` | postfix | deep hooks (`BarMore.Hide`) | found at run time |
| UI/BarMore.cs | `Patch_BarRightClick` | `MainButtonWorker.DoButton` | prefix | deep hooks (`BarMore.On`) | 1.6 and 1.7 |
| UI/ColonistCard/ColonistCardEntry.cs | `Patch_ColonistCardBarClick` | `ColonistBarColonistDrawer.HandleClicks` | prefix | deep hooks | 1.6 and 1.7 |
| UI/ColonistCard/ColonistCardEntry.cs | `Patch_ColonistCardPaneButton` | `MainTabWindow_Inspect.DoInspectPaneButtons` | postfix | deep hooks | 1.6 and 1.7 |
| UI/EventCards/EventCards.cs | `Patch_EventCardPlainLetter` | `ChoiceLetter.OpenLetter` | prefix | deep hooks | 1.6 and 1.7 |
| UI/Faces/FaceEngine.cs | `Patch_FaceEngineDirty` | `PortraitsCache.SetDirty` | postfix | notes only | 1.6 and 1.7 |
| UI/Faces/FaceEngineSplit.cs | `Patch_FaceHeadOnlyPreDraw` | `PawnRenderTree.ParallelPreDraw` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| UI/Faces/FaceEngineSplit.cs | `Patch_FaceHeadOnlyDraw` | `PawnRenderTree.Draw` | prefix | Rimfolk's own state | 1.6 and 1.7 |
| UI/Faces/FaceEngineSplit.cs | `Patch_FaceEngineRedrawn` | found at run time on `PortraitsCache` | postfix | notes only | found at run time; Prepare checks the game's method: failed when it isn't there |
| UI/Faces/InspectPortrait.cs | `Patch_InspectPortrait` | `MainTabWindow_Inspect.ExtraOnGUI` | postfix | deep hooks | 1.6 and 1.7 |
| UI/Faces/StartingPortraits.cs | `Patch_StartingPortraitArea` | `StartingPawnUtility.DrawPortraitArea` | postfix | deep hooks | 1.6 and 1.7 |
| UI/Faces/StartingPortraits.cs | `Patch_StartingPortraitPanel` | `WindowStack.WindowStackOnGUI` | prefix, postfix | deep hooks (`StartingPortraits.On`) | 1.6 and 1.7 |
| UI/WorldEventsCorner.cs | `Patch_WorldEventsCorner` | `LetterStack.LettersOnGUI` | postfix | deep hooks (`WorldEventsCorner.On`) | 1.6 and 1.7 |
| Visitors/GravshipLanding.cs | `Patch_GravshipLanded` | `Scenario.PostGravshipLanded` | postfix | deep hooks | 1.6 and 1.7 |
| Visitors/IdleHoursJobs.cs | `Patch_VisitorsIdle` | `ThinkNode_Duty.TryIssueJobPackage` | postfix | deep hooks (`IdleHours.On`) | 1.6 and 1.7 |
| Visitors/KeepOut.cs | `Patch_KeepOutDoors` | `ForbidUtility.IsForbiddenToPass` | postfix | deep hooks | 1.6 and 1.7 |
| Visitors/VisitorHunt.cs | `Patch_HuntedBeastHolds` | `Pawn_MindState.StartManhunterBecauseOfPawnAction` | prefix | deep hooks | 1.6 and 1.7 |
| Visitors/VisitorTradeGuests.cs | `Patch_VisitorsShop` | `ThinkNode_Duty.TryIssueJobPackage` | postfix | deep hooks (`VisitorTrade.GuestsOn`) | 1.6 and 1.7; stands down: RimMarket isn't loaded |
| Visitors/WeatherDress.cs | `Patch_ArrivalDress` | `GenSpawn.Spawn` | prefix | deep hooks | 1.6 and 1.7 |
| Visitors/WeatherDress.cs | `Patch_WeatherLeaveWords` | `TransitionAction_Message.DoAction` | prefix | deep hooks | 1.6 and 1.7 |
| Weapons/StorageContentsRatings.cs | `Patch_DeepStorageContentsRating` | found at run time: `ITab_DeepStorage_Inventory.DrawThingRow` | prefix, postfix | deep hooks (`WeaponGearTab.On`) | found at run time; stands down: LWM's Deep Storage isn't loaded |
| Weapons/WeaponCardFirst.cs | `Patch_WeaponCardFirst` | `WindowStack.Add` | prefix | deep hooks (`ItemCardFirst.Swapped`) | 1.6 and 1.7 |
| Weapons/WeaponCardFirst.cs | `Patch_WeaponCardFirstInside` | `Dialog_InfoCard.DoWindowContents` | prefix, finalizer | notes only | 1.6 and 1.7 |
| Weapons/WeaponGearTab.cs | `Patch_WeaponGearRow` | `ITab_Pawn_Gear.DrawThingRow` | prefix, postfix | deep hooks (`WeaponGearTab.On`) | 1.6 and 1.7 |
| Weapons/WeaponGearTab.cs | `Patch_WeaponNiceInventoryRow` | found at run time | prefix, postfix | deep hooks (`WeaponGearTab.On`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Weapons/WeaponGearTab.cs | `Patch_WeaponNiceInventoryCell` | found at run time | prefix, postfix | deep hooks (`WeaponGearTab.On`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Weapons/WeaponGizmo.cs | `Patch_WeaponCardGizmo` | `ThingWithComps.GetGizmos` | postfix | deep hooks | 1.6 and 1.7 |
| Weapons/WeaponInfoCard.cs | `Patch_WeaponInfoCardStats` | `ThingDef.SpecialDisplayStats` | postfix | deep hooks (`WeaponInfoCard.On`) | 1.6 and 1.7 |
| Weapons/WeaponInfoCard.cs | `Patch_WeaponInfoCardButton` | `Dialog_InfoCard.DoWindowContents` | postfix | deep hooks (`WeaponInfoCard.On`) | 1.6 and 1.7 |
| Weapons/WeaponNiceTab.cs | `Patch_WeaponNiceSuggestedPlace` | found at run time on `Pawn` | postfix | deep hooks (`WeaponNiceTab.Place`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Weapons/WeaponNiceTab.cs | `Patch_WeaponNiceSuggestedDraw` | found at run time | postfix | deep hooks (`WeaponNiceTab.Draw`) | found at run time; stands down: Nice Inventory Tab isn't loaded |
| Weapons/WeaponPickBook.cs | `Patch_WeaponRaidSeen` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | notes only | 1.6 and 1.7 |
| Weapons/WeaponPickUi.cs | `Patch_WeaponPickGearTab` | `ITab_Pawn_Gear.TryDrawComfyTemperatureRange` | postfix | deep hooks (`WeaponPickGearTab.On`) | 1.6 and 1.7 |
| Weather/AfterStorm.cs | `Patch_AfterStorm_TryExecute` | `IncidentWorker.TryExecute` | postfix | deep hooks | 1.6 and 1.7 |
| Weather/WeatherDynamics.cs | `Patch_WeatherChoice` | `WeatherDecider.CurrentWeatherCommonality` | postfix | deep hooks (`WeatherDynamics.ChoiceOn`) | 1.6 and 1.7 |
| Weather/WeatherDynamics.cs | `Patch_WeatherForecastHeld` | `WeatherDecider.ChooseNextWeather` | prefix | deep hooks (`WeatherDynamics.ForecastOn`) | 1.6 and 1.7 |
| Weather/WeatherDynamics.cs | `Patch_WeatherStarted` | `WeatherDecider.StartNextWeather` | postfix | deep hooks | 1.6 and 1.7 |
| Weather/WeatherDynamics.cs | `Patch_WeatherTemperature` | `GameConditionManager.AggregateTemperatureOffset` | postfix | deep hooks | 1.6 and 1.7 |
| World/ColonistMemory.cs | `Patch_ColonistMemoryDied` | `Faction.Notify_MemberDied` | prefix, postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/ColonistMemory.cs | `Patch_ColonistMemoryHarvest` | `ThoughtUtility.GiveThoughtsForPawnOrganHarvested` | postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/ColonistMemory.cs | `Patch_ColonistMemoryTrade` | `FactionUtility.CanTradeWith` | postfix | deep hooks | 1.6 and 1.7 |
| World/HeardPlaces.cs | `Patch_HeardPlacesWorld` | `WorldInterface.WorldInterfaceOnGUI` | postfix | deep hooks | 1.6 and 1.7 |
| World/KinMemory.cs | `Patch_KinTended` | `TendUtility.DoTend` | postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/KinMemory.cs | `Patch_KinFreed` | `GenGuest.PrisonerRelease` | prefix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryGoodwill` | `Faction.TryAffectGoodwillWith` | postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryDamageBy` | `Faction.Notify_MemberTookDamage` | prefix, finalizer | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryCapturedBy` | `Pawn_GuestTracker.CapturedBy` | prefix, finalizer | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryArrestedBy` | `Pawn.CheckAcceptArrest` | prefix, finalizer | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryExited` | `Faction.Notify_MemberExitedMap` | prefix, finalizer | notes only | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryDied` | `Faction.Notify_MemberDied` | prefix, postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryRaid` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryQuest` | `Quest.End` | prefix, postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_FactionMemory.cs | `Patch_MemoryTraded` | `Faction.Notify_PlayerTraded` | postfix | deep hooks (`MemoryHooks.Listening`) | 1.6 and 1.7 |
| World/Patch_WorldSituations.cs | `Patch_WS_IncidentChance` | `IncidentWorker.BaseChanceThisGame (getter)` | postfix | deep hooks | 1.6 and 1.7 |
| World/Patch_WorldSituations.cs | `Patch_WS_RaidPoints` | `IncidentWorker_Raid.AdjustedRaidPoints` | postfix | deep hooks | 1.6 and 1.7 |
| World/Patch_WorldSituations.cs | `Patch_WS_RaidFaction` | `IncidentWorker_RaidEnemy.TryResolveRaidFaction` | prefix | deep hooks | 1.6 and 1.7 |
| World/Patch_WorldSituations.cs | `Patch_WS_WarlordJoins` | `IncidentWorker_Raid.PostProcessSpawnedPawns` | postfix | deep hooks | 1.6 and 1.7 |
| World/Patch_WorldSituations.cs | `Patch_WS_RaidLetter` | `IncidentWorker_RaidEnemy.GetLetterText` | postfix | deep hooks | 1.6 and 1.7 |
| World/Region/FortuneShows.cs | `Patch_FortuneShowsGroup` | `IncidentWorker_NeutralGroup.SpawnPawns` | postfix | deep hooks | 1.6 and 1.7 |
| World/Region/HamletPatches.cs | `Patch_HamletCaravanLine` | `Caravan.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| World/Region/HamletPatches.cs | `Patch_HamletFight` | `CaravanIncidentUtility.SetupCaravanAttackMap` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| World/Region/RaidersCampTerms.cs | `Patch_RaidersCampMapMade` | `Site.PostMapGenerate` | postfix | deep hooks | 1.6 and 1.7 |
| World/Region/RaidersCampTerms.cs | `Patch_RaidersCampMapGone` | `Site.Notify_MyMapAboutToBeRemoved` | prefix | deep hooks | 1.6 and 1.7 |
| World/Region/RegionPrices.cs | `Patch_SeasonPriceWhy` | `Tradeable.GetPriceTooltip` | postfix | deep hooks | 1.6 and 1.7 |
| World/Region/RegionStock.cs | `Patch_RegionStock` | `Settlement_TraderTracker.RegenerateStock` | postfix | deep hooks (`RegionStock.On`) | 1.6 and 1.7 |
| World/Region/RiseFallPatches.cs | `Patch_RiseFallDefeated` | `SettlementDefeatUtility.CheckDefeated` | prefix, postfix | deep hooks | 1.6 and 1.7 |
| World/Region/RiseFallPatches.cs | `Patch_RiseFallRuinInspect` | `AbandonedSettlement.GetInspectString` | postfix | deep hooks | 1.6 and 1.7 |
| World/Region/RiseFallPatches.cs | `Patch_RiseFallCaravans` | `IncidentWorker_TraderCaravanArrival.TryResolveParmsGeneral` | prefix | deep hooks | 1.6 and 1.7 |
| World/Region/SmallTowns.cs | `Patch_SmallTownMap` | `SymbolStack.Push` | prefix | deep hooks (`SmallTowns.On`) | 1.6 and 1.7 |
| World/Region/TradingPostPatches.cs | `Patch_TradingPostRazed` | `SettlementDefeatUtility.CheckDefeated` | prefix, postfix | deep hooks | 1.6 and 1.7 |
