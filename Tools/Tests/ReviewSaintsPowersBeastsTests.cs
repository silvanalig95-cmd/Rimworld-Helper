using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the saints, the old powers and the beasts (docs/review-saints-powers-beasts.md,
/// Tools/saints_powers_beasts_audit.py): the bugs found, each kept fixed, the words made true and the modest improvements.
/// Nobody brought back to life is asked about or kept as a saint; a large colony's people take their faith's damned to
/// heart once, never again every few days; a saint's relic is set aside even when the one who asked is away; a god going by
/// takes the god's will; the dead that come up or walk the road rest their kind in the harm budget; a stampede's blow is the
/// everyday hurts' own wound, never on the head; a beast nemesis comes back for blood only as the hurts allow; references
/// to beasts the world let go are never saved; a legend doesn't move out of the region under a caravan on its way to it;
/// the casters' card says what each really got; the sick pray at a healer saint's place; Quiet Wonders where a saint's day
/// comes, a relic is laid, a stone hums and the dead walk the road; three passes made lighter.
/// </summary>
public static class ReviewSaintsPowersBeastsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the saints, the old powers and the beasts: " + what);
        }

        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        var saints = Code("Gods/Saints/Saints.cs");
        var places = Code("Gods/Saints/SaintsPlaces.cs");
        var council = Code("Gods/Saints/SaintsCouncil.cs");
        var book = Code("Gods/Saints/SaintsBook.cs");
        var frame = Code("OldPowers/OldPowers.cs");
        var finds = Code("OldPowers/OldPowersFinds.cs");
        var night = Code("OldPowers/OldPowersNight.cs");
        var herds = Code("Beasts/GreatHerds.cs");
        var nemeses = Code("Beasts/BeastNemeses.cs");
        var alphas = Code("Beasts/PackAlphas.cs");
        var legend = Code("Beasts/RegionLegend.cs");

        // ================= Bugs =================

        // ---- Nobody brought back to life is asked about, named or kept as a saint ----
        // Before: a colonist who died, was waiting for the council's card and was brought back (a serum, a spell, the void's
        // own) was still asked about as "the fallen", could be named a saint while alive, and a saint brought back had the day
        // of their death kept each year with the lines of their death.
        C(SaintsMath.IdNumber("Human1234") == 1234 && SaintsMath.IdNumber("Thing_Human12") == 12 && SaintsMath.IdNumber("Human") == -1
          && SaintsMath.IdNumber("") == -1 && SaintsMath.IdNumber(null) == -1, "the number a pawn's id ends with, to find them without building every id");
        var lives = Between(saints, "public static bool LivesAgain(string pawnId)", "/// <summary>The death waiting longest");
        C(lives.Contains("PawnsFinder.AllMapsWorldAndTemporary_Alive") && lives.Contains("p.thingIDNumber == number") && lives.Contains("p.ThingID == pawnId"),
            "alive again anywhere: at a home, on the road or in the world");
        C(Between(council, "public override bool TryCast(", "public override void AddTags(").Contains("if (Saints.LivesAgain(c.pawnId))"),
            "the council isn't asked about one alive again (their death let go)");
        C(Between(saints, "public static void Daily(int now)", "private static void Seen(").Contains("|| LivesAgain(c.pawnId));"),
            "the day's pass lets go a waiting death whose one lives again");
        C(Between(saints, "public static ColonySaint Name(SaintCandidate c, Map map, Pawn by)", "public static NamedArgument[] Args(ColonySaint s)").Contains("if (LivesAgain(c.pawnId)) return null;"),
            "nobody living is named a saint, even when they came back after the card was asked");
        var feasts = Between(places, "public static void Feasts(Map map, int now)", "public static bool Keep(");
        C(feasts.Contains("if (Saints.LivesAgain(s.pawnId)) continue;") && feasts.IndexOf("s.lastFeastYear = year;", StringComparison.Ordinal) < feasts.IndexOf("LivesAgain", StringComparison.Ordinal),
            "no day of their death kept while a saint walks among the living (the year counted, so it isn't looked at again)");

        // ---- A large colony's people take their faith's damned to heart once, never again ----
        // Before: past two hundred (a person, a damned) the oldest were let go each day and taken to heart again the next,
        // their dread growing every few days.
        string key = SaintsMath.FearedKey(4321, 7, "Vorgath");
        C(key == "4321|7|Vorgath" && SaintsMath.FearedPawn(key) == 4321 && SaintsMath.FearedPawn("x|1|y") == -1 && SaintsMath.FearedPawn("") == -1,
            "the key of one who took a damned to heart, and the pawn it is about");
        C(SaintsMath.MayFear(0) && SaintsMath.MayFear(SaintsMath.MaxFeared - 1) && !SaintsMath.MayFear(SaintsMath.MaxFeared), "nobody new past the cap");
        // Sixty people of a faith with four damned, every day for a season: each takes each damned to heart once at most.
        var kept = new List<string>();
        var times = new Dictionary<string, int>();
        for (int day = 0; day < 15; day++)
            for (int p = 0; p < 60; p++)
                for (int d = 0; d < 4; d++)
                {
                    string k = SaintsMath.FearedKey(p, d, "D" + d);
                    if (kept.Contains(k)) continue;
                    if (!SaintsMath.MayFear(kept.Count)) break;
                    kept.Add(k);
                    times[k] = (times.TryGetValue(k, out int t) ? t : 0) + 1;
                }
        C(times.Values.All(t => t == 1) && kept.Count == SaintsMath.MaxFeared, "sixty people and four damned over a season: each taken to heart once at most (" + times.Count + " of 240)");
        var feared = Between(saints, "private static void DamnedFeared(SaintsBook b)", "// ================= The book");
        C(feared.Contains("PawnsFinder.AllMapsWorldAndTemporary_Alive") && feared.Contains("b.feared.RemoveAll(k => !alive.Contains(SaintsMath.FearedPawn(k)));")
          && feared.Contains("if (!SaintsMath.MayFear(b.feared.Count)) return;") && feared.Contains("SaintsMath.FearedKey(p.thingIDNumber, s.god.id, s.name)"),
            "the dead's and the long gone's let go first, and nobody added past the cap");
        C(!book.Contains("feared.RemoveAt(0)"), "the oldest are never let go to be taken to heart again");

        // ---- A saint's relic is set aside even when the one who asked is away ----
        var relic = Between(saints, "private static void Relic(ColonySaint s, Map map, Thing grave, Pawn by)", "// ================= The passes");
        C(relic.Contains("if (!atGrave) by = SetsAside(map, by);") && relic.Contains("Worship.Priest(map)") && relic.Contains("Homes.People(map).FirstOrDefault(p => Here(p) && Worship.Ours(p))"),
            "by the grave, else by the one who asked if at home, else the priest or someone of the colony at home, as the card promised");
        C(relic.Contains("(atGrave ? \"CC_Saint_RelicSet_Grave\" : \"CC_Saint_RelicSet\")"), "the words say where it was laid and who laid it");

        // ---- A god going by takes the god's will ----
        C(OldPowersMath.GodsOwn(OldPower.GodPasses) && OldPowersMath.All.Count(OldPowersMath.GodsOwn) == 1, "of the old powers only a god going by is a god's own doing");
        var hourly = Between(frame, "public static void Hourly(int now)", "/// <summary>Its call at a home now");
        C(hourly.Contains("float chance = OldPowersMath.CheckChance(e, since, why, lever);")
          && hourly.Contains("var passing = OldPowersMath.GodsOwn(e) ? OldPowersFinds.Passing(map) : null;")
          && hourly.Contains("if (passing != null) chance = GodWill.Chance(passing, map, chance, GodBeat.Sign, GodIntentionsMath.PassingFits);")
          && hourly.Contains("if (passing != null) GodIntentions.Happened(passing, map, GodBeat.Sign, GodIntentionsMath.PassingFits);") && hourly.Contains("if (!Rand.Chance(chance)) continue;"),
            "its chance takes the will of the god that would go by (GodWill.Chance), as every one of the gods' doings does");
        C(finds.Contains("internal static God Passing(Map map) => map == null ? null : PassingGod(map, out _);"), "the god that would go by, the same one its beginning picks");

        // ---- The dead that come rest their kind in the harm budget ----
        C(Between(finds, "private static bool Wake(Map map, IntVec3 cell)", "// ================= The beast that spoke").Contains("HarmBook.Instance?.Came(HarmKinds.Uncanny, Now);"),
            "the dead come up out of the ground: the uncanny kind rests a while in the budget, as a wound of it does");
        C(Between(night, "public static bool DeadRoad(", "/// <summary>The game's small shambler swarm").Contains("HarmBook.Instance?.Came(HarmKinds.Uncanny, Now);"),
            "the dead walking the road as the game's shamblers: the same");

        // ---- A stampede's blow is the everyday hurts' own wound ----
        // Before: the game's raw blunt blow of 6 to 16, which could land on the head or the neck, past the hurts' own rule
        // (an arm, a leg or the torso, never more than the part has left).
        var knock = Between(herds, "private static void Knock(Pawn r, Pawn p, Map map, HerdWatch w)", "// ---------------- The pause while they pass");
        C(knock.Contains("Harm.Injure(p, HurtKind.Bruise, HurtWhere.Any, low, high, HarmKinds.Stampede, HurtClass.Injury, r)") && !Regex.IsMatch(herds, @"TakeDamage\("),
            "a bruise on an arm, a leg or the torso by the hurts' own wound, named for the runner, its kind noted; no raw blow");
        C(knock.Contains("p.stances?.stunner?.StunFor(BeastsMath.KnockedDownTicks, r, false)"), "knocked down for a moment, as the words say (the game's stun, shown over them)");
        foreach (float size in new[] { 1.2f, 2.4f, 4f, 9f })
        {
            var (low, high) = BeastsMath.TrampleRange(size);
            C(low > 0f && low <= high && low >= BeastsMath.TrampleDamage(size, 0f) - 0.01f && high <= BeastsMath.TrampleDamage(size, 1f) + 0.01f && high <= 20f,
                $"a runner of {size}: the blow between {low:0.0} and {high:0.0}, the old blow's own range");
        }
        C(BeastsMath.KnockedDownTicks >= 30 && BeastsMath.KnockedDownTicks <= 300, "down a second or two, no longer");
        C(Between(herds, "private static void Trample(", "/// <summary>").Contains("about ??= map.mapPawns.AllPawnsSpawned.ToList();"),
            "who is on the map read once a look, not once for each runner");

        // ---- A beast nemesis comes back for blood only as the hurts allow ----
        C(!BeastsMath.ForBlood(0f, 0f) && !BeastsMath.ForBlood(0f, float.NaN), "never for blood with the hurts from everyday life off");
        bool same = true;
        for (float roll = 0f; roll < 1f; roll += 0.01f) same &= BeastsMath.ForBlood(roll, 1f) == BeastsMath.ForBlood(roll);
        C(same, "at the hurts' scale of 1, as it always was (one time in three)");
        C(BeastsMath.ForBlood(BeastsMath.BloodChance * 1.5f, 2f) && !BeastsMath.ForBlood(BeastsMath.BloodChance * 0.6f, 0.5f) && BeastsMath.ForBlood(0.99f, 10f),
            "more often as the hurts' setting and the storyteller ask, less at less, never past certain");
        C(nemeses.Contains("if (!BeastsMath.ForBlood(Rand.Value, Harm.On ? Harm.Scale : 0f)) return;"), "its return reads the hurts' setting and the storyteller's lean");

        // ---- References to beasts the world let go are never saved ----
        C(Between(alphas, "public void ExposeData()", "public static class PackAlphas").Contains("if (alpha != null && alpha.Discarded) alpha = null;"),
            "an ended pack's alpha the world let go");
        C(Between(nemeses, "public class BeastFlight", "public class BeastOath").Contains("if (Scribe.mode == LoadSaveMode.Saving && beast != null && beast.Discarded) beast = null;"),
            "a fled beast the world let go");
        C(Between(nemeses, "public class BeastOath", "public static class BeastNemeses").Contains("if (Scribe.mode == LoadSaveMode.Saving && sworn != null && sworn.Discarded) sworn = null;"),
            "an oath's sworn one the world let go");

        // ---- A legend doesn't move out of the region under a caravan on its way ----
        C(BeastsMath.LegendHeld(true, 0) && BeastsMath.LegendHeld(true, BeastsMath.LegendHoldDays - 1) && !BeastsMath.LegendHeld(true, BeastsMath.LegendHoldDays)
          && !BeastsMath.LegendHeld(false, 0) && BeastsMath.LegendHoldDays >= 5 && BeastsMath.LegendHoldDays <= 15,
            "its end waits a day at a time while the colony is out to meet it, " + BeastsMath.LegendHoldDays + " days at most");
        var hold = Between(legend, "private static void Hold(WorldSituation s, Pawn x)", "/// <summary>The day:");
        C(Between(legend, "public override string Hourly(WorldSituation s)", "private static void Hold(").Contains("Hold(s, x);")
          && hold.Contains("bool met = x.Spawned || Awaited(GroundOf(s));") && hold.Contains("s.endTick = now + GenDate.TicksPerDay;") && hold.Contains("s.AddNum(\"heldDays\");"),
            "a caravan on the road to its ground or standing on it, or the beast out on its ground before them: its end waits");
        C(legend.Contains("else if (ending?.key == \"moved\") WalksOff(Beast(s));") && Between(legend, "private static void WalksOff(Pawn x)", "// ---------------- Dev mode").Contains("new LordJob_ExitMapBest(LocomotionUrgency.Walk"),
            "when it moves on all the same with the caravan there, it walks off that map, as the words say");

        // ---- The casters' card says what each really got ----
        var charged = Between(night, "public static bool Charged(", "internal static void ChargedStep(");
        C(charged.Contains("if (kind == OldPowersMath.Caster.Mage && !FillMana(c)) kind = OldPowersMath.Caster.Sensitive;")
          && charged.Contains("got[c] = kind;") && charged.Contains("\"charged,\" + got[c]"),
            "a mage whose mana couldn't be filled is told (and says) only that they felt it, never that their mana is full");
        C(night.Contains("n.GetType().FullName == \"TorannMagic.Need_Mana\" || n.def?.defName == \"TM_Mana\""), "the mana read as the mage is known by, the need's class or its def");

        // ================= The words made true, and improvements =================

        // ---- The sick pray at a healer saint's place, as the council was asked ----
        var prayers = Between(places, "public static void Prayers(Map map, int now)", "/// <summary>Dev:");
        C(prayers.Contains("bool healer = v.colony != null && v.colony.reason == SaintReason.Healer;") && prayers.Contains("Devotee(p, v.god, v.ideo) || healer && SickComes(p)"),
            "at a healer's place the sick and the hurt come to pray too, devoted or not");
        var sick = Between(places, "public static bool SickComes(Pawn p)", "/// <summary>Dev:");
        C(sick.Contains("p.Downed") && sick.Contains("Worship.Scoffer(p)") && sick.Contains("h.def.makesSickThought") && sick.Contains("!injury.IsPermanent()"),
            "the sick or hurt who are up and about, never a scoffer; an old scar doesn't count");
        C(Between(places, "public static void PrayArrive(Pawn p, Thing t)", "/// <summary>The prayer said").Contains("healing ? \"healing\" : null"), "and pray for their own mending");
        var pool = XDocument.Load(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Saints.xml")).Root!.Elements().First(e => e.Element("defName")?.Value == "Rimfolk_Pool_Saint_Prayer")
            .Descendants("li").Select(l => l.Value).Where(l => l.Contains("healing")).ToList();
        C(pool.Count(l => !l.Contains("olde")) >= 2 && pool.Count(l => l.Contains("olde")) >= 2, "two plain lines and two in the old voice for it");
        foreach (var l in pool)
        {
            string body = Regex.Replace(l, @"^\[[^\]]*\]\s*", "");
            C(body.TrimEnd('.').IndexOfAny(new[] { '.', '?', '!' }) < 0 && !body.Contains("—") && body.EndsWith("."), "'" + body + "' is one plain sentence");
        }

        // ---- Quiet Wonders where something shows on the map (nothing new without it) ----
        C(relic.Contains("if (laid != null && laid.Spawned) QWSweep.Remembered(map, laid.DrawPos, QWSweepMath.GraveFound);"), "memory lights rising off a saint's relic as it is laid");
        C(Between(places, "public static bool Keep(ColonySaint s, Map map, int now)", "// ================= Prayers").Contains("if (place is Building_Grave && place.Spawned) QWSweep.Remembered(map, place.TrueCenter(), QWSweepMath.GraveMourned);"),
            "memory lights off the saint's grave as their day comes, the day they died");
        C(Between(night, "internal static void StoneStep(", "// Those who sleep near it").Contains("if (Rand.Chance(0.5f)) QWSweep.Trickle(map, at, stone.def, false);"),
            "a little grit shaken off the humming stone in its own colour");
        C(Between(night, "internal static void DeadRoadStep(", "// ================= Another sky").Contains("if (p.count % 3 == 0) QWLand.Mist(map, cell, 1, 1.5f);"),
            "a low mist left lying along the dead's road");
        var trickle = Between(Code("Integrations/QWSweep.cs"), "public static bool Trickle(", "/// <summary>");
        C((trickle.Contains("if (!InView(map, cell)) return false;") || trickle.Contains("if (!InView(map, cell)) return Unseen(map);")) && Between(Code("Nature/QWLand.cs"), "internal static int Mist(Map map, IntVec3 at, int count, float radius = 4f)", ";").Contains("!On ||"),
            "each shows only with Quiet Wonders on and in view (out of view nothing is made, the game's own in its place neither: the performance review)");

        // ---- Lighter passes ----
        C(Between(finds, "internal static ThingDef ScrollDef()", "public static bool Scroll(").Contains("var spell = Spells(scrolls).RandomElementWithFallback();")
          && finds.Contains("if (spells != null) return spells;"), "the spell scrolls read once, not through every def each hour of the scroll's window");
        C(Between(places, "internal static Gizmo GizmoFor(Thing t)", "private static void Menu(").Contains("if (r == null && !AnyChoice())"),
            "a statue's button asks whether there is a saint to raise it to without building the menu every frame");

        // ================= The audit and the notes =================
        string audit = Path.Combine(root, "Tools", "saints_powers_beasts_audit.py");
        C(File.Exists(audit) && File.ReadAllText(audit).Contains("def check_harm()") && File.ReadAllText(audit).Contains("def check_gods()"),
            "the audit reads the keys, the hurts, the gods' part, the effects and the card");
        string doc = Path.Combine(root, "docs", "review-saints-powers-beasts.md");
        C(File.Exists(doc), "the review is written (docs/review-saints-powers-beasts.md)");
        if (File.Exists(doc))
        {
            string notes = File.ReadAllText(doc);
            C(notes.Contains("<!-- saints_powers_beasts_audit: start -->") && notes.Contains("<!-- saints_powers_beasts_audit: end -->"), "the review keeps the audit's part between its markers");
            foreach (var f in new[] { "Saints.cs", "SaintsPlaces.cs", "SaintsCouncil.cs", "OldPowers.cs", "OldPowersFinds.cs", "OldPowersNight.cs", "GreatHerds.cs", "BeastNemeses.cs", "PackAlphas.cs", "RegionLegend.cs" })
                C(notes.Contains(f), "the review names " + f);
            C(notes.Contains("Not tried in the game"), "the review says what wasn't tried in the game");
        }
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
