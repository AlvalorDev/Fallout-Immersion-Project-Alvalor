# FIP - Bobbleheads

Standalone RimWorld 1.7 mini-mod. Package ID: `FIP.Bobbleheads`.

Seven SPECIAL collectibles use the seven user-provided 256x256 textures from Downloads/Bobbleheads/Bobbleheads: Strength, Perception, Endurance, Charisma, Intelligence, Agility and Luck. The artwork is copied unchanged. In-world draw size is 0.55 tiles; transparent padding keeps the actual small figurine narrower than that footprint. Each item has stack limit one and may be displayed in Museums.

## Use or collect

Select a living humanlike pawn and right-click a bobblehead to use it, or use the item's use gizmo and select a pawn. The pawn performs a normal artifact-use job. On completion the item disappears and gives a permanent whole-body SPECIAL bonus. It is not eaten as food, does not use drug policies and causes no addiction or overdose.

Each pawn can receive each of the seven bonuses once. Different attributes coexist. A second bobblehead of an attribute already learned is rejected and remains intact. Even an attempted duplicate health effect merges without increasing its severity. The permanent positive hediff has no decay, expiry timer, removable body implant or surgery recipe, and is excluded from ordinary curative items. Existing SPECIAL genes remain unchanged; the bonus is additional to those genes.

The item can instead be kept on a museum pedestal. A bobblehead held inside a display should be removed from the display before use. Keeping it as a treasure and consuming it are alternative uses of the same object, not two separate item definitions.

## SPECIAL values

The WestTek file currently has FOUR tiers: A negative, B neutral, C positive and D legendary. This mod uses the ordinary positive C tier, not B and not legendary D.

| Attribute | Stat multipliers | Capacity offsets |
| --- | --- | --- |
| Strength | Carrying capacity x1.1; foraged nutrition/day x1.1 | Eating +0.1; metabolism +0.1 |
| Perception | - | Consciousness, sight and hearing each +0.1 |
| Endurance | Mental break threshold x1.1; pain shock threshold x1.1 | Breathing, blood filtration and blood pumping each +0.1 |
| Charisma | Beauty x1.1 | Talking +0.1 |
| Intelligence | Global learning factor x1.1; optional learning-rate factor x1.1 | - |
| Agility | Crawl speed and move speed x1.1 | Manipulation +0.1 |
| Luck | Immunity gain speed and injury healing factor x1.1 | - |

Capacity 0.1 means +10 percentage points. Stat factors multiply other existing modifiers; e.g. a gene multiplier x1.1 and a bobblehead x1.1 combine to x1.21. These are the existing C-tier semantics. The item description shows the currently resolved bonuses.

When the WestTek C-tier genes are loaded, the actual resolved stat/capacity modifiers are copied at startup, including any installed gene patches. Without WestTek/Biotech the mod uses the same available vanilla-stat fallback values. LearningRateFactor is optional and is added only when that stat actually exists, avoiding missing references in a standalone game.

Balance detail preserved from the source: a higher MentalBreakThreshold makes mental breaks easier, so the existing Endurance C-tier entry x1.1 is not beneficial. Beauty x1.1 also leaves a base beauty of zero at zero. These source values were copied faithfully rather than silently rebalancing WestTek. They are visible in SPECIAL-Mapping.csv and the item tooltip.

## Skill bobbleheads

Twelve additional collectibles cover every vanilla RimWorld skill: Shooting, Melee, Construction, Mining, Cooking, Plants, Animals, Crafting, Artistic, Medicine, Social and Intellectual. All supplied Downloads/Skills/Skills PNGs are copied unchanged at 256x256; in-game size is 0.55 tiles. The source filenames Medical and Intelectual map to the actual vanilla SkillDefs Medicine and Intellectual. See Documentation/Skill-Texture-QA.csv.

They use the same vanilla UseArtifact job and skill-use eligibility as a skill neurotrainer. Vanilla neurotrainers give a fixed XP dose and apply passion. These bobbleheads instead call SkillRecord.Learn with direct learning and ignoreLearnRate, granting exactly XpRequiredForLevelUp at the moment of use. They retain accumulated XP: level 5 with 99% progress becomes level 6 with the same number of accumulated XP, rather than receiving only the remaining 1%. Percent progress may change because the next level requires more XP. Passion, learning-speed modifiers and daily saturation do not change this dose. The vanilla level-up, notification and subsequent skill decay remain in effect; this is not a permanent minimum skill floor.

Skill bobbleheads are repeatable on the same pawn. A completed use consumes one figurine. Disabled skills, non-humanlike/dead pawns and a skill already at level 20 reject use without consuming the item. SPECIAL bonuses remain once per attribute per pawn and are unchanged.
## Finding bobbleheads

Bobbleheads can appear in exotic trader stock and standard quest rewards through vanilla tags. They cannot be crafted. With FIP - Arktos active, they can also turn up in the stonecutter bill **Search rubble for junk**.

Rubble uses one existing collectible prize slot. The 25 snow globes and 19 bobbleheads (seven SPECIAL, twelve skills) give family shares of 25/44 and 19/44. Each individual collectible initially has 1/44 of that slot. Bobbleheads remain uniformly selectable forever, with no repeat-find reduction. Found snow globes become unavailable for the rest of that game; once all are found, their part of the slot becomes an empty search. This never increases or decreases an individual bobblehead probability. Installing this mod does not increase the total collectible-slot weight.

Museums is optional. Its ResourceBase patch also marks the bobbleheads displayable through their common parent. Load after WestTek and Museums when present. Arktos loads after Bobbleheads to pick up its collectible definitions. English definitions are the base content.

## Build and verification

Build with `Source/Build.ps1`. The output is a shared assembly in `Assemblies`. The opt-in `-fipBobbleheadAudit` startup audit checks the definitions. Arktos's `-quicktest -fipRubbleMapAudit` exercises the pawn use effects, loot, trader stock and standard reward generators in an isolated game profile.

BobbleMinimal checks standalone SPECIAL/skill definitions and optional references. FullMap checks all seven actual use effects on a humanlike pawn, item consumption, duplicate rejection without consumption, direct duplicate-hediff merging, health-effect Scribe serialization, WestTek C-tier parity, and actual museum pedestal containers when Museums is installed. It also exercises all twelve skill-use effects at 1% and 99% XP progress, with all three passions and low/high skill levels, including repeated use and rejection at the cap. See Documentation/Validation.md for observed results.

