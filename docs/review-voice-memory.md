# Review of the colony's voice and memory (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", with the standing request of 28 November 2026 for reviews: "regularly reviewing what you have
already added to the games ... testing whether everything works properly as intended, whether it actually has also
impacts on the game and it's not just flavor, whether ... existing content ... can be just further enhanced". What the
colonists say and how it shows, the journal and the record of the colony, the news, moods, dreams, quirks and the colony's
everyday flavour had never been reviewed as a whole. Wishes, goals and stories were reviewed in `docs/review-lives.md`, the
heart in `docs/review-heart-decrees-harm.md`; they were left alone here.

Read: how a line shows (`Immersion/Speech.cs`, `SpeechMath.cs`, `Social/Together.cs`), who speaks and when (the hourly
look in `Touches/VisualTouches.cs`, `Immersion/StateSpeech.cs`, `EventTouches.cs`, `HabitBubbles.cs`, `QuirkHabits.cs`,
`SmallHabits.cs`, `MoreHabits.cs`, `WeatherTalk.cs`, `TellingBees.cs`, `SickCup.cs`, `FirstPot.cs`, `GatheringTouches.cs`),
the lines themselves and their memory (`Flavor.cs`, `Tone.cs`, `LineMemory.cs`, `Text/`), the journal (`Journal.cs`,
`Lives/EverydayJournal.cs`), the chronicle and the annals (`Chronicle.cs`, `ChronicleMath.cs`, `Annals.cs`, `History.cs`),
the news (`Notify.cs`, the news panel's posting in `UI/News.cs`), moods (`Moods/`: the good life, small moments, a reward
instead of a mood, milestones), dreams (`Dreams/Dreams.cs` and the god's dreams in `Gods/Worship/GodDreams.cs`), quirks
(`Quirks/`) and colony life (`LifeVariety/`), with their defs (`Defs/DreamDefs`, `Defs/QuirkDefs`, the `Council_Pool_Say`,
`Bubble` and `Journal` pools) and their words.

The fixes are kept by `Tools/Tests/ReviewVoiceMemoryTests.cs`; the small rules behind them are pure, in
`Source/ColonyCouncil/Text/VoiceMath.cs`.

## The player's save

The newest save (Eastern Menistan, about 25 days in, five colonists) was read for real data, as untrusted data:

- **The journals**: 123 lines among the five (Yun 36, Myst 48, Cait 30, Gill 4, McCoy 5), 26 KB, well inside the sixty lines
  a journal keeps. No placeholder left unfilled, no line naming the dead or someone gone, nobody writing a line they had
  already written (the four "wrote up the book" lines differ by their count). Lines shared between writers ("Handed it to ...
  myself", "I've already talked three people round to ...") are each their own happening.
- **The dream book**: 18 dreams, each for the right dreamer and about someone alive; twelve "seen" keys.
- **The annals and the history**: the year's lists and the written years capped; the day samples capped at 120.
- **The play log**: 150 entries (the game's own size); Rimfolk's lines said by one person never go into it.
- **What was wrong** (below): a god's name dream that said "called a god"; "Wrote up 1 new entries ... at the wooden table
  (2x2) (good)" with the quality in its colour; "Cait looked out for me today: The newcomer's welcome."; Gill's two lines for
  the one name he was given; an errand to a terror bird that "got a look of surprise, then thanks"; and a world event's line
  in the history still reading "The timber rafts of {PLACE}".

## Fixed

Most serious first.

1. **Someone asleep or knocked out could say a line over their head** (`Immersion/Speech.cs`, `Say`). The one way the colony
   speaks asked only that the speaker was on the map; a line said to someone else asked that both were up and about
   (`Together.Can`), but a line said to nobody did not, and more than a hundred callers say one without asking themselves
   whether the speaker is awake (a guest greeted, a remark about a god's sign, a word at the hives, a shout at a camp). Now
   no line comes from a sleeper or someone out cold, unless the caller says the line is said in sleep: the sleep talker's
   mumble alone (`Immersion/HabitBubbles.cs`), and only while merely asleep (`CanBeAwake`), never knocked out by a wound or a
   fever.
2. **A god's name dream said "a god ... called a god"** (`Gods/Worship/GodDreams.cs`, `TryDream`). The dream in which a god
   the colony didn't know tells its name made its words first and taught the colony the name after, so {GOD} was the word for
   an unknown god: the save had "A god I had never heard of called a god came to me and said its own name three times." in
   Myst's journal, the dream book and the colony's book of the gods. Now the name is learned as the dream comes, so its words,
   its message and the book name the god. The gods are unseen still: the colony knows the name because the god said it
   (CLAUDE.md, "revealed itself").
3. **One happening had two lines in the journal** (`Journal.cs`, `WriteStandIn`; `Moods/RewardInstead.cs`). A memory that
   gives a journal line in place of a mood was written beside the line of the happening that gave it, in the same moment:
   Gill had "They've given me a name. I'm not sure it's a compliment." and "I've been Jailbird since breakfast. Too good a day
   to mind!" for one name. Now the memory's words are a stand-in: not written when the happening already has its line this
   moment, and given way to when the happening writes its line just after (the same moment, still the last line:
   `VoiceMath.StandInGivesWay`). A memory with no line of its own from anything else is written as before.
4. **Habit lines came in crowds** (`Immersion/HabitBubbles.cs`, `Hourly`). Each colonist with a habit in view could speak in the
   same hour's look, so a big colony saw a handful of bubbles at the top of the hour. Now at most two habit lines an hour on
   the map (`VoiceMath.HabitBubblesPerHour`); each colonist still at most one in six hours.
5. **The keeper's journal line** (`Gods/Among/KeeperAtWork.cs`, `Wrote`; `Languages/English/Keyed/Rimfolk_GodsAmong.xml`).
   "Wrote up 1 new entries in the colony's book of the gods at the wooden table (2x2) (good)", with the quality in Quality
   Colors' colour. Now one entry is written as one, and the table as a person writes it (`VoiceMath.PlainThing`: no size, no
   quality, no colour: "the wooden table").
6. **What happened came after a colon** (`Rimfolk_GodBetween.xml`, `CC_GodB_Journal_Kind`, `CC_GodB_Journal_Proud`). The game's
   grammar capitalises a name after a colon, so the journal read "Cait looked out for me today: The newcomer's welcome." Now
   "Cait looked out for me today. I'll remember the newcomer's welcome." and "I'm proud of myself over the visit to the god's
   place today."
7. **An animal thanked someone for an errand** (`PlayOut/PlayWords.cs`, `Tags`; `Rimfolk_PlayOut.xml`). A gift or errand
   carried to someone has a journal line "Handed it to {OTHER} myself, and got a look of surprise, then thanks.", picked for
   anyone it was for: Cait wrote it of Fiji, the terror bird the colony had named. Now an errand for a person is tagged
   [person] and the line asks for it.
8. **An old save's chronicle showed a town left open** (`Chronicle.cs`, `PlaceFilled`). A world event begun before 0.344.1 kept
   its name unfilled ("the timber rafts of {PLACE}"), and the history keeps its line as told, so the chronicle read "The timber
   rafts of {PLACE}: ...". Now a line with its town still open is shown with the town the line is about, when the history knows
   it. New world events were already filled since 0.344.1.
9. **A habit passed by blood alone** (`Quirks/QuirkPassing.cs`, `BondOf`). Habits pass between people close to each other; a
   relative by blood was a bond of its own, half again a friend's chance and with no opinion asked, so a cousin they couldn't
   stand passed on what a friend had to be close to pass: a mechanic tied to blood, against the player's rule (below). Now a
   relative passes a habit only as close as a good friend would (a friendship the social web knows, or an opinion of 60). A
   child still picks one up from the parent raising them, a student from a mentor, a partner from a partner.
10. **Two lines that said too little.** The surgeon's line "Went to see {OTHER} after. I didn't know what to say." says after
   what now ("after the operation went wrong"); the Pokémon life goal's "It took a hit for me in that fight." says it was
   their Pokémon (Myst's journal had it with nothing to say what "it" was).

## The words made true

- **Dreams of their own work** (`Defs/DreamDefs/Rimfolk_Dreams_OwnDays.xml`). The six dreams of a passion (the rows, a dish,
  the seam, a raised roof, the answer, a shape) said "Had an idea in my sleep. Writing it down.", "I'll try closer planting on
  the south side.", "I dreamt a better way to lay out the rooms." and gave nothing but the mood. Each now gives a little
  practice in its own skill (150 experience, as the habit dreams give), so they are always written in the journal as dreams
  that do something are.

The other dreams whose words say they taught, inspired or steeled their dreamer were read against their effects and do it
(the skill dreams' practice, the spark's inspiration, the steeled dreams' hediff, the omens, the wishes, a tie that grows);
those that dream of an answer "gone on waking", or of a plan for the day ("I'm going to try the same cut today"), are left
as dreams. The quirks' journal lines all match their quirk
(81 read); the small moments' rows merge as their memory's stack allows, the oldest starting over rather than stacking past
it; milestones count in full.

## The rules

- **Spoken bubble lines are one sentence**: every new bubble line goes through `ImmersionTests`.
- **Every age**: the first fire's ember was let go "with a match"; now "from fresh kindling", in any age.
- **The gods are unseen**: the dreams' and journals' lines name a god only as the colony knows it (fix 2 makes the name
  dream name the god it reveals); nothing in this part shows a god's favour or workings.
- **The colony is the family**: a habit no longer passes by blood alone (fix 9); dreams about family, partners and the lost
  are flavour, and nothing else here goes by blood.
- **Speech through `Speech.Say` / `Together`**: every line in this part does, with the one exception of the small grey line
  saying what a memory gave instead of a mood (`RewardInstead.Show`), which isn't speech and floats as text.
- **Plain, neutral text**: the new lines say what happens, in a person's voice.

## Improvements

- **The thinnest pools** (`Rimfolk_Quirks_People4Bubbles.xml`, `Rimfolk_Immersion_Weather.xml`). The habit lines of seven
  quirks (tapping the roof, boots by the fire, boiled water, the first fire's ember, looking back down the road, the road
  song, indoors by dusk) had six or seven lines each, said by the same colonist every six hours or so for months: three more
  each. The journal's heat wave, cold snap and storm had seven lines: three more each.
- **Quiet Wonders' bees at the telling** (`Immersion/TellingBees.cs`, `Stir`). When the keeper tells the bees of a death or
  someone new, a few of Quiet Wonders' bees stir round the hive (in view, with its setting on). Nothing showed there but the
  word, so without Quiet Wonders nothing changes.
- **Quiet Wonders' snowflake in the first snow** (`Immersion/EventTouches.cs`, `Flakes`). The flake that catches on someone out
  in the first snow is its lit snowflake where it is on, the game's own after.

## Read and left

- **The journal's size**: sixty lines each, the journals of thirty of those gone kept; the everyday moments seen pruned
  after twenty-four days; the losses written about cleared past five hundred. Nothing grows without end
  (`Tools/save_estimate.py --strict`).
- **Line memory**: a pool keeps out a third of its lines (at most twelve), each speaker their last twenty and whatever their
  journal still holds, read back from the journal so a load forgets none.
- **The news**: forty pieces wait for the evening at most; past it the oldest go to the History tab.
- **Who may speak in the hourly look**: awake, not downed, drafted, in a break or at a gathering, able to talk, in view, once a
  day for the ambient lines; a line said to someone only while the two are together.
- **The chronicle** keeps nothing of its own: it is a view of the one history, which keeps its last sixty days whole and its
  milestones for good.

## Not tried in the game

Nothing here was seen in the game: a sleeper no longer greeting anyone, the sleep talker still mumbling, the two habit
lines an hour, a god's name dream with the name, a memory's stand-in giving way, the keeper's line, the bees and the
snowflake with Quiet Wonders on, and the old chronicle line with its town. Each is checked by the tests against the code
and the defs.
