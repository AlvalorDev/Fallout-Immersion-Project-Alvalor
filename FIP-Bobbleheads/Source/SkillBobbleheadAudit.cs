using System;
using System.Linq;
using RimWorld;
using Verse;
namespace FIP.Bobbleheads;
public static class SkillBobbleheadAudit
{
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static ThingDef[] Items()=>DefDatabase<ThingDef>.AllDefs.Where(d=>d.defName.StartsWith("FIP_Bobblehead_Skill_")).ToArray();
    public static void CheckDefs()
    {
        Check(Items().Length==12,"Expected twelve skill bobbleheads");
        foreach(var item in Items()){
            Check(item.GetCompProperties<CompProperties_SkillBobblehead>()?.skill!=null,"Missing skill: "+item);
            Check(item.GetCompProperties<CompProperties_Usable>()!=null && item.stackLimit==1,"Unusable skill collectible: "+item);
            Check(item.comps.Count(c=>typeof(CompUseEffect).IsAssignableFrom(c.compClass))==1,"Multiple use effects: "+item);
            if(ModsConfig.IsActive("Nightmare.Museums"))Check(item.modExtensions?.Any(m=>m.GetType().Name=="ThingModExtension_DisplayableItem")??false,"Skill collectible not museum displayable: "+item);
        }
    }
    public static void CheckPawn(Pawn fallback)
    {
        var candidates=Find.GameInitData.startingAndOptionalPawns.Where(p=>p.RaceProps.Humanlike).ToList();
        if(!candidates.Contains(fallback))candidates.Add(fallback);
        int uses=0,disabled=0;
        foreach(var def in Items()){
            var skill=def.GetCompProperties<CompProperties_SkillBobblehead>().skill;
            var pawn=candidates.FirstOrDefault(p=>!p.skills.GetSkill(skill).TotallyDisabled);
            for(int i=0;pawn==null && i<30;i++){
                var extra=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);candidates.Add(extra);
                if(!extra.skills.GetSkill(skill).TotallyDisabled)pawn=extra;
            }
            Check(pawn!=null,"No enabled audit pawn for "+skill);
            var record=pawn.skills.GetSkill(skill);int oldLevel=record.levelInt;float oldXp=record.xpSinceLastLevel,oldDay=record.xpSinceMidnight;var oldPassion=record.passion;
            try{
                foreach(var passion in new[]{Passion.None,Passion.Minor,Passion.Major})
                foreach(int level in new[]{0,5,19})
                foreach(float progress in new[]{.01f,.99f}){
                    record.Level=level;record.passion=passion;float xp=record.XpRequiredForLevelUp*progress;
                    record.xpSinceLastLevel=xp;record.xpSinceMidnight=9000f;
                    var item=ThingMaker.MakeThing(def);var effect=item.TryGetComp<CompUseEffect_SkillBobblehead>();
                    if(record.GetLevel()>=20){Check(!effect.CanBeUsedBy(pawn).Accepted,"Effective max skill accepted");continue;}
                    Check(effect.CanBeUsedBy(pawn).Accepted,"Skill use rejected: "+def);
                    effect.DoEffect(pawn);uses++;
                    Check(item.Destroyed && record.levelInt==level+1 && Math.Abs(record.xpSinceLastLevel-xp)<.1f,"Full-level XP/progress preservation failed: "+skill+" "+level+" "+passion+" "+progress);
                    Check(record.xpSinceMidnight==9000f,"Direct training used daily learning allowance");
                }
                record.Level=20;var capped=ThingMaker.MakeThing(def);var cappedEffect=capped.TryGetComp<CompUseEffect_SkillBobblehead>();
                Check(!cappedEffect.CanBeUsedBy(pawn).Accepted,"Max-level use accepted");cappedEffect.DoEffect(pawn);Check(!capped.Destroyed,"Max-level item consumed");
            }finally{record.Level=oldLevel;record.xpSinceLastLevel=oldXp;record.xpSinceMidnight=oldDay;record.passion=oldPassion;}
            var blocked=candidates.FirstOrDefault(p=>p.skills.GetSkill(skill).TotallyDisabled);
            if(blocked!=null){var item=ThingMaker.MakeThing(def);var effect=item.TryGetComp<CompUseEffect_SkillBobblehead>();Check(!effect.CanBeUsedBy(blocked).Accepted,"Disabled skill accepted");effect.DoEffect(blocked);Check(!item.Destroyed,"Disabled-skill item consumed");disabled++;}
        }
        Log.Message("[FIP Skill Bobblehead Audit] PASS: all twelve skills; "+uses+" actual uses at 1%/99% progress, three passions, levels 0/5/19; exact XP retained, repeat use, daily limit bypass, max-level rejection; disabled checks: "+disabled+".");
    }
}
