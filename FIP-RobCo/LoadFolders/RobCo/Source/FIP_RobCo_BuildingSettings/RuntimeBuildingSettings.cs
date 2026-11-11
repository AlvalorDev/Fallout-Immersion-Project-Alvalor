using System;
using System.Reflection;
using Verse;

namespace FIP.RobCo.BuildingSettings;

[StaticConstructorOnStartup]
internal static class RuntimeBuildingSettings
{
    private static readonly string[] VanillaBossCallerDefNames =
    {
        "BurnoutMechlinkBooster",
        "MechbandDish"
    };

    static RuntimeBuildingSettings()
    {
        LongEventHandler.ExecuteWhenFinished(Apply);
    }

    private static void Apply()
    {
        bool hideVanillaBossCallers = ReadOnlyImmersiveMechanoidsSetting();

        foreach (string defName in VanillaBossCallerDefNames)
        {
            ThingDef building = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (building != null && hideVanillaBossCallers)
            {
                building.designationCategory = null;
            }
        }

        EnsureAssaultronDominatorRecipe();
    }

    private static void EnsureAssaultronDominatorRecipe()
    {
        ThingDef militaryPod = DefDatabase<ThingDef>.GetNamedSilentFail("LargeMechGestator");
        RecipeDef dominatorRecipe = DefDatabase<RecipeDef>.GetNamedSilentFail("RobCo_AssaultronDominator_Recipe");
        if (militaryPod == null || dominatorRecipe == null)
        {
            Log.Error("[FIP-RobCo] Could not attach the Assaultron Dominator recipe to the military RobCo pod.");
            return;
        }

        if (militaryPod.recipes == null)
        {
            militaryPod.recipes = new System.Collections.Generic.List<RecipeDef>();
        }

        if (!militaryPod.recipes.Contains(dominatorRecipe))
        {
            militaryPod.recipes.Add(dominatorRecipe);
            FieldInfo allRecipesCache = typeof(ThingDef).GetField("allRecipesCached", BindingFlags.Instance | BindingFlags.NonPublic);
            allRecipesCache?.SetValue(militaryPod, null);
        }
    }

    private static bool ReadOnlyImmersiveMechanoidsSetting()
    {
        try
        {
            Type robCoModType = Type.GetType("FIP.RobCo.RobCoMod, FIP_RobCo", throwOnError: false);
            FieldInfo settingsField = robCoModType?.GetField("Settings", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            object settings = settingsField?.GetValue(null);
            FieldInfo optionField = settings?.GetType().GetField("onlyImmersiveMechanoids", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (optionField?.GetValue(settings) is bool value)
            {
                return value;
            }
        }
        catch (Exception exception)
        {
            Log.Error("[FIP-RobCo] Could not read onlyImmersiveMechanoids for the vanilla boss-caller buildings: " + exception);
        }

        return true;
    }
}
