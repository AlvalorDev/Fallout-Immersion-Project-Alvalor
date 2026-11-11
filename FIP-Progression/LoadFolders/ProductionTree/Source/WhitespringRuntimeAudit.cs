using HarmonyLib;
using RimWorld;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;
namespace FEP.MiniMod.TechTree.V1
{
    internal static class WhitespringRuntimeAudit
    {
        private static string Value(object obj, string field)
        {
            var value = AccessTools.Field(obj.GetType(), field)?.GetValue(obj);
            if (value is Def d) return d.defName;
            if (value is string s) return s;
            if (value is IEnumerable list) return string.Join(";", list.Cast<object>().Select(x => x is Def def ? def.defName : x?.ToString()));
            return value?.ToString() ?? "";
        }
        internal static void Export()
        {
            var lines = new List<string>();
            foreach (var f in DefDatabase<FactionDef>.AllDefs.Where(x => x.defName == "Empire" || (x.defName + " " + x.label).ToLowerInvariant().Contains("enclave") || (x.defName + " " + x.label).ToLowerInvariant().Contains("brotherhood") || x.defName.Contains("Safehaven")))
                lines.Add("FACTION " + f.defName + " | " + f.label + " | " + f.description + " | permanentEnemy=" + Value(f,"permanentEnemy") + " | hidden=" + Value(f,"hidden") + " | mustStartOneEnemy=" + Value(f,"mustStartOneEnemy") + " | tech=" + Value(f,"techLevel"));
            foreach (var p in DefDatabase<PawnKindDef>.AllDefs.Where(x => x.defName.Contains("Empire") || x.defName.StartsWith("VFED") || x.defName.StartsWith("VFEE") || x.defName.Contains("Enclave")))
            {
                lines.Add("PAWN " + p.defName + " | " + p.label + " | faction=" + Value(p,"defaultFactionType") + " | apparel=" + Value(p,"apparelTags") + " | required=" + Value(p,"apparelRequired") + " | budget=" + Value(p,"apparelMoney") + " | weapons=" + Value(p,"weaponTags"));
                if (AccessTools.Field(p.GetType(),"apparelTags")?.GetValue(p) is IEnumerable tags)
                    foreach (string tag in tags)
                    {
                        var pool = DefDatabase<ThingDef>.AllDefs.Where(x => x.apparel?.tags?.Contains(tag) ?? false).ToList();
                        lines.Add("POOL " + p.defName + " | " + tag + " | " + pool.Count + " | " + string.Join(";", pool.Select(x => x.defName)));
                    }
            }
            foreach (var r in DefDatabase<RoyalTitleDef>.AllDefs) lines.Add("TITLE " + r.defName + " | " + r.label + " | seniority=" + Value(r,"seniority") + " | favor=" + Value(r,"favorCost") + " | requirements=" + Value(r,"requiredApparel"));
            var folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir,"Documentation","ProductionAudit");
            Directory.CreateDirectory(folder); File.WriteAllLines(Path.Combine(folder,"WhitespringRuntime.txt"), lines);
        }
    }
}
