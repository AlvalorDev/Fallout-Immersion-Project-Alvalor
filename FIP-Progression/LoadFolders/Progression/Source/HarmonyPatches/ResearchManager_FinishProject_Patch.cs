using HarmonyLib;
using RimWorld;
using Verse;

namespace FIP.Progression
{
    [HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.FinishProject))]
    public static class ResearchManager_FinishProject_Patch
    {
        public static void Postfix(ResearchProjectDef proj)
        {
            if (FIPProgressionMod.settings.collapseOnCompletion)
            {
                State.nodeStates[proj.defName] = NodeState.Minimized;
                State.expandedNodeOrder.Remove(proj.defName);
            }

            if (Current.ProgramState == ProgramState.Playing)
            {
                ResearchQueue.Remove(proj);
                var manager = Find.ResearchManager;
                if (Prefs.DevMode)
                    Log.Message($"[FIP-Progression] FinishProject({proj.defName}): current={manager.currentProj?.defName ?? "null"} queue=[{string.Join(", ", ResearchQueue.DefNames)}]");
                if (manager.currentProj == null || manager.currentProj == proj)
                {
                    QueueTicker.RequestStartNext();
                }
                else if (Prefs.DevMode)
                    Log.Message("[FIP-Progression] FinishProject: StartNext skipped, currentProj is neither null nor the finished project");
            }

            if (Find.TickManager.TicksGame > 0 && FIPProgressionMod.settings.autoOpenMenuOnFinish && Current.ProgramState == ProgramState.Playing)
            {
                LongEventHandler.ExecuteWhenFinished(() =>
                    Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Research));
            }
        }
    }
}
