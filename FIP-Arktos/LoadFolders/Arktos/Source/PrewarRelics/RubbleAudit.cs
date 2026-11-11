using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
namespace FIP.PrewarRelics;
public static class RubbleAudit
{
    private static bool mapTested;
    public static bool MapAudit => GenCommandLine.CommandLineArgPassed("fipRubbleMapAudit");
    public static void Schedule()
    {
        if(!GenCommandLine.CommandLineArgPassed("fipRubbleAudit") && !MapAudit) return;
        LongEventHandler.ExecuteWhenFinished(()=>LongEventHandler.ExecuteWhenFinished(()=>LongEventHandler.ExecuteWhenFinished(Run)));
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    private static void Run()
    {
        try {
            var rock=PrewarRelicsDefOf.FIP_RubbleBlock; var granite=DefDatabase<ThingDef>.GetNamed("Granite");
            var concrete=DefDatabase<ThingDef>.GetNamed("FIP_Concrete");var blocks=DefDatabase<ThingDef>.GetNamed("BlocksGranite");
            Check(rock.GetStatValueAbstract(StatDefOf.MaxHitPoints)==granite.GetStatValueAbstract(StatDefOf.MaxHitPoints),"Rock HP differs from granite");
            Check(rock.building.mineableDropChance==granite.building.mineableDropChance,"Rock yield differs");
            Check(rock.building.naturalTerrain!=null && rock.building.leaveTerrain!=null && rock.building.naturalTerrain.smoothedTerrain!=null,"Missing rubble terrain/smoothing");
            foreach(var suffix in new[]{"Rough","RoughHewn","Smooth"}) Check(DefDatabase<TerrainDef>.GetNamed("FIP_RubbleBlock_"+suffix).texturePath.StartsWith("FIP-Arktos/PrewarRelics/Terrain/"),"Missing custom terrain texture: "+suffix);
            Check(rock.building.biomeSpecific,"Rubble can leak into ordinary biome rock selection");
            foreach(var stat in blocks.stuffProps.statFactors) Check(concrete.stuffProps.statFactors.Any(x=>x.stat==stat.stat && x.value==stat.value),"Concrete factor mismatch: "+stat.stat.defName);
            Check(UrbanRockReplacementPatch.TargetBiome("Arktos_Ruin") && UrbanRockReplacementPatch.TargetBiome("Arktos_Crater") && !UrbanRockReplacementPatch.TargetBiome("Arktos_Wasteland") && !UrbanRockReplacementPatch.TargetBiome("TemperateForest"),"Biome scope mismatch");
            foreach(var e in RubbleLoot.Extras) if(e.Package==null || ModsConfig.IsActive(e.Package)) Check(e.Resolve()!=null,"Missing optional loot while source is active: "+e.Id);
            CollectibleAudit.DefinitionsAndHistory();
            var reports=new List<string>{"Recipe,DefName,CountPer100000Piles"};
            Rand.PushState(42371);
            try {
                foreach(bool search in new[]{false,true}) {
                    var totals=new Dictionary<string,int>();int empty=0;
                    for(int i=0;i<100000;i++) {
                        var drops=RubbleLoot.Roll(search).ToList();
                        if(drops.Count==0)empty++;
                        if(search)Check(drops.Count<=1 && drops.All(d=>d.thingDef.defName!="FIP_Concrete" && d.thingDef.defName!="WoodLog" && d.thingDef.defName!="Steel"),"Search leaked building materials or multiple loot results");
                        else Check(drops.Count>=1 && drops.Count<=2 && drops[0].thingDef==concrete && drops[0].count==20 && drops.Skip(1).All(d=>d.thingDef.defName=="WoodLog" || d.thingDef.defName=="Steel" || d.thingDef.defName=="Wastepack"),"Brick recipe leaked search loot or wrong brick yield");
                        foreach(var drop in drops){Check(drop.count>0 && drop.thingDef!=null,"Invalid loot");if(!totals.ContainsKey(drop.thingDef.defName))totals[drop.thingDef.defName]=0;totals[drop.thingDef.defName]+=drop.count;}
                    }
                    string mode=search?"Search":"Bricks";
                    if(search){Check(empty>28000 && empty<34000,"Search empty chance balance");Check(totals["ComponentSpacer"]<totals["ComponentIndustrial"],"Advanced components too common");}
                    else Check(totals["FIP_Concrete"]==2000000,"Brick yield differs from standard 20 blocks");
                    reports.AddRange(totals.OrderBy(x=>x.Key).Select(x=>mode+","+x.Key+","+x.Value));reports.Add(mode+",(nothing),"+empty);
                }
            } finally {Rand.PopState();}
            var folder=Path.Combine(GenFilePaths.SaveDataFolderPath,"FIP-Rubble-Audit");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder,"Loot-Simulation.csv"),reports);
            Log.Message("[FIP Rubble Audit] PASS: stone/material parity, biome scope, optional loot, museum extension; 100000 rolls EACH for bricks and search, exclusive output pools. FCP food types: "+RubbleLoot.PreservedFoods().Count);
        } catch(Exception ex){Log.Error("[FIP Rubble Audit] FAILED: "+ex);}
        finally {if(!MapAudit)LongEventHandler.ExecuteWhenFinished(Root.Shutdown);}
    }
    public static void TestMap(Map map)
    {
        if(!MapAudit || mapTested) return; mapTested=true;
        try {
            var concrete=DefDatabase<ThingDef>.GetNamed("FIP_Concrete");
            var worker=Find.GameInitData.startingAndOptionalPawns.First(p=>p.RaceProps.Humanlike);
            var table=(IBillGiver)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("TableStonecutter"),DefDatabase<ThingDef>.GetNamed("BlocksGranite"));
            Check(DefDatabase<RecipeDef>.GetNamed("FIP_SearchPileOfRubble").recipeUsers.Contains(DefDatabase<ThingDef>.GetNamed("TableStonecutter")),"Search unavailable at stonecutter");
            var recipes=DefDatabase<RecipeDef>.AllDefs.Where(r=>r.defName=="FIP_MakeConcreteFromRubble" || r.defName=="FIP_SearchPileOfRubble" || (r.specialProducts?.Contains(SpecialProductType.StoneBlocks)??false));
            foreach(var recipe in recipes) {
                var pile=ThingMaker.MakeThing(PrewarRelicsDefOf.FIP_PileOfRubble);
                var result=GenRecipe.MakeRecipeProducts(recipe,worker,new List<Thing>{pile},pile,table).ToList();
                if(recipe.defName=="FIP_SearchPileOfRubble") Check(result.All(x=>x.def!=concrete && x.def.defName!="Steel" && x.def.defName!="WoodLog"),"Search produced building materials"); else Check(result.Count(x=>x.def==concrete)==1 && result.First(x=>x.def==concrete).stackCount==20,"Duplicate/missing concrete or nonstandard brick count: "+recipe.defName);
                Check(result.All(x=>x.stackCount>0),"Zero-count recipe result");
            }
            var cells=map.AllCells.Where(c=>c.Standable(map) && c.GetFirstItem(map)==null && c.GetEdifice(map)==null).Take(7).ToList();
            Check(cells.Count==7,"Insufficient map test cells");
            var granite=DefDatabase<ThingDef>.GetNamed("Granite");
            var rough=granite.building.naturalTerrain;
            map.terrainGrid.SetTerrain(cells[0],rough);
            var stone=GenSpawn.Spawn(granite,cells[0],map);
            var ore=GenSpawn.Spawn(ThingDefOf.MineableSteel,cells[1],map);
            var wall=ThingMaker.MakeThing(ThingDefOf.Wall,DefDatabase<ThingDef>.GetNamed("BlocksGranite"));GenSpawn.Spawn(wall,cells[2],map);
            GenSpawn.Spawn(DefDatabase<ThingDef>.GetNamed("ChunkGranite"),cells[3],map);
            var tile=DefDatabase<TerrainDef>.GetNamed("TileGranite"); map.terrainGrid.SetTerrain(cells[4],tile);map.terrainGrid.SetUnderTerrain(cells[4],rough);
            var soil=map.terrainGrid.TerrainAt(cells[5]);
            UrbanRockReplacementPatch.Replace(map);
            Check(cells[0].GetEdifice(map)?.def==PrewarRelicsDefOf.FIP_RubbleBlock,"Rock fixture not replaced");
            Check(map.terrainGrid.TerrainAt(cells[0])==PrewarRelicsDefOf.FIP_RubbleBlock.building.naturalTerrain,"Floor fixture not replaced");
            Check(cells[1].GetEdifice(map)==ore && cells[2].GetEdifice(map)==wall,"Ore or constructed wall damaged");
            Check(cells[3].GetFirstItem(map)?.def==PrewarRelicsDefOf.FIP_PileOfRubble,"Loose chunks not replaced");
            Check(map.terrainGrid.TerrainAt(cells[4])==tile && map.terrainGrid.UnderTerrainAt(cells[4])==PrewarRelicsDefOf.FIP_RubbleBlock.building.naturalTerrain,"Constructed floor/underfloor conversion failed");
            Check(map.terrainGrid.TerrainAt(cells[5])==soil,"Soil modified");
            Check(!map.listerThings.AllThings.Any(x=>x.def==granite),"Granite survived generated map conversion");
            CollectibleAudit.MuseumAndPawn(map);
            Log.Message("[FIP Rubble Map Audit] PASS: actual recipe interception and generated map; natural rocks/floors/chunks replaced; ore, constructed walls/floors and soil retained.");
        } catch(Exception ex){Log.Error("[FIP Rubble Map Audit] FAILED: "+ex);}
        finally {LongEventHandler.ExecuteWhenFinished(Root.Shutdown);}
    }
}
[HarmonyPatch(typeof(Map),"Biome",MethodType.Getter)]
public static class AuditBiomeOverride
{
    static void Postfix(ref BiomeDef __result){if(RubbleAudit.MapAudit)__result=DefDatabase<BiomeDef>.GetNamedSilentFail("Arktos_Ruin")??__result;}
}



