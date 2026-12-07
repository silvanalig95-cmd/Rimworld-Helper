# A god walking on the map

What a shown god does while it walks on a home map (the player, 5 December 2026, of Tamiu: "while she's cool and
certainly having a godly presence, there isn't really any impact"). This is proposal A of `docs/HANDOFF.md` (the
gods' pass, the player's go of 6 December 2026: "start off with the gods"). The work deepens what is already there and
adds no new kind of event. The walk is the god's own stay, whatever brought it: the sacred animal, the sleeper woken,
a form risen. Nothing here adds a GodWill arc or changes how often gods come (`GodComings`).

## The audit (7 December 2026, before the work)

| # | Point | What existed | Missing or shallow |
|---|---|---|---|
| 1 | Its own places, and the Doing line | The beast wanders, follows its chosen, leads, or (Mog) keeps the graves. The stranger keeps its own business. | **Missing.** No god went anywhere for its domain. The Doing line was the game's "wandering". |
| 2 | Its domain's work where it stays | The gods' touch effects (`GodTouchEffects`) ran after occurrences and never where the god stood. Each god's map-wide presence (`GodPresenceOwn`) lasts while a presence lasts. | **Missing** for the walking god. |
| 3 | Colonists go to it by right-click | The sacred animal had Sit, Follow and Feed (`FloatMenuOptionProvider_SacredAnimal`). | **Shallow.** No kneel, offering, healing or question. No answer, and nothing in the book. |
| 4 | Those near feel it | `GodReactions.Passing`: people stop, look or pray, and one says a line. | **Shallow.** No lasting mood and no change to anyone's certainty. |
| 5 | Animals answer | A disguised god had followers. The beast's kin followed it, and so did colony animals of its kind. Calm animals lay down at the moment it came. | **Partial.** Predators kept hunting, no animal was healed, and no wild one walked with it or stayed. |
| 6 | The land and air about it | The 15 own gods' map-wide presences. | **Partial.** Nothing local near the god. No weather came with it, no warmth or cold, and fires were untouched. |
| 7 | Others on the map | Visitors stopped and prayed (`GodPresenceMath.ReactionTo`). | **Shallow.** No gifts, guests of its faith felt nothing, raiders were unaffected, and nothing steadied fighters. |
| 8 | It wants something while it stays | Nothing. | **Missing.** |
| 9 | Arrival, days, leaving; a body stays changed | Each stay had a coming and a going (the beast, the stranger, the woken, the risen). | **Shallow.** Every god body is despawned and discarded, so no body that carried it stays. |
| 10 | The colony remembers | Book lines at coming and going. `GodMarks` for led, struck and other moments. | **Partial.** Nothing for where it stood longest, and no shared memory of the stay. |
| 11 | Its light on the large portrait | `GodLight` is an Ethereal thing with a glower, and the portrait's lamp pass reads only buildings. | **Missing.** |

## What was built

Code: `Source/ColonyCouncil/Gods/Presence/GodWalk.cs` (the stay, the hour, the near-tick, the going),
`GodWalkAsk.cs` (the right-click and the answers), `GodWalkPatches.cs` (the finer piece) and `GodWalkMath.cs` (the
pure rules, tested). Defs and words: `Defs/GodDefs/Rimfolk_GodWalk.xml` and
`Languages/English/Keyed/Rimfolk_GodWalk.xml`.

**How it hooks in**
- A `GodWalkState` is saved on the avatar's hediff comp (`HediffComp_GodAvatar.walk`).
- The gods' hour (`GodsOnMapBook.Hourly`) runs `GodWalk.Hourly`.
- The avatar's own tick calls `GodWalk.Near` every 500 ticks, never every tick.
- `GodAvatar.Unmake` calls `GodWalk.Unmade` before the god is hidden.
- The book's walk lines (`CC_GodW_Saw_*`) are own-effect keys in `GodTouchMath.OwnEffectKeys`. Those who saw get the touch's moods, and no random touch effect is added on top.

**Per point**

1. **Its places.** When it is free (wandering, with no lord, not leaving within two hours), it sets out for one of its domain's places three times in five. It stays there 2 to 5 hours.
   - The places by domain: the fields, a sick bed, the walls or a turret, a workbench, the road at the gate, a grave, a dark roofed room by night (trees by day), the hearth, trees, the water, a powered machine, empty ground, or a wild herd.
   - Every age: a machine god in a colony without power goes to the workshop.
   - The Doing line (`JobDriver_GodAtPlace.GetReport`) says it, for example "standing by the campfire", "standing in the fields among the crops", or "going to the graves".
2. **Its work where it stands.** Every 4 hours at most, and three times a day at most:
   - crops grow on (Harvest), or wild plants (Wild), or plants in the rain (Storm);
   - an illness eases or a wound closes (Healing);
   - a hurt animal heals (Hunt);
   - walls, doors or turrets are mended (War), or benches and furniture (Craft);
   - a tired traveller is rested (Way), or a sleeper sleeps deeper (Night, at night);
   - flowers come up by a grave (Dead; VPE Flowers' kinds first, else the game's);
   - a low or cold hearth is filled or lit (Hearth);
   - fish are left on the bank (Waters; Odyssey's fish, else the plants by the water grow);
   - a broken machine runs again or a powered building is mended (Machine);
   - the dirt round it is cleared (Void).

   Each work shows with the god's own look: `GodTouchFx`, then Quiet Wonders by its domain, then the game's flecks. The first of each kind in a stay is told at once (`Tell.FromGod`), written in the book, and said aloud by whoever saw it. After that it is shown on the map only.

   A craft or machine god beside someone making a thing makes the piece one step finer, never past masterwork, at most once in 8 hours (a deep hook on `QualityUtility.GenerateQualityCreatedByPawn`).
3. **Going to it.** Right-click a shown god with a colonist selected. The options show their own icons: the god, the offering or the patient.
   - The choices:
     - **Kneel before it.**
     - **Bring it an offering.** The offering is `Offerings.Pick`: the best spare thing of the god's liking in the stores, drawn from the full mod pool by kind.
     - **Ask it to heal someone.** The three most hurt or sick of the colony are offered.
     - **Ask it a question.**
   - The visit: the colonist walks out, and it stands still for them. They kneel or lay the offering down, with prayer motes, and say one line. Then it answers (`GodWalkMath.Answer`, by their stance toward it and its temper):
     - its blessing (the god's own bless hediff, else the blessed mood);
     - something of its own left beside them (`GodGifts.LeaveFind`);
     - an inspiration of its kind;
     - the one asked for healed (most of all by the healer);
     - its words, in the old voice, over its head;
     - it does not look at them (it faces away);
     - it turns its back and walks off;
     - a scorned god in a black temper rears up, so a scoffer or one in dread runs. This happens only where the harm settings allow it.
   - What follows: a mood with five stages, a message, and a book line naming what was asked. An offering it takes goes into the book's gifts (`GodLore.Gave`, fate "Given"), and the colonist's belief moves (`PawnGods.SawTaken`). An offering taken warms its temper. A scoffer's ask cools it.
   - Limits: three answers a day, and each colonist once a day.
4. **Those near it.** Every hour, those of the colony within 12 cells who can see it get a half-day thought: awe (+4) for its devout, wonder (+1) or unease (-1) by its temper for others, fear (-4) for those in dread, and nothing for a scoffer. A firm believer of a faith that doesn't hold this god wavers by up to 0.006 certainty an hour, never below 0.4. Its devout grow steadier.
5. **The animals.** An animal near it follows it for an hour; the hunt's and the wild's gods draw them most. A wild one keeps on with it as its train. Every few seconds near it, a predator leaves off hunting, stands and faces it. A hurt animal near it heals, twice a day at most. A wild animal that walked with it a day or more may stay with the colony when it goes (35% for the hunt and the wild, 15% for others). It joins named, marked with `Rimfolk_GodCarried` (the god's name beside it), and calmer, with a letter and a book line.
6. **The land and the air.** Its weather comes with it, at most once a day and one day in four: the storm's god a thunderstorm (hard snow in the cold), the waters' rain or fog, the harvest's rain on a dry day, and the night's and the dead's fog. It never overrides a presence that holds the sky clear. Near it, a room warms (Hearth, Harvest, Craft, War) or chills (Night, Dead, Void, Waters). Fires steady near the hearth's, craft's and war's gods and go out near the others. Plants within 3 cells of the green gods grow on each hour.
7. **Others on the map.**
   - Guests whose people hold the god are glad of it (+5, daily).
   - Now and then a visitor near it walks over and lays something from their pack before it, twice a stay at most. It is taken in its light, and their people gain 2 goodwill.
   - Raiders within 8 cells falter (a short stun), and a few break and run, three a stay at most.
   - The war god doesn't scare raiders. It steadies the colony's drafted fighters within 10 cells (`Rimfolk_GodWalk_Steadied`: better aim and melee, steadier nerves).
   - Visitors stopping to pray was already there.
8. **What it seems to wait for.** After 6 hours in a stay, twice a stay at most, it may wait for something, shown by where it stands. It goes and stands there, and the Doing line says so. Whoever sees it says a line about it once, with one message. What it waits for: its domain's want first (a cold hearth, the unburied dead, a sick one untended, a broken machine, a ripe crop, a damaged wall), the unburied dead for any god, or else someone to come to it at its shrine.
   - **Done:** its temper warms, its hidden favour rises, and those near it get its blessing.
   - **Left for 30 hours:** its temper turns and its favour drops. Once a stay, at the harm budget's rate (`Harm.Roll(HarmKinds.Dangers, 0.6)`, then `HarmBook.Came`), it breaks a machine near it, wilts a strip of crops (to 35% of their growth) or frightens someone who may take a mild harm. This is shown, told and written in the book.
9. **The stay.** The arrival and the leaving stay as each kind of god already had them. The days in between are the work above. A body that walked with it and stays is changed: the animal that stays. The god's own body still vanishes as before (see the questions).
10. **What stays.** The place it stood longest becomes one of the god's marks (`GodMarks.Note`), if it stood there 8 hours or more: "stood by the hearth for two days". People visit and speak of it as they do the other marks. Those who were near it lately or went to it share the memory "the days {god} walked among us".
11. **The portrait.** A shown god within its light's reach (its look's glow radius) lights the large portrait of anyone near it in the same room or in the open. Its own colour comes from its side, stronger than a lamp, and day doesn't outshine it as it does a lamp (at most 35% less). The effects window names the god as the light.

## How often, a stay (never spam)

| What | At most |
|---|---|
| Works | 3 a day, so 9 in a three-day stay. Each kind is told and written once a stay, so a god shows its work 9 times and tells it 1 to 3 times. |
| Places | One every few hours, with no message (the Doing line only). |
| Waits | 2 a stay, each with a line and a message when seen and a message when met or left. |
| Anger | 1 act a stay, at the harm budget's rate. |
| Weather | 1 a day, one day in four. |
| An animal healed | 2 a day, told once a stay. |
| A wild one stays | 1 a stay, after a day or more with it. |
| Gifts from visitors | 2 a stay. |
| Raiders who run | 3 a stay. Fleeing is told once, steadying once. |
| Answers | 3 a day for the whole colony, each colonist once a day. |
| A finer piece | 1 every 8 hours. |
| A remembered place | 1 a stay. |

Moods near it are thoughts only, with no messages.

## Not tried in the game

- The places reached and the Doing lines, especially a beast in a walled base. Doors keep a beast out, and `Reach` tries a few cells.
- The audience job's look: the god holding still, the kneeling, the laid offering.
- Every domain's work on a real map.
- The weather change and the warmth or chill in a room.
- A predator breaking off a hunt.
- Raiders faltering.
- The finer piece message.
- The visitor's gift walk.
- The animal that stays.
- The god's light on the portrait.

## Questions for the player

These are in the lead's report:
- the colony's daily cap on answers;
- whether an ignored want may bring an act;
- the animal that stays;
- whether the god's own body should stay behind.
