using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace FEP.MiniMod.TechTree.V1
{
    internal static class EraProgression
    {
        internal static readonly string[] Robots = { "BasicMechtech", "StandardMechtech", "HighMechtech", "UltraMechtech", "RobCo_OS" };
        private static readonly TechLevel[] Ages = { TechLevel.Neolithic, TechLevel.Medieval, TechLevel.Industrial, TechLevel.Spacer, TechLevel.Ultra };
        private static readonly HashSet<string> WarmWater = new HashSet<string> { "Plumbing", "LogBoilers", "CentralHeating", "GeothermalHeating", "Saunas", "ModernFixtures", "ElectricPumps", "AdvancedShowers", "AdvancedToilets", "HotTubs", "LargeWaterPumps", "DeepWells", "WashingMachines", "WaterFiltration", "SepticTanks", "SewageTreatment", "SwimmingPools", "Irrigation", "FireSuppression" };
        private static ResearchProjectDef Get(string id) => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id);
        private static bool Quest(Def d) => (d.modContentPack?.PackageId ?? "").StartsWith("vanillaquestsexpanded.", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("VQE_") || d.defName.StartsWith("VQEA_");
        private static bool Ship(Def d) => !Quest(d) && (d.defName.Contains("Gravtech") || d.defName == "OrbitalTech" || d.defName.StartsWith("VGE_") || d.defName.Contains("Gravship") || d.defName == "VGE_VacCheckpoint" || (d.modContentPack?.PackageId ?? "").IndexOf("complementaryodyssey", StringComparison.OrdinalIgnoreCase) >= 0);
        private static bool LateShip(Def d) => d.defName.Contains("Compact") || d.defName.Contains("Advanced") || d.defName == "CO_HighGravtech" || d.defName == "VGE_GravshipLiving";
        internal static TechLevel MinimumAge(Def d) => Ship(d) ? (LateShip(d) ? TechLevel.Ultra : TechLevel.Spacer) : TechLevel.Undefined;
        private static void Parent(ResearchProjectDef r, params string[] ids)
        {
            if (r == null) return;
            r.prerequisites = ids.Select(Get).Where(x => x != null && x != r).ToList();
            r.hiddenPrerequisites = new List<ResearchProjectDef>();
        }
        internal static void ConfigureResearch(List<ResearchProjectDef> all)
        {
            foreach (var r in all.Where(x => !Quest(x)))
            {
                if (WarmWater.Contains(r.defName)) r.techLevel = TechLevel.Industrial;
                if (Ship(r)) r.techLevel = LateShip(r) ? TechLevel.Ultra : TechLevel.Spacer;
            }
            for (int i = 0; i < Robots.Length; i++)
            {
                var r = Get(Robots[i]); if (r == null) continue;
                r.techLevel = Ages[i]; Parent(r, i == 0 ? "VFET_Culture" : Robots[i - 1]);
            }
            foreach (var r in all.Where(x => x.defName.StartsWith("RobCo_Choice_"))) { r.techLevel = TechLevel.Ultra; Parent(r, "RobCo_OS"); }
            // Mechanoid Upgrades has three upgrade families plus a fabrication project.
            var tiers = new Dictionary<string, int>();
            foreach (var r in all.Where(x => x.defName.StartsWith("MU_")))
            {
                int tier = r.defName.Contains("Advanced") || r.defName == "MU_ShieldBooster" ? 3 : r.defName.Contains("Standard") || new[] { "MU_UpgradeFabricator", "MU_AcidSynthesis", "MU_CommandExtenders", "MU_JumpLauncher" }.Contains(r.defName) ? 2 : 1;
                tiers[r.defName] = tier; r.techLevel = Ages[tier];
            }
            foreach (var r in all.Where(x => tiers.ContainsKey(x.defName)))
            {
                int tier = tiers[r.defName];
                string root = tier == 1 ? "MU_BasicUpgrades" : tier == 2 ? "MU_StandardUpgrades" : "MU_AdvancedUpgrades";
                var old = (r.prerequisites ?? new List<ResearchProjectDef>()).Where(x => x != null && x.defName.StartsWith("MU_") && x != r).ToList();
                // The root cannot require its own descendants; each tier explicitly needs robotics.
                if (r.defName == root) Parent(r, Robots[tier]);
                else { Parent(r, root); foreach (var p in old) if (!r.prerequisites.Contains(p)) r.prerequisites.Add(p); }
            }
            var basic = Get("BasicGravtech"); if (basic != null) Parent(basic, "MicroelectronicsBasics");
            var plumbing = Get("Plumbing"); if (plumbing != null) Parent(plumbing, "Electricity");
            var boilers = Get("LogBoilers"); if (boilers != null) Parent(boilers, "Plumbing");
        }
        private static int RobotRecipe(RecipeDef r)
        {
            string id = r.defName.ToLowerInvariant();
            if (!id.StartsWith("robco_")) return -1;
            if (new[] { "synth", "libertyprime", "warmachine", "pacificator", "thinktank", "securitron", "roboscorpion", "liberator", "scurrybot" }.Any(id.Contains)) return 4;
            if (id.Contains("assaultron") || id.Contains("sentrybot")) return 3;
            if (id.Contains("cyberdog") || id.Contains("robobrain")) return 2;
            if (new[] { "mister", "missnanny" }.Any(id.Contains)) return 1;
            if (new[] { "protectron", "eyebot", "collectron", "constructron", "factotron", "utilitron" }.Any(id.Contains)) return 0;
            return -1;
        }
        private static void Add(ThingDef b, ResearchProjectDef r)
        {
            if (r == null) return;
            b.researchPrerequisites = b.researchPrerequisites ?? new List<ResearchProjectDef>();
            if (!b.researchPrerequisites.Contains(r)) b.researchPrerequisites.Add(r);
        }
        private static bool Depends(ResearchProjectDef child, ResearchProjectDef parent, HashSet<ResearchProjectDef> seen = null)
        {
            if (child == parent) return true;
            if (seen == null) seen = new HashSet<ResearchProjectDef>();
            return seen.Add(child) && (child.prerequisites ?? new List<ResearchProjectDef>()).Concat(child.hiddenPrerequisites ?? new List<ResearchProjectDef>()).Any(x => Depends(x, parent, seen));
        }
        internal static void ConfigureAssets(List<ThingDef> buildings, List<RecipeDef> recipes)
        {
            foreach (var plant in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null && x.plant.Sowable && Ship(x)))
            {
                var research = Get("BasicGravtech");
                plant.plant.sowResearchPrerequisites = plant.plant.sowResearchPrerequisites ?? new List<ResearchProjectDef>();
                if (research != null && !plant.plant.sowResearchPrerequisites.Contains(research)) plant.plant.sowResearchPrerequisites.Add(research);
            }
            foreach (var r in recipes.Where(x => !Quest(x)))
            {
                int tier = RobotRecipe(r);
                if (tier >= 0)
                {
                    var req = (r.researchPrerequisites ?? new List<ResearchProjectDef>()).Concat(r.researchPrerequisite == null ? Enumerable.Empty<ResearchProjectDef>() : new[] { r.researchPrerequisite }).Where(x => !Robots.Contains(x.defName)).Distinct().ToList();
                    r.researchPrerequisite = Get(Robots[tier]); r.researchPrerequisites = req;
                }
                else if (Ship(r) || (r.products?.Any(x => Ship(x.thingDef)) ?? false))
                {
                    var tech = Get((LateShip(r) || (r.products?.Any(x => LateShip(x.thingDef)) ?? false)) ? "VGE_CompactWorkspaces" : "BasicGravtech");
                    r.researchPrerequisites = r.researchPrerequisites ?? new List<ResearchProjectDef>();
                    if (tech != null && r.researchPrerequisite != tech && !r.researchPrerequisites.Contains(tech)) r.researchPrerequisites.Add(tech);
                }
            }
            var powerOnly = new Dictionary<ResearchProjectDef, bool>();
            foreach (var b in buildings)
                foreach (var p in b.researchPrerequisites ?? new List<ResearchProjectDef>())
                {
                    bool powered = b.comps?.OfType<CompProperties_Power>().Any(x => x.basePowerConsumption > 0f) ?? false;
                    powerOnly[p] = (!powerOnly.ContainsKey(p) || powerOnly[p]) && powered;
                }
            foreach (var b in buildings.Where(x => !Quest(x)))
            {
                if (Ship(b)) Add(b, Get(LateShip(b) ? "VGE_CompactWorkspaces" : "BasicGravtech"));
                // Consumption, not generation: early wind/water and early robotics remain possible.
                bool consumes = b.comps?.OfType<CompProperties_Power>().Any(x => x.basePowerConsumption > 0f) ?? false;
                var req = b.researchPrerequisites ?? new List<ResearchProjectDef>();
                if (consumes && req.Count > 0)
                {
                    var electricity = Get("Electricity");
                    if (electricity != null)
                    {
                        // Only the station's latest production tier needs power. Earlier manual
                        // tailoring/smithing conditions must not become electrical technologies.
                        foreach (var project in req.Where(x => x.techLevel >= TechLevel.Neolithic && x.techLevel == req.Max(y => y.techLevel)).ToList())
                        {
                            var gate = project.techLevel <= TechLevel.Neolithic ? electricity : project.techLevel == TechLevel.Medieval ? electricity : project.techLevel == TechLevel.Industrial ? Get("FIP_Production_ElectricStove") : Get("SpacerElectronics");
                            // A mixed furniture project also contains unpowered beds/chairs.
                            // Only its powered variants receive the extra content condition.
                            if (gate != null) Add(b, gate);
                            bool electricalProject = Robots.Contains(project.defName) || (powerOnly.ContainsKey(project) && powerOnly[project]);
                            if (electricalProject && gate != null && gate != project && !Depends(project, gate) && !Depends(gate, project))
                            {
                                project.prerequisites = project.prerequisites ?? new List<ResearchProjectDef>();
                                project.prerequisites.Add(gate);
                            }
                        }
                        Add(b, electricity);
                    }
                }
            }
        }
        internal static void Validate(List<ThingDef> buildings, List<RecipeDef> recipes)
        {
            for (int i = 0; i < Robots.Length; i++)
            {
                var r = Get(Robots[i]); if (r != null && r.techLevel != Ages[i]) throw new InvalidOperationException("Incorrect robotics age: " + r.defName);
            }
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs.Where(x => x.defName.StartsWith("MU_")))
            {
                string root = r.techLevel == TechLevel.Medieval ? "MU_BasicUpgrades" : r.techLevel == TechLevel.Industrial ? "MU_StandardUpgrades" : "MU_AdvancedUpgrades";
                string parent = r.defName == root ? Robots[Array.IndexOf(Ages, r.techLevel)] : root;
                if (Get(parent) != null && !Depends(r, Get(parent))) throw new InvalidOperationException("Upgrade missing robot/tier prerequisite: " + r.defName);
            }
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs.Where(x => Ship(x)))
                if (r.techLevel < TechLevel.Spacer) throw new InvalidOperationException("Early gravship research: " + r.defName);
            foreach (var r in recipes.Where(x => RobotRecipe(x) >= 0))
                if (r.researchPrerequisite != Get(Robots[RobotRecipe(r)])) throw new InvalidOperationException("Incorrect robot recipe tier: " + r.defName);
            foreach (var b in buildings.Where(x => !Quest(x)))
            {
                var req = b.researchPrerequisites ?? new List<ResearchProjectDef>();
                if (Ship(b) && !req.Any(x => x.techLevel >= TechLevel.Spacer)) throw new InvalidOperationException("Early gravship building: " + b.defName);
                if ((b.comps?.OfType<CompProperties_Power>().Any(x => x.basePowerConsumption > 0) ?? false) && !req.Contains(Get("Electricity"))) throw new InvalidOperationException("Powered building without electricity: " + b.defName);
            }
        }
    }
}
