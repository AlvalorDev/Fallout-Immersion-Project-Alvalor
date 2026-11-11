using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace FIP.Progression
{
    [HotSwappable]
    public class FIPProgressionMod : Mod
    {
        public static FIPProgressionSettings settings;

        public static FIPProgressionMod instance;
        // Registered only by the optional Interaction Bubbles load folder.
        public static Action<Listing_Standard> BubbleSettingsDrawer;

        private enum SettingsTab
        {
            General,
            Graph,
            Emergence,
            Interface,
            Discovery,
        }

        private SettingsTab activeTab = SettingsTab.General;
        private readonly List<TabRecord> tabRecords = new List<TabRecord>();
        private Vector2 scrollPos;
        private float scrollHeight = 9999999f;

        public FIPProgressionMod(ModContentPack pack) : base(pack)
        {
            settings = GetSettings<FIPProgressionSettings>();
            instance = this;
            new Harmony("FIPProgressionMod").PatchAll();
            var production = AccessTools.TypeByName("FEP.MiniMod.TechTree.V1.FEPTechTreeMod");
            if (production == null) throw new InvalidOperationException("FIP Progression production module is missing.");
            AccessTools.Method(production, "Initialize").Invoke(null, new object[] { pack });
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var footerRect = new Rect(inRect.x, inRect.yMax - 34f, inRect.width, 30f);
            var tabRect = inRect;
            tabRect.yMin += 32f;
            tabRect.yMax -= 40f;

            tabRecords.Clear();
            AddTab(SettingsTab.General, "FIPProgression_TabGeneral");
            AddTab(SettingsTab.Graph, "FIPProgression_TabGraph");
            AddTab(SettingsTab.Interface, "FIPProgression_TabInterface");
            AddTab(SettingsTab.Discovery, "FIPProgression_TabDiscovery");

            Widgets.DrawMenuSection(tabRect);
            TabDrawer.DrawTabs(tabRect, tabRecords);

            var inner = tabRect.ContractedBy(12f);
            var viewRect = new Rect(0f, 0f, inner.width - 30f, scrollHeight);
            Widgets.BeginScrollView(inner, ref scrollPos, viewRect);
            var ls = new Listing_Standard();
            ls.maxOneColumn = true;
            ls.Begin(viewRect);
            var startY = ls.curY;

            switch (activeTab)
            {
                case SettingsTab.General: DoGeneralTab(ls); break;
                case SettingsTab.Graph: DoGraphTab(ls); break;
                case SettingsTab.Discovery: DoDiscoveryTab(ls); break;
                default: DoInterfaceTab(ls); break;
            }

            scrollHeight = ls.curY - startY;
            ls.End();
            Widgets.EndScrollView();

            DoResetButton(footerRect);
        }

        private void AddTab(SettingsTab tab, string labelKey)
        {
            tabRecords.Add(new TabRecord(labelKey.Translate(), delegate
            {
                if (activeTab == tab) return;
                activeTab = tab;
                scrollPos = Vector2.zero;
                scrollHeight = 9999999f;
            }, activeTab == tab));
        }

        private void DoGeneralTab(Listing_Standard ls)
        {
            ls.CheckboxLabeled("FIPProgression_ExemptRecollapsedNodesFromAutoOpen".Translate(), ref settings.exemptRecollapsedNodesFromAutoOpen);
            ls.Label("FIPProgression_AutoOpenRate".Translate(settings.autoOpenRate.ToString("F1")));
            settings.autoOpenRate = ls.Slider(settings.autoOpenRate, 0f, 1f);

            ls.Gap();
            ls.CheckboxLabeled("FIPProgression_RevealAllInGodMode".Translate(), ref settings.revealAllInGodMode);
            ls.CheckboxLabeled("FIPProgression_RevealMysteryNodeOnHover".Translate(), ref settings.revealMysteryNodeOnHover);

            ls.Gap();
        }

        private void DoGraphTab(Listing_Standard ls)
        {
            ls.CheckboxLabeled("FIPProgression_DynamicScalingMode".Translate(), ref settings.dynamicScalingMode, "FIPProgression_DynamicScalingModeDesc".Translate());
            ls.CheckboxLabeled("FIPProgression_ShowHistoricalPrerequisites".Translate(), ref settings.showHistoricalPrerequisites, "FIPProgression_ShowHistoricalPrerequisitesDesc".Translate());
            ls.CheckboxLabeled("FIPProgression_ZoomToCursor".Translate(), ref settings.zoomToCursor, "FIPProgression_ZoomToCursorDesc".Translate());

            ls.Gap();
            ls.CheckboxLabeled("FIPProgression_StartCollapsed".Translate(), ref settings.startCollapsed);
            ls.CheckboxLabeled("FIPProgression_CollapseOnCompletion".Translate(), ref settings.collapseOnCompletion);
            ls.CheckboxLabeled("FIPProgression_MakeRecollapsedNodesRed".Translate(), ref settings.makeRecollapsedNodesRed);

            var maxNodesStr = settings.maxExpandedNodes <= 0 ? "FIPProgression_Infinite".Translate().ToString() : settings.maxExpandedNodes.ToString();
            ls.Label("FIPProgression_MaxExpandedNodes".Translate(maxNodesStr));
            settings.maxExpandedNodes = (int)ls.Slider(settings.maxExpandedNodes, -1, 100);
        }

        private void DoEmergenceTab(Listing_Standard ls)
        {
            ls.CheckboxLabeled("FIPProgression_EnableTechAdvancement".Translate(), ref settings.enableTechAdvancement);

            string currentAdvancementLabel = settings.advancementTiedTo switch
            {
                AdvancementType.Foundations => "FIPProgression_Foundations".Translate().ToString(),
                AdvancementType.EraCompletion => "FIPProgression_EraCompletion".Translate().ToString(),
                _ => settings.advancementTiedTo.ToString()
            };

            if (ls.ButtonText("FIPProgression_AdvancementTiedTo".Translate(currentAdvancementLabel)))
            {
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    new FloatMenuOption("FIPProgression_Foundations".Translate(), () => settings.advancementTiedTo = AdvancementType.Foundations),
                    new FloatMenuOption("FIPProgression_EraCompletion".Translate(), () => settings.advancementTiedTo = AdvancementType.EraCompletion)
                }));
            }

            if (settings.advancementTiedTo == AdvancementType.EraCompletion)
            {
                ls.Label("FIPProgression_EraCompletionPercentage".Translate(settings.eraCompletionPercentage.ToStringPercent()));
                settings.eraCompletionPercentage = ls.Slider(settings.eraCompletionPercentage, 0.1f, 1f);
            }

            if (ModCompat.IsActive("OskarPotocki.VFE.Tribals"))
            {
                ls.Gap();
                ls.CheckboxLabeled("FIPProgression_DisableVFETribalsAdvancement".Translate(), ref settings.disableVFETribalsAdvancement);
            }

            ls.Gap();
            ls.CheckboxLabeled("FIPProgression_EnableEmergence".Translate(), ref settings.enableEmergence);
            if (!settings.enableEmergence) return;

            ls.CheckboxLabeled("FIPProgression_HideFinishedEmergenceNodes".Translate(), ref settings.hideFinishedEmergenceNodes,
                "FIPProgression_HideFinishedEmergenceNodesDesc".Translate());

            ls.Gap();
            EmergenceCostField(ls, "FIPProgression_EmergenceCostNeolithic", ref settings.emergenceCostNeolithic);
            EmergenceCostField(ls, "FIPProgression_EmergenceCostMedieval", ref settings.emergenceCostMedieval);
            EmergenceCostField(ls, "FIPProgression_EmergenceCostIndustrial", ref settings.emergenceCostIndustrial);
            EmergenceCostField(ls, "FIPProgression_EmergenceCostSpacer", ref settings.emergenceCostSpacer);
            EmergenceCostField(ls, "FIPProgression_EmergenceCostUltra", ref settings.emergenceCostUltra);
            EmergenceCostField(ls, "FIPProgression_EmergenceCostArchotech", ref settings.emergenceCostArchotech);
        }

        private static void EmergenceCostField(Listing_Standard ls, string labelKey, ref float value)
        {
            ls.Label(labelKey.Translate());
            string buffer = value.ToString();
            ls.TextFieldNumeric(ref value, ref buffer);
        }

        private void DoDiscoveryTab(Listing_Standard ls)
        {
            ls.Label("FIPProgression_Discovery_Description".Translate());
            ls.Gap();
            ls.CheckboxLabeled("FIPProgression_Discovery_Enable".Translate(), ref settings.discoveryEnabled);
            ls.CheckboxLabeled("FIPProgression_Discovery_ForThings".Translate(), ref settings.discoveryForThings);
            ls.CheckboxLabeled("FIPProgression_Discovery_ForPawns".Translate(), ref settings.discoveryForPawns);
            ls.CheckboxLabeled("FIPProgression_Discovery_ExcludeStartingScenario".Translate(), ref settings.discoveryExcludeStartingScenario);
            ls.CheckboxLabeled("FIPProgression_Discovery_ExcludeStartingXenotypes".Translate(), ref settings.discoveryExcludeStartingXenotypes);
            ls.CheckboxLabeled("FIPProgression_Discovery_ExcludeStartingAnimals".Translate(), ref settings.discoveryExcludeStartingAnimals);
            ls.CheckboxLabeled("FIPProgression_Discovery_PauseAfterClose".Translate(), ref settings.discoveryPauseAfterClose);
            ls.Gap();
            string muteLabel = settings.discoveryMuteDays == 0
                ? "FIPProgression_Discovery_MuteDaysOff".Translate()
                : "FIPProgression_Discovery_MuteDaysOn".Translate(settings.discoveryMuteDays);
            ls.Label(muteLabel);
            settings.discoveryMuteDays = Mathf.RoundToInt(ls.Slider(settings.discoveryMuteDays, 0f, 30f));
            if (ls.ButtonText(FIP.Progression.Discovery.FIPDiscoveryTracker.IsSnoozed
                ? "FIPProgression_Discovery_CancelSnoozeOn".Translate()
                : "FIPProgression_Discovery_CancelSnoozeOff".Translate()))
            {
                FIP.Progression.Discovery.FIPDiscoveryTracker.CancelSnooze();
            }
            if (Current.Game?.World != null && ls.ButtonText("FIPProgression_Discovery_ResetSave".Translate()))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "FIPProgression_Discovery_ResetConfirm".Translate(),
                    FIP.Progression.Discovery.FIPDiscoveryTracker.Reset));
            }
        }

        private void DoInterfaceTab(Listing_Standard ls)
        {
            ls.CheckboxLabeled("FIPProgression_AutoOpenMenuOnFinish".Translate(), ref settings.autoOpenMenuOnFinish);
            ls.CheckboxLabeled("FIPProgression_ForbidVanillaMenu".Translate(), ref settings.forbidVanillaMenu);
            ls.CheckboxLabeled("FIPProgression_HideUnlockedWithSection".Translate(), ref settings.hideUnlockedWithSection);
            BubbleSettingsDrawer?.Invoke(ls);
        }

        private void DoResetButton(Rect rect)
        {
            var buttonRect = new Rect(rect.xMax - 220f, rect.y, 220f, rect.height);
            if (!Widgets.ButtonText(buttonRect, "FIPProgression_ResetToDefault".Translate())) return;

            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new FloatMenuOption("FIPProgression_ResetThisTab".Translate(TabLabel(activeTab)), delegate
                {
                    ResetTab(activeTab);
                    settings.Write();
                }),
                new FloatMenuOption("FIPProgression_ResetAll".Translate(), ConfirmResetAll),
            }));
        }

        private static void ConfirmResetAll()
        {
            var dialog = Dialog_MessageBox.CreateConfirmation("FIPProgression_ResetAllConfirm".Translate(), ResetAll, true);
            dialog.layer = WindowLayer.Super;
            Find.WindowStack.Add(dialog);
        }

        private static string TabLabel(SettingsTab tab)
        {
            switch (tab)
            {
                case SettingsTab.General: return "FIPProgression_TabGeneral".Translate();
                case SettingsTab.Graph: return "FIPProgression_TabGraph".Translate();
                case SettingsTab.Emergence: return "FIPProgression_TabEmergence".Translate();
                case SettingsTab.Discovery: return "FIPProgression_TabDiscovery".Translate();
                default: return "FIPProgression_TabInterface".Translate();
            }
        }

        private static void ResetAll()
        {
            foreach (SettingsTab tab in Enum.GetValues(typeof(SettingsTab)))
            {
                ResetTab(tab);
            }
            settings.Write();
        }

        private static void ResetTab(SettingsTab tab)
        {
            var d = new FIPProgressionSettings();
            switch (tab)
            {
                case SettingsTab.General:
                    settings.restrictResearchToTechLevel = d.restrictResearchToTechLevel;
                    settings.restrictViewingFutureTechLevels = d.restrictViewingFutureTechLevels;
                    settings.restrictViewingFutureProjects = d.restrictViewingFutureProjects;
                    settings.exemptRecollapsedNodesFromAutoOpen = d.exemptRecollapsedNodesFromAutoOpen;
                    settings.autoOpenRate = d.autoOpenRate;
                    settings.revealAllInGodMode = d.revealAllInGodMode;
                    settings.revealMysteryNodeOnHover = d.revealMysteryNodeOnHover;
                    break;

                case SettingsTab.Graph:
                    settings.dynamicScalingMode = d.dynamicScalingMode;
                    settings.showHistoricalPrerequisites = d.showHistoricalPrerequisites;
                    settings.zoomToCursor = d.zoomToCursor;
                    settings.startCollapsed = d.startCollapsed;
                    settings.neverCollapseFoundations = d.neverCollapseFoundations;
                    settings.collapseOnCompletion = d.collapseOnCompletion;
                    settings.makeRecollapsedNodesRed = d.makeRecollapsedNodesRed;
                    settings.maxExpandedNodes = d.maxExpandedNodes;
                    break;

                case SettingsTab.Emergence:
                    settings.enableTechAdvancement = d.enableTechAdvancement;
                    settings.advancementTiedTo = d.advancementTiedTo;
                    settings.eraCompletionPercentage = d.eraCompletionPercentage;
                    settings.disableVFETribalsAdvancement = d.disableVFETribalsAdvancement;
                    settings.enableEmergence = d.enableEmergence;
                    settings.hideFinishedEmergenceNodes = d.hideFinishedEmergenceNodes;
                    settings.emergenceCostNeolithic = d.emergenceCostNeolithic;
                    settings.emergenceCostMedieval = d.emergenceCostMedieval;
                    settings.emergenceCostIndustrial = d.emergenceCostIndustrial;
                    settings.emergenceCostSpacer = d.emergenceCostSpacer;
                    settings.emergenceCostUltra = d.emergenceCostUltra;
                    settings.emergenceCostArchotech = d.emergenceCostArchotech;
                    break;

                case SettingsTab.Discovery:
                    settings.discoveryEnabled = d.discoveryEnabled;
                    settings.discoveryForThings = d.discoveryForThings;
                    settings.discoveryForPawns = d.discoveryForPawns;
                    settings.discoveryExcludeStartingScenario = d.discoveryExcludeStartingScenario;
                    settings.discoveryExcludeStartingXenotypes = d.discoveryExcludeStartingXenotypes;
                    settings.discoveryExcludeStartingAnimals = d.discoveryExcludeStartingAnimals;
                    settings.discoveryPauseAfterClose = d.discoveryPauseAfterClose;
                    settings.discoveryMuteDays = d.discoveryMuteDays;
                    break;

                default:
                    settings.autoOpenMenuOnFinish = d.autoOpenMenuOnFinish;
                    settings.forbidVanillaMenu = d.forbidVanillaMenu;
                    settings.hideUnlockedWithSection = d.hideUnlockedWithSection;
                    settings.bubbleColorScheme = d.bubbleColorScheme;
                    break;
            }
        }

        public override void WriteSettings()
        {
            base.WriteSettings();
        }

        public override string SettingsCategory() => Content.Name;
    }
}
