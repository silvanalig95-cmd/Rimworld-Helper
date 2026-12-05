using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// Which painted versions of a picture are used, as the settings "Painted expressions used" and "Painted conditions used"
    /// have them (the player, 5 December 2026: "painted expressions blink, frown and pain, painted conditions none"). One
    /// switched off counts as not painted wherever a version is chosen: the large portrait's face
    /// (<see cref="FaceEngine"/>), the painted condition in place of the picture (<see cref="PortraitEffects.PaintedFor"/>,
    /// <see cref="PortraitSources.Shown"/>; the drawn effects show what they go through instead), and the variants the game
    /// asks for (<see cref="PortraitVariants"/>). Read from the settings again only when they change.
    /// </summary>
    public static class PortraitPainted
    {
        private sealed class Read
        {
            public string from;
            public HashSet<string> used;
        }

        private static Read faces, conditions;

        /// <summary>The painted expressions used (blink, frown and pain unless the settings say otherwise). Shared: not to be changed.</summary>
        public static ICollection<string> Faces
        {
            get
            {
                string off = ColonyCouncilMod.Settings?.portraitPaintedFacesOff ?? PortraitLifeMath.FacesOffByDefault;
                var r = faces;
                if (r == null || r.from != off) faces = r = new Read { from = off, used = PortraitLifeMath.FacesUsed(SettingsWordsMath.Words(off)) };
                return r.used;
            }
        }

        /// <summary>The painted conditions used (none unless the settings say otherwise). Shared: not to be changed.</summary>
        public static ICollection<string> Conditions
        {
            get
            {
                string on = ColonyCouncilMod.Settings?.portraitPaintedConditionsOn ?? PortraitLifeMath.ConditionsOnByDefault;
                var r = conditions;
                if (r == null || r.from != on) conditions = r = new Read { from = on, used = PortraitLifeMath.ConditionsUsed(SettingsWordsMath.Words(on)) };
                return r.used;
            }
        }
    }
}
