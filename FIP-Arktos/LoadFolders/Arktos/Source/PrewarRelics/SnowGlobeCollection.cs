using System.Collections.Generic;
using Verse;
namespace FIP.PrewarRelics;
// Game-scoped and serialized: no static collection leaking into the next colony.
public sealed class SnowGlobeCollection : GameComponent
{
    private HashSet<string> found=new HashSet<string>();
    public SnowGlobeCollection(Game game){}
    public float Weight(ThingDef globe)=>found.Contains(globe.defName)?0f:1f;
    public void Register(ThingDef globe){if(globe!=null && globe.defName.StartsWith("FIP_SnowGlobe_"))found.Add(globe.defName);}
    public override void ExposeData()
    {
        Scribe_Collections.Look(ref found,"FIP_FoundSnowGlobes",LookMode.Value);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)found??=new HashSet<string>();
    }
}
