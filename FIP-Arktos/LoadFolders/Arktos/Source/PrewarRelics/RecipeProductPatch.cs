using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Verse;
namespace FIP.PrewarRelics;
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class RecipeProductPatch
{
    [HarmonyPostfix]
    public static void Products(RecipeDef recipeDef, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        bool cutting = recipeDef.defName == "FIP_MakeConcreteFromRubble" || recipeDef.defName == "FIP_SearchPileOfRubble"
            || (recipeDef.specialProducts?.Contains(SpecialProductType.StoneBlocks) ?? false);
        if (!cutting || ingredients == null || !ingredients.Any(x => x.def.defName == "FIP_PileOfRubble")) return;
        __result = Make(ingredients, recipeDef.defName == "FIP_SearchPileOfRubble");
    }
    private static IEnumerable<Thing> Make(List<Thing> ingredients, bool search)
    {
        foreach (var item in ingredients)
            if (item.def.defName == "FIP_PileOfRubble")
                for (int i=0; i<item.stackCount; i++) foreach (var product in RubbleLoot.Generate(search)) yield return product;
            else foreach (var product in item.StoneBlockProducts(null, 1f)) yield return product;
    }
}

