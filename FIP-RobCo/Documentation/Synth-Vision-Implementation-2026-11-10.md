# Synth redesign — RimWorld 1.7, 2026-11-10

This is the current implementation specification for the active FIP-RobCo mod. It supersedes the earlier Gen1 generation workaround and the read-only mechanics audit from this date. The implementation is integrated into the existing shared RobCo content folder, using the established FIP loading structure. The recorded runtime tests used installed RimWorld 1.7.5000 rev1275.

## Generations

| Generation | Implementation | Controller | Production |
| --- | --- | --- | --- |
| Gen 1 | Tool-using mechanoid: mech control, energy, fixed skill level 10, ordinary weapons and apparel | Native mech systems; no human genes, backstories, ideology or psychological needs | Existing Gen1 fabrication recipe |
| Gen 2 | Human pawn with a synth xenotype and fixed artificial body/head; no hair, beard or tattoos | Artificial Intelligence; stable; Intellectual work disabled | Adult Gen2 fabrication |
| Gen 3 | Human pawn with a synth xenotype and ordinary human appearance | Synthetic Mind; functions can decay, eventually becoming Memory Reset | Adult and newborn Gen3 fabrication |
| Gen 4 / Courser | Elite human synth xenotype | Augmented Reality; stable | Existing University quest and unique Courser recovery; no ordinary fabrication recipe |

Gen1 explicitly enables all installed work types except Intellectual work (26 enabled types in the full test configuration). The workgiver compatibility patch retains ordinary job checks and only relaxes the mech eligibility flag for this race. Its skill records are fixed mechanical skill values, without learning, decay or passions. The records and an interaction tracker let ordinary workgivers read their expected data without turning Gen1 into a human pawn.

Gen1 has a dedicated render tree for its mechanical frame and normal apparel, including a fixed male apparel shape without a human story tracker. Equip/wear menu eligibility is enabled specifically for this race. The existing frame and Gen2 textures are reused.

Gen2 uses ordinary human work handling with an Intellectual restriction, rather than Gen1's mech work-type list. Human synths retain human body parts and their ordinary medical treatment. They are not deathless or universally disease-immune.

All generations have fists as their natural attacks. Equipped weapons remain usable. Courser melee damage is doubled, including its fists; a test compares the actual fist damage with and without its controller gene.

## Controller bonuses and pain

Artificial Intelligence, Synthetic Mind and Memory Reset each provide:

- Toxic-gas immunity and immunity gain speed ×3.
- Health scale ×1.10, MoveSpeed stat ×1.10 and Manipulation +0.10.
- Pain reduction of 25 percentage points before combination with Dreadfully Distinct.

Augmented Reality provides:

- Toxic-gas immunity and immunity gain speed ×6.
- Health scale ×1.75, MoveSpeed stat ×1.25 and melee damage ×2.
- Capacity offsets: Manipulation +0.35, Moving +0.25, Sight +0.25, Consciousness +0.15. Capacity changes also affect derived performance.
- Pain reduction of 75 percentage points before combination with Dreadfully Distinct.

| State | Synth pain multiplier |
| --- | --- |
| Full Gen2 or Gen3: controller plus Dreadfully Distinct | ×0.50 |
| Gen3 after losing Dreadfully Distinct, including awakened Memory Reset | ×0.75 |
| Full Courser: Augmented Reality plus Dreadfully Distinct | ×0.00 |

The two synth reductions are added. Unrelated pain modifiers continue to multiply normally. Dreadfully Distinct alone contributes a 25% reduction. Normal controllers cost one archite capsule in gene assembly; Augmented Reality costs three.

## Seven functional genes

| Gene | Effect |
| --- | --- |
| System of Cells | Removes Comfort need |
| Within One Stem | Removes Beauty and Outdoors needs |
| Dreadfully Distinct | Pain reduction −25 percentage points; addiction, tolerance and overdose factors zero |
| Tall White Fountain | Psychic sensitivity zero |
| Interlinked | Removes Mood need |
| Against the Dark | Global learning factor ×0.85 |
| Blood-Black Nothingness | Removes Food need; rest-rate multiplier ×1.25 |

The package retains its other existing mechanics. In particular it does not remove sleep, recreation or every mod-added need. Gen2's appearance gene is separate from these seven functions and does not decay.

## Factory backgrounds and awakening

Newly generated Gen2/3/4 synths receive Factory Settings as their childhood. Adults also receive Factory Mindset as their adulthood. Factory Settings supplies infertility, +5 mood and continuously suppressed passions. Factory Mindset supplies another +2 mood. Mood bonuses are latent while Interlinked removes the Mood need; they matter when that function is absent.

Synthetic Mind has a 2% chance of a loss event each game day. Suspended pawns are excluded. An event removes exactly one randomly selected remaining synth function. Removing the seventh function does not immediately awaken the pawn: the next event replaces Synthetic Mind with Memory Reset.

At that transition:

- The pawn remains a Gen3 xenotype and never becomes a Courser.
- Its childhood becomes another randomly selected shuffleable childhood appropriate to an adult's historical background. Active-child backgrounds are excluded for adults.
- Factory Settings infertility, passion suppression and +5 mood cease. Existing independent causes of infertility are unaffected.
- Exactly two different enabled skills receive major passions. Existing skill levels are retained.
- Factory Mindset adulthood and its +2 mood remain.
- Memory Reset retains normal synthetic-body bonuses and prevents further function decay.

The old main-assembly decay routine is disabled to prevent duplicate events and its previous unwanted Courser promotion.

## Hidden synth fallback

Factory Settings is available at reduced weight in installed historical childhood pools, including FCP replacements. Its relative selection weight is multiplied by 0.1; this is not a flat 10% spawn chance. There is no additional wanderer, raid or quest-spawning system. A background pool that does not use ordinary backstory selection is not forced to select it. The special active-child category is excluded.

If a pawn has Factory Settings, has a xenotype other than Gen2/3/4, and starts bleeding, it is revealed as Gen3. It receives Synthetic Mind and the full Gen3 function package. Its backgrounds remain. Existing genes are retained as xenogenes, using the same Gene instances so their saved state is preserved. Native gene-conflict/override rules still apply.

## Fabrication

Gen2 and Gen3 bills are available in the military RobCo pod and Underground Mechanic Lair after the existing operating-system and Synth-path research prerequisites. These human synth bills consume zero mech bandwidth. Adult recipes produce 20-year-old pawns with factory backgrounds, no passions and no starting weapons/apparel. The additional Gen3 baby recipe produces a newborn at biological and chronological age zero with Factory Settings, the Gen3 xenotype/function package, no adult background and no starting equipment. It requires normal infant care and grows up normally.

| Bill | Ingredients | Cycles |
| --- | --- | --- |
| Fabricate Gen2 | 160 steel, 80 plasteel/Polymer, 4 advanced components, 1 regular subcore/military-grade circuitry | 4 |
| Fabricate Gen3 | 160 steel, 100 plasteel/Polymer, 4 advanced components, 1 regular subcore/military-grade circuitry | 6 |
| Fabricate Gen3 baby | 160 steel, 100 plasteel/Polymer, 4 advanced components, 1 regular subcore/military-grade circuitry | 6 |

Gen2 and Gen3 have no workshop resurrection recipes. Their restoration bills, corpse matching and resurrection/reset implementation have been removed. The separate quest Courser recovery retains its existing behavior; its reconditioning helper now applies only to Coursers.

## Compatibility and installation

Stable legacy defNames are retained, including RobCo_Gen3Synth, RobCo_Gen4Synth, RobCo_Gene_SynthComponents and RobCo_Gene_Courser. Existing English labels are replaced through Languages/English/DefInjected; new definitions have English source text. On loading, known synth xenotypes receive the appropriate controller; awakened Gen3 retain Memory Reset. Existing ordinary Gen2/3/4 backgrounds are not forcibly replaced merely by loading a save.

The implementation resides in the existing LoadFolders/RobCo content folder; source is in Source/SynthGeneration. Build with Source/SynthGeneration/Build.ps1. The installed main RobCo and original Harmony assemblies are preserved. Old Gen1 factory/service background definitions remain solely for save-reference compatibility; new Gen1 pawns do not use them.

## Verification

The runtime audit in Tools/RobCoSynthAudit now checks adult and newborn fabrication, age zero, absence of an adult background, the Gen3 gene package, recipe availability on both existing benches, absence of Gen2/3 resurrection recipes, and newborn state after save/load. The earlier Gen1, adult synth, Courser and awakening checks remain.

For this change, the mod DLL and the audit DLL compile successfully against the installed game assemblies. XML definitions and recipe references were checked. The revised in-game audit has not been run. Earlier runtime results in Synth-Vision-Verification-2026-11-10.md predate this change and include the now-removed resurrection feature.
