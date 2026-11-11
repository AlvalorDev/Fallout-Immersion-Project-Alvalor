using HarmonyLib;
using RimWorld;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace FEP.MiniMod.TechTree.V1
{
    internal static class PlantDecisions
    {
        internal static readonly HashSet<string> BogPlants = new HashSet<string> { "FCP_Plant_Glowing_Mushroom", "VPE_Plant_Toxpuff", "VPE_Plant_Timbercap", "VPE_Plant_Stinker", "VPE_Plant_Bileceps", "VPE_Plant_Blisscap", "VPE_Plant_Healtruffle", "Plant_Nutrifungus", "VCE_Tinctshroom", "VCE_Healshroom", "VEE_Plant_MysticCap", "Glowstool", "VPE_Plant_Glowcap" };
        private static readonly Dictionary<string,string[]> Map = new Dictionary<string,string[]> {
            {"RawAgave",new[]{"FCP_Raw_Nevada_Agave"}}, {"VCE_RawSpices",new[]{"FCP_Raw_Jalapeno"}},
            {"VFEM2_AlocasiaLeaves",new[]{"FCP_Raw_Mutated_Fern"}}, {"VFEM2_AstragalusFlowers",new[]{"FCP_Raw_Broc_Flower"}},
            {"VFEM2_CliviaPetals",new[]{"FCP_Raw_Carrot_Flower"}}, {"VFEM2_RafflesiaLeaves",new[]{"FCP_Raw_Mutated_Fern"}},
            {"VFEM2_RawGrapes",new[]{"FCP_Raw_Mutfruit","FCP_Raw_Tarberry","FCP_Raw_Cranberry"}},
            {"RawBerries",new[]{"FCP_Raw_Cranberry","FCP_Raw_Tarberry"}},
            {"RawFungus",new[]{"FCP_Raw_Glowing_Mushroom"}}, {"VFEM2_RawGlowstool",new[]{"FCP_Raw_Glowing_Mushroom"}},
            {"VCE_RawPepper",new[]{"FCP_Raw_Jalapeno"}}, {"RawPotatoes",new[]{"FCP_Raw_Tato"}}, {"VCE_RawTomatoes",new[]{"FCP_Raw_Tato"}},
            {"VBE_RawMint",new[]{"FCP_Raw_Carrot_Flower"}}, {"VBE_MintLeaves",new[]{"FCP_Raw_Carrot_Flower"}}, {"VCE_RawWasabi",new[]{"FCP_Raw_Xander_Root"}},
            {"RawCorn",new[]{"FCP_Raw_Maize"}}, {"VCE_RawBuckwheat",new[]{"FCP_Raw_Razorgrain"}}
        };
        private static void ReplaceFilter(ThingFilter filter)
        {
            if (filter == null) return;
            var field=AccessTools.Field(typeof(ThingFilter),"thingDefs");
            var named=field.GetValue(filter) as List<ThingDef>;
            foreach(var pair in Map)
            {
                var old=DefDatabase<ThingDef>.GetNamedSilentFail(pair.Key);
                if(old==null || !(named?.Contains(old)??false) && !(filter.AllowedThingDefs.Count()==1 && filter.Allows(old))) continue;
                var replacements=pair.Value.Select(x=>DefDatabase<ThingDef>.GetNamedSilentFail(x)).Where(x=>x!=null).ToList();
                if(replacements.Count==0) continue;
                filter.SetAllow(old,false); named?.RemoveAll(x=>x==old);
                foreach(var next in replacements) { filter.SetAllow(next,true); if(named!=null && !named.Contains(next)) named.Add(next); }
            }
            if(named!=null) field.SetValue(filter,named.Distinct().ToList());
        }
        internal static void RestoreCultivars()
        {
            if(!ModsConfig.IsActive("Rick.FCP.Plants")) return;
            foreach(var id in BogPlants.Concat(new[]{"Plant_Timbershroom"})) {
                var p=DefDatabase<ThingDef>.GetNamedSilentFail(id);
                if(p?.plant!=null) p.plant.sowTags=(p.plant.sowTags??new List<string>()).Where(x=>x=="Decorative").Distinct().ToList();
            }            foreach(var id in new[]{"VBE_Plant_Coffee","VBE_Plant_Tea","VCE_Sugarcane"})
            {var p=DefDatabase<ThingDef>.GetNamedSilentFail(id);if(p?.plant!=null)p.plant.sowTags=new List<string>{"Ground","Hydroponic"};}
        }
        internal static void Apply()
        {
            if(!ModsConfig.IsActive("Rick.FCP.Plants")) return;
            RestoreCultivars();
            foreach(var recipe in DefDatabase<RecipeDef>.AllDefs)
            {
                if(recipe.defName.StartsWith("VQE") || recipe.defName.StartsWith("Make_VQE")) continue;
                foreach(var i in recipe.ingredients??new List<IngredientCount>()) ReplaceFilter(i.filter);
                ReplaceFilter(recipe.fixedIngredientFilter); ReplaceFilter(recipe.defaultIngredientFilter);
                // Preserve total ingredient cost while merging identical mandatory ingredient slots.
                var merged=new List<IngredientCount>();
                foreach(var i in recipe.ingredients??new List<IngredientCount>())
                {
                    var same=merged.FirstOrDefault(x=>x.filter.AllowedThingDefs.Select(d=>d.defName).OrderBy(x=>x).SequenceEqual(i.filter.AllowedThingDefs.Select(d=>d.defName).OrderBy(x=>x)));
                    if(same==null) merged.Add(i); else same.SetBaseCount(same.GetBaseCount()+i.GetBaseCount());
                }
                recipe.ingredients=merged;
            }
            foreach(var thing in DefDatabase<ThingDef>.AllDefs)
            {
                foreach(var cost in thing.costList??new List<ThingDefCountClass>()) if(Map.ContainsKey(cost.thingDef.defName)) cost.thingDef=DefDatabase<ThingDef>.GetNamedSilentFail(Map[cost.thingDef.defName][0])??cost.thingDef;
                if(thing.costList!=null) thing.costList=thing.costList.GroupBy(x=>x.thingDef).Select(g=>new ThingDefCountClass(g.Key,g.Sum(x=>x.count))).ToList();
            }
            SetTea("VBE_MakeTea","FCP_Raw_Mutated_Fern");
            SetTea("VBE_MakeTeaFast","FCP_Raw_Mutated_Fern");
            // Green/mint tea are upgrades of brewed tea. Give them their own botanical base.
            SetTea("VBE_MakeGreenTea","VBE_RawTea");
            SetTea("VBE_MakeMintTea","FCP_Raw_Carrot_Flower");
        }
        private static void SetTea(string id,string input)
        {
            var r=DefDatabase<RecipeDef>.GetNamedSilentFail(id);var d=DefDatabase<ThingDef>.GetNamedSilentFail(input);
            if(r==null || d==null) return;
            foreach(var i in r.ingredients??new List<IngredientCount>())
            {
                if(!i.filter.AllowedThingDefs.Any(x=>new[]{"VBE_Tea","VBE_RawTea","FCP_Raw_Mutated_Fern","FCP_Raw_Carrot_Flower","FCP_Raw_Broc_Flower"}.Contains(x.defName))) continue;
                i.filter.SetDisallowAll();i.filter.SetAllow(d,true);
                AccessTools.Field(typeof(ThingFilter),"thingDefs").SetValue(i.filter,new List<ThingDef>{d});
                r.fixedIngredientFilter?.SetAllow(d,true);
            }
            r.ingredients=r.ingredients.GroupBy(i=>string.Join(";",i.filter.AllowedThingDefs.Select(x=>x.defName).OrderBy(x=>x))).Select(g=>{var first=g.First();first.SetBaseCount(g.Sum(x=>x.GetBaseCount()));return first;}).ToList();
        }
        internal static void Validate()
        {
            foreach(var id in BogPlants.Concat(new[]{"Plant_Timbershroom"})) {
                var p=DefDatabase<ThingDef>.GetNamedSilentFail(id);
                if(p?.plant?.sowTags?.Any(x=>x!="Decorative")??false) throw new InvalidOperationException("Field fungus still cultivable: "+id);
            }
            var nettle=DefDatabase<ThingDef>.GetNamedSilentFail("VPE_Plant_MycothreadMushroom");
            if(nettle!=null && (!nettle.plant.cavePlant || !nettle.plant.diesToLight || nettle.plant.growMinGlow!=0 || nettle.plant.growOptimalGlow!=0)) throw new InvalidOperationException("Violet Nettle original fungus mechanics were changed");
            foreach(var id in new[]{"VPE_Plant_Foampuffer","VPE_Plant_Lullabloom","VPE_Plant_Thermoregulus","VPE_Plant_Redcap"}) {
                var p=DefDatabase<ThingDef>.GetNamedSilentFail(id);
                if(p!=null && !(p.plant.sowTags?.Contains("Decorative")??false)) throw new InvalidOperationException("Pot fungus lost: "+id);
            }
            Log.Message("[FIP Plant Decisions] Field fungus exclusion, pot fungi and original Nettle fungus mechanics passed.");
        }
    }
}