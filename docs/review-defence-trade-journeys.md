# Review of the defence, trade, couriers and journeys (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", with the standing request of
28 November 2026 for reviews: "regularly reviewing what you have already added to the games ... testing whether everything
works properly as intended, whether it actually has also impacts on the game and it's not just flavor, whether ... existing
content ... can be just further enhanced". The defence, trade and dealings, the couriers and the journeys had never been
reviewed as a whole. The events and the council (`docs/review-events-council.md`) and diplomacy and the region
(`docs/review-diplomacy-region.md`) were the method.

Read: the defence (`Source/ColonyCouncil/Defense/`, 29 files: the survey of the ways in and its cache, the door rule, the
advice, the defence lines and their watch in a raid, the planner's placing), trade (`Trade/`, 11 files: Rimfolk's trade
window, its advice, sorts, the market card and the colony's trade record) and dealings (`Dealings/`, 10 files: supply
contracts, relief, proclamations, crews and guards hired, petitions, joint works, market rights, invitations, pen friends,
the world's letters, the warnings of a raid), the couriers (`Couriers/`, 13 files: trips, porters and their pack animals and
mounts, the mailbag, the exchanges, the fetches, the errands' couriers, the post's letters carried) and the journeys
(`Journeys/`, 8 files: the planner's plan, the last day and hours, the gate, the caravan's forming, the road's food policy),
with the two fixes named in the brief read again where they live: riding out to far work (`Integrations/GiddyUpRideOut.cs`,
0.266.5) and a colonist a world event sends to a far town (`World/FarErrands.cs`, `Peoples/Events2/SeasonAway.cs`, 0.275.1).
The main passes were read line by line (every place a pawn, a map, a town or a trip can be gone; every saved reference; what
is given and what is taken; every letter's answers); the panels and the pure rules where a pass leads into them.

The player's newest save (Eastern Menistan) was read for real data: its home map (275 by 275) stands in a ruined town, with
28 doors of nobody's (sandstone and limestone blocks) in the ruin's houses between x 164 and 220, z 89 and 148, round the
colony's own 15 doors (wood, x 164 to 176, z 107 to 131), and the defence lines' busiest way in is kept at (210, 149), on the
ruin's edge. Its couriers have made one trip, its dealings book and journey book are empty. The first bug below is on that
map.

The fixes are kept by `Tools/Tests/ReviewDefenceTradeJourneysTests.cs`.

## How it was measured

`Tools/defence_trade_journeys_audit.py` reads the code of the four areas (no game, no build) and reports:

- **keys**: every literal key the code names that the English language files lack;
- **letters**: every choice letter of the areas, and whether a right click can put it away while it still waits for an
  answer;
- **doors**: every place the defence reads a door off the map for the raiders' ways goes by whose door it is;
- **payments**: every courier trip that takes goods and is paid for them by the gate records what it is paid with, and the
  settling gives back the share for what the stores no longer held;
- **Quiet Wonders**: the places the areas show something on the map ask Quiet Wonders, and no game effect is called there
  without asking it first.

    python3 Tools/defence_trade_journeys_audit.py               # the counts and every list
    python3 Tools/defence_trade_journeys_audit.py --counts
    python3 Tools/defence_trade_journeys_audit.py --print keys  # or letters, doors, payments, fx

It exits 1 when anything is wrong. Run on the code before the fixes: 0 keys missing, 1 letter put away unanswered, 4 door
readings wrong, 6 payments wrong, 4 Quiet Wonders places missing; after them, nothing.

## Fixed

Most serious first.

1. **A ruin's doors read as the colony's shut doors** (`Defense/DefenseSurvey.cs`, `KindAt`; `DefenseMath.DoorKind`). The
   survey read every door on the map as a door of the colony's, shut to raiders (the shut-door rule of 0.274.1, which costs
   a shut door more than any walk). But a door that belongs to nobody (a ruin's, left as it was found) opens to anyone who
   walks up to it, raiders too (the game's `RaceProperties.canOpenFactionlessDoors`, on for people; `Building_Door.PawnCanOpen`
   asks it for a door with no faction). On the player's map the ruin's 28 doors turned the ways in aside round the ruin's
   houses, could stand in a gap as a "gate that already closes it" (and so drop the advice to close the gap), counted as
   the "second door behind the gate" of the fallback advice, and in a colony inside a ruin could make it "walled in all
   round" with every way in "a guess". Now a door of nobody's is open ground, walked over as the ground it stands on;
   another people's door is in the way, as their wall is, and not the colony's to hold or to have broken; only the colony's
   own doors are doors. A door of nobody's that is part of a bigger door of the colony's (a mod's door over several cells,
   whose own building stands on the same cell, as Doors Expanded's) is the colony's (`DoorOwnerBeneath`). A line made on a
   gap takes the colony's own door there as its gate, not a ruin's (`DefenseLines.FromChoke`), and a line's gap counts as
   closed by a door only when it isn't a ruin's (`DefenseLineFacts.Span`).
2. **The journey's question at the gate could be put away unanswered, and the travellers waited there for good**
   (`Journeys/Journeys.cs`, `ChoiceLetter_Journey`; `JourneyRun.Rare`). When the hour comes and someone isn't ready, a letter
   asks: wait an hour, leave without them, or call it off; meanwhile the others stand at the gate, excused from work (and,
   in a hard frost, at the cold's risk, `Harm/ColdHurts.cs`). The letter went with a right click like any other, and then
   nothing ever asked again: they stood at the gate until the planner was opened. Now it can't be put away while it waits
   for an answer (it can once the plan is over), and should it be gone all the same (put away before this, or taken off by
   another mod) the colony is asked again, at most once an hour (`JourneyMath.AskAgain`).
3. **A sale paid in full by the gate, with the goods then gone from the stores: the colony kept both** (`Couriers/`,
   `CourierTracker.Settle`, `CourierMath.PayBack`, `CourierTrip.NotePay`). Porters who come to buy set their payment down
   first, then take the goods from the stores; whatever the stores no longer hold when they get there (used, sold to a
   trader meanwhile, hidden) was simply not taken, and the payment stayed. A supply contract's season, a sale by an answer
   or a request granted could be paid for and never handed over, both ways (silver kept for goods not given, goods kept
   for silver not given). Now each trip that takes goods and is paid for them (`Exchange`, `CollectOrder`, `CollectThings`;
   two trips made one visit add their payments, `Register`) keeps what it is paid with, and when it settles, where the rest
   is taken the old way (never when the colony hurt them, their people turned on it, or the map is gone), the payment for
   what is still missing goes back from the stores, rounded down, with a message (`CC_Courier_PaidBack`, `..._PaidBackAway`
   when they never came in person). A payment of several kinds of things isn't shared out.
4. **Relief, a joint work's share, the stall's fee or a granted request counted as sent when the porters found none**
   (`Dealings/Dealings.cs`, `Step`; `DealingMath.Sent`). Once the porters' trip settled, the dealing went on as if all was
   sent: relief's goodwill and the town's better fortune, the work begun, the market's better terms for a season, the favour
   done; whatever the stores held. Now a trip that took less than agreed (where the rest was taken the old way) ends the
   dealing short, as the old way always did with nothing in the stores (`CC_Deal_Short`), or, when they took part of it,
   with its own words (`CC_Deal_ShortPart`). A trip that ended is kept two hours at least before it is let go
   (`CourierMath.LetGo`), so the dealing's hour reads how it went.
5. **A rider lost in loading put the others on the wrong beasts** (`Couriers/CourierTrip.cs`, `CourierMath.DropLost`). A
   trip keeps its people and their mounts side by side (`mounts[i]` is `people[i]`'s). After a load with one of the people
   lost (a mod gone, a pawn the world let go), the person was taken out but not their beast's place, so everyone after them
   was matched with the beast before. Now the lost one goes with their beast's place, and that beast goes past the people,
   riderless, still sent off with the rest.
6. **A journey planned to a town that is gone set off without a word** (`Journeys/JourneyRun.cs`, `DestGone`). A journey is
   planned up to a month ahead; a town can be given up in the region's rise and fall, or razed, meanwhile, and the caravan
   then walked to an empty tile while the message said it set off for the town. Now a day ahead the player hears the town
   is gone, while the plan can be changed (`CC_Journey_DestGone`), and the setting-off says they head for where it stood
   (`CC_Journey_DestGoneOff`).

## Quiet Wonders where the couriers and the journeys show something on the map

`Couriers/QWCouriers.cs`, and the people's helpers (`Integrations/QWPeople.cs`); only where the camera can see it, a few at a
time, each effect one of Quiet Wonders' own in the player's active mods.

- **A porter's load set down by the mailbag**, and an event's visitor setting down what they carried in: a little dust on
  the first few cells it goes down on (`QWSweep.Dust`).
- **A journey's party seen off at the gate**: a few memory lights between the traveller who speaks and each of those seeing
  them off who stands near them (`QWPeople.Parting`), and, for a founding party leaving for good, round each of those going
  (`QWPeople.Farewell`, at most four). These no longer wait on the words over their heads being on.
- **Porters walking in with a pack animal or on mounts** raise Quiet Wonders' road dust already (`Integrations/QWPCamps.cs`,
  `QWPMath.CourierCaravan`), so nothing was added there.

None of these places showed anything before, so without Quiet Wonders, or with its setting off, nothing changes. Not given an
effect: a caravan coming home is the game's own; the defence is read on a page and drawn as the overlay's own lines.

## Read and found sound

- **The porters reach the mailbag, or say why not** (the to-do of 15 November 2026, built in 0.254.0): every reach in
  `Couriers/` takes any way in (`Danger.Deadly`, as the game's own travel), with none at all they set it down as near as they
  can get and the message says why, once a trip (`CarrierTests`).
- **Nothing stalls for good**: a courier trip waits at most three days to come (`GiveUpTicks`), a day's walk in, six hours at
  its business (ten for an errand), fourteen in its group at most (`LordJob_Courier.lateTicks`), and settles once whatever
  happens (the map gone, the setting off, their people at war, a reload, harmed, the cold); a dealing ends with its people
  defeated or at war, its town fallen, its home gone; a journey plan is called off when its home is no longer a home or the
  setting goes off; a beast waiting for its rider out at work waits a day after their job began at most
  (`RideOutMath.WaitExpiry`); a colonist away on a world event's errand is never on no tile (the season away sets out from
  the event's tile, a tile kept even when the town is gone, and home is the home's own tile).
- **Saved references**: every trip, plan, slot and road-food entry drops a pawn the game let go after loading; maps and
  peoples gone are noticed on the next pass. The one gap was the riders and their beasts (fix 5).
- **Goods**: nothing is given or taken twice (a trip settles once); what a courier carries off the map is cleared from their
  pack; a journey's packs go back to the stores when it is called off, a traveller left behind unpacks. The one hole was the
  payment kept for goods not handed over (fixes 3 and 4).
- **Prices**: Rimfolk's own trade window sets every count through the game's own limits and pays by the game's own
  `TryExecute`; every price is the game's (with its rule that a sale never pays more than a purchase costs). Rimfolk's better
  terms with a people (market rights, terms posted, a pen friend: 8 in 100 at most, `DealingMath.MaxOffset`) and the other
  parts' small offsets go through the game's own negotiator sums. No buy-low-sell-high loop was found.
- **Harm**: nothing in the four areas hurts anyone itself; a messenger set upon on the road, a courier bringing a town's
  sickness and the cold at the journey's gate go through the shared harm budget in their own parts (`Harm/`).
- **The right map**: no pass uses the map in view; the defence survey is per map, kept and let go with the map; the panels
  alone show the home in view.
- **Passes**: nothing ticks in the survey (worked out on demand, kept an hour, a day when nothing changed); the lines' watch
  is every 250 ticks only while the map has lines or a raid; the couriers', the journeys' and the dealings' passes do
  nothing while nothing waits.

## Left, and why

- **A supply contract's season counted as kept before the porters came**: the season's goodwill (1) is given when its
  porters are sent for, and the contract's count of deliveries moves then. With fix 3 the colony no longer profits from a
  season it couldn't hand over, so the small goodwill was left as it is.
- **A trip that ended because the colony hurt its porters** (killed, arrested) leaves a dealing waiting on it counted as
  sent, as before: the harm has its own consequences (the people's goodwill, the trip's flight), and the words of a short
  delivery ("the stores no longer hold it") would be untrue there.
- **Other mods' doors**: a door of nobody's is read as a ruin's, open, unless it stands on a building of a people (meant for
  a door over several cells whose parts belong to nobody, as Doors Expanded's may; none was in the player's save to look at).
  More Door Variants' louver doors in the save are the colony's own, and read so.

## Not tried in the game

The survey on the player's own ruined town (the red ways through the ruin's doors, the narrow places and the advice after);
a supply contract or a sale whose goods are sold off before the porters come (the message and the silver going back); a
dealing's relief found short; the journey's letter right-clicked (it stays) and a plan whose letter was put away in an older
version (asked again); a journey to a town given up; the dust at the mailbag and the lights at the gate with Quiet Wonders.

## Mods that would help

None needed: the effects are Quiet Wonders' (active), and the areas' graphics are the game's own and the player's door mods.
Of the subscribed mods not enabled, Medieval Walls (`kongkim.medievalwalls`, Workshop 2883913520,
https://steamcommunity.com/sharedfiles/filedetails/?id=2883913520) would give a medieval colony's defence lines walls of
the age to build; it is made for 1.2 to 1.6 and not marked for 1.7, so it may not load in the player's 1.7 game, and the
defence helper would take its walls only as walls the colony can build (by their def, not by name).
