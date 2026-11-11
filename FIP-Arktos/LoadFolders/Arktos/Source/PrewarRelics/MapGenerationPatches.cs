using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
namespace FIP.PrewarRelics;
[HarmonyPatch(typeof(MapGenerator), nameof(MapGenerator.GenerateContentsIntoMap))]
public static class UrbanRockReplacementPatch
{
    public static bool TargetBiome(string id) => id == "Arktos_Crater" || id == "Arktos_Ruin";
    [HarmonyPostfix]
    public static void ReplaceNaturalRockWithRubble(Map map)
    {
        if(map == null || !TargetBiome(map.Biome?.defName)) return;
        Replace(map);
        RubbleAudit.TestMap(map);
    }
    public static void Replace(Map map)
    {
        var rubble=PrewarRelicsDefOf.FIP_RubbleBlock;
        var terrains=new Dictionary<TerrainDef,TerrainDef>();
        foreach(var rock in DefDatabase<ThingDef>.AllDefs.Where(d=>d.IsNonResourceNaturalRock && d != rubble))
        {
            if(rock.building.naturalTerrain != null) terrains[rock.building.naturalTerrain]=rubble.building.naturalTerrain;
            if(rock.building.leaveTerrain != null) terrains[rock.building.leaveTerrain]=rubble.building.leaveTerrain;
            var smooth=DefDatabase<TerrainDef>.GetNamedSilentFail(rock.defName+"_Smooth");
            var rubbleSmooth=DefDatabase<TerrainDef>.GetNamedSilentFail(rubble.defName+"_Smooth");
            if(smooth!=null && rubbleSmooth!=null) terrains[smooth]=rubbleSmooth;
        }
        int floors=0, walls=0, chunks=0;
        bool enabled=map.regionAndRoomUpdater.Enabled;
        map.regionAndRoomUpdater.Enabled=false;
        try
        {
            foreach(var cell in map.AllCells)
            {
                var surface=map.terrainGrid.TerrainAt(cell);
                var under=map.terrainGrid.UnderTerrainAt(cell);
                if(terrains.TryGetValue(surface,out var replacement)){map.terrainGrid.SetTerrain(cell,replacement);floors++;}
                if(under!=null && terrains.TryGetValue(under,out replacement)){map.terrainGrid.SetUnderTerrain(cell,replacement);floors++;}
            }
            foreach(var thing in map.listerThings.AllThings.ToList())
            {
                bool rock=thing.def!=rubble && thing.def.IsNonResourceNaturalRock && (thing.def.building.mineableThing?.thingCategories?.Contains(ThingCategoryDefOf.StoneChunks)??false);
                bool chunk=thing.def!=PrewarRelicsDefOf.FIP_PileOfRubble && (thing.def.thingCategories?.Contains(ThingCategoryDefOf.StoneChunks)??false);
                if(!rock && !chunk) continue;
                var at=thing.Position;
                int hitPoints=thing.HitPoints, max=thing.MaxHitPoints;
                bool forbidden=thing.IsForbidden(Faction.OfPlayer);
                thing.Destroy(DestroyMode.Vanish);
                var spawned=GenSpawn.Spawn(rock?rubble:PrewarRelicsDefOf.FIP_PileOfRubble,at,map);
                if(rock){spawned.HitPoints=Math.Max(1,(int)Math.Round(spawned.MaxHitPoints*(float)hitPoints/max));walls++;}
                else {spawned.SetForbidden(forbidden,false);chunks++;}
            }
        }
        finally {map.regionAndRoomUpdater.Enabled=enabled;}
        Log.Message($"[FIP Rubble] {map.Biome.defName}: converted {walls} rocks, {floors} stone surfaces and {chunks} loose chunks. Ore and constructed floors retained.");
    }
}
