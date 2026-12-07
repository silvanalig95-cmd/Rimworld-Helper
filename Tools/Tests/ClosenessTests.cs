using ColonyCouncil;

/// <summary>
/// Closeness by feeling, blood only one part of it (docs/content-B2-proposals.md R2; Social/ClosenessMath.cs, CloseTo.cs):
/// a partner always; a parent, child, brother or sister when the two get on (an opinion of 10 or more); anyone else as a
/// friend is. The one rule, the measures built on it (a founding's "parted", the heart's count), "ties mended" (the life
/// goal once "family set right"), and the places in the colonists' lives that read it.
/// </summary>
public static class ClosenessTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "closeness: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.ReadAllText(Path.Combine(src, rel));

        // ---------------- Near kin ----------------

        foreach (var r in new[] { "Parent", "Child", "Sibling", "HalfSibling", "Stepparent", "Stepchild", "ParentInLaw", "ChildInLaw", FamilyMath.AdoptiveParentDef, FamilyMath.AdoptedChildDef })
            C(ClosenessMath.NearKin(r), "near kin: " + r);
        foreach (var r in new[] { "Grandparent", "Grandchild", "UncleOrAunt", "NephewOrNiece", "Cousin", "Spouse", "Lover", "Fiance", "ExSpouse", "ExLover", "Bond", "", null })
            C(!ClosenessMath.NearKin(r), "not near kin: " + (r ?? "null"));

        // ---------------- The rule ----------------

        C(ClosenessMath.OwnKin(true, ClosenessMath.KinOpinion) && !ClosenessMath.OwnKin(true, ClosenessMath.KinOpinion - 1) && !ClosenessMath.OwnKin(false, 100),
            "kin are their own when the two get on, from an opinion of 10");
        C(ClosenessMath.KinOpinion == 10 && ClosenessMath.FriendOpinion == 60, "10 for kin, 60 for anyone else");
        C(ClosenessMath.Closest(true, false, -100) && ClosenessMath.Closest(true, true, -100), "a partner is always among the closest, whatever they think");
        C(ClosenessMath.Closest(false, true, 10) && !ClosenessMath.Closest(false, true, 9) && !ClosenessMath.Closest(false, true, -60), "kin among the closest only when they get on");
        C(!ClosenessMath.Closest(false, false, 100), "a friend, however dear, is close but not of the closest");
        C(ClosenessMath.Close(false, false, ClosenessMath.FriendOpinion, false) && !ClosenessMath.Close(false, false, ClosenessMath.FriendOpinion - 1, false)
          && ClosenessMath.Close(false, false, 0, true), "anyone close by opinion (60) or a friend's tie");
        C(!ClosenessMath.Close(false, true, -30, false) && !ClosenessMath.Close(false, true, 9, false), "blood alone never makes two close");
        C(ClosenessMath.Close(false, true, -30, true), "a relative they don't get on with but count as a friend in the web is close as a friend");

        // A founding's "parted" is the same rule (Colonies/FoundingMath.cs).
        bool same = true;
        foreach (bool partner in new[] { false, true })
        foreach (bool parent in new[] { false, true })
        foreach (bool sibling in new[] { false, true })
        foreach (int opinion in new[] { -100, -1, 0, 9, 10, 11, 59, 60, 100 })
            same &= FoundingMath.Close(partner, parent, sibling, opinion) == ClosenessMath.Close(partner, parent || sibling, opinion, false);
        C(same && FoundingMath.KinOpinion == ClosenessMath.KinOpinion && FoundingMath.CloseOpinion == ClosenessMath.FriendOpinion, "a founding's \"parted\" by the same rule");

        // The heart's count: kin weigh only when they get on.
        C(HeartCountMath.Closeness(false, true, 10f) == 0.8f && HeartCountMath.Closeness(false, true, 9f) == 0f && HeartCountMath.Closeness(true, true, -50f) == 1f,
            "the heart counts kin they get on with, a partner always");

        // ---------------- Ties mended (Council_Asp4_ElderFamily) ----------------

        C(ClosenessMath.FallenOut(9, 50) && ClosenessMath.FallenOut(50, -5) && !ClosenessMath.FallenOut(10, 10), "fallen out: either thinks less than 10 of the other");
        C(ClosenessMath.AtPeace(20, 20) && !ClosenessMath.AtPeace(19, 80) && !ClosenessMath.AtPeace(80, 19), "at peace: both 20 or more");
        C(!ClosenessMath.FallenOut(15, 15) && !ClosenessMath.AtPeace(15, 15), "between the two, neither fallen out nor at peace yet");
        C(ClosenessMath.PeaceShare(0, 0) == 0f && ClosenessMath.PeaceShare(1, 2) == 0.5f && ClosenessMath.PeaceShare(3, 2) == 1f && ClosenessMath.PeaceShare(-1, 2) == 0f,
            "the goal's share: those at peace of those close");

        string goals = Read("Aspirations/AspirationWorkers3.cs");
        int peace = goals.IndexOf("class AspirationWorker_KinPeace", StringComparison.Ordinal);
        string kinPeace = peace < 0 ? "" : goals.Substring(peace, Math.Min(goals.Length - peace, 6000));
        C(kinPeace.Contains("ClosenessMath.Close(CloseTo.Partner(p, o), CloseTo.NearKin(p, o), ArcUtil.Opinion(p, o), Friend(p, o))"),
            "ties mended: those dear to them by the one rule");
        C(kinPeace.Contains("a.pawnRef = one.thingIDNumber") && kinPeace.Contains("public override void Daily(Aspiration a)") && kinPeace.Contains("if (a.pawnRef >= 0 && Kept(a) == null) return false;"),
            "ties mended: the one it was set for kept, and a goal from an older save takes its one on its first day");
        var lives = File.ReadAllText(Path.Combine(root, "Defs", "AspirationDefs", "Rimfolk_Aspirations_Lives.xml"));
        int at = lives.IndexOf("<defName>Council_Asp4_ElderFamily</defName>", StringComparison.Ordinal);
        string def = at < 0 ? "" : lives.Substring(at, Math.Min(lives.Length - at, 3000));
        C(at >= 0 && def.Contains("<label>ties mended</label>") && def.Contains("AspirationWorker_KinPeace"), "ties mended keeps its defName and worker, so saves carry on");

        // ---------------- The places that read it ----------------

        C(Read("Setbacks/Setbacks.cs").Contains("if (CloseTo.Closest(p, o)) return 2;") && !Read("Setbacks/Setbacks.cs").Contains("FamilyByBlood"),
            "setbacks: someone close is a partner or kin they get on with, never a relative by blood alone");
        C(Read("Heart/HeartFelt.cs").Contains("CloseTo.Fond(p, o, 20)") && Read("Heart/GoodRelease.cs").Contains("CloseTo.Fond(p, o, 20)"), "the heart's \"someone close\" and its kind word");
        C(Read("Heart/HeartAdvice.cs").Contains("opinion >= ClosenessMath.KinOpinion && CloseTo.NearKin(p, o)"), "the heart's advice counts kin they get on with");
        C(Read("Wishes/WishWorkers_Life.cs").Contains("CloseTo.Closest(pawn, dead)") && Read("Wishes/WishWorkers_Spice.cs").Contains("CloseTo.Closest(pawn, k)"),
            "the burial and rescue wishes: the closest by the rule");
        C(goals.Contains("own: CloseTo.OwnKin(p, c)") && !goals.Contains("? 50f"), "to see them grown: their own as one part, never 50 points ahead");
        C(Read("Arcs/ArcWorkers.cs").Contains("opinion >= ClosenessMath.KinOpinion && CloseTo.NearKin(a, b)"), "the stories' closeness");
        C(Read("Gods/Worship/Prayers.cs").Contains("CloseTo.Fond(a, b, 30)") && Read("Beasts/BeastNemeses.cs").Contains("ClosenessMath.OwnKin("),
            "prayers for the sick and the beast's oath");
        C(Read("Social/Bonds.cs").Contains("!CloseTo.Closest(p, o)") && Read("Social/MovingOn.cs").Contains("CloseTo.Closest(p, o)") && Read("Animals/AnimalBonds.cs").Contains("CloseTo.OwnKin(p, dead)"),
            "envy, ties at home, the one who mourns");
        C(Read("Lives/Legacy.cs").Contains("ClosenessMath.OwnKin(true, o.relations.OpinionOf(p))"), "a parent's pride at a coming of age when they get on");
        // ---------------- Children, brothers and sisters are implied relations ----------------
        // The game keeps only a child's Parent (and the council's adoptive parent) in DirectRelations; a child, a brother or
        // a sister is an implied relation, never found there, so a look for them (or for blood) among the direct ones finds
        // only parents. Family.NearOf, OwnChildrenOf and SiblingsOf read them from the parents' and children's own lists.
        var wrong = new List<string>();
        foreach (var file in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)) continue;
            string text = File.ReadAllText(file);
            for (int i = text.IndexOf("DirectRelations", StringComparison.Ordinal); i >= 0; i = text.IndexOf("DirectRelations", i + 1, StringComparison.Ordinal))
            {
                int end = text.IndexOf(';', i);
                string statement = text.Substring(i, (end < 0 ? text.Length : end) - i);
                if (statement.Contains("PawnRelationDefOf.Child") || statement.Contains("PawnRelationDefOf.Sibling") || statement.Contains("familyByBloodRelation")
                    || statement.Contains("PawnRelationDefOf.Grand") || statement.Contains("PawnRelationDefOf.Cousin") || statement.Contains("HalfSibling"))
                    wrong.Add(Path.GetFileName(file));
            }
        }
        C(wrong.Count == 0, "no place looks for a child, brother, sister or blood among the direct relations: " + string.Join(", ", wrong.Distinct()));
        C(Read("Heart/FeelingWorkers.cs").Contains("Family.NearOf(p)") && Read("Heart/FeelingWorkers.cs").Contains("Family.OwnChildrenOf(p)")
          && Read("Heart/FeelingWorkers2.cs").Contains("Family.NearOf(p)") && Read("Heart/FeelingFeeds_World.cs").Contains("Family.OwnChildrenOf(p)"),
            "the heart's family away, children near, worry and a parent at home find children, brothers and sisters");
        C(Read("Dreams/Dreams.cs").Contains("foreach (var o in Family.NearOf(p))") && Read("Dreams/Dreams.cs").Contains("CloseTo.Closest(p, n.victim)")
          && Read("Arcs/ArcWorkers_Lives.cs").Contains(".Concat(Family.NearOf(p))") && Read("Arcs/ArcWorkers_Lives.cs").Contains(".Concat(Family.NearOf(arc.pawn))"),
            "the dreams' lost ones and nemesis, and far news, find them");
        C(Read("World/Notables.cs").Contains("Family.AnyTie(p,") && Read("World/Region/RegionFaces.cs").Contains("Family.AnyTie(p,")
          && Read("World/WorldSituationWorker.cs").Contains("Family.AnyTie(l,") && Read("Integrations/HelixanFeed.cs").Contains("Family.AnyTie(dead,"),
            "someone with a child, brother or sister in the colony has ties to it (never let go, a leader not replaced, a body not fed on)");
        string family = Read("Social/Family.cs");
        int near = family.IndexOf("public static List<Pawn> NearOf(Pawn p)", StringComparison.Ordinal);
        C(near >= 0 && !family.Substring(near, Math.Min(300, family.Length - near)).Contains("RelatedPawns") && family.Contains("r.otherPawn.relations.Children")
          && family.Contains("p.relations.Children"), "near kin read cheaply, never by walking the whole family");

        foreach (var f in new[] { "Setbacks/Setbacks.cs", "Heart/HeartFelt.cs", "Wishes/WishWorkers_Life.cs", "Wishes/WishWorkers_Spice.cs", "Aspirations/AspirationWorkers3.cs",
                     "Gods/Worship/Prayers.cs", "Heart/HeartNeeds.cs", "Aspirations/GoalRewards.cs", "Health/LastSeason.cs" })
            C(!Read(f).Contains("familyByBloodRelation") && !Read(f).Contains("FamilyByBlood"), f + ": nothing by blood alone");
        return n;
    }
}
