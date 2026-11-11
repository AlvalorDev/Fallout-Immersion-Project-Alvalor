using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace FEP.MiniMod.TechTree.V1
{
    internal static class CropProgression
    {
        private sealed class Family
        {
            internal string Label, Parent;
            internal TechLevel Age;
            internal readonly List<ThingDef> Plants = new List<ThingDef>();
        }
        private static readonly Dictionary<string, Family> Families = new Dictionary<string, Family>();
        private static readonly Dictionary<string, string> Assigned = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Before = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Changes = new Dictionary<string, string>();

        // Deliberately curated production families, not alphabetical buckets or arbitrary counts.
        // Age | technology | same/adjacent-age parent (optional) | exact crop identifiers
        private const string Catalogue = @"
Neolithic|Wasteland Field Crops|FCP_Research_Basic_Agriculture|FCP_Plant_Tato Plant_Rice
Neolithic|Pasture and Fibre Crops|VFET_Cultivation|Plant_Haygrass Plant_Cotton Plant_Fibercorn VCE_Grass VCE_TallGrass
Neolithic|Tribal Herb Gardens|VFET_Medicine|Plant_Healroot Plant_Tinctoria VCE_Agave VCE_Garlic VCE_Onion
Medieval|Kitchen Garden Beds|Wasteland Field Crops|VCE_Peas VCE_Beans VCE_Cabbage VCE_Lettuce VCE_Carrot VCE_Radish
Medieval|Root Cellar Crops|Kitchen Garden Beds|VCE_Beet VCE_SweetPotato VCE_Cassava VCE_BrusselsSprout Plant_Toxipotato
Medieval|Dryland Market Gardens|Kitchen Garden Beds|VCE_Chickpea VCE_Peanut VCE_Okra VCE_Sunflower VCE_Canola
Medieval|Brewing and Smoking Crops|Brewing|Plant_Hops Plant_Smokeleaf Plant_Psychoid VBE_Plant_Tobacco
Medieval|Alternative Grain Farming|Root Cellar Crops|VCE_Barley VCE_Sorghum VCE_Rye VCE_Oats VCE_Buckwheat
Industrial|Market Garden Produce|Root Cellar Crops|VCE_Pumpkin VCE_ButternutSquash VCE_Melon VCE_Cucumber VCE_Eggplant VCE_Celery
Industrial|Specialty Pepper Cultivation|Market Garden Produce|VCE_Pepper VCE_BellPepper
Industrial|Irrigated Specialty Crops|Market Garden Produce|VCE_Taro VCE_Watercress VCE_Lotus VCE_WaterChestnut VCE_NoriSeaweed VCE_Wasabi
Industrial|Desert Medicinal Cultivation|Kitchen Garden Beds|VCE_AloeVera VCE_Healshroom VPE_Plant_Healtruffle Plant_Chemroot
Medieval|Culinary Mushroom Farming|Wasteland Field Crops|VCE_Moss VCE_Tinctshroom VPE_Plant_Stinker VEE_Plant_MysticCap
Medieval|Fungal Timber Farming|Pasture and Fibre Crops|VPE_Plant_Timbercap
Spacer|Reclaimed Luxury Crops|TreeSowing|VCE_ChocolateBush VBE_Plant_Coffee VBE_Plant_Tea VCE_Sugarcane
Industrial|Mutant Textile Cultivation|Desert Medicinal Cultivation|VPE_Plant_MycothreadMushroom
Industrial|Mutant Drug Cultivation|Desert Medicinal Cultivation|VPE_Plant_Blisscap VPE_Plant_Lullabloom VPE_Plant_Bileceps
Medieval|Domestic Fungal Gardens|VPEF_Horticulture|VPE_Plant_Redcap VPE_Plant_Thermoregulus VPE_Plant_Foampuffer
Neolithic|Tribal Wildflower Gardens|VFET_Cultivation|Plant_Rose Plant_Daylily Plant_Dandelion VEE_ButtercupFlower VEE_ForgetMeNot
Neolithic|Hardy Succulent Gardens|VFET_Cultivation|VCE_Plant_AloeVera VCE_Plant_BunnyEarsCactus VCE_Plant_PincushionPlant
Medieval|Settled Succulent Gardens|VCE_SucculentSowing|VCE_Plant_Echeveria VCE_Plant_FairyWashboard VCE_Plant_JadePlant VCE_Plant_SnakePlant
Industrial|Conservatory Succulents|Settled Succulent Gardens|VCE_Plant_PeyotePlant VCE_Plant_Schlumbergera VCE_Plant_SweetheartPlant
Medieval|Village Flower Beds|VPEF_Horticulture|VPEF_Plant_Tulip VPEF_Plant_Pansy VPEF_Plant_Marigold VPEF_Plant_Crocus VPEF_Plant_Daffodil VCE_Tulip
Industrial|Settlement Flower Gardens|Village Flower Beds|VPEF_Plant_Hydrangea VPEF_Plant_Lilac VPEF_Plant_Hiacynth VPEF_Plant_Peony VPEF_Plant_Lily VPEF_Plant_BeardedIris
Industrial|Autumn Flower Gardens|Settlement Flower Gardens|VPEF_Plant_Chrysanthemum VPEF_Plant_Aster VPEF_Plant_Sedum VPEF_Plant_PampasGrass VPEF_Plant_PraireFire
Industrial|Fragrant Flower Gardens|Settlement Flower Gardens|VCE_Lavender VCE_FragrantbloomRose VCE_Hyacinth VCE_Jasmine VCE_Lily VCE_Violet
Spacer|Reclaimed Conservatories|Settlement Flower Gardens|VPEF_Plant_Amaryllis VPEF_Plant_Hibiscus VPEF_Plant_Strelitzia VPEF_Plant_Plumeria VPEF_Plant_Saintpaulia VPEF_Plant_FlameAzalea
Spacer|Exotic Conservatory Flowers|Reclaimed Conservatories|VPEF_Plant_Bloomaris VPEF_Plant_PinkCyclamen VCE_Orchid VCE_Plumeria VCE_Vanilla VCE_YlangYlang
Medieval|Meadow Flower Borders|VPEF_Horticulture|VEE_Plant_Bluebell VEE_Plant_Gardenia VEE_Plant_Gentian VEE_Plant_Petunia
Spacer|Temperate Reforestation|TreeSowing|Plant_TreeWillow Plant_TreeCypress Plant_TreeMaple Plant_TreeBirch Plant_TreePoplar
Spacer|Tropical Reforestation|Temperate Reforestation|Plant_TreeTeak Plant_TreeCecropia Plant_TreePalm Plant_TreeBamboo Plant_TreeDrago Plant_RatPalm
Spacer|Reclaimed Orchard Cultivation|TreeSowing|VCE_AppleTree VCE_PeachTree VCE_CherryTree VCE_PlumTree VCE_PearTree VCE_BearBerryBush
Spacer|Citrus and Tropical Orchards|Reclaimed Orchard Cultivation|VCE_BananaTree VCE_OrangeTree VBE_LemonTree VCE_TreeMango VCE_CoconutPalm
Spacer|Oil and Nut Orchards|Reclaimed Orchard Cultivation|VCE_TreeAvocado VCE_TreeOlive VCE_TreeAlmond VEE_Plant_DatePalm
Spacer|Desert Reforestation|TreeSowing|Plant_SaguaroCactus Plant_PebbleCactus VCE_Opuntia VEE_Plant_BarrelCactus VEE_Plant_BeavertailCactus VEE_Plant_HedgehogCactus
Spacer|Wasteland Cactus Nurseries|Desert Reforestation|VEE_Plant_OrganPipeCactus VEE_Plant_ChollaCactus VEE_Plant_HoodiaCactus
Spacer|Autumn Woodland Restoration|Temperate Reforestation|VEE_Plant_TreeOak_Auburn VEE_Plant_TreePoplar_Auburn VEE_Plant_TreeBirch_Auburn VEE_Plant_TreeMaple_Auburn
Spacer|Wasteland Woodland Restoration|TreeSowing|Plant_TreeGrayPine Plant_Witchwood Plant_TreeSnagroot VEE_Plant_GnarledPine VEE_Plant_Firewood
Spacer|Coastal Woodland Restoration|Tropical Reforestation|VEE_Plant_ScrewPine VEE_Plant_Laurel VEE_Mangrove
Spacer|Anima Nursery Cultivation|Wasteland Woodland Restoration|VEE_Plant_YoungAnimaTree VEE_Plant_FakeAnimaTree VEE_Plant_AnimaHusk
Spacer|Bonsai Cultivation|Temperate Reforestation|Plant_TreeBonsai";

        internal static void Apply(Func<ThingDef, TechLevel, string, ResearchProjectDef> createCrop, Func<RecipeDef, ResearchProjectDef> createCoffee)
        {
            foreach (string line in Catalogue.Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                var v = line.Split('|');
                Families[v[1]] = new Family { Age = (TechLevel)Enum.Parse(typeof(TechLevel), v[0]), Label = v[1], Parent = v[2] };
                foreach (var id in v[3].Split(' ')) Assigned[id] = v[1];
            }
            var trees = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("TreeSowing");
            if (trees != null)
            {
                trees.techLevel = TechLevel.Spacer;
                var advanced = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("FCP_Research_Advanced_Agriculture");
                if (advanced != null && advanced.techLevel == TechLevel.Industrial) trees.prerequisites = new List<ResearchProjectDef> { advanced };
            }
            var basic = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("FCP_Research_Basic_Agriculture");
            var cultivation = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("VFET_Cultivation");
            if (basic != null) { basic.techLevel = TechLevel.Neolithic; if (cultivation != null) basic.prerequisites = new List<ResearchProjectDef> { cultivation }; }
            var flowers = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("VPEF_Horticulture");
            if (flowers != null) flowers.techLevel = TechLevel.Medieval;
            var succulents = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("VCE_SucculentSowing");
            if (succulents != null) succulents.techLevel = TechLevel.Neolithic;
            var gates = new Dictionary<string, ResearchProjectDef>();
            foreach (var crop in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null).OrderBy(x => x.defName))
            {
                var req = (crop.plant.sowResearchPrerequisites ?? new List<ResearchProjectDef>()).Distinct().ToList();
                Before[crop.defName] = string.Join(";", req.Select(x => x.defName));
                if (!crop.plant.Sowable) { crop.plant.sowResearchPrerequisites = new List<ResearchProjectDef>(); Changes[crop.defName] = "Not sowable; no research unlock"; continue; }
                // FCP's original research and genuine specialist mechanics remain authoritative.
                if (new[] { "VBE_Plant_Coffee", "VBE_Plant_Tea", "VCE_Sugarcane" }.Contains(crop.defName)) req.Clear();
                if (crop.defName.StartsWith("FCP_") && req.Count == 0 && basic != null) req.Add(basic);
                var specialist = req.Where(x => !x.defName.StartsWith("VFET_") && x.defName != "TreeSowing" && x.defName != "VPEF_Horticulture" && x.defName != "VCE_SucculentSowing").ToList();
                if (specialist.Count > 0)
                {
                    string text = (crop.defName + " " + crop.label).ToLowerInvariant();
                    var minimum = EraProgression.MinimumAge(crop);
                    if (minimum == TechLevel.Undefined && (text.Contains("coffee") || text.Contains("mesquite") || text.Contains("devilstrand"))) minimum = TechLevel.Industrial;
                    foreach (var p in specialist.Where(x => !x.defName.StartsWith("FCP_") && x.techLevel < minimum)) p.techLevel = minimum;
                    if (crop.plant.IsTree) foreach (var p in specialist.Where(x => !x.defName.StartsWith("FCP_") && x.techLevel < TechLevel.Spacer)) p.techLevel = TechLevel.Spacer;
                    crop.plant.sowResearchPrerequisites = specialist;
                    Changes[crop.defName] = "Original specialist research retained";
                    continue;
                }
                if (trees != null && new[] { "Plant_TreeOak", "Plant_TreePine", "Plant_Timbershroom" }.Contains(crop.defName))
                { crop.plant.sowResearchPrerequisites = new List<ResearchProjectDef> { trees }; Changes[crop.defName] = "Old World forestry foundation"; continue; }
                if (flowers != null && new[] { "VPEF_Plant_RedRoseBush", "VPEF_Plant_Daisy", "VPEF_Plant_Lavender" }.Contains(crop.defName))
                { crop.plant.sowResearchPrerequisites = new List<ResearchProjectDef> { flowers }; Changes[crop.defName] = "Raider horticulture foundation"; continue; }
                if (succulents != null && new[] { "VCE_Plant_AloeVera", "VCE_Plant_BunnyEarsCactus", "VCE_Plant_PincushionPlant" }.Contains(crop.defName))
                { crop.plant.sowResearchPrerequisites = new List<ResearchProjectDef> { succulents }; Changes[crop.defName] = "Tribal succulent foundation"; continue; }
                string family;
                if (!Assigned.TryGetValue(crop.defName, out family))
                {
                    family = crop.LabelCap + " Cultivation";
                    Families[family] = new Family { Label = family, Age = crop.plant.IsTree ? TechLevel.Spacer : TechLevel.Industrial };
                }
                var spec = Families[family];
                var gate = createCrop(crop, spec.Age, family);
                gates[family] = gate; spec.Plants.Add(crop);
                crop.plant.sowResearchPrerequisites = new List<ResearchProjectDef> { gate };
                Changes[crop.defName] = "Grouped cultivation: " + family;
            }
            foreach (var pair in gates)
            {
                var spec = Families[pair.Key]; ResearchProjectDef parent = null;
                string parentName = spec.Parent;
                var visited = new HashSet<string>();
                // A removed food family must not redirect the surviving branch into flowers.
                while (!string.IsNullOrEmpty(parentName) && visited.Add(parentName))
                {
                    if (gates.TryGetValue(parentName, out parent)) break;
                    parent = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(parentName);
                    if (parent != null) break;
                    Family ancestor;
                    parentName = Families.TryGetValue(parentName, out ancestor) ? ancestor.Parent : null;
                }
                if (parent != null && Math.Abs((int)pair.Value.techLevel - (int)parent.techLevel) > 1) parent = null;
                if (parent == null && spec.Age == TechLevel.Industrial) parent = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("FCP_Research_Advanced_Agriculture");
                if (parent != null && Math.Abs((int)pair.Value.techLevel - (int)parent.techLevel) <= 1) pair.Value.prerequisites = new List<ResearchProjectDef> { parent };
                pair.Value.baseCost = (spec.Age == TechLevel.Neolithic ? 200f : spec.Age == TechLevel.Medieval ? 400f : spec.Age == TechLevel.Industrial ? 750f : 1200f) + Math.Max(0, spec.Plants.Count - 3) * 50f;
                pair.Value.description = "Establish " + spec.Label.ToLowerInvariant() + ". Cultivation methods for: " + string.Join(", ", spec.Plants.Select(x => x.label)) + ". Useful crops also require a discovered seed variety.";
            }
            foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
            {
                var seed = recipe.ProducedThingDef?.GetCompProperties<ProgressionAgriculture.CompProperties_UnlockCrop>();
                if (seed?.cropDef?.plant != null && seed.cropDef.plant.Sowable)
                {
                    recipe.researchPrerequisites = recipe.researchPrerequisites ?? new List<ResearchProjectDef>();
                    foreach (var gate in seed.cropDef.plant.sowResearchPrerequisites ?? new List<ResearchProjectDef>())
                        if (recipe.researchPrerequisite != gate && !recipe.researchPrerequisites.Contains(gate)) recipe.researchPrerequisites.Add(gate);
                }
                if (recipe.defName.IndexOf("Coffee", StringComparison.OrdinalIgnoreCase) >= 0 && !recipe.IsSurgery && !recipe.defName.StartsWith("Administer_") && recipe.products?.Count > 0 && seed == null)
                {
                    var gate = createCoffee(recipe);
                    recipe.researchPrerequisites = recipe.researchPrerequisites ?? new List<ResearchProjectDef>();
                    if (recipe.researchPrerequisite != gate && !recipe.researchPrerequisites.Contains(gate)) recipe.researchPrerequisites.Add(gate);
                }
            }
        }
        internal static void Export()
        {
            var rows = new List<string> { "DefName\tLabel\tSource\tSowable\tIsTree\tHarvestDef\tHarvestLabel\tResearch\tAge\tOriginalResearch\tChange\tSeedBundle" };
            foreach (var crop in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null).OrderBy(x => x.defName))
            {
                var req = crop.plant.sowResearchPrerequisites ?? new List<ResearchProjectDef>(); string before, change;
                Before.TryGetValue(crop.defName, out before); Changes.TryGetValue(crop.defName, out change);
                rows.Add(string.Join("\t", new[] { crop.defName, crop.label, crop.modContentPack?.PackageId, crop.plant.Sowable.ToString(), IsForestry(crop).ToString(), crop.plant.harvestedThingDef?.defName, crop.plant.harvestedThingDef?.label, string.Join(";", req.Select(x => x.defName)), string.Join(";", req.Select(x => x.techLevel.ToString()).Distinct()), before, change, DefDatabase<ThingDef>.GetNamedSilentFail(crop.defName + "_SeedBundle") == null ? "No" : "Yes" }.Select(x => (x ?? "").Replace("\t", " ").Replace("\n", " ").Replace("\r", " "))));
            }
            var folder = Path.Combine(FEPTechTreeMod.ContentPack.RootDir, "Documentation", "ProductionAudit");
            Directory.CreateDirectory(folder); File.WriteAllLines(Path.Combine(folder, "Crops.tsv"), rows);
        }
        internal static void Validate()
        {
            foreach (var family in Families.Values.Where(x => x.Plants.Count > 6)) throw new InvalidOperationException("Oversized cultivation family: " + family.Label);
            foreach (var id in new[] { "VCE_Plant_Echeveria", "VCE_Plant_SweetheartPlant" })
            {
                var succulent = DefDatabase<ThingDef>.GetNamedSilentFail(id);
                var expected = id == "VCE_Plant_Echeveria" ? TechLevel.Medieval : TechLevel.Industrial;
                if ((succulent?.plant?.Sowable ?? false) && succulent.plant.sowResearchPrerequisites.Max(x => x.techLevel) != expected) throw new InvalidOperationException("Succulent progression did not split: " + id);
            }
            if (ModsConfig.IsActive("FIP.Lucky38") && DefDatabase<ThingDef>.GetNamedSilentFail("FCP_Plant_Tato") != null)
                foreach (var id in new[] { "Plant_Potato", "Plant_Corn", "VCE_Tomato" })
                    if (DefDatabase<ThingDef>.GetNamedSilentFail(id)?.plant?.Sowable ?? false) throw new InvalidOperationException("Duplicate crop remains sowable: " + id);
            foreach (var crop in DefDatabase<ThingDef>.AllDefs.Where(x => x.plant != null))
            {
                if (!crop.plant.Sowable && !crop.plant.sowResearchPrerequisites.NullOrEmpty()) throw new InvalidOperationException("Excluded crop still displayed as research unlock: " + crop.defName);
                if (crop.plant.Sowable && crop.plant.sowResearchPrerequisites.NullOrEmpty()) throw new InvalidOperationException("Active crop without research: " + crop.defName);
                if (crop.plant.Sowable && !crop.plant.sowResearchPrerequisites.All(x => x.UnlockedDefs.Contains(crop))) throw new InvalidOperationException("Cultivation project does not display its plant: " + crop.defName);
                if (crop.plant.Sowable && IsForestry(crop) && crop.plant.sowResearchPrerequisites.Any(x => x.techLevel < TechLevel.Spacer && !x.defName.StartsWith("FCP_"))) throw new InvalidOperationException("Tree cultivation before Old World: " + crop.defName);
            }
        }
        private static bool IsForestry(ThingDef crop)
        {
            // RimWorld also flags short-cycle fibercorn/timbercap as trees. These are
            // early resource crops, not the woodland/orchard restoration progression.
            if (crop.defName == "Plant_Fibercorn" || crop.defName == "VPE_Plant_Timbercap") return false;
            string original;
            Before.TryGetValue(crop.defName, out original);
            return crop.plant.IsTree || (original?.Split(';').Contains("TreeSowing") ?? false) || crop.defName.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 || crop.defName == "VEE_Plant_DatePalm";
        }
    }
}
