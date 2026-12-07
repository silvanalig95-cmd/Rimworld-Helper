#!/usr/bin/env python3
"""
How Rimfolk's part of a save grows over a long game: every collection the mod saves (each Scribe_Collections.Look in
Source/ColonyCouncil), with the rule that keeps it in bounds (a cap, a window of days, one entry per colonist or per
def, only while something lasts) and a model of how fast it fills in a large colony. It plays five in-game years (300
days) and prints each collection's entries after one, two and five years, a rough size in the save, and the total.

    python3 Tools/save_estimate.py               # writes docs/save-size.md
    python3 Tools/save_estimate.py --strict      # also fails if a saved collection has no model, or grows without end

A collection found in the code with no model here is listed as "not modelled": add it to MODEL with its rule (the
rules are in DESIGN.md, "Save size"). A model of kind "grows" marks something with no bound; there should be none.
Caps are read from the source where they are named constants, so the estimate follows the code.

The colony: 20 colonists the whole time, the game keeping 30 more people it knows (visitors, prisoners, family,
the dead with graves) and 5 more each year, 190 pairs of colonists, one home map. Rates are per in-game day and on
the generous side. Sizes are rough (an XML <li> of a number is about 25 bytes, a pawn reference about 40, a
dictionary entry about 90, a small record a few hundred).
"""
import argparse
import os
import re
import sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")

DAYS_PER_YEAR = 60
YEARS = 5
COLONISTS = 20
PAIRS = COLONISTS * (COLONISTS - 1) // 2


def known(day):
    """People the game still keeps (alive or dead) that Rimfolk may hold records of."""
    return COLONISTS + 30 + 5 * day / DAYS_PER_YEAR


def text(rel):
    p = os.path.join(SRC, rel)
    return open(p, encoding="utf-8-sig").read() if os.path.exists(p) else ""


def const(rel, name, fallback):
    # "const int MaxRaids = 5, MaxPlans = 24;" names more than one.
    m = re.search(r"\bconst\s+(?:int|float)\s+(?:\w+\s*=\s*[\d.]+f?\s*,\s*)*" + re.escape(name) + r"\s*=\s*([\d.]+)f?\s*[;,]", text(rel))
    return float(m.group(1)) if m else fallback


C = {
    "DepartedJournals": const("Lean/Caps.cs", "DepartedJournals", 30),
    "AnnalsYears": const("Lean/Caps.cs", "AnnalsYears", 40),
    "BestFriendPairs": const("Lean/Caps.cs", "BestFriendPairs", 200),
    "JournalLines": const("Journal.cs", "MaxEntries", 60),
    "ArcPast": const("Arcs/ArcTracker.cs", "MaxPast", 200),
    "DilemmaRecords": const("UI/DilemmaLog.cs", "MaxRecords", 60),
    "NewsWaiting": const("UI/News.cs", "MaxWaiting", 40),
    "SituationsActive": const("World/WorldSituations.cs", "MaxActive", 2),
    "LuckyPast": const("Quirks/LuckyItems.cs", "MaxPast", 40),
    "TrailDays": const("UI/WeekMemory.cs", "TrailDays", 8),
    # 12 the colony's, 8 the player's, 6 traditions and the founding, and the council's customs once kept (one a season, and
    # about six that come with their occasion: Calendar/CalendarCustoms.cs)
    "Calendar": 12 + 8 + 6 + 4 + 6,
    "DefenseRaids": const("Defense/DefenseLine.cs", "MaxRaids", 5),
    "DefensePlans": const("Defense/DefenseLine.cs", "MaxPlans", 24),
    "SpanSide": const("Defense/DefenseMath.cs", "MaxSpanSide", 14),
    "PersonaAxes": const("Persona/PersonaMath.cs", "Axes", 8),
    "PersonaMarks": const("Persona/PawnPersona.cs", "MaxMarks", 12),
    "SharedMemories": const("Persona/PersonaTracker.cs", "MaxMemories", 900),
    "TalkNotes": const("Social/Talk/TalkTracker.cs", "MaxNotes", 40),
    "PlayResults": const("PlayOut/PlayOutTracker.cs", "MaxResults", 30),
    "TimedKept": const("PlayOut/OnMapTimed.cs", "MaxKept", 12),
    "CourierTrips": const("Couriers/CourierMath.cs", "MaxTrips", 12),
    "PostOpen": const("Post/PostMath.cs", "MaxOpen", 12),
    "PostIncoming": const("Post/PostMath.cs", "MaxIncoming", 16),
    "Deals": const("Dealings/DealingBook.cs", "MaxDeals", 80),
    "PenFriends": const("Dealings/DealingMath.cs", "MaxFriends", 12),
    "PenLetters": const("Dealings/DealingMath.cs", "MaxExchanges", 8),
    "WorldWaiting": const("Dealings/DealingMath.cs", "MaxWaiting", 2),
    "LetterExchanges": const("Letters/LetterBook.cs", "MaxExchanges", 60),
    "LetterUsed": const("Letters/LetterKindMath.cs", "MaxUsed", 200),
    "LetterCorrespondences": const("Letters/LetterBook.cs", "MaxCorrespondences", 60),
    "LetterThreads": const("Letters/LetterThreadMath.cs", "MaxThreads", 8),
    "CourierPeople": const("Couriers/CourierMath.cs", "MaxPeople", 3),
    "VisitorTrips": const("Visitors/VisitorMath.cs", "MaxTrips", 8),
    "VisitorPeople": const("Visitors/VisitorMath.cs", "MaxPeople", 6),
    "VisitorAnimals": const("Visitors/VisitorMath.cs", "MaxAnimals", 8),
    "KinNoteDays": const("World/MemoryMath.cs", "NoteDays", 30),
    "NotableTowns": const("World/NotableMath.cs", "MaxNear", 4) + const("World/NotableMath.cs", "MaxDealt", 2) + const("World/NotableMath.cs", "MaxNew", 2),
    # The region (World/Region/RegionMath.cs): the towns kept in detail per home, houses per town, foundings at once.
    "RegionTowns": const("World/Region/RegionMath.cs", "MaxTownsPerHome", 40),
    "RegionHouses": const("World/Region/RegionMath.cs", "HousesPerTown", 2),
    "RegionMembers": const("World/Region/RegionMath.cs", "MembersPerHouse", 6),
    "RegionFoundings": const("World/Region/RegionMath.cs", "MaxFoundings", 6),
    # Towns that rise and fall (World/Region/RiseFallMath.cs): ruins kept per home's reach, fights' ruins waiting at once.
    "RegionRuins": const("World/Region/RiseFallMath.cs", "MaxRuinsPerHome", 12),
    "RegionRuinsWaiting": const("World/Region/RiseFallMath.cs", "MaxWaiting", 6),
    # Trading posts (World/Region/TradingPostMath.cs): posts per home at most.
    "PostsPerHome": const("World/Region/TradingPostMath.cs", "MaxPerHome", 2),
    # World events' follow-ups waiting at a home (World/Region/FollowUpsMath.cs), and those of the colony who fought at a
    # raiders' camp (World/ColonistMemoryMath.cs).
    "FollowUpsWaiting": const("World/Region/FollowUpsMath.cs", "MaxWaiting", 6),
    "CampFought": const("World/ColonistMemoryMath.cs", "MaxFought", 12),
    # A home's hamlet (World/Region/HamletMath.cs): the settlers on their way, and its refusals kept.
    "HamletSettlers": const("World/Region/HamletMath.cs", "MaxSettlers", 8),
    "HamletRefused": const("World/Region/HamletMath.cs", "MaxRefused", 4),
    # Diplomacy's records that aren't ties (Diplomacy/DiplomacyBook.cs, release 2a.3): offers for captives at a home at once.
    "RansomOffers": const("Diplomacy/RansomMath.cs", "MaxOffers", 6),
    # Feasts with guests (Diplomacy/FeastBook.cs, release 2b.1): guests, contests and a retinue at most; tales of the
    # colony's own at a neighbour's feast kept a home.
    "FeastGuests": const("Diplomacy/FeastMath.cs", "MaxGuests", 3),
    "FeastContests": const("Diplomacy/FeastMath.cs", "MaxContests", 4),
    "FeastRetinue": const("Diplomacy/FeastMath.cs", "MaxRetinue", 2),
    "FeastTales": const("Diplomacy/FeastMath.cs", "MaxTales", 4),
    # Matches under way at a home (Diplomacy/MatchBook.cs, release 2b.2); the marriages themselves are ledger ties.
    "MatchPlans": const("Diplomacy/MatchMath.cs", "MaxPlans", 3),
    # Wards and hostages either way at a home at once (Diplomacy/WardMath.cs, release 2b.3).
    "WardsPerHome": const("Diplomacy/WardMath.cs", "MaxPerHome", 4),
    # The colony's own vassals at a home (Diplomacy/Vassals.cs, release 2c.2): its hamlet once sworn and the towns under its
    # protection (FealtyMath.MaxProtected, two, and the hamlet).
    "VassalsPerHome": const("Diplomacy/FealtyMath.cs", "MaxProtected", 2) + 1,
    "NotableFaces": const("World/NotableMath.cs", "MaxAcquaintances", 10),
    "NotableMemory": const("World/NotableMath.cs", "MaxMemory", 8),
    "NotableRegards": const("World/NotableMath.cs", "MaxRegards", 8),
    "NotableOpen": const("World/NotableMath.cs", "MaxOpen", 3),
    "OutsiderPairs": const("Outsiders/OutsiderBook.cs", "MaxPairs", 60),
    "OutsiderFavours": const("Outsiders/OutsiderBook.cs", "MaxFavours", 6),
    "OutsiderWords": const("Outsiders/OutsiderBook.cs", "MaxWords", 8),
    "OutsiderVisits": const("Outsiders/OutsiderBook.cs", "MaxVisits", 30),
    "OutsiderWars": const("Outsiders/OutsiderBook.cs", "MaxWars", 30),
    "OutsiderHeard": const("Outsiders/OutsiderTalkMath.cs", "HeardMax", 40),
    "OutsiderMarks": const("Outsiders/OutsiderTalkMath.cs", "MaxMarks", 10),
    "OutsiderSaid": const("Outsiders/OutsiderTalkMath.cs", "MaxSaid", 16),
    "GuestHelpGuests": const("Integrations/GuestHelpMath.cs", "MaxGuests", 30),
    "GuestHelpTold": const("Integrations/GuestHelpMath.cs", "MaxTold", 12),
    "GuestHelpEnabled": const("Integrations/GuestHelpMath.cs", "MaxEnabled", 5),
    # The world ledger's bound (World/Ledger/TieMath.cs, TieRules.MaxTies): every kind but regard at MaxPerKind, regard at
    # MaxRegard (14 kinds since stage 2's base, Secret reserved, Scheme for schemes against the colony: 1,080 in all).
    "LedgerTies": (const("World/Ledger/TieMath.cs", "Kinds", 14) - 1) * const("World/Ledger/TieMath.cs", "MaxPerKind", 60)
                  + const("World/Ledger/TieMath.cs", "MaxRegard", 300),
    # The world's history (World/Ledger/HistoryMath.cs, HistoryMath.MaxEvents).
    "HistoryEvents": const("World/Ledger/HistoryMath.cs", "MaxEvents", 800),
}

def carried_settings():
    """The settings a save carries (SettingsInSave.cs): CouncilSettings' fields less those kept on the computer."""
    fields = re.findall(r"^\s*public\s+(?!static\b|const\b|override\b|void\b|class\b|enum\b)[\w.<>]+\s+(\w+)\s*(?:=(?!>)[^;]*)?;",
                        text("CouncilSettings.cs"), re.M)
    local = re.findall(r'\["(\w+)"\]\s*=', text("SettingsInSaveMath.cs"))
    return len([f for f in fields if f not in local]) or 450


# How many defs of a kind there are, counted from the mod's own XML (more with other mods' content).
DEFS = {}


def count_defs():
    pat = re.compile(r"<(?:ColonyCouncil\.)?(\w+Def)\b[^>]*>")
    for dirpath, _, files in os.walk(os.path.join(ROOT, "Defs")):
        for f in files:
            if not f.endswith(".xml"):
                continue
            for m in pat.finditer(open(os.path.join(dirpath, f), encoding="utf-8-sig", errors="replace").read()):
                if "/" in m.group(0):
                    continue
                DEFS[m.group(1)] = DEFS.get(m.group(1), 0) + 1


def defs(name, fallback=20):
    return DEFS.get(name, fallback)


# ---------------------------------------------------------------- the model ------------------------------------------
# key: "path/File.cs:field" -> (kind, args, bytes per entry, rule)
# kinds:
#   fixed n            always about n entries
#   colonists k        k per colonist (the gone are dropped)
#   known k            k per person the game still keeps (dropped when the game lets them go)
#   pairs k            k per pair of colonists
#   defs (Def, k)      k per def of that kind
#   cap (N, rate)      rate a day, never more than N
#   window (days, rate)  rate a day, each kept that many days
#   yearly rate        rate a day, emptied each in-game year
#   while n            only while something lasts (a camp, a meeting, a gathering): n at most, 0 after
#   settings n         in the mod's settings file, not the save (not counted)
#   grows rate         no bound: rate a day for ever (there should be none)
V, P, D, R = 25, 40, 90, 300  # a value, a pawn reference, a dictionary entry, a small record

MODEL = {
    # The council
    "CouncilGameComponent.cs:wishes": ("cap", (COLONISTS, 1), 600, "open wishes only (one per colonist at most)"),
    "CouncilGameComponent.cs:medicKits": ("fixed", 9, V, "the medics Rimfolk set a medicine stock for, and those the player took over: three a home at most (Health/MedicKits.cs)"),
    "CouncilGameComponent.cs:expectingTold": ("fixed", 60, V, "pregnancies told to the family, the newest 60 (Social/FamilyLife.cs)"),
    "CouncilGameComponent.cs:guardianAsked": ("fixed", 40, V, "children the council was asked about, who raises them, the newest 40 (Social/FamilyGuardians.cs)"),
    "CouncilGameComponent.cs:sharedNameAsked": ("fixed", 40, V, "couples the council was asked about, one name or two, the newest 40 (Social/FamilyNames.cs)"),
    "CouncilGameComponent.cs:movingOnAsked": ("fixed", 60, V, "who the council was asked about moving on, and why, the newest 60 (Social/MovingOn.cs)"),
    "CouncilGameComponent.cs:movingOnHeld": ("fixed", 8, 420, "those kept from moving on, one per person and reason, until it resolves or after a season (Social/MovingOnHeld.cs)"),
    "CouncilGameComponent.cs:weddingPlans": ("fixed", 3, 160, "weddings the council planned, one per engaged couple, until held or a few days past their time (Social/WeddingPlans.cs)"),
    "CouncilGameComponent.cs:weddingAsked": ("fixed", 40, V, "couples asked about their wedding, the newest 40 (Social/WeddingPlans.cs)"),
    "CouncilGameComponent.cs:nextSteps": ("fixed", 40, 260, "the colony's next steps: the plan, at most 8 proposals, done ones for 5 days, let-go ones for 15 (Building/NextSteps.cs)"),
    "Lives/LifeNew.cs:read": ("fixed", 600, 60, "books read, once each per reader, the newest 600 (Lives/LifeNewMath.MaxRead)"),
    "Building/RoomRearranger.cs:orders": ("fixed", 30, 120, "per map: a room's furniture moves still to be carried out, gone once done, called off or after 15 days (Building/RoomRearranger.cs)"),
    "Building/GroupMove.cs:entries": ("fixed", 40, 140, "per map: the pieces of a group moved together still on their way, and what waits to be hung again, gone once done, called off or after 15 days (Building/GroupMove.cs)"),
    "CouncilGameComponent.cs:oldGuestKin": ("fixed", 0, 220, "an older save's guest kin, read on load and moved into the world ledger (Claim ties); never saved again"),
    "CouncilGameComponent.cs:chronicle": ("fixed", 0, 350, "an older save's chronicle, read on load and taken into the history (the chronicle is its view); never saved again"),
    "CouncilGameComponent.cs:history": ("window", (120, 1), 120, "a sample a day, 120 days"),
    "CouncilGameComponent.cs:lastAtHome": ("colonists", 1, D, "colonists still ours"),
    "CouncilGameComponent.cs:cooldowns": ("window", (20, 3), D, "dropped once over"),
    "CouncilGameComponent.cs:recentWishDefs": ("window", (20, 2), V, "recent wishes, 20 days"),
    "CouncilGameComponent.cs:recentWishTicks": ("window", (20, 2), V, "with the above"),
    "CouncilGameComponent.cs:everWished": ("defs", ("WishDef", 1), 35, "one per wish def"),
    # Rimfolk's settings kept in each save (SettingsInSave.cs): one copy, the names of every setting it carries (so a setting
    # added later keeps the value in force), the values not at their default beside them, and the lists below.
    "SettingsInSave.cs:carriedNames": ("fixed", carried_settings(), 32, "one copy of Rimfolk's settings in each save: the name of every setting it carries, "
                                       "and beside it each value not at its default (a few KB more); what belongs to the computer stays in the settings file"),
    "CouncilSettings.cs:savedRooms": ("settings", 10, 2000, "the mod's settings file, not the save: rooms the player saved, to plan in any save"),
    "CouncilSettings.cs:planMaterials": ("fixed", 30, 40, "the room planner's last materials: the settings file, and the save's copy of the settings"),
    "CouncilSettings.cs:barPutAway": ("fixed", 40, 30, "the bottom bar's buttons put away, one name each: the settings file, and the save's copy of the settings"),
    "CouncilSettings.cs:councilPageState": ("fixed", 30, 40, "the council pages' filters and sorts: the settings file, and the save's copy of the settings"),
    "CouncilSettings.cs:windowPlaces": ("settings", 4, 50, "the mod's settings file, not the save: one line per window of Rimfolk's that was moved or sized (UI/WindowFrame.cs)"),
    # The on-screen panels (Hud/): their layout in the settings file, the mood trend in the save
    "CouncilSettings.cs:hudPanels": ("settings", 8, 400, "the mod's settings file, not the save: one per panel"),
    "Hud/HudPanelState.cs:hidden": ("settings", 3, 30, "per panel: the rows or columns switched off (settings file)"),
    "Hud/HudComponent.cs:samples": ("cap", (const("Hud/HudComponent.cs", "MaxSamples", 168), 24), 20,
                                    "the mood trend: one packed number an hour, the last week (HudComponent.MaxSamples)"),
    "Hud/HudComponent.cs:stock": ("cap", (const("Hud/HudComponent.cs", "MaxStockPerMap", 5), 4), 3000,
                                  "the inventory panel's stock: one packed line (about 120 items, and the weapon and apparel kinds in storage) every six hours per home map, the last five; only while that panel is on"),
    "Hud/HudPanelState.cs:pins": ("settings", 8, 30, "the inventory's pinned items (settings file)"),
    "Hud/HudPanelState.cs:folds": ("settings", 4, 30, "the inventory's folded categories (settings file)"),
    "Hud/HudPanelState.cs:alertsHidden": ("settings", 3, 50, "alerts hidden in the alerts panel, by class (settings file)"),
    "Hud/HudPanelState.cs:alertsShown": ("settings", 1, 50, "alerts hidden by default that the player shows again (settings file)"),
    "Journal.cs:entries": ("fixed", C["JournalLines"], 160, "per journal: 60 lines (counted under journals)"),
    "Journal.cs:journals": ("cap", (COLONISTS + C["DepartedJournals"], 0.5), 160 * C["JournalLines"], "the living's, and the 30 departed written in most lately"),
    "Journal.cs:griefSeen": ("cap", (500, 0.5), 50, "cleared at 500"),
    "Journal.cs:everydaySeen": ("window", (24, COLONISTS), D, "24 days"),
    "Standing.cs:recentGrants": ("window", (30, 0.5), V, "per colonist, 30 days"),
    "Standing.cs:log": ("colonists", 8, 120, "8 lines per colonist"),
    "Standing.cs:asked": ("colonists", 15, 35, "per colonist, one per wish def asked for"),
    "Standing.cs:standings": ("colonists", 1, R, "one per colonist, the gone dropped daily"),
    "Annals.cs:present": ("colonists", 1, P, "the year in progress"),
    "Annals.cs:threatSeen": ("fixed", 1, D, "each home's last big threat counted, one per home (one in the model); homes no longer ours dropped"),
    "Annals.cs:joined": ("yearly", 0.1, 40, "the year in progress"),
    "Annals.cs:died": ("yearly", 0.07, 40, "the year in progress"),
    "Annals.cs:gone": ("yearly", 0.05, 40, "the year in progress"),
    "Annals.cs:decrees": ("yearly", 0.2, 40, "the year in progress"),
    "Annals.cs:quit": ("yearly", 0.05, 40, "the year in progress"),
    "Annals.cs:written": ("cap", (C["AnnalsYears"], 1 / DAYS_PER_YEAR), 2500, "Caps.AnnalsYears written years"),
    "Annals.cs:traditionsKept": ("yearly", 0.1, 40, "the year in progress"),
    "Annals.cs:traditionsBroken": ("yearly", 0.05, 40, "the year in progress"),
    "Annals.cs:traditionsBorn": ("yearly", 0.03, 40, "the year in progress"),
    "Annals.cs:tiesFormed": ("yearly", 0.2, 60, "the year in progress"),
    "Annals.cs:omens": ("yearly", 0.1, 60, "the year in progress"),
    "Annals.cs:goals": ("yearly", 0.1, 60, "the year in progress"),
    "Annals.cs:secretsOut": ("yearly", 0.05, 60, "the year in progress"),
    # Secrets and vendettas
    "Secrets/Secrets.cs:knowers": ("fixed", 3, P, "per secret (counted under secrets)"),
    "Secrets/Secrets.cs:secrets": ("colonists", 1, 400, "one per colonist, ended with their death"),
    "Secrets/Secrets.cs:rolled": ("known", 1, 35, "known pawns only"),
    "Secrets/Vendettas.cs:vendettas": ("cap", (40 + 5, 0.05), 400, "40 settled, avengers dead or discarded dropped"),
    "Secrets/Vendettas.cs:eulogies": ("cap", (5, 0.05), 200, "until given"),
    "Secrets/Vendettas.cs:known": ("known", 0.2, P, "known pawns only"),
    # Calendar
    "Calendar/CalendarDay.cs:fallen": ("fixed", 2, 40, "per day on the calendar (counted under days)"),
    "Calendar/CalendarDay.cs:knew": ("fixed", 4, 40, "per day on the calendar"),
    "Calendar/CalendarDay.cs:kin": ("fixed", 2, 40, "per day on the calendar"),
    "Calendar/ColonyCalendar.cs:days": ("cap", (C["Calendar"], 0.2), 600, "12 the colony's, 8 the player's, traditions and the founding, the customs kept"),
    "Calendar/ColonyCalendar.cs:harvested": ("colonists", 1, D, "the year's harvest, per colonist; cleared yearly"),
    "Calendar/ColonyCalendar.cs:restHours": ("colonists", 1, 120, "days taken off by hand: only the player's clicks"),
    "Calendar/ColonyCalendar.cs:forgotten": ("fixed", 10, 40, "days put away by hand: only the player's clicks"),
    "Calendar/CalendarWatch.cs:awaySince": ("colonists", 0.5, D, "the colony's people away now; the dead and those no longer ours dropped"),
    "Calendar/CalendarWatch.cs:huntKills": ("colonists", 1, D, "one per colonist, those no longer ours dropped daily"),
    "Calendar/CalendarWatch.cs:knownCrops": ("fixed", 40, 40, "one per crop the colony has grown (crop defs)"),
    "Calendar/CalendarWatch.cs:pendingCrops": ("fixed", 5, D, "new crops until their first harvest (crop defs)"),
    "Calendar/CalendarDay.cs:things": ("fixed", 3, 40, "a camp gift's things, per day on the calendar (CalendarMath.MaxDayThings, at most 2 such days)"),
    "Calendar/CalendarLived.cs:captives": ("colonists", 0.2, 120, "the colony's people carried off, until home or lost to us"),
    # Dreams
    "Dreams/Dreams.cs:recent": ("cap", (80, 3), 250, "80 recent dreams"),
    "Dreams/Dreams.cs:omens": ("cap", (10, 0.2), 200, "until they come"),
    "Dreams/Dreams.cs:seen": ("known", 1, D, "dream counts of known pawns"),
    # Offices, epithets
    "Offices/Offices.cs:holders": ("defs", ("OfficeDef", 1), D, "one per office"),
    "Offices/Offices.cs:elected": ("defs", ("OfficeDef", 1), 40, "one per office"),
    # Promises raised at the council halfway through (Offices/SeatHalfway.cs): their history ids, the newest kept.
    "Offices/Offices.cs:raised": ("fixed", const("Offices/SeatHalfway.cs", "MaxRaised", 12), V, "promises raised halfway, OfficeTracker.MaxRaised at most"),
    # When each seat's holder took it (CouncilLife/StepDown.cs), one per seat; and the deputies doing a seat's work for ten
    # days (a seat holder asks to step down), one per seat at most, dropped when their days are over.
    "Offices/Offices.cs:seatFrom": ("defs", ("OfficeDef", 1.3), 90, "one per seat (a bench's seats too), its holder and when they took it"),
    "Offices/Offices.cs:deputies": ("fixed", 2, 160, "a deputy per seat at most, only for their ten days"),
    # An election on the map (Offices/OfficesElection.cs): only from its letter to the count, a few days a year.
    "Offices/Election.cs:races": ("while", 14, 200, "an election's seats, while it lasts"),
    "Offices/Election.cs:entries": ("while", 14 * 3, 260, "two or three candidates a seat, with their platform, while it lasts"),
    "Offices/Election.cs:ballots": ("while", 14 * COLONISTS, 40, "one ranked ballot a voter a seat, while it lasts"),
    "Offices/Election.cs:pollDays": ("while", 14 * 6, 60, "the poll a day for six days a seat, while it lasts"),
    "Offices/Election.cs:campaigners": ("while", COLONISTS, 120, "one per candidate, while it lasts"),
    "Offices/Election.cs:canvassed": ("while", COLONISTS * 9, 90, "three visits a day for three days a candidate, while it lasts"),
    "Offices/Election.cs:heard": ("while", COLONISTS * COLONISTS, P, "who heard each candidate at the hustings, while it lasts"),
    "Offices/Election.cs:voted": ("while", COLONISTS, P, "who has voted, while it lasts"),
    "Epithets/Epithets.cs:holders": ("defs", ("EpithetDef", 1), D, "one per title"),
    "Epithets/Epithets.cs:holdsSaved": ("defs", ("EpithetDef", 1), 140, "how each held name holds (NameMath.Pack: since, a challenger and their season, the last holder), one per name held"),
    "Epithets/Epithets.cs:founders": ("fixed", 6, 40, "those here in the colony's first two days (by ThingID)"),
    "Epithets/Epithets.cs:laterFounders": ("fixed", 0, 50, "a colony settled later: those who were its people in its first two days (none with one colony); a lost home's dropped"),
    "Epithets/Epithets.cs:laterFirstborn": ("fixed", 0, 50, "a colony settled later: its first child (none with one colony); a lost home's dropped"),
    # Heart
    "Heart/HeartData.cs:recentBuild": ("fixed", 8, V, "per heart: one per strain source (counted under hearts)"),
    "Heart/HeartData.cs:recentRelief": ("fixed", 8, V, "per heart"),
    "Heart/HeartData.cs:today": ("fixed", 8, V, "per heart"),
    "Heart/HeartData.cs:feelingSinceKeys": ("fixed", 4, 40, "per heart: feelings felt now"),
    "Heart/HeartData.cs:feelingSinceTicks": ("fixed", 4, V, "per heart"),
    "Heart/HeartData.cs:needLack": ("fixed", 4, V, "per heart: the four needs"),
    # The heart's good side (Heart/GoodHeart.cs): one entry per source that fills it (8) or per strain source that spends it (20).
    "Heart/HeartData.cs:goodToday": ("fixed", 8, V, "per heart: one per source of the good side"),
    "Heart/HeartData.cs:goodRecent": ("fixed", 8, V, "per heart: one per source of the good side"),
    "Heart/HeartData.cs:goodSpent": ("fixed", 20, V, "per heart: one per strain source"),
    # The heart, made to count (Heart/HeartTimeOff.cs): the hours a day off changed in their timetable ("9=Work>Joy"), put back
    # when it ends; at most a day's 24, only while a day off or a bad afternoon runs (most hearts have none). Counted at
    # its fullest for every heart, which is generous.
    "Heart/HeartData.cs:offHours": ("fixed", 24, 40, "per heart: the hours a day off changed, only while it runs"),
    "Heart/HeartTracker.cs:hearts": ("colonists", 1, 1400, "one per colonist, the gone dropped hourly"),
    # Camps (one camp while it stays)
    "Building/Automations.cs:billKeys": ("fixed", 40, 40, "bills the council set (bench id and recipe), while they stand on the bench"),
    "Building/Automations.cs:droppedKeys": ("fixed", 40, 40, "bills the player removed, forgotten after a fortnight (AutomationMath.DroppedDays)"),
    "Building/Automations.cs:droppedTicks": ("fixed", 40, 12, "with the above"),
    "Building/Automations.cs:doneKeys": ("fixed", 20, 30, "one per kind of automated action (a dozen kinds)"),
    "Building/Automations.cs:doneTicks": ("fixed", 20, 12, "with the above"),
    "Building/Automations.cs:log": ("fixed", 20, 120, "the automations' log, AutomationMath.LogLines lines"),
    "Building/Automations.cs:actions": ("fixed", 12, 160, "the last actions to undo, AutomationMath.ActionsKept"),
    "Building/Automations.cs:things": ("fixed", 8, 24, "per action (counted under actions): the bench, the things ordered down, the blueprints, the trees"),
    "Building/LineRoutes.cs:list": ("fixed", 3, 150, "lines being laid again under the walls, one per net, kept only until their new lines stand"),
    "Building/LineRoutes.cs:lay": ("fixed", 120, 25, "per relay (counted under list): the new lines' cells, a net's worth at most"),
    "Building/LineRoutes.cs:takeUp": ("fixed", 80, 25, "per relay (counted under list): the old lines' cells to take up"),
    "Building/Automations.cs:cells": ("fixed", 8, 12, "per action: cells added to a zone that was there"),
    # The shared suggestion core (Building/Suggest/) and planning ahead (Building/Ahead.cs)
    "Building/Suggest/Suggestions.cs:declinedKeys": ("fixed", const("Building/Suggest/SuggestMath.cs", "DeclinedKept", 80), 45,
                                                     "suggestions set aside with Not this, SuggestMath.DeclinedKept at most; those for some days let go when over"),
    "Building/Suggest/Suggestions.cs:declinedTitles": ("fixed", const("Building/Suggest/SuggestMath.cs", "DeclinedKept", 80), 90, "with the above: the words they had"),
    "Building/Suggest/Suggestions.cs:declinedUntil": ("fixed", const("Building/Suggest/SuggestMath.cs", "DeclinedKept", 80), V, "with the above: until when"),
    "Building/Suggest/Suggestions.cs:done": ("fixed", const("Building/Suggest/SuggestMath.cs", "DoneKept", 20), 260,
                                             "the steps done lately, SuggestMath.DoneKept at most, each with its undo and check"),
    "Building/Suggest/SuggestUndos.cs:bills": ("fixed", 3, P, "per step (counted under done): a bill and the ones Better Workbench Management links with it"),
    "Building/Suggest/SuggestUndos.cs:targets": ("fixed", 3, V, "per step (counted under done): their old counts"),
    "Building/Suggest/SuggestUndos.cs:cells": ("fixed", const("Building/AheadMath.cs", "MaxCellsAStep", 80), 25,
                                               "per step (counted under done): the cells a field step added or moved, AheadMath.MaxCellsAStep at most"),
    "Building/Ahead.cs:cells": ("fixed", const("Building/AheadMath.cs", "MaxCellsAStep", 80), 25,
                                "per step (counted under done): the cells a field step's check looks at, AheadMath.MaxCellsAStep at most"),
    # The same rules for what already existed (Building/Suggest/SameRules.cs): the undos of the advisor's, the base
    # review's and the automations' steps, counted under done (and under an automation's action)
    "Building/Suggest/SameRules.cs:pieceCells": ("fixed", 16, 25, "per step: the blueprints an order-giving step placed (lamps, chairs, an airlock)"),
    "Building/Suggest/SameRules.cs:pieceDefs": ("fixed", 16, 40, "with the above: what each blueprint was"),
    "Building/Suggest/SameRules.cs:marked": ("fixed", 300, P, "per step: the things it gave an order on (taken down, trees marked, a firebreak's brush)"),
    "Building/Suggest/SameRules.cs:markedDefs": ("fixed", 300, 30, "with the above: which order"),
    "Building/Suggest/SameRules.cs:markedCells": ("fixed", 30, 25, "per step: the orders it gave on cells rather than things (rare)"),
    "Building/Suggest/SameRules.cs:markedCellDefs": ("fixed", 30, 30, "with the above: which order"),
    "Building/Suggest/SameRules.cs:owners": ("fixed", 12, 30, "per store step: the stores whose priority or filter it changed"),
    "Building/Suggest/SameRules.cs:priorities": ("fixed", 12, V, "with the above: the priority each had"),
    "Building/Suggest/SameRules.cs:defs": ("fixed", 12, 40, "with the above: the kind each was set not to take"),
    # Building ahead (Building/BuildAhead.cs, BuildProjects.cs): the rooms followed, and the undos of its steps (counted under done)
    "Building/BuildProjects.cs:projects": ("fixed", const("Building/BuildProjects.cs", "MaxProjects", 16), 320,
                                           "rooms placed and followed in stages, BuildAheadTracker.MaxProjects at most; a finished one kept while its walls stand"),
    "Building/BuildProjects.cs:patients": ("fixed", const("Building/BuildProjects.cs", "PatientDays", 15), V,
                                           "the most laid up at once, one a day, BuildAheadTracker.PatientDays at most"),
    "Building/BuildProjects.cs:cells": ("fixed", 60, 25, "per step (counted under done): the roof cells a step marked, a room's inside at most"),
    "Building/BuildProjects.cs:things": ("fixed", 120, P, "per step (counted under done): the blueprints and frames a step allowed or set a priority on, one room's at most"),
    "Building/BuildProjects.cs:levels": ("fixed", 120, V, "with the above: the priorities they had"),
    "Building/BuildAhead.cs:pieceCells": ("fixed", 120, 25, "per room step (counted under done): where its blueprints went, one room's footprint at most"),
    "Building/BuildAhead.cs:pieceDefs": ("fixed", 120, 40, "with the above: what each blueprint was"),
    "Building/BuildAhead.cs:mineCells": ("fixed", 60, 25, "per room step: the rock it marked to mine, inside the footprint"),
    "Building/BuildAhead.cs:cutCells": ("fixed", 60, 25, "per room step: the plants it marked to cut, inside the footprint"),
    "Building/BuildAhead.cs:removeCells": ("fixed", 20, 25, "per room step: what it marked to take down, inside the footprint"),
    "Building/BuildAhead.cs:queueCells": ("fixed", 40, 25, "per room step: the pieces it queued until the ground is clear"),
    "Building/BuildAhead.cs:queueDefs": ("fixed", 40, 40, "with the above: what each was"),
    "Building/BuildAhead.cs:defs": ("fixed", 30, 40, "per step: the blueprints taken out of a room's kept side, one strip at most"),
    "Building/BuildAhead.cs:stuffs": ("fixed", 30, 40, "with the above: their materials"),
    "Building/BuildAhead.cs:cells": ("fixed", 30, 25, "with the above: where they stood"),
    "Building/BuildAhead.cs:rots": ("fixed", 30, V, "with the above: which way they faced"),
    "Building/ColonyUse.cs:days": ("window", (const("Building/UseLog.cs", "WindowDays", 3) + 1, 70), V,
                                   "the record of use: one entry a day per thing used, bench product and bench hand, today and UseLog.WindowDays before it"),
    "Building/ColonyUse.cs:keys": ("window", (const("Building/UseLog.cs", "WindowDays", 3) + 1, 70), 45, "with the above: what was counted, where and what"),
    "Building/ColonyUse.cs:amounts": ("window", (const("Building/UseLog.cs", "WindowDays", 3) + 1, 70), V, "with the above: how much"),
    "Camps/Camp.cs:members": ("while", 12, P, "the camp's people (up to twelve), while it stays"),
    "Camps/NpcMind.cs:stays": ("fixed", 30, 420, "the stays of the people on the colony's maps now (a camp and a visiting group or two, about thirty), values only, gone a few hours after they leave; never more than 120 (NpcMindMath.MaxStays)"),
    "Camps/NpcMind.cs:known": ("fixed", 150, 140, "what each remembers of their last stay, values only, let go after 240 days; the newest 150 (NpcMindMath.MaxKnown)"),
    "Camps/NpcMind.cs:shifted": ("fixed", 60, V, "groups whose stay was made shorter or longer, the newest 60 (Camps/NpcMind.cs)"),
    "Camps/NpcMind.cs:told": ("fixed", 60, V, "groups whose parting was told, the newest 60 (Camps/NpcMind.cs)"),
    "Camps/NpcMeet.cs:pairs": ("fixed", 60, 200, "two groups on the land together: when they last did something together and what passed this stay; "
                                               "let go a day after either left, the newest 60 (NpcMeetMath.MaxPairs)"),
    "Camps/NpcMeet.cs:news": ("fixed", 30, 300, "news one group heard at another's fire, kept to tell a colonist; a few days at most, the newest 30 (NpcMeetMath.MaxNews)"),
    "Camps/NpcMeet.cs:meetings": ("fixed", 12, 600, "thefts and standoffs under way between groups on the land, gone when they end, at most 12 (NpcMeetMath.MaxMeetings)"),
    "Camps/NpcMeet.cs:sideA": ("fixed", 6, P, "a standoff's fighters on one side, at most six, only while it lasts (counted per meeting)"),
    "Camps/NpcMeet.cs:sideB": ("fixed", 6, P, "the other side's fighters, likewise"),
    "Camps/NpcMeet.cs:colony": ("fixed", 2, P, "a hunt's colonists sent along, or a fair's colonists who went, a few at most, only while it lasts (counted per meeting)"),
    "Camps/NpcMeet.cs:keys": ("fixed", 4, 20, "a fair's groups, three or four, only while it lasts (counted per meeting)"),
    "Camps/NpcMeet.cs:wares": ("fixed", 12, P, "a fair's wares set out by its stalls, four a stall at most, only while it lasts (counted per meeting)"),
    "Camps/NpcMeet.cs:wareOwners": ("fixed", 12, P, "with the above: whose each is"),
    "Camps/NpcMind.cs:nights": ("fixed", 4, 900, "the nights of the groups staying on the colony's maps now (NPC mind 3: their beds, their fire, the watch), "
                                "gone by the next afternoon or when they leave; never more than 24 (NpcNightMath.MaxNights)"),
    "Visitors/NpcNights.cs:beds": ("fixed", 14, 60, "per night: a bed each, 14 at most (counted under nights)"),
    "Visitors/NpcNights.cs:watch": ("fixed", 8, V, "per night: those taking turns at the watch by the fire (counted under nights)"),
    "Camps/StayMoments.cs:moments": ("fixed", 80, 400, "what the colony was told of the groups staying on its land, for their page (NPC mind 7): the words, the "
                                     "groups and the tone, kept twenty days, the newest 80 (GroupPageMath.MaxMoments)"),
    "Camps/Camp.cs:plans": ("while", 120, 200, "what the camp builds (a bed each, the hut or tents, a windbreak, tables and seats, lights, its spots, the picket, the stash: CampBuildMath), "
                                             "and what it adds over its stay (seats round the fire, a lean-to's posts, a pen's fences, a rack, a bench, an altar, a banner, a latrine, "
                                             "a second store: CampGrow.cs, about thirty more), while the camp stays"),
    "Camps/Camp.cs:warmth": ("while", 8, D, "while the camp stays"),
    "Camps/Camp.cs:willing": ("while", 8, P, "while the camp stays"),
    "Camps/Camp.cs:joined": ("while", 3, P, "while the camp stays"),
    "Camps/Camp.cs:arrested": ("while", 2, P, "while the camp stays"),
    "Camps/Camp.cs:prey": ("while", 6, P, "while the camp stays"),
    "Camps/Camp.cs:kills": ("while", 20, P, "while the camp stays (a stay is days, not years)"),
    "Camps/Camp.cs:trees": ("while", 10, P, "while the camp stays"),
    "Camps/CampKindsLand3.cs:caught": ("while", 2, P, "the beasts beast-catchers roped this stay, two at most (CampLandMath.MaxCaught), while the camp stays"),
    "Camps/CampMind.cs:explored": ("while", const("Camps/CampMindMath.cs", "ExploredMost", 8), 30,
                                   "the places on the land the camp's people went to look at, the newest kept (CampMindMath.ExploredMost), while the camp stays"),
    "Camps/NpcGiveTake.cs:saleIds": ("while", 8, V, "the goods a camp can't carry and offers the colony on its last day (a few stacks), while the camp stays"),
    "Camps/CampStory.cs:beats": ("while", 3, V, "the beats of the stay played (ask, trouble, parting), while the camp stays"),
    # A god walking on the map (Gods/Presence/GodAvatar.cs): the robe and crown it was given, and what they covered, put away
    # in its pack; two pieces each at most, while it is a god (a few gods at most in a long game).
    "Gods/Presence/GodAvatar.cs:given": ("while", 2, P, "the god's robe and crown, while it walks as one"),
    "Gods/Presence/GodAvatar.cs:stored": ("while", 4, P, "what the robe and crown covered, kept in its pack, while it walks as one"),
    # The gods on the map (Gods/OnMap/): the stranger's stay while it lasts (each colonist's kindness to them, side by side,
    # and who talked with them: the colony's people at most); the omens waiting before a coming (GodsOnMapBook.MaxOmens);
    # the marks remembered (GodsOnMapMath.MaxMarks, let go after five years); when a god last answered in the weather, one
    # per home (two lists side by side, one home in the model).
    "Gods/OnMap/GodStranger.cs:kind": ("while", COLONISTS, P, "each colonist's kindness to the stranger, while they stay (a day or two, a few times in a long game)"),
    "Gods/OnMap/GodStranger.cs:points": ("while", COLONISTS, V, "beside it, the points, while the stranger stays"),
    "Gods/OnMap/GodStranger.cs:talkers": ("while", COLONISTS, P, "who talked with the stranger, while they stay"),
    "Gods/OnMap/GodsOnMapBook.cs:omens": ("fixed", const("Gods/OnMap/GodsOnMapBook.cs", "MaxOmens", 12), 160, "omens waiting before a god's coming, a few days' worth, GodsOnMapBook.MaxOmens at most"),
    "Gods/OnMap/GodsOnMapBook.cs:marks": ("cap", (const("Gods/OnMap/GodsOnMapMath.cs", "MaxMarks", 24), 0.05), 260, "the marks the gods left, GodsOnMapMath.MaxMarks, let go after five years"),
    "Gods/OnMap/GodsOnMapBook.cs:weatherHomes": ("fixed", 1, V, "one per home: when a god last answered in the weather there"),
    "Gods/OnMap/GodsOnMapBook.cs:weatherTicks": ("fixed", 1, V, "beside it, the tick"),
    # The gods' touch (Gods/Touch/GodTouch.cs): when each god's small, notable and great effects, any god's notable and great,
    # each occurrence's last effect and a god's plain taking last came at the home (about 14 gods x 4, a few colony keys and
    # about 60 occurrences' keys: one entry each, overwritten), the effects lately and the occurrences lately (both capped).
    "Gods/Touch/GodTouch.cs:last": ("fixed", 14 * 4 + 3 + 60, 90, "when each god's effects and each occurrence's last came at the home, one key each, overwritten"),
    "Gods/Touch/GodTouch.cs:recent": ("fixed", const("Gods/Touch/GodTouchMath.cs", "RecentKept", 40), 40, "the effects lately ('home|god|effect|tick'), GodTouchMath.RecentKept at most"),
    "Gods/Touch/GodTouch.cs:seen": ("fixed", const("Gods/Touch/GodTouch.cs", "MaxSeen", 60), 30, "the occurrences seen lately ('home|god|tick'), a season at most and GodTouchBook.MaxSeen"),
    # Every god's doing leaves something real (Gods/Touch/GodImpact.cs): what an occurrence's own effect keeps doing a while
    # (a body rotting, a room held cold, the warm ground, rain on its way: hours to a few days each, a handful at once,
    # GodImpactMath.RunningKept at most), and the works named for a god and admired since (one every few seasons, capped).
    "Gods/Touch/GodTouch.cs:running": ("fixed", min(6, const("Gods/Touch/GodImpactMath.cs", "RunningKept", 24)), 300, "what occurrences' own effects keep doing (a few days at most each), GodImpactMath.RunningKept at most"),
    "Gods/Touch/GodTouch.cs:admired": ("cap", (const("Gods/Touch/GodImpactMath.cs", "AdmiredKept", 30), 0.02), 40, "the works named for a god and admired since, GodImpactMath.AdmiredKept at most"),
    "Gods/OnMap/GodsOnMapBook.cs:lately": ("fixed", const("Gods/GodPaceMath.cs", "Memory", 12), 40, "the gods' short memory of their last happenings ('return|Nightmare|1234'), GodPaceMath.Memory at most"),
    # The gods' intentions (Gods/GodIntentions.cs): the arcs running, one a god at most and GodIntentionsMath.MaxActive at a
    # home (a kept festival's answer can make one more), and the arcs that ended, GodIntentionsBook.MaxPast at most.
    "Gods/GodIntentions.cs:arcs": ("fixed", const("Gods/GodIntentionsMath.cs", "MaxActive", 2) + 1, 280,
                                   "the gods' intentions running, one a god at most, GodIntentionsMath.MaxActive at a home and a festival's answer"),
    "Gods/GodIntentions.cs:past": ("fixed", const("Gods/GodIntentions.cs", "MaxPast", 40), 280, "the gods' intentions that ended, GodIntentionsBook.MaxPast at most"),
    # Each god's own happenings (Gods/OnMap/OwnHappenings.cs): when each last came (one a happening, 29 in batch 1 and 22 in batch 2), the
    # children who touched the white beast's horn (OwnHappeningsMath.HornKept at most), the sky watched lately (MaxWatches).
    "Gods/OnMap/OwnHappenings.cs:last": ("fixed", 124, V, "when each god's own happening last came, one a happening (Revel's eight, the fifty-one between the colony's people, the content round 3's six, the content round 8's five and the content round 9's three on the land among them)"),
    "Gods/OnMap/OwnHappenings.cs:horned": ("fixed", const("Gods/OnMap/OwnHappeningsMath.cs", "HornKept", 8), 40, "the children who touched the white beast's horn, OwnHappeningsMath.HornKept at most"),
    "Gods/OnMap/OwnHappenings.cs:watches": ("fixed", const("Gods/OnMap/OwnHappenings.cs", "MaxWatches", 8), V, "the sky watched lately (a telescope, skygazing), OwnHappeningsBook.MaxWatches at most"),
    # The content round 3's six on the land (Gods/OnMap/OwnRound3.cs): the shore under the full-moon tide, only while it is up
    # (one night), OwnHappeningsMath.TideCellsMost cells at most, let go at first light.
    "Gods/OnMap/OwnRound3.cs:tide": ("while", const("Happenings/Round3EventsMath.cs", "TideCellsMost", 40), 20,
                                     "the shore under the full-moon tide while it is up, OwnHappeningsMath.TideCellsMost at most, let go at first light"),
    # The second seven (Gods/OnMap/OwnSeven.cs): the rooms of old ruins someone of the colony has stood in, a few kept.
    "Gods/OnMap/OwnSeven.cs:ruins": ("fixed", const("Gods/OnMap/OwnSevenMath.cs", "RuinsHeldAtMost", 30), 35,
                                     "rooms of old ruins someone has stood in ('map|x|z'), OwnHappeningsMath.RuinsHeldAtMost at most, the oldest let go"),
    # Each god's festival kept as its words say (Gods/OnMap/OwnFeasts.cs): the lamps switched on and the doors let shut for
    # the night of a festival (Pip's, Undertow's), put back at dawn and let go; only while that night lasts.
    "Gods/OnMap/OwnFeasts.cs:lit": ("while", const("Gods/OnMap/OwnFeastsMath.cs", "LampsMost", 12), P,
                                    "lamps switched on for a festival's night, OwnFeastsMath.LampsMost at most, let go at dawn"),
    "Gods/OnMap/OwnFeasts.cs:doors": ("while", const("Gods/OnMap/OwnFeastsMath.cs", "DoorsMost", 8), P,
                                      "doors let shut for the Shuttered Night, OwnFeastsMath.DoorsMost at most, let go at dawn"),
    # The gods' beasts (Gods/OnMap/GodBeasts.cs): who greeted which of the colony's beasts of a god's kind ('beast|person',
    # a few a year, the oldest let go past GodBeastsMath.GreetedMax), and the beasts on the land taken for a god's (a
    # legendary of PokéWorld now and then, GodBeastsMath.LegendsMax at most).
    "Gods/OnMap/GodBeasts.cs:greeted": ("cap", (const("Gods/OnMap/GodBeastsMath.cs", "GreetedMax", 160), 0.2), 30,
                                        "who greeted which of the gods' beasts at home, GodBeastsMath.GreetedMax at most"),
    "Gods/OnMap/GodBeasts.cs:legends": ("cap", (const("Gods/OnMap/GodBeastsMath.cs", "LegendsMax", 20), 0.03), 200,
                                        "beasts on the land taken for a god's (legendaries), GodBeastsMath.LegendsMax at most"),
    # The old powers' own strange happenings (OldPowers/OldPowersBook.cs): when each last came (one a happening, fourteen),
    # the short memory of the forms they took, the rooms of the old ruins searched for a scroll; and only while one is
    # under way (one at a time, let go when it ends): the pilgrims walking together and the places of the eyes in the dark.
    "OldPowers/OldPowersBook.cs:last": ("fixed", 14, V, "when each old power's happening last came, one a happening"),
    "OldPowers/OldPowersBook.cs:lately": ("fixed", const("Gods/GodPaceMath.cs", "Memory", 12), 40,
                                          "the old powers' short memory of the forms they took ('seer|fold1|12'), GodPaceMath.Memory at most"),
    "OldPowers/OldPowersBook.cs:searched": ("fixed", const("OldPowers/OldPowersMath.cs", "RuinsKept", 20), 35,
                                            "rooms of the old ruins searched for a scroll, OldPowersMath.RuinsKept at most, the oldest let go"),
    "OldPowers/OldPowersBook.cs:group": ("while", 5, P, "the pilgrims walking together, while they pass (five at most)"),
    "OldPowers/OldPowersBook.cs:cells": ("while", 6, 35, "the places of the eyes in the dark, while they are there (six at most)"),
    # The sacred beast's stay, while it lasts: its kin following at a distance (GodShapeDef.kinCount, three at most) and those
    # who sat near it (GodsOnMapMath.SittersAVisit).
    "Gods/OnMap/SacredAnimal.cs:kin": ("while", 3, P, "the beast's kin following at a distance, while it stays (a few times in a long game)"),
    "Gods/OnMap/SacredAnimal.cs:sat": ("while", 3, P, "those who sat near the great beast this visit, while it stays"),
    "Camps/CampTracker.cs:past": ("fixed", 6, R, "camps the colony remembers, six at most (CampStoryMath.RememberMax), faded after some seasons"),
    "Camps/CampTracker.cs:homes": ("fixed", 1, 260, "one per colony (CampHome: its camp, holding, war party and clock; one home in the model, a second doubles the rows "
                                   "below), a lost home's kept 30 days, then let go"),
    "Camps/CampTracker.cs:diary": ("fixed", 30, 40, "the camps' diary, one short line a day, thirty at most (CampTracker.DiaryMax), one per colony"),
    "Camps/CampTracker.cs:diaryCounts": ("fixed", 18, D, "how often each outcome came, one count per kind of outcome"),
    "Camps/CampMemory.cs:people": ("fixed", 24, P, "the people kept of each remembered camp, four at most (CampStoryMath.KeepPeople) per camp"),
    "Camps/WarCamp.cs:pawns": ("while", 7, P, "a war party's fighters, while it's on the map"),
    # Camps side by side, bands against a camp, old camps' sites (Camps/CampCrowds.cs, CampRaid.cs, CampGround.cs)
    "Camps/CampTracker.cs:camps": ("while", 4, 2600,
                                   "per colony: the camps visiting, one at the usual level, four at most on a huge map at \"How many camps\": Crowded "
                                   "(CampCrowdMath.MostAtOnce); each one's rows (members, plans...) are counted once above, a second to fourth adds as much again"),
    "Camps/CampTracker.cs:raids": ("while", 1, 700, "per colony: a band against a camp, while it is on the map (one per camp at a time, seldom more than one)"),
    "Camps/CampRaid.cs:pawns": ("while", 8, P, "per band: its fighters, eight at most (CampRaids.MakeBand), while it is on the map"),
    "Camps/CampRaid.cs:helpers": ("while", 6, P, "per band: the colonists who fought beside the camp, while the band is on the map"),
    "Camps/CampTracker.cs:grounds": ("fixed", const("Camps/CampGroundMath.cs", "MostSites", 6), 260,
                                     "per colony: old camps' sites, the newest CampGroundMath.MostSites, let go once claimed, taken down or built over"),
    "Camps/CampGround.cs:plans": ("fixed", 6 * 50, 200, "every old site's layout as it was left, its constructions and its beds' places, what it added over the stay too "
                                                      "(about fifty a site, six sites)"),
    "Camps/CampGround.cs:held": ("fixed", const("Camps/CampGroundMath.cs", "MostSites", 6) * const("Camps/CampGroundMath.cs", "MostHolders", 6), 160,
                                 "who held each old site, the newest CampGroundMath.MostHolders of each of six sites"),
    "Camps/CampGround.cs:added": ("fixed", const("Camps/CampGroundMath.cs", "MostSites", 6) * const("Camps/CampGroundMath.cs", "MostHolders", 6)
                                  * const("Camps/CampGround.cs", "MostAdded", 8), V,
                                  "what each holder of an old site put up that still stood when they went (a role's word each), "
                                  "CampGrounds.MostAdded at most per holder, six holders of six sites"),
    "Happenings/Happenings.cs:regulars": ("fixed", 9, R, "visitors the colony keeps up with, five on the road and four peoples' known faces at most (RegularMath.KeepMax), forgotten after half a year or more away"),
    "Animals/HerdStory.cs:lineIds": ("fixed", 60, V, "animals of the herd leader's line (ids), the newest 60 (HerdStory.LineMax)"),
    "Animals/HerdStory.cs:lineGens": ("fixed", 60, V, "their generations, beside the ids"),
    "Animals/HerdStory.cs:sellIds": ("while", const("Animals/HerdStoryMath.cs", "MaxSell", 8), V,
                                     "the yearlings the council chose to sell at the autumn count (ids), HerdStoryMath.MaxSell at most, until sold or a season"),
    "Animals/ResidentBeast.cs:knownIds": ("fixed", 20, V, "wild beasts whose story has closed (ids), the newest 20 (ResidentBeast.KnownMax)"),
    "Camps/Camp.cs:felled": ("while", 60, 30, "where their work was these two days (trees felled, rock mined, plants gathered), during one stay"),
    "Camps/Camp.cs:felledTicks": ("while", 60, V, "with the above"),
    "Camps/Camp.cs:owned": ("while", 40, V, "the camp's goods, pruned of the gone at saving"),
    "Camps/CampWorkday.cs:garden": ("while", 12, 30, "the cells of a camp's garden on a long stay (CampWorkdayMath.GardenCells, a dozen at most), until they go"),
    "Camps/CampMake.cs:placed": ("while", 4, V, "the ingredients a camper set down at their bench for the piece in hand (by reference), while the job lasts"),
    "Camps/CampStore.cs:brought": ("while", 8, V, "the stacks they set down to build with, by id, until back in their packs or used (only those still among their goods)"),
    "Camps/Camp.cs:asksMade": ("while", 15, 40, "asks made of the camp (once each, or once a day), while it stays"),
    "Camps/CampRequests.cs:errandPeople": ("while", 8, P, "those of the camp on an errand into the colony, while it lasts"),
    "Camps/CampRequests.cs:errandLines": ("while", 4, 120, "what they say on the errand, while it lasts"),
    "Camps/CampRequests.cs:stallWares": ("while", 3, P, "a few stacks their trader set out by the gate for a day's stall, while it lasts"),
    "Camps/CampCarry.cs:carries": ("while", 3, R, "what they are bringing over by hand (herbs, milk, a gift, goods bought), one per bearer, gone once set down"),
    "Camps/CampLook.cs:herd": ("while", 5, P, "the camp's animals (CampLookMath.MaxAnimals), while it stays"),
    "Camps/CampLook.cs:props": ("while", 6, P, "goods the camp put out (a few stacks), pruned of the gone, while it stays"),
    "Camps/CampLook.cs:walkSeen": ("while", 4, P, "colonists the farewell round looked in on (the walk's count), while the camp stays"),
    # Wishes kept
    "Wishes/Kept.cs:things": ("fixed", 2, P, "per watch (counted under watches)"),
    "Wishes/Kept.cs:cells": ("fixed", 4, 30, "per watch"),
    "Wishes/Kept.cs:watches": ("window", (15, 0.5), 400, "granted wishes still watched (grace days)"),
    "Wishes/Wish.cs:coSigners": ("fixed", 2, P, "per open wish (counted under wishes)"),
    "Wishes/Wish.cs:petitionMet": ("fixed", 2, P, "per open want in a petition: those of it met before (counted under wishes)"),
    # Aspirations (life goals)
    "Aspirations/Aspirations.cs:all": ("known", 1, 350, "goals of the dead and departed end; finished ones of the dead kept 3 years"),
    "Aspirations/Aspirations.cs:counters": ("known", 3, D, "counters of known pawns"),
    "Aspirations/Aspirations.cs:events": ("window", (30, 1), D, "sparks, 30 days"),
    "Aspirations/Aspirations.cs:inspiredBy": ("known", 0.3, D, "known pawns only"),
    # The council window's memory and the news
    "UI/DilemmaLog.cs:plays": ("fixed", 4, V, "per dilemma record (counted under dilemmas)"),
    "UI/DilemmaLog.cs:started": ("fixed", 2, V, "per dilemma record"),
    "UI/WeekMemory.cs:answers": ("fixed", 4, 160, "answers of every kind whose play-outs are still watched, each only for the days they take (Answers.MaxWatched 40 at most)"),
    "Dilemmas/Answers.cs:plays": ("fixed", 2, V, "per answer watched (counted under answers)"),
    "Dilemmas/Answers.cs:started": ("fixed", 1, V, "per answer watched"),
    "UI/News.cs:waiting": ("cap", (C["NewsWaiting"], 10), 200, "the evening's news, 40 at most, sent each evening"),
    "UI/News.cs:items": ("cap", (C["NewsWaiting"], 10), 200, "per news letter; the game's archive keeps 200 letters"),
    "UI/EventCards/EventCards.cs:plain": ("cap", (const("UI/EventCards/EventCardMath.cs", "MaxPlain", 400), 8), V,
                                          "Rimfolk's plain letters by their ID, so they open as event cards after a load: those still on the stack or in the History tab, the newest 400 (EventCardMath.MaxPlain)"),
    "UI/WeekMemory.cs:pinnedPawns": ("fixed", 0, 40, "colonists pinned before following: read from an older save only, then followed; never written"),
    "UI/WeekMemory.cs:following": ("fixed", const("UI/FollowMath.cs", "Max", 12), 30, "FollowMath.Max: what the player follows, only their clicks, as text forms (\"p123\", \"t55\")"),
    "UI/WeekMemory.cs:pinnedWishes": ("fixed", 2, V, "pins of open wishes"),
    "UI/WeekMemory.cs:dilemmas": ("cap", (C["DilemmaRecords"], 0.5), 1400, "DilemmaLog.MaxRecords; each with what the answer was to do in numbers (about 500 characters, at most 1600), in words (about 400, at most 1200) and the flavour line under it (about 70, at most 200)"),
    "UI/WeekMemory.cs:trustKeys": ("colonists", 1, 40, "a trail per colonist, forgotten after 10 days away"),
    "UI/WeekMemory.cs:trustValues": ("colonists", 1, 25 + 8 * C["TrailDays"], "8 days of trust each"),
    # The events record (Story/EventRecord.cs): one short line per event that came and one a day per reason something was
    # held back, kept 30 days and at most EventRecordMath.MaxLines; the quests are read from the game's own list, not kept.
    "Story/EventRecord.cs:lines": ("window", (const("Story/EventRecordMath.cs", "WindowDays", 30), 3), 60,
                                   "one line (\"tick|kind|name\", about 60 characters) per threat, everyday event, Rimfolk event, council question and god's card, "
                                   "and one a day per held reason; 30 days, at most EventRecordMath.MaxLines (200)"),
    # The times (Story/Times/TimesTracker.cs): the times before (a short record each, with its stages' ticks and the events
    # of its own it kept for the History page's timeline), what came lately by subject (faded each day, one entry a subject
    # at most) and the colony's three leanings.
    "Story/Times/TimesTracker.cs:history": ("cap", (const("Story/Times/TimesTracker.cs", "MaxHistory", 24), 0.05), 420,
                                            "the last 24 times, each its key, days, how it ended, its people, its picture, its stages' ticks and the events it kept"),
    "Story/Times/TimesTracker.cs:marks": ("fixed", 6, 12, "per time: its stages as they began, two numbers each, 16 at most (counted under history)"),
    "Story/Times/TimesTracker.cs:came": ("fixed", const("Story/Times/TimesShowMath.cs", "MaxCame", 6), 40,
                                         "per time: the events of its own kept to show beneath it, \"tick|stage|defName\" (counted under history)"),
    "Story/Times/TimesTracker.cs:seen": ("fixed", 13, D, "one per event subject at most, faded each day"),
    "Story/Times/TimesTracker.cs:leaning": ("fixed", 3, D, "the colony's leaning: gods, war, trade"),
    # The colony's dead while a time runs (who, when, how, the people who killed them), so the time counts only its own:
    # begun with each time, let go as it ends, at most TimesStoryMath.MaxDeaths (the oldest not its own let go first).
    "Story/Times/TimesTracker.cs:deathLog": ("cap", (const("Story/Times/TimesStoryMath.cs", "MaxDeaths", 16), 0.05), 90,
                                             "the colony's dead in the running time only, 16 at most, each its tick, name, how and killer's people"),
    "Scenarios/Scenarios.cs:events": ("fixed", 3, 40, "a scenario part's events"),
    "Scenarios/ScenarioParts.cs:days": ("fixed", 3, 150, "a scenario part's days, fixed by the scenario"),
    "Scenarios/ScenarioParts.cs:offices": ("fixed", 4, 40, "a scenario part's seats, fixed by the scenario"),
    # Quirks
    "Quirks/Quirks.cs:quirks": ("colonists", 2, 200, "2 per colonist, the dead and discarded dropped"),
    "Quirks/Quirks.cs:luckyPast": ("cap", (C["LuckyPast"], 0.05), 150, "LuckyItems.MaxPast"),
    "Quirks/Quirks.cs:downedTick": ("colonists", 0.5, D, "within the longest quirk window"),
    "Quirks/Quirks.cs:battleTick": ("colonists", 1, D, "within the longest quirk window"),
    # Marks on a person's character (what the marks watch for; the marks themselves are kept on the persona)
    "Persona/Marks.cs:watches": ("colonists", 1, 120, "one per person watched; known pawns only, empty ones dropped"),
    "Persona/Marks.cs:fights": ("colonists", 8, V, "the last 8 fights won per person, a year at most"),
    "Persona/Marks.cs:addictions": ("colonists", 0.3, 40, "the addictions they have now"),
    "Persona/Marks.cs:once": ("known", 0.3, 40, "skills mastered; known pawns only, 800 at most"),
    # Faith among the colony's people (a colonist's faith moments, a faith's demands watched, crises waiting to be felt)
    "Faith/FaithPeople.cs:people": ("colonists", 1, 160, "one per colonist whose faith moved or is watched; known pawns only, empty records dropped daily and at saving"),
    "Quirks/Quirks.cs:practice": ("colonists", 1, 160, "one per colonist who works, keeps late or early hours or lives under rock; dead and departed dropped daily and at saving, faded-out ones removed"),
    "Quirks/Practice.cs:kinds": ("fixed", const("Quirks/Practice.cs", "MaxKinds", 8), 30, "per colonist: the kinds of work they've done lately, 8 at most (counted under practice)"),
    "Quirks/Practice.cs:hours": ("fixed", const("Quirks/Practice.cs", "MaxKinds", 8), 20, "per colonist: hours at each kind of work, in step with kinds (counted under practice)"),
    "Faith/FaithPeople.cs:leanings": ("fixed", const("Faith/LeaningMath.cs", "MaxLeanings", 6), 120, "per colonist: the ideoligions they're drawn to, the strongest 6 at most, faded ones forgotten daily (counted under people)"),
    "Faith/FaithPeople.cs:notes": ("fixed", const("Faith/FaithPeopleMath.cs", "MaxNotes", 5), 170, "per colonist: the newest faith moments, 120 days at most (counted under people)"),
    "Faith/FaithPeople.cs:waiting": ("cap", (COLONISTS, 0.15), 140, "crises waiting to be felt: one per kind per colonist, let go after 6 days"),
    # A person's record (sides moved, marks, views) and what pairs went through together
    "Persona/PersonaTracker.cs:peopleSaved": ("known", 0.6, 100 + 2 * C["PersonaAxes"] * V + C["PersonaMarks"] * 0.6 * 200 + 24 * 70,
                                       "the colony's own people the game still knows; empty records dropped at saving"),
    "Persona/PawnPersona.cs:l": ("fixed", C["PersonaAxes"], V, "per person: one per side (counted under people)"),
    "Persona/PawnPersona.cs:d": ("fixed", C["PersonaAxes"], V, "per person: one per side, fading (counted under people)"),
    "Persona/PawnPersona.cs:marks": ("fixed", C["PersonaMarks"], 200, "per person: PawnPersona.MaxMarks, each let go after its keeping (counted under people)"),
    "Persona/PawnPersona.cs:stances": ("fixed", 24, 70, "per person: one per topic (23), and per newcomer for 60 days (counted under people)"),
    "Persona/PersonaTracker.cs:memories": ("cap", (C["SharedMemories"], 5), 320, "PersonaTracker.MaxMemories, 8 per pair and 3 of a kind; past it by 60 the faintest go at once; faded ones and those of people the game no longer knows dropped at saving"),
    "Social/Talk/TalkTracker.cs:notes": ("cap", (C["TalkNotes"], 4), 200, "the talk's news: TalkTracker.MaxNotes, a month at most"),
    # Traits that change (the changes made, and what each colonist is watched for)
    "Persona/TraitChanges.cs:changes": ("cap", (const("Persona/TraitChanges.cs", "MaxChanges", 200), 0.1), 1200, "known pawns only, 8 per person, 200 at most; with their story"),
    "Persona/TraitChanges.cs:absorbed": ("fixed", 8, V, "per change: how the trait moved each side (counted under changes)"),
    "Persona/TraitChanges.cs:watches": ("colonists", 1, 3400, "one per colonist with its deeds and ten snapshots; known pawns only"),
    "Persona/TraitChanges.cs:tallies": ("fixed", 10, 80, "per colonist: deeds, memories (therapy sessions), marks (long peaces, fight marks, hungry seasons), food binges and the days they fought up close or at range (TraitGainMath) counted, 240 days, 12 per kind (counted under watches)"),
    "Persona/TraitChanges.cs:snapshots": ("fixed", 10, 60, "per colonist: 10 snapshots, every ten days (counted under watches)"),
    "Persona/TraitChanges.cs:values": ("fixed", 3, D, "per snapshot: the records a pace reads (counted under watches)"),
    "Persona/TraitChanges.cs:once": ("fixed", 3, 40, "the changes that come once in a colony's life (psychopath, cannibal, a psychopath's way out)"),
    # The world
    # A journey planned ahead (Journeys/Journeys.cs): one plan at a time, gone when they set off or it's called off.
    "Journeys/Journeys.cs:plans": ("fixed", 1, 200, "one plan per home at most, until it sets off (one home in the model)"),
    "Journeys/Journeys.cs:travellers": ("fixed", COLONISTS, P, "the one plan's travellers, until they set off"),
    "Journeys/Journeys.cs:animals": ("fixed", 10, P, "the animals they bring"),
    "Journeys/Journeys.cs:packing": ("fixed", 20, 130, "the packing list: food, medicine, beds, tents, feed, what the player added from the stores and the suggestions they took off"),
    "Journeys/Journeys.cs:done": ("fixed", COLONISTS * 6, V, "the last hours' steps each traveller has done (six steps)"),
    "Journeys/Journeys.cs:roadFood": ("fixed", COLONISTS, 160, "travellers eating by the road's food policy, with their own to go back to at home (a pawn and two policy references)"),
    "Journeys/Journeys.cs:slots": ("fixed", COLONISTS * 12, 140, "timetable hours changed for the last day (24 at most each, the night and the free hours about half), put back when they set off"),
    "World/FactionMemory.cs:deeds": ("fixed", 12 * 12, 200, "12 deeds per people (12 peoples), fading out"),
    "World/FactionMemory.cs:notes": ("window", (C["KinNoteDays"], 1), 200, "who tended or freed whom: 30 days, 60 at most, dropped when the stranger dies"),
    # The neighbours by name and letters to them (World/Notables.cs, NeighbourLetters.cs). Each notable is also a pawn
    # the world keeps (about 15 KB in the world's own part of the save), only while they matter: the towns within reach
    # (six at most, four roles each) and ten faces met, let go when out of reach or forgotten.
    "World/Notables.cs:notables": ("fixed", C["NotableTowns"] * 4 + C["NotableFaces"], 2600,
                                   "the towns' head, heir, envoy and trader (NotableMath.MaxNear + MaxDealt towns) and NotableMath.MaxAcquaintances faces met; with their notes and regards "
                                   "(a save that handed colonies over has four more for each town the colony was, HandOverMath.MaxTowns at most)"),
    "World/Notables.cs:notes": ("fixed", C["NotableMemory"], 160, "per notable: NotableMath.MaxMemory lines, the oldest go (counted under notables)"),
    "World/Notables.cs:regards": ("fixed", C["NotableRegards"], 100, "per notable: NotableMath.MaxRegards colonists, the faded dropped daily (counted under notables)"),
    "World/Notables.cs:lastKeys": ("fixed", 7, V, "per notable: one per purpose of a letter, and the last gift with an answer (counted under notables)"),
    "World/Notables.cs:lastTicks": ("fixed", 7, V, "per notable: one per purpose of a letter, and the last gift with an answer (counted under notables)"),
    "World/Notables.cs:done": ("fixed", 12, 40, "per notable: losses mourned, the newest 12 (counted under notables; warnings are their people's since 10 November 2026)"),
    # Each letter carries its fields and flags; "bringing" (since 10 November 2026) is set while its writer carries it to
    # the mailbag, an hour or so and four at most (PostMath.BringFallbackTicks), and cleared once it is in; "passTo" and
    # "passed" (since 10 November 2026) say whom a town's matter given to someone else is passed on to (World/LetterRoutes.cs).
    "World/Notables.cs:letters": ("cap", (C["PostOpen"] + 3, 0.5), 590,
                                  "letters and calls under way, PostMath.MaxOpen at once with the post (NotableMath.MaxOpen without); ended ones kept two days; "
                                  "the bringing flag while the writer carries one to the mailbag, cleared once in; the head a town's matter is passed on to"),
    # An answer with nobody to carry it (no people at peace left to send a messenger) keeps what it sends with the letter
    # until its road back is done, a few days at most, then sets it down (World/NeighbourLetters.cs, Hold; 11 November
    # 2026): a gift or the help asked for, a few stacks, in one letter at a time at most, almost always none.
    "World/NeighbourLetters.cs:heldThings": ("fixed", 2, 400, "per letter whose answer nobody can carry: what it sends, a few stacks, until its road back is done (counted under letters)"),
    # The post (Post/PostBook.cs): mail for the colony waiting for a carrier, each home's regular post, the colony's riders out.
    "Post/PostBook.cs:incoming": ("cap", (C["PostIncoming"], 1), 700, "answers and the world's letters waiting for a carrier: PostMath.MaxIncoming at most (the oldest goes by messenger), each gone once it opens"),
    "Post/PostBook.cs:rounds": ("fixed", 1, 120, "one regular post a home (one home in the model): when it next comes, the rider's group while here"),
    "Post/PostBook.cs:rides": ("cap", (COLONISTS / 4, 0.1), 600, "the colony's own riders out with a letter, until they're home: one a letter, a few at most"),
    "Post/PostBook.cs:packs": ("cap", (COLONISTS / 4, 0.1), 160, "the supplies packed for each letter going with the colony's own rider, from the send until they're home or it goes back in the bag: one a ride"),
    "Post/RiderPacks.cs:lines": ("fixed", 6, 90, "per pack of the rider's supplies: the lines taken (food, medicine, drugs, feed, a few added), counted under packs"),
    # Dealings with whole peoples and towns, pen friends, the world's letters (Dealings/DealingBook.cs, a game component of
    # its own: an older save starts it empty).
    "Dealings/DealingBook.cs:deals": ("cap", (C["Deals"], 0.4), 420,
                                      "dealings asked, under way and closed: closed ones kept 60 days (a work built together kept while it stands), DealingBook.MaxDeals at most"),
    "Dealings/DealingBook.cs:friends": ("cap", (C["PenFriends"] * 2, 0.1), 160,
                                        "one per notable the colony exchanged letters with, a friend or not yet; the gone let go daily (DealingMath.MaxFriends friends)"),
    "Dealings/DealingBook.cs:letters": ("fixed", C["PenLetters"], V, "per notable exchanging letters: when each passed, DealingMath.MaxExchanges at most (counted under friends)"),
    "Dealings/DealingBook.cs:asks": ("cap", (C["WorldWaiting"] + 6, 0.15), 260,
                                     "the world's letters waiting for an answer (DealingMath.MaxWaiting at once) and answered ones kept a month"),
    # The colony's hired work (Services/ServiceBook.cs, a game component of its own: an older save starts it empty): its
    # requests (a bounty posted, or an offer brought unasked) with their offers, the contracts made from them, and the enemy
    # groups staying on a home's land. Closed ones are kept 30 days, ServiceMath.MaxClosed at most; one open at a time.
    "Services/ServiceBook.cs:requests": ("cap", (const("Services/ServiceMath.cs", "MaxClosed", 8) + 1, 0.1), 320,
                                         "requests open (one at a time) and closed, closed ones kept 30 days, ServiceMath.MaxClosed at most"),
    "Services/ServiceBook.cs:contracts": ("cap", (const("Services/ServiceMath.cs", "MaxClosed", 8) + 1, 0.08), 380,
                                          "contracts under way (one at a time) and closed, closed ones kept 30 days, ServiceMath.MaxClosed at most"),
    "Services/ServiceBook.cs:stays": ("cap", (const("Services/BountyMath.cs", "MaxStays", 8), 0.5), 160,
                                      "the enemy groups on each home's land while they stay, BountyMath.MaxStays a home at most, let go when they are gone"),
    "Services/ServiceBook.cs:offers": ("fixed", const("Services/ServiceMath.cs", "MaxOffers", 6), 220,
                                       "per request: the peoples' answers, ServiceMath.MaxOffers at most (counted under requests)"),
    "Services/ServiceBook.cs:targets": ("fixed", 12, P, "per request or contract: the enemies it is on, a group or those on the land (counted under requests)"),
    # Guards on contract and escorts (Services/Guards.cs, Escorts.cs): each contract's band (ServiceMath.GuardsMost at most), the
    # beds marked for guards in the colony's beds, the colony's people of the caravan an escort goes with; and the beds the
    # colony marked for hired guards at its homes (the bed's button), the destroyed let go when saved.
    "Services/ServiceBook.cs:pawns": ("fixed", const("Services/ServiceMath.cs", "GuardsMost", 6), P,
                                      "per contract of guards or escorts: the band, ServiceMath.GuardsMost at most (counted under contracts)"),
    "Services/ServiceBook.cs:beds": ("fixed", const("Services/ServiceMath.cs", "GuardsMost", 6), P,
                                     "per contract of guards in the colony's beds: the beds marked for them (counted under contracts)"),
    "Services/ServiceBook.cs:party": ("fixed", 8, P, "per escort's contract: the colony's people of the caravan they go with (counted under contracts)"),
    "Services/ServiceBook.cs:guardBeds": ("cap", (12, 0.05), P, "the colony's beds marked for hired guards, a barracks' worth; destroyed beds let go when saved"),
    # Hired work and skills (Services/Hands*.cs): each request's and contract's work order, kept with it (counted under
    # requests and contracts): a master's students and what each learnt, a tamer's tries at each animal named; and the
    # blueprints the colony marked for hired builders, let go once built (ServiceBook.Tidy).
    "Services/ServiceBook.cs:students": ("fixed", const("Services/ServiceMath.cs", "StudentsMost", 4), P,
                                         "per master's request or contract: the students named, ServiceMath.StudentsMost at most (counted under requests and contracts)"),
    "Services/ServiceBook.cs:learnt": ("fixed", const("Services/ServiceMath.cs", "StudentsMost", 4), V,
                                       "per master's contract: what each student learnt, one each (counted under contracts)"),
    "Services/ServiceBook.cs:tries": ("fixed", 7, V, "per tamer's contract: the tries at each animal named, three wild and four to train at most (counted under contracts)"),
    # Hired help with the world and goods (Services/Messengers.cs): the ids of the colony's letters a hired messenger carries,
    # ServiceMath.MessengerLettersMost at most, kept with the request and the contract (counted under them).
    "Services/ServiceBook.cs:letters": ("fixed", const("Services/ServiceMath.cs", "MessengerLettersMost", 4), V,
                                        "per messenger's request or contract: the letters they carry, ServiceMath.MessengerLettersMost at most (counted under requests and contracts)"),
    "Services/ServiceBook.cs:buildMarks": ("cap", (40, 0.1), 90,
                                           "the blueprints marked for hired builders, a project's worth; let go once built or taken away, and when their map goes"),
    # The colony's own people for hire (Services/Lend*.cs): the terms kept with the request and the contract (counted under
    # them): those put forward and those who went, LendMath.MostSent at most, with each one's state, outcome and line; and the
    # colony's name for its work, one by people and kind, LendMath.MaxNames at most, faded ones let go.
    "Services/LendBook.cs:who": ("fixed", const("Services/LendMath.cs", "MostSent", 3), P,
                                 "per posting of the colony's people: those put forward, LendMath.MostSent at most (counted under requests and contracts)"),
    "Services/LendBook.cs:went": ("fixed", const("Services/LendMath.cs", "MostSent", 3), P,
                                  "per contract of the colony's people: those who went, LendMath.MostSent at most (counted under contracts)"),
    "Services/LendBook.cs:fates": ("fixed", const("Services/LendMath.cs", "MostSent", 3), V, "per contract: each one's state (counted under contracts)"),
    "Services/LendBook.cs:outcomes": ("fixed", const("Services/LendMath.cs", "MostSent", 3), V, "per contract: how each one's work turned out (counted under contracts)"),
    "Services/LendBook.cs:lines": ("fixed", const("Services/LendMath.cs", "MostSent", 3), 140, "per contract: the line each brought home, for the last letter (counted under contracts)"),
    "Services/ServiceBook.cs:names": ("cap", (const("Services/LendMath.cs", "MaxNames", 120), 0.3), 150,
                                      "the colony's name for its work, one by people and kind of work it did for them; faded ones let go, LendMath.MaxNames at most"),
    "Services/HandsJobs.cs:taken": ("fixed", 0, P, "a hired doctor's job: the colony's medicine or an operation's parts in their pack, only while the job runs (saved with the pawn's job, a few at most)"),
    # Talks that win a slave over (Slaves/SlaveTalks.cs, a game component of its own: an older save starts it empty): one
    # record a slave set to be won over or talked with; let go when they are freed, sold, gone or dead, and the oldest past
    # SlaveTalksMath.MaxRecords.
    "Slaves/SlaveTalks.cs:records": ("cap", (const("Slaves/SlaveTalksMath.cs", "MaxRecords", 40), 0.05), 160,
                                     "one per slave in talks or talked with, let go once they are no longer the colony's slave, SlaveTalksMath.MaxRecords at most"),
    # Letters written out in full, kept to be read again (Letters/LetterBook.cs, a game component of its own): one exchange a
    # letter of the colony's or of theirs (about one every two or three days in a busy game), its pages (three at most) each
    # capped at LetterFormMath.MaxKept characters and MaxNote for the narrator's lines; the newest MaxPerNotable with any one
    # notable and MaxExchanges in all. A page of a letter is about 1300 bytes in the save, an exchange two of them. A long
    # letter (10 November 2026: a story, a poem, a long letter in parts...) is kept to LetterFormMath.MaxKeptLong characters,
    # the newest LetterBook.MaxLong of them (older ones cut to MaxKept): at most about 16 x 6,000 bytes more, spread here
    # over the exchanges as 1,600 bytes each.
    "Letters/LetterBook.cs:exchanges": ("cap", (C["LetterExchanges"], 0.4), 4300,
                                        "letters exchanged with the world, kept to be read: LetterBook.MaxExchanges at most (the newest LetterBook.MaxPerNotable with any one notable), each two or three pages, the newest LetterBook.MaxLong long letters whole"),
    # The long pieces written into letters (a poem, a sermon, a story's parts, a raid's account, a chronicle's items),
    # remembered by their first words so none comes round again soon (Letters/LetterBook.cs, LetterKindMath.Remember):
    # about two a long letter, LetterKindMath.MaxUsed at most, the oldest let go.
    # A correspondence that builds up (Letters/LetterBook.cs, Letters/LetterThreadMath.cs, 11 November 2026): one record a
    # notable written with (letters each way and when, the warmest regard, who of the colony writes to them), the longest
    # quiet let go past LetterBook.MaxCorrespondences; its threads (what a letter said that a later one takes up: a key, a
    # name, a few numbers), LetterThreadMath.MaxThreads at most, let go after 40 to 240 days. About one new correspondent a
    # week in a busy game; a record with its threads is about 1,500 bytes.
    "Letters/LetterBook.cs:correspondences": ("cap", (C["LetterCorrespondences"], 0.15), 1500,
                                      "each correspondence as it builds up: LetterBook.MaxCorrespondences at most, the longest quiet let go"),
    "Letters/LetterBook.cs:threads": ("fixed", C["LetterThreads"], 150,
                                    "per correspondence: its threads, LetterThreadMath.MaxThreads at most, stale ones let go (counted under correspondences)"),
    "Letters/LetterBook.cs:used": ("cap", (C["LetterUsed"], 0.5), 80,
                                   "the long pieces written into letters, by their first words: LetterKindMath.MaxUsed at most, the oldest let go"),
    "Letters/LetterBook.cs:pages": ("fixed", 3, 1300, "per exchange: the colony's letter and theirs, or theirs first, the reply and their thanks; each capped (counted under exchanges)"),
    "World/Notables.cs:losses": ("fixed", 12, 120, "deaths among the neighbours the colony knows of, 30 days, 12 at most"),
    "World/Notables.cs:warned": ("fixed", const("World/WarnMath.cs", "MaxKept", 60), 160,
                                 "threats each people was warned of (World/Warnings.cs): WarnMath.MaxKept, 30 days or while the threat stands"),
    "World/Notables.cs:known": ("fixed", const("World/WarnMath.cs", "MaxKnown", 40), 70, "threats heard of in talk with outsiders: WarnMath.MaxKnown, 30 days"),
    # Places heard of (World/HeardPlaces.cs, since 10 November 2026): each place a piece of news named, told in talk or a
    # letter's news, its card's key, the news line, who told it, through whom and when; one mark a place, the oldest go.
    "World/Notables.cs:places": ("fixed", const("World/HeardPlaceMath.cs", "Max", 24), 260,
                                 "places heard of in talk or a letter's news, marked on the maps: HeardPlaceMath.Max, 60 days (HeardPlaceMath.KeepDays)"),
    "World/Notables.cs:seen": ("fixed", 6, 120, "visitors and traders seen at the colony until they're home, 6 at most, three days"),
    # Talking with outsiders (Outsiders/OutsiderBook.cs): one line a colonist and outsider who did something together,
    # the favours asked for a people's next visit, the good words promised. Meals and bouts under way aren't saved.
    "Outsiders/OutsiderBook.cs:pairs": ("fixed", C["OutsiderPairs"], 330,
                                        "OutsiderBook.MaxPairs pairs, the longest quiet go first; the gone dropped after 30 days"),
    "Outsiders/OutsiderBook.cs:last": ("fixed", 16, V, "per pair: when they last did each of the 16 things (counted under pairs)"),
    "Outsiders/OutsiderBook.cs:oldFavours": ("fixed", 0, 220, "an older save's favours, read on load and moved into the world ledger (Favour ties); never saved again"),
    "Outsiders/OutsiderBook.cs:oldWords": ("fixed", 0, 180, "an older save's good words, read on load and moved into the world ledger (Promise ties); never saved again"),
    # Conversations with outsiders (Outsiders/OutsiderTalk.cs): their earlier talks' marks, the pieces said, the last
    # subjects; each outsider's visit (patience, gifts, asks); a town's news heard; the world's wars as seen.
    "Outsiders/OutsiderBook.cs:marks": ("fixed", C["OutsiderMarks"], 70, "per pair: OutsiderTalkMath.MaxMarks, one per key, the oldest go (counted under pairs)"),
    "Outsiders/OutsiderBook.cs:said": ("fixed", C["OutsiderSaid"], 40, "per pair: OutsiderTalkMath.MaxSaid pieces said, newest last (counted under pairs)"),
    "Outsiders/OutsiderBook.cs:topics": ("fixed", 3, V, "per pair: the subjects of the last 3 talks (counted under pairs)"),
    "Outsiders/OutsiderBook.cs:visits": ("fixed", C["OutsiderVisits"], 200, "OutsiderBook.MaxVisits outsiders met lately, let go 3 days after they leave"),
    "Outsiders/OutsiderBook.cs:asks": ("fixed", 8, 40, "per visit: the last 8 asks made of them (counted under visits)"),
    "Outsiders/OutsiderBook.cs:heard": ("fixed", C["OutsiderHeard"], 220, "OutsiderTalkMath.HeardMax news heard, all towns, 60 days at most"),
    "Outsiders/OutsiderBook.cs:wars": ("fixed", C["OutsiderWars"], 160, "OutsiderBook.MaxWars wars between other peoples, the ended let go after 60 days"),
    # Hospitality's guests helping out (Integrations/GuestHelp.cs, a game component of its own): one record per guest
    # staying (a few parties; GuestHelpMath.MaxGuests at most), let go at the pass after they leave and never saved once
    # gone; inside each, the kinds of work they said why they took up and the work types turned on for a trouble or a thanks day.
    "Integrations/GuestHelp.cs:guests": ("while", min(10, C["GuestHelpGuests"]), 320,
                                         "one record per Hospitality guest staying (GuestHelpMath.MaxGuests at most), let go when they leave"),
    "Integrations/GuestHelp.cs:told": ("fixed", C["GuestHelpTold"], 30,
                                       "per guest: the kinds of work they said why they took up, GuestHelpMath.MaxTold at most (counted under guests)"),
    "Integrations/GuestHelp.cs:enabled": ("fixed", C["GuestHelpEnabled"], 30,
                                          "per guest: work types turned on for a trouble or a thanks day while it lasts, GuestHelpMath.MaxEnabled at most (counted under guests)"),
    # Reputation and gossip
    "Social/Gossip/ReputationTracker.cs:deeds": ("cap", (min(220, 10 * COLONISTS), COLONISTS * 0.3), 300, "10 per colonist, 220 in all, faded ones dropped"),
    "Social/Gossip/Deed.cs:heard": ("cap", (min(220, 10 * COLONISTS) * 10, COLONISTS * 3), 110, "who knows each deed (30 at most a deed), with its deed"),
    "Social/Gossip/ReputationTracker.cs:told": ("colonists", 1, 60, "one packed number per colonist, the gone dropped daily"),
    "World/WorldSituation.cs:flags": ("fixed", 4, 40, "per situation (counted under active and history)"),
    "World/WorldSituation.cs:deeds": ("fixed", 4, 40, "per situation"),
    "World/WorldSituation.cs:beats": ("fixed", 4, 200, "per situation"),
    "World/WorldSituation.cs:sufferers": ("fixed", 4, P, "per situation"),
    "World/WorldSituation.cs:held": ("fixed", 4, P, "per situation"),
    "World/WorldSituation.cs:numbers": ("fixed", 4, D, "per situation"),
    "World/WorldSituation.cs:followUps": ("fixed", 2, 40, "per past situation: what followed from it, once per def (counted under history)"),
    # What came of a running world event, for the World events page: its letters and the colony's answers, the newest
    # WorldEventsMath.MaxSteps kept (a title, a sentence or two, the answer, what it changed and the colony's goods and
    # silver it moved, a short line: about 490 bytes each).
    "World/WorldSituation.cs:steps": ("fixed", C["SituationsActive"] * const("World/WorldEventsMath.cs", "MaxSteps", 16), 490,
                                      "per running situation: its letters and answers with the goods and silver each moved, WorldEventsMath.MaxSteps at most"),
    "World/WorldSituations.cs:active": ("fixed", C["SituationsActive"], 2000, "2 running, with the words of their start letters"),
    "World/WorldSituations.cs:history": ("cap", (40, 0.1), 690, "40 past, each with the colony's part, how it ended in words and the goods and silver it moved"),
    "World/WorldSituations.cs:lastEnded": ("defs", ("WorldSituationDef", 1), D, "one per situation def"),
    # Rimfolk's events
    "Happenings/Happenings.cs:group": ("fixed", 1, 300, "per raid or visit (counted with them)"),
    "Happenings/Happenings.cs:things": ("fixed", 3, P, "per departed record"),
    "Happenings/Happenings.cs:touched": ("fixed", 3, P, "per visit"),
    "Happenings/Happenings.cs:raids": ("cap", (5, 0.05), 400, "until they come"),
    "Happenings/Happenings.cs:departed": ("window", (120, 0.05), 400, "the departed 2 years"),
    "Happenings/Happenings.cs:oldGrudges": ("fixed", 0, 200, "an older save's grudges, read on load and moved into the world ledger (one Grudge tie per people); never saved again"),
    "Happenings/Happenings.cs:visits": ("window", (30, 0.2), 300, "visits a month"),
    "Happenings/Happenings.cs:memos": ("window", (180, 0.3), 200, "memos 3 years (children's 10), used ones a day"),
    "Happenings/Happenings.cs:seenQuests": ("fixed", 60, V, "quests the game still keeps"),
    "Happenings/Happenings.cs:timers": ("fixed", 1, D, "Rimfolk's own event timer, one per home (one home here); a home lost takes its timer with it"),
    # Homes (Lean/Homes.cs)
    "Lean/Homes.cs:ties": ("colonists", 1, 140, "one per colonist who has been on a home: the last home they lived on; the dead, discarded and those no longer the colony's dropped hourly"),
    "Lean/Homes.cs:known": ("fixed", 1, V, "the homes at the last hourly look (their settlements' ids), one per home"),
    # A fresh start in the same world (Colonies/HomesFounding.cs, on the homes' component): written only while one is under
    # way or has something still to come, so a save of one colony writes none of it.
    "Colonies/HomesFounding.cs:foundings": ("while", 1, 520, "a fresh start under way, one at a time, let go once its colony stands and what comes after is done "
                                            "(the newcomers chosen or their call let go after 10 days, the first night, the old colony abandoned)"),
    "Colonies/HomesFounding.cs:party": ("while", 8, P, "per founding: who goes from the colony (counted under foundings)"),
    "Colonies/HomesFounding.cs:sentAgainst": ("while", 4, P, "per founding: those sent against their wish (counted under foundings)"),
    "Colonies/HomesFounding.cs:keptAgainst": ("while", 4, P, "per founding: those kept against their wish (counted under foundings)"),
    "Colonies/HomesFounding.cs:scenarioPeople": ("while", 6, P, "per founding with a scenario's start: its people at the new colony (the newcomers and the children in "
                                                 "their care, ScenarioStartMath.MaxPeople at most and the scenario's wards), written only from their arrival "
                                                 "until Rimfolk's own parts are set up, an hour once they are there or a day at most (counted under foundings)"),
    "Colonies/HomesFounding.cs:asks": ("while", 6, 120, "those sent or kept against their wish who may ask once to move, for the season after a founding "
                                       f"(FoundingMath.AskMoveToDays, {const('Colonies/FoundingMath.cs', 'AskMoveToDays', 15):.0f} days)"),
    # Two councils become one (Colonies/HomesMerge.cs, on the homes' component, release 4): written only while a colony's home
    # is lost with its people to come to another home, and through the merge's first season, so a save of one colony writes none.
    "Colonies/HomesMerge.cs:merges": ("while", 1, 360, "a colony whose home was lost while its people come to live at another, then the merge's first season "
                                      f"(at most {const('Colonies/ManyColoniesMath.cs', 'MaxMerges', 24):.0f}, one per home lost; let go after the old council's 30 days "
                                      "if nobody of theirs settles)"),
    "Colonies/HomesMerge.cs:people": ("while", 8, P, "per merge: the old colony's people as its home was lost (counted under merges)"),
    "Colonies/HomesMerge.cs:newcomers": ("while", 8, P, "per merge: those of them who came (counted under merges)"),
    # Each colony its own character (Character/ColonyCharacters.cs, release 4): the seat's is the one "character" a save always
    # had; the others' (five ways, thirty changes, the traits' rates, under 2 KB a home) only with a home beside the seat.
    "Character/ColonyCharacters.cs:others": ("fixed", 0, 1800, "one per home beside the seat, a lost home's kept 30 days (ColonyStateMath.KeepLostDays); "
                                             "none with one colony, as modelled here"),
    "Character/ColonyCharacters.cs:rest": ("fixed", 0, 1800, "the same characters as they are read on load (counted under others)"),
    # A colony handed over (Colonies/HomesHandOver.cs, on the homes' component): written only while one is under way (the
    # meeting, the day set, the ceremony, those who go leaving), one at a time, so a save with none writes nothing.
    "Colonies/HomesHandOver.cs:handOvers": ("while", 1, 640, "a hand-over under way, one at a time, let go once the town is made or it is called off "
                                            "(with the same act's founding inside until it sets out)"),
    "Colonies/HomesHandOver.cs:going": ("while", 8, P, "per hand-over: who goes (counted under handOvers)"),
    "Colonies/HomesHandOver.cs:staying": ("while", 12, P, "per hand-over: who stays (counted under handOvers)"),
    "Colonies/HomesHandOver.cs:sentAgainst": ("while", 4, P, "per hand-over: those sent against their wish (counted under handOvers)"),
    "Colonies/HomesHandOver.cs:keptAgainst": ("while", 4, P, "per hand-over: those kept against their wish (counted under handOvers)"),
    # The towns the colony was (World/Ledger/LedgerFormers.cs, on the world ledger): written once a colony is handed over.
    "World/Ledger/LedgerFormers.cs:formerRecords": ("cap", (const("Colonies/HandOverMath.cs", "MaxTowns", 6), 0.005), 420,
                                                    "one per colony handed over, HandOverMath.MaxTowns at most (the oldest whose town is gone goes); "
                                                    "none in a save that never handed one over"),
    "World/Ledger/LedgerFormers.cs:formers": ("while", 12, P, "per town the colony was: the colony's former people who stayed (counted under formerRecords)"),
    # The colony as it was left (Colonies/TownLayout.cs, release 2b), on each town the colony was's record: its grids saved as
    # the game saves its own (bytes, deflated; LayoutMath.TypicalBytes about a mid-game base, LayoutMath.MaxBytes at most,
    # roofs then floors let go past it) and its table of def names, modelled here as one entry a town; the beds kept with it.
    "Colonies/TownLayout.cs:table": ("cap", (const("Colonies/HandOverMath.cs", "MaxTowns", 6), 0.005),
                                     const("Colonies/TownAfterMath.cs", "TypicalBytes", 20 * 1024) + 60 * 40,
                                     "per town the colony was: its kept layout, the grids deflated and the def names (64 KB at most a town); none for a town "
                                     "handed over before release 2b"),
    "Colonies/TownLayout.cs:beds": ("while", 12, 25, "per kept layout: the beds of those who stayed (counted under formerRecords)"),
    "Colonies/TownLayout.cs:sleepers": ("while", 12, P, "per kept layout: who sleeps in each (counted under formerRecords)"),
    # Another landing site (Colonies/LandingRecord.cs, on the council's component): the record of the start, written only
    # while the offer is open (LandingMath.OfferDays after a landing), so a save past a new game's first days writes none.
    "Colonies/LandingRecord.cs:kit": ("while", 60, 160, "the starting kit's stacks (a reference, the def and stuff, how many are the kit's, where it came from), "
                                      "a few dozen in a crashlanding; split loads merge back on the stockpile and used-up stacks are let go; "
                                      f"only for the first {const('Colonies/LandingMath.cs', 'OfferDays', 3):.0f} days"),
    "Colonies/LandingRecord.cs:conditions": ("while", 2, V, "the map conditions the scenario set at the start (a cold snap, a fallout), one per def, while the offer is open"),
    # The record of every colony on the world ledger (World/Ledger/LedgerColonies.cs): written once a second colony is founded.
    "World/Ledger/LedgerColonies.cs:colonyRecords": ("cap", (const("Colonies/FoundingMath.cs", "MaxRecords", 24), 0.01), 180,
                                                     "one per colony ever founded once there are two, FoundingMath.MaxRecords at most (the oldest ended ones fold "
                                                     "into the history); none in a save of one colony"),
    # The herd's year and the beast that stays, one per colony (Animals/HerdStory.cs, ResidentBeast.cs; one home in the model)
    "CouncilGameComponent.cs:herds": ("fixed", 1, 420, "one per colony: its herd's leader and line (the line's ids have rows of their own)"),
    "CouncilGameComponent.cs:beasts": ("fixed", 1, 380, "one per colony: the beast that stays on its land (its known ids have rows of their own)"),
    # One calendar per colony (Calendar/CalendarTracker.cs): each calendar's rows are below, sized for one colony
    "Calendar/CalendarTracker.cs:colonies": ("fixed", 1, 120,
                                             "one calendar per colony (one home in the model; a second doubles the calendar's rows), a lost home's kept "
                                             f"{const('Lean/ColonyStateMath.cs', 'KeepLostDays', 30):.0f} days, then let go"),
    # One council per colony (ColonyState.cs): the trackers inside each have rows of their own below, sized for one colony
    "ColonyState.cs:colonies": ("fixed", 1, 160,
                                "one council per colony (one home in the model; a second doubles the council's rows), a lost home's kept "
                                f"{const('Lean/ColonyStateMath.cs', 'KeepLostDays', 30):.0f} days (ColonyStateMath.KeepLostDays), then let go"),
    # The world ledger (World/Ledger/): its own ties. Nothing writes them yet (stage 0 step 3a reads today's stores as
    # views); modelled at a generous pace for when favours, words, grudges, debts and guest kin move in, and stage 2.
    "World/Ledger/WorldLedger.cs:ties": ("cap", (C["LedgerTies"], 1), 260,
                                         "ties between two parties: 3 of a kind per pair, 60 per kind (regard 300), TieRules.MaxTies in all; closed ones dropped after 60 days"),
    # The world's one history, the colony's one record (the chronicle is its view): every chronicle line (8 a day, as
    # the chronicle's old model) and the deeds the peoples remember (a run within a day is one), with their words, and
    # every question's answer (about one a day at most, each with its question, answer, follow-up and how it went: the
    # bigger events); summaries of old seasons are smaller. Other mods' world events (Integrations/World/) add a few a
    # season: only those near a home or touching the colony.
    "World/Ledger/History.cs:events": ("cap", (C["HistoryEvents"], 12), 320,
                                       "HistoryMath.MaxEvents; small ones past 60 days fold into one per actor, kind and season, milestones stay; over it older seasons go first"),
    "World/Ledger/History.cs:values": ("fixed", 1, 40, "per event: a deed's name, or an answer's six values, when it has them (counted under events)"),
    # Persons: every notable, anyone a tie names (the parties to favours, words, claims, regard; a pawn reference and a
    # name), and anyone kept in the world (memos 24, the departed 6, regulars and known faces 9, past camps' people, stories, situations).
    "World/Ledger/LedgerPersons.cs:persons": ("fixed", C["NotableTowns"] * 4 + C["NotableFaces"] + 2 * (C["OutsiderFavours"] + C["OutsiderWords"]) + 10
                                              + 24 + 6 + 9 + 20 + 10, 180,
                                              "every notable, anyone a tie names and anyone kept in the world; the rest go at the day's tidy (LedgerMath.KeepPerson)"),
    "World/Ledger/LedgerPersons.cs:kept": ("fixed", 2, 30, "per person: the reasons they're kept in the world, one per part of Rimfolk (counted under persons)"),
    "World/Ledger/LedgerPersons.cs:townRecords": ("fixed", C["RegionTowns"] + C["NotableFaces"] + 4, 380,
                                                  "the towns in detail within the region map's reach (RegionMath.MaxTownsPerHome a home, one home here), the towns "
                                                  "the notables live in, and a gone town for two years (RegionMath.KeepTown); each with its fortune and founding"),
    # The region's records on the ledger (World/Ledger/LedgerRegion.cs): the founding families of the new towns in detail
    # (a new town within reach every ten days or so, two houses each), and the towns being built within reach.
    "World/Ledger/LedgerRegion.cs:houses": ("cap", (C["RegionTowns"] * C["RegionHouses"], 0.2), 220,
                                            "two founding families per new town in detail (RegionMath.HousesPerTown), going with the town's record (the colony's "
                                            "own houses of release 2d.1 went on 5 November 2026: an older save's are dropped as it loads)"),
    "World/Ledger/LedgerRegion.cs:members": ("fixed", 4, 25, "per house: its members by first name, RegionMath.MembersPerHouse at most (counted under houses)"),
    "World/Ledger/LedgerRegion.cs:foundings": ("cap", (C["RegionFoundings"], 0.1), 260,
                                               "towns being built within reach: RegionMath.MaxFoundings, the oldest first; dropped when built or gone"),
    # Each home's part of the region (World/Region/RegionBook.cs): one per colony, by the colonies' book. Inside it, its
    # raiders' camp (World/Region/RaidersCamp.cs): one at most, about 30 values and two references, no list (the raid's
    # people aren't saved), and the word of the last people paid off; a camp's history is in the history's bound.
    "World/Region/RegionBook.cs:homes": ("fixed", 1, 90 + 900 + 150 + 40, "one per colony (one home in the model): when a founder last wrote to it, its raiders' camp (one at most) "
                                         "and the last word given to keep away, when a town in its reach was last given up, settled again or founded by "
                                         "Rimfolk; a lost home's kept 30 days, its camp gone with it"),
    # World events that follow from ones that ended (World/Region/FollowUps.cs): the warlord's son after each warlord (one
    # every 160 days at most), a town grown after other settlers' year (one every 300 days), each waiting 60 to 240 days;
    # FollowUpsMath.MaxWaiting a home at most, the oldest let go. Each keeps the flags it ended with.
    "World/Region/FollowUps.cs:waiting": ("cap", (C["FollowUpsWaiting"], 0.01), 420,
                                          "follow-ups waiting at a home: FollowUpsMath.MaxWaiting at most, each gone when it starts or 240 days after what it follows"),
    "World/Region/FollowUps.cs:flags": ("fixed", 8, 25, "per follow-up: the flags what it follows ended with (counted under waiting)"),
    # A raiders' camp's fighters from the colony (World/Region/RaidersCamp.cs): while it stands, ColonistMemoryMath.MaxFought.
    "World/Region/RaidersCamp.cs:fought": ("while", C["CampFought"], 40, "the colony's people who fought on a camp's map, while it stands (counted under the home's part of the region)"),
    # The ruins Rimfolk made within reach (World/Region/RiseFallLedger.cs): a town given up every 60 days at most, a fight's
    # ruin now and then; twelve per home's reach (RiseFallMath.MaxRuinsPerHome), each gone after 300 days or settled
    # again, and the fights' ruins waiting for the game's destroyed settlement to go (RiseFallMath.MaxWaiting).
    # Each home's trading posts (World/Region/TradingPost.cs): two at most (TradingPostMath.MaxPerHome), one opened every
    # 60 days at most and a few a year at the generous rate; each a dozen values and a reference, gone with its post.
    "World/Region/TradingPost.cs:posts": ("cap", (C["PostsPerHome"], 0.02), 260,
                                          "per home: the trading posts standing near it, TradingPostMath.MaxPerHome at most, each dropped when it closes"),
    # Each home's hamlet (World/Region/Hamlet.cs): the settlers on their way to it and the colonists who walked them out,
    # HamletMath.MaxSettlers each at most (references, emptied once it stands), and the help it was refused, the newest
    # HamletMath.MaxRefused (a tick each).
    "World/Region/Hamlet.cs:settlers": ("cap", (C["HamletSettlers"], 0.05), 30,
                                        "per home: the settlers of its hamlet on their way, HamletMath.MaxSettlers at most, let go once it stands"),
    "World/Region/Hamlet.cs:escorts": ("cap", (C["HamletSettlers"], 0.05), 30,
                                       "per home: the colonists who walked its hamlet's settlers out, HamletMath.MaxSettlers at most"),
    "World/Region/Hamlet.cs:refused": ("cap", (C["HamletRefused"], 0.05), 12,
                                       "per home: when its hamlet's asks were refused, the newest HamletMath.MaxRefused, none older than a year"),
    # Each home's part of diplomacy that isn't a tie (Diplomacy/DiplomacyBook.cs): one per colony, by the colonies' book;
    # in it their envoy's stay (one at most, about 25 values and three references) and the colony's envoy away (one at
    # most, ten values and two references), and when an envoy was last offered to it.
    "Diplomacy/DiplomacyBook.cs:homes": ("fixed", 1, 90 + 700 + 300 + 40 + 2 * 600, "one per colony (one home in the model): their envoy's stay and the colony's envoy away "
                                         "(one each at most), when an envoy was last offered, the feast with guests under way and the last one; a lost home's kept 30 days"),
    # Its offers for captives (Diplomacy/Ransoms.cs): RansomMath.MaxOffers at most, a few a season at the generous rate
    # (prisoners taken in raids, the game's demands), each a dozen values and three references, dropped once answered and
    # done or its captive is gone.
    "Diplomacy/DiplomacyBook.cs:offers": ("cap", (C["RansomOffers"], 0.1), 320,
                                          "per home: offers for captives either way and exchanges, RansomMath.MaxOffers at most, each dropped once done or its captive gone"),
    # A home's feast with guests (Diplomacy/FeastBook.cs): the one under way and the last one, each with its guests
    # (three at most, a dozen values and two references each), their retinues (two each), its contests (four) and how
    # each went (four, ten values and two references); and the tales of the colony's own at a neighbour's feast (four,
    # each let go within 30 days).
    "Diplomacy/FeastBook.cs:guests": ("fixed", 2 * C["FeastGuests"], 420, "per home: the feast under way and the last one, FeastMath.MaxGuests guests each (counted under homes)"),
    "Diplomacy/FeastBook.cs:retinue": ("fixed", C["FeastRetinue"], 40, "per guest: one or two who walk in with them (counted under homes)"),
    "Diplomacy/FeastBook.cs:contests": ("fixed", C["FeastContests"], 25, "per feast: FeastMath.MaxContests at most (counted under homes)"),
    "Diplomacy/FeastBook.cs:results": ("fixed", C["FeastContests"], 260, "per feast: how each contest went, one each (counted under homes)"),
    "Diplomacy/DiplomacyBook.cs:tales": ("cap", (C["FeastTales"], 0.05), 160,
                                         "per home: who of the colony's won something at a neighbour's feast, FeastMath.MaxTales at most, told once home or let go after 30 days"),
    # Its matches under way (Diplomacy/Matches.cs): MatchMath.MaxPlans at most, each about twenty values and three
    # references, let go at the wedding (a few days on) or when called off; one at a time is usual, a year or so apart.
    "Diplomacy/DiplomacyBook.cs:matches": ("cap", (C["MatchPlans"], 0.1), 520,
                                           "per home: matches under way, MatchMath.MaxPlans at most, each let go at the wedding or when called off"),
    # Its wards and hostages (Diplomacy/Wards.cs, WardsAbroad.cs, Hostages.cs): a ward each way and a hostage each way,
    # WardMath.MaxPerHome at most, each about thirty values and four references, dropped once they are home again (a
    # ward's year a year, a hostage's term a season or a year); one at a time is usual.
    "Diplomacy/DiplomacyBook.cs:wards": ("cap", (C["WardsPerHome"], 1), 900,
                                         "per home: wards and hostages either way, WardMath.MaxPerHome at most, each dropped once they are home again"),
    # Its own vassals (Diplomacy/Vassals.cs): the hamlet once sworn and up to two towns under its protection, each about
    # fifteen values and a reference; a protected town asks once a year at most, and one let go is dropped.
    # The trade pacts whose valuable cart the player picked on purpose (Diplomacy/Pacts.cs, ChosenOnPurpose): one id a live
    # pact, dropped at saving once the pact has ended; a pact or two at a time.
    "Diplomacy/DiplomacyBook.cs:chosenCarts": ("fixed", 2, V, "trade pacts whose valuable cart was picked on purpose, one id a live pact, dropped when it ends"),
    "Diplomacy/DiplomacyBook.cs:vassals": ("cap", (C["VassalsPerHome"], 0.02), 420,
                                           "per home: the hamlet sworn and the towns under its protection, FealtyMath.MaxVassals at most, each dropped once released, broken or gone"),
    "World/Region/RiseFallLedger.cs:ruins": ("cap", (C["RegionRuins"] + C["RegionRuinsWaiting"], 0.03), 190,
                                              "ruins of towns given up or destroyed in a fight within reach: twelve a home's reach, the oldest going first, "
                                              "each gone after 300 days; fights' ruins waiting, six at most"),
    # Peoples that arose during play (Peoples/ArisingBook.cs): one record a people (two references and a few names), one
    # every 40 days at most at the setting's 100% (ArisingMath.GapDays, 20 at 200%), ArisingMath.MaxRecords kept, the oldest
    # of a people no longer standing first.
    "Peoples/ArisingBook.cs:arisen": ("cap", (const("Peoples/ArisingMath.cs", "MaxRecords", 24), 0.05), 320,
                                      "peoples that arose during play: one record each, one every 20 days at the most (the setting at 200%), ArisingMath.MaxRecords kept"),
    # The peoples' own events (Peoples/Events/PeopleEventsBook.cs): one gift of a kind a colonist, twenty days apart at the
    # least (PeopleEventsMath.GiftGapDays), the newest PeopleEventsMath.MaxGifts kept; goods held in trust, one open with the
    # league at a time and PeopleEventsMath.MaxTrusts kept, each its six to ten crates (references and ids) and how each went;
    # the old places the scholars read, PeopleEventsMath.MaxRead kept. A camp's own state (Peoples/Events/PeopleCamps.cs) lives
    # while the camp does: the hostel's few travellers, the post's two hunters on the trail.
    "Peoples/Events/PeopleEventsBook.cs:gifts": ("cap", (const("Peoples/Events/PeopleEventsMath.cs", "MaxGifts", 120), 1 / 20), V,
                                                 "a colonist's gift of a kind once, twenty days apart at the least, PeopleEventsMath.MaxGifts kept"),
    "Peoples/Events/PeopleEventsBook.cs:trusts": ("cap", (const("Peoples/Events/PeopleEventsMath.cs", "MaxTrusts", 4), 1 / 60), 900,
                                                  "goods held in trust: one open with the league at a time, the done ones kept to PeopleEventsMath.MaxTrusts"),
    "Peoples/Events/PeopleEventsBook.cs:read": ("cap", (const("Peoples/Events/PeopleEventsMath.cs", "MaxRead", 30), 1 / 40), V,
                                                "the old places the scholars read, PeopleEventsMath.MaxRead kept"),
    "Peoples/Events/PeopleEventsBook.cs:crates": ("fixed", 10, 40, "per trust: its six to ten crates while they stand (counted under trusts)"),
    "Peoples/Events/PeopleEventsBook.cs:ids": ("fixed", 10, V, "per trust: its crates' ids (counted under trusts)"),
    "Peoples/Events/PeopleEventsBook.cs:fates": ("fixed", 10, V, "per trust: how each crate went that isn't there (counted under trusts)"),
    "Peoples/Events/PeopleCamps.cs:trail": ("fixed", 2, 40, "the lantern post's hunters out on the trail, while the camp stands"),
    "Peoples/Events/PeopleCamps.cs:travellers": ("fixed", 4, 40, "the hostel's travellers resting there now, while the camp stands"),
    # Magic among the peoples (Peoples/Magic/PeoplesMagicWatch.cs): the visitors of the peoples who cast a spell for the colony this
    # visit, by id, dropped when they leave the map, PeoplesMagicMath.MaxCast at most.
    "Peoples/Magic/PeoplesMagicWatch.cs:cast": ("while", 4, V, "the visitors who cast for the colony this visit (once a visit each), dropped when they leave"),
    # Casting on their own (Integrations/MagicAutoCast.cs): the colonists the player switched on with their button, one id
    # each (a click each, a few mages at most), let go once a day when no longer the colony's free people,
    # MagicAutoCastMath.MaxOn at most.
    "Integrations/MagicAutoCast.cs:on": ("cap", (const("Integrations/MagicAutoCastMath.cs", "MaxOn", 60), 0.02), V,
                                         "ids of the colonists who cast damage spells on their own, MagicAutoCastMath.MaxOn at most, let go when no longer the colony's"),
    # The peoples' own events, round 2 (Peoples/Events2/PeopleEvents2Book.cs): the river folk's crossings, one a map,
    # PeopleEvents2Math.MaxCrossings kept, each its few dozen cells; the enclave's terms, one open with a people at a time,
    # PeopleEvents2Math.MaxTerms kept; the names the guild's marks put into blades' labels, PeopleEvents2Math.MaxMarks kept.
    # The enclave's pad (Peoples/Events2/EnclavePad.cs) keeps its pad's cells and the morning's stock while the camp stands.
    "Peoples/Events2/PeopleEvents2Book.cs:crossings": ("cap", (const("Peoples/Events2/PeopleEvents2Math.cs", "MaxCrossings", 4), 1 / 120), 160,
                                                       "the crossings the river folk laid, one a map, PeopleEvents2Math.MaxCrossings kept"),
    "Peoples/Events2/PeopleEvents2Book.cs:cells": ("fixed", 26, V, "per crossing: its water and bank cells, at most 22 and four (counted under crossings)"),
    "Peoples/Events2/PeopleEvents2Book.cs:terms": ("cap", (const("Peoples/Events2/PeopleEvents2Math.cs", "MaxTerms", 6), 1 / 90), 260,
                                                   "the enclave's terms for a part fitted, one open with a people at a time, PeopleEvents2Math.MaxTerms kept"),
    "Peoples/Events2/PeopleEvents2Book.cs:marks": ("cap", (const("Peoples/Events2/PeopleEvents2Math.cs", "MaxMarks", 40), 1 / 45), V,
                                                   "the blades the guild marked with a colonist's name, PeopleEvents2Math.MaxMarks kept"),
    "Peoples/Events2/EnclavePad.cs:pad": ("fixed", 25, V, "the enclave's pad's cells, while its camp stands"),
    "Peoples/Events2/EnclavePad.cs:stock": ("fixed", 8, 40, "the morning's stock come down by pod, until taken into their stalls"),
    # The peoples' own events, round 3 (Peoples/Events3/PeopleEvents3Book.cs): the league's red ink, open pages and the last
    # few closed, PeopleEvents3Math.MaxRedInk kept; the pilgrims' shrines, one a map, PeopleEvents3Math.MaxShrines kept; the
    # beasts raiders drove off, PeopleEvents3Math.MaxThefts kept, each PeopleEvents3Math.MaxStolen beasts at most. The camps'
    # own states live while the camp does: the road gang's road and spur, the sickhouse's ward, the calving's beasts.
    "Peoples/Events3/PeopleEvents3Book.cs:redInk": ("cap", (const("Peoples/Events3/PeopleEvents3Math.cs", "MaxRedInk", 6), 1 / 90), 220,
                                                    "the league's red ink: open pages and the last few closed, PeopleEvents3Math.MaxRedInk kept"),
    "Peoples/Events3/PeopleEvents3Book.cs:shrines": ("cap", (const("Peoples/Events3/PeopleEvents3Math.cs", "MaxShrines", 6), 1 / 120), 260,
                                                     "the old shrines the pilgrims raised, one a map, PeopleEvents3Math.MaxShrines kept"),
    "Peoples/Events3/PeopleEvents3Book.cs:thefts": ("cap", (const("Peoples/Events3/PeopleEvents3Math.cs", "MaxThefts", 4), 1 / 60), 300,
                                                    "the beasts raiders drove off and the herders' trail, PeopleEvents3Math.MaxThefts kept"),
    "Peoples/Events3/PeopleEvents3Book.cs:animals": ("fixed", 3, 40, "per theft: the beasts driven off, one to three a raid, twelve at most (counted under thefts)"),
    # What follows the peoples' visits (Peoples/After/PeopleAfter.cs, PeopleAfterBook): the refusals a later visitor has
    # spoken of, by the note's id, about one a season at most, let go of with the note (within the year),
    # PeopleAfterMath.MaxSaid kept.
    "Peoples/After/PeopleAfter.cs:said": ("cap", (const("Peoples/After/PeopleAfterMath.cs", "MaxSaid", 24), 1 / 15), 20,
                                          "the refusals a later visitor has spoken of, PeopleAfterMath.MaxSaid kept, let go of with the note"),
    # When one of ours dies (Peoples/After/PeopleMourn.cs): the trees the Mossborn planted at the colony's graves, the
    # dead's trees, a few a year at most, PeopleLateMath.MaxDeadTrees kept.
    # The same face comes back (Peoples/After/PeopleFaces.cs): a known face who died out in the world, until their people
    # say so at their next visit (within two seasons), PeopleLateMath.MaxFaceDeaths kept.
    "Peoples/After/PeopleAfter.cs:faceDeaths": ("cap", (const("Peoples/After/PeopleLateMath.cs", "MaxFaceDeaths", 6), 1 / 120), 50,
                                                "the known faces who died out in the world, until their people say so, PeopleLateMath.MaxFaceDeaths kept"),
    # Their gifts carried through life (Peoples/After/PeopleCarried.cs): a people's gift that stays with a colonist (a
    # part, a beast, a tree, genes), a few a year at most, PeopleLateMath.MaxCarried kept.
    "Peoples/After/PeopleAfter.cs:carried": ("cap", (const("Peoples/After/PeopleLateMath.cs", "MaxCarried", 24), 1 / 20), 110,
                                             "the peoples' gifts the colonists carry, and how each stands, PeopleLateMath.MaxCarried kept"),
    "Peoples/After/PeopleAfter.cs:deadTrees": ("cap", (const("Peoples/After/PeopleLateMath.cs", "MaxDeadTrees", 12), 1 / 60), 40,
                                               "the dead's trees the Mossborn planted at the colony's graves, PeopleLateMath.MaxDeadTrees kept"),
    "Peoples/Events3/RoadGang.cs:road": ("fixed", 600, V, "the road gang's road, two wide across the map, while its camp stands"),
    "Peoples/Events3/RoadGang.cs:spur": ("fixed", 60, V, "the spur from the colony's gate to the road, while the road gang's camp stands"),
    "Peoples/Events3/FieldSickhouse.cs:patients": ("fixed", 6, 40, "the field sickhouse's patients, two to six, while its camp stands"),
    "Peoples/Events3/FieldSickhouse.cs:beds": ("fixed", 6, 40, "the beds made up for them, while the camp stands"),
    "Peoples/Events3/FieldSickhouse.cs:ours": ("fixed", 3, 40, "the colony's own sick in the ward, while the camp stands"),
    "Peoples/Events3/FieldSickhouse.cs:fed": ("fixed", 6, V, "the peoples whose sick the colony fed, by id, while the camp stands"),
    "Peoples/Events3/FieldSickhouse.cs:asked": ("fixed", 4, V, "the sickhouse's asks made, four at most, while the camp stands"),
    "Peoples/Events3/SpringCalving.cs:inCalf": ("fixed", 7, 40, "the calving camp's beasts in calf, four to seven, while its camp stands"),
    "Peoples/Events3/SpringCalving.cs:calves": ("fixed", 8, 40, "the calves born at the calving camp, while its camp stands"),
    # The peoples' own events, round 4 (Peoples/Events4/PeopleEvents4Book.cs): the society's corresponding fellows,
    # PeopleEvents4Math.MaxFellows kept, whom it examined (twice that) and its best students; the enclave's contracts and pods,
    # the open ones and the last few done; the fouled water left, four at most; the knot nights' lanterns, twelve years; the
    # great beasts brought down waiting for their page, PeopleEvents4Math.MaxPages kept. The camps' own states live while the
    # camp does: the school's students and books, the flooded families' guests.
    "Peoples/Events4/PeopleEvents4Book.cs:fellows": ("cap", (const("Peoples/Events4/PeopleEvents4Math.cs", "MaxFellows", 12), 1 / 120), 160,
                                                     "the society's corresponding fellows, PeopleEvents4Math.MaxFellows kept"),
    "Peoples/Events4/PeopleEvents4Book.cs:examined": ("cap", (24, 1 / 60), 40, "the colonists examined lately (an id and a day), twice the fellows kept"),
    "Peoples/Events4/PeopleEvents4Book.cs:schoolBest": ("cap", (const("Peoples/Events4/PeopleEvents4Math.cs", "MaxFellows", 12), 1 / 120), 30,
                                                        "the summer school's best students, by id, PeopleEvents4Math.MaxFellows kept"),
    "Peoples/Events4/PeopleEvents4Book.cs:contracts": ("cap", (6, 1 / 45), 260, "the enclave's contracts, one open at a time and the last few done"),
    "Peoples/Events4/PeopleEvents4Book.cs:pods": ("cap", (4, 1 / 60), 240, "the brokers' pods come down, one open at a home and the last few done"),
    "Peoples/Events4/PeopleEvents4Book.cs:cargo": ("fixed", 3, 40, "per pod: the cargo's crates, two or three (counted under pods)"),
    "Peoples/Events4/PeopleEvents4Book.cs:fouled": ("cap", (4, 1 / 90), 160, "the fouled water the colony left, four at most"),
    "Peoples/Events4/PeopleEvents4Book.cs:cells": ("fixed", 8, V, "per fouled water: its spots, eight at most (counted under fouled)"),
    "Peoples/Events4/PeopleEvents4Book.cs:lanternYears": ("cap", (12, 1 / 60), 30, "the knot nights whose lanterns came, a people and a year, twelve kept"),
    "Peoples/Events4/PeopleEvents4Book.cs:pages": ("cap", (const("Peoples/Events4/PeopleEvents4Math.cs", "MaxPages", 6), 1 / 60), 220,
                                                   "the great beasts brought down waiting for the Wardens' page, PeopleEvents4Math.MaxPages kept"),
    "Peoples/Events4/SummerSchool.cs:students": ("fixed", 8, 40, "the summer school's students, while its camp stands"),
    "Peoples/Events4/SummerSchool.cs:lessons": ("fixed", 8, V, "their lessons counted, one a student, while the camp stands"),
    "Peoples/Events4/SummerSchool.cs:ownBooks": ("fixed", 4, V, "the books the fellows brought themselves, by id, while the camp stands"),
    "Peoples/Events4/FloodedOut.cs:guests": ("fixed", 3, 40, "the flooded families' old and young taken in as guests, three at most, while the camp stands"),
    # The peoples' own events, round 5 (Peoples/Events5/PeopleEvents5Book.cs): the gravewardens' burials of the risen, four
    # kept, each with its dead and its row of graves (cleared when done); the mourners due, PeopleEvents5Math.MaxMourns kept;
    # the colony's grave-gardens, one a home, with the work still to do (cleared when it is done); the crater eggs,
    # PeopleEvents5Math.MaxEggs kept, with who tended each; the pieces at the Wheel's cart and the yards due, four each; the
    # raids whose night was rolled for, eight. The camps' own states live while the camp does: the field's dead and graves,
    # the ring's challengers and their wins.
    "Peoples/Events5/PeopleEvents5Book.cs:stirs": ("cap", (4, 1 / 60), 160, "the gravewardens' burials of the colony's risen dead, four kept"),
    "Peoples/Events5/PeopleEvents5Book.cs:dead": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "StirGraves", 12), 40,
                                                  "per burial: the risen they bury, PeopleEvents5Math.StirGraves at most, cleared when it is done (counted under stirs)"),
    "Peoples/Events5/PeopleEvents5Book.cs:plots": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "StirGraves", 12), V,
                                                   "per burial: its row of graves (counted under stirs)"),
    "Peoples/Events5/PeopleEvents5Book.cs:mourns": ("cap", (const("Peoples/Events5/PeopleEvents5Math.cs", "MaxMourns", 6), 1 / 60), 120,
                                                    "the raiders' peoples whose mourners are due, PeopleEvents5Math.MaxMourns kept"),
    "Peoples/Events5/PeopleEvents5Book.cs:gardens": ("cap", (4, 1 / 120), 200, "the colony's grave-gardens, one a home, four at most"),
    "Peoples/Events5/PeopleEvents5Book.cs:stones": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "MaxStones", 30), V,
                                                    "per grave-garden: the flagstones still to lay, cleared when the work is done (counted under gardens)"),
    "Peoples/Events5/PeopleEvents5Book.cs:roses": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "MaxRoses", 10), V,
                                                   "per grave-garden: the roses still to plant, cleared when the work is done (counted under gardens)"),
    "Peoples/Events5/PeopleEvents5Book.cs:eggs": ("cap", (const("Peoples/Events5/PeopleEvents5Math.cs", "MaxEggs", 4), 1 / 60), 200,
                                                  "the Circuit's crater eggs, PeopleEvents5Math.MaxEggs kept"),
    "Peoples/Events5/PeopleEvents5Book.cs:tenders": ("fixed", 6, 40, "per egg: the colonists who tended it (counted under eggs)"),
    "Peoples/Events5/PeopleEvents5Book.cs:hours": ("fixed", 6, V, "per egg: each tender's hours (counted under eggs)"),
    "Peoples/Events5/PeopleEvents5Book.cs:betters": ("cap", (4, 1 / 40), 160, "the pieces at the Wheel's cart, the open ones and the last few done"),
    "Peoples/Events5/PeopleEvents5Book.cs:yards": ("cap", (4, 1 / 60), 100, "the Wheel's yards due, one a home, four kept"),
    "Peoples/Events5/PeopleEvents5Book.cs:mendRaids": ("cap", (8, 1 / 15), 30, "the raids whose night the Wheel's crew was rolled for, a home and a tick, eight kept"),
    "Peoples/Events5/FieldOfFallen.cs:dead": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "FallenGraves", 16), 40,
                                              "the field of the fallen's dead, while its camp stands"),
    "Peoples/Events5/FieldOfFallen.cs:plots": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "FallenGraves", 16), V,
                                               "its row of graves, while the camp stands"),
    "Peoples/Events5/CircuitRing.cs:waiting": ("fixed", const("Peoples/Events5/PeopleEvents5Math.cs", "ChallengesPerDay", 2), 40,
                                               "the colony's challengers waiting for the afternoon's bout, while the ring stands"),
    "Peoples/Events5/CircuitRing.cs:fought": ("fixed", 8, 40, "the colony's challengers who fought at the ring, while it stands"),
    "Peoples/Events5/CircuitRing.cs:wins": ("fixed", 8, V, "their wins, one a challenger, while the ring stands"),
    # The peoples' own events, round 6 (Peoples/Events6/PeopleEvents6Book.cs): the dry spells, wildfires and blights already
    # rolled for and the burns reckoned, eight keys each; the psychic tides held back, the camps after the fire asked for and
    # the raids the Banner was hired for, four each; the Banner's contracts, the open one and the last few done, each with its
    # company and the names it lost (cleared when it is done); the Banner's old soldiers, PeopleEvents6.MaxVeterans kept once
    # gone. The camps' own states live while the camp does: the tower's rods, the saplings still to plant in the burn.
    "Peoples/Events6/PeopleEvents6Book.cs:rainRolled": ("cap", (8, 1 / 30), 30, "the dry spells the storm-walkers were rolled for, a home and a condition, eight kept"),
    "Peoples/Events6/PeopleEvents6Book.cs:tides": ("cap", (4, 1 / 60), 120, "the psychic tides a Conclave watch held back, four kept"),
    "Peoples/Events6/PeopleEvents6Book.cs:canopyRolled": ("cap", (8, 1 / 60), 30, "the wildfires the thorn-guards were rolled for, a home and a day, eight kept"),
    "Peoples/Events6/PeopleEvents6Book.cs:burnSeen": ("cap", (8, 1 / 60), 30, "the newest burned tree reckoned for a camp after the fire, a key a home"),
    "Peoples/Events6/PeopleEvents6Book.cs:blightRolled": ("cap", (8, 1 / 60), 30, "the blights a camp after the fire was rolled for, a home and a day, eight kept"),
    "Peoples/Events6/PeopleEvents6Book.cs:afters": ("cap", (4, 1 / 60), 100, "the camps after the fire asked for at a fire in the canopy, one a home, four kept"),
    "Peoples/Events6/PeopleEvents6Book.cs:contracts": ("cap", (4, 1 / 60), 220, "the Banner's contracts on the colony's enemy, the open one and the last few done"),
    "Peoples/Events6/PeopleEvents6Book.cs:company": ("fixed", 8, 40, "per contract: the company at the site, eight at most, cleared when it is done (counted under contracts)"),
    "Peoples/Events6/PeopleEvents6Book.cs:lost": ("fixed", 8, V, "per contract: the names the company lost there, eight at most (counted under contracts)"),
    "Peoples/Events6/PeopleEvents6Book.cs:veterans": ("cap", (const("Peoples/Events6/PeopleEvents6.cs", "MaxVeterans", 6), 1 / 120), 120,
                                                     "the Banner's old soldiers settled with the colony, PeopleEvents6.MaxVeterans kept once gone"),
    "Peoples/Events6/PeopleEvents6Book.cs:hires": ("cap", (4, 1 / 45), 140, "the raids the Banner was hired for, four kept"),
    "Peoples/Events6/StormTower.cs:rods": ("fixed", 2, 40, "the storm tower's two rods, while the camp stands"),
    # The peoples' own events, round 7 (Peoples/Events7/PeopleEvents7Book.cs): the masterworks and legends a master may come to
    # judge, six kept; the journeymen due back a year after a wander-year, PeopleEvents7Math.MaxComeBacks kept once done; the Line's
    # masts at friends' towns, PeopleEvents7Math.MaxTownMasts kept once lost; the wells' year's shares and the organizers' evenings,
    # four kept each; the strikes a picket was rolled for, eight keys. The camps' own states live while the camp does: the cells of
    # the guild's work (a bridge's crossing two cells wide, twelve long at most).
    "Peoples/Events7/PeopleEvents7Book.cs:marks": ("cap", (6, 1 / 30), 120, "the masterworks and legends a master of the guild may come to judge, six kept"),
    "Peoples/Events7/PeopleEvents7Book.cs:comeBacks": ("cap", (const("Peoples/Events7/PeopleEvents7Math.cs", "MaxComeBacks", 6), 1 / 150), 140,
                                                      "the journeymen due back a master a year after a wander-year, PeopleEvents7Math.MaxComeBacks kept once done"),
    "Peoples/Events7/PeopleEvents7Book.cs:masts": ("cap", (const("Peoples/Events7/PeopleEvents7Math.cs", "MaxTownMasts", 6), 1 / 60), 140,
                                                  "the Signal Line's masts at friends' towns, PeopleEvents7Math.MaxTownMasts kept once lost"),
    "Peoples/Events7/PeopleEvents7Book.cs:shares": ("cap", (4, 1 / 120), 80, "the union's year's shares of a well it sank, four kept"),
    "Peoples/Events7/PeopleEvents7Book.cs:evenings": ("cap", (4, 1 / 60), 140, "the organizers' evenings and their petitions, four kept"),
    "Peoples/Events7/PeopleEvents7Book.cs:picketRolled": ("cap", (8, 1 / 120), 20, "the strikes a picket was rolled for, a people and a tick, eight kept"),
    "Peoples/Events7/WorkThatStays.cs:cells": ("fixed", 24, 20, "the cells of the guild's work (a bridge's crossing two cells wide), while the camp stands"),
    # The content round's camps (Camps/CampRound2.cs): the novices' and the priest's state lives while the camp does: their
    # people's gods (a handful of ids) and the colony's people who heard a tale at their fire (each once, a colony's worth).
    "Camps/CampRound2.cs:gods": ("fixed", 4, 10, "the novices' or the priest's gods, a few ids, while the camp stands"),
    "Camps/CampRound2.cs:heard": ("fixed", 12, 40, "the colony's people who heard a tale at the novices' or the priest's fire, while the camp stands"),
    # The peoples' own events, round 8 (Peoples/Events8/PeopleEvents8Book.cs): the elections the Republic was rolled for and the famines
    # its ration post was, six keys each; the deeds rolled for its medal, PeopleEvents8Math.MaxMedalDeeds ids; the Fleet's sleepers left
    # asleep in the colony's caskets, four kept; the Fleets whose order to disembark was given, eight ids. The camps' own states live
    # while the camp does: the hungry at the ration post (three at most), the landing party's crew (six), the field lab's waiting work
    # (PeopleEvents8Math.MaxLabTasks).
    "Peoples/Events8/PeopleEvents8Book.cs:elections": ("cap", (6, 1 / 60), 20, "the colony's elections the Republic was rolled for, a home and a tick, six kept"),
    "Peoples/Events8/PeopleEvents8Book.cs:medalDeeds": ("cap", (const("Peoples/Events8/PeopleEvents8Math.cs", "MaxMedalDeeds", 12), 1 / 20), 10,
                                                       "the deeds rolled for the Republic's medal, their ids, PeopleEvents8Math.MaxMedalDeeds kept"),
    "Peoples/Events8/PeopleEvents8Book.cs:famines": ("cap", (6, 1 / 120), 30, "the famines in the region a ration post was rolled for, a world event and a tick, six kept"),
    "Peoples/Events8/PeopleEvents8Book.cs:sleepers": ("cap", (4, 1 / 120), 100, "the Fleet's sleepers left asleep in the colony's old caskets, four kept"),
    "Peoples/Events8/PeopleEvents8Book.cs:disembarked": ("cap", (8, 1 / 240), 10, "the Fleets whose order to disembark was given, their ids, eight kept"),
    "Peoples/Events8/RationPost.cs:hungry": ("fixed", 3, 20, "the hungry at the ration post's fire, three at most, while the camp stands"),
    "Peoples/Events8/LandingParty.cs:crew": ("fixed", 6, 20, "the landing party's crew as they came, six at most, while the camp stands"),
    "Peoples/Events8/FieldLab.cs:tasks": ("fixed", const("Peoples/Events8/PeopleEvents8Math.cs", "MaxLabTasks", 3), 80,
                                         "the colony's gene work and samples waiting at the field lab, while the camp stands"),
    # The peoples' own events, round 9 (Peoples/Events9/PeopleEvents9Book.cs): the long breaks the Choir was rolled for,
    # PeopleEvents9Math.MaxShoutsRolled keys; the vault's calls for fighters, three kept, each with what came up from its lower level while
    # the fight is on (its map gone, they go). The mech yard's own state lives while the camp does: its mechs (six at most) and the rock
    # they cut (six loads a day for a week at most).
    "Peoples/Events9/PeopleEvents9Book.cs:shouts": ("cap", (const("Peoples/Events9/PeopleEvents9Math.cs", "MaxShoutsRolled", 8), 1 / 30), 20,
                                                    "the colonists' long breaks the Choir was rolled for, a pawn and an hour, PeopleEvents9Math.MaxShoutsRolled kept"),
    "Peoples/Events9/PeopleEvents9Book.cs:seals": ("cap", (3, 1 / 180), 120, "the Sunken Vault's calls for the colony's fighters, three kept"),
    "Peoples/Events9/PeopleEvents9Book.cs:enemies": ("fixed", 30, 10, "what came up from the vault's lower level, while its fight is on (made at most thirty)"),
    "Peoples/Events9/MechYard.cs:mechs": ("fixed", const("Peoples/Events9/PeopleEvents9Math.cs", "YardMechsMax", 6), 10, "the mech yard's mechs, while the camp stands"),
    "Peoples/Events9/MechYard.cs:chunks": ("fixed", 42, 10, "the rock the mech yard's mechs cut, six loads a day for a week at most, while the camp stands"),
    # The peoples' own events, round 10 (Peoples/Events10/PeopleEvents10Book.cs): the prices a moot's ruling moved for a season,
    # PeopleEvents10Math.MaxPrices kept and each dropped when its season is over; the peoples that handed on their art, once a game
    # each (one a people, at most three times as many as the callings).
    "Peoples/Events10/PeopleEvents10Book.cs:prices": ("cap", (const("Peoples/Events10/PeopleEvents10Math.cs", "MaxPrices", 4), 1 / 60), 120,
                                                      "the season's prices a moot's ruling moved, each dropped when its season is over"),
    "Peoples/Events10/PeopleEvents10Book.cs:artGiven": ("cap", (23, 1 / 60), 30, "the peoples that handed on their art, once a game each"),
    # Other peoples' hurt in the colony's beds (World/Region/TakenIn.cs): a runaway from a raiders' camp and a call to arms'
    # wounded, TakenInMath.MaxPatients at once, each gone when well or after TakenInMath.StayDays; the wounded on their way,
    # TakenInMath.MaxComing parties, each gone a day to three after the colony offered its beds.
    "World/Region/TakenIn.cs:patients": ("fixed", const("World/Region/TakenInMath.cs", "MaxPatients", 8), 160,
                                         "other peoples' hurt in the colony's beds, while they are here (twenty days at most)"),
    "World/Region/TakenIn.cs:coming": ("fixed", const("World/Region/TakenInMath.cs", "MaxComing", 4), 160,
                                       "a call to arms' wounded on their way to the colony's beds, a day to three each"),
    "Peoples/Events6/AfterFire.cs:saplings": ("fixed", const("Peoples/Events6/PeopleEvents6Math.cs", "MaxSaplings", 24), V,
                                             "the cells still to plant in the burn, while the camp stands"),
    # The gods (Gods/GodBook.cs): the pantheon, one record a god (its names, domains, form, kind and nature, colours, the
    # peoples and faiths that hold it), built once per world (30 to 70 in a world of a dozen to twenty peoples) and a few
    # more as peoples arise and newborns come (GodsMath.MaxNewborns); the ties between them, GodTiesMath.MaxTies a god at
    # most; the colony's standing with each god at each home it has moved with, let go once it has come to rest at unknown
    # and been left a year; the acts remembered, GodBook.MaxActs (and MaxActsPerGod a god); the vows, the open ones and the
    # newest done to GodBook.MaxVows; the deeds a newborn is born of, a year's at most and GodBook.MaxDeeds.
    "Gods/GodBook.cs:gods": ("cap", (90, 0.05), 900, "the pantheon: one record a god, built once per world, a few more as peoples arise and newborns come"),
    "Gods/GodBook.cs:ties": ("cap", (180, 0.05), 160, "the ties between gods: GodTiesMath.MaxTies a god at most, two gods to a tie"),
    "Gods/GodBook.cs:standings": ("cap", (200, 2), 150, "the colony's standing with a god at a home, once it has moved; let go once at rest at unknown and left a year"),
    "Gods/GodBook.cs:acts": ("cap", (const("Gods/GodBook.cs", "MaxActs", 300), 3), 300, "the gods' acts the colony remembers, GodBook.MaxActs (MaxActsPerGod a god)"),
    "Gods/GodBook.cs:vows": ("cap", (const("Gods/GodBook.cs", "MaxVows", 40), 0.1), 260, "colonists' vows to a god, the open ones and the newest done, GodBook.MaxVows"),
    "Gods/GodBook.cs:deeds": ("cap", (const("Gods/GodBook.cs", "MaxDeeds", 240), 2), 110, "the deeds in a domain at a home a newborn god is born of: a year's, GodBook.MaxDeeds at most"),
    "Gods/God.cs:factions": ("fixed", 2, 40, "per god: the peoples that hold it (counted under gods)"),
    "Gods/God.cs:ideos": ("fixed", 1, 40, "per god: the faiths that hold it (counted under gods)"),
    # Worship of the gods (Gods/Worship/WorshipBook.cs): the places dedicated to a god (a few at a home, gone when the place
    # is), the offerings open and lately done (one at a place at a time, kept ten days after), the prayers said (a few a
    # week, settled and let go after twenty days), the vows' kinds, the gods' demands in dreams, a person's crises (a month)
    # and turnings and pilgrimages, and a home's marks (the god honoured this year, the rain kept away, each god's last
    # answer); each with its WorshipBook.Max* cap.
    "Gods/Worship/WorshipBook.cs:shrines": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxShrines", 60), 0.05), 520, "places dedicated to a god with their last gift and its words, its keeper and its story (holy, unlucky, defiled, answers, vows), WorshipBook.MaxShrines, gone when the place is"),
    "Gods/Worship/WorshipBook.cs:offerings": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxOfferings", 40), 0.5), 360, "offerings open and lately done, ten days after, with how far its god's own way has gone (a stage, a cat sent) and whether it is a place's founding gift, WorshipBook.MaxOfferings"),
    "Gods/Worship/WorshipBook.cs:prayers": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxPrayers", 80), 1), 260, "prayers said, settled and let go after twenty days, WorshipBook.MaxPrayers"),
    "Gods/Worship/WorshipBook.cs:vows": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxVows", 40), 0.1), 220, "the vows' kinds beside the core's, the open and the newest done, WorshipBook.MaxVows"),
    "Gods/Worship/WorshipBook.cs:demands": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxDemands", 12), 0.05), 160, "the gods' demands in dreams, a few days each and ten after, WorshipBook.MaxDemands"),
    "Gods/Worship/WorshipBook.cs:marks": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxMarks", 120), 0.2), 120, "a person's crises (a month), turnings and pilgrimages, WorshipBook.MaxMarks"),
    "Gods/Worship/WorshipBook.cs:homeMarks": ("cap", (const("Gods/Worship/WorshipBook.cs", "MaxHomeMarks", 80), 0.3), 140, "a home's marks: the god of the year, the rain kept away, each god's last answer, WorshipBook.MaxHomeMarks"),
    # Each colonist's own gods (Gods/Belief/PawnGodsBook.cs): one record a colonist of the colony's own (the dead, the departed
    # and anyone no longer the colony's let go each day, the discarded at saving), each with at most PawnGodsMath.MaxHeld gods:
    # how strongly they hold it and dread it, what their character drew, when it last grew, and a short line of why each.
    "Gods/Belief/PawnGodsBook.cs:people": ("colonists", 1, 120 + const("Gods/Belief/PawnGodsMath.cs", "MaxHeld", 6) * 330,
                                           "one per colonist of the colony's own, the departed let go daily and the discarded at saving"),
    "Gods/Belief/PawnGodsBook.cs:gods": ("fixed", const("Gods/Belief/PawnGodsMath.cs", "MaxHeld", 6), 330,
                                         "per colonist: their gods, PawnGodsMath.MaxHeld at most, the faded let go (counted under people)"),
    # The saints (Gods/Saints/SaintsBook.cs): the colony's own, named by the council after a remarkable death (one in a season
    # or two at most, SaintsMath.MaxSaints kept); the deaths waiting for the council's card, SaintsMath.CandidateDays each
    # (SaintsMath.MaxWaiting at once); the statues raised to a saint, gone with the statue (SaintsMath.MaxPlaces); the
    # colony's faiths' saints seen, for "kept no more" (SaintsMath.MaxSeen); who took their faith's damned to heart, once
    # each person and damned (SaintsMath.MaxFeared).
    "Gods/Saints/SaintsBook.cs:saints": ("cap", (const("Gods/Saints/SaintsMath.cs", "MaxSaints", 40), 0.02), 420, "the colony's own saints, by name only (never kin), SaintsMath.MaxSaints"),
    "Gods/Saints/SaintsBook.cs:waiting": ("window", (const("Gods/Saints/SaintsMath.cs", "CandidateDays", 12), 0.03), 260, "remarkable deaths waiting for the council's card, SaintsMath.CandidateDays each, SaintsMath.MaxWaiting at once"),
    "Gods/Saints/SaintsBook.cs:places": ("cap", (const("Gods/Saints/SaintsMath.cs", "MaxPlaces", 60), 0.02), 300, "statues raised to a saint, gone with the statue, SaintsMath.MaxPlaces"),
    "Gods/Saints/SaintsBook.cs:seen": ("cap", (const("Gods/Saints/SaintsMath.cs", "MaxSeen", 40), 0.05), 220, "the colony's faiths' saints seen, for the book's kept no more, SaintsMath.MaxSeen"),
    "Gods/Saints/SaintsBook.cs:feared": ("cap", (const("Gods/Saints/SaintsMath.cs", "MaxFeared", 200), 0.3), 40, "who took their faith's damned to heart, once each, SaintsMath.MaxFeared"),
    "Gods/God.cs:witnesses": ("fixed", 3, 20, "per act: the colonists who saw it, by name (counted under acts)"),
    # The colony's own book of the gods (Gods/GodLore.cs): its entries, each a few lines of text in the keeper's voice
    # with its witnesses' names, GodLoreMath.MaxEntries kept (the oldest let go), a few a week at most (the hands are weeks
    # apart, talk at most once an evening); the names it has heard the gods by, GodLoreMath.MaxNames at most; how much of
    # each story it has heard (one a story); each god's last hand and each home's, and its last talk; the hands seen lately,
    # for neighbours' letters (eight at most); the stories retold in letters (one a story); and how many of the gods'
    # doings each colonist has seen.
    "Gods/GodLore.cs:entries": ("cap", (const("Gods/GodLoreMath.cs", "MaxEntries", 600), 0.5), 420, "the colony's book: an entry in the keeper's voice, with its date and witnesses, GodLoreMath.MaxEntries kept"),
    "Gods/GodLore.cs:who": ("fixed", 3, 20, "per entry: the colonists who saw it or believe it, by name (counted under entries)"),
    # The gods among the colony's people and the world (Gods/Among/GodsAmongBook.cs): pilgrims home with a tale owed at
    # supper (a few days each, GodsAmongBook.MaxTales), the god each of the dead held kept for their eulogy (five days,
    # GodsAmongBook.MaxDeadHeld), and the named seasons taken for a god's doing (a few a year, GodsAmongMath.MaxSeasons).
    "Gods/Among/GodsAmongBook.cs:tales": ("cap", (const("Gods/Among/GodsAmongBook.cs", "MaxTales", 6), 1 / 60), 160, "pilgrims home with a tale owed at supper, six days each, GodsAmongBook.MaxTales"),
    "Gods/Among/GodsAmongBook.cs:deadHeld": ("cap", (const("Gods/Among/GodsAmongBook.cs", "MaxDeadHeld", 12), 1 / 20), 110, "the god each of the colony's dead held, kept five days for their eulogy, GodsAmongBook.MaxDeadHeld"),
    "Gods/Among/GodsAmongBook.cs:seasons": ("cap", (const("Gods/Among/GodsAmongMath.cs", "MaxSeasons", 12), 1 / 30), 220, "the named seasons taken for a god's doing, GodsAmongMath.MaxSeasons"),
    # The gods between the colony's people (Gods/OnMap/Between/Between.cs, BetweenState): the happenings under way (one at a
    # home at a time, BetweenState.MaxScenes), the woodcutters counted for the brambles (OwnHappeningsMath.FellersKept), the
    # newcomers already welcomed, the fights and insults already answered, the sealed stones already looked at (each a few
    # dozen ids at most, the oldest let go).
    "Gods/OnMap/Between/Between.cs:scenes": ("cap", (const("Gods/OnMap/Between/Between.cs", "MaxScenes", 4), 1), 300, "the happenings between the colony's people under way, BetweenState.MaxScenes"),
    "Gods/OnMap/Between/Between.cs:fellers": ("cap", (const("Gods/OnMap/OwnBetweenMath.cs", "FellersKept", 8), 1 / 5), 130, "the woodcutters counted for Hollin's brambles, OwnHappeningsMath.FellersKept"),
    "Gods/OnMap/Between/Between.cs:welcomed": ("cap", (const("Gods/OnMap/Between/Between.cs", "WelcomedKept", 20), 1 / 15), V, "the newcomers already welcomed, BetweenState.WelcomedKept"),
    "Gods/OnMap/Between/Between.cs:answered": ("cap", (const("Gods/OnMap/Between/Between.cs", "AnsweredKept", 20), 1 / 3), 40, "the fights and insults already answered, BetweenState.AnsweredKept"),
    # Telling the bees (Immersion/TellingBees.cs): the news waiting a few days for the one who tends the hives
    # (TellingBeesMath.MaxWaiting), and the newcomers already told of (TellingBeesMath.ToldKept).
    "Immersion/TellingBees.cs:waiting": ("cap", (const("Immersion/TellingBeesMath.cs", "MaxWaiting", 6), 1 / 20), 140, "the news waiting to be told to the bees, three days at most, TellingBeesMath.MaxWaiting"),
    "Immersion/TellingBees.cs:told": ("cap", (const("Immersion/TellingBeesMath.cs", "ToldKept", 30), 1 / 15), V, "the newcomers the bees were told of, TellingBeesMath.ToldKept"),
    "Gods/OnMap/Between/Between.cs:sealedSeen":("cap", (const("Gods/OnMap/Between/Between.cs", "SealedKept", 12), 1 / 30), V, "the sealed stones already looked at, BetweenState.SealedKept"),
    # The world brought home (World/Home/WorldHomeBook.cs): a colonist's vow of a vigil day each week while a holy year lasts
    # (one at a time mostly, WorldHomeBook.MaxVows), and the clothes dyed in mourning colours while the neighbours mourn (one
    # piece a colonist for a few weeks, WorldHomeMath.MaxDyed; a mourning a year or two).
    "World/Home/WorldHomeBook.cs:vows": ("cap", (const("World/Home/WorldHomeBook.cs", "MaxVows", 6), 1 / 200), 180, "vows of a vigil day each week while a holy year lasts, WorldHomeBook.MaxVows"),
    "World/Home/WorldHomeBook.cs:dyed": ("cap", (const("World/Home/WorldHomeMath.cs", "MaxDyed", 40), COLONISTS / 500), 160, "clothes dyed for a mourning, put back when it ends, WorldHomeMath.MaxDyed"),
    "Gods/GodLore.cs:names": ("cap", (const("Gods/GodLoreMath.cs", "MaxNames", 60), 0.05), 200, "the names the colony has heard the gods by, each a page of the book"),
    "Gods/GodLore.cs:told": ("fixed", 60, 40, "how much of each old story the colony has heard, one a story"),
    "Gods/GodLore.cs:lastHand": ("fixed", 14, 40, "each god's last hand remarked on"),
    "Gods/GodLore.cs:lastHandAt": ("fixed", 4, 30, "each home's last god's hand remarked on"),
    "Gods/GodLore.cs:lastTalk": ("fixed", 4, 30, "each home's last talk of the gods"),
    "Gods/GodLore.cs:hands": ("fixed", 8, 140, "the gods' hands seen lately, for a neighbour's letter, eight at most"),
    "Gods/GodLore.cs:retold": ("fixed", 60, 30, "the stories retold whole in a neighbour's letter, one a story"),
    "Gods/GodLore.cs:seen": ("cap", (COLONISTS, 0.01), 40, "how many of the gods' doings each colonist has seen, by name"),
    "Gods/GodLore.cs:seenActing": ("fixed", 14, 10, "the gods the colony has seen act plainly, one a god at most"),
    "Gods/GodLore.cs:signs": ("fixed", 60, 40, "the signs the colony has learned as a god's own, a few a god"),
    # The book's chapters as a holy book (Gods/GodLoreVerses.cs): each verse the words someone said, who and where, a
    # handful a week at most (talk at most once an evening, a hand weeks apart), never twice from one teller nor from more
    # than two; GodBookMath.MaxVerses kept, and then nothing more is set down.
    "Gods/GodLore.cs:verses": ("cap", (const("Gods/GodBookMath.cs", "MaxVerses", 720), 0.6), 260, "the verses of the book's chapters, each with its words, teller and date, GodBookMath.MaxVerses at most"),
    # The book keeps every gift the colony gave a god (Gods/GodLoreGifts.cs): an offering every few days at a place, a few
    # places, so about a hundred a year; OfferingGiftMath.BookGifts kept, a god's BookGiftsAGod (the oldest let go). Each
    # god's temper as the keeper reads it: one reading a god, the fourteen at most, rewritten in place.
    "Gods/GodLoreGifts.cs:gifts": ("cap", (const("Gods/Worship/OfferingGiftMath.cs", "BookGifts", 300), 0.3), 300, "the gifts given, each what it was, who left it where, its fate and what was found in its place, OfferingGiftMath.BookGifts kept"),
    "Gods/GodLoreGifts.cs:tempers": ("fixed", 14, 120, "each god's temper as the keeper last read it, one a god"),
    # The gods in the wider world (Gods/World/GodWorldBook.cs): the gifts colonists hold (one of a kind a colonist, spaced
    # with the peoples' gifts: a handful a year at most; GodWorldBook.MaxGifts kept, those no longer held let go first);
    # what is under way (a dream told, a night under the sky, a grudge, the Hunger's due, a quarrel, a holy place a home: a few at
    # once, GodWorldBook.MaxDoings at most, the done let go each day); the illnesses a god has eased (once each,
    # GodWorldBook.MaxBlessed); when each kind of thing last came (a key a kind and a home, a few dozen).
    "Gods/World/GodWorldBook.cs:gifts": ("cap", (const("Gods/World/GodWorldBook.cs", "MaxGifts", 60), 0.03), 220, "gods' gifts to colonists, GodWorldBook.MaxGifts kept"),
    "Gods/World/GodWorldBook.cs:doings": ("cap", (const("Gods/World/GodWorldBook.cs", "MaxDoings", 40), 0.3), 260, "the gods' doings under way, the done let go each day"),
    "Gods/World/GodWorldBook.cs:blessed": ("cap", (const("Gods/World/GodWorldBook.cs", "MaxBlessed", 40), 0.05), V, "illnesses a god has eased, once each"),
    "Gods/World/GodWorldBook.cs:lasts": ("fixed", 30, 90, "when each kind of the gods' doings last came, a key a kind and a home"),
    # The peoples' ages as they change (Peoples/PeopleAges.cs): one record a people of Rimfolk's (a reference and ten
    # values: its age now and the one it began in, its progress, when it was first heard of, looked at and last changed,
    # its heading and why), made the first time the region's day looks at it; those of Rimfolk's in the world at once,
    # one for each that arises (six standing at most) and one for each of another mod's people Rimfolk knows (the dark
    # elves: one in a world); PeopleAgesMath.MaxRecords kept, a people no longer in the world dropped on saving.
    "Peoples/PeopleAges.cs:ages": ("cap", (const("Peoples/PeopleAgesMath.cs", "MaxRecords", 40), 16), 300,
                                   "one record a people of Rimfolk's (those in the world at once, and each that arises) and one for another mod's people Rimfolk knows, PeopleAgesMath.MaxRecords kept, gone peoples dropped"),
    # Carrying and hauling (Hauling/HaulBook.cs): one load per pawn carrying something for Rimfolk (its work's produce, a
    # material run's stock), dropped once it carries nothing and on saving for pawns gone; each holds a few kinds owed,
    # the skills and work givers of the work, the stockpile a bill picked for a kind, and a run's one or two materials.
    # All of a load's lists empty with it (HaulLoad.Reset).
    # Nice Inventory Tab's pieces made for someone away (Integrations/MadeForWear.cs): each waits until they put it on.
    "Integrations/MadeForWear.cs:waiting": ("fixed", 3, 120, "a piece or two made for someone away, let go of once worn, gone or after 15 days"),
    "Hauling/HaulBook.cs:loads": ("colonists", 1, 260, "one per pawn carrying something for Rimfolk, dropped once it carries nothing"),
    "Hauling/HaulBook.cs:owed": ("fixed", 4, 90, "per load: the kinds owed to storage, a few (counted under loads)"),
    "Hauling/HaulBook.cs:skills": ("fixed", 2, 40, "per load: the skills of the work that made it (counted under loads)"),
    "Hauling/HaulBook.cs:givers": ("fixed", 2, 40, "per load: the work givers of the work that made it, one or two (counted under loads)"),
    "Hauling/HaulBook.cs:into": ("fixed", 1, 90, "per load: a kind a bill sent to a picked stockpile and a cell of it, kept only while that kind is owed (counted under loads)"),
    "Hauling/HaulBook.cs:run": ("fixed", 2, 90, "per load: a material run's one or two materials (counted under loads)"),
    # The colony's animals with powers (Animals/AnimalPowers.cs): one familiar a mage and a binding waiting at most a mage
    # (dropped after 10 days), the omen animals alive (one in 20 days at most, the dead told and let go), and the Psychic
    # types' cooldowns by ThingID (a colonist calmed, a Pokémon that calmed), each let go once two days are past.
    "Animals/AnimalPowers.cs:familiars": ("cap", (const("Animals/AnimalPowersMath.cs", "MaxFamiliars", 12), 0.1), 2 * P + 160,
                                          "a mage's familiar: one a mage, AnimalPowersMath.MaxFamiliars kept"),
    "Animals/AnimalPowers.cs:bindings": ("cap", (const("Animals/AnimalPowersMath.cs", "MaxBindings", 6), 0.1), 2 * P + 80,
                                         "bindings waiting for a quiet hour, AnimalPowersMath.MaxBindings at most, each dropped after 10 days"),
    "Animals/AnimalPowers.cs:omens": ("cap", (const("Animals/AnimalPowersMath.cs", "MaxOmenRecords", 6), 0.05), P + 200,
                                      "the omen animals alive: one in 20 days at most, AnimalPowersMath.MaxOmenRecords kept"),
    "Animals/AnimalPowers.cs:calmTicks": ("window", (2, 1), D, "a Psychic type's calming: the colonist and the Pokémon, each let go two days after"),
    # The portrait library (UI/Faces/PortraitKeeper.cs): each person pictured keeps their picture, kept by id (an id, the
    # picture's and the face's names, their kind and their looks in words, their stage, pinned, by hand, a colonist's own
    # and since when, a notable's, its distance, the library's number, when last pictured: a record and nine values more);
    # at most 400, the least lately pictured let go first (a notable's after a stranger's, a colonist's own last), and
    # anyone not a colonist's own or a notable not pictured for 120 days let go on load. Colonists and the strangers seen
    # in letters and on the map, a few new a day.
    "UI/Faces/PortraitKeeper.cs:kept": ("cap", (const("UI/Faces/PortraitKeeper.cs", "MaxKept", 400), 3), R + 9 * V,
                                        "each person pictured keeps their picture from the portrait library: at most 400, the least lately pictured let go first (a colonist's own last), and anyone else not pictured for 120 days let go on load"),
    # The pictures chosen by hand for animals and creatures (UI/Faces/CreatureLibrary.cs): an id and a picture's name, at
    # most 300, the earliest let go; the others get theirs by their id, so nothing else is kept.
    "UI/Faces/PortraitKeeper.cs:creaturePicks": ("cap", (const("UI/Faces/PortraitKeeper.cs", "MaxCreaturePicks", 300), 0.3), D,
                                                 "the pictures chosen by hand for animals and creatures: at most 300, the earliest let go"),
    # New people adjusted towards their picture (UI/Faces/PortraitAdjust.cs, off by default): the balance count, made and now,
    # one entry per look and value (the hair colour and skin genes of the player's mods, seven hairstyles and four builds by
    # sex, five beards: about 120 at the most, each a dictionary entry); each change kept for putting back (a record of
    # twelve values), at most PortraitAdjustMath.MostKept, a stranger's oldest let go first, and those of people no longer in
    # the game let go on load (a raid of new people every few days, two or three looks changed each); the people met (an id
    # each, at most MaxMet, those no longer in the game let go on load); the starting colonists' ids.
    "UI/Faces/PortraitAdjust.cs:made": ("fixed", 120, D, "the balance count, what the game made: one entry per look and value, about 120 at the most"),
    "UI/Faces/PortraitAdjust.cs:now": ("fixed", 120, D, "the balance count, what people have now: one entry per look and value, about 120 at the most"),
    "UI/Faces/PortraitAdjust.cs:changes": ("cap", (const("UI/Faces/PortraitAdjustMath.cs", "MostKept", 1000), 6), R,
                                           "each look changed, kept for putting back: at most PortraitAdjustMath.MostKept, a stranger's oldest first, the gone let go on load"),
    "UI/Faces/PortraitAdjust.cs:met": ("cap", (const("UI/Faces/PortraitAdjust.cs", "MaxMet", 4000), 8), V,
                                       "the people met, never adjusted again: an id each, at most MaxMet, the gone let go on load"),
    "UI/Faces/PortraitAdjust.cs:starting": ("fixed", 10, V, "the starting colonists' ids, never adjusted"),
    # What the portrait library lacks, kept in the save (UI/Faces/PortraitNeeds.cs, PortraitNeedsKept): one CSV line per
    # need (a person's kind, a look, a room, the land; about 150 characters with its count and dates), at most 200, the
    # least recently seen let go. New needs come fast in the first days (every kind, look and room met), then a few a day.
    "UI/Faces/PortraitNeeds.cs:lines": ("cap", (const("UI/Faces/PortraitNeeds.cs", "MostLines", 200), 2), 180,
                                        "what the portrait library lacks, one line per need: at most 200, the least recently seen let go"),
    # The animals' natures (Animals/AnimalBook.cs), all kept by id: a temperament for each named or bonded animal (three
    # values), let go 120 days after it was last seen (a herd of twenty named head and a few pets, a new one every couple of
    # days at the most); pairs seen asleep side by side, friends and rivals (eleven values and two names), the pairs not yet
    # friends going first; animals that left the colony alive with their handler (a reference and seven values), the oldest
    # first, forgotten 120 days on or when the handler dies.
    "Animals/AnimalBook.cs:marks": ("cap", (const("Animals/AnimalNatureMath.cs", "MaxMarks", 300), 0.5), 90,
                                    "a temperament for each named or bonded animal, AnimalNatureMath.MaxMarks at most, let go 120 days after last seen"),
    "Animals/AnimalBook.cs:ties": ("cap", (const("Animals/AnimalNatureMath.cs", "MaxTies", 80), 1), 330,
                                   "pairs asleep side by side, friends and rivals, AnimalNatureMath.MaxTies at most, pairs first to go, ties let go when apart 40 days"),
    "Animals/AnimalBook.cs:gone": ("cap", (const("Animals/AnimalNatureMath.cs", "MaxGone", 30), 0.05), 260,
                                   "animals that left alive with their handler, AnimalNatureMath.MaxGone at most, oldest first, forgotten after 120 days"),
    # The colony's animals the player keeps from hunting (Animals/PetHunts.cs): one id each, only those whose "May hunt" is
    # off (a few at the most, a click each), let go when the animal dies or leaves, AnimalNatureMath.MaxKeptHome at most.
    "Animals/AnimalBook.cs:keptHome": ("cap", (const("Animals/AnimalNatureMath.cs", "MaxKeptHome", 200), 0.05), 25,
                                       "ids of the animals kept from hunting, AnimalNatureMath.MaxKeptHome at most, let go when one dies or leaves"),
    # Visitors who petted one of the colony's animals (Animals/StrangerAnimals.cs): three values and a name each, a few a
    # visit at the most, let go with the animal or after FriendDays, the oldest first beyond MaxFriends.
    "Animals/AnimalBook.cs:visitorFriends": ("cap", (const("Animals/StrangerAnimalsMath.cs", "MaxFriends", 60), 0.3), 140,
                                             "visitors an animal knows again, StrangerAnimalsMath.MaxFriends at most, let go with the animal or after 120 days"),
    # Medicine by what is treated (Health/MedicineChoice.cs): the patients the council gave the best medicine (one id each,
    # a dilemma's answer, let go once their care changes or they die, MaxBest at most); with Smart Medicine, the conditions
    # whose per-injury choice Rimfolk filled in (only the minor and harmless still to be tended, pruned to the living at each
    # save, MaxFilled at most) and those the player took back to the default (only their clicks, MaxHandsOff at most).
    "Health/MedicineChoice.cs:bestByAnswer": ("cap", (const("Health/MedicineChoice.cs", "MaxBest", 40), 0.01), 25,
                                              "ids of patients the council gave the best medicine, let go once their care changes"),
    "Health/MedicineChoice.cs:filled": ("fixed", 30, 90, "with Smart Medicine: the minor and harmless conditions still to be tended, pruned to the living at each save"),
    "Health/MedicineChoice.cs:handsOff": ("fixed", 5, 25, "with Smart Medicine: Rimfolk's choices taken back to the default by hand, only the player's clicks"),
    "Happenings/Workers_Chains2.cs:flags": ("fixed", 4, 40, "per story chain (counted under chains)"),
    # The wild's alphas and bosses (Beasts/BeastBook.cs): packs led by an alpha (one a home at a time, a month apart at the
    # setting's 100%, a fortnight for the game's manhunters; BeastsMath.MaxAlphaRecords kept, the ended going first), beast
    # nemeses that fled and the oaths against them (a few a year at most, capped), each home's part, the nemeses noted.
    "Beasts/BeastBook.cs:alphas": ("cap", (const("Beasts/BeastsMath.cs", "MaxAlphaRecords", 16), 0.06), 420,
                                   "packs led by an alpha: one a home a month at most (the setting at 200%: two), BeastsMath.MaxAlphaRecords kept"),
    "Beasts/PackAlphas.cs:pack": ("fixed", 6, P, "per alpha: its pack as it was named, those gone from the world let go when saving (counted under alphas)"),
    "Beasts/BeastBook.cs:flights": ("cap", (const("Beasts/BeastsMath.cs", "MaxFlights", 12), 0.03), 160,
                                    "beast nemeses that fled hurt: one while it is away or back, dropped when its nemesis ends, BeastsMath.MaxFlights at most"),
    "Beasts/BeastBook.cs:oaths": ("cap", (const("Beasts/BeastsMath.cs", "MaxOaths", 20), 0.02), 220,
                                  "oaths sworn against a beast that killed or maimed: a few a year, BeastsMath.MaxOaths kept, the ended going first"),
    "Beasts/BeastBook.cs:homes": ("fixed", 1, 160, "one per colony (one home in the model): its last alphas, the threat looked at, its great herd's season"),
    "Beasts/BeastBook.cs:noted": ("cap", (const("Beasts/BeastsMath.cs", "MaxNoted", 40), 0.05), V,
                                  "beast nemeses already given their scars and oath (ids), BeastsMath.MaxNoted newest"),
    # The best weapon for each colonist (Weapons/WeaponPickBook.cs): the raids the colony met (a raid every few days at the
    # most, WeaponPickBook.MaxRaids newest), colonists' suggestions set aside ("not now", ten days, ended ones pruned daily)
    # and each colonist's last ask for a better weapon (one each; of those gone, kept fifteen days)
    "Weapons/WeaponPickBook.cs:raids": ("cap", (const("Weapons/WeaponPickBook.cs", "MaxRaids", 12), 0.25), 170,
                                        "raids the colony met: how many came, mechanoids, armoured, a siege, a tribe; WeaponPickBook.MaxRaids newest"),
    "Weapons/WeaponPickBook.cs:notNow": ("colonists", 0.3, D, "colonists whose suggestions are set aside, ten days each, the ended pruned daily"),
    "Weapons/WeaponPickBook.cs:asks": ("colonists", 1, 250, "each colonist's last ask for a better weapon or trade proposed (one each), those of the gone kept fifteen days"),
    # A colonist filling an empty slot of their kit themselves (Weapons/WeaponKitSelf.cs): when each last did, a day, pruned daily.
    "Weapons/WeaponPickBook.cs:fetched": ("colonists", 0.3, D, "colonists who filled an empty weapon slot themselves within the day, pruned daily"),
    # Better armour and clothes for each colonist (Apparel/ApparelPickBook.cs): colonists' clothes suggestions set aside
    # ("not now", ten days, ended ones pruned daily) and each colonist's last ask for better clothes (one each; of those
    # gone, kept fifteen days). The raids it reads are the weapons' record above.
    "Apparel/ApparelPickBook.cs:notNow": ("colonists", 0.3, D, "colonists whose clothes suggestions are set aside, ten days each, the ended pruned daily"),
    "Apparel/ApparelPickBook.cs:asks": ("colonists", 1, 260, "each colonist's last ask for better clothes (one each), those of the gone kept fifteen days"),
    # The colony's own trade record (Trade/TradeRecord.cs): a good (a thing and its stuff) a log, each with its newest few
    # lines; a busy colony meets a new kind of good most days it trades, so the cap fills within a year or two. A good's
    # size is its lines' too (five short lines of about 85 bytes each, their names one letter long).
    "Trade/TradeRecord.cs:goods": ("cap", (const("Trade/TradeMarketMath.cs", "MaxGoods", 50), 0.8), 80 + 85 * const("Trade/TradeMarketMath.cs", "MaxLinesPerGood", 5),
                                   "goods the colony sold or bought, TradeMarketMath.MaxGoods at most, the one traded longest ago going first"),
    "Trade/TradeRecord.cs:lines": ("fixed", const("Trade/TradeMarketMath.cs", "MaxLinesPerGood", 5), 85,
                                   "per good: its newest trades, TradeMarketMath.MaxLinesPerGood at most (counted under goods)"),
    # Answers playing out
    "PlayOut/PlayOutLord.cs:guests": ("while", 8, P, "while the gathering lasts: guests from outside the colony"),
    "PlayOut/PlayOutLord.cs:lines": ("while", 6, 120, "while the gathering lasts"),
    "PlayOut/PlayOutLord.cs:served": ("while", COLONISTS, P, "while the gathering lasts"),
    "PlayOut/PlayOutLord.cs:fed": ("while", COLONISTS, P, "while the gathering lasts"),
    "PlayOut/PlayOutLord.cs:abstained": ("while", 4, P, "while the gathering lasts"),
    "PlayOut/PlayOutTracker.cs:plays": ("cap", (8, 0.5), 600, "waiting ones capped, done ones dropped"),
    "PlayOut/PlayOutTracker.cs:results": ("cap", (C["PlayResults"], 1), 120, "how the last ones went: PlayOutTracker.MaxResults"),
    # The colony's pace (PlayOut/Stage.cs): one count per home, the gatherings of the last ten days, the toasts waiting
    "PlayOut/PlayOutTracker.cs:stage": ("fixed", 1, 160, "one count per home (one in the model); homes no longer ours dropped"),
    "PlayOut/Stage.cs:held": ("fixed", 2 * const("PlayOut/StageMath.cs", "KeepDays", 10), V,
                              "when each gathering began, the last ten days (StageMath.KeepDays): two a day at the very most"),
    "PlayOut/Stage.cs:cups": ("fixed", 3, 220, "life goals' toasts waiting for the next gathering, five days at most each (StageMath.CupLetGo)"),
    "Calendar/CalendarKeeping.cs:withIds": ("while", 3, 40, "the days a calendar day's letter keeps together with it, while the letter waits"),
    "Calendar/CalendarKeeping.cs:withYears": ("while", 3, V, "the year each of them comes round in, while the letter waits"),
    # Couriers: trips waiting or on the map (CourierMath.MaxTrips), each dropped two days after it ends at most
    "Couriers/CourierTracker.cs:trips": ("cap", (C["CourierTrips"], 0.5), 900, "trips waiting or under way: CourierMath.MaxTrips; ended ones dropped within two days"),
    "Couriers/CourierTrip.cs:people": ("while", C["CourierPeople"], P, "a trip's people, while it lasts"),
    "Couriers/CourierTrip.cs:mounts": ("while", C["CourierPeople"], P, "the mounts a trip's people ride in on (Giddy-Up), while it lasts"),
    "Couriers/CourierTrip.cs:things": ("while", 8, P, "particular things a trip came for (a neighbour's cargo), while it lasts"),
    "Couriers/CourierTrip.cs:toUnload": ("while", C["CourierPeople"] + 1, P, "who still carries the colony's goods, while the trip lasts"),
    # Visitors: visits waiting or on the map (VisitorMath.MaxTrips), each dropped a day after it ends at most
    "Visitors/VisitorTracker.cs:trips": ("cap", (C["VisitorTrips"], 0.4), 700, "visits waiting or under way: VisitorMath.MaxTrips; ended ones dropped within a day"),
    # Every other visitor group's turns at the market (Visitors/VisitorTradeGuests.cs): one a group while it is on a map,
    # dropped once it's gone when a new one is made, at most VisitorTrade.MaxCalls
    "Visitors/VisitorTracker.cs:fallen": ("cap", (const("Visitors/GuestStandMath.cs", "MaxFallen", 6), 0.01), 160,
                                          "guests who fell standing with the colony against raiders, until buried or a month: GuestStandMath.MaxFallen at most"),
    "Visitors/VisitorTracker.cs:calls": ("cap", (const("Visitors/VisitorTradeGuests.cs", "MaxCalls", 16), 0.5), 130, "a visitor group's purchases and next try at the market, while it is on a map; at most VisitorTrade.MaxCalls"),
    "Visitors/VisitorTrip.cs:people": ("while", C["VisitorPeople"], P, "a visit's people, while it lasts"),
    "Visitors/VisitorTrip.cs:animals": ("while", C["VisitorAnimals"], P, "a visit's animals (a pack beast, a family's dog, a herd), while it lasts"),
    "Visitors/VisitorsMore2.cs:deals": ("while", 2, 260, "a book swapper's bargain, while their visit lasts, two days at most (Visitors/VisitorsMore2.cs)"),
    "PlayOut/PlayOuts.cs:invited": ("fixed", 8, P, "per play-out (counted under plays)"),
    "PlayOut/PlayOuts.cs:spots": ("fixed", 2, 60, "per play-out"),
    "PlayOut/PlayOuts.cs:lines": ("fixed", 4, 120, "per play-out"),
    "PlayOut/PlayOuts.cs:moods": ("fixed", 4, 120, "per play-out"),
    # Colony life's integrations, part 2 (ColonyLife/LifeBook.cs): try-outs, readings, the year's aims and works
    "ColonyLife/LifeBook.cs:tryOuts": ("while", 2, 250, "a wished-for thing waiting to be tried out (A12), gone within a day; LifeBook.MaxTryOuts at most"),
    "ColonyLife/LifeBook.cs:readings": ("while", 1, 500, "lines to be said at a gathering under way (A27, A29), dropped when it's over; LifeBook.MaxReadings at most"),
    "ColonyLife/LifeBook.cs:aims": ("cap", (const("ColonyLife/LifeBook.cs", "MaxAims", 30), 0.3), 180, "aims said at the year's first supper, the newest LifeBook.MaxAims (A27)"),
    "ColonyLife/LifeBook.cs:built": ("cap", (const("ColonyLife/LifeBook.cs", "MaxBuilt", 12), 0.1), 40, "ambitions reached since the year was last read aloud, cleared then; LifeBook.MaxBuilt at most (A14, A29)"),
    "ColonyLife/Readings.cs:lines": ("fixed", 5, 120, "per reading: the year's lines, five at most (counted under readings)"),
    "ColonyLife/Readings.cs:spoke": ("fixed", 8, 40, "per reading: who has had their turn at the supper (counted under readings)"),
    "ColonyLife/Readings.cs:said": ("fixed", 8, 40, "per reading: who said their aim (counted under readings)"),
    # Colony life's variety, part 2 (LifeVariety/LifeVarietyBook.cs): customs' first askers, toys lately, the giving day
    "LifeVariety/LifeVarietyBook.cs:firstAskers": ("cap", (const("LifeVariety/LifeVarietyBook.cs", "MaxAskers", 40), 0.15), 60, "who first asked for each custom the colony keeps, one a custom; LifeVarietyBook.MaxAskers at most (A22)"),
    "LifeVariety/LifeVarietyBook.cs:toys": ("cap", (const("LifeVariety/LifeVarietyBook.cs", "MaxToys", 12), 0.1), 40, "children given a toy within forty days, dropped after; LifeVarietyBook.MaxToys at most (A11)"),
    "LifeVariety/LifeVarietyBook.cs:gifts": ("cap", (const("LifeVariety/LifeVarietyBook.cs", "MaxGifts", 16), 0.1), 70, "the giving day's gifts of the last eight days, once a winter; LifeVarietyBook.MaxGifts at most (A26)"),
    "LifeVariety/LifeVarietyBook.cs:pairs": ("while", 6, 180, "the giving day under way: one gift a person at home, gone within two days (A26)"),
    # The colony's names for its places (Places/PlaceNames.cs, per home map, gone with it): a place gone is forgotten after a season
    "Places/PlaceNames.cs:places": ("cap", (const("Places/PlaceNameMath.cs", "MaxPlaces", 12), 0.1), 260, "per home map: the places its people named, PlaceNameMath.MaxPlaces at most, one gone forgotten after a season (C25)"),
    "PlayOut/PlayOuts.cs:led": ("fixed", 1, P, "per play-out: animals led out to be let go (a pet, or a few of the herd), walks and visits only"),
    "PlayOut/PlayOuts.cs:risks": ("fixed", 1, 120, "per play-out: an answer's fight or walk-out held for the scene, one or two at most"),
    "PlayOut/PlayOuts.cs:things": ("fixed", 2, P, "per play-out: the thing handed over, or the dead still to carry out (OnMapMath.MaxDead at most)"),
    "PlayOut/PlayOuts.cs:plots": ("fixed", 2, 40, "per play-out: where a burial's graves lie (OnMapMath.MaxDead at most), burials only"),
    "PlayOut/PlayOuts.cs:round": ("fixed", 2, P, "per play-out: those a round goes to (OnMapMath.MaxRounds at most), rounds only"),
    # Things kept on the map for a while: lanterns for a night, a fire, the pyre, a bolted door, an animal at heel
    "PlayOut/OnMapTimed.cs:kept": ("cap", (C["TimedKept"], 0.3), 300, "kept a night to a few days, at most OnMapTimed.MaxKept at once"),
    "PlayOut/OnMapTimed.cs:things": ("fixed", 3, P, "per thing kept: its lanterns (OnMapMath.MaxLanterns at most), the fire, the door"),
    "PlayOut/OnMapTimed.cs:pawns": ("fixed", 1, P, "per thing kept: those felling the trees (three at most), fellings only"),
    "PlayOut/OnMapTimed.cs:cells": ("fixed", 2, 40, "per thing kept: where each planter sets their sapling (OnMapMath.MaxSaplings at most), plantings only"),
    # What visitors do for an answer while they're here: a tinker's mending, a doctor's doses, a guest's night indoors
    "Happenings/VisitorServices.cs:tasks": ("cap", (const("Happenings/VisitorServices.cs", "MaxTasks", 8), 0.2), 300, "a night to a day each, at most VisitorServices.MaxTasks at once"),
    "Happenings/VisitorServices.cs:things": ("fixed", 10, P, "per task: what the tinker still has to mend (30 at most, fewer as the work goes on), mending only"),
    "Happenings/VisitorServices.cs:pawns": ("fixed", 4, P, "per task: who is still to have a dose (one per colonist at most), doses only"),
    # Visitors who came to do something, doing it (Visitors/Callers.cs): the collector's walk, the barber's cuts, the
    # animal doctor's rounds, the undertakers' graves, a captive's kin, a wedding party's night; and commissions owed
    "Visitors/Callers.cs:tasks": ("cap", (const("Visitors/Callers.cs", "MaxTasks", 8), 0.1), 300, "half a day to a day each, at most Callers.MaxTasks at once"),
    "Visitors/Callers.cs:things": ("fixed", 4, P, "per task: the art still to see (seven at most) or the dead still to lay to rest (eight graves at most)"),
    "Visitors/Callers.cs:pawns": ("fixed", 4, P, "per task: who is still to have a cut (one per colonist), or the animals still to tend (CallerMath.MaxPatients at most)"),
    "Visitors/Callers.cs:people": ("fixed", 2, P, "per task: the undertakers (four at most) or the wedding party (five at most)"),
    "Visitors/Callers.cs:plots": ("fixed", 2, 40, "per task: the undertakers' row of graves (CallerMath.MaxGraves at most), graves only"),
    "Visitors/Callers.cs:commissions": ("cap", (const("Visitors/Callers.cs", "MaxCommissions", 3), 0.02), 200, "a piece the collector is owed, until collected or for 60 days at most; at most Callers.MaxCommissions"),
    "PlayOut/PlayOuts.cs:named": ("fixed", 2, P, "per play-out: those the answer names (counted under plays)"),
    "PlayOut/PlayOuts.cs:hands": ("fixed", 6, 200, "per play-out: who went (counted under plays)"),
    "PlayOut/PlayOuts.cs:route": ("fixed", 6, 40, "per searcher: the places they look over (counted under plays)"),
    "PlayOut/PlayOuts.cs:tasks": ("fixed", 3, 30, "per work party: its kinds of work (counted under plays)"),
    "PlayOut/PlayOuts.cs:game": ("fixed", 3, P, "per hunt: 3 animals at most (counted under plays)"),
    # Ambitions and meetings
    "Ambitions/Ambitions.cs:baselines": ("fixed", 4, V, "per ambition's goals"),
    "Ambitions/Ambitions.cs:lastOffered": ("defs", ("AmbitionDef", 1), D, "one per ambition def"),
    "Ambitions/Ambitions.cs:options": ("while", 3, 40, "the meeting letter's options, while it waits"),
    "Ambitions/Ambitions.cs:proposers": ("while", 3, P, "while the letter waits"),
    "Ambitions/Ambitions.cs:voterPawns": ("while", COLONISTS, P, "while the letter waits"),
    "Ambitions/Ambitions.cs:voterChoice": ("while", COLONISTS, V, "while the letter waits"),
    "Ambitions/Ambitions.cs:absentProposers": ("while", 2, P, "while the letter waits"),
    "Ambitions/CouncilMeeting.cs:voters": ("while", COLONISTS, P, "while a meeting is called"),
    "Ambitions/CouncilMeeting.cs:pitches": ("while", 3, 200, "while a meeting is called"),
    "Ambitions/CouncilMeeting.cs:attendees": ("while", COLONISTS, P, "while a meeting is called"),
    "Ambitions/CouncilMeeting.cs:remarks": ("while", 10, 120, "while a meeting is called"),
    "Ambitions/CouncilMeeting.cs:invites": ("while", COLONISTS, 80, "while a meeting is called"),
    # Personal stories
    "Arcs/Arc.cs:told": ("fixed", 6, 40, "per story (counted under active and past)"),
    "Arcs/Arc.cs:heldOr": ("fixed", 4, V, "per story"),
    "Arcs/ArcTracker.cs:active": ("colonists", 0.5, 500, "stories under way"),
    "Arcs/ArcTracker.cs:past": ("cap", (C["ArcPast"], 0.3), 200, "ArcTracker.MaxPast"),
    "Arcs/ArcTracker.cs:eulogies": ("cap", (5, 0.05), 200, "until given"),
    # Ailments
    "Ailments/AilmentTracker.cs:last": ("window", (120, COLONISTS * 0.05 * 2), D, "last ailments 120 days, known pawns only"),
    "Ailments/AilmentTracker.cs:freshDay": ("colonists", 1, D, "known pawns only"),
    "Ailments/AilmentTracker.cs:seenDay": ("colonists", 1, D, "known pawns only"),
    "Ailments/AilmentTracker.cs:sweets": ("colonists", 0.5, D, "faded below 0.05 dropped"),
    "Ailments/AilmentTracker.cs:announced": ("colonists", 1, V, "only hediffs colonists still have"),
    "Harm/Harm.cs:lastHurt": ("colonists", 0.5, D, "the shared cap of hurts from everyday life: the last one's tick per colonist hurt in the last three days, pruned past them daily and at saving"),
    "Harm/Harm.cs:drillDay": ("fixed", 1, D, "each home's last evening drill, one per home (one in the model); maps gone dropped"),
    "Harm/Harm.cs:turning": ("while", 1, D, "the hunts' game that can turn, one head a hunt at most, remembered six days after its marking and pruned daily"),
    "Harm/Harm.cs:sick": ("while", 4, 400, "travellers' stays at a sick town and a sickness carried home: a caravan's people while the road home lasts (thirty days at most), then one until it shows"),
    "Harm/Harm.cs:calm": ("while", 1, V, "of the hunts' game that can turn, the ones whose turn within the shared budget didn't come up, pruned with them"),
    "Harm/Harm.cs:kindLast": ("fixed", 12, D, "the shared budget's memory: each kind's last hurt, kept thirty days (a handful of the thirty-odd kinds at once; ninety-five at most, one each)"),
    "Harm/Harm.cs:waiting": ("while", 6, 300, "hurts still to come (harm, part 4): a sickness caught showing in a day or two, a coughing guest while they stay, a sore loser's walk, a rematch owed within the year, a games day's contests"),
    "Ailments/AilmentTracker.cs:woundsRolled": ("colonists", 1, V, "only hediffs colonists still have"),
    "Ailments/AilmentTracker.cs:bitesRolled": ("colonists", 0.2, V, "only hediffs colonists still have"),
    "Ailments/AilmentTracker.cs:doctors": ("colonists", 0.5, D, "only hediffs colonists still have"),
    "Ailments/AilmentTracker.cs:had": ("known", 3, 50, "known pawns only"),
    "Ailments/AilmentTracker.cs:carrying": ("known", 0.1, 60, "illnesses had now that an ailment may follow; let go when over, known pawns only"),
    "Ailments/AilmentTracker.cs:healing": ("known", 0.3, 120, "injuries an ailment may follow; let go when healed, known pawns only"),
    # The shared illness budget (Ailments/IllnessBudget.cs): one ledger per home, gone with it, or once nothing in it is younger
    # than a debt is kept (two to five years); an older save has none and every home starts owing nothing. Since the soft
    # budget (9 November 2026) a ledger also counts the game's diseases that came all the same ("cameAnyway", one int);
    # a ledger from an older save loads it as none.
    "Ailments/AilmentTracker.cs:budget": ("fixed", 1, 440, "the shared illness budget: one ledger a home (its debts, the game's last disease and skip, the counts of those held back, came all the same and put off, the last record line); gone with the home or once all of it is older than a debt is kept; an older save has none and owes nothing"),
    "Ailments/IllnessBudget.cs:owed": ("fixed", 1, 25, "a home's debts: one at a time (two with a forced case on top), each paid by the game's next disease (held back three times in four, else let go as it comes) or let go after two to five years (counted under budget)"),
    "Ailments/IllnessBudget.cs:owedFor": ("fixed", 1, 60, "beside owed: the illness and who had it (counted under budget)"),
    # Advisor, building
    "Advisor/AdvisorCore.cs:wealthHistory": ("window", (60, 1), V, "60 days of wealth"),
    "Building/CouncilPlanQueue.cs:queue": ("while", 30, 150, "blueprints waiting to be placed"),
    "Building/BuildPriority.cs:levels": ("while", 40, D, "blueprints and frames with a build priority set, per map, until built or cancelled"),
    "Building/ShelfReserves.cs:reserves": ("while", 30, 60, "shelves with reserved slots, per map, while the shelf stands"),
    "Building/ShelfReserves.cs:kinds": ("while", 0, 30, "read from saves of 0.23.0 and 0.23.1 only, then kept as entries"),
    "Building/ShelfReserves.cs:entries": ("while", 6, 90, "per shelf: the kinds it keeps slots for, with how they're kept"),
    "Building/ShelfReserves.cs:keptSaved": ("while", 4, 40, "stacks a colonist was ordered to bring to a reserved shelf, per map, while they hold one of its slots (let go when they don't, or leave the shelf)"),
    "Building/CustomRooms.cs:pieces": ("settings", 30, 120, "per saved room, in the mod's settings file"),
    "Building/PersonalTouches.cs:pending": ("cap", (10, 0.2), 200, "until built or dropped"),
    # Dilemmas and decrees
    "Dilemmas/Dilemmas.cs:traditionCount": ("defs", ("DilemmaDef", 0.3), D, "per tradition, an older save's until its customs go on the calendar (the first hour)"),
    "Dilemmas/Dilemmas.cs:traditionBreaks": ("defs", ("DilemmaDef", 0.1), D, "per tradition"),
    "Dilemmas/Dilemmas.cs:traditions": ("defs", ("DilemmaDef", 0.1), 40, "per tradition"),
    "Dilemmas/Dilemmas.cs:lastTick": ("defs", ("DilemmaDef", 1), D, "one per dilemma def"),
    "Social/Banishment.cs:records": ("cap", (const("Social/Banishment.cs", "MaxRecords", 24), 0.05), R, "the people the council was asked about for trouble, and those it sent away, the oldest settled first past BanishTracker.MaxRecords"),
    "Social/Banishment.cs:fights": ("window", (35, 0.3), 70, "social fights noted as they start (ids and the tick), kept 35 days, at most BanishTracker.MaxFights"),
    "Dilemmas/AnswerShifts.cs:shifts": ("cap", (const("Dilemmas/AnswerShifts.cs", "MaxShifts", 40), 0.3), 160, "a colonist's hours or work changed by an answer, a night to a heat wave long, at most AnswerShifts.MaxShifts at once"),
    "Decrees/Decrees.cs:useDefs": ("window", (15, 0.3), 40, "uses within the fatigue window"),
    "Decrees/Decrees.cs:useTicks": ("window", (15, 0.3), V, "with the above"),
    "Decrees/Decrees.cs:active": ("fixed", 3, 150, "decrees in force (3 at most)"),
    "Decrees/Decrees.cs:readyAt": ("defs", ("DecreeDef", 1), D, "one per decree def"),
    "Decrees/Decrees.cs:requests": ("fixed", 3, 150, "one per decree at most"),
    "Decrees/Decrees.cs:threatTicks": ("fixed", const("Decrees/Decrees.cs", "MaxThreats", 8), V, "DecreeTracker.MaxThreats: the big threats of the last half month, for how needed a decree is"),
    "Decrees/Decrees.cs:nightHours": ("colonists", 1, 150, "a curfew's night hours, per colonist while it lasts; after it only those away (the dead, the gone and the unknown let go)"),
    "Decrees/Decrees.cs:lampsOff": ("fixed", 30, V, "saving the power: the lamps switched off for the night (ThingIDs), a colony's lamps at most, cleared at five in the morning and when the decree ends"),
    # Other mods
    "Integrations/ModLinks.cs:lastWater": ("colonists", 1, D, "today and yesterday only"),
    "Integrations/ModLinks.cs:lastMend": ("colonists", 1, D, "today and yesterday only"),
    "Integrations/SocialInteractions.cs:bestFriends": ("cap", (C["BestFriendPairs"], 0.2), 60, "Caps.BestFriendPairs, known pawns"),
    # Setbacks
    "Setbacks/SetbackTracker.cs:sowers": ("fixed", 3, P, "per sown field (counted under sown)"),
    "Setbacks/SetbackTracker.cs:ticks": ("fixed", 3, V, "per sown field"),
    "Setbacks/SetbackTracker.cs:built": ("window", (20, 3), 200, "what colonists built, while it stands and is recent"),
    "Setbacks/SetbackTracker.cs:sown": ("window", (20, 2), 200, "fields sown, until harvested or lost"),
    "Setbacks/SetbackTracker.cs:last": ("window", (20, COLONISTS * 0.5), D, "20 days"),
    "Setbacks/SetbackTracker.cs:friends": ("pairs", 0.2, 50, "pairs of friends today"),
    "Setbacks/SetbackTracker.cs:bestAt": ("fixed", 12, D, "one per skill"),
    "Setbacks/SetbackTracker.cs:lastGathering": ("fixed", 1, D, "one per home map"),
    "Setbacks/SetbackTracker.cs:grantVoiced": ("window", (20, 0.5), V, "20 days"),
    "Setbacks/SetbackTracker.cs:grantTicks": ("window", (20, 0.5), V, "20 days"),
    "Setbacks/SetbackTracker.cs:grantWho": ("window", (20, 0.5), 40, "20 days"),
    "Setbacks/SetbackTracker.cs:contentDays": ("colonists", 1, D, "one per colonist, rebuilt each day from those here"),
    # Legacy
    "Lives/Legacy.cs:heirlooms": ("cap", (10, 0.02), 300, "until the heir dies or is discarded, or the thing is lost"),
    "Lives/Legacy.cs:children": ("known", 0.1, 40, "known pawns only"),
    "Lives/Legacy.cs:cameOfAge": ("window", (6, 0.02), P, "6 days"),
    "Lives/Legacy.cs:cameOfAgeTick": ("window", (6, 0.02), D, "6 days"),
    # Character
    "Character/Character.cs:values": ("fixed", 5, V, "five ways"),
    "Character/Character.cs:tiers": ("fixed", 5, V, "five ways"),
    "Character/Character.cs:recent": ("cap", (30, 1), 150, "30 recent shifts"),
    "Character/ColonyTraits.cs:rates": ("defs", ("ColonyTraitDef", 1), D, "one per colony trait def"),
    "Character/ColonyTraits.cs:last": ("defs", ("ColonyTraitDef", 1), D, "one per colony trait def"),
    "Character/ColonyTraits.cs:known": ("defs", ("ColonyTraitDef", 0.5), 40, "traits the colony grew into"),
    "Character/ColonyTraits.cs:today": ("fixed", 3, D, "today's tallies, emptied each day"),
    # Strangers
    "Strangers/Encounters.cs:homes": ("fixed", 1, 80, "one per colony (EncounterHome: the day's count, the last, each kind's cooldown; one home in the model)"),
    "Strangers/Encounters.cs:lastTick": ("defs", ("EncounterDef", 1), D, "one per encounter def, per colony"),
    "Strangers/Nemeses.cs:all": ("cap", (30 + 3, 0.05), 300, "30 that have ended"),
    "Strangers/Nuisances.cs:last": ("window", (10, COLONISTS * 0.1), D, "10 days"),
    "Strangers/Pets.cs:known": ("fixed", 30, P, "animals known: the dead get their farewell, the discarded are dropped"),
    "Strangers/Pets.cs:fought": ("fixed", 5, P, "animals in the last fight"),
    # Social
    "Social/Autonomy.cs:pawns": ("window", (2, COLONISTS * 0.5), P, "who acted when: the last 2 days"),
    "Social/Autonomy.cs:lastActed": ("window", (2, COLONISTS * 0.5), V, "with the above"),
    "Social/Autonomy.cs:plans": ("cap", (10, 0.2), P, "plans until built"),
    "Social/Moments.cs:pairs": ("pairs", 0.5, 120, "pair tones forgotten after 4 quiet days or when one is gone"),
    "Social/Bonds.cs:pairs": ("pairs", 1.1, 70, "one short line per pair of colonists who met, pairs not both among the colony's people for 60 days dropped daily"),
    "Social/SocialWeb.cs:history": ("fixed", 10, 60, "per tie (counted under ties)"),
    "Social/SocialWeb.cs:ties": ("pairs", 0.3, 400, "ties of the dead dropped daily, of the gone faded out"),
    "Social/SocialWeb.cs:lost": ("cap", (40, 0.05), 200, "40 lost bonds"),
    "Social/SocialWeb.cs:battles": ("while", 1, 120, "one fight per home while it lasts (one home in the model); dropped when over"),
    "Social/Battle.cs:fighters": ("while", COLONISTS, P, "while a fight lasts"),
    "Social/Battle.cs:fallen": ("while", 5, 40, "while a fight lasts"),
    # Faith and the council (Faith/FaithCouncilTracker.cs)
    "Faith/FaithCouncilTracker.cs:faithEvenings": ("fixed", 6, D, "each faith's last evening of faith: one per faith, gone after 60 days or with the faith"),
    "Faith/FaithCouncilTracker.cs:plans": ("while", 1, R, "the evening of faith waiting to be held: one at a time, let go when its gathering is over"),
    "Faith/FaithCouncilTracker.cs:heard": ("cap", (const("Faith/FaithCouncilTracker.cs", "MaxHeard", 40), 0.6), 80,
                                             "who heard which faith spoken for lately: one per colonist, 30 days, FaithCouncilTracker.MaxHeard"),
    # Groups (Social/Groups/)
    "Social/Groups/GroupTracker.cs:groups": ("cap", (6, 0.1), 2500, "groups of 3 to 9, the dead and departed dropped daily, ended below two"),
    "Social/Groups/GroupTracker.cs:newcomers": ("cap", (5, 0.1), 150, "newcomers, 40 days at most"),
    "Social/Groups/GroupTracker.cs:past": ("cap", (12, 0.05), 400, "12 past groups, members the game still knows"),
    "Social/Groups/GroupTracker.cs:work": ("colonists", 1, 400, "one work log per colonist, 6 kinds each"),
    "Social/Groups/SocialGroup.cs:members": ("fixed", 6, 200, "per group, and per past group by ID (counted under groups)"),
    "Social/Groups/SocialGroup.cs:history": ("fixed", 14, 120, "per group: 14 lines (counted under groups)"),
    "Social/Groups/SocialGroup.cs:norms": ("fixed", 3, 40, "per group: 3 ways (counted under groups)"),
    "Social/Groups/SocialGroup.cs:views": ("fixed", 3, 40, "per group: 3 views (counted under groups)"),
    "Social/Groups/SocialGroup.cs:rivals": ("fixed", 3, 150, "per group: rivalries with groups still there (counted under groups)"),
    "Social/Groups/SocialGroup.cs:formerNames": ("fixed", 10, 30, "per group: 10 names (counted under groups)"),
    "Social/Groups/SocialGroup.cs:kinds": ("fixed", 6, 30, "per work log: 6 kinds (counted under work)"),
    "Social/Groups/SocialGroup.cs:counts": ("fixed", 6, 25, "per work log (counted under work)"),
    # Health
    "Health/HealthTracker.cs:losses": ("fixed", 3, V, "per healer: 30 days (counted under healers)"),
    "Health/HealthTracker.cs:tends": ("fixed", 4, D, "per case: who tended it (counted under cases)"),
    "Health/HealthTracker.cs:healers": ("known", 0.4, 200, "known pawns only"),
    "Health/HealthTracker.cs:cases": ("cap", (5, 0.03), 300, "cases while the patient lives"),
    "Health/HealthTracker.cs:lastDoctor": ("window", (3, COLONISTS * 0.5), D, "tends 3 days"),
    "Health/HealthTracker.cs:lastTend": ("window", (3, COLONISTS * 0.5), D, "tends 3 days"),
    "Health/HealthTracker.cs:bedHours": ("colonists", 0.2, D, "known pawns only, while laid up"),
    "Health/HealthTracker.cs:known": ("colonists", 1, 40, "known pawns only"),
    "Health/HealthTracker.cs:partsSeen": ("colonists", 0.5, V, "missing parts colonists still have"),
    "Health/HealthTracker.cs:setbacks": ("colonists", 0.1, D, "convalescences colonists still have"),
    "Health/HealthTracker.cs:lastSetback": ("window", (20, 0.1), D, "20 days"),
    "Health/HealthTracker.cs:convalescing": ("colonists", 0.2, 40, "known pawns only"),
    "Health/HealthTracker.cs:visits": ("window", (30, 1), D, "30 days"),
    "Health/HealthTracker.cs:lastTrustLine": ("window", (20, 0.2), D, "20 days"),
    "Health/HealthTracker.cs:worst": ("known", 0.1, D, "hard times not over yet (hunger, cold, untended illness); known pawns only"),
    # Everyday pressures
    "Pressures/Pressures.cs:meals": ("fixed", 12, 40, "per colonist: 12 meals (counted under people)"),
    "Pressures/Pressures.cs:mealTicks": ("fixed", 12, V, "per colonist"),
    "Pressures/Pressures.cs:workKinds": ("fixed", 6, 40, "per colonist"),
    "Pressures/Pressures.cs:workCounts": ("fixed", 6, V, "per colonist"),
    "Pressures/Pressures.cs:people": ("colonists", 1, 900, "one per colonist, the gone dropped daily"),
    "Pressures/Pressures.cs:apartSince": ("pairs", 0.05, D, "pairs apart now"),
    "Pressures/Pressures.cs:firstSeen": ("while", 30, D, "plans while they stand"),
    "Pressures/Pressures.cs:lastProgress": ("while", 30, D, "frames while they stand"),
    "Pressures/Pressures.cs:lastWork": ("while", 30, D, "frames while they stand"),
    # Stories and missions
    "Missions/Missions.cs:goals": ("fixed", 3, 80, "per mission (counted under missions)"),
    "Missions/Missions.cs:group": ("fixed", 4, P, "per mission"),
    "Missions/StoriesComponent.cs:chains": ("window", (120, 0.1), 500, "chains 120 days after they end"),
    "Missions/StoriesComponent.cs:missions": ("window", (2, 0.2), 500, "missions 2 days after they end"),
    # Storylines (Storylines/Storylines.cs): two running at most (a second only after the first has run a season), each
    # kept StorylineBook.KeepEndedDays after it ends; a storyline starts every fifteen days at the most.
    "Storylines/Storylines.cs:lines": ("cap", (2 + const("Storylines/Storylines.cs", "KeepEndedDays", 60) / 15, 0.07), 1400,
                                       "running storylines (two at most) and those ended in the last StorylineBook.KeepEndedDays"),
    "Storylines/Storylines.cs:steps": ("fixed", 5, 220, "per storyline: its parts so far, five at most (the beast comes three times) (counted under lines)"),
    "Storylines/Storylines.cs:flags": ("fixed", 8, 40, "per storyline: what has happened so far (counted under lines)"),
    "Storylines/Storylines.cs:group": ("fixed", 4, P, "per storyline: the children, or the beast's hunters (counted under lines)"),
    "Storylines/Storylines.cs:wet": ("fixed", 8, 40, "per storyline: hours in the rain, one per crate of the factor's (counted under lines)"),
    "Storylines/Storylines.cs:afters": ("cap", (3, 0.05), 200, "what an ending leaves for a year (a season's share, no traders): gone once over"),
    # Defense lines (per home map, gone with it)
    "Weather/WeatherBook.cs:days": ("fixed", const("Weather/WeatherMath.cs", "MaxDays", 30), 70, "WeatherMath.MaxDays: the last month, a short line a day, per home map"),
    "Weather/WeatherBook.cs:quarters": ("fixed", const("Weather/WeatherMath.cs", "MaxQuarters", 12), 90, "WeatherMath.MaxQuarters: three years of seasons, a short line each, per home map"),
    "Weather/WeatherBook.cs:yearDays": ("cap", (const("Weather/WeatherChartMath.cs", "StripYears", 10), 1 / DAYS_PER_YEAR), 420,
                                        "WeatherChartMath.StripYears: the weather page's year picture, each day's low, high and weather in a short line a year, per home map"),
    "Nature/GroundMap.cs:ash": ("fixed", const("Nature/GroundMath.cs", "MaxCells", 40), 30,
                                "GroundMath.MaxCells: per home map, the cells where ash lies thickest until they turn rich (some days after a waking mountain's ash or Odyssey's), empty otherwise"),
    "Fields/FieldWeather.cs:byWeather": ("while", 15, V, "per home map: the growing zones set to sow By the weather, while the zone stands"),
    "Fields/FieldWeather.cs:strays": ("fixed", const("Fields/FieldWeatherMath.cs", "StrayDays", 15), V,
                                      "FieldWeatherMath.StrayDays: how much colder than the land's reckoning each of the last days got, per home map"),
    "Weather/WeatherDynamics.cs:pulls": ("fixed", const("Weather/WeatherDynamicsMath.cs", "MaxPulls", 6), 40, "WeatherDynamicsMath.MaxPulls: events' pulls on the weather, a few days each, per home map"),
    # The land's climate (Weather/LandClimate.cs, ClimateDrift.cs): per home map with the weather record, and the world's drift.
    "Weather/LandClimate.cs:done": ("fixed", const("Weather/LandClimate.cs", "MaxDone", 24), 30,
                                    "LandClimate.State.MaxDone: what was told or brought already, a short key each, per home map"),
    "Weather/LandClimate.cs:came": ("cap", (const("Weather/LandClimate.cs", "MaxCame", 24), 0.05), 40,
                                    "LandClimate.State.MaxCame: the extremes that came (a few a year at most), per home map"),
    "Weather/LandClimate.cs:years": ("cap", (const("Weather/ClimateMath.cs", "RecordYears", 40), 1 / DAYS_PER_YEAR), 60,
                                     "ClimateMath.RecordYears: the land's record, one short line a year, per home map"),
    "Weather/ClimateDrift.cs:pushes": ("fixed", const("Weather/ClimateDrift.cs", "MaxPushes", 6), 40,
                                       "ClimateDrift.MaxPushes: what set the drift going (a volcanic winter, a comet), the oldest let go"),
    # The living land (Nature/LandBook.cs, per home map): the patches coming back, the sickness going on, the cells the water
    # and the grazing changed with what each was, the grazing blocks; each capped in LandMath.
    "Nature/LandBook.cs:patches": ("fixed", const("Nature/LandMath.cs", "MaxPatches", 10), 60, "LandMath.MaxPatches: burns, felled woods and what a sickness killed, coming back, per home map"),
    "Nature/LandBook.cs:sickCells": ("while", 140, 15, "LandMath.Cap: the plants sick in the one sickness going on (140 grasses at most), per home map"),
    "Nature/LandBook.cs:water": ("fixed", const("Nature/LandMath.cs", "MaxWaterCells", 360), 25, "LandMath.MaxWaterCells: cells the still water left or came over, with what each was, per home map"),
    "Nature/LandBook.cs:worn": ("fixed", const("Nature/LandMath.cs", "MaxWorn", 240), 22, "LandMath.MaxWorn: cells the colony's animals grazed bare, with what each was, per home map"),
    "Nature/LandBook.cs:grazing": ("fixed", const("Nature/LandMath.cs", "MaxBlocks", 12), 15, "LandMath.MaxBlocks: the grazing blocks watched, per home map"),
    # The wild life (Nature/WildBook.cs, per home map): the wild kinds followed with their numbers, and the hunters waiting a
    # few hours to come in on a herd's trail; each capped in WildMath.
    "Nature/WildBook.cs:kinds": ("fixed", const("Nature/WildMath.cs", "MaxKinds", 16), 60, "WildMath.MaxKinds: the wild kinds followed with their numbers, a short line each, per home map"),
    "Nature/WildBook.cs:pending": ("fixed", const("Nature/WildMath.cs", "MaxPending", 4), 50,
                                   "WildMath.MaxPending: hunters waiting a few hours to come in on a herd's trail, per home map, empty most of the time"),
    # The land's newcomers (Nature/NewcomerBook.cs, per home map): the waves waiting, the kinds watched, the record's lines for
    # the annals; each capped in NewcomerMath. The tree not of this land is one reference and a few values.
    "Nature/NewcomerBook.cs:waves": ("fixed", const("Nature/NewcomerMath.cs", "MaxWaves", 3), 30, "NewcomerMath.MaxWaves: newcomers due after a turn of the climate, waiting, per home map"),
    "Nature/NewcomerBook.cs:kinds": ("fixed", const("Nature/NewcomerMath.cs", "MaxKinds", 16), 50, "NewcomerMath.MaxKinds: the plant and animal kinds come from other lands and watched, per home map"),
    "Nature/NewcomerBook.cs:notes": ("fixed", const("Nature/NewcomerMath.cs", "MaxNotes", 24), 35,
                                     "NewcomerMath.MaxNotes: the land's record of its newcomers and its tree not of this land, for the annals, per home map"),
    # The living land's ties (Nature/TiesBook.cs, for the game): short lines, each list capped in TiesMath.
    "Nature/TiesBook.cs:seasons": ("cap", (const("Nature/TiesMath.cs", "MaxReadings", 8), 0.05), 90,
                                   "TiesMath.MaxReadings: hard seasons the colony read as a god's temper, kept while they last and a few days after"),
    "Nature/TiesBook.cs:fields": ("fixed", const("Nature/TiesMath.cs", "MaxFields", 16), 35, "TiesMath.MaxFields: the fields counted for a rest, each home's longest-sown"),
    "Nature/TiesBook.cs:answers": ("while", const("Nature/TiesMath.cs", "MaxAnswers", 4), 30, "TiesMath.MaxAnswers: a rite's answer waiting for first light, one a home"),
    "Nature/TiesBook.cs:temper": ("cap", (const("Nature/TiesMath.cs", "MaxTemper", 8), 0.05), 50, "TiesMath.MaxTemper: the keeper's readings a hard season leaned on, one a god"),
    "Nature/TiesBook.cs:kinds": ("cap", (const("Nature/TiesMath.cs", "MaxKinds", 24), 0.05), 30, "TiesMath.MaxKinds: the kinds of beast new to the land the council was asked about"),
    "Nature/TiesBook.cs:kept": ("cap", (const("Nature/TiesMath.cs", "MaxKept", 8), 0.02), 20, "TiesMath.MaxKept: the old trees the council kept"),
    "Nature/TiesBook.cs:trends": ("cap", (const("Nature/TiesMath.cs", "MaxTrends", 10), 0.02), 30, "TiesMath.MaxTrends: the land's trends the council was asked about"),
    "Nature/TiesBook.cs:drawn": ("while", const("Nature/TiesMath.cs", "MaxDrawn", 4), 25, "TiesMath.MaxDrawn: the neighbours drawing water, a few days, one a home"),
    "Nature/TiesBook.cs:seen": ("fixed", const("Nature/TiesMath.cs", "MaxSeen", 8), 20, "TiesMath.MaxSeen: the season each home was last seen in"),
    "Defense/DefenseLines.cs:lines": ("fixed", 4, 300 + C["SpanSide"] * 30 + 8 * 80 + 3 * 40 + C["DefensePlans"] / 2 * 180 + C["DefenseRaids"] * 1100,
                                      "lines the player made (only their clicks), per map; gone with the map"),
    "Defense/DefenseLine.cs:span": ("fixed", C["SpanSide"], 30, "per line: the cells across its gap, 29 at most (counted under lines)"),
    "Defense/DefenseLine.cs:done": ("defs", ("DefenseStepDef", 1), 80, "per line: one per step (counted under lines)"),
    "Defense/DefenseLine.cs:skipped": ("defs", ("DefenseStepDef", 0.5), 40, "per line: steps set aside by hand, one per step (counted under lines)"),
    "Defense/DefenseLine.cs:plans": ("fixed", C["DefensePlans"], 180, "per line: DefenseLine.MaxPlans (counted under lines)"),
    "Defense/DefenseLine.cs:raids": ("fixed", C["DefenseRaids"], 1100, "per line: the last DefenseLine.MaxRaids raids (counted under lines)"),
    "Defense/DefenseLine.cs:downed": ("fixed", 4, 120, "per raid: 4 at most (counted under lines)"),
    "Defense/DefenseLine.cs:lessons": ("fixed", 3, 40, "per raid: 3 at most (counted under lines)"),
    "Defense/DefenseLinesWatch.cs:running": ("while", 4, 600, "one per line while a raid lasts"),
    "Defense/DefenseLinesWatch.cs:downedSeen": ("while", COLONISTS, V, "colonists downed in the raid under way, cleared when it ends"),
}

# Collections kept per something counted elsewhere (inside a record already sized above), not added to the total.
NESTED_HINT = "(counted under"


def entries(kind, args, day):
    if kind in ("fixed", "settings"):
        return args
    if kind == "colonists":
        return args * COLONISTS
    if kind == "known":
        return args * known(day)
    if kind == "pairs":
        return args * PAIRS
    if kind == "defs":
        name, k = args
        return k * defs(name)
    if kind == "cap":
        n, rate = args
        return min(n, rate * day)
    if kind == "window":
        days, rate = args
        return rate * min(days, day)
    if kind == "yearly":
        return args * DAYS_PER_YEAR  # its fullest, at the year's end
    if kind == "while":
        return args
    if kind == "grows":
        return args * day
    raise ValueError(kind)


def saved_collections():
    rx = re.compile(r'Scribe_Collections\.Look\(ref ([A-Za-z0-9_.]+), "([^"]+)"')
    found = []
    for dirpath, _, files in os.walk(SRC):
        for f in sorted(files):
            if not f.endswith(".cs"):
                continue
            p = os.path.join(dirpath, f)
            rel = os.path.relpath(p, SRC).replace(os.sep, "/")
            for m in rx.finditer(open(p, encoding="utf-8-sig").read()):
                found.append(f"{rel}:{m.group(1).split('.')[-1]}")
    return sorted(set(found))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=os.path.join(ROOT, "docs", "save-size.md"))
    ap.add_argument("--strict", action="store_true")
    args = ap.parse_args()
    count_defs()
    found = saved_collections()
    missing = [k for k in found if k not in MODEL]
    stale = [k for k in MODEL if k not in found]
    growing = [k for k, v in MODEL.items() if v[0] == "grows"]
    rows = []
    days = [DAYS_PER_YEAR, 2 * DAYS_PER_YEAR, YEARS * DAYS_PER_YEAR]
    total = [0.0, 0.0, 0.0]
    for k in found:
        if k not in MODEL:
            continue
        kind, a, size, rule = MODEL[k]
        n = [entries(kind, a, d) for d in days]
        nested = NESTED_HINT in rule or kind == "settings"
        kb = n[2] * size / 1024
        if not nested:
            for i in range(3):
                total[i] += n[i] * size / 1024
        rows.append((k, kind, n, kb, rule, nested))

    L = ["# Save size over a long game (estimate)", ""]
    L.append("Written by `Tools/save_estimate.py` (run `python3 Tools/save_estimate.py` from the repository root; `--strict` fails")
    L.append("on a saved collection with no model, or one that grows without end). Every collection Rimfolk saves, the rule that")
    L.append(f"keeps it in bounds, and how many entries it holds after one, two and five in-game years ({DAYS_PER_YEAR}-day years) in a")
    L.append(f"colony of {COLONISTS}, with the game keeping {int(known(0)) - COLONISTS} more people it knows and 5 more each year. Rates are")
    L.append("generous guesses; sizes are rough XML sizes. Caps named as constants are read from the source. \"Counted under\" rows are")
    L.append("kept inside another record (a journal's lines, a heart's lists) and are already in that record's size.")
    L.append("")
    L.append(f"Saved collections found: {len(found)}; modelled: {len(found) - len(missing)}; growing without end: {len(growing)}.")
    L.append(f"Rimfolk's part of the save, roughly: **{total[0]:,.0f} KB** after a year, **{total[1]:,.0f} KB** after two, "
             f"**{total[2]:,.0f} KB** after five.")
    L.append("")
    if missing:
        L.append("Not modelled (add them to MODEL in the script): " + ", ".join(f"`{m}`" for m in missing))
        L.append("")
    L.append("| Collection | Rule | Kind | 1 year | 2 years | 5 years | KB at 5 years |")
    L.append("|---|---|---|---|---|---|---|")
    for k, kind, n, kb, rule, nested in sorted(rows, key=lambda r: (-r[3] if not r[5] else 1e9, r[0])):
        L.append(f"| `{k}` | {rule} | {kind} | {n[0]:,.0f} | {n[1]:,.0f} | {n[2]:,.0f} | {('(settings file)' if kind == 'settings' else '(in its record)') if nested else f'{kb:,.1f}'} |")
    L.append("")
    out = "\n".join(L) + "\n"
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as f:
        f.write(out)
    print(f"{len(found)} saved collections, {len(missing)} not modelled, {len(growing)} growing without end, {len(stale)} models for collections no longer saved")
    print(f"about {total[0]:,.0f} KB after a year, {total[1]:,.0f} KB after two, {total[2]:,.0f} KB after five")
    for m in missing:
        print("not modelled: " + m)
    for g in growing:
        print("grows without end: " + g)
    for s in stale:
        print("no longer saved: " + s)
    print("wrote " + os.path.relpath(args.out, ROOT))
    if args.strict and (missing or growing):
        sys.exit(1)


if __name__ == "__main__":
    main()
