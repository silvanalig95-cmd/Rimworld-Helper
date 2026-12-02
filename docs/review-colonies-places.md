# Review of the colonies, scenarios, places and the post (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens"; and their standing request for reviews: "testing whether everything works properly as intended,
whether it actually has also impacts on the game ... whether ... existing content ... can be just further enhanced". Never
reviewed as a whole: many colonies and homes (`Colonies/`: a fresh start and the founding window, the newcomers and their
window, the seat, two councils becoming one, another landing site, a scenario's start for a new colony, handing a colony over
(decision 6B) and the town it becomes (`TownsAfter`, `TownLife`, its layout, taking it back, its raids), `ColonyState.cs`
and the debug actions); Rimfolk's scenario parts (`Scenarios/`); the colony's names for its places and the last variety
(`Places/`); the post, the mailbag, the post rider and the colony's own rider with their supplies (`Post/`).

The fixed rules are kept by `Tools/Tests/ReviewColoniesPlacesTests.cs`.

## How it was read

- **The code**: every pass in these parts (the council's hour with the homes and the foundings, the region's hour and day
  with the hand-overs and the towns the colony was, the neighbours' hour and 250-tick watch with the post, the council's
  hour of life with the places) and what each does with more than one home, a home in space (Odyssey's orbit) and a home
  given up while something of it is under way; every arrival these parts make (newcomers walking in or coming down, a
  former colonist welcomed home, a town's people at the gate, a rider coming home); what each choice the player is offered
  does afterwards, read through to the code that acts on it; what is saved and by reference.
- **The rules**: every age (the hand-over's form, token and second by the age; the post by the colony's and its
  neighbours' age; a town's means of word; the founding kit); the colony is the family (the hand-over's head and second by
  office and standing; what counts as close or as one's own); plain words.
- **The player's mods**: the scenarios their active mods add (`docs/player-mods`, defs: Alpha Genes' two, Vanilla Factions
  Expanded's seven, the Gravship ones, A RimWorld of Magic's four and the rest) take the start's own path; their parts that
  aren't the game's or Rimfolk's are listed as not carried, as before, so none of them can fail a new colony's start.
- **The player's newest save** (Eastern Menistan, read with a script, `python3 -I`): one home, at tick 1,528,457; no
  founding, hand-over or town the colony was; the post comes (a medieval rider, last in on day 23, next on day 29), nothing
  waits in the mail, no rider is out; two mailbags; no named places yet. So none of the faults below had touched it: they
  come with a second home, a home given up, Odyssey's orbit or the first hand-over.

## What was wrong, and is fixed

1. **The hand-over's "taken along" for the prisoners and slaves did nothing.** The window offered "Taken along by those who
   go, in the caravan you form" with every way of going, the plan kept the choice, and nothing read it: the town set them
   free all the same, and with the journey planner or a founding party there was no caravan to take them in. It is offered
   now only when those who go form their own caravan (else a line says why, and they are set free in the town); the
   caravan's letter names them; and its "Form their caravan" opens the game's window with those who go and the prisoners
   and slaves taken along already chosen in it (`HandOvers.FormCaravan`, `HandOverMath.CaptivesFate`). Any still there when
   the last of those who go has left is set free, as the words said.
2. **The newcomers' passage was paid before the place was looked at.** With nobody going from the colony, the silver and
   food came out of the stores first, and only then was the place checked; a place taken since kept the passage, lost the
   newcomers chosen, and left the founding under way for good (no other founding could start). Where they are to come is
   looked at first now; newcomers alone with nowhere left to found call the founding off (`Foundings.NewcomersCome`).
3. **Newcomers were called to a home in space.** A founding by gravship counts its landing wherever it comes down, orbit
   included; the newcomers' call went out there, and they walked in from the edge of the map, into vacuum. No newcomers are
   called to a home in space now, the call is let go with the reason, and a choice from an older letter is refused before
   anything is paid (`FoundingMath.NewcomersWalkIn`).
4. **The first night's fire was laid out in the open on a home in space.** The founders' first night is a fire outdoors;
   in orbit the open is vacuum. There it is the speaker's words and the founders' mood, as with play-outs off.
5. **The colony's rider who came home elsewhere kept the answer for good.** On the way back only their own home's map
   counted: a rider the player sent on to another home of the colony's, or whose home was given up while they were away,
   came in, and the answer was never opened (the rider watched every 250 ticks, the letter never answered). Any home of the
   colony's is home now, and with their own home gone they make for the seat (`OwnRiders`, `RiderPackMath.HomeAgain`).
6. **Letters in the mailbag of a home given up waited there for good.** Nobody looks at a home the colony no longer has,
   and a save forgets the map, so the letter, its people's one letter under way, stayed in the outbox with nowhere to be
   taken from. On the post's hour they move to the mailbag at the seat, a letter packed by a caravan's member staying packed
   (`Outbox.Hourly`).
7. **Mail past the most waiting could throw.** With seventeen letters waiting and every one being carried in, picking the
   oldest to send by messenger failed. None is sent then (`MailIn.Add`).
8. **A town's people walked in at a home in space, and its letters ignored where its people went.** A former colonist
   welcomed home came to the home of the one they came home to, else the seat, wherever it was; the town's people giving it
   up came to the seat's gate; in orbit both walked in from the edge into vacuum. Both come to a home on the ground now. The
   hand-over kept the home those who went went to "for the town's letters", and nothing read it: the head's letters and the
   town's invitations go there now while it is the colony's, else to the seat (`TownsAfter.HomeFor`, `LetterHome`).
9. **References that couldn't be found again on loading.** A founding's party and those sent or kept against their wish, a
   question about moving, a hand-over's head, second and lists, and the fresh start's letters kept a colonist who had died
   and whose body was gone; the post's mail kept a home or a people the game no longer had, and a rider's ride their beast
   lost on the road and a home given up. Each is let go before saving.
10. **Blood alone made someone close.** The founding's wish counted a parent or child as "one of their own" (three times a
    friend's pull) whatever the two thought of each other, and the hand-over's and the founding's farewells and "parted"
    moods counted a parent, child or sibling as close the same way; a town's former colonist had a "kin" reason to come home
    for a child alone. A partner still counts always (a bond chosen); a parent, child or sibling only when the two get on
    (an opinion of 10, about the game's own kin warmth by itself), else they are weighed by opinion as anyone is
    (`FoundingMath.Close`, `OwnTie`; CLAUDE.md, "The colony is the family"). The founding window's reasons say so.
11. **The children in the colony's care were always the game's colonist kind.** The Orphanage's wards (and the same part
    carried to a new colony's start, or added to another scenario) came in a colonist's clothes whatever the colony's people;
    they are the colony's own people's children now (a tribe's in a tribe's clothes), the colonist kind where that can't make
    a child (`ScenPart_CouncilWards`).

## Made better

- **Quiet Wonders' dust where the mail is set down** at the mailbag, the game's own puff as the fallback (`QWSweep.Dust`).
- **Memory lights rising where a place is named** (`QWSweep.Remembered`), and **sparkles round a town's new head** as the
  banner, totem, keys or codes change hands at a hand-over (`QWPeople.Elected`); nothing showed at either before, so
  without Quiet Wonders nothing changes.
- **The mailbag's pane** is worked out twice a second instead of every frame while it is selected (the performance audit
  had it among the costliest panes).

## Read and left as they are (no fault found)

- **Many homes.** The councils, calendars, camps and the region per home (`ColonyState`, `ColonyBook`); what the hand-over,
  the founding, the merges and the seat do look at the home concerned; the post looks at every home, each with its own
  round; place names are kept with each home's map. Speech and supper talk show only on the map in view, by design.
- **The hand-over.** Who stays and goes, the head and second by office and standing; the vote; the people made allied at 80
  with the colony and at half the colony's goodwill with everyone else, permanent and natural enemies kept so; the bond by
  the game's own goodwill situations; the player's own faction untouched; the town made only once those who go have left
  and someone of the player's is elsewhere; a gravship's takeoff handled.
- **A town the colony was.** Its records drop pawns gone before saving and keep its former people in the world only while
  it stands; its letters, homecomings, days, raids, hardships and gate end with it; taking it back raises the colony limit
  by one at most.
- **Scenario starts.** Every part of another mod's scenario is listed as not carried; the people part is read from its
  fields; the kit is made while the start data holds the chosen; the gravship start only on a map made for them.
- **The post.** The outbox, the carriers who take letters their way, mail brought in, the post rider by age and the
  colony's own rider with supplies: every letter has a way out, an answer, a messenger after a while, or is told.
- **Rimfolk's scenario parts** set their stakes once, at the colony they were set at while it is a home, else the seat.

## What wasn't tried in the game

None of the above has been seen in a game. Worth a look: hand a colony over with prisoners, choosing to form the caravan
and take them along (they are chosen in the game's window); found a colony by newcomers alone on a place another people
settles before the window is confirmed (nothing paid, the founding called off); send the colony's rider, then send their
caravan on to another home on the way back (the answer opens there); give up a home with a letter in its mailbag (it moves
to the seat's).

## Mods that would help

None needed for these: the gravship and orbit are Odyssey's (enabled), the mounts Giddy-Up 2's (enabled).
