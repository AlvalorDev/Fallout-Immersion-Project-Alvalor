using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;
namespace FIP.PrewarRelics;
public static class CollectibleAudit
{
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    public static void DefinitionsAndHistory()
    {
        var globes=RubbleLoot.SnowGlobes();Check(globes.Count==25,"Expected all 25 snow globes");
        foreach(var item in globes){Check(item.stackLimit==1 && item.graphicData.drawSize.x==.45f,"Wrong snow globe scale/stacking: "+item);if(ModsConfig.IsActive("Nightmare.Museums"))Check(item.modExtensions?.Any(m=>m.GetType().Name=="ThingModExtension_DisplayableItem")??false,"Snow globe not displayable: "+item);}
        Check(DefDatabase<ThingDef>.GetNamedSilentFail("FIP_BobbleheadOne")==null && DefDatabase<ThingDef>.GetNamedSilentFail("FIP_BobbleheadTwo")==null,"Rubble bobblehead placeholders still exist");
        Check(RubbleLoot.Bobbleheads().Count==(ModsConfig.IsActive("FIP.Bobbleheads")?19:0),"Optional bobblehead integration mismatch");
        if(RubbleLoot.Bobbleheads().Count>0)Check(Math.Abs(RubbleLoot.SnowGlobeShare()/globes.Count-(1-RubbleLoot.SnowGlobeShare())/RubbleLoot.Bobbleheads().Count)<.000001f,"Individual fresh snow globe and bobblehead chances differ");
        var history=new SnowGlobeCollection(null);var target=globes[0];float total=RubbleLoot.SearchWeightTotal();float share=RubbleLoot.SnowGlobeShare();
        Check(history.Weight(target)==1f,"Fresh history is not empty");history.Register(target);history.Register(target);
        Check(history.Weight(target)==0f && history.Weight(globes[1])==1f,"Found globe was not excluded or another variant changed");
        Check(RubbleLoot.SearchWeightTotal()==total && RubbleLoot.SnowGlobeShare()==share,"History changed overall loot group chance");
        int found=0;Rand.PushState(77199);
        try{for(int i=0;i<100000;i++)if(RubbleLoot.ChooseSnowGlobe(history)==target)found++;}finally{Rand.PopState();}
        Check(found==0,"Previously found globe appeared again");
        var completed=new SnowGlobeCollection(null);foreach(var globe in globes)completed.Register(globe);Check(RubbleLoot.ChooseSnowGlobe(completed)==null,"Completed collection still produces globes");
        var unique=new SnowGlobeCollection(null);var seen=new System.Collections.Generic.HashSet<ThingDef>();for(int i=0;i<globes.Count;i++){var next=RubbleLoot.ChooseSnowGlobe(unique);Check(next!=null && seen.Add(next),"Duplicate before collection complete");unique.Register(next);}Check(RubbleLoot.ChooseSnowGlobe(unique)==null,"Exhausted collection revived");
        string folder=Path.Combine(GenFilePaths.SaveDataFolderPath,"FIP-Rubble-Audit");Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,"SnowGlobe-History-Roundtrip.xml");
        Check(Scribe.mode==LoadSaveMode.Inactive,"Scribe already active");
        try{
            Scribe.saver.InitSaving(file,"SnowGlobeHistory");history.ExposeData();Scribe.saver.FinalizeSaving();
            var restored=new SnowGlobeCollection(null);Scribe.loader.InitLoading(file);restored.ExposeData();Scribe.loader.FinalizeLoading();
            Check(restored.Weight(target)==0f && restored.Weight(globes[1])==1f,"Found history did not survive save/load");
        }finally{if(Scribe.mode!=LoadSaveMode.Inactive)Scribe.ForceStop();}
        Check(new SnowGlobeCollection(null).Weight(target)==1f,"Found history leaked to a new game");
        Log.Message("[FIP Collectible Audit] PASS: 25 unique globes; optional nineteen bobbleheads; equal initial individual variant odds; zero repeats, complete collection exhaustion; unchanged bobblehead probability; saved-history XML roundtrip and new-game isolation.");
    }
    public static void MuseumAndPawn(Map map)
    {
        var pawn=Find.GameInitData.startingAndOptionalPawns.First(p=>p.RaceProps.Humanlike);
        var audit=GenTypes.GetTypeInAnyAssembly("FIP.Bobbleheads.BobbleheadAudit");
        if(ModsConfig.IsActive("FIP.Bobbleheads")){Check(audit!=null,"Bobblehead audit type missing");audit.GetMethod("CheckPawn").Invoke(null,new object[]{pawn});}
        if(!ModsConfig.IsActive("Nightmare.Museums"))return;
        var util=GenTypes.GetTypeInAnyAssembly("NightmareCore.DisplayableItemUtility");
        var can=util.GetMethod("CanBeDisplayed",new[]{typeof(Thing)});
        var pedestalDef=DefDatabase<ThingDef>.GetNamed("Museums_PedestalCircular");
        var cells=map.AllCells.Where(c=>c.Standable(map)&&c.GetEdifice(map)==null&&c.GetFirstItem(map)==null).Take(RubbleLoot.SnowGlobes().Count+RubbleLoot.Bobbleheads().Count).ToList();int index=0;
        foreach(var def in RubbleLoot.SnowGlobes().Concat(RubbleLoot.Bobbleheads()))
        {
            var item=ThingMaker.MakeThing(def);Check((bool)can.Invoke(null,new object[]{item}),"Museum rejected collectible: "+def);
            var pedestal=(ThingWithComps)ThingMaker.MakeThing(pedestalDef,DefDatabase<ThingDef>.GetNamed("BlocksGranite"));
            GenSpawn.Spawn(pedestal,cells[index++],map);
            var display=pedestal.AllComps.First(c=>c.GetType().Name=="ThingComp_MultiItemDisplay");
            var args=new object[]{item,null};Check((bool)display.GetType().GetMethod("TryAdd").Invoke(display,args) && args[1]!=null,"Cannot install collectible on museum pedestal: "+def);
        }
        Log.Message("[FIP Museum Pedestal Audit] PASS: all "+index+" collectible types accepted by Museums and installed into actual circular-pedestal display containers.");
    }
}

