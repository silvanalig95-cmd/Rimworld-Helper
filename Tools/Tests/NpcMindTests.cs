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

        // ---------------- Every visit's stay (the player, 5 December 2026: "on all the visitors") ----------------
        C(NpcMindMath.MostHours(NpcStayKind.Camp) == 24 && NpcMindMath.FloorHours(NpcStayKind.Camp) == 6 && NpcMindMath.MostHours(NpcStayKind.GameVisit) == 6
          && NpcMindMath.FloorHours(NpcStayKind.GameVisit) == 2, "camps and the game's visitors as before");
        var kinds = new[] { NpcStayKind.Visit, NpcStayKind.Guests, NpcStayKind.Envoy, NpcStayKind.Feast, NpcStayKind.Hospitality, NpcStayKind.Waiting, NpcStayKind.Camp, NpcStayKind.GameVisit };
        foreach (var k in kinds)
        {
            int most = NpcMindMath.MostHours(k) * hour, floor = NpcMindMath.FloorHours(k) * hour, left = 8 * most, stayed = 8 * most;
            int SF(float mood, float share, int l, int room = int.MaxValue, int word = 0, bool beat = false) => NpcMindMath.ShiftFor(k, mood, share, l, stayed, room, word, beat);
            C(most > 0 && NpcMindMath.Moves(k), k + ": its stay follows its mood");
            C(SF(0.2f, 0f, left) == -most, k + ": the unhappy leave sooner, at most so much");
            C(SF(0.8f, 1f, left) == most, k + ": the content stay longer, at most so much");
            C(SF(0.8f, 1f, left, hour) == hour && SF(0.8f, 1f, left, 0) == 0, k + ": never past the colony's limit");
            C(floor + hour + SF(0.2f, 0f, floor + hour) >= floor && SF(0.2f, 0f, floor) == 0, k + ": never sooner than its floor");
            C(SF(0.2f, 0f, left, beat: true) == 0 && SF(0.8f, 1f, left, beat: true) == most, k + ": never sooner while a beat of its story is under way");
            C(SF(0.5f, 1f, left) == 0 && SF(0.8f, 0.2f, left) == 0, k + ": the middling and the content without their wants met stay as planned");
        }
        C(NpcMindMath.MostHours(NpcStayKind.Envoy) <= 24 && NpcMindMath.MostHours(NpcStayKind.Visit) <= 3 && NpcMindMath.MostHours(NpcStayKind.Feast) <= 3
          && NpcMindMath.MostHours(NpcStayKind.Waiting) <= 3, "an envoy's season a day either way, a visit's, a feast's night and a party's patience a few hours");
        C(!NpcMindMath.Moves(NpcStayKind.Contract) && !NpcMindMath.Moves(NpcStayKind.Story) && !NpcMindMath.Moves(NpcStayKind.None)
          && NpcMindMath.ShiftFor(NpcStayKind.Contract, 0.1f, 0f, 2 * day, day, int.MaxValue, 0, false) == 0
          && NpcMindMath.ShiftFor(NpcStayKind.Story, 0.9f, 1f, 2 * day, day, int.MaxValue, 0, false) == 0, "hired hands, war bands and a story's own clock: never moved");
        C(NpcMindMath.ShiftFor(NpcStayKind.Envoy, 0.2f, 0f, 10 * day, 4 * day, int.MaxValue, 1, false) == 0
          && NpcMindMath.ShiftFor(NpcStayKind.Envoy, 0.8f, 1f, 10 * day, 4 * day, int.MaxValue, -1, false) == 0
          && NpcMindMath.ShiftFor(NpcStayKind.Envoy, 0.2f, 0f, 10 * day, 4 * day, int.MaxValue, -1, false) < 0, "an envoy: never against the colony's own word for the stay");
        C(EnvoyMath.LongestTicks == 16 * day && NpcMindMath.ShiftFor(NpcStayKind.Envoy, 0.8f, 1f, 10 * day, 5 * day, EnvoyMath.LongestTicks - 15 * day, 0, false) <= day,
          "an envoy never past a season and a day");

        // Rimfolk's own visits: a visit waiting on the colony's letter keeps to it (its beat); guests for the night a few hours either way.
        C(NpcMindMath.VisitKindOf(VisitKind.Stay, true) == NpcStayKind.Guests && NpcMindMath.VisitKindOf(VisitKind.Pass, true) == NpcStayKind.Visit
          && NpcMindMath.VisitKindOf(VisitKind.Wait, false) == NpcStayKind.Visit, "guests for the night, a stop on the way, hours at the gate with nothing asked");
        C(NpcMindMath.VisitKindOf(VisitKind.Wait, true) == NpcStayKind.Story && !NpcMindMath.Moves(NpcMindMath.VisitKindOf(VisitKind.Wait, true)), "a visit waiting on the colony's letter: the beat kept");
        C(VisitorMath.DawnTo + NpcMindMath.MostHours(NpcStayKind.Guests) <= 13, "guests for the night stay into the morning at most, never another night");

        // A party's patience at the gate: never run out while the colony's own is on the way out to them.
        C(NpcMindMath.PatienceOver(10 * hour + 1, 10 * hour, 0, false) && !NpcMindMath.PatienceOver(10 * hour, 10 * hour, 0, false), "their wait as before when their mood moves nothing");
        C(NpcMindMath.PatienceOver(9 * hour, 10 * hour, -2 * hour, false) && !NpcMindMath.PatienceOver(11 * hour, 10 * hour, 2 * hour, false), "the unhappy wait less, the content more");
        C(!NpcMindMath.PatienceOver(9 * hour, 10 * hour, -2 * hour, true) && NpcMindMath.PatienceOver(10 * hour + 1, 10 * hour, -2 * hour, true),
          "a wait made shorter never cuts the colony's own coming out; the story's own wait still holds");

        // A feast's night after the meal: from first light, never past the night's hours or the feast's days.
        int nightAt = 1000000;
        C(FeastMath.LeaveTick(nightAt, 21 * hour, nightAt) == nightAt + 9 * hour, "a feast's night from nine in the evening: they leave at first light");
        C(FeastMath.LeaveTick(nightAt, 2 * hour, nightAt) == nightAt + 6 * hour, "a night begun late: six hours of it first");
        bool same = true;
        foreach (int start in new[] { 18, 20, 21, 22, 23, 0, 1, 2, 3, 5 })
            foreach (int after in new[] { 0, 1, 3, 5 })
            {
                int now = nightAt + after * hour, dayTick = ((start + after) % 24) * hour, leave = FeastMath.LeaveTick(now, dayTick, nightAt);
                int HourAt(int t) => (dayTick + (t - now)) / hour % 24;
                if (!FeastMath.Leave(HourAt(leave), leave - nightAt) || leave - hour >= now && FeastMath.Leave(HourAt(leave - hour), leave - hour - nightAt)) same = false;
            }
        C(same, "the night's leaving tick is the feast's own first-light rule");
        int fl = FeastMath.LeaveTick(nightAt, 21 * hour, nightAt);
        C(FeastMath.Room(fl, nightAt, nightAt - 10 * hour) == Math.Min(FeastMath.NightMostHours * hour, 2 * day - 10 * hour) - 9 * hour
          && FeastMath.Room(fl, nightAt, nightAt - 40 * hour) == 2 * day - 40 * hour - 9 * hour, "a feast's room: the night's hours and its days");
        C(NpcMindMath.ShiftFor(NpcStayKind.Feast, 0.8f, 1f, 9 * hour, 38 * hour, FeastMath.Room(fl, nightAt, nightAt - 38 * hour), 0, false) == hour
          && NpcMindMath.ShiftFor(NpcStayKind.Feast, 0.8f, 1f, 9 * hour, 40 * hour, FeastMath.Room(fl, nightAt, nightAt - 40 * hour), 0, false) == 0,
          "a content feast never stays past its second day");

        // An envoy's season: a meeting they sit in at or a letter they hand over is seen through.
        C(EnvoyMath.Over(day, day, false) && !EnvoyMath.Over(day - 1, day, false), "the season over at its end");
        C(!EnvoyMath.Over(day, day, true) && EnvoyMath.Over(day + EnvoyMath.BeatGraceTicks, day, true), "not while sitting in or handing over a letter, a few hours at most");

        // ---------------- Their wants in the game's own mood ----------------
        C(Enumerable.Range(0, NpcMindMath.Wants.Length).All(i => NpcMindMath.ThoughtStage(NpcMindMath.Wants[i]) == i) && NpcMindMath.ThoughtStage(NpcWant.None) == -1, "a stage for each want, in order");
        var thoughts = XDocument.Load(Path.Combine(root, "Defs", "ThoughtDefs", "Rimfolk_NpcMind_Thoughts.xml")).Root.Elements("ThoughtDef").ToDictionary(e => (string)e.Element("defName"));
        C(thoughts.ContainsKey("Rimfolk_GuestWantMet") && thoughts.ContainsKey("Rimfolk_GuestWantMissed"), "a memory for a want met and one missed");
        List<(string label, string desc, float mood)> Stages(string def) => thoughts[def].Element("stages").Elements("li")
            .Select(e => ((string)e.Element("label"), (string)e.Element("description"), (float)e.Element("baseMoodEffect"))).ToList();
        var metStages = Stages("Rimfolk_GuestWantMet");
        var missedStages = Stages("Rimfolk_GuestWantMissed");
        C(metStages.Count == NpcMindMath.Wants.Length && missedStages.Count == NpcMindMath.Wants.Length, "a stage for each want, met and missed");
        C(metStages.All(s => s.mood >= 3f && s.mood <= 5f) && missedStages.All(s => s.mood >= -4f && s.mood <= -2f), "moderate: +3 to +5 met, -2 to -4 missed");
        C(thoughts.Values.All(t => (float)t.Element("durationDays") == 1f && (string)t.Element("thoughtClass") == "ColonyCouncil.Thought_GuestWant"
                                   && (int)t.Element("stackLimit") >= 2 && (float)t.Element("stackedEffectMultiplier") == 1f), "for a day, both wants of a stay at once, each at its full size");
        C(metStages.Concat(missedStages).All(s => !string.IsNullOrEmpty(s.label) && !string.IsNullOrEmpty(s.desc) && s.label == s.label.ToLowerInvariant()
                                                  && !Regex.IsMatch(s.label + s.desc, @"[\[\]{}!—]")), "plain words naming the want");
        C(metStages[NpcMindMath.ThoughtStage(NpcWant.Temple)].label.Contains("shrine") && missedStages[NpcMindMath.ThoughtStage(NpcWant.Market)].label.Contains("market")
          && metStages[NpcMindMath.ThoughtStage(NpcWant.OldFriend)].label.Contains("friend"), "each stage the want of its place");
        // No double count: what the memories add to the game's mood is taken out before the stay's own lift for each want.
        C(Math.Abs(NpcMindMath.StayMood(NpcMindMath.WithoutOwn(0.5f + 0.04f, 4f), 1, 0, 0, false) - NpcMindMath.StayMood(0.5f, 1, 0, 0, false)) < 1e-4f
          && Math.Abs(NpcMindMath.StayMood(NpcMindMath.WithoutOwn(0.5f - 0.03f, -3f), 0, 1, 0, false) - NpcMindMath.StayMood(0.5f, 0, 1, 0, false)) < 1e-4f,
          "a want met or missed counts once in the stay's mood");
        C(NpcMindMath.WithoutOwn(-1f, 4f) < 0f && NpcMindMath.WithoutOwn(0.02f, 4f) == 0f && NpcMindMath.WithoutOwn(0.99f, -4f) == 1f, "no mood kept: none made up; kept from 0 to 1");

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
        C(new[] { "Sooner", "Longer", "CampSooner", "CampLonger", "WaitSooner", "WaitLonger", "LeftContent", "LeftLetDown" }.All(k => keyed.ContainsKey("CC_NpcMind_" + k)),
          "the stay's change and the parting told");
        C(new[] { "Sooner", "Longer", "WaitSooner", "WaitLonger" }.All(k => keyed["CC_NpcMind_" + k].Contains("{FACTION}")), "the visitors' people named");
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
        C(mind.Contains("OnContract(c) ? NpcStayKind.Contract : NpcStayKind.Camp") && mind.Contains("w is CampWorker_HiredGuards || w is CampWorker_HiredHands || c.kind?.work == \"contract\""),
          "a camp on contract (hired guards or hands, a squad for the season) keeps the contract's time, never moved by mood");
        C(PassTable.All.Count(p => p.pass == Pass.NpcMind) == 1, "in the clock's table");
        C(mind.Contains("TryInteractWith(o, InteractionDefOf.Insult)") && !Regex.IsMatch(mind, @"TryStartMentalState|SocialFighting\)\s*;") && mind.Contains("CC_NpcMind_Fight"),
          "a fight only by the game's own insult, and told");
        C(mind.Contains("Together.Can(p, x)") && mind.Contains("Together.Can(p, other)"), "words and quarrels only side by side");
        C(new[] { "\"stays\"", "\"known\"", "\"shifted\"", "\"told\"" }.All(mind.Contains) && mind.Contains("NpcMindMath.MaxStays") && mind.Contains("NpcMindMath.MaxKnown"), "the book saved and capped");
        C(mind.Contains("c.termLimit") && mind.Contains("HeldByStory"), "a stay never longer than the colony's limit, never sooner in a story");
        C(mind.Contains("NpcMindMath.ShiftFor(end.kind") && mind.Contains("VisitEnd(VisitorTracker.Instance?.Get(v.tripId)") && mind.Contains("InvitedGuests.StayTimer(lord")
          && mind.Contains("FeastEnd(feast") && mind.Contains("EnvoyEnd(envoy") && mind.Contains("job is LordJob_MatchEscort m") && mind.Contains("job is LordJob_WardParty w"),
          "every visit's stay through one place: Rimfolk's visits, Hospitality's guests, feasts, envoys, parties at the gate");
        C(!Regex.IsMatch(mind, @"LordJob_(HiredHands|HiredGuards|WarBand|Messenger|Parley|FealtyOath)") , "hired help, war bands, messengers, parleys and oaths left to their own clock");
        C(mind.Contains("p.stage != FeastStage.Night") && mind.Contains("p.champion != null && !p.prizeGiven"), "a feast's meal and prize kept: only its night moves");
        C(mind.Contains("Envoys.AtBeat(s.envoy)") && mind.Contains("InvitedGuests.PutOff(lord, x)") && mind.Contains("s.moodShifted"), "an envoy's season once, its beats kept, Hospitality's end put off");
        C(mind.Contains("t.letterId != -2") && mind.Contains("t.leaveAt += s") && mind.Contains("t.hours += s"), "Rimfolk's visits: their hours or their first light");
        C(Src("Diplomacy/Feasts.cs").Contains("p.leaveAt >= 0 ? now >= p.leaveAt : FeastMath.Leave(") && Src("Diplomacy/Envoys.cs").Contains("EnvoyMath.Over(now, s.until, AtBeat(e))")
          && Src("Diplomacy/MatchDays.cs").Contains("NpcMindMath.PatienceOver(") && Src("Diplomacy/Wards.cs").Contains("NpcMindMath.PatienceOver("), "each story ends its stay by the moved end");
        C(Src("Diplomacy/FeastBook.cs").Contains("\"leaveAt\"") && Src("Diplomacy/DiplomacyBook.cs").Contains("\"moodShifted\"") && Src("Diplomacy/MatchParty.cs").Contains("\"patience\"")
          && Src("Diplomacy/WardLord.cs").Contains("\"patience\""), "the moved ends saved");
        C(mind.Contains("Met(s, p, w)") && mind.Contains("Met(s, p, NpcWant.Market)") && mind.Contains("GiveMemory(p, missedDef, s.want1)") && mind.Contains("GiveMemory(p, missedDef, s.want2)"),
          "a want met gives its memory, one still open as they go its own");
        C(mind.Contains("p?.needs?.mood?.thoughts?.memories") && mind.Contains("MoodEffects") && mind.Contains("NpcMindMath.WithoutOwn(p.needs?.mood?.CurLevelPercentage ?? -1f, OwnOffset(p))"),
          "only for someone with a mood, and counted once");
        C(mind.Contains("class Thought_GuestWant : Thought_Memory") && mind.Contains("other.CurStageIndex == CurStageIndex"), "each want its own row in their mood");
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
