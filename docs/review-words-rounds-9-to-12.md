# Review: the words of content rounds 9 to 12 (2 December 2026)

Content rounds 9 to 12 added a great deal of text on one day, written by several hands. This review read all of it
together against the player's text rules (CLAUDE.md: "Plain, neutral text" with its plain part and its eight flavour
parts, "Every age", "Spoken bubble lines are one sentence", "Answers play out on the map; no countdowns in text", "Events and
answers show on the map as accurately as possible", "The gods are unseen") and the samples in `docs/text-style-samples.md`,
and fixed the words. No mechanic, defName, key name or Almanac keyword changed.

## What was read

Every text field of these files (about 2,760 lines in the rounds' own files, and the 233 openings round 12 added to 31
older files), each read in full:

- Round 9, the land and the world: `Rimfolk_Round9_Council_World.xml`, `Rimfolk_Round9_Events_World.xml` and its thoughts,
  `Rimfolk_Round9_Camps_World.xml`, `Rimfolk_Round9_World.xml` (world events), `Rimfolk_Round9_Gods.xml`, the keyed
  `Rimfolk_Round9_World.xml` (the gods' cards, messages, impact lines).
- Round 9, the people, minus the colonists' own lives: the callers (`Rimfolk_Round9_Visitors_Callers.xml`), encounters and
  missions.
- Round 10: the peoples' events (`Rimfolk_Round10_Peoples.xml`), the region's world events, the feasts' lines, the quests at
  home, the storylines and their missions, their keyed files.
- Round 11: the council's questions and events and their keyed file, the callers, the camps, world events, missions,
  encounters and their keyed file, the round 11 review's keys.
- Round 12: the gaps' ten questions, eight events and keyed file; the industrial and spacer openings added to the older
  questions (`git show 0bee9418`).

Left alone on purpose: the colonists' own lives (stories, wishes, life goals, ambitions, moments, shared memories, quirks,
dreams and the keyed `Rimfolk_Round9_People.xml` / `Rimfolk_Round11_People.xml`), which another piece is adding to now.

Doubtful answers were read against their workers (`Round12GapsEvents.cs`, `Round11Events.cs`, `Workers_Round2.cs`'s
`DilemmaEffect_PutBy`, `PlayOutEffects.cs`'s `DilemmaEffect_Visit`, the defs' work parties, `WorldSituationWorker.Sentences`).

## What was found, by kind

A line can count under two kinds.

| Kind | Lines changed |
|---|---|
| The industrial and spacer lines written as reports or memos ("A proposes X. B proposes Y.", "A reports", "B recommends", "Warden's report:"): the council's questions are a flavour part and the events a plain part, and in both these read as minutes rather than people | 33 |
| Varied repeated openings: "has come to the gate" (61 times in 23 pieces) and the world events' "The papers of {FACTION} report {NAME}" and "{FACTION} report {NAME}" | 40 |
| Words that promised what the code does not do (below) | 15 |
| Speech that did not sound like a person talking: the round 10 quests' and storylines' people never used a contraction ("I will send someone for it when it is done"), one question without its question mark | 18 |
| Old words in plain or electric-age text: physic, "has but", simples, ells, counsels, "drank too deep", "in drink", "in good ink", "as it ought" and "sits ill" in an industrial or spacer opening | 11 |
| A world event's ending naming its event twice ("The fever of the marsh fever of ...", "The fire of the great grass fire ...", "The wool of ... was a good year") | 6 |
| A man or a woman written into a line about someone the game picks freely (the herbalist "and her students", sawdust "in his beard", "the alewife ... She asks", "the reeve ... He asks") | 5 |
| A twist or riddle at the end of a plain line (a mood, a speaker's parting word, a shrug) | 6 |
| Typos and an age's thing out of its age ("so they need fell less", "thatch" in a high-tech line) | 2 |

135 lines changed in 21 files: the questions 23 (round 12 gaps 12, round 11 6, round 9 2, the older faith question's openings
3), the events 51 (round 12 17, round 10 peoples 19, round 11 7, round 9 8), world events 33 (round 11 20, round 10 7,
round 9 6), the quests' and storylines' speech 17, camps 3, missions 2, callers and encounters 3, the gods' words 1, a
mood 1, a message key 1.

Kept as written, after a look: the peoples' own sayings in their speakers' mouths ("Every door is a shrine to someone",
"The hum is not silence", "Nobody on a sickbed is anyone's enemy", "We were spared, and so we owe", "Nothing known should be
lost"; their faiths' words, `Defs/PeopleDefs`); the storylines' "will come within {DAYS}" arrivals (the Quests tab's own
time, allowed by HomeQuestsTests); the eggs' impact line "to hatch into {BIRD} in about {DAYS} days" (its code fills
`{DAYS}`; dropping it would leave a filled placeholder unused); the camps' frame ("asked {A_nameDef} for leave to camp
{PLACE}"), which every round's camps share.

### Samples

| Where | Before | After |
|---|---|---|
| Question, the neighbours ask for a pair (`Rimfolk_DlmR12G_HerdPair`, spacer) | The colony has {COUNT} {WORD}. The neighbouring settlement of {FACTION} has requested a pair. {A_nameDef} recommends a sale. {B_nameDef} recommends a gift, for the neighbours' goodwill. | The colony's {WORD} number {COUNT} now, and {FACTION}'s settlement has asked for a pair to breed from. {A_nameDef} says good stock has a price. {B_nameDef} would make it a gift, for the neighbours' goodwill. |
| Question, the prisoner in the cell (`Rimfolk_DlmR12G_PrisonerFever`, medieval) | ... and the colony has but {COUNT} doses of physic. | ... and the colony has only {COUNT} doses of medicine. |
| Message, the council's winter rule (`CC_R12G_PlainMealsSet`) | {N} orders for fine meals are paused until the thaw. | {N} orders for fine meals are paused at their benches. They stay paused until they are resumed. |
| Camp, naturalists (`Rimfolk_Camp_Naturalists`, medieval) | A herbalist of {FACTION} has come with her students ... {X_nameDef} told {A_nameDef} she has heard of strange plants ... and would see them before she dies | {X_nameDef}, a herbalist of {FACTION}, has come with students ... {X_nameDef} told {A_nameDef} {X_pronoun} has heard of strange plants ... and wants to see them while {X_pronoun} still can |
| Mood, torches on the walls (+1) | There are torches all along the walls tonight. Whatever is out there can see them too. | There are torches all along the walls tonight, so nothing will get close without being seen. |
| Event, the broken axle (`Rimfolk_Evt_R10P_BrokenAxle`) | ... and the league pays {COUNT} silver for good work and writes the colony into the Waystone Book in good ink. | ... and the league pays {COUNT} silver for good work and notes it in the Waystone Book. |
| World event, the fever season's hard ending | The fever of {NAME} has burned itself out, but ... | {NAME} has burned itself out, but ... (the line is capitalised by `WorldSituationWorker.Sentences`) |
| A deserter's searcher (`Rimfolk_Storyline_R10QDeserterHide`) | I am sorry, but {GIVER} must come home with us. | I'm sorry, but {GIVER} has to come home with us. |

### Where the words promised what the code does not do

All fixed by changing the words.

- `Defs/IncidentDefs/Rimfolk_Round12_EventsGaps.xml`, the council's winter rule, and `Languages/English/Keyed/
  Rimfolk_Round12_Gaps.xml` `CC_R12G_PlainMealsSet`: the answer and the message said the fine meals' orders are paused
  "until the thaw", but `DilemmaEffect_R12GPlainMeals` (`Round12GapsEvents.cs:593`) only sets `suspended` and nothing
  resumes them (its own impact line already said "until the player resumes them"). Now both say they stay paused until
  someone resumes them.
- `Rimfolk_Round12_EventsGaps.xml`, a dark door: "A walk round the walls at dusk ... walks round the walls" sent the
  colonist on a `DilemmaEffect_Visit` to the gate for an hour or two. Now "A watch at the gate at dusk ... goes out to the
  gate at dusk and keeps watch over the ground beyond for an hour or two".
- `Defs/IncidentDefs/Rimfolk_Round9_Events_World.xml`, the cold came early and drifted in: "Everyone to the fields", "The
  colony spent the day at the woodpile", "Everyone out with shovels" were work parties of four for three or four hours. Now
  "A party to the fields ... for a few hours", "A party to the woodpile", "A digging party".
- The same file's spacer lines named things the colony does not have: "the colony's motion lights went on over the fields"
  and "the perimeter sensors have picked up a {BEAST}". Now someone hears or sees them.
- `Rimfolk_Round12_EventsGaps.xml`, beer and drugs in the stores: on the coast the drink was said to be "brought in off the
  trading boats", whatever brought it. The claim is gone.

### Checks added

`Tools/Tests/ReviewWordsRounds9To12Tests.cs` (in `Program.cs`), so the rules stay kept:

- each age's lines in its own means in every kind of piece the rounds wrote, not only the council's questions
  (`Round12AgesTests` reads only those): nothing electric in a tribal, medieval or low-tech line, no old word or low-tech
  thing in an industrial, spacer or high-tech one;
- no old turn in an industrial or spacer line anywhere in the mod (the old-word list with "as it ought", "sits ill",
  "physic", "simples", "good ink" added);
- no old turns (physic, simples, ells, "in good ink", "sits ill", counsels) in the rounds' text;
- no he, she, her or beard in a line about a person the code names by placeholder;
- no line anywhere where both sides of a question "propose", "recommend", "suggest" or "request";
- no world event ending that names its event twice;
- the round 10 quests' and storylines' spoken lines one sentence of 90 characters at most, contracted as people talk;
- the winter rule's words and code agree, and the dusk watch's words say the gate its effect goes to.

The tools used as aids: `Tools/textcheck.py` (every rewritten line keeps its tags, placeholders and numbers: 0 errors),
`Tools/labelcheck.py`, and a scan of the rounds' text for old words, age words, pronouns, memo verbs, countdowns and
repeated 4- and 5-word runs.

## Left open

- Some event and question lines open a sentence with a pronoun placeholder ("{X_pronoun} asks for a place by the fire"),
  172 in these rounds and 473 in the mod; `textcheck.py` warns about it as it always has. World events are capitalised
  sentence by sentence (`WorldSituationWorker.Sentences`); whether a council letter shows "he asks" or "He asks" was not
  checked here.
- "If it does well here, it will become one of the land's own plants" (a plant from another land, let it grow) depends on
  the living land's newcomers, which this review did not follow.
- Not tried in the game: any of it (words only).
