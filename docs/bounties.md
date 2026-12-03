# A bounty on enemies on the land, and the frame for hired work (3 December 2026)

The player, on the three wasp drones (Odyssey's `Drone_Wasp`, the AncientsHostile people) shut in the rooms of an ancient
building beside their base since the start: "are there any mechanics that can trigger ... other factions or characters or
whatever to come in and just kill them ... Not that I want this necessarily to be a free clearing of every enemy". Then: "if
I could, for example, put up a bounty for enemies on my map ... Then I can call it in when I don't want to do it myself ...
Without just having someone necessarily do it for free." Then, wider: "this bounty system, or basically exchanging money or
goods for services, could be expanded in many ways", with guards, escorts and other hired work to come, paid in silver or
goods; and on balance: "the prices should be according, and maybe it's not that easy to find a specific person for the job
... by default, these contracts ... should always be NPCs that I cannot control".

This is the first piece: the bounty, built as the first kind of a general frame for hiring people from outside. Nothing
else of the frame is built yet (guards, escorts and the rest wait for the player's pick from the list below).

## What the player does

- **Where.** A button "Post a bounty" on an enemy on a home map: a hostile pawn up and about (a raider, a mech, a drone, a
  manhunter, an insect), a wild predator big enough to kill a person (combat power 60 or more), or a mech cluster's
  building. Several selected at once make one bounty. The Defenses page has a new section "Enemies on the land" (after
  "What you face"): each group (by their people, else their kind of beast) with how many days it has stayed, whether it is
  walled in where nobody can get to it, and its act ("Post a bounty", "See offers", or "Bounty taken").
- **The window** (`Dialog_Bounty`, Rimfolk's frame, key "Bounty"): on whom (the one or ones selected, their whole group,
  or all enemies on the land), whether fighters from the edge can get to them (walled in: the post is greyed); who hears it
  (anyone who will take it, or one people, each with why they would and "likely to answer", "may answer" or "unlikely to
  answer", never a number); what the colony offers (the fair price, or half again as much to draw more answers; whether
  they may ask goods or the spoils instead; the silver held from the stores until it is settled); how the word goes out
  (who goes to the comms console, or who lays a signal fire by the gate and with how much wood). "Post the bounty" is
  greyed with why not: another bounty open or under way at the home (one at a time), too little free silver, nobody to
  send the word, no wood, nobody near enough to see a fire, nobody at all who would take it.
- **The word goes out** on the map: the caller walks to the console and calls (a job, `Rimfolk_ServiceCall`), or carries
  20 wood out and lights the pacts' own signal fire by the gate (the same job and Quiet Wonders' smoke). By the colony's
  means in every age: a radio call, a call by comms, a fire on the hill (tribal), a beacon fire for their riders
  (medieval), a signal fire (industrial, spacer) where there is no console or the other side can't be called.
- **Offers** come back over the following hours, nearest first (1 to 6 hours by comms, 3 to 18 to a fire), each a message
  and a row in This week's "Needs you" ("2 offer(s) for the bounty on 3 wasps", act "Choose"). The offers window
  (`Dialog_BountyOffers`, key "BountyOffers") shows the steps (word being sent, word out, offers in), each offer with the
  people and why, and a button for each way it may be paid: "Take it for 210 silver", "Take it for 66 wood", "Take it for
  what is left of the enemies". "Take the bounty back" frees the silver. Nobody answers within three days: the colony is
  told plainly and the silver is free again. Offers left unchosen lapse the same way.
- **The hunters** walk in some hours later (4 hours, plus an hour a tile, 36 at most) from an edge, with Quiet Wonders'
  dust where it is on (the game's otherwise), and a letter. They are a war band (`Camps/WarCamp.cs`) with the order to go
  for the bounty's enemies first (`JobGiver_BountyTargets` in the duty `Rimfolk_WarBandHunt`, after fighting what is near
  them): to the nearest they can reach, then the game's own attack, waking a sleeping one by it. They open doors that
  belong to nobody (the game's own rule for people), so shut-in drones can be reached. They are never the colony's to
  command and never join it. Their fighters can be hurt or killed; the colony's own people take no part.
- **How it ends.** Done (every enemy of the bounty dead, downed, taken or gone while they hunt): paid in full by their
  courier at the gate (`Couriers.Collect`; taken from the stores at once with couriers off), or the remains carried off by
  them (the camps' carrying job); their people remember the contract kept (goodwill +4, `contractKept`). Given up after
  three days, or none of them left standing: a part for those who fell (15 in 100 of the price each, half at most), or
  nothing if none fell. No way to the enemies for eight hours: they go home, nothing owed. The enemies gone before they
  came: they turn back, nothing owed. The stores short at payment: what there is is paid, and their people remember being
  paid short (goodwill -8, `contractBroken`). The colony turning on them: the contract is broken (goodwill -25). One
  letter says plainly how it ended, and they carry their own dead home.

## The unasked offer

When a group of enemies has stayed on a home's land ten days or more (counted each hour only while they stay; a gap in
the counting counts as an hour or two at most), once a day there is an 8 in 100 chance that someone with a reason comes
to the gate with an offer (`Rimfolk_Evt_BountyOffer`, base chance 0: fired only by this roll, never by the storyteller;
never during a fight, with a letter waiting, or with a bounty open or under way). Not again for the same group within 30
days, nor at the colony within 12. Who comes, by the enemy's kind and the peoples around: a people whose calling fits
(salvagers for machines, hunters for beasts), an old enemy of the enemy's people, mercenaries, or the colony's ally;
never a mere neighbour. They ask a price (the same price rules) or the spoils where those are worth something to them
(the machines' parts, the beast's hide and meat, what raiders carried): "Pay them when it is done", "Let them have the
spoils" (greyed when they want silver only), "Send them away" (the default). Yes plays out as a bounty the colony posted,
their band coming within eight hours.

**For the player's drones.** Three wasps are 75 points of danger: a band of three, a price of about 200 silver at a day's
road (more from far off, more again now and then), the salvagers of a people at peace likeliest to come unasked for the
parts after ten days. The drones are AncientsHostile, a permanent enemy of everyone, so no people counts as their friend;
the doors of an ancient building belong to nobody, so the hunters can open them where the drones can't. Whether wasps
leave wrecks to carry off decides whether "the spoils" is offered at all (a race without a corpse leaves nothing).

## The frame (for the services to come)

Types (`Services/`): a **request** (`ServiceRequest`: the kind of work, what it is on, who it was posted to, what the colony
offers and whether goods may be asked, how the word went out, its offers), an **offer** (`ServiceOffer`: the people, why
they would, what they ask in silver, and goods or the spoils instead), a **contract** (`ServiceContract`: the people, the
coin and price, when it is paid, the work's own state, how it ended; where it stands is a dealing's own `DealStage`:
Agreed, Running, Kept, Broken, Ended), and the kind of work (`HiredWork`, so far only `Bounty`; new kinds go at the end).
`ServicePay` (silver, goods, spoils) and `ServicePayWhen` (on completion, up front, per day) are the terms. `Services.cs`
is the flow every kind shares (the means and the word going out, offers heard, taking one, taking it back, closing,
payment, what is held as promised); `Bounties.cs` is the bounty's own (its enemies, who takes it, its band and its end).
`ServiceBook` is a game component of its own (an older save starts it empty), looked at every 250 ticks at
`Sched.RareServices` (155, cheap with nothing open), the enemies' stay on that pass's tick of the hour. Saved: requests,
contracts and stays with caps (`ServiceMath.MaxClosed`, `BountyMath.MaxStays`), modelled in `Tools/save_estimate.py`.

**Why not the dealings' book.** `Dealings/` keeps dealings with one town's council (or a whole people) asked by a letter
that travels the post for days and is answered by the council's head; a dealing is one-to-one, its kind switches through
85 `case DealKind` sites in eight files (the Dealings tab, the letters, labels), and its record has no place for enemies on
the map, several offers or a band. Folding the bounty in would have added fields to every dealing saved and a kind to
every switch. So the frame is a small book of its own that reuses what fits: the dealings' stages (`DealStage`) for a
contract, their way of writing goods (a defName or PlayCarry's word, how many, the silver), `PlayCarry.Promised` for what
is held, `Couriers` for payment, `Pacts.CartChoices` for the goods a people values, the pacts' means of calling
(`PactCalls`), the war band and the camps' carrying job. Hired guards for a season already exist as a dealing
(`DealKind.Hire`, `HireKind.Guard`, a letter to a town's council); guards on contract could take over from there or join
the frame, as the player prefers.

**How later services would slot in** (none built; the player picks from this list):
- **Guards on contract**: a request "guards for the colony" (how many, how long), offers by peoples who fight, paid per
  day (`ServicePayWhen.PerDay`) in silver or goods, the contract running while the term lasts; they stay on the map in
  their own camp (the camps' guard kind, `Rimfolk_Camp_HiredGuard`, feeding themselves) or in the colony's beds and fed
  from its stores (cheaper), and take up arms against what comes (the camps' `guards`); broken when the pay stops.
- **Escorts for a caravan or an exploration**: a request on a journey (Journeys/), fighters who go along as a band beside
  the caravan's people on the world map and in its fights, paid on return, a part for the fallen as the bounty's.
- **Work crews**: harvest hands, builders, haulers for a job (the camps' harvest hands, a dealing's crew today), paid on
  completion by the work done.
- **Healers and teachers**: a visitor who stays some days to tend the sick or teach a skill, paid per day or per lesson.
- **Scouts**: a request on a place on the region map, a rider who goes and comes back with what they saw.
- **Goods on order**: a request for so many of a thing, offers with prices and days, delivered by their porters
  (`Couriers.Deliver`), paid on delivery.
Each is a new `HiredWork`, a few lines in `Services.Rare`/`Accept` to hand its contract to its own file, its own window
section, and its knobs read from `ServiceMath`.

## Balance: the knobs

All in one block at the top of `Source/ColonyCouncil/Services/ServiceMath.cs` ("Balance: the knobs"), read by the bounty
and meant for every later service:
- the price: `DangerPerPoint` (0.6 silver a point of the enemies' strength, as the Ashen Banner's contract), `FeeEach`
  (40 a fighter) and `DayWage` (10 a fighter a day of the road there and back), within `MinPrice` 150 and `MaxPrice` 2500;
- who answers: `AllyChance` 0.75, `MercenaryChance` 0.65, `CallingChance` 0.55, `OldFoeChance` 0.45, a neighbour
  `PeaceLeast` 0.08 to `PeaceMost` 0.35 by goodwill; `GenerousMore` 0.15; the road (`NearTiles` 6, `FarTiles` 40,
  `FarLeast` 0.25); `WinterFactor` 0.7; their nearest town's fortune (`FortuneFactors`, 0.55 struggling to 1.15
  flourishing); their strength (`OneTownFactor` 0.8, `ManyTownsFactor` 1.1); never above 0.9;
- what they ask: `AllyAsks` 0.85, `CallingAsks` and `OldFoeAsks` 0.95, `PeaceAsks` 1.15 of the offered price, give or take
  a tenth, the extra road's wages, and `DearChance` 0.25 of `DearFactor` 1.5;
- `MaxOpen` 1 (one bounty at a time at a home), `FireTiles` 25 (how far a signal fire is seen).
The bounty's own (in `BountyMath.cs`): the band (2.2 times the enemies' strength, three to seven fighters), `GiveUpDays`
3, `NoWayHours` 8, the part for the fallen (0.15 each, 0.5 at most), and the unasked offer (`StayDays` 10, `OfferDaily`
0.08, `OfferGapDays` 30, `HomeGapDays` 12). With three peoples around, a bounty posted to anyone gets an answer most of
the time in a good season and sometimes not at all; posted to one neighbour at peace, rarely.

## Not tried in the game

Built and checked by the build, the def validator and the tests (`Tools/Tests/BountyTests.cs`), not played. To watch:
the button on a selected drone and a mech cluster's building; the reach line for the drones in the ancient building
(a door the game locks, if Odyssey has one there, would leave the hunters with no way in: they would say so and go home
after eight hours); the hunters going in through the building's doors and fighting the drones; the courier coming for the
silver; the wrecks carried off when the spoils were taken; the unasked offer after ten days (dev mode: "Bounties: an offer
for enemies that stay, now"; "Bounties: hear every offer now"; "Bounties: the band of a taken bounty due now"; "Bounties:
what the book keeps (log)").

## Mods that would help

None needed beyond what the player has: Vanilla Factions Expanded - Pirates (active) brings its mercenaries, who are
read by name as a people who fight for pay. No bounty-board or mercenary mod in `docs/player-mods` adds what this lacks.
