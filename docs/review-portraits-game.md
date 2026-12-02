# Review of the portraits in the game (RPT, 2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", and their standing request for
reviews: "testing whether everything works properly as intended". The game's side of the portrait kit was built in
November and never reviewed as a whole: the library and its reading (`UI/Faces/PortraitLibrary.cs`, `PortraitFolder.cs`,
`PortraitStore.cs`, `PortraitKeeper.cs`, `PortraitReader.cs`), picking a picture for a person (`PortraitLibraryMath.cs`,
`PortraitPeople*`, `PortraitPicture*`, `PortraitView*`, `PortraitCompose*`), the large portrait and its stage
(`FaceEngine*`, `InspectPortrait.cs`, `Backdrops.cs`), the variants and the lists the game writes (`PortraitVariants*`,
`PortraitNeeds.cs`, `PortraitPeople*`), what a person goes through (`PortraitEffects*`), corrections, deletion and
training (`PortraitCorrect*`, `PortraitDelete*`, `PortraitTraining*`), "About this picture" (`PortraitAboutWindow.cs`), the
creatures (`CreatureLibrary.cs`, `CreaturePortraitMath.cs`), the starting pawns' page (`StartingPortraits.cs`) and the
item tiles' numbers (`UI/ItemPortraitMath.cs`). The kit's scripts and lists are Rimfolk Studio's and were not touched; no
file format changed. The fixes are kept by `Tools/Tests/ReviewPortraitsGameTests.cs`.

## What was checked

- **A picture for the wrong person:** who keeps what (by the pawn's id, saved with the game), a name shared by two pawns
  (the pins), a pawn renamed, a world pawn, a dead one, a new game or a loaded one (ids start again), the starting pawns'
  page.
- **How often things are read:** the library (built again only when the folder's records change: a new game, a loaded
  save, "Reload the library", a correction or a deletion in the game), each person shown (looked at again every five
  seconds, or when the game redraws them), the folder (read on a worker; never while playing unless asked), the lists
  written at a save (on a worker).
- **Textures:** every texture made in `UI/Faces` and where it is destroyed (the store's pictures and their copies, the
  large portrait's layers and expressions, the grey copies of the dead, the heads drawn apart, the effects' and the
  weather's tiles, made once).
- **The second face in the small portraits** (fixed in an earlier release): every picture of a person is made without
  smaller levels of its own, and the small and round portraits draw the copy that fits their size. It holds.
- **A deleted picture that comes back:** its records taken out of records.xml, its files moved to the bin outside the
  library folder, its textures let go, whoever held it picked again; a reading of the folder is never started while a
  deletion is written. It holds.
- **Pokémon** never in `missing.csv` (0.306.1): holds, by both ways a creature is noted.
- **Saved references:** the keeper saves ids and names, never a reference to a pawn. Holds.
- **Errors:** every error and warning in a drawing path is told once (`CouncilLog.ErrorOnce`, `WarnOnce`).
- **Every button and setting** of the portraits against its words: the large portrait's menu (choose another, pick
  again, about this picture, keep for training, delete, dismiss a variant), the creatures' menu, the starting pawns'
  page, and the settings under Portraits.
- **The performance audit's entry** (`docs/perf-audit.md`, 0.360.0): `PortraitLibraryMath.LibraryProblems` listed at 20
  million units an hour from the Rimfolk tab. That was the audit's guess from the call graph: it runs only when the
  library is built again, guarded by the folder's version, never per frame.

## What was found and changed

1. **The starting pawns' page never read its pawns' names, and kept the last game's owners.** The pins (a picture made
   for one of the colony's people by name) were read only against the colony's people on the maps and in caravans,
   and before the game starts there are none: on the page every pin was free, so a picture made for one starting pawn
   could show for another (who then lost it the moment the game started), and the pawn it was made for was shown
   another one, which they kept when the game started (until the library next changed). Whose each face is was also never read on the page, so
   the faces the last save's colonists held (after quitting to the menu and starting a new colony) were left out of the
   page's choices. Now the page's pawns are read for the pins (`ReadNames`, the game's list of the starting pawns), whose
   each face is in the game being made is read before a trial pick and before choosing another, a trial pick gives way
   to a picture pinned to the pawn (never to one chosen by hand) and to a face pinned to another, and a pin that comes to
   name someone else has the owners read again (before, only a pin that became free did).
2. **A pin by name went to a namesake of the other sex.** A picture made for "Mara" is hers in a save where someone of the
   colony has that name, by nickname, first, last or full name; in another save a man named Mara (or with her last name)
   was given her picture ahead of the matcher. Now a pin fits only someone of its sex (`PortraitLibraryMath.PinFit`; a
   picture with no sex fits either). The one it was made for is unchanged (a picture's sex is checked against its person
   when it is made), and a picture already kept is kept as before.
3. **Past three hundred, every new creature picture chosen by hand was let go at once.** The hand-picks were capped by
   letting the dictionary's first entry go; a dictionary puts a new entry where one was taken out, so after the first one
   past the cap the newest was always the one let go ("Choose another picture" said it was done, and nothing changed).
   Now the order they were chosen in is kept beside them (`CreaturePortraitMath.KeepPick`), the earliest let go, and they
   are saved in that order (the same saved dictionary).
4. **A notable gone from the world held their face for good.** A faction's leader, a titled noble or one of the colony's
   contacts keeps their face from strangers while they matter; it was let go only for those seen this session, in the
   colony's book of contacts or leading a faction now. One dead or let go by the game since an earlier session held it
   in every later one. Now, once a game, every other notable is looked for in the world, and one dead or not found lets
   their face go (`PortraitLibraryMath.NotablesToLetGo`; seen again while they matter, they hold it again).
5. **The library's work waited for a portrait to be drawn.** What the worker threads hand back (the folder read, a
   picture loaded, the lists written at a save, a deletion or a correction written) and the day's look at the colony for
   the missing list were brought in only while a portrait was drawn. With no portrait on the screen between two saves
   (the large portrait switched off, no Rimfolk window open), the first save's writing never came back, so the next saves
   wrote neither `people.csv` nor `variants-wanted.csv` nor `missing.csv`; and "Reload the library" on the main menu
   never finished there. Now the store is pumped every frame of the game (`PortraitKeeper.GameComponentUpdate`, at most
   once a frame, as before) and while the settings show the folder's row.

## Improvements

6. **"Choose another picture" only where there is another.** It was offered whenever any picture fit, and said "no other
   painted picture fits" when the only one was theirs. Now it is greyed out with the reason, "theirs is the only picture
   that fits them" or "no picture fits them", on the large portrait and on the starting pawns' page; the menu, the game
   and the page step through the same choices (`ChoicesFor`).
7. **A creature noted as missing before any creature picture exists.** The setting's words: "Creatures without a picture
   of their kind show no portrait and are noted in missing.csv". With no creature pictures in the library at all, the
   creatures' pictures were off and nothing was noted. Now a creature selected then is noted once a session (never a
   Pokémon).
8. **The last game's effects let go.** What a person goes through was kept by id across a new game or a loaded one, so
   a pawn of the new game sharing an old id showed the old one's effects for a moment; now they are let go with the
   game's other portrait caches.

## Not changed, noted

- When the game redraws a pawn's portrait (marked dirty, or a mod that animates faces), the library looks at them again
  at once rather than after its five seconds. Each look is light (their kept picture checked, nothing read from disk); it
  stays as it is, since "Choose another picture" and a deletion rely on it.
- A notable's face held by rank, a colonist's kept for good: as designed (the player, 22 November 2026).
- `PortraitStore.Clear` is not called from anywhere (its note names a dev action and a size setting that don't call it).
  Harmless; left.

## For Rimfolk Studio

No file format changed. Two copied files changed (`PortraitLibraryMath.cs`: `PinFit` by sex, `NotablesToLetGo`;
`CreaturePortraitMath.cs`: `KeepPick`, `OrderOf`, `InOrder`), noted in `docs/portrait-art/STUDIO-HANDOVER.md`'s changes
list. The Studio's sync picks them up; nothing it plans depends on them.

## Not tried in the game

All of it was checked by reading the code and by the tests, not in a running game: the starting pawns' page with a
pinned picture (a pawn named as a pin), three hundred creature picks, a notable gone from the world in an old save, saving
twice with no portrait on the screen, "Reload the library" on the main menu, and the greyed "Choose another picture".
