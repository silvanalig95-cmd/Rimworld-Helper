# Performance, a second review (2 December 2026)

The first performance review (RPF, released as 0.360.0; its notes are the kept part of `docs/perf-audit.md`) was done while
content round 10 was being built. Since then content rounds 11 and 12 and a dozen reviews added hundreds of council
questions, events, camps, world events, missions and pieces of the colonists' lives, each with conditions the game asks as
it runs. The player runs about 300 mods. This review looked at whether what was added brought back what the first review
removed, and fixed what it found. Bug fixes and performance only; nothing of the game's rules or the saves changed.

## How it was measured

`Tools/perf_audit.py` (the first review's static audit) was run on the first review's release and on today's code, then
taught what the new content's checks look like (below) and run again before and after the fixes. Units are the audit's
rough units of work an in-game hour in a large colony (20 colonists, speed 3); they rank, they don't time.

| Run | Entry points | Units an hour |
|---|---|---|
| The first review's own "after" (its page) | 1,545 | 1,699,346,250 |
| Its script on the code of its release (b4a31bb5) | 1,545 | 1,706,504,651 |
| Its script on today's code (rounds 11 and 12, the reviews since) | 1,578 | 1,729,641,010 |
| The taught script on today's code, before the fixes ("Before") | 1,581 | 1,747,403,172 |
| The taught script, after the fixes ("After") | 1,581 | 1,746,884,115 |

With the same script, today's code reads 23 million units (1.4%) more than the first review's release. More than all of
that is two things the audit over-reads: the round 10 quests' work givers taken at the full rate of every work search (20.5
million; their `ShouldSkip` leaves them out except while their quest needs them, so this is a false alarm the audit now
reads right: 2 million) and the calendar's hour (4.2 million more: the rite the council chose to keep a day with is
watched only while one is chosen, which the audit reads as always). No new code runs every tick or every frame beyond
two small pieces, both cheap: the round 10 quests' marked ground (`R10QAreaOverlay`, a loop over the open quests) and the
portrait library's frame (`PortraitKeeper.GameComponentUpdate` into `PortraitStore.Pump`, once a frame at most, nothing to do
when nothing is waiting). The first review's fixes are all in place (Quiet Wonders' brief effects out of view, its direct
spawn, the sweep's `Unseen`, the direct getters, the camp dialog, the defense and base overlays).

What did grow is how much a few passes do on the one tick they run. The new content's conditions sit behind clocks that
were already there: the council's ask (every question tried in turn when one is due, or the timely ones each hour), the
storyteller's draw and Rimfolk's own timer (every event of the category asked whether it can come, about twice a day), the
wishes' hourly triggers and roll, the stories' daily start, the dreams on waking, the missions every 250 ticks and the camps'
hours. The council now has 379 questions and Rimfolk 665 events. Each question's way of finding its people, and each event's,
went through the colony's free colonists and asked the game whether each one was only lodging for a quest
(`IsQuestLodger`, which in the game's code goes through the quests under way for parts that name the pawn), and each
question's roles asked it again of every colonist. In one draw or one ask that came to many thousands of the game's quest
checks for the same twenty people, all on one tick.

The gods' will (`Gods/GodWill.cs`) was read for the same reason and needs nothing: it is worked out at most once an hour for
each god at each home and kept (`GodWill.Of`), and every doing reads the kept answer.

## What the audit was taught (Tools/perf_audit.py)

- Each list of the mod's defs is as long as its `Defs` folder makes it (`count_defs`, `known_def_counts`, `MOD_DEFS`): a loop
  over `DefDatabase<DilemmaDef>` goes over 379 questions, over the wishes 164, the dreams 315, the encounters 303; every list
  of the mod's own defs counted 60 before. One of the game's kinds counts the larger of the mod's own and its bucket (the
  mod's 665 events beside the game's).
- The workers a loop over defs calls are followed: `DefDatabase<X>.AllDefsListForReading` and `GetNamed` now have a type, a
  local list made from one (`var pool = DefDatabase<DilemmaDef>...ToList()`) counts as that list (`origin`), and a call's
  arguments are left out however deep (`flat_calls`) so a lambda's `=>` or `<=` no longer reads as a generic's brackets.
  Before, `def.Worker.TryCast(map, out ctx)` in the council's ask was out of its sight, and so were the camps' own hours and
  their 250-tick step.
- A work giver that overrides `ShouldSkip` is looked at only while it lets it (a tenth of the searches, `WORK_SKIPPED`).
- The base of Rimfolk's events is asked once for each of its events each time the storyteller or Rimfolk's own timer draws
  (`EVENT_DRAWS`, about twice a day), not twice an hour in all.
- The game's quest-lodger check is a kind of work of its own ("quest scan").
- An answer worked out once for the moment and shared (`SameMoment`) counts as such.
- A new table, "The longest single runs", ranks the clock's passes by the work of one run: all of it happens on one tick, so
  a large one is a stutter however seldom it comes. Its top entries are mostly what the audit cannot tell is rare inside a
  pass (the region's trading posts reckoned as 144 when a home has two or three; a day kept as if every hour kept one), so
  they are where a profiler should look first, not proof of waste.

## What was changed (behaviour kept)

1. **The colony's people at home, worked out once a moment and shared** (`Lean/MapFacts.cs:337` `ResidentsOf`, `:343`
   `PeopleOf`, `:350` `QuestLodger`; the rule `Lean/MapFactsMath.cs:32` `SameMoment`). The free colonists less the quest
   lodgers, and of those the ones with an inner life, are worked out the first time they are asked in a tick and a frame
   (the game's own count of frames, `RealTime.frameCount`, which can be read while a game loads on another thread), and again
   at once when someone joins or leaves; every caller gets its own copy, in the game's order, to keep or change as before.
   Read from there:
   - Rimfolk's events' colonists (`Happenings/IncidentWorker_Happening.cs:186`, `Colonists`, called from 422 places: each
     event's gates and most of their checks), so a draw asks the game's quest check twenty times instead of twenty for each
     event and again for each check that asks.
   - The council's questions' own way of finding their people (`Dilemmas/Dilemmas.cs:416`, most of the 379 questions) and
     49 other colonist lists of the questions and the checks that ran the same filter (the colonists less the lodgers, and
     whatever the question adds), by `MapFacts.ResidentsOf(map)`.
   - The questions' roles (`Dilemmas/Dilemmas.cs:236`, `DilemmaRole.Allows`, asked of every colonist for each question):
     a free colonist at home is a lodger when the shared list leaves them out; anyone else is asked of the game as before.

   The audit's per-call reading of one event's check (`IncidentWorker_Happening.CanFireNowSub`): 6,351 units with 89 of
   them the game's quest checks, now 6,258 with none; its gates 110, now 47. In plain counts: a draw could make up to some
   13,000 to 30,000 quest checks (twenty for each of the 665 events whose season, settings and mods let it be asked, more
   where an event's own check asked again), the council's full ask some 15,000 (twenty for each question and as many for its
   roles); now twenty a moment and those of the few checks that ask the game themselves.

   What can't be exactly the same: within one tick and one frame, a colonist who becomes a quest lodger (or loses their inner
   life) without anyone joining or leaving is seen the next frame. Nothing in Rimfolk changes that and then asks again in the
   same frame. For no map, the events' colonists are an empty list where the game's list threw before; every caller passes a
   map.

2. **The rich ground looked for within reach of the fields** (`Dilemmas/DilemmaWorkers_Round11Council.cs:142`, `RichStart`,
   round 11's question of the rich ground). It went through every cell of the map to find the rich ones within 70 cells of
   the fields (62,500 on a 250 by 250 map) and worked out the fields' soil again for each of up to forty tries; now it goes
   through the square within reach (19,881 cells at most), row by row as the map's own list does, so the same cell is found,
   and reads the fields' soil once. The audit's reading of the question's check: 42,528 units a run, now 1,414. It runs
   each time the council tries its questions.

3. **The dark doors only in winter** (`Happenings/Round12GapsEvents.cs:336`, round 12's event of lamps for the long nights).
   Its check went through every outer door against every building of the colony's for a light near it, then asked whether it
   was winter; the season is asked first now, so the rest of the year nothing is looked at. It runs each time the
   storyteller draws.

4. **A round 10 quest's marked ground drawn for its stage** (`Missions/R10QQuests.cs:347`, `R10QAreaOverlay`, a bug found on
   the way). The overlay kept the cells it was given while the quest was open, so the shelter's plot, which is marked only
   while the shelter is being built, stayed drawn after it was built; the cells are kept for the stage they were marked for
   now, and asked again when the stage moves on. The same cost each frame.

## Tests

`Tools/Tests/ReviewPerformanceTests.cs` (the first review's tests, extended with `Second`): the moment's rule (never worked
out, the same tick and frame, the next tick, a paused game's next frame, someone joining or leaving); the shared lists handed
out as copies; the events' colonists, the questions' own casting and their roles reading them; no question of the council
filtering the lodgers again for itself; the rich ground's square and its soil read once; the dark doors after the season;
the quest's ground kept by its stage; the audit's new teachings, its table of the longest runs and the def lists' sizes on
the page; a quest's work giver weighed by what its `ShouldSkip` lets through.

## Left as it is, and why

- The longest single runs at the top of the new table (the region's day and hour, the camps' hour and timer, the
  calendar's hour, the council's people's hour): read, and their heavy parts run when something happens (a post closing, a
  camp arriving, a day kept), which the audit can't tell. A profiler in a real save is the way to know.
- The council's full ask still tries every question in turn when one is due (the audit reads it as 3.95 million units a
  run, 4.07 before); what is left in it is each question's own check, and most return at their first cheap test. It comes
  every few days, or once a day while nothing fits.
- About fifty other lists of the colonists still ask the game's quest check for themselves (most over every map's colonists,
  for the decrees, the journal, the colony's pages and others on their own hourly or daily pace); each is one pass of the
  colonists, not a sweep over hundreds of kinds, and was left as it was. The question's context keeps its own lazy list of
  colonists for an answer's effects (`DilemmaContext.Colonists`), so what an answer does is worked out over the colonists
  as they are when it is done.
- The per-frame and per-row entries at the top of the page (the framed windows, the defense planner, the gear tab's
  ratings, the shelves) are the first review's, read then and unchanged since.

## Not tried in the game

Nothing here was seen in a game: the shared colonist lists through a storyteller's draw and the council's ask, a quest
accepted while the game is paused (seen the next frame), the rich ground question on a large map, the lamps event in winter
and out of it, the shelter's plot after it is built. A profiler in a real save (Dubs Performance Analyzer) has the last word
on all of the audit's estimates.
