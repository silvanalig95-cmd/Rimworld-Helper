using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The parts the land's events ask their animal for (docs/content-B3-proposals.md, R1): a deer of the rut, an animal of
    /// the shore that hauls out by the fishing ground, a bird of the fields that pulls up the young crop, a bear that dens.
    /// </summary>
    public enum LandRole
    {
        Deer,
        Shore,
        FieldBird,
        Bear
    }

    /// <summary>What the role tests read of an animal: its names, its body, its size, what it eats and its ways (from its race in the game).</summary>
    public struct LandAnimal
    {
        public string defName, label, body;
        public float size;
        public bool predator, eatsPlants, eatsMeat, flies, water;

        /// <summary>A bird's body (the game's Bird and the mods' bird bodies).</summary>
        public bool Bird => (body ?? "").IndexOf("Bird", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// The land's animals by role (R1), and when the land's events may speak of them (R2): pure, so the tests can try every
    /// animal of the player's mods (docs/player-mods/races.tsv) against them. The game reads the land's own animals through
    /// WildLife.LandKind (Nature/WildBook.cs), by these tests, and falls back to the names here.
    /// </summary>
    public static class LandRolesMath
    {
        /// <summary>A deer of the rut by its name: a word of its name that is one of these or ends in one (wastedeer, gigantelope).</summary>
        public static readonly string[] DeerWords = { "deer", "elk", "moose", "caribou", "reindeer", "stag", "wapiti", "antelope" };

        /// <summary>An animal of the shore by its name, besides a seal's body (the game's Pinniped).</summary>
        public static readonly string[] ShoreWords = { "seal", "otter", "walrus" };

        public const float DeerMin = 0.6f, DeerMax = 2.8f;
        public const float ShoreMin = 0.3f, ShoreMax = 3f;
        /// <summary>A bird of the fields: no bigger than a goose, and one that flies unless it is small (a pheasant, a quail).</summary>
        public const float FieldBirdMax = 0.6f, FieldBirdWalks = 0.5f;
        public const float BearMin = 1.5f;

        /// <summary>The animal fits the role.</summary>
        public static bool Fits(LandAnimal a, LandRole role)
        {
            switch (role)
            {
                case LandRole.Deer:
                    // A grazer of a deer's size that hunts nothing (the Sanguine Deer hunts, and is left out).
                    return !a.predator && a.eatsPlants && !a.eatsMeat && !a.Bird && !a.water && a.size >= DeerMin && a.size <= DeerMax && Named(a, DeerWords);
                case LandRole.Shore:
                    // A seal, a sea lion, a walrus or an otter: goes to the water, takes fish, hunts nothing on land.
                    return a.water && !a.Bird && a.eatsMeat && !a.predator && a.size >= ShoreMin && a.size <= ShoreMax
                           && ((a.body ?? "").IndexOf("Pinniped", StringComparison.OrdinalIgnoreCase) >= 0 || Named(a, ShoreWords));
                case LandRole.FieldBird:
                    // A bird that eats from the fields and keeps away from the water: no heron, swan or duck, no emu.
                    return a.Bird && a.eatsPlants && !a.predator && !a.water && a.size <= FieldBirdMax && (a.flies || a.size <= FieldBirdWalks);
                case LandRole.Bear:
                    return a.predator && a.eatsMeat && a.size >= BearMin && Named(a, "bear");
            }
            return false;
        }

        /// <summary>A word of the animal's label or defName is one of <paramref name="words"/> or ends in one.</summary>
        public static bool Named(LandAnimal a, params string[] words)
        {
            foreach (var name in new[] { a.label, a.defName })
                foreach (var w in AnimalNatureMath.Words(name))
                    foreach (var x in words)
                        if (w.EndsWith(x, StringComparison.Ordinal))
                            return true;
            return false;
        }

        /// <summary>
        /// The names each event used before it read the land (kept as the fallback, in that order): the rut's elk, deer and
        /// caribou; at the sea the seal and the sea lion (the sea lion first one time in three), on a lake or river the otter;
        /// the crows and geese; and the bears, the polar bear first in the cold.
        /// </summary>
        public static string[] Fallback(LandRole role, bool cold, bool atSea, bool seaLionFirst)
        {
            switch (role)
            {
                case LandRole.Deer: return new[] { "Elk", "Deer", "Caribou" };
                case LandRole.Shore: return atSea ? seaLionFirst ? new[] { "SeaLion", "Seal" } : new[] { "Seal", "SeaLion" } : new[] { "Otter" };
                case LandRole.FieldBird: return new[] { "Crow", "Goose" };
                case LandRole.Bear: return cold ? new[] { "Bear_Polar", "Bear_Grizzly" } : new[] { "Bear_Grizzly", "AEXP_BlackBear" };
            }
            return new string[0];
        }

        /// <summary>The cold that makes the bears' fallback start with the polar bear (°C, outdoors).</summary>
        public const float BearsColdBelow = -10f;

        /// <summary>The sea lion is the fallback's first at the sea one time in this many.</summary>
        public const float SeaLionFirstChance = 0.35f;

        // ---------------- The words matched to the map (R2) ----------------

        /// <summary>The rut: at least this many of the deer it names on the map (the males that call and fight, and those they fight over).</summary>
        public const int RutMin = 2;

        /// <summary>The rut may speak of this kind: enough of it on the map now.</summary>
        public static bool RutFits(int onMap) => onMap >= RutMin;

        /// <summary>The ticks of a day: the first snow is not told again within one.</summary>
        public const int DayTicks = 60000;

        /// <summary>Snow on the ground, by the map's average depth (as the weather talk reads it, Immersion/WeatherTalk.cs).</summary>
        public const float SnowLying = 0.03f;

        /// <summary>Snow falling (the talk's own test: the weather's snow rate at least this, and at most 2 °C outdoors).</summary>
        public const float SnowFalling = 0.05f, SnowFallingMaxTemp = 2f;

        /// <summary>Days without snow before a snowy day for it to be a winter's first snow (as the weather talk and the record have it).</summary>
        public const int SnowGapDays = 10;

        /// <summary>Snow falling now, or lying on the ground.</summary>
        public static bool SnowOnMap(float snowRate, float outdoorTemp, float averageDepth) =>
            (snowRate >= SnowFalling && outdoorTemp <= SnowFallingMaxTemp) || averageDepth >= SnowLying;

        /// <summary>
        /// The winter's first snow is new: one of the last two days counted (today last) was snowy, and none of the
        /// <see cref="SnowGapDays"/> days counted before them (fewer counted, as in a colony's first fall, count as without).
        /// </summary>
        public static bool FirstSnowNew(IList<bool> snowyDays)
        {
            if (snowyDays == null || snowyDays.Count == 0) return false;
            int n = snowyDays.Count;
            bool recent = snowyDays[n - 1] || n >= 2 && snowyDays[n - 2];
            if (!recent) return false;
            for (int i = n - 3; i >= 0 && i >= n - 2 - SnowGapDays; i--)
                if (snowyDays[i]) return false;
            return true;
        }

        /// <summary>
        /// The first snow's event may come: snow on the map, the winter's first snow new, the calendar's first-snow day not
        /// waiting to come round, and neither it nor the weather talk told the first snow within the day (<paramref name="toldAt"/>,
        /// below 0 for never).
        /// </summary>
        public static bool FirstSnowMayTell(bool onMap, bool firstNew, int toldAt, int now, bool calendarDue) =>
            onMap && firstNew && !calendarDue && (toldAt < 0 || now - toldAt > DayTicks);

        /// <summary>The birds' event comes within this many days of the wild's flock coming back in spring (Nature/WildMigrations.cs).</summary>
        public const int BirdsBackDays = 3;

        /// <summary>The chance the birds' event comes the moment the flock arrives, at the good events' setting (the rest of the days, by the draw).</summary>
        public const float BirdsOnArrival = 0.5f;

        /// <summary>The birds' event may come: the flock came back within <see cref="BirdsBackDays"/>, and some of it is still on the map.</summary>
        public static bool BirdsBack(int backTick, int now, int onMap) =>
            backTick >= 0 && now >= backTick && now - backTick <= BirdsBackDays * DayTicks && onMap > 0;
    }
}
