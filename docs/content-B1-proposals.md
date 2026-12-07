# Content B1: the peoples' events and their visitors, asked the four questions (proposal, 7 December 2026)

Part of the content pass "B, the same pass over each kind" (`docs/HANDOFF.md`): the peoples' events and the peoples'
visitors and camps, the things the player meets most after the storyteller's own. Proposals 1 to 4 are built (7
December 2026, not released; the HANDOFF entry "the visitors' gaps"); the rest is not. Each proposal
deepens what is already there (no new kinds of events) and answers the four questions: what it changes on the map, who
reacts, what the player and the colonists can do, and what follows. The list is ordered by how often the player would
meet it, the most common first. The questions for the player are at the end, ready for the questions page.

## 1. Census

### How often the peoples' events come

At the default settings Rimfolk's own events come at most 0.14 a day, about 8.4 a year (`docs/review-storyteller-pace.md`;
in the player's save fewer). The peoples' events hold about a quarter of all drawable Rimfolk event weight (102 of 399,
over 559 events), so **about two a year in all**, more with a people bound to the colony (`PeopleTies.EventFactor` x1.5)
and fewer with one the colony broke with (x0.67). Many need something on the map first (a death, a wreck, a strayed
animal, a storm); when that is missing their turn goes to the others. A single event at base chance 0.5 comes about once
in 95 years, so no single event is common: what the player meets often is the group, and the visitors it brings.

Beside the drawn events, 31 "watches" come on their own when something happens on the map. These are the most common
peoples' moments of all: the hospitaller order's litters after a raid with raiders left downed (0.45 a raid, at most
every 15 days, so up to three a year), the Choir's listener at a long mental break (0.5, at most every 20 days), the
Wardens at a manhunting pack (0.4), the Republic's medal after a deed (0.5), the vote observer at an election (0.5), the
ration post in a famine (0.5), the thorn-guards at a canopy fire (0.6), the storm-walkers in a drought (0.5), and the
follow-ups (the guild coming for its commission, a contract due, a crater egg grown, a hard birth).

### The groups as the code groups them

| Group | Defs and code | Events | Base chance in all | A year, roughly |
|---|---|---|---|---|
| Callers and lore (A, C) | `Rimfolk_Events_Peoples.xml`, `PeoplesC.xml`, `PeoplesLore.xml`; `PeoplesCallers.cs`, `PeoplesLore.cs` | 11 | 7.0 | 0.15 |
| Touchpoints at the gate (D to G) | `Rimfolk_Events_PeoplesD/E/F/G.xml`; `PeoplesD.cs` to `PeoplesG2.cs` | 49, all drawn | 46.8 | 1.0 |
| The peoples' own events, rounds 1 to 10 | `Rimfolk_Events_PeopleEvents*.xml`; `Peoples/Events` to `Events10` | 109 (78 drawn, 31 watches) | 37.3 | 0.8, plus the watches |
| Content round 10 and the footsore palmer | `Rimfolk_Round10_Peoples.xml`, `PeoplesReview.xml`; `Round10/R10PPeoples.cs` | 11 | 4.9 | 0.1 |
| Asks (missions) | `Rimfolk_Missions_Peoples*.xml` | 20 | 0.3 each | a small share of the missions |

The most likely touchpoints (base chance 2): the lantern at the crossroads (a beast killed one of the colony), a stray
brought home, the Wheel and the wreck, the guild coming for its commission, the union's strike. Then at 1.5 the bell for
the dead, the bell-keeper's funeral, a tree for the dead and a lineman in the storm.

Systems of the peoples that bring no letter but are met all the time: their own caravans and visitors (the game's,
`Patch_RiseFallCaravans`), their calling camps, their gifts on pawns (`PeopleGifts`), their casters (`PeoplesMagic`),
their ages and arisings, their towns (`WheelTowns`), the radio (`ConsoleRadio`), and their errands (`PeopleErrands`).

### The four questions, per group

Counted from the defs and the code (`DilemmaEffect_Thought` or `thought`, `journal`, `notable`, `DilemmaEffect_Remember`,
colony-wide effects; in code `GiveThought`, `AddChronicle`, `FactionMemory.Note`, Quiet Wonders calls, speech).

| Group | On the map | Who reacts | What you can do | What follows |
|---|---|---|---|---|
| Callers and lore | has (callers walk to the gate, tend, teach) | thin (4 of 11 bring the colony together) | has | thin (6 thoughts, 6 journals; their people note nothing) |
| Touchpoints D to G | has (work at a wreck or a carcass with sparks or dust; 22 Quiet Wonders calls) | thin (the one colonist named and the visitor; 5 of 49 bring the colony) | has (three answers each, most with a way to send them off) | thin (their people remember 2 of 49; thoughts in 4 defs and 7 places in code; journal in 9) |
| Rounds 1 to 10 | has (63 Quiet Wonders calls, 128 spoken lines) | thin (17 thoughts in code, 4 colony-wide in defs) | has | partly (55 memory notes; 9 in the chronicle; no journal; the litters' count is written and never read) |
| Round 10 and the palmer | has | thin (2 spoken lines) | has | has (8 remembered) |
| All 180 | | | | 169 have no thought in their defs, 165 no journal, 123 are kept out of the chronicle |

### Visitors and camps, briefly (only what is left after the NPC mind rounds 1 to 7, 0.421.0 to 0.441.0)

- **Their caravans and visitors** (a good share of the game's 6.8 trade caravans and 5.4 visiting groups a year): on the
  map has; who reacts thin; what you can do has; what follows has (the NPC mind's memories and greetings).
  - Seven callings have no ways of their own in their free hours or their wants (`IdleHoursMath.CallingFactor`,
    `NpcMindMath.WantWeight`): the Wheel (salvagers), the Signal Line (linesmen), the Deepwell Union (drillers), the Last
    Republic (citizens), the Hollow Fleet (crew), the Lattice (mechanitors) and the Sunken Vault (vaultfolk). They only
    buy by their calling (`VisitorTradeMath`); their hours are everyone's.
  - Only Rimfolk's own visits and the camps stand with the colony in a raid (`VisitorBrave`); the game's visitors and the
    peoples' event visitors do not.
  - The colony's animals take no notice of strangers or their animals (`AnimalBonds` has rivals only among the colony's
    own).
- **Event visitors at the gate**: while their letter waits for an answer they are "held by a story"
  (`VisitorTradeGuests.HeldByStory`, `IdleHours.WhyNot`), so they only wander at the spot; and every event visitor is a
  new face (`Arrivals.Make` makes a new pawn each time), so nobody of a people is ever met twice through its events.
- **Their camps** (about 1.5 camps a year at the default): mostly has, after the NPC mind rounds.

## 2. A rule fix first, whatever the order

### 0. Their gifts from the full mod pool and by the age (S)

- **Deepens**: gene work at the gate and the Helix Works' other gifts, the hospitaller order's limb, the peoples' gifts on
  pawns.
- **What is wrong now**: the gentle genes the Helix Works offer are the base game's only (`PeoplesGMath.Offered`:
  Immunity_Strong, WoundHealing_Fast, Superclotting and the like), though the player's active mods add more that fit
  (Alpha Genes' AG_AcidImmunity, AG_AdaptiveBiology, AG_FrostbiteResistance and others). The limb the order fits for a
  lost foot is a peg leg (`PeopleEventsMath.LimbRecipe`) where the game's own wooden foot fits; for an arm before the
  industrial age there is nothing, where Alpha Implants' crude wooden limb may fit (its body part to be checked).
- **On the map**: the same events and play-out, with what the colony's world actually has.
- **What follows**: as now.
- **Harm**: none.
- **Files**: `Peoples/PeoplesGMath.cs` (`Offered`), `Peoples/Events/PeopleEventsMath.cs` (`LimbRecipe`), checked against
  `docs/player-mods/` (active rows) and `Tools/poolcheck.py`.

## 3. Proposals, the most often met first

### 1. Each people's own ways at the colony (S to M)

**Built** (7 December 2026, not released): as written, in `Visitors/IdleHoursWays.cs` (`IdleDoing.Ways` and `Kit`,
`WaysKind`, `IdleHoursMath.WaysOf`); the good thoughts are `Rimfolk_VisitorLookedIn` and `Rimfolk_VisitorTookInterest`,
the shop talk is the outsiders' talk on work (`OutsiderTalk.ComeOver`).

- **Deepens**: the game's caravans and visitors of the 23 peoples, and their camps, in their free hours.
- **On the map**: the seven callings without ways of their own get them, and a few of every calling's ways touch the
  colony's own things, where the colony has them: the Wheel's people look over worn furniture and tools and say what
  wants mending; the Signal Line's stand at the comms console; the Deepwell Union's at a mined-out face or a drill; the
  Lattice's beside the colony's mechanoids; the Hollow Fleet's watch the sky at night or stand by a shuttle or a ship
  part; the Sunken Vault's keep under a roof and stay near the walls; the Last Republic's read the colony's notices and
  sit at a table to talk. The callings that have ways get one such touch too: the order's hospitaller looks in on a
  colonist in a sickbed, the bell-keeper stands at the colony's graves, the Mossborn at a big tree. Shown by their Doing
  line, one spoken line where a colonist is near, and the game's own animations.
- **Who reacts**: the colonist whose thing is looked at or who lies in the sickbed (a short good thought when the visitor
  is liked); colonists of the same skill come to talk shop (the NPC mind's chat, with the calling's topic).
- **What you can do**: nothing new to answer; a mending offer goes through the trade the visit already has.
- **What follows**: what the NPC mind already keeps (their memory of the colony, the greeting next time).
- **Harm**: none.
- **Files**: `Visitors/IdleHoursMath.cs` (`CallingFactor`), `Visitors/IdleHours.cs` (the doings and their spots),
  `Camps/NpcMindMath.cs` (`WantWeight`), `Camps/NpcMind.cs`, the Doing and talk lines in `Languages` and
  `Defs/FlavorPoolDefs/Rimfolk_Talk_Lines_People.xml`.

### 2. The colony's animals notice strangers (M)

**Built** (7 December 2026, not released): as written, with the player's answer to question 5 (an animal already
bad-tempered may also nip a visitor, at the harm budget's rate: `HarmKinds.StrangerNip`, a message, their people's
"nipped"), in `Animals/StrangerAnimals.cs` and `StrangerAnimalsMath.cs`; an animal remembers a visitor who petted it
for 120 days (`AnimalBook.visitorFriends`).

- **Deepens**: every visitor, caravan, camp and event visitor that comes with animals or meets the colony's.
- **On the map**: a dog barks at a group coming in at the edge (the log line and the sound over its head, as rivals do
  now); a colony dog and a visiting dog sniff, play or growl, by their tempers; a herd shies from a visiting predator
  (a warg on a lead, a tamer's bear); a child visitor plays with a colony dog; a tamer or herder visitor pets the colony's
  animals. Shown with `AnimalBonds`' own sounds (`HissKey` by family) and the game's heart and anger icons.
- **Who reacts**: the colony's animals by family and temper (`AnimalTempers`); their master comes over when they growl;
  visitors of animal callings (tamers, herders, Wardens).
- **What you can do**: a handler calls an animal off (the game's own release and recall); keeping dogs penned keeps the
  peace.
- **What follows**: an animal remembers a visitor who fed or petted it (`AnimalTempers.Noted`) and greets them at their
  next visit; the visitor's people's memory of the colony is unchanged.
- **Harm**: rarely two animals scuffle (a scratch or a bite, about once in a few years, the game's own animal fights as
  the measure); never a person. See question 5.
- **Files**: `Animals/AnimalBonds.cs` (`Squabble`, `HissKey`, `Family`), `Animals/AnimalTempers.cs`, `Visitors/IdleHours.cs`
  (the hourly look at who arrived), `Integrations/SocialLog.cs`.

### 3. While they wait at the gate (M)

**Built** (7 December 2026, not released): as written, in `Visitors/VisitorGate.cs` and `VisitorGateMath.cs` (the
colony's people coming over, the child's watch, keeping away) and `IdleGroup.Answer` (what they do, within eight cells).

- **Deepens**: every peoples' event that brings a visitor (about 140 drawn), and all other Rimfolk events that hold a
  visitor for an answer.
- **On the map**: a visitor held only by an open letter does something of their calling within about eight cells of the
  spot, so the letter's play-out still finds them: sharpens a blade, mends a strap, prays, sings, writes, sees to their
  beast, lays out their tools or goods. Shown by their Doing line ("waiting for an answer, mending a harness").
- **Who reacts**: colonists at leisure who are curious, social or children come to look and talk (the outsiders' talk,
  with the event's topic: the wreck, the dead, the storm); a colonist who dislikes strangers keeps away.
- **What you can do**: answer sooner or later as now; the talk is the colonists' own.
- **What follows**: a talk that goes well makes a pair in the outsiders' book (`OutsiderBook.Pair`), which proposal 11
  uses for the face that comes back.
- **Harm**: none.
- **Files**: `Visitors/IdleHours.cs` (`WhyNot`), `Visitors/VisitorTradeGuests.cs` (`HeldByStory`),
  `Visitors/IdleHoursMath.cs`, `Outsiders/OutsiderTalk.cs`, `Outsiders/OutsiderBook.cs`.

### 4. Armed guests stand when raiders come (M)

**Built** (7 December 2026, not released): with the player's answer to question 4 (also the game's visitors and the
caravans' guards), in `Visitors/GuestStand.cs` and `GuestStandMath.cs`. Unlike the plan, nobody moves to a lord of their
own: the guests keep their group's lord and only their duty changes while the raid lasts (the game's hunting of
enemies), so a visit and a caravan go on as before afterwards; the fallen waiting for a grave are kept in
`VisitorTracker.fallen`.

- **Deepens**: the peoples' event visitors at the gate (the Wardens, the Ashen Banner, guards and escorts), the game's
  visitors and, by question 4, the guards of trade caravans.
- **On the map**: by the same rule Rimfolk's visits and the camps use now (`VisitorBrave`, `NpcGiveTakeMath.BraveChance`:
  armed, of a fighting calling or brave, not in a bad mood), some stand with the colony near the gate while the raid
  lasts, the rest take cover. Shown by their Doing line, one spoken line when they take up their place, and a message
  naming who stood.
- **Who reacts**: the colonists who fought beside them; the raiders (the game's own targeting).
- **What you can do**: fight beside them; rescue and tend a downed guest (the game's own).
- **What follows**: their people note it (a deed of theirs for the colony, the `their:owed` memory); a colonist who fought
  beside one makes a pair in the outsiders' book; a guest who falls can be buried by the colony, which their people
  remember (`mourned`).
- **Harm**: the game's combat, at the raid's own rate: a guest can be hurt or killed.
- **Files**: `Visitors/VisitorBrave.cs` (`Stands`, `Over`), `Camps/NpcGiveTakeMath.cs` (`BraveChance`), `PaceVisit.cs`
  (`LordJob_VisitOnErrand`; a lord of their own while the raid lasts, as `PeoplesD.Gather` moves visitors under one), the
  visitors' hourly in `Visitors/VisitorTracker.cs`, `World/FactionMemory.cs`.

### 5. After a fight: the litters, the bell and the wreck (M)

- **Deepens**: the hospitaller order's litters (the most common watch, up to three a year), the bell for the dead, the
  Wheel and the wreck.
- **On the map**: the bearers lift the downed raiders with a word ("He'll live if we're quick."), dust at the litters and
  a lamp after dark (Quiet Wonders' dust and lantern, the game's own otherwise); the bell is rung once over each grave
  with a sound and a light rising from it (`QWPeople.Remembered`).
- **Who reacts**: colonists who fought nearby stop to watch; a kind colonist gets a short good thought when raiders are
  carried off, a bloodlust colonist a sour one (the game's own traits); a colonist who was hurt by those raiders says one
  line.
- **What you can do**: let them carry the raiders, keep the raiders as prisoners, or send the bearers away, as now.
- **What follows**: the raiders' people note it (`tended` when carried off, which their raid letters can show through
  `their:rescued`); the order notes it too; the order's count of carried and kept (`PeopleEvents3Book.carried` and
  `kept`), written now and never read, is read by the order's later letters and its sickhouse ("you let us carry nine of
  theirs"), so the event's words, "the order writes it down", come true. The bell's graves are noted as `mourned` by the
  raiders' people.
- **Harm**: none new; the watch only comes after the fight.
- **Files**: `Peoples/Events3/Litters.cs`, `Peoples/Events3/PeopleEvents3Book.cs`, `Peoples/PeoplesD.cs`
  (`HappeningWorker_BellForTheDead`), `Peoples/PeoplesD2.cs` (the wreck), `World/FactionMemory.cs`,
  `Interplay/Interplay_World.cs` (`AddMemoryTags`), `Integrations/QWSweep.cs`, `Defs/ThoughtDefs/Rimfolk_Thoughts_PeoplesD.xml`.
- **Built (7 December 2026, not released)**: as above, in `Peoples/After/` (`PeopleAfter.Lifted`, `LitterWalk`,
  `LittersDone`, `LaidToRest`; `PeopleSigns.Buried`, `WreckStripped`). Changed from the proposal: the raiders' people note
  a new kind, `carriedOff` ("let 3 of their wounded be carried off to a sickhouse"), since the colony did not tend them,
  counted among the rescues `their:rescued` reads; the Bell's graves a new `laidToRest`; the order's book is read out by
  its visitors at the gate (`Rimfolk_Pool_AfterOrderBook`), not its letters; the bell's light is `QWPeople.Rung`.

### 6. What they remember of us (S to M, mostly data)

- **Deepens**: the 49 touchpoints at the gate and the callers, where their people remember 2 of 49 answers now.
- **On the map**: nothing new at the time; later, the people's own letters, visitors and raid letters read differently.
- **Who reacts**: the visitor's people, and through `their:grateful` and `their:grudge` every text of theirs that has
  those variants already.
- **What you can do**: as now; the answers simply count.
- **What follows**: each warm answer notes a deed with the kinds the memory already has (`welcomed`, `lentHands`,
  `learnedHere`, `gaveGift`, `tended`, `mourned`), each cold one `refused` or `slighted`; the region window's "What they
  remember" cards show them.
- **Harm**: none.
- **Files**: `Defs/IncidentDefs/Rimfolk_Events_PeoplesD.xml` to `PeoplesG.xml`, `Rimfolk_Events_Peoples.xml`,
  `PeoplesC.xml` (`DilemmaEffect_Remember`), `World/Workers_Remembered.cs`, `World/FactionMemory.cs` (`Kinds`).
- **Built (7 December 2026, not released)**: by a rule, not hand edits: `PeopleAfterMath.Answers` reads every option of
  the 60 touchpoints and callers, and `DilemmaEffect_PeopleAfter` is added to each at load. 115 warm answers noted (new
  kinds `metAtGate` 4 and `nursed` 8, beside `traded`, `lentHands`, `gaveGift`, `sheltered`, `mediated`, `foundLost`), each
  naming the colonist who went; 56 refusals noted `turnedAway` (proposal 8). The answers that already noted a deed are
  left as they were (no memory given twice).

### 7. The colony remembers too (M, mostly data)

- **Deepens**: the main beats of the peoples' events: a gift received, a lesson, work beside a master, a funeral, a
  rescue.
- **On the map**: the colonist named in the answer gets a thought for the main beats (169 of 180 events have none in
  their defs); the colonist's journal gets a line (165 have none; first person, as the journal pools write now); the
  colony's chronicle keeps the gifts and the rescues (123 are kept out of it now).
- **Who reacts**: the colonist named; for the colony-wide beats (a funeral, a feast at the gate) those who came.
- **What you can do**: as now.
- **What follows**: the Story tab, the chronicle and the yearly letter show what the peoples did for the colony.
- **Harm**: none.
- **Files**: the peoples' `Defs/IncidentDefs`, `Defs/FlavorPoolDefs/Rimfolk_Lines_Peoples*.xml` (journal pools),
  `Defs/ThoughtDefs/Rimfolk_Thoughts_Peoples*.xml`, the `notable` flag in the `HappeningExtension`s.
- **Built (7 December 2026, not released)**, for the 60 touchpoints and callers of proposal 6: 33 answers give the
  colonist a memory (a lesson, work beside a master, a funeral, a rescue; `Rimfolk_Thoughts_PeopleAfter.xml`), 28 write a
  journal line (`Rimfolk_Journal_After`, where the event has none), and the chronicle keeps a gift or rescue the event
  would leave out (one of the 60; the others are notable already). The peoples' events of rounds 1 to 10 are not done.

### 8. A refusal remembered softly (S)

- **Deepens**: the refusal most of the peoples' events have (165 of 180 have an answer that sends the visitor away).
- **On the map**: the next visitor of that people says one line about the last time ("We came about the wreck last
  spring; we know you're busy."); a welcome after a refusal is greeted the same way.
- **Who reacts**: that people's visitors and letters.
- **What you can do**: refuse freely as now; welcome them back to mend it.
- **What follows**: a light `refused` note that fades in about a year; by question 3, nothing more or a little more.
- **Harm**: none.
- **Files**: `Strangers/StrangerEffects.cs` (`DilemmaEffect_SendAway`), `World/FactionMemory.cs`,
  `Interplay/Interplay_World.cs` (`AddMemoryTags`), the gate events' lines.
- **Built (7 December 2026, not released)**, lightly as the player answered: `turnedAway`, weight 2 and slight (not a
  wrong for the gods' health), gone in about a year; the next visitor of that people says one line about it, two days on
  at the soonest and once (`Rimfolk_Pool_AfterTurnedAway`, by the season), and a warm answer after it sets it aside with
  a welcome line (`Rimfolk_Pool_AfterWelcomeBack`). Not in their letters.

### 9. Their moments shown (S to M)

- **Deepens**: the touchpoints at the gate whose answer has no sign on the map now beyond the walk.
- **On the map**: one sign for each answer's key moment: the bell rung (a sound and a light rising), the lantern lit (a
  light that stays, `QWSweep.LanternLight` or the game's), a gift handed over (sparkles, as `QWPeople.Granted`), a
  reading of the glass (a shimmer at the roof rod, `QWSweep.Glass`), a mast raised (sparks at the top, `QWSweep.Sparks`).
  Quiet Wonders' effects by name, the game's own as the fallback.
- **Who reacts**: colonists near enough to see it look up (a short Doing line).
- **What you can do**: as now.
- **What follows**: nothing new; it shows what the words say.
- **Harm**: none.
- **Files**: `Peoples/PeoplesD.cs` to `PeoplesG2.cs`, `Integrations/QWSweep.cs`, `Integrations/QWPeople.cs`.
- **Built (7 December 2026, not released)**: 29 moments (`PeopleAfterMath.Moments` and `InCode`, `PeopleSigns`): the
  bell, the Warden's lantern, the bell-keeper's lamp, a name read, a tree planted, the glass read, a gift handed over, a
  stray home, the mast raised and climbed, the rod set, the wreck stripped; Quiet Wonders' effects by name, the game's
  own when it is off; up to three colonists in sight stop four to eight seconds (`Rimfolk_After_Watch`, a Doing line each).

### 10. Onlookers at their work (M)

- **Deepens**: the events where a people works on the map: the Wheel stripping a wreck, the Wardens skinning a beast, the
  lineman at a mast, the union's drill, the mech-tender, the road laid in round 10, the hospitallers' sickroom.
- **On the map**: colonists at leisure (`NpcTogether.ColonistFree`) come to watch for a while, with recreation, a Doing
  line ("watching the Wheel strip the wreck") and one spoken line; a colonist of the matching skill learns a little; a
  child watches longest.
- **Who reacts**: the workers say a word to an onlooker; the visitor's people's mind notes the colonist who watched.
- **What you can do**: as now; free time spent watching is the colonists' own.
- **What follows**: a little skill, a pair in the outsiders' book for one who talked to the workers.
- **Harm**: by question 6, rarely a small burn from a spark at a wreck or a bruise at a skinning (about one time in
  thirty), shown with a message.
- **Files**: `Peoples/PeoplesD.cs` (`JobDriver_PeoplesWork`), the rounds' work jobs, a watching job beside them,
  `Camps/NpcTogetherJobs.cs`, `Outsiders/OutsiderBook.cs`.
- **Built (7 December 2026, not released)**, with the small risk as the player answered: 34 jobs of 14 work drivers
  (`PeopleOnlookMath.Work`, `PeopleOnlook`, the job `Rimfolk_After_Onlook`). When one starts, half the time up to two
  grown colonists at leisure and one child within 45 cells come to watch, at most once in eight hours for each people on
  a map; 800 to 1,700 ticks (a child 1.6 times as long), recreation, a Doing line and one spoken line, a little skill for
  one who knows the trade (3 or a passion), and most of the time (0.7) the worker's word to them, kept in the outsiders'
  book. A burn at a wreck or a bruise at a skinning one time in thirty (`HarmKinds.Onlook`, in the harm budget), with a
  message.

### 11. When one of ours dies (M)

- **Deepens**: the bell-keeper's funeral, a tree for the dead, the Roll read at the grave, the lantern at the crossroads.
- **On the map**: at the vigil the one who was closest to the dead says one sentence and the others stand; the dead's
  bonded animal comes to the grave (its grief already finds it, `AnimalBonds`); memory lights in the dead's colour and a
  candle at the grave at dusk (`QWPeople.Remembered`, `QWPeople.Candle`); the Mossborn's tree is the dead's tree, named
  in its inspect line.
- **Who reacts**: the closest, the friends, the bonded animal; a second people coming for the same dead knows the first
  came ("The Bell has rung for her already; we will stand with you too.").
- **What you can do**: stand the vigil or not, as now; a cut order on the dead's tree asks first.
- **What follows**: the people note `mourned`; by question 7, felling the dead's tree is felt by the dead's friends and
  the Mossborn remember it.
- **Harm**: none.
- **Files**: `Peoples/PeoplesD.cs` (`HappeningWorker_BellFuneral`), `Peoples/PeoplesE.cs` (`MossPlanting.GraveTree`),
  `Peoples/PeoplesE2.cs` (the Roll), `PlayOut/PlayOutGroupEffects.cs` (the vigil), `Integrations/QWPeople.cs`,
  `Animals/AnimalBonds.cs`, `Nature/TiesLand.cs` (a kept tree as `TiesBook.kept` does).
- **Built (7 December 2026, not released)**, with the felled tree felt and remembered as the player answered
  (`PeopleMourn`, `PeopleLateMath`): at the Bell's funeral, the Roll read, the Mossborn's sapling or a vigil kept, once a
  grave in twelve hours, the one closest to the dead (partner, kin, or a friend at opinion 20) says one sentence
  (`Rimfolk_Pool_MournClosest`), lights rise in the dead's colour (`QWPeople.RememberedIn`, the game's glow without
  Quiet Wonders), a candle burns through the night, and the bonded animal comes to lie by the grave
  (`AnimalBonds.ComeToGrave`). The warm answers of those four events note `sharedGrief` (4) named for the dead; a second
  people within 60 days says they know the first came (`Rimfolk_Pool_MournSecond`). The Mossborn's tree is the dead's
  (`PeopleAfterBook.deadTrees`, twelve kept): its inspect line names them, a cut or chop order asks first, and felled it
  gives the dead's friends `Rimfolk_Mourn_TreeFelled` (-4, six days) and the Mossborn `felledGraveTree` (a wrong, 4).

### 12. The same face comes back (M to L)

- **Deepens**: every peoples' event that brings a visitor, over the years.
- **On the map**: each people keeps one known face (or two, by question 2): someone whose answer went well or who worked
  or talked with a colonist. Their later events cast that person when the kind fits, instead of a new one, and they are
  greeted by name and ask after the colonist they knew.
- **Who reacts**: the colonist they knew (a short good thought, a greeting), others who met them.
- **What you can do**: as now; a cold answer loosens the tie, as with the colony's regulars.
- **What follows**: the World page's line of the people the colony keeps up with names them; when they die out in the
  world, their people say so.
- **Harm**: none.
- **Files**: `Happenings/Regulars.cs` (`Regulars.Note`, `Pick`, the kind keys; the list is capped by
  `RegularMath.KeepMax`, so no new saved collection), the `regular` field of the peoples' `HappeningExtension`s,
  `Happenings/Workers_Visitors.cs` (`MakeGroup`), `Happenings/HappeningHelpers.cs` (`Arrivals.Make`),
  `Outsiders/OutsiderBook.cs`.
- **Built (7 December 2026, not released)**, one face per people as the player answered (`PeopleFaces`): kept with the
  regulars (kind `face`, four peoples at most, apart from the road's five), from a warm answer at the gate or a warm talk
  with a colonist. The peoples' touchpoints and callers, all but six whose visitor is not come to visit
  (`PeopleLateMath.NoFace`), cast them half the time when the kind, sex and age fit and ten days have passed since their
  last visit; a casting that doesn't end with them as the visitor is cast again without them. The colonist they knew
  greets them by name (walking over after two hours if no moment comes), they ask after them, and the colonist has a small
  good feeling (`Rimfolk_Face_Back`); of a friend away or dead they say so. Forgotten after 240 days unseen or cold
  answers; a death out in the world is told by their people's next visitor within 60 days, with a message; the World
  page's line names them.

### 13. Their gifts carried through life (M)

- **Deepens**: the peoples' gifts: the order's limb, the herders' beast, the Mossborn's seed, the Lattice's mechlink, the
  Helix Works' genes, the gifts on pawns (`PeopleGifts`).
- **On the map**: the people's next visitor, of any event, asks after the gift in one sentence when the colonist is on
  the map ("How is the hand?"), and the colonist answers by their mood.
- **Who reacts**: the gifted colonist; the people.
- **What you can do**: as now.
- **What follows**: a line in the gifted colonist's Story tab ("fitted with a wooden hand by the hospitaller order");
  when the gift is lost (the beast dies, the limb is destroyed), the people hear of it at their next visit and say one
  line.
- **Harm**: none.
- **Files**: `Peoples/Events/PeopleEventsBook.cs` (`gifts`, `Given`), `UI/ITab_Pawn_Story.cs`, `Peoples/PeopleGifts.cs`,
  `Peoples/Events/OrderLimb.cs`, `Peoples/Events/HerdersBeast.cs`.
- **Built (7 December 2026, not released)** (`PeopleCarried`, `PeopleAfterBook.carried`, 24 kept): nine gifts that
  stay with a colonist are kept as carried: the order's limb, the enclave's and the vault's surgery, the Lattice's
  mechlink and link, the herders' beast, the Mossborn's tree or healroot patch, the Helix Works' gene taken out and kind
  written in. The people's next visitor, of any event and two days on at the soonest, asks after it in one sentence when
  the colonist is on their map (the colonist walks over after three hours if no moment comes), and the colonist answers
  by mood (good from 0.65, poor under 0.35); again at most once a year (60 days). A part gone, a beast dead or a tree no
  longer standing is lost: their people hear of it at their next visit and say one line, to the colonist or, with them
  away, to whoever is beside them, with a message. The Story tab shows each gift as a tag in the people's colour with
  their icon and a line ("Fitted with a peg leg by ..."), faint once lost. Not the people's own magic gifts
  (`PeopleGifts`): those are on their own people, not the colony's.

## 4. Questions for the player

1. **Which comes first?**
   - The visitors' gaps (proposals 1 to 4: each people's ways, animals and strangers, waiting at the gate, armed guests).
   - The peoples' events' after-effects (5 to 9: after a fight, their memory and ours, refusals, signs on the map).
   - A bit of both in one round.
   - Recommended: the visitors' gaps first, as the player meets them most; the after-effects next.
2. **Known faces: how many per people?**
   - One known face per people.
   - Up to two per people.
   - None; always new faces, as now.
   - Recommended: one, so each face means something and the list stays small.
3. **Should a refusal cost anything?**
   - Lightly: a note that fades in about a year and one line from their next visitor, no more.
   - Nothing, as now.
   - Firmer: three refusals in a year make that people come less for a season.
   - Recommended: lightly.
4. **Armed guests in a raid: who stands with the colony?**
   - Only the peoples' event visitors and Rimfolk's own visits.
   - Also the game's visitors and the guards of trade caravans.
   - Leave it as it is.
   - Recommended: also the game's visitors and caravan guards, by the same rule (armed, brave, not in a bad mood).
5. **Animals and strangers: may it come to a scuffle?**
   - Yes, rarely: two animals may scuffle, a scratch or a bite at most, about once in a few years; never a person.
   - Only sounds and chasing off, no hurt.
   - Yes, and an animal that is already bad-tempered may also nip a visitor.
   - Recommended: yes, rarely, animals only.
6. **Onlookers at their work: a small risk?**
   - Yes, rarely: a small burn or bruise about one time in thirty, shown with a message.
   - No risk; watching is only recreation and a little learning.
   - Recommended: yes, rarely.
7. **The dead's tree: what if the colony fells it?**
   - The dead's friends feel it and the Mossborn remember it; a cut order asks first.
   - Only the asking first, no thoughts.
   - Leave it an ordinary tree.
   - Recommended: the friends feel it and the Mossborn remember it, with the asking first.
