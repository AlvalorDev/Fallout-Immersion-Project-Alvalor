# FIP Mountain Rangers apparel texture build — 2026-10-22

## Result

- 22 apparel texture sets
- 258 PNG files
- every PNG is 256 x 256
- all 22 XML `texPath` bases resolve
- all 22 expected worn-file matrices resolve
- Ski Pants deliberately have one ground/inventory icon and no worn graphic
- Medic has explicit east and west files because its equipment is asymmetric

The generated concept boards were **not** used as game textures. They served only as colour and design notes. The live assets were built from the installed RimWorld-format source textures listed below, using direct recolouring, alpha-safe compositing, patterning, and splicing.

## Source mapping

- Sweaters and lumberjack shirts: ABNF `FieldUniformTemperate` silhouette; new baked fair-isle or plaid pixels.
- Black vest: Vanilla Expanded Settlers vest silhouette; recoloured and quilted.
- Civilian ski jackets: FCP-Wastelanders leather-coat silhouette; new blue/red/green synthetic colouring, cream trim, and quilting.
- Ski Pants: Medieval Overhaul adult trousers icon; charcoal ski-cloth recolour. No worn texture.
- Patrol ranger jackets: widened ABNF winter-jacket layer underneath the complete brown FCP-NCR Patrol Ranger armour kit. The leather kit is never colour-mixed with the jacket.
- Medic jacket: red-white ABNF winter jacket, separate green FCP vest, ABNF medic pouches, blue Star of Life; not a recolour of the ranger set.
- Oversized jacket: widened FCP-Wastelanders coat silhouette only, recoloured and quilted; no visible armour parts.
- Ranger hat: FCP-NCR patrol-hat geometry, green felt, brown leather band.
- Beanies: installed tuque geometry, recoloured black/red/Bavarian blue.
- Ski-O-Matic helmets: FCP-Wastelanders reinforced helmet geometry, off-white shell, dark closed ear pads, two Bavarian-blue stripes; ABNF goggles composited down or raised.

## File matrices

- Standard torso set: base icon + 5 body types x 3 directions = 16 files.
- Medic set: base icon + 5 body types x 4 directions = 21 files.
- Headgear set: base icon + south/north/east = 4 files; west mirrors east.
- Pants: base icon only = 1 file.

## Rebuild scripts

- `Build-JacketTexturePrototype.ps1`
- `Build-RemainingApparelTextures.ps1`

The scripts target the exact locally installed authorized FCP, ABNF, Vanilla Expanded, and Medieval Overhaul source files. Re-running them regenerates a staging tree; it does not silently overwrite the live mod textures.

## Verification boundary

The files and XML have passed structural checks for resolution, count, naming, base-path existence, and XML parsing. They have not yet been inspected inside a running RimWorld pawn renderer; final visual offsets may still need small in-game corrections.
