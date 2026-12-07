# Rimfolk (ColonyCouncil) — working notes for Claude

A RimWorld mod. The player plays 1.7; the mod compiles against the 1.6 reference assemblies.
Work in progress and the next steps are in `docs/HANDOFF.md`: read it first.

## Git
- Develop and push on branch `claude/charming-pasteur-9qbjle` (`git push -u origin claude/charming-pasteur-9qbjle`). No pull requests unless asked.
- End every commit message with the attribution lines the session gives you (Co-Authored-By and Claude-Session).
- No model names in commits, code or docs. Leave a clean, pushed tree.

## Player rules (binding)
- Soft integrations only, and only content the colony has unlocked.
- Harm is part of the game (the player's rule since 3 November 2026): features may hurt pawns (injuries, illness, attacks, fights) when it's flavourful or makes the game more interesting, at a rate comparable to the game's own chance of something bad happening; never gratuitous, always from something that happens on the map, and shown.
- Every age, not only the medieval one (the player's rule since 4 November 2026): nothing is switched off for not being medieval; each feature takes the form of the age, by the colony's own tech level (its means) and the other people's ways (the rites). The Empire keeps its own titles and honour.
- The colony is the family (the player's rule since 5 November 2026): this is never a dynastic game. Mechanics revolve around the colony and its people, not houses, dynasties or family lines; everyday family life (names, suppers, kin's moments) stays as flavour with no mechanics tied to it. Council tasks and the keeper of secrets were dropped the same day.
- Draw from the full mod pool (the player's rule, repeated 7 November 2026: "always draw from the full mod pool ... for
  weapons, apparell, items, gear, xenotypes etc."): content that picks things (weapons, apparel, items, gear, xenotypes
  and races, animals, magic and abilities) uses everything in the player's mod list that fits, softly (`MayRequire` or
  by name in code), with a vanilla fallback; never only the base game when the mods offer more. The catalogue of every
  def the player's mods add is `docs/player-mods/` (built from their own files); build from its `active` rows only, the
  mods actually enabled in their list and save (the player: "always consider the actual mods i have enabled in my save
  and mod list"), and check every def name and tag against it.
- Bug fixes come before features. No filler.
- Deepen, don't add kinds (the player's rule since 5 December 2026: "we really have already a lot of variety ... when we
  focus on adding more content, that means looking at all the things we already have and further enhancing that ...
  apply that to each kind of event rather than adding more event variety, further building out on the ones we have ...
  Adding immersion, realism, impacts, interactions specifically"): content work builds out the events, visitors, gods
  and systems already there, not new kinds of events. Each event or system is asked four questions (the player: "these
  4 questions you ask yourself every time"): what does it change on the map; who reacts (colonists, animals, visitors,
  enemies); what can the player and the colonists do with it; what follows from it (memories, the book, relations,
  later events). The gaps are proposed as a list per round. Not a priority (the player, 5 December 2026: "don't do
  anything in this direction now ... more when we have still tokens or so ... I want to just build up content later
  on"): no content round starts until the player says so. Order by how often the player meets a thing (the player, 5
  December 2026: "the gods aren't really the major priority since they are very rare to come ... go by what is most
  common, like visitor camps, people events ... putting gods further down below"): the most common first (visitors and
  camps, the peoples' events), the gods near the end.
  The player's go, 6 December 2026: "start working on the content ... not expansion ... all the content we already
  have, that we continuously now improve this and build up on it and integrate it into the world much more, give it more
  meaning, more interaction, more immersion. That should be the design philosophy until further notice when it comes to
  expanding content. And I want you to start off with the gods". So content work is under way, the gods first (their
  places, and how they act: "a higher power that has intentions and also character ... not ... constant god events popping
  up all the time. They should be selective, and it should make sense when they interact into the world, and it should
  feel special"), then by how often the player meets a thing.
- Looks matter (the player's rule since 3 December 2026: "I really care a lot about visual representations, how the menus
  are designed, that it's using, I don't know, visually distinctive displays and using also the games. Resources, for
  example ... when it says, it costs that much silver ... show the silver symbol as well next to it. So it's easily
  recognizable. So this should just be a general philosophy for any new feature. They really spend time how it looks
  like in the menus, especially, but also in general."): every new feature's windows and panels are designed, not just
  laid out: the game's own icons beside what they name (silver, items and goods by their own icon, factions by their
  icon and colour, pawns by their portrait), distinct visual forms for what is compared or tracked (chips, bars, small
  charts, timelines, status pills), and Rimfolk's UiKit tokens; reviewed for looks before release, with a preview image
  where the player can't see it yet (as the weather tab's and world events' previews).
- Quiet Wonders' effects (the player's rule since 29 November 2026: "the Quiet Wonders mod should really also provide you
  with a ton of visual effects for gods and all other rimfolk occurences, please keep that in mind"): whatever Rimfolk
  shows on the map (the gods' happenings and signs, events, camps, moments, the land) uses Quiet Wonders' effects where
  they fit (its FleckDefs and SoundDefs by name, softly, through the game's `map.flecks.CreateFleck`), with the game's own
  as the fallback when it is off.
- The gods are unseen (the player's rule since 11 November 2026): the gods act like a storyteller, an ominous presence,
  above the player as above the pawns. The player learns only what the pawns know: what they saw, were told, believe or
  felt, attributed and possibly wrong (the colony's own book of the gods, kept by its keeper). Never a meta view: no
  favour, wants, rules or truths shown, and no Almanac page of the gods (docs/design/gods.md, "The gods are unseen").
  Events and cards may name a god when the colony knows it was that god (it was seen, revealed itself, or the gods walk
  openly), by the name the colony knows it by; else unnamed or "some say".
  The colony's book may keep each god's temper toward the colony as the keeper reads it (the player, 16 November 2026:
  "the god's favour should be tracked in the book, but the wording should also be kept a bit ominous, so not with a
  numeric value or so"): words only, late and possibly wrong, never a number.
- New ideas and requests go on the to-do list first (the player's rule since 11 November 2026): every new wish or
  report is written into `docs/HANDOFF.md` as a "To do when the player asks" entry with their words, and nothing is
  built until they say "do this now", "start now" or the like; gathered entries are then planned and built together.
- Name mods that would help (the player's rule since 11 November 2026): for every request, past or future, check
  whether existing mods would give Rimfolk what it can't make itself, graphics above all (swords, animals, buildings,
  creatures) and sound or music, and tell the player which to add to their list (with the Workshop link, and whether
  they're on the current game version and still kept up). Use those already in `docs/player-mods` as the reference first.
- New wishes and features are proposed as a list first; the player's own explicit requests can go straight ahead.
- Open questions on one page (the player's rule since 6 December 2026: "I easily miss whenever you need information
  from me ... I really like when you do this interactive model, either by multiple choice or with an artifact"): every
  question for the player goes on the questions page (https://claude.ai/artifact/7Si7MD8181XVg3jM9iHA1k), written with
  ArtifactData into its `questions` collection (fields `group`, `groupOrder`, `order`, `title`, `context`, `options`
  [`label`, `hint`], `multi`, `recommended`, `status`); the player's answers arrive in `answers/<question id>`
  (`choice`, `note`). Read the answers at the start of each reply, act on them, and close each answered question
  (`status: "closed"`, a `closedNote` saying what was done). Every reply ends with one line: how many questions are
  open, and the page's link.
- Answers play out on the map; no countdowns in text. Speech goes through `Speech.Say` / `Together`.
- Events and answers show on the map as accurately as possible: what the words say happens is what the player sees.
- Spoken bubble lines are one sentence (ImmersionTests).
- Plain, neutral text (the player's rule since 14 November 2026): "when you write text for the mod, especially when it's
  supposed to be flavour, i'd like you to be more neutral, descriptive and "reasonable", over trying to make the text be
  creative, as this just most of the time sounds awkward." Say what happens, who does it and why, in ordinary words;
  no poetic turns, riddling phrasing, invented idioms, lofty voice, or a twist at the end of a line. Speech sounds like
  a person talking. The one exception the player enjoys: old medieval writing ("the only thing i don't mind and even
  enjoy, is old medieval writing", "especially the relitions", read as the religions), so the medieval voice stays
  where it belongs, in the letters' `olde` lines ("needeth", "meaneth", "Most dear") and in the gods' and faiths' texts
  (the Gods' book, sayings, prayers, sermons), still saying plainly what it means. Samples and rewrites:
  `docs/text-style-samples.md`.
  The player, 20 November 2026, after the plain-words pass: "please restore letters, wishes, ambitions, life goals,
  personal stories, council questions, camps, and world events to just the previous text, to kind of the flavor style
  text that you created before, restore it from the backup, and keep that also in mind for additional content to be
  added". So in those eight parts (the neighbours' letters, wishes, ambitions, life goals, personal stories, the
  council's questions, camps, world events) the flavour style of before the pass is kept, and new text written for them
  takes that style, still true to what happens on the map. The plain rule holds for the rest: event cards, messages and
  the interface, advice, encounters, missions, decrees and seats, the gods' cards and messages, the Almanac, What's new.
  The times (the player, 7 December 2026, on their storylines): "I'm open to what you suggest. We can try a more creative
  one as you normally do, but we might have to revert back to a more descriptive one instead if it still sounds weird and
  AI generated." So the times' own text (talk, messages, History cards, Chronicle lines) is written in the flavour style
  as a trial, grounded in what happens and why, kept in its own files so a plainer pass is easy.

## The portrait kit, the catalogue and Rimfolk Studio
- Since 24 November 2026 (taken over at commit e10103f) Rimfolk Studio (repository silvanalig95-cmd/rimfolk-studio, its
  own chat) keeps the kit's scripts (`*.ps1`, `.cmd`), the batch lists and styles (`*.csv`, `style-*.json`) and the list
  planners (`plan_batches.py`, `plan_creatures.py`, `plan_gods.py`, `character_words.py`, with their tests). Never
  change, add or plan them here: their old places hold one line saying where they are (`docs/portrait-art/batches/README.md`,
  `Tools/PortraitArt/README.md`). A kit zip takes its scripts from the Studio. When the player asks for a list (a new
  list, more rows, a planner's rule, a style's wording), do not build it: give a ready text for the Studio's chat with
  what is known (which kinds or creatures, from which mod, how many pictures, what for).
- This repository keeps the game, the file formats (`STUDIO-HANDOVER.md` section 4) and the catalogue
  (`docs/portrait-art/catalogue`: `kinds.csv`, `looks.csv`, `marks.csv`, `roles.csv`, `creatures.csv`, `README.md`) with
  `Tools/PortraitArt/catalogue_check.py`, `catalogue_words.py`, `creature_census.py`, `save_census.py`,
  `looks_to_defs.py`, their tests, and `docs/player-mods`. The Studio plans from a copy of the catalogue: a new column is
  fine, a renamed or removed one needs a line to the Studio first; every catalogue change (a new mod's kinds or
  creatures, a look, `humanLooking`) ends the reply with a line for the Studio's chat naming the commit and what changed.
  `catalogue_words.py` stays here and the Studio keeps a copy (the player, 25 November 2026: "keep it here and with a copy
  in the studio ... as long as all data that's required by both is always synced"): a change to it, or to the data it
  reads, also gets a line in `STUDIO-HANDOVER.md`'s changes list and one for the Studio's chat.
- `docs/portrait-art/GUIDE.md` is the player's step-by-step guide to the portrait kit (the player, 23 November 2026:
  "keeps the whole step-by-step procedure on track and documented with what it does ... when it changes, please update
  it"): a change here to what the guide describes (the game's side, the catalogue) updates it in the same commit (and its
  "Last changed" line), and every kit zip sent to the player includes it.
- `docs/portrait-art/STUDIO-HANDOVER.md` describes every file format and who keeps what (section 0): a change to a format
  or a copied file updates it too, adds a line to its "Changes since the handover" list, and the reply to the player ends
  with the steps and a ready prompt to paste into the Studio's chat (the player, 24 November 2026: "whenever there is an
  update here where we also need to update the program, please always include these steps and provide me a prompt or
  post in there"). A request that belongs in the Studio's chat (its program, the painting, copying, checking, reviewing
  and sorting of pictures, the kit's scripts, the lists; section 0, "Where a request belongs") is not built here: say so
  and give the player a ready prompt for that chat (the player, 24 November 2026: "whenever I post something here or ask
  you for something that should actually be posted in the chat with the studio, you should always recognize that and
  then instead give me a prompt to provide the studio chat").

## Releases
- `Defs/AlmanacArticleDefs/Almanac_WhatsNew.xml` drives `CHANGELOG.md` (`python3 Tools/changelog.py`, then `--check`).
  Each round has 2–8 points, no em dashes or exclamation marks. `About/About.xml` modVersion equals the newest round.

## Checks (run all before pushing)
- The one exception (the player, 22 November 2026): a commit that only touches the portrait catalogue and its notes
  (`docs/portrait-art`, `Tools/PortraitArt`; run `python3 Tools/PortraitArt/test_portrait_catalogue.py` and
  `test_creatures.py` there) or the notes (`docs/*.md` other than what the checks write) is pushed without them; anything that
  touches the mod itself (code, defs, textures, `About`, language files, the DLL) runs them all.
- Build: `cd Source/ColonyCouncil && dotnet build -c Release` (only the CS0108 warning in Decrees.cs is expected; the build rewrites the tracked `1.6/Assemblies/ColonyCouncil.dll`).
- Defs: `dotnet Tools/DefValidator/bin/Release/net8.0/DefValidator.dll . ~/.nuget/packages/krafs.rimworld.ref/1.6.4871/ref/net472 1.6/Assemblies/ColonyCouncil.dll` (0 errors; rebuild it with `cd Tools/DefValidator && dotnet build -c Release` if its source changed).
- Tests: `cd Tools/Tests && timeout 900 dotnet run -c Release` ("All tests passed"). Pure code shared with the mod is linked in `Tools/Tests/Tests.csproj`.
- Text: `python3 Tools/labelcheck.py`, `python3 Tools/almanaccheck.py --base HEAD` (Almanac keywords must not change), `python3 Tools/save_estimate.py --strict` (a new saved collection needs a model in `Tools/save_estimate.py`), `python3 Tools/interaction_audit.py --open`, `python3 Tools/playout_audit.py`, `python3 Tools/subjects_check.py --check`.
- 1.7: `timeout 600 dotnet run -c Release --project Tools/ApiDiff -- 1.6/Assemblies/ColonyCouncil.dll 1.6.4871 1.7.4977-alpha.2` must print "Nothing the DLL uses has changed".
- Mod pool: `python3 Tools/poolcheck.py` must print "OK" (every MayRequire'd def or tag exists in the player's mods under the package named; `docs/player-mods/`).

## Code conventions
- Harmony patches are classes with `[HarmonyPatch]`, applied per class by `RimfolkPatches.ApplyAll`; `RimfolkPatches.On` is the deep-hooks setting.
- `Sched` rare offsets must be unique and must not collide with hourly offsets mod 250 (LeanTests).
- Comments and player text: plain, concrete prose, matching the surrounding code.
