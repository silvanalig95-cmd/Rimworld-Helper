# Review of the everyday ailments, setbacks and pressures (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement"; and their standing request of
28 November 2026: "regularly reviewing what you have already added to the games ... testing whether everything works
properly as intended, whether it actually has also impacts on the game and it's not just flavor, whether ... existing
content ... can be just further enhanced." Never reviewed as a whole: the everyday ailments (`Ailments/`, 85 kinds with
the serious illnesses and what they leave behind), the setbacks (`Setbacks/`: 46 setbacks, the quiet troubles, the lasting
ones, with the nuisances they sit beside), the everyday pressures (`Pressures/`) and the parts of `Health/` they use. The
review of the heart, the decrees and harm (0.349.0) noted that the everyday ailments are their own system, outside the
shared harm cap; the player's harm rule (CLAUDE.md) asks that hurts come "at a rate comparable to the game's own chance of
something bad happening; never gratuitous, always from something that happens on the map, and shown".

The fixed rules are kept by `Tools/Tests/ReviewAilmentsSetbacksTests.cs`.

## How it was read

- **The rates**: a new mode of the colony-year simulator, `dotnet run -c Release --project Tools/Balance -- --ailments`
  (`Tools/Balance/AilmentRates.cs`), counts every ailment's onsets and every setback a colonist-year (60 days) by play
  style, six colonists, the default settings, beside the game's own food poisoning (a cooked meal's chance from its cook,
  as the Almanac gives it: about 5% at Cooking 0, 0.5% at 6, 0.1% from 9; two meals a day) and the game's own diseases
  (every 50 days on a temperate home at Strive to survive, each taking its share of the colony), and Rimfolk's shared harm
  budget (0.47 hurts a colonist-year, the land's and the work's ailments among them). The simulator now plays the gap
  below. The Balance tool did not build on the branch (the settings catalog reads the pace's, the records' and the faces'
  pure rules, which it didn't link); it does now.
- **The code**: every cause the hourly look counts (`AilmentChecks.Sample`), every roll (`AilmentTracker.Hour`, `Daily`,
  `Afters`, the bites, the wounds, the meals), who can get what (`CanGet`), what is saved and pruned, the catching clock and
  its incident, what an ailment ends with, the setbacks' hooks, the lasting ones and their records, the quiet troubles, the
  pressures' hourly look and their moods.
- **The words**: each ailment's description, message, letter and doctor's notes against its def's numbers (stages, pain,
  capacities, recovery, bed, tending, medicine, spreading); each pressure's stages against what it reads.
- **The player's newest save** (Eastern Menistan, day 25, five colonists), read with a script (below, "The save").

## The rates

Everyday ailments a colonist-year, by play style, six colonists, 240 colony-years a case. "With a message" is every
ailment the player is told of: those from their day (their work, sleep, meals, what happened to them), the land's and the
work's, a cold going round, and the serious illnesses. "In all" is those with Rimfolk's shared harm budget (0.47, of which
the land's ailments are a part). The quiet ones (hiccups, heartburn, a stiff neck, a smoke cough), told only to a player
who wants every message, came 3.2 to 4.1 a colonist-year before and after alike.

| Play | With a message, before | With a message, after | In all, before | In all, after | The game's own | Time with one, before | Time with one, after |
|---|---|---|---|---|---|---|---|
| well run | 1.52 | 1.16 | 1.94 | 1.58 | 0.45 | 10% | 8% |
| average | 1.93 | 1.45 | 2.35 | 1.88 | 0.93 | 15% | 12% |
| neglectful | 3.64 | 2.25 | 4.04 | 2.69 | 3.33 | 30% | 23% |

- **Before**, an average colony's colonist had about two everyday ailments a year that came with a message, and with the
  harm budget two and a half times the game's own food poisoning and diseases together; a neglected colony's came in
  bunches (worry, hunger, damp and dirt bringing a migraine, insomnia, a cough and lice within days of each other).
- **Now** each colonist has at most one everyday ailment from their day in a season (below, fix 1): an average colony's
  come a quarter less often, in all about twice the game's own; a neglected colony's come nearly two fifths less often,
  below the game's own there (where a poor cook's food poisoning is the commonest hurt); a well-run colony's a quarter
  less often. The game's well-run colony has almost none of its own (a good cook, few diseases), so there Rimfolk's are
  most of what happens to the body: small strains of the work, a cold going round, bad nights after a raid. Time with an
  ailment stays within the player's target (no more than 10 to 15% of the time in a reasonable colony).
- The game's own figure leaves out what the model can't count (a social fight's bruises, an animal's revenge at taming,
  a wound gone bad, the cold and the heat), so the true comparison is closer still.
- **In the whole balance model** (the colony-year simulator's report, run on this branch with the gap and without it, the
  same seeds): Rimfolk's mood a neglected colony -8.3 before, -7.7 after (the target -4 to -10), its time under the
  minor-break line 40% before, 37% after, the heart's day off 1.15 a colonist-year before, 1.00 after; an average and a
  well-run colony's mood within a tenth; ailment days a colonist-year (average play) 8.8 before, 7.4 after. The report in
  `docs/balance-report.md` was not written again here: it was already behind the code before this review (Rimfolk's mood
  in a well-run colony +7.8 on this branch without the gap, +7.3 in the report), and is best written once the round's
  pieces are merged.
- **Setbacks** (memories) came 17, 29 and 54 a colonist-year (well run, average, neglectful), the commonest being long
  hauls, not agreeing with an answer, a cold meal, a noisy neighbour, making do at a makeshift bench, a botched job; most
  are a point or two for a day, felt as small letdowns on the heart. They are moods, not hurts, and the balance report's
  mood targets hold them (Rimfolk's mood +2 to +6 well run, 0 to +3 average); left as they are.

## Fixed

Most serious first.

1. **Everyday ailments came well above the game's own rate, and in bunches** (`AilmentMath.EverydayGapDays`, `Spaced`,
   `Rested`; `AilmentTracker.CanGet`, `Remember`). Now, after an everyday ailment that came with a message, a colonist is
   spared another from their day for a season (15 days). A cold going round, what passes between roommates, the serious
   illnesses, what an illness leaves behind and the quiet ones never wait for it; a cold, a hurt of the harm service's
   and anything caught start the season as well. The season's start is a key of the tracker's own saved `last` ("ThingID|
   spaced"): nothing new is saved. The rates above.
2. **One cause brought two ailments in a day** (`AilmentTracker.Hour`, `GaveKey`). Each ailment rolled for a counted cause
   on its own, so a day's wading could bring athlete's foot and leeches, a day in the bitter cold a nosebleed and frostnip,
   a day of felling trees a splinter and a sore elbow. Now a cause that brought an ailment today rolls no other that day.
3. **A serious illness told twice, a wound rolled twice** (`AilmentTracker.Prune`, `OursAnywhere`). The daily clean-up
   kept the notes (announced, rolled for tetanus, rolled for a bite, the doctor who tended it) only for hediffs of the
   colonists on a map or in a caravan, so someone away on a journey, at an outpost or in the world lost theirs: home again
   with tuberculosis, its letter came a second time as if new, with the illness budget's line; a deep wound already rolled
   for tetanus was rolled again; a bite for rabies again. Now the notes are kept for the colony's people anywhere.
4. **Frostnip through a vacsuit** (`AilmentChecks.Sample`). Out in the vacuum of a map in orbit (Odyssey) the cold, the
   bitter cold, the sun, the heat, rough ground, ash and the rest of the land's outdoor causes counted as on any map, so a
   colonist at work outside the ship could get chilblains, frostnip or a nosebleed from the vacuum's cold. Now nothing of
   the land reaches someone sealed in out there; inside the ship all is as anywhere, and orbit sickness stays.
5. **Ringworm caught from a roommate said "from the animals"** (`AilmentTracker.Shown`, `AilmentTexts.Pick`). A case passed
   between roommates was told with the ailment's own message, naming its own cause. Now a spread case is told as caught
   from someone in the same room (ringworm and lice have a line of their own for it; the lines that name the animals don't
   come for it).
6. **A nuisance on top of its own ailment** (`AilmentTracker.CarriesFrom`, `Strangers/Nuisances.cs`). Someone with insect
   bites could still be "bitten by insects" as a nuisance, someone with a stiff neck still mind the hard bed, someone with
   a smoke cough the smoky room: two moods for one cause. Now those three nuisances pass over whoever already carries the
   ailment they bring.
7. **Saved references to pawns let go** (`SetbackTracker.PruneRecords`). Who built what and who sowed which field were
   pruned of anyone no longer the colony's once a day, but before saving only of the dead, so a builder or a sower let go
   in between (gone, discarded by the world) was written as a reference that no longer resolves. Now the same pruning runs
   before every save.

## Fairer and clearer

| Where | Before | Now |
|---|---|---|
| A cold sore's description | "passes to others by kissing and shared cups while it weeps" | it never passes on in the game, so the description no longer says so |
| Dreamfever's description and letter | "spreads among people who sleep near each other" | it comes through the catching clock to several of a household at once, and both say so |
| The Almanac's ailments page and README | "never more than two at once" | and one with a message at most once a season; one cause brings one ailment a day |

## Real effects

- **Every ailment's words match its def**: its stages' pain, capacities and rest; its recovery and what speeds it (bed
  rest where the description says rest helps: a strained back, a migraine twice as fast lying down; not where it says it
  doesn't: a limp); tending and the medicine that works best (modern medicine for a cold sore, pinkeye, hay fever); time
  out of doors for drowsy spells, indoors for hay fever; three times the typhus for someone with lice in dirty quarters;
  the tough, the old and children as the descriptions say. None of the everyday ones can kill (`ConfigErrors`).
- **The pressures do what they say**: the same meal (the commonest of their last eight, fine meals never a rut, the
  ascetic and those whose faith allows one food spared), the same work (a passion eases it, a burning one or industry
  spares it), missing a partner or a close friend who is away (psychopaths and recluses only a partner), a crowded dining
  or rec room (not while a gathering is the point), half-built work left standing (the lazy and slobs spared, the neat
  mind more); each names its cause in the Mood tab.
- **The setbacks come from what happens**: each hook is where the thing happens (a frame finished or failed, a building
  wrecked or taken down, a crop blighted or frozen, a bill done at a makeshift spot, an operation failed, art sold), the
  lasting ones are worked out hourly from the colony's state and end when it changes (a friend's illness, a caravan's
  trouble, a decree dragging on, quiet days), and every one is the colony's free people's only.

## The save

Eastern Menistan, day 25, five colonists (three for most of it). In the ailments' record: glassblood (serious, from
opening something ancient) on day 7; a migraine on day 11; a stomach bug going round on day 16, two caught it; a rimrot
cough on day 18; a limp on day 19 once a broken leg had knit; insect bites (a quiet one) on day 20. Five everyday ones
with a message in about 80 colonist-days, two of them caught, close to four a colonist-year: a young colony's first weeks
(hard work, a raid, few comforts yet), between the simulator's average and neglectful colonies, and a small sample. Under
the new rule the limp, three days after the stomach bug, would not have come. Nothing ran on: no ailment,
setback or pressure in force, the illness budget's one record (the game's sleeping sickness passed the colony by for the
glassblood) as its rules have it. The setbacks' records (the builder of 24 pieces of furniture and work, the sowers of four
fields, the colony's best at each skill) all point at the colony's own people.

## Performance

The static audit of 15 November (`docs/perf-audit.md`) put the ailments' hourly slice first, with a lister scan (the game's
building lists, through `Avail.CanBuild`) at 98% of its work, the meal hook eighth and the setbacks' look twentieth. Run
again on this branch before any change here (`python3 Tools/perf_audit.py --out <file>`), the slice is 46th with no lister
scan at all (about a thousandth of its old work: the call the audit followed into `Avail.CanBuild` is gone from the path
since), the meal hook 330th, and the setbacks' look 98th. What remains in them is words and strings in the branches that run
only when an ailment comes on, is told or ends, which the audit weighs as if they ran every time. The setbacks' look is
read as "every 60 ticks", but that gate runs only until the first look after a load, then hourly. Nothing to change; the
pruning added here (fix 3) runs once a day and on saving.

## Checked and found sound

- **Every ailment ends**: each has a recovery, an immunity race, a diet that clears it, or (rabies) a course; none stacks
  (`CanGet` and the game's own merging); what an illness leaves behind is given once and only if not there already.
- **Who gets what**: the colony's own people (slaves too) on a map or in a caravan, not guests, prisoners, quest lodgers or
  babies; children only what their factors allow; the land's and the work's through the harm service's cap (none in a
  sickbed, while downed, pregnant or fighting). A colonist in bed for days gets no work strain: the work causes are counted
  only in the hours they are found at that work, and the roll comes in that hour. The catching incident takes the game's
  own victims (prisoners too, as the game's diseases do).
- **Saved data**: only strings and numbers in the ailments' tracker, pruned daily and before saving; the pressures' records
  pruned to the colony's own before saving; nothing in these systems grows without bound.
- **On a space map**: the catching clock skips a home in the vacuum; orbit sickness comes only awake in orbit.

## Looked at and left

- **The quiet ones** (hiccups after a drink, heartburn after a rich meal, a stiff neck, a smoke cough) come 3 to 4 a
  colonist-year, last hours to a day with a small effect, and are told only to a player who wants every message: the
  body's small moods, left as they are and outside the season's gap.
- **The commonest setbacks** (long hauls, a cold meal, a noisy neighbour) follow how a colony is run, three to seven times
  as often neglected as well run; the balance report's mood targets hold, so left.
- **A cough shown on the map**: no Quiet Wonders effect was added, as nothing new here shows on the map; the land's and the
  work's ailments already say a line over the head as they come.
- **The ailments' own frequency setting** (How hard, 25% to 200%) stays for a player who wants fewer or more.
