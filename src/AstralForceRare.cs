using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ModsPatch
{
    // Astral 1.0.0 ResourceBalance45.ReadLiveForceRare looks up GS2MainSettings.ForceRare with AccessTools.Field first.
    // It is a property, so HarmonyX logs "Could not find field" on every read (thousands per session) before the
    // property fallback returns the right value. Same result here, read without the failing lookup.
    public static class AstralForceRare
    {
        static Harmony hooks;
        static FieldInfo configField;  // Astral's own handle to GS2.Config, set in its Install
        static Type lastType;
        static PropertyInfo property;
        static FieldInfo field;

        internal static void Attach()
        {
            if (!Chainloader.PluginInfos.TryGetValue(AstralVoidTech.Astral, out var astral)) return;
            var h = new Harmony(Plugin.Guid + ".AstralForceRare");
            try
            {
                Install(h, astral.Instance.GetType().Assembly);
                hooks = h;
            }
            catch (Exception e)
            {
                h.UnpatchSelf();
                Plugin.Log.LogWarning("Astral ForceRare fix skipped: " + e);
            }
        }

        public static void Install(Harmony h, Assembly astral)
        {
            var type = astral.GetType("ModJoseGenesisTest.ResourceBalance45", true);
            configField = type.GetField("ConfigField", AccessTools.all) ?? throw new MissingFieldException(type.FullName, "ConfigField");
            var read = type.GetMethod("ReadLiveForceRare", AccessTools.all) ?? throw new MissingMethodException(type.FullName, "ReadLiveForceRare");
            h.Patch(read, prefix: new HarmonyMethod(typeof(AstralForceRare), nameof(Read)));
        }

        static bool Read(ref bool __result)
        {
            var config = (configField.GetValue(null) as FieldInfo)?.GetValue(null);
            __result = config != null && Value(config);
            return false;
        }

        static bool Value(object config)
        {
            var t = config.GetType();
            if (t != lastType)
            {
                lastType = t;
                field = t.GetField("ForceRare", AccessTools.all);
                property = t.GetProperty("ForceRare", AccessTools.all);
                if (field?.FieldType != typeof(bool)) field = null;
                if (property?.PropertyType != typeof(bool)) property = null;
            }
            if (field != null) return (bool)field.GetValue(config);
            return property != null && (bool)property.GetValue(config, null);
        }

        internal static void Detach() { hooks?.UnpatchSelf(); hooks = null; }
    }
}
