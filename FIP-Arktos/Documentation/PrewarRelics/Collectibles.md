# Snow globe collection and optional SPECIAL/skill bobbleheads

## Contents

25 individual snow globe ThingDefs, using 11 original artist PNGs plus 14 approved new artworks. All shipped textures are 256x256 and byte-identical to the selected source files; see SnowGlobe-Texture-QA.csv. They are stored under Textures/FIP_PrewarRelics/Things/Item/SnowGlobes with descriptive filenames. Each has stack limit 1, mass 0.5 and draw size 0.45 tiles (actual visible object is smaller because of the original transparent margin). The common framing and mock-label proportions are retained.

SnowGlobes.json lists every variant and its source image. The former two generic snow-globe definitions are replaced; their old save names redirect to Goodsprings and Hoover Dam. The rubble module no longer defines or ships its old placeholder bobblehead items or graphics. Optional SPECIAL and skill bobbleheads now belong solely to FIP - Bobbleheads.

## Search and unique snow globes

Only Search rubble for junk can roll these collectibles. Make concrete bricks and generic stonecutting keep their existing 20-brick plus wood/steel/waste behavior.

The search pool retains one collectible-group weight of 1.5. With only snow globes installed, that slot belongs to snow globes. With FIP - Bobbleheads, snow globes take 25/44 and the nineteen bobbleheads (seven SPECIAL and twelve skills) take 19/44. Initially each individual collectible has the same 1/44 share of a collectible result. Bobblehead selection is always uniform and never changes with collection history. The total group's weight does not increase with the number of variants.

After a snow globe is actually recovered from rubble, its weight becomes zero: that particular variant can never be recovered again in the same game. The snow family chooses uniformly among remaining unseen variants. After all 25 are found, its prize slots return no item; the bobblehead share stays fixed, so collecting globes never changes bobblehead drop chances. With no Bobbleheads installed, all collectible results become empty once the set is complete. There is no exhausted-set fallback that brings globes back.

Found IDs are serialized under the existing FIP_FoundSnowGlobes game-component key. Save/load preserves them, including any found IDs recorded by the previous half-weight version. Selling, losing, consuming through another mod or destroying the globe does not reset it. New colonies begin with a fresh set. This controls rubble generation; dev-spawning or another mod's item generation is outside this loot history. Roll simulations do not register discoveries; actual generated loot does.
## Displaying the objects

With Museums and its required Nightmare Core installed, all 25 snow globes and all nineteen optional bobbleheads are eligible display resources. Museums supplies circular, rectangular and hexagonal pedestals and display cases. Build a display, use its install/display command and select a colonist/item, or select a pawn and use the relevant right-click display action. Display editor controls can adjust position/rotation/scale when needed. A museum room additionally uses the gathering spot and watchable displays for tours.

The relics are kept as small ordinary items: no new full-tile buildings and no fake food are created. Base size remains small on the floor and in the display graphic. The implementation test inserts every collectible type into actual circular-pedestal display containers, rather than only checking a metadata tag.

## Compatibility and tests

Museums, the bobblehead mod and food/recycling mods remain optional. Bobbleheads is discovered through its package/category only when active, so there is no mandatory assembly reference between the two mini-mods.

Source and deployed installations are backed up before updates. Test profiles use separate savedata folders and leave normal ModsConfig and user saves untouched. Definition, probability, serialization, use-effect and pedestal results are in Validation.md.

