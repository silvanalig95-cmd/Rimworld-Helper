# Review of casting and timing

The review of the answers' shared effects (`docs/review-answer-effects.md`, 0.393.0) read the half of every council question
and event that does things. This review reads the other half, also shared: how a question, an event, a camp or a world
event picks its people and its moment. A bug there shows in every piece that casts through it. The game's API was read from
the 1.6 reference assemblies (signatures only) and reasoned about from the game's known behaviour; the player's mods from
`docs/player-mods`.

For each place that casts it asked who can be picked: someone away (a caravan, a far town, a season away, one walking to
the edge to set off); a prisoner, a slave, a guest or a quest lodger; someone down, dead or in a mental break for a part
that walks somewhere; a child or a baby in a grown-up's part (Biotech's life stages); one who is no person at all (a raised
undead of A RimWorld of Magic, a ghoul, an animal, a mechanoid); the same person in two parts; and whether the person is
looked at again when the answer is given. For the moment it asked whether a piece can repeat too soon, never come again,
or be held for good after a save and a load; how the seasons, the lands and the colony's age are read; and how goods an
answer promised are counted before they leave the stores.

Read: `Dilemmas/Dilemmas.cs` (`DilemmaRole.Allows` and `Fits`, `DilemmaWorker.TryCast`, `CanHappenNow`, `ComesInAFight`,
`DilemmaContext`, `DilemmaTracker.Hourly`, `TryFire`, `Resolve`, the effects' `Targets`), `Dilemmas/SubjectMemory.cs` and
`SubjectMemoryMath.cs` (`DilemmaGoneMath`), `DilemmaChoices.cs` (`Needs`, the helpers picked at the answer), the council
workers' own casting (`Dilemmas/DilemmaWorkers_*.cs`, `Strangers/Strangers.cs`, `Nature/LandCouncil.cs`,
`StrangeTreeCouncil.cs`, `Animals/AnimalDilemmas.cs`, `Social/FamilyGuardians.cs`, `CouncilLife/EverydayQuestions.cs`,
`StepDown.cs`, `Health/HealthWorkers.cs`), `Offices/SeatCalls.cs` (`HolderFor`), `Happenings/IncidentWorker_Happening.cs`
(`Colonists`, `Gates`, `CanHappen`, `Cast`, `PickA`, `TryExecuteWorker`, `ChanceFactorNow`), `Happenings/Happenings.cs`
(`HappeningTracker`: its timer, `TryFire`, `Resolve`), the events' own fallbacks in `Happenings/Workers_*.cs`, the camps'
(`Camps/CampEvent.cs`, `WarCamp.cs`, `CampDilemmas.cs`, `CampStory.cs`, `CampTimer.cs`), the world events'
(`World/WorldSituationWorker.cs`, `Workers_Situations.cs`, `World/Region/`, `World/Variety/`), `Lean/MapFacts.cs`
(`ResidentsOf`, `PeopleOf`, `QuestLodger`), `People.cs` (`HasInnerLife`), `Peoples/Events2/SeasonAway.cs` and the other
ways a colonist sets out (envoys, wards, the post's rider, the conscript, the rider after thieves, the lent digger),
`Social/Family.cs`, `World/KinNews.cs`, `Strangers/Encounters.cs`, `Lean/LetterGap.cs`, `Strangers/Lands.cs`, `Flavor.cs`
(the life-stage and era tags), `Lean/LineTags.cs`; and for goods, `PlayOut/PlayCarry.cs`, `DilemmaEffect_CarryOut`,
`DilemmaEffect_Consume`, `DilemmaEffect_Needs`, `PlayCook.Hold`, `Couriers/Couriers.cs`, `CourierTracker.cs`,
`CourierStock.cs`.

Of the 380 council questions, 158 cast through `DilemmaWorker.TryCast` (the default worker and the subclasses that only add
to it); the rest cast in 31 places of their own. Of the events, 17 reach `IncidentWorker_Happening.Cast`'s own pick of a
grown-up, and 34 more places of the events, camps and world events pick one the same way when nobody fits better.

The fixes are kept by `Tools/Tests/ReviewCastingTests.cs`; the review's rules are in `Dilemmas/ReviewCastingMath.cs`.

## Fixed

Most serious first.

1. **The council's questions cast a raised undead or a ghoul** (`Dilemmas/Dilemmas.cs:425` `DilemmaWorker.TryCast`, and the
   31 places of the council's own workers listed above; `DilemmaRole.Allows`, `Dilemmas.cs:239`). The events cast from the
   colony's people with an inner life (`MapFacts.PeopleOf`: humanlike, with moods, never a ghoul or another mutant, never A
   RimWorld of Magic's raised undead, whose mood is pinned at full); the council's questions cast from its free colonists
   less the quest lodgers (`MapFacts.ResidentsOf`), which hold them. With a necromancer in the colony (the magic mod is in
   the player's list), a question could open on a walking corpse quarrelling over the beer, asking for a day off or courting
   someone. The same list gave "everyone at home", "the others" and the helper an answer picks (`DilemmaContext.Colonists`):
   the one who sits up with the sick could be one of the undead. Now every council question casts from `PeopleOf`, and the
   question's own people are the same (`Dilemmas.cs:365`). Every role, whatever list its worker casts from, takes only a
   person (and never one setting out, fix 5): a few workers read the free colonists directly (the coming of age's teacher, a
   secret's other, the seat's halfway mark, the closest to the dead, the faith's own). The schedule's mood of the colony
   (`DilemmaTracker.Interval`, `Dilemmas.cs:1354`) leaves them out too: their pinned mood brought the questions up to a
   third sooner.
2. **An event, a camp or a world event named someone lying down or in a mental break as the one who acted**
   (`IncidentWorker_Happening.Cast`'s own pick, `IncidentWorker_Happening.cs:285`, and 34 more places: a camp's greeter, the
   help in a fight's, the world events' and their beats' colonist, the region's towns, the tribute's and the journalist's
   talker, the colony's doctor beside a travelling doctor, the one who goes out to a god in a stranger's shape, and the rest
   of the events that fall back on "a grown-up"). Every role of the council and the events leaves out the downed and the
   broken (`DilemmaRole.Allows`), as the storyteller batch's and the variety's own picks do; these took any grown-up. Two
   days after a raid the colonist in a hospital bed was the one who met the traders at the gate, and the answer's errand
   fell through with a word that it never came about. Now they take one up and in their right mind
   (`IncidentWorker_Happening.GrownAndUp`, `IncidentWorker_Happening.cs:194`); a world event, which goes ahead whoever is at
   home, names any grown-up as before when nobody is up (`OneToName`), never nobody. So do the shared grown-ups of the newer
   questions and events (`VarietyThree.Grown`, `DilemmaWorkers_Variety3.cs:58`) and of the visitors
   (`Workers_Visitors2.cs:31`), which left out the downed but not the broken. A seat's holder in a mental break no longer
   speaks in the question about their seat's work (`SeatCalls.HolderFor`, `Offices/SeatCalls.cs:61`).
3. **A question asked without force came in the middle of a raid** (`DilemmaTracker.TryFire`, `Dilemmas.cs:1372`). Every
   question waits out a fight at its home but the seven the player's own act brings; the wait was read only for a question
   asked with force, since the schedule checks the fight before it asks. Four ask without force from elsewhere: the kin in
   the cells (a raider of a colonist's family carried to a cell while the raid went on: `Social/Family.cs`), the help sent
   home (`World/KinNews.cs`), a camp's trouble (`Camps/CampStory.cs`) and the strangers' encounters (which checked the
   fight themselves). Now the fight holds back every caller. The kin in the cells are looked at the first hour after the
   fight (`Family.cs:293`), not marked as looked at while the question waits.
4. **Two answers given within hours promised the same goods** (from the effects review's "to watch"; `PlayCarry.Promised`,
   `PlayOut/PlayCarry.cs:214`). An errand carries its goods out hours after the answer, and a courier comes for them later
   still; until then the stores still show them, and a second answer could be given with the same silver, the second errand
   then handing over what was left. Now what an answer given already has promised and not yet taken counts as gone when an
   answer that takes goods is greyed out: an errand still to happen or under way (less what is in the carrier's hands, off
   the shelves already) and a courier still to come for them or fetch the rest, of the same goods on the same map (counted
   by one word: `PlayCarry.KeyOf`, silver as silver whichever answer says it). It is read by the three shared effects that
   take goods (`DilemmaEffect_CarryOut`, `PlayOutGroupEffects.cs:405`; `DilemmaEffect_Consume`, `Dilemmas.cs:1030`;
   `DilemmaEffect_Needs`, `DilemmaChoices.cs:388`), and the greyed answer says so: "Needs 60 silver: 60 of those in the
   stores are promised already, still to be carried out or collected" (`CC_RC_Promised`). The stores' own count
   (`PlayCarry.Have`) is left as it was: the errand itself reads it and would see its own share as gone.
5. **A colonist walking out to set off was cast meanwhile** (`MapFacts.PeopleOf`, `Lean/MapFacts.cs:385`;
   `People.SettingOut`). A season away, a far errand, an envoy or a ward to a town, the post's rider, the conscript, the
   rider after the thieves and the digger lent to the neighbours all walk to the map's edge before they become a caravan;
   for that hour or two they are on the map, and a question or an event could open on them as they left (and was answered
   while they were away). Now nobody on one of those jobs is among the people the questions and events cast, nor taken by
   any role (`ReviewCastingMath.SetOutJobs`, each checked to be one of the mod's own jobs).
6. **A baby could be the convalescent up and about too soon, and read a teen's lines** (`DilemmaWorker_Convalescent`,
   `Health/HealthWorkers.cs:173`; `Flavor.TagsFor`, `Flavor.cs:91`). "Back too soon" takes children (it has a line of its
   own for them), so its role takes anyone under age, babies too: the baby was "carrying sacks to the storeroom". And a
   baby, not a child and under twenty years, was tagged a teen, so a baby's birthday or journal could take a teen's line.
   Now neither.

## Looked at and left (sound)

- **The roles** (`DilemmaRole.Allows`). Never someone off the map (a caravan, a far town: the lists are of those spawned
  there), a prisoner or a guest (not free colonists), a quest lodger (read once a moment: `MapFacts.QuestLodger`), someone
  down or in a mental break; a grown-up unless the role says otherwise, a child only by Biotech's own stage
  (`DevelopmentalStage.Child`); B never A, the stranger never B, the seat's holder never A, B or the stranger; the opinion,
  tie, trait, passion, mood, age, illness and strain filters as written. `bestAt` picks by level, a skill the person can't
  use reading as none.
- **Slaves** are cast as the colony's own, as the play-outs take them (`PlayOuts.OurPerson`); the pieces whose words assume
  a free colonist leave them out themselves (the speaker of the faith, the warden, the drinkers, the council's own seats).
- **At the answer.** A question about someone who died or left the colony falls away with a word (`DilemmaGoneMath`, the
  second review); someone away with a caravan is still the colony's and the question stands. Every effect skips the dead
  (`DilemmaEffect.Targets`), and every play-out looks at each person again when it starts (`PlayOuts.CanTakePart`).
- **The fight's wait.** The schedule, the aftermath's questions, the customs' days and the questions of their moment wait
  out a fight; the seven brought by the player's own act come in one (`ComesInAFight`). The storyteller gives Rimfolk's
  events no chance in a fight but help in a fight, and Rimfolk's own timer waits (`ChanceFactorNow`, `EventTimers`).
- **Cooldowns and memory.** Each question's last asking is saved per colony; the subject's memory reads only what is
  saved and ignores a time ahead of now (another game loaded); the letter gap does the same (`LetterGap`); a waiting letter
  holds back its own colony's next one (`DilemmaTracker.Waiting`, `HappeningTracker.WaitingAt`); Rimfolk's own timer fires
  through the storyteller (`Find.Storyteller.TryFire`), so its events are kept as fired.
- **Seasons and lands.** A season list is the def's own: the endless summer of the jungle and the desert and the endless
  winter of the ice are listed where the words fit (the second review); the lands are read once an hour per map and per
  game (`Lands.Of`).
- **The colony's age.** Lines are picked by the colony's age (its means) and `lowtech` (pre-industrial without power), read
  afresh for each line; a medieval colony with power reads the lines written for a colony with power.
- **The camps** cast their questions through the base (`DilemmaWorker_Camp`), their stranger from the camp's own people;
  their days wait for a threat and an unanswered letter (`CampTimer`).

## To watch in the game

- **B gone by the answer.** A question whose B died or left is answered: B's effects fall away (the dead are skipped,
  play-outs fall through), but the outcome still names B. It is not made to fall away as A's does, since B is often the
  helper or the mentor (a child's coming of age would be lost with its mentor). The second review left an event's dead A
  the same way.
- **Someone preferred to the fallback.** An event that first looks for a particular colonist (the maker of a commissioned
  piece, the one a raider hurt, the friend a people remembers) keeps them when they are down in some pieces (the
  commissions' maker: `Workers_Callers.cs:142`, `PeoplesE2.cs:524`); only the fallback was changed.
- **Goods read by an event's own check.** About 120 places of the events read the stores as they stand (`PlayCarry.Have`,
  `VarietyUtil.InStores`) for their own checks and lines; only the three shared effects count what is promised. A feast's
  raw food held for its cooking (`PlayCook.Hold`) and particular things a courier comes for (a neighbour's cargo) are not
  counted as promised; the feast may leave part of it in the stores.
- **An event Rimfolk fires itself** (a world event's beat, a chain's next part, a god's touch) is not kept as fired at the
  home: the game keeps only the storyteller's own firings (`StoryState.Notify_IncidentFired`). The storyteller may draw it
  again within its own days of waiting, and the subject's memory doesn't see it. Left as it is: the world events fire the
  same event at two of their beats on purpose (the rare creature, the starfall) and make it likelier while they run, and
  keeping the first firing would hold back the second.
- **The kin in the cells** while another question waits: the prisoner is marked as looked at and the question about them
  doesn't come later (as before; only the fight's wait was changed).
- **Setting out, the first steps.** An envoy or a ward takes their provisions first and only then walks out; while they
  pack they are still cast.
- **The camps' good turns** name any colonist at all as the one whose things were mended (`CampKindsLand.cs:1417`), a child
  among them.
- **The social events** (`Social/SocialEvents.cs`) and the outsiders' talk (`Text/Facts/FactsWho.cs`, a child outsider
  read as a teen) were not part of this review.

## Each piece

| Piece | Found | Changed |
|---|---|---|
| DilemmaRole (Allows, Fits) | a role took whoever its worker's list held | only a person, never one setting out (fixes 1, 5) |
| DilemmaWorker.TryCast and the council's own casting (31) | the free colonists, undead and ghouls among them | the people with an inner life (fix 1) |
| DilemmaContext.Colonists, the answer's helper | the same | the same (fix 1) |
| DilemmaTracker.Interval | the undead's pinned mood | left out (fix 1) |
| DilemmaTracker.TryFire | a question asked without force came in a raid | the fight holds every caller (fix 3) |
| SeatCalls.HolderFor | a holder in a mental break | left out (fix 2) |
| DilemmaTracker.Resolve, DilemmaGoneMath | sound | to watch: B gone |
| IncidentWorker_Happening.Cast and the events' fallbacks (35), camps, world events | the downed and the broken named | up and in their right mind (fix 2) |
| IncidentWorker_Happening.TryExecuteWorker | sound | to watch: an event Rimfolk fires itself |
| MapFacts.ResidentsOf, PeopleOf | one walking out to set off | left out of PeopleOf (fix 5) |
| SubjectMemory, cooldowns, LetterGap, HappeningTracker's timer | sound | - |
| DilemmaWorker_Convalescent, Flavor's life-stage tags | a baby up too soon, a baby read as a teen | neither (fix 6) |
| PlayCarry, CarryOut, Consume, Needs, the couriers | two answers promised the same goods | promised goods count as gone (fix 4) |
| Seasons, lands, the age's tags | sound | - |
| Social/Family (kin in the cells) | asked in a raid | after it (fix 3); to watch: a question waiting |

## The checks

Build (only the expected warning), the def validator (0 errors), the tests ("All tests passed", the review's 40 checks
among them; four older checks read the changed lines and were brought up to date: the shared people's lines and count, and
the fight's wait), labelcheck, almanaccheck against HEAD, save_estimate `--strict` (nothing new is saved: the promises are
read from the errands and couriers already kept), interaction_audit `--open`, playout_audit (its candidates are the
moving-on question's "Ask them to join", older than this review), poolcheck, `plainlist_audit.py --check`,
`event_coverage.py --check`, and nothing the DLL uses changed in 1.7.

## Mods that would help

None of the fixes needs a mod.
