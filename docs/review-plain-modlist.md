# Review: Rimfolk on a plain mod list

2 December 2026. The player wants to share Rimfolk with other people, privately. They won't have the player's ~300 mods,
and may have no DLC or only some. Until now everything was checked against the player's own list (`docs/player-mods/`,
`Tools/poolcheck.py`). This review asks what someone sees with Core and Harmony only, with Core and one DLC, and with all
five DLCs and no other mod: red errors at load, exceptions in play, picks that come out empty. Bug fixes only.

## The audit

`python3 Tools/plainlist_audit.py` reads Rimfolk the way the game loads it, for eight sets of packages: `core` (the
game alone), `royalty`, `ideology`, `biotech`, `anomaly`, `odyssey` (the game with that one DLC), `all-dlc` (the five
DLCs, no other mod) and `player` (every mod enabled in the player's list). The game's and each mod's defs by package come
from `docs/player-mods/defs.tsv.gz`, the gear's tags from `weapons.tsv` and `apparel.tsv`. It checks:

- **defs**: every def a field of Rimfolk's `Defs/` names, wherever a missing one is a red "Could not resolve
  cross-reference" (a Def-typed field or list of the game's classes or Rimfolk's own, read from the C# source, a
  dictionary keyed by def name, an abstract base's fields, which every child inherits), against the guards over it
  (`MayRequire`, `MayRequireAnyOf` on the element or any parent, the def's own). Also Rimfolk's own defs that only load
  with a mod (a guest room's plan needs Hospitality), each `ParentName`, and another mod's type named in a def's tag, a
  `Class` or a `*Class` field without a `MayRequire` for that mod. Strings the code reads by name are soft: counted, never
  an error.
- **patches**: each operation in `Patches/` whose xpath names only defs a set doesn't load, with no guard
  (`PatchOperationFindMod`, a `MayRequire`, a `PatchOperationConditional` on the same defs, `<success>Always</success>`).
- **defof**: each field of Rimfolk's `[DefOf]` classes whose def a set doesn't load and that has no `[MayRequire...]`
  attribute for it.
- **getnamed**: `DefDatabase<T>.GetNamed("X")` and `T.Named("X")` (which log an error when X is missing) for a def that
  isn't the base game's.
- **dlcdefof**: each use of the game's own DefOf fields for a DLC's def (null without the DLC): compared or passed where a
  null is harmless, guarded close above (a `ModsConfig` check or a null check), or read by hand and listed with why in
  `Tools/plainlist_skips.txt`.
- **picks**: each of Rimfolk's peoples' pawn kinds whose weapon tags match no weapon of the set (unarmed), or whose
  apparel tags all fall away under their `MayRequire`s (the game reads an empty list as no list and dresses the kind from
  all apparel, spacer armour for a medieval sergeant included).
- **textures**: texture and material paths in code that log an error when missing (`ContentFinder` without `false`,
  `MaterialPool.MatFrom`) and `texPath`/`iconPath` in `Defs/`, when they aren't under Rimfolk's `Textures/`.

`--check` exits 1 on any problem in `core`, the five single-DLC sets or `all-dlc`, or a stale skip; it runs in
`Tools/checks.sh`. `--write` rewrites the generated part below. `--all` also lists what was guarded, compared or read, and
the soft lists with nothing there.

What the catalogue can't tell: it keeps one row per def, the last package that defines it. A base game def that a mod in
the player's list defines again is filed under that mod (`Plant_Grass` under ReGrowth, `VisitorGroup` under
Hospitality); the audit keeps those two as the game's (`GAME_REDEFINED`), and the game's own DefOf classes can only name
the game's and the DLCs' defs. The gear tables follow the same rule; the base game's weapons and apparel looked up for
this review are all filed under the game (47 weapons, 36 pieces of apparel). Abstract defs aren't in the catalogue at all: the
eight of the base game's Rimfolk inherits from are named in the audit (`GAME_ABSTRACT`), and any other parent is a
problem until it is looked at. The game's code isn't read, so a DLC tracker read without a guard (`pawn.Ideo`,
`faction.ideos`, `pawn.royalty`, `genes.Xenotype`) was looked for by hand (below).

## What it found, before the fixes

| Set | Red errors at load | Picks that end wrong | DLC DefOf uses to read |
|---|---|---|---|
| core | 4 | 7 | 25 |
| royalty, ideology, anomaly, odyssey | 4 | 7 | 25, 7, 23, 23 |
| biotech | 3 | 7 | 22 |
| all-dlc | 3 | 7 | 0 |
| player | 0 | 0 | 0 |

- **A red error at load without Hospitality**: two wishes, the guest bed (`Wishes_Mods_Breadth.xml`) and the guest room
  (`Wishes_Mods_Hospitality.xml`), named the guest room's plan, `Council_GuestRoom`, which only loads with Hospitality
  (it needs its guest beds). Both wishes always load, so a save keeps them, and their workers only ask with the mod.
- **A red error at load without Dubs Bad Hygiene**: the sauna wish (`Wishes_Seasons.xml`) named the sauna's plan,
  `Council_Sauna`, which only loads with Dubs Bad Hygiene. The wish itself works without it (an electric heater or a
  campfire for the heat).
- **A red error at load without Biotech**: the epithet "Homegrown" (`Council_Epithets2.xml`) counts the record
  `TimeAsChildInColony`, which is Biotech's.
- **Seven of the peoples' kinds dressed from all apparel**: the Ashen Banner's sergeant, paymaster and captain, the
  Kiln Guild's guard, the Order's bowman, the Pilgrims' warden and the Quiet Bell's bell-keeper had apparel tags only of
  mods (Vanilla Armour Expanded, Medieval 2, Vanilla Apparel Expanded - Accessories). Without them the list came out
  empty, and the game takes an empty list as none: any apparel within the kind's budget, recon or flak armour on a
  medieval sergeant. No error, a wrong look.
- **25 uses of the game's DefOf fields for a DLC's def** the audit couldn't see guarded: all read by hand and safe (a
  null check on a local, a method that reads null as nothing, a guard a few calls up such as `Faiths.Holds` or the
  event's own `ModsConfig` check). They are in `Tools/plainlist_skips.txt`.
- Nothing in the patches (every one on Rimfolk's own defs or the game's, conditional, or `success Always`), in Rimfolk's
  540 `[DefOf]` fields, in `GetNamed` (none by a literal name) or in the textures (all Rimfolk's own, the game's town
  icon, or Dragon's Descent's flight sprites drawn only after a silent check finds them).

## The fixes

- `Defs/WishDefs/Wishes_Mods_Breadth.xml`, `Wishes_Mods_Hospitality.xml`: `<template MayRequire="Orion.Hospitality">`.
  Without Hospitality the wishes have no plan, as before, and no error.
- `Defs/WishDefs/Wishes_Seasons.xml`: `<template MayRequire="Dubwise.DubsBadHygiene">` on the sauna wish.
- `Defs/EpithetDefs/Council_Epithets2.xml`: `<record MayRequire="Ludeon.RimWorld.Biotech">` on Homegrown; the epithets'
  code passes over a name with no record.
- `Defs/PeopleDefs/Rimfolk_People_AshenBanner.xml` (three kinds), `Rimfolk_People_KilnGuild.xml`,
  `Rimfolk_People_Order.xml`, `Rimfolk_People_Pilgrims.xml`: the tag `Rimfolk_Cape` in the apparel tags. It is on the
  plain cape only (`Patches/Rimfolk_PeoplesGear.xml`), which each of these kinds wears anyway (`apparelRequired`), so with
  the mods nothing changes and without them the kind wears what it requires and nothing at random.
  `Rimfolk_People_QuietBell.xml`: the game's `Robe` tag for the bell-keeper, whose habit is a robe anyway.

## Read by hand: the code a game without a DLC reaches

The tests already hold much of this (search `Tools/Tests` for `IdeologyActive` and the others), and earlier reviews made
the mod-pool picks soft. Looked for again across `Source/ColonyCouncil`:

- `pawn.Ideo.`, `pawn.ideo.`, `faction.ideos.`, `PrimaryIdeo.`, `Find.IdeoManager.`, `pawn.royalty.`,
  `psychicEntropy.`, `mechanitor.`, `genes.Xenotype.`, `XenotypeLabel`, `styleObserver.`, `mutant.`, `Find.Anomaly`'s
  monolith: every dereference has a `ModsConfig` check, a null check or a caller that only runs with the DLC within a few
  lines (the faith's `Faiths.On`, the Lattice's and the Helix Works' events, the noble bedroom's advisor, the holy war's
  candidates, the slave trade's tooltip).
- `GetNamedSilentFail(...)` is never dereferenced directly; a null `SoundDef` never reaches `PlayOneShot`; every sound
  of `SoundDefOf` Rimfolk plays is the base game's.
- Picks by name with nothing of the base game in them (Odyssey's fish, Vanilla Plants Expanded's mushrooms, Vanilla
  Events Expanded's drought, the eel-trappers' catch, the cheesemakers' cheese) are checked for being there before they
  are offered: the answer or the effect is then not offered, with its reason.
- Reflection on other mods' types (`AccessTools`, `GenTypes`) is null-checked, and no def names another mod's class.
- Nothing in the shipped folders reads `docs/`, `Tools/` or a path of the player's machine. The portrait library folder
  is a setting, empty by default: with none set the library is off, nothing is read or written (`missing.csv` only into
  a set folder), and nothing is logged.

## What was left, and why

- The eel-trappers' "buy the night's catch" and the cheesemakers' "buy cheese" can't be had with the base game alone
  (there is no fish without Odyssey, and no cheese without Vanilla Cooking Expanded). The answer is shown as not
  available with its reason; selling something else would make the words untrue.
- The soft lists with nothing there with the base game alone (the generated part below counts them) are matchers and
  extras: a portrait look's genes, a gift's class, a room theme's furniture, an effect's fleck. Each falls back to the
  game's own, or does nothing.
- The installer's folder name in `Mods` is still `Rimworld Helper` (`FOLDER` in `Install Rimfolk.bat`): changing it would
  make the player's own next install stop at "another copy of Rimfolk is already in Mods". It fits nobody's machine in
  particular.

## Sharing it

- `About/About.xml`: the description rewritten after `docs/mod-page/workshop-description.bbcode.txt`, shorter, in the
  game's `[b]` headings and plain words, without the parts since dropped or changed, and with the requirements (RimWorld
  1.6 or 1.7, Harmony first, no DLC or other mod needed). `modDependencies` names Harmony only; `loadAfter` names Harmony
  and the game's packages, which never warns when a DLC is absent.
- `README.md`: Harmony named as the one thing needed, the GitHub Desktop step for a private repository, a ZIP someone
  sent, Harmony above Rimfolk in the mod list, `Patches/` among the folders that must be there, and a new computer's
  empty portrait library.
- `Install Rimfolk.bat` and `Update Rimfolk.bat` hold no path or account of the player's: the installer finds RimWorld
  through Steam, the installed programs and the usual folders, or asks; the updater uses the clone's own branch.

## Worth trying in a game with no DLC

Core and Harmony only, a new colony: the load log (no red lines), the council's first questions and the first wishes, a
Rimfolk people's caravan or raid (the Ashen Banner or the Order: their sergeants and bowmen in cape, helmet and
shirt), the guest bed wish never asked, the faith panel and the advisor without Ideology, a camp at the gate, a world
event, a god's happening, and the settings' portrait page with no library folder.

<!-- plainlist_audit: begin -->

Written by `python3 Tools/plainlist_audit.py --write`; do not edit by hand.

Read: 46486 def references in Defs/, 190 patch operations, 540 fields of Rimfolk's [DefOf] classes, 0 GetNamed/Named calls by literal name, 134 uses of the game's DefOf fields for a DLC's def, 239 peoples' kinds' gear lists, 78 texture paths.

| Set | Problems | Of which | Guarded, compared or read by hand | Soft names not there (no error) | Soft lists with none there |
|---|---|---|---|---|---|
| core | 0 | none | 123 | 2023 | 754 |
| royalty | 0 | none | 115 | 1910 | 703 |
| ideology | 0 | none | 84 | 1841 | 690 |
| biotech | 0 | none | 86 | 1928 | 700 |
| anomaly | 0 | none | 108 | 1877 | 695 |
| odyssey | 0 | none | 103 | 1893 | 702 |
| all-dlc | 0 | none | 4 | 1341 | 491 |
| player | 0 | none | 4 | 138 | 39 |

### The game's DefOf fields for a DLC's def, read by hand (Tools/plainlist_skips.txt)

25 uses, each found safe without the DLC: GameConditionDefOf.Drought (GodNear.cs); HediffDefOf.MechlinkImplant (LatticeMechlink.cs); HistoryEventDefOf.AteFungus (Beliefs.cs); HistoryEventDefOf.AteMeat (Beliefs.cs); HistoryEventDefOf.AteNonFungusPlant (Beliefs.cs); HistoryEventDefOf.AteNonMeat (Beliefs.cs); HistoryEventDefOf.KilledInnocentAnimal (Beliefs.cs); HistoryEventDefOf.SlaughteredFish (IdleHours.cs); KnowledgeCategoryDefOf.Basic (CampKindsLand.cs); PawnRelationDefOf.Overseer (LatticeMechlink.cs); PawnRelationDefOf.Overseer (PeoplesG.cs); PreceptDefOf.IdeoRole_Moralist (DilemmaWorkers_YearFour.cs); PreceptDefOf.IdeoRole_Moralist (FaithEvenings.cs); PrisonerInteractionModeDefOf.Convert (Round12GapsEvents.cs); SlaveInteractionModeDefOf.Emancipate (DilemmaWorkers_Variety.cs); StatDefOf.CertaintyLossFactor (FaithPeople.cs); StatDefOf.CertaintyLossFactor (FaithsPanel.cs); StatDefOf.ConversionPower (FaithPeople.cs); StatDefOf.ConversionPower (FaithTalk.cs); StatDefOf.ConversionPower (Faiths.cs); StatDefOf.ConversionPower (FaithsPanel.cs); StatDefOf.StyleDominance (StyleSurroundings.cs); ThingDefOf.VoidMonolith (Landing.cs).

### Texture paths that aren't Rimfolk's

4, each read by hand: `Things/Pawn/Animal/Flight/Flying1` (Dragon's Descent's flying beast, drawn only once a silent ContentFinder check in GodSky.cs found both frames); `Things/Pawn/Animal/Flight/Flying2` (Dragon's Descent's flying beast, drawn only once a silent ContentFinder check in GodSky.cs found both frames); `World/WorldObjects/Expanding/Town` (the base game's town icon).

### Soft lists with nothing there in the base game alone

Lists of names read in code (a gift's trait, a portrait's genes, a room theme's furniture, an effect's fleck): no error, the code passes over a name it doesn't find, but nothing in the list is there with the base game alone, so what the code does with it falls to its fallback. 754 lists; by folder and field, the most: PeopleDefs `gifts` 97, PortraitLookDefs `traits` 55, RoomTemplateDefs `defs` 52, PortraitLookDefs `genes` 43, GodDefs `motes` 35, PeopleDefs `paths` 30, PortraitLookDefs `hediffs` 26, GodDefs `darkTracks` 22, GodDefs `tracks` 22, GodDefs `circle` 21, GodDefs `flash` 20, GodDefs `hum` 20. `--all` lists them.

<!-- plainlist_audit: end -->
