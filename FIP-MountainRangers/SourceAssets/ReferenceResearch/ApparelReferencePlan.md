# FIP Mountain Rangers — Apparel reference and production plan v2

Status: written design, Def, reference, and format stage only. No production texture is approved or being generated.

## Decisions now fixed

- The catalogue contains **22 concrete apparel defs**.
- `navy` remains in the existing in-game names where already used, but the visual colour is **muted Bavarian blue**, not dark navy.
- The Fallout 76 sweater pattern is the design source. It is a restrained knit pattern with cream, rust, and brown geometric bands — not a Christmas-sweater reinterpretation.
- The ordinary Northwest ski jacket is the slim, long, quilted, button-front Fallout 76 coat. It comes in Bavarian blue, muted red, and forest green.
- The Ski Patrol ranger and medic jackets are a separate family: modern, synthetic, water-resistant, two-colour ski shells.
- Ranger shells come in green/white and Bavarian-blue/white. The medic shell is red/white.
- The oversized jacket is another modern synthetic ski shell, closed at the front, intentionally too large over armour, and slightly uneven in the way it hangs.
- The medic jacket has an offset medical pouch with a blue Star of Life. It receives explicit east and west views.
- The ranger hat uses the FCP patrol-hat geometry, deep green felt, and a brown leather band.
- The Ski-O-Matic helmet is a retro ski helmet, not a military helmet: rounded dome, closed padded ear sections, off-white shell, Bavarian-blue racing stripes, and amber goggles.

## Technical audit of installed RimWorld assets

### Canvas resolution

Every selected FCP-NCR, FCP-Wastelanders, A Brave New Frontier, Vanilla Expanded, and Vanilla-style adult reference inspected here is **256×256 px**. The installed toddler tuque and kid-pants icons are 128×128 px.

For this mod the target is therefore:

- adult torso worn textures: **256×256 px**;
- headgear worn textures: **256×256 px**;
- ground icons: **256×256 px** for a consistent FCP/ABNF-style pipeline;
- clean transparent background, with all meaningful art inside the corresponding reference silhouette;
- no 1080p canvases and no product-view drawings.

The 256 px canvas is not filled edge to edge. Representative visible south-view footprints inside that canvas are:

| Reference | Canvas | Visible footprint (alpha ≥ 32) |
|---|---:|---:|
| FCP Ranger casual outfit, male | 256×256 | 105×136 |
| FCP Ranger patrol armour, male | 256×256 | 155×143 |
| FCP Trooper vest, male | 256×256 | 142×86 |
| ABNF temperate uniform, male | 256×256 | 106×131 |
| ABNF winter uniform, female | 256×256 | 96×150 |
| FCP patrol hat | 256×256 | 170×83 |
| FCP reinforced combat helmet | 256×256 | 110×91 |
| ABNF light helmet | 256×256 | 134×102 |
| Installed toddler tuque | 128×128 | 51×34 |

These footprints are alignment references, not shapes to trace pixel-for-pixel.

### Adult torso file matrix

The normal adult set follows the FCP/Vanilla Expanded convention:

- body types: `Male`, `Female`, `Thin`, `Fat`, `Hulk`;
- directions: `south`, `north`, `east`;
- `west` is mirrored from `east` when the garment is visually symmetric enough;
- one unsuffixed ground icon;
- total for a normal fixed-colour torso item: **15 worn textures + 1 ground icon = 16 PNGs**.

There are no literal, free-standing human arms. Sleeve or shoulder shapes are only compact lobes inside the normal pawn/body overlay, exactly as in FCP and ABNF.

### Explicit west texture

The medic's offset pouch and blue Star of Life are meaningful asymmetry. It should receive:

- five body types × four directions = **20 worn textures**;
- one ground icon;
- total **21 PNGs**.

This lets the pouch remain on the intended anatomical side instead of being blindly mirrored. Other garments can use the same texture for east and mirrored west.

### Headgear file matrix

Headgear does not need body-type variants:

- `south`, `north`, `east`;
- mirrored west unless a side-specific detail genuinely requires its own `west`;
- one unsuffixed ground icon;
- total for symmetric headgear: **3 worn textures + 1 ground icon = 4 PNGs**.

The head is never shown as a hollow cavity. The art is a flat top-down head overlay.

### Pants result — checked before production

The installed Core defs for `Apparel_Pants` and `Apparel_FlakPants` have a ground `texPath`, but **no `wornGraphicPath`**. A search across all installed workshop mods and local FCP mods for pants/trousers/jeans worn paths found only the erroneous Mountain Rangers entry. Even Medieval Overhaul's hose, trousers, braies, and armoured legwear use only ground icons.

Conclusion:

- Northwest ski pants remain a real apparel item with stats, `Legs`, and `OnSkin`;
- standard RimWorld rendering does **not** give them a separate visible worn overlay;
- only a ground icon is required;
- the incorrect `wornGraphicPath` has been removed from the staged corrected Def file.

## Draft colour language

These are restrained working palettes, not approved final pixels:

| Name | Main colour | Supporting colours |
|---|---|---|
| Bavarian blue | medium alpine/cornflower blue, not navy | cream, warm grey, dark desaturated blue shadow |
| Forest | muted fir green | cream, tan, dark olive shadow |
| Maroon/red | muted wine or brick red | cream, rust, dark brown-red shadow |
| Patrol green | weathered medium green | off-white panels, brown/black utility details |
| Patrol blue | Bavarian blue | off-white panels, brown/black utility details |
| Medic | rescue red | off-white panels, blue Star of Life, dark utility details |
| Tyrolean ranger hat | deep felt green | brown leather band, subtle warm highlight |
| Ski-O-Matic | aged off-white shell | Bavarian-blue twin stripes, brown ear padding, amber lenses |

## Corrected 22-item design catalogue

| # | Def / item | Exact visual target | Primary installed references | Required texture set |
|---:|---|---|---|---:|
| 1 | Northwest sweater — navy label / Bavarian-blue colour | Thick turtleneck. Reconstruct the Fallout 76 geometric yoke and sleeve bands from the supplied front and back shots: cream saw-tooth bands, rust/brown diamonds and chevrons, restrained knit shading. No vest baked in. | FCP Ranger casual outfit for body envelope; supplied Fallout screenshots for pattern | 16 |
| 2 | Northwest sweater — forest | Same master knit geometry and exact motif; forest base yarn. | Same as #1 | shared master / colourway |
| 3 | Northwest sweater — maroon | Same master knit geometry and exact motif; muted maroon base yarn. | Same as #1 | shared master / colourway |
| 4 | Northwest ski pants | Insulated charcoal ski trousers with reinforced knees and gaiters represented only in the ground icon. No worn pawn overlay. | Core Pants/FlakPants Def logic; VTE kid-pants icon only as an icon-format check | 1 |
| 5 | Northwest vest | Black to very dark brown leather/quilted vest, padded chest sections, high collar, compact lower edge. No detached arms. | FCP Trooper vest; FCP Ranger vest outfit; VFE Settlers vest | 16 |
| 6 | Lumberjack shirt — red | Practical red/charcoal flannel shirt. Broad two-tone plaid blocks, collar and short button placket; checks must remain readable when scaled down. | ABNF temperate uniform silhouette; FCP casual outfit proportions | 16 |
| 7 | Lumberjack shirt — blue | Same shirt master; Bavarian blue/charcoal/cream plaid. | Same as #6 | shared master / colourway |
| 8 | Lumberjack shirt — green | Same shirt master; forest/tan/charcoal plaid. | Same as #6 | shared master / colourway |
| 9 | Northwest ski jacket — blue | Slim, slightly long, quilted, button-front Fallout 76 winter coat. Bavarian blue with cream/light-grey structure. This is not a synthetic patrol shell. | Supplied white Fallout coat; ABNF winter officer uniform; Military Coat | 16 |
| 10 | Northwest ski jacket — red | Same quilted coat master; muted red and cream. | Same as #9 | shared master / colourway |
| 11 | Northwest ski jacket — green | Same quilted coat master; forest green and cream. | Same as #9 | shared master / colourway |
| 12 | Ski Patrol ranger jacket — green | Modern water-resistant green/white ski shell, zip front, high collar, broad colour blocking, low-profile armour and restrained utility belt. | FCP patrol armour for ranger identity; ABNF winter uniform for compact torso; ABNF scout webbing for utility placement | 16 |
| 13 | Ski Patrol ranger jacket — blue | Same shell master; Bavarian blue/white colour blocking. | Same as #12 | shared master / colourway |
| 14 | Ski Patrol medic jacket | Modern red/white rescue shell, lighter armour, offset medic pouch, blue Star of Life. Clear role read at pawn scale without excessive tiny symbols. | FCP patrol armour; ABNF winter uniform; ABNF medic pouches | 21, including west |
| 15 | Oversized Northwest ski jacket | Closed synthetic ski shell worn over armour, intentionally too wide and a little crooked, long hem, high collar/hood mass, no open-front requirement. | FCP Wastelanders leather coat for oversized closed silhouette; Ancient Tight Parka for outer-layer bulk | 16 |
| 16 | Ski Patrol ranger hat | US campaign/patrol-hat geometry in deep green Tyrolean felt with a warm brown leather band. | FCP Ranger patrol hat | 4 |
| 17 | Northwest beanie — black | Thick rib-knit charcoal-black beanie, no pom-pom, solid crown overlay. | Installed vanilla-derived tuque for scale and placement | 4 |
| 18 | Northwest beanie — red | Same beanie master; muted red. | Same as #17 | shared master / colourway |
| 19 | Northwest beanie — navy | Same beanie master; dark navy remains appropriate here unless later changed. | Same as #17 | shared master / colourway |
| 20 | Ski-O-Matic helmet | Retro ski helmet: rounded off-white dome, closed padded ear sections, Bavarian-blue twin stripe, brown padding and brass snaps. No military brim or respirator. | FCP Wastelanders reinforced combat helmet for dome and ear coverage; ABNF light helmet only for RimWorld scale | 4 |
| 21 | Ski-O-Matic — goggles down | Same helmet, amber goggles across the face area with a dark brown band. | ABNF goggles and FCP goggles helmet for lens scale and placement | 4 |
| 22 | Ski-O-Matic — goggles up | Same helmet, amber lenses parked high on the crown; the shell remains readable beneath them. | Same as #21 | 4 |

## Direct source links

### User-supplied Fallout references

- [Sweater back view](<C:\Users\Matthias\Desktop\Fallout Immersion Project\.codex-remote-attachments\01a16454-a865-7ca0-92e3-52ec6507e493\6787b3e6-4c53-407b-b104-df1aacd31c02\1-1000050238.jpg>)
- [Sweater front under leather vest](<C:\Users\Matthias\Desktop\Fallout Immersion Project\.codex-remote-attachments\01a16454-a865-7ca0-92e3-52ec6507e493\6787b3e6-4c53-407b-b104-df1aacd31c02\2-1000050237.webp>)
- [White-grey quilted ski jacket](<C:\Users\Matthias\Desktop\Fallout Immersion Project\.codex-remote-attachments\01a16454-a865-7ca0-92e3-52ec6507e493\6787b3e6-4c53-407b-b104-df1aacd31c02\3-1000050236.jpg>)

### FCP — NCR

- [Ranger casual outfit — Male south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Rangers\NCR_Ranger_Casual_Outfit\FCP_NCR_Ranger_Casual_Outfit_Male_south.png>)
- [Ranger vest outfit — Male south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Rangers\NCR_Ranger_Vest_Outfit\FCP_NCR_Ranger_Vest_Outfit_Male_south.png>)
- [Trooper vest — Male south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Troopers\NCR_Trooper_Vest\FCP_NCR_Trooper_Vest_Male_south.png>)
- [Ranger patrol armour — Male south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Rangers\NCR_Patrol_Rangers\NCR_Ranger_Patrol_Armor\FCP_NCR_Ranger_Patrol_Armor_Male_south.png>)
- [Ranger patrol hat — south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Rangers\NCR_Patrol_Rangers\NCR_Ranger_Patrol_Hat\FCP_NCR_Ranger_Patrol_Hat_south.png>)
- [NCR goggles helmet — south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Troopers\NCR_Trooper_Helmets\NCR_Goggles_Helmet\FCP_NCR_Goggles_Helmet_south.png>)

### FCP — Wastelanders

- [Reinforced combat helmet — south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-Wastelanders\Common\Textures\Things\Apparel\Wasteland_Apparel\ReinforcedCombatArmor\FCP_Reinforced_Combat_Armor_Helmet_south.png>)
- [Leather coat — Female south, 256×256](<D:\Steam\steamapps\common\RimWorld\Mods\FCP-Wastelanders\Common\Textures\Things\Apparel\Wasteland_Apparel\LeatherCoat\FCP_Leather_Coat_Female_south.png>)

### A Brave New Frontier

- [Temperate field uniform — Male south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Clothes\FieldUniformTemperate\FieldUniformTemperate_Male_south.png>)
- [Winter field uniform — Female south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Clothes\FieldUniformWinter\FieldUniformWinter_Female_south.png>)
- [Winter officer uniform — Female south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Clothes\OfficerUniformWinter\OfficerUniformWinter_Female_south.png>)
- [Medic pouches — Male south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Accessories\MedicPouches\MedicPouches_Male_south.png>)
- [Scout webbing — Male south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Accessories\ScoutWebbing\ScoutWebbing_Male_south.png>)
- [Light helmet — south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Helmets\LightHelmet\LightHelmet_south.png>)
- [Goggles — south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike\Headgear\Goggles\Goggles_south.png>)

### Vanilla Expanded and vanilla-style installed references

- [VFE Settlers vest — Male south, 256×256](<D:\Steam\steamapps\workshop\content\294100\2052918119\Textures\Things\Apparel\Vest\Vest_Male_south.png>)
- [Ancient Tight Parka — Female south, 256×256](<D:\Steam\steamapps\workshop\content\294100\3411401573\Textures\Things\Item\Apparel\AncientTightParka\AncientTightParka_Female_south.png>)
- [Military Coat — Female south, 256×256](<D:\Steam\steamapps\workshop\content\294100\3497226454\Textures\Things\Equipment\MilitaryCoat\MilitaryCoat_Female_south.png>)
- [Installed vanilla-derived tuque — south, 128×128](<D:\Steam\steamapps\workshop\content\294100\2903359152\Textures\Apparel\Tuque\Tuque_south.png>)
- [VTE kid-pants ground icon — 128×128](<D:\Steam\steamapps\workshop\content\294100\2016436324\Textures\Things\Pawn\Humanlike\Apparel\KidPants\KidPants.png>)

## Reuse boundary

- FCP-NCR and ABNF do not ship an explicit reuse licence in the installed folders inspected here.
- Vanilla Textures Expanded explicitly ships `CC BY-NC-ND 4.0`; the `ND` clause forbids distributing modified derivatives.
- Therefore these assets are safe as visual, canvas, silhouette, and shading references, but they should not be copied or repainted pixel-for-pixel without permission.
- The new production art should be original while matching the established RimWorld visual grammar.

## Approval gate

1. Approve or correct this written v2 catalogue and the reference assignments.
2. Make one non-game concept/reference sheet for the 22 designs.
3. Correct that sheet until approved.
4. Produce exactly one RimWorld test family first — recommended: the Bavarian-blue Northwest sweater — at 256×256, with all five adult body types and south/north/east.
5. Test that one item in-game.
6. Only then produce the other colourways and apparel families.
