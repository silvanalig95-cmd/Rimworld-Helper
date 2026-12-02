# Review of the answers' shared effects

Hundreds of council questions, events, camps and world events answer through one library of effects: the `DilemmaEffect_*`
classes that send people somewhere, hand work over and give it back, take goods from the stores or bring them, mark things on
the map, and the play-out frame and the couriers behind them. A bug in one of them shows in every answer that uses it (the
reviews of rounds 12 to 14 found two: `CourierMath.SameVisit`, `ToastDrinks.IsToastDrink`). This review read the library itself
against the game, the most used first, as the reviews of the rounds read their own pieces. The game's API was read from the 1.6
reference assemblies (signatures only) and reasoned about from the game's known behaviour; the player's mods from
`docs/player-mods`.

For each effect it asked: the job it gives (the game's own or Rimfolk's, started forced or queued, and what ends it at once:
drafted, downed, a mental state, away on a caravan, a prisoner, a slave, a child, the work type or the capacity missing); the
target (reachable, not forbidden, spawned, on the same map); a save and load mid-way (what is saved, by reference or deep); a
pawn who dies, leaves or is carried off, or a map that is gone; two answers using the same pawn or the same thing; couriers
(arrival, the goods carried, payment, leaving, a people turned hostile, more trips than the cap, the map lost); bills, blueprints,
zones and areas, designations; work handed over and given back; and the words of the answers that use it against what it does.

Read: `PlayOut/` (the effects, `PlayOuts`, `PlayOutTracker`, `PlayOutLord`, `PlayOutJobs`, `PlayGroups`, `PlayOutGroupJobs`,
`PlayWork`, `PlayCarry`, `PlayCook`, `PlayFire`, `PlaySit`, `PlayDepart`, `PlayMake`, `PlayMarkers`, `PlayDead`, `OnMapThings`,
`OnMapRooms`, the planting, felling and lanterns of `OnMapTimed`), `Couriers/` (`Couriers`, `CourierTracker`, `CourierTrip`,
`CourierStock`, `CourierJobs`), `Dilemmas/AnswerShifts.cs` and `AnswerShiftMath.cs`, the base effects in `Dilemmas/Dilemmas.cs`
(`Hediff`, `Learn`, `MentalState`, `Fight`, `Spawn`, `Consume`, `ReleasePet`, `Goodwill`), `DilemmaChoices.cs` (`Needs`),
`Strangers/StrangerEffects.cs`, `Happenings/HappeningEffects.cs`, `World/Workers_Remembered.cs`, `Integrations/ToastDrinks.cs`,
`VarietyUtil`'s stores, the calendar's rest day, and how an answer applies them (`DilemmaTracker.Resolve`, `PlayOuts.Ordered`).

The fixes are kept by `Tools/Tests/ReviewAnswerEffectsTests.cs`; the review's rules are in `PlayOut/ReviewAnswerEffectsMath.cs`
(`RAEMath`).

## The effects and how many answers use them

Uses in the defs (`Class="ColonyCouncil.DilemmaEffect_..."`), and where the code sets one going itself, the times it does.

| Effect | Defs | Code | What it does |
|---|---|---|---|
| Thought | 3134 | 4 | a memory; a good one waits for what the answer set going (PlayOuts.Hold) |
| Trust | 813 | | trust in the council |
| Learn | 453 | | practice; at a lesson the answer set going, given to those who were there |
| CarryOut | 399 | 44 | an errand: goods from the stores carried out to the visitor, the gate or the camp |
| Visit | 314 | 31 | one colonist goes to someone or somewhere for a while |
| EventGoodwill | 304 | | goodwill with the event's people |
| SendAway | 281 | | the visitor's group sent off the map |
| Consume | 221 | 7 | goods taken from the stores (or by courier or errand to outsiders) |
| Goodwill | 179 | | goodwill with the question's people |
| Lesson | 166 | 14 | a student at a teacher's side, learning |
| Hediff | 140 | | one of Rimfolk's own conditions |
| WorkParty | 126 | 7 | a few people at the colony's own work, the game's jobs |
| Gathering | 100 | 7 | a party at a place |
| Remember | 96 | | the people remember a deed |
| Words | 74 | 4 | a short gathering to hear someone speak |
| Feast | 70 | 5 | a shared meal of the stores' meals, raw food cooked for it first |
| Needs | 63 | | a helper picked, or goods asked for, before the rest |
| Joy | 60 | | recreation |
| Spawn | 53 | 1 | goods for the colony, brought by courier when from outsiders |
| Toast | 52 | 3 | a short gathering, a cup raised |
| Procession | 42 | 4 | a walk out together |
| Vigil | 40 | 5 | a watch kept at a place or a person |
| Bonfire | 38 | | a gathering round a fire, laid for it if there's none |
| Rest | 30 | | the rest of today's work hours off |
| Tie, Join, RaidLater | 26, 24, 20 | | a bond, someone joins, a raid later |
| Made | 19 | 2 | a thing made by someone's hands and handed over |
| HuntParty, Hunt | 18, 5 | 2, 2 | the hunters sent out, game marked |
| Search | 17 | | a search, the find at the finder's feet |
| Goods, Loot, Gift, Paid | 16, 13, 8, 13 | | goods or silver brought (couriers) |
| Felled | 15 | | wood from trees really felled |
| Lanterns, KeepFire, SmudgeFires, Follow | 14, 4, 3, 5 | 2 | things kept on the map for a while (OnMapTimed) |
| Designate | 12 | | the animal marked for hunting or taming |
| Hours | 12 | 1 | a timetable plan for a while (AnswerShifts) |
| SowPatch, Plant | 5, 4 | | a patch of seed, saplings |
| HandOver | 4 | | work handed to another for days (AnswerShifts; three events call it themselves) |
| HaulDead, Rounds, SwapRooms, MarkGround, PlanRoom, BurnFound, BoltDoor, Smash | 5, 4, 2, 2, 1, 1, 1, 1 | 2 | the rest |

The helpers events call themselves: `Couriers.PaySilver` (80 callers), `PlayCarry.Have` (70), `VarietyUtil.InStores` (49),
`Couriers.Loot` (25), `StorytellerEvents.Hand` (24), `Couriers.Deliver` (23), `Couriers.CollectThings` (21), `Couriers.Hand` (18),
`PlayCarry.Take` (17), `VarietyUtil.PaySilver` (17), `VarietyUtil.TakeFromStores` (16), `Couriers.TakeFor` (13), `Couriers.Fetch`
(12), `Couriers.CollectGoals` (12), `PlayOuts.Run` (10), `Couriers.TakeFromStores` (9), `Couriers.Exchange` (9),
`Couriers.TakeFromStoresFor` (8), `AnswerShifts.HandOver` (7 with the effect), `Couriers.BringHome` (6), `Couriers.Sell` (5),
`Couriers.CollectOrder` (5); `OnMapTimed.Instance` for plantings, fellings, lanterns and the rounds' dangers (47).

## Fixed

Most serious first.

1. **A patch of seed wiped the colony's own crop** (`DilemmaEffect_SowPatch`, `DilemmaEffect_Plant.Ground`; three of the five
   answers that sow a patch "just outside the fields"). The patch is the richest two by two cells near the middle of the biggest
   field, and the ground a seed may go in turned away only a tree; since the review of round 11 it took a field set to grow that
   very plant (the bed of healing herbs). The crop the patch sows is the one the colony grows most, so the best cells were the
   biggest field's own: the planter walked into the field and the game's spawn wiped four grown plants of the colony's corn for
   four seedlings of corn, and the little fence went nowhere (it never goes on a field's cells). Now a seed or a sapling never goes
   over a crop someone sowed or a plant of its own kind already growing (wild grass still gives way), and the patch is never in a
   field. The bed of healing herbs still goes into the field made for it.
2. **A work party patching the roofs roofed over a walled yard, a garden or a field** (`PlayWork.MarkRoofs`, the task "patch the
   roofs": four answers, the mending in the dry weather, the patching and the drains, the growers' winter work, the mild day's building).
   Every unroofed cell of any room under 600 cells on the home ground was marked for the game's roof building, up to two hundred:
   a courtyard with walls round it, a walled garden or pen, a greenhouse's open strip over its crops. Now only a gap is patched, a
   room the game still counts as indoors (under a quarter of it open, the game's own line), and never a cell over a field or a
   grower, whose light comes through it.
3. **A work party for the woodpile marked trees to fell while someone at home held felling wrong** (`PlayWork.FellForPile`, the
   task "stack the woodpile": eight answers, among them the year's woodpile day, wood for a long or an early winter, the woodpile
   set as a job for two who quarrel). With no logs lying about, the party marks a tree or two near the colony for felling. It asked
   only whether the one going holds felling wrong, while every other felling of Rimfolk's holds back for anyone at home who does
   (`DilemmaEffect_Felled`, the jungle cut back, the new fields, `R14Events.FellingWrong`). Now it marks none then: the party
   carries in what lies about and fells what the player marked, and no more.
4. **A lesson for a student from outside never happened** (`DilemmaEffect_Lesson`, `PlayOutTracker.TryStartVisit`; the master
   builder at the gate and another people's apprentice, two world events whose answers say the colony's builder goes out to them).
   The one who goes is the student, and a visit by someone not of the colony falls through at once, every time, with at most a word
   that it never came about. Now, when the student is from outside and the teacher one of the colony, the teacher goes out to them
   and teaches them where they are, and the student learns while it lasts (`PlayOut.Learner`, `Teacher`), told as teaching on the
   map and in the colonist's report. A student taken in by the same answer is the colony's by then and goes to their teacher as
   before. The herdmaster's lesson (`Harm/AnimalHurts.cs`) reads the learner the same way.
5. **A feast's answer counted the stores' meals otherwise than the feast serves them** (`DilemmaEffect_Feast.Costs`: 70 answers
   and five feasts of the code's own). The sheet's "the stores hold N" was the resource counter's count of the meals category,
   which counts every piece: sixty pemmican were sixty meals (about three servings), and nutrient paste and baby food counted,
   which a feast never serves. The feast itself counts servings by nutrition of what it serves. The sheet now reads the same count,
   so "not everyone will eat" is foreseen where it will be true.
6. **Work could be handed to someone no longer at home** (`AnswerShifts.HandOver`, the bad batch's cooking, a season excused, the
   work handed over in the heat or the cold and the morning after). The one taking it over was chosen when the question was put;
   gone off on a caravan, carried off or gone over to another people before the answer, the work was still taken from the first and
   given to them, and stopped for days with nobody doing it. The hand-over now goes only to one of the colony alive and at home on
   the map, and the bad batch's answer doesn't promise one that won't happen.

## Looked at and left (sound)

- **How an answer applies its effects.** `PlayOuts.Ordered`: who is picked first (Needs), then what plays out, then the rest, so
  the moods, a risk, the learning, a departure, a pet let go, raw food for the feast and the cups can be held by what was set going;
  each effect on its own, one failing never stopping the others. An answer about someone who has died or left falls away. No def
  lists a visitor sent away before the goods paid to them by errand (checked over the defs: the hand-over would have gone to the
  gate).
- **The play-out frame.** Who may take part (`OurPerson`, `CanTakePart`, `CanJoin`, `Interruptible`, `NeedsPress`): never drafted,
  downed, in a mental state, bleeding, starving, exhausted, in a sickbed, at a forced job or carrying someone, off the map or in a
  lord; babies never, children and slaves as the colony's own. Each job fails on danger, on drafting and need; a gathering ends at
  any danger, a death or weather no gathering survives. A plan's every field is saved (`PlayOut.ExposeData`, the lord's own, a
  feast's bill by reference), and one whose map is gone falls through. A plan that can't happen within its hours falls through with
  its moods unused, as it never happened; an errand that never went takes its goods from the stores all the same (`PlayCarry.Settle`)
  or hands them to the courier waiting (`Couriers.TakeOver`).
- **Visits and lessons.** The visit job follows the one visited, sits at a table across from them (both reachable, the seats
  reserved by nobody, safe for both), or goes to the place; it ends when the other has died, left the map or got up. A lesson's
  learning comes while they work side by side, a visit's talk once they are close.
- **The errand.** One carrier, a stack they may reserve and reach, as much as they can carry, load after load; handed into the
  visitor's or the courier's pack, set down before an animal (and forbidden for a wild one), or loaded on the cart at the gate; on
  danger set down and still the colony's. What is taken (`PlayCarry.Stock`) is never forbidden, never claimed by another's job,
  stored for food and medicine, the plainest medicine and the welcome food first.
- **The feast's cooking** (`PlayCook`). The game's own bill at a stove the colony can reach, a meal recipe the colony has learned
  and the cook can make, one meal a go, the count in batches (one more than needed so the game never calls it finished), the cook
  restricted to it and first on the stove, the game's own job; a visiting cook's meals dropped by the stove; the bill taken off
  when it's over. Its ingredients are the recipe's own default.
- **The bonfire's fire, the lanterns, the saplings, the graves.** Each placed only where the game would let it be built
  (`GenConstruct.CanPlaceBlueprintAt`), never on a zone, an item, a pawn, water or a designation, and taken away or burned down after.
- **Work parties.** The game's own work givers, for work the pawn has and the capacities it needs, by its own `HasJobOnThing` and
  `JobOnThing`, near home, the player's own marks first; the step between jobs queued, cleared when it ends.
- **Hunts and designations.** Only wild game no one has marked for anything else, never a predator, a bonded or venerated animal
  or one likely to turn (but the one head the harm budget allows), only with a hunter who has a hunting weapon.
- **Goods taken and given.** `Consume` greys an answer without enough; raw food and medicine from storage, never forbidden.
  `Spawn`, `Loot`, `Gift`, `Goods` and `Paid` hand over in person when the visitor is at the colony, else a courier carries them in,
  else they are set down the old way.
- **Couriers.** Only a people at peace with the colony; their trip waits for the day, danger and a way in; their goods packed into
  their own packs and the beast's; set down by the mailbag or the gate (or as near as they can get, said so); what they take
  fetched stack by stack, reserved; payment returned for goods the stores no longer hold; a people turned hostile, someone hurt or
  arrested, the map gone or the setting off settle the rest once (`Settle`), and couriers off the map with their packs cleared.
  Every field of a trip is saved; a group lost in loading is noticed on the next turn. Two trips of one answer are one visit only
  within a day (the review of round 14).
- **Work handed over and hours changed** (`AnswerShifts`). Saved with the game; each side put back when the days are up only where
  nobody changed it since; a death ends that side; the timetable plans touch only work, anything and sleep hours, never someone's
  recreation or meditation, and never over another plan; the calendar's rest-day hours go back to what they were first.
- **The rest of today off** (`ColonyCalendar.RestFor`). Today's work hours from now, the industrious keeping theirs unless sent
  to bed, all put back tomorrow (an hour given twice keeps what it was first).
- **Things made and set in a room.** Of the stuff asked for where it may be, the quality from the maker's skill, signed; set in a
  bedroom only when nobody else sleeps there, against a wall, clear of the bed and the door, where the game would build it.

## To watch in the game

These can't be settled without the game, or are rules rather than faults.

- **Two answers promising the same goods.** An errand or a courier takes its goods hours later; until then the stores still show
  them, so a second answer can be given with the same silver. The second then hands over what is left (the stores' "as many as
  there are"). Rare within a few hours of each other.
- **A plan of hours given in the small hours** (`AnswerShiftMath.Hours`). A night at the bench answered between two and five in the
  morning lasts until eleven the next day (its own rule: the next eleven o'clock at least nine hours away), so it takes the rest of
  this night and the whole of the next. A late start answered before dawn sleeps late this morning and the next. And any plan
  answered in the day changes its hours at once: a night at the bench answered at eight sends them to bed until ten first.
- **The woodpile with felling held wrong.** Since fix 3 the party carries in only what lies about and what the player marked; the
  woodpile day's words ("felling what had to be felled") then hold only as far as nothing had to be.
- **A room more than a quarter open** (fix 2). A room whose roof has fallen in over a large part is no longer patched by the party,
  as the game counts it the open air; the player's own roof marks are still built.
- **The courier cap.** More than twelve trips at once settles the oldest waiting the old way, which may be one set for a later day
  (the review of round 14).
- **Taming an animal the game can't tame** (`DilemmaEffect_Designate`). The stranger is drawn wild and of a size; an animal of a
  mod too wild to tame would be marked and never taken. An animal already marked for anything is left as it is.
- **A visitor sent away with their own lord** (`DilemmaEffect_SendAway.Send`). Their group's lord is replaced by one that walks
  them off; one belonging to a quest of the game's would lose its own (Hospitality's guests are left to Hospitality).
- **Goods taken where they lie.** Silver and named goods are taken wherever they lie on the map, not only from storage, while the
  answer checks the stores' count; raw food and medicine only from storage.
- **The feast's raw food.** The answer's raw food is cooked into a meal for each of those asked at most; the rest stays in the
  stores, though the sheet takes all of it (to the colony's good).
- **A bonfire's wood.** With no stack as big as the fire's cost, the one laying it carries the biggest; the fire burns full all the
  same.
- **Things set down near a spot** (`Spawn`, `VarietyUtil.PaySilver`). When the game finds no room near the cell, a stack is lost.

## Each piece

| Piece | Found | Changed |
|---|---|---|
| CarryOut, PlayCarry, PlayGroups (errand) | sound | - |
| Visit, PlayOutTracker, PlayOutJobs, PlaySit, PlayDepart | sound | - |
| SendAway | sound | to watch: a quest's lord |
| Consume, Spawn, Goods, Loot, Gift, Paid | sound | to watch: two answers, goods where they lie, room to set down |
| Lesson | a student from outside never taught | the teacher goes to them (fix 4) |
| WorkParty, PlayWork | the roofs over yards and fields; trees marked against the faith | a gap only (fix 2); no marks then (fix 3) |
| Gathering, Words, Toast, Bonfire, PlayOutLord, PlayFire, ToastDrinks | sound | to watch: a bonfire's wood |
| Feast, PlayCook | the stores' meals counted by pieces | counted as the feast serves (fix 5) |
| Procession, Vigil, Search, HuntParty, Hunt | sound | - |
| Rest, Hours, HandOver, AnswerShifts | work handed to someone away | only to one at home (fix 6); to watch: hours in the small hours |
| Made, OnMapRooms, PlayMake | sound | - |
| Felled, Plant, SowPatch, OnMapTimed's planting | the patch over the colony's crop | never over a sown plant or in a field (fix 1) |
| Designate | sound | to watch: an animal too wild |
| Hediff, Learn, MentalState, Fight, Inspiration, Needs, Joy, Goodwill, EventGoodwill, Remember, Tie, Join, RaidLater, Research | sound | - |
| Couriers, CourierTracker, CourierTrip, CourierStock, CourierJobs | sound | to watch: the cap |

## The checks

Build (only the expected warning), the def validator (0 errors), the tests ("All tests passed", the review's 29 checks among them),
labelcheck, almanaccheck against HEAD, save_estimate `--strict` (no new saved collection: the lesson taught where the student
stands is kept in the plan's own `mode`), interaction_audit `--open`, playout_audit (its candidate is the moving-on question's "Ask
them to join", older than this review), poolcheck, `plainlist_audit.py --check`, `event_coverage.py --check`, and nothing the DLL
uses changed in 1.7.

## Mods that would help

None of the fixes needs a mod.
