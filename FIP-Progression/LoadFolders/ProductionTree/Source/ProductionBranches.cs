using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Verse;

namespace FEP.MiniMod.TechTree.V1
{
    internal static partial class ProductionTreeBuilder
    {
        private const int MaxBranchChildren = 10;
        private static readonly Dictionary<string, string> BranchParents = new Dictionary<string, string>();
        private static readonly List<string> BranchChanges = new List<string>();
        private static void AliasAsset(Def asset, ResearchProjectDef gate)
        {
            string old = "FIP_Production_" + asset.defName;
            if (old != gate.defName) ResearchAliases[old] = gate.defName;
        }
        private static void GateBuilding(ThingDef asset, ResearchProjectDef gate)
        {
            if (asset == null || gate == null || QuestContent(asset)) return;
            asset.researchPrerequisites = new List<ResearchProjectDef> { gate };
            AliasAsset(asset, gate); Register(asset, new[] { gate });
        }
        private static void GateRecipe(RecipeDef asset, ResearchProjectDef gate, bool preserve = false)
        {
            if (asset == null || gate == null || QuestContent(asset)) return;
            var old = preserve ? Requirements(asset) : new List<ResearchProjectDef>();
            asset.researchPrerequisite = gate; asset.researchPrerequisites = old.Where(x => x != gate).ToList();
            AliasAsset(asset, gate); Register(asset, new[] { gate });
        }
        private static ResearchProjectDef Family(string label, TechLevel age, string role, string parent, params string[] ids)
        {
            var assets = ids.Select(id => (Def)DefDatabase<ThingDef>.GetNamedSilentFail(id) ?? DefDatabase<RecipeDef>.GetNamedSilentFail(id)).Where(x => x != null).ToList();
            if (assets.Count == 0) return null;
            var gate = Create("BranchFamily|" + label, label, age, role, assets[0]);
            BranchParents[gate.defName] = parent;
            foreach (var asset in assets)
            {
                if (asset is ThingDef b) GateBuilding(b, gate);
                else GateRecipe((RecipeDef)asset, gate);
            }
            return gate;
        }
        private static void ConfigureGroupedBranches(List<ThingDef> buildings, List<RecipeDef> recipes)
        {
            SetSemanticRoles();
            var neo = TechLevel.Neolithic; var ind = TechLevel.Industrial; var spacer = TechLevel.Spacer;
            Family("Earthen Walls", neo, "Construction", "FIP_Production_Make_Clay", "DV_BasicClayWall", "DV_CobbClayWall");
            Family("Tribal Ritual Flooring", neo, "Culture", "VFET_Culture", "AnimalistSlab_Broad", "AnimalistSlab_Medium", "TotemicSlab_Broad", "TotemicSlab_Medium", "MorbidSlab_Broad", "MorbidSlab_Medium");
            Family("Sacred Wasteland Sites", neo, "Culture", "FIP_Production_AnimalistSlab_Broad", "Dryad_GauranlenShrine_Large", "Dryad_GauranlenShrine_Small", "NatureShrine_Large", "NatureShrine_Small", "Dryad_VikingShrine");
            Family("Funeral Rites", neo, "Culture", "VFET_Culture", "BurnPit", "Grave", "CremateCorpse");
            Family("Wasteland Sculpture", neo, "Culture", "VFET_Culture", "Make_SculptureSmall", "Make_SculptureLarge", "Make_SculptureGrand", "Make_SculptureTerror", "Make_Statue");
            Family("Timber Stockpiles", neo, "Resources", "VFET_Mining", "ASF_LargeLogPile", "ASF_SmallLogPile");
            Family("Sheltered Stores", neo, "Furniture", "FIP_Production_ASF_StoragePit", "ASF_CellarWood", "ASF_StorageTent");
            Family("Salvaged Building Frames", ind, "Construction", "HeavyBridges", "KK_DoorCenterPanel", "KK_DoorPanels", "RB_DoubleDoor", "RB_RusticWall");
            Family("Reinforced Firing Positions", ind, "Defense", "FCP_Research_Wasteland_Security", "HRK_FineEmbrasure", "HRK_RusticEmbrasure");
            Family("Genome Sampling Tools", spacer, "Genetics", "GR_GeneticEngineering", "GR_CraftGenomeExcavator", "GR_CraftCosmicHorrorsExcavator");
            Family("Livestock Genomes", spacer, "Genetics", "FIP_Production_GR_CraftGenomeExcavator", "GR_DuplicateEquineGenome", "GR_DuplicateMuffaloGenome", "GR_DuplicateBoomalopeGenome", "GR_ExtractGenesMuffalo", "GR_ExtractGenesBoomalope");
            Family("Wild Mammal Genomes", spacer, "Genetics", "FIP_Production_GR_CraftGenomeExcavator", "GR_DuplicateCanineGenome", "GR_DuplicateFelineGenome", "GR_DuplicateUrsineGenome", "GR_DuplicateRodentGenome", "GR_ExtractGenesCanine", "GR_ExtractGenesFeline", "GR_ExtractGenesBear", "GR_ExtractGenesRodent");
            Family("Avian and Reptile Genomes", spacer, "Genetics", "FIP_Production_GR_CraftGenomeExcavator", "GR_DuplicateAvianGenome", "GR_DuplicateReptileGenome", "GR_ExtractGenesBird");
            Family("Power Armor Restoration", TechLevel.Ultra, "Tailoring", "FCP_Research_Power_Armor_Applications", recipes.Where(x => x.defName.StartsWith("FCP_Paint_Apparel_") && x.defName.Contains("Restore")).Select(x => x.defName).ToArray());
            Family("Unity Vestments", spacer, "Tailoring", "GR_GeneticMechahybridization", "Make_WestTek_Apparel_UnityHood", "Make_WestTek_Apparel_UnityRobe");
            foreach (var b in buildings)
            {
                string id = b.defName;
                string existing = id == "AnimalSleepingSpot" || id == "CaravanPackingSpot" || id == "LitterBox" ? "VFET_AnimalHandling" :
                    new[] { "SleepingSpot", "DoubleSleepingSpot", "BabySleepingSpot", "VFET_SittingSpot" }.Contains(id) ? "VFET_Furniture" :
                    new[] { "MarriageSpot", "MeditationSpot", "PartySpot", "RitualSpot" }.Contains(id) ? "VFET_Culture" :
                    id.StartsWith("RusticRug_") ? "RR_Rugs" : id.StartsWith("SpikecoreFloorStar_") ? "VFE_Res_Rugs" :
                    id == "DV_ClayTurningTable" || id == "ASF_CoveredClayPot" || id == "ASF_UncoveredClayPot" ? "VFE_Res_Pottery" :
                    id == "Nej_TribalCrib" ? "RR_Furniture" : id == "VME_MechanoidEffigy" ? "HighMechtech" :
                    id == "PatientLandingSpot" ? "HospitalBed" : id == "VEF_OutpostDeliverySpot" ? "MicroelectronicsBasics" :
                    id == "VFEArch_InvisibleFence" ? "FCP_Research_Wasteland_Security" :
                    id == "SeedPackingCraftingSpot" ? "Ferny_SeedPackingBench" : null;
                if (existing != null) GateBuilding(b, Get(existing));
            }
            foreach (var r in recipes)
            {
                string id = r.defName;
                string existing = id == "Make_DV_Pots" ? "VFE_Res_Pottery" :
                    id == "FCP_Recipe_RepairClothing" || id == "VPE_WeaveClothFromMycothread" ? "FCP_Research_Apparel_Production" :
                    id == "FCP_Recipe_RepairArmor" ? "FCP_Research_Armor_Production" :
                    id == "Make_FCP_Apparel_Lab_Coat_Followers" || id == "Make_FCP_Apparel_Bright_Brotherhood_Robe" ? "ComplexClothing" :
                    id == "Make_FCP_Apparel_Robes_of_Atom" ? "FCP_Research_Armor_Production" :
                    id == "SmashCorpseMechanoid" ? "VFET_Mining" : id == "ButcherCorpseMechanoid" ? "AM_RecyclingAssembly" :
                    id == "VBE_MixLemonade" ? "Brewing" : id == "VME_Make_TackleBox" ? "Fishing" :
                    id.StartsWith("Smelt") || id == "DestroyApparel" || id == "DestroyWeapon" || id == "ExtractMetalFromSlag" ? "Smithing" :
                    id == "Make_Apparel_BabyTribal" ? "VFET_Tribalwear" :
                    id == "Make_Apparel_TortureCrown" ? "PlateArmor" : id == "Make_ComponentIndustrial" ? "Fabrication" :
                    id.StartsWith("MakeVGE_OxyalgaePlantSeedBundle") ? "BasicGravtech" :
                    id == "Make_Pila" || id == "Make_WestTek_BehemothFireHydrantClub" ? "FCP_Research_Makeshift_Weapons" :
                    id == "Make_Wort" ? "Brewing" : id.StartsWith("Make_SmokeleafJoint") ? "PsychoidBrewing" : null;
                if (existing != null && Requirements(r).Count == 0) GateRecipe(r, Get(existing));
                // Same-quality dishes share their culinary progression, irrespective of mod.
                if (id.StartsWith("VCE_CookSushi_") && Requirements(r).Count == 0)
                    GateRecipe(r, CookingTier(id.Contains("Gourmet") ? 3 : id.Contains("Lavish") ? 2 : id.Contains("Fine") ? 1 : 0, r));
            }
            ConfigureElectricalBranches(buildings);
            WeaponWorkshop("Sidearm Mechanisms", "BlowbackOperation", "Make_Gun_Revolver", "Make_Gun_Autopistol");
            WeaponWorkshop("Rifle Actions", "Gunsmithing", "Make_Gun_BoltActionRifle");
            WeaponWorkshop("Shotgun Crafting", "Gunsmithing", "Make_Gun_PumpShotgun");
            WeaponWorkshop("Automatic Shotguns", "GasOperation", "Make_Gun_ChainShotgun");
            WeaponWorkshop("Compact Automatic Arms", "GasOperation", "Make_Gun_MachinePistol", "Make_Gun_HeavySMG");
            WeaponWorkshop("Assault Weapon Engineering", "PrecisionRifling", "Make_Gun_AssaultRifle");
            WeaponWorkshop("Support Machine Guns", "GasOperation", "Make_Gun_LMG");
            WeaponWorkshop("Rotary Weapon Engineering", "MultibarrelWeapons", "Make_Gun_Minigun");
            WeaponWorkshop("Support Launchers", "Gunsmithing", "Make_Gun_IncendiaryLauncher", "Make_Gun_SmokeLauncher", "Make_Gun_EmpLauncher");
            WeaponWorkshop("Precision Arms", "PrecisionRifling", "Make_Gun_SniperRifle");
        }
        private static void WeaponWorkshop(string label, string parent, params string[] recipes)
        {
            var assets = recipes.Select(x => DefDatabase<RecipeDef>.GetNamedSilentFail(x)).Where(x => x != null).ToList();
            if (assets.Count == 0) return;
            var project = Create("WeaponFamily|" + label, label, TechLevel.Industrial, "Weapons", assets[0]);
            BranchParents[project.defName] = parent;
            foreach (var r in assets) GateRecipe(r, project, true);
        }
        private static void ConfigureElectricalBranches(List<ThingDef> buildings)
        {
            var electricity = Get("Electricity"); if (electricity == null) return;
            electricity.techLevel = TechLevel.Neolithic; BranchParents["Electricity"] = "VFET_Mining";
            var batteries = Get("Batteries");
            if (batteries != null) { batteries.techLevel = TechLevel.Industrial; BranchParents["Batteries"] = "FIP_Production_ElectricStove"; }
            var stove = DefDatabase<ThingDef>.GetNamedSilentFail("ElectricStove"); if (stove == null) return;
            var grid = Create("Power|SettlementGrid", "Settlement Electrification", TechLevel.Industrial, "Power", stove);
            BranchParents[grid.defName] = "Smithing";
            foreach (var b in buildings.Where(x => !QuestContent(x)))
            {
                var req = b.researchPrerequisites ?? new List<ResearchProjectDef>();
                bool early = new[] { "StandingLamp", "WallLamp", "PowerConduit", "AM_ElectricalBox" }.Contains(b.defName);
                if (early) { GateBuilding(b, electricity); continue; }
                if (!req.Contains(electricity)) continue;
                // Moving the basic circuit technology must not move freezers or powered factories into Tribal.
                b.researchPrerequisites = req.Select(x => x == electricity ? grid : x).Distinct().ToList();
            }
            foreach (string id in new[] { "ElectricSmithy", "ElectricTailoringBench", "DV_IndustrialClayTurningTable" })
            {
                var b = DefDatabase<ThingDef>.GetNamedSilentFail(id);
                if (b != null && !b.researchPrerequisites.Contains(grid)) b.researchPrerequisites.Add(grid);
            }
            var powerSwitch = DefDatabase<ThingDef>.GetNamedSilentFail("PowerSwitch");
            if (powerSwitch != null) GateBuilding(powerSwitch, electricity);
            BranchParents["BasicMechtech"] = "Electricity";
            BranchParents["FCP_Research_Wasteland_Wind_Turbines"] = "Electricity";
        }
        private static void LinkBranch(string childId, string parentId)
        {
            var child = Get(childId); var parents = parentId.Split(';').Select(Get).Where(x => x != null).ToList();
            if (child == null || parents.Count == 0 || parents.Any(p => p == child || Reaches(p, child) || child.techLevel < p.techLevel || (int)child.techLevel - (int)p.techLevel > 1)) return;
            child.prerequisites = parents; child.hiddenPrerequisites = new List<ResearchProjectDef>();
            BranchChanges.Add(child.defName + " <- " + string.Join(";", parents.Select(p => p.defName)));
        }
        private static void StructureBranches()
        {
            foreach (var pair in BranchParents) LinkBranch(pair.Key, pair.Value);
            foreach (var pair in new[] {
                new[] { "FIP_Production_Make_Clay", "VFET_Mining" }, new[] { "VFE_Res_Pottery", "FIP_Production_Make_Clay" },
                new[] { "FIP_Production_PrimitiveWell", "VFET_Cultivation" }, new[] { "FIP_Production_PitLatrine", "FIP_Production_PrimitiveWell" },
                new[] { "FIP_Production_WashBucket", "FIP_Production_PitLatrine" }, new[] { "SewageSludgeComposting", "FIP_Production_PitLatrine" },
                new[] { "FIP_Production_ASF_MeatRack", "FIP_Production_TableButcher" }, new[] { "Pemmican", "FIP_Production_TableButcher" },
                new[] { "FIP_Production_ASF_StoragePit", "MF_BasicFurniture" }, new[] { "FIP_Production_ASF_WovenBasket", "FCP_Research_Apparel_Production" },
                new[] { "RR_Rugs", "FCP_Research_Apparel_Production" }, new[] { "VFE_Res_Rugs", "RR_Rugs" }, new[] { "CarpetMaking", "VFE_Res_Rugs" },
                new[] { "VFE_Res_WallCarvings", "FIP_Production_Make_SculptureSmall" }, new[] { "VFE_Res_Obelisk", "VFE_Res_WallCarvings" },
                new[] { "VFE_Res_Statues", "FIP_Production_Make_SculptureSmall" }, new[] { "VFE_Res_Monuments", "VFE_Res_Statues" },
                new[] { "FIP_Production_VFET_FloorPainting", "FIP_Production_DV_BasicClayWall" }, new[] { "FIP_Production_AM_ADI", "FIP_Production_VFET_FloorPainting" },
                new[] { "Ferny_SeedPackingBench", "FCP_Research_Basic_Agriculture" }, new[] { "PassiveCooler", "FIP_Production_PrimitiveWell" },
                new[] { "Brewing", "FIP_Production_FueledStove" }, new[] { "FIP_Production_Nej_TribalCrib", "ComplexFurniture" },
                new[] { "FIP_Production_SmashCorpseMechanoid", "VFET_Mining" }, new[] { "FIP_Production_UV_DissectEnty", "VFET_Medicine" },
                new[] { "VCE_CheeseMaking", "Pemmican" }, new[] { "VFEM2_Wine", "Brewing" }, new[] { "VCE_Grilling", "FIP_Production_ASF_MeatRack" },
                new[] { "FIP_Production_PatientLandingSpot", "HospitalBed" }, new[] { "FIP_Production_VEF_OutpostDeliverySpot", "MicroelectronicsBasics" },
                new[] { "FIP_Production_VME_Obelisk", "VFE_Res_Monuments" },
                new[] { "FCP_Research_Power_Armor_Training", "FCP_Research_Power_Armor_Applications" },
                new[] { "FCP_Research_Power_Paints_Abraxo", "FCP_Research_Power_Armor_Applications" }, new[] { "FCP_Research_Power_Paints_SugarBombs", "FCP_Research_Power_Armor_Applications" },
                new[] { "FCP_Research_Hotrodder_FlameJob", "FCP_Research_Power_Armor_Applications" }, new[] { "FCP_Research_Hotrodder_Hotpink", "FCP_Research_Power_Armor_Applications" }, new[] { "FCP_Research_Hotrodder_SharkPaint", "FCP_Research_Power_Armor_Applications" },
                new[] { "FCP_Research_Enclave_Basic_Equipment", "FCP_Research_Power_Armor_Applications" }, new[] { "FCP_Research_Blueprint_PowerArmorAssaultRifle", "FCP_Research_Enclave_Basic_Equipment" },
                new[] { "MolecularAnalysis", "GR_GeneticMechahybridization" }, new[] { "NeuralComputation", "MolecularAnalysis" }, new[] { "FleshShaping", "MolecularAnalysis" },
                new[] { "HealingFactors", "FleshShaping" }, new[] { "SkinHardening", "FleshShaping" }, new[] { "CircadianInfluence", "NeuralComputation" },
                new[] { "FIP_Production_Make_FCP_Apparel_Bright_Brotherhood_Robe", "Devilstrand" },
                new[] { "DeepDrilling", "MicroelectronicsBasics" }, new[] { "GroundPenetratingScanner", "DeepDrilling" }, new[] { "LongRangeMineralScanner", "GroundPenetratingScanner" }, new[] { "MoisturePump", "DeepDrilling" },
                new[] { "MedicineProduction", "MultiAnalyzer" }, new[] { "HospitalBed", "MedicineProduction" }, new[] { "Biosculpting", "MultiAnalyzer" }, new[] { "NeuralSupercharger", "Biosculpting" },
                new[] { "Xenogermination", "MicroelectronicsBasics" }, new[] { "GeneProcessor", "Xenogermination" }, new[] { "GrowthVats", "GeneProcessor" }, new[] { "BrainWiring", "Bionics" }, new[] { "SpecializedLimbs", "Bionics" },
                new[] { "HunterDrones", "HighMechtech" }, new[] { "HeavyTurrets", "GunTurrets" }, new[] { "TurretPack", "GunTurrets" }, new[] { "MultibarrelWeapons", "PrecisionRifling" },
                new[] { "CompactWeaponry", "ChargedShot" }, new[] { "VFE_AdvancedPowerSources", "SolarPanels" }, new[] { "VFE_NuclearPower", "VFE_AdvancedPowerSources" },
                new[] { "FlatscreenTelevision", "TubeTelevision" }, new[] { "TubeTelevision", "MicroelectronicsBasics" }, new[] { "FIP_Production_CashRegister_CashRegister", "TubeTelevision" },
                new[] { "AncientHydroponicTechniques", "Hydroponics" }, new[] { "BasicGravtech", "VVE_AerialVehicles" }, new[] { "TransportPod", "VVE_AerialVehicles" },
                new[] { "FCP_Research_Crafting_Stations", "Machining" }, new[] { "FCP_Research_Wasteland_Electronics", "TubeTelevision" },
                new[] { "ColoredLights", "TubeTelevision" }, new[] { "GeothermalPower", "BiofuelRefining" }, new[] { "ToxifierGenerator", "BiofuelRefining" }, new[] { "VBE_Printing", "VBE_Writing" },
                new[] { "VFE_IndustrialGenerators", "BiofuelRefining" }, new[] { "VFE_TidalPower", "VFE_IndustrialGenerators" },
                new[] { "VCE_SoupCooking", "FCP_Research_Advanced_Food_Production" }, new[] { "VCE_DeepFrying", "FCP_Research_Advanced_Food_Production" },
                new[] { "FIP_Production_HoldingSpot", "SterileMaterials" }, new[] { "FIP_Production_VFEArch_InvisibleFence", "FCP_Research_Wasteland_Security" },
                new[] { "FIP_Production_SalvagedFrames", "HeavyBridges" },
                new[] { "Harpsichord", "Harp" }, new[] { "RoyalApparel", "ComplexClothing" }, new[] { "VBE_Writing", "VFE_Res_WallCarvings" }, new[] { "VFES_SiegeEquipment", "VFEM2_Matchlocks" },
                new[] { "LongBlades", "FCP_Research_Makeshift_Weapons" }, new[] { "VHGE_GasExtraction", "BiofuelRefining" }, new[] { "Hydroponics", "Irrigation" },
                new[] { "ToxGas", "DrugProduction" }, new[] { "SmokepopBelt", "IEDs" }, new[] { "SterileMaterials", "DrugProduction" }, new[] { "FCP_Research_NCR_Standard_Trooper_Corps", "FlakArmor" },
                new[] { "FCP_Research_Wasteland_Security", "HeavyBridges" }, new[] { "VFE_Res_Sprinkler", "Irrigation" }, new[] { "AirConditioning", "FIP_Production_ElectricStove" },
                new[] { "VFE_Res_Wallpapers", "FIP_Production_AM_ADI" }, new[] { "VBE_EspressoMachine", "FCP_Research_Advanced_Food_Production" }, new[] { "AM_RecyclingAssembly", "VRecyclingE_BasicRecycling" },
                new[] { "VFE_Manufacturing", "FCP_Research_Crafting_Stations" }, new[] { "VFE_BasicFactories", "VFE_Manufacturing" }, new[] { "VFE_ComplexFactories", "VFE_BasicFactories" },
                new[] { "Aqua_Filter", "WaterFiltration" }, new[] { "Aqua_TemperatureControl", "AirConditioning" }, new[] { "Autodoors", "MicroelectronicsBasics" }, new[] { "Prosthetics", "MedicineProduction" },
                new[] { "FCP_Research_Honey_Mesquite_Sowing", "FCP_Research_Advanced_Agriculture" }, new[] { "GR_GeneticAlteration", "GR_GeneticEngineering" }, new[] { "WestTek_FlatwormMutation", "GR_GeneticAlteration" },
                new[] { "Bionics", "Prosthetics" }, new[] { "HygieneBionics", "Bionics" }, new[] { "Archogenetics", "GeneProcessor" }, new[] { "ReconArmor", "FlakArmor" }, new[] { "CataphractArmor", "ReconArmor" },
                new[] { "FCP_Research_BoS_Initiate_Equipment", "ReconArmor" }, new[] { "ChargedShot", "PrecisionRifling" }, new[] { "Gunlink", "PrecisionRifling" }, new[] { "VFE_Res_Holograms", "FlatscreenTelevision" },
                new[] { "VVE_ComplexVehicles", "VVE_BasicVehicles" }, new[] { "VVE_CombatVehicles", "VVE_ComplexVehicles" }, new[] { "VVE_AerialVehicles", "VVE_ComplexVehicles" }, new[] { "FCP_Vertibird_Construction", "VVE_AerialVehicles" },
                new[] { "FCP_Research_Automated_Defenses", "GunTurrets" }, new[] { "FCP_Research_Fabricated_Walls_And_Security", "FCP_Research_Wasteland_Security" }, new[] { "FCP_Legion_Advanced_Equipment", "FCP_Legion_Basic_Equipment" },
                new[] { "VFED_ImperialDefenses", "GunTurrets" }, new[] { "VFED_ImperialWarSolutions", "VFED_ImperialDefenses" }, new[] { "ToxFiltration", "WaterFiltration" },
                new[] { "UltraMechtech", "HighMechtech;SpacerElectronics" }, new[] { "RobCo_OS", "UltraMechtech" }, new[] { "AsteroidCryoMining", "OrbitalTech" },
                new[] { "SpacerHygieneRecycling", "SewageTreatment" }, new[] { "VRecyclingE_ComplexRecycling", "VRecyclingE_BasicRecycling" }, new[] { "VFE_AdvancedBatteries", "VFE_AdvancedPowerSources" },
                new[] { "VFES_RepulsorTechnology", "StandardGravtech" }, new[] { "VFE_Res_AdvancedHydroponics", "AncientHydroponicTechniques" }, new[] { "VGE_GravshipDefenses", "StandardGravtech" }, new[] { "VPE_EltexGear", "Devilstrand" },
                new[] { "VVE_ClassicCars", "VVE_BasicVehicles" }, new[] { "VVE_SuperCars", "VVE_ClassicCars" }, new[] { "VVE_OffroadJeeps", "VVE_BasicVehicles" }, new[] { "VVE_Cherokee", "VVE_OffroadJeeps" },
                new[] { "VVE_LightArmoredVehicles", "VVE_CombatVehicles" }, new[] { "VVE_BattleTanks", "VVE_LightArmoredVehicles" }, new[] { "VVE_SelfpropelledArtillery", "VVE_BattleTanks" }, new[] { "VVE_RocketArtillery", "VVE_SelfpropelledArtillery" }, new[] { "VVE_SiegePods", "VVE_AerialVehicles" },
                new[] { "Machining", "Smithing;FIP_Production_ElectricStove" },
                new[] { "Plumbing", "FIP_Production_ElectricStove" }, new[] { "SolarPanels", "FIP_Production_ElectricStove" } }) LinkBranch(pair[0], pair[1]);
            var markings = Get("FIP_Production_AM_ADI"); if (markings != null) { markings.techLevel = TechLevel.Medieval; LinkBranch(markings.defName, "FIP_Production_VFET_FloorPainting"); }
            foreach (var name in new[] { new[] { "FIP_Production_Make_Clay", "Clay Working" }, new[] { "FIP_Production_PrimitiveWell", "Wasteland Wells" }, new[] { "FIP_Production_PitLatrine", "Camp Sanitation" }, new[] { "FIP_Production_WashBucket", "Personal Hygiene" }, new[] { "FIP_Production_ASF_MeatRack", "Meat Preservation" }, new[] { "FIP_Production_ASF_StoragePit", "Earth Stores" }, new[] { "FIP_Production_VFET_FloorPainting", "Mineral Pigments" } })
                if (Get(name[0]) is ResearchProjectDef project) { project.label = name[1]; project.description = "Develop practical wasteland methods for " + name[1].ToLowerInvariant() + "."; }
            foreach (var pair in new[] { new[] { "FIP_Production_PrimitiveWell", "Sanitation" }, new[] { "FIP_Production_WashBucket", "Sanitation" }, new[] { "FIP_Production_ASF_MeatRack", "Butchery" }, new[] { "FIP_Production_Make_Clay", "Resources" } })
                if (Get(pair[0]) is ResearchProjectDef p) Roles[p] = pair[1];
            RouteWeaponSchematics();
            ReduceRedundantParents();
            BoundBranches();
            ReduceRedundantParents();
            // Preserve applicable original subject requirements as conditional unlocks.
            // This keeps a second prerequisite from creating another diagonal graph edge.
            foreach (var pair in OriginalParents)
            {
                List<Def> owned;
                if (!Unlocks.TryGetValue(pair.Key, out owned) || QuestContent(pair.Key) || Anomaly(pair.Key)) continue;
                foreach (var p in pair.Value.Where(p => p.techLevel <= pair.Key.techLevel && !Reaches(pair.Key, p)))
                    foreach (var asset in owned.ToList())
                    {
                        if (asset is ThingDef b && Buildable(b) && !b.researchPrerequisites.Contains(p)) { b.researchPrerequisites.Add(p); Register(b, new[] { p }); }
                        if (asset is RecipeDef r && !Requirements(r).Contains(p)) { r.researchPrerequisites = r.researchPrerequisites ?? new List<ResearchProjectDef>(); r.researchPrerequisites.Add(p); Register(r, new[] { p }); }
                    }
            }
        }
        private static void SetSemanticRoles()
        {
            foreach (var entry in new Dictionary<string, string[]> {
                { "Power", new[] { "Electricity", "Batteries", "GeothermalPower", "SolarPanels", "BiofuelRefining", "ToxifierGenerator", "VFE_AdvancedPowerSources", "VFE_NuclearPower", "FCP_Research_Wasteland_Wind_Turbines" } },
                { "Crafting", new[] { "Smithing", "Machining", "Fabrication", "AdvancedFabrication", "MicroelectronicsBasics", "MultiAnalyzer", "SpacerElectronics", "FCP_Research_Crafting_Stations" } },
                { "Medicine", new[] { "DrugProduction", "MedicineProduction", "HospitalBed", "Biosculpting", "NeuralSupercharger", "Bionics", "Prosthetics", "SpecializedLimbs", "BrainWiring", "SterileMaterials", "FertilityProcedures", "Deathrest", "HygieneBionics" } },
                { "Genetics", new[] { "GeneProcessor", "Xenogermination", "GrowthVats", "Archogenetics", "MolecularAnalysis", "NeuralComputation", "FleshShaping", "HealingFactors", "SkinHardening", "CircadianInfluence" } },
                { "Resources", new[] { "DeepDrilling", "GroundPenetratingScanner", "LongRangeMineralScanner", "MoisturePump", "Stonecutting", "AM_RecyclingAssembly" } },
                { "Robotics", EraProgression.Robots },
                { "Agriculture", new[] { "Hydroponics", "AncientHydroponicTechniques", "FCP_Research_Basic_Agriculture", "FCP_Research_Advanced_Agriculture" } },
                { "Cooking", new[] { "Pemmican", "FCP_Research_Food_Production", "FCP_Research_Advanced_Food_Production", "VCE_SoupCooking", "VCE_StewCooking", "VCE_Grilling", "VCE_DeepFrying", "VCE_CheeseMaking", "VCE_VegMilkExtraction" } },
                { "Furniture", new[] { "MF_BasicFurniture", "MF_ModernFurniture", "MF_RoyalFurniture", "ComplexFurniture", "SpacerFurniture", "RR_Furniture", "RR_Rugs", "VFE_Res_Rugs", "CarpetMaking" } },
                { "Transport", new[] { "TransportPod", "VVE_AerialVehicles", "VVE_BasicVehicles", "VVE_ComplexVehicles", "VVE_CombatVehicles", "FCP_Vertibird_Construction", "BasicGravtech", "StandardGravtech", "AdvancedGravtech" } },
                { "Weapons", new[] { "Gunsmithing", "BlowbackOperation", "GasOperation", "PrecisionRifling", "MultibarrelWeapons", "ChargedShot", "CompactWeaponry" } },
                { "Defense", new[] { "IEDs", "GunTurrets", "HeavyTurrets", "HunterDrones", "TurretPack", "Mortars", "HeavyBridges", "FCP_Research_Wasteland_Security" } }
            }) foreach (var id in entry.Value) if (Get(id) is ResearchProjectDef r) Roles[r] = entry.Key;
        }
        private static void ReduceRedundantParents()
        {
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs.Where(x => !QuestContent(x) && !Anomaly(x)))
            {
                var parents = Parents(r);
                var keep = parents.Where(p => !parents.Any(q => q != p && Reaches(q, p))).ToList();
                r.prerequisites = keep; r.hiddenPrerequisites = new List<ResearchProjectDef>();
            }
        }
        private static int ChildCount(ResearchProjectDef r) => DefDatabase<ResearchProjectDef>.AllDefs.Count(x => Parents(x).Contains(r));
        private static void BoundBranches()
        {
            // A numerical limit validates the structure; it never invents dependencies.
            var all = DefDatabase<ResearchProjectDef>.AllDefs.ToList();
            var counts = all.ToDictionary(r => r, ChildCount);
            string folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir, "Documentation", "ProductionAudit");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, "BranchFailure.csv"), new[] { "Research,Age,Domain,Parents,Children" }.Concat(all.Select(r => string.Join(",", new[] { r.defName, r.techLevel.ToString(), Domain(r), string.Join(";", Parents(r).Select(p => p.defName)), counts[r].ToString() }.Select(Csv)))), Encoding.UTF8);
            File.WriteAllLines(Path.Combine(folder, "BranchChanges.txt"), BranchChanges, Encoding.UTF8);
            var overloaded = all.Where(r => counts[r] > MaxBranchChildren).OrderByDescending(r => counts[r]).ToList();
            if (overloaded.Count > 0) throw new InvalidOperationException("Branches need a semantic subdivision: " + string.Join("; ", overloaded.Select(r => r.defName + "=" + counts[r])));
        }
        private static void RouteWeaponSchematics()
        {
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs.Where(x => x.defName.StartsWith("FCP_Research_Blueprint_") && x.techLevel == TechLevel.Industrial))
            {
                if (Has(Source(r).ToLowerInvariant(), ".ncr", ".legion", ".bos", ".enclave")) continue;
                string t = r.defName.ToLowerInvariant(); string parent = null;
                if (Has(t, "minigun", "avenger", "vindicator", "autocannon", "cyberdog")) parent = "FIP_Production_Make_Gun_Minigun";
                else if (Has(t, "machinegun", "50cal", "shouldermounted")) parent = "FIP_Production_Make_Gun_LMG";
                else if (Has(t, "grenadelauncher", "grenademachinegun", "bazooka", "missile", "fatman", "mininuke")) parent = "FIP_Production_Make_Gun_IncendiaryLauncher";
                else if (Has(t, "grenade", "pipebomb", "molotov")) parent = "IEDs";
                else if (Has(t, "combatshotgun", "citykiller", "jackhammer", "riotshotgun")) parent = "FIP_Production_Make_Gun_ChainShotgun";
                else if (Has(t, "shotgun")) parent = "FIP_Production_Make_Gun_PumpShotgun";
                else if (Has(t, "smg")) parent = "FIP_Production_Make_Gun_MachinePistol";
                else if (Has(t, "laser", "plasma", "multiplas", "recharger", "pulse", "gauss")) parent = "FCP_Research_Energy_Based_Weaponry";
                else if (Has(t, "sniper", "scoped", "antimateriel", "rangemaster", "223pistol", "556pistol")) parent = "FIP_Production_Make_Gun_SniperRifle";
                else if (Has(t, "revolver", "policepistol", "bbgun")) parent = "Gunsmithing";
                else if (Has(t, "pistol", "deagle", "colt6520")) parent = "FIP_Production_Make_Gun_Revolver";
                else if (Has(t, "combat", "assault", "automatic", "r91", "infiltrator", "g11", "ak112", "marksman")) parent = "FIP_Production_Make_Gun_AssaultRifle";
                else if (Has(t, "rifle", "carbine", "repeater", "brushgun")) parent = "FIP_Production_Make_Gun_BoltActionRifle";
                if (parent != null) LinkBranch(r.defName, parent);
            }
            LinkBranch("FCP_Research_Blueprint_10mmPistolMkII", "FCP_Research_Blueprint_10mmPistol");
            LinkBranch("FCP_Research_Blueprint_CombatShotgunMkII", "FCP_Research_Blueprint_CombatShotgun");
        }
        private static void ValidateBranchStructure()
        {
            var all = DefDatabase<ResearchProjectDef>.AllDefs.ToList();
            var rows = new List<string> { "Research,Label,Age,DirectChildren,Children" };
            foreach (var r in all)
            {
                var children = all.Where(x => Parents(x).Contains(r)).ToList();
                if (children.Count > MaxBranchChildren) throw new InvalidOperationException("More than ten direct research children: " + r.defName + " = " + children.Count);
                rows.Add(string.Join(",", new[] { r.defName, r.label, r.techLevel.ToString(), children.Count.ToString(), string.Join(";", children.Select(x => x.defName)) }.Select(Csv)));
            }
            var folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir, "Documentation", "ProductionAudit");
            File.WriteAllLines(Path.Combine(folder, "Branches.csv"), rows, Encoding.UTF8);
            File.WriteAllLines(Path.Combine(folder, "BranchChanges.txt"), BranchChanges, Encoding.UTF8);
            if (Get("Electricity")?.techLevel != TechLevel.Neolithic || !Reaches(Get("BasicMechtech"), Get("Electricity"))) throw new InvalidOperationException("Missing Tribal electricity / civilian robotics dependency");
            Log.Message("[FIP Production Tree] Branch structure passed: every research has at most ten direct children; Tribal electricity gates civilian robotics. Fire children: " + ChildCount(Get("VFET_Fire")));
        }
    }
}
