using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
namespace FIP.PrewarRelics;
public static class RubbleLoot
{
    public readonly struct Entry
    {
        public readonly string Id, Package;
        public readonly float Weight;
        public readonly int Min, Max;
        public Entry(string id,float weight,int min,int max,string package=null){Id=id;Weight=weight;Min=min;Max=max;Package=package;}
        public ThingDef Resolve()=>Package==null || ModsConfig.IsActive(Package)?DefDatabase<ThingDef>.GetNamedSilentFail(Id):null;
    }
    // Search-only pool. Concrete, wood and steel must never be added here.
    public static readonly Entry[] Extras={
        new("Plasteel",12,1,3),new("ComponentIndustrial",35,1,1),new("ComponentSpacer",1.5f,1,1),
        new("Chocolate",30,1,3),
        new("VBE_RawTea",30,1,3,"VanillaExpanded.VBrewE"),
        new("VBE_RawCoffee",30,1,3,"VanillaExpanded.VBrewE"),
        new("VCE_RawSugar",30,1,3,"VanillaExpanded.VCookE"),
        new("VRecyclingE_ReclaimedBiopack",12,1,1,"VanillaExpanded.Recycling"),
        new("VRecyclingE_ReactiveChempack",8,1,1,"VanillaExpanded.Recycling"),
        new("VRecyclingE_StabilizedAlloypack",6,1,1,"VanillaExpanded.Recycling"),
        new("VRecyclingE_VolatileToxpack",6,1,1,"VanillaExpanded.Recycling"),
        new("VRecyclingE_RadioactiveIsotopack",3,1,1,"VanillaExpanded.Recycling")
    };
    private static List<ThingDef> foodCache;
    private static List<Entry> searchCache;
    private static List<ThingDef> snowGlobes,bobbleheads;
    public const float CollectibleWeight=1.5f;
    public static List<ThingDef> SnowGlobes()=>snowGlobes??=DefDatabase<ThingDef>.AllDefs.Where(d=>d.defName.StartsWith("FIP_SnowGlobe_")).OrderBy(d=>d.defName).ToList();
    public static List<ThingDef> Bobbleheads()=>bobbleheads??=ModsConfig.IsActive("FIP.Bobbleheads")?DefDatabase<ThingDef>.AllDefs.Where(d=>d.defName.StartsWith("FIP_Bobblehead_") && d.thingCategories?.Any(c=>c.defName=="FIP_Bobbleheads")==true).OrderBy(d=>d.defName).ToList():new List<ThingDef>();
    public static ThingDef ChooseSnowGlobe(SnowGlobeCollection collection)
    {
        var remaining=SnowGlobes().Where(d=>collection==null || collection.Weight(d)>0f).ToList();
        return remaining.Count==0?null:remaining.RandomElement();
    }
    public static float SnowGlobeShare()=>SnowGlobes().Count/(float)(SnowGlobes().Count+Bobbleheads().Count);
    public static float SearchWeightTotal()=>SearchPool().Sum(e=>e.Weight)+((SnowGlobes().Count>0 || Bobbleheads().Count>0)?CollectibleWeight:0);
    public static List<ThingDef> PreservedFoods()=>foodCache??=ModsConfig.IsActive("Rick.FCP.PreWarFood")
        ?DefDatabase<ThingDef>.AllDefs.Where(d=>string.Equals(d.modContentPack?.PackageId,"rick.fcp.prewarfood",StringComparison.OrdinalIgnoreCase)&&d.IsIngestible&&!d.IsDrug).ToList()
        :new List<ThingDef>();
    private static List<Entry> SearchPool()
    {
        if(searchCache!=null)return searchCache;
        searchCache=Extras.Where(e=>e.Resolve()!=null).ToList();
        var foods=PreservedFoods();
        foreach(var food in foods)searchCache.Add(new Entry(food.defName,90f/foods.Count,1,2));
        return searchCache;
    }
    public static IEnumerable<ThingDefCountClass> Roll(bool search)
    {
        float roll=Rand.Value;
        if(!search)
        {
            yield return new ThingDefCountClass(DefDatabase<ThingDef>.GetNamed("FIP_Concrete"),20);
            string id=roll<.15f?"WoodLog":roll<.29f?"Steel":roll<.30f?"Wastepack":null;
            var bonus=id==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(id);
            if(bonus!=null)yield return new ThingDefCountClass(bonus,id=="Wastepack"?1:Rand.RangeInclusive(1,3));
            yield break;
        }
        if(roll<.30f)yield break;
        if(roll<.32f)
        {
            var waste=DefDatabase<ThingDef>.GetNamedSilentFail("Wastepack");
            if(waste!=null)yield return new ThingDefCountClass(waste,1);
            yield break;
        }
        var pool=SearchPool();
        if(pool.Count==0)yield break;
        // Keep bobblehead odds fixed. Collected globes never return; when the whole
        // snow-globe set is exhausted, its prize slot becomes an empty search.
        float ticket=Rand.Value*SearchWeightTotal();
        float normal=pool.Sum(e=>e.Weight);
        if(ticket<normal)
        {
            var chosen=pool.RandomElementByWeight(e=>e.Weight);
            yield return new ThingDefCountClass(chosen.Resolve(),Rand.RangeInclusive(chosen.Min,chosen.Max));
        }
        else if(Bobbleheads().Count>0 && (SnowGlobes().Count==0 || Rand.Range(0,SnowGlobes().Count+Bobbleheads().Count)>=SnowGlobes().Count))
            yield return new ThingDefCountClass(Bobbleheads().RandomElement(),1);
        else if(SnowGlobes().Count>0)
        {
            var globe=ChooseSnowGlobe(Current.Game?.GetComponent<SnowGlobeCollection>());
            if(globe!=null)yield return new ThingDefCountClass(globe,1);
        }
    }
    public static IEnumerable<Thing> Generate(bool search)
    {
        foreach(var drop in Roll(search))
        {
            if(drop.thingDef.defName.StartsWith("FIP_SnowGlobe_"))Current.Game?.GetComponent<SnowGlobeCollection>()?.Register(drop.thingDef);
            int left=drop.count;
            while(left>0){var item=ThingMaker.MakeThing(drop.thingDef);item.stackCount=Math.Min(left,item.def.stackLimit);left-=item.stackCount;yield return item;}
        }
    }
}



