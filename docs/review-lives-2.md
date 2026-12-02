# Second review of the colonists' own lives (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", and the standing request for reviews: "regularly reviewing what you have already added to the
games ... testing whether everything works properly as intended, whether it actually has also impacts on the game and it's
not just flavor". The first review of the lives was `docs/review-lives.md` (0.327.0). Since then rounds 8, 9 and 11 added
stories, wishes, life goals, ambitions, moments, shared memories, quirks and dreams (`docs/content-round-8-lives.md`,
`content-round-9-people.md`, `content-round-11-people.md`), and other reviews changed the ground under them (the line for
Rimfolk's own good moods, 0.370.0; `Speech.Say` refusing sleepers, 0.362.0; closeness instead of blood, 0.358.0 to
0.365.0). This review reads the frames as a whole (what there is, by skill, passion, age, land, season and pay-off; what
is there twice; what can never come), how many of them one colonist carries at once and how often they come, and round
11's people (0.377.0, under no other review) piece by piece against the game's API, as the review of rounds 8 to 10 did.

Read: the eight frames' defs (`Defs/ArcDefs`, `WishDefs`, `AspirationDefs`, `AmbitionDefs`, `SocialEventDefs`,
`SharedMemoryDefs`, `QuirkDefs`, `DreamDefs`) and their trackers' choosing and gates (`CouncilGameComponent.cs`,
`CouncilDynamics.cs`, `Arcs/ArcTracker.cs`, `ArcMath.cs`, `Aspirations/Aspirations.cs`, `Ambitions/Ambitions.cs`,
`Dilemmas/Dilemmas.cs`' roles); `Arcs/Round11People.cs`, `Round11PeopleMath.cs` and round 11's lives, dreams and callers'
defs and words; where they lean on them, the play-out engine's making and giving (`PlayOut/OnMapThings.cs`,
`OnMapPlays.cs`), the planning helper's zones (`Building/Chains.cs`) and the soft ground's floor (`Happenings/Dangers.cs`).
The game's API was read from the reference assemblies (`krafs.rimworld.ref` 1.6.4871: `TrainableUtility`,
`Pawn_PlayerSettings`, `Command_SetPlantToGrow`, `PlantProperties`, `GenConstruct`, `InstallBlueprintUtility`,
`Pawn_GuestTracker`, `PlayLogEntry_Interaction`, `RecordDefOf`); method bodies are not in them, so what the game does inside
a method is from knowledge of it, said so where it matters. The player's newest save (Eastern Menistan, day 25) was read
for the colonists' standing with the council (how many wishes each has voiced).

The fixes and the coverage rules are kept by `Tools/Tests/ReviewLives2Tests.cs`.

## How it was measured

    python3 Tools/lives_coverage.py                    # the counts, the same piece twice, a trigger never true
    python3 Tools/lives_coverage.py --print table      # or seasons, lands, ages, eras, pays, dups, never, list FRAME
    python3 Tools/lives_coverage.py --write            # the measured part of this file, between its markers
    python3 Tools/lives_coverage.py --check            # exit 1 when a trigger can never be true or a retired piece can come

`Tools/lives_coverage.py` sits beside `Tools/lives_impact_audit.py` and uses its reading of the defs and the code (and that
audit's measure of what a wish, a life goal, a story and an ambition pay off). A piece's skill is read from its own fields
first (a life goal's skill, a passion asked for, a work type, an effect's or a goal's skill, a gate's record), then from the
skill its worker's code names (one or two), then from its words; its season from a field, its worker's code or its label
(bound to it) or from a line tagged for it; its land from its words or its worker's code; its age from its roles. A rough
reading, as the content rounds' own counts were, but the gaps are plain. The same piece twice is two of one frame with the
same worker asking the same of the same people (a life goal's every field and role, an XML wish's whole want, an
ambition's goals); nearly the same words is a pair of one frame whose label and description share half their words, read by
hand. A trigger that can never be true is checked against the frame's own gates: a story whose stages' least days are more
than its most, a gate that times out before it may open, a role's age nobody can be (or a child of 13 or more), a memory, a
condition or a spark that names nothing in the player's game (`docs/player-mods`, active rows), a skill level past 20, a
quirk with nothing to bring it, a child's dream or story whose wish or worker is for the grown.

## Counts

| Frame | All | Retired | Thinnest skills | Most |
|---|---|---|---|---|
| Personal stories | 68 | 0 | mining 1, cooking 2 | talk 13, animals 7 |
| Wishes | 158 | 1 | mining 4, fighting up close 7 | animals 23, growing 19 |
| Life goals | 129 | 1 | cooking 2, fighting up close 2, art 3, the hunt 3, mining 3 | growing 12, animals 10 |
| Ambitions | 82 | 1 | fighting up close 1, animals 2, mining 2 | building 18, cooking 10 |
| Moments between people | 153 | 0 | fighting up close 3, the hunt 4 | talk 32 |
| Shared memories | 57 | 0 | art 0, fighting up close 0 | doctoring 3, study 3 |
| Quirks | 84 | 0 | fighting up close 0, the hunt 1 | talk 9 |
| Dreams | 315 | 0 | fighting up close 3, the hunt 7 | building 55 (their words), growing 44 |

Before this review the measure found 11 groups of "the same" life goals by worker and target: nine of them goals in steps
(three and five friends; one, three and five more years; a teen's work and a grown-up's mastery; a crack shot and ready
hands), read by hand and kept, and the measure now counts a goal's amount, level, age and roles; one a true duplicate,
retired (2, below); and art worth remembering beside something that outlasts me, steps of 15 and 10 in other words, kept, 3 triggers naming a memory the game doesn't have, and 160 pairs of "nearly the same words",
almost all dreams compared by their names (the measure now reads their lines: 5 pairs, read and kept). After: none the same,
none that can never be true, five pairs of near words read and kept (the magic and might classes' pairs are one each per
class; a colony growing and a new colony growing; a child's lessons and a grown-up's; a disaster and a close call).

## Retired in place

A retired piece keeps its def, so an old save's open wish, held goal or ambition under way loads and goes on; it has weight
0, and every frame now skips a piece of weight 0 where it chooses (the wish roll and a kind colonist's ask for another,
the wishes that come up after something happened, a dream's wish, a life goal chosen or sparked, the meeting's pitches).
Without the skip a piece of weight 0 would still be weighed in, and the game's weighted pick fails when nothing else is left
to choose (a goal sparked when only it is sparked, the meeting's last pitch). The list is `Tools/lives_coverage_retired.txt`.

1. **Cloth and hides in store** (`Rimfolk_LivR7_Wish_Cloth`, added by the first review): the same wish as cloth put by for
   mending (`Rimfolk_Wish_Mending`, the fourth round of people): someone who makes and mends the colony's clothes wants
   textiles of any source in store before the cold, one 200, the other 80. The older one stays.
2. **Someone people listen to** (`Rimfolk_R9P_Asp_Listened`, round 9): the same life goal as a voice people follow
   (`Council_Asp2_Orator`): a passion for talk, the skill worker on Social, "become someone people (stop and) listen to",
   and its deed in the very same words on the Story tab ("became someone people listen to"). Its spark, a song by the fire,
   now sparks the goal that stays.
3. **Busy benches** (`Rimfolk_R9P_Amb_BusyBenches`, round 9): the same ambition as the makers' month
   (`Rimfolk_R4L_Amb_MakersMonth`): the colony's things crafted in thirty days, sixty against forty, the same proposer, a
   gathering for the makers at the end.

## Fixed

Most serious first.

1. **The kitchen bed could be laid for a crop nobody can sow** (`Rimfolk_R11P_Arc_KitchenGarden`, `R11PLives.Crop`; and the
   growers' new field, `R11PEffect_NewField`). The crop was any food crop sown in the ground whose research was done; the
   game lets a growing zone be set only to what `Command_SetPlantToGrow.IsPlantAvailable` allows (a crop sown only where
   it grows wild, one only for permanent darkness), and some of the player's mods' crops need poisoned ground, die in the
   light or grow only in caves. Such a bed was laid out and never sown: the story waited twelve days and fizzled, the
   field stood empty. The crop is now one the game lets a zone be set to here, and none of those
   (`R11PMath.CropAllowed`).
2. **The hound could be given a master it doesn't follow** (`Rimfolk_R11P_Arc_Hound`, `R11PEffect_Hound`). The hunter was
   made the animal's master whatever their handling: the game only has an animal respect and follow a master who could be
   one by its own rule (`TrainableUtility.CanBeMaster`: their Animals skill at least the animal's handling skill, handling
   not ruled out for them), and its master dropdown offers no one else. A hunter with Animals 2 and a wolf became its
   master on paper, set "follow on fieldwork", and the wolf never went out with them. The hunter must now be one the
   animal can take as its master, and is made so only then.
3. **Talked round counted chats with any prisoner** (`Rimfolk_R11P_Arc_TalkedRound`). The first stage waited for the
   warden's record of prisoners chatted with to grow by two, which counts every prisoner; with two held, two visits to the
   other one took three tenths off this one's resistance, and the words said "the first visits found what to say". It now
   waits for two of the game's warden's chats between these two (wearing down resistance or a try to recruit) in the play
   log, read as they come (`R11PMath.WardenChat`, `ChatsKey`); a log with none of theirs falls back on the record grown
   by two while this prisoner's last visitor was the warden.
4. **The path to the fields could never be met on wet ground** (`Rimfolk_R11P_Wish_Path`). It named every bare cell of the
   way and the soft ground's floor, stone first: stone takes no footing on mud, marsh or soft sand, and only one cell had to
   take it for the wish to be voiced, so a way half over mud could never be four fifths laid; promised, it ran out against
   the council. The floor is now the one that lies on most of the way by the ground's own footing (wood or a mod's light
   floor where stone won't go), stone first among those, then the cheapest (`R11PMath.PathFloorScore`), and the wish names
   only the cells it will lie on, enough of them to be worth it.
5. **The gift was left in the stores** (`Rimfolk_R11P_Wish_Gift`). The piece was made and carried over, set down at the
   friend's feet, and the colony's haulers took it to the stockpile: the friend's room, the one with no art the wish was
   about, stayed bare. Met, the piece is now planned for the friend's own room (an install blueprint, set up by the colony's
   own people; a message says so); and the wish is met only once the piece is out of the hand-over (the play-out keeps it
   forbidden until then).
6. **A newcomer could be sent for by every old hand at once** (`Rimfolk_R11P_Wish_ShowRound`). Each old hand who talks well
   could voice an hour with the same newcomer in their first six days, and each promised hour walked over to them. A
   newcomer already the one an open wish is about is now left until it is settled.
7. **A second seat could be started while the first went up** (`Rimfolk_R11P_Arc_Seat`). The colony's seat outside counted
   one built or planned, not one being built (a frame), so another builder's story could begin and mark a second. One going
   up counts now.
8. **Three trigger names the game doesn't have.** Something new to do for fun (`Council_Wish_RecreationVariety`) came up
   after a memory `CabinFever` that exists in neither the game nor the player's mods, so it never came up that way; it now
   comes up with the game's cooped-up mood (`NeedOutdoors`) or the council's own cabin fever (`Council_DlmS_CabinFever`).
   Two moments waited on a friend's death by `MyFriendDied` beside the game's own memories (a dead name, dropped; the
   others still bring them).

## How many at once, and how often

What one colonist carries, by the frames' own gates (read in the code):

| Frame | At once | Spacing | How often |
|---|---|---|---|
| Wishes | one of their own (the roll, the wishes after something happened, a dream's, envy, a vow's and the meeting's all check it); petitions they join besides | the colony's cap (5 open, one more for those after something happened or a dream), a colonist's 1.5 days between wishes after something happened, each wish's own cooldown | a colony of six: 0.50 a day (the storyteller review measured 0.47), 30 to 40 a year, so 5 to 7 a colonist-year, one about every 9 to 12 days each (balance simulator, this code) |
| Personal stories | one as its colonist; as the other in someone's, half as likely while in one | ten days after their last ended; the colony's gap and budget | 4 a year for six at the default, 2 at once (`ArcMath`): about two thirds of one a colonist-year |
| Life goals | one | three days in the colony first, twenty days after one reached | about one a colonist-year (the first review) |
| Ambitions | the colony's | the meeting's three pitches, one taken | one every fifteen days |

In the player's save (day 25, five colonists) the two who came first had voiced four and two wishes, the first to join two,
the two who came last none: the busiest about one every six days while the colony was two or three people, as the roll
shares the wishes among who is there. Nobody carried a wish, a story and a goal at once. So the frames' own gaps hold, and
no frame was spaced further; the balance report stays in its targets (a run of this code: well run +5.1, average +2.1,
neglectful -7.6, +12 or more 8%, the neglected day off 0.84; `docs/balance-report.md` not rewritten, no mood changed). The
one place a colonist was asked too much was the newcomer of round 11 (fixed, 6).

## Round 11's people, piece by piece

What its authors listed as not tried, read against the game's API:

- **The kitchen bed's place and crop.** Its place: the door of the kitchen's room to the outside nearest the stove, else the
  colony's door to the outside nearest it, the bed growing out from the cell outside over good natural ground within
  sixteen cells (not roofed, no zone, no building, a place the crop can grow and the colony can reach). Sound; the zone can
  come out in two or three pieces where a wall or a path of poor ground cuts across, which the game's zones allow. Its crop:
  fixed (1).
- **Which animals learn Release and follow on a hunt.** Release is offered where the game would offer it
  (`Pawn_TrainingTracker.CanAssignToTrain`, its size and intelligence; Obedience is set wanted with it). Follow on fieldwork
  takes an animal out with a master whose work is tagged fieldwork, which the game's hunting is, and only a master it
  respects: fixed (2). The last stage counts the hunter's two kills (the game's record), not that the animal was there.
- **Which seat.** Anything sittable the colony can build from the build menu, never a throne, a kneeling cushion, a sauna's
  bench, a pew or a toilet, small (three cells at most), a bench by its name first, then the cheapest; placed facing south
  where the play-outs' open spot is, the game's own placing check. A seat going up now counts (7).
- **The warden's chats per person.** Fixed (3).
- **The path's floor and cost.** Fixed (4): the cost is the floor's own (all of it in store before it is voiced).
- **The carving handed over.** The play-out makes it at the bench (its quality from their hand, their name on it: the
  game's `CompArt.JustCreatedBy`) and carries it over; now set in the friend's room (5).
- **The woodcarver and the stonemason.** The woodcarver's carving is made by the visitor (their skill, their name) from the
  logs paid and fetched from beside them; the stonemason's blocks are the butcher products of the land's first rock's chunk
  (the game's stonecutting), a mod's rocks too, granite's where none. Sound.
- **Nothing left behind, nothing stalls.** Every story's stages time out before its most days and fizzle with words of their
  own; the bed, the seat's plan and the prisoner gone end them; every wish lapses or is let go when its thing is gone (the
  wild fruit eaten by the deer, the newcomer gone); the hound's training and following are the game's own settings, left as
  set.

## Gaps for a later round

From the tables below:

- **Skills.** Fighting up close is the thinnest everywhere (one ambition, two life goals, three moments, three dreams, no
  quirk or shared memory); the hunt next (one quirk, three life goals, three ambitions). Mining has one story and two
  ambitions; cooking two stories and two life goals; art no shared memory and three life goals.
- **Lands.** Almost nothing reads the land outside the dreams: no story, life goal, ambition or quirk of the coast, the lakes
  and rivers, the desert, the jungle or the cold lands (one story and two goals of the hills). The player's own land, a hot
  jungle, has none at all.
- **Seasons.** Stories bound to a season: spring 3, summer 1, autumn 2, winter 2. Wishes lean to winter (16 bound, 66 with
  winter lines) against spring 4 and summer 7.
- **Ages.** The old have one story, no wish and one ambition of their own; the young (teens) no wish and no moment; shared
  memories and ambitions none for children.
- **The colony's age in the lines.** Quirks and dreams are written for the tribal and the spacer age and hardly the medieval
  (quirks 1, dreams 3) or the industrial (quirks 1, dreams 1); shared memories carry no age's lines at all.

## Checked and found sound

- Every frame's choosing skips what can't be (a role, beliefs, the colony's own cap) and every pick has something to weigh.
- Every memory, spark and condition a trigger waits on is in the player's game; every story can reach its end within its
  most days; every quirk has a way in.
- Round 11's memories are practice instead of mood or a mood of 2 for three days; nothing reads kin; nobody is hurt; no god.
- Quiet Wonders: nothing new shows on the map from this review but the game's own install blueprint and the message; the
  round's dust and sparkles are as built.

## Not tried in the game

None of it ran in the game; every check and test passed. Worth watching: a kitchen bed with a mod's crop list (Vanilla
Plants Expanded, Vanilla Cooking Expanded), a hunter too unskilled to master a big animal (no story now), the talked-round
story with two prisoners held, a path over mud (a wooden floor named), the carving's install blueprint in the friend's room
and its setting up, a second old hand's newcomer wish held back, a seat's frame with a second builder about.

## Mods that would help

From `docs/player-mods`, subscribed and not enabled: **Medieval Total Rim: Animals**
(https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; 1.6 and 1.7, needs its Core) for hunting dogs the
hound story would take without a change; **Outland - Furniture & Decor**
(https://steamcommunity.com/sharedfiles/filedetails/?id=2897435739; to 1.7) for a bench for the seat outside. Both named by
round 11 already; nothing new is needed for this review's fixes.

<!-- lives_coverage: begin -->

Measured by `python3 Tools/lives_coverage.py --write` (this part between the markers is rewritten each run; the
review's own notes are outside them). A piece counts once under each skill, season, land, age and pay-off it has;
retired pieces (`Tools/lives_coverage_retired.txt`) are left out.

### By skill

| Frame | All | growing | cooking | mining | building | crafting | art | doctoring | talk | study | shooting and the hunt | fighting up close | animals |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Personal stories | 73 | 3 | 4 | 2 | 4 | 4 | 4 | 4 | 13 | 4 | 6 | 4 | 7 |
| Wishes | 165 | 19 | 16 | 5 | 17 | 8 | 9 | 9 | 13 | 11 | 12 | 9 | 23 |
| Life goals | 133 | 13 | 3 | 3 | 4 | 5 | 3 | 7 | 5 | 9 | 5 | 3 | 10 |
| Ambitions | 86 | 7 | 11 | 3 | 18 | 8 | 6 | 9 | 5 | 4 | 4 | 2 | 2 |
| Moments between people | 156 | 12 | 13 | 8 | 12 | 13 | 6 | 5 | 32 | 12 | 5 | 4 | 8 |
| Shared memories | 59 | 2 | 1 | 2 | 1 | 2 | 1 | 3 | 2 | 3 | 2 | 1 | 1 |
| Quirks | 86 | 2 | 3 | 5 | 2 | 3 | 2 | 3 | 9 | 3 | 2 | 1 | 3 |
| Dreams | 315 | 44 | 10 | 15 | 55 | 10 | 10 | 13 | 25 | 14 | 7 | 3 | 24 |

Read from the fields for 146 pieces, the worker's code for 80, the words for 402 (none for 445).

### Asking for a passion

Read from the fields only (a role's passion); the stories and wishes that ask for one do so in their workers' code.

| Frame | All | growing | cooking | mining | building | crafting | art | doctoring | talk | study | shooting and the hunt | fighting up close | animals |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Personal stories | 73 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Wishes | 165 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Life goals | 133 | 3 | 2 | 2 | 3 | 3 | 2 | 5 | 5 | 1 | 1 | 1 | 4 |
| Ambitions | 86 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Moments between people | 156 | 0 | 0 | 0 | 0 | 0 | 2 | 0 | 0 | 0 | 1 | 1 | 1 |
| Shared memories | 59 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Quirks | 86 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 1 | 0 | 0 | 1 |
| Dreams | 315 | 4 | 3 | 2 | 2 | 1 | 4 | 2 | 2 | 2 | 0 | 1 | 3 |

### By season (bound to it: a field, the worker's code or its label; a line tagged for it in brackets)

| Frame | All | spring | summer | autumn | winter |
|---|---|---|---|---|---|
| Personal stories | 73 | 3 (1) | 2 (5) | 3 (2) | 3 (9) |
| Wishes | 165 | 4 (10) | 7 (15) | 9 (5) | 17 (66) |
| Life goals | 133 | 0 (3) | 0 (1) | 0 (0) | 0 (7) |
| Ambitions | 86 | 0 (6) | 0 (1) | 0 (4) | 6 (10) |
| Moments between people | 156 | 2 (0) | 2 (1) | 0 (1) | 6 (0) |
| Shared memories | 59 | 1 (0) | 1 (0) | 0 (0) | 2 (0) |
| Quirks | 86 | 0 (0) | 0 (0) | 0 (0) | 2 (3) |
| Dreams | 315 | 9 (0) | 6 (1) | 5 (0) | 17 (19) |

### By land (its words, its worker's code, or a line told only on that land)

| Frame | All | the coast | lakes and rivers | mountains and hills | desert | jungle and forest | the cold lands | wet land |
|---|---|---|---|---|---|---|---|---|
| Personal stories | 73 | 1 | 0 | 3 | 1 | 1 | 1 | 0 |
| Wishes | 165 | 2 | 3 | 3 | 1 | 2 | 2 | 2 |
| Life goals | 133 | 0 | 0 | 2 | 1 | 2 | 1 | 2 |
| Ambitions | 86 | 0 | 0 | 2 | 0 | 1 | 0 | 1 |
| Moments between people | 156 | 0 | 1 | 0 | 1 | 0 | 0 | 1 |
| Shared memories | 59 | 0 | 0 | 0 | 0 | 0 | 0 | 1 |
| Quirks | 86 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Dreams | 315 | 3 | 19 | 24 | 3 | 2 | 1 | 4 |

### By age of the one it comes to, and the colony's age of its lines

| Frame | All | children | the young | grown | the old | lines tribal | lines medieval | lines industrial | lines spacer |
|---|---|---|---|---|---|---|---|---|---|
| Personal stories | 73 | 14 | 3 | 73 | 3 | 17 | 15 | 13 | 17 |
| Wishes | 165 | 2 | 2 | 163 | 3 | 40 | 24 | 19 | 37 |
| Life goals | 133 | 9 | 7 | 124 | 9 | 31 | 14 | 13 | 19 |
| Ambitions | 86 | 0 | 1 | 86 | 3 | 22 | 15 | 10 | 17 |
| Moments between people | 156 | 17 | 3 | 147 | 9 | 30 | 28 | 22 | 24 |
| Shared memories | 59 | 0 | 0 | 59 | 0 | 0 | 0 | 0 | 0 |
| Quirks | 86 | 27 | 0 | 84 | 1 | 17 | 3 | 3 | 6 |
| Dreams | 315 | 111 | 0 | 311 | 1 | 21 | 3 | 1 | 13 |

### What it pays off

A wish's own pay-off is the thing asked for (counted under a thing or a place only when it stays and is watched); a
life goal's is the skill it marks, or for a goal of the heart the inspiration and the toast every goal gives.

| Frame | All | practice or a skill | a thing or a place | people (ties, opinion) | needs and rest | trust and the colony's state | animals | research | health | a wish | a memory and words only |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Personal stories | 73 | 25 | 38 | 40 | 26 | 14 | 5 | 1 | 1 | 0 | 4 |
| Wishes | 165 | 12 | 69 | 0 | 5 | 4 | 0 | 0 | 2 | 0 | 81 |
| Life goals | 133 | 67 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 66 |
| Ambitions | 86 | 2 | 86 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Moments between people | 156 | 22 | 1 | 154 | 36 | 0 | 0 | 0 | 6 | 0 | 2 |
| Shared memories | 59 | 0 | 0 | 59 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Quirks | 86 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 23 | 0 | 63 |
| Dreams | 315 | 26 | 0 | 19 | 11 | 6 | 0 | 1 | 10 | 12 | 233 |

### Empty and crowded skills

- Personal stories: every skill has some; none with only one or two; most about talk (13), animals (7).
- Wishes: every skill has some; none with only one or two; most about animals (23), growing (19).
- Life goals: every skill has some; one or two about cooking, mining, art, fighting up close; most about growing (13), animals (10).
- Ambitions: every skill has some; one or two about fighting up close, animals; most about building (18), cooking (11).
- Moments between people: every skill has some; none with only one or two; most about talk (32), cooking (13).
- Shared memories: every skill has some; one or two about cooking, building, art, fighting up close, animals; most about doctoring (3), study (3).
- Quirks: every skill has some; one or two about growing, building, art, shooting and the hunt, fighting up close; most about talk (9), mining (5).
- Dreams: every skill has some; one or two about shooting and the hunt, fighting up close; most about building (55), growing (44).

### The same piece twice (0 groups)

None.

### Nearly the same words (5 pairs, read by hand)

- goals, 0.71: `Council_Asp_PM_MagicLevel` and `Council_Asp_PM_MightLevel`
- goals, 0.67: `Council_Asp_Grow` and `Rimfolk_Asp_NewHome`
- wishes, 0.58: `Council_Wish_ChildLessons` and `Council_Wish_Lessons`
- memories, 0.57: `Rimfolk_Mem_Disaster` and `Rimfolk_Mem_CloseCall`
- goals, 0.50: `Council_Asp_PM_MagicCraft` and `Council_Asp_PM_MightCraft`

### A trigger that can never be true (0)

None.

### Retired (3)

- `Rimfolk_LivR7_Wish_Cloth`: the same wish as cloth put by for mending (Rimfolk_Wish_Mending): a tailor wants textiles in store before the cold
- `Rimfolk_R9P_Amb_BusyBenches`: the same ambition as the makers' month (Rimfolk_R4L_Amb_MakersMonth), things crafted in a month at a higher count
- `Rimfolk_R9P_Asp_Listened`: the same life goal as a voice people follow (Council_Asp2_Orator), its deed in the same words; its spark moved there

<!-- lives_coverage: end -->
