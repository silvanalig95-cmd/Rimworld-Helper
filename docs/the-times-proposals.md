# The times: longer stretches with a direction (proposal, 6 December 2026; not built)

The player, 6 December 2026: "it feels like now at the moment we have also like so many events and stuff, which is cool,
and there's a lot of variety, but it's now also just kind of really random and all over the place a lot of the time,
which also has its appeal. But I want to kind of explore thinking about if we can also, without only then making it very
restrictive and repetitive, have some bigger picture storylines and developments and or where the directions where the
game could be going, right? So that there's maybe some kind of themes or sequences that can follow in terms of events,
what kind of events get chosen to while still having more or less randomness also, of course, included, and some chance
for any random event at all times, but to have maybe a bunch of kind of storylines or developments or sequences that
include several events, and not creating new ones, but looking at what we have and kind of connecting it, what would
make sense to follow after another, what's connected to each other. So and then maybe during one period or in one run or
save, it's maybe more God focused. In another one, it might be some war with another faction, or in one there might be
some space battle going on where there's a lot of stuff falling on the ground, meteors and drop pods and stuff. Just
ideas and directions we can take, so to say, the game across a longer period and more events."

Nothing here is built until the player picks from it (CLAUDE.md, "New ideas and requests go on the to-do list first").
No new events: only what Rimfolk, the game, the DLCs and the player's mods already have, connected.

## Where it stands (the survey of 6 December 2026)

- **How events are chosen.** 673 events carry Rimfolk's `HappeningExtension`; about 114 of them only come through a
  chain. The storyteller draws them from its everyday pool (and small fights from `ThreatSmall`). Their weight is
  `baseChance` times `HappeningTracker.StorytellerFactor`, which already multiplies in the event-weight setting,
  Rimfolk's share cap, the world situations (`WorldSituations.EventFactor`), decrees and the storyteller way's direction
  (`StoryDirection.HappeningFactor`). Rimfolk's own timer (`HappeningTracker.Hourly`, `Weight`) uses the same kind of
  factors. The game's own events are already reweighed in three places: good and bad (`EventSigns`), the world
  situations' 306 modifiers (`Patch_WS_IncidentChance`), and the away quests.
- **What already links events.** 10 story chains (at most two at once), 14 storylines of quest parts (one at a time),
  about 30 kinds of remembered follow-ups (the deserter found, the child who returns, the rematch, the pilgrims'
  return), return visits (11 trades that come back, banished colonists, grudges for prisoners who died), the world
  situations' follow-ups and aftermaths, the peoples' ties and grievances (raids come from the people with the most
  grievance), and the gods' will, temper and pace on every god's doing.
- **What already spans a long stretch.** Rise and Fall's 120-day arc (growth, omen, trouble, rebuilding; the trouble
  war, sickness, hunger, winter or the void) is nearly a theme already, but only under that storyteller way and hidden.
  Besides it: the running world situations (at most two, 8 to 20 days), the towns' fortunes, the peoples' ages and
  grievances, the gods' will, and the colony's deeds.
- **What is missing.** There is no subject on the events: `group` (visitors, nature, challenge, past, battle) and
  `leans` (beasts, finds, feasts, performers, arms) are too coarse, and a name scan finds only about 8 sky, 14 gods and
  16 war events among the random ones, though many more belong to those subjects. Nothing tells the player where the
  times are heading; the arc's phase shows only in dev mode.

## The proposals

### A. The frame (needed for any of the rest)

1. **A subject for every event.** One list giving each event its subjects (gods, war, the sky, hunger, sickness,
   beasts, trade, peoples, faith, the dead and the past, weather, the strange), and where it falls in a stretch:
   early (signs and rumours), the heart of it, or after. Built from what is there (`group`, `leans`, `callings`, the
   gods' list of the game's events by domain, the world situations' kinds) and checked by a tool like `event_coverage`.
   It covers Rimfolk's events, the game's and DLCs' (meteorites, ship chunks, drop pods, mech clusters, plagues, cold
   snaps) and the player's mods' events by name, softly.
2. **The times.** At any time the colony is in one stretch, sometimes none: a "time of" something, lasting about a
   season or two. It is chosen from what the world already holds, never from nothing: a world situation running
   near the colony, the people with the most grievance, the god whose will is strongest, a hard season, the towns'
   fortunes, Rise and Fall's trouble (taken out of that one way so every storyteller can have it). A quiet time with no
   theme comes between them now and then.
3. **A lean, not a rule.** During a time its events weigh more (about two to three times), the ones of its current
   stage most, through the three places that reach every event (`IncidentWorker.BaseChanceThisGame`, which already
   carries the good and bad weights; `StorytellerFactor` and `Weight`; `StoryDirection.Factor` for the systems on their
   own clock, the camps, the gods, the missions). Everything else stays possible at its usual weight, so about half of
   what comes still has nothing to do with the times. A setting: how strongly the times lean (off, light, usual, strong).
4. **Stages in order.** A time runs early, heart, after. Its early events come first (an odd light in the sky, rumours of
   war, a dream), then its heart (meteorites, the raids, the god's comings), then what follows (scavengers for the
   debris, refugees, a truce, the pilgrims). A stage moves on by days and by what has happened (a war's heart ends with a
   truce or a beaten people, not on a clock).
5. **One time leads to the next.** What a time leaves behind weighs on the next one: a war ends in rebuilding or
   hunger; a hard winter in sickness or pilgrims; the sky's debris in scavengers and raiders after the salvage; a gods'
   time in a festival year or a rival god's jealousy. So a save tells a run of times, each with a reason.
6. **What the colony does counts.** A colony that answers the gods, prays and builds their places gets more gods'
   times; one that fights and keeps grudges more war; one that trades more trade. A save grows its own character this
   way, while chance still turns it now and then. Optional: at the start, a lean for the whole run (the gods, war, the
   sky, hard lands, trade, or let it come), as part of the storyteller way.

### B. Times to make from what exists (examples, each only connecting events already there)

1. **A time of signs (the gods).** Omens and odd signs first; then the god's comings, gifts and harms, saints and
   prophets (the prophet chain), the festival; after: pilgrims, vows, a rival god's jealousy. Chosen by the god whose
   will is strongest. The player learns it only from what the colonists say and the keeper's book (the gods are unseen).
2. **War with a people.** Rumours, envoys and sellswords first; then that people's raids (the grievance already picks
   them), war bands camping near, peoples at war meeting on the map (NPC mind 5), bounty offers and hired guards; after:
   a truce or a peace feast, refugees, the dead's grudges, the feud chain.
3. **The sky falls.** Auroras, a comet's world situation and odd lights first; then meteorites, ship chunks, resource
   and refugee pods, drop pod raids, mech clusters where they are on; after: scavenger camps and traders coming for
   the salvage, raiders after it, the strange finds.
4. **Hard years.** A dry season or blight first; then scarcity, poor traders, beggars and desperate camps (their asks
   and thefts, NPC mind 4), a hungry people's raid; after: a good harvest year, the bought grain.
5. **Sickness.** A plague's world situation, sick visitors and travellers; then the game's plagues, healers asked for,
   the dead's god near; after: the mourning, the orphan raised, the cure-seekers.
6. **The beasts.** Herds, strange beasts and a beast heir; manhunters and hunters' camps; tamers; after: the furs'
   trade, the beast's lair.
7. **Plenty and trade.** Caravans, fairs, regulars, orders and commissions, markets, feasts and weddings between peoples.
8. **The peoples rise and fall.** A town grows or is ruined, a warlord's son, new hamlets, envoys and alliances, letters.
9. **The weather's year.** Cold snaps, heat waves, storms and hail (the weather already keeps such years), and what
   follows them on the land.
10. **The old powers and the void** (with Anomaly, or A RimWorld of Magic): the strange things together.
11. **A quiet time.** Fewer events, more of the colonists' own lives (personal stories, the council, building).

### C. How the player sees it (CLAUDE.md, "Looks matter"; "Answers play out on the map")

1. **In people's words.** The times are never a meter or a countdown. The colonists talk of them ("everyone says the war
   is coming", "the sky has been strange all season"), letters and traders bring the news, and the year letter names
   the times the colony went through.
2. **The Region window.** The World events header strip and History's strip show the current times as a pill with its
   icon (a faction's icon and colour for a war, the sky for falling things, a gods' time only as what people say), and
   History a small timeline of the times past, each with its events beneath it.
3. **The Chronicle.** The season summaries open with the times of that season.

### Open questions for the player

1. How long a time should last (a season, two, or as long as its story takes)?
2. How strong the lean by default: about half of events from the times, or less?
3. A lean chosen at the start of a save, grown from what the colony does, or both?
4. Which of the times in B first?

## Built: the subjects (A1, 6 December 2026, the player's go)

Every event now has its subjects and its stage, in `Defs/EventSubjectDefs/` (read by `EventSubjects.Of` in
`Source/ColonyCouncil/Story/Times/EventSubjects.cs`), split by source: Rimfolk's own by their group (visitors, nature,
challenge, past, battle, and the ailments), the game's and each DLC's, and the player's enabled mods' (the Vanilla
Expanded mods, the Alpha mods, A RimWorld of Magic, the others). Names only, so a name that is not loaded is never met.
`python3 Tools/subjects_check.py --check` checks it (every Rimfolk event and every incident of the game, the DLCs and
the enabled mods has a subject or is left out on purpose with a reason; subjects and stages from the lists; every name
exists; no name twice); without `--check` it prints the counts, `--list war` one subject's events, `--none` the ones
left out.

How the subjects were chosen: by what the event is about on the map, in the colony's eyes, starting from what was
there (the group, `leans`, `callings`, the gods' hands in `GodHandsMath.ByDef`, the world situations whose modifiers
raise or fire the event, its name and label), then each event's own text read. One subject for 573 events, two for 381.
Stages: a chain's or storyline's first part is early, its middle the heart, its ending after; a single event is early
when it is a sign or a first word (an aurora, a comet, the first snow, a war party's tribute, a drought's start, the
void's first stirrings), heart when it is the thing itself (a raid, a plague, meteorites, a cold snap), after when it
is what follows (the plague's survivors giving thanks, the mourners, the salvage buyers, a truce, the refugees), and
any otherwise.

| Subject | early | heart | after | any | all |
|---|---:|---:|---:|---:|---:|
| gods | 13 | 5 | 0 | 0 | 18 |
| faith | 3 | 6 | 4 | 31 | 44 |
| war | 18 | 61 | 35 | 34 | 148 |
| peoples | 19 | 36 | 56 | 190 | 301 |
| trade | 2 | 5 | 13 | 61 | 81 |
| sky | 12 | 48 | 4 | 15 | 79 |
| weather | 11 | 28 | 15 | 42 | 96 |
| land | 11 | 20 | 14 | 60 | 105 |
| beasts | 7 | 54 | 9 | 82 | 152 |
| hunger | 5 | 9 | 12 | 17 | 43 |
| sickness | 2 | 38 | 9 | 27 | 76 |
| past | 7 | 15 | 29 | 54 | 105 |
| strange | 15 | 47 | 0 | 25 | 87 |
| (events) | 81 | 247 | 123 | 503 | 954 |

| Source | events | with a subject | left without |
|---|---:|---:|---:|
| Rimfolk (673 with a `HappeningExtension`, 13 ailments) | 686 | 671 | 15 |
| the game | 56 | 53 | 3 |
| Royalty | 10 | 9 | 1 |
| Ideology | 7 | 6 | 1 |
| Biotech | 5 | 5 | 0 |
| Anomaly | 40 | 40 | 0 |
| Odyssey | 12 | 12 | 0 |
| the player's enabled mods (47 with incidents) | 164 | 158 | 6 |

What was unclear, and how it was settled:

- **Peoples is the widest subject** (301, a third), because visitors are the most common events and the list has no
  subject for visitors as such. A visitor whose visit is about something else has that subject only (a healer is
  sickness, pilgrims are faith, a tamer is beasts, a guild's commission is trade); peoples stays where the people
  itself is the point: envoys, feuds and truces between peoples, a town's asks and missions, a people's ways and ties,
  the regulars. The times may want a lighter lean for peoples, or a peoples' time picked by the people itself.
- **Strange** is the void, magic and the psychic (Anomaly's, A RimWorld of Magic's, the psychic drone, a dream bargain).
  The Lattice's tame mechs are a people's ways (peoples), not strange; a raid or a mech cluster is war (and sky for the
  cluster). A raid that comes by drop pods can't be told from its name, so `RaidEnemy` is war only; the times could
  read the raid's arrival if a sky time should take it.
- **Gods is the narrowest** (18). The gods mostly act through their own systems (their happenings and comings on the
  map), not through IncidentDefs. Tagged: the gods' own events, the dream storyline, and the signs people read as
  omens (aurora, eclipse, comet, the thrumbo, the anima tree and the gauranlen pod, the beast at dawn). The game's
  events that people read as one god's gift or harm are in `GodHandsMath.ByDef` with the god's name, which a god's
  time can use directly.
- **Left without a subject on purpose: 26.** The colonists' own lives at home (15 of Rimfolk's: a quarrel at supper, a
  hangover, washing day, a wish left waiting, and the like; and People Can Change's two, the night of Vanilla Social
  Interactions Expanded), which keep their usual weight in every time and are what a quiet time is made of; the game's
  random quest (its subject is the quest it picks); the four end-game quests (the ship, Royalty's, Ideology's, Vanilla
  Factions Expanded - Empire's); the short circuit and Rimatomics' transformer explosion (accidents of the wiring);
  Rimatomics' `notNothing`.
- **The mods' incidents are tagged by name and what is known of the mod**, since the catalogue holds no texts. A few are
  guesses worth a look: Go Explore's intercepted message (war, early), its ship core starting up (sky, strange) and its
  research request (peoples); Diplomatic Marriage Plus's alliance against a power (war, early).
- **Chains.** The survey counted about 114 events that only come through a chain; by a base chance of 0 it is 163 (the
  missions' and storylines' parts and the remembered follow-ups too), all tagged, with their stage in the chain.
- Hospitality's visitor group replaces the game's (the catalogue lists `VisitorGroup` as Hospitality's); it is in the
  game's list. The two retired events are tagged too (never drawn). The Gravship mod's space events are sky; they come
  only in orbit.

## Built: the showing (C, 7 December 2026)

The times are shown only in people's words and as pictures of what is going on, never as a meter or a countdown.
Preview: `docs/the-times-preview.png` (`python3 Tools/times_preview.py`).

1. **In people's words.**
   - The colonists talk of the time now, through `StateSpeech` (`Defs/FlavorPoolDefs/Rimfolk_Times_Say.xml`, 103 lines
     of one sentence each). Each time and each stage has its own lines, and the player's favourites (the weather's
     year, the old powers, the beasts, sickness) have ten or more. A time of signs is only what people say they saw or
     heard, never a god's name. The chance to speak of it is highest at the heart and lowest in a quiet time
     (`TimesShowMath.SayChance`).
   - The facts carry the time (`time:<key>`, `time:<key>:<stage>`, `time:theirs` when the speaker's own people is the
     war's, and `TIMEPEOPLE`), so visitors and traders bring the news (24 pieces in
     `Defs/OutsiderTalkDefs/Rimfolk_OutsiderTalks_Times.xml`) and the neighbours' letters mention it (24 asides).
   - The year letter names the times the colony went through that year and the one going on now.
   - A short message when a time begins and when it reaches its height, clickable when there is something to look at
     (the people's nearest town, a raging animal, someone sick, a strange thing). The after goes into the evening's
     news (since the stories below, a short message of its own with how it ended). All of this sits behind the setting
     "Say when a time begins" (on by default).
2. **The Region window.**
   - The World events strip and the History strip show the time now as a pill with its picture: the people's icon and
     colour for a war or a peoples' time, a weather glyph, the raging kind's own picture, the medicine for sickness,
     the star for signs. Its tooltip names what holds now (who is sick, what animals rage, which weather) and what came
     of it.
   - A click opens History's fold "The times": a track of the times kept, by the clock, with the seasons and years
     marked and each time's stages as segments (early lighter, the heart full, the after faded), and a card for each
     time with its span, its stages' days and a few of its events beneath (two a stage, six in all).
   - Each time keeps when its stages turned (`marks`), the events that came of it (`came`) and its picture; 24 times
     are kept. A time from before this has one undivided stretch.
3. **The Chronicle.** Each season that had a time opens with a heading row and that season's times as pills, by the
   stage they were in for most of it (the heart if it reached it). Since the stories below, every season has the heading.

Choices made while building, open to the player: the begin and height messages on by default; the after only in the
evening's news; a quiet time told too; the gods' book left as it is (the times of signs show only as what people say);
24 times kept; season headings only for seasons that had a time.

## Built: variants, storylines, sequences (7 December 2026)

The player: "Please work on enhancing the times also, with further variants/"storylines"/sequences added", and then: "The
times should also have kind of some thought behind them, why certain things happen, and I guess also in what sequence
and order". Each time now has causes (its variants), a storyline inside its stages, and leads to the next by what it was
and how it ended. Only events that already exist lean; the code is `Story/Times/TimesStoryMath.cs` (pure, tested),
`TimesCauses.cs` (what the save gives), `TimesSigns.cs` (the sign on the map) and the tracker; the data is the
`variants` and `follows` of `Defs/TimesDefs/Rimfolk_Times.xml`.

1. **Causes (38).** A cause says why the time came, and so which events lean and in what order: its own events at their
   stages (the first mad animal early, the packs at the heart), its subjects in place of the time's, its length (0.7 to
   1.4 of the time's own), when its turning point comes, what it names ({CAUSE}: a town, a trader's people, the great
   beast, the animal found dead) and its picture. It is chosen by its weight and its reasons, read from the save
   (`TimesCauses.Signals`): the land's temperature and rainfall; the game's own record of when each event last came (a
   blight, a fire, a flood, a mad animal, a comet, mechanoids, a ship chunk); a great beast on the land; the peoples'
   deeds of the last thirty days (the colony killed theirs, they raided it, it traded with them) and their town within
   twelve tiles; the region's world events by kind; towns rising or falling; the times before (after a war, after a hard
   time, a run of hard ones). A cause comes only when the reason its words claim holds (its `needs`, since the review
   of 0.449.0: no "Winter came early and hard" in summer, no "After the hard times" with none before; the quiet time and
   the restless dead claim none), and a time with no cause whose reason holds is its plain form; with its own reasons a
   cause is the likeliest of its time (tested). The turn and the ending count only the time's own dead (a war's by its
   people, the beasts' by wild animals, a sickness's of sickness, and so on; `TimesStoryMath.DeathFits`).
   - War: vengeance (the colony killed theirs), border (their town is near; smoke at the edge of the land), famine
     (they are hungry), warlord (a new leader wants a name).
   - Sickness: the cold months' fevers, the roads (traders from a sick town, named), bad water, the refugees (from a
     falling town, named), the sick herds (a dead animal at the edge of the land).
   - The beasts: madness (a dead animal), the starving winter (a dead grazer), the great beast (brush trampled flat in a
     line from the edge; it names the beast on the land, a thrumbo by default), driven out by fire or flood (ash and
     smoke).
   - The weather's year: the year without rain, the long rains, the long winter, the stormy season.
   - The old powers: what was dug up, the lights and the hum, the old machines, the restless dead (Anomaly's events).
   - Hard years: the failed harvest, the closed roads, the hard years after a war.
   - Signs: in the sky, shared dreams, in the land (only what people saw and believe, never a god).
   - The sky falls: the comet's stones, the wreck, the fight above the clouds.
   - Plenty: the good harvest, the open roads, a town's boom (named).
   - The peoples: a town rising, a town failing (both named), the season of envoys.
   - Quiet: a quiet time, a time to mend (after a run of hard times).
2. **The storyline.** The opening names the cause (the message, with the sign on the map to click; the words never claim
   a sign the map does not show: without a fit place the opening says only what people say). The turning point comes in
   the heart, with its cause's count of heart events (a day in at least) or after two fifths of its heart's cap; it reads
   what happened so far (`TimesStoryMath.TurnOutcome`: held, or hurt by a death, two sick, a beast raging on the land, a
   strange thing, the stores short, the signs unanswered) and is said with it. Once turned, the after's events come on a
   little sooner (the truce, the mourners, the salvage buyers). The ending reads what happened in all (`Ending`): a war
   ends in peace (a truce), beaten (that people beaten), stopped (the raids stopped and no one died) or a feud; sickness
   passed (no one died, fewer than two sick) or left scars; the beasts calmed, cost lives, or are still about (one still
   raging); the weather eased or did damage; the strange went quiet or left a mark; the hard years eased or the hunger
   lingers; the signs heeded or faded; the sky's salvage or its toll; trade did well or passed the colony by; the region
   settled or unsettled. Each beat is a short message (behind "Say when a time begins"), a Chronicle line, a row on the
   History card, the colonists' talk (`Rimfolk_Pool_SayTimesStories`, 155 lines) and the facts (`time:<key>:<cause>`,
   `time:<key>:turned`, `time:<key>:end:<ending>`, `TIMECAUSE`), and is kept with the time (variant, cause, turn, its
   tick, outcome, what it came of).
3. **One time to the next.** The follows can name a cause the next time takes and come only after a cause or an ending
   of this one, weighted, never forced (a followed cause is four times as likely; a followed time weighs more, and the
   others still come): a long winter to the starving winter's beasts or the fever season, a drought to the beasts the
   fire drove out or the failed harvest, the long rains to bad water; a hard year to a war over food, sick refugees or a
   failing town when the hunger lingered, to the good harvest when it eased; a war to the hard years after it, to a
   failing town or sick refugees after a feud, to open roads after peace; the sick herds to a failed harvest; madness to
   the sick herds; the great beast to signs in the land; the ruins to shared dreams, the lights to signs in the sky; the
   battle above to the old machines; a boom to a town rising, a rising town to a warlord, a failing one to closed roads.
   A run of hard times makes a quiet time likelier (a quarter after one, up to three fifths after four), and after two or
   more it is most often "a time to mend". The History track joins a time to the one it came of.
4. **The player's answers.** The four favourites lean further (`leanFar`; at light up to six times for their own
   events, seven usual, eight strong), so a narrow favourite reaches about a typical time's share, still never past the
   setting's share (measured in TimesTests: a narrow time at light 23% of a draw before, 33% now, a typical time 34%). The
   after has its own short message with its ending. Every Chronicle season has its heading row, with its times as pills
   where it had any.

The words of the stories are a trial of the flavour style (the player, 7 December 2026: "We can try a more creative one
as you normally do, but we might have to revert back to a more descriptive one instead if it still sounds weird and AI
generated"), kept in their own files so a plainer pass is easy: `Languages/English/Keyed/Rimfolk_Times_Stories.xml`,
`Defs/FlavorPoolDefs/Rimfolk_Times_Stories_Say.xml`, `Defs/OutsiderTalkDefs/Rimfolk_OutsiderTalks_Times_Stories.xml`.
A war's opening and height have a tribal and an industrial form (a spacer people's takes the industrial, a medieval
people's the plain one). Old saves load a time with no cause as the plain form.

## Mods

None needed: the times only connect events the player's list already has. Mods that add events by subject (the
player's list in `docs/player-mods/`) would be named in the subject list softly, by name.
