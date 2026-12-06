# The gods' intentions

The player, 6 December 2026: "start off with the gods ... at the moment, honestly, it's a bit silly and random. It's just
popping up random god events ... they really lack meaning or weight ... I want ... that it really feels like a god, a higher
power that has intentions and also character, and is also, I mean, not necessarily rare, but it shouldn't also just constant
god events popping up all the time. They should be selective, and it should make sense when they interact into the world, and
it should feel special and not like, oh, okay, another one of these events."

This note has two parts: how a god's happening is chosen now and how often (measured), and the design that replaces the
choosing and the pacing with intentions. Nothing new is added to what the gods do: every happening below already exists.
The rules are in `Source/ColonyCouncil/Gods/GodIntentionsMath.cs`; the game side in `Gods/GodIntentions.cs`; the measurement
in `Tools/Tests/GodIntentionsTests.cs` (`GodIntentionsSim`; `RIMFOLK_GODS_INTENT_PRINT=1` prints the table).

## 1. How it works now

### What decides that something of a god happens

Every doing of the gods decides on its own, each with its own trigger, its own pace and its own roll:

| Source | Where | How it is decided |
|---|---|---|
| The gods' own happenings on the land (42 drawn, 9 with a chance of their own) | `Gods/OnMap/Own*.cs`, `OwnHappenings.Due` | A reason read off the map (trees felled, a death, a dry spell: `OwnHappeningsMath.*Trigger`), a gap from its last time and a ramp (`PaceOf`), then `GodWill.Of × CheckChance × GodTouch.Turn` |
| Moments between the colony's people with a god's colour (51 kinds) | `Gods/OnMap/Between/` | Drawn ones as above; 19 follow a moment of the colony's own (a fight, a fine piece) at `FollowChance × GodWill` |
| A god coming (the stranger, a sacred animal, a god rising) | `GodsOnMapBook.cs` (`GodComings`) | Daily 3.3% after day 20, 40 days between any two, the most willing god that can come; omens 2 to 4 days before |
| The weather answering a change of favour | `GodWeather.cs` | Each act that moved favour, 15 days apart, `VoiceChance × will` |
| The moon returning a deed | `GodReturn.cs` | Around the full moon with a reason, 12 days apart |
| The rock rumbling over deep mining | `GodOmensOwn.cs` | 3% an hour while mining deep, 5 days apart |
| A god's share of the priest's dreams | `Worship/GodDreams.cs` | 10 days apart, the priest's god |
| The keeper of the dead keeping a grave | `MogsWays.cs` | After a burial, by belief |
| A debt to the god of silver paid or let lapse | `Among/DucatDebts.cs` | 75% when a debt closes |
| A quarrel between two gods, a god hunted at the gate | `World/GodDrama.cs` | Every 240 and 160 days on average |
| A pleased god's kindness, a favoured god's lasting gift | `World/GodHealth.cs`, `World/GodWorldGifts.cs` | Every 70 (pleased) to 25 (beloved) days; 110 days |

The only shared steering is the god's will (`GodWill`: its call, the colony's belief, its temper; 0.12 for a god nobody minds
to 1.3) and the turn (`GodTouch.Turn`: a god seen often lately gives the others their turn). Both scale how often; neither
gives a reason.

### How often (per home, per 60-day year, default settings)

From `Tools/Balance/gods_pace.py` (the estimate behind `docs/review-gods-pace.md`, after the will):

| Source | A year |
|---|---|
| Own happenings, drawn (42) | 26.2 |
| Own happenings with their own chance (9) | 4.2 |
| Between the colony's people, drawn (32) | 11.7 |
| Between the colony's people, following (19) | 9.3 |
| Weather | 3.6 |
| Deep rumble | 3.3 |
| Dreams | 2.7 |
| Comings and risings | 0.7 |
| Moon, debts, quarrel, ask, kindness, gift, grave | 2.9 |
| **All** | **64.7** (110 before the will) |

The new day-by-day simulation over the same rules (`GodIntentionsSim`, 40 colonies of 10 years each, "before" mode: every
happening at its own pace times its god's will) gives the same picture by kind, for three colonies: one that minds no god,
a typical one (three gods held, the rest heard of, a god's stir on a fifth of days) and a devout one (five held, two
favoured):

| Kind (a year) | Minds no god | Typical | Devout |
|---|---|---|---|
| A god's own act on the land | 7.3 | 12.1 | 13.8 |
| Coming | 0.5 | 0.8 | 0.8 |
| Moon, debts, quarrel, ask | 0.5 | 0.9 | 1.5 |
| Kindness, gift | 0 | 1.7 | 5.1 |
| A god's own sign on the land | 5.8 | 9.0 | 10.5 |
| Weather, rumble, dream, grave | 4.1 | 8.1 | 11.2 |
| Between the colony's people | 7.0 | 20.1 | 25.1 |
| **Real acts** | **8.4** | **15.4** | **21.0** |
| **All** | **25.2** | **52.5** | **67.8** |
| Days with two or more | 4.0 | 13.1 | 18.8 |
| Acts within 6 days of another god's act | 49% | 69% | 78% |
| The same happening again within 10 days | 0.2 | 1.0 | 3.5 |

(The simulation leaves out the rarer sources, so it reads a little under the estimate.)

### Why it reads random

- **No perceivable cause.** A happening's reason is a map condition it checks for itself (trees felled, a dry spell); the
  will behind it (belief, favour) is hidden. Nothing ties what a god does to anything the colony saw it want.
- **No arc.** A sign and an act of the same god are unrelated rolls; a sign is never followed by what it seemed to announce,
  and an act comes out of nowhere. The only sequences are a coming's omens (2 to 4 days before) and an anger forewarned.
- **Too many, too close.** A typical colony meets more than one god doing a day on average year-round; two in a day on 13
  days a year; seven of ten real acts come within six days of another god's act. Fifteen gods each roll independently, so
  more gods means more noise, never more meaning.
- **Every god at once.** A god the colony has merely heard of acts as often as its own reasons come up; in the typical
  colony 59% of real acts are by gods nobody there holds.

## 2. The design

### (a) One intention a god at a time

Each god has at most one intention toward the colony: to be known, to test someone, to reward, to punish a slight, to
claim a place or a person, to oppose a rival god, to warn of a danger coming, or to be left alone (`GodIntent`).

It is chosen once a day (in the gods' day, `GodBook.Daily`) from what happened on the map, each a cause with a strength
(`IntentCause`, `Calls`): a devotee or a vow (test), prayers and gifts (reward, test), a deed in its domain (reward), an
offence, its place neglected or desecrated (punish), a death, the dying, a birth, one in despair (claim, in the gods of
those domains only: `Cares`), a rival god's place or a rival at work (oppose), a hard season, hunger, a danger (warn), a
newcomer (test, to be known), too many prayers to a cold god (to be left alone), its stir, and a random whim. One of its own
acts whose reason is on the land now (the felled trees, a death) calls what that act serves (`Ready`). How the last arc
ended calls the next: answered leans to a reward, spurned to a punishment (`Chain`, 45 days). A festival kept is answered
at once: a god it was kept for with no intention begins a reward in its act stage (`GodIntentions.Festival`), past the
two at a home and its rest, and the quiet stretch after another god's act does not hold that answer back.

Each god leans by its character (`Lean`, a row a god, its nature for a god not in the table): Hollin warns and rewards more
than she punishes; Smoulder tests and punishes; Ennu tests and rewards; the Hunger claims and hardly ever rewards; Helios
gives without looking and hardly punishes; Tamiu claims the dead; Murmur rewards and punishes hard; Revel tests.

A god takes up only what it has a way to do now (`Open`): an intention that needs an act needs one of its own acts whose
reason or occasion is on the land, its coming free of the comings' gaps, a kindness where it is pleased, an anger where it is
displeased, a quarrel free of its gap. The day's chance it takes one up: `0.25 × the intention's score × its will × the way
to play's lever on the gods × the times (1 for now)`.

### (b) A short arc of what already exists

Every happening is placed (`GodIntentionsMath.Of`, a table of all 124 of the gods' own happenings and moments): a **sign** (the dryads' word, the ring, the aurora,
the weather, the rumble, a dream, the grave kept), an **act** (the roots, the bargain, the mourner, the bowl, a kindness, an
anger, a gift, the moon's return, a quarrel), a **herald** (an act with its own omens: a coming), a **moment between the
colony's people**, or a **step that follows** another doing (its pace already set by what it follows). Each lists the
intentions it can serve.

An arc runs: **signs** (the act waits for a sign and a day after it, at most 4 days) → **act** (12 days for the act to find
its moment; to be known and to warn are done by two signs, 6 days) → **after** (3 days of what follows) → the god **rests**
(by nature: 30 days the patient and the cold, 16 the playful and the capricious; 8 after an arc that faded).

### (c) Selective pacing

Every chance of the gods goes through one gate (`Scale`, in place of the bare will):

- a real act comes only in its god's act stage, only if it serves the intention, at `max(will, 0.7) × 6` (a herald from the
  signs on, `× 4`); never from a god with no intention;
- a sign is likeliest in its god's signs (`× 3`), rarer elsewhere, now and then with no intention at all (`× 0.2`, the
  land's small things never stop), rarer while the god rests (`× 0.1`);
- a moment between the colony's people comes more where its god is at work (`× 1.5`), still from their own belief (`× 0.35`);
- after any god's act, the other gods do not act for **6 days** (a quiet stretch; signs and moments at half);
- at most **2 gods** pursue an intention at a home at once, and a new one no sooner than **4 days** after the last.

The numbers chosen, per home and 60-day year at default settings (the simulation, held by `GodIntentionsTests`):

| Kind (a year) | Minds no god | Typical | Devout |
|---|---|---|---|
| Real acts | 2.6 | 3.6 (held: 3 to 6) | 5.2 (at most 8) |
| Signs | 4.0 | 6.9 (5 to 12) | 8.8 |
| Between the colony's people | 2.8 | 9.0 (6 to 13) | 11.6 |
| **All** | **9.3** | **19.5** (at most 28) | **25.6** |
| Intentions taken up | 6.2 | 8.4 | 9.3 |
| Days with two or more | 0.6 | 2.6 | 4.0 |
| Acts within 6 days of another god's act | 0% | 0% | 0% |

A typical colony meets a god's real act about every two to three weeks, each led up to by a sign or two, and something of
the gods about every three days in all, against more than one a day before. A devout colony draws more attention, one that
minds no god little. The way to play's lever on the gods still scales how often intentions are taken up.

### (d) Weight: what follows

- **The first sign is read.** A few hours after it, one of the colony at that home (not a scoffer; likelier one who believes readily or holds the god) says what they make of it, one sentence through `Speech.Say`
  ("I think the green one is warning us of something."), and the keeper writes it in the book as that person's belief
  (`GodLore.Believes`). It is right more often than not (55%, more for one who believes readily, never above 85%); a wrong
  guess is what the intention is easily taken for (a test for a punishment, a warning for a threat).
- **The act remembers the sign.** When the act comes and serves what was guessed, the book says it came as they said, and
  the one who guessed holds the god a little more (`PawnGods.Credited`).
- **The end is read.** When the arc ends, the keeper writes a line of how it went in their own words (answered, spurned or
  neither, by how the colony's standing with the god moved while it ran), attributed and possibly wrong.
- **The next arc remembers.** Answered leans the god's next intention to a reward, spurned to a punishment.
- **Someone is meant.** A test, a claim or a reward meant for one person (a devotee, the one who made a vow, a newcomer, the
  dying, one in despair, a newborn) leans the happenings that pick a person toward them.

### (e) The gods stay unseen

The intention is hidden state, like favour and the will: no window, no meter, no message names it. The player learns it only
through what the colonists notice, say and write: the guess said aloud, the keeper's lines in the book, attributed and
possibly wrong. Names follow the book's rules (`GodLore.Attribute`): a god the colony knows by name is named; else "the
green one", "something", "some say". A developer action writes each god's intention and stage to the log, for testing.

### What it touches

No new kind of event. `GodWill` gains overloads that carry the happening's place in an arc; every caller passes it. The
times (`Story/Times/`) get one seam, `GodIntentions.TimeLean(map)`, returning 1 for now. The gods' places are read through
one adapter (`GodIntentionPlaces`). Saved: the arcs (one a god at most) and the last 40 ended, the colony's last act; an old
save starts with none.
