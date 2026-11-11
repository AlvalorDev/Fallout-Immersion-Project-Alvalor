using RimWorld;
using Verse;
namespace FIP.Bobbleheads;

public sealed class CompProperties_SkillBobblehead : CompProperties_UseEffect_LearnSkill
{
    public CompProperties_SkillBobblehead(){compClass=typeof(CompUseEffect_SkillBobblehead);}
}

// Uses the vanilla artifact job, skill eligibility and XP/level-up implementation.
// Only the XP dose differs from a neurotrainer: one current level, independent of passion.
public sealed class CompUseEffect_SkillBobblehead : CompUseEffect_LearnSkill
{
    public override AcceptanceReport CanBeUsedBy(Pawn pawn)
    {
        if(pawn==null || pawn.Dead || !pawn.RaceProps.Humanlike)return "Only living humanlike pawns can use a skill bobblehead.";
        var allowed=base.CanBeUsedBy(pawn);
        if(!allowed.Accepted)return allowed;
        var record=pawn.skills.GetSkill(Props.skill);
        if(record.levelInt>=20 || record.GetLevel()>=20)return "This skill is already at its maximum level.";
        return true;
    }
    public override string GetDescriptionPart()=>"Grants the XP required for one full level at the user's current "+Props.skill.LabelCap+" level. Existing XP is retained. Passion and learning-rate modifiers do not change this amount. Can be used repeatedly, up to skill level 20. Normal skill decay still applies.";
    public override void DoEffect(Pawn pawn)
    {
        if(parent.Destroyed || !CanBeUsedBy(pawn).Accepted)return;
        var record=pawn.skills.GetSkill(Props.skill);
        int before=record.GetLevel();
        record.Learn(record.XpRequiredForLevelUp,direct:true,ignoreLearnRate:true);
        parent.Destroy(DestroyMode.Vanish);
        if(PawnUtility.ShouldSendNotificationAbout(pawn))
            Messages.Message("SkillNeurotrainerUsed".Translate(pawn.LabelShort,Props.skill.LabelCap,before,record.GetLevel(),pawn.Named("USER")),pawn,MessageTypeDefOf.PositiveEvent);
    }
}
