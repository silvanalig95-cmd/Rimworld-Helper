using System;
using System.Reflection;
using HarmonyLib;

namespace ColonyCouncil
{
    /// <summary>
    /// Another mod's members read by name, never ambiguously: from the type asked of down to the nearest base that declares
    /// the name (Harmony's lookup). Type.GetProperty(name, flags) throws AmbiguousMatchException when a mod's class declares
    /// a member again over its base's, and one such throw turned Colony Manager's whole bridge off in the player's game (the
    /// log of 23 November 2026; docs/review-integrations.md). A member that can't be found is null, and only it is left out.
    /// </summary>
    public static class ModMembers
    {
        /// <summary>The instance property of this name (no indexer), or null.</summary>
        public static PropertyInfo Prop(Type t, string name)
        {
            try
            {
                var p = t == null ? null : AccessTools.Property(t, name);
                return p != null && p.GetIndexParameters().Length == 0 && !(p.GetGetMethod(true)?.IsStatic ?? true) ? p : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The instance field of this name, or null.</summary>
        public static FieldInfo Field(Type t, string name)
        {
            try
            {
                var f = t == null ? null : AccessTools.Field(t, name);
                return f != null && !f.IsStatic ? f : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
