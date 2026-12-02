# Review of the open ends

Five reviews on 2 December 2026 fixed real bugs and each left a list "to watch": possible faults they did not settle
(`docs/review-rounds-12-to-13.md`, `docs/review-round-14.md`, `docs/review-answer-effects.md`, `docs/review-casting.md`, both
parts). This review took those lists, 41 items in all, read each against the code and the game's API (the 1.6 reference
assemblies, signatures and constants; the game's known behaviour where only a body would show it) and settled it: a real bug is
fixed; something that is fine is written down as fine, with why; something only the game can show stays "to watch", with what to
look for.

The fixes are kept by `Tools/Tests/ReviewOpenEndsTests.cs` (48 checks); the review's pure rules are in
`Source/ColonyCouncil/Dilemmas/ReviewOpenEndsMath.cs`, and one in `Dilemmas/AnswerShiftMath.cs` (`StartIn`). Three older checks
of the review of casting read changed lines and were brought up to date (the B-gone greying, the promised count, the kin in the
cells).

In short: 22 items fixed here, by 21 fixes (one of them, the guest's prayers, under an item otherwise fine); 6 fixed already by
the review of casting; 13 fine; none left that only the game can settle, though three of the fixes are worth a look in a game
(below).

## Fixed

Most serious first.

1. **A heater, a cooler or a standing lamp was marked where no conduit reached** (R12G-E2, R13L-E5, and R12G-E7's lamps by the
   same rule; `Happenings/Round12GapsEvents.cs:234` `R12GEvents.PoweredAt`). Each answer read "the colony has power" as any power
   net on the map making power, and marked the heater by the barrels, the cooler in the workshop's wall or the standing lamp by a
   dark door wherever it warmed, cooled or lit. The game connects a powered building only to something that carries power within
   its reach (`PowerConnectionMaker.ConnectMaxDist`, 6 cells); out of reach it is built and never runs, the beer still cold and the
   workshop still hot. Now each goes only where a carrier of a net with power coming in is within that reach, read as the game
   connects it (`PowerConnectionMaker.BestTransmitterForConnector`); else the answer's own fallback: a campfire for the barrels
   (`:546`), the passive cooler inside the workshop (`Round13LandsEvents.cs:419`), torches by the doors when they light more of
   them than the standing lamps the power reaches (`Round12GapsEvents.cs:663`).
2. **A night at the bench or a late start answered at the wrong hour** (the answer effects' "a plan of hours given in the small
   hours"; `Dilemmas/AnswerShiftMath.cs:164` `StartIn`, `Dilemmas/AnswerShifts.cs:102`). The game's timetable is one day of 24
   hours, and a plan that ran more than a day changed each hour for both its turns: a night at the bench answered between two and
   five in the morning took that night and the next; a late start answered before dawn slept late that morning and the next; and a
   night at the bench answered at eight sent them to bed until ten first, before the night it was for. Now a night's plan counts
   the night under way until its last hour of work at five (the next eleven o'clock at least six hours off, not nine), and a night
   or a late start that would still run more than a day begins when a day of it is left: kept with the game (`AnswerShift.from`,
   `plan`) and set on the timetable when its time comes, a plan still to begin holding back another for the same person.
3. **The default answer told of B after B had died or left** (casting part 1, "B gone by the answer"; part 2, "the default answer
   that needs B": fourteen council questions, the coming of age's ten paths among them; `Dilemmas/Dilemmas.cs:1480`). The second
   part greyed out every answer that needs B to walk, be sat with or teach once B is gone; the default can always be given, and it
   went ahead with nothing set going while its outcome said B took on the apprentice or sat up with the sick. Now such an answer
   falls away as one about A does, with the same word ("The council's question about Bob (a path: the workshop) fell away: Bob
   died before it was answered."). `DilemmaEffect_Visit.NeedsB` and `DilemmaEffect_Lesson.NeedsB` say which answers need B, the
   same rule as the greying.
4. **A conversion landed at the answer, before the talk or the prayers** (R14-E3, E5; `PlayOut/PlayOuts.cs:782` `HoldSway`). The
   guest's prayers and A's talk at the table moved the listener's certainty when the answer was given, so one already at the end
   of it converted before anyone sat down, the message hours before the evening the words name. Now the pull is kept with what
   the answer set going (`HeldMood.by`, `sway`, saved with the plan) and given when it is over, only while the one who spoke or
   prayed is still at the colony: B at the table once the talk is done, the colony's wavering when the guest's prayers are over
   (whether they were there or not, as before). If it falls through, nobody is moved. A held pull survives a load.
5. **The stores read without what is promised** (casting part 2, "the game's own count"; the stakes in
   `Happenings/Workers_Challenges.cs:232` and `Workers_NewEvents.cs:496`, and two more greying checks found with them:
   `Camps/CampStory.cs:335`, the makings carried to a camp, and `Dilemmas/DilemmaWorkers_Variety.cs:111`, the part for an
   operation). These four greyed an answer by the game's resource counter, which still counts goods an answer given an hour
   before has promised to an errand or a courier; a contest's stake or the camp's timber could be offered twice. Now they read
   `VarietyUtil.InStores`, as the hundred other checks do since the second part.
6. **Promises by kind and by name were not counted against each other** (casting part 2, "kinds and particular things";
   `PlayOut/PlayCarry.cs:276` `Same`, `KindHolds`). Medicine promised as a kind ("medicine", the plainest first) was not counted
   against the herbal medicine another answer counted by its name, nor the other way round; likewise raw food and a crop, meat and
   a kind of meat, meals and a kind of meal; and a feast's held raw food only against "rawfood". Now a kind and a thing of that kind
   are counted against each other either way, on the safe side, as each kind's own stock reads them.
7. **One school desk could make a small dining room a classroom** (R12G-C3; `Dilemmas/DilemmaWorkers_Round12Gaps.cs:176`
   `KeepsRole`). Biotech counts school desks toward a classroom, and the game gives a room the role that scores it highest; a
   dining room with a table or two could lose its role and its mood. The desk now goes only into a dining or rec room that keeps
   its role with the desk in it, read from the game's own room role scores and what the desk would add
   (`RoomRoleWorker.GetScoreDeltaIfBuildingPlaced`, the same the game's placing reads). With none, the answer says so.
8. **The courier and the cook took another meat than the one about to turn** (R13L-E1). The courier took stored stacks nearest
   the gate first, frozen or not, and the cook's bill any meat the recipe allows, the nearest first; the meat turning in the heat
   could be left to spoil. Now a courier takes stored stacks that turn within days at the heat they lie in before the rest, then
   the nearest (`Couriers/CourierJobs.cs:123`, every trip: the oldest of anything that rots goes first), and the cook's bill for
   that event takes only the turning meat's kind, the rest of the recipe as it is (`Happenings/Round13LandsEvents.cs:660`).
9. **The courier cap settled a loan's return days early** (R14-E10; the answer effects' "the courier cap";
   `Couriers/CourierTracker.cs:93`). With more than twelve trips at once the oldest waiting was settled the old way, which could be
   one set for a later day: the seed lent ten days ago set down at once. Now the waiting trip due soonest is settled, never one set
   for a later day while another is due before it.
10. **The woodcutters reached fewer trees than the event counted, and left with the work half done** (R14-E12;
    `Happenings/Round14Events.cs:1590`, `:1602`). The event counted the trees within forty cells of the colony's middle, the
    felling looked within twenty-four of the woodcutters; in thin woods it found none and set the logs down with no tree cut. And
    their visit (ten to fourteen hours) wasn't stretched for the work. Now the felling reaches as far as the trees were counted
    (`R14Math.TreesReach`), and their visit lasts as long as the felling may (`PlayStrangers.StayFor`, the felling's own ten hours).
11. **The frost store's meat was worn by the weather** (R13L-W2; `Arcs/Round13Lives.cs:250`). Out under the sky the frost kept the
    meat from rotting, but the game wears things lying unroofed (Rimfolk's own "stores in the rain" question and the advisor's
    roof signal flag it). Now the store has a roof marked over it where a wall or a column nearby can carry one, as the stores in
    the rain are roofed: open at the sides it stays as cold as the land. The wish's words say so.
12. **A drugs-only store (and round 11's new store) could lie in two rooms, or in pieces** (R12G-E8; `Happenings/Round11Events.cs:381`,
    `:393`). Its cells were the free ones nearest the old store in any fitting room, so two rooms or cells apart among what lies on
    the floor; the game drops the part of a stockpile cut off from the rest once anything is built on it. Now it is one piece in one
    room (the nearest free cell of a storeroom, a workshop or a room of no other use, and the free cells side by side with it), else
    one piece along the old store's side.
13. **The feast's tea was ordered with no leaves in store** (R14-E7; `Happenings/Round14Events.cs:640`). The first fitting recipe at
    a bench was taken, whatever the stores held, so coffee with no beans could be ordered while tea leaves lay in store. Now a
    recipe whose ingredients the stores hold for one go comes first; else the first that fits, as before (the bill waits).
14. **The kin in the cells were never asked about once a waiting question held them back** (casting part 1;
    `Social/Family.cs:307`). The prisoner was marked as looked at before the question was tried, and a question already waiting
    held it back for good. Now they are marked once asked about, or after three days of trying (`ReviewOpenEndsMath.KinAskDays`).
15. **The altar went into another hall than the outcome named, and the event came while the player's altar was being built**
    (R14-E1, both; `Happenings/Round14Events.cs:912`, `:184`). The outcome now names the hall the altar went into (one too big for
    the hall the letter named goes to the next), and a blueprint or frame of the colony's own altar, ritual spot or gathering spot
    counts as its place for the rites.
16. **A guest let pray, answered late, was gone before the prayers** (R14-E3, from "an answer given late in the evening";
    `Happenings/Round14Events.cs:1038`). Answered once the evening's hours for the prayers had passed, the prayers waited for the
    next evening while the guest left at first light. Now the guest stays for them.
17. **A Tame mark on an animal nobody can tame** (the answer effects; `Strangers/StrangerEffects.cs:312`). The council's taming
    answers (seven) marked the stranger animal whatever it was; a mod's beast too wild to tame, or one already someone's, was
    marked and never taken. Now the answer can't be given then (`TameUtility.CanTame`, as the events' own taming answers read it),
    with the events' own words.
18. **A quest's people sent off in a group of Rimfolk's** (the answer effects, "a visitor sent away with their own lord";
    `Strangers/StrangerEffects.cs:117` `OfQuest`). The strangers' casting never casts a quest's pawns (`Strangers.KindOf`), but an
    event's own stranger could be one; sending them off replaced the quest's group. Now one a quest holds, or whose group is a
    quest's, is left to the quest as Hospitality's guests are, and the answer says why it can't be given (`CC_ROE_QuestSendAway`).
19. **A stack the game found no room for was lost** (the answer effects, "things set down near a spot";
    `Happenings/Workers_Variety.cs:134` `SetDown`). Silver paid, things handed over and goods for the colony were set down near a
    spot by the game's own placing, which gives up when the cells around are full, and the stack was never spawned. Now it goes near
    the trade spot instead, then wherever a drop can land: in `VarietyUtil.PaySilver`, `StorytellerEvents.Hand`, `LivingEvents.Hand`
    and `DilemmaEffect_Spawn`, which the couriers' "old way" uses too.
20. **Goods were taken wherever they lay** (the answer effects; `Dilemmas/Dilemmas.cs:1086`). `DilemmaEffect_Consume` took silver
    and named goods from anywhere on the map while it counted the stores, silver lying in an ancient room nobody had opened among
    them. Now it takes from the stores first, then what lies about the colony, never from under the fog.
21. **Banishment counted one setting out for a season** (casting part 2; `Social/Banishment.cs:309`, `:382`). Its colony list read
    the residents on the map, one walking out to the edge among them: they could be the one asked about, counted among those who
    would see them go, or the eldest sent to tell someone. Now nobody setting out is, as for every other cast since the second part.

## Fixed already (by the review of casting)

- **Two answers promising the same goods** (the answer effects): `PlayCarry.Promised`, counted as gone by every answer that takes
  goods (part 1, fix 4), and by the events' own checks (part 2, fix 1); the kinds and names are now counted together (fix 6 above).
- **Goods read by an event's own check** (part 1): `PlayCarry.Have` and `VarietyUtil.InStores` leave out what is promised (part 2,
  fix 1); the four greying checks left on the game's count are fixed above (fix 5).
- **Setting out, the first steps** (part 1): packing for the road counts (part 2, fix 3).
- **The camps' good turns** (part 1): a grown-up, up and about (part 2, fix 6).
- **The social events and the outsiders' talk** (part 1): read and fixed in part 2 (fixes 2 and 7).
- **B gone by the answer** (part 1): the answers that need B greyed (part 2, fix 4); the default above (fix 3).

## Fine, and why

- **The blade taken up when carried off** (R12L-S3). The pupil walks over by the game's own `Equip` job, only when free (nothing in
  hand, not drafted, in a break or on the player's order), the blade reachable and reservable and theirs to equip
  (`EquipmentUtility.CanEquip`); a blade the haulers carried back is unforbidden by them. Nothing for the game to show.
- **The bed's new room** (R13L-W1). The order is the rule the review of rounds 12 and 13 set: a barracks, a bedroom whose bed nobody
  else has, then a storeroom, a workshop or a room of no other use; never another's bedroom or a hall.
- **A role's required work** (R14-E4). The answer is offered only to one the game's own gate lets in (`Precept_Role.RequirementsMet`,
  of the faith, no other role: `YearFour.CanGuide`), the same the game's role dialog reads, and the naming is told only once
  `IsAssigned` holds it.
- **An answer given late in the evening** (R14-E2, E3, E5, E8). The play-out frame waits for the next evening's hours (its deadline
  allows it) and says when (`PlayWords.Planned`); the hour of prayer stays for good. The guest's prayers were the one that didn't
  hold (fix 16), and with the pull held (fix 4) nothing of them lands without the guest.
- **The home lost while they are away** (R14-E9, E11). The caravan of one stays the player's on the world map; settled anywhere as a
  home, they come back there (`SeasonAway.Hour`, `Homes.IsHome`).
- **The loan's people turning hostile** (R14-E10). Goods owed to the colony come with a people at peace when the first can't
  (`Couriers.Choose`): the frame's rule for every delivery.
- **The woodpile with felling held wrong** (the answer effects). The party carries in what lies about and fells what the player
  marked; the woodpile day's words ("felling what had to be felled") promise no more. The answers that mark trees themselves are
  greyed while felling is held wrong (`DilemmaEffect_R8EMarkTrees`).
- **A room more than a quarter open** (the answer effects). The game's own line (`Room.UseOutdoorTemperatureUnroofedFraction`, 0.25
  in the reference assemblies): such a room is the open air to the game, and the player's own roof marks are still built.
- **The feast's raw food** (the answer effects). The sheet shows the most the answer may use; the cook takes what the meals need and
  the rest stays, to the colony's good; the promised count lets it go once the cooking is over (casting part 2).
- **A bonfire's wood** (the answer effects). With no stack as big as the fire's cost the one laying it carries the biggest and the
  fire burns full: to the colony's good, and what is seen (wood carried, a fire laid) is what happens.
- **Someone preferred to the fallback** (casting part 1). The commissions' maker is named as the one who made the piece, which stays
  true while they are down; the one who hears the guild walks out by the play-out frame, which waits within its hours or falls
  through with a word.
- **An event Rimfolk fires itself** (casting part 1). Not kept as the storyteller's own on purpose: the world events fire the same
  event at two of their beats.
- **The runner's fallback** (casting part 2). The paid answer is greyed when the silver is promised; the default is "Make do". When
  no courier can come, the silver and the goods change hands at once, the frame's old way; what is free covers the price, so what
  other answers promised still lies in the stores.
- **The game's own count, the rest** (casting part 2). Of the 83 direct reads, the four that grey an answer are fixed (fix 5); the
  rest are an event's or a question's trigger, the needs the council weighs (the steel, the wood, the food's days), the stuff for a
  bill or a blueprint that the game's own workers take at their own pace, or a line that names a count. None takes goods by it.
- **A wait's every tick** (casting part 2). The two waiting jobs ask `Together.Able` each tick only while someone waits: a job's
  name against seven names, and the queue only when it holds anything.
- **Five events whose default needs B** (a rule). An event's answer stands when its person has died, as the second review of the
  events and council chose; their B is gone only when dead, and the play falls through with a word.

## Worth a look in a game

Nothing was left that only the game can settle, but three of the fixes lean on the game in a way a game would confirm:

- **The desk's room** (fix 7): a mod's room role that doesn't report what a building adds (`GetScoreDeltaIfBuildingPlaced`) isn't
  foreseen. Look at a dining or rec room with a desk for a role change.
- **The frost store's roof** (fix 11): only cells a wall or column can carry get a roof, and the builders put it up in their own
  time; look at whether a store out of reach of the walls is still worn.
- **The held pull** (fix 4): look for the message of a conversion or a moved certainty when the talk or the prayers end, not at the
  answer.

## Each item

| Review | Item | Verdict |
|---|---|---|
| Rounds 12–13 | The school desk in the dining room (R12G-C3) | fixed (7) |
| Rounds 12–13 | The heater and the cooler need power (R12G-E2, R13L-E5) | fixed (1), the lamps too |
| Rounds 12–13 | The store out in the frost (R13L-W2) | fixed (11) |
| Rounds 12–13 | Which meat the courier and the cook take (R13L-E1) | fixed (8) |
| Rounds 12–13 | The drugs' shelf across two rooms (R12G-E8) | fixed (12) |
| Rounds 12–13 | The blade taken up when carried off (R12L-S3) | fine |
| Rounds 12–13 | The bed's new room (R13L-W1) | fine |
| Round 14 | A conversion at once (E3, E5) | fixed (4) |
| Round 14 | The altar and the spot in different rooms (E1) | fixed (15) |
| Round 14 | An altar already marked (E1) | fixed (15) |
| Round 14 | Where the woodcutters stand (E12) | fixed (10) |
| Round 14 | The loan among the couriers' trips (E10) | fixed (9); a people turned hostile: fine |
| Round 14 | The soft drink's ingredients (E7) | fixed (13) |
| Round 14 | A role's required work (E4) | fine |
| Round 14 | An answer given late in the evening (E2, E3, E5, E8) | fine; the guest's prayers fixed (16) |
| Round 14 | The home lost while they are away (E9, E11) | fine |
| Answer effects | Two answers promising the same goods | fixed before (casting), and fix 6 |
| Answer effects | A plan of hours given in the small hours | fixed (2) |
| Answer effects | The woodpile with felling held wrong | fine |
| Answer effects | A room more than a quarter open | fine |
| Answer effects | The courier cap | fixed (9) |
| Answer effects | Taming an animal the game can't tame | fixed (17) |
| Answer effects | A visitor sent away with their own lord | fixed (18) |
| Answer effects | Goods taken where they lie | fixed (20) |
| Answer effects | The feast's raw food | fine |
| Answer effects | A bonfire's wood | fine |
| Answer effects | Things set down near a spot | fixed (19) |
| Casting, part 1 | B gone by the answer | fixed (part 2, and 3) |
| Casting, part 1 | Someone preferred to the fallback | fine |
| Casting, part 1 | Goods read by an event's own check | fixed (part 2, and 5) |
| Casting, part 1 | An event Rimfolk fires itself | fine |
| Casting, part 1 | The kin in the cells | fixed (14) |
| Casting, part 1 | Setting out, the first steps | fixed (part 2) |
| Casting, part 1 | The camps' good turns | fixed (part 2) |
| Casting, part 1 | The social events and the outsiders' talk | fixed (part 2) |
| Casting, part 2 | The default answer that needs B | fixed (3); the five events: fine (a rule) |
| Casting, part 2 | The game's own count | four fixed (5), the rest fine |
| Casting, part 2 | Kinds and particular things | fixed (6) |
| Casting, part 2 | The runner's fallback | fine |
| Casting, part 2 | Banishment.ColonyAt | fixed (21) |
| Casting, part 2 | A wait's every tick | fine |

## The checks

Build (only the expected warning), the def validator (0 errors), the tests ("All tests passed", the review's 48 checks among them),
labelcheck, almanaccheck against HEAD, save_estimate `--strict` (no new saved collection: the plan still to begin and the held pull
are fields of entries already modelled, written only when set), interaction_audit `--open`, playout_audit (its candidate is the
moving-on question's "Ask them to join", older than this review), poolcheck, `plainlist_audit.py --check`, `event_coverage.py
--check`, `lives_coverage.py --check`, and nothing the DLL uses changed in 1.7 (the new calls: `PowerConnectionMaker`,
`RoomRoleWorker.GetScoreDeltaIfBuildingPlaced`, `TameUtility.CanTame`, `Lord.questTags`, `DropCellFinder.RandomDropSpot`).

## Mods that would help

None of the fixes needs a mod. The conduits, coolers, heaters and lamps are the game's own.
