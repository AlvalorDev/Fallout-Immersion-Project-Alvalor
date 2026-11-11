# Installed synth mechanics: read-only audit, 2026-11-10

> Historical snapshot from before the redesign. See [Synth-Vision-Implementation-2026-11-10.md](Synth-Vision-Implementation-2026-11-10.md) for the current mechanics. The observations below describe the previous implementation and are retained as audit evidence.

Reviewed active FIP-RobCo XML, decompiled the installed main/Harmony DLLs, checked vanilla need/gene handling, and ran an isolated full-mod-list readout. No gameplay definitions or assemblies were changed during this review. Runtime data: Synth-Mechanics-Runtime-2026-11-10.txt. Complete log: project .scratch/synth-mechanics-runtime-20261110.log.

| Variant | Actual implementation | Availability in RobCo |
| --- | --- | --- |
| Gen 1 | Mechanoid flesh and mech AI/overseer/energy; Humanlike intelligence/rendering and human trackers | Fabrication in military RobCo pod, after OS/Synth-path unlocks; 120 Steel, one industrial component, one regular subcore/military-grade circuitry; two gestation cycles |
| Gen 2 | Human race and normal flesh with synthetic-function xenogenes and a fixed artificial body/head appearance | Xenotype definition exists; no dedicated fabrication recipe, normal random-combat/factionless generation disabled |
| Gen 3 | Human race and normal flesh with the same synthetic-function xenogenes; ordinary human appearance | Same availability gap as Gen 2 |
| Courser (internal Gen 4) | Human race, ordinary appearance and the seven-function package; stable Courser core instead of unstable/sterile core | University quest preserved body; unique restoration recipe in UndergroundMechanicLair, zero bill bandwidth cost |

## Observed Gen 1 side effects

Player Gen 1 was a colony mech but had all twelve human skills, randomly assigned WestTek SPECIAL endogenes, and these needs: Mood, Joy, Beauty, Comfort, Outdoors, DrugDesire, RoomSize, MechEnergy, Hygiene, VME_Desserts, VME_Anonymity, VME_Corruption, VCEV_FoodVariety, VAspirE_Fulfillment, VAEI_Sanity, Fire. It had no Food/Rest need and no explicit mech work types. The recent generation fix only repaired its missing relations/backstories and excluded the intentional hybrid from one false faction assertion; it did not remove these human systems.

## Gen 2 / Gen 3 / Courser function package

Seven genes disable Comfort; Beauty and Outdoors; Mood; Food. They also set pain factor 0.25, addiction/tolerance/overdose factors zero, PsychicSensitivity zero, GlobalLearningFactor 0.85 and RestRateMultiplier 1.25. Sleep and recreation are not disabled. The unstable core additionally grants tox-gas immunity and sterility. The stable Courser core retains tox-gas immunity without sterility or the decay class. The package does not replace the human body with mechanical parts or grant deathlessness, agelessness or universal disease immunity. Those properties must not be inferred from reused gene icons/descriptions.

Runtime Gen 2/3/Courser needs included Rest, Hygiene, Joy, DrugDesire, RoomSize, Bladder, Desserts and the other loaded mod needs listed in the raw readout. They had no Mood/Food/Comfort/Beauty/Outdoors need. They were not colony mechs and had no MechEnergy need. All received ordinary random WestTek SPECIAL genes; the Courser definition adds no separate fixed superior SPECIAL tier.

## Confirmed decay mismatch

Installed Gene_WestTekSynthComponents checks a 2% chance per 60,000-tick interval. On a hit, WestTekSynthGeneUtility removes one gene marked isSynthEndogene from Endogenes. With no such candidates it removes SynthComponents and adds Courser as an endogene. It does not change the pawn's xenotype identity, switch Gen-2 appearance or install the complete Courser gene set.

However, the Gen-2/3 XenotypeDefs have inheritable=false. Vanilla SetXenotype therefore installs their synth functions as Xenogenes. In the runtime readout both had zero eligible synth Endogenes. Invoking one triggered decay event immediately replaced SynthComponents with Courser, retained all seven functional Xenogenes, and retained the Gen-2 or Gen-3 xenotype name. Gen-2 also retained its synthetic-body gene. This was a controlled event invocation, not a simulation of many days of random rolls.

If a pawn is manually given the seven functions as Endogenes, the other branch can remove them gradually. The eventual core replacement does not restore the lost package, so that pawn also does not become equivalent to the full Courser XenotypeDef. The intended progressive-loss story, ordinary xenotype creation and the replacement message are inconsistent.

## Acquisition and related content

Gen 1 is fabricated unarmed, with ordinary equipment/apparel trackers and no integrated gun. The prior 36-case test verified generation and technical equipping of an autopistol/shirt; it did not validate every player menu command or ordinary day-to-day AI behavior.

There is no automatic Gen-1-to-Gen-2-to-Gen-3 progression. Gen-2 and Gen-3 have no dedicated production route in the inspected RobCo definitions/code. Other mods, character creation or debug tools can provide additional routes, which are not a RobCo fabrication chain.

The University branch grants access to Synth-path research and provides a preserved quest Courser. Its restoration accepts that particular Courser corpse and consumes 100 Steel, 100 Plasteel (Polymer), six advanced components, 50 Uranium and one platinum chip over eight gestation cycles. The custom bill resurrects the same pawn, assigns the player faction and uses zero bill bandwidth. Ordinary resurrection effects are specifically blocked for this quest object.

Think Tanks and Big MT lobotomy are a separate RobCo research/operation branch, not later synth generations. Think Tank conversion retains existing genes, adds its own chassis/biosphere/eyes, and removes clothing and implants. It does not constitute a Gen-1/2/3 upgrade chain.
