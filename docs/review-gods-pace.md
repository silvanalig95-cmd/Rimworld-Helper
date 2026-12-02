# Review of the gods' pace: whether a god wants to involve itself (2 December 2026)

The player, 2 December 2026: "also review how frequent gods event and occurences are. they should not always be too common
by default. while there can always be a random general chance, but it should also be dynamic depending on what happens in
the game, whether the god "wants to involve themselves", meaning when something appropriate to the god happens, when there
is interest or belief in the god on the map character's, whether a god is satisfied or angry with pawns based on their
beliefs & actions etc. it should not just be completely random, otherwise it's not as convincing."

What was done: every source of the gods' own doings on the map and in the world was listed with its pace, a shared rule
was built for how much a god wants to involve itself on a map now (`Gods/GodWillMath.cs`, read off the game by
`Gods/GodWill.cs`), and every source that is the gods' own doing now takes its chance through it. The colonists' own acts
toward the gods keep their own pace. The rule is kept by `Tools/Tests/GodWillTests.cs`; the counts come from
`Tools/Balance/gods_pace.py`.

## How it was measured

    python3 Tools/Balance/gods_pace.py                       # the table below, before and after
    python3 Tools/Balance/gods_pace.py --runs 40 --seed 7    # more or other runs

The estimator reads the pace tables and constants from the mod's own pure rules (`OwnHappeningsMath.PaceOf` and its
partials, the follow chances, `GodsOnMapMath`, `GodWorldMath`, `WorshipMath`, `GodPaceMath`, `GodWillMath`), and plays each
source day by day over colony-years of sixty days at one home: before (the code as it was, no will on any chance) and
after (each chance times the will). The reasons each source waits for come at estimated shares (printed under the table):
the absolute counts depend on them, the ratios between the columns are the rule's. `Tools/Balance/GodsSim.cs` (the older
check of the gods' pace, `--gods`) was not run: the Balance project does not build at HEAD (`UI/SettingsCatalog.cs` needs
files it doesn't link), which is older than this change and left as it was; `GodWillMath.cs` is linked there beside
`GodsOnMapMath.cs`, which now uses it, so this change adds no error of its own.

## The sources, before

Every source of the gods' doings, where it lives, what it waited for and how often, what made it likelier or rarer before,
and what changed. "Follows" means it comes only as part of another of the gods' doings (a coming, an occurrence, an anger)
that already took the god's will, so it is not counted twice.

| Source | Where | Its pace before | Likelier or rarer before | After |
|---|---|---|---|---|
| A god coming: the stranger at the gate, the sacred animal | `GodComings.Daily`, `GodsOnMapMath.Due` | from day 20; 40 days after any coming, 120 between strangers, 90 between animals; then 0.033 a day | nothing: flat. Which god: the road's and the hearth's, the colony's gods and its patron more (`StrangerWeight`, `AnimalWeight`) | the day's chance times the will of the god who most wants to come; the god picked by its weight times its will |
| The Guest in Tamiu's season | `GodComings.Daily`, `GuestInHerSeason` | 0.03 a day while she stays, 120 days after the last stranger | nothing | times the Guest's will |
| A god with no body rising | `GodComings.Daily`, `RisingDue` | after day 60, 300 days apart, 0.004 a day | up to 2.5 times as near as it comes | times its will; the riser picked by (a quarter plus its nearness) times its will |
| The omens before a coming (`GodOmens`, `GodOmensOwn`, `GodOmensReview`) | `GodOmens.Before` | two to four days before a coming, up to four | follows the coming | unchanged (follows) |
| The rock rumbling over deep mining, and the sleeper's waking | `GodOmensOwn.Deep`, `GodWaking` | 0.03 an hour someone mines under thick rock, 5 days apart, ramped over 10; six rumbles wake him, 240 days apart | nothing | each rumble times the sleeper's will (the waking follows the rumbles) |
| A god answering in the weather | `GodWeather.Hourly` | after a change of favour of 3 or more: 0.15 to 0.66 by its loudness and the change (more for a god with no body), 15 days apart (10.5 with no body), ramped over 15 | its loudness and the size of the change | times its will (the act that moved it counts in its call) |
| The moon returning a deed | `GodReturn.Hourly`, `GodsOnMapMath.Returns` | a night after a kindness or a cruelty, 0.2 at the full moon and 0.05 at the half, 2.2 times for a strong reason, 12 nights apart, ramped over 30 | the deed's strength | times the moon's will |
| The gods' own happenings on the land, drawn (42 with a pace of their own, through `OwnHappenings.Due` and `Calls`) | `OwnHappenings.Due` | each its own gap, mean and ramp (`PaceOf`), only with its reason, 2.2 times for a strong one | up to 1.4 times by nearness (`WorldFactor`); a god seen often lately gives the others their turn (`GodTouch.Turn`) | times its god's will, at the one gate |
| The land's own with a chance of their own (12) | each god's file | the name for Aurelian, the machine that won't stop, the turret holding fire, the aurora, the bowl, the last of his kind, the hollow ear, the binge egged on, the newborn in the ring, the song answered, the long night at his feast, the purse at his feast: each its own chance after its moment | nearness in some | each wrapped: `GodWill.Roll(g, map, chance)` |
| The land's own that follow another doing (19) | each god's file | the rising's walk, the old tree (earned by a year of sparing it), the deep floor's heat, the stretch, the road, the horn, the threads and the sulk before an anger, the breath in a ring, the Guest's test, tales and kindest, the star and the fall, the shun after a bargain, the long noon after an eclipse, the first fruit at his feast, the morning after the moon's return, the coin trail after silver lost | follows | unchanged (follows) |
| Between the colony's people (48 kinds: 29 called, 19 following a moment) | `OwnBetween.Hourly`, `Calls`, `OwnBetween.Follows` | the called ones as the drawn ones above; the rest each its own chance after its moment (a fight, a newcomer, a fine piece), past its gap | nearness, `GodTouch.Turn` | times the god's will, at the two gates |
| The god in a cup | `RevelCup` | drawn (12, 10, 15) through `Calls` | nearness | through the gate |
| A god's kindness at a home, the fever eased at night | `GodHealth.Kindness`, `GodHealth` (fever) | pleased or better: every 70, 40 or 25 days by its standing, 20 apart | its standing; nearness and the way to play | times its will (through `GodWorld.Factor`) |
| A god's anger at a home | `GodHealth` (wrath) | displeased or worse: by its standing and nature (`WrathDays`) | its standing; nearness | times its will (through `GodWorld.Factor`) |
| Lightning or beasts for one who offended | `GodHealth` (beasts, lightning) | 0.35 a day, 0.12 an hour, through the harm budget | the offence | unchanged (no god's factor: the game's rate) |
| A god's lasting gift; a rival's dream asking for it back | `GodWorldGifts.Offer`, `Rival` | favoured or better: every 110 days (55 beloved), 45 apart; the rival 0.03 a day | its standing; nearness and the way to play | times the giver's will; the rival's times the rival's will |
| The void's ear | `GodVoid` | by desperation, on a dark night | nearness | times its will (its stir is the desperate) |
| A quarrel between two gods in the weather | `GodDrama.Quarrel` | every 240 days, 120 apart | the way to play | times the will of the most willing of the gods it could set against each other; the pair looked for the most willing first |
| One hunted for their gods' quarrel, at the gate | `GodDrama.Ask` | every 160 days, 80 apart, a question | the way to play | times the will of the most willing near god; the most willing first |
| A god speaking in a dream | `GodDreams` | a share of waking dreams (0.12; the priest twice, a psychic half again), 10 days apart | belief | times the dreamer's god's will |
| Tamiu keeping a new grave | `MogsWays.Daily` | after a death of the colony, 0.2 to 0.7 by whether the colony holds her and her nearness | belief, nearness | times her will |
| Tamiu's riddle, the wrapped dead standing guard | `MogsWays` | during her stay; at a raid near the tombs with her near or on the land (harm budget) | follows; nearness | unchanged (follows; called by the raid, harm kept at the budget's rate) |
| Ducat and what the colony owes | `DucatDebts` | a debt paid or let lapse: 0.75 | nothing | times his will |
| The stranger's and the sacred animal's stays, the presences and avatars, the touch and its rare gifts, the return in kind | `GodStranger`, `SacredAnimal`, `Presence/`, `Touch/` | during or after a coming or an occurrence | follows | unchanged (follows); the small sacred beast now follows one who holds or dreads its god the likelier (`GodWill.Lean`) |

The storyteller: the gods' four incidents (`Rimfolk_Evt_GodStranger`, `Rimfolk_Evt_GodBargain`, `Rimfolk_Evt_GodHurtBeast`,
`Rimfolk_Evt_GodRiddle`) have a base chance of nothing and are fired only by the code above. `Story/StoryPace.cs` (0.343.0)
scales the storytellers' parts (their days between events and their yearly counts), which pick events by their base chance,
so the gods' own did not go up with the event density. (`Council_Evt_OmenBeast`, "a sign at dawn", and `Rimfolk_Evt_Smoulder`,
"smoke in the dry grass", are the land's, not the gods'.)

**The colonists' own acts**, the colony's doing and left at their own pace: prayers and their answers (`Worship/Prayers.cs`),
offerings, their taking and the return in kind (`Offerings.cs`, `Touch/GodTouchReturn.cs`), festivals and feasts
(`Festivals.cs`, `OnMap/OwnFeasts.cs`), vows (`Vows.cs`, `VowsSeason.cs`), the rites (`GodRites.cs`, each believer's own
in `Belief/PawnGodsActs.cs`), the places (`GodPlaces.cs`, `Shrines.cs`), the saints' days, prayers and statues (`Saints/`),
the marks visited and brought up at supper (`OnMap/GodMarks.cs`), talk of the gods at the fire, from visitors and in
letters (`GodTales.cs`, `GodHands.cs`, `GodLore.cs`), the keeper at work, the pilgrim's tale, the fishers' rite, the
raiders' cries, the named seasons and midwinter (`Among/`), the gods' beasts greeted and fed (`OnMap/GodBeasts.cs`), the
council's questions of the gods, and the peoples' letters, envoys, holy wars, pilgrims and seers (`World/GodLetters.cs`,
`GodPeoples.cs`, `GodCamps.cs`), which are the peoples' doing.

## The rule: how much a god wants to involve itself

`GodWillMath.Will(call, interest, temper)` = `Base + (Most - Base) * reason`, where `reason` = 1 - (1 - 0.8 call) (1 - 0.6
interest) (1 - 0.6 temper): each reason (0 to 1) lifts what the others leave. `Base` is 0.12 (the random base: never
nothing, so nobody can say a god will not come), `Most` is 1.3. One reason at its strongest brings a god about as often as
before the rule or a little less (1.06 for a full call, 0.83 for full interest or a full temper); every reason at once
about 1.28. (The worktree's first numbers were 0.2 and 1.5, a typical colony at 76 a year against 110; the lead lowered
them at the merge so the gods are rarer by default, as the player asked: a typical colony 65, one that minds no god 22.)

- **The world's call** (`GodWillMath.Call`): how strongly its stirs hold on the map now (`GodNear.Situation`: a drought,
  a storm, the moon, a herd, the dead lying, guests, machines, silver, a party, and now fire loose on the land for the god
  under the mountain), each deed in its domain lately (0.35; in its second domain 0.15: a big harvest, a great beast, a
  threat beaten off, a funeral), each thing the colony did lately that moved it by 3 or more either way (0.25: an offering,
  a festival, a vow, harm to what it holds sacred), a quarrel it is in (0.3). Ten days count as lately.
- **Interest and belief on the map** (`GodWillMath.Interest`): each of the map's people who holds it or dreads it counts
  from leaning toward it to fully at devotion (`Believer`), summed and saturating (one devoted about half, three nearly
  all); a place of its own there (0.3), offerings (0.15 each) and prayers (0.1 each) to it lately, the colony's book
  knowing of it (0.1), the colony's faith holding it (0.2). A god nobody on the map knows or minds has none.
- **Its temper** (`GodWillMath.Temper`): its standing with the colony, glad and angry alike, nothing within 15 of
  indifference, all of it from 70 either way. A glad god acts to reward, an angry one to punish, an indifferent one least.
- **Who it acts on** (`GodWillMath.Lean`): where a doing picks one of the colony, one who holds or dreads the god counts
  up to three times as much, never leaving anyone out.

How it is applied: a source's chance is multiplied by the will (`GodWill.Chance`), and where a doing first picks a god, the
god is picked by its weight times its will (`GodWill.Weight`), and a doing that rolls before it picks takes the will of the
most willing god that could do it (`GodWill.Most`). The base rates in the code are left as they were written: they now mean
"a god with a reason"; the will lowers them to an eighth for a god with none and raises them to about 1.3 times
for one with every reason. Each doing keeps its own gap, its ramp and the memory that leans to a different form; there is
no blanket cap (`GodPaceMath`'s rule).

The wills the table uses: no reason 0.12; a god the colony has only heard of 0.19; the colony's god (its faith holds it, a
devoted and a leaner on the map, a prayer lately, a little favour) 0.69; called (its stir, a deed in its domain, something
the colony did, a place, believers, a strong temper) 1.20.

## Before and after

From `python3 Tools/Balance/gods_pace.py` (60 runs of 10 years of 60 days, one home):

| Source | Before | After: no reason | After: heard of only | After: the colony's god | After: called | After: a typical colony |
|---|---|---|---|---|---|---|
| a god coming: the stranger at the gate, the sacred animal (no reason needed) | 0.73 | 0.21 | 0.30 | 0.64 | 0.80 | 0.68 |
| a god with no body rising from the land (no reason needed) | 0.07 | 0.02 | 0.03 | 0.07 | 0.08 | 0.06 |
| the gods' own happenings on the land, drawn (42, each by its reason) | 46.03 | 8.67 | 13.24 | 36.59 | 50.86 | 26.23 |
| the gods' own happenings on the land with a chance of their own (9) | 8.50 | 1.26 | 1.94 | 6.21 | 9.74 | 4.24 |
| between the colony's people, drawn (29) | 22.38 | 3.54 | 5.57 | 16.90 | 25.55 | 11.72 |
| between the colony's people, following a moment (19) | 18.62 | 2.82 | 4.43 | 13.98 | 21.20 | 9.33 |
| a god answering in the weather (a favour moved) | 3.69 | 2.64 | 2.80 | 3.48 | 3.88 | 3.57 |
| the moon returning a deed by night | 0.84 | 0.13 | 0.20 | 0.66 | 0.98 | 0.73 |
| the rock rumbling over deep mining (a mountain colony) | 3.75 | 0.77 | 1.14 | 3.00 | 4.14 | 3.29 |
| a god's share of the priest's dreams | 3.06 | 0.60 | 0.92 | 2.47 | 3.37 | 2.66 |
| the keeper of the dead keeping a new grave | 0.41 | 0.04 | 0.06 | 0.29 | 0.50 | 0.32 |
| the god of silver answering a debt paid or let lapse | 0.73 | 0.09 | 0.14 | 0.52 | 0.89 | 0.58 |
| a quarrel between two gods in the weather (no reason needed) | 0.18 | 0.03 | 0.05 | 0.14 | 0.20 | 0.14 |
| one hunted for their gods' quarrel, at the gate (no reason needed) | 0.26 | 0.05 | 0.07 | 0.20 | 0.29 | 0.20 |
| a pleased god's kindness at a home (one god, pleased) | 0.67 | 0.34 | 0.39 | 0.59 | 0.78 | 0.60 |
| a favoured god's lasting gift (one god, favoured) | 0.40 | 0.31 | 0.33 | 0.40 | 0.45 | 0.37 |
| **All of them** | 110.3 | 21.5 | 31.6 | 86.1 | 123.7 | 64.7 |
| **With nothing calling the gods** (only what needs no reason) | 1.24 | 0.31 | 0.46 | 1.05 | 1.38 | 1.08 |

Each column puts every god at that will; the kindness and the gift carry their own standing (pleased, favoured), and the
weather's answer carries the act that moved the god. A typical colony: its faith holds three of the fifteen gods, it has
heard of the rest, and a god's own stir holds on a fifth of days. The reasons come at estimated shares: a drawn
happening's reason on one day in ten and a strong one on one in fifty, the moment one follows once in twenty days, a
favour moved one day in two, a deed by night as in `Tools/Balance/GodsSim.cs`, four hours a day of deep mining, two of the
colony's dead and one debt a year; every god is taken to act at the home (the game also asks that the colony holds it,
knows it or has drawn it near). The counts are summed over every god, so the per-god figures are a fifteenth or so of them.

What it says: with nothing calling them, the gods come about a third as often as before (a stranger or a sacred beast
about once in three or four years instead of about once in a year and a half); a god the colony has only heard of
acts about two fifths as often; the colony's own gods come about as often as before; a god with its stir, believers and a
temper comes about a fifth more often than before. A typical colony sees about two thirds of what it saw, most of it from
its own gods and from whichever god the land is stirring.

## What changed, per source

- The drawn happenings (`OwnHappenings.Due`, and `Calls` through it): times the god's will.
- Between the colony's people (`OwnBetween.Follows`; the called ones through `Due`): times the god's will.
- The land's own with a chance of their own: each of the twelve lines wrapped in `GodWill.Roll` (or `GodWill.Chance`).
- A god coming: the day's chance times the will of the most willing god that could come; the stranger's and the sacred
  animal's god picked by its weight times its will (`GodStranger.PickGod`, `SacredAnimal.PickGod`).
- The Guest in Tamiu's season, a rising (its chance, and which god), the weather's answer, the moon's return, the rock over
  the deep, Tamiu's kept grave, a god's dream, Ducat's debts: each its chance times the god's will.
- The gods in the world: `GodWorld.Factor` (and `Lean` through it) times the god's will, so a god's kindness, anger,
  gifts, a rival's undoing and the void's ear take it; a quarrel and one hunted at the gate take the most willing god's.
- The small sacred beast follows one who holds or dreads its god the likelier (`GodWill.Lean`).
- A new stir: fire loose on the land (`GodStir.Fire`) draws the god under the mountain near (`GodNear`, his shape's
  `nearWhen`).

## Settings

No default changed and no setting added: the gods (`gods`) and their worship (`godWorship`) switch on and off as before.
The ways to play's lever on the gods (`StoryWaysMath.Gods`: one storyteller's ways at 1.8, the seasons and the arc) still
leans what it leaned (the gods' doings in the world, the marks visited) on top of the will, so "more of the gods" still
means more. The gods have no rate on the How much page, so the rates list and the presets are untouched.

## The gods are unseen

A god's will is hidden state like its favour and its nearness: nothing shows it, says it or puts it in words. No card,
message, bubble, inspect line or tooltip changed, and no text was added. The colony's book keeps reading each god's temper
as before (`GodTemper`: words only, late and possibly wrong). The two dev actions ("Gods: how much each god wants to act
here (log)" and "Gods: set how much a god wants to act...") write to the log only.

## Wiring a new happening through it

One call where the happening rolls its chance: `GodWill.Chance(god, map, chance)` (or `GodWill.Roll(god, map, chance)` for
the roll itself). A happening that goes through `OwnHappenings.Due` or `Calls`, or `OwnBetween.Follows`, already has it.
Where a happening first picks its god, weigh each by `GodWill.Weight(god, map, weight)`; one that rolls before it picks
takes `GodWill.Most(candidates, map)` on its chance. Where it picks one of the colony to act on, `GodWill.Lean(god, pawn)`
as the weight. A new value of `OwnHappening` with no pace of its own is listed in `GodWillTests` (its own chance wrapped,
or "follows" with what it follows), or the test names it.

## Not tried in the game

Nothing of this was seen in the game. To look at: the dev action "Gods: how much each god wants to act here (log)" on a
colony with a faith that holds a god, before and after a shrine, an offering and a festival, in its god's stir (a storm
for Cirrus, a full moon for Selene, a drought for Murmur, fire for Smoulder) and out of it; a god the colony has only
heard of should seldom act. Then a year at normal pace to feel whether the gods come too seldom now in a colony that
ignores them, and whether a colony that worships comes back to about the old pace. The estimator's reason shares are
guesses; if the colony's own gods feel too quiet, `GodWillMath.InterestPull` or `Base` are the levers.
