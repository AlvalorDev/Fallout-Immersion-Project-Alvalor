using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
namespace FIP.RobCo.SynthGeneration;
[StaticConstructorOnStartup]
public static class SynthBootstrap
{
    static SynthBootstrap()
    {
        var h=new Harmony("FIP.RobCo.Gen1SynthGeneration");h.PatchAll(typeof(SynthBootstrap).Assembly);
        var legacy=AccessTools.Method(AccessTools.TypeByName("FIP.RobCo.Gene_WestTekSynthComponents"),"Tick");
        if(legacy!=null)h.Patch(legacy,prefix:new HarmonyMethod(typeof(SynthBootstrap),nameof(StopLegacyDecay)));
        var restore=AccessTools.Method(AccessTools.TypeByName("FIP.RobCo.Bill_RestoreCourser"),"CreateProducts");
        if(restore!=null)h.Patch(restore,postfix:new HarmonyMethod(typeof(SynthBootstrap),nameof(RestoredCourser)));
        var mech=DefDatabase<ThingDef>.GetNamed("RobCo_Gen1Synth");
        mech.race.mechEnabledWorkTypes=DefDatabase<WorkTypeDef>.AllDefs.Where(w=>!SynthRules.Intellectual(w)).ToList();
        mech.race.mechFixedSkillLevel=10;
        // Reuse the installed childhood pools, including FCP replacements. Rarity
        // is supplied by FactoryRarity; no additional wanderer/raid system exists.
        var factory=DefDatabase<BackstoryDef>.GetNamed(SynthRules.Factory);
        factory.spawnCategories=factory.spawnCategories.Concat(DefDatabase<BackstoryDef>.AllDefs.Where(b=>b!=factory&&b.slot==BackstorySlot.Childhood&&b.shuffleable).SelectMany(b=>b.spawnCategories??new List<string>())).Where(category=>category!="Child").Distinct().ToList();
        var settings=AccessTools.Method(AccessTools.TypeByName("FIP.RobCo.RobCoDefSettingsApplier"),"Apply");
        if(settings!=null)h.Patch(settings,postfix:new HarmonyMethod(typeof(SynthBootstrap),nameof(EnsureRecipes)));
        EnsureRecipes();
    }
    public static void EnsureRecipes()
    {
        foreach(var id in new[]{"LargeMechGestator","RobCo_UndergroundMechanicLair"}){
            var bench=DefDatabase<ThingDef>.GetNamedSilentFail(id);if(bench==null)continue;bench.recipes??=new List<RecipeDef>();
            foreach(var r in DefDatabase<RecipeDef>.AllDefs.Where(r=>r.defName.StartsWith("RobCo_FabricateGen")&&!bench.recipes.Contains(r)))bench.recipes.Add(r);
            AccessTools.Field(typeof(ThingDef),"allRecipesCached")?.SetValue(bench,null);
        }
    }
    public static bool StopLegacyDecay()=>false;
    public static void RestoredCourser(Thing __result){if(__result is Pawn p)SynthRules.ReconditionCourser(p);}
}
[HarmonyPatch(typeof(JobGiver_Work),"PawnCanUseWorkGiver")]
public static class Gen1MechJobs
{
    public static bool CanMechDo(WorkGiverDef giver,Pawn p)=>giver.canBeDoneByMechs || (SynthRules.Gen1(p)&&!SynthRules.Intellectual(giver.workType));
    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var field=AccessTools.Field(typeof(WorkGiverDef),nameof(WorkGiverDef.canBeDoneByMechs));var helper=AccessTools.Method(typeof(Gen1MechJobs),nameof(CanMechDo));
        foreach(var instruction in instructions){if(instruction.LoadsField(field)){yield return new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(instruction);instruction.opcode=OpCodes.Call;instruction.operand=helper;}yield return instruction;}
    }
}
[HarmonyPatch(typeof(Pawn_MeleeVerbs),nameof(Pawn_MeleeVerbs.GetUpdatedAvailableVerbsList))]
public static class SynthFists
{
    [HarmonyPriority(Priority.Last)]
    static void Postfix(Pawn ___pawn,List<VerbEntry> __result)
    {
        if(!SynthRules.Synthetic(___pawn))return;
        __result.RemoveAll(v=>(v.verb.DirectOwner is Pawn || v.verb.HediffCompSource!=null) && v.verb.tool!=null && v.verb.tool.linkedBodyPartsGroup?.defName!="LeftHand" && v.verb.tool.linkedBodyPartsGroup?.defName!="RightHand");
    }
}
[HarmonyPatch(typeof(PawnGenerator),"GenerateNewPawnInternal")]
public static class SynthGenerated {static void Postfix(Pawn __result)=>SynthRules.NewPawn(__result);}
[HarmonyPatch(typeof(SkillRecord),nameof(SkillRecord.GetLevel))]
public static class Gen1FixedSkill {static bool Prefix(SkillRecord __instance,ref int __result){if(!SynthRules.Gen1(__instance.Pawn))return true;__result=__instance.Pawn.RaceProps.mechFixedSkillLevel;return false;}}
[HarmonyPatch(typeof(SkillRecord),nameof(SkillRecord.Learn))]
public static class Gen1NoLearning {static bool Prefix(SkillRecord __instance)=>!SynthRules.Gen1(__instance.Pawn);}
[HarmonyPatch(typeof(SkillRecord),nameof(SkillRecord.Interval))]
public static class Gen1NoSkillDecay {static bool Prefix(SkillRecord __instance)=>!SynthRules.Gen1(__instance.Pawn);}
[HarmonyPatch(typeof(Pawn),nameof(Pawn.WorkTypeIsDisabled))]
public static class Gen2IntellectualWork {static void Postfix(Pawn __instance,WorkTypeDef w,ref bool __result){if(SynthRules.Has(__instance,SynthRules.AI)&&SynthRules.Intellectual(w))__result=true;}}
[HarmonyPatch(typeof(Pawn_GeneTracker),"PainFactor",MethodType.Getter)]
public static class SynthPain
{
    static void Postfix(Pawn ___pawn,ref float __result){float reduction=SynthRules.Has(___pawn,SynthRules.Courser)?.75f:SynthRules.Synthetic(___pawn)?.25f:0f;if(SynthRules.Has(___pawn,"RobCo_Gene_DreadfullyDistinct"))reduction+=.25f;if(reduction>0)__result*=Math.Max(0f,1f-reduction);}
}
[HarmonyPatch(typeof(Pawn),"HealthScale",MethodType.Getter)]
public static class SynthHealth {static void Postfix(Pawn __instance,ref float __result){if(SynthRules.Synthetic(__instance))__result*=SynthRules.Has(__instance,SynthRules.Courser)?1.75f:1.10f;}}
[HarmonyPatch(typeof(Pawn),nameof(Pawn.Sterile))]
public static class FactorySterility {static void Postfix(Pawn __instance,ref bool __result){if(SynthRules.FactoryChild(__instance))__result=true;}}
[HarmonyPatch(typeof(Pawn),nameof(Pawn.PostApplyDamage))]
public static class FactoryBleeding {static void Postfix(Pawn __instance){if(SynthRules.FactoryChild(__instance))SynthRules.SyncFactory(__instance);}}
[HarmonyPatch(typeof(Pawn),nameof(Pawn.TickRare))]
public static class FactoryPassions {static void Postfix(Pawn __instance){if(SynthRules.FactoryChild(__instance))SynthRules.SyncFactory(__instance);}}
[HarmonyPatch(typeof(Pawn_NeedsTracker),"ShouldHaveNeed")]
public static class Gen1Needs
{
    static bool Prefix(Pawn ___pawn,NeedDef nd,ref bool __result){if(SynthRules.Gen1(___pawn)&&!nd.playerMechsOnly){__result=false;return false;}return true;}
}
[HarmonyPatch(typeof(PawnBioAndNameGenerator),"BackstorySelectionWeight")]
public static class FactoryRarity {static void Postfix(BackstoryDef bs,ref float __result){if(bs.defName==SynthRules.Factory)__result*=.1f;}}
[HarmonyPatch(typeof(FloatMenuOptionProvider),nameof(FloatMenuOptionProvider.SelectedPawnValid))]
public static class Gen1EquipmentMenu
{
    static void Postfix(FloatMenuOptionProvider __instance,Pawn pawn,ref bool __result){if(!__result&&SynthRules.Gen1(pawn)&&(__instance is FloatMenuOptionProvider_Equip || __instance is FloatMenuOptionProvider_Wear)&&!pawn.Dead&&!pawn.Downed)__result=true;}
}
[HarmonyPatch(typeof(BillUtility),nameof(BillUtility.MakeNewBill))]
public static class SynthFabricationBill
{
    static void Postfix(RecipeDef recipe,Precept_ThingStyle precept,ref Bill __result){if(recipe.defName.StartsWith("RobCo_FabricateGen"))__result=new Bill_FabricateSynth(recipe,precept);}
}
public sealed class Bill_FabricateSynth : Bill_Mech
{
    public override float BandwidthCost=>0f;
    public Bill_FabricateSynth(){}
    public Bill_FabricateSynth(RecipeDef recipe,Precept_ThingStyle precept=null):base(recipe,precept){}
    public override Thing CreateProducts()=>Create(recipe.defName=="RobCo_FabricateGen2"?2:3,recipe.defName=="RobCo_FabricateGen3Baby");
    public static Pawn Create(int gen,bool newborn=false)
    {
        float age=newborn?0f:20f;
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("RobCo_FactorySynthGen"+gen),Faction.OfPlayer,forceGenerateNewPawn:true,allowDowned:newborn,fixedBiologicalAge:age,fixedChronologicalAge:age,canGeneratePawnRelations:false,allowAddictions:false,allowPregnant:false,forbidAnyTitle:true,developmentalStages:newborn?DevelopmentalStage.Newborn:DevelopmentalStage.Adult));
        p.equipment?.DestroyAllEquipment();if(p.apparel!=null)foreach(var a in p.apparel.WornApparel.ToList())a.Destroy();if(newborn)p.story.Adulthood=null;SynthRules.FactorySetup(p);return p;
    }
}
