using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
namespace FIP.Bobbleheads;
public static class BobbleheadAudit
{
    public static bool Enabled=>GenCommandLine.CommandLineArgPassed("fipBobbleheadAudit")||GenCommandLine.CommandLineArgPassed("fipRubbleMapAudit");
    public static void Schedule()
    {
        if(!Enabled)return;
        LongEventHandler.ExecuteWhenFinished(()=>LongEventHandler.ExecuteWhenFinished(()=>LongEventHandler.ExecuteWhenFinished(CheckDefs)));
    }
    static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void CheckDefs()
    {
        try {
            foreach(var attr in BobbleheadBootstrap.Attributes)
            {
                var item=DefDatabase<ThingDef>.GetNamed("FIP_Bobblehead_"+attr);
                var h=DefDatabase<HediffDef>.GetNamed("FIP_BobbleheadBonus_"+attr);
                Check(item.stackLimit==1 && item.GetCompProperties<CompProperties_Usable>()!=null && item.GetCompProperties<CompProperties_SpecialBobblehead>()?.bonus==h,"Unusable bobblehead: "+attr);
                Check(!h.isBad && !h.everCurableByItem && h.maxSeverity==1 && h.stages.Count==1,"Non-permanent or stacking definition: "+attr);
                var gene=DefDatabase<GeneDef>.GetNamedSilentFail("WestTek_"+attr+"_C");
                if(gene!=null){
                    foreach(var stat in gene.statFactors??new List<StatModifier>())Check(h.stages[0].statFactors.Any(m=>m.stat==stat.stat && m.value==stat.value),"Gene stat parity failed: "+attr+"/"+stat.stat);
                    foreach(var cap in gene.capMods??new List<PawnCapacityModifier>())Check(h.stages[0].capMods.Any(m=>m.capacity==cap.capacity && m.offset==cap.offset && m.postFactor==cap.postFactor),"Gene capacity parity failed: "+attr);
                }
                if(ModsConfig.IsActive("Nightmare.Museums"))Check(item.modExtensions?.Any(m=>m.GetType().Name=="ThingModExtension_DisplayableItem")??false,"Not museum displayable: "+attr);
            }
            SkillBobbleheadAudit.CheckDefs();
            Log.Message("[FIP Bobblehead Audit] PASS: seven usable permanent bonuses, twelve skill trainers, non-stacking SPECIAL definitions, museum eligibility and available WestTek C-tier parity.");
            if(GenCommandLine.CommandLineArgPassed("fipBobbleheadAudit") && !GenCommandLine.CommandLineArgPassed("fipRubbleMapAudit"))LongEventHandler.ExecuteWhenFinished(Root.Shutdown);
        }catch(Exception ex){Log.Error("[FIP Bobblehead Audit] FAILED: "+ex);if(!GenCommandLine.CommandLineArgPassed("fipRubbleMapAudit"))LongEventHandler.ExecuteWhenFinished(Root.Shutdown);}
    }
    // Called through reflection by the optional rubble audit; no assembly dependency.
    public static void CheckPawn(Pawn pawn)
    {
        SkillBobbleheadAudit.CheckPawn(pawn);
        foreach(var attr in BobbleheadBootstrap.Attributes)
        {
            var item=ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("FIP_Bobblehead_"+attr));
            var effect=item.TryGetComp<CompUseEffect_SpecialBobblehead>();
            var bonus=effect.Props.bonus;
            Check(effect.CanBeUsedBy(pawn).Accepted,"First use rejected: "+attr);
            effect.DoEffect(pawn);
            Check(item.Destroyed && pawn.health.hediffSet.HasHediff(bonus),"Use did not consume item and grant bonus: "+attr);
            var second=ThingMaker.MakeThing(item.def);var secondEffect=second.TryGetComp<CompUseEffect_SpecialBobblehead>();
            Check(!secondEffect.CanBeUsedBy(pawn).Accepted,"Duplicate use accepted: "+attr);
            secondEffect.DoEffect(pawn);
            Check(!second.Destroyed && pawn.health.hediffSet.hediffs.Count(h=>h.def==bonus)==1,"Duplicate consumed or stacked: "+attr);
            pawn.health.AddHediff(bonus);
            Check(pawn.health.hediffSet.hediffs.Count(h=>h.def==bonus)==1,"Direct AddHediff could stack duplicate bonus: "+attr);
            Check(!pawn.health.hediffSet.GetFirstHediffOfDef(bonus).ShouldRemove,"Permanent bonus expired");
        }
        string folder=Path.Combine(GenFilePaths.SaveDataFolderPath,"FIP-Bobblehead-Audit");
        Directory.CreateDirectory(folder);
        var snapshot=new BobbleheadSaveProbe{bonuses=pawn.health.hediffSet.hediffs.Where(h=>h.def.defName.StartsWith("FIP_BobbleheadBonus_")).ToList()};
        string save=Path.Combine(folder,"Permanent-Bonuses-Roundtrip.xml");
        try{
            Scribe.saver.InitSaving(save,"BobbleheadBonuses");snapshot.ExposeData();Scribe.saver.FinalizeSaving();
            var restored=new BobbleheadSaveProbe();Scribe.loader.InitLoading(save);restored.ExposeData();Scribe.loader.FinalizeLoading();
            Check(restored.bonuses.Count==7 && restored.bonuses.All(h=>h is Hediff_SpecialBonus && !h.ShouldRemove && h.Severity==1f),"Permanent bonuses did not survive Scribe roundtrip");
        }finally{if(Scribe.mode!=LoadSaveMode.Inactive)Scribe.ForceStop();}
        Log.Message("[FIP Bobblehead Pawn Audit] PASS: all seven effects applied, items consumed, repeat use rejected without consumption, duplicate AddHediff cannot stack; permanent hediff Scribe roundtrip passed.");
        CheckAvailability();
    }

    private static void CheckAvailability()
    {
        var stock = DefDatabase<TraderKindDef>.GetNamed("Orbital_Exotic").stockGenerators
            .OfType<StockGenerator_Tag>().First(generator => generator.tradeTag == "ExoticMisc");
        var rewards = DefDatabase<ThingSetMakerDef>.GetNamed("Reward_ItemsStandard").root;
        var rewardParameters = new ThingSetMakerParams { totalMarketValueRange = new FloatRange(2000, 3000) };
        var category = DefDatabase<ThingCategoryDef>.GetNamed("FIP_Bobbleheads");
        var items = DefDatabase<ThingDef>.AllDefs.Where(def => def.thingCategories?.Contains(category) == true).ToArray();
        Check(items.Length == 19 && items.All(def => stock.HandlesThingDef(def) &&
            def.tradeability.TraderCanSell() && def.PlayerAcquirable),
            "One or more bobbleheads are ineligible for exotic trader stock");

        var stockFound = new HashSet<ThingDef>();
        var rewardFound = new HashSet<ThingDef>();
        Rand.PushState(72134);
        try
        {
            for (int i = 0; i < 512; i++)
            {
                CountGenerated(stock.GenerateThings(RimWorld.Planet.PlanetTile.Invalid), category, stockFound);
                CountGenerated(rewards.Generate(rewardParameters), category, rewardFound);
            }
        }
        finally { Rand.PopState(); }

        Check(IncludesBothFamilies(stockFound), "Exotic stock did not generate both bobblehead families (" + stockFound.Count + " distinct types)");
        Check(IncludesBothFamilies(rewardFound), "Standard rewards did not generate both bobblehead families (" + rewardFound.Count + " distinct types)");
        Log.Message("[FIP Bobblehead Availability Audit] PASS: all 19 types are eligible for exotic stock. Both families appeared in trader stock (" + stockFound.Count +
            " distinct types) and standard quest rewards (" + rewardFound.Count + " distinct types).");
    }

    private static bool IncludesBothFamilies(HashSet<ThingDef> found) =>
        found.Any(def => def.GetCompProperties<CompProperties_SpecialBobblehead>() != null) &&
        found.Any(def => def.GetCompProperties<CompProperties_SkillBobblehead>() != null);

    private static void CountGenerated(IEnumerable<Thing> generated, ThingCategoryDef category, HashSet<ThingDef> found)
    {
        foreach (var thing in generated)
        {
            if (thing.def.thingCategories?.Contains(category) == true)
            {
                Check(thing.stackCount == 1, "Generated a stacked bobblehead: " + thing.def);
                found.Add(thing.def);
            }
            thing.Destroy(DestroyMode.Vanish);
        }
    }
}

public sealed class BobbleheadSaveProbe : IExposable { public List<Hediff> bonuses=new List<Hediff>();public void ExposeData(){Scribe_Collections.Look(ref bonuses,"bonuses",LookMode.Deep);} }

