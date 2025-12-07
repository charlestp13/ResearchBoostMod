using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Managers;
using UI.Views;
using Enums;
using System;
using System.Reflection;

namespace ResearchBoostMod
{
    [BepInPlugin(PluginInfo.GUID, PluginInfo.NAME, PluginInfo.VERSION)]
    public class ResearchBoostPlugin : BaseUnityPlugin
    {
        internal static ConfigEntry<int> DepartmentsBonusPercent { get; private set; }
        internal static ConfigEntry<int> HeadquartersBonusPercent { get; private set; }

        private const float MaxSpeedup = 1f;

        private void Awake()
        {
            DepartmentsBonusPercent = Config.Bind(
                section: "General",
                key: "DepartmentsBonusPercent",
                defaultValue: 50,
                new ConfigDescription(
                    "Research speed bonus percentage for departments (Production, Writing, etc.).",
                    new AcceptableValueRange<int>(0, 100)
                )
            );

            HeadquartersBonusPercent = Config.Bind(
                section: "General",
                key: "HeadquartersBonusPercent",
                defaultValue: 50,
                new ConfigDescription(
                    "Research speed bonus percentage for headquarters (executive research).",
                    new AcceptableValueRange<int>(0, 100)
                )
            );

            Harmony.CreateAndPatchAll(typeof(DepartmentsResearchPatch));
            Harmony.CreateAndPatchAll(typeof(HeadquartersResearchPatch));

            Logger.LogInfo($"{PluginInfo.NAME} v{PluginInfo.VERSION} loaded! Departments: {DepartmentsBonusPercent.Value}%, Headquarters: {HeadquartersBonusPercent.Value}%");
        }

        internal static float ClampSpeedup(float value) => Math.Min(value, MaxSpeedup);
    }

    internal static class PluginInfo
    {
        public const string GUID = "ZZ.researchboost";
        public const string NAME = "Research Boost";
        public const string VERSION = "1.0.0";
    }

    [HarmonyPatch(typeof(StudioManager), nameof(StudioManager.GetTimeBonusFactorForDomenion))]
    internal static class DepartmentsResearchPatch
    {
        private static void Postfix(ref float __result)
        {
            __result += ResearchBoostPlugin.DepartmentsBonusPercent.Value / 100f;
            __result = ResearchBoostPlugin.ClampSpeedup(__result);
        }
    }

    [HarmonyPatch(typeof(PerksView), "GetTotalSpeedup")]
    internal static class HeadquartersResearchPatch
    {
        private static readonly FieldInfo CurrentDomainField =
            typeof(PerksView).GetField("currentDomain", BindingFlags.NonPublic | BindingFlags.Instance);

        private static void Postfix(object __instance, ref float __result)
        {
            if (CurrentDomainField == null) return;

            var domain = (DomainTypes)CurrentDomainField.GetValue(__instance);
            if (domain == DomainTypes.MAINBUILDING)
            {
                __result += ResearchBoostPlugin.HeadquartersBonusPercent.Value / 100f;
                __result = ResearchBoostPlugin.ClampSpeedup(__result);
            }
        }
    }
}