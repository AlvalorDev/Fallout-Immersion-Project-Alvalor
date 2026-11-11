using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
namespace FIP.Bobbleheads;
public sealed class SpecialGeneSource : DefModExtension { public string gene; }
public sealed class Hediff_SpecialBonus : Hediff
{
    public override bool ShouldRemove => false;
    public override bool TryMergeWith(Hediff other) => other?.def==def && other.Part==Part;
}
public sealed class CompProperties_SpecialBobblehead : CompProperties_UseEffect
{
    public HediffDef bonus;
    public CompProperties_SpecialBobblehead(){compClass=typeof(CompUseEffect_SpecialBobblehead);}
}
public sealed class CompUseEffect_SpecialBobblehead : CompUseEffect
{
    public CompProperties_SpecialBobblehead Props => (CompProperties_SpecialBobblehead)props;
    public override string GetDescriptionPart()
    {
        var stage=Props.bonus.stages[0];var lines=new List<string>{"Permanent bonus (once per pawn):"};
        foreach(var m in stage.statFactors??new List<StatModifier>())lines.Add(m.stat.LabelCap+": x"+m.value.ToString("0.##"));
        foreach(var m in stage.statOffsets??new List<StatModifier>())lines.Add(m.stat.LabelCap+": "+(m.value>=0?"+":"")+m.value.ToString("0.##"));
        foreach(var c in stage.capMods??new List<PawnCapacityModifier>())if(c.offset!=0)lines.Add(c.capacity.LabelCap+": "+(c.offset>=0?"+":"")+(100*c.offset).ToString("0.#")+" percentage points");
        return string.Join("\n",lines);
    }
    public override AcceptanceReport CanBeUsedBy(Pawn pawn)
    {
        if(pawn==null || pawn.Dead || !pawn.RaceProps.Humanlike || pawn.health==null)return "Only living humanlike pawns can use a SPECIAL bobblehead.";
        if(pawn.health.hediffSet.HasHediff(Props.bonus))return "This pawn already has this permanent SPECIAL bobblehead bonus.";
        return true;
    }
    public override void DoEffect(Pawn pawn)
    {
        // One atomic effect: a rejected/duplicate use never consumes the collectible.
        if(parent.Destroyed || !CanBeUsedBy(pawn).Accepted)return;
        pawn.health.AddHediff(Props.bonus);
        parent.Destroy(DestroyMode.Vanish);
    }
}
[StaticConstructorOnStartup]
public static class BobbleheadBootstrap
{
    public static readonly string[] Attributes={"Strength","Perception","Endurance","Charisma","Intelligence","Agility","Luck"};
    static BobbleheadBootstrap()
    {
        foreach(var attr in Attributes)
        {
            var hediff=DefDatabase<HediffDef>.GetNamed("FIP_BobbleheadBonus_"+attr);
            var source=hediff.GetModExtension<SpecialGeneSource>();
            var gene=source==null?null:DefDatabase<GeneDef>.GetNamedSilentFail(source.gene);
            var stage=hediff.stages[0];
            if(gene!=null)
            {
                stage.statFactors=Clone(gene.statFactors);stage.statOffsets=Clone(gene.statOffsets);
                stage.capMods=gene.capMods?.Select(c=>new PawnCapacityModifier{capacity=c.capacity,offset=c.offset,postFactor=c.postFactor,setMax=c.setMax,statFactorMod=c.statFactorMod,setMaxCurveOverride=c.setMaxCurveOverride,setMaxCurveEvaluateStat=c.setMaxCurveEvaluateStat}).ToList()??new List<PawnCapacityModifier>();
            }
            else if(attr=="Intelligence")
            {
                // This stat belongs to optional content; never create a missing XML reference.
                var learning=DefDatabase<StatDef>.GetNamedSilentFail("LearningRateFactor");
                if(learning!=null){stage.statFactors??=new List<StatModifier>();stage.statFactors.Add(new StatModifier{stat=learning,value=1.1f});}
            }
        }
        BobbleheadAudit.Schedule();
    }
    static List<StatModifier> Clone(List<StatModifier> input)=>input?.Where(m=>m.stat!=null).Select(m=>new StatModifier{stat=m.stat,value=m.value}).ToList();
}

