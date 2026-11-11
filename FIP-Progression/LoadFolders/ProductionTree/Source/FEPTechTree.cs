using HarmonyLib;
using System;
using Verse;

// The legacy namespace, assembly name and component remain save/configuration compatible.
namespace FEP.MiniMod.TechTree.V1
{
    public static class FEPTechTreeMod
    {
        internal static ModContentPack ContentPack;
        internal static Harmony Harmony;
        public static void Initialize(ModContentPack content)
        {
            if (ContentPack != null) return;
            ContentPack = content;
            Harmony = new Harmony("FIP.ProductionTechTree");
            Harmony.PatchAll();
            // Run after static constructors and their first queued integration callbacks.
            LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(ProductionTreeBuilder.Apply)));
        }
    }

    public sealed class FEPTechTreeGameComponent : GameComponent
    {
        private int layoutVersion;
        public FEPTechTreeGameComponent(Game game) { }
        public override void ExposeData() => Scribe_Values.Look(ref layoutVersion, "FEP_MiniTechTree_LayoutVersion", 0);
        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (layoutVersion >= 7) return;
            Type state = AccessTools.TypeByName("FIP.Progression.State");
            if (state != null)
            {
                foreach (string fieldName in new[] { "nodePositions", "anchoredNodes", "anchorPositions", "nodeScales", "seededLayoutKeys" })
                {
                    object value = AccessTools.Field(state, fieldName)?.GetValue(null);
                    value?.GetType().GetMethod("Clear", Type.EmptyTypes)?.Invoke(value, null);
                }
                AccessTools.Field(state, "initialized")?.SetValue(null, false);
                AccessTools.Field(state, "seededDefaultAnchors")?.SetValue(null, false);
            }
            layoutVersion = 7;
        }
    }
}
