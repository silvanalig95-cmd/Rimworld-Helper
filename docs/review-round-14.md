# Review of content round 14, after its release

Content round 14 (faith, drink and the neighbours, `docs/content-round-14-faith-drink-neighbours.md`, prefix R14: twelve events)
was built on 2 December 2026 and released (0.391.0) without being played. This review read each event against its notes and the
game's own ways, as the review of rounds 12 and 13 did (`docs/review-rounds-12-to-13.md`). For each it asked whether every answer
does on the map what its words say, by the game's own mechanics, and whether the game will take it (the ritual spot or altar, the
timetables, the conversion, the role, the table, the work handed over and given back, the drug policy, the courier both ways, the
bill, the season away, the felling); whether the trigger reads the game rightly and can come in a normal game without being true
all the time; what happens when someone dies, leaves, is downed or drafted in between, or Ideology or a mod's def is missing; and
whether the later rules hold (harm only through the shared budget, no mood, the gods unseen, words and map agreeing, one-sentence
speech). The game's API was read from the 1.6 reference assemblies (signatures only) and reasoned about from the game's known
behaviour; the player's mods from `docs/player-mods`.

Read: `Happenings/Round14Events.cs`, `Round14Math.cs`, the round's defs and words, `Peoples/Events2/SeasonAway.cs` (the kind
`r14:away`), and the frames each leans on (`HappeningWorker_Setting` and the event base, `Couriers/Couriers.cs` and its tracker,
`Dilemmas/AnswerShifts.cs`, `PlayOut/PlayOutEffects.cs`, `PlayOutGroupEffects.cs` (the errand), `PlayStrangers.cs`, `PlayCarry.cs`,
`OnMapThings.cs` and `OnMapTimed.cs` (the felling), `Integrations/ToastDrinks.cs`, `Faith/Faiths.cs`, `FaithPeople.cs`,
`FaithEvenings.cs`, `YearFour.CanGuide`, `FaithClash`, round 12's drink and policy look-ups, the calendar's days, `RoomUtil`).

The fixes are kept by `Tools/Tests/ReviewRound14Tests.cs`; the review's rules are in `Happenings/ReviewRound14Math.cs` (`RR14Math`)
and one in `Couriers/CourierMath.cs` (`SameVisit`).

## Fixed

Most serious first.

1. **A drug policy of one's own took more than drink for pleasure** (R14-E8, `DilemmaEffect_R14OwnPolicy`). The answer looks for
   one of the colony's policies that gives no drink for pleasure and is otherwise like theirs, and took one with a line off. The
   game's own policies differ by one line: Social drugs (beer and smokeleaf for pleasure, the policy new colonists get) and No drugs
   differ only by the smokeleaf, so a colonist on Social drugs was moved to No drugs and lost their smokeleaf too, while the card
   says only drink. Drinks on a schedule were not compared at all, so One drink per day's daily beer could be lost, against "anything
   on a schedule stays as it was". It now takes only a policy the same as theirs in every line but drink for pleasure (a drink's
   habit and schedule kept), else a copy of theirs as before; and never for one who has died since the card.
2. **The feast's soft drink could be a dessert or cannibal coffee, and the bill made more than it said** (R14-E7,
   `R14Events.SoftDrinkBill`, `DilemmaEffect_R14SoftDrink`). A soft drink was any social drug a teetotaler may have that a bench
   makes. Vanilla Cooking Expanded's desserts (in the player's list) are filed by the game as such, made at the stove, so "brew
   something at the bench" could order desserts; Vanilla Brewing Expanded's cannibal coffee, made from people, could be the first
   such recipe at a bench. And the bill was set to the cups wanted, though one go at a bench can make several. It is now a fluid a
   teetotaler may have and never made from people, at a bench that can take bills now, the bill done as many times as makes the
   cups, and the card and the message say the cups that makes. The same rule (a drink is a fluid) is in `ToastDrinks.IsToastDrink`,
   so the toasts no longer pour desserts and the feast's count of cups in store no longer counts them.
3. **The seed lent was folded into the courier who brings it back** (R14-E10, `DilemmaEffect_R14Loan`, `Couriers.Register`). The
   loan sets the return trip first, for ten days on, then the seed goes out: carried to the visitor, or, with the visitor gone
   before the answer or the setting for answers on the map off, fetched by their courier. The couriers join two trips one answer
   asks for into one visit, and the fetching was joined to the return: nothing went out now, and ten days on the courier brought 80
   and took 60. Trips of one answer are now one visit only when they would come within a day of each other.
4. **The guest let pray never stayed the night** (R14-E3, `DilemmaEffect_R14GuestSway`). The answer says the guest prays at the
   place this evening "before sleeping by the gate", as the guest asked; nothing kept them, and their visit ended at its own hour,
   at times before the evening's prayers. They now stay until first light, asleep by the colony's wall from nightfall (the game's
   visit held, as the meal-and-a-night answer does).
5. **An hour for prayer came again for the next hour** (R14-E2). The trigger counted believers who work through an evening hour,
   the game's "anything" hours among them, so once 18:00 was given it came again for 19:00 and then 17:00, asking the same people for
   a second hour (the notes: "once the hour is free it can't come for the same people"). Those who already have an evening prayer
   hour off work (recreation or meditation, the event's or the player's own) are no longer counted, and the answer gives no second.
6. **A role of the faith could be offered while the game holds it inactive** (R14-E4). Ideology keeps a role inactive until the
   faith has enough believers in the colony (its own count for the role); named then, the holder gets none of its powers, which the
   card promises. The event and its answers now read the game's own `Active`, and the naming is told only once the game holds them
   in the role.
7. **The woodcutters' trees and the faith against felling were read otherwise than the felling reads them** (R14-E12). Felling held
   wrong was asked of the grown, free and up only, while the felling itself (`DilemmaEffect_Felled`) holds back for anyone at home: a
   child, a slave or one laid up of such a faith let the answer through, and the felling then set the logs down with no tree cut.
   The trees counted included sown, special or fogged ones the felling never takes. And with the woodcutters gone on before the
   answer, the trees fell at once by A with nobody swinging an axe. Now the same people and the same trees as the felling, and the
   answer is greyed once the woodcutters have gone.
8. **The meat given to the hunters was one kind, human meat first if the stores held most of it** (R14-E11). The answer gave thirty
   of the colony's most plentiful raw meat: human meat if that was it, and greyed out with thirty spread over several kinds. It now
   gives any raw meat in the stores, human and insect meat last, as the errand's own "meat".

## Looked at and left (sound)

- **The place for the rites** (E1). The game's ritual spot (a gathering spot without Ideology) or the smallest altar of any mod, a
  blueprint for the builders, in a hall (a room the colony eats or relaxes in, judged by what is in it, or its throne room; never a
  cell, a room with a bed or a freezer), searched to its end before the next, else open ground in the home area where no tree grows;
  never on a cell by a wall or a door. B helps build the altar.
- **The hour of prayer** (E2). The game's timetable, only the hour found and only for those who work through it; meant to stay, as
  the card says. The prayers that evening gather at the place, only the faith's believers (everyone without Ideology).
- **Conversion** (E3, E5). The game's own certainty and conversion through `Faiths.Sway`; the guest's only for the wavering, the
  talk's for B toward A's faith; nothing without Ideology's faiths.
- **The role** (E4). The game's `Precept_Role.Assign`, to one who meets `YearFour.CanGuide` (of the faith, grown, no other role, its
  requirements met); never the leader or the moral guide; the work it rules out shown.
- **The table** (E5, E8). The visit with `sit`: the two sit down together at a table by the play-out frame's own job.
- **The work handed over** (E6). `AnswerShifts.HandOver`: saved with the game, put back the next day only where nobody changed it;
  a death ends that side's shift only; drafting doesn't touch work settings. The rest in bed is the calendar's rest day.
- **The cask** (E7). Bought by courier, the drink in their packs and the silver taken from the stores (`Couriers.Exchange`), its
  price shown; with nobody to send, set down by the gate. Never Alpha Memes' rum from the dead or the settlers' chemshine.
- **The season away** (E9, E11). `SeasonAway`'s kind `r14:away` is registered; each sent colonist is a caravan of one on the game's
  roads, kept in the world for their days, home again with grain or the land's meat at their feet, practice and goodwill. Death on
  the road is the frame's letter; a people turned hostile sends them home early with nothing; the answer is greyed for anyone who
  can't leave (down, drafted, away, one of the last hands).
- **The loan's order** (E10). The return is set for its day before the seed goes, so nothing is lent that nobody would bring back
  (now also kept apart from a courier fetching the seed: fix 3).
- **The woodcutters' felling** (E12). Their own people with their own axes, by the game's cutting job, outside the home ground and
  its zones, the logs by the stumps; logs sold carried out to them or fetched, the silver set down.
- **Conditions.** Ideology on or off (the role and the quarrel only with it; the others with a plain form), the colony's calendar's
  feast days with their kept year, the game's hangover, alcohol tolerance and addiction, raw plant food in store, the seasons with
  the endless summer, who does which work: each can be true in a normal game and stops once answered or the state is gone.
- **No mood, the gods unseen, plain words.** No thought in any answer; no god named; nobody hurt by the round's own code (the roads
  are the world's, named under the answer); no speech line of its own.

## To watch in the game

These can't be settled without the game.

- **A conversion at once** (E3, E5). The guest's and the talk's sway land when the answer is given, before the evening's prayers or
  talk. Both are small, but one already near the end of their certainty could convert before sitting down.
- **The altar and the spot in different rooms** (E1). The card's {PLACE} is where the spot would go; an altar too big for that hall
  goes to the next, which its own sheet line names.
- **An altar already marked** (E1). A blueprint or frame of the player's own altar isn't a place for the rites yet; the event could
  come while one is being built.
- **Where the woodcutters stand** (E12). The trees counted lie within forty cells of the colony's middle, the felling takes those
  within twenty-four of the woodcutters: in thin woods it may find fewer. Their visit isn't stretched for the work; if it ends first
  they go with part of it done.
- **The loan among the couriers' trips** (E10). It waits ten days among the colony's courier trips; with more than twelve at once
  the oldest waiting is settled the old way, which could set the loan down early (the frame's rule for any trip set for a later
  day, the neighbours' letters' answers too). Should the visitor's people turn hostile in those days, another people may bring it.
- **The soft drink's ingredients** (E7). The first fitting recipe at a bench that takes bills, whatever the stores hold: without its
  tea leaves or beans the bill waits.
- **A role's required work** (E4). Whether the game's assignment asks more than the role's own requirements (work the role needs
  done); the naming is now told only once the game holds them in it.
- **An answer given late in the evening** (E2, E3, E5, E8). The prayers, the talk or the visit wait for the next evening; the guest's
  night ends at first light.
- **The home lost while they are away** (E9, E11). The season away's own frame: their caravan stops where the road home ends.
- The round's own list of what is worth watching stands as written (its notes, "Not tried in the game").

## Each piece

| Piece | Found | Changed |
|---|---|---|
| E1 a place for the rites | sound: the ritual spot or the smallest altar, a blueprint in a hall or the open | to watch: two rooms, an altar marked |
| E2 an hour for prayer | came again for the next hour once one was given | not for those with an evening hour off (fix 5) |
| E3 a guest of another faith | the guest let pray never stayed the night the words promise | stays until first light (fix 4) |
| E4 a role of the faith left empty | offered while the game holds it inactive | only when active, told once held (fix 6) |
| E5 a quarrel over faith | sound: the game's memory of a quarrel, the table, the conversion | to watch: the sway at once |
| E6 the morning after | sound: the game's hangover, the work handed over and back, rest in bed | - |
| E7 a brew for the feast | a dessert or cannibal coffee as the soft drink, batches counted as cups | a fluid never from people, batches (fix 2) |
| E8 going to bed drunk | a policy one line off taken, schedules unread | only one alike in every line, else a copy (fix 1) |
| E9 hands for the neighbours | sound: the season away to their town and home with grain | - |
| E10 the neighbours come to borrow | the seed's fetching joined to the return ten days on | trips of one answer one visit only within a day (fix 3) |
| E11 a hunt with the neighbours | the meat given one kind, human first | any raw meat, human last (fix 8) |
| E12 the neighbours' woodcutters | the faith and the trees read otherwise than the felling; felled with them gone | the felling's own reading, greyed once gone (fix 7) |

## The checks

Build (only the expected warning), the def validator (0 errors), the tests ("All tests passed", the review's 42 checks among them),
labelcheck, almanaccheck against HEAD, save_estimate `--strict` (no new saved collection), interaction_audit `--open`, playout_audit
(its two candidates are the moving-on questions' "Ask them to join", older than this round), poolcheck, `plainlist_audit.py
--check`, `event_coverage.py --check`, `impact_audit.py --filter R14` (36 answers, none flavour-only, thin, empty, promising more or
dominated), and nothing the DLL uses changed in 1.7.

## Mods that would help

None of the fixes needs a mod. Vanilla Brewing Expanded's teas and coffees, already in the player's list, are the soft drinks the feast
now orders; nothing to add.
