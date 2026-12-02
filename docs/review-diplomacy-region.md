# Review of diplomacy and the region (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", with the standing request of
28 November 2026 for reviews: "regularly reviewing what you have already added to the games ... testing whether everything
works properly as intended, whether it actually has also impacts on the game and it's not just flavor, whether ...
existing content ... can be just further enhanced". Diplomacy and the region had never been reviewed. The camps and the
world (`docs/review-camps-world.md`) and the events and the council (`docs/review-events-council.md`) were the method.

Read: diplomacy (`Source/ColonyCouncil/Diplomacy/`, 114 files: favours owed and called in, truces and pacts and their
calls to arms, answered from home too, the trade pact's cart, ransoms and the envoy either way, feasts with guests and
their contests, matches, wards and hostages either way, fealty and vassals, schemes, renown, the nature of those who speak
for the colony) and the region (`Source/ColonyCouncil/World/Region/`, 57 files: the towns in reach and their fortunes, towns
founded, grown, given up and settled again, hamlets, raiders' camps and their signs, trading posts, the warlord's son, new
heads at the gate, the wounded taken in, prices and stock, the region lens's facts), with the legend of the region
(`Beasts/RegionLegend.cs`). Their main passes were read line by line (the hour and the day of each part, every letter's
answers, the arrivals and the endings, every place a town, a people or a pawn can be gone); the panels, the debug actions
and the pure rules were read where a pass leads into them. The player's newest save (Eastern Menistan, about 25 days in)
was read for real data: its diplomacy book and region book hold no pact, feast, envoy, ward, camp or post yet, one founding
of a new town and the ledger's 21 towns in reach with their fortunes seeded; nothing there was out of shape.

The fixes are kept by `Tools/Tests/ReviewDiplomacyRegionTests.cs`.

## How it was measured

`Tools/diplomacy_region_audit.py` reads the code of both areas (no game, no build) and reports:

- **keys**: every literal key the code names that the English language files lack;
- **key families**: every key built from a prefix and an enum ("CC_Pact_What_" + kind), with the members whose key is
  missing; members never built into their key were read and are listed with why;
- **answers**: every choice letter of the two areas, its answers and what each answer's action calls; an answer that only
  takes the letter away is saying no;
- **the road home**: every caravan made for one of the colony's people coming home must start on a real tile (the bug
  below);
- **Quiet Wonders**: every place the two areas show the game's own effect asks Quiet Wonders first, and every effect named
  is one of its own in the player's active mods (`docs/player-mods`).

    python3 Tools/diplomacy_region_audit.py               # the counts and every list
    python3 Tools/diplomacy_region_audit.py --counts
    python3 Tools/diplomacy_region_audit.py --print keys  # or families, answers, road, fx
    python3 Tools/diplomacy_region_audit.py --write       # the generated part of this file, between its markers

It exits 1 when a key, a family member, a road home or an effect is wrong. Run on the code before the fixes it finds the
two caravans home made from no tile; after them, nothing.

## Fixed

Most serious first.

1. **One of the colony's people lent to a town that is gone was lost** (`Diplomacy/EnvoysAbroad.cs`, `WardsAbroad.cs`).
   The colony's envoy (a season at a town), its youth (a year) and its hostage (a truce's or a pact's term) live at their
   town as a lent colonist, kept in the world. When the town went (given up in the region's rise and fall, razed by a
   people at war with it, taken off by another mod), they set out for home on a caravan made on their own tile; a pawn kept
   in the world has none, and a caravan made on no tile is never put on the world map, so the colonist was lost with it
   (and the record waited for them for good: they were never "gone from the road" while that caravan held them). Now they
   set out from their hosts' people's nearest town to the home, where its families went, else from the home itself (home
   at once) (`EnvoyMath.Homeward`, `EnvoysAbroad.HomewardTile`), with food for that road, and the letter says the town is
   gone and where they set out from (`CC_Envoy_Homeward_TownGone`, `CC_Ward_Homeward_TownGone`, and `..._TownGoneHome`)
   instead of "their season (year, term) there is over".
2. **A town was given up while one of the colony's people stayed there** (`World/Workers_Situations.cs`,
   `SituationWorker_Abandoned.Safe`; `World/Region/TradingPost.cs`, `SafeToClose`). The giving-up rules (a town given up
   quietly or by the world event, a trading post closed) wait while the colony has business at the town (a caravan on its
   way, a quest, pods), but not while its envoy, youth or hostage lived there. Now they wait for those too
   (`Diplomacy.StaysAt`): a few families hold on, as for a caravan, until they have gone home. With 1, the town razed by
   force is still handled.
3. **A pact offered with no enemy in common named "someone"** (`Diplomacy/Pacts.cs`, `Offer`). A steady new head at the
   gate who talks of a trade pact (`World/Region/NewHeads.cs`) sends the pact's offer, whose words were the defence pact's:
   "with someone at war with both, they offer the colony a trade pact". Now an offer with no enemy has its own words
   (`CC_Pact_Offer_NoEnemy`).
4. **An envoy agreed but kept away a whole season went without a word** (`Diplomacy/Envoys.cs`). An envoy due at the colony
   waits while danger is on the map; a season of it and the stay was let go silently. Now the colony hears they won't come
   (the existing `CC_Envoy_Msg_NotComing`).

## Quiet Wonders where diplomacy shows something on the map

`Diplomacy/QWDiplomacy.cs`, its pure part `QWDiplomacyMath.cs`; only where the camera can see it, a handful at a time, each
effect one of Quiet Wonders' own in the player's active mods.

- **A defence pact's signal fire** (`PactCalls.cs`, the fire laid by the gate when the colony calls its partner): threads of
  smoke and embers going up from it; the game's smoke as before when Quiet Wonders shows nothing.
- **A pact's band walking in**, a liege's and a vassal's levies too (`Pacts.Arrive`): the road's dust behind them as they
  come, as a warlord's band raises it (`VisualTouches.BandArrives`: Quiet Wonders' dust, else the game's). This is the call
  to arms gathering on the colony's land; a call to arms answered for a partner is a caravan on the world map.
- **The feast's contests** (`FeastLord.cs`): dust where a runner goes down at the race's turn and where a shot of the match
  lands (a little more for a miss), the game's puff as before without it; the game's hit mark kept either way.
- **A contest's winner and the feast's champion** (`Feasts.cs`): a few sparkles round the winner as the contest is written,
  more round the champion; a glint where the prize changes hands. None of these showed anything before, so without Quiet
  Wonders nothing changes.

Not given an effect, and why: an envoy (theirs or the colony's) and the feast's guests walk in from the map's edge on
foot, two or a few people, where the camera rarely is, so dust there would be lost; the legend of the region is sighted
and moves on the world map, which Quiet Wonders' flecks don't reach, and on its ground's map it is a living beast the game
shows; the oath of fealty and the match's wedding are words and the game's own ceremony (the wedding has Quiet Wonders'
petals from the colony's own weddings already, `Patch_Married`).

## Read and found sound

- **Peoples gone or defeated, towns destroyed**: every pass of both areas lets go of a record whose people is gone or
  defeated, or whose town is destroyed or no longer theirs (pacts, truces, calls to arms, favours, ransoms, envoys either
  way, feasts, matches, wards, fealty and vassals, raiders' camps, trading posts, hamlets, foundings, follow-ups), with a
  message where the colony was waiting on it. The one gap was the road home (fix 1).
- **Saved references**: every record that keeps a pawn drops one the game discarded before saving and after loading
  (`DiplomacyBook`, `FeastBook`, `MatchBook`, `WardStay`, `RaidersCamp`, `FollowUps`, `TakenIn`, `Hamlet`), and every
  list is made again when an older save lacks it.
- **Harm**: the feast's bouts and sour nights and the schemes' fights go through the shared harm budget (`Harm.May`,
  `Harm.ScaleFor`, `Harm.Fight`); the wounds of a runaway or of a partner's wounded taken in are theirs from before they
  came (`TakenIn.Hurt`, never to the colony's people). No harm outside it.
- **The right map**: no pass uses the map in view; every one takes its home's map (the panels alone show the home in view).
- **Answers**: all 44 answers of the 16 choice letters do what they say (the list below); the six that only take the
  letter away are refusals (an envoy, a ward, fealty, a truce, a feast suggested, a raiders' camp's price). Each pact, truce,
  favour, fealty, feast and ward answer was followed to its effect: goods carried out by the colony's people and paid for,
  their band walking in, their caravan coming each season, goodwill, regard, the deed their people remember, the hostage
  given, the wounded in the colony's beds.
- **Key families**: every key built from an enum has all its members, but those never built (listed below with why).
- **Passes**: nothing per tick; the hour and the day ride on the neighbours' and the region's clocks and do nothing while
  nothing waits (`DiplomacyBook.AnyWaiting`); the feast's and the envoy's looks are every 250 ticks from their group.

## Left, and why

- **A pact's renewal asked again after a load**: the letter offering to renew a pact at its year's end is remembered for
  the session only (`Pacts.renewAsked`); left unanswered and dismissed, then the game loaded, they ask once more and the
  pact holds a season longer meanwhile. Harmless (the colony is asked again what it was asked), and keeping it would need a
  new saved list; left.
- **A ransom paid when the colonist can no longer be handed back** (the people defeated in the hours between the silver
  and the walk home): the silver stays paid. Hours long and very rare; left.
- **The hamlet's harvest** is potatoes, corn or rice (the base game's): a hamlet's crops by its land would be a new rule,
  not a review's fix; left for the content rounds.
- **The legend of the region** and the raiders' camps' signs were read for bugs only; their effects are the beast and the
  raids themselves.

## What's new (for the release)

- A colonist sent to live at another people's town (an envoy, a youth or a hostage) now comes home when that town is given
  up or destroyed, setting out from where its people went, instead of being lost on the road.
- A town is no longer given up, and a trading post no longer closed, while one of the colony's people is staying there.
- A new head who talks of a trade pact no longer offers it "with someone at war with both".
- An envoy kept away a whole season by danger is now said not to be coming.
- With Quiet Wonders, a pact's signal fire smokes and throws embers, a friendly band raises dust as it walks in, and the
  feast's contests show dust at the race and the shooting match, sparkles round the winners and a glint as the prize is
  handed over.

<!-- diplomacy_region_audit: start -->

### Counts

| What | Read | Wrong |
|---|---|---|
| Literal keys the code names | 171 files | 0 missing |
| Key families built from an enum | 44 | 0 with a member missing |
| Choice letters and their answers | 16 letters, 44 answers | 6 only take the letter away (saying no) |
| Caravans made for the colony's people coming home | 2 | 0 from no tile |
| Map effects asking Quiet Wonders first | 7 places, 6 of its effects | 0 wrong |

### Literal keys missing from the language files

None.

### Key families: an enum's members whose key is missing

None.

Read and whole: `CC_Dip_Need_{FavourNeed}`, `CC_Envoy_Card_Night_{EnvoyNight}`, `CC_Envoy_Mood_{EnvoyMood}`, `CC_Fealty_Week_Ask_{VassalAsk}`, `CC_Feast_ContestThe_{ContestKind}`, `CC_Feast_Contest_{ContestKind}`, `CC_Feast_Dlg_ContestTip_{ContestKind}`, `CC_Feast_Dlg_Contest_{ContestKind}`, `CC_Feast_Guest_{GuestState}`, `CC_Feast_Hope_{FeastHope}`, `CC_Feast_Msg_Begins_{ContestKind}`, `CC_Hamlet_H_{HamletEnd}`, `CC_Hamlet_Help_{HamletNeed}`, `CC_Hostage_Standing_{HostageStanding}`, `CC_Match_Consent_Against_{ConsentWhy}`, `CC_Match_Wrong_{MatchWrong}`, `CC_Nature_Act_{NatureAct}...`, `CC_Pact_Kind_{PactKind}`, `CC_Pact_What_{PactKind}`, `CC_Post_Closed_{PostEnd}`, `CC_Post_H_{PostEnd}`, `CC_Post_Keeper_{WorldAge}`, `CC_Post_Name_{WorldAge}`, `CC_RaidCamp_Allies_{WorldAge}`, `CC_RaidCamp_End_{CampEnd}...`, `CC_RaidCamp_End_{CampEnd}_Label`, `CC_RaidCamp_Kind_{WorldAge}`, `CC_RegionPrice_Goods_{RegionGoods}`, `CC_Region_Fortune_{Fortune}`, `CC_Renown_Band_{RenownBand}_...`, `CC_Renown_For_{KnownFor}_...`, `CC_Renown_KnownAs_Contest_{ContestKind}`, `CC_Truce_Price_{TrucePrice}`, `CC_Truce_Term_{TruceTerm}`, `CC_Vassal_AskWhat_{VassalAsk}`, `CC_Vassal_Ask_{VassalAsk}`, `CC_Vassal_Ask_{VassalAsk}_Label`, `CC_Vassal_Hist_Ask_{VassalAsk}_...`, `CC_Vassal_LevelOpt_{TributeLevel}`, `CC_Vassal_Level_{TributeLevel}`, `CC_Vassal_Opt_{VassalAsk}_...`, `CC_Ward_Mood_{WardMood}`, `CC_Ward_Result_{WardResult}`.

Members never built into their key, read and left: `CC_Feast_Hope_None` no hope: no words (FeastWords.Hope returns empty); `CC_Hamlet_H_Gone` gone some other way: no history line (HamletMath.EndKind); `CC_Hamlet_H_Lost` settlers lost on the road: no history line (HamletMath.EndKind); `CC_Hamlet_H_None` no ending; `CC_Hostage_Standing_OneOfThem` one of their people only: said as of their people (WardWords.Standing returns null); `CC_Hostage_Standing_Unknown` a hostage given before standings were kept: no line (WardWords.Standing returns null); `CC_Nature_Act_DarkScheme` never felt: not wired (NatureMath.Wired); `CC_Nature_Side_*` every side a wired rule names is checked by NatureMath.SideKeys and its tests; `CC_Post_Closed_Gone` a post simply gone is not told (TradingPostWords.TellEnded); `CC_Post_Closed_HardTimes` hard times close nothing by letter: only the history's line (CC_Post_H_); `CC_Post_Closed_None` no ending; `CC_Post_Closed_Razed` a post the colony razed is told in a line of the news (TradingPostWords.TellEnded); `CC_Post_H_Gone` a post simply gone writes no history (TradingPostMath.EndKind); `CC_Post_H_None` no ending; `CC_RaidCamp_End_Gone` a camp gone unseen is never told (RaidersCamps.End returns first); `CC_RegionPrice_Goods_None` no goods: no line (RegionPrices returns first); `CC_Renown_Band_Unknown` unknown: its own key without an age (RenownWords); `CC_Renown_For_None` known for nothing yet: no words; `CC_Vassal_Hist_Ask_Protection` not written for protection or release (Vassals.Answer); `CC_Vassal_Hist_Ask_Release` not written for protection or release (Vassals.Answer).

### Choice letters: each answer and what its action calls

- `ChoiceLetter_CallToArms` CC_Arms_Opt_Send: `MinFighters.Named`, `NotableBook.TownOf`, `WindowStack.Add`
- `ChoiceLetter_CallToArms` CallsFromHome.Label(t, map, caller): `CallsFromHome.Send`, `Fealty.LiegeOf`, `NotableBook.TownOf`, `Pacts.PeopleOf`, `Refs.Faction`
- `ChoiceLetter_CallToArms` CC_Arms_Opt_Wounded: `CallsFromHome.OfferBeds`, `Fealty.LiegeOf`, `NotableBook.TownOf`, `Pacts.PeopleOf`, `Refs.Faction`
- `ChoiceLetter_CallToArms` CC_Arms_Opt_Refuse: `CallsToArms.Refused`, `Fealty.LiegeOf`, `Pacts.PeopleOf`, `Refs.Faction`
- `ChoiceLetter_EnvoyOffer` CC_Envoy_Opt_Accept: `EnvoyMath.ComeDays`, `Envoys.Agree`, `NotableBook.Called`, `RansomWords.People`
- `ChoiceLetter_EnvoyOffer` CC_Envoy_Opt_Decline: takes the letter away (saying no)
- `ChoiceLetter_FavourAsk` CC_Dip_AskOpt_Word: `FavourAsks.StandWith`
- `ChoiceLetter_FavourAsk` CC_Dip_AskOpt_Send: `FavourAsks.Send`
- `ChoiceLetter_FavourAsk` CC_Dip_AskOpt_Refuse: `FavourAsks.Refuse`
- `ChoiceLetter_FealtyOffer` CC_Fealty_Opt_Accept: `Fealty.Agreed`, `FealtyWords.People`
- `ChoiceLetter_FealtyOffer` CC_Fealty_Opt_Decline: takes the letter away (saying no)
- `ChoiceLetter_FeastSuggest` CC_Feast_Opt_Plan: `WindowStack.Add`
- `ChoiceLetter_FeastSuggest` CC_Feast_Opt_NotNow: takes the letter away (saying no)
- `ChoiceLetter_MatchOffer` CC_Match_Opt_AcceptAsk: `Matches.Accept`
- `ChoiceLetter_MatchOffer` CC_Match_Opt_Decline: `Matches.Decline`
- `ChoiceLetter_PactOffer` CC_Pact_Opt_Renew: `Pacts.Accept`
- `ChoiceLetter_PactOffer` CC_Pact_Opt_RenewHostage: `Hostages.ForPact`, `Pacts.Accept`
- `ChoiceLetter_PactOffer` CC_Pact_Opt_LetEnd: `PactWords.Kind`, `PactWords.People`, `Pacts.End`, `Pacts.Get`
- `ChoiceLetter_PactCart` CC_Pact_Opt_SendCart: `Pacts.SendCart`
- `ChoiceLetter_PactCart` CC_Pact_Opt_SkipCart: `Pacts.SkipCart`
- `ChoiceLetter_PactCart` CC_Pact_Opt_RefuseCart: `Pacts.RefuseCart`
- `ChoiceLetter_TruceOffer` CC_Truce_Opt_Accept: `PactWords.People`, `Truces.ByWord`, `Truces.MakePending`
- `ChoiceLetter_TruceOffer` CC_Truce_Opt_Refuse: takes the letter away (saying no)
- `ChoiceLetter_RansomOffer` CC_Ransom_Opt_Accept: `Ransoms.Accept`
- `ChoiceLetter_RansomOffer` CC_Ransom_Opt_More: `Ransoms.AskMore`
- `ChoiceLetter_RansomOffer` CC_Ransom_Opt_Free: `Ransoms.Free`
- `ChoiceLetter_RansomOffer` CC_Ransom_Opt_Keep: `Ransoms.Keep`
- `ChoiceLetter_RansomByHand` CC_Ransom_Opt_Pay: `Ransoms.Pay`
- `ChoiceLetter_RansomByHand` CC_Ransom_Opt_Refuse: `Ransoms.RefuseDemand`
- `ChoiceLetter_VassalAsk` CC_Vassal_Opt_: `Vassals.Answer`
- `ChoiceLetter_WardOffer` CC_Ward_Opt_Accept: `WardMath.ComeDays`, `WardWords.People`, `Wards.Agree`
- `ChoiceLetter_WardOffer` CC_Ward_Opt_Decline: takes the letter away (saying no)
- `ChoiceLetter_HostageForfeit` CC_Hostage_Opt_Home: `Hostages.SendHome`
- `ChoiceLetter_HostageForfeit` CC_Hostage_Opt_Arrest: `Hostages.Arrest`
- `ChoiceLetter_HostageForfeit` CC_Hostage_Opt_Stay: `Hostages.TakeIn`
- `ChoiceLetter_Hamlet` CC_Hamlet_Ask_Place: `Hamlets.ChoosePlace`
- `ChoiceLetter_Hamlet` CC_Hamlet_Ask_Alone: `Hamlets.GoAlone`
- `ChoiceLetter_Hamlet` CC_Hamlet_Ask_Refuse: `Hamlets.End`
- `ChoiceLetter_Hamlet` CC_Hamlet_Help_Send: `Hamlets.Helped`
- `ChoiceLetter_Hamlet` CC_Hamlet_Help_Refuse: `Hamlets.Refused`
- `ChoiceLetter_Hamlet` CC_Hamlet_Oath_NotYet: `HamletWords.TellNotYet`
- `ChoiceLetter_Hamlet` CC_Hamlet_Hostile_Stay: `Hamlets.End`
- `ChoiceLetter_RaidersCamp` CC_RaidCamp_Pay: `RaidersCamps.Pay`
- `ChoiceLetter_RaidersCamp` CC_RaidCamp_Refuse: takes the letter away (saying no)

### Caravans home made from no tile

None.

### Quiet Wonders

Every place asks it first, and its effects (QW_SmokeThread, QW_Ember, QW_RunDust, QW_Dust, QW_Sparkle, QW_Glint) are its own in the player's active mods.

<!-- diplomacy_region_audit: end -->
