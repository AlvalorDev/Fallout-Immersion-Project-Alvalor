using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Verse;
using RimWorld;
namespace FIP.PrewarRelics;
public sealed class PrewarRelicsMod : Mod
{
    public PrewarRelicsMod(ModContentPack content) : base(content)
    {
        // Install before implied terrain generation, so material caches see our textures.
        new Harmony("FIP.PrewarRelics").PatchAll();
    }
}
[StaticConstructorOnStartup]
public static class PrewarRelicsBootstrap
{
    static PrewarRelicsBootstrap()
    {
        foreach(var biome in DefDatabase<BiomeDef>.AllDefs.Where(b=>UrbanRockReplacementPatch.TargetBiome(b.defName)))
            biome.forceRockTypes=new List<ThingDef>{PrewarRelicsDefOf.FIP_RubbleBlock};
        RubbleAudit.Schedule();
    }
}
[HarmonyPatch(typeof(TerrainDefGenerator_Stone), nameof(TerrainDefGenerator_Stone.ImpliedTerrainDefs))]
public static class RubbleTerrainTextures
{
    static IEnumerable<TerrainDef> Postfix(IEnumerable<TerrainDef> __result)
    {
        foreach(var terrain in __result)
        {
            string texture=terrain.defName switch {
                "FIP_RubbleBlock_Rough" => "RubbleRough",
                "FIP_RubbleBlock_RoughHewn" => "RubbleHewn",
                "FIP_RubbleBlock_Smooth" => "RubbleSmooth",
                _ => null
            };
            if(texture!=null) {
                terrain.texturePath="FIP-Arktos/PrewarRelics/Terrain/Arktos_"+texture;
                terrain.pollutedTexturePath=terrain.texturePath;
            }
            yield return terrain;
        }
    }
}
