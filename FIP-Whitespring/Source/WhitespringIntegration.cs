using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace FIP.Whitespring
{
    public sealed class WhitespringIntegrationMod : Mod
    {
        public WhitespringIntegrationMod(ModContentPack content) : base(content)
        {
            LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.ExecuteWhenFinished(WhitespringIntegration.Apply)));
        }
    }
    public static class WhitespringIntegration
    {
        private static readonly string[][] Civic = {
            new[] { "FCP_Apparel_Enclave_Officer_Coat", "Apparel_RobeRoyal" },
            new[] { "FCP_Apparel_Enclave_Officer_Cap", "Apparel_Crown" },
            new[] { "FCP_Apparel_Enclave_Trooper_Cap", "Apparel_Coronet" } };
        private static readonly HashSet<string> Titles = new HashSet<string> { "Freeholder", "Yeoman", "Acolyte", "Knight", "Praetor", "Baron", "Count", "Duke", "Consul", "Stellarch", "Emperor" };
        private static ThingDef Thing(string id) => DefDatabase<ThingDef>.GetNamedSilentFail(id);
        private static void Tag(ThingDef d, string tag) { if (d?.apparel == null) return; d.apparel.tags = d.apparel.tags ?? new List<string>(); if (!d.apparel.tags.Contains(tag)) d.apparel.tags.Add(tag); }
        public static void Apply()
        {
            foreach (var pair in Civic)
            {
                var native = Thing(pair[0]); var alias = Thing(pair[1]);
                if (native?.apparel == null || alias?.apparel == null) continue;
                foreach (var tag in alias.apparel.tags.Where(x => x.StartsWith("RoyalTier"))) Tag(native, tag);
            }
            // The officer's dress cap is also the late ceremonial headwear alternative.
            var crown = Thing("Apparel_CrownStellic");
            if (crown?.apparel != null) foreach (var tag in crown.apparel.tags.Where(x => x.StartsWith("RoyalTier"))) Tag(Thing("FCP_Apparel_Enclave_Officer_Cap"), tag);
            // Explicit alternatives avoid assuming that copying a robe's tier tags also
            // satisfies every earlier cape/torso requirement.
            foreach (var title in DefDatabase<RoyalTitleDef>.AllDefs.Where(x => Titles.Contains(x.defName) || x.defName.StartsWith("VFEE_")))
                foreach (var requirement in title.requiredApparel ?? new List<ApparelRequirement>())
                {
                    var native = requirement.bodyPartGroupsMatchAny.Any(x => x.defName == "Torso") ? Thing("FCP_Apparel_Enclave_Officer_Coat") : Thing("FCP_Apparel_Enclave_Officer_Cap");
                    if (native?.apparel == null || !requirement.bodyPartGroupsMatchAny.Any(native.apparel.bodyPartGroups.Contains)) continue;
                    requirement.requiredDefs = requirement.requiredDefs ?? new List<ThingDef>();
                    if (!requirement.requiredDefs.Contains(native)) requirement.requiredDefs.Add(native);
                    AccessTools.Field(typeof(ApparelRequirement), "isValid")?.SetValue(requirement, null);
                }
            ApplyResearch();
            ConfigurePawns();
            var expedition = DefDatabase<FactionDef>.GetNamedSilentFail("VFEE_Deserters");
            var brotherhood = DefDatabase<FactionDef>.GetNamedSilentFail("FCP_Faction_BoS");
            if (expedition != null && brotherhood != null) expedition.factionIconPath = brotherhood.factionIconPath;
            Validate();
            Log.Message("[FIP Whitespring] Civilian title clothing, research compatibility and expedition pools applied.");
        }
        public static void ApplyResearch()
        {
            var uniforms = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("RoyalApparel");
            if (uniforms != null) { uniforms.label = "Whitespring dress uniforms"; uniforms.description = "Produce ceremonial command clothing for Whitespring service and official appointments. This civilian tailoring knowledge does not unlock Enclave combat armor or power armor."; }
            foreach (var pair in Civic)
            {
                if (Thing(pair[0]) == null) continue;
                var reference = DefDatabase<RecipeDef>.AllDefs.FirstOrDefault(x => x.ProducedThingDef == Thing(pair[1]));
                var req = reference == null ? new List<ResearchProjectDef>() : (reference.researchPrerequisites ?? new List<ResearchProjectDef>()).Concat(reference.researchPrerequisite == null ? Enumerable.Empty<ResearchProjectDef>() : new[] { reference.researchPrerequisite }).Distinct().ToList();
                if (req.Count == 0) { var royal = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("RoyalApparel"); if (royal != null) req.Add(royal); }
                foreach (var recipe in DefDatabase<RecipeDef>.AllDefs.Where(x => x.ProducedThingDef == Thing(pair[0]) && !x.IsSurgery))
                {
                    recipe.researchPrerequisite = req.FirstOrDefault(); recipe.researchPrerequisites = req.Skip(1).ToList();
                }
            }
            foreach (var r in DefDatabase<ResearchProjectDef>.AllDefs) AccessTools.Field(typeof(ResearchProjectDef), "cachedUnlockedDefs")?.SetValue(r, null);
        }
        private static void ConfigurePawns()
        {
            bool enclave = Thing("FCP_Apparel_Enclave_Officer_Coat") != null;
            var trooper = DefDatabase<ThingDef>.AllDefs.Where(x => x.apparel?.tags?.Contains("FIPA_Pool_EnclaveTrooper") ?? false).ToList();
            var knight = Thing("FCP_Apparel_BoS_Knight_Under_Armor");
            foreach (var item in new[] { knight, Thing("FCP_Apparel_BoS_Soldier_Undersuit"), Thing("FCP_Apparel_BoS_Officer_Undersuit"), Thing("VFEE_Apparel_DeserterHelmet"), Thing("VFEE_Apparel_ArmorDeserter"), Thing("VFED_Apparel_BombPack"), Thing("VFED_Apparel_InvisibilityEngulfer") }) Tag(item,"FIPA_Whitespring_Expedition");
            foreach (var weapon in DefDatabase<ThingDef>.AllDefs.Where(x => x.IsWeapon && (x.weaponTags?.Contains("FIPW_Pool_CircleOfSteel") ?? false) && !(x.modContentPack?.PackageId ?? "").StartsWith("vanillaquestsexpanded.") && !x.defName.StartsWith("VQE_")))
            { weapon.weaponTags = weapon.weaponTags ?? new List<string>(); if (!weapon.weaponTags.Contains("FIPW_Whitespring_Expedition")) weapon.weaponTags.Add("FIPW_Whitespring_Expedition"); }
            foreach (var p in DefDatabase<PawnKindDef>.AllDefs)
            {
                if (p.defName.StartsWith("VFEE_Deserter"))
                {
                    var roles = new Dictionary<string,string> { {"VFEE_Deserter_Conflagator","incendiary specialist"}, {"VFEE_Deserter_Warlord","field commander"}, {"VFEE_Deserter_Nightstalker","recon operative"}, {"VFEE_Deserter_Protector","defense specialist"}, {"VFEE_Deserter_Harmonist","signal specialist"} };
                    string role;
                    p.label = "Brotherhood expeditionary" + (roles.TryGetValue(p.defName, out role) ? " " + role : "");
                    p.apparelTags = new List<string> { "FIPA_Whitespring_Expedition" };
                    p.weaponTags = new List<string> { "FIPW_Whitespring_Expedition" };
                    continue; // Retain required functional armor and subclass abilities.
                }
                if (!enclave || !p.defName.Contains("Empire_")) continue;
                string pool = p.defName.Contains("Royal") || p.defName.Contains("Noble") ? "FIPA_Pool_EnclaveOfficer" : p.defName.Contains("Absolver") ? "FIPA_Pool_EnclavePowerArmor" : p.defName.Contains("Janissary") ? "FIPA_Pool_EnclaveCombatArmor" : p.defName.Contains("Techfriar") ? "FIPA_Pool_EnclaveScientist" : "FIPA_Pool_EnclaveTrooper";
                if (DefDatabase<ThingDef>.AllDefs.Any(x => x.apparel?.tags?.Contains(pool) ?? false)) p.apparelTags = new List<string> { pool };
            }
        }
        public static void Validate()
        {
            var coat = Thing("FCP_Apparel_Enclave_Officer_Coat"); var cap = Thing("FCP_Apparel_Enclave_Officer_Cap");
            if (coat == null || cap == null) return;
            int checks = 0;
            foreach (var title in DefDatabase<RoyalTitleDef>.AllDefs.Where(x => Titles.Contains(x.defName) || x.defName.StartsWith("VFEE_")))
                foreach (var requirement in title.requiredApparel ?? new List<ApparelRequirement>())
                {
                    var candidate = requirement.bodyPartGroupsMatchAny.Any(x => x.defName == "Torso") ? coat : cap;
                    if (!requirement.ApparelMeetsRequirement(candidate, false)) throw new InvalidOperationException("Native Enclave dress fails title requirement: " + title.defName + " / " + candidate.defName);
                    checks++;
                }
            foreach (var pair in Civic)
                foreach (var recipe in DefDatabase<RecipeDef>.AllDefs.Where(x => x.ProducedThingDef == Thing(pair[0]) && !x.IsSurgery))
                    if (recipe.researchPrerequisite?.defName != "RoyalApparel" && !(recipe.researchPrerequisites?.Any(x => x.defName == "RoyalApparel") ?? false)) throw new InvalidOperationException("Civilian Enclave uniform misses RoyalApparel: " + recipe.defName);
            Log.Message("[FIP Whitespring] Passed " + checks + " native Enclave title-clothing requirement checks.");
        }
    }
}
