# Review of the saints, the old powers and the beasts (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", with the standing request of 28 November 2026 for reviews: "regularly reviewing what you have
already added to the games ... testing whether everything works properly as intended, whether it actually has also
impacts on the game and it's not just flavor, whether ... existing content ... can be just further enhanced". The saints,
the old powers and the beasts had never been reviewed as a whole. The gods (`docs/review-gods.md`), diplomacy and the
region (`docs/review-diplomacy-region.md`) and the events and the council (`docs/review-events-council.md`) were the method.

Read, line by line: the saints (`Source/ColonyCouncil/Gods/Saints/`: how a colonist's death is read and may wait for the
council, the council's card and its answers, naming, the relic, the faiths' saints and damned, the saint's day, prayers at
the saints' places, statues raised and likenesses, the book's lines, the ideoligion screen's word), the old powers
(`OldPowers/`: the hour and the steps, the fourteen happenings, their finds, visitors, nights, the enchanter's letter, the
sky, the knock under the ground and what comes up), and the beasts (`Beasts/`: pack alphas, beast nemeses and the oaths
sworn against them, the region's legend and its ground, great herds, stampedes and the watching), with their defs
(`Defs/GodDefs/Rimfolk_Saints.xml`, `Defs/IncidentDefs/Rimfolk_OldPowers*.xml`, `Defs/WorldSituationDefs/Rimfolk_WS_Legend.xml`,
`Defs/Misc/Rimfolk_Beasts_Misc.xml`, the herd crossing's question) and their words in `Languages/English/Keyed`. A RimWorld
of Magic's part of the old powers was looked at in `docs/review-magic.md`; the wild's numbers in
`docs/review-living-land.md`. There are no sacred animals in `Beasts/` (they are the gods', `Gods/OnMap/SacredAnimal.cs`).

The player's newest save (Eastern Menistan, about 25 days in) was read for real data: its saints' book holds no saint of
the colony's own yet and no death waiting, one statue raised (a small sculpture raised by McCoy to Al-Hakam of the True Way)
and six of the colony's faiths' saints seen, among them Christ, a martyr of the Bright Way; the old powers came twice (a
sealed scroll, a spell, found in the old ruins; and a god going by, Morel); the beasts' book has one pack's alpha,
Bonebreaker, a terror bird of a pack of three, still wild on the home map (and the parent of an egg there); no legend yet
(none before the world's 40th day). Nothing there was out of shape.

The fixes are kept by `Tools/Tests/ReviewSaintsPowersBeastsTests.cs`.

## How it was measured

`Tools/saints_powers_beasts_audit.py` reads the code and the defs of the three areas (no game, no build) and reports:

- **keys**: every key the code names (a literal `CC_...`, the old powers' `T`, `K` and `Aged` and their cards' titles) that
  the English language files lack, and every member of the key families built from a prefix and an enum or a list (a
  caster's line, a seer's word, a find, a saint's word set, a deed, a relic's form, a stampede's cause) whose key is missing;
- **harm**: every place that can hurt someone or bring something that will (a wound, a raw blow, a beast set manhunting,
  the dead sent at the colony, a threat incident fired), with whether its chance goes through the shared harm budget or
  the hurts' own scale, whether its kind is noted when it comes (so it rests a while in the budget), and whether it is told;
- **gods**: the old powers that are a god's own doing take the god's will (`GodWill.Chance`) in the hour that rolls them,
  and nothing else of the old powers plans a god's sign or presence;
- **effects**: each old power and what its code does that the game keeps; one with words only would be thin;
- **the saint's card**: each answer of the council's question about a fallen colonist and the effects it carries.

    python3 Tools/saints_powers_beasts_audit.py               # the counts and every list
    python3 Tools/saints_powers_beasts_audit.py --counts
    python3 Tools/saints_powers_beasts_audit.py --print harm  # or keys, gods, effects, card
    python3 Tools/saints_powers_beasts_audit.py --write       # the generated part of this file, between its markers
    python3 Tools/saints_powers_beasts_audit.py --root DIR    # another copy's (an older commit's Source, Defs, Languages)

It exits 1 when a key, a hurt or the gods' part is wrong. Run on the code before the fixes it finds four of the five
places that hurt wrong (the stampede's raw blow, the nemesis's return for blood outside the hurts' scale, the dead coming
up and the dead on the road unnoted in the budget) and a god going by without its god's will; after them, nothing.

## Counts, before and after

| Part | Before | After |
|---|---|---|
| Keys missing; key families (members missing) | 0; 13 (0) | 0; 13 (0) |
| Places that can hurt or bring harm: right, wrong | 5: 1, 4 | 5: 5, 0 |
| The old powers that are a god's own doing taking its will | 0 of 1 | 1 of 1 |
| Old powers: with a game effect, thin | 14: 14, 0 | 14: 14, 0 |
| The saint's card: answers with an effect, letting it be | 3: 2, 1 | 3: 2, 1 |

What the counts say, read by hand:

- **Every old power does something the game keeps**: a memory for those who saw it (all but the scroll, the enchanter, the
  thing under the ground and the god going by), and most something more: a thing found or left (the scroll, the old worn thing at the edge, the
  buried cache or relic or magicyte, the pilgrims' token), a piece made a grade better for silver, mana and psyfocus, a sky
  of its own that draws stargazers, a god's own signs and presence, a true word read off the game (the seer's season, the
  beast's word), the beasts kept off the humming stone, people stopping to look and walking out to it. The pale wolves and
  the eyes in the dark are sights and a memory, by design.
- **The saint's card**: naming carries the most (the colony's mood, a relic, the grave a place to pray, the day kept each
  year, a word in the book, trust); honouring without naming says words at the grave; letting the dead rest costs a little
  trust. Read again for the words: each answer does what it says.
- **The words**: no god's mind (favour, wants, pleased) anywhere in the three areas' words; a god is named only in a
  `[known]` line, a `TitleNamed` card or by the colony's own name for it where the colony knows it (`Saints.OfGod`,
  `Gods.CardName`).

## Fixed

Most serious first.

1. **A stampede's blow could land on the head or the neck** (`Beasts/GreatHerds.cs`, `Knock`). A big runner knocking
   someone down gave them the game's raw blunt blow of 6 to 16 on any part, so it could crack a skull or hurt a neck,
   past the hurts' shared rule (`Harm.Injure`: an arm, a leg or the torso, never a vital part, the head or the neck, never
   more than the part has left, the tough taking half). Now the blow is the hurts' own bruise, in the same range
   (`BeastsMath.TrampleRange`), named for the runner, its kind noted for the cap and the budget inside `Harm.Injure`, and
   the one knocked down goes down for a moment (the game's stun, shown over them, `BeastsMath.KnockedDownTicks`), as the
   words "knocked down" say. Who is on the map is read once a look, not once for each runner.
2. **A legend moved out of the region under a caravan on its way to it** (`Beasts/RegionLegend.cs`, `Hold`). Its ground
   didn't move while a caravan of the colony was on the road to it, but its end came on its day all the same: its ground
   was taken off the world map under a caravan still travelling (days of road for nothing), or it "left the region"
   while standing before the caravan on its ground. Now, its time nearly up while the colony is out to meet it (a
   caravan on its way or there, or the beast out on its ground before them), its end waits a day at a time, ten days at
   most (`BeastsMath.LegendHeld`, `LegendHoldDays`); if it moves on all the same with the caravan there, it walks off that
   map (`WalksOff`), so what the words say is what the caravan sees.
3. **Someone brought back to life could still be made a saint** (`Gods/Saints/Saints.cs`, `LivesAgain`; `SaintsCouncil.cs`;
   `SaintsPlaces.cs`, `Feasts`). A colonist whose death waited for the council and who was brought back (a serum, a spell
   of A RimWorld of Magic, the void's own) was still asked about as "the fallen" and could be named a saint while alive;
   a saint brought back had the day of their death kept each year with the lines of their death. Now one alive again
   anywhere (`PawnsFinder.AllMapsWorldAndTemporary_Alive`, found by the number their id ends with, `SaintsMath.IdNumber`)
   is let go from the waiting list (the card's cast and the day's pass), the council never names someone living, and no
   day of their death is kept while a saint walks among the living.
4. **A large colony's people took their faith's damned to heart again every few days** (`Gods/Saints/Saints.cs`,
   `DamnedFeared`; `SaintsBook.cs`, `Trim`). Each person takes each of their faith's damned to heart once (a dread of the
   god it is tied to). Past two hundred (a person, a damned), the oldest were let go each day and taken to heart again the
   next, the dread growing each time. Now the dead's and the long gone's are let go first, and past the cap nobody new is
   added (`SaintsMath.MayFear`); the oldest are never let go to be feared again (`FearedKey`, `FearedPawn`).
5. **The dead that came up out of the ground, or walked the road as the game's shamblers, didn't rest their kind in the
   harm budget** (`OldPowers/OldPowersFinds.cs`, `Wake`; `OldPowersNight.cs`, `DeadRoad`). Both rolled the uncanny kind's
   chance (`HarmKinds.Uncanny`), but only a wound of it noted the kind as come, so after the dead came the uncanny's
   share of the budget didn't rest as it does after a burn. Now both note it (`HarmBook.Came`).
6. **A god going by didn't take its god's will** (`OldPowers/OldPowers.cs`, `Hourly`; `OldPowersMath.GodsOwn`). Every one of
   the gods' own doings takes its chance through `GodWill.Chance` since 0.351.0; the old powers' god going by in the night
   (its own signs one after another, its own presence after dawn) didn't. Now its chance takes the will of the god that
   would go by (`OldPowersFinds.Passing`, the same one its beginning picks). It is the only one of the old powers that is a
   god's doing; the rest are no god's.
7. **A beast nemesis came back for blood whatever the hurts' setting** (`Beasts/BeastNemeses.cs`, `Return`;
   `BeastsMath.ForBlood`). One time in three a beast nemesis back on the land comes for blood (the game's manhunting, with a
   letter), even with "Hurts from everyday life" at 0%. Now its chance is the share times the hurts' scale (their setting
   and the storyteller's lean, `Harm.Scale`): as before at the defaults, more or less as the setting and the storyteller
   ask, never with the hurts off. It stays the game's own manhunting, counted beside the budget in the balance model
   (`Tools/Balance/BeastSim.cs`).
8. **References to beasts the world had let go were saved** (`Beasts/PackAlphas.cs`, `PackAlpha.ExposeData`;
   `BeastNemeses.cs`, `BeastFlight`, `BeastOath`). An ended pack's alpha whose body was butchered or rotted away (the game
   discards it), a fled beast let go before the day's pass removed its flight, or an oath's sworn one let go, were written
   into the save by reference; on loading the game couldn't find them (a warning in the log each time). Now a discarded
   one is saved as none (the story keeps its name and kind for the words), as an oath's beast already was.
9. **A saint's relic was missing when the one who asked was away** (`Gods/Saints/Saints.cs`, `Relic`, `SetsAside`). The
   card promises "a relic is set aside". It was laid by the grave, else by the one who asked; with the fallen not in a
   grave and the asker off on a caravan when the council answered (up to three days later), there was no relic. Now it is
   set aside by the priest, else by someone of the colony at home, and the message names who; the words say "by the grave"
   only when it was.
10. **The casters' card said a mage's mana was full when it couldn't be filled** (`OldPowers/OldPowersNight.cs`, `Charged`,
    `FillMana`). A mage known by A RimWorld of Magic's mana need but whose need couldn't be filled was still told, and
    said aloud, "their mana is full". Now the mana is found as the mage is known (the need's class or its def, as
    `MagicModel.HasMana` reads it), and one whose mana wasn't filled is told and says only that they felt it.

## Improvements

- **The sick pray at a healer saint's place** (`Gods/Saints/SaintsPlaces.cs`, `Prayers`, `SickComes`, `PrayArrive`). The
  council is asked to name a healer a saint "and to let the sick pray at the grave". Now at a healer's place the sick and
  the hurt who are up and about come to pray too, devoted or not (never a scoffer; an old scar doesn't count), and pray for
  their own mending (four `[healing]` lines in `Rimfolk_Pool_Saint_Prayer`, two of them in the old voice). The prayer is
  what any prayer at a saint's place is: a small good mood, their belief in the saint's god a little stronger; it heals
  nobody.
- **Quiet Wonders where something shows on the map** (nothing new without it, the game's own unchanged): memory lights
  rising off a saint's relic as it is laid (`Saints.Relic`) and off a saint's grave as their day comes, the day they died,
  as Quiet Wonders lights them on a death's day (`SaintsPlaces.Keep`; `QWSweep.Remembered`); a little grit shaken off the
  humming stone in its own colour (`OldPowersNight.StoneStep`, `QWSweep.Trickle`); a low mist left lying along the dead's
  road as they pass (`DeadRoadStep`, `QWLand.Mist`). The rest of the old powers' motes stay as the sweep of 0.350.0 left
  them (A RimWorld of Magic's own first, then Rimfolk's small light: Quiet Wonders has nothing of that kind).
- **Lighter passes**: the sealed scroll's call, looked at every hour of its window once its gap is over, went through every
  thing the game has each time to find A RimWorld of Magic's spell scrolls; they are read once now (`OldPowersFinds.Spells`).
  A statue's button built the whole menu of saints every frame a statue was selected to know whether it was empty; it asks
  without building it now (`SaintsPlaces.AnyChoice`). The stampede's look reads who is on the map once, not once a runner.

## Read and left

- **A legend's attack**: the legend lives on its own ground's map, never on the home map; it hurts only those the player
  sends to its ground (a predator legend may go for a caravan's people or animals there, the game's own hunting). Outside
  the budget by design: it is the player's choice, as the balance model says (`Tools/Balance/BeastSim.cs`).
- **A pack's alpha adds no hurt of its own**: the pack's danger is the game's, the alpha a little harder to hurt and
  harder-hitting, and its fall scatters the pack.
- **A beast nemesis's return for blood** stays the game's manhunting with a threat letter, now within the hurts' scale
  (fix 7); a new harm kind for it would have widened the shared budget's list for one rare event.
- **Everything faced one way** stops visitors and prisoners too, as well as the colony's animals (a few seconds' stand,
  never one drafted, in a break or on an order): the words say "everyone awake ... and the animals too".
- **The beast that spoke** may be a predator led up beside someone; afterwards it is an ordinary beast again, as the words
  say, and may behave as one.
- **The seer's blades** come only when the storyteller has a fight queued for the home; most raids are decided on the day,
  so the seer says nothing of them rather than something untrue.
- **A saint's day** is kept at the home they were named at; a colony that moves keeps their record and prayers at their
  statues and relic, not their day.
- **A statue waiting to be raised on a map that is no longer a home** stays waiting until the statue is gone (the places are
  capped at sixty).
- **The faith's saints tied to a god** (the ideoligion screen's line, the book's lines) are said as the colony holds them,
  under the chapter the colony keeps that god under only: a belief, never a truth shown.
- **Saint graves are looked up by the pawn's id** each hour for the prayers (`PlaySpots.GraveOf`, the play-outs' own); the
  performance audit doesn't rank it.

## Files

Changed: `Source/ColonyCouncil/Gods/Saints/Saints.cs`, `SaintsPlaces.cs`, `SaintsCouncil.cs`, `SaintsBook.cs`,
`SaintsMath.cs`; `Source/ColonyCouncil/OldPowers/OldPowers.cs`, `OldPowersFinds.cs`, `OldPowersNight.cs`, `OldPowersMath.cs`;
`Source/ColonyCouncil/Beasts/GreatHerds.cs`, `BeastNemeses.cs`, `PackAlphas.cs`, `RegionLegend.cs`, `BeastsMath.cs`;
`Defs/GodDefs/Rimfolk_Saints.xml` (the four prayer lines); `DESIGN.md` (the saints' and the beasts' sections). New: `Tools/saints_powers_beasts_audit.py`,
`Tools/Tests/ReviewSaintsPowersBeastsTests.cs`. Tests changed: `Tools/Tests/BeastsTests.cs` (the stampede's blow is the
hurts' own wound), `Tools/Tests/Program.cs` (one line).

## Not tried in the game

Nothing here was seen in the game. To try: a colonist killed rescuing someone under attack, then brought back with a
resurrector serum before the council's card (no card about them); the council naming a saint while the one who asked is
away on a caravan (the relic set aside at home, the message naming who); a saint healer's grave with a sick colonist up
and about (they come to pray, a `[healing]` line); a great herd stampeding through someone (a bruise on an arm, a leg or
the torso, a moment's stun, never the head); a caravan sent to a legend's ground near the end of its event (its end
waits; on the ground it walks off when it moves on); a sky of power over a mage whose mana is full already; the dead on
the road and the humming stone with Quiet Wonders on (the mist, the grit).

## The audit

<!-- saints_powers_beasts_audit: start -->

```
Keys missing: 0; key families checked: 13, members missing: 0
Places that can hurt or bring harm: 5, wrong: 0
The gods' part: 0 wrong
Old powers: 14, with a game effect: 14, thin: 0
The saint's card: 3 answers

Keys:
- CC_OldP_Charged_: 3 members, all there
- CC_OldP_Seer_Word_: 10 members, all there
- CC_OldP_Buried_: 3 members, all there
- CC_OldP_Pilgrims_Place_: 3 members, all there
- CC_OldP_Point_: 8 members, all there
- CC_Saint_Title_: 8 members, all there
- CC_Saint_Word_: 8 members, all there
- CC_Saint_A_: 5 members, all there
- CC_Saint_AOf_: 5 members, all there
- CC_Saint_Deed_: 6 members, all there
- CC_Saint_RelicForm_: 4 members, all there
- CC_Saint_Book_Day_: 3 members, all there
- CC_Herd_Stampede_: 3 members, all there

Harm (file:line, method, what, through the budget or the hurts' scale, its kind noted, told):
- Source/ColonyCouncil/OldPowers/OldPowersFinds.cs:362 Wake: the dead sent at the colony; budget, noted, told
- Source/ColonyCouncil/OldPowers/OldPowersNight.cs:349 Charged: a wound; budget, noted, told
- Source/ColonyCouncil/OldPowers/OldPowersNight.cs:424 Shamblers: a threat incident fired; budget, noted, told
- Source/ColonyCouncil/Beasts/BeastNemeses.cs:262 Return: a beast set manhunting; budget, noted, told
- Source/ColonyCouncil/Beasts/GreatHerds.cs:427 Knock: a wound; budget, noted, told

The gods' part:
- the gods' own doings among the old powers: GodPasses
- Source/ColonyCouncil/OldPowers/OldPowersFinds.cs GodPasses plans a god's signs or presence (a god going by)
- Source/ColonyCouncil/OldPowers/OldPowersFinds.cs Lingers plans a god's signs or presence (a god going by)

Old powers and what each does that the game keeps:
- Seer: memory, true word, stand or walk, visit
- OneWay: memory, thing, stand or walk
- Stone: memory, mana, stand or walk, beasts kept off
- Scroll: thing, stand or walk
- Charged: memory, mana, psyfocus, wound, stand or walk
- Enchanter: better piece, stand or walk, silver, visit
- Buried: thing, the dead, stand or walk
- DeadRoad: memory, the dead, stand or walk
- Pilgrims: memory, thing, better piece, stand or walk, visit
- OtherSky: memory, sky, stand or walk
- Beast: memory, true word, stand or walk, beasts kept off
- GodPasses: signs, presence, stand or walk
- SpiritPack: memory, stand or walk
- Watched: memory, stand or walk

The council's question about a fallen colonist (Rimfolk_Dlm_Saint):
- Name {DEAD} {ASAINT}: DilemmaEffect_NameSaint, DilemmaEffect_SaintWords, DilemmaEffect_Trust
- Honour {DEAD}, and go no further: DilemmaEffect_SaintWords
- Let {DEAD} rest: DilemmaEffect_Trust
```

<!-- saints_powers_beasts_audit: end -->
