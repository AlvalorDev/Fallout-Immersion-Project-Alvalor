using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
namespace FIP.RobCo.SynthGeneration;

public static class SynthRules
{
    public const string Mind="RobCo_Gene_SynthComponents",AI="RobCo_Gene_ArtificialIntelligence",Reset="RobCo_Gene_MemoryReset",Courser="RobCo_Gene_Courser";
    public const string Factory="RobCo_FactorySettings",Adult="RobCo_FactoryMindset",FactoryHediff="RobCo_FactoryConditioning";
    public static readonly string[] Functions={"RobCo_Gene_SystemOfCells","RobCo_Gene_WithinOneStem","RobCo_Gene_DreadfullyDistinct","RobCo_Gene_TallWhiteFountain","RobCo_Gene_Interlinked","RobCo_Gene_AgainstTheDark","RobCo_Gene_BloodBlackNothingness"};
    public static readonly string[] Cores={Mind,AI,Reset,Courser};
    public static bool Gen1(Pawn p)=>p?.def?.defName=="RobCo_Gen1Synth";
    public static bool Has(Pawn p,string id)=>p?.genes?.GenesListForReading.Any(g=>g.Active && g.def.defName==id)==true;
    public static bool Synthetic(Pawn p)=>Cores.Any(id=>Has(p,id));
    public static bool FactoryChild(Pawn p)=>p?.story?.Childhood?.defName==Factory;
    public static int Generation(Pawn p)=>p?.genes?.Xenotype?.defName switch{"RobCo_Gen2Synth"=>2,"RobCo_Gen3Synth"=>3,"RobCo_Gen4Synth"=>4,_=>0};
    public static bool Intellectual(WorkTypeDef w)=>w!=null && ((w.workTags&WorkTags.Intellectual)!=0 || w.relevantSkills?.Contains(SkillDefOf.Intellectual)==true);
    public static Gene Add(Pawn p,string id,bool exo=false)=>p.genes.AddGene(DefDatabase<GeneDef>.GetNamed(id),exo);
    public static void FactorySetup(Pawn p)
    {
        if(p?.story==null)return;
        p.story.Childhood=DefDatabase<BackstoryDef>.GetNamed(Factory);
        if(p.DevelopmentalStage==DevelopmentalStage.Adult)p.story.Adulthood=DefDatabase<BackstoryDef>.GetNamed(Adult);
        p.Notify_DisabledWorkTypesChanged();
        SyncFactory(p);
    }
    public static void SyncFactory(Pawn p)
    {
        if(!FactoryChild(p))return;
        var def=DefDatabase<HediffDef>.GetNamed(FactoryHediff);
        if(!p.health.hediffSet.HasHediff(def))p.health.AddHediff(def);
        if(p.skills!=null)foreach(var skill in p.skills.skills)skill.passion=Passion.None;
        if(Generation(p)==0 && p.health.hediffSet.BleedRateTotal>0f)Reveal(p);
    }
    public static void Normalize(Pawn p)
    {
        int gen=Generation(p);if(gen==0 || p.genes==null)return;
        string wanted=gen==2?AI:gen==4?Courser:Has(p,Reset)?Reset:Mind;
        foreach(var gene in p.genes.GenesListForReading.Where(g=>Cores.Contains(g.def.defName)&&g.def.defName!=wanted).ToList())p.genes.RemoveGene(gene);
        if(!Has(p,wanted))Add(p,wanted);
    }
    public static void ReconditionCourser(Pawn p)
    {
        if(Generation(p)!=4)return;
        foreach(var gene in p.genes.GenesListForReading.Where(g=>Cores.Contains(g.def.defName)).ToList())p.genes.RemoveGene(gene);
        Add(p,Courser);
        foreach(var id in Functions)if(!p.genes.GenesListForReading.Any(g=>g.def.defName==id))Add(p,id);
        FactorySetup(p);p.needs?.AddOrRemoveNeedsAsAppropriate();
    }
    public static void GeneLossEvent(Pawn p)
    {
        if(!Has(p,Mind))return;
        var candidates=p.genes.GenesListForReading.Where(g=>Functions.Contains(g.def.defName)).ToList();
        if(candidates.Count>0){var lost=candidates.RandomElement();string label=lost.LabelCap;p.genes.RemoveGene(lost);p.needs?.AddOrRemoveNeedsAsAppropriate();Messages.Message(p.LabelShortCap+" loses the synth function "+label+".",p,MessageTypeDefOf.NeutralEvent);return;}
        foreach(var core in p.genes.GenesListForReading.Where(g=>g.def.defName==Mind).ToList())p.genes.RemoveGene(core);
        Add(p,Reset);
        var stories=DefDatabase<BackstoryDef>.AllDefs.Where(b=>b.slot==BackstorySlot.Childhood && b.shuffleable && b.defName!=Factory && (p.DevelopmentalStage!=DevelopmentalStage.Adult || !b.spawnCategories.Contains("Child"))).ToList();
        if(stories.Count>0)p.story.Childhood=stories.RandomElement();
        foreach(var h in p.health.hediffSet.hediffs.Where(h=>h.def.defName==FactoryHediff).ToList())p.health.RemoveHediff(h);
        p.Notify_DisabledWorkTypesChanged();
        foreach(var s in p.skills.skills)s.passion=Passion.None;
        foreach(var s in p.skills.skills.Where(s=>!s.TotallyDisabled).InRandomOrder().Take(2))s.passion=Passion.Major;
        p.needs?.AddOrRemoveNeedsAsAppropriate();
        Messages.Message(p.LabelShortCap+" awakens after a memory reset and discovers new passions.",p,MessageTypeDefOf.PositiveEvent);
    }
    public static void Reveal(Pawn p)
    {
        if(p.genes==null || Generation(p)!=0)return;
        // Move the existing instances instead of removing/recreating genes:
        // stateful mod genes keep their IDs, cooldowns and other saved progress.
        foreach(var gene in p.genes.Endogenes.ToList()){p.genes.Endogenes.Remove(gene);p.genes.Xenogenes.Add(gene);}
        var xeno=DefDatabase<XenotypeDef>.GetNamed("RobCo_Gen3Synth");p.genes.SetXenotypeDirect(xeno);
        foreach(var def in xeno.genes)if(!p.genes.GenesListForReading.Any(g=>g.def==def))p.genes.AddGene(def,false);
        p.needs?.AddOrRemoveNeedsAsAppropriate();
        Messages.Message(p.LabelShortCap+" is revealed to be a generation 3 synth.",p,MessageTypeDefOf.NeutralEvent);
    }
    public static void NewPawn(Pawn p)
    {
        if(p==null)return;
        if(Gen1(p)){CleanMech(p);return;}
        if(Generation(p)>0){Normalize(p);FactorySetup(p);p.equipment?.DestroyAllEquipment();}else SyncFactory(p);
    }
    public static void CleanMech(Pawn p)
    {
        // Equipment/apparel are tool-user components; human psychology is not needed.
        p.story=null;p.genes=null;p.ideo=null;
        // Some ordinary workgivers read SkillRecord directly. These remain fixed
        // mech skill records, without XP, aptitudes, passions or human backstories.
        p.skills??=new Pawn_SkillTracker(p);
        foreach(var s in p.skills.skills){s.levelInt=p.RaceProps.mechFixedSkillLevel;s.xpSinceLastLevel=0;s.passion=Passion.None;}
        p.interactions??=new Pawn_InteractionsTracker(p);
        p.needs?.AddOrRemoveNeedsAsAppropriate();
    }
}

public sealed class Gene_SynthCore : Gene { }
public sealed class Hediff_FactoryConditioning : Hediff
{
    public override bool ShouldRemove=>!SynthRules.FactoryChild(pawn);
    public override void TickInterval(int delta){base.TickInterval(delta);if(pawn.IsHashIntervalTick(250,delta))SynthRules.SyncFactory(pawn);}
}
public sealed class ThoughtWorker_FactorySettings : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)=>SynthRules.FactoryChild(p)?ThoughtState.ActiveAtStage(0):ThoughtState.Inactive;
}
public sealed class ThoughtWorker_FactoryMindset : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)=>p.story?.Adulthood?.defName==SynthRules.Adult?ThoughtState.ActiveAtStage(0):ThoughtState.Inactive;
}
public sealed class SynthGameComponent : GameComponent
{
    public SynthGameComponent(Game game){}
    public override void FinalizeInit()
    {
        foreach(var p in PawnsFinder.AllMapsWorldAndTemporary_Alive){if(SynthRules.Gen1(p))SynthRules.CleanMech(p);else{SynthRules.Normalize(p);SynthRules.SyncFactory(p);}}
    }
    public override void GameComponentTick()
    {
        if(Find.TickManager.TicksGame%60000!=0)return;
        foreach(var p in PawnsFinder.AllMapsWorldAndTemporary_Alive)if(!p.Suspended&&SynthRules.Has(p,SynthRules.Mind)&&Rand.Chance(.02f))SynthRules.GeneLossEvent(p);
    }
}
