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

# Second part

The first part left five things: the social events and the outsiders' talk were not read; a camp's good turn named any
colonist; an envoy packing before the walk out could be cast; about 120 places of the events read the stores as they stand;
and an answer whose B died or left was given all the same. This part takes them up by the same rules: only people with an
inner life, nobody away or setting out, nobody down or in a mental break for a part that walks or talks, life stages
respected, nobody in two parts.

Read: `Social/` (`SocialEvents.cs`, `Together.cs`, `Family.cs`, `FamilyLife.cs`, `FamilyBonds.cs`, `FamilyNames.cs`,
`FamilyInheritance.cs`, `FamilyYears.cs`, `WeddingPlans.cs`, `MovingOn.cs`, `MovingOnHeld.cs`, `MovingOnTown.cs`, `Bonds.cs`,
`Moments.cs`, `Banishment.cs`, `SocialWeb.cs`, `Round5Together.cs`, `WorldReactions.cs`, `Autonomy.cs`, `FightSides.cs`,
`Talk/`, `Groups/`, `Gossip/`), `Interactions.cs`, `Interplay/`, `Touches/`, `ColonyLife/`, `Aspirations/GoalRewards.cs`
(the toast), `Outsiders/` (`Outsiders.cs`, `OutsiderTalk.cs`, `OutsiderAuto.cs`, `OutsiderOutcomes.cs`),
`Text/Facts/FactsWho.cs`, `Strangers/` (`Encounters.cs`, `Nuisances.cs`, `Nemeses.cs`), `Visitors/` (`Callers.cs`,
`KeepOut.cs`, `IdleHours.cs`); the camps' good turns (`Camps/Camp.cs` `Format`, `CampKinds.cs` `Blessed` and `MoreHelp`,
`CampKindsLand.cs` `LandHelp`, `CampCarry.cs` `Brought`, `CampRequests.cs` `MendGear`); every way one of the colony sets out
(`Diplomacy/EnvoysAbroad.cs`, `WardsAbroad.cs`, `Post/OwnRiders.cs`, `Peoples/Events2/SeasonAway.cs`, `PeoplesF2.cs`,
`Events3/ThiefTrail.cs`, `Storylines/StorylineWell.cs`) and what casts or calls people meanwhile (`PlayOuts.CanTakePart`
and `CanJoin`, `Together.Able`); every reader of `PlayCarry.Have` and `VarietyUtil.InStores` (about 110) and the errands and
couriers they stand beside (`PlayGroups.cs`, `PlayCook.cs`, `Couriers/`); and the answers' play-outs that take B
(`DilemmaEffect_Visit`, `DilemmaEffect_Lesson`, the carry-out, the gatherings), with every council question and event answer
that uses them.

The fixes are kept by `Tools/Tests/ReviewCasting2Tests.cs`; the rules are in `Dilemmas/ReviewCastingMath.cs` (its second
part). Five of the first part's checks read changed lines and were brought up to date.

## Fixed (second part)

Most serious first.

1. **About a hundred of the events' own checks read promised goods as still in the stores** (`PlayCarry.Have`,
   `PlayOut/PlayCarry.cs:193`, about 65 readers; `VarietyUtil.InStores`, `Happenings/Workers_Variety.cs:92`, about 45). The
   events' prices, loans, sales, offerings, tributes, pacts' carts, ransoms, deals and the letters' answers checked the
   stores as they stood, so two answers within hours (a world event's silver, then a trader's price) offered the same
   silver, and the second courier came for what was gone. Now both helpers leave out what an answer given already promised
   and an errand or a courier has yet to take (`PlayCarry.Promised`, worked out once for the check), so every one of their
   readers counts it as gone without a hand edit. The shelves as they stand are kept as their own count (`PlayCarry.Stocked`,
   `VarietyUtil.Stocked`) for the few readers whose promise it is: the errand looking for its own goods (`PlayGroups.cs:354`
   and `:591`, which would have given up at once), the carry-out's greying, which weighs the shelves against the promised
   count itself (`PlayOutGroupEffects.cs:406`), and the stone for a work that stays, read before and after its errand
   (`Peoples/Events7/WorkThatStays.cs:388`; the promised count would have read the errand's own share as taken and set the
   stone down at the work as well). The promised count now also holds the raw food an answer set aside for a feast and not
   yet cooked (`PlayCook.Held`, `PlayOut/PlayCook.cs:44`: all of it before the pot is on, then what the meals on the pot take
   less what is cooked, none once the cooking is over; `ReviewCastingMath.FeastHeld`) and the particular things a courier is
   still to collect (a neighbour's cargo, a sold piece), counted by their own thing. Two payment checks that read the game's
   own count were moved onto the same helpers: a world event's silver paid at the answer (`World/SituationEffects.cs:644`)
   and the runner sent for what the colony is short of (`Dilemmas/DilemmaWorkers_Round11Council.cs:1422`).
2. **The day's social events, the outsiders' talk and the comet's stargazer cast a raised undead or a ghoul.** The social
   events read the free colonists (`Social/SocialEvents.cs:169` `Available`), so with a necromancer in the colony a walking
   corpse had a late-night talk, a quarrel over chores or a lesson; the colonist who chats with a visitor, by themselves or
   at the colony's word (`Outsiders/OutsiderTalk.cs:605`, `OutsiderAuto.cs:160` `FreeColonist`), and those who come to watch
   a bout and cheer (`OutsiderOutcomes.cs:1050`) were never asked for an inner life; the comet's stargazer was chosen by a
   mood check a raised undead always passes, its mood pinned at full (`Touches/VisualTouches.cs:607` `Idle`); the colony's
   talk named one as its newcomer or best cook (`Social/Talk/TalkScene.cs:108`). Two council questions in `Social/` still
   cast from the free colonists: whether a couple takes one name (`FamilyNames.cs:313`) and a wedding's plans
   (`WeddingPlans.cs:153`, whose couple was not checked for an inner life at all). Now all read the colony's people
   (`MapFacts.PeopleOf`) or ask `People.HasInnerLife`.
3. **One packing or walking out to set off was stopped, pulled in or asked about.** An envoy or a ward takes food for the
   road first (the game's own `TakeInventory`), with the walk out queued after it, and `People.SettingOut` read only the job
   at hand; now it reads the queue as well, when it holds anything (`People.cs:38`). A gathering or an errand the person was
   asked to before took them off the road, since the play-outs' own check knew nothing of setting out
   (`PlayOuts.CanJoin`, `PlayOut/PlayOuts.cs:815`), and the envoy's walk ended with the word that they didn't leave after
   all. The moments between two (`Together.Able`, `Social/Together.cs:51`, which every moment and every line said to
   someone asks) stopped them for a word. The moving-on questions asked one setting out for a season whether they wanted to
   leave the colony (`MovingOn.Could`, `Social/MovingOn.cs:34`), and the strangers' encounters and the small nuisances cast
   them (`Strangers/Encounters.cs:256`, `Nuisances.cs:132`). Now none do.
4. **An answer that needs B could be given after B died or left.** A council question or an event whose answer has B walk
   somewhere, has someone walk out to sit with B, or has B teach (`DilemmaEffect_Visit`, `DilemmaEffect_Lesson`; 105
   answers of 89 council questions and 36 answers of 33 events) was given when B had died since the asking: nothing was set
   going, and the outcome said that B sat up with the sick or taught the child. Now such an answer is greyed out with "{B}
   has died or left the colony since this was asked, and can't take part" (`CC_RC_BGone`; `PlayOut/PlayOutEffects.cs:385`
   and `:515`). Whether B was the colony's at the asking is kept with the question as it is for A (`DilemmaContext.bOurs`,
   `Dilemmas/Dilemmas.cs:1451`; gone by `DilemmaGoneMath`'s rule, `ReviewCastingMath.Gone`); an event's B, never marked, is
   gone only when dead. An answer that only names B stands, as the first part reasoned for a coming of age with its
   mentor, and the default answer can always be given (then nothing is set going).
5. **A baby took a grown part.** The one who raises a cup to a life goal or a mod's aim at the next gathering, else at
   supper (`Aspirations/GoalRewards.cs:149`, `ColonyLife/ModAims.cs:136`), the friend who leads a quiet wedding's toast
   (`Social/WeddingPlans.cs:121`), the friend who admires a try-out aloud (`ColonyLife/TryOuts.cs:174`) and the one who sits
   with an expecting mother (`Social/FamilyLife.cs:278`; family first, so her baby came first; one in a mental break too,
   and the visit fell through with nobody coming) could each be a baby. The one who gives up their room to a colonist kept
   from leaving could be a child, a baby or a raised undead with a room (`Social/MovingOnHeld.cs:441`). None now.
6. **A camp's good turn named any colonist, a child or a baby among them** (`Camps/CampKindsLand.cs:1419`, the fishers' and
   the salvagers'; the blessing, the show, the song and the survey, `CampKinds.cs:191`, `:253`, `:301`, `:340`; what a camp
   carried over, `CampCarry.cs:403`): "waved at {A} to come and take it", "walked {A} out to show them a seam". Now a
   grown-up, up and about if anyone is (`IncidentWorker_Happening.OneToName`); a camp's words with nobody named name the
   first grown-up up and about, not the first colonist of all (`Camp.cs:220`); the news of the road is never told to a baby
   crawling by the fire (`CampKinds.cs:317`).
7. **A child outsider was a teen in the talk** (`Text/Facts/FactsWho.cs:48`): under twenty years was enough, so a child of
   eight said "More every year, and I'm not a child, whatever they tell you." Now a teen is under twenty and past childhood
   (`ReviewCastingMath.Teen`), as the colony's own are.

## Looked at and left (second part)

- **Interplay** (the seats' days, the physician's rounds, the marshal's word, the chaplain, the elders): its people are the
  colony's own with an inner life (`Interplay.Ours`), and each moment happens only when the two are together and up
  (`Together.When`).
- **The colony's talk** (`Social/Talk/`): `Talk.Eligible` and `EligibleChild` ask for an inner life and the life stage;
  children have their own topics. **Groups, the social web, bonds, reputations and deeds, the heart**: each has its own
  `Eligible` or `Public` with an inner life and no babies.
- **The family's moments**: reunions and family suppers are moments and play-outs that look at each person when they
  happen; the kin in the cells are cast through the roles. A room left goes to one with an inner life
  (`FamilyInheritance.cs:88`); the family years' remark is between two of the line who are together.
- **Visitors**: the colony's people at their leisure near a visitor (`SmallHabits.CanListen`), the carrier of a collector's
  piece (`Callers.CanStand`, which asks `PlayOuts.Interruptible`, never true on the walk out) and the one who brings food
  out (`KeepOut.CanCarry`, through `PlayOuts.CanTakePart`) are sound. A raised undead may carry a piece out to a collector:
  carrying is labour, which the undead do.
- **Nobody in two parts**: every pair is picked apart (`SocialEvents.Cast`, the sitter and the mother, the toast's raiser
  and the one toasted, the couple and their friend, the room's giver and taker); a camp's member and the colonist it names
  are of different peoples.
- **The game's own interactions** (`Interactions.cs`): the game picks who talks; Rimfolk only weighs a topic.
- **The camps' heal and mend**: the patient and the one whose gear is mended are those beside a camper or walked to
  (`Together.Can`), a child among them as the words allow.

## To watch (second part)

- **The default answer that needs B.** It can always be given, so with B gone nothing is set going and its outcome still
  names B. Fourteen council questions have such a default, the coming of age's paths among them (a lesson with the mentor).
- **The game's own count.** About 80 places read the game's resource counter directly (`resourceCounter.Silver`,
  `GetCount`); most weigh needs (the steel and wood the council looks at, the ambitions' goals, the advisor). Two payment
  checks were moved onto the shared helpers; a contest's and a challenge's stake (`Workers_Challenges.cs:231`,
  `Workers_NewEvents.cs:495`, taken later) still read the stores as they stand.
- **Kinds and particular things.** A courier's particular things count against their own thing only (a neighbour's
  medicine is not counted against "medicine"); goods of a kind (raw food, meals) count against the same kind's word only,
  as in the first part.
- **The runner's fallback.** The runner sent for what the colony is short of takes the silver at once when no courier comes
  (`DilemmaWorkers_Round11Council.cs:1444`); with the silver promised, only its default answer, if it is that one, can reach
  it.
- **Banishment's own list** (`Banishment.ColonyAt`) does not leave out one away on their walk out for a season; an envoy is
  held by their tie.
- **A wait's every tick.** Two jobs that wait on another person (`Social/Together.cs:314`, `Diplomacy/Schemes.cs:999`) ask
  `Together.Able` every tick, which now also looks at the job at hand by name and, only when one is queued, the queue.

## Each piece (second part)

| Piece | Found | Changed |
|---|---|---|
| PlayCarry.Have, VarietyUtil.InStores (about 110 readers) | promised goods read as in the stores | they leave out what is promised; `Stocked` for the errand's own (fix 1) |
| PlayCarry.Promised | a feast's held raw food, a courier's particular things not counted | counted (fix 1) |
| SituationEffects' silver, the R11C runner | the game's own count | the shared helpers (fix 1) |
| SocialEvents.Available, FamilyNames, WeddingPlans | the free colonists | the colony's people (fixes 2, 3) |
| OutsiderTalk, OutsiderAuto, OutsiderOutcomes, VisualTouches.Idle, TalkScene | no inner life asked | asked (fix 2) |
| People.SettingOut | packing not counted | the queue read (fix 3) |
| PlayOuts.CanJoin, Together.Able, MovingOn.Could, Encounters, Nuisances | one setting out taken | left out (fix 3) |
| DilemmaEffect_Visit, DilemmaEffect_Lesson | B gone, the answer given | greyed out (fix 4) |
| The toasts, the sitter, the try-out's friend, the room's giver | a baby, a child | the life stage asked (fix 5) |
| The camps' good turns, Camp.Format | any colonist | a grown-up (fix 6) |
| FactsWho | a child read as a teen | not (fix 7) |
| Interplay, Talk, Groups, SocialWeb, Bonds, Reputations, Visitors, Interactions | sound | - |
| Banishment.ColonyAt | one setting out for a season counted | to watch |

## The checks (second part)

Build (only the expected warning), the def validator (0 errors), the tests ("All tests passed", the second part's checks
among them), labelcheck, almanaccheck against HEAD, save_estimate `--strict` (one flag kept with a waiting question, no
new collection), interaction_audit `--open`, playout_audit (its candidates as before), poolcheck,
`plainlist_audit.py --check`, `event_coverage.py --check`, and nothing the DLL uses changed in 1.7.

## Mods that would help (second part)

None of the fixes needs a mod.
