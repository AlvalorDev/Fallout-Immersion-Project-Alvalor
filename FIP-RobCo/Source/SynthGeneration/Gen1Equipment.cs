using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
namespace FIP.RobCo.SynthGeneration;

// A real tool-user mech render tree. No story, genes or human needs are created.
public sealed class PawnRenderNode_Gen1Frame : PawnRenderNode
{
    public PawnRenderNode_Gen1Frame(Pawn p,PawnRenderNodeProperties props,PawnRenderTree tree):base(p,props,tree){}
    public override Graphic GraphicFor(Pawn p)=>GraphicDatabase.Get<Graphic_Multi>("FIP-RobCo/Robots/Synth/Gen1/RobCo_SynthT1",ShaderDatabase.Cutout,Vector2.one,Color.white);
    public override GraphicMeshSet MeshSetFor(Pawn p)=>HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(p);
}
public sealed class PawnRenderNode_Gen1Apparel : PawnRenderNode_Apparel
{
    public PawnRenderNode_Gen1Apparel(Pawn p,PawnRenderNodeProperties props,PawnRenderTree tree,Apparel ap):base(p,props,tree,ap){}
    protected override IEnumerable<Graphic> GraphicsFor(Pawn p){if(ApparelGraphicRecordGetter.TryGetGraphicApparel(apparel,BodyTypeDefOf.Male,p.Drawer.renderer.StatueColor.HasValue,out var record))yield return record.graphic;}
}
public sealed class Gen1ApparelSetup : DynamicPawnRenderNodeSetup
{
    public override bool HumanlikeOnly=>false;
    public override IEnumerable<(PawnRenderNode node,PawnRenderNode parent)> GetDynamicNodes(Pawn p,PawnRenderTree tree)
    {
        if(!SynthRules.Gen1(p)||p.apparel==null)yield break;
        tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.ApparelBody,out var body);
        tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.ApparelHead,out var head);
        int layer=0;
        foreach(var ap in p.apparel.WornApparel){
            bool hat=ap.def.apparel.LastLayer==ApparelLayerDefOf.Overhead || ap.def.apparel.LastLayer==ApparelLayerDefOf.EyeCover;
            var parent=hat?head:body;if(parent==null)continue;
            var props=new PawnRenderNodeProperties{debugLabel=ap.LabelCap,parentTagDef=hat?PawnRenderNodeTagDefOf.ApparelHead:PawnRenderNodeTagDefOf.ApparelBody,baseLayer=parent.Props.baseLayer+layer++,workerClass=hat?typeof(PawnRenderNodeWorker_Apparel_Head):typeof(PawnRenderNodeWorker_Gen1Apparel),drawData=ap.def.apparel.drawData};
            yield return(new PawnRenderNode_Gen1Apparel(p,props,tree,ap),parent);
        }
    }
}
public sealed class PawnRenderNodeWorker_Gen1Apparel : PawnRenderNodeWorker_Body
{
    public override bool CanDrawNow(PawnRenderNode n,PawnDrawParms p)=>base.CanDrawNow(n,p)&&p.flags.FlagSet(PawnRenderFlags.Clothes);
}
