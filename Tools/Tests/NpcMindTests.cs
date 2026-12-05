using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The people staying on the map as persons, NPC mind 2 (Source/ColonyCouncil/Camps/NpcMindMath.cs, NpcMind.cs): who they
/// are and how they feel in every choice (traits, skills, passions, mood; the visitors' idle hours and the camps' own
/// day), one or two wants a stay from who they are and what the colony has, met or not and remembered, the mood that shows
/// (the low work less, quarrel and leave sooner; the content keep company, give and stay longer), friends and grudges, the
/// quiet things tried before a wander, and the code's seams: the hour's pass, the saved book, the words, the jobs.
/// </summary>
public static class NpcMindTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "NPC mind 2: " + what);
        }

        IdleFacts F(Action<IdleFacts> set = null)
        {
            var f = new IdleFacts { group = IdleGroup.GameVisit, role = IdleRole.Plain, age = 2, hour = 14, temperature = 20f };
            set?.Invoke(f);
            return f;
        }
        float I(IdleDoing d, IdleFacts f) => NpcMindMath.IdleFactor(d, f);

        // ---------------- Mood ----------------
        C(NpcMindMath.MoodOf(-1f) == NpcMood.Fine, "an unknown mood counts as fine");
        C(NpcMindMath.MoodOf(0.1f) == NpcMood.Low && NpcMindMath.MoodOf(0.4f) == NpcMood.Uneasy && NpcMindMath.MoodOf(0.5f) == NpcMood.Fine
          && NpcMindMath.MoodOf(0.8f) == NpcMood.Content, "the four bands of a stay's mood");
        C(Math.Abs(NpcMindMath.StayMood(0.5f, 0, 0, 0, false) - 0.5f) < 1e-4f, "a stay's mood starts from the game's own");
        C(Math.Abs(NpcMindMath.StayMood(-1f, 0, 0, 0, false) - NpcMindMath.UnknownMood) < 1e-4f, "no game mood: a middling one");
        C(NpcMindMath.StayMood(0.5f, 2, 0, 0, false) > NpcMindMath.StayMood(0.5f, 0, 0, 0, false), "wants met lift a stay");
        C(NpcMindMath.StayMood(0.5f, 0, 2, 0, false) < NpcMindMath.StayMood(0.5f, 0, 0, 0, false), "wants still open late lower it");
        C(NpcMindMath.StayMood(0.5f, 0, 0, -1, false) < NpcMindMath.StayMood(0.5f, 0, 0, 1, false), "a poor last stay weighs, a good one lifts");
        C(NpcMindMath.StayMood(0.5f, 0, 0, 0, true) < NpcMindMath.StayMood(0.5f, 0, 0, 0, false), "a quarrel lately lowers it");
        C(NpcMindMath.StayMood(0.98f, 5, 0, 1, false) <= 1f && NpcMindMath.StayMood(0.02f, 0, 5, -1, true) >= 0f, "kept from 0 to 1");

        // ---------------- Who they are, in their idle hours (point 5) ----------------
        C(Enumerable.Range(0, Enum.GetValues(typeof(IdleDoing)).Length).All(i => Math.Abs(I((IdleDoing)i, F()) - 1f) < 1e-4f), "nothing known of them: the plain rules unchanged");
        C(I(IdleDoing.Mend, F(f => f.industry = 2)) > 1f && I(IdleDoing.Seat, F(f => f.industry = 2)) < 1f, "the industrious busy, not sitting about");
        C(I(IdleDoing.Seat, F(f => f.industry = -2)) > 1f && I(IdleDoing.Carve, F(f => f.industry = -2)) < 1f, "the lazy sit about");
        C(I(IdleDoing.Company, F(f => f.kind = true)) > 1.4f && I(IdleDoing.Pet, F(f => f.kind = true)) > 1f, "the kind keep company and see to the animals");
        C(I(IdleDoing.Company, F(f => f.abrasive = true)) < 0.5f && I(IdleDoing.Walk, F(f => f.abrasive = true)) > 1f, "the abrasive keep to themselves");
        C(I(IdleDoing.Company, F(f => f.social = -1)) < 1f, "a loner too");
        C(I(IdleDoing.Cards, F(f => f.greedy = true)) > 1.4f && I(IdleDoing.Game, F(f => f.greedy = true)) > 1f, "the greedy to games of chance");
        C(I(IdleDoing.Train, F(f => f.aptFight = 1.8f)) > I(IdleDoing.Train, F(f => f.aptFight = 0.7f)), "the shooter practises");
        C(I(IdleDoing.Music, F(f => f.aptArt = 0f)) < 0.5f, "no art in them at all: rarely at the instrument");
        C(I(IdleDoing.Read, F(f => f.aptMind = 1.6f)) > 1f && I(IdleDoing.Pet, F(f => f.aptAnimals = 1.6f)) > 1f && I(IdleDoing.Mend, F(f => f.aptCraft = 1.6f)) > 1f,
          "the thoughtful read, the handler sees the animals, the crafter mends");
        C(NpcMindMath.SkillFactor(-1f) == 1f && NpcMindMath.SkillFactor(0f) < 0.5f && NpcMindMath.SkillFactor(5f) <= 1.8f && NpcMindMath.SkillFactor(0.1f) >= 0.7f, "skill as a draw, bounded");
        C(I(IdleDoing.Seat, F(f => f.mood = 0.1f)) > 1f && I(IdleDoing.Company, F(f => f.mood = 0.1f)) < 1f && I(IdleDoing.Mend, F(f => f.mood = 0.1f)) < 1f,
          "the unhappy sit about, keep to themselves and work less");
        C(I(IdleDoing.Company, F(f => f.mood = 0.9f)) > 1f && I(IdleDoing.Sing, F(f => f.mood = 0.9f)) > 1f, "the content keep company and sing");
        C(Math.Abs(I(IdleDoing.Pray, F(f => f.want = IdleDoing.Pray)) - NpcMindMath.WantBoost) < 1e-4f && Math.Abs(I(IdleDoing.Seat, F(f => f.want = IdleDoing.Pray)) - 1f) < 1e-4f,
          "the thing they came for weighs most, nothing else");
        C(I(IdleDoing.Sharpen, F(f => f.group = IdleGroup.WarBand)) > 1.5f, "a war band keeps its weapons ready");

        // Their coin: the greedy count it over, only with silver of their own, not as children nor at night.
        float Count(IdleFacts f) => IdleHoursMath.Weights(f)[(int)IdleDoing.Count];
        C(Count(F(f => { f.greedy = true; f.silver = true; })) > 0f, "the greedy count their silver");
        C(Count(F(f => f.silver = true)) == 0f && Count(F(f => f.greedy = true)) == 0f, "not without both");
        C(Count(F(f => { f.greedy = true; f.silver = true; f.hour = 2; })) == 0f, "not at night");
        C(Count(F(f => { f.greedy = true; f.silver = true; f.child = true; })) == 0f, "not a child");
        C(IdleHoursMath.Weights(F(f => { f.industry = 2; f.worn = true; }))[(int)IdleDoing.Mend] > IdleHoursMath.Weights(F(f => f.worn = true))[(int)IdleDoing.Mend],
          "who they are reaches the visitors' weights");
        C(IdleHoursMath.Stint(IdleDoing.Count).min > 0 && IdleHoursMath.Moment(IdleDoing.Count, false) == "count", "counting has a stint and a moment");

        // The new groups: Rimfolk's guests indoors at night, hired hands off duty, war bands standing by.
        C(IdleHoursMath.ForIndoors(IdleDoing.Seat) && IdleHoursMath.ForIndoors(IdleDoing.Read) && !IdleHoursMath.ForIndoors(IdleDoing.Walk)
          && !IdleHoursMath.ForIndoors(IdleDoing.Fish), "indoors: the quiet things in the room");
        C(IdleHoursMath.ForWarBand(IdleDoing.Sharpen) && IdleHoursMath.ForWarBand(IdleDoing.Fire) && !IdleHoursMath.ForWarBand(IdleDoing.Pet)
          && !IdleHoursMath.ForWarBand(IdleDoing.Read), "a war band: its weapons, its fire, its own; not the colony's pets and books");
        float Reach(IdleGroup g) => IdleHoursMath.Reach(g, IdleRole.Plain);
        C(Reach(IdleGroup.Indoors) < Reach(IdleGroup.Hired) && Reach(IdleGroup.Hired) <= Reach(IdleGroup.GameVisit) && Reach(IdleGroup.WarBand) > 0f,
          "indoors near, the hired near their post");

        // ---------------- At their camp ----------------
        CamperFacts K(Action<CamperFacts> set = null)
        {
            var f = new CamperFacts { living = true, food = 0.8f, rest = 0.8f, others = new int[NpcRhythmMath.Count] };
            set?.Invoke(f);
            return f;
        }
        float CF(CampDoing d, CamperFacts f) => NpcMindMath.CampFactor(d, f);
        C(Enum.GetValues(typeof(CampDoing)).Cast<CampDoing>().All(d => Math.Abs(CF(d, K()) - 1f) < 1e-4f), "a camper of whom nothing more is known: the rhythm's own rules");
        C(CF(CampDoing.Talk, K(f => f.kind = true)) > 1f && CF(CampDoing.Talk, K(f => f.abrasive = true)) < 1f, "the kind talk more, the abrasive less");
        C(CF(CampDoing.Market, K(f => f.greedy = true)) > 1.5f, "the greedy to the market");
        C(CF(CampDoing.Labour, K(f => f.mood = 0.1f)) < 1f && CF(CampDoing.Rest, K(f => f.mood = 0.1f)) > 1f && CF(CampDoing.Fire, K(f => f.mood = 0.1f)) > 1f,
          "the unhappy work less and sit by the fire");
        C(CF(CampDoing.Stories, K(f => f.mood = 0.9f)) > 1f, "the content tell stories");
        C(Math.Abs(CF(CampDoing.Market, K(f => f.want = CampDoing.Market)) - NpcMindMath.CampWantBoost) < 1e-4f, "the market they came for");
        C(NpcRhythmMath.Weight(CampDoing.Talk, K(f => { f.kind = true; f.part = CampHour.Evening; f.companions = true; }))
          >= NpcRhythmMath.Weight(CampDoing.Talk, K(f => { f.part = CampHour.Evening; f.companions = true; })), "it reaches the camp's own weights");

        // ---------------- Pace ----------------
        C(NpcMindMath.StintScale(IdleDoing.Mend, 2, NpcMood.Fine, false) > 1f && NpcMindMath.StintScale(IdleDoing.Seat, -2, NpcMood.Fine, false) > 1f,
          "the industrious longer at their work, the lazy longer sitting");
        C(NpcMindMath.StintScale(IdleDoing.Seat, 0, NpcMood.Low, false) > 1f && NpcMindMath.StintScale(IdleDoing.Read, 0, NpcMood.Low, false) < 1f, "the unhappy longer sitting, shorter at the rest");
        C(NpcMindMath.StintScale(IdleDoing.Seat, 0, NpcMood.Fine, true) <= 0.5f + 1e-4f, "hired hands off duty briefly");
        C(new[] { -2, 0, 2 }.All(i => new[] { NpcMood.Low, NpcMood.Content }.All(m => NpcMindMath.StintScale(IdleDoing.Mend, i, m, true) >= 0.4f && NpcMindMath.StintScale(IdleDoing.Seat, i, m, false) <= 1.5f)),
          "a stint stays in bounds");
        C(NpcMindMath.WorkPace(2, NpcMood.Fine) > 1f && NpcMindMath.WorkPace(-2, NpcMood.Fine) < 1f && NpcMindMath.WorkPace(0, NpcMood.Low) < 1f, "the work they came for: longer for the industrious");
        C(NpcMindMath.WorkMood(NpcMood.Low) < NpcMindMath.WorkMood(NpcMood.Uneasy) && NpcMindMath.WorkMood(NpcMood.Uneasy) < NpcMindMath.WorkMood(NpcMood.Fine)
          && NpcMindMath.WorkMood(NpcMood.Content) >= 1f, "the unhappy take up their work less often");

        // ---------------- Wants (point 6) ----------------
        WantFacts WF(Action<WantFacts> set = null)
        {
            var f = new WantFacts();
            set?.Invoke(f);
            return f;
        }
        C(NpcMindMath.Wants.All(w => NpcMindMath.WantWeight(w, WF()) == 0f), "nothing at the colony: no wants");
        C(NpcMindMath.PickWants(WF(), 0.5, 0.5, 0.1) == (NpcWant.None, NpcWant.None), "none drawn then");
        C(NpcMindMath.WantWeight(NpcWant.Temple, WF(f => { f.temple = true; f.devout = true; })) > 5f * NpcMindMath.WantWeight(NpcWant.Temple, WF(f => f.temple = true)), "the devout come to pray");
        C(NpcMindMath.WantWeight(NpcWant.Temple, WF(f => f.devout = true)) == 0f, "but not where there is no shrine");
        C(NpcMindMath.WantWeight(NpcWant.Children, WF(f => { f.children = true; f.child = true; })) > 0f && NpcMindMath.WantWeight(NpcWant.Children, WF(f => f.children = true)) == 0f,
          "a child wants the colony's children to play with");
        C(NpcMindMath.WantWeight(NpcWant.Crafter, WF(f => { f.crafter = true; f.craft = 2; })) > NpcMindMath.WantWeight(NpcWant.Crafter, WF(f => f.crafter = true)), "the crafty want its crafter");
        C(NpcMindMath.WantWeight(NpcWant.OldFriend, WF(f => f.oldFriend = true)) > 2f, "a friend from before, most of all");
        C(NpcMindMath.WantWeight(NpcWant.Books, WF(f => { f.books = true; f.lettered = false; })) == 0f, "books not for those who don't read");
        C(NpcMindMath.WantWeight(NpcWant.Market, WF(f => { f.market = true; f.greedy = true; })) > NpcMindMath.WantWeight(NpcWant.Market, WF(f => f.market = true)), "the greedy want the market");
        C(NpcMindMath.WantWeight(NpcWant.Art, WF(f => { f.artThere = true; f.again = NpcWant.Art; })) > 2.9f * NpcMindMath.WantWeight(NpcWant.Art, WF(f => f.artThere = true)),
          "what they missed last time, wanted again");
        var rich = WF(f => { f.temple = f.devout = f.artThere = f.games = f.music = f.books = f.stars = f.pets = f.market = true; f.art = 2; });
        bool distinct = true, oneOrTwo = true;
        for (int i = 0; i < 200; i++)
        {
            var (a, b) = NpcMindMath.PickWants(rich, (i * 0.37) % 1, (i * 0.61) % 1, (i * 0.13) % 1);
            if (a == NpcWant.None) oneOrTwo = false;
            if (b != NpcWant.None && b == a) distinct = false;
        }
        C(oneOrTwo && distinct, "one or two wants, never the same twice");
        C(NpcMindMath.PickWants(rich, 0.5, 0.5, 0.9).second == NpcWant.None && NpcMindMath.PickWants(rich, 0.5, 0.5, 0.1).second != NpcWant.None, "a second one only now and then");
        C(NpcMindMath.Wants.Where(w => w != NpcWant.Market).All(w => NpcMindMath.WantDoing(w) != IdleDoing.None) && NpcMindMath.WantCampDoing(NpcWant.Market) == CampDoing.Market,
          "every want has its doing on the map");
        C(NpcMindMath.Wants.All(w => NpcMindMath.WithSomeone(w) == (NpcMindMath.WantDoing(w) == IdleDoing.Company)), "those with someone are company");
        C(NpcMindMath.Parting(0.8f, 2, 2) == 1 && NpcMindMath.Parting(0.8f, 0, 2) == 0 && NpcMindMath.Parting(0.5f, 0, 2) == -1 && NpcMindMath.Parting(0.2f, 2, 2) == -1,
          "they leave content, let down or neither");
        C(NpcMindMath.RegardShift(1) > 0 && NpcMindMath.RegardShift(-1) < 0 && NpcMindMath.RegardShift(0) == 0, "and their notable's regard moves a little");

        // ---------------- Friends and grudges (point 8) ----------------
        C(NpcMindMath.Fondness(0f, 0f, 0, true) >= NpcMindMath.LikesFrom, "their camp's friend is liked");
        C(NpcMindMath.Fondness(0f, 40f, 0, false) >= NpcMindMath.LikesFrom && NpcMindMath.Fondness(-30f, 0f, 0, false) <= NpcMindMath.KeepsAwayBelow, "the outsiders' book and the game's opinion");
        C(NpcMindMath.Fondness(100f, 100f, 9, true) <= 100f && NpcMindMath.Fondness(-100f, -100f, 0, false) >= -100f, "kept from -100 to 100");
        C(NpcMindMath.CompanionScore(100f, 30f) < NpcMindMath.CompanionScore(25f, 0f), "one they like farther off before a stranger near");
        C(NpcMindMath.CompanionScore(1f, -40f) == float.MaxValue, "never one they keep away from");
        C(NpcMindMath.Knows(false, 25f, 0, false, false) && NpcMindMath.Knows(false, 0f, 2, false, false) && !NpcMindMath.Knows(false, 5f, 1, false, false), "an old face: familiar, or seen twice");

        // ---------------- Mood that shows (point 7) ----------------
        C(NpcMindMath.QuarrelChance(NpcMood.Fine, true, false) == 0f && NpcMindMath.QuarrelChance(NpcMood.Content, true, false) == 0f, "the content never quarrel");
        C(NpcMindMath.QuarrelChance(NpcMood.Low, false, false) > NpcMindMath.QuarrelChance(NpcMood.Uneasy, false, false), "the low more than the uneasy");
        C(NpcMindMath.QuarrelChance(NpcMood.Low, true, false) > NpcMindMath.QuarrelChance(NpcMood.Low, false, false)
          && NpcMindMath.QuarrelChance(NpcMood.Low, false, true) < NpcMindMath.QuarrelChance(NpcMood.Low, false, false), "the abrasive more, the kind less");
        C(NpcMindMath.QuarrelChance(NpcMood.Low, true, false) <= 0.1f, "a quarrel now and then, not every hour");
        int day = 60000, hour = 2500;
        C(NpcMindMath.Shift(0.2f, 0f, 2 * day, day, day, 6 * hour) < 0, "an unhappy camp leaves sooner");
        C(2 * day + NpcMindMath.Shift(0.2f, 0f, 2 * day, day, day, 6 * hour) >= 6 * hour && NpcMindMath.Shift(0.2f, 0f, 5 * hour, day, day, 6 * hour) == 0, "never sooner than the floor");
        C(NpcMindMath.Shift(0.8f, 0.5f, 2 * day, day, day, 6 * hour) > 0 && NpcMindMath.Shift(0.8f, 0.5f, 20 * day, 20 * day, day, 6 * hour) <= day, "a content one stays longer, at most so much");
        C(NpcMindMath.Shift(0.8f, 0.2f, 2 * day, day, day, 6 * hour) == 0 && NpcMindMath.Shift(0.5f, 1f, 2 * day, day, day, 6 * hour) == 0, "not without its wants met, nor when middling");
        C(NpcMindMath.Shift(0.2f, 0f, 0, day, day, 6 * hour) == 0, "nothing left: nothing to shift");

        // ---------------- Never nothing (A, point 3) ----------------
        C(NpcMindMath.Fallbacks.Length >= 6 && NpcMindMath.Fallbacks.Distinct().Count() == NpcMindMath.Fallbacks.Length, "the quiet things tried before a wander");
        C(NpcMindMath.FallbackFits(IdleDoing.Seat, F(f => f.seat = true)) && !NpcMindMath.FallbackFits(IdleDoing.Seat, F()), "a seat where there is one");
        C(!NpcMindMath.FallbackFits(IdleDoing.Pipe, F(f => f.child = true)), "no pipe for a child");
        C(!NpcMindMath.FallbackFits(IdleDoing.Sing, F(f => f.hour = 2)) && NpcMindMath.FallbackFits(IdleDoing.Sing, F()), "no song at night");
        C(NpcMindMath.FallbackFits(IdleDoing.Pipe, F()), "a pipe of their own always to hand");

        // ---------------- The words ----------------
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_NpcMind.xml")).Root.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        C(NpcMindMath.Wants.Where(w => NpcMindMath.WantDoing(w) != IdleDoing.None).All(w => keyed.ContainsKey(NpcMindMath.WhyKey(w))), "a why for every want");
        C(new[] { "Greet", "Low", "Comfort", "Likes" }.All(k => keyed.ContainsKey("CC_NpcMind_Why_" + k)), "a why for an old face, a low mood, the kind, a friend");
        C(new[] { "Crafter", "OldFriend", "Greet", "Comfort", "Likes" }.All(k => keyed["CC_NpcMind_Why_" + k].Contains("{COLONIST}")), "the colonist named in the why");
        C(keyed.TryGetValue("CC_NpcMind_Gift", out var gift) && new[] { "{PAWN", "{OTHER", "{THING}" }.All(gift.Contains), "the gift names giver, colonist and gift");
        C(keyed.TryGetValue("CC_NpcMind_Fight", out var fight) && fight.Contains("{A_") && fight.Contains("{B_"), "the fight names both");
        C(new[] { "Sooner", "Longer", "CampSooner", "CampLonger", "LeftContent", "LeftLetDown" }.All(k => keyed.ContainsKey("CC_NpcMind_" + k)), "the stay's change and the parting told");
        C(keyed.Values.All(v => !v.Contains("—") && !v.Contains("!")), "plain words, no dashes or exclamations");
        string clock = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Clock.xml"));
        C(clock.Contains("<CC_Clock_Pass_NpcMind>"), "the clock names the pass");

        var lines = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Pool_NpcMind.xml")).Descendants("li").Select(e => e.Value).ToList();
        List<string> Tagged(params string[] tags) => lines.Where(l => l.StartsWith("[") && tags.All(t => l.Substring(1, l.IndexOf(']') - 1).Split(',').Contains(t))).ToList();
        C(new[] { "greet", "met", "grumble", "comfort", "give", "quarrel", "haggle" }.All(m => Tagged(m).Count >= 2), "two lines at least for each moment");
        C(Tagged("greet", "glad").Count >= 1 && Tagged("greet", "wary").Count >= 1, "an old face greeted gladly or warily");
        C(NpcMindMath.Wants.Where(w => NpcMindMath.WantDoing(w) != IdleDoing.None).All(w => Tagged("want", "want:" + w).Count >= 1 && Tagged("met", "want:" + w).Count >= 1),
          "a word for each want, going after it and having had it");
        C(Tagged("greet").All(l => l.Contains("{OTHER_")), "a greeting by name");
        C(Tagged("met").Concat(Tagged("haggle")).All(l => !l.Contains("{OTHER")), "words said to no one name no one");
        C(NpcMindMath.Wants.Where(w => !NpcMindMath.WithSomeone(w)).All(w => Tagged("want", "want:" + w).All(l => !l.Contains("{OTHER"))), "a want alone names no one");
        var idlePool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Pool_VisitorIdle.xml")).Descendants("li").Select(e => e.Value).ToList();
        C(idlePool.Count(l => l.StartsWith("[count")) >= 2, "words for counting their coin");

        // ---------------- The code's seams ----------------
        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        string mind = Src("Camps/NpcMind.cs");
        var jobs = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_VisitorIdle.xml")).Descendants("JobDef").Select(e => (string)e.Element("defName")).ToList();
        C(jobs.Contains("Rimfolk_IdleCount"), "the job for counting their coin");
        C(File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_VisitorIdle.xml")).Contains("<CC_Idle_Report_PlayWith>")
          && Src("Visitors/IdleHoursJobs.cs").Contains("\"CC_Idle_Report_PlayWith\""), "two children keeping company are playing");
        C(mind.Contains("Sched.Every(now, Sched.HourTicks, Sched.RareOutsiderTalk)") && mind.Contains("PassClock.Time(Pass.NpcMind)"), "once an hour on the outsiders' talk tick, timed");
        C(PassTable.All.Count(p => p.pass == Pass.NpcMind) == 1, "in the clock's table");
        C(mind.Contains("TryInteractWith(o, InteractionDefOf.Insult)") && !Regex.IsMatch(mind, @"TryStartMentalState|SocialFighting\)\s*;") && mind.Contains("CC_NpcMind_Fight"),
          "a fight only by the game's own insult, and told");
        C(mind.Contains("Together.Can(p, x)") && mind.Contains("Together.Can(p, other)"), "words and quarrels only side by side");
        C(new[] { "\"stays\"", "\"known\"", "\"shifted\"", "\"told\"" }.All(mind.Contains) && mind.Contains("NpcMindMath.MaxStays") && mind.Contains("NpcMindMath.MaxKnown"), "the book saved and capped");
        C(mind.Contains("c.termLimit") && mind.Contains("HeldByStory"), "a stay never longer than the colony's limit, never sooner in a story");
        C(Src("Visitors/IdleHoursJobs.cs").Contains("NpcMind.StintScale(pawn, d)") && Src("Visitors/IdleHoursJobs.cs").Contains("NpcMind.Begun("), "the stint by who they are, their word as it begins");
        C(Src("Visitors/IdleHours.cs").Contains("NpcMindMath.Fallbacks") && Src("Visitors/IdleHours.cs").Contains("NpcMind.Fill(f, p)"), "the idle hours know them and try the quiet things");
        string rhythm = Src("Camps/CampRhythm.cs");
        C(rhythm.Contains("NpcMind.CampWantJob(this, p, part)") && rhythm.Contains("NpcMind.Fill(f, p)") && rhythm.Contains("NpcMind.CompanyScore(p, o, false)"), "a camp's people too");
        C(!Regex.IsMatch(rhythm, @"if \(part != CampHour\.Night\)\s*\{\s*var sit = CampWork\.FireJob"), "a camp's night: by the fire, not wandering about");
        C(Src("Visitors/VisitorWork.cs").Contains("NpcMind.WorkMood(p)") && Src("Visitors/VisitorWork.cs").Contains("NpcMind.WorkPace(pawn)"), "Rimfolk's visitors' work by their mood and pace");
        C(Src("UI/NpcDoing.cs").Contains("NpcMind.WhyFor(p)"), "why, in the Doing line");
        return n;
    }
}
