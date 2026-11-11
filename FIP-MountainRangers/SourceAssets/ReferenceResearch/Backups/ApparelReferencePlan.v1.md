# FIP Mountain Rangers — Apparel reference plan

Status: reference and approval stage only. No production textures are approved.

## Non-negotiable RimWorld rules

- Worn apparel is a top-down pawn overlay, not a front-facing product illustration.
- Torso apparel must follow the compact body silhouette. Do not draw free-standing human arms or sleeves outside the pawn/body envelope.
- Headgear must follow the head overlay silhouette. Do not draw a visible hollow interior as if looking into a hat from the front.
- South, north and east views must be authored against real installed-game references for every supported body type. Ground icons are separate assets.
- Palette, line weight, shading and simplification should follow FCP - NCR, A Brave New Frontier and suitable Vanilla Expanded assets.
- Existing mod textures listed below are reference candidates only. Pixel reuse requires a license/permission check.

## Reference sources

### FCP - New California Republic

Root: `D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR`

- Ranger patrol armor: `Common\Textures\Apparel\NCR_Rangers\NCR_Patrol_Rangers\NCR_Ranger_Patrol_Armor\FCP_NCR_Ranger_Patrol_Armor_Male_south.png`
- Ranger patrol hat: `Common\Textures\Apparel\NCR_Rangers\NCR_Patrol_Rangers\NCR_Ranger_Patrol_Hat\FCP_NCR_Ranger_Patrol_Hat_south.png`
- Ranger vest outfit: `Common\Textures\Apparel\NCR_Rangers\NCR_Ranger_Vest_Outfit\FCP_NCR_Ranger_Vest_Outfit_Male_south.png`
- Ranger casual outfit: `Common\Textures\Apparel\NCR_Rangers\NCR_Ranger_Casual_Outfit\FCP_NCR_Ranger_Casual_Outfit_Male_south.png`
- Trooper vest: `Common\Textures\Apparel\NCR_Troopers\NCR_Trooper_Vest\FCP_NCR_Trooper_Vest_Male_south.png`
- NCR helmet with goggles: `Common\Textures\Apparel\NCR_Troopers\NCR_Trooper_Helmets\NCR_Goggles_Helmet\FCP_NCR_Goggles_Helmet_south.png`

### A Brave New Frontier

Root: `D:\Steam\steamapps\workshop\content\294100\2987595541`

- Winter field uniform: `Common\Textures\Things\Pawn\Humanlike\Clothes\FieldUniformWinter\FieldUniformWinter_Female_south.png`
- Winter officer uniform: `Common\Textures\Things\Pawn\Humanlike\Clothes\OfficerUniformWinter\OfficerUniformWinter_Female_south.png`
- Temperate field uniform: `Common\Textures\Things\Pawn\Humanlike\Clothes\FieldUniformTemperate\FieldUniformTemperate_Male_south.png`
- Winter field hat: `Common\Textures\Things\Pawn\Humanlike\Headgear\FieldHatWinter\FieldHatWinter_south.png`
- Goggles: `Common\Textures\Things\Pawn\Humanlike\Headgear\Goggles\Goggles_south.png`
- Light helmet: `Common\Textures\Things\Pawn\Humanlike\Helmets\LightHelmet\LightHelmet_south.png`
- Light thermal helmet: `Common\Textures\Things\Pawn\Humanlike\Helmets\LightHelmetThermal\LightHelmetThermal_south.png`
- Medic pouches: `Common\Textures\Things\Pawn\Humanlike\Accessories\MedicPouches\MedicPouches_Male_south.png`
- Scout webbing: `Common\Textures\Things\Pawn\Humanlike\Accessories\ScoutWebbing\ScoutWebbing_Male_south.png`

### Vanilla Expanded and other installed vanilla-style references

- Vanilla Factions Expanded — Settlers vest: `D:\Steam\steamapps\workshop\content\294100\2052918119\Textures\Things\Apparel\Vest\Vest_Male_south.png`
- Vanilla Textures Expanded parka style: `D:\Steam\steamapps\workshop\content\294100\2016436324\Textures\Things\Pawn\Humanlike\ApparelStyles\ParkaSpikecore\ParkaSpikecore_Female_south.png`
- Vanilla Quests Expanded tight parka: `D:\Steam\steamapps\workshop\content\294100\3411401573\Textures\Things\Item\Apparel\AncientTightParka\AncientTightParka_Female_south.png`
- Vanilla Quests Expanded military coat: `D:\Steam\steamapps\workshop\content\294100\3497226454\Textures\Things\Equipment\MilitaryCoat\MilitaryCoat_Female_south.png`
- Installed vanilla-derived tuque: `D:\Steam\steamapps\workshop\content\294100\2903359152\Textures\Apparel\Tuque\Tuque_south.png`

## Per-item design brief

| # | Clothing item | Target appearance | Best structural references | Proposed use |
|---:|---|---|---|---|
| 1 | Northwest sweater — navy | Thick high turtleneck; cream/rust Fair-Isle yoke and sleeve bands; navy lower knit. No vest baked into it. | FCP Ranger Casual Outfit; ABNF Field Uniform Temperate | Use their compact torso envelope and flat shaded top-down read; redraw the Fair-Isle motif inside that envelope. |
| 2 | Northwest sweater — forest | Same approved sweater geometry and motif; forest-green main yarn. | Same as #1 | One shared master silhouette; colorway only after the master is approved. |
| 3 | Northwest sweater — maroon | Same approved sweater geometry and motif; muted maroon main yarn. | Same as #1 | One shared master silhouette; colorway only after the master is approved. |
| 4 | Northwest ski pants | Insulated tan/brown cargo ski trousers, reinforced knees, gaiter/boot transition; no upper-body sleeves or coat anatomy. | ABNF Winter Field Uniform; FCP Ranger Casual Outfit | Derive only the lower-body footprint and shading language; first confirm whether a visible worn overlay is actually needed for the selected apparel layer. |
| 5 | Northwest vest | Black/dark-brown leather or quilted vest worn over the sweater; high collar, compact chest panels, no free-standing arms. | FCP Trooper Vest; FCP Ranger Vest Outfit; VFE Settlers Vest | FCP Trooper Vest is the strongest geometry reference; combine with the darker padded/leather material from the Fallout screenshots. |
| 6 | Northwest lumberjack shirt — red | Red/black flannel work shirt, collar and button placket suggested through broad readable shapes, not tiny checks. | ABNF Field Uniform Temperate; FCP Ranger Casual Outfit | Use ABNF shirt/body silhouette, then add a simplified two-tone plaid that survives 128 px. |
| 7 | Northwest lumberjack shirt — blue | Same master flannel geometry; blue/charcoal palette. | Same as #6 | Colorway after the red master is approved. |
| 8 | Northwest lumberjack shirt — green | Same master flannel geometry; forest/tan palette. | Same as #6 | Colorway after the red master is approved. |
| 9 | Northwest ski jacket — blue | Long, slim, quilted button-front coat based on the supplied white Fallout reference; shallow V, large low pockets. | ABNF Winter Officer Uniform; Vanilla Quests Military Coat | Use the long coat silhouette and simplified quilting. Decision still needed: keep blue/red variants or replace the base with the clearly referenced white/gray version. |
| 10 | Northwest ski jacket — red | Same approved long quilted coat geometry; muted red colorway only if retained. | Same as #9 | Colorway after one white/gray or blue master is approved. |
| 11 | Ski Patrol ranger jacket | Cold-weather ranger shell with low-profile armor and utility belt; NCR identity without becoming full combat armor. | FCP Ranger Patrol Armor; ABNF Winter Field Uniform; ABNF Scout Webbing | Start from the FCP patrol armor shoulder/chest language, soften it into a winter jacket, then add restrained webbing. |
| 12 | Ski Patrol medic jacket | Lighter rescue jacket with clear medical role marking, organized side pouches and less armor than the ranger version. | FCP Ranger Patrol Armor; ABNF Winter Field Uniform; ABNF Medic Pouches | Reuse the same approved patrol-jacket master silhouette, then swap armor/pouch/marking modules. |
| 13 | Oversized Northwest ski jacket | Bulky expedition parka, deep hood and long hem, clearly larger than normal apparel but still confined to RimWorld body geometry. | Vanilla Quests Ancient Tight Parka; Vanilla Textures Expanded Parka style | Use the vanilla-style parka envelope and exaggerate bulk through outline width and hem, never through literal arms. |
| 14 | Ski Patrol ranger hat | Deep-green structured campaign/park-ranger hat with brown band, viewed as a top-down head overlay. | FCP Ranger Patrol Hat | Direct geometry anchor; alter crown/brim proportions and color only after checking all directions. |
| 15 | Northwest beanie — black | Thick rib-knit charcoal beanie without pom-pom; solid crown surface, no visible hollow head cavity. | Installed vanilla-derived Tuque | This already provides the correct RimWorld head-overlay logic. Modify crown/ribbing only if necessary. |
| 16 | Northwest beanie — red | Same approved beanie silhouette; muted red yarn. | Same as #15 | Colorway only. |
| 17 | Northwest beanie — navy | Same approved beanie silhouette; navy yarn. | Same as #15 | Colorway only. |
| 18 | Ski-O-Matic helmet | Rounded insulated ski shell with retro blue stripes; simple readable top-down dome. | ABNF Light Helmet; FCP NCR Trooper Helmet | ABNF Light Helmet is the cleanest geometry anchor; replace military details with ski-shell features. |
| 19 | Ski-O-Matic helmet — goggles down | Same helmet with amber goggles visibly crossing the face area, treated as a flat headgear overlay. | ABNF Light Thermal Helmet; ABNF Goggles; FCP NCR Goggles Helmet | Compose helmet and goggles using existing overlay proportions rather than drawing a frontal 3D product view. |
| 20 | Ski-O-Matic helmet — goggles up | Same shell; goggle band and amber lenses parked high on the crown, still respecting the top-down silhouette. | ABNF Light Helmet; ABNF Goggles | Separate visual variant based on the same approved helmet master. |

## Approval sequence

1. Approve or correct this written list and the chosen reference candidates.
2. Produce one non-game concept/reference sheet showing the intended designs only.
3. Correct that concept sheet until approved.
4. Build exactly one RimWorld test asset first, with all required directions/body types, directly against the selected installed reference geometry.
5. Test that single asset in-game before creating any remaining textures or color variants.
