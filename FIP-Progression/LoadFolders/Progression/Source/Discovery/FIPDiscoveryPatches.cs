using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Profile;

namespace FIP.Progression.Discovery
{
    [HarmonyPatch(typeof(Selector), nameof(Selector.Select))]
    public static class FIPDiscovery_Selector_Select_Patch
    {
        public static void Postfix(Selector __instance, object obj)
        {
            if (obj is Thing thing && __instance.SingleSelectedThing == thing && FIPDiscoveryTracker.TryDiscover(thing, true))
            {
                __instance.ClearSelection();
                FIPDiscoveryQueue.TryShowNext();
            }
        }
    }

    [HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
    public static class FIPDiscovery_Frame_CompleteConstruction_Patch
    {
        public struct PatchState { public Map map; public IntVec3 position; }

        public static void Prefix(Frame __instance, out PatchState __state)
        {
            __state = new PatchState { map = __instance.Map, position = __instance.Position };
        }

        public static void Postfix(Frame __instance, PatchState __state)
        {
            if (__instance.def.entityDefToBuild is not ThingDef buildDef || __state.map == null) return;
            Thing thing = __state.map.thingGrid.ThingAt(__state.position, buildDef);
            if (thing != null && FIPDiscoveryTracker.TryDiscover(thing)) FIPDiscoveryQueue.TryShowNext();
        }
    }

    [HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
    public static class FIPDiscovery_GenRecipe_MakeRecipeProducts_Patch
    {
        public static IEnumerable<Thing> Postfix(IEnumerable<Thing> __result)
        {
            foreach (Thing product in __result)
            {
                FIPDiscoveryTracker.DiscoverCraftedProduct(product);
                yield return product;
            }
        }
    }

    [HarmonyPatch(typeof(QuestManager), nameof(QuestManager.Notify_PlantHarvested))]
    public static class FIPDiscovery_QuestManager_Notify_PlantHarvested_Patch
    {
        public static void Postfix(Pawn worker, Thing harvested)
        {
            if (worker?.Faction == Faction.OfPlayer) FIPDiscoveryTracker.DiscoverHarvestedThing(harvested);
        }
    }

    [HarmonyPatch(typeof(Tradeable), nameof(Tradeable.ResolveTrade))]
    public static class FIPDiscovery_Tradeable_ResolveTrade_Patch
    {
        public static void Prefix(Tradeable __instance) => FIPDiscoveryTracker.DiscoverBoughtItems(__instance);
    }

    [HarmonyPatch(typeof(Tradeable_Pawn), nameof(Tradeable_Pawn.ResolveTrade))]
    public static class FIPDiscovery_TradeablePawn_ResolveTrade_Patch
    {
        public static void Prefix(Tradeable_Pawn __instance) => FIPDiscoveryTracker.DiscoverBoughtItems(__instance);
    }

    [HarmonyPatch(typeof(ScenPart_PlayerPawnsArriveMethod), "DoDropPods")]
    public static class FIPDiscovery_ScenarioDropPods_Patch
    {
        public static void Postfix(Map map, List<Thing> startingItems) => FIPDiscoveryTracker.MarkStartingThingsDiscovered(startingItems);
    }

    [HarmonyPatch(typeof(ScenPart_PlayerPawnsArriveMethod), "DoGravship")]
    public static class FIPDiscovery_ScenarioGravship_Patch
    {
        public static void Postfix(Map map, List<Thing> startingItems) => FIPDiscoveryTracker.MarkStartingThingsDiscovered(startingItems);
    }

    [HarmonyPatch(typeof(World), nameof(World.ExposeData))]
    public static class FIPDiscovery_World_ExposeData_Patch
    {
        public static void Postfix() => FIPDiscoveryTracker.ExposeData();
    }

    [HarmonyPatch(typeof(MemoryUtility), nameof(MemoryUtility.ClearAllMapsAndWorld))]
    public static class FIPDiscovery_MemoryUtility_Clear_Patch
    {
        public static void Prefix() => FIPDiscoveryTracker.Reset();
    }
}