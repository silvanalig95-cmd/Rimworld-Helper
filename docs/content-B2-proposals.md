# Content B2: the colonists' own lives, asked the four questions (proposal, 7 December 2026)

This is part of the content pass "B, the same pass over each kind" (`docs/HANDOFF.md`). It covers the colonists' own
lives: everything Rimfolk gives a colonist of their own. That means wishes, life goals, personal stories, dreams, the
heart, the moments and social events between two people, the talk and gossip, ailments, quirks and traits, the
outsiders' book, the calendar's own days, the orphan raised, and the windows that show a life (the Story tab and the
About window). Nothing here is built, except the rule fixes R1 and R2 (fixed 7 December 2026, not released yet).

Each proposal deepens what is already there; none adds a new kind of event. Each one answers the four questions: what it
changes on the map, who reacts, what the player and the colonists can do with it, and what follows from it. The list is
ordered by how often the player would meet the thing, the most common first. The questions for the player are at the
end, ready for the questions page.

## 1. Census

### How often a colonist's life comes up

The numbers below are per colony per year: a 60-day year, six colonists, the default settings, with twelve colonists in
brackets. They come from the balance simulator's table "How often things happen" (`docs/balance-report.md`, run on this
code) and from the lives review's table "How many at once" (`docs/review-lives-2.md`). Where neither measures something,
the constants in the code are given instead. The range runs from a well-run colony to a neglected one.

- **All the time.** Moments between two colonists come 590 to 710 times a year (1180 to 1420). Small letdowns come 630
  to 2150 (1200 to 4260), small joys 55 to 260, and frictions 200 to 360. Dreams come about 108 times a year (216).
  These are the things the player meets every day of play.
- **Every few days.** Social events come about 72 times a year (118), and ailments 26 to 34 (52 to 67). A colony makes
  30 to 40 wishes a year; 4 to 33 are granted and 6 to 28 lapse.
- **Several times a year.** The calendar has 8 days a year (11), with the giving day and the elders' day among them.
  There are about 10 personal touches, about 3 personal stories (5), and 2 to 6 convalescences. Each colonist reaches about
  one life goal a year. The council's ambitions are reached 0.5 to 2.8 times.
- **Rarely.** These come up a few times in a colony's life: a trait changing, a name earned, a day off taken for the
  heart (0 to 0.8 per colonist a year), a friend among outsiders, and an orphan taken in.

The heart runs all the time, for every colonist. A colonist is strained 3% of the time in a well-run colony, 13% in an
average one and 36% in a neglected one (`docs/balance-report.md`, "The heart").

### The groups as the code groups them

| Group | Defs and code | Pieces | A year, roughly (six colonists) |
|---|---|---|---|
| Moments and frictions | InteractionDefs with `MomentExtension` (169 uses), `Social/Moments.cs` | 131 moments | 590 to 710, frictions 200 to 360 |
| Small letdowns and joys | `Moods/SmallMoments.cs`, `Setbacks/`, the heart | moods | 630 to 2150 letdowns, 55 to 260 joys |
| Dreams | `Defs/DreamDefs` (314), `Dreams/Dreams.cs` | 314 | about 108 |
| The talk and gossip | `Defs/TopicDefs` (25), `Defs/DeedDefs` (53 deeds), `Social/Talk`, `Social/Gossip` | 25 topics, 53 deeds | with the moments (the talk's budget is a share of each moment roll, `Talk.cs:89`, `:228`) |
| Social events | `Defs/SocialEventDefs` (156), `Social/SocialEvents.cs` | 156 | about 72 |
| Ailments | `Ailments/`, `Health/` | 80 ailments and illnesses | 26 to 34, convalescence 2 to 6 |
| Wishes, beliefs and diets | `Defs/WishDefs` (166), `CouncilDynamics.cs`, `Wishes/` (`Beliefs.cs`, `Kept.cs`) | 166 | 30 to 40 made |
| The heart | `Defs/HeartDefs` (4 needs, the feelings, the day off), `Heart/` | always on | strained 3% to 36% of the time |
| Calendar days of their own | `LifeVariety/` (`GivingDay.cs`, `EldersDay.cs`, `ToyWish.cs`) | 2 days and the toy wish | once a year each |
| Personal touches | `Building/PersonalTouches.cs` | | about 10 |
| Personal stories | `Defs/ArcDefs` (73), `Arcs/` | 73 | about 3 |
| Life goals (and ambitions) | `Defs/AspirationDefs` (134), `Aspirations/`; `Defs/AmbitionDefs` (87, the council's) | 134 | about one per colonist |
| Quirks, traits, names | `Defs/QuirkDefs` (86), `Defs/TraitDefs` (8), `Persona/`, `Epithets/` | 86 quirks, 8 traits | for life; changes are rare |
| Shared memories | `Defs/SharedMemoryDefs` (59) | 59 | not counted |
| Friends among outsiders | `Outsiders/` (`OutsiderBook.cs`, `OutsiderTalk.cs`, `OutsiderOutcomes.cs`) | | at visits |
| The orphan raised | `Social/FamilyGuardians.cs`, `Council_DlmFam_Guardian` | | rare |
| The windows | `UI/ITab_Pawn_Story.cs`, `UI/StoryGlance.cs`, `UI/Faces/PortraitAboutWindow.cs`, `Dialog_Journal` | | whenever opened |

Small letdowns and joys are moods on purpose. They are rows in the Mood tab, with no bubble
(`Moods/SmallMoments.cs:21-28`, `:75-77`), at the player's request: "i'd rather be able to see the small letdowns
listed". They come in the thousands, so putting each one on the map would be filler. They are left as they are. The
frictions among them are moments, and they show as moments do.

### The four questions, per group

These were counted from the code: spoken lines (`Speech.Say`, `Together`), Quiet Wonders calls, thoughts, journal
lines, chronicle entries and play-out jobs. "Has" means the group answers the question; "thin" means it barely does.

| Group | On the map | Who reacts | What you can do | What follows |
|---|---|---|---|---|
| Moments | thin (the game's interaction symbol and log line; `Moments.cs` makes no spoken line and no Quiet Wonders call; a contest is decided by skill and dice where the two stand, `Moments.cs:450-464`) | thin (only the two) | thin (nothing beyond the game's recreation) | has (thoughts, 30 skill points each, a contest deed) |
| Dreams | thin (a message on waking; the only Quiet Wonders call is for a dream that comes true, `Dreams.cs:746`) | thin (the dream is told later, in a talk, `Dreams.cs:784`) | none | has (a thought, the journal, omens, the chronicle for notable ones, `Dreams.cs:630-655`) |
| The talk and gossip | has (lines over their heads) | thin (the two talking; nobody near hears it; gossip waits until the person it is about is away, `Gossip.cs:9-16`) | none needed | partly (reputations hold the deeds, but no deed exists for a wish granted, a story ended or a dream that came true; the only life deeds are contests and a goal reached) |
| Social events | thin (13 of 156 are read from the map, by `scene` or `sameWork`; the rest are a message and a log line, `SocialEvents.cs:359-361`) | thin (only the two) | none | has (thoughts in their effects, the tie changes, the chronicle for notable ones) |
| Ailments | thin (one message, `AilmentTracker.cs:602`; nothing else to see) | partly (the doctor, `AilmentTracker.cs:1377`; the health topic in the talk; the game's sickbed visits, `HealthPatches.cs:106-117`) | has (tending, a sickbed, the sickbed wishes) | partly (2 journal lines, the dreams of ailments) |
| Wishes | has (a grant brings sparkles, the thanks said where the thing is, a try-out, `CouncilDynamics.cs:339-415`, `ColonyLife/TryOuts.cs`) | partly (the others hear of it as news) | has | has; a granted thing that is taken back is told by message, mood, trust and journal, with nothing on the map (`Kept.cs:578-623`) |
| The heart | has (22 places where they speak, the heart's acts, `QWHeart` for a day off, letting it out and a kind word) | has among people; thin among animals (a gentle animal nuzzles anyone low, but it eases nothing, `AnimalTempers.cs:462-500`; only the herdmaster's rounds ease the heart, `AnimalHerdmaster.cs:83`) | has (the day off, the heart's advice) | has |
| Calendar days | has (the giving day hands gifts round after supper) | has | has | has; but the gifts are drawn from a narrow pool (rule fix 1 below) |
| Personal stories | has (6 jobs, 4 places where they speak) | has | has | has (6 chronicle entries, 5 journal lines) |
| Life goals | has when one is reached (the toast, an inspiration, a mark, the passing on, `GoalRewards.cs:10-22`) | has when one is reached | has | has; but on the way there is only a line in the Story tab |
| Quirks and traits | has (quirk moments) | thin (a trait change is a letter, a journal line and the chronicle, `TraitChanges.cs:1225-1236`; nobody on the map notices) | none | has |
| Friends among outsiders | has (15 jobs, bouts, talks) | has | has | thin (a friend who dies is dropped from the book 30 days later and nothing is said, `OutsiderBook.cs:469-470`) |
| The orphan raised | has (the guardian dilemma) | has | has | has |
| The windows | the Story tab's sections are lines of text in colour under a section icon (`ITab_Pawn_Story.cs:401-558`); no icon of the thing itself, no bar, no timeline | | | |

## 2. Rule fixes first, whatever the order

### R1. The giving day's gifts from the full mod pool (S)

**Fixed** (7 December 2026, not released yet). The lists are `GivingMath.Names` (`LifeVariety/LifeVarietyMath.cs`), built
from the `active` rows of `docs/player-mods/` and looked up softly by name: sweets (Medieval 2's sweetroll and honey,
Rimbees' honeys and ice pop, Alpha Crafts' jam and salted caramel, Vanilla Cooking Expanded's desserts, chocolate), warm
things (Vanilla Ideology Expanded's headscarf, Ideology's tailcap and flophat, the tuque, Vanilla Apparel Expanded's
scarf and gloves), drinks (Medieval 2's mead and wine, Rimbees' mead, Vanilla Brewing Expanded's cider and whiskeys,
Alpha Crafts' kvass, liquors and sake, any coffee or tea, beer last), books (novel, textbook, schematic). A tribal or
medieval colony reaches for mead, honey and the headscarf first, a later one for coffee, chocolate and the tuque. Vanilla
Christmas Expanded's names stay first in each list. With no toys in the game, the small sculpture is a child's gift in the
toy's place (`GivingMath.Order`'s `toys`), and the toy wish shares the toys (`GivingMath.ToyNames`). Apparel worn by the
dead is never given. Checked by `Tools/Tests/GivingGiftTests.cs` (every name in the catalogue under its mod, switched on
but Vanilla Christmas Expanded's) and `Tools/poolcheck.py`.

- **Deepens**: the giving day (`LifeVariety/GivingDay.cs`), and the toy wish that shares its toys (`ToyWish.cs`).
- **What is wrong now**: the gift lists are hard-coded names (`GivingDay.cs:33-37`). The toys (`VCE_Toy_Wooden`,
  `VCE_Toy_Cloth`, `VCE_Toy_Metal`), two of the three sweets (`VCE_Gingerbread`, `VCE_MilkAndCookies`), two of the four
  warm things (`VCE_Apparel_WarmHat`, `VCE_Apparel_WarmJacket`) and both drinks (`VCE_Eggnog`, `VCE_HotCocoa`) all come
  from Vanilla Christmas Expanded. That mod is in the player's list but switched off (`docs/player-mods/mods.tsv`,
  `ve.vanillachristmasexpanded`, active "no"). So in the player's game the sweets are chocolate only, the warm gifts are
  the tuque and Vanilla Apparel Expanded's scarf, and the drinks fall through to a cup of coffee or tea or to beer
  (`GivingDay.cs:150-157`). Toys never come. The active mods offer more that fits:
  - Sweets: Medieval 2's `VFEM2_Sweetroll` and `VFEM2_Honey`, Alpha Crafts' `AC_Jam`, Rimbees' `RB_BaseHoney`.
  - A drink for someone who may drink: Medieval 2's `VFEM2_Mead`, beside Vanilla Brewing Expanded's teas and coffees,
    which are already found through `LifeNewTracker.IsCup`.
  - Toys: no toy item is active in the player's mods, so the small sculpture stands in, as it already does for the toy
    wish (`ToyWish.cs:26-38`).
- **On the map**: the same evening and handing round, with what the colony actually has in its stores.
- **What follows**: as now.
- **Harm**: none.
- **Files**: `LifeVariety/GivingDay.cs` (`Sweets`, `Drinks`, `FindGift`), checked against the `active` rows of
  `docs/player-mods/` and `Tools/poolcheck.py`. Names stay soft (`GetNamedSilentFail`), so nothing breaks when a mod is
  off.

### R2. Closeness by feeling, with blood only one part of it (S)

**Fixed** (7 December 2026, not released yet). One rule for the colonists' own lives, `Social/ClosenessMath.cs` (pure,
tested by `Tools/Tests/ClosenessTests.cs`) with `Social/CloseTo.cs` on the game side: a partner always; a parent or child
(by blood, by marriage or by the council's adoption), a brother or sister when their opinion is 10 or more; anyone else as
a friend is (an opinion of 60, or a friend's tie). Blood alone never makes two close. The six places above use it, and
"family set right" is now "ties mended" (same defName and worker): making peace with the people dear to them who have
fallen out with them, the one they set out for kept by id, and a goal from an older save takes its one on its first day.
The same rule also now covers a founding's "parted" (`FoundingMath.Close`), the stories' closeness (`ArcUtil.Closeness`, its
by-marriage bonus dropped), far news and night terrors (`ArcWorkers_Lives.cs`), the heart's feelings (family away, worry,
belonging), the kind word (`GoodRelease.cs`), the toast and passing on of a goal reached (`GoalRewards.cs`), the last
season's company (`LastSeason.cs`), a parent's pride at a coming of age (`Legacy.cs`), the one who mourns a bonded animal's
person (`AnimalBonds.cs`), envy (`Bonds.cs`), the crowded colonist's ties (`MovingOn.cs`), prayers for the sick
(`Prayers.cs`) and the beast's oath (`BeastNemeses.cs`).

- **Deepens**: setbacks, the heart, two wishes and two life goals.
- **What is wrong now**: the vendetta and the guardian were fixed so that "a relative by blood [is] one part of it,
  never by blood alone" (`Secrets/Vendettas.cs:315-318`). The colonists' own lives still count blood alone, whatever the
  two feel for each other:
  - `Setbacks/Setbacks.cs:153-161`: `Closeness` returns 2, the highest, for any relative by blood or by marriage. It is
    used by the setbacks' and troubles' "someone close" (`SetbackTracker.cs:309`, `:321`; `SetbackCouncil.cs:73`;
    `Troubles.cs:530`).
  - `Heart/HeartFelt.cs:202-206`: `Close` is true for any relative by blood, so a hated brother's sickness weighs on the
    heart (`HeartFelt.cs:139`).
  - `Heart/HeartCountMath.cs:246-252`: kin count 0.8 whatever the opinion, though the comment above says "closeness is
    relationships, never a house". It is used by `HeartAdvice.cs:49`, the heart's spreading (`HeartLogic.cs:403`) and
    the friend's day off (`FriendDayOffMath.cs:13`).
  - `Wishes/WishWorkers_Life.cs:57-60` (the burial wish) and `Wishes/WishWorkers_Spice.cs:171-173` (the rescue wish):
    any relative counts double that of a friend, even one they dislike.
  - `Aspirations/AspirationWorkers3.cs:96` ("to see them grown", `Council_Asp4_ElderSeeGrown`): a child of their blood
    gets 50 points ahead of a child they are fond of.
  - `Aspirations/AspirationWorkers3.cs:134-150` ("family set right", `Council_Asp4_ElderFamily`): a life goal that is
    only about relatives by blood.
- **The fix**: closeness is opinion, the social web's warmth, and a partner, with blood adding to it as the vendetta's
  `VendettaMath.Closeness` does. A relative they dislike is not close. "Family set right" becomes making peace with
  those close to them who have fallen out with them, with relatives counted among those close (question 2).
- **On the map**: no change.
- **Harm**: none.
- **Files**: the six places above, with `Secrets/VendettaMath.cs` as the model.

### R3. The words of moments and social events against the map (folded into proposals 1 and 4)

- **What is wrong now**: a social event's words are posted as a message and a log line at a waking hour (7 to 21,
  `SocialEvents.cs:156`), between two colonists standing near each other (`SocialEvents.cs:313-361`). Some of the words
  say things that never happen on the map:
  - Night events told in the day. "Woke shouting in the night ... sat with him until it was light"
    (`Council_SocialEvents2.xml:281-283`, `Council_Soc2_Nightmare`) and "fears in the night"
    (`Council_SocialEvents3.xml:187-189`). There are 8 such lines in 4 files.
  - Hurts that are not there. Sparring "until both of them were limping" (`Council_SocialEvents2.xml:258`), yet nobody
    limps.
  - Things nobody sees. A prank with "boots full of sand" and "sleeves sewn shut" (`Council_SocialEvents.xml:69-70`).
  - Contests that are not played. Moments told as contests (arm wrestling, a pebble toss, a story, a craft, a prize
    vegetable, a magic light; `Council_Moments.xml:67`, `1379`, `1446`, `1518`, `1584`, `1664`) are decided by dice
    where the two stand (`Moments.cs:450-464`).
- **The fix**: proposals 1 and 4 play these where they can be seen. Words that cannot be played are rewritten to what
  can be seen.

### Checked and sound

- **Speech is one sentence.** The spoken pools the lives use pass `ImmersionTests`. The test's `FirstSentence` starts at
  the 13th character, as `SpeechMath.Shorten` does (`Tools/Tests/ImmersionTests.cs:489-495`), so a short opening such as
  "Oh. ..." is one sentence by design.
- **Harm comes only at the game's rate.** The outsiders' sparring counts every hurt toward the shared cap
  (`Harm.Note`, `OutsiderOutcomes.cs:1088-1092`). Ailments have their illness budget (`Ailments/IllnessBudget.cs`). No
  lives code hurts anyone outside these.
- **Every age.** What is made for a life is checked against the colony's own recipes and benches, so nothing is
  switched off for not being medieval (`ToyWish.cs:26-38`, `WishWorker_Fix.CanMake`).

## 3. Proposals, the most often met first

### 1. Contests and crafts played where they happen (M)

- **Deepens**: the moments, the most common thing in a colonist's life (590 to 710 a year). It starts with the contest
  moments, which have winners, losers and deeds.
- **On the map**: a contest moment that names a place is played there. When the two are free (`Together.When`), they go
  to it and do it for a short while:
  - Arm wrestling: the nearest table. The two sit across from each other, and when it is decided there is a small puff
    of `QW_Dust`.
  - A pebble toss: the nearest water, with `QW_Ripple` and `QW_Splash` where the stones land.
  - A craft contest: a bench, with `QW_BuildDust`, or `QW_Spark` for metal.
  - A prize vegetable: the field, with `QW_Leaf`.
  - A story contest: the fire or the table after supper, with `QW_Ember` at the fire.
  - A magic light: the place where it is cast, with `QW_Glow`.

  The game's own effects stand in when Quiet Wonders is off. The winner says one line and the loser answers with one.
  A contest that finds no place, or whose two never come free within a day, is told as now.
- **Who reacts**: colonists at leisure nearby come to watch, using the watch job the peoples' signs use
  (`PeopleSigns.WatchJobName`). Watching is recreation for them. A child cheers for the one they are fond of. A rival
  of the winner says one sour line.
- **What you can do**: nothing to answer. It happens in their free time, and a draft calls them away as usual.
- **What follows**: the contest deed already exists (`Deeds.Contest`, `Rimfolk_Deed_ContestWon` and `ContestLost`).
  Now it has witnesses, so the gossip about it starts from those who saw it. A third win in a row between the same two
  is noted in both Story tabs from the deeds already kept, with no new saved collection.
- **Harm**: arm wrestling may, rarely, sprain a wrist, at the harm budget's rate and shown with a message (question 3).
  Nothing else hurts.
- **Files**: `Social/Moments.cs` (`Contest`), `Defs/InteractionDefs/Council_Moments.xml` (the contest moments' places
  as a new field on `MomentExtension`), `Social/Together.cs`, `Peoples/After/PeopleSigns.cs` (the watch job),
  `Integrations/QWPeople.cs`, `Harm/Harm.cs`.

### 2. Life news passed on: overheard talk and deeds for what colonists live (S to M)

- **Deepens**: the talk (25 topics) and gossip (53 deeds), which ride on the moments.
- **On the map**: a talk between two (`Social/Talk`) may be overheard by a third colonist idling within a few cells.
  That colonist says one line to the speaker ("Did you really?"), and the talk's topic seeds in them as it does in the
  listener, at half the strength. The gossip already checks who is in earshot (`Gossip.cs:9-16`); the talk does not.
- **Who reacts**: the one who overhears. Once the news has passed on, a friend of the person it is about congratulates
  them with one line, or comforts them, the next time the two meet.
- **What you can do**: nothing new.
- **What follows**: there are new deeds for what the colonists live, so that gossip can carry them: a wish granted, a
  personal story ended well or badly, a dream that came true, a day off taken for the heart, sitting with someone in the
  night (a social event's), and a gift given on the giving day. Today the only deeds from a colonist's own life are
  contests and a goal reached (the `Defs/DeedDefs` list). Reputations (`Social/Gossip/Reputations.cs`) then have more of each person's own life to go on.
- **Harm**: none.
- **Files**: `Social/Talk/Talk.cs`, `TalkScene.cs`, `TalkMath.cs` (the seeding), `Social/Gossip/Deeds.cs`, new
  `Defs/DeedDefs` entries with their gossip rule packs, and the callers (`CouncilDynamics.Grant`, `Arcs/ArcHooks.cs`,
  `Dreams.cs:746`, `Heart/`, `GivingDay.cs`).

### 3. Dreams: the night and the morning after (M)

- **Deepens**: dreams (314, about 108 a year).
- **On the map**: on waking from a dream the sleeper sits up for a moment before getting up, with a sign at the bed by
  the kind of dream: `QW_Moth` or `QW_Firefly` drifting up for a sweet one, `QW_Breath` in a cold room for a nightmare,
  `QW_Wisp` for a strange one. The game's own small flecks stand in when Quiet Wonders is off. A nightmare may wake
  the dreamer in the night, once four hours of sleep are behind them (the roll already needs them, `Dreams.cs:225`),
  rather than at the usual hour. They get up, go to the fire, a window or
  the table for a while, and go back to bed.
- **Who reacts**: a partner in the same bed, or a colonist in the same room, may wake and sit with them. This is the
  same scene the social event `Council_Soc2_Nightmare` describes, now played at night (proposal 4). A bonded animal
  sleeping in the room comes to the bed (`AnimalScenes`' `FootOfBed`). In the morning the dream is told at breakfast,
  through the talk as now (`InteractionWorker_DreamTalk`), so it is heard at the table and not anywhere.
- **What you can do**: nothing new; a dreamer kept from sleep can rest as usual.
- **What follows**: a dream that comes back (the same kind three times in a season) is one journal line and a line in
  the Story tab's dreams; the one who sat up with them gets the warm thought of that social event.
- **Harm**: none; a broken night costs some rest, as the game's own waking does.
- **Files**: `Dreams/Dreams.cs` (the waking at `:281`, the telling at `:630-655`), `Integrations/QWPeople.cs`,
  `Animals/AnimalScenes.cs`, `Social/SocialEvents.cs`.

### 4. Social events played where they happen (M to L)

- **Deepens**: social events (156, about 72 a year), of which 13 are now read from the map.
- **On the map**: each social event is played as a short scene at a fitting time and place, and told as it starts.
  - The night ones (the 8 lines of R3) wait for the night. The game's waking is used, the two sit together by a light,
    and the 40% sleeplessness already in `Council_Soc2_Nightmare` comes from a night that really was lost.
  - Sparring goes through the outsiders' bout engine (`OutsiderBout`, `BoutKind.Spar`, `OutsiderOutcomes.cs:987`) with
    two colonists. It has the ring, the swings, the watchers and the outcome, with Melee Animation's moves where it is
    on and the game's own otherwise. The words then say what happened: who landed more, and who limps if anyone does.
  - The prank waits until the one pranked goes to their things or their bed. They stop, say one line, and the prankster
    laughs from nearby, with a puff of `QW_Dust` for sand.
  - Work side by side is already played (`sameWork`); a talk by the fire waits for the fire to be lit.

  An event that has no fitting scene keeps its words but is told as something said ("A told B about ..."), not as
  something seen.
- **Who reacts**: onlookers at a spar; a third person woken by shouting in the night; a child who sees a prank copies it
  once on a friend.
- **What you can do**: let it happen, or draft them away. A spar can be stopped by drafting.
- **What follows**: as now (the tie changes, the thoughts); a spar's winner and loser are a contest deed; notable ones go
  to the chronicle as now.
- **Harm**: a spar between colonists counts toward the shared cap as the outsiders' does (`Harm.Note`). A bruise comes
  about as often as the game's own social fights hurt someone, and is shown with a message (question 3).
- **Files**: `Social/SocialEvents.cs` (`Hourly` `:147-160`, `Fire` `:313-362`, a waiting scene like
  `Round5Together`), `Defs/SocialEventDefs/*.xml` (a `scene` per event, the night ones marked), `Outsiders/OutsiderOutcomes.cs`
  (the bout, opened to two colonists), `Social/Together.cs`, `Integrations/QWPeople.cs`.

### 5. Ailments seen and cared for (M)

- **Deepens**: everyday ailments (26 to 34 a year) and the game's sickbed visit Rimfolk already hooks
  (`HealthPatches.cs:106-117`).
- **On the map**: an ailment that shows has a sign: a cold or a cough brings `QW_Breath` and a pause in the work now and
  then; a sore back slows the walk to the bench; a rash makes them scratch. These use the game's own body animations and
  are shown at most a few times a day. A friend who sees them unwell brings a hot drink from the stores: Vanilla Brewing
  Expanded's tea where the colony has it (`VBE_BlackTea`, `VBE_MintTea`, `VBE_MasalaChai` and others, found through
  `LifeNewTracker.IsCup`), else a warm meal. They hand it over (`LifeHands`), with `QW_Steam` from the cup.
- **Who reacts**: a friend or partner (closeness as in R2); the doctor who tends them says one line; a child asks if it
  hurts.
- **What you can do**: tend, rest them in a sickbed and keep teas in the stores; a room-mate may be moved to slow the
  spreading, which Rimfolk's sickroom already counts (`SickRoom.SpreadFactor`).
- **What follows**: the one who brought the drink is remembered (a small good opinion, a "brought me tea" deed for
  gossip from proposal 2); an ailment had three times is a line in the Story tab ("prone to colds").
- **Harm**: none beyond the ailment itself.
- **Files**: `Ailments/AilmentTracker.cs` (the hourly look), `LifeVariety/LifeHands.cs`, `Health/HealthPatches.cs`,
  `Integrations/QWPeople.cs`, the cup check in `LifeNewTracker`.

### 6. A wish while it waits, and a granted thing lost (S to M)

- **Deepens**: wishes (30 to 40 a year), the promised ones and the kept ones (`Wishes/Kept.cs`).
- **On the map**: while a promised wish is being built, its colonist stops by the blueprint or frame in their free time,
  once a day at most, and says one line ("Coming along."). When a granted thing is taken back (`Kept.cs:578`), they go to
  where it stood or to the ruin, say one line and stand a moment. When it is made right (`Kept.cs:625`), they try it out
  as at the grant (`TryOuts.Begin`).
- **Who reacts**: those who backed the wish (a petition's others) come to the try-out; a friend at the ruin says one
  line.
- **What you can do**: put it back, as now.
- **What follows**: as now (trust, the mood, the journal); the gossip deed for a wish granted (proposal 2).
- **Harm**: none.
- **Files**: `CouncilDynamics.cs` (`Grant`), `Wishes/Kept.cs` (`TakeBack`, `MadeRight`), `ColonyLife/TryOuts.cs`,
  `Social/Together.cs`.

### 7. A bonded animal by its person in hard days (S to M)

- **Deepens**: the heart (strained 3% to 36% of the time) and the colony's animals.
- **On the map**: a colonist's own bonded animal goes to them, whatever its temper, when the heart is strained or worn,
  or when they lie in a sickbed. It stays at their side a while and lies by the bed at night, using the existing
  `Comfort` and `FootOfBed` scenes (`AnimalScenes.cs:30-50`). Animal Traits System's temper, read by name, changes how
  often: a cuddly cat (`AnimalTrait_CatCuddly`) or a good dog (`AnimalTrait_DogGoodBoy`) comes more often, an aloof cat
  (`AnimalTrait_CatAloof`) less.
- **Who reacts**: the colonist says one line to the animal; others see it.
- **What you can do**: keep the animal near (the game's own zones).
- **What follows**: the comfort eases the heart a little, as the herdmaster's rounds do (`Ease(..., StrainRelief.Friends)`,
  `AnimalHerdmaster.cs:83`). The gentle temper's nuzzle for anyone low eases a little too, where today it eases nothing
  (`AnimalTempers.cs:462-500`). The animal's card notes it.
- **Harm**: none.
- **Files**: `Animals/AnimalScenes.cs`, `Animals/AnimalTempers.cs` (`Gentle`), `Interplay/Interplay.cs` (`Ease`, `:154`).

### 8. The Story tab and the About window, designed (M)

- **Deepens**: the windows where a life is read, which the player opens whenever they look at someone.
- **On the window**: the sections keep their order and text, but each one gets the forms the "Looks matter" rule asks
  for, using UiKit's tokens:
  - Wishes: each wish with the icon of the thing wished for, with UiKit's chips (`UiKitPlanning.Chips` take a
    `ThingDef`), and a pill for where it stands (waiting, promised, granted, lapsed).
  - The life goal: a bar for how far along it is, and the skill's icon.
  - The personal story: a timeline with a dot per chapter and day, like the region's times strip (`TimesStrip`).
  - People close and lost: their portraits, small, with the tie as a pill.
  - Dreams: the quote with the kind's own small sign (a moth, a wisp).
  - Quirks and traits: pills.

  The About window (`PortraitAboutWindow`) takes the same chips and pills for its life lines. A preview image is made
  first, as for the weather tab, so the player can see it before it is built (question 5).
- **Who reacts / what follows**: the window only shows what is there.
- **Harm**: none.
- **Files**: `UI/ITab_Pawn_Story.cs` (`Build`, `:401-558`; a section's lines become rows that can hold an icon, a pill or
  a bar), `UI/StoryGlance.cs`, `UI/Faces/PortraitAboutWindow.cs`, `UI/Faces/PortraitLifeMath.cs`, `UI/UiKit.cs`,
  `UI/UiKitPlanning.cs`, `UI/Region/TimesStrip.cs`.

### 9. On the way to a life goal (S to M)

- **Deepens**: life goals (about one per colonist a year). Reaching one is rich (`GoalRewards.cs:10-22`); the way there
  is only a line in the Story tab.
- **On the map**: halfway, the colonist is seen at the goal's work in their free time: a healer at the medicine shelf,
  a builder looking over the colony's walls, an elder watching the child they hope to see grown. They say one line
  about it to a friend nearby, once.
- **Who reacts**: a friend asks how it goes (one line each); a younger colonist with the same passion comes to watch,
  which the reached goal's "passing it on" already does at the end.
- **What you can do**: give them the work and the time (the game's own schedule).
- **What follows**: a journal line at the halfway point; the goal's bar in the Story tab (proposal 8).
- **Harm**: none.
- **Files**: `Aspirations/Aspirations.cs` (the progress check), `Aspirations/GoalRewards.cs`, `Social/Together.cs`.

### 10. A change noticed: a new trait or a name earned (S)

- **Deepens**: trait changes (`Persona/TraitChanges.cs`) and earned names (`Epithets/`). These are rare.
- **On the map**: today a trait change is a letter, a journal line and the chronicle (`TraitChanges.cs:1225-1236`). Now,
  the next time a friend of theirs meets them, the friend says one line that fits the change ("You have been calmer
  lately."), and the colonist answers. A name earned is used once by someone in a greeting.
- **Who reacts**: their friends and their rival.
- **What you can do**: nothing.
- **What follows**: as now.
- **Harm**: none.
- **Files**: `Persona/TraitChanges.cs` (`Tell`), `Epithets/NameRecords.cs`, `Social/Together.cs`, the lines in
  `Defs/FlavorPoolDefs`.

### 11. A friend among outsiders: what became of them (M)

- **Deepens**: the outsiders' book (`Outsiders/OutsiderBook.cs`), the friendships colonists make with visitors.
- **On the map**: when a friend among outsiders dies in a raid on the colony or is seen dead on the map, the colonist
  goes to the body or the grave and stands a moment (`QWPeople.Remembered`). When they die elsewhere, their people's
  next visitor says so in one line, and the colonist answers.
- **Who reacts**: the colonist; others who met the friend.
- **What you can do**: bury them, as now.
- **What follows**: a journal line; the pair is kept as "lost" in the Story tab's people, as the colony's own lost are
  (`CC_Story_Lost`), instead of being dropped 30 days later (`OutsiderBook.cs:469-470`). The list stays capped, so there
  is no new saved collection.
- **Harm**: none.
- **Files**: `Outsiders/OutsiderBook.cs`, `Outsiders/OutsiderTalk.cs`, `UI/ITab_Pawn_Story.cs`, `Integrations/QWPeople.cs`.

## 4. Mods that would help

These come first from the player's list (`docs/player-mods/mods.tsv`):

- **Interaction Bubbles** (`jaxe.bubbles`, active; 1.3 to 1.6): the moments' and social events' log lines already show
  over their heads (`SocialLog.Add`). Proposals 1, 2 and 4 use it as they are.
- **Melee Animation** (`co.uk.epicguru.meleeanimation`, active; 1.4 to 1.6): its duel moves would make a spar between
  colonists look like one (proposal 4). Its API has to be read before a soft hook; without it, the game's own melee.
- **Animal Traits System** (`luved.animaltraits`, active; 1.6, 1.7): its tempers, read by name, decide which bonded
  animals come to comfort (proposal 7).
- **Vanilla Brewing Expanded - Coffees and Teas** (`vanillaexpanded.vbrewecandt`, active; 1.5 to 1.7): the hot drink
  for the sick (proposal 5) and the giving day's cup (R1).
- **Therapy (Continued)** (`orion.therapy`, active; 1.6, 1.7): already counted for trait changes
  (`Rimfolk_TraitChanges_WaysOut.xml:406`). A session (`TherapyRelieved`) could also ease the heart, as a talk does. A
  small addition to proposal 7's file.
- **Vanilla Christmas Expanded** (`ve.vanillachristmasexpanded`, in the list but switched off; 1.5 to 1.7, Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3380695249): with it on, the giving day and the toy wish get
  their toys, gingerbread, eggnog and warm hats, which the code already names. Switching it on is the player's choice;
  it also brings its own winter festival.
- **Vanilla Food Variety Expanded** (`vanillaexpanded.vanillafoodvarietyexpanded`, in the list but switched off; 1.5 to
  1.7, https://steamcommunity.com/sharedfiles/filedetails/?id=3334272487): more sweets and drinks for the giving day if
  the player turns it on. It would need its defs checked against the catalogue first.

No new mod outside the list is needed for these proposals. Whether these are still kept up was not checked; there was
no web search.

## 5. Questions for the player

1. **Which comes first?**
   - The most often met: proposals 1 to 4 (contests played, life news passed on, dreams at night, social events
     played).
   - The rule fixes and the Story tab first (R1, R2, proposal 8).
   - The rule fixes with 1 to 4 in one round, the rest after.
   - Recommended: the rule fixes with 1 to 4 in one round, as these are met every day and the fixes are small.
2. **Blood in closeness: how much should it count?**
   - As one part of it, never alone, as for the vendetta and the guardian: a relative they dislike is not close, and
     "family set right" becomes making peace with those close to them.
   - Leave it: a relative is always close.
   - Not at all: only opinion, warmth and partners.
   - Recommended: as one part, never alone.
3. **Contests and sparring between colonists: may they hurt?**
   - Yes, rarely: a sprained wrist or a bruise at the harm budget's rate, shown with a message, as with the outsiders'
     sparring.
   - No hurt; the words are changed to match.
   - Recommended: yes, rarely, through the bout engine already used with outsiders.
4. **A bonded animal by its person: should it ease the heart?**
   - Yes, a little, as the herdmaster's rounds do; the gentle temper's nuzzle too.
   - Only shown, no effect.
   - Recommended: yes, a little.
5. **The Story tab's look**
   - Thing icons, pills, a goal bar and a story timeline, with a preview image first.
   - Only the thing icons on the wish and goal lines.
   - Leave it as it is.
   - Recommended: the full set, with a preview image first.
6. **A nightmare at night: may it wake the one beside them?**
   - Yes: a partner or a room-mate may wake and sit with them, losing some sleep.
   - No: the dreamer wakes alone.
   - Recommended: yes, for nightmares only.
