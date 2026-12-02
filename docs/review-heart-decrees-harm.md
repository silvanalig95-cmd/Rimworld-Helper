# Review of the heart, the decrees and harm (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement"; and their standing request of
28 November 2026: "regularly reviewing what you have already added to the games ... testing whether everything works
properly as intended, whether it actually has also impacts on the game and it's not just flavor, whether ... existing
content ... can be just further enhanced." Three systems never reviewed as a whole: the heart (`Heart/`: strain and its
bands, feelings, days off, the worn-out day, the good side and its releases, the mood board, the meters), the decrees
(`Decrees/`, `UI/DecreePanel.cs`, 45 decrees) and harm (`Harm/`: the shared budget, its kinds, the stories of hurt). The
player's own report that started it: on 28 November a colonist sat at strain 100 for days with no break, because hostile
drones far off counted as danger (fixed in 0.343.0, `Lean/MapFacts.cs`). Decrees are already many ("too many makes it
confusing"), so none were added.

The fixed rules are kept by `Tools/Tests/ReviewHeartDecreesHarmTests.cs`.

## How it was read

- **The heart**: every way strain is built and eased in `HeartLogic.Strain` (the sources and their daily caps, the weight
  and what holds, rest, the good things, the spread), each feeling that wears (fear, grief, dread, despair, worry), and
  every way out of a high strain (rest and sleep, the bad afternoon from 55, the worn-out day from 85, the day off the
  player gives from 30), with what blocks each; then what is not saved and how it is worked out again after a load.
- **The decrees**: each decree's words (its card's lines, its description) against what it really does (its hediff's
  numbers, the fields its code reads, `DecreeWork`, its reactions), every field of `DecreeDef` read somewhere in the code,
  which decrees can run together (`DecreeMath.Apart` and the two forms of one idea), and what the card shows.
- **Harm**: every kind of the shared budget used in the code and switched by its own system, every fight or wound a
  Rimfolk system gives (`Harm.Injure`, `Ail`, `Fight`, `Note`, and the game's social fight and damage started outside
  them), the decrees' hurts named on their cards, and the budget's numbers against its notes.
- **The player's newest save** (Eastern Menistan, 29 November 2026, day 25, five colonists): the heart's tracker, the
  decrees in force and the harm book, read with a script and checked against the rules (below, "The save").

## Fixed

Most serious first.

1. **A downing weighed again on every load** (`Heart/HeartLogic.cs`, `HeartFelt.Downed`). Whether someone was already down
   at the last look is not saved, so after a load anyone lying down (in a sickbed, under anaesthetic, kept down by a wound)
   was taken for newly downed and their weight grew by a downing's (22) each time: eight loads took it from 22 to 76, the
   most the weights hold strain at, and rest could not take strain below it. Now the first look after a load notes a
   downing under way (`HeartLogic.Peek`), and the downing weighs once, when it begins (`HeartFeltMath.NewDowning`).
2. **A long downing kept strain at the top** (`HeartLogic.Strain`, `FeelingWorker_Fear`). Being downed built strain every
   hour for as long as they lay down (its daily cap, 8 a day), and nobody down was ever calm, so awake in a bed it eased
   only in sleep: someone kept down for days by a spine or both legs reached the top of strain and stayed there, with no
   worn-out day or day off possible while down. Now being downed builds strain for the first day of a downing
   (`HeartFeltMath.DownedShockHours`, 24), the fear of lying helpless too, and lying down in a bed, safe and in little pain,
   is calm (`HeartFeltMath.Calm`): ten days down in a bed, from no strain, ended at 80 before and ends near nothing now.
   The weight of the downing (and the pain, which counts on its own) still holds strain up for its days.
3. **Time off left in the timetable when a heart was let go** (`Heart/HeartTracker.cs`, `Prune`, `Forget`). The hourly
   clean-up drops the heart of anyone arrested, gone or dead; a day off or a bad afternoon under way was dropped with it,
   and the hours it had turned to recreation stayed so: an arrested colonist let out again, or one who came back, kept
   them for good. Now their time off ends quietly first and the hours go back (while the game saves, it waits for the
   hour, as a pawn's timetable is the pawn's).
4. **Contradictory decrees ran together** (`Decrees/DecreeMath.cs`, `Apart`). A feast day could be declared with a fast,
   rationing or famine bread, a fast on top of rationing or famine bread (hunger slowed to under two fifths together, the
   stores lasting near three times as long for a mood), and long hours with days of rest or festival days. Now these never
   run together, as festival days and a feast day, quiet hours and days of rest, and on guard and a curfew already didn't.
   A rule in the test: no two decrees that change hunger run together.
5. **A decree's hediff stayed on someone no longer the colony's** (`Decrees/Decrees.cs`, `SyncHediffs`). It is put on and
   taken off the colony's free colonists only, so a colonist arrested (and held) under a fast, long hours or the drills
   kept its hunger, tiredness or slower work for good. Now anyone on the maps or in caravans who isn't one of the colony's
   free people has no decree's hediff.
6. **Dread of a fight that will never come** (`HeartMapContext.Dread`). A fight a people promised was dreaded until its
   day even after that people made peace with the colony or was gone, though it never comes then (`RaidsDue` drops it).
   Now only a fight from a people still hostile is dreaded.

## Fairer and clearer

| Where | Before | Now |
|---|---|---|
| A day off cut short (`HeartTimeOff.End`, `HeartCountMath.LastDayOffAfterCut`) | a raid an hour into it cost the whole five days' wait for the next | cut short by danger or by their being downed, it counts toward the wait only as far as it ran (an hour of it, five hours' wait), never longer than before; the message says when the next can be given, and the button's description says so. The player's own word, leaving the map or a break still cost the whole wait (so ending and giving it again can't be used for its ease) |
| Every decree's card (`UI/DecreePanel.cs`, `ApartLine`) | which decrees it can't run with was learnt only by trying, from the refusal | each card names them ("Doesn't run at the same time as festival days and a fast."), those this game lists |
| A curfew's card | "the nervous like it" | the volatile love it and the nervous like it, ascetics and night owls don't mind, as its reactions have it |
| A quarantine's and rest when ill's cards | "the sickly like it" | the sickly love it (and the volatile like a quarantine), as their reactions have it |
| Festival days, days of rest, holy days, militia drills, a feast day, one ideoligion for the colony | what declaring it sets going on the map (the festival, the free afternoon, the prayers, the first muster, the feast, the speech) only in the description's tooltip | on the card, with the setting it needs ("Answers play out on the map") |
| The harm budget's notes (`HarmBudgetMath`, `Harm`, `HarmBook`) | said a kind just come weighs 0.4 of its rate and has it back over fifteen days | say what the numbers are: a quarter, back over thirty days (two quadrums), the budget's memory kept as long |

## Quiet Wonders on the heart's moments

`Heart/QWHeart.cs`, with Quiet Wonders' own effects (its soft glow and its sparkle, the ones the people's moments use) and
the game's own sign as the fallback when it is off or nothing showed, only on the map in view and a handful at a time:

- **A day off begins**: a soft warm light round them and a sparkle rising (else the game's sign of rest).
- **A worn-out day that ran its course** (they feel lighter): the same light, two sparkles (else the sign of rest).
- **The good side's kind word**: a few rose sparkles over the one who hears it (else the game's heart).

The good side's inspiration already showed (`QWPeople.Inspired`). The decrees' gatherings are the play-out engine's (the
festival, the prayers, the muster, the feast), shown with the play-outs.

## The save

Eastern Menistan, day 25 (tick 1,526,071), five colonists:

- **The heart**: strain 44, 48, 0, 0 and 0. The two strained had built it mostly in fighting lately (16 and 21 of their
  recent build, one of them 4 today), had each had a day off three days before and one a bad afternoon a day before
  (what those eased is on their record), and their weights had lifted (3 left from being hurt, past its days). Nothing
  stuck: a day ago they stood at 48 and 50. The good side stands at 0 to 3 for all five, as an average colony's does in the
  balance simulator (`docs/balance-report.md`: steady 4% of the time, never in good heart): a well-run colony's reward,
  left as it is. One colonist has lacked belonging 101 hours (strain from it within its own daily cap).
- **The decrees**: open gates and one ideoligion for the colony in force, for 7 and 15 days as their defs say; the four
  that ended wait 70% of their own rest, as the player asked on 12 November; the hediff of open gates on each colonist;
  the threats remembered within the fortnight. All as the rules have them.
- **Harm**: the harm book empty. With no Rimfolk-made hurt in the last thirty days, nothing is kept; the shared budget is
  0.465 hurts a colonist-year at 100% (the kinds built before it), so about one was to be expected for five colonists over
  25 days. The everyday ailments that came (insect bites, a limp, a stomach bug, a migraine, a cough) are the ailments'
  own system, outside the shared cap and kept at the game's rate (`docs/harm-review-proposals.md`, 3.2); the ailments of
  the land and the work go through it.

## Checked and found sound

- **Strain comes down**: every source has its daily cap and the day's cap for everything (25); the weights hold strain at
  76 at most and lift over days; feelings wear within their own caps; someone close worn down never takes anyone past 45.
  The ways out of a high strain each have their own waits and safety rules (danger, enough hands, nobody left uncared for),
  and danger now leaves out hostiles that keep away (0.343.0).
- **The worn-out day** ends after 6 to 12 hours, early when danger comes or a doctor is needed, and eases 40 (20 when cut
  short); the bad afternoon eases 30% of strain; the day off 12 at its end and faster rest all day.
- **Every decree's numbers match its words**: each hediff's work, hunger, rest, learning, healing, trade and social numbers,
  the fields read by the code (the tithe's, the alms' and the aid's take and goodwill, the curfew's hours from ten to six,
  the lamps from eleven to five, the work song's recreation, the quarantine's contagion and visitors, the market day's
  traders, the daily marks), the strain a day for those who resent a decree (named on its card), and its hurts (named on
  its card before it is declared, `Harm.DecreeLine`). Every field of `DecreeDef` is read somewhere.
- **The decree's own frame**: a repeat's resentment and unrest, forcing through a rest, the rest shortened when a decree is
  needed and wanted, an older save's decree of one idea carried on as the form listed now, petitions lapsing.
- **Harm**: every kind of the budget is used in the code; every kind's system has its switch, or is always in the game by
  design (the decrees, the dangers on the map, the hail, the peoples); every fight a Rimfolk system starts between the
  colony's people goes through `Harm.Fight` or the cap and `Harm.Note` (the rest are between outsiders, or an answer the
  player chose with its risk named); nothing hurts twice within three days (the shared cap); a wound shows as the game
  shows a hit.

## Looked at and left

- **The worn-out day and the bad afternoon need two others able to work** (`Episodes.Blocked`, `HeartTimeOff.Unsafe`): in a
  colony of one or two, only the day off (which needs one other) and rest bring strain down. Kept: the colony's hands
  come first, and the day off is the player's to give.
- **The good side rarely shows in an average colony** (steady 4% of the time in the simulator, 0 to 3 in the save): it is
  meant as a well-run colony's reward, filled by friends, purpose and deeds, and spent by hardship first.
- **Chronic pain** builds strain within its own cap (6 a day) and fear: what it feels like to live with it, eased by rest
  and the doctor's care.
- **The heart's advice** may put a decree the colony can't use now (days of mourning with nobody grieving) among its two:
  shown greyed with why, so left.
- **No decree added**, as the player asked.
