using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Verse;

namespace FEP.MiniMod.TechTree.V1
{
    // Read the final patched database, not the old unpatched CSV or a requested node count.
    internal static partial class ProductionTreeBuilder
    {
        private static readonly TechLevel[] Ages = { TechLevel.Neolithic, TechLevel.Medieval, TechLevel.Industrial, TechLevel.Spacer, TechLevel.Ultra, TechLevel.Archotech };
        private static readonly string[] Domains = { "Power", "Construction", "Furniture", "Agriculture", "Cooking", "Butchery", "Brewing", "Sanitation", "Medicine", "Genetics", "Chemistry", "Resources", "Crafting", "Tailoring", "Weapons", "Defense", "Robotics", "Transport", "Culture", "General" };
        private static readonly Dictionary<ResearchProjectDef, List<ResearchProjectDef>> OriginalParents = new Dictionary<ResearchProjectDef, List<ResearchProjectDef>>();
        private static readonly Dictionary<ResearchProjectDef, List<Def>> Unlocks = new Dictionary<ResearchProjectDef, List<Def>>();
        private static readonly Dictionary<string, ResearchProjectDef> Created = new Dictionary<string, ResearchProjectDef>();
        private static readonly Dictionary<ResearchProjectDef, string> Roles = new Dictionary<ResearchProjectDef, string>();
        private static readonly Dictionary<ResearchProjectDef, string> OriginalIdentity = new Dictionary<ResearchProjectDef, string>();
        private static readonly List<string> Review = new List<string>();
        private static readonly List<string> Mapping = new List<string>();
        private static HashSet<string> protectedIds;
        private static readonly HashSet<string> HiddenBuildings = new HashSet<string>();
        private static bool applied;
        internal static readonly Dictionary<string, string> ResearchAliases = new Dictionary<string, string>();

        internal static void Apply()
        {
            if (applied) return;
            applied = true;
            try
            {
                protectedIds = new HashSet<string>(PreservedResearch.DefNames, StringComparer.OrdinalIgnoreCase);
                PlantDecisions.Apply();
                // Keep the ruin asset for maps/saves, but never offer the modern brand marking to builders.
                var adi = DefDatabase<ThingDef>.GetNamedSilentFail("AM_ADI");
                if (adi != null) { adi.designationCategory = null; if (adi.building != null) adi.building.neverBuildable = true; adi.researchPrerequisites = new List<ResearchProjectDef>(); }
                var original = DefDatabase<ResearchProjectDef>.AllDefs.ToList();
                foreach (var r in original) { OriginalParents[r] = Parents(r); OriginalIdentity[r] = Identity(r); }
                ReadHiddenDesignators();
                foreach (var designer in DefDatabase<ThingDef>.AllDefs.Where(x => x.designationCategory?.defName == "VGE_Designer"))
                    Review.Add("EXCLUDED SHIP DESIGNER: " + Describe(designer) + " | scenario/gravship design catalogue, not colony construction");
                var buildings = DefDatabase<ThingDef>.AllDefs.Where(Buildable).OrderBy(x => x.defName).ToList();
                foreach (var excluded in DefDatabase<ThingDef>.AllDefs.Where(x => x.category == ThingCategory.Building && x.designationCategory != null && x.building != null && x.building.neverBuildable))
                    Review.Add("EXCLUDED NON-BUILDABLE: " + Describe(excluded) + " | building.neverBuildable=true (world/ruin/ship-designer content)");
                var recipes = DefDatabase<RecipeDef>.AllDefs.OrderBy(x => x.defName).ToList();

                // Register original unlock ownership before making any additions.
                foreach (var b in buildings) Register(b, b.researchPrerequisites);
                foreach (var r in recipes) Register(r, Requirements(r));
                foreach (var p in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null && x.plant.Sowable)) Register(p, p.plant.sowResearchPrerequisites);
                foreach (var r in original.Where(x => !Anomaly(x))) r.techLevel = ResearchAge(r);
                EraProgression.ConfigureResearch(original);
                ConfigureProductionFoundations();
                ConfigureGroupedBranches(buildings, recipes);

                foreach (var b in buildings)
                {
                    if (QuestContent(b)) { Record(b, "Building", b.researchPrerequisites, "quest content: original access retained"); continue; }
                    if (b.defName.IndexOf("LEGO", StringComparison.OrdinalIgnoreCase) >= 0) b.researchPrerequisites = new List<ResearchProjectDef> { Collectibles(b) };
                    if (b.researchPrerequisites.NullOrEmpty())
                    {
                        string existingId = b.defName == "BathMat" ? "ModernFixtures" : b.defName == "ToiletStallDoor" ? "Plumbing" : b.defName == "VGE_VacCheckpoint" ? "AdvancedGravtech" : null;
                        if (b.defName == "BreadMoAM_Crosstie" || b.defName == "BreadMoAM_Rail") existingId = "BreadMoAM_AncientMiningTechniques";
                        var existing = existingId == null ? null : DefDatabase<ResearchProjectDef>.GetNamedSilentFail(existingId);
                        if (existing != null) { b.researchPrerequisites = new List<ResearchProjectDef> { existing }; Register(b, b.researchPrerequisites); continue; }
                        var level = BuildingAge(b);
                        var domain = Domain(b);
                        // Variants only share a project if they have the same mod, role and family.
                        string family = Regex.Replace(b.label ?? b.defName, @"\b(small|large|medium|broad|wide|narrow|1x1|2x1|2x2|3x3)\b|[()]", "", RegexOptions.IgnoreCase).Trim();
                        if (new[] { "ASF_WovenBasket", "ASF_WovenBasketDouble", "ASF_WovenBasketTriple" }.Contains(b.defName)) family = "Basket Weaving";
                        if (b.designationCategory.defName == "AM_FLOOR") family = "Floor Markings";
                        if (Source(b).Contains("museums")) { family = "Museum Management"; domain = "Culture"; }
                        if (b.defName == "CashRegister_CashRegister" || b.defName == "SmallHotSpring") family = "Hospitality Services";
                        var tech = Create("Building|" + Source(b) + "|" + level + "|" + domain + "|" + family.ToLowerInvariant(),
                            Title(family), level, domain, b);
                        b.researchPrerequisites = new List<ResearchProjectDef> { tech };
                    }
                    Record(b, "Building", b.researchPrerequisites, "architect menu + BuildableByPlayer");
                }

                // AllRecipes resolves both recipeUsers and recipes supplied on the bench itself.
                var stations = new Dictionary<RecipeDef, List<ThingDef>>();
                foreach (var b in buildings)
                    foreach (var r in b.AllRecipes ?? Enumerable.Empty<RecipeDef>())
                    {
                        List<ThingDef> list;
                        if (!stations.TryGetValue(r, out list)) stations[r] = list = new List<ThingDef>();
                        if (!list.Contains(b)) list.Add(b);
                    }
                foreach (var r in recipes)
                {
                    if (QuestContent(r) || (r.products?.Any(x => QuestContent(x.thingDef)) ?? false)) { Record(r, "Recipe", Requirements(r), "quest content: original access retained"); continue; }
                    var req = Requirements(r);
                    List<ThingDef> users;
                    stations.TryGetValue(r, out users);
                    if (req.Count == 0 && !r.IsSurgery)
                    {
                        var curated = RecipeFamily(r, users);
                        if (curated != null)
                        {
                            string oldId = "FIP_Production_" + Regex.Replace(r.defName, "[^A-Za-z0-9_]", "_");
                            if (oldId != curated.defName) ResearchAliases[oldId] = curated.defName;
                            r.researchPrerequisite = curated; r.researchPrerequisites = new List<ResearchProjectDef>();
                            Register(r, new[] { curated });
                            Record(r, "Recipe", new[] { curated }, "thematic cooking/utility family");
                            continue;
                        }
                        // Recipes inherit a production site only when ALL eligible sites agree.
                        // Otherwise a thematic recipe project gates every alternative station.
                        var product = r.products?.Select(x => x.thingDef).FirstOrDefault();
                        var level = product == null ? TechLevel.Undefined : ProductAge(product);
                        if (users != null && users.Count > 0)
                        {
                            var siteReqs = users.Select(x => (x.researchPrerequisites ?? new List<ResearchProjectDef>()).Distinct().ToList()).ToList();
                            var common = siteReqs[0].Where(x => siteReqs.All(y => y.Contains(x))).ToList();
                            var siteAge = users.Select(BuildingAge).Min();
                            if (level == TechLevel.Undefined) level = siteAge;
                            // Animal is the original Wildman foundation, not an age for every
                            // unclassified item which happens to be made at an early workstation.
                            if (level < TechLevel.Neolithic) level = TechLevel.Neolithic;
                            if (common.Count > 0 && level <= common.Max(x => x.techLevel))
                                req = common;
                            else
                            {
                                string role = product == null ? Domain(r) : Domain(product);
                                var preferred = users.OrderByDescending(x => Domain(x) == role).ThenBy(x => Math.Abs((int)BuildingAge(x) - (int)level)).ThenBy(x => x.defName).First();
                                if (level < siteAge) level = siteAge;
                                string title = RecipeTitle(r, product, role);
                                var tech = Create("Recipe|" + Source(r) + "|" + level + "|" + title, title, level, role, r);
                                // A local production station is the orbit centre. Never draw an age-skipping edge.
                                var parent = preferred.researchPrerequisites?.FirstOrDefault(x => x.techLevel == level);
                                if (parent != null) tech.prerequisites = new List<ResearchProjectDef> { parent };
                                req.Add(tech);
                            }
                        }
                        else if (product != null && Buildable(product))
                            req = (product.researchPrerequisites ?? new List<ResearchProjectDef>()).ToList(); // Generated building recipe; normal access is architect construction.
                        else if (product != null)
                            Review.Add("RECIPE LOCATION: " + Describe(r) + " | no player-buildable recipe user; verify custom gameplay provider before assigning research");
                        else Review.Add("RECIPE WITHOUT PRODUCT: " + Describe(r) + " | retain original custom/operation availability");
                        if (req.Count > 0) { r.researchPrerequisite = req[0]; r.researchPrerequisites = req.Skip(1).ToList(); Register(r, req); }
                    }
                    Record(r, "Recipe", Requirements(r), r.IsSurgery ? "medical operation: original conditions retained" : "stations: " + string.Join(";", users?.Select(x => x.defName) ?? Enumerable.Empty<string>()));
                }

                CropProgression.Apply(
                    (crop, age, family) => Create("CropGroup|" + family, family, age, "Agriculture", crop),
                    recipe => {
                        var machine = Get("VBE_EspressoMachine");
                        if (machine != null) { ResearchAliases["FIP_Production_VBE_MakeCoffee"] = machine.defName; return machine; }
                        return Create("CoffeeProduction", "Wasteland Coffee Production", TechLevel.Industrial, "Cooking", recipe);
                    });
                // Known production families from the exact workstation-equivalence inventory.
                // These are unlock conditions only; no diagonal edge is added to Electricity.
                foreach (var pair in new[] {
                    new[] { "TableButcher", "VFE_TableButcherElectric" },
                    new[] { "TableStonecutter", "VFE_TableStonecutterElectric" },
                    new[] { "DV_ClayTurningTable", "DV_IndustrialClayTurningTable" },
                    new[] { "HandTailoringBench", "ElectricTailoringBench" },
                    new[] { "FueledSmithy", "ElectricSmithy" } })
                {
                    var lower = DefDatabase<ThingDef>.GetNamedSilentFail(pair[0]);
                    var upper = DefDatabase<ThingDef>.GetNamedSilentFail(pair[1]);
                    if (lower == null || upper == null || !Buildable(lower) || !Buildable(upper)) continue;
                    foreach (var p in lower.researchPrerequisites ?? new List<ResearchProjectDef>())
                        if (!upper.researchPrerequisites.Contains(p)) { upper.researchPrerequisites.Add(p); Register(upper, new[] { p }); }
                }
                // Ownership changed above: do not use stale station/recipe assignments to pick parents.
                Unlocks.Clear();
                foreach (var b in buildings) Register(b, b.researchPrerequisites);
                foreach (var r in recipes) Register(r, Requirements(r));
                foreach (var p in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null && x.plant.Sowable)) Register(p, p.plant.sowResearchPrerequisites);
                Connect(original);
                EraProgression.ConfigureAssets(buildings, recipes);
                var whitespring = AccessTools.TypeByName("FIP.Whitespring.WhitespringIntegration");
                if (whitespring != null) { AccessTools.Method(whitespring, "ApplyResearch")?.Invoke(null, null); AccessTools.Method(whitespring, "Validate")?.Invoke(null, null); }
                // Some early robotics/clothing projects also list equipment which can only
                // be made at a later station. Expose that real, shared station condition on
                // the recipe without drawing an additional cross-era research edge.
                foreach (var entry in stations.Where(x => !QuestContent(x.Key) && !x.Key.IsSurgery))
                {
                    var req = Requirements(entry.Key); if (req.Count == 0) continue;
                    var common = (entry.Value[0].researchPrerequisites ?? new List<ResearchProjectDef>()).Where(p => entry.Value.All(b => b.researchPrerequisites?.Contains(p) ?? false)).ToList();
                    foreach (var p in common.Where(x => x.techLevel > req.Max(y => y.techLevel)))
                    {
                        entry.Key.researchPrerequisites = entry.Key.researchPrerequisites ?? new List<ResearchProjectDef>();
                        if (!Requirements(entry.Key).Contains(p)) entry.Key.researchPrerequisites.Add(p);
                    }
                }
                Unlocks.Clear();
                foreach (var building in buildings) Register(building, building.researchPrerequisites);
                foreach (var recipe in recipes) Register(recipe, Requirements(recipe));
                foreach (var plant in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null)) Register(plant, plant.plant.sowResearchPrerequisites);
                foreach (var terrain in DefDatabase<TerrainDef>.AllDefs) Register(terrain, terrain.researchPrerequisites);
                StructureBranches();
                Layout();
                // Rebuild the exported requirements after conditional unlocks have been added.
                Mapping.Clear();
                foreach (var b in buildings) Record(b, "Building", b.researchPrerequisites, "architect menu; neverBuildable=false; category=" + b.designationCategory.defName);
                foreach (var r in recipes) Record(r, "Recipe", Requirements(r), r.IsSurgery ? "medical operation; original conditions" : "production recipe");
                InvalidateCaches();
                CropProgression.Export();
                Export();
                Validate(buildings);
                EraProgression.Validate(buildings, recipes);
                ValidateProductionLogic(buildings, recipes, stations);
                ValidateBranchStructure();
                CropProgression.Validate();
                if (GenCommandLine.CommandLineArgPassed("fipProductionAudit")) { ResearchCompletionCompatibility.Validate(); PlantDecisions.Validate(); WhitespringRuntimeAudit.Export(); MaterialAudit.Export(); CropUseAudit.Export(); }
                Export();
                Log.Message("[FIP Production Tree] Complete: " + buildings.Count + " buildable buildings; " + recipes.Count + " recipes; " + Created.Count + " supplementary technologies. Original research identities and recipe unlocks retained; production station access normalized. Review: " + Review.Count);
            }
            catch (Exception ex) { Review.Add("VALIDATION FAILURE: " + ex); Export(); Log.Error("[FIP Production Tree] Build failed: " + ex); }
            finally { if (GenCommandLine.CommandLineArgPassed("fipProductionAudit")) LongEventHandler.ExecuteWhenFinished(Root.Shutdown); }
        }

        private static bool Buildable(ThingDef d) => d.category == ThingCategory.Building && d.designationCategory != null && d.designationCategory.defName != "VGE_Designer" && d.BuildableByPlayer && !(d.building?.neverBuildable ?? false) && !HiddenBuildings.Contains(d.defName) && !d.IsBlueprint && !d.IsFrame;
        private static void ReadHiddenDesignators()
        {
            foreach (string name in new[] { "VEF.Buildings.HiddenDesignatorsDef", "VFECore.HiddenDesignatorsDef" })
            {
                var type = AccessTools.TypeByName(name);
                if (type == null) continue;
                var database = typeof(DefDatabase<>).MakeGenericType(type);
                var definitions = database.GetProperty("AllDefs").GetValue(null, null) as System.Collections.IEnumerable;
                if (definitions == null) continue;
                foreach (var definition in definitions)
                {
                    var values = AccessTools.Field(type, "hiddenDesignators")?.GetValue(definition) as System.Collections.IEnumerable;
                    if (values == null) continue;
                    foreach (var value in values)
                    {
                        string id = value is Def d ? d.defName : value as string;
                        if (!string.IsNullOrEmpty(id)) { HiddenBuildings.Add(id); Review.Add("EXCLUDED HIDDEN DESIGNATOR: " + id + " | " + name); }
                    }
                }
            }
        }
        private static List<ResearchProjectDef> Requirements(RecipeDef d) => (d.researchPrerequisites ?? new List<ResearchProjectDef>()).Concat(d.researchPrerequisite == null ? Enumerable.Empty<ResearchProjectDef>() : new[] { d.researchPrerequisite }).Where(x => x != null).Distinct().ToList();
        private static List<ResearchProjectDef> Parents(ResearchProjectDef d) => (d.prerequisites ?? new List<ResearchProjectDef>()).Concat(d.hiddenPrerequisites ?? new List<ResearchProjectDef>()).Where(x => x != null).Distinct().ToList();
        private static bool Anomaly(ResearchProjectDef d) => d.knowledgeCategory != null || d.knowledgeCost > 0 || d.defName.StartsWith("Anomaly", StringComparison.OrdinalIgnoreCase);
        private static string Source(Def d) => d.modContentPack?.PackageId ?? "unknown";
        private static bool QuestContent(Def d) => Source(d).StartsWith("vanillaquestsexpanded.", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("VQE_", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("VQEA_", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("Make_VQE_", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("Make_VQEA_", StringComparison.OrdinalIgnoreCase);
        private static string Describe(Def d) => d.defName + " | " + d.label + " | " + Source(d);
        private static string Text(Def d) => (d.defName + " " + d.label + " " + Source(d)).ToLowerInvariant();
        private static bool Has(string text, params string[] values) => values.Any(text.Contains);
        private static string Title(string text) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase((text ?? "Unknown Technology").Trim());
        private static bool Special(ResearchProjectDef d) => protectedIds.Contains(d.defName) || Source(d).StartsWith("fip.", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("FCP_", StringComparison.OrdinalIgnoreCase) || d.defName.StartsWith("VFET_", StringComparison.OrdinalIgnoreCase) || Anomaly(d);

        private static TechLevel FactionAge(string t)
        {
            if (Has(t, "enclave", "power_armor", "power armor", "powerarmor")) return TechLevel.Ultra;
            if (Has(t, "brotherhood", "bos_", "_bos", "laser", "plasma", "gauss")) return TechLevel.Spacer;
            if (Has(t, "ncr", "legion", "markedmen", "marked_men", "marked men")) return TechLevel.Industrial;
            if (Has(t, "raider", "slaver", "ghoul", "childrenofatom", "children_of_atom", "followers")) return TechLevel.Medieval;
            if (Has(t, "greatkhan", "great_khan", "whiteleg", "white_leg", "tribal", "wastelander")) return TechLevel.Neolithic;
            return TechLevel.Undefined;
        }
        private static TechLevel ProductAge(ThingDef d)
        {
            if (EraProgression.MinimumAge(d) != TechLevel.Undefined) return EraProgression.MinimumAge(d);
            var faction = FactionAge(Text(d));
            if (faction != TechLevel.Undefined && (d.IsWeapon || d.IsApparel)) return faction;
            string t = (d.defName + " " + d.label).ToLowerInvariant();
            if (Has(t, "archotech")) return TechLevel.Archotech;
            if (Has(t, "genome", "xenogerm", "genepack", "bionic")) return TechLevel.Spacer;
            if (d.techLevel >= TechLevel.Neolithic) return d.techLevel;
            return TechLevel.Undefined;
        }
        private static TechLevel ResearchAge(ResearchProjectDef d)
        {
            if (d.defName == "NobleApparel" || d.defName == "RoyalApparel" || d.defName == "ComplexClothing") return TechLevel.Medieval;
            if (QuestContent(d)) return d.techLevel;
            if (d.defName.StartsWith("VFET_")) return d.techLevel; // Wildman is its own original foundation.
            if (d.defName == "Stonecutting") return TechLevel.Neolithic;
            var t = Text(d);
            var faction = FactionAge(t);
            if (faction != TechLevel.Undefined && Has(t, "fcp", "equipment", "armor", "weapon")) return faction;
            List<Def> unlocked;
            if (Unlocks.TryGetValue(d, out unlocked))
            {
                var factionLevels = unlocked.OfType<RecipeDef>().SelectMany(x => x.products ?? new List<ThingDefCountClass>()).Select(x => x.thingDef).Where(x => x.IsWeapon || x.IsApparel).Select(x => FactionAge(Text(x))).Where(x => x != TechLevel.Undefined).ToList();
                if (factionLevels.Count > 0 && factionLevels.Distinct().Count() == 1) return factionLevels[0];
            }
            if (Has(t, "latrine", "basic hygiene", "wind_turbine", "wind turbine", "watermill")) return TechLevel.Neolithic;
            if (Has(t, "makeshift_weapon", "makeshift weapon")) return TechLevel.Medieval;
            if (Has(t, "electricity", "refriger", "airconditioning", "solar", "microelectron", "machining")) return TechLevel.Industrial;
            return d.techLevel < TechLevel.Neolithic ? TechLevel.Industrial : d.techLevel;
        }
        private static TechLevel BuildingAge(ThingDef d)
        {
            if (EraProgression.MinimumAge(d) != TechLevel.Undefined) return EraProgression.MinimumAge(d);
            if (!d.researchPrerequisites.NullOrEmpty()) return d.researchPrerequisites.Max(x => x.techLevel);
            string t = Text(d);
            if (broadHospitality(d)) return TechLevel.Industrial;
            if (d.defName == "HorseshoesPin") return TechLevel.Neolithic;
            if (Source(d) == "adaptive.primitivestorage") return TechLevel.Neolithic;
            if (d.defName.StartsWith("VFET_")) return TechLevel.Neolithic;
            if (Has(t, "sleeping spot", "gathering spot", "meditation spot", "marriage spot", "ritual spot", "caravan hitching", "grave", "rustic rug", "totemic slab", "animalist slab", "rune stone", "shrine", "burn pit", "water tub", "litter box")) return TechLevel.Neolithic;
            if (Has(t, "chemfuel stove")) return TechLevel.Medieval;
            if (d.designationCategory?.defName == "AM_FLOOR") return TechLevel.Neolithic;
            if (d.defName == "DV_BasicClayWall" || d.defName == "DV_CobbClayWall") return TechLevel.Neolithic;
            if (Has(t, "destroyed", "wreck", "ruined", "broken")) Review.Add("BUILDABILITY: " + Describe(d) + " | has architect menu and BuildableByPlayer; verify intentional ruined variant");
            if (Has(t, "latrine", "well", "wind turbine", "wind_turbine", "watermill", "craftingspot", "crafting spot", "butcher spot", "campfire", "clay forming")) return TechLevel.Neolithic;
            if (Has(t, "laser", "plasma", "bionic", "genom", "genetic", "reactor")) return TechLevel.Spacer;
            if (Has(t, "archotech")) return TechLevel.Archotech;
            if (d.comps != null && d.comps.Any(x => x is CompProperties_Power)) return TechLevel.Industrial;
            if (Has(t, "refriger", "freezer", "cooler", "solar", "electric", "sprinkler")) return TechLevel.Industrial;
            if (d.techLevel >= TechLevel.Neolithic) return d.techLevel;
            Review.Add("BUILDING AGE: " + Describe(d) + " | no original research or techLevel; provisional Settler project");
            return TechLevel.Industrial;
        }
        private static string Domain(Def d)
        {
            if (d is ResearchProjectDef research)
            {
                string role;
                if (Roles.TryGetValue(research, out role)) return role;
                List<Def> contents;
                if (Unlocks.TryGetValue(research, out contents))
                {
                    role = contents.Select(Domain).Where(x => x != "General").GroupBy(x => x).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).Select(x => x.Key).FirstOrDefault();
                    if (role != null) return role;
                }
            }
            if (d is RecipeDef recipe && recipe.products?.Count > 0) return Domain(recipe.products[0].thingDef);
            string t = (d.defName + " " + d.label).ToLowerInvariant();
            if (d is ThingDef thing)
            {
                if (thing.designationCategory?.defName == "AM_FLOOR") return "Construction";
                if (thing.IsWeapon) return "Weapons";
                if (thing.IsApparel) return "Tailoring";
                if (thing.plant != null) return "Agriculture";
                if (thing.IsIngestible && thing.ingestible != null && !thing.IsDrug) return "Cooking";
                if (Has(t, "meatrack", "meat rack")) return "Butchery";
                if (Has(t, "patientlanding", "holding spot", "holdingspot")) return "Medicine";
                if (Has(t, "outpostdelivery", "landingbeacon", "caravanpacking")) return "Transport";
                if (Has(t, "slab", "shrine", "obelisk", "statue")) return "Culture";
                if (Has(t, "rug")) return "Furniture";
            }
            if (Has(t, "genetic", "genom", "xenogerm", "genepack") || Regex.IsMatch(t, @"\bgene\b")) return "Genetics";
            if (Has(t, "butcher")) return "Butchery";
            if (Has(t, "brew", "ferment", "distill")) return "Brewing";
            if (Has(t, "hygiene", "latrine", "sewage", "plumb", "toilet", "bath", "boiler", "waterpipe")) return "Sanitation";
            if (Has(t, "cook", "meal", "stove", "oven", "kitchen", "grill", "fish")) return "Cooking";
            if (Has(t, "sprinkler", "farm", "grow", "hydropon", "irrigation", "agricultur", "cultivat")) return "Agriculture";
            if (Has(t, "robot", "mechtech", "robco", "mechanoid")) return "Robotics";
            if (Has(t, "turret", "laserbeam", "missile", "defense", "trap", "fence", "embrasure")) return "Defense";
            if (Has(t, "rifle", "pistol", "gun", "ammo", "weapon")) return "Weapons";
            if (Has(t, "tailor", "cloth", "leather", "weav", "sew", "armor")) return "Tailoring";
            if (Has(t, "medic", "hospital", "bionic", "prosthe", "implant", "surgery")) return "Medicine";
            if (Has(t, "chem", "drug", "refin", "fuel")) return "Chemistry";
            if (Has(t, "power", "electric", "generator", "battery", "cable", "light", "lamp", "reactor")) return "Power";
            if (Has(t, "wall", "door", "floor", "bridge", "roof", "construction", "column")) return "Construction";
            if (Has(t, "bed", "chair", "shelf", "storage", "cabinet", "furniture")) return "Furniture";
            if (Has(t, "mine", "drill", "quarry", "stone", "wood", "smelt")) return "Resources";
            if (Has(t, "vehicle", "transport", "grav", "ship", "train")) return "Transport";
            if (Has(t, "art", "music", "recreation", "ritual", "sculpt", "spire", "pedestal")) return "Culture";
            if (Has(t, "bench", "table", "craft", "forge", "clay", "pottery")) return "Crafting";
            return "General";
        }
        private static bool broadHospitality(Def d) => Source(d).Contains("museums") || d.defName == "CashRegister_CashRegister" || d.defName == "SmallHotSpring";
        private static string RecipeTitle(RecipeDef r, ThingDef product, string domain)
        {
            // Specific product families; never append unrelated labels or arbitrary chunk numbers.
            if (product == null) return Title(r.label);
            if (product.IsWeapon || product.IsApparel) return Title(product.label) + " Production";
            if (domain == "Cooking") return Title(product.label) + " Preparation";
            return Title(product.label) + " Production";
        }
        private static ResearchProjectDef Create(string key, string label, TechLevel age, string domain, Def asset)
        {
            ResearchProjectDef d;
            if (!Created.TryGetValue(key, out d))
            {
                // Stable identity independent of load order, locale, or alphabetical asset count.
                string id = "FIP_Production_" + Regex.Replace(asset.defName, "[^A-Za-z0-9_]", "_");
                // The first old floor-marking asset was ADI. Keep its research ID for saves,
                // although ADI itself is no longer a buildable/unlocked object.
                if (label == "Floor Markings") id = "FIP_Production_AM_ADI";
                d = new ResearchProjectDef { defName = id, label = label, description = "Develop the tools and methods for " + label.ToLowerInvariant() + ".",
                    techLevel = age, baseCost = 300f + Math.Max(0, Array.IndexOf(Ages, age)) * 450f, modContentPack = FEPTechTreeMod.ContentPack,
                    tab = DefDatabase<ResearchTabDef>.GetNamedSilentFail("Main"), prerequisites = new List<ResearchProjectDef>(), hiddenPrerequisites = new List<ResearchProjectDef>(),
                    requiredResearchFacilities = new List<ThingDef>(), tags = new List<ResearchProjectTagDef>(), heldByFactionCategoryTags = new List<string>(), customUnlockTexts = new List<string>() };
                d.PostLoad(); d.ResolveReferences(); DefDatabase<ResearchProjectDef>.Add(d); Created.Add(key, d); Roles[d] = domain;
            }
            Register(asset, new[] { d });
            return d;
        }
        private static void Register(Def asset, IEnumerable<ResearchProjectDef> research)
        {
            foreach (var r in research ?? Enumerable.Empty<ResearchProjectDef>())
            {
                if (r == null) continue;
                List<Def> list;
                if (!Unlocks.TryGetValue(r, out list)) Unlocks[r] = list = new List<Def>();
                if (!list.Contains(asset)) list.Add(asset);
            }
        }

        private static ResearchProjectDef Get(string id) => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id);
        private static void SetParent(ResearchProjectDef r, ResearchProjectDef parent)
        {
            if (r == null || parent == null || r == parent) return;
            r.prerequisites = new List<ResearchProjectDef> { parent }; r.hiddenPrerequisites = new List<ResearchProjectDef>();
        }
        private static void ConfigureProductionFoundations()
        {
            var craftingSpot = DefDatabase<ThingDef>.GetNamedSilentFail("CraftingSpot");
            if (craftingSpot != null && Get("VFET_Fire") != null)
            {
                craftingSpot.researchPrerequisites = new List<ResearchProjectDef> { Get("VFET_Fire") };
                ResearchAliases["FIP_Production_CraftingSpot"] = "VFET_Fire";
            }
            var wind = Get("FCP_Research_Wasteland_Wind_Turbines");
            if (wind != null)
            {
                wind.techLevel = TechLevel.Neolithic; SetParent(wind, Get("VFET_Fire"));
                foreach (string id in new[] { "WindTurbine", "PowerConduit" })
                {
                    var building = DefDatabase<ThingDef>.GetNamedSilentFail(id);
                    if (building != null) building.researchPrerequisites = new List<ResearchProjectDef> { wind };
                }
            }
            // Pipe/scrap weapons need their manual bench at the same early production step.
            // The Gunsmithing holotape still gates all of its original weapon recipes.
            var weaponsBench = DefDatabase<ThingDef>.GetNamedSilentFail("FCP_Production_Simple_Weapons_Workbench");
            if (weaponsBench != null && Get("FCP_Research_Makeshift_Weapons") != null)
                weaponsBench.researchPrerequisites = new List<ResearchProjectDef> { Get("FCP_Research_Makeshift_Weapons") };
            var apparel = Get("FCP_Research_Apparel_Production");
            if (apparel != null)
            {
                apparel.techLevel = TechLevel.Neolithic;
                SetParent(apparel, Get("VFET_Tribalwear"));
                foreach (string id in new[] { "FCP_Research_CasualWear", "FCP_Research_MilitaryUniforms", "FCP_Research_Great_Khan_Armory", "ComplexClothing" })
                    SetParent(Get(id), apparel);
            }
            // A stove is a cooking foundation; a butcher table belongs after hunting.
            var stove = DefDatabase<ThingDef>.GetNamedSilentFail("FueledStove");
            if (stove != null)
            {
                var hearth = Create("Cooking|Hearth", "Hearth Cooking", TechLevel.Neolithic, "Cooking", stove);
                hearth.baseCost = 350f; SetParent(hearth, Get("VFET_Fire"));
                stove.researchPrerequisites = new List<ResearchProjectDef> { hearth };
            }
            var butcher = DefDatabase<ThingDef>.GetNamedSilentFail("TableButcher");
            if (butcher != null)
            {
                var tech = Create("Butchery|Table", "Butchery", TechLevel.Neolithic, "Butchery", butcher);
                tech.baseCost = 300f; SetParent(tech, Get("VFET_Hunting"));
                butcher.researchPrerequisites = new List<ResearchProjectDef> { tech };
            }
        }
        private static ResearchProjectDef CookingTier(int tier, RecipeDef recipe)
        {
            if (tier == 0) return Get("FIP_Production_FueledStove") ?? Get("VFET_Fire");
            string[] names = { "Hearth Cooking", "Homestead Cuisine", "Wasteland Feasts", "Gourmet Cuisine" };
            TechLevel[] levels = { TechLevel.Neolithic, TechLevel.Neolithic, TechLevel.Medieval, TechLevel.Industrial };
            // Explicit seeds keep the IDs independent of which bulk/vegetarian variant is encountered first.
            string[] seeds = { "", "CookMealFine", "CookMealLavish", "VCE_CookMealGourmet" };
            var seed = DefDatabase<RecipeDef>.GetNamedSilentFail(seeds[tier]) ?? recipe;
            var project = Create("Cooking|Tier" + tier, names[tier], levels[tier], "Cooking", seed);
            project.baseCost = tier == 1 ? 600f : tier == 2 ? 1000f : 1500f;
            var lower = CookingTier(tier - 1, recipe);
            SetParent(project, lower);
            Register(recipe, new[] { project });
            return project;
        }
        private static ResearchProjectDef RecipeFamily(RecipeDef r, List<ThingDef> users)
        {
            string id = r.defName;
            if (id.StartsWith("Burn", StringComparison.OrdinalIgnoreCase)) return Get("VFET_Fire");
            if (id == "Make_VFET_Chunk") return Get("VFET_Mining");
            if (id == "ButcherCorpseFlesh" || id == "Make_Kibble" || id == "VCE_Make_Kibble_Moss" || id == "VCE_MakeHumanSurimi") return Get("VFET_Hunting");
            if (id == "Aqua_Make_FishFood") return Get("Fishing");
            if (id.IndexOf("LEGO", StringComparison.OrdinalIgnoreCase) >= 0)
                return Collectibles(r);
            if (id.StartsWith("CookMealNutrientPaste")) return Get("NutrientPaste");
            if (id.StartsWith("CookMealSimple")) return Get("VFET_Fire");
            if (id.StartsWith("CookMealFine") || id.StartsWith("CookMealLavish") || id.StartsWith("VCE_CookBake") || id.StartsWith("VCE_CookDessert") || id == "VCE_CookMealGourmet")
            {
                int tier = id.Contains("Gourmet") ? 3 : id.Contains("Lavish") ? 2 : id.Contains("Fine") ? 1 : 0;
                return CookingTier(tier, r);
            }
            if (id.StartsWith("Make_BabyFood") || id == "FIP_MillRazorgrain" || id == "GR_ExtractMilkFromMilks") return CookingTier(0, r);
            if (id.StartsWith("FCP_Cook_") && users != null && users.Count > 0 && users.All(x => x.defName.StartsWith("FCP_Production_Cooking_Station_")))
                return Get(users.Any(x => x.defName.Contains("Fueled_")) ? "FCP_Research_Food_Production" : "FCP_Research_Advanced_Food_Production");
            return null;
        }
        private static ResearchProjectDef Collectibles(Def asset)
        {
            Def seed = (Def)DefDatabase<RecipeDef>.GetNamedSilentFail("Make_LEGO_Palace_Accomplish") ?? asset;
            var tech = Create("Collectibles|LEGO", "Pre-War Model Collecting", TechLevel.Ultra, "Culture", seed);
            SetParent(tech, Get("SpacerFurniture")); Register(asset, new[] { tech }); return tech;
        }
        private static ResearchProjectDef Find(TechLevel age, string domain, ResearchProjectDef except = null)
        {
            // A root must be an intentional foundation. Alphabetical faction outfits,
            // holotape files and sibling recipe projects are never production prerequisites.
            string[] ids;
            if (age == TechLevel.Neolithic)
                ids = domain == "Tailoring" ? new[] { "FCP_Research_Apparel_Production" } : domain == "Cooking" ? new[] { "FIP_Production_FueledStove", "Pemmican" } : domain == "Butchery" ? new[] { "FIP_Production_TableButcher" } : domain == "Agriculture" ? new[] { "FCP_Research_Basic_Agriculture" } : domain == "Power" ? new[] { "FCP_Research_Wasteland_Wind_Turbines", "WatermillGenerator" } : domain == "Furniture" ? new[] { "MF_BasicFurniture" } : domain == "Brewing" ? new[] { "Brewing" } : domain == "Resources" || domain == "Construction" ? new[] { "Stonecutting" } : new string[0];
            else if (age == TechLevel.Medieval)
                ids = domain == "Tailoring" ? new[] { "ComplexClothing" } : domain == "Furniture" || domain == "Culture" ? new[] { "ComplexFurniture" } : domain == "Brewing" ? new[] { "VBE_LiquorBrewing" } : domain == "Weapons" || domain == "Defense" || domain == "Crafting" || domain == "Resources" ? new[] { "Smithing" } : new string[0];
            else if (age == TechLevel.Industrial)
                ids = domain == "Power" || domain == "Sanitation" ? new[] { "FIP_Production_ElectricStove" } : domain == "Cooking" || domain == "Butchery" ? new[] { "FCP_Research_Food_Production" } : domain == "Agriculture" ? new[] { "Hydroponics" } : domain == "Medicine" || domain == "Chemistry" ? new[] { "DrugProduction" } : domain == "Furniture" || domain == "Culture" ? new[] { "MF_ModernFurniture" } : domain == "Robotics" ? new[] { "HighMechtech" } : domain == "Tailoring" ? new[] { "FCP_Research_Armor_Production" } : domain == "Genetics" ? new[] { "Xenogermination" } : new[] { "Machining" };
            else if (age == TechLevel.Spacer)
                ids = domain == "Furniture" || domain == "Culture" ? new[] { "SpacerFurniture" } : domain == "Agriculture" ? new[] { "TreeSowing" } : domain == "Transport" || domain == "Construction" ? new[] { "BasicGravtech" } : domain == "Medicine" || domain == "Genetics" ? new[] { "Bionics" } : domain == "Robotics" ? new[] { "UltraMechtech" } : new[] { "SpacerElectronics" };
            else if (age == TechLevel.Ultra)
                ids = domain == "Robotics" ? new[] { "RobCo_OS" } : domain == "Transport" ? new[] { "AdvancedGravtech" } : new string[0];
            else ids = new string[0];
            var root = ids.Select(Get).FirstOrDefault(x => x != null && x.techLevel == age);
            return root != except && root != null && !Reaches(root, except) ? root : null;
        }
        private static bool Reaches(ResearchProjectDef from, ResearchProjectDef target, HashSet<ResearchProjectDef> seen = null)
        {
            if (from == target) return true;
            if (seen == null) seen = new HashSet<ResearchProjectDef>();
            return seen.Add(from) && Parents(from).Any(x => Reaches(x, target, seen));
        }
        private static void Connect(List<ResearchProjectDef> original)
        {
            var all = DefDatabase<ResearchProjectDef>.AllDefs.Where(x => !Anomaly(x)).OrderBy(x => x.techLevel).ThenBy(x => x.defName).ToList();
            // Preserve special original dependencies, including holotapes and research extensions.
            // Ordinary long edges become content conditions, not a second visible diagonal.
            foreach (var r in original.Where(x => !Anomaly(x) && !QuestContent(x) && !x.defName.StartsWith("VFET_")))
            {
                var keep = Parents(r).Where(x => x != null && (r.techLevel == x.techLevel || (int)r.techLevel - (int)x.techLevel == 1)).ToList();
                var removed = Parents(r).Except(keep).ToList();
                foreach (var p in removed)
                {
                    List<Def> contents;
                    if (p.techLevel < r.techLevel && Unlocks.TryGetValue(r, out contents)) foreach (var a in contents)
                    {
                        if (a is ThingDef b && Buildable(b) && !b.researchPrerequisites.Contains(p)) b.researchPrerequisites.Add(p);
                        if (a is RecipeDef recipe) { recipe.researchPrerequisites = recipe.researchPrerequisites ?? new List<ResearchProjectDef>(); if (!Requirements(recipe).Contains(p)) recipe.researchPrerequisites.Add(p); }
                    }
                    Review.Add("EDGE REPLACED: " + p.defName + " -> " + r.defName + " | original unlock condition retained on contents");
                }
                r.prerequisites = keep;
                r.hiddenPrerequisites = new List<ResearchProjectDef>();
            }
            foreach (var r in all)
            {
                List<Def> owned;
                if (Created.Values.Contains(r) && Unlocks.TryGetValue(r, out owned))
                {
                    string parentId = owned.Any(x => x.defName == "HorseshoesPin") ? "VFET_Culture" : owned.Any(x => Source(x).Contains("museums")) ? "MF_ModernFurniture" : owned.Any(x => x.defName == "SmallHotSpring") ? "HotTubs" : owned.Any(x => x.defName == "CashRegister_CashRegister") ? "MicroelectronicsBasics" : null;
                    var explicitParent = parentId == null ? null : DefDatabase<ResearchProjectDef>.GetNamedSilentFail(parentId);
                    if (explicitParent != null && !Reaches(explicitParent, r)) { r.prerequisites = new List<ResearchProjectDef> { explicitParent }; continue; }
                }
                if (QuestContent(r) || r.defName.StartsWith("VFET_") || Parents(r).Count > 0) continue;
                string domain = Domain(r);
                var p = Find(r.techLevel, domain, r);
                if (p == null || Reaches(p, r)) p = null;
                // Wildman foundations only connect directly into Tribal. Later roots use a real
                // previous-age project, rather than fake age-transition technologies.
                if (p == null && r.techLevel <= TechLevel.Neolithic)
                {
                    string root = domain == "Agriculture" ? "VFET_Cultivation" : domain == "Medicine" ? "VFET_Medicine" : domain == "Construction" ? "VFET_Construction" : domain == "Furniture" ? "VFET_Furniture" : domain == "Culture" ? "VFET_Culture" : domain == "Tailoring" ? "VFET_Tribalwear" : domain == "Weapons" ? "VFET_Weapons" : domain == "Resources" ? "VFET_Mining" : domain == "Butchery" ? "VFET_Hunting" : "VFET_Fire";
                    p = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(root);
                }
                if (p == null)
                {
                    int i = Array.IndexOf(Ages, r.techLevel);
                    if (i > 0) p = Find(Ages[i - 1], domain);
                }
                if (p == null)
                {
                    string id = r.techLevel == TechLevel.Medieval ? "Stonecutting" : r.techLevel == TechLevel.Industrial ? "Smithing" : r.techLevel == TechLevel.Spacer ? "MicroelectronicsBasics" : r.techLevel == TechLevel.Ultra ? "Fabrication" : null;
                    var candidate = id == null ? null : DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id);
                    if (candidate != null && candidate != r && Math.Abs((int)candidate.techLevel - (int)r.techLevel) <= 1) p = candidate;
                }
                if (p != null && !Reaches(p, r)) r.prerequisites = new List<ResearchProjectDef> { p };
                else Review.Add("RESEARCH ROOT: " + Describe(r) + " | no justified same/adjacent-age parent");
            }
        }
        private static void Layout()
        {
            foreach (var group in DefDatabase<ResearchProjectDef>.AllDefs.Where(x => !Anomaly(x) && !x.defName.StartsWith("VFET_")).GroupBy(x => new { x.techLevel, Role = Domain(x) }))
            {
                int i = 0, age = Math.Max(0, Array.IndexOf(Ages, group.Key.techLevel)), lane = Math.Max(0, Array.IndexOf(Domains, group.Key.Role));
                foreach (var r in group.OrderBy(x => x.defName))
                {
                    // Single-parent same-age recipe projects orbit their actual production site.
                    if (Created.Values.Contains(r) && Unlocks[r].All(x => x is RecipeDef) && Parents(r).Count == 1 && Parents(r)[0].techLevel == r.techLevel) { r.researchViewX = r.researchViewY = 0; continue; }
                    r.researchViewX = 10000f + age * 100f + (i % 5) * 13f;
                    r.researchViewY = 10000f + lane * 30f + (i / 5) * 5f;
                    i++;
                }
            }
        }
        private static void ValidateProductionLogic(List<ThingDef> buildings, List<RecipeDef> recipes, Dictionary<RecipeDef, List<ThingDef>> stations)
        {
            var adi = DefDatabase<ThingDef>.GetNamedSilentFail("AM_ADI");
            if (adi != null && (adi.designationCategory != null || Buildable(adi))) throw new InvalidOperationException("ADI is still buildable");
            var apparel = Get("FCP_Research_Apparel_Production");
            if (apparel != null) foreach (string id in new[] { "FCP_Research_CasualWear", "FCP_Research_Great_Khan_Armory", "FCP_Research_MilitaryUniforms" })
            {
                var child = Get(id);
                if (child != null && (!Reaches(child, apparel) || Reaches(apparel, child))) throw new InvalidOperationException("Clothing before its production station: " + id);
            }
            foreach (var r in recipes.Where(x => x.defName.IndexOf("LEGO", StringComparison.OrdinalIgnoreCase) >= 0))
                if (!Requirements(r).Any(x => x.techLevel == TechLevel.Ultra)) throw new InvalidOperationException("Early LEGO recipe: " + r.defName);
            foreach (var r in recipes.Where(x => x.defName.StartsWith("Burn") || x.defName == "Make_Kibble" || x.defName == "VCE_Make_Kibble_Moss" || x.defName == "VCE_MakeHumanSurimi"))
                if (Requirements(r).Any(x => Created.Values.Contains(x))) throw new InvalidOperationException("Utility action still has a miniature project: " + r.defName);
            var rows = new List<string> { "Recipe,Research,Station,StationResearch,Assessment" };
            foreach (var entry in stations)
            {
                var req = Requirements(entry.Key);
                foreach (var b in entry.Value)
                    foreach (var stationResearch in b.researchPrerequisites ?? new List<ResearchProjectDef>())
                        foreach (var recipeResearch in req)
                        {
                            bool reversed = stationResearch != recipeResearch && Reaches(stationResearch, recipeResearch);
                            bool earlierStation = entry.Value.Any(site => (site.researchPrerequisites ?? new List<ResearchProjectDef>()).All(p => p == recipeResearch || !Reaches(p, recipeResearch)));
                            List<Def> owned;
                            bool foundation = Unlocks.TryGetValue(recipeResearch, out owned) && owned.OfType<ThingDef>().Any(Buildable);
                            string assessment = !reversed ? "OK" : foundation ? "OK: production foundation before upgraded station" : earlierStation ? "OK: earlier production station available" : "REVIEW: recipe precedes every station";
                            rows.Add(string.Join(",", new[] { entry.Key.defName, recipeResearch.defName, b.defName, stationResearch.defName, assessment }.Select(Csv)));
                            if (assessment.StartsWith("REVIEW")) Review.Add("STATION ORDER: " + stationResearch.defName + " -> " + recipeResearch.defName + " | " + b.defName + " / " + entry.Key.defName);
                        }
            }
            foreach (var p in Created.Values)
            {
                int children = Created.Values.Count(x => Parents(x).Contains(p) && x.techLevel == p.techLevel);
                if (children > 8) Review.Add("DENSE GENERATED HUB: " + p.defName + " | " + children + " direct supplementary children; inspect grouping");
            }
            File.WriteAllLines(Path.Combine(FEPTechTreeMod.ContentPack.RootDir, "Documentation", "ProductionAudit", "StationOrder.csv"), rows, Encoding.UTF8);
            Log.Message("[FIP Production Tree] Production logic audit passed: utility groups, cooking foundations, clothing order, Pre-War LEGO and disabled ADI; workstation relations exported.");
        }
        private static void Validate(List<ThingDef> buildings)
        {
            foreach (var pair in OriginalIdentity)
                if (Identity(pair.Key) != pair.Value) throw new InvalidOperationException("Original research content or special conditions changed: " + pair.Key.defName);
            foreach (var b in buildings) if (!QuestContent(b) && b.researchPrerequisites.NullOrEmpty()) throw new InvalidOperationException("Ungated buildable building: " + b.defName);
            foreach (var r in Created.Values) if (!Unlocks.ContainsKey(r) || Unlocks[r].Count == 0) throw new InvalidOperationException("Empty generated project: " + r.defName);
            foreach (var r in Created.Values) if (!r.UnlockedDefs.Any()) throw new InvalidOperationException("Generated project has no actual engine unlock: " + r.defName);
            var done = new HashSet<ResearchProjectDef>(); var path = new HashSet<ResearchProjectDef>();
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs) Visit(r, done, path);
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs.Where(x => !Anomaly(x)))
            {
                foreach (var p in Parents(r).Where(x => Math.Abs((int)x.techLevel - (int)r.techLevel) > 1))
                    if (!QuestContent(r) && !r.defName.StartsWith("VFET_")) throw new InvalidOperationException("Era-skipping edge: " + p.defName + " -> " + r.defName);
                if (!r.UnlockedDefs.Any() && r.customUnlockTexts.NullOrEmpty()) Review.Add("ORIGINAL NON-CATALOGUE PROJECT: " + Describe(r) + " | no standard engine unlock; original custom mechanics or now-unused declaration must be checked");
            }
        }
        private static string Identity(ResearchProjectDef r) => string.Join("|", new[] { r.defName, r.label, r.description, r.techprintCount.ToString(), r.requiredResearchBuilding?.defName,
            string.Join(";", (r.requiredResearchFacilities ?? new List<ThingDef>()).Select(x => x.defName)),
            string.Join(";", (r.modExtensions ?? new List<DefModExtension>()).Select(x => x.GetType().AssemblyQualifiedName)) });
        private static void Visit(ResearchProjectDef r, HashSet<ResearchProjectDef> done, HashSet<ResearchProjectDef> path)
        {
            if (done.Contains(r)) return;
            if (!path.Add(r)) throw new InvalidOperationException("Research cycle: " + string.Join(" -> ", path.Select(x => x.defName)) + " -> " + r.defName);
            foreach (var p in Parents(r)) Visit(p, done, path);
            path.Remove(r); done.Add(r);
        }
        private static void InvalidateCaches()
        {
            var ui = AccessTools.TypeByName("FIP.Progression.MainTabWindow_FIPProgression");
            foreach (var name in new[] { "cachedUnlockedDefs", "projInfoCache" })
            {
                var cache = ui == null ? null : AccessTools.Field(ui, name)?.GetValue(null);
                cache?.GetType().GetMethod("Clear", Type.EmptyTypes)?.Invoke(cache, null);
            }
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs)
                foreach (var field in AccessTools.GetDeclaredFields(typeof(ResearchProjectDef)).Where(x => x.Name.IndexOf("cached", StringComparison.OrdinalIgnoreCase) >= 0 && x.Name.IndexOf("unlock", StringComparison.OrdinalIgnoreCase) >= 0 && !x.FieldType.IsValueType)) field.SetValue(r, null);
        }
        private static string Csv(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
        private static void Record(Def a, string kind, IEnumerable<ResearchProjectDef> req, string reason) => Mapping.Add(string.Join(",", new[] { kind, a.defName, a.label, Source(a), string.Join(";", (req ?? Enumerable.Empty<ResearchProjectDef>()).Select(x => x.defName)), reason }.Select(Csv)));
        private static void Export()
        {
            try
            {
                string folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir, "Documentation", "ProductionAudit"); Directory.CreateDirectory(folder);
                File.WriteAllLines(Path.Combine(folder, "Assignments.csv"), new[] { "Kind,DefName,Label,Source,Research,Reason" }.Concat(Mapping), Encoding.UTF8);
                File.WriteAllLines(Path.Combine(folder, "Needs-Review.txt"), Review.Distinct().OrderBy(x => x), Encoding.UTF8);
                File.WriteAllLines(Path.Combine(folder, "Research.csv"), new[] { "DefName,Label,Age,Parents,Unlocks" }.Concat(DefDatabase<ResearchProjectDef>.AllDefs.OrderBy(x => x.defName).Select(r => string.Join(",", new[] { r.defName, r.label, r.techLevel.ToString(), string.Join(";", Parents(r).Select(x => x.defName)), Unlocks.ContainsKey(r) ? string.Join(";", Unlocks[r].Select(x => x.defName)) : "" }.Select(Csv)))), Encoding.UTF8);
            }
            catch (Exception ex) { Log.Warning("[FIP Production Tree] Could not write audit files: " + ex.Message); }
        }
    }
}
