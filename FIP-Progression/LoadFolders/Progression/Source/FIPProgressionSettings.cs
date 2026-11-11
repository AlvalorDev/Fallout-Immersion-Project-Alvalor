using RimWorld;
using Verse;

namespace FIP.Progression
{
    public enum AdvancementType { Foundations, EraCompletion }

    public class FIPProgressionSettings : ModSettings
    {
        // FIP deliberately keeps all eras researchable. These compatibility fields remain
        // for the cloned UI code, but are fixed off and are no longer persisted as options.
        public bool restrictResearchToTechLevel = false;
        public bool restrictViewingFutureTechLevels = false;
        public bool restrictViewingFutureProjects = false;
        public bool enableTechAdvancement = false;
        public bool disableVFETribalsAdvancement = false;
        public bool startCollapsed = false;
        public bool neverCollapseFoundations = true;
        public bool dynamicScalingMode = true;
        public bool physicsEnabled = true;
        public bool showHistoricalPrerequisites = true;
        public bool zoomToCursor = false;
        public int bubbleColorScheme = 0;

        public bool collapseOnCompletion = false;
        public int maxExpandedNodes = -1;
        public bool autoOpenMenuOnFinish = true;
        public bool forbidVanillaMenu = false;
        public bool hideUnlockedWithSection = true;
        public bool makeRecollapsedNodesRed = true;
        public bool exemptRecollapsedNodesFromAutoOpen = true;
        public AdvancementType advancementTiedTo = AdvancementType.Foundations;
        public float eraCompletionPercentage = 1f;
        public float autoOpenRate = 0.3f;
        public bool autoOpenEnabled = false;

        // FIP-native discovery popups. These never lock research or recipes.
        public bool discoveryEnabled = true;
        public bool discoveryForThings = true;
        public bool discoveryForPawns = true;
        public bool discoveryExcludeStartingScenario = true;
        public bool discoveryExcludeStartingXenotypes = true;
        public bool discoveryExcludeStartingAnimals = true;
        public bool discoveryPauseAfterClose = false;
        public int discoveryMuteDays = 0;

        public bool revealAllInGodMode = true;
        public bool revealMysteryNodeOnHover = false;
        public bool enableEmergence = false;
        public bool hideFinishedEmergenceNodes = true;
        public float emergenceCostNeolithic = 500f;
        public float emergenceCostMedieval = 5000f;
        public float emergenceCostIndustrial = 10000f;
        public float emergenceCostSpacer = 20000f;
        public float emergenceCostUltra = 40000f;
        public float emergenceCostArchotech = 100000f;

        public float spacingForceMultiplier = 1.634f;
        public float contractingForceMultiplier = 1.09f;
        public float centerForceMultiplier = 1f;
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref bubbleColorScheme, "bubbleColorScheme", 0);
            Scribe_Values.Look(ref startCollapsed, "startCollapsed", false);
            Scribe_Values.Look(ref neverCollapseFoundations, "neverCollapseFoundations", true);
            Scribe_Values.Look(ref dynamicScalingMode, "dynamicScalingMode", true);
            Scribe_Values.Look(ref physicsEnabled, "physicsEnabled", true);
            Scribe_Values.Look(ref showHistoricalPrerequisites, "showHistoricalPrerequisites", true);
            Scribe_Values.Look(ref zoomToCursor, "zoomToCursor", false);

            Scribe_Values.Look(ref collapseOnCompletion, "collapseOnCompletion", false);
            Scribe_Values.Look(ref maxExpandedNodes, "maxExpandedNodes", -1);
            Scribe_Values.Look(ref autoOpenMenuOnFinish, "autoOpenMenuOnFinish", true);
            Scribe_Values.Look(ref forbidVanillaMenu, "forbidVanillaMenu", false);
            Scribe_Values.Look(ref hideUnlockedWithSection, "hideUnlockedWithSection", true);
            Scribe_Values.Look(ref makeRecollapsedNodesRed, "makeRecollapsedNodesRed", true);
            Scribe_Values.Look(ref exemptRecollapsedNodesFromAutoOpen, "exemptRecollapsedNodesFromAutoOpen", true);
            Scribe_Values.Look(ref autoOpenRate, "autoOpenRate", 0.3f);
            Scribe_Values.Look(ref autoOpenEnabled, "autoOpenEnabled", false);

            Scribe_Values.Look(ref discoveryEnabled, "FIPProgression_DiscoveryEnabled", true);
            Scribe_Values.Look(ref discoveryForThings, "FIPProgression_DiscoveryForThings", true);
            Scribe_Values.Look(ref discoveryForPawns, "FIPProgression_DiscoveryForPawns", true);
            Scribe_Values.Look(ref discoveryExcludeStartingScenario, "FIPProgression_DiscoveryExcludeStartingScenario", true);
            Scribe_Values.Look(ref discoveryExcludeStartingXenotypes, "FIPProgression_DiscoveryExcludeStartingXenotypes", true);
            Scribe_Values.Look(ref discoveryExcludeStartingAnimals, "FIPProgression_DiscoveryExcludeStartingAnimals", true);
            Scribe_Values.Look(ref discoveryPauseAfterClose, "FIPProgression_DiscoveryPauseAfterClose", false);
            Scribe_Values.Look(ref discoveryMuteDays, "FIPProgression_DiscoveryMuteDays", 0);

            Scribe_Values.Look(ref revealAllInGodMode, "revealAllInGodMode", true);
            Scribe_Values.Look(ref revealMysteryNodeOnHover, "revealMysteryNodeOnHover", false);

            Scribe_Values.Look(ref spacingForceMultiplier, "spacingForceMultiplier", 1.634f);
            Scribe_Values.Look(ref contractingForceMultiplier, "contractingForceMultiplier", 1.09f);
            Scribe_Values.Look(ref centerForceMultiplier, "centerForceMultiplier", 1f);
        }

        public float GetEmergenceCost(TechLevel level)
        {
            switch (level)
            {
                case TechLevel.Neolithic: return emergenceCostNeolithic;
                case TechLevel.Medieval: return emergenceCostMedieval;
                case TechLevel.Industrial: return emergenceCostIndustrial;
                case TechLevel.Spacer: return emergenceCostSpacer;
                case TechLevel.Ultra: return emergenceCostUltra;
                case TechLevel.Archotech: return emergenceCostArchotech;
                default: return 1000f;
            }
        }
    }
}
