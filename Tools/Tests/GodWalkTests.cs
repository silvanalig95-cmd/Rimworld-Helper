using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// A god walking on the map (Source/ColonyCouncil/Gods/Presence/GodWalk*.cs, docs/gods-walking.md; the player, 5 December
/// 2026: "while she's cool and certainly having a godly presence, there isn't really any impact"): its places and Doing
/// line, its work where it stands, those who go to it and its answers, those near it, the animals, the land and the air,
/// guests and raiders, what it seems to wait for and what follows, what stays when it goes, its light on the portrait; how
/// often each comes in a stay (never spam); and in the source: the hooks, the harm budget, the god named only as the colony
/// knows it, nothing every tick, and every word the code asks for written.
/// </summary>
public static class GodWalkTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "a walking god: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.ReadAllText(Path.Combine(src, rel));
        var domains = GodPresenceMath.Domains;

        // ================= 1. Its places =================

        foreach (var d in domains)
        {
            C(GodWalkMath.PlaceOf(d, false) != WalkPlace.Want && GodWalkMath.PlaceOf(d, true) != WalkPlace.Want, d + ": a place of its own by day and by night");
        }
        C(GodWalkMath.PlaceOf("Harvest", false) == WalkPlace.Fields && GodWalkMath.PlaceOf("Healing", false) == WalkPlace.SickBed && GodWalkMath.PlaceOf("Dead", false) == WalkPlace.Graves
          && GodWalkMath.PlaceOf("Hearth", false) == WalkPlace.Hearth && GodWalkMath.PlaceOf("Waters", false) == WalkPlace.Water && GodWalkMath.PlaceOf("War", false) == WalkPlace.Walls,
            "the harvest's god goes to the fields, the healer to the sick, the dead's to the graves, the hearth's to the fire, the waters' to the water, war's to the walls");
        C(GodWalkMath.PlaceOf("Night", true) == WalkPlace.Dark && GodWalkMath.PlaceOf("Night", false) == WalkPlace.Trees, "the night's god goes into the dark at night, under the trees by day");
        C(GodWalkMath.ForAge(WalkPlace.Machines, false) == WalkPlace.Workshop && GodWalkMath.ForAge(WalkPlace.Machines, true) == WalkPlace.Machines
          && GodWalkMath.ForAge(WalkPlace.Fields, false) == WalkPlace.Fields, "every age: a machine god in a colony without power goes to the workshop");
        C(GodWalkMath.StayHoursMin >= 2 && GodWalkMath.StayHoursMax <= 6 && GodWalkMath.GoChance < 1f, "it stays a few hours at a place, and doesn't always set out");

        // ================= 2. Its work =================

        C(!GodWalkMath.WorkDue(GodWalkMath.WorkGapHours - 1, 0) && GodWalkMath.WorkDue(GodWalkMath.WorkGapHours, 0) && !GodWalkMath.WorkDue(99, GodWalkMath.WorksADay),
            "one piece of work every few hours, a few a day at most");
        C(GodWalkMath.WorksADay * GodWalkMath.WorkGapHours <= 24, "the day's works fit in a day");
        C(GodWalkMath.WorkKeys.Distinct().Count() == GodWalkMath.WorkKeys.Length && GodWalkMath.WorkKeys.Length < 31, "each work its own place in a stay's record");
        int seen = 0;
        seen = GodWalkMath.Book(seen, GodWalkMath.WorkBit("Hearth"));
        C(GodWalkMath.Booked(seen, GodWalkMath.WorkBit("Hearth")) && !GodWalkMath.Booked(seen, GodWalkMath.WorkBit("HearthLit")) && !GodWalkMath.Booked(seen, -1),
            "the first of each work in a stay goes in the book, after that only on the map");
        C(GodWalkMath.Finer(2) == 3 && GodWalkMath.Finer(4) == 5 && GodWalkMath.Finer(5) == 5 && GodWalkMath.Finer(6) == 6, "a piece made beside the craft god one step finer, never past masterwork");
        C(GodWalkMath.FinerGapHours >= 6, "and only once in some hours");

        // ================= 3. Going to it =================

        float Share(Func<float, bool> hit)
        {
            int k = 0;
            for (int i = 0; i < 100; i++)
                if (hit((i + 0.5f) / 100f))
                    k++;
            return k / 100f;
        }
        float kneelDevout = Share(r => GodWalkMath.Answer(WalkAsk.Kneel, TouchStance.Devoted, 0, false, 0f, 0, true, r) == WalkAnswer.Blessing);
        float kneelOrdinary = Share(r => GodWalkMath.Answer(WalkAsk.Kneel, TouchStance.Ordinary, 0, false, 0f, 0, true, r) == WalkAnswer.Blessing);
        C(kneelDevout > kneelOrdinary && kneelOrdinary > 0.15f && kneelDevout < 0.6f, $"kneeling: its blessing now and then, the devout more often ({kneelOrdinary:0.00}, {kneelDevout:0.00})");
        float healOwn = Share(r => GodWalkMath.Answer(WalkAsk.Heal, TouchStance.Ordinary, 0, true, 0f, 0, false, r) == WalkAnswer.Healed);
        float healOther = Share(r => GodWalkMath.Answer(WalkAsk.Heal, TouchStance.Ordinary, 0, false, 0f, 0, false, r) == WalkAnswer.Healed);
        C(healOwn > healOther && healOther > 0f, $"asking it to heal: the healer most of all ({healOwn:0.00}, {healOther:0.00})");
        float offerFit = Share(r => GodWalkMath.Answer(WalkAsk.Offer, TouchStance.Ordinary, 0, false, 1.2f, 0, false, r) is WalkAnswer.Blessing or WalkAnswer.Gift);
        float offerPoor = Share(r => GodWalkMath.Answer(WalkAsk.Offer, TouchStance.Ordinary, 0, false, 0.2f, 0, false, r) is WalkAnswer.Blessing or WalkAnswer.Gift);
        C(offerFit > offerPoor, $"an offering that suits it is taken more often ({offerFit:0.00}, {offerPoor:0.00})");
        C(Enumerable.Range(0, 100).All(i => GodWalkMath.Answer(WalkAsk.Question, TouchStance.Ordinary, 0, false, 0f, 0, false, i / 100f) == WalkAnswer.Words),
            "a question always has its words when it has no inspiration to give");
        C(GodWalkMath.Answer(WalkAsk.Kneel, TouchStance.Devoted, 0, false, 0f, GodWalkMath.AnswersADay, true, 0.01f) == WalkAnswer.TurnedAway, "past the day's answers it turns away");
        C(GodWalkMath.Answer(WalkAsk.Kneel, TouchStance.Scoffer, -3, false, 0f, 0, true, 0.1f) == WalkAnswer.Frightens
          && GodWalkMath.Answer(WalkAsk.Kneel, TouchStance.Devoted, -3, false, 0f, 0, true, 0.1f) == WalkAnswer.TurnedAway
          && GodWalkMath.Answer(WalkAsk.Kneel, TouchStance.Scoffer, 0, false, 0f, 0, true, 0.1f) != WalkAnswer.Frightens,
            "only a scorned god in a black temper frightens, and only a scoffer or one in dread of it");
        C(GodWalkMath.TemperAfter(0, WalkAsk.Offer, WalkAnswer.Gift, TouchStance.Ordinary) == 1 && GodWalkMath.TemperAfter(0, WalkAsk.Kneel, WalkAnswer.Ignored, TouchStance.Scoffer) == -1
          && GodWalkMath.TemperAfter(3, WalkAsk.Offer, WalkAnswer.Blessing, TouchStance.Ordinary) == GodWalkMath.TemperMax, "an offering taken warms it, a scoffer's ask cools it, within its bounds");
        C(GodWalkMath.TemperNow(0, -50f) == -1 && GodWalkMath.TemperNow(0, 50f) == 1 && GodWalkMath.TemperNow(-3, -50f) == GodWalkMath.TemperMin, "its temper: this stay's and the colony's standing with it");
        var answers = Enum.GetValues(typeof(WalkAnswer)).Cast<WalkAnswer>().ToList();
        C(answers.All(a => GodWalkMath.AnswerMood(a) >= 0 && GodWalkMath.AnswerMood(a) <= 4) && GodWalkMath.AnswerMood(WalkAnswer.Blessing) == 0 && GodWalkMath.AnswerMood(WalkAnswer.Frightens) == 4,
            "every answer has its mood");
        C(GodWalkMath.FavourOf(WalkAsk.Offer, WalkAnswer.Gift) > 0f && GodWalkMath.FavourOf(WalkAsk.Question, WalkAnswer.Words) == 0f, "an offering taken moves its hidden favour");
        C(GodWalkMath.AnswersADay <= 3, "three answers a day at most");

        // ================= 4. Those near it =================

        C(GodWalkMath.Near(TouchStance.Devoted, 0) == WalkNear.Awe && GodWalkMath.Near(TouchStance.Dreads, 2) == WalkNear.Fear && GodWalkMath.Near(TouchStance.Ordinary, 0) == WalkNear.Wonder
          && GodWalkMath.Near(TouchStance.Ordinary, -1) == WalkNear.Unease && GodWalkMath.Near(TouchStance.Scoffer, 0) == WalkNear.None, "awe for its devout, wonder or unease for others, fear for those in dread, nothing for a scoffer");
        C(GodWalkMath.NearStage(WalkNear.Awe) == 0 && GodWalkMath.NearStage(WalkNear.Fear) == 3 && GodWalkMath.NearStage(WalkNear.None) == -1, "each feeling its thought's stage");
        C(GodWalkMath.Waver(TouchStance.Ordinary, 0.9f, true) < 0f && GodWalkMath.Waver(TouchStance.Ordinary, 0.9f, false) == 0f && GodWalkMath.Waver(TouchStance.Ordinary, 0.45f, true) == 0f
          && GodWalkMath.Waver(TouchStance.Devoted, 0.5f, false) > 0f && GodWalkMath.Waver(TouchStance.Ordinary, 0.402f, true) >= -0.0021f,
            "a firm believer of another faith wavers a little, never below the floor; its devout grow steadier");
        C(-GodWalkMath.Waver(TouchStance.Ordinary, 1f, true) * 24f <= 0.15f, "a whole day near it moves another faith's certainty by less than a sixth");

        // ================= 5. The animals =================

        C(GodWalkMath.TrainChance("Hunt") > GodWalkMath.TrainChance("War") && GodWalkMath.TrainChance("Wild") >= 0.5f, "animals take to the hunt's and the wild's gods most");
        C(!GodWalkMath.WildStays(23f, "Wild", 0f) && GodWalkMath.WildStays(30f, "Wild", 0.2f) && !GodWalkMath.WildStays(30f, "War", 0.2f), "a wild one that walked with it a day or more may stay");
        C(GodWalkMath.PredatorCells >= 12f && GodWalkMath.AnimalHealHours >= 8, "predators near it leave off hunting; a hurt animal heals, twice a day at most");

        // ================= 6. The land and the air =================

        C(GodWalkMath.Heat("Hearth") > 0f && GodWalkMath.Heat("Dead") < 0f && GodWalkMath.Heat("Way") == 0f, "warmth near the hearth's god, a chill near the dead's");
        C(GodWalkMath.KeepsFire("Hearth") && !GodWalkMath.KeepsFire("Waters"), "a fire steadies near the hearth's god, goes out near the others");
        var weathers = new HashSet<string> { "Clear", "Fog", "Rain", "DryThunderstorm", "RainyThunderstorm", "FoggyRain", "SnowGentle", "SnowHard" };
        foreach (var d in domains)
            foreach (var f in new[] { false, true })
                foreach (var r in new[] { false, true })
                {
                    string w = GodWalkMath.WeatherOf(d, f, r, f, !r);
                    C(w == null || weathers.Contains(w), $"{d}: its weather is the game's own ({w})");
                }
        C(GodWalkMath.WeatherOf("Storm", false, false, false, false) == "RainyThunderstorm" && GodWalkMath.WeatherOf("Storm", true, false, false, false) == "SnowHard"
          && GodWalkMath.WeatherOf("Way", false, false, false, false) == null, "the storm's god brings its storm (snow in the cold); a road's god none");
        double weatherDay = 1.0 - Math.Pow(1.0 - GodWalkMath.WeatherHourChance, 24);
        C(Math.Abs(weatherDay - GodWalkMath.WeatherChance) < 0.005 && GodWalkMath.WeatherChance <= 0.25f,
            $"its weather comes about one day in four, rolled hour by hour ({weatherDay:0.000} a day, not nearly every day)");
        C(GodWalkMath.HourlyGrowth("Wild") > 0f && GodWalkMath.HourlyGrowth("War") == 0f, "plants round the green gods grow on");

        // ================= 7. Others on the map =================

        C(GodWalkMath.FalterChance("War") == 0f && GodWalkMath.FalterChance("Night") > 0f && GodWalkMath.FleeChance("Night") < GodWalkMath.FalterChance("Night"),
            "raiders falter near it, fewer run; the war god doesn't scare them off, it steadies its side");
        C(GodWalkMath.Steadies("War") && !GodWalkMath.Steadies("Harvest"), "the war god steadies the colony's fighters");
        C(GodWalkMath.FleeAStay <= 3 && GodWalkMath.GiftsAStay <= 2, "a few raiders run, a visitor or two brings a gift, a stay");

        // ================= 8. What it seems to wait for =================

        C(GodWalkMath.WantFor("Hearth", true, true, false, false, false, false, false) == WalkWant.Hearth && GodWalkMath.WantFor("Hearth", true, false, false, false, false, false, false) == WalkWant.Honour
          && GodWalkMath.WantFor("Way", false, false, false, false, false, false, false) == WalkWant.None && GodWalkMath.WantFor("Harvest", false, false, true, false, false, false, false) == WalkWant.Dead,
            "its domain's want first, the unburied dead for any god, else to be honoured at its place, else nothing");
        C(GodWalkMath.Want(true, 0) == GodWalkMath.WantState.Done && GodWalkMath.Want(false, GodWalkMath.WantWaitHours - 1) == GodWalkMath.WantState.Waiting
          && GodWalkMath.Want(false, GodWalkMath.WantWaitHours) == GodWalkMath.WantState.Ignored, "done brings a blessing; left long enough, its temper turns");
        C(GodWalkMath.WantWaitHours >= 24, "the colony has a day and more to see to it");
        C(GodWalkMath.Anger(false, false, false, 0.3f) == WalkAnger.None && GodWalkMath.Anger(true, false, false, 0.9f) == WalkAnger.Break
          && GodWalkMath.Anger(false, true, true, 0.1f) == WalkAnger.Wither && GodWalkMath.Anger(false, true, true, 0.9f) == WalkAnger.Frighten, "an angry god's act: what is near to break, wilt or frighten");
        C(GodWalkMath.WantDone > 0f && GodWalkMath.WantIgnored < 0f && GodWalkMath.WantsAStay <= 2 && GodWalkMath.WantAfterHours >= 4, "twice a stay at most, only after a while");

        // ================= 10. Remembering, 11. the portrait =================

        C(!GodWalkMath.StoodLong(GodWalkMath.MarkHours - 1) && GodWalkMath.StoodLong(GodWalkMath.MarkHours) && GodWalkMath.Better(5, 4) && !GodWalkMath.Better(4, 4),
            "the place it stood longest, if long enough, becomes a place the colony remembers");
        C(GodWalkMath.PortraitLight(0f, 6f, 0f) == 1f && GodWalkMath.PortraitLight(7f, 6f, 0f) == 0f && GodWalkMath.PortraitLight(2f, 6f, 0f) > GodWalkMath.PortraitLight(4f, 6f, 0f)
          && GodWalkMath.PortraitLight(1f, 6f, 1f) >= 0.6f * GodWalkMath.PortraitLight(1f, 6f, 0f) && GodWalkMath.PortraitLight(float.NaN, 6f, 0f) == 0f,
            "its light on the portrait: by how near, a little less by day, never outshone as a lamp is");

        // ================= Per stay, never spam (a three-day stay) =================

        int days = 3;
        int works = GodWalkMath.WorksADay * days;
        int answersMost = GodWalkMath.AnswersADay * days;
        int notable = GodWalkMath.WorkKeys.Length + GodWalkMath.WantsAStay * 2 + 1 + 1 + 1 + GodWalkMath.GiftsAStay + 1;
        C(works <= 9 && answersMost <= 9, $"a three-day stay: {works} works at most (the first of each kind told and kept, the rest shown on the map only), {answersMost} answers at most");
        C(GodWalkMath.WantsAStay + 1 <= 3, "its wants and its anger: two wants and one act of anger a stay at most");
        C(notable < 40, $"the notable messages a stay have a ceiling ({notable})");

        // ================= The source =================

        string walk = Read("Gods/Presence/GodWalk.cs"), ask = Read("Gods/Presence/GodWalkAsk.cs"), avatar = Read("Gods/Presence/GodAvatar.cs"), book = Read("Gods/OnMap/GodsOnMapBook.cs");
        string patches = Read("Gods/Presence/GodWalkPatches.cs"), touch = Read("Gods/Touch/GodTouchMath.cs"), near = Read("UI/Faces/FaceEngineFxNear.cs"), now = Read("UI/Faces/FaceEngineFxNow.cs");
        C(book.Contains("GodWalk.Hourly(now)"), "the gods' hour runs each walking god's stay");
        C(Regex.IsMatch(avatar, @"IsHashIntervalTick\(500\)\) GodWalk\.Near\(this, p, now\)"), "near it, every few seconds, never every tick");
        C(Regex.IsMatch(avatar, @"GodWalk\.Unmade\(p, c\);\s*c\.Hide\(\);"), "when it is no longer a god, its stay is closed: the mark, the memories, the animal that stays");
        C(Regex.IsMatch(avatar, @"Scribe_Deep\.Look\(ref walk, ""walk""\)") && avatar.Contains("walk ??= new GodWalkState()"), "its stay is saved with it");
        C(touch.Contains("\"CC_GodW_Saw_\""), "the book's lines of a walking god bring their own effect, so the touch's random one doesn't come on top");
        C(walk.Contains("Harm.Roll(HarmKinds.Dangers, GodWalkMath.AngerChance)") && walk.Contains("HarmBook.Instance?.Came(HarmKinds.Dangers, now)") && walk.Contains("Harm.May(x, HurtClass.Mild)"),
            "an angry god's act at the harm budget's rate, never to someone harm may not touch");
        C(walk.Contains("GodIntentions.HeldBack(god, map)") && walk.Contains("GodIntentions.Happened(god, map, GodBeat.Act, GodIntentionsMath.WalkAngerFits)")
          && walk.Contains("Rand.Chance(GodWalkMath.WeatherHourChance)"),
            "its anger waits out another god's quiet stretch and starts its own, as the gods' other acts do; its weather by the hour's share of a day's chance");
        C(ask.Contains("Harm.On && Harm.May(p, HurtClass.Mild)"), "a fright only where harm may come");
        C(walk.Contains("GodAvatar.ShownName(") && Regex.Matches(walk + ask, @"Gods\.Name\(").Count == 1 && walk.Contains("Gods.Name(x) == n"),
            "the god named only as the colony knows it (its own name only to find which god a body is)");
        C(!Regex.IsMatch(walk + ask, @"CompTick|TickRare\(|\bTick\(\)"), "nothing of the walk runs every tick");
        C(!Regex.IsMatch(walk + ask, @"Tell\.Minor\(|MoteMaker\.ThrowText\("), "a god's doings told at once, never left to the evening's news; words over heads only through Speech");
        C(walk.Contains("if (!First(s, d.key)) return;"), "a work told and kept the first time of its kind in a stay, after that shown on the map only");
        C(Regex.IsMatch(patches, @"\[HarmonyPatch\(typeof\(QualityUtility\)") && patches.Contains("RimfolkPatches.On"), "the finer piece is a deep hook, off with them");
        C(near.Contains("GodWalkMath.PortraitLight(") && near.Contains("n.godName = GodAvatar.ShownName(gp)") && now.Contains("n.godName ?? n.lampDef?.label"),
            "a walking god near someone lights their large portrait, and the effects window names it");
        C(walk.Contains("QWGodFx.Domain(") && walk.Contains("GodTouchFx.Show(") && walk.Contains("FleckMaker.ThrowLightningGlow("), "its looks: its own, then Quiet Wonders' by its domain, then the game's");
        C(ask.Contains("Offerings.Pick(") && ask.Contains("GodLore.Gave("), "an offering from the stores by the god's liking (the full mod pool), and the book keeps what it took");

        // ================= The defs and the words =================

        var defs = XDocument.Load(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_GodWalk.xml")).Root!;
        XElement Def(string type, string name) => defs.Elements(type).FirstOrDefault(e => e.Element("defName")?.Value == name);
        foreach (var (job, driver) in new[]
                 {
                     ("Rimfolk_GodAtPlace", "JobDriver_GodAtPlace"), ("Rimfolk_GiftBeforeGod", "JobDriver_GiftBeforeGod"), ("Rimfolk_KneelBeforeGod", "JobDriver_GodAudience"),
                     ("Rimfolk_OfferToGod", "JobDriver_GodAudience"), ("Rimfolk_AskGodHeal", "JobDriver_GodAudience"), ("Rimfolk_AskGodQuestion", "JobDriver_GodAudience")
                 })
            C(Def("JobDef", job)?.Element("driverClass")?.Value == "ColonyCouncil." + driver && (walk + ask).Contains("class " + driver), $"{job}: its job and driver");
        int Stages(string name) => Def("ThoughtDef", name)?.Element("stages")?.Elements("li").Count() ?? 0;
        C(Stages("Rimfolk_Thought_NearGod") == 4, "near it: four feelings");
        C(Stages("Rimfolk_Thought_GodAnswered") == 5, "its answer: five moods");
        C(Stages("Rimfolk_Thought_GuestGodHere") == 1, "a guest of its people glad of it");
        C(Def("HediffDef", "Rimfolk_GodWalk_Steadied") != null && Def("HediffDef", "Rimfolk_GodCarried")?.ToString().Contains("HediffCompProperties_GodCarried") == true,
            "the war god's steadying, and the mark on one that walked with it, its god named");

        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(f).Root!.Elements())
                keyed[e.Name.LocalName] = e.Value;
        bool Has(string k) => keyed.ContainsKey(k);
        foreach (var p in Enum.GetValues(typeof(WalkPlace)).Cast<WalkPlace>())
        {
            C(Has("CC_GodW_Mark_" + p), p + ": the words of the place it stood longest");
            if (p == WalkPlace.Want) continue;
            C(Has("CC_GodW_Going_" + p) && Has("CC_GodW_At_" + p) && Has("CC_GodW_Thing_" + p), p + ": its Doing line going there and there");
        }
        foreach (var w in Enum.GetValues(typeof(WalkWant)).Cast<WalkWant>().Where(w => w != WalkWant.None))
            C(new[] { "At_Want_", "Thing_Want_", "Want_", "WantMet_", "WantIgnored_", "Saw_WantMet_", "Saw_WantIgnored_" }.All(k => Has("CC_GodW_" + k + w)), w + ": where it waits, said, met, left, and the book's");
        foreach (var k in GodWalkMath.WorkKeys)
            C(Has("CC_GodW_Work_" + k) && Has("CC_GodW_Saw_Work_" + k), k + ": its work's message and the book's line");
        foreach (var a in Enum.GetValues(typeof(WalkAnger)).Cast<WalkAnger>().Where(a => a != WalkAnger.None))
            C(Has("CC_GodW_Anger_" + a) && Has("CC_GodW_Saw_Anger_" + a), a + ": its anger told and kept");
        foreach (var a in Enum.GetValues(typeof(WalkAsk)).Cast<WalkAsk>())
            C(Has("CC_GodW_Asked_" + a) && Has("CC_GodW_Did_" + a) && Has("CC_GodW_Job_" + a), a + ": asked, kept, and its Doing line");
        foreach (var a in answers)
            C(Has("CC_GodW_Answer_" + a) && Has("CC_GodW_Saw_Answer_" + a), a + ": its answer told and kept");
        var mind = new Regex(@"\b(favou?r(ed|s)?|pleased with (the|us|you)|displeased|wants? (the colony|us|you) to|is angry with)\b", RegexOptions.IgnoreCase);
        foreach (var kv in keyed.Where(kv => kv.Key.StartsWith("CC_GodW_")))
        {
            C(!mind.IsMatch(kv.Value), kv.Key + ": no god's mind told (the gods are unseen)");
            C(!kv.Value.Contains('—') && !kv.Value.Contains('!'), kv.Key + ": plain, no dashes or exclamations");
        }
        var keysUsed = Regex.Matches(walk + ask, @"""(CC_GodW_[A-Za-z]+(_[A-Za-z]+)*)""").Cast<Match>().Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        foreach (var k in keysUsed) C(Has(k), k + ": written");

        // The lines said aloud: tags known, the god's own words in the old voice.
        var tags = new HashSet<string>(domains.Select(d => d.ToLowerInvariant())) { "honour", "hearth", "dead", "sick", "broken", "harvest", "wall", "kneel", "offer", "heal", "question" };
        foreach (var pool in new[] { "Rimfolk_Pool_GodWalk_Work", "Rimfolk_Pool_GodWalk_Want", "Rimfolk_Pool_GodWalk_Ask", "Rimfolk_Pool_GodWalk_Answer" })
        {
            var lines = defs.Elements("ColonyCouncil.FlavorPoolDef").FirstOrDefault(e => e.Element("defName")?.Value == pool)?.Descendants("li").Select(l => l.Value).ToList() ?? new List<string>();
            C(lines.Count >= 10 && lines.Count(l => !l.StartsWith("[")) >= 3, pool + ": its lines, some for every case");
            foreach (var line in lines)
            {
                var m = Regex.Match(line, @"^\[([^\]]+)\]\s*(.*)$");
                C(!m.Success || m.Groups[1].Value.Split(',').All(t => tags.Contains(t.Trim())), $"{pool}: '{line}' has only known tags");
                C(!line.Contains("{NAME}"), $"{pool}: '{line}' says it, not a name");
            }
        }
        var godWords = defs.Elements("ColonyCouncil.FlavorPoolDef").First(e => e.Element("defName")?.Value == "Rimfolk_Pool_GodWalk_Answer").Descendants("li").Select(l => l.Value).ToList();
        C(godWords.Count(l => Regex.IsMatch(l, @"\b(thou|thee|thy|thine|shalt|hast|\w+eth)\b", RegexOptions.IgnoreCase)) >= godWords.Count * 0.8, "the god's own words keep the old voice");
        var heard = defs.Elements("ColonyCouncil.FlavorPoolDef").Where(e => e.Element("defName")?.Value != "Rimfolk_Pool_GodWalk_Answer").SelectMany(e => e.Descendants("li")).Select(l => l.Value).ToList();
        C(heard.All(l => !Regex.IsMatch(l, @"\b(thou|thee|thy|shalt)\b", RegexOptions.IgnoreCase)), "the colonists talk as people talk");
        return n;
    }
}
