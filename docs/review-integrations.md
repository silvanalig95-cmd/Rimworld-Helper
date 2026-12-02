# Review of Rimfolk's integrations with other mods (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens", with the standing request for reviews: "testing whether everything works properly as intended,
whether it actually has also impacts on the game and it's not just flavor". The integrations in
`Source/ColonyCouncil/Integrations/` had been reviewed in parts (A RimWorld of Magic in `docs/review-magic.md`, PokéWorld
in 0.341.0, Quiet Wonders this week, Dynamic Atmosphere's indoor sky in 0.342.0) but never as a whole. This is the rest:
Hospitality and the guests, RimMarket, Giddy-Up, Colony Manager, RimHUD, Smart Medicine and the medical triage, the
Vanilla Expanded pieces, Alpha Skills and Alpha Genes, Nice Inventory Tab, the cleaning area and bill mods, the world
mods, the mods' peoples and factions, and the helpers round them.

The fixes are kept by `Tools/Tests/ReviewIntegrationsTests.cs`.

## How it was checked

- **Which mods the player has enabled**: `docs/player-mods/mods.tsv` (the active rows) and the mod list in the player's
  newest save (Eastern Menistan, game 1.7.5021, 313 mods, read as untrusted data). The two agree, but for Dynamic
  Atmosphere, enabled after the catalogue was built and in the save.
- **Def names**: every def an integration reads by name, against `docs/player-mods/defs.tsv.gz`. This found a fault in the
  catalogue itself (below, fix 3).
- **Type, field and method names**: the mods' own code is not in the catalogue (it holds defs only) and could not be
  fetched here, so each name was checked where it can be seen: the class names in the player's save (a map, world or game
  component, a building, a lord's job saves its class), the field names those components save under, the class names
  the mods' own defs use (a worker, a think node, a comp), the decompiled Nice Inventory Tab (the player's upload of 18
  November) and Dynamic Atmosphere (its source, read for 0.342.0), and the player's game log of 23 November, which shows
  what Rimfolk could and couldn't read in their game. Where none of those reaches a name, the integration's own check
  decides: each one that reads another mod by name looks first and stays off, saying so, when something isn't found.
  This review made sure each says so where the player can see it (fix 4 and the self-check readings).
- **Hooks on other mods' methods**: each one found by name in `TargetMethod`, applied only when found (`Prepare`).
- **Soft dependencies**: Rimfolk compiles against the game and Harmony only, so no other mod's type is referenced in code;
  every def of Rimfolk's that names another mod's class or def carries `MayRequire` (DefValidator and `Tools/poolcheck.py`).

## The integrations

| Integration | Mod | Enabled | Status | What changed |
|---|---|---|---|---|
| Guests: recruiting spelled out, guests who would stay, helping out, invited guests, groups fitted to the beds, the guest room wish, This week, the encounters (`GuestCheck`, `GuestWill`, `GuestHelp`, `InvitedGuests`, `GuestGroupBeds`, `HostingGuests`, `GuestsWeek`, `ModStrangers`, `Hospitality`) | Hospitality (`orion.hospitality`) | yes (its 1.6 build) | works; its map and game components in the save, its visitor group, join and helping workers in its defs, its stats and history events in the catalogue | 9 hooks stand down with their reason without it; the harm hook on every lord patched only with it; seven parts read in the self-check; the registry's words; Quiet Wonders over a guest who offers a day of work in thanks |
| Guests shop at the market (`MarketGuests`) | RimMarket and Hospitality | yes | works | a failed reach of the colony's own pawns stops before the stalls are looked at; stands down with its reason |
| The sales table, stall goods for trade ships, visitors buying, the journey planner (`RimMarketStall`, `RimMarketSale`, `RimMarketJourney`, `StallCounterMath`) | RimMarket (`forti.rimmarket`) | yes, 1.0.20 (read at 1.0.13) | its market manager in the save, its stall in its defs; anything moved since 1.0.13 is warned about in the log and RimMarket's own window stays | the window hook patched only with RimMarket; 4 hooks stand down; in the registry, with four parts read; Quiet Wonders' glints on the counter at a sale |
| Mounts for visitors, the mount wish, riding out (`GiddyUpMounts`, `GiddyUpRideOut`, `RideOutMath`) | Giddy-Up 2 - Continued (`memegoddess.giddyup`) | yes, 2.2.5 | works; its jobs in its root Defs, its pawn data in the save as read (mount, reservedBy, reservedMount) | the catalogue now has its jobs (fix 3); four parts read; the registry tells riding out |
| Planning ahead's stock targets (`ColonyManagerBridge`) | Colony Manager Fork (`heaven.colonymanagerfork`) | yes | **was off in the player's game**: "Colony Manager's jobs couldn't be read (AmbiguousMatchException)" | fix 1; in the registry, read in the self-check |
| Rimfolk's lines on RimHUD's panel (`RimHud`, `RimHudMore`) | RimHUD (`jaxe.rimhud`) | yes (its 1.6 build, loaded on 1.7 through its v1.6 folder) | works; RimHUD calls Rimfolk, nothing of it is read; the widget defs load only with it | none |
| Medicine by what is treated (`SmartMedicine`) | Smart Medicine - Continued | yes | works; its per-injury care, conditions off bed rest and original care in the save as read | read in the self-check |
| Medical triage (`MedicalTriage`, `MedicalTriageMath`) | Move the Patient | yes | its transfer job in the catalogue; anything else not as known is warned about and triage stays off | 4 hooks stand down; read in the self-check |
| The trade screen's market (`VanillaTrading`) | Vanilla Trading Expanded | yes | its trading manager in the save, with the prices, banks, news, price history and contracts under the names read; the colony's trades not yet reckoned are saved under another name than the field read | fix 2; in the registry, two parts read |
| Fine and lavish meals, spoiled grills, soft drinks (`Cuisine`) | Vanilla Cooking and Brewing Expanded | yes | its four meal memories and ruined grills in the catalogue | none |
| Vegetarian and carnivore simple meals, the fungus meal and diet (`DietMeals`, `FungusMeals`, `FungusDiet`) | the game; Alpha Memes' fungus precept | yes | Rimfolk's own meals; `AM_FungusEating_Required` in the catalogue | none |
| Bathrooms, washing, hot water (`Hygiene`) | Dubs Bad Hygiene | yes, 3.2.3260 | its fixtures' classes in its defs and the save (the shower's class is `Building_shower` at run time, as read), its needs in the catalogue | none |
| The council named by a ruler (`Customs`) | Vanilla Ideology Expanded - Memes | yes | the "appointed" memes in the catalogue | none |
| Colonists at an outpost (`Outposts`, `World/OutpostsAdapter`) | Vanilla Outposts Expanded | yes | its outpost class in its defs | none |
| Other weather mods (`WeatherMods`) | Stormproof, Weather is kinda cozy, SS Lightning Rod; Quiet Wonders | the first three not subscribed; Quiet Wonders yes | soft: their names never found, nothing runs | none |
| The forbidden passion on a skill never used (`ForbiddenPassions`) | Alpha Skills | yes | its passion, hediff and thought in the catalogue | in the registry as read in code, two parts read |
| A drink or a smoke before work (`BeforeWork`, `DrinkBeforeWorkMath`, `ToastDrinks`) | Alpha Skills, Vanilla Skills Expanded's passions | yes | its two passions in the catalogue; the comps it adds to the game's highs by patch are not catalogued | 2 hooks stand down |
| Choosing the material, a piece made for someone (`MaterialChoice`, `MadeForWear`) | Nice Inventory Tab | yes | every name read is in its decompiled DLL | in the registry, two parts read |
| Looks hidden under cover (`CoveredLooks`) | Alpha Genes (with the framework) | yes | its aura comps in its defs, the thought a string there as read | stands down with its reason; in the registry as read in code |
| The ballroom by its use (`BallroomByUse`) | Vanilla Factions Expanded - Empire | yes | its ballroom worker in its defs | in the registry as read in code |
| Cleaning keeps to the area (`CleaningAreas`) | CleaningAreaTemp | yes | its map component in the save | in the registry, read in the self-check (without it, a sweep could send someone to filth outside the area again and again) |
| Linked bills (`BillMods`) | Better Workbench Management | yes | its bill store in the save | in the registry, read in the self-check |
| A faith that minds turrets (`TurretFaith`) | Ideology precepts (the game's, Genetic Rim's) | yes | works | stands down with its reason where no precept minds turrets |
| The world: territories, towns, vassals, battles, the marriage alliance (`World/`, `TerritoryNews`) | Faction Territories and Vassalage, [SR]Factional War, Diplomatic Marriage + | yes | the territories' building sites and the alliance saved under the names read; Factional War ships its source | 11 hooks stand down; three new registry entries, each read |
| The mods' peoples, factions, strangers, stories, journal, memory, links (`ModFactions`, `ModPeople`, `PeoplesByMod`, `PeopleChanges`, `PeopleTags`, `ModStrangers`, `ModStory`, `ModJournal`, `ModMemory`, `ModLinks`) | many | the enabled ones | every def name they read is in the catalogue (the links' 16, the memory's 3) | none |
| Social life (`SocialInteractions`, `SocialLog`) | Vanilla Social Interactions Expanded | yes | its defs in the catalogue | none |
| Expertise (`Expertise`) | Vanilla Skills Expanded | yes | its expertise defs' skill field in its defs | none |
| The indoor sky (`SkyIndoors`, `SkyIndoorsMath`) | Dynamic Atmosphere | yes (in the save) | loads softly: nothing found and nothing patched without it; every name read is in its source | the roof hook stands down with its reason |
| Helpers (`HarmonyRescue`, `HomeLife`, `ChangeMath`, `Beasts`, `Expertise`) | none of their own | | pure or helpers of the above | none |
| The catalogue (`Tools/mod_pool.py`, `docs/player-mods/defs.tsv.gz`) | | | **an unused mod loaded after stood for an enabled one** in the full table of defs | fix 3 |
| The hooks of A RimWorld of Magic and PokéWorld (reviewed before) | | yes | as reviewed | 12 hooks stand down with their reason without their mod |

## Fixed

Most serious first.

1. **Colony Manager's jobs were never read in the player's game** (`Integrations/ColonyManagerBridge.cs`, `Look`, `TriggerOf`,
   `RawJobs`). The player's log of 23 November: "[Rimfolk] Colony Manager's jobs couldn't be read
   (AmbiguousMatchException); planning ahead leaves its targets alone." The fork declares one of the members Rimfolk
   reads again over its base's, and `Type.GetProperty(name, flags)` throws when it sees both; one throw turned the whole
   bridge off, so planning ahead never raised a stock target, took up a waiting job or counted the manager desks. Now each
   member is found on its own from the type down to the nearest base that declares it (`Integrations/ModMembers.cs`,
   through Harmony's `AccessTools.Property` and `Field`, never ambiguous), one that can't be found leaves only itself out,
   the job stack is read as a property or a field, and a job's own trigger as a field or a property. Vanilla Outposts
   Expanded's occupants (`Outposts.cs`), read the old way outside any guard, are read the same way now.
2. **Vanilla Trading Expanded's trades not yet reckoned were read under a name it may not have**
   (`Integrations/VanillaTrading.cs`, `LookHistory`). The trade screen's line on what the colony's trades are likely to do
   to a price reads the market worth traded since VTE last reckoned it. Rimfolk read the field
   `thingsAffectedBySoldPurchasedMarketValue`; the player's save keeps that dictionary as
   `playerTransactionsBySoldPurchasedMarketValue`, and every other field Rimfolk reads is saved under its own name. Now
   either name is taken, the one with the right type, so the line works whichever the mod has.
3. **The catalogue let an unused mod stand for an enabled one** (`Tools/mod_pool.py`, `docs/player-mods/defs.tsv.gz`). The
   full table of defs kept the last def of a name in load order, and the mods not in the player's list are read after
   it, so an unused mod with a def of the same name replaced the enabled one: Giddy-Up 2 - Continued's own `Mount`,
   `Mounted`, `Dismount` and `WaitForRider` jobs were listed as the unused Giddy-Up 2 Forked's, not enabled; the game's
   pila, shells and turret guns as Combat Extended's; A RimWorld of Magic's mana potion and casting jobs as another
   mod's. The tables (apparel, weapons, items) already kept the enabled one; now the full table does too. Rebuilt from
   the same collection: every table byte for byte the same, 52 rows of the full table corrected, none lost.
4. **A hook whose mod isn't loaded was listed as failed** (32 classes in `Integrations/`: `GuestCheck`, `GuestGroupBeds`,
   `GuestWill`, `InvitedGuests`, `MarketGuests`, `RimMarketStall`, `TerritoryNews`, `World/TerritoriesAdapter`,
   `World/FactionalWarAdapter`, `BeforeWork`, `CoveredLooks`, `MedicalTriage`; and 14 more in `MagicGolems`, `MagicNeeds`,
   `MagicPatchRescue`, `PokeWorldTaming`, `SkyIndoors` and `TurretFaith`). Without the mod, their `Prepare` stood down as
   it should, but with no `StandsDownWhy` the self-check put each under "Didn't apply" in red, as if the game had changed;
   a player without Hospitality saw eight. Each now says why it stands down ("Hospitality isn't loaded"), and only a hook
   whose mod is there but whose method isn't is listed as failed.
5. **Two hooks were patched without their mod** (`RimMarketStall.cs`, `Patch_MarketStallWindow` on every window opened;
   `InvitedGuests.cs`, `Patch_InvitedGuestHarmed` on every lord's damage). Both did nothing without RimMarket or
   Hospitality, but cost a call each time; now they are patched only with their mod.

## Improvements

- **What Rimfolk reads of each mod, in the self-check and on the Almanac's compatibility page**
  (`Integrations/ModSupport.cs`, `Parts`; `Defs/IntegrationDefs/Council_Mods_Support.xml`). Ten mods Rimfolk reads in
  code were missing from the registry, so neither listed them: RimMarket, Colony Manager, Vanilla Trading Expanded, Nice
  Inventory Tab, Better Workbench Management, CleaningAreaTemp, Faction Territories and Vassalage, [SR]Factional War,
  Diplomatic Marriage + and Dynamic Atmosphere; Alpha Skills, Alpha Genes and VFE Empire were listed as content only.
  Each is in now, and seventeen mods are read in parts, each part what the integration itself checks before it acts (its
  own "found", or its hook applied): Hospitality in seven parts, RimMarket and Giddy-Up in four, Faction Territories in
  four, the rest in one or two. The self-check says "(every part read)" or "(NOT read: the visit's score, ...)", and the
  compatibility table "found, but Rimfolk couldn't read the visit's score, so that part stays off". Where before an update
  of one of these mods could leave a feature quiet with at most a line in the log, it now shows.
- **The registry's words say what Rimfolk does** with Hospitality (the guest tab, guests who would stay, helping out,
  groups fitted to the beds, invited guests), Giddy-Up (riding in, riding out), Alpha Skills (the forbidden passion),
  Alpha Genes (looks under cover) and VFE Empire (the ballroom by its use).
- **The market's guests ask less** (`MarketGuests.cs`, `Patch_MarketGuestsReach`): the hook runs on every failed reach in
  the game; the colony's own pawns, most of them, now stop at their faction before the stalls are looked at.
- **Quiet Wonders where something shows on the map**: the coins glint on a stall's counter when a visitor buys there
  (`RimMarketSale.BoughtTouches`; the sound and the price over the buyer's head as before), and a few warm sparkles show
  over a Hospitality guest who offers a day of work in thanks (`GuestHelp.Thanks`; the line over them says it as before).
  Without Quiet Wonders, each is as it was.

## Left as it is

- **Names that couldn't be seen here**: Hospitality's methods (`GetVisitScore`, `Adopt`, the guest tab's `FillTabGuest`),
  RimMarket's since 1.0.13, Giddy-Up's `MountUtility.GoMount`, Smart Medicine's, Move the Patient's and Colony Manager's
  members. None is in the catalogue or the save; each integration looks for them and stays off, now visibly, if they're
  gone. The player's log of 23 November shows every hook applied and no other integration failing.
- **RimHUD 1.6 on 1.7**: its folders stop at v1.6, which the game loads on 1.7; Rimfolk only offers it widgets.
- **The other weather mods** (Stormproof, Weather is kinda cozy, SS Lightning Rod) aren't subscribed; their names stay as
  soft hooks.

## The player's save

Eastern Menistan (29 November 2026), read as untrusted data: Rimfolk's guests' records, pieces waiting for someone,
medicine choices and mod links were empty (no guests or such pieces at the time); Smart Medicine's per-injury care was
empty too; the Colony Manager's job stack was empty (nothing for planning ahead to raise even with the bridge on);
Faction Territories had three towns being built and Diplomatic Marriage + a permanent alliance, both saved under the
names Rimfolk reads.

## Can't be checked without the game

- That the Colony Manager bridge reads the fork's jobs now (the member that was ambiguous isn't known): the self-check
  under "Mods Rimfolk works with" says "Colony Manager (every part read)" if so.
- Which of Vanilla Trading Expanded's two names the mod has: the trade screen's line on what the colony's trades will do
  to a price shows after a trade of a good worth over a thousand silver.
- The glints and sparkles' look.

## Try in the game

1. Debug actions, "Rimfolk: check myself": under "Mods Rimfolk works with", each mod with "(every part read)"; under
   "Game hooks", nothing under "Didn't apply" for a mod that isn't loaded.
2. The Almanac, "What Rimfolk does with your mods": RimMarket, Colony Manager, Vanilla Trading Expanded, Nice Inventory
   Tab, Faction Territories and the rest listed.
3. With a Colony Manager hunting or logging job at its target, Planning ahead (the Building page) offers to raise it.
4. A visitor buying at a colony stall: the coins glint on the counter.
