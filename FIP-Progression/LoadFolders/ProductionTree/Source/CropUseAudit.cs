using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace FEP.MiniMod.TechTree.V1
{
    // Read resolved ingredient filters, rather than guessing usage from labels or food categories.
    internal static class CropUseAudit
    {
        private static string Row(params object[] cells) => string.Join("\t", cells.Select(x => (x?.ToString() ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')));
        internal static void Export()
        {
            var inputs = new List<string> { "Recipe\tRecipeLabel\tSource\tIngredientIndex\tInput\tInputLabel\tMatch\tAlternatives\tStations" };
            var outputs = new List<string> { "Recipe\tOutput\tOutputLabel\tCount" };
            var traits = new List<string> { "DefName\tLabel\tSource\tDescription\tIsPlant\tIsStuff\tIsDrug\tIsMedicine\tCategories\tComps\tStats\tPlantMechanics" };
            var things = DefDatabase<ThingDef>.AllDefs.ToList();
            var stations = new Dictionary<RecipeDef, List<string>>();
            foreach (var thing in things.Where(x => x.category == ThingCategory.Building && x.BuildableByPlayer && !(x.building?.neverBuildable ?? false)))
                foreach (var recipe in thing.AllRecipes ?? Enumerable.Empty<RecipeDef>())
                { if (!stations.ContainsKey(recipe)) stations[recipe] = new List<string>(); stations[recipe].Add(thing.defName + " (" + thing.label + ")"); }
            foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
            {
                // Packing seeds is not evidence of a separate culinary or industrial use.
                if (recipe.ProducedThingDef?.GetCompProperties<ProgressionAgriculture.CompProperties_UnlockCrop>() != null) continue;
                List<string> users; stations.TryGetValue(recipe, out users);
                int index = 0;
                foreach (var ingredient in recipe.ingredients ?? new List<IngredientCount>())
                {
                    var named = AccessTools.Field(typeof(ThingFilter), "thingDefs")?.GetValue(ingredient.filter) as IEnumerable<ThingDef>;
                    var explicitDefs = new HashSet<ThingDef>(named ?? Enumerable.Empty<ThingDef>());
                    var allowed = ingredient.filter.AllowedThingDefs.Where(x => recipe.fixedIngredientFilter == null || recipe.fixedIngredientFilter.Allows(x)).ToList();
                    foreach (var input in allowed)
                        inputs.Add(Row(recipe.defName, recipe.label, recipe.modContentPack?.PackageId, index, input.defName, input.label,
                            allowed.Count == 1 ? "Exact" : explicitDefs.Contains(input) ? "Named alternative" : "Generic category", allowed.Count, string.Join("; ", users ?? new List<string>())));
                    index++;
                }
                foreach (var product in recipe.products ?? new List<ThingDefCountClass>()) outputs.Add(Row(recipe.defName, product.thingDef.defName, product.thingDef.label, product.count));
            }
            foreach (var thing in things)
            {
                string mechanics = thing.plant == null ? "" : string.Join("; ", thing.plant.GetType().GetFields().Where(f => f.FieldType.IsPrimitive || f.FieldType.IsEnum).Select(f => f.Name + "=" + f.GetValue(thing.plant)));
                traits.Add(Row(thing.defName, thing.label, thing.modContentPack?.PackageId, thing.description, thing.plant != null, thing.IsStuff, thing.IsDrug, thing.IsMedicine,
                    string.Join(";", thing.thingCategories?.Select(x => x.defName) ?? Enumerable.Empty<string>()), string.Join(";", thing.comps?.Select(x => x.compClass?.FullName) ?? Enumerable.Empty<string>()),
                    string.Join(";", thing.statBases?.Select(x => x.stat.defName + "=" + x.value) ?? Enumerable.Empty<string>()), mechanics));
            }
            var costs = new List<string> { "Product\tProductLabel\tSource\tInput\tInputLabel\tCount" };
            foreach (var thing in things)
                foreach (var cost in thing.costList ?? new List<ThingDefCountClass>()) costs.Add(Row(thing.defName, thing.label, thing.modContentPack?.PackageId, cost.thingDef.defName, cost.thingDef.label, cost.count));
            string folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir, "Documentation", "ProductionAudit");
            File.WriteAllLines(Path.Combine(folder, "CropRecipeInputs.tsv"), inputs);
            File.WriteAllLines(Path.Combine(folder, "CropRecipeOutputs.tsv"), outputs);
            File.WriteAllLines(Path.Combine(folder, "CropThingTraits.tsv"), traits);
            File.WriteAllLines(Path.Combine(folder, "CropConstructionInputs.tsv"), costs);
            Log.Message("[FIP Crop Uses] Exported resolved ingredient filters, production chains and plant mechanics.");
        }
    }
}
