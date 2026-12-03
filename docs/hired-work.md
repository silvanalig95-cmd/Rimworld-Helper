# Hired work: a bounty, guards on contract, escorts, and the request board (3 December 2026)

This was `docs/bounties.md` (the bounty, 0.406.0); the guards, escorts and the board followed the same day (the sections
after "The frame"). `docs/bounties.md` is a pointer here.

## The bounty

The player, on the three wasp drones (Odyssey's `Drone_Wasp`, the AncientsHostile people) shut in the rooms of an ancient
building beside their base since the start: "are there any mechanics that can trigger ... other factions or characters or
whatever to come in and just kill them ... Not that I want this necessarily to be a free clearing of every enemy". Then: "if
I could, for example, put up a bounty for enemies on my map ... Then I can call it in when I don't want to do it myself ...
Without just having someone necessarily do it for free." Then, wider: "this bounty system, or basically exchanging money or
goods for services, could be expanded in many ways", with guards, escorts and other hired work to come, paid in silver or
goods; and on balance: "the prices should be according, and maybe it's not that easy to find a specific person for the job
... by default, these contracts ... should always be NPCs that I cannot control".

This is the first piece: the bounty, built as the first kind of a general frame for hiring people from outside. The
defence pieces (guards on contract, escorts, the board) came next, on the player's go ("go ahead with the defense ones
first, as I kind of need these right now"); work, skills, the world and goods are to follow on the same frame.

### What the player does

- **Where.** A button "Post a bounty" on an enemy on a home map: a hostile pawn up and about (a raider, a mech, a drone, a
  manhunter, an insect), a wild beast while it is a danger to the colony (a manhunter, one hunting the colony's people or
  animals, or one that attacked them within the day: `Bounties.BeastDanger`, `BountyMath.BeastThreat`; until the guards'
  round it showed on every predator of 60 combat power or more), or a mech cluster's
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
(`PactCalls`), the war band and the camps' carrying job. Hired guards for a season existed as a dealing (`DealKind.Hire`,
`HireKind.Guard`, a letter to a town's council): since the guards on contract, that option is greyed in the dealings with a
pointer to the board (`Dealings.WhyNot`, "CC_Hire_Deal_OnBoard"), so there is one way of hiring guards; a guard detail
hired by letter before goes on as it was. The Ashen Banner's squad still comes to the gate on its own now and then, as an
event (someone come unasked, like the bounty's unasked offer).

**How later services slot in** (built: guards on contract and escorts, below; the rest wait):
- **Work crews**: harvest hands, builders, haulers for a job (the camps' harvest hands, a dealing's crew today), paid on
  completion by the work done.
- **Healers and teachers**: a visitor who stays some days to tend the sick or teach a skill, paid per day or per lesson.
- **Scouts**: a request on a place on the region map, a rider who goes and comes back with what they saw.
- **Goods on order**: a request for so many of a thing, offers with prices and days, delivered by their porters
  (`Couriers.Deliver`), paid on delivery.
Each is a new `HiredWork`, a few lines in `Services.Rare`/`Accept` to hand its contract to its own file, its own window
section, and its knobs read from `ServiceMath`.

## The request board (Hired help)

The Defense window's second view (`Services/HiredBoard.cs`, page "Hired", key and "?" to the Almanac's diplomacy article).
Why a view and not a mode or a section: the region window holds the seven views it takes; the Defenses page's left column
is 330 pixels and the right one holds the defence lines, advice and gear, too narrow and too full for cards; a mode is the
same things seen another way, which this is not; and hired fighters are the colony's defence, which the player opens weekly
(docs/design/interface.md, "Where a new thing goes", rule 8: a window with fewer than five views). It shows:
- three tiles of what can be asked for: guards, an escort, a bounty, each with what it is, its price from (a silver chip:
  two fighters of the cheapest people at peace), and its act greyed with why not;
- **Under way**: each contract as a card in its people's colour: their icon and name, a status pill (on the road, on
  watch, fighting, holding their post, unpaid, waiting at the gate, away with the caravan, hunting), the band's portraits
  ringed by how they are (well, hurt, down, fallen greyed), the pay a day or a season as a silver or goods chip, what was
  paid so far and what is earned and not yet paid, how they live (the campfire's or the bed's own icon: their own camp and
  where, or so many beds for so many), their term as a bar in words (early, half kept, nearly kept; open-ended, seasons
  kept) and their spirits as a bar in words (in good spirits, content, grumbling, sour); the acts: Renew for a season,
  Send a doctor, End the contract;
- **Asked for**: each request with its steps (word being sent, word out, offers in), an offers pill, to whom (a people's
  chip, or anyone), the silver offered, and See offers / Take the request back;
- **Lately**: what ended, with a kept, broken or ended pill and what was paid in all.
This week: offers to choose, a wage the stores can't pay, a guard asking for the colony's doctor (Needs you); guards and
escorts in steps (Under way). The request window (`Dialog_Hire`, frame "Hire") and the offers window (`Dialog_BountyOffers`,
now for every kind) are drawn the same way.

**The bounty's windows, redone for looks** (the player's rule since 3 December 2026, "Looks matter"): the enemies by their
portraits or the thing's own icon in "On whom" and on the Defenses page's "Enemies on the land" (now cards with the people's
icon and pills for the days stayed and walled in); each people by its icon in its colour; how likely as three dots; the
price as a silver chip and a small stacked bar of its parts (their danger, pay for the road, half again); the free silver as
a chip; who sends the word by their portrait; each way an offer may be paid as a chip with the thing's own icon and its
button. A preview of the board and the bounty window, from sample data: `docs/services-preview.png`
(`python3 Tools/services_preview.py`).

## Guards on contract

`Services/Guards.cs` (the contract), `GuardCamp.cs` (their own camp), `GuardBillets.cs` (the colony's beds), `Hired.cs`
(what guards and escorts share), `HiredMath.cs` (the rules), `HiredStay.cs` (one of them asking to stay).
- **Asking.** How many (two, one more for each 40,000 of the home's wealth, six at most), how long (a season of 15 days,
  renewable; or open-ended, renewed while paid), how they live, how they are paid (by the day, settled every three days and
  at the end; or a season ahead for a tenth less, not given back if ended early), the price as the fair wage of the likeliest
  people (or the one asked) and its parts, half again for more answers, goods allowed. Who hears it: anyone, or one people,
  each with why, how likely, and how many of the colony's enemies it is at war with too. The word goes as a bounty's.
- **Offers.** Peoples who can send fighters, at peace with the colony (mercenaries whatever their goodwill): the ally,
  mercenaries, a neighbour by goodwill; a bounty's chance times 0.8 (times 0.85 again open-ended). Each sends what was
  asked as far as it can spare (three from a people of one town, four of two or three, six of more), one fewer three times
  in ten, never fewer than two; asks by its own worth (its age's wage, its camp, mercenaries 15 in 100 more), by why it
  takes it (an ally less, a neighbour more), give or take a tenth, a quarter of the time half again.
- **Their own camp** (`Rimfolk_Camp_GuardsOnContract`, the camps' frame, `CampWorker_HiredGuards`): at the spot the colony
  picked on the map (open ground off the home area and away from its buildings), else where they see fit; fire and huts,
  hunting and chopping for themselves, each one's own day and the camp's night watch in turns, their call to arms when
  raiders come (a camp that fights). Added by the worker: by day one of them at the colony's gate by turns (three hours
  each, two with four or more), a beast threatening the colony gone after first, a comrade down tended by their own; their
  stay kept open while the contract runs and only the contract strikes the camp ("time" kept or ended by the colony,
  "hiredUnpaid", "hiredQuit", "hiredLosses").
- **The colony's beds** (`LordJob_HiredGuards`, duty `Rimfolk_HiredGuardPost`, `JobGiver_HiredGuard`): their post at the
  gate; each in the think tree: the game's own fight against what comes near, a beast threatening the colony, a comrade down,
  a meal of the colony's when hungry (plainest first; their pack if it has none), their turn on watch at the gate
  (`Rimfolk_HiredWatch`), a bed when tired (those marked for them with the bed's button "For hired guards", then any free
  bed of the colony's, claimed for the stay and given back after; else the floor, which sours them).
- **A fight.** The game's own: a camp's call to arms, the post's hunt toil; against an attack three times the strength of
  the guards and the colony's fighters together, they hold their post (a camp stands guard by its fire) and the colony is
  told. They fight what is at war with their own people too, never their friends (the request window shows each people's
  shared enemies).
- **Hurt.** Their own tend a comrade who is down (no medicine of the colony's); once a day a badly hurt one asks for the
  colony's doctor (board and This week: "Send a doctor", `OutsiderTend`), which lifts their spirits and, if one was down,
  is a debt of life.
- **Pay.** Carried out to them by one of the colony (to their camp's fire, `CampAnswers.Carry`; to the one who speaks for
  them, `DilemmaEffect_CarryOut`). Earned wages are held as promised (`Services.Held`, `PlayCarry.Promised`). A payment the
  shelves can't make is missed once (their spirits fall hard, the colony is told, This week asks), tried each hour, and a
  day unpaid sends them off, their people remembering a broken contract.
- **Spirits** (0 to 100, start 60): a day housed +2 (their own camp always), on the floor -6, fed +1, hungry -8; paid on
  time +3, missed -15; a comrade lost -18; a fight won with them in it +5; the colony's doctor +3. Renew at 45 or more (70
  or more: a twentieth cheaper); open-ended, they give it up when a season turns below 25.
- **The end.** The term kept, the colony ending it (paid what was earned; a season ahead kept), unpaid, giving it up, half
  of them fallen, none left, or turned on (their people at war with the colony, or the colony harming them on purpose). Wages
  still owed are paid; their people's goodwill +4 kept, +2 ended by the colony and paid, -8 unpaid or paid short, -25 turned
  on; FactionMemory "contractKept" or "contractBroken".
- **Staying, rarely.** After 30 days of service, spirits 60 or more, and a reason worth a story (an opinion of 60 or more
  both ways with one of the colony, their people defeated, a life the colony's doctor saved), at the evening hour once a
  week a chance of 5 in 100; once a contract, once in 120 days at the colony. A letter (`ChoiceLetter_HiredStay`, recorded in
  the answers' log as "hired"): take them in (they join the game's way, `Arrivals.Join`) or let them serve on. Never bought.

## Escorts for a caravan or an expedition

`Services/Escorts.cs`. How they travel, and why this way: the game's caravans carry only the colony's own (its people,
prisoners, slaves, animals); the forming dialog, the caravan's loads, food and speed are built round them, and outsiders put
in as guests would carry and eat as the colony's own and be arranged by the player. A caravan of their own following ours
would need its own pathing and arrival on every map. So the escorts walk with the caravan out of sight, carrying their own
food, held in the world while it travels (`PassToWorld`, kept forever, let go when it ends), and come onto any map beside
its people (`CaravanEnterMapUtility.Enter`: an ambush, a site, a town to attack, home), their own group following one of the
caravan's people with the game's escort duty (`LordToil_EscortPawn`) and fighting what comes near. When a caravan sets out
from a map (`CaravanMaker.MakeCaravan`), escorts on it with its people go with them; a map going away with escorts still on
it hands them to the caravan first (`MapDeiniter.Deinit`); the caravan's inspect line names them. Nothing of the caravan is
changed.
- They walk in and wait at the gate (up to four days), going to the people of a caravan being formed; the first caravan to
  set out from that home takes them.
- Back at any home of the colony: paid their wage for each day away and 40 silver each for coming (their courier at the gate,
  `Services.Pay`), and they go home with their dead. The caravan lost: half the days. None of them left: a part for the
  fallen (the bounty's 15 in 100 a fallen fighter, half at most). No caravan set out: the fee for coming. Turned on: nothing.
- The escorts' wage a day away is a guard's times 1.2: three medieval escorts 54 silver a day; five days away, 390 with the
  fee.

## Every age

The answering people's age names their fighters (warriors of a tribe, men-at-arms, mercenaries of the machine ages), their
first word as they come and their camp's lines; the colony's means send the word (a radio call or a call by comms, a fire on
the hill, a beacon fire, a signal fire) as for the bounty.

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

Guards and escorts, in the same block:
- the wage: `GuardDayWageByAge` 11, 15, 22, 32 silver a fighter a day (tribal, medieval, industrial, spacer); `CampExtra`
  1.25 (their own camp); `SeasonDiscount` 0.9 (a season ahead); `RenewDiscount` 0.95 (renewed in good spirits);
  `MercenaryWage` 1.15; `EscortFactor` 1.2 (and `FeeEach` 40 each for coming);
- how many: `GuardsLeast` 2, `WealthPerGuard` 40,000, `GuardsMost` 6; `OneTownSends` 3, `FewTownsSends` 4;
- the right people: `GuardFind` 0.8, `OpenEndedFind` 0.85, `EscortFind` 0.9 of a bounty's chance; `FewerChance` 0.3;
- pay: `PayEveryDays` 3, `UnpaidGraceHours` 24;
- spirits: `MoraleStart` 60, `RenewAt` 45, `QuitBelow` 25; a day `MoraleHoused` +2, `MoraleRough` -6, `MoraleFed` +1,
  `MoraleHungry` -8; `MoralePaid` +3, `MoraleMissed` -15, `MoraleComrade` -18, `MoraleFight` +5, `MoraleTended` +3;
  `LosesTooMany` 0.5;
- staying: `JoinAfterDays` 30, `JoinMorale` 60, `JoinWeekly` 0.05, `JoinGapDays` 120, `JoinBond` 60;
- `EscortWaitDays` 4; `MaxGuardContracts` 1, `MaxEscortContracts` 1 a home; the hopeless fight (`HiredMath.HopelessRatio`
  3).
A typical price: three medieval men-at-arms in the colony's beds, 45 silver a day (about 680 a season by the day, 610 a
season ahead); in their own camp, 56 a day; three industrial mercenaries in their camp, about 95 a day.

## Not tried in the game

Built and checked by the build, the def validator and the tests (`Tools/Tests/BountyTests.cs`), not played. To watch:
the button on a selected drone and a mech cluster's building; the reach line for the drones in the ancient building
(a door the game locks, if Odyssey has one there, would leave the hunters with no way in: they would say so and go home
after eight hours); the hunters going in through the building's doors and fighting the drones; the courier coming for the
silver; the wrecks carried off when the spoils were taken; the unasked offer after ten days (dev mode: "Bounties: an offer
for enemies that stay, now"; "Bounties: hear every offer now"; "Bounties: the band of a taken bounty due now"; "Bounties:
what the book keeps (log)").

Guards and escorts (`Tools/Tests/HiredDefenceTests.cs`), not played. To watch: the guards' camp at a picked spot and its
gate watch by day; guards in the colony's beds finding the marked beds, eating its meals (and what that does to the stores),
the floor when beds are short; their watch turns at the gate; their going out against a raid and holding back from a huge
one; a manhunter or a predator after the colony's animals gone after; a downed guard tended by a comrade, and the doctor's
act; the wage carried out every three days and the missed-wage warning with empty stores; renewing, ending, an open-ended
watch's season turn; one asking to stay (dev mode: "Hired guards: one of them asks to stay, now"; "Hired guards: a day
passes for their pay and spirits"; "Bounties: the band of a taken bounty due now" brings any taken band now). Escorts: joining
a caravan formed with the dialog and one walked off the edge; appearing beside the caravan in an ambush and at a site;
leaving a site map with the caravan, carried if down; the caravan's inspect line; the pay back home. A raid by a people at
peace with the guards' people will not be fought by them (the game's hostility); the request window shows each people's
shared enemies for this reason.

## Mods that would help

None needed beyond what the player has: Vanilla Factions Expanded - Pirates (active) brings its mercenaries, who are
read by name as a people who fight for pay. No bounty-board or mercenary mod in `docs/player-mods` adds what this lacks.
For the guards and escorts too: Hospitality (active) keeps its guest beds for its own guests, and hired guards sleep in the
colony's own beds (those marked for them first); Medieval Overhaul's mercenary company is off in the player's list, and the
fighters come from the peoples already in the world, armed as their people arm, so nothing more is needed.
