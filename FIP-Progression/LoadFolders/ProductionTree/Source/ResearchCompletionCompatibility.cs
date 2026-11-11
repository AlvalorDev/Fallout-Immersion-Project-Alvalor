using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using System;
using System.Runtime.Serialization;
using System.Linq;
using UnityEngine;
using Verse;
using System.Xml;
using System.Globalization;

namespace FEP.MiniMod.TechTree.V1
{
    // Consolidating projects must not leave missing research references or duplicate
    // dictionary keys in an existing save. Only the in-memory XML is migrated.
    [HarmonyPatch(typeof(ResearchManager), "ExposeData")]
    internal static class ConsolidatedResearchSave
    {
        internal static string Alias(string id)
        {
            string result;
            return id != null && ProductionTreeBuilder.ResearchAliases.TryGetValue(id, out result) && DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id) == null ? result : id;
        }
        private static void Prefix()
        {
            if (Scribe.mode == LoadSaveMode.LoadingVars) Migrate(Scribe.loader.curXmlParent);
        }
        internal static void Migrate(XmlNode root)
        {
            var current = root?["currentProj"];
            if (current != null) current.InnerText = Alias(current.InnerText);
            foreach (string name in new[] { "progress", "techprints" })
            {
                var keys = root?[name]?["keys"]; var values = root?[name]?["values"];
                if (keys == null || values == null || keys.ChildNodes.Count != values.ChildNodes.Count) continue;
                var seen = new Dictionary<string, int>();
                var keyNodes = keys.ChildNodes.Cast<XmlNode>().ToList(); var valueNodes = values.ChildNodes.Cast<XmlNode>().ToList();
                for (int i = 0; i < keyNodes.Count; i++)
                {
                    string id = Alias(keyNodes[i].InnerText); keyNodes[i].InnerText = id;
                    int first;
                    if (!seen.TryGetValue(id, out first)) { seen[id] = i; continue; }
                    float left, right;
                    if (!float.TryParse(valueNodes[first].InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out left) || !float.TryParse(valueNodes[i].InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out right)) continue;
                    float cap = name == "progress" ? (DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id)?.baseCost ?? float.MaxValue) : float.MaxValue;
                    valueNodes[first].InnerText = Math.Min(cap, left + right).ToString(CultureInfo.InvariantCulture);
                    keys.RemoveChild(keyNodes[i]); values.RemoveChild(valueNodes[i]);
                }
            }
        }
    }
    [HarmonyPatch(typeof(BackCompatibility), "BackCompatibleDefName")]
    internal static class ConsolidatedResearchNames
    {
        private static void Postfix(Type defType, ref string __result)
        {
            if (defType == typeof(ResearchProjectDef)) __result = ConsolidatedResearchSave.Alias(__result);
        }
    }
    // Utility bills (smelting/shredding/destruction) can have dynamic or no static products.
    // Show the real recipe itself rather than presenting its project as an empty technology.
    [HarmonyPatch(typeof(ResearchProjectDef), "UnlockedDefs", MethodType.Getter)]
    internal static class UtilityRecipeUnlocks
    {
        private static void Postfix(ResearchProjectDef __instance, ref List<Def> __result)
        {
            foreach (var plant in DefDatabase<ThingDef>.AllDefs)
                if (plant.plant != null && plant.plant.Sowable && (plant.plant.sowResearchPrerequisites?.Contains(__instance) ?? false) && !__result.Contains(plant)) __result.Add(plant);
            foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
                if (recipe.products.NullOrEmpty() && (recipe.researchPrerequisite == __instance || (recipe.researchPrerequisites?.Contains(__instance) ?? false)) && !__result.Contains(recipe)) __result.Add(recipe);
        }
    }
    // Fishing and other custom mechanics have text unlocks but no item carousel.
    // Triumphant Research assumes that its list always contains a first item.
    [HarmonyPatch]
    internal static class EmptyResearchCompletion
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var type = AccessTools.TypeByName("TriumphantResearch.Window_ResearchComplete");
            var method = type == null ? null : AccessTools.Method(type, "DoWindowContents");
            if (method != null) yield return method;
        }
        internal static string CompletionText(ResearchProjectDef project)
        {
            var parts = new List<string> { project.description ?? "" };
            parts.AddRange((project.customUnlockTexts ?? new List<string>()).Select(x => x.Translate().ToString()));
            if (parts.All(string.IsNullOrWhiteSpace)) parts.Add("Research completed. This project advances a game mechanic rather than unlocking a craftable item.");
            return string.Join("\n\n", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
        private static bool Prefix(Window __instance, Rect inRect, List<Def> ___unlockedDefs, ResearchProjectDef ___project, ref Vector2 ___descriptionScrollable)
        {
            if (___unlockedDefs != null && ___unlockedDefs.Count > 0) return true;
            var oldFont = Text.Font;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x + 16f, inRect.y + 12f, inRect.width - 48f, 50f), ___project.LabelCap);
            Text.Font = GameFont.Small;
            Widgets.LabelScrollable(new Rect(inRect.x + 16f, inRect.y + 80f, inRect.width - 32f, inRect.height - 150f), CompletionText(___project), ref ___descriptionScrollable);
            if (Widgets.ButtonText(new Rect(inRect.xMax - 130f, inRect.yMax - 45f, 110f, 35f), "CloseButton".Translate())) __instance.Close();
            Text.Font = oldFont;
            return false;
        }
    }
    [HarmonyPatch]
    internal static class ResearchCompletionCompatibility
    {
        internal static void Validate()
        {
            var migration = new XmlDocument();
            migration.LoadXml("<research><currentProj>FIP_Production_CookMealFine_Meat</currentProj><progress><keys><li>FIP_Production_CookMealFine_Meat</li><li>FIP_Production_CookMealFine_Veg</li><li>FIP_Production_CookMealFine</li></keys><values><li>300</li><li>300</li><li>300</li></values></progress></research>");
            ConsolidatedResearchSave.Migrate(migration.DocumentElement);
            if (migration.DocumentElement["currentProj"].InnerText != "FIP_Production_CookMealFine" || migration.DocumentElement["progress"]["keys"].ChildNodes.Count != 1 || migration.DocumentElement["progress"]["values"].FirstChild.InnerText != "600") throw new InvalidOperationException("Consolidated research save migration failed");
            Log.Message("[FIP Production Tree] Consolidated research save migration test passed (merged keys, retained points, current project).");
            var window = AccessTools.TypeByName("TriumphantResearch.Window_ResearchComplete");
            if (window == null) return;
            var method = AccessTools.Method(window, "GetCategoryPath");
            var instance = FormatterServices.GetUninitializedObject(window);
            int checkedTypes = 0;
            foreach (var name in new[] { "BetterArchitect.NestedCategoryExtension", "VanillaGravshipExpanded.NestedCategoryExtension" })
            {
                var type = AccessTools.TypeByName(name);
                if (type == null) continue;
                var extension = (DefModExtension)Activator.CreateInstance(type);
                var parent = new DesignationCategoryDef { defName = "FIP_AuditParent", label = "Parent" };
                var child = new DesignationCategoryDef { defName = "FIP_AuditChild", label = "Child", modExtensions = new List<DefModExtension> { extension } };
                AccessTools.Field(type, "parentCategory").SetValue(extension, parent);
                var path = method.Invoke(instance, new object[] { child }) as string;
                if (path != "Parent > Child") throw new InvalidOperationException("Category path compatibility failed for " + name + ": " + path);
                checkedTypes++;
            }
            Log.Message("[FIP Production Tree] Research completion category test passed for " + checkedTypes + " extension types.");
            var contentMethod = AccessTools.Method(window, "DoWindowContents");
            if (!(Harmony.GetPatchInfo(contentMethod)?.Prefixes.Any(x => x.PatchMethod.DeclaringType == typeof(EmptyResearchCompletion)) ?? false)) throw new InvalidOperationException("Empty completion window guard is not installed");
            foreach (var id in new[] { "Fishing", "VCE_BellPepper", "FCP_Plant_Tato", "Plant_Rose" })
            {
                var plant = DefDatabase<ThingDef>.GetNamedSilentFail(id);
                if (plant?.plant != null && plant.plant.Sowable)
                    foreach (var project in plant.plant.sowResearchPrerequisites)
                        if (!ResearchPrerequisitesUtility.UnlockedDefsGroupedByPrerequisites(project).Any(x => x.Second.Contains(plant))) throw new InvalidOperationException("Plant absent from grouped research display: " + id);
                var research = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id);
                if (research != null && string.IsNullOrWhiteSpace(EmptyResearchCompletion.CompletionText(research))) throw new InvalidOperationException("Empty mechanic completion text: " + id);
            }
            Log.Message("[FIP Production Tree] Empty mechanic completion guard and grouped cultivation display tests passed.");
        }
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var type = AccessTools.TypeByName("TriumphantResearch.Window_ResearchComplete");
            var method = type == null ? null : AccessTools.Method(type, "GetCategoryPath");
            if (method != null) yield return method;
        }

        private static bool Prefix(DesignationCategoryDef category, ref string __result)
        {
            var labels = new List<string>();
            var seen = new HashSet<DesignationCategoryDef>();
            while (category != null && seen.Add(category))
            {
                labels.Insert(0, category.label ?? category.defName);
                DesignationCategoryDef parent = null;
                foreach (var extension in category.modExtensions ?? new List<DefModExtension>())
                {
                    if (extension == null || extension.GetType().Name != "NestedCategoryExtension") continue;
                    // Resolve against the actual extension type; BetterArchitect and VGE both
                    // define an unrelated class with this name.
                    parent = AccessTools.Field(extension.GetType(), "parentCategory")?.GetValue(extension) as DesignationCategoryDef;
                    if (parent != null) break;
                }
                category = parent;
            }
            __result = string.Join(" > ", labels);
            return false;
        }
    }
}
