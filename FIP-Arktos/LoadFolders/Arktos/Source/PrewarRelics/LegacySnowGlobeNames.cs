using System;
using HarmonyLib;
using Verse;
namespace FIP.PrewarRelics;
[HarmonyPatch(typeof(BackCompatibility),nameof(BackCompatibility.BackCompatibleDefName))]
public static class LegacySnowGlobeNames
{
    static void Postfix(Type defType,string defName,bool forDefInjections,ref string __result)
    {
        if(forDefInjections || defType!=typeof(ThingDef))return;
        if(defName=="FIP_SnowGlobeOne" || defName=="FIP_TestSnowGlobe01")__result="FIP_SnowGlobe_Goodsprings";
        else if(defName=="FIP_SnowGlobeTwo" || defName=="FIP_TestSnowGlobe02")__result="FIP_SnowGlobe_HooverDam";
    }
}
