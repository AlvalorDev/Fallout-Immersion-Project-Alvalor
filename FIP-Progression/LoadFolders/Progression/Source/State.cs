using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FIP.Progression
{
    public enum NodeState { Hidden, Dot, Minimized, Expanded }
    [HotSwappable]
    public static class State
    {
        public static Dictionary<string, NodeState> nodeStates = [];
        public static Dictionary<string, Vector2> nodePositions = [];
        public static List<string> expandedNodeOrder = [];
        public static HashSet<string> openedNodes = [];
        public static HashSet<string> anchoredNodes = [];
        public static Dictionary<string, Vector2> anchorPositions = [];
        public static Dictionary<string, float> nodeScales = [];
        public static HashSet<string> seededLayoutKeys = [];
        public static List<string> researchQueue = [];
        public static List<string> queueGroupRoots = [];
        public static Dictionary<string, string> queueGroupOf = [];
        public static HashSet<string> queueGroupsCollapsed = [];
        public static string queueActive;
        public static HashSet<string> snoozedNodes = [];
        public static TechLevel startingScenarioTechLevel = TechLevel.Undefined;
        public static bool initialized = false;
        public static bool seededDefaultAnchors = false;
        public static bool seenNodeTutorial = false;
        public static HashSet<string> announcedNodes = [];
        public static bool seenAnimalResearchTip = false;
        public static bool seenRepublicResearchTip = false;
        public static bool fullscreen = false;

        public static void Clear()
        {
            nodeStates = [];
            nodePositions = [];
            expandedNodeOrder = [];
            openedNodes = [];
            anchoredNodes = [];
            anchorPositions = [];
            nodeScales = [];
            seededLayoutKeys = [];
            researchQueue = [];
            queueGroupRoots = [];
            queueGroupOf = [];
            queueGroupsCollapsed = [];
            queueActive = null;
            snoozedNodes = [];
            startingScenarioTechLevel = TechLevel.Undefined;
            initialized = false;
            seededDefaultAnchors = false;
            seenNodeTutorial = false;
            announcedNodes = [];
            seenAnimalResearchTip = false;
            seenRepublicResearchTip = false;
            fullscreen = false;
        }

        public static void EnsureDefaultAnchors()
        {
            if (seededDefaultAnchors) return;
            anchoredNodes ??= [];
            anchoredNodes.Add("VFET_Fire");
            anchoredNodes.Add("BasicGravtech");
            seededDefaultAnchors = true;
        }

        public static void ExposeData()
        {
            Scribe_Collections.Look(ref nodeStates, "FIPProgression_NodeStates", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref nodePositions, "FIPProgression_NodePositions", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref expandedNodeOrder, "FIPProgression_ExpandedNodeOrder", LookMode.Value);
            Scribe_Collections.Look(ref openedNodes, "FIPProgression_OpenedNodes", LookMode.Value);
            Scribe_Collections.Look(ref anchoredNodes, "FIPProgression_AnchoredNodes", LookMode.Value);
            Scribe_Collections.Look(ref anchorPositions, "FIPProgression_AnchorPositions", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref nodeScales, "FIPProgression_NodeScales", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref seededLayoutKeys, "FIPProgression_SeededLayoutKeys", LookMode.Value);
            Scribe_Collections.Look(ref researchQueue, "FIPProgression_ResearchQueue", LookMode.Value);
            Scribe_Collections.Look(ref queueGroupRoots, "FIPProgression_QueueGroupRoots", LookMode.Value);
            Scribe_Collections.Look(ref queueGroupOf, "FIPProgression_QueueGroupOf", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref queueGroupsCollapsed, "FIPProgression_QueueGroupsCollapsed", LookMode.Value);
            Scribe_Values.Look(ref queueActive, "FIPProgression_QueueActive");
            Scribe_Collections.Look(ref snoozedNodes, "FIPProgression_SnoozedNodes", LookMode.Value);
            Scribe_Values.Look(ref startingScenarioTechLevel, "FIPProgression_StartingScenarioTechLevel", TechLevel.Undefined);
            Scribe_Values.Look(ref initialized, "FIPProgression_Initialized", false);
            Scribe_Values.Look(ref seededDefaultAnchors, "FIPProgression_SeededDefaultAnchors", false);
            Scribe_Values.Look(ref seenNodeTutorial, "FIPProgression_SeenNodeTutorial", false);
            Scribe_Collections.Look(ref announcedNodes, "FIPProgression_AnnouncedNodes", LookMode.Value);
            Scribe_Values.Look(ref seenAnimalResearchTip, "FIPProgression_SeenAnimalResearchTip", false);
            Scribe_Values.Look(ref seenRepublicResearchTip, "FIPProgression_SeenRepublicResearchTip", false);
            Scribe_Values.Look(ref fullscreen, "FIPProgression_Fullscreen", false);

            if (Scribe.mode == LoadSaveMode.ResolvingCrossRefs)
            {
                nodeStates ??= [];
                nodePositions ??= [];
                expandedNodeOrder ??= [];
                openedNodes ??= [];
                anchoredNodes ??= [];
                anchorPositions ??= [];
                nodeScales ??= [];
                seededLayoutKeys ??= [];
                researchQueue ??= [];
                queueGroupRoots ??= [];
                queueGroupOf ??= [];
                queueGroupsCollapsed ??= [];
                snoozedNodes ??= [];
                announcedNodes ??= [];

                if (startingScenarioTechLevel == TechLevel.Undefined && Faction.OfPlayer != null)
                    startingScenarioTechLevel = Faction.OfPlayer.def.techLevel;

                EnsureDefaultAnchors();
            }
        }
    }
}
