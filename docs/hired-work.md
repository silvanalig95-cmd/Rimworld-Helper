# Hired work: a bounty, guards on contract, escorts, work and skills, the world and goods, and the request board (3 December 2026)

This was `docs/bounties.md` (the bounty, 0.406.0); the guards, escorts and the board followed the same day (the sections
after "The frame"), then work and skills (a building crew, harvest hands, carriers to a town, a travelling doctor, a master
who teaches, a tamer; the section "Work and skills"), then the world and goods (scouts, a guide for a journey, a messenger,
an order for goods, a commissioned piece; the section "The world and goods"). `docs/bounties.md` is a pointer here.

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

**How later services slot in** (built: guards on contract and escorts, below; work crews, healers and teachers in "Work and
skills"; scouts and goods on order wait):
- **Work crews**: harvest hands, builders, haulers for a job (the camps' harvest hands, a dealing's crew today), paid on
  completion by the work done.
- **Healers and teachers**: a visitor who stays some days to tend the sick or teach a skill, paid per day or per lesson.
- **Scouts**: a request on a place on the region map, a rider who goes and comes back with what they saw.
- **Goods on order**: a request for so many of a thing, offers with prices and days, delivered by their porters
  (`Couriers.Deliver`), paid on delivery.
Each is a new `HiredWork`, a few lines in `Services.Rare`/`Accept` to hand its contract to its own file, its own window
section, and its knobs read from `ServiceMath`.

## The request board (Hired help)

The council window's fifth view, after Colony (`Services/HiredBoard.cs`, page "Hired", key and "?" to the Almanac's
diplomacy article). It was built as the Defense window's second view and moved the same day, 3 December 2026 (the player:
"the hired help doesn't make sense under the defense menu, since it doesn't just include defensive options"): the board
holds work, skills, the world and goods besides guards, escorts and bounties, and the council is who hires, pays and keeps
the contracts. Its address, key, search entry, "?", Almanac page and saved data did not change, so links, letters and
This week's rows still open it. Why a view and not a mode or a section: the region window holds the seven views it takes;
the Defenses page's left column is 330 pixels, too narrow for cards; a mode is the same things seen another way, which this
is not (docs/design/interface.md, "Where a new thing goes", rule 8: a window with fewer than five views; the council had
four). The Defenses page keeps a card under the enemies on the land, "Guards, escorts and bounties": the board's icon, the
three kinds by their icons, lit while one is under way at this home, how many are under way, and a button "Hired help" that
opens the view (`DefensePanel.HiredCard`). It shows:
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
  One taken in is counted as joined (`ServiceContract.joined`), never as fallen; when it is the last of them (a doctor, a
  master or a tamer comes alone), the contract ends there, said as joined (`HireEnd.Joined`), with what was earned paid.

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

## Work and skills

The player, 3 December 2026: "hiring people to do certain things, NPCs, could be expanded in many different ways ... and
then also apply to perhaps other services that I could use, not only necessarily defense", and the go for all of them
("start with the priorities I mentioned, but then go ahead with all the rest as well after"), with the same balance rules as
the guards. Built on the same frame (`Services/`): six new kinds of `HiredWork` at the end (Builders, Harvest, Haulers,
Doctor, Teacher, Tamer), each asked for from a tile on the board through one request window (`Dialog_HireHands`,
`HandsWindow.cs`), answered by the frame's offers, taken as a contract, and played out by `Hands.cs` (the shared flow: who
answers, offers, terms, coming, the hour, pay, the end), `HandsWork.cs` (the work on the map), `HandsJobs.cs` (the job
drivers), `HandsCamp.cs` (their group in the colony, their camp's worker, the blueprint's button), `Haulers.cs` (carriers),
`HandsBoard.cs` and `HandsUi.cs` (the board's cards and the looks), `HandsMath.cs` (the pure rules).

What the work kinds share with the guards: a people at peace answers, their ally likeliest, then a people whose ways fit the
work (`HandsMath.Fits`: Rimfolk's callings, and the player's mods' peoples by faction defName from the active rows of
`docs/player-mods/factions.tsv`), then a neighbour by goodwill; each kind finds the right people less often than a bounty
(`BuildFind` 0.85 to `TeacherFind` 0.6). An offer names who they send and how skilled (a people whose ways fit sends one
`CallingSkill` 2 levels better), asks by their age and that skill, an ally a little less, a mere neighbour more, a quarter of
the time half again, and may take goods instead. Those who stay live in their own camp (`Rimfolk_Camp_HandsOnContract`, a
quarter dearer, feeding themselves) or in the colony's beds and meals (`LordJob_HiredHands`, duty `Rimfolk_HiredHandPost`,
each choosing in the think tree, `JobGiver_HiredGuard`), the same bed button ("For hired help"); their spirits, missed pay
(a day unpaid and they go), "Send a doctor" for one badly hurt, the colony's acts on the board, and joining only rarely by a
circumstance worth a story, after `HandsJoinAfterDays` 10 (most work takes less than the guards' 30 days). They are never the
colony's to command, keep out of a fight on the land (no work while it goes on; the game's own fight only against what comes
within 8 cells of them), and work from six in the morning to nine at night (a doctor tends the urgent at any hour).

### How hired hands work on the map, and why this way

The game lets anyone with a job driver do work on any thing; what decides whose it is are the jobs' own small rules. Each
kind is the game's own work done by someone not of the colony, through Rimfolk's own jobs where the game's would hand the
result to the worker's people or check the colony's settings a stranger can't meet:
- **Builders.** The game turns a blueprint into a frame when the first material arrives (`Blueprint.TryReplaceWithSolidThing`),
  giving the frame its worker's faction: a building raised by a hired mason would be their people's, not the colony's. So the
  crew lays out a blueprint as the colony's own frame itself (`HandsWork.MakeFrame`: the game's own `MakeSolidThing` by
  reflection for its stuff and style, `SetFactionDirect(Faction.OfPlayer)`), only once something can be brought for it (an
  empty frame waiting on nothing helps nobody). Materials come only from the colony's storage, never forbidden, by the game's
  own `HaulToContainer`; a frame with all it needs is finished by `JobDriver_HiredBuild` (the camps' own builders' driver,
  `JobDriver_CampBuild`, for a frame of the colony's: the builder's construction speed, the stuff's pace, the frame's effect,
  the skill learnt, `Frame.CompleteConstruction` with its quality), the frame reserved so the colony's builders leave it to
  them meanwhile; the work put in is counted for their pay. A wild plant or a loose item in the way is cleared by the game's
  own jobs; nothing else of the colony's is touched (that piece waits). The logs of trees they fell are left free to the
  colony each hour (the game drops a stranger's cuttings forbidden). The set: every blueprint of the colony's (those laid later
  too), those inside one of the map's areas (the game's own area tool), or those marked with the blueprint's button ("For the
  hired builders", kept by the cell so the mark holds as the frame rises; `ServiceBook.buildMarks`, let go once built). They
  go home when nothing is left in the set, or after `IdleDays` 2 with nothing they can do (no materials).
- **Harvest hands.** The colony's ripe crops in its growing zones (`CampLand.Crops`, not marked for cutting) reaped as the game
  reaps one (`JobDriver_HiredReap`: the plant's harvest work at their pace, the game's effect, `Plant.PlantCollected`, the
  yield by their harvest yield), the yield set down free to the colony and carried to its stores by the game's
  `HaulToCellStorageJob`. Paid by the day, or (where their people take it, always for farmers) keeping a tenth of what they
  reap (`HarvestShare`), in their packs as they go.
- **Carriers to a town.** Sell a load of the colony's goods in a town of a people at peace (at the town's price, `TownBuys`
  0.65 of the worth by its fortune, less their cut, `HaulCut` 15 in 100), give it to the town's people (a gift: goodwill by its
  worth, 1 a 40 silver, 15 at most), or take the colony's silver to buy goods from the town's market (`TownSells` 1.4) and
  bring them back. No caravan of the colony's goes, and no band stays: their carriers come to the gate through the couriers'
  frame (`Couriers.Collect`: they walk in, take the load or the silver from the stores and go; with "goods come and go" off it
  leaves the stores at once), are away the road's days there and back and a day in the town (`HaulTilesPerDay` 12), and
  their courier brings the sale's silver (`Couriers.PaySilver`) or the goods (`Couriers.Deliver`) to the gate. The road is
  theirs: now and then (`RoadLossChance` 0.06, more on a long road and in winter) a third of the load is lost (never all of
  it: a load of one comes whole) and the colony is told. Carriers out when the colony no longer holds the land they set
  out from end there, told so (`CC_Work_Haul_End_HomeGone`); a gift's fee is said paid only when the stores covered it,
  else paid short and remembered as a broken contract. How many carriers by the load's weight (`CarryEachKg` 60, twice
  with their people's pack animals, five at most).
- **A travelling doctor.** Whoever of the colony's own (its people, slaves, prisoners and animals) the game says should be
  tended now (`HealthAIUtility.ShouldBeTendedNowByPlayer`, the urgent first), tended by the game's own `TendUtility.DoTend`
  (`JobDriver_HiredTend`: the patient keeps still, the game's time to tend), with their own medicine while it lasts (charged at
  its worth and a third a dose, `OwnMedicineMarkup`) or the colony's, fetched from its shelf as its setting for the patient
  allows (`HealthAIUtility.FindBestMedicine`). Operations: a bill the colony set on a patient lying in bed
  (`JobDriver_HiredSurgery`): the ingredients fetched from the stores into their pack, the bill's work begun
  (`Notify_BillWorkStarted`, the patient put under where the operation asks it), the recipe's work at their speed, the
  ingredients used up (`RecipeWorker.ConsumeIngredient`) and the bill completed (`Bill_Medical.Notify_IterationCompleted`), its
  success or failure the game's own. What they fetched and didn't use goes back down.
- **A master who teaches.** A lesson needs the master's level known and each student's learning counted for the board, so it
  is Rimfolk's own lesson rather than an answer's play-out (`DilemmaEffect_Lesson`, which teaches by a rate per hour and keeps
  no count): once a day at ten, the master goes to a free spot by the colony's middle (`JobDriver_HiredTeach`) and each student
  named who can come (`PlayOuts.CanJoin`, not pressed by hunger or tiredness, not in their sleeping hours) sits with them
  (`JobDriver_HiredLesson`, taken from what they were doing, as the colony asked) for `LessonHours` 2.5, learning by the game's
  own `SkillRecord.Learn` (passion and the day's limit apply): `LessonXpPerHour` 140 when far below the master, falling to
  nothing within `LessonGapLeast` 2 levels. A student of 4 with a master of 16 learns about 350 a day, a level in about two
  weeks: no shortcut. The master asked for stands `LessonGapFull` 8 levels above the best student, 12 at least.
- **A tamer.** The wild animals named (three at most): one session at a time (`JobDriver_HiredTame`: the animal kept still, a
  plain word to it, never the game's taming talk, whose own roll would tame it for the tamer's people), then one try at the
  game's own odds (the tamer's `TameAnimalChance` by the game's own wildness curve), never sooner than the game's own wait
  between tries (`TrainableUtility.TrainedTooRecently`), `TameTries` 5 each; tamed, the animal is the colony's
  (`a.SetFaction(colony)`, the only faction change in hired work). A failed try may turn the animal on the tamer at the game's
  own chance for that beast (`manhunterOnTameFailChance`): it attacks the tamer only (a job of its own, not the manhunter
  state that would go for the colony too); that risk is theirs. The colony's animals with training wanted: a session, the
  game's own odds (`TrainAnimalChance`), one step of training, the animal keeping its master (`R8CCamps.TrainKeepingMaster`).
  They stay until the animals are done or `TamerMostDays` 6.

### Asking

The board's second group of tiles, "Work and skills", each by the game's own icon (a wall, the harvest designator, the
form-caravan command, medicine, a textbook, the tame designator) with its price from (the cheapest people at peace) and its
act, greyed with why not (no blueprints laid out, no town in reach, one already asked or at work). The request window, by
kind: which blueprints (three choices, the area picked from the map's own areas), how many builders (one to four), the work as
a bar and the materials it needs against the stores as chips by their own icons (red where short); how many harvest hands (one
to five), for 5, 10 or 15 days, the crops ripe and ripening by the crop's icon; the errand, the town (each by its people's chip
and the days there and back), the goods by their icons and how many (a slider), the carriers it takes and its worth at the town;
the doctor's days (3, 5, 7), their medicine or the colony's (each by its icon), who needs tending now (portraits ringed by
urgency) and the operations waiting; the skill (twelve cards by the icon of the thing that stands for it, the colony's best
level), the students (portraits, up to four, each with what they would learn a day as a bar, or "too close to the master"), the
master asked for; the wild animals (portraits, wildness as a pill, the fee) and the colony's own to train (portraits, the next
skill as a pill). Then how they live, what the colony offers (the price as a silver chip and what it is made of as a stacked
bar: the work or the wages, the road, their own camp, half again; for a sale what comes back against their cut), who hears it
(each people by its icon, "their ways fit the work" where they do, likelihood as dots, who they would send in their age's
words), and how the word goes out.

### On the board

Each contract a card in its people's colour (`HandsBoard.cs`): the work's own icon, a status pill (building, waiting for
materials, harvesting, waiting for ripe crops, tending, at hand, teaching, working the animals, keeping out of the fight,
unpaid; carriers: coming for the load, on the road there, in the town, on the way back), the band's portraits ringed by health
and how they live with the skill of who came; the pay (a crew's rate for each 1000 work, a day's wage, the share by the crop's
icon, a doctor's day and fee, a tamer's fees, carriers' cut or fee), paid so far and earned not yet paid; and how far the work
has gone: pieces built as a bar with the materials short as chips, the harvest's yield and their share, those tended and the
operations, the master's skill and each student's bar to their next level with what they learnt here, each animal by its
portrait and a pill (wild, tamed, given up, learning a skill, trained), a carriers' trip as steps and a bar. Their spirits as
a bar. Acts: End the contract (carriers: Call them off, only before they have the load), Send a doctor. This week: offers to
choose, pay the stores can't make, one of them asking for the colony's doctor (Needs you); each contract in steps (Under way).

### The words, every age

Who comes is named by the answering people's age: builders, masons, construction workers, construction technicians; harvest
hands, farmhands, farm workers, agricultural technicians; carriers, carters, haulers, freight handlers; a healer, a
barber-surgeon, a doctor, a medic; an elder who teaches, a master, an instructor, a tutor; a beast-tamer, a tamer, an animal
handler. Plain words for the cards, messages and the window; the camp's own lines by their people's age as the camps' are.

### Balance: the knobs for work and skills

In ServiceMath's one block ("Work and skills"): `HandDayWageByAge` 7, 10, 15, 22 (a hand's day); `BuildRateByAge` 2.2,
2.8, 3.6, 4.8 silver for each 1000 work at skill 10 (the game counts 1000 work as worth about 3.6 silver), moved by the skill
(`SkillRateStep` 0.05 a level, 0.8 to 1.3); `HarvestShare` 0.1; `DoctorDayWageByAge` 12, 18, 28, 42; `SurgeryFeeByAge` 15, 25,
40, 60; `OwnMedicineMarkup` 1.3; `MasterDayWageByAge` 10, 15, 24, 36 at level 12; `TameFeeByAge` 25, 35, 50, 70 (times a half
and the wildness); `TrainFeeByAge` 8, 12, 18, 26; `HaulCut` 0.15, `TownBuys` 0.65, `TownSells` 1.4, `CarryEachKg` 60,
`RoadLossChance` 0.06, `RoadLossPart` 0.35, `HaulTilesPerDay` 12; `BuildersMost` 4, `HarvestMost` 5, `CarriersMost` 5; who
comes: `HandSkillLeast` 6, `HandSkillMost` 14, `DoctorSkillLeast` 8, `MasterSkillLeast` 12, `CallingSkill` 2; the lesson:
`LessonXpPerHour` 140, `LessonHours` 2.5, `LessonGapLeast` 2, `LessonGapFull` 8, `StudentsMost` 4; `TameTries` 5,
`TamerMostDays` 6; finding them: `BuildFind` 0.85, `HarvestFind` 0.9, `HaulFind` 0.9, `DoctorFind` 0.7, `TeacherFind` 0.6,
`TamerFind` 0.7; `HarvestDays` 5, 10, 15, `VisitDays` 3, 5, 7; `IdleDays` 2; `HandsJoinAfterDays` 10; `MaxHandsContracts` 1.
Typical prices (medieval): three masons for a room of 12,000 work, about 34 silver and their road; four farmhands for ten days,
400 silver or a tenth of the harvest; carriers selling 300 silver of goods in a steady town, 195 there, 29 their cut, 166 back;
a barber-surgeon for five days, 90 silver and 25 an operation; a master of 16 for seven days, about 126 silver; a tamer, 35
for a middling beast and 12 for each skill an animal learns.

### Not tried in the game

Built and checked by the build, the def validator and the tests (`Tools/Tests/HiredWorkTests.cs`), not played. To watch:
the crew laying out frames (the colony's, with the blueprint's style) and carrying materials from the shelves, the frames
reserved against the colony's own builders, a piece's quality, the logs of trees they cleared left free; the marked
blueprints' button showing while the window is open and the mark holding as the frame rises; the crew going home idle when the
stores run short; harvest hands reaping and carrying to the stockpiles (and a stockpile the game's storage search refuses a
stranger, if any: the yield then lies for the colony's haulers); the share in their packs; a hired doctor tending a colonist
on their feet (the game's wait), an animal, a prisoner; an operation (the patient in bed, the ingredients fetched, the
anesthetic, the bill completed or failed as the game's own); the doctor's own medicine charged; the morning lesson pulling
students from work at ten and the bars on the board; the tamer's sessions, a failed try turning a beast on the tamer, an animal
tamed for the colony, training steps; carriers coming to the gate for the load and their courier with the silver days later;
the board's two groups of tiles and the cards at both widths. Dev mode: the bounty's actions bring any taken band now ("Bounties:
the band of a taken bounty due now") and hear every offer ("Bounties: hear every offer now").

### Mods that would help

None needed: the work uses the game's own icons and jobs, and the player's mods already give peoples whose ways fit by name
(the stoneborn clans and the medieval kingdoms build, settlers and the gentle tribes farm, the Odyssey traders' guild and the
convoys carry, the research expedition doctors and teaches, the demigryph knights and the wood elves tame). Hospitality
(active) keeps its guest beds for its own guests; hired hands use the colony's beds as guards do.

## The world and goods

The player, 3 December 2026, the third group of tiles on the Hired help board: scouts who find a place of the kind asked, a
guide for a journey, a messenger who carries further or faster than the post, an order for goods from the region's towns, and
a commissioned piece made by another people's craftsman. The same frame (`Services/`) and rules: five new kinds of `HiredWork`
at the end (Scouts 9, Guide 10, Messenger 11, Order 12, Commission 13; no new endings), asked for from a tile through one
request window (`Dialog_HireWorld`, `WorldWindow.cs`), answered by the frame's offers (`WorldHire.cs`: who answers, the offer,
the terms, coming, the hour, pay, the end), played out by `Scouts.cs`, `Guides.cs`, `Messengers.cs`, `Orders.cs` and
`Commissions.cs`, shown by `WorldBoard.cs` (the cards, the sketch, the steps, the quality bar), with the pure rules in
`HiredWorldMath.cs` and the knobs in their own block of ServiceMath's one place.

What they share with the other hired help: a people at peace answers, their ally likeliest, then a people whose ways fit
(`HiredWorldMath.Fits`: Rimfolk's callings, hunters, herders, salvagers and grovekeepers for scouts, traders, pilgrims, herders
and hunters for a guide, traders, brokers, pilgrims and citizens for a messenger, traders, brokers and salvagers for an order,
artisans, salvagers and drillers for a piece; and the player's mods' peoples by faction defName from the active rows of
`docs/player-mods/factions.tsv`: the wood elves, the nomads, the junkers and the research expedition scout; the nomads' caravans
guide; the merchants' guild, the kingdom, the demigryph knights and the central republic carry word; the traders' guild, the
merchants' guild and the nomads' markets sell; the stoneborn, the high elves and the kingdom make), then a neighbour by
goodwill; each kind finds the right people less often than a bounty (`MessengerFind` 0.95 to `CommissionFind` 0.65). An offer
asks by their age, an ally a little less, a mere neighbour more, now and then dear; goods are paid for in silver, the other
kinds may take goods instead. One of each kind asked and one at work at a time at a home (`MaxWorldContracts` 1). They are never
the colony's to command (no faction change, no draft, no joining: none of them stays with the colony long enough to ask). Those
who come to the gate (scouts, a messenger) walk in from the edge, stop a few hours and go (`WorldHire.AtTheGate`, through
`Arrivals.Visit`), raising Quiet Wonders' dust as other hired bands do; a guide goes the escorts' way. Their people defeated or
at war with the colony, a running errand ends with nothing more owed. Everything runs in the services' own pass
(`Hired.Rare` calls `WorldHire.Hour`); no new clock and no new `Sched` offset.

### How each works, and why this way

- **Scouts.** One to three (`ScoutsMost`) come to the gate and go out for 4, 7 or 12 days (`ScoutDays`), looking within half the
  ground they cover (`ScoutTilesPerDay` 3, there and back: about ten tiles in seven days). Back, by the chance for what they
  sought (`ScoutFindBySeek` 0.55 ruins, 0.65 an enemy camp, 0.75 a herd, 0.8 a market, 0.85 a quest's site; `ScoutMoreEach`
  0.08 a scout beyond the first, `ScoutLongerEach` 0.015 a day beyond four, `ScoutCallingMore` 0.1, at most `ScoutFindMost`
  0.95), they walk in to the gate and tell what they found. A place already on the world map is marked by naming it in their
  letter and showing it there (the letter's look target, and the board's "Show" on the closed contract jumps the world map to
  it): an enemy's town or camp within the range, the town of a people at peace with the most of the kind of goods asked in its
  trade stock (its worth named), or a site of one of the game's quests (only shown, never a new quest). Ruins, a herd's grounds
  and an enemy camp the map lacks are put there by the game's own site-making (`SiteMaker.MakeSite` on a free tile from
  `TileFinder.TryFindNewSiteTile` within the range, the game's `TimeoutComp` for `ScoutSiteDays` 30): ruins
  (`Rimfolk_ScoutedRuins`, a scatter of the game's old walls and the game's own stockpile of things worth `ScoutRuinsLootLeast`
  150 to `ScoutRuinsLootMost` 500 near the middle), a herd's grounds (`Rimfolk_ScoutedHerd`, a herd of a grazing animal of that
  tile's biome, from the player's mods' animals with the game's, three to twelve, out in the open), or the game's own bandit
  camp (`SitePartDefOf.BanditCamp`) of a people at war with the colony at the storyteller's threat points. The site parts have
  no people of their own (`SitePartWorker_Scouted`, `GenStep_Scouted`), so visiting them is the colony's choice and harm comes
  only from what is there (a herd that may turn when hunted, as the game's own, or the camp's defenders). Paid each scout's day
  out and a fee for a find; nothing found, the days only.
- **A guide.** Goes through the escorts' code (`Escorts.Arrive`, `Look`, `CaravanMade`, `End`): waits at the gate up to
  `EscortWaitDays` 4 for the colony's next caravan, is held in the world beside it, appears beside its people on a map and comes
  back with it. Four hooks, each only with the deep hooks on: the caravan's ticks a tile
  (`CaravanTicksPerMoveUtility.GetTicksPerMove`, times `GuideSpeed` 0.85: they know the short ways), its forage
  (`ForagedFoodPerDayCalculator.GetForagedFoodCountPerInterval`, times `GuideForage` 1.3: they know where food is), and the
  road's ambush and demand (`IncidentWorker_Ambush.TryExecuteWorker`, `IncidentWorker_CaravanDemand.TryExecuteWorker`): led
  around `GuideAvoid` 0.5 of the time (the colony told, nothing happens), else it comes as the game's own with
  `GuideWarnedPoints` 0.8 of the attackers (seen coming). A guide helps but never makes a journey safe. Paid a day's wage for
  each day away when back, a day's when no caravan set out. The tile is greyed when the deep hooks are off.
- **A messenger.** Comes to the gate (to the mailbag when there are letters) and carries one errand (`MessageErrand`), at
  `MessengerHaste` 0.8 of the days the same means take: the colony's letters waiting in the mailbag, up to
  `MessengerLettersMost` 4, taken as any carrier takes them (`Outbox.Carried`, so the post's own letters, answers and replies
  follow), to towns out of the post's reach too and with no relay; the word of one of the colony's open requests, carried
  `MessengerWordDays` 3 to the peoples within `MessengerWordTiles` 60 tiles its own word did not reach (the frame's offers
  again, `Messengers.Further`; the request stays open while they carry it); or a warning to a people at peace of an enemy of
  theirs with a town or camp within `WarnNearTiles` 40 of the colony (`WarnGoodwill` 6, `WarnAllyGoodwill` 9, their memory of
  it, not to the same people again within `WarnGapDays` 30). The road: held up `MessengerDelayDays` 2 at
  `MessengerDelayChance` 0.1, lost with what they carry at `MessengerLossChance` 0.03 (the letters cancelled, nothing owed),
  both more on a long road (twice at ten days) and in winter (half again). Paid for the trip when done.
- **An order for goods.** The window lists what the region's towns have in their own trade stock (`Settlement.trader`, so the
  player's mods' goods with the game's), each by its icon and how much the region holds. Each people with a town in reach that
  holds it answers from its nearest such town, as much as it holds: the town's own selling price by its fortune
  (`HandsMath.TownPrice`, `TownSells` 1.4), times `OrderRare` 1.4 when rare in the region (all its towns hold less than
  `OrderRareStock` 2 times what is asked, or only one town has it), times `OrderAhead` 0.95 when half is paid up front, and
  their carriers' fee for the road (`HandsMath.HaulFee`, pack animals carrying more), at most `OrderMost` 4000 silver. A day to
  gather it (`OrderGatherDays`) and the road at `HaulTilesPerDay` 12; their courier brings the goods to the gate and takes the
  silver in the same visit (`Couriers.Exchange`). The road's risk is the carriers' (`HandsMath.LossChance`, `RoadLossPart`), and
  what did not come is not paid for (`HiredWorldMath.OrderOwed`). The town gone or at war with the colony when the word
  reaches them, the order ends there, nothing paid.
- **A commissioned piece.** Folded into the colony's own commissions: the markup is `CommissionMarkup` =
  `CallerMath.CommissionFactor` 1.4, what the colony's neighbours pay when they commission a piece from it, so the two never
  drift apart; the dialog for a neighbour's commission (`Visitors/Caller*.cs`) stays as it was. The pieces are every ThingDef
  with a quality that is a weapon or apparel made by a recipe, a piece of art that can be carried, or furniture that can be
  carried (`Commissions.KindOf`; tradeable, worth at most `PieceWorthMost` 6000 at normal), from everything loaded, so the
  player's mods' swords, armour, sculptures and chairs with the game's; within the maker's age (`Peoples.TechOf`: the piece
  and the material no later than their people's tech). The material is one the game allows for it (`GenStuff.AllowedStuffsFor`),
  the quality hoped for from awful to masterwork. The craftsman's skill is rolled `CraftSkillLeast` 6 to `CraftSkillMost` 16
  (two better from a people whose ways fit); the price is the piece's worth in that material at that quality (`QualityValue`,
  the game's own factors on worth) times the markup and the skill's factor. The days: the work over `CraftWorkPerDay` 20,000,
  a day more for each step hoped above normal (`QualityCareDays`), within `CommissionDaysLeast` 2 and `CommissionDaysMost`
  15, then the road. Half when their word comes back; the piece's quality is the game's own roll for the craftsman's skill
  (`QualityUtility.GenerateQualityCreatedByPawn`, art made by an outsider's hand), never set by the price; their courier
  brings it (minified when it is furniture or art) and takes the second half, less by the worth when it came out worse than
  hoped (`HiredWorldMath.SecondHalf`), never more for a better one. The window shows the odds of each quality for the skill
  asked as a bar (`HiredWorldMath.QualityOdds`, a model of the game's roll: a value about the skill's middle, a masterwork
  rolled again half the time; legendary only by inspiration, so never here), and each offer the chance of the quality hoped
  for or better.

### Asking

The board's third group of tiles, "The world and goods", each with its icon (a search glass, the roads, the game's letter,
the trader, making) and its price from (a scout's day, a guide's day, a short trip, the road for an order, the cheapest weapon at
normal), greyed with why not (the deep hooks off for a guide, no town in reach for an order, one already asked or at work).
The request window, by kind: what scouts look for as five cards with the chance as a pill (a market's goods as category chips
by the game's icons), how many and for how long, and a small world-map sketch of the colony with the ring they search; the
guide's three effects as facts with the game's icons; the messenger's errand as three cards, the letters waiting as a
checklist, the open requests to choose from, the peoples at peace to warn by their chips and their enemies near by theirs, the
trip's days and the chance of a delay as a pill; the region's goods as chips by their own icons with the stock, a slider, the
towns that hold it, "rare in the region" as a pill, half ahead as a toggle; the piece's kind as four cards, a filter, a grid of
the pieces by their icons, the chosen piece large, the materials as chips, the quality hoped for as pills in the game's quality
colours and the odds bar. Then the offer (the price as a silver chip and its parts as a stacked bar), who hears it (each people
by its icon, "their ways fit" where they do, likelihood as dots, who they would send in their age's words) and how the word
goes out. An offer card shows the craftsman's skill and the chance of the quality hoped for or better.

### On the board

Each contract a card in its people's colour (`WorldBoard.Card`): the kind's icon, a status pill, the trip's steps after "taken" (scouts:
at the gate, out searching, back; a guide: waiting for a caravan, on the journey; a messenger: at the gate, on the road,
delivered; an order: gathering the goods, on the road, at the gate; a piece: making it, on the road, at the gate), how far
along as a bar counting up, a small world-map sketch with home as a gold dot and the other place (the scouts' ring, the
caravan, where the messenger goes, the order's town, the craftsman's people's town), the goods by their icon
and count, the piece by its icon with its quality pill (hoped, and what came), the people's chip, who came, the pay and what is
paid so far. A closed scouts' contract that found a place has "Show" to jump the world map to it. This week: each running one
in its steps (Under way).

### The words, every age

Who comes is named by the answering people's age: trackers, outriders, scouts, survey scouts with a drone; a pathfinder, a
guide, a road guide, a navigator; a runner, a herald, a courier, a courier with a drone; their porters, guild carters, a
factory's freight crew, a cargo drone; a carver, a guild smith, a workshop, a fabricator. Their spoken lines are one sentence
each; plain words for the cards, messages, letters and the window.

### Balance: the knobs for the world and goods

In ServiceMath's one block ("The world and goods"): `ScoutDayWageByAge` 6, 9, 14, 20; `ScoutFindFeeByAge` 25, 40, 60, 90;
`ScoutsMost` 3; `ScoutDays` 4, 7, 12; `ScoutTilesPerDay` 3; `ScoutFindBySeek` 0.55, 0.65, 0.75, 0.8, 0.85; `ScoutMoreEach` 0.08,
`ScoutLongerEach` 0.015, `ScoutCallingMore` 0.1, `ScoutFindMost` 0.95; `ScoutSiteDays` 30; `ScoutRuinsLootLeast` 150,
`ScoutRuinsLootMost` 500; `GuideDayWageByAge` 8, 12, 17, 24; `GuideSpeed` 0.85, `GuideAvoid` 0.5, `GuideWarnedPoints` 0.8,
`GuideForage` 1.3; `MessengerFeeByAge` 12, 20, 32, 48; `MessengerDayWageByAge` 5, 8, 12, 18; `MessengerPerLetter` 5;
`MessengerHaste` 0.8; `MessengerDelayChance` 0.1, `MessengerDelayDays` 2, `MessengerLossChance` 0.03; `MessengerLettersMost`
4; `MessengerWordTiles` 60, `MessengerWordDays` 3; `WarnGoodwill` 6, `WarnAllyGoodwill` 9, `WarnGapDays` 30, `WarnNearTiles`
40; `OrderRare` 1.4, `OrderRareStock` 2, `OrderAhead` 0.95, `OrderGatherDays` 1, `OrderMost` 4000; `CommissionMarkup` (=
`CallerMath.CommissionFactor` 1.4), `QualityValue` 0.5, 0.75, 1, 1.25, 1.5, 2.5, 5; `CraftSkillLeast` 6, `CraftSkillMost` 16;
`CraftWorkPerDay` 20,000, `CommissionDaysLeast` 2, `CommissionDaysMost` 15, `QualityCareDays` 1; `PieceWorthMost` 6000;
finding them: `ScoutFind` 0.85, `GuideFind` 0.8, `MessengerFind` 0.95, `OrderFind` 0.85, `CommissionFind` 0.65;
`MaxWorldContracts` 1. Typical prices (medieval): two scouts out seven days, 126 silver and 40 for a find; a guide on a
ten-day journey, 120; a messenger with two letters to a town four days off, 60; 200 steel from a steady town ten tiles off,
532 and 50 for the road (745 when rare in the region); a steel longsword hoped good from a craftsman of 10, 450, half up front.

### Not tried in the game

Built and checked by the build, the def validator and the tests (`Tools/Tests/HiredWorldTests.cs`), not played. To watch:
the scouts' sites on the world map (a free tile in range, the timeout, the ruins' map with the old walls and the stockpile,
the herd grazing on its grounds, the bandit camp's points), a quest's site only shown; the "Show" act jumping the world map;
a guide joining a caravan formed with the dialog and one walked off the edge, the caravan's speed and forage in its inspect
pane, an ambush led around and one that comes weaker; letters taken from the mailbag and arriving through the post's own
answers, a request's offers coming from further peoples, a warning's goodwill; the region's goods list (each town's trade
stock is made by the game when first looked at), an order brought and paid by the courier in one visit, a part lost; the
piece grid with a large mod list (it is built once), a commission's quality as rolled, furniture and art arriving minified,
the second half less for a worse piece; the cards at both widths. Dev mode: "Bounties: the band of a taken bounty due now"
brings any taken contract now and "Bounties: hear every offer now" brings the offers.

### Mods that would help

None needed: the pieces and goods are drawn from everything loaded, and the player's list already brings plenty (Vanilla
Weapons Expanded and its modules, Vanilla Armour Expanded, Vanilla Apparel Expanded, Vanilla Factions Expanded - Medieval 2,
Vanilla Furniture Expanded - Art, Melee Weapons For All Post-Medieval Tech Levels), with peoples whose ways fit by name. The
gods are untouched here. Quiet Wonders (active) gives the dust of those walking in.

## The colony's people for hire (6 December 2026)

The other way round (the player, 6 December 2026: "On the other side of the hire contracts, in the sense of me hiring
contracts, could be that also I get requests or can put up my own columnists as contractors, right, to make some money";
"Yes, all of it"). Built on the services' frame: the same requests, offers, contracts, word by comms or signal fire and
board. Code: `Source/ColonyCouncil/Services/Lend.cs` (asks, postings, taking, the trip, coming home, the end),
`LendMath.cs` (every rule and knob, tested), `LendBook.cs` (the terms and the names, saved), `LendHere.cs` (mending at a
camp), `LendLetter.cs` (the ask's letter), `LendWindow.cs` (the picker, the offer window, the answers), `LendBoard.cs`
(the board's section and This week), `LendNames.cs` (the colony's name for its work). Preview: `docs/contractors-preview.png`
(`python3 Tools/contractors_preview.py`).

### The kinds of work

A doctor (Medicine), a builder (Construction), a smith (Crafting), a teacher (Intellectual), hunters (Shooting), caravan
guards and fighters for a war (Shooting or Melee), harvest hands (Plants), all done away at the asker's town; and mending a
visiting camp's worn clothes and gear (Crafting), done on the colony's own map. Each has its danger: real for guards and
fighters, some for doctors, builders, smiths and hunters, little for the rest. Who goes is named by the asker's age (a
healer, a physician, a doctor; a mason; warriors, soldiers, fighters).

### Asks that come to the colony

About once in 14 days (as often as one of the game's small quests), not before day 10, at least 6 days apart, one at a
time and not while the letters are kept back; the event and good-event sliders divide the days, at nothing there are
none; a good name for the colony's work brings them sooner, a poor one later. A people at peace and not ill-disposed with a
town within 6 days' road asks, nearest and friendliest likeliest, for the work it needs now: a doctor where sickness goes
round its town, builders or hunters for a poor town (hunters in winter), a smith for the older ages, a teacher where the
colony is ahead of them, guards while they have enemies, harvest hands in autumn, fighters only from an ally or a good friend
at war with the colony's own enemy; and only for work the colony has a hand of 4 or more for. Three times in ten a camp on
the land with worn gear asks for a mender first.

The letter (the neighbors' letters' flavour, the old voice for a medieval people) names the work and why they need it,
how many, the days, the road, the pay (with their goods instead when their town has any to spare), the skill and the danger,
the enemy for a war, and what they have heard of the colony's work. "Choose who goes" opens the picker; "Decline" sends
the answer; unanswered, the ask lapses after two days.

### Offering the colony's people

The board's tile "Offer your people" (with a day's wage from by the silver's icon) opens a window: the work as cards (the
colony's best at each, greyed where nobody has 4), one to three colonists with their portraits and skill chips, 3, 5 or 7
days, and what to ask: less than fair (more answer), fair, or dear (fewer answer, more pay), each its price in silver for
all of them. Below it, who would hear of it (each people by its icon and colour, its road, how likely it answers as three
dots, what it says of the work) and how the word goes out. Posted, the word goes out by the comms console or a signal fire
as for a bounty; a hired messenger carries it further; the answers come over the hours, nearest first, each with its town
and its price, and the colony takes one or none ("Answers"). One offer out at a time; three able grown hands always stay
at home.

### Going, the work and coming home

Taken, each one sent sets out on foot through the season away (`Peoples/Events2/SeasonAway.cs`): the road there (0.5 days
and 0.4 a tile), the days at the work, the road home. A message tells when each reaches the town. Lodged at a town where
sickness goes round, they may bring it home (the illness budget's own roll). Home, each one's work is judged by their skill
against the skill hoped for (5 for a tribe to 10 for a spacer town): two levels over is good work more often than not,
four under is poor about one time in two. Their pay is set down at their feet, in silver or the goods by their icon, a
tenth more for good work and a quarter less for poor; they learn 1200 a day in the skill; their record counts the days
away; they remember the work (glad, content or put out, for four days); and, now and then, by the danger and the stint, at
the harm budget's odds, they come home hurt (a builder's crushed hand, a smith's burn, a hunt that turned, a cut at the
harvest, a wound on the caravan's road or in the war) or with a head cold caught from the sick or the children. The
chronicle keeps each one's line.

When the last is home a letter tells how it went (each one's line, a keepsake now and then: a carving of their people's,
given to the one who did best, one time in four after good work; and news of the town from the region's fortunes). Good
work moves their goodwill (+6, fair +3), the town's fortune and the colony's name with them for that kind of work.

"Call them home" ends it early: those at the town set out at once, those still on the road turn round when they get there,
one still walking out stays. They are paid for the days served, three quarters of the share; the people remember the broken
word (goodwill -6, the name lowered more than for poor work).

### Mending at a camp

The mender walks down to the camp and mends its people's worn pieces (below seven tenths of their hit points), one after
another, the wearer standing still for it, up to eight, for the day: each piece's hit points most of the way back by the
mender's skill, its fee (four tenths of the piece's worth times what was mended) taken from the wearer's coin and set down
beside the mender, with Quiet Wonders' glint where it is on. It counts toward the colony's name for menders with that people.
The camp doctor's paid tending (`Camps/CampDoctor.cs`) counts a little toward the colony's name for doctors.

### The colony's name for its work

Kept by people and kind of work (`ServiceBook.names`), raised by good work, lowered by poor work and more by a broken word,
fading a point a month; a people knows its own and three tenths of what the others say. It brings asks for that work sooner
and makes that people likelier to answer the colony's offers. Never a number: in words on the people's page in the region
window ("They speak well of the colony's doctors."), on the board's tile, in the ask's letter and in the last letter.

### The colony feels the gap

While someone is away their work falls to the others as it would; a partner misses them (-3) and a good friend (-1); they
come home with something to tell, as above.

### Balance: the knobs (all in `LendMath.cs`)

| Knob | Value |
|---|---|
| A hand's day at skill 10, little danger, by the asker's age | 6, 9, 14, 20 silver (a twentieth more or less a level, ×1.15 some danger, ×1.6 real) |
| Asking | less ×0.8 (answers ×1.3), fair, dear ×1.35 (answers ×0.55) |
| Asks | about every 14 days, not before day 10, 6 days apart at least, towns within 6 days' road |
| Most sent / kept home | 3 / 3 able grown hands |
| Least skill to go | 4 |
| Skill hoped for | 5, 6, 8, 10 by age |
| Learning | 1200 a day |
| Hurt or ill over a stint of 5 days | 4 in 100 little danger, 10 some, 30 real (before the harm budget) |
| Called home early | three quarters of the days served |
| Goodwill after | +6 good, +3 fair, 0 poor, -6 broken |
| Mending | below 70% hit points, up to 8 pieces, a day |

### Not tried in the game

Built and checked by the tests and the build, not yet played: the ask's letter and its picker; the posting's word, the
answers and taking one; the walk out and home through the season away and the hurt on return; "Call them home" at each
step; mending at a camp (the mender's job, the wearer standing still, the fee at the mender's feet); the board's cards and
This week's rows; the people's page lines; a save made with someone away and loaded again.

### Mods that would help

None needed: the keepsake's carving is drawn from everything loaded (the player's art mods among them), the goods from the
town's own stock, and Quiet Wonders (active) gives the mending its glint.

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
