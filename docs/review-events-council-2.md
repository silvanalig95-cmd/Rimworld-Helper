# Second review of the council's questions and the events (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens", and the standing request for reviews: "regularly reviewing what you have already added to the games ...
testing whether everything works properly as intended, whether it actually has also impacts on the game and it's not just
flavor". The first review of the council's questions and the events (`docs/review-events-council.md`, 0.320.0) went piece by
piece. Since then content rounds 8, 9 and 11 added many questions and events, and other reviews changed the frame around them
(the storyteller's pace, 0.367.0: questions and drawn events wait out a fight; the gods' will; the mood balance, 0.370.0).
This second review looks at the frame as a whole: what the questions and events are about and when and where they come,
which tell the same story twice, the frame's own rules, and the answers nobody would ever pick or always pick. Round 11's
own pieces are left to their own review, running at the same time.

Read: every council question (370, with the lines LetterVariantsDefs merge into them) and every Rimfolk event on the map
(465 with a HappeningExtension, the personal stories', missions' and storylines' own cards left to their frames), the
council's frame (`Dilemmas/Dilemmas.cs`: the schedule, the aftermath of a raid, the questions of their moment, the forced
asks of the calendar, the land, the lives and the player's own acts; the answer), the events' frame
(`Happenings/IncidentWorker_Happening.cs`, `Happenings/Happenings.cs`: the storyteller's draw, Rimfolk's own timer, the
answer), the question gap (`Lean/LetterGap.cs`), the play-outs' guards (`PlayOut/`, `OwnHappenings.Held`), and every effect
class that gives a job outside the play-out frame.

The fixed rules are kept by `Tools/Tests/ReviewEventsCouncil2Tests.cs`.

## How it was measured

`Tools/event_coverage.py` (new, beside `impact_audit.py` and `dilemma_balance.py`) sorts every question and event by its
main subject (a word count over its name, openings and answers' labels: rough, for counting), the seasons its def allows
and the openings written for a season, the lands its lines are written for and whether its worker reads the land in code,
the ages with an opening of their own and any age no opening fits, and what its answers carry (impact_audit's kinds). It
lists near-duplicates (two questions or two events whose words are alike by a TF-IDF cosine, and a question and an event of
one name whose openings share words), subjects that crowd a season, and triggers that can never be true with the frame's own
gates (a role asked to be an adult under 13 or a child of 13 or more, an empty mood or age range, tied and not tied, a way
both asked for and ruled out, a world event or a secret no def defines, an empty temperature range, weather asked in a
season the event never comes in, a raid's aftermath shorter than the six hours the aftermath waits).

```
python3 Tools/event_coverage.py                # the counts
python3 Tools/event_coverage.py --pairs 60     # the closest pairs, to read by hand
python3 Tools/event_coverage.py --print subjects   # or ages, lands, seasons, never
python3 Tools/event_coverage.py --write --check    # rewrites the measured part below; exit 1 on an unanswered pair or a fault
```

A pair read by hand and kept apart is named in the tool (`KEPT_APART`) with the reason; a retired piece or one sharing a
cooldown group answers for itself.

## Fixed in the frame

Most serious first.

1. **A question its moment brings came in the middle of a fight** (`Dilemmas/Dilemmas.cs`, `DilemmaTracker.TryFire`).
   0.367.0 made the schedule's questions, the aftermath's and the questions of their moment wait out a fight at the home,
   but every question asked by force skipped that wait: a custom's day on the calendar, the herd's autumn count, the land's
   sickness, the strange tree, the season's gods, the beast that stays, a child come of age, an orphan's guardian, a shared
   name, a love from outside, a secret come out. Each of their callers asks again the next hour it can (within its grace
   days, its window or its flag), so they now wait too, and the events record says so ("askfight"). Only a question the
   player's own act brings is asked at once (an oath sworn or renounced, a match, a truce, a guest taken in) and the kin
   already at the gate, who would otherwise be sent home unasked: `DilemmaWorker.ComesInAFight`, true for those six workers
   and no other.
2. **A question about someone who died before the answer did nothing and said nothing** (`DilemmaTracker.Resolve`). The
   player clicked an answer and nothing happened; the letter also kept its people, the dead among them, in the archive. A
   question about someone who has left the colony since (taken, gone over to another people) was answered on someone who is
   no longer the council's. Now both fall away with a plain message ("The council's question about X (its name) fell away: X
   died before it was answered", or "is no longer one of the colony"; `DilemmaGoneMath`), and the people are let go. Whether
   A was the colony's is set as the question is sent and saved with it; an older save's waiting question is answered as
   before. Someone away from home with a caravan is still the colony's, and their question stands.
3. **There was no memory of a subject.** Each question kept its own wait (its cooldown days) and each event its own (its
   refire days, and the events' five kinds not twice running), so two pieces that tell much the same thing could come in the
   same week: the old tree by the house as an event and as a question, two hunts in the cold months, two nights under the
   stars. Now pieces that share a `cooldownGroup` (on `DilemmaDef` and `HappeningExtension`) share their wait: none comes while
   another of its group came to that colony within its own wait (`Dilemmas/SubjectMemory.cs`). It reads only what the colony
   already keeps (the council's last asking of each question, the map's last firing of each event); nothing new is saved.
4. **Two of the camps' errands could take a drafted colonist** (`Camps/CampVariety.cs` `DilemmaEffect_HelpAtHives`,
   `Camps/CampRound2.cs` `DilemmaEffect_TendTheirHerd`). They gave the colonist an ordered job if they were spawned and not
   down: drafted since the question came, in a mental break or on the player's own order, they were taken out of the player's
   hands. Now they are left alone then (`OwnHappenings.Held`), as every other door that sends someone does.

## Near-duplicates

Merged or retired where one told the same story worse; given one wait where both have something of their own.

| Pieces | What they shared | Now |
|---|---|---|
| `Council_Evt_PenRaider` (event) and `Council_DlmA_PenStalker` (question), both "something at the pens" | a predator at the pens, a watch, the herd brought in, an animal lost if left | the event is **retired**: the question has a real predator on the map and a fighter to hunt it, the event had none to see |
| `Council_Evt_LongestNight` (event) and `Council_Dilemma_Midwinter` (question), both "the longest night" | the same night, a fire till dawn or a supper, or nothing | the event is **retired**: the question is the colony's custom on its calendar and can become a tradition, and a colony keeping it got the event in the same winter besides |
| `Rimfolk_DlmY_HerdTooBig` and `Rimfolk_Dlm_HerdCount` | the herd too big for the hay, some to the butcher before winter | the older question **stands aside** where the autumn count runs (the herd's story on, play-outs on), and they share the group `herd-winter` |
| `Rimfolk_Evt_R4EOldTree` and `Rimfolk_Ties_OldTree` | the big old tree near the houses, wood short, fell it or keep it | `old-tree` |
| `Council_Dilemma_AutumnHunt` and `Rimfolk_Ties_LeanHunt` | a big hunt before the cold | `hunt` |
| `Council_Dilemma_StarNight` and `Rimfolk_Dlm_WS_FallingStars` | a night out under the stars | `star-night` |
| `Council_Dilemma_Soc_LeftBehind` and `Rimfolk_DlmE_OldFriendLeftOut` | an old friend left out of a new circle | `friend-left-out` |
| `Rimfolk_Evt_ChildsQuestion` and `Council_DlmL_ChildQuestion` | a child asking how the colony began | `child-asks` |
| `Rimfolk_Evt_GeneTakenOut`, `Rimfolk_Evt_WholeXenogerm` and `Rimfolk_Evt_HelixGeneWork` | a sequencer at the gate offering gene work for silver | `gene-work` |

The retired events stay in their files with `<retired>true</retired>` and a note, so a save that holds one still loads; a
retired event is never drawn by the storyteller, never fired by Rimfolk's own timer and never comes for a scenario. Their
line variants (`Rimfolk_Events_Neighbors_Variants.xml` for the pens) and the gods' hand at the longest night
(`Gods/GodHandsMath.cs`, a sign of Hush) stay and simply never come.

Read and kept apart (each with its reason in the tool): the colony's new age, one question for each age it enters; the beast
that stays, asked one way of three by its own frame; chains whose later part comes of the earlier (the picket and the strike,
the console's people, the free company's contract, the enclave's contract and its day, the ration post and one of the hungry,
the guild's commission and its collection); a regular's life; the Quiet Bell's two works; a hospitaller on the round and the
night nurse who answers a fever going round (a shared wait would keep help away in an outbreak); the fish running and seals
on the fishing ground; the Mossborn's saplings for trees felled and their seed as a gift; the Lattice's two offers; the
objections to an oath and to a truce; a letter from kin and a word sent to a spouse back home; the wild clutch and round 11's
hens (left to round 11's review).

## Seasons and lands

Four summer events never came where summer never ends (the jungle, where the player's newest save is, and a hot desert: the
game calls those seasons PermanentSummer): the hail, the Long Walk of the pilgrim fellowship, nets on the bank and the storm
tower. Their words fit any warm season, so they now come there too. The far north's white nights stay summer only. No
council question had the fault. (`Tools/Tests/PeopleEvents6Tests.cs` takes the storm tower's new season.)

## Answers rebalanced

`dilemma_balance.py`'s measure flags questions where one answer is plainly best (easy) or worse in every way (dominated).
Most flagged answers are the plain refusal, whose saving of time and goods the measure does not count, or a harsh judgement
whose gain is the colony's ways and the colonists who want it; those were left, as the first review left them. Fixed in place:

- **A love from outside, asked to join, always said yes** (`Council_DlmMove_Love`, `Council_DlmMove_AgainLove`). A new
  colonist for ten goodwill made "Ask X to join the colony" the answer every time (best by 159 and 199 points). Now the
  partner has a say: three times in ten at the first asking, two in ten at the second, they say no and go home when the visit
  ends, and the longing carries on as when the council says no, but without the trust it costs then (after the first asking,
  the second may still come). Now a trade-off by the measure.
- **The lambing watch kept alone taught nothing** (`Council_Dilemma_LambingWatch`): the colonist sitting up alone with the
  herd now practises Animals (400), as the watch kept together does. The plain measure still prefers the colony's watch
  (it counts the colony's trust), but the answer is no longer empty.

The council's flagged questions went from 74 to 72 (`python3 Tools/dilemma_balance.py --print`); `docs/dilemma-balance.md`,
which the tool writes, is brought up to date (it was last written before rounds 8 to 11).

Looked at and left: someone joining is worth 60 points by the measure, so sanctuary for a runaway (`Council_DlmR_Sanctuary`)
and sending for a relative (`Council_DlmMove_Family`) stay ahead; their costs are a people's goodwill and 300 silver, and a
merciful colony is meant to be rewarded. Customs made a day of (the shearing day, the verse at the fire) are festive by
design and cost the day the measure undercounts. A risky answer's game-side risk the measure can't see (hunting the
predator at the pens: the game's own hunting, a beast that may turn) was not doubled.

## The frame's rules, checked and found sound

- **The question gap** (12 hours, `LetterGap`): the schedule's questions, the aftermath's, the questions of their moment and
  every event that asks something wait it out; questions tied to a day or a place (a custom's day, the herd's count, the
  player's own acts) come when they come and count for it, by design. Unanswered letters hold the next question back
  (`DilemmaTracker.Waiting`, `HappeningTracker.WaitingAt`).
- **The fight wait** for events: the storyteller's draw gives a Rimfolk event no chance while a fight is on (but help in a
  fight), Rimfolk's own timer waits, and a battle event waits two days after a big threat. Answers that play out on the map
  wait for danger to pass and for people to be free (`PlayOutMath`, at most 30 hours).
- **Someone drafted or in a break meanwhile**: the play-outs' every door checks drafted, mental state, down and the player's
  own order (`PlayOuts.CanJoin`, `OwnHappenings.Held`, the play-out safety); the 33 effect classes and event workers that
  give a job outside the play-out frame were read: all guarded but the two camp errands (fixed above), or giving jobs only to
  animals and to the visitors their own event brought (a camp's bearer, a messenger or a sick guest lying down, a relic's
  keeper; the last three in the missions' and storylines' frames).
- **People or place gone, for events**: an event's answer stands for the colony (the visitor is still answered); effects
  for a dead A or B fall away (`DilemmaEffect.Targets` skips the dead); taking in or paying someone who has gone is refused
  or does nothing (`DilemmaEffect_Join`, `_Recruit`, `_Paid` check that the stranger is still there); a place destroyed is
  checked by its effect. Left: an event's outcome may still name a dead A in its words.
- **Saved records**: the council's last asking per question (one per def), the questions' log (60), the answers watched
  (40), the quests noticed (pruned to those that exist at each save), the departed (six unasked at most); `save_estimate.py
  --strict` finds none growing without end. The new `aOurs` is one flag on a waiting question.
- **No trigger that can never be true** and **every piece has an opening for each of the four ages** (the measured part
  below; kept by the test).

## Gaps for a later round

From the counts below:

- **Subjects**: the council's questions have few about the neighbours (3; their letters and envoys carry most of it), drink
  and vices (2), prisoners (6) and children (8); the events have few about faith (3, the gods having their own frames), the
  council's rules (7), prisoners (8) and drink (3).
- **Seasons**: winter is the thinnest season for both (13 questions, 17 events), and weather crowds the winter events (10 of
  17); openings written for spring and fall are few (questions 4 and 4, events 28 and 21).
- **Lands**: no line anywhere for the lake, the oasis, a valley, a canyon, an island, caves, cliffs or a crater (Geological
  Landforms' lands, which `Lands` reads); the events' lines name almost no land (their workers read the land in code in 107);
  the council's questions have few lines for the forest, grassland, hills and river (2, 2, 2, 3).
- **Ages**: the council's questions have an opening of their own for tribal and medieval colonies in about 190, for
  industrial and spacer ones in under 80 (untagged openings fit every age, so none is without one).
- **Answers**: 72 questions and 118 events still have an answer the measure calls easy or dominated, most of them refusals
  and harsh judgements; the measure cannot see time saved.

## Not tried in the game

The lead can't run the game. Not seen: a custom's day or the herd's count held through a raid and asked the hour after; the
falling-away message for a question about someone who died; two pieces of one group kept apart; the retired events absent;
the partner saying no; the summer events in a jungle.

<!-- event_coverage: begin -->

Measured by `python3 Tools/event_coverage.py --write` (this part between the markers is rewritten each run).

**Council's questions** (380 in play, of them 3 asked or fired only by their own frame; 0 retired)

- By subject: building 45, food 40, council 38, animals 24, work 22, faith 19, trade 19, health 18, land 16, guests 15, fields 14, death 13, ties 12, customs 12, learning 12, the old 11, fighting 11, children 11, weather 10, prisoners 8, drink 5, neighbours 5.
- By season of the def: any time 330, spring 18, summer 21, fall 18, winter 17; openings written for a season: spring 4, summer 8, fall 4, winter 88.
- A summer piece that never comes where summer never ends (the jungle, a hot desert): 0.
- Lines for a land: desert 10, tundra 7, boreal 9, jungle 10, swamp 7, forest 6, grassland 6, mountains 8, hills 8, coast 10, river 7, lake 3, oasis 3, valley 5, canyon 3, island 3, caves 2, cliffs 3, crater 3; the worker reads the land in code: 37.
- An opening of its own for the age: tribal 203, medieval 203, industrial 204, spacer 204; all four: 203; no opening fits an age: 0.
- Answers that carry: flavour 364, map 344, state 277, items 112, skill 110, work 82, health 65, relations 62, needs 55, goodwill 55, people 53, buildings 43, animals 18, later 9, research 1.

- Crowding a season: none.
- Fewest by subject: children 11, weather 10, prisoners 8, drink 5, neighbours 5.

**Events on the map** (491 in play, of them 76 asked or fired only by their own frame; 2 retired)

- By subject: trade 100, land 41, building 29, food 29, guests 27, fields 27, weather 26, animals 25, health 20, death 19, work 19, the old 18, learning 18, fighting 14, neighbours 13, ties 11, faith 10, customs 9, council 9, children 9, prisoners 9, drink 8, other 1.
- By season of the def: any time 414, spring 38, summer 37, fall 37, winter 21; openings written for a season: spring 28, summer 51, fall 21, winter 116.
- A summer piece that never comes where summer never ends (the jungle, a hot desert): 0 (and 1 of the far north and south that rightly don't).
- Lines for a land: desert 3, tundra 3, boreal 5, jungle 7, swamp 6, forest 6, grassland 12, mountains 4, hills 4, coast 5, river 6, lake 7, oasis 5, valley 6, canyon 3, island 4, caves 5, cliffs 6, crater 5; the worker reads the land in code: 135.
- An opening of its own for the age: tribal 257, medieval 254, industrial 231, spacer 230; all four: 221; no opening fits an age: 0.
- Answers that carry: map 435, items 251, state 212, flavour 200, goodwill 180, skill 152, people 62, buildings 55, later 52, work 42, needs 32, relations 14, health 11, animals 9, threat 8, research 4.

- Crowding a season: weather in winter (10 of 21).
- Fewest by subject: council 9, children 9, prisoners 9, drink 8, other 1.

Near-duplicates (two questions or two events of one subject whose words are alike by 0.42 or more, or a question and an event of one name whose openings share words): 14, of which not answered for: 0.

| Alike | First | Second | Subject | How it stands |
|---|---|---|---|---|
| 0.74 | `Council_DlmA_ResidentBeast` | `Council_DlmA_ResidentBeastSacred` | animals | the beast's own frame asks one of them, by whether a god was named for it |
| 0.57 | `Rimfolk_Dlm_NewAge_Medieval` | `Rimfolk_Dlm_NewAge_Spacer` | the old | one for each age the colony enters, each once |
| 0.54 | `Rimfolk_Dlm_NewAge_Industrial` | `Rimfolk_Dlm_NewAge_Spacer` | the old | one for each age the colony enters, each once |
| 0.52 | `Rimfolk_Dlm_NewAge_Industrial` | `Rimfolk_Dlm_NewAge_Medieval` | the old | one for each age the colony enters, each once |
| 0.49 | `Rimfolk_Evt_GeneTakenOut` | `Rimfolk_Evt_WholeXenogerm` | trade | cooldown group gene-work |
| 0.46 | `Rimfolk_Evt_CompanyMarch` | `Rimfolk_Evt_OtherSideContract` | trade | a chain of the free company |
| 0.45 | `Rimfolk_Evt_ContractDue` | `Rimfolk_Evt_EnclaveContract` | trade | a chain: the contract's day comes of the contract |
| 0.44 | `Rimfolk_Evt_GuildCollects` | `Rimfolk_Evt_GuildCommission` | trade | a chain: the guild collects the commission it gave |
| 0.43 | `Rimfolk_Evt_MossSaplings` | `Rimfolk_Evt_MossSeed` | fields | the Mossborn's saplings for trees felled, and a seed as a gift: two different asks |
| 0.42 | `Rimfolk_Evt_FishRunning` | `Rimfolk_Evt_R3Seals` | land | the fish running and seals on the fishing ground: two different things there |
| 0.42 | `Council_Evt_KinLetter` | `Council_Dilemma_LetterHome` | trade | a letter from A's kin come in, and A's own word sent to a spouse who thinks A dead |
| 0.42 | `Council_Evt_LongestNight` | `Council_Dilemma_Midwinter` | food / customs | retired: `Council_Evt_LongestNight` |
| 0.42 | `Council_Evt_PenRaider` | `Council_DlmA_PenStalker` | animals | retired: `Council_Evt_PenRaider` |
| 0.42 | `Rimfolk_Evt_ChildsQuestion` | `Council_DlmL_ChildQuestion` | children | cooldown group child-asks |

Triggers that can never be true: 0.

Pieces with no opening for an age: 0.

Council questions with an opening of their own for some ages but not all four: 0 (exempt: `Rimfolk_DlmR8_PowerShort`, comes only when the batteries run low, and only an electric colony (industrial or spacer) has batteries).

<!-- event_coverage: end -->
