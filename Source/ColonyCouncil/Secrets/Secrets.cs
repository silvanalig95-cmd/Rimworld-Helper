using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Something a colonist keeps to themselves: a raider's past, noble blood, a child left behind, a debt, a
    /// kindness done in secret. They may confide in a close friend; a friend can let it slip, a rival will;
    /// and when it comes out, everyone reacts according to their nature.
    /// </summary>
    public class SecretDef : Def
    {
        public float weight = 1f;
        /// <summary>Who could have this secret (traits, passions...).</summary>
        public DilemmaRole who;
        /// <summary>Words in their backstory titles that make this secret likely (raider, noble, soldier...). Any one fits.</summary>
        public List<string> backstory;
        /// <summary>Only with a matching backstory (otherwise a match just makes it likelier).</summary>
        public bool backstoryOnly;
        public int minAge = 16;
        /// <summary>What it is, told when it comes out ({PAWN_...} the owner).</summary>
        [MustTranslate] public string truth;
        /// <summary>
        /// The same secret told for a colony without electricity, where the truth mentions other worlds,
        /// starships or the like (a minstrel's fame rather than a glitterworld star's). Optional.
        /// </summary>
        [MustTranslate] public string truthLowTech;
        /// <summary>A secret people will be glad to learn (a hidden kindness).</summary>
        public bool good;
        /// <summary>It wronged the colony (its stores, its work, its people): let slip, the one who hears it may go to its owner (Harm/Tempers.cs).</summary>
        public bool wrongsColony;
        /// <summary>A big one: a letter rather than a message.</summary>
        public bool major;
        /// <summary>What happens when it comes out: A is the owner, B whoever let it slip. Others' opinions mostly.</summary>
        public List<DilemmaEffect> revealEffects = new List<DilemmaEffect>();
        /// <summary>The owner's memory when it comes out (default: exposed).</summary>
        public ThoughtDef ownerThought;
        /// <summary>Only ever given by a scenario (the take someone skimmed, a mutiny someone joined), never at random.</summary>
        public bool scenario;
        /// <summary>
        /// Born of something going on beyond the walls: only ever given while one of these is (ws:sickness, ws:hunger...: a
        /// world event of that kind; camp: any camp settled on the colony's land; camp:defName: that kind of camp), to a
        /// colonist it fits who has no secret yet, by <see cref="duringChance"/> a day. Never at random otherwise.
        /// </summary>
        public List<string> during;
        public float duringChance = 0.04f;

        /// <summary>Given only at a certain time (a scenario's, or while something is going on): never at random.</summary>
        public bool Special => scenario || !during.NullOrEmpty();
        /// <summary>
        /// The news when they confide it, hinting at it without telling it ({A_...} the owner, {B_...} the friend).
        /// Optional: without it the news only says something was confided.
        /// </summary>
        [MustTranslate] public string confide;
        /// <summary>
        /// How the one who knew tells it after the owner's death, before the truth itself ({TELLER_...}, {PAWN_...} the dead).
        /// Optional: without it the teller simply says they kept it while the owner lived.
        /// </summary>
        [MustTranslate] public string grave;
        /// <summary>
        /// Skills the secret says they plainly can't do (can't read, can't cook): never given to someone good at one of them
        /// or with a passion for it (<see cref="ShowsSkill"/>), so the truth never says the opposite of what everyone has
        /// seen them do.
        /// </summary>
        public List<SkillDef> unskilled;
        /// <summary>Traits at a degree the secret can't sit with (a teetotaler using again); a whole trait goes in <see cref="who"/>.</summary>
        public List<SecretTraitDegree> notTraitDegree;

        /// <summary>Good at a skill the secret says they can't do: this level or more, or a passion for it.</summary>
        public const int ShownAt = 6;

        /// <summary>Someone plainly does this: a level of <see cref="ShownAt"/> or more, or a passion for it.</summary>
        public static bool ShowsSkill(int level, int passion) => level >= ShownAt || passion > 0;

        public bool Fits(Pawn p, out bool backstoryMatch)
        {
            backstoryMatch = false;
            if (p.ageTracker == null || Flavor.HumanAge(p) < minAge) return false;
            if (!DilemmaRole.Fits(who, p, false)) return false;
            if (!unskilled.NullOrEmpty() && p.skills != null)
                foreach (var sk in unskilled)
                {
                    var r = sk == null ? null : p.skills.GetSkill(sk);
                    if (r != null && !r.TotallyDisabled && ShowsSkill(r.Level, People.PassionLevel(r))) return false;
                }
            if (!notTraitDegree.NullOrEmpty() && p.story?.traits != null)
                foreach (var t in notTraitDegree)
                    if (t?.def != null && p.story.traits.HasTrait(t.def, t.degree)) return false;
            if (!backstory.NullOrEmpty())
            {
                string titles = ((p.story?.Childhood?.title ?? "") + " " + (p.story?.Adulthood?.title ?? "")).ToLowerInvariant();
                // Whole words only: "con" shouldn't match "construction", nor "heir" "their".
                backstoryMatch = backstory.Any(w => System.Text.RegularExpressions.Regex.IsMatch(titles, @"\b" + System.Text.RegularExpressions.Regex.Escape(w.ToLowerInvariant()) + @"\b"));
                if (backstoryOnly && !backstoryMatch) return false;
            }
            return true;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (truth.NullOrEmpty()) yield return "secret has no truth text";
        }
    }

    /// <summary>A trait at one degree (DrugDesire at -1 is the teetotaler), for a secret that can't sit with it.</summary>
    public class SecretTraitDegree
    {
        public TraitDef def;
        public int degree;
    }

    public class Secret : IExposable
    {
        public SecretDef def;
        public Pawn owner;
        public List<Pawn> knowers = new List<Pawn>();
        public bool revealed;
        public int revealedTick;
        public Pawn leaker;
        public bool judged;
        /// <summary>Which telling: 0 not decided yet, 1 the low-tech one, 2 the usual one. Decided once, so the story doesn't change.</summary>
        public int telling;
        /// <summary>
        /// Waiting to be said (kept over a load, so the wait goes on): out loud by <see cref="sayBy"/> to whoever they're
        /// with, until <see cref="sayUntil"/>; told to <see cref="confideTo"/> face to face, asked from <see cref="confideFrom"/>.
        /// </summary>
        public Pawn sayBy, confideTo;
        public int sayUntil = -1, confideFrom = -1;

        public string Truth
        {
            get
            {
                if (telling == 0) telling = Avail.IsPreIndustrial && !def.truthLowTech.NullOrEmpty() ? 1 : 2;
                string text = telling == 1 && !def.truthLowTech.NullOrEmpty() ? def.truthLowTech : def.truth;
                return text.Formatted(owner.Named("PAWN")).Resolve();
            }
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                // Someone the world let go of (one who left the colony and was never seen again) isn't saved by reference:
                // the game may not find them on loading. A secret whose owner is gone so is let go on the next day's look.
                if (owner != null && owner.Discarded) owner = null;
                knowers?.RemoveAll(k => k == null || k.Discarded);
                if (leaker != null && leaker.Discarded) leaker = null;
                if (sayBy != null && sayBy.Discarded) sayBy = null;
                if (confideTo != null && confideTo.Discarded) confideTo = null;
            }
            Scribe_Defs.Look(ref def, "def");
            Scribe_References.Look(ref owner, "owner");
            Scribe_Collections.Look(ref knowers, "knowers", LookMode.Reference);
            Scribe_Values.Look(ref revealed, "revealed");
            Scribe_Values.Look(ref revealedTick, "revealedTick");
            Scribe_References.Look(ref leaker, "leaker");
            Scribe_Values.Look(ref judged, "judged");
            Scribe_Values.Look(ref telling, "telling");
            Scribe_References.Look(ref sayBy, "sayBy");
            Scribe_Values.Look(ref sayUntil, "sayUntil", -1);
            Scribe_References.Look(ref confideTo, "confideTo");
            Scribe_Values.Look(ref confideFrom, "confideFrom", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (knowers == null) knowers = new List<Pawn>();
                knowers.RemoveAll(k => k == null);
                if (sayBy == null) sayUntil = -1;
                if (confideTo == null) confideFrom = -1;
            }
        }
    }

    public class SecretTracker : IExposable
    {
        public List<Secret> secrets = new List<Secret>();
        /// <summary>Colonists already looked at (most have no secret worth the name).</summary>
        private HashSet<string> rolled = new HashSet<string>();

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        public Secret Of(Pawn p) => secrets.FirstOrDefault(s => s.owner == p);

        public IEnumerable<Secret> RecentlyRevealed(float days) =>
            secrets.Where(s => s.revealed && Find.TickManager.TicksGame - s.revealedTick < days * GenDate.TicksPerDay);

        private static bool Eligible(Pawn p) => People.HasInnerLife(p) && p.IsColonist && !p.IsQuestLodger() && p.RaceProps.Humanlike && !p.DevelopmentalStage.Juvenile();

        public void Daily(CouncilGameComponent comp)
        {
            if (!S.secrets) return;
            foreach (var p in PawnsFinder.AllMaps_FreeColonists.ToList().Where(Eligible).ToList())
            {
                if (rolled.Contains(p.ThingID)) continue;
                if ((p.records?.GetAsInt(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0) < GenDate.TicksPerDay * 2) continue;
                // Teens raised here get their chance once they're old enough to have a past.
                if (Flavor.HumanAge(p) < 16f) continue;
                rolled.Add(p.ThingID);
                TryGive(p);
            }
            // Secrets born of what's going on beyond the walls: a world event, a camp (SecretsBeyond.cs).
            SecretsBeyond.Daily(this);
            foreach (var s in secrets.ToList())
            {
                try
                {
                    Step(comp, s);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("secret " + s.def?.defName, e);
                }
            }
        }

        /// <summary>A newcomer arrives with something to hide (a world event): gives them a fitting secret now. False if none fits.</summary>
        public bool GiveNow(Pawn p)
        {
            if (!S.secrets || p == null || Of(p) != null) return false;
            var options = new List<(SecretDef def, float w)>();
            foreach (var d in DefDatabase<SecretDef>.AllDefsListForReading)
                if (!d.Special && d.Fits(p, out bool match)) options.Add((d, d.weight * (match ? 6f : 1f)));
            if (options.Count == 0) return false;
            rolled.Add(p.ThingID);
            secrets.Add(new Secret { def = options.RandomElementByWeight(o => o.w).def, owner = p });
            return true;
        }

        /// <summary>A scenario's secret for this colonist (replacing nothing: someone who already has one keeps theirs).</summary>
        public bool Give(Pawn p, SecretDef def)
        {
            if (!S.secrets || p == null || def == null || Of(p) != null) return false;
            rolled.Add(p.ThingID);
            secrets.Add(new Secret { def = def, owner = p });
            return true;
        }

        private void TryGive(Pawn p)
        {
            var options = new List<(SecretDef def, float w)>();
            foreach (var d in DefDatabase<SecretDef>.AllDefsListForReading)
            {
                if (d.Special || !d.Fits(p, out bool match)) continue;
                options.Add((d, d.weight * (match ? 6f : 1f)));
            }
            // A backstory that fits a secret makes one much likelier.
            bool anyMatch = options.Any(o => o.w > o.def.weight);
            if (options.Count == 0 || !Rand.Chance(anyMatch ? 0.7f : 0.35f)) return;
            secrets.Add(new Secret { def = options.RandomElementByWeight(o => o.w).def, owner = p });
        }

        private void Step(CouncilGameComponent comp, Secret s)
        {
            var owner = s.owner;
            s.knowers.RemoveAll(k => k == null || k.Dead);
            if (owner == null || s.def == null)
            {
                secrets.Remove(s);
                return;
            }
            if (owner.Dead)
            {
                if (!s.revealed) Grave(comp, s);
                secrets.Remove(s);
                return;
            }
            if (s.revealed || !owner.IsColonist) return;
            var social = comp.social;

            // Confiding: in a close friend who doesn't know yet, face to face (Together: when they're together, or the
            // owner goes and finds them in their free time).
            // The trusting confide sooner, the suspicious later (Persona/MarksLean.cs).
            if (Rand.Chance(0.04f * PersonaLean.Confiding(owner)))
            {
                var friend = social.ties.Where(t => t.kind == TieKind.Friends && t.announced && t.strength >= 50f && t.Involves(owner))
                    .Select(t => t.Other(owner)).Where(f => f != null && f.IsColonist && !f.Dead && !s.knowers.Contains(f) && Reputations.WouldConfideIn(owner, f)).RandomElementWithFallback();
                if (friend != null) ConfideWhenTogether(comp, s, friend);
            }
            // Someone who knows lets it slip, to whoever they're with; much likelier if they've fallen out since.
            foreach (var k in s.knowers.ToList())
            {
                if (!k.IsColonist) continue;
                float chance = 0.008f;
                if (social.Strength(k, owner, TieKind.Rivals) >= 20f) chance *= 6f;
                else if (social.Strength(k, owner, TieKind.Friends) >= 70f) chance *= 0.3f;
                var traits = k.story?.traits;
                if (traits != null && traits.HasTrait(TraitDefOf.Abrasive)) chance *= 2f;
                if (traits != null && traits.HasTrait(TraitDefOf.Kind)) chance *= 0.4f;
                if (Rand.Chance(chance))
                {
                    SayInCompany(comp, s, k);
                    return;
                }
            }
            // At the bottom, some people just say it out loud (to whoever is there).
            if ((owner.needs?.mood?.CurLevelPercentage ?? 1f) < 0.15f && Rand.Chance(0.05f)) SayInCompany(comp, s, owner);
        }

        /// <summary>
        /// A secret confided needs the two of them together: done when they are, else it waits a day and a half, and
        /// after a few hours the owner goes to find the friend in their free time for a quiet word.
        /// </summary>
        public void ConfideWhenTogether(CouncilGameComponent comp, Secret s, Pawn friend)
        {
            if (s?.owner == null || friend == null || s.owner == friend) return;
            s.confideTo = friend;
            s.confideFrom = Find.TickManager.TicksGame;
            WaitToConfide(comp, s, friend, ConfideHours, ConfideSeekAfter);
        }

        private const float ConfideHours = 36f, ConfideSeekAfter = 6f, SayHours = 24f;

        private void WaitToConfide(CouncilGameComponent comp, Secret s, Pawn friend, float hours, float seekAfter)
        {
            var owner = s.owner;
            Together.When("confide|" + owner.thingIDNumber + "|" + friend.thingIDNumber, owner, friend, () =>
            {
                if (s.confideTo == friend)
                {
                    s.confideTo = null;
                    s.confideFrom = -1;
                }
                if (!secrets.Contains(s) || s.revealed || friend.Dead || s.knowers.Contains(friend)) return;
                Confide(comp, s, friend);
            }, hours, seekAfter);
        }

        private bool rewaited;

        /// <summary>
        /// Once after a load (the council's first hour): what was still waiting to be said when the game was saved waits
        /// again for the rest of its time (Together itself keeps nothing over a load).
        /// </summary>
        public void Rewait(CouncilGameComponent comp)
        {
            if (rewaited) return;
            rewaited = true;
            int now = Find.TickManager.TicksGame;
            foreach (var s in secrets.ToList())
            {
                if (s?.owner == null || s.revealed || s.owner.Dead)
                {
                    if (s != null) s.sayBy = s.confideTo = null;
                    continue;
                }
                if (s.sayBy != null)
                {
                    float left = (s.sayUntil - now) / (float)GenDate.TicksPerHour;
                    if (left > 0f && !s.sayBy.Dead) SayInCompany(comp, s, s.sayBy, left);
                    else
                    {
                        s.sayBy = null;
                        s.sayUntil = -1;
                    }
                }
                if (s.confideTo != null)
                {
                    float gone = (now - s.confideFrom) / (float)GenDate.TicksPerHour;
                    if (gone < ConfideHours && !s.confideTo.Dead && !s.knowers.Contains(s.confideTo))
                        WaitToConfide(comp, s, s.confideTo, ConfideHours - gone, Math.Max(0f, ConfideSeekAfter - gone));
                    else
                    {
                        s.confideTo = null;
                        s.confideFrom = -1;
                    }
                }
            }
        }

        /// <summary>
        /// A secret said out loud (let slip by someone who knows it, or confessed by its owner) needs someone to hear it:
        /// done when the speaker is in company (not the owner, for a slip), else it waits up to a day for some.
        /// </summary>
        public void ConfessInCompany(CouncilGameComponent comp, Secret s) => SayInCompany(comp, s, s?.owner);

        private void SayInCompany(CouncilGameComponent comp, Secret s, Pawn speaker, float hours = SayHours)
        {
            var owner = s?.owner;
            if (owner == null || speaker == null) return;
            bool confession = speaker == owner;
            string key = "secretout|" + owner.thingIDNumber;
            // One speaker waits at a time (the key is the secret's): someone already waiting to say it stays the one kept.
            if (!Together.Waiting(key))
            {
                s.sayBy = speaker;
                s.sayUntil = Find.TickManager.TicksGame + (int)(hours * GenDate.TicksPerHour);
            }
            Together.WhenInCompany(key, speaker, heard =>
            {
                s.sayBy = null;
                s.sayUntil = -1;
                if (!secrets.Contains(s) || s.revealed || owner.Dead || speaker.Dead) return;
                // In the speaker's voice ({PAWN} in the pools; the slip's pool names the owner ABOUT), else the keyed line.
                string line = confession
                    ? Interplay.Line("Council_Pool_Together_SecretConfessed", owner, null, heard.Named("OTHER"))
                      ?? "CC_Together_SecretConfessed".Translate(owner.Named("PAWN"), heard.Named("OTHER")).Resolve()
                    : Interplay.Line("Council_Pool_Together_SecretSlipped", speaker, null, heard.Named("OTHER"), owner.Named("ABOUT"))
                      ?? "CC_Together_SecretSlipped".Translate(speaker.Named("LEAKER"), heard.Named("OTHER"), owner.Named("PAWN")).Resolve();
                SocialLog.Add(speaker, heard, line);
                Reveal(comp, s, speaker);
                // Harm, part 7: one that wronged the colony brings the one who heard it to its owner (Harm/Tempers.cs).
                Tempers.SecretHeard(s, speaker, heard, confession);
            }, hours, confession ? null : owner);
        }

        public void Confide(CouncilGameComponent comp, Secret s, Pawn friend)
        {
            using var _cause = Causes.Push("CC_Cause_Confided".Translate(s.owner?.LabelShort ?? "?", friend?.LabelShort ?? "?").Resolve());
            // together: called once the two are together (ConfideWhenTogether, the meeting).
            var owner = s.owner;
            s.knowers.Add(friend);
            CouncilRecords.Add(friend, CouncilRecords.SecretsKept);
            comp.social.Bump(owner, friend, TieKind.Friends, 6f, "CC_TieNote_Confided".Translate());
            CouncilGameComponent.GiveThought(owner, CouncilDefOf.Council_Secret_Unburdened);
            CouncilGameComponent.GiveThought(friend, CouncilDefOf.Council_Secret_Trusted, owner);
            comp.journals.Write(owner, "Council_Journal_Confided", null, friend.Named("OTHER"));
            comp.journals.Write(friend, "Council_Journal_Confidant", null, owner.Named("OTHER"));
            // The secret's own line the first time it is told; after that (and for a secret without one) a line from the
            // pool in the owner's voice, so a secret told to three friends isn't told the same way three times.
            string own = s.def.confide.NullOrEmpty() ? null : s.def.confide.Formatted(owner.Named("A"), friend.Named("B")).Resolve();
            bool first = s.knowers.Count <= 1;
            string news = (first ? own : null)
                          ?? Interplay.Line("Council_Pool_Together_Confided", owner, s.def.good ? new[] { "goodsecret" } : null, friend.Named("OTHER"))
                          ?? own
                          ?? "CC_Secret_Confided".Translate(owner.Named("A"), friend.Named("B")).Resolve();
            News.Post(news, new LookTargets(owner, friend), NewsKind.People, MessageTypeDefOf.SilentInput, Importance.Flavor);
            // Said face to face (ConfideWhenTogether): it shows between them, as speech does.
            SocialLog.Add(owner, friend, news);
        }

        /// <summary>It comes out. <paramref name="leaker"/> is the owner when they confess it themselves.</summary>
        public void Reveal(CouncilGameComponent comp, Secret s, Pawn leaker)
        {
            using var _cause = Causes.Push("CC_Cause_SecretOut".Translate(s.owner?.LabelShort ?? "?", s.def.label).Resolve());
            var owner = s.owner;
            // together: said out loud in company (SayInCompany) or at the meeting; the owner hears of it as news.
            bool confessed = leaker == null || leaker == owner;
            s.revealed = true;
            s.revealedTick = Find.TickManager.TicksGame;
            s.leaker = confessed ? null : leaker;
            string how = confessed
                ? "CC_Secret_HowConfessed".Translate(owner.Named("PAWN")).Resolve()
                : "CC_Secret_HowLeaked".Translate(leaker.Named("LEAKER"), owner.Named("PAWN")).Resolve();
            string text = s.Truth + "\n\n" + how;
            var look = confessed ? new LookTargets(owner) : new LookTargets(owner, leaker);
            if (s.def.major) Tell.Letter(NewsKind.People, Importance.Notable, null, "CC_Secret_Label".Translate(owner.LabelShort), text, s.def.good ? LetterDefOf.PositiveEvent : LetterDefOf.NegativeEvent, look);
            else News.Post("CC_Secret_Short".Translate(owner.Named("PAWN")).Resolve() + " " + s.Truth, look, NewsKind.People, s.def.good ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent, Importance.Notable);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Secret, s.Truth, owner));
            comp.annals.Notify_Secret(owner, s.def.label);

            // The owner.
            var ownerThought = s.def.ownerThought ?? (confessed ? CouncilDefOf.Council_Secret_Confessed : CouncilDefOf.Council_Secret_Exposed);
            CouncilGameComponent.GiveThought(owner, ownerThought);
            comp.journals.Write(owner, confessed ? "Council_Journal_SecretConfessed" : "Council_Journal_SecretOut", null, (leaker ?? owner).Named("OTHER"));
            // Betrayal: a confidant who told.
            if (!confessed && s.knowers.Contains(leaker) && !s.def.good)
            {
                CouncilGameComponent.GiveThought(owner, CouncilDefOf.Council_Secret_Betrayed, leaker);
                comp.social.Weaken(owner, leaker, TieKind.Friends, 30f, "CC_TieNote_Betrayed".Translate());
                comp.social.Bump(owner, leaker, TieKind.Rivals, 15f, "CC_TieNote_Betrayed".Translate());
                // Harm, part 7: the keeper may go to the friend who told (Harm/Tempers.cs).
                Tempers.Betrayed(owner, leaker);
            }
            // A confidence betrayed, and those who kept it, are talked of (Social/Gossip/).
            Deeds.SecretOut(s, leaker, confessed);
            // Everyone else, according to their nature.
            var ctx = new DilemmaContext { map = owner.MapHeld ?? Find.AnyPlayerHomeMap, a = owner, b = confessed ? null : leaker, why = s.def.label, cause = Causes.Current };
            foreach (var e in s.def.revealEffects)
            {
                try
                {
                    e.Apply(ctx);
                }
                catch (Exception ex)
                {
                    CouncilLog.ErrorOnce("secret effect " + s.def.defName, ex);
                }
            }
            // The council may be asked to do something about it.
            // The council of the owner's own colony.
            if (S.enableDilemmas) (DilemmaTracker.Of(owner) ?? comp.dilemmas).TryFire(true, d => d.Worker is DilemmaWorker_Secret);
        }

        /// <summary>Died with it. If someone knew, they tell it now; otherwise it's gone.</summary>
        private void Grave(CouncilGameComponent comp, Secret s)
        {
            var teller = s.knowers.Where(k => k.IsColonist && !k.Dead).RandomElementWithFallback();
            if (teller == null)
            {
                comp.AddChronicle(new ChronicleEntry(ChronicleKind.Secret, "CC_Secret_ToTheGrave".Translate(s.owner.Named("PAWN")).Resolve(), null));
                return;
            }
            string intro = s.def.grave.NullOrEmpty()
                ? "CC_Secret_Posthumous".Translate(teller.Named("TELLER"), s.owner.Named("PAWN")).Resolve()
                : s.def.grave.Formatted(teller.Named("TELLER"), s.owner.Named("PAWN")).Resolve();
            string text = intro + " " + s.Truth;
            Notify.Message(text, teller, MessageTypeDefOf.NeutralEvent, Importance.Notable);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Secret, text, teller));
            comp.journals.Write(teller, "Council_Journal_SecretKept", null, s.owner.Named("OTHER"));
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref secrets, "secrets", LookMode.Deep);
            // Everyone who was ever rolled for a secret, by ThingID: those the game has forgotten can't be rolled again.
            if (Scribe.mode == LoadSaveMode.Saving && rolled != null && rolled.Count > 0)
            {
                var known = CouncilGameComponent.KnownPawnIds();
                rolled.RemoveWhere(id => !known.Contains(id));
            }
            Scribe_Collections.Look(ref rolled, "rolled", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (secrets == null) secrets = new List<Secret>();
                secrets.RemoveAll(s => s == null || s.def == null || s.owner == null);
                if (rolled == null) rolled = new HashSet<string>();
            }
        }
    }

    /// <summary>A dilemma about a secret that has just come out: A is its owner, B whoever let it slip (if anyone).</summary>
    public class DilemmaWorker_Secret : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            var comp = CouncilGameComponent.Instance;
            if (comp == null || !ColonyCouncilMod.Settings.secrets || !CanHappenNow(map)) return false;
            if (map.mapPawns.FreeColonistsSpawnedCount < def.minColonists) return false;
            foreach (var s in comp.secrets.RecentlyRevealed(6f).Where(s => !s.judged && (def.secrets.NullOrEmpty() || def.secrets.Contains(s.def.defName))).InRandomOrder())
            {
                var a = s.owner;
                if (a == null || !a.Spawned || a.Map != map || !def.roleA.Allows(a, null)) continue;
                Pawn b = null;
                if (def.roleB != null)
                {
                    b = s.leaker != null && def.roleB.Allows(s.leaker, a) ? s.leaker
                        : map.mapPawns.FreeColonistsSpawned.Where(p => def.roleB.Allows(p, a)).RandomElementWithFallback();
                    if (b == null) continue;
                }
                ctx = new DilemmaContext { def = def, map = map, a = a, b = b, count = def.thingCount };
                if (!Extra(ctx)) continue;
                s.judged = true;
                return true;
            }
            ctx = null;
            return false;
        }
    }
}
