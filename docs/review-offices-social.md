# Review of the offices, the colony's social life and character (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", with the standing request of 28 November 2026 for reviews: "regularly reviewing what you have
already added to the games ... testing whether everything works properly as intended, whether it actually has also
impacts on the game and it's not just flavor, whether ... existing content ... can be just further enhanced". The council's
seats and the colony's social life and character had never been reviewed as a whole. The colonists' own lives, wishes,
goals and stories were reviewed in `docs/review-lives.md`, the heart and the decrees in `docs/review-heart-decrees-harm.md`;
they were left alone here.

Read: the seats and their elections (`Source/ColonyCouncil/Offices/`: what holding a seat does, the hediffs it gives, the
yearly vote and the election on the map, the records a candidate runs on, the promise looked at halfway, the seat that
speaks in a question), the seats at their work (`Interplay/`: the speaker's hour, the quartermaster's count, the reeve's
walk, the marshal's dusk and his word after a fight, the physician's rounds, the herdmaster, the keeper of days, the
peacemaker, the chaplain, the warden of guests, the elders; the council's links to setbacks, stories and the world), the
council's everyday life (`CouncilLife/`: a holder who asks to step down and the deputy, two wishes and one pile of steel,
the night watch and the welcome, the three stories after the vote, sent away and worn thin), colony life (`ColonyLife/`:
a place for the group, things tried out, a wish talked up, an ambition kept, the first supper and the year read aloud, the
mod's aims), the colony's character (`Character/`: its ways, what its work made it, its one name), each person's persona
(`Persona/`: the marks, the persona's lean, the character page, the traits that come and go), the names the colony gives
(`Epithets/`), the social web and everything round it (`Social/`: bonds and chemistry, family, banishment, moving on, the
fights, the moments, the groups, the talk, the gossip) and secrets and vendettas (`Secrets/`), with their defs
(`Defs/OfficeDefs`, `Defs/HediffDefs/Council_Hediffs_Offices*.xml`, `Defs/EpithetDefs`, `Defs/SecretDefs`,
`Defs/ColonyTraitDefs`) and their words in `Languages/English/Keyed`.

The fixes are kept by `Tools/Tests/ReviewOfficesSocialTests.cs`.

## The player's save

The newest save (Eastern Menistan, about 25 days in, five colonists) was read for real data, as untrusted data:

- **The council**: Myst (Denis Voronin) the physician, Cait (Caitlin Stirr) the speaker, Yun (Fan Yun) the marshal, all three
  seated at the first election on the eighth day; a by-election for the quartermaster on the map, at its count (put off
  twice by the danger round it, the most it may be), with McCoy the only one standing, so a short ceremony.
- **The seats' marks**: each holder carries their own, and every one of the five carries "a steady marshal" and "a good
  physician", Gill too (a slave of the colony, one of its own); nobody outside the colony carries one.
- **Names**: Yun the Builder, Myst the Champion, Gill Jailbird (a dubious one, for the days he spent in cells before he
  stayed on); the colony's three founders written down.
- **Secrets**: Myst's relapse, out since the colony's first days (the council's answer: time off with Cait beside him); Cait's farm
  lost at cards, kept. Neither says the opposite of its owner (Myst no teetotaler, Cait no cook claiming otherwise).
- **Vendettas**: none; nobody of the colony has been lost.
- **References**: every pawn Rimfolk's saved parts name is in the save (nothing let go of and still named).

Nothing there was out of shape. The bugs below were found by reading the code; the save had not met them yet.

## Fixed

Most serious first.

1. **A seat's mark stayed on someone no longer the colony's** (`Offices/Offices.cs`, `SyncHediffs`, `TakeOffOthers`). Each
   council put its seats' hediffs on and took them off its own free colonists only, so a speaker arrested and held kept
   "speaker of the council" (social impact and negotiation), anyone arrested kept "a steady marshal" and "a good
   physician", and someone sent away who came back as a visitor still carried them. Now anyone on the maps or in caravans
   who isn't one of the colony's free people has none of the seats' marks, the holder's or the colony's (as the decrees'
   were fixed in `docs/review-heart-decrees-harm.md`).
2. **A holder carried off by another people, or asleep in a casket, kept the seat for good** (`Offices/Offices.cs`, `Daily`). The game keeps a
   kidnapped colonist, and one given as a hostage through its captivity (`Diplomacy/Hostages.cs`), of the colony's faction,
   so the seat's own check (alive, a colonist, not a prisoner) held: the seat stayed theirs, never by-elected, with its
   daily work and the colony's mark (the speaker's trust each day, the marshal's aim) going on in their name. Now the day's
   look also asks that they are still the colony's (`People.StillOurs`: never kidnapped, never let go by the world), so they
   step down like the departed, with the vacancy's word and a by-election. So does a holder laid down to sleep in a
   cryptosleep casket, who kept the seat for as long as they slept (years, perhaps), its daily work undone; one away on a
   caravan or at another of the colony's homes for a visit keeps it, as before.
3. **A relative by blood swore a vendetta whatever they felt** (`Secrets/Vendettas.cs`, `Close`; `Secrets/VendettaMath.cs`,
   `Swears`). Anyone related by blood to one killed or carried off swore vengeance on the killers and fought harder against
   them, and counted it as a loss that can change what they want from life, even a cousin who couldn't stand them: a
   mechanic tied to blood, against the player's rule (below). The vendetta's heir and the room left were chosen by
   closeness since 6 and 20 November; the swearing was missed. Now it is one rule: a partner, a friend the social web knows
   as one (a bond of 30 or more), or anyone as close as an opinion of 60 alone, a relative by blood one part of it (20, as
   for the heir).
4. **Any relation made someone the closest to speak at the grave** (`Secrets/Vendettas.cs`, `Snapshot`, `Eulogy`). The
   eulogy's speaker (the record toward the Mourner's name, the mood of giving it, the letter) was the fondest of the
   colony with 40 added for any relation at all, blood or in-law. Now they are chosen by the closeness the heir and the room
   left use (`Inheritance.Closeness`: a partner and a relative by blood each one part among the others).
5. **The peacemaker's day was skipped with most of the colony away** (`Offices/Offices.cs`, `Daily`). The council's day
   returned before the peacemaker's work when fewer than three were at home to vote (most of the colony on a caravan) or
   before the eighth day: rivalries didn't cool, though the seat's words say every day. Now the vote alone waits for those
   conditions; the peacemaker's day runs whatever the vote's.
6. **A secret could say the opposite of what everyone had seen of its owner** (`Secrets/Secrets.cs`, `SecretDef.Fits`;
   `Defs/SecretDefs/Council_Secrets.xml`, `Council_Secrets2.xml`). "Can't read" could go to the colony's best researcher,
   "someone else's cooking" to its cook, "a relapse" to a teetotaler, "afraid of the dark" to a night owl or an
   undergrounder. Now a secret can name skills it says they can't do (`unskilled`: never for someone at 6 or more or with a
   passion for it) and trait degrees it can't sit with (`notTraitDegree`), and the four are marked (Intellectual, Cooking,
   the teetotaler, the night owl and the undergrounder). A secret already given keeps its story.
7. **A secret's people let go by the world were kept by reference** (`Secrets/Secrets.cs`, `Secret.ExposeData`). A secret
   keeps its owner, knowers and the rest after they leave the colony; once the game lets one go (someone banished, never
   seen again), the save may hold a reference the game can't find on loading. Now those let go are left out when saving,
   as the council's other records already do (the one sent away, a deputy, the record keeper), and a secret left with no
   owner is let go on the day's look.
8. **The marshal's word after a fight didn't ask that he was still the marshal** (`Interplay/Interplay_Offices.cs`,
   `MarshalWalks`). The word comes up to half a day after the fight; every other seat's word asks that its holder still
   holds the seat. Now this one does too.

## The words made true

- **The warden of guests' hour at the camp's fire** (`Interplay/Interplay_Offices2.cs`, `WardenHour`, `WardenSat`;
  `Interplay/Interplay_Seats.cs`, `SeatWorkOver`; `Offices/SeatMath.cs`). The seat's words, its card and the Almanac say the
  warden "spends an hour each day at the fire of any camp on the colony's land"; what happened was a word with one of the
  campers when the two met (or the warden walking over for it), over in a moment, and the news spoke of eating with them
  and hearing them out. Now, with "Answers play out on the map", it is a seat's own visit as the speaker's hour is (never one
  of the colony's gatherings, let go quietly if it can't happen): the warden walks over in the day's hours and sits an hour
  by that camp's fire (the camp's own visit counts the evening and the warmth on arrival); when it is over the camp's
  tension eases by 4 and the news line is its outcome. Begun, it is told as a seat's work is (`PlayOut/PlayOutTracker.cs`,
  one line: a flavour message, not a notable one). With the setting off, the word as before. Dev mode: "Council seats: the
  warden of guests' hour at the camp's fire, now".
- **The herdmaster's mark** (`Defs/HediffDefs/Council_Hediffs_Offices2.xml`). It said "milk, wool and eggs come a little more
  freely"; the game's gatherers' yield counts milk and wool, and eggs are laid, never gathered. It says milk and wool now,
  as the seat's own card always did.

Every other seat was read against its card and the Almanac's table, and each does what it says: the speaker's daily trust
(`CouncilDynamics`), the marshal's drills at half again (`Decrees.cs`, `Harm/DrillBouts.cs`), the quartermaster's quarter off
what answers and decrees take (`Dilemmas.cs`, `DecreeWork.cs`, the carried-out goods), the steward's slower standards
(`Standards.cs`) and his ease at gatherings, the reeve's deliveries and his walk, the peacemaker's cooling, sitting down and
stepping in, the keeper of days' good memory (+2 for two days) and the calendar's feasts, the physician's rounds, the
herdmaster's comfort and the pets minded, the chaplain's word and his half again at every certainty, the warden's welcome
(+2 goodwill, once in four days a people), the elders' lessons, and each seat's hediff (its stats as its card gives them).

## Improvements

- **Quiet Wonders round the winner the count names** (`Offices/OfficesElection.cs`, `CountTalk`; `Integrations/QWPeople.cs`,
  `Elected`). On election day's evening, as the one counting names a seat's winner, a few of Quiet Wonders' sparkles rise
  round them when they are there to hear it, as at a granted wish. Nothing showed there before, so without Quiet Wonders
  (or with its setting off) nothing changes. The rest of what this part shows on the map already has its touch (the cups at
  the toast, the speech bubbles) or nothing in Quiet Wonders fits it.

## The colony is the family

The player's rule (5 November 2026): never a dynastic game; mechanics revolve around the colony and its people, not houses,
dynasties or family lines; everyday family life stays flavour. Read for it:

- **Mechanics now free of blood**: the vendetta's swearing (fix 3), the grave's speaker (fix 4); before them the vendetta's
  heir (6 November), the room left and the heirloom (20 November), who raises an orphan (27 November).
- **Family as flavour, left**: the family's names ("the Boyds") and what is said of them (`Social/FamilyNames.cs`: no renown
  or diplomacy tied to them since 5 November), the family's suppers, the grown siblings' moments and a grown child looking
  in on an old parent (`Social/FamilyBonds.cs`), the family tree in the story, the ages across the years, the moments of a
  couple and a birth (`Social/FamilyLife.cs`).
- **Natural, left**: a relative or partner knows them well from the start (`Bonds.Familiarity`) and never envies them a room
  or a title (`Bonds.Envies`); a partner or relative stands by them when the council speaks of sending them away, and grieves
  if it does (`Social/Banishment.cs`, beside the game's own family moods for a banishment). None of these makes a line, a
  house or an inheritance.
- **Council tasks and the keeper of secrets** (dropped 5 November 2026): nothing of them runs or shows. An older save's seat
  is let go quietly on loading (`Offices.cs`, `Election.cs`), its mark ends (`Defs/Misc/Rimfolk_Retired.xml`), its story ends
  without a word (`Arcs/ArcWorkers_Lives.cs`), and its tasks are left unread (`Diplomacy/DiplomacyBook.cs`).

## Read and left

- **Seats over several colonies**: each council puts its marks on its own people and takes them off its own; someone who
  moved to another colony has the other council's (`SyncHediffs`), and an officer away on a visit keeps the seat at home.
- **A holder away on a caravan** keeps the seat, as the design says; only one carried off, held, dead, gone or moved to
  another colony for good steps down.
- **The names** (`Epithets/`): each comes from a game record or Rimfolk's own count, the "never" names (the Unshaken, Lucky,
  the Unbeaten) are lost the day their record moves, and a name is let go when its holder dies or leaves; none was found to
  contradict its holder. Jailbird for a slave who stayed on after his cells is what its words say.
- **The persona's lean** (`Persona/MarksLean.cs`): the warm and the playful start more warm moments and the hot-tempered more
  frictions (`Heart.cs`), the trusting confide a secret sooner (`Secrets.cs`), the warm take on a student more readily
  (`SocialWeb.TryStartMentorship`): each read where it says.
- **Traits that come and go** (`Persona/TraitChanges.cs`): a trait is never given against one it conflicts with, a passion it
  rules out, a backstory's or a gene's forced trait.
- **Performance**: nothing in this part is near the top of `Tools/perf_audit.py`; the conversations' step (`Talk.Step`) and the
  group bond's thought are the heaviest here, both well down the list and left to the performance review.

## Not tried in the game

The warden's hour at the camp's fire (the walk over, the hour by the fire, the outcome in the news, the begin message as a
seat's work) and the sparkles at the count were read and built on paths the camps and the speaker's hour already use, not
watched in a game. A seat's mark coming off someone arrested, a kidnapped holder stepping down and the secrets' new
conditions were checked in the code and by the tests, not in a game.

## Mods that would help

None needed: everything here is the game's own pawns, words and Quiet Wonders' effects, all in the player's list.
