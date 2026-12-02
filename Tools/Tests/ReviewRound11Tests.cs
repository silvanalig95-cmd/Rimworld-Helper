using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of content round 11's world and council parts (docs/review-round-11.md): the camps, world events, missions and
/// encounters of release 0.374.0 and the council's questions and events on the map of 0.375.0, read against their notes and
/// the game's own ways. The faults found, each kept fixed: the clear-out burning only the worn-out clothes (the bill's own hit
/// points, not the count's); the rot told to the game's list of what wants mending; the carcass dragged out left forbidden
/// out there; the bed of healing herbs planted in its own field, and the planting's words by what went in; the new store only
/// in a storeroom, a workshop or a room of no other use; the spare one the colonist may take up; the butcher's bill keeping
/// the recipe's fresh and rotten settings; the boatmen by the water and the berry-pickers by the bushes; the mowers never at
/// the anima grass; the charcoal-burners leaving the land's trees once the colony's logs are at their fire; the rich field's
/// trees only where felling is not held wrong; a butcher's spot marked anew with its orders; a gate in the field's fence.
/// </summary>
public static class ReviewRound11Tests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of round 11: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Words(string file) => File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", file));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        var events = Code("Happenings/Round11Events.cs");
        var council = Code("Dilemmas/DilemmaWorkers_Round11Council.cs");
        var camps = Code("Camps/CampRound11World.cs");
        var world = Code("World/Variety/WorldRound11.cs");
        var things = Code("PlayOut/OnMapThings.cs");
        var timed = Code("PlayOut/OnMapTimed.cs");

        // ---- The clear-out burns only the worn-out clothes ----
        int top = R11CMath.TatteredBelow;
        C(RR11Math.Tattered(49, 100, top) && RR11Math.Tattered(0, 100, top) && !RR11Math.Tattered(50, 100, top) && !RR11Math.Tattered(100, 100, top),
            "worn out is under half its strength");
        C(!RR11Math.Tattered(1, 0, top) && !RR11Math.Tattered(-1, 100, top), "a thing without strength to read is never counted");
        // Read as the game reads a bill's hit points (the share rounded to a hundredth): what is counted is what the bill takes.
        float burnTop = RR11Math.BurnTop(top);
        foreach (var (hp, max) in new[] { (49, 100), (50, 100), (99, 200), (100, 200), (149, 300), (148, 300), (66, 133), (67, 135), (1, 3), (2, 5) })
        {
            float share = (float)Math.Round(hp * 100.0 / max, MidpointRounding.ToEven) / 100f;
            bool burned = share <= burnTop + 0.0001f;
            C(burned == RR11Math.Tattered(hp, max, top), $"a piece at {hp} of {max}: counted as worn out exactly when the bill would burn it");
        }
        C(burnTop < 0.5f && burnTop >= 0.48f, "the bill's top is just under half (" + burnTop + ")");
        var clearOut = Between(events, "class DilemmaEffect_R11CClearOut", "class DilemmaEffect_R11CNewBlade");
        C(clearOut.Contains("bill.ingredientFilter.AllowedHitPointsPercents = new FloatRange(0f, RR11Math.BurnTop(R11CMath.TatteredBelow))") && !clearOut.Contains("bill.hpRange ="),
            "the clear-out's bill takes only what is worn out (its ingredient filter; the count's own range alone let the fire take any clothes)");
        C(Between(events, "public static int Tattered(", "// ----").Contains("RR11Math.Tattered("), "the clothes counted are those the bill burns");

        // ---- The rot is seen by the game's menders ----
        var rot = Between(events, "private static void Rot(HappeningContext ctx)", "// ===================== The round's effects");
        C(rot.Contains("b.HitPoints -= loss") && rot.Contains("listerBuildingsRepairable.Notify_BuildingTookDamage(b)"),
            "the rot's damage is told to the game's list of what wants mending, so the repair party and the builders find it");

        // ---- The carcass dragged out stays out ----
        var drag = Between(events, "class DilemmaEffect_R11CDragOut", "class DilemmaEffect_R11CRelease");
        C(drag.Contains("c.SetForbidden(true, false)") && !drag.Contains("c.SetForbidden(false, false)"),
            "the carcass is forbidden as it is dragged out, so the haulers leave it out there (the haul goes on with a thing forbidden from its start)");
        C(drag.Contains("map.zoneManager.ZoneAt(c) == null"), "and never dropped in a zone of the colony's");
        C(drag.Contains("OwnHappenings.Job(p, job)") && drag.Contains("OwnHappenings.Held(p)"), "still the frame's one door: never one drafted, in a break, down or on the player's order");

        // ---- The carcass is a beast of the wild, never a Pokémon nor a sacred animal ----
        var carcass = Between(events, "public static Corpse Carcass(Map map)", "private static bool CarcassNow");
        C(carcass.Contains("WildLife.KindOk(c.InnerPawn.kindDef)") && carcass.Contains("!PokeWorldLink.IsPokemon(c.InnerPawn)") && carcass.Contains("!SacredAnimals.HeldSacred(c.InnerPawn)"),
            "the carcass to butcher or drag off is a beast the wild follows, never a Pokémon nor one a faith of the colony's holds sacred, as the hunt's own kill");

        // ---- Never the faith's relic or a persona weapon given away or taken up ----
        C(Between(council, "public static Thing FinestPiece(Map map)", "public static List<Thing> SpareArms").Contains("!t.IsRelic()")
          && Between(council, "public static Thing FinestPiece(Map map)", "public static List<Thing> SpareArms").Contains("CompBladelinkWeapon"),
            "the finest piece given to cool neighbours is never the faith's relic nor a persona weapon");
        C(Between(council, "public static List<Thing> SpareArms(Map map, int max)", "public static SkillDef CombatSkill").Contains("!t.IsRelic()"),
            "the spare arms given or taken up are never the faith's relic");

        // ---- The butcher's bill keeps the recipe's own fresh and rotten settings ----
        var butcher = Between(events, "class DilemmaEffect_R11CButcher ", "class DilemmaEffect_R11CDragOut");
        C(butcher.Contains("SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading)") && butcher.Contains("SetAllow(c.def, true)"),
            "the carcass's bill narrows the kinds only; the special filters (fresh, rotten) stay as the recipe set them");
        // The same for every bill Rimfolk narrows (round 2's burning, round 3's meat, Variety3's crafting and cooking, round 11's art):
        // a bare SetDisallowAll() would also turn off "fresh", so fresh meat, food or a fresh body would never be taken.
        var bare = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => File.ReadAllText(f).Contains("ingredientFilter.SetDisallowAll()")).Select(Path.GetFileName).ToList();
        C(bare.Count == 0, "no bill's ingredient filter is cleared with its special filters (fresh, rotten) too" + (bare.Count == 0 ? "" : " (" + string.Join(", ", bare) + ")"));

        // ---- The bed of healing herbs ----
        var ground = Between(things, "public static bool Ground(ThingDef tree, IntVec3 c, Map map)", "\n        }");
        C(ground.Contains("Zone_Growing g && g.GetPlantDefToGrow() == tree") && !ground.Contains("c.GetZone(map) != null ||"),
            "a field set to this very plant is ground to plant in (the bed is made a field first; every cell of it was refused)");
        var bed = Between(events, "class DilemmaEffect_R11CHerbBed", "class DilemmaEffect_R11CKeepEggs");
        C(bed.IndexOf("RegisterZone", StringComparison.Ordinal) < bed.IndexOf("AddPlanting", StringComparison.Ordinal) && bed.Contains("SetPlantDefToGrow(herb)"),
            "the bed is a field of its herb before the hands go in, as before");
        C(RR11Math.PlantedKey(true, 1) == "CC_Saplings_One" && RR11Math.PlantedKey(true, 3) == "CC_Saplings_Many"
                                                            && RR11Math.PlantedKey(false, 1) == "CC_RR11_Planted_One" && RR11Math.PlantedKey(false, 4) == "CC_RR11_Planted_Many",
            "saplings for trees, the plant's own name for herbs and crops");
        C(Between(timed, "private static void EndPlanting(TimedThing k)", "private static bool Danger").Contains("RR11Math.PlantedKey("), "the planting's message is picked by what went in");
        var reviewWords = Words("Rimfolk_ReviewRound11.xml");
        C(reviewWords.Contains("<CC_RR11_Planted_One>") && reviewWords.Contains("{PLANT}") && reviewWords.Contains("<CC_RR11_Planted_Many>") && reviewWords.Contains("{N}"),
            "the planting's words for herbs and crops are written");

        // ---- The new store ----
        foreach (var ok in new[] { null, "None", "Room", "Storeroom", "CooledStoreroom", "Workshop", "VFEFactory_FactoryRoom" })
            C(RR11Math.StoreRoom(ok), "a new store may go in a room of role " + (ok ?? "(none)"));
        foreach (var no in new[] { "Bedroom", "Barracks", "PrisonCell", "PrisonBarracks", "Hospital", "DiningRoom", "RecRoom", "Kitchen", "Laboratory", "ThroneRoom", "WorshipRoom",
                     "ContainmentCell", "Barn", "Tomb", "Nursery", "Classroom", "Playroom", "GuestRoom", "DeathrestChamber", "PublicBathroom" })
            C(!RR11Math.StoreRoom(no), "never in a " + no);
        C(Between(events, "public static List<IntVec3> NewStoreCells", "public static Building_WorkTable Burner").Contains("RR11Math.StoreRoom(room.Role?.defName)"),
            "the new store's room is read by that rule (it took any room but a bedroom or a sickroom, a prison's barracks among them)");

        // ---- The spare weapon ----
        var spare = Between(events, "public static Thing Spare(", "// ---------------- As the letter comes");
        C(spare.Contains("EquipmentUtility.CanEquip(t, who)"), "the spare is one the colonist may take up as the game allows");
        C(Regex.Matches(Between(events, "class DilemmaEffect_R11CSpareBlade", "\n}\n"), @"R11CEvents\.Spare\([^)]*\)\)?, (ctx\??\.a)\)").Count == 3,
            "every look for the spare names who takes it up");

        // ---- The camps ----
        C(Between(camps, "public static bool WildGrass(Plant p)", ";").Contains("allowAutoCut") || Regex.IsMatch(camps, @"WildGrass\(Plant p\) =>[^;]*allowAutoCut"),
            "the mowers never cut a plant the game won't (the anima grass round its tree)");
        var boat = Between(camps, "class CampWorker_R11WBoatmen", "class CampWorker_R11WHoneyHunters");
        C(boat.Contains("public override IntVec3 SiteFor(") && boat.Contains("R11WCamps.Banks(map)"), "the boatmen pitch by the water, their boat drawn up on the bank");
        var berry = Between(camps, "class CampWorker_R11WBerryPickers", "class CampWorker_R11WCharcoal");
        C(berry.Contains("public override IntVec3 SiteFor(") && berry.Contains("R11WCamps.Bushes(map)"), "the berry-pickers pitch by the wild bushes they come for");
        C(Between(camps, "public static IntVec3 SiteBy(", "public static IEnumerable<IntVec3> Banks").Contains("CampLand.TryFindNear(") && camps.Contains("CampSite.MinFromColony"),
            "both through the camps' own site finder, clear of the colony and out past its ground");
        // The charcoal-burners' logs
        C(RR11Math.LastAsked(new[] { "logs@12", "fee@13", "logs@15", "logsx@40", "learn@20" }, "logs") == 15 && RR11Math.LastAsked(new[] { "fee@3" }, "logs") == -1
                                                                                                                  && RR11Math.LastAsked(null, "logs") == -1,
            "the day the logs were last carried is read from the camp's marks");
        C(RR11Math.FellingSpared(10, 10) && RR11Math.FellingSpared(10, 11) && !RR11Math.FellingSpared(10, 12) && !RR11Math.FellingSpared(-1, 0) && !RR11Math.FellingSpared(12, 10),
            "no felling the day the logs come and the next");
        var charcoal = Between(camps, "class CampWorker_R11WCharcoal", "private static void Clamp");
        var campDefs = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_Round11_Camps_World.xml"));
        C(charcoal.Contains("RR11Math.FellingSpared(sold, today)") && charcoal.Contains("c.chopsToday = Mathf.Min(c.chopsToday, c.dayChops)"),
            "the burners leave the land's trees while the colony's logs feed their clamp, as the ask says");
        // The ask is asked once a stay (CampAsk.once), so its own mark has no day: the day is kept among the marks the first hour after.
        C(charcoal.Contains("marks.Contains(LogsAsk) && RR11Math.LastAsked(marks, LogsSold) < 0") && charcoal.Contains("marks.Add(LogsSold + \"@\" + today)")
          && charcoal.Contains("Math.Max(RR11Math.LastAsked(marks, LogsAsk), RR11Math.LastAsked(marks, LogsSold))"),
            "the logs' day is read whether the ask is marked once a stay or once a day");
        C(Code("Camps/CampAsks.cs").Contains("public bool once = true;") && !Between(campDefs, "<defName>Rimfolk_Camp_R11W_Charcoal</defName>", "</ColonyCouncil.CampKindDef>").Contains("<once>"),
            "the logs are asked once a stay, as the camp's frame marks them");
        C(Between(campDefs, "<defName>Rimfolk_Camp_R11W_Charcoal</defName>", "</ColonyCouncil.CampKindDef>").Contains("<key>" + CampWorkerKeys.Logs + "</key>"),
            "the ask the burners watch for is the one that carries the logs");

        // ---- The council's questions ----
        var open = Between(council, "public static bool OpenGround(", "\n        }");
        C(open.Contains("!p.def.plant.allowAutoCut"), "a new field never takes in a plant the game won't cut (an anima tree, a Gauranlen tree)");
        C(Regex.Matches(council, @"bool trees = R8E\.TreesAllowed\(map\);").Count >= 2 && council.Contains("private static bool Rich(Map map, IntVec3 c, float fields, bool trees)"),
            "the rich ground's trees go into the field only while nobody at home holds felling wrong, as the firebreak and the jungle cut back leave theirs");
        var move = Between(council, "class DilemmaEffect_R11CButcherMove", "// R11C-C8");
        C(move.IndexOf("InstallBlueprintUtility.CancelBlueprintsFor(t)", StringComparison.Ordinal) >= 0
          && move.IndexOf("InstallBlueprintUtility.CancelBlueprintsFor(t)", StringComparison.Ordinal) < move.IndexOf("PlaceBlueprintForReinstall", StringComparison.Ordinal),
            "the butcher's table is moved as the game's own order moves it, any earlier move called off first");
        var moveSpot = Between(council, "public static Building_WorkTable MoveSpot(", "// ---------------- C8");
        C(move.Contains("R11CCouncil.MarkedAtOnce(t)") && moveSpot.Contains("bill.Clone()") && moveSpot.Contains("InitializeAfterClone()") && moveSpot.Contains("AddBill(copy)")
          && moveSpot.IndexOf("AddBill(copy)", StringComparison.Ordinal) < moveSpot.IndexOf("old.Destroy(", StringComparison.Ordinal),
            "a butcher's spot is marked anew at once with the butcher's orders, the old one taken up after (a new spot came without them)");
        C(Between(council, "public static bool MarkedAtOnce(", ";").Contains("WorkToBuild"), "only a place with no work to build is marked at once, as the game marks it");
        var fence = Between(council, "class DilemmaEffect_R11CFenceField", "// R11C-C10");
        C(fence.Contains("R11CCouncil.GateCell(") && fence.Contains("cells.Remove(gateAt)") && council.Contains("GetNamedSilentFail(\"FenceGate\")"),
            "the field's fence has a gate on the side toward the colony, so beasts shut in when it closes can be led out");
        C(Between(council, "public static IntVec3 GateCell(", "\n        }").Contains("CardinalDirections.Any(d => inField.Contains(c + d))"), "the gate beside the field, never at a corner");

        // ---- The words ----
        var mine = Words("Rimfolk_Round11_Council.xml");
        foreach (var k in new[] { "CC_R11C_Impact_ButcherSpot", "CC_R11C_ButcherSpotMoved", "CC_R11C_Impact_FenceGate", "CC_R11C_FenceGateMarked" })
            C(mine.Contains("<" + k + ">"), k + ": written");
        string Value(string file, string key) => Regex.Match(file, "<" + key + ">(.*?)</" + key + ">").Groups[1].Value;
        foreach (var (file, k) in new[] { (reviewWords, "CC_RR11_Planted_One"), (reviewWords, "CC_RR11_Planted_Many"), (mine, "CC_R11C_Impact_ButcherSpot"), (mine, "CC_R11C_ButcherSpotMoved"),
                     (mine, "CC_R11C_Impact_FenceGate"), (mine, "CC_R11C_FenceGateMarked") })
        {
            var w = Value(file, k);
            C(w.Length > 0 && !w.Contains("—") && !w.Contains("!"), k + ": no em dash or exclamation mark");
        }

        // ---- Within the rules ----
        var review = Code("Happenings/ReviewRound11Math.cs");
        C(!Regex.IsMatch(review + Between(camps, "class CampWorker_R11WCharcoal", "\n}\n"), @"Sched\."), "no new offset on the clock");
        C(!Regex.IsMatch(events + council, @"TryTakeOrderedJob|jobs\.StartJob"), "every walk and carry still through the frame's one door");
        C(Regex.Matches(events + council, @"FleckMaker\.").Count == Regex.Matches(events + council, @"== 0\)\s*FleckMaker\.").Count,
            "every one of the game's effects still only when Quiet Wonders' showed nothing");
        // The round's radial looks inside the game's table (about 56 cells): the last review found one past it.
        const float Radial = 56f;
        int literal = 0;
        foreach (var (name, text) in new[] { ("events", events), ("council", council), ("camps", camps), ("world", world) })
            foreach (Match m in Regex.Matches(text, @"Radial(?:Cells|DistinctThings)Around\([^,()]+(?:\([^()]*\))?, (?:map, )?(\d+(?:\.\d+)?)f"))
            {
                literal++;
                C(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) <= Radial, $"{name}: a radial look of {m.Groups[1].Value} cells, inside the pattern");
            }
        C(literal >= 6, "the round's radial looks with their radius in place are read (" + literal + ")");
        C(R11CMath.CacheFar <= Radial && R11CMath.HerbReach > Radial && !Regex.IsMatch(events, @"RadialCellsAround\([^;]*HerbReach"),
            "the cache's look is inside the pattern; the herbs' wider reach is read from the things' list, never the pattern");

        return n;
    }
}

/// <summary>The camp asks' keys the review's fixes watch for (kept with the test so a renamed key is caught).</summary>
internal static class CampWorkerKeys
{
    public const string Logs = "logs";
}
