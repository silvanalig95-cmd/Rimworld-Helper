# Review of the colony's calendar and its faith (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", with the standing request for reviews: "testing whether everything works properly as intended,
whether it actually has also impacts on the game and it's not just flavor ... whether ... existing content ... can be just
further enhanced". The colony's own calendar and its faith had never been reviewed as a whole. The gods were reviewed in
`docs/review-gods.md` and their pace in `docs/review-gods-pace.md`; worship (`Gods/Worship/`) is the gods' side and was
read here only where it meets the calendar (a god's festival as a day on it, its eve's question).

Read: the calendar (`Calendar/`: the book of calendars, a day, coming round and keeping, customs, planting, partings, the
animals' days, the days lived through, the newer days watched for, merging two calendars, the calendar page and its dialog,
the dev actions, the arithmetic), the faith (`Faith/`: the core, the faith council and its evenings, crises, leanings, faith
among the people and its arithmetic, faith talk, the character page's section, the faiths page's buttons, role clothes and
its window and hooks), `Integrations/Customs.cs`, and where they meet the rest (the customs' tradition rule in
`Dilemmas/Dilemmas.cs`, the faith decree, the wish to learn a faith, the culture tab's faith section), with their defs and
words.

The fixes are kept by `Tools/Tests/ReviewCalendarFaithTests.cs`; their small rules are pure, in `CalendarMath`.

## The player's save

The newest save (Eastern Menistan, about 25 days in, year 5500) was read as untrusted data:

- **The calendar**: one colony, nine days: the founding day, the faith's holy day ("Al-Hakam's Party", kept once by an
  ideoligion evening on day 2), three gods' festivals still to come this year (days 40, 43, 47), the first harvest, the
  walls (85 sections), the midsummer bonfire as a custom kept once, and the first tea leaves. Nothing kept twice, no rest
  day left unrestored, no letter waiting.
- **Six colonists "away" since the first hour**: the calendar's watch for a caravan home (`awaySince`) held six of the
  player's faction with the game's first tick: Darrien, Riley, Anya, Raisa, Amelia and Ripley, the starting people not
  chosen, whom the game keeps as world pawns of the player's faction with nothing on their records. The calendar counted
  them as the colony's people (fix 4).
- **The faith**: five records. Yun's crisis of faith ("came close to dying", certainty 17 points less), the demands weighing
  on Yun and Myst (the ideoligion's dislike of diversity, 24 and 23 days running, never hard enough to shake them), three
  small leanings toward True Way (about 0.05 each, growing), no defiance, nothing waiting. One ideoligion evening was held,
  on day 2. Every reference in the records names an ideoligion the game still has.

## Fixed

1. **The founding day was never kept when the founding event didn't come** (`Calendar/CalendarKeeping.cs`,
   `WatchFoundingEvent`). With Rimfolk's events on, the calendar leaves the founding day to the founding event and waits
   three days for its answer. If the event didn't come in its days (its events off by group, a fight through them, a
   question waiting the whole time), the wait ran out and the day went by with no letter, no keeping and no word, every
   year. Now the calendar sends its own letter then, at a daytime hour with nothing hostile about and no day's letter
   waiting, for up to two more days (`CalendarMath.FoundingFallsBack`); past that the day is said to have gone by
   unmarked. The event's answer also counts from the three days before the calendar's own date (the event goes by the
   game's days, the calendar by the home's), not only the last day.
2. **"Keep it with the rite" counted the day kept without the rite** (`CalendarKeeping.cs`, `Resolve`, `RiteWaits`,
   `WatchRite`, `Notify_RiteHeld`; the hook on the game's rituals in `Epithets/NameRecords.cs`). The letter says "Holding
   the rite counts as keeping the day", but the answer counted the day kept at once (a step toward a tradition, the journals,
   the chronicle) and only told the player to start the rite. Now the day waits for the rite: held to its end at that home,
   today or tomorrow (`CalendarMath.RiteHours`), it keeps the day with the days kept with it, and says so; held already
   since the letter came, at once; not held by then, the day passes this year, and a tradition is broken as by any day let
   pass. The letter keeps the rite's load id so it is known when held. With the deeper game hooks off nothing hears of a
   rite held, so the day is kept on the council's word as before; likewise while another day already waits for a rite.
3. **A letter of a home no longer ours kept the seat's day of the same name** (`Calendar/ColonyCalendar.cs`, `ForLetter`).
   A day's letter still waiting when its home was lost (abandoned, handed over) was answered on the seat's calendar, which
   kept its own founding day, harvest day or first snow (a step toward a tradition) though it never came round there. Now a
   letter goes to its own colony's calendar while the book keeps it (it keeps nothing with no home), never the seat's.
4. **Those left behind at the start counted as the colony's people away** (`ColonyCalendar.cs`, `Ours`, `NeverCame`). The
   game keeps the starting people not chosen as world pawns of the player's faction. The calendar took them for colonists
   away from home since the first hour (six in the player's save), so one who ever came would have had a homecoming "after
   a long journey", and every nemesis' day and world event's day counted them among those who remember it, so it was never
   let go while they lived. Now someone off every map and caravan with nothing on their record of time as a colonist is
   none of the colony's people to the calendar; the six leave its watch at the next day's look.
5. **A god's festival kept together with another day lost its rite** (`CalendarKeeping.cs`, `KeepDay`, `KeptWith`). Days
   that come round within three days of each other are kept together, under one letter. A god's festival kept that way took
   its step toward a tradition but nothing of its own: no rite at the god's place, no offering, no visit, no midwinter's
   evening; let pass the same way, it was let pass in full (the god's neglect). Now it is kept as fully as on its own day.
   A festival whose eve the council answered (its rite only, or let pass) is no longer pulled into another day's keeping,
   and the eve's question isn't asked for a festival already kept this year (`Gods/Worship/WorshipCouncilMore.cs`,
   `FestivalTomorrow`).
6. **A festival's or a birthday's first year was missing from the coming list** (`CalendarKeeping.cs`, `ComingHere`,
   `Talk`; `ColonyCalendar.cs`, `MarkMissed`). The World page's list of what is coming, the talk the evening before and the
   word that a day went by unmarked left out a day in the year it was written down, though it comes round that year (the
   gods' festivals, written down at the start of the year for their days later on, and a long-serving colonist's first
   birthday on the calendar). Now each goes by the year the day last came round, as the coming round itself does.
7. **A death was remembered by blood** (`ColonyCalendar.cs`, `AddDeath`; CLAUDE.md, "The colony is the family"). Any
   relative, by blood or by marriage, counted as loving the dead whatever they felt, family left behind made the day weigh
   more, and family stood for the day first (and took its record of days kept). Now loved and closest go by closeness as for
   what the dead leave (`FamilyLifeMath.Closeness`: the opinion, the social web's warmth, a partner, a relative by blood one
   part among them; `CalendarMath.Loved` from 40, `CalendarMath.Closest` from 60): a cousin they couldn't stand isn't
   counted, a close friend is among the closest. The journal's [kin] lines fit the closest as they are.
8. **References saved to what the game let go of** (`Faith/FaithPeople.cs`, `Prune`; `Faith/FaithCouncilTracker.cs`). A
   colonist's defiance of the decree kept its ideoligion by reference after the game had let it go (the leanings were
   pruned, this was not), and the decree's ideoligion and an evening waiting (its ideoligion, speaker and altar) were saved as
   they were. Each is let go before saving now, so a load never looks for something gone.

## The words made true

- **An ideoligion evening and the wish to learn a faith** (`Faith/FaithEvenings.cs`, `Wishes/WishWorkers_Faith.cs`). Both
  moved certainty through the core alone, so a listener's character page and culture tab (which list "what moved their faith
  lately") never showed either, and their view about faith didn't keep in step as it does after a talk. Both go through faith
  among the people now: noted ("heard Yun speak for True Way at an ideoligion evening"), their view following, and the
  believers steadied the same way. The note's tooltip names the three.
- **A shrineshield is no altar** (`FaithEvenings.cs`, `IsAltar`). An evening of the colony's faith could be held at
  Vanilla Psycasts Expanded's shrineshield, a building that only carries the word "shrine". Now a name with "shield" is
  never an altar; the game's altars and ideograms, the nature shrines and Rimfolk's old shrine still are.

## The rules

- **Every age**: every way of keeping a day plays out in any age (the bonfire laid from wood if there is no campfire, the
  hunt for game on the map, the walk to the gate or the fields); the letters' and journals' lines are age-neutral, with the
  few older-sounding lines tagged by age where they are.
- **The gods are unseen**: the calendar names a god's festival by the god as the colony knows it, and its lines are what
  someone says or believes ("some say", "hopes {SUBJECT} will understand"); no day or faith text shows a god's favour or
  rules. The faith side never touches the gods.
- **The colony is the family**: fix 7. The wedding day the one left keeps on their own, the first child's day and a
  birthday are flavour; nothing else here goes by blood. A leaning's pull is half again from a lover or a relative, but on
  top of how much they like them (a disliked relative pulls nothing), so it is left.
- **Harm**: nothing in the calendar or the faith hurts anyone outside the shared budget; a crisis of faith takes certainty,
  never health. The games day's contests and the hunt's game that can turn are the harm review's (`Harm/`).
- **Plain, neutral text**: the new messages say what happens; the faiths' own texts keep their voice.

## Improvements

- **Quiet Wonders' effects** (`Calendar/QWDays.cs`). A sparkle over the one a gift is handed to on a day of gifts; a few
  round those in view when a day or one of the council's customs becomes a tradition; at the end of a good ideoligion
  evening, a soft glow at the altar it was held at (over the speaker without one, brighter for a fine evening) and a
  sparkle over each listener of another ideoligion it moved. Nothing showed at these moments before, so without Quiet
  Wonders, or with its setting off, nothing changes. Only in view, a handful at a time, by the names of `QWPMath`.

## Read and left

- **Kept twice or never**: a day comes round once a year by the year it last came round (`CalendarMath.Due`), its year
  spent before anything is asked; a day nobody is home for passes without blame; the days kept together spend their year
  with the letter; a day's letter of this colony holds back its next until answered; the first snow comes with the snow
  once a winter. A day after a load keeps its date, its rest hours and its waiting rite (all saved).
- **Customs**: asked only between nine and twenty, with nothing hostile on the map, within five days of their date, one a
  season; let pass before they are a tradition they leave the calendar and are a question again.
- **A crisis of faith**: at most one in twenty days for anyone; one waiting is let go after six days (the near-death one
  waits while they are down, then is let go); leanings stay between 0 and 1, six at most, an ideoligion gone draws nobody.
- **Role clothes**: the first draw of a role's clothes for the colony leaves out only what is out of reach, never the last
  (`RoleClothesMath.Kept`), the game's desperate draw and its editor's list whole; choosing other clothes uses the game's own
  pool and checks (`CanAddRequirement`, the overlap rule), as its editor does, and the game decides what the holder wears.
- **Customs.cs**: a leader whose ideoligion puts a ruler above the vote (Vanilla Ideology Expanded - Memes' aristocratic,
  royal and god-emperor memes, all active in the player's list) names the council. The memes' own authoritarian structure
  might belong too, but what it says couldn't be read from the catalogue, so it is left.
- **Passes**: the calendar's hour looks at its days (a few dozen) and the letters; its day once over everyone the game knows,
  by id, for all its looks together; the faith's day once over the colonists. Neither appears in the performance audit's
  costly list; the calendar page and the culture tab work their rows out once a second and twice a second.

## Not tried in the game

Nothing here was seen in a game: the founding day's own letter after the event didn't come, a day kept with the faith's
rite when the rite is held (and passing when it isn't), a lost home's letter, the six left behind leaving the watch, a
festival kept with another day getting its rite and offering, the coming list in a first year, a death's day by closeness,
the notes on the faith pages, and Quiet Wonders' sparkles and glow. Each is checked by the tests against the code and the
words.
