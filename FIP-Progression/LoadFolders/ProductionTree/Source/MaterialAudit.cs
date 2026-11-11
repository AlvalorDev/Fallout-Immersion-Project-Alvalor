using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;
namespace FEP.MiniMod.TechTree.V1
{
    internal static class MaterialAudit
    {
        private static string Clean(string s) => (s ?? "").Replace('\t',' ').Replace('\r',' ').Replace('\n',' ');
        internal static void Export()
        {
            var uses = new Dictionary<ThingDef, HashSet<string>>();
            Action<ThingDef,string> add = (d, use) => { if (d == null || d.category != ThingCategory.Item) return; if (!uses.ContainsKey(d)) uses[d] = new HashSet<string>(); uses[d].Add(use); };
            var things = DefDatabase<ThingDef>.AllDefs.ToList();
            var gear = things.Where(x => x.IsApparel || x.IsWeapon).ToList();
            foreach (var d in gear)
            {
                foreach (var cost in d.costList ?? new List<ThingDefCountClass>()) add(cost.thingDef, d.defName);
                if (d.stuffCategories != null) foreach (var stuff in things.Where(x => x.IsStuff && x.stuffProps.categories.Any(d.stuffCategories.Contains))) add(stuff, d.defName);
            }
            foreach (var r in DefDatabase<RecipeDef>.AllDefs.Where(x => x.products?.Any(p => p.thingDef.IsApparel || p.thingDef.IsWeapon) ?? false))
                foreach (var ingredient in r.ingredients ?? new List<IngredientCount>()) foreach (var d in ingredient.filter.AllowedThingDefs) add(d, r.defName);
            var rows = new List<string> { "DefName\tCurrentEnglish\tSource\tDescription\tKind\tAcquisition\tUseCount\tExamples" };
            foreach (var pair in uses.OrderBy(x => x.Key.defName))
            {
                var d = pair.Key;
                var sources = new List<string>();
                sources.AddRange(things.Where(x => x.plant?.harvestedThingDef == d).Select(x => "Harvest: " + x.defName));
                sources.AddRange(things.Where(x => x.building?.mineableThing == d).Select(x => "Mine: " + x.defName));
                sources.AddRange(DefDatabase<RecipeDef>.AllDefs.Where(x => x.products?.Any(p => p.thingDef == d) ?? false).Select(x => "Recipe: " + x.defName));
                if (d.tradeability != Tradeability.None) sources.Add("Potential trade: " + d.tradeability + " (stock depends on trader)");
                string kind = d.IsStuff ? "Stuff" : d.IsApparel || d.IsWeapon ? "Existing equipment input" : "Fixed material/component";
                rows.Add(string.Join("\t", new[] { d.defName, d.label, d.modContentPack?.PackageId, d.description, kind, string.Join("; ",sources), pair.Value.Count.ToString(), string.Join("; ",pair.Value.OrderBy(x=>x).Take(5)) }.Select(Clean)));
            }
            string folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir,"Documentation","ProductionAudit"); Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder,"GearMaterials.tsv"),rows);
            var texts = new List<string> { "Type\tKey\tText" };
            Action<string,string,string> capture = (type,key,value) => { if (!string.IsNullOrEmpty(value) && System.Text.RegularExpressions.Regex.IsMatch(value,@"\b(plasteel|saturnite|gravlite|vacstone|airframe panels?)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)) texts.Add(type + "\t" + key + "\t" + Clean(value)); };
            foreach (var type in GenDefDatabase.AllDefTypesWithDatabases())
                foreach (var d in GenDefDatabase.GetAllDefsInDatabaseForDef(type))
                {
                    string source = d.modContentPack?.PackageId ?? "";
                    if (source == "fip.bigmt" || source == "fip.sunset" || source == "fip.dunwich") continue;
                    string typeName = type.Namespace == "Verse" || type.Namespace == "RimWorld" ? type.Name : type.FullName;
                    capture(typeName,d.defName + ".label",d.label); capture(typeName,d.defName + ".description",d.description);
                    foreach (string fieldName in new[] { "discoveredLetterText", "questDescriptionRules", "questNameRules", "rulePack" })
                    {
                        var value = HarmonyLib.AccessTools.Field(d.GetType(),fieldName)?.GetValue(d);
                        if (value is string s) capture(typeName,d.defName + "." + fieldName,s);
                        else if (value != null && HarmonyLib.AccessTools.Field(value.GetType(),"rulesStrings")?.GetValue(value) is List<string> rules)
                            for (int i=0;i<rules.Count;i++) capture(typeName,d.defName + "." + fieldName + ".rulesStrings." + i,rules[i]);
                    }
                }
            File.WriteAllLines(Path.Combine(folder,"MaterialTextCandidates.tsv"),texts);
            Log.Message("[FIP Material Audit] " + gear.Count + " weapon/apparel definitions; " + uses.Count + " distinct inputs.");
        }
    }
}
